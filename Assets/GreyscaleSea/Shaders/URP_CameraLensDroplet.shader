Shader "Custom/URP_CameraLensDroplet"
{
    Properties
    {
        [HideInInspector] _MainTex ("Sprite Texture", 2D) = "white" {}
        _RefractStrength ("Refraction Strength", Range(0.0, 0.08)) = 0.028
        _ChromaticSplit ("Chromatic Dispersion", Range(0.0, 0.015)) = 0.0035
        _BlurSpread ("Wet Bokeh Blur", Range(0.0, 0.008)) = 0.0022
        _WaterTint ("Seawater Tint", Color) = (0.94, 0.99, 1.0, 1.0)
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent+60"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
            "PreviewType" = "Plane"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Name "CameraLensDroplet"

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D_X(_CameraOpaqueTexture);
            SAMPLER(sampler_CameraOpaqueTexture);

            CBUFFER_START(UnityPerMaterial)
                float _RefractStrength;
                float _ChromaticSplit;
                float _BlurSpread;
                half4 _WaterTint;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color      : COLOR;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                half4  color       : COLOR;
                float2 uv          : TEXCOORD0;
                float4 screenPos   : TEXCOORD1;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                OUT.color = IN.color;
                OUT.screenPos = ComputeScreenPos(OUT.positionHCS);
                return OUT;
            }

            half3 SampleRefractedScene(float2 uv, float blurRadius)
            {
                float2 clamped = clamp(uv, float2(0.003, 0.003), float2(0.997, 0.997));
                half3 c0 = SAMPLE_TEXTURE2D_X(_CameraOpaqueTexture, sampler_CameraOpaqueTexture, clamped).rgb;
                if (blurRadius <= 0.0001)
                    return c0;

                half3 c1 = SAMPLE_TEXTURE2D_X(_CameraOpaqueTexture, sampler_CameraOpaqueTexture, clamp(clamped + float2( blurRadius,  blurRadius * 0.6), float2(0.003, 0.003), float2(0.997, 0.997))).rgb;
                half3 c2 = SAMPLE_TEXTURE2D_X(_CameraOpaqueTexture, sampler_CameraOpaqueTexture, clamp(clamped + float2(-blurRadius,  blurRadius * 0.6), float2(0.003, 0.003), float2(0.997, 0.997))).rgb;
                half3 c3 = SAMPLE_TEXTURE2D_X(_CameraOpaqueTexture, sampler_CameraOpaqueTexture, clamp(clamped + float2( blurRadius * 0.5, -blurRadius), float2(0.003, 0.003), float2(0.997, 0.997))).rgb;
                half3 c4 = SAMPLE_TEXTURE2D_X(_CameraOpaqueTexture, sampler_CameraOpaqueTexture, clamp(clamped + float2(-blurRadius * 0.5, -blurRadius), float2(0.003, 0.003), float2(0.997, 0.997))).rgb;
                return c0 * 0.36h + (c1 + c2 + c3 + c4) * 0.16h;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                // Encoded channels from CameraWaterSplashController:
                // color.r = organic shape seed (0..1)
                // color.g = refraction strength multiplier (0..1)
                // color.b = mode (0..0.35 = optical droplet bead, 0.35..0.75 = wet sliding streak, >0.75 = mist haze)
                // color.a = master fade alpha
                half masterAlpha = IN.color.a;
                if (masterAlpha <= 0.004h)
                    discard;

                float2 screenUV = IN.screenPos.xy / max(IN.screenPos.w, 0.0001);
                float seed = IN.color.r * 6.28318;
                float refrScale = IN.color.g;
                float mode = IN.color.b;

                // Centered local coords (-1..+1)
                float2 p = IN.uv * 2.0 - 1.0;

                // MODE 3: Fleeting translucent wet lens mist film (evaporates rapidly in wind)
                if (mode > 0.75)
                {
                    float r2 = dot(p, p);
                    if (r2 >= 1.0) discard;
                    float falloff = (1.0 - r2) * (1.0 - r2);
                    float wisp = 0.72 + 0.28 * sin(p.x * 5.0 + seed) * cos(p.y * 4.5 - seed * 0.7);
                    float mask = saturate(falloff * wisp);
                    float2 mistOff = float2(sin(p.y * 7.0 + seed), cos(p.x * 7.0 - seed)) * 0.004 * mask;
                    half3 sceneBlur = SampleRefractedScene(screenUV + mistOff, _BlurSpread * 2.2);
                    half3 misty = lerp(sceneBlur, half3(0.86, 0.95, 1.0), 0.16h);
                    return half4(misty, mask * masterAlpha);
                }

                // MODE 2: Glistening wet sliding rivulet trail left behind heavy falling beads
                if (mode > 0.35)
                {
                    // Tapered vertical water trail: thin at top (evaporating tail), rounder near bottom
                    float yNorm = IN.uv.y; // 0 bottom .. 1 top
                    float halfW = lerp(0.55, 0.14, yNorm);
                    float wiggle = 0.09 * sin(yNorm * 9.0 + seed);
                    float dx = (p.x - wiggle) / max(halfW, 0.05);
                    float endFade = smoothstep(0.0, 0.18, yNorm) * smoothstep(1.0, 0.65, yNorm);
                    float radial = abs(dx);
                    if (radial >= 1.0 || endFade <= 0.01) discard;

                    float mask = (1.0 - smoothstep(0.55, 1.0, radial)) * endFade;
                    float edge = smoothstep(0.45, 0.88, radial) * (1.0 - smoothstep(0.88, 1.0, radial));
                    float2 refrUV = screenUV - float2(dx * 0.0055 * refrScale, 0.002 * refrScale);
                    half3 bg = SampleRefractedScene(refrUV, _BlurSpread * 0.7);
                    // Subtle glossy edge highlight along wet streak
                    half3 col = bg * 1.04h + half3(0.28, 0.42, 0.50) * edge * 0.45h;
                    return half4(col, mask * masterAlpha);
                }

                // MODE 1: Photorealistic 3D Refracting Optical Water Bead on Camera Lens
                // Organic non-circular surface-tension silhouette + slight teardrop taper toward top
                float2 q = p;
                if (q.y > 0.0)
                    q.x *= 1.0 + q.y * 0.18;

                float ang = atan2(q.y, q.x);
                float wobble = 1.0
                    + 0.075 * sin(2.0 * ang + seed)
                    + 0.045 * cos(3.0 * ang - seed * 1.35)
                    + 0.022 * sin(5.0 * ang + seed * 0.8);

                float r = length(q) / (wobble * 0.86);
                if (r >= 1.04) discard;

                float outerMask = 1.0 - smoothstep(0.86, 1.02, r);
                if (outerMask <= 0.004) discard;

                // Physical 3D spherical-cap lens normal (curves strongly near meniscus edge)
                float2 nXY = q / max(wobble * 0.86, 0.01);
                float nz = sqrt(max(0.06, 1.0 - saturate(r * r)));
                float3 N = normalize(float3(nXY.x * 1.25, nXY.y * 1.25, nz));

                // Real lens refraction: bends & subtly inverts/magnifies the live ocean/sky behind the bead
                float refrAmt = _RefractStrength * refrScale * (0.45 + 0.55 * r);
                float2 baseOffset = -N.xy * refrAmt;
                float blur = _BlurSpread * (0.65 + 0.55 * refrScale);

                // Subtle photographic RGB chromatic dispersion at the curved water edge
                half rChan = SampleRefractedScene(screenUV + baseOffset * (1.0 + _ChromaticSplit * 18.0), blur).r;
                half gChan = SampleRefractedScene(screenUV + baseOffset, blur).g;
                half bChan = SampleRefractedScene(screenUV + baseOffset * (1.0 - _ChromaticSplit * 18.0), blur).b;
                half3 refracted = half3(rChan, gChan, bChan) * _WaterTint.rgb;

                // Physical directional light from upper-left Persian Gulf sun
                float3 sunDir = normalize(float3(-0.55, 0.68, 0.48));
                float3 viewDir = float3(0.0, 0.0, 1.0);
                float3 halfVec = normalize(sunDir + viewDir);

                // 1. Dark total-internal-reflection lower-right meniscus shadow (gives real glass thickness!)
                float rimBand = smoothstep(0.58, 0.94, r);
                float sunSide = dot(N.xy, float2(-0.62, 0.78)); // +1 upper-left, -1 lower-right
                float darkMeniscus = rimBand * saturate(-sunSide * 0.85 + 0.30);
                refracted *= (1.0h - (half)(darkMeniscus * 0.48));

                // 2. Focused lower-inner caustic crescent (sunlight refracted & concentrated at droplet base)
                float2 caustDelta = nXY - float2(0.16, -0.46);
                float caustic = exp(-dot(caustDelta, caustDelta) * 10.5) * (1.0 - rimBand * 0.45);
                refracted += half3(0.45, 0.62, 0.72) * (half)(caustic * 0.52);

                // 3. Crisp Fresnel sky reflection along outer water curve
                float fresnel = (1.0 - nz) * (1.0 - nz);
                refracted = lerp(refracted, half3(0.76, 0.92, 1.0), (half)(fresnel * 0.28));

                // 4. Razor-sharp primary sunlight specular pinpoint + soft secondary sky glint (WebGL2 pow-free)
                float ndh = saturate(dot(N, halfVec));
                float ndh2 = ndh * ndh;
                float ndh4 = ndh2 * ndh2;
                float ndh8 = ndh4 * ndh4;
                float ndh16 = ndh8 * ndh8;
                float specSharp = ndh16 * ndh16 * ndh16;
                float2 glint2Delta = nXY - float2(-0.34, 0.36);
                float glint2 = exp(-dot(glint2Delta, glint2Delta) * 44.0);
                refracted += half3(1.0, 1.0, 1.0) * (half)(specSharp * 0.95 + glint2 * 0.62);

                // Edge alpha blends cleanly into glass while center stays optically solid with live refracted scene
                float finalAlpha = outerMask * masterAlpha;
                return half4(refracted, (half)finalAlpha);
            }
            ENDHLSL
        }
    }
}
