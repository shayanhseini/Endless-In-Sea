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

            // WebGL 60 FPS Optimization: zero-copy Fresnel optical glass water droplets!
            // Eliminates the expensive fullscreen _CameraOpaqueTexture copy-color pass on WebGL2 every frame
            // while preserving crisp sunlit specular beads, caustic crescents, and wet lens streaks.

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
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                OUT.color = IN.color;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half masterAlpha = IN.color.a;
                if (masterAlpha <= 0.004h)
                    discard;

                float seed = IN.color.r * 6.28318;
                float mode = IN.color.b;
                float2 p = IN.uv * 2.0 - 1.0;

                // MODE 3: Fleeting translucent sea-spray mist film
                if (mode > 0.75)
                {
                    float r2 = dot(p, p);
                    if (r2 >= 1.0) discard;
                    float falloff = (1.0 - r2) * (1.0 - r2);
                    float wisp = 0.75 + 0.25 * sin(p.x * 5.0 + seed) * cos(p.y * 4.5 - seed * 0.7);
                    half a = (half)(saturate(falloff * wisp) * 0.22) * masterAlpha;
                    return half4(0.88h, 0.96h, 1.0h, a);
                }

                // MODE 2: Glistening wet sliding rivulet streak
                if (mode > 0.35)
                {
                    float yNorm = IN.uv.y;
                    float halfW = lerp(0.55, 0.14, yNorm);
                    float wiggle = 0.09 * sin(yNorm * 9.0 + seed);
                    float dx = (p.x - wiggle) / max(halfW, 0.05);
                    float endFade = smoothstep(0.0, 0.18, yNorm) * smoothstep(1.0, 0.65, yNorm);
                    float radial = abs(dx);
                    if (radial >= 1.0 || endFade <= 0.01) discard;

                    float edge = smoothstep(0.42, 0.88, radial) * (1.0 - smoothstep(0.88, 1.0, radial));
                    half3 col = half3(0.85h, 0.96h, 1.0h);
                    half a = (half)(edge * endFade * 0.38 + (1.0 - radial) * endFade * 0.07) * masterAlpha;
                    return half4(col, a);
                }

                // MODE 1: Crisp sunlit glass-specular optical water droplet bead
                float2 q = p;
                if (q.y > 0.0)
                    q.x *= 1.0 + q.y * 0.18;

                float ang = atan2(q.y, q.x);
                float wobble = 1.0 + 0.07 * sin(2.0 * ang + seed) + 0.04 * cos(3.0 * ang - seed * 1.3);
                float r = length(q) / (wobble * 0.86);
                if (r >= 1.03) discard;

                float outerMask = 1.0 - smoothstep(0.85, 1.01, r);
                if (outerMask <= 0.004) discard;

                float2 nXY = q / max(wobble * 0.86, 0.01);
                float nz = sqrt(max(0.06, 1.0 - saturate(r * r)));
                float3 N = normalize(float3(nXY.x * 1.25, nXY.y * 1.25, nz));

                float3 sunDir = normalize(float3(-0.55, 0.68, 0.48));
                float3 halfVec = normalize(sunDir + float3(0.0, 0.0, 1.0));

                float rimBand = smoothstep(0.56, 0.95, r);
                float sunSide = dot(N.xy, float2(-0.62, 0.78));
                float darkMeniscus = rimBand * saturate(-sunSide * 0.85 + 0.28);

                float2 caustDelta = nXY - float2(0.16, -0.46);
                float caustic = exp(-dot(caustDelta, caustDelta) * 10.5) * (1.0 - rimBand * 0.40);

                float fresnel = (1.0 - nz) * (1.0 - nz);
                float ndh = saturate(dot(N, halfVec));
                float ndh2 = ndh * ndh;
                float ndh4 = ndh2 * ndh2;
                float ndh8 = ndh4 * ndh4;
                float ndh16 = ndh8 * ndh8;
                float specSharp = ndh16 * ndh16 * ndh16;
                float2 glint2Delta = nXY - float2(-0.34, 0.36);
                float glint2 = exp(-dot(glint2Delta, glint2Delta) * 42.0);

                half3 baseGlass = lerp(half3(0.72h, 0.90h, 0.98h), half3(0.10h, 0.24h, 0.34h), (half)darkMeniscus);
                half3 col = baseGlass * _WaterTint.rgb
                          + half3(0.50h, 0.80h, 0.95h) * (half)(caustic * 0.58 + fresnel * 0.32)
                          + half3(1.0h, 1.0h, 1.0h) * (half)(specSharp * 1.05 + glint2 * 0.68);

                float alphaVal = saturate(fresnel * 0.42 + darkMeniscus * 0.32 + caustic * 0.36 + specSharp * 0.92 + glint2 * 0.65 + 0.07);
                return half4(col, (half)(alphaVal * outerMask) * masterAlpha);
            }
            ENDHLSL
        }
    }
}
