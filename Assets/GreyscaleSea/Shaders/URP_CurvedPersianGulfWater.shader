Shader "EndlessInSea/URP Curved Persian Gulf Water"
{
    Properties
    {
        _WaveNormalA ("Wave Normal Map A (Normal)", 2D) = "bump" {}
        _WaveFoamTex ("Foam Lace & Height Map (R=Height, G=FoamLace, B=Micro)", 2D) = "gray" {}

        _DeepColor ("Deep Marine Trough Color", Color) = (0.015, 0.14, 0.27, 1)
        _MidColor ("Persian Gulf Sapphire-Teal", Color) = (0.04, 0.34, 0.50, 1)
        _SSSColor ("Subsurface Turquoise Glow", Color) = (0.11, 0.72, 0.76, 1)
        _SkyZenithColor ("Sky Reflection Zenith", Color) = (0.18, 0.48, 0.80, 1)
        _SkyHorizonColor ("Sky Reflection Horizon", Color) = (0.64, 0.84, 0.95, 1)
        _FoamColor ("Whitecap & Wake Foam Color", Color) = (0.95, 0.99, 1.0, 1)

        _TilingA ("Primary Swell Tiling", Float) = 0.036
        _TilingB ("Secondary Chop Tiling", Float) = 0.074
        _TilingDetail ("Micro Glitter Tiling", Float) = 0.175
        _NormalStrength ("Wave Normal Strength", Range(0.2, 2.5)) = 1.35
        _WaveSpeed ("Wave Animation Speed", Float) = 1.0

        _SpecularPower ("Sun Glitter Sharpness", Float) = 260.0
        _SpecularStrength ("Sun Glitter Intensity", Float) = 2.4
        _FoamCrestThreshold ("Whitecap Threshold", Range(0.5, 0.98)) = 0.74
        _FoamIntensity ("Whitecap Intensity", Range(0.0, 1.5)) = 0.55
        _CurvatureScale ("Curvature Scale", Range(0.0, 1.0)) = 1.0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }
        LOD 200

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            // Distance-baked spatial curve (synced 1:1 with URP_CurvedSeaLit.shader)
            float4 _WorldCurveGeo;
            float4 _WorldCurveShape;
            // Live vessel wake parameters: x = playerX, y = playerZ, z = speedNorm (0..1.8), w = halfBeam
            float4 _VesselWakeData;

            TEXTURE2D(_WaveNormalA);
            SAMPLER(sampler_WaveNormalA);
            TEXTURE2D(_WaveFoamTex);
            SAMPLER(sampler_WaveFoamTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _DeepColor;
                half4 _MidColor;
                half4 _SSSColor;
                half4 _SkyZenithColor;
                half4 _SkyHorizonColor;
                half4 _FoamColor;
                float _TilingA;
                float _TilingB;
                float _TilingDetail;
                float _NormalStrength;
                float _WaveSpeed;
                float _SpecularPower;
                float _SpecularStrength;
                float _FoamCrestThreshold;
                float _FoamIntensity;
                half _CurvatureScale;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 seaData    : TEXCOORD1; // xy = uncurved (x, sCoord), z = origWS.z
                float  waveCrest  : TEXCOORD2;
                float  fogFactor  : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float EvalSeaPathX(float s)
            {
                float u = (s - _WorldCurveShape.y) * _WorldCurveShape.z;
                if (u <= 0.0 || u >= 1.0)
                    return 0.0;

                float env = sin(3.14159265 * u);
                return _WorldCurveShape.x * (env * env) * sin(_WorldCurveShape.w * 3.14159265 * u);
            }

            float3 ApplyWorldCurve(float3 posWS, out float sCoord)
            {
                float dz = posWS.z - _WorldCurveGeo.w;
                sCoord = _WorldCurveGeo.x + dz;
                float pathX = EvalSeaPathX(sCoord);
                float deltaX = (pathX - _WorldCurveGeo.y) - _WorldCurveGeo.z * dz;
                posWS.x += deltaX * _CurvatureScale;
                return posWS;
            }

            float2 RotateUV(float2 uv, float c, float s)
            {
                return float2(uv.x * c - uv.y * s, uv.x * s + uv.y * c);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);

                float3 origWS = TransformObjectToWorld(IN.positionOS.xyz);
                float sCoord;
                float3 curvedWS = ApplyWorldCurve(origWS, sCoord);

                // Realistic multi-directional ocean swell displacement (fades cleanly toward horizon)
                float t = _Time.y * _WaveSpeed;
                float sw1 = sin(sCoord * 0.13 + origWS.x * 0.055 + t * 1.45);
                float sw2 = sin(sCoord * 0.24 - origWS.x * 0.165 + t * 1.95);
                float sw3 = sin(origWS.x * 0.21 + sCoord * 0.09 - t * 1.25);

                float rawSwell = sw1 * 0.17 + sw2 * 0.085 + sw3 * 0.055;
                float dzAhead = max(0.0, origWS.z - _WorldCurveGeo.w);
                float distAtten = saturate(1.0 - dzAhead / 260.0);
                curvedWS.y += rawSwell * distAtten;

                OUT.positionWS = curvedWS;
                OUT.seaData = float3(origWS.x, sCoord, origWS.z);
                OUT.waveCrest = saturate((sw1 * 0.55 + sw2 * 0.30 + sw3 * 0.15) * 0.5 + 0.5);
                OUT.positionCS = TransformWorldToHClip(curvedWS);
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            half3 DecodePackedNormal(float2 xy, float strength)
            {
                float2 nxy = (xy * 2.0 - 1.0) * strength;
                float nz = sqrt(saturate(1.0 - dot(nxy, nxy)));
                return normalize(half3(nxy.x, nz, nxy.y));
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);

                float2 seaPos = IN.seaData.xy; // (origX, sCoord) — 100% locked to world travel!
                float t = _Time.y * _WaveSpeed;

                float viewDist = length(_WorldSpaceCameraPos - IN.positionWS);
                float nearDetail = saturate(1.0 - viewDist / 260.0);
                float farSmooth = saturate(1.0 - viewDist / 520.0);

                // Triple-layer non-repeating scrolling ocean UVs (rotated cross-wind for zero repetition!)
                float2 uvA = seaPos * _TilingA + float2(t * 0.018, t * 0.032);
                float2 uvB = RotateUV(seaPos * _TilingB, 0.80, 0.60) + float2(-t * 0.034, t * 0.048);
                float2 uvC = RotateUV(seaPos * _TilingDetail, 0.52, -0.85) + float2(t * 0.062, -t * 0.051);

                // Sample dual seamless wave normal maps + micro chop
                float4 nSampleA = SAMPLE_TEXTURE2D(_WaveNormalA, sampler_WaveNormalA, uvA);
                float4 nSampleB = SAMPLE_TEXTURE2D(_WaveNormalA, sampler_WaveNormalA, uvB);
                float4 nSampleC = SAMPLE_TEXTURE2D(_WaveNormalA, sampler_WaveNormalA, uvC);

                // Sample height & crisp cellular foam lace
                float4 fSampleA = SAMPLE_TEXTURE2D(_WaveFoamTex, sampler_WaveFoamTex, uvA * 1.15);
                float4 fSampleB = SAMPLE_TEXTURE2D(_WaveFoamTex, sampler_WaveFoamTex, uvB * 1.45);

                // Blend world-space wave normals (Y-up!) with distance-based anti-aliasing fade
                float strA = _NormalStrength * (0.45 + 0.55 * farSmooth);
                float strB = _NormalStrength * 0.72 * (0.25 + 0.75 * nearDetail);
                float strC = _NormalStrength * 0.42 * nearDetail;

                float2 nA = (nSampleA.rg * 2.0 - 1.0) * strA;
                float2 nB = (nSampleB.rg * 2.0 - 1.0) * strB;
                float2 nC = (nSampleC.rg * 2.0 - 1.0) * strC;

                float2 combinedXZ = nA + nB + nC;
                half3 N = normalize(half3(combinedXZ.x, 1.0h, combinedXZ.y));

                half3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));
                Light mainLight = GetMainLight();
                half3 L = normalize(mainLight.direction);
                half NdotL = saturate(dot(N, L));
                half NdotV = saturate(dot(N, V));

                // Combined organic wave height (vertex swell + dual texture height)
                float waveHeight = saturate(IN.waveCrest * 0.45 + fSampleA.r * 0.35 + fSampleB.r * 0.25);

                // 1. Base Persian Gulf water body color (deep marine navy troughs -> rich sapphire-teal slopes)
                half3 waterBody = lerp(_DeepColor.rgb, _MidColor.rgb, (half)smoothstep(0.18, 0.85, waveHeight));

                // 2. Luminous Turquoise Subsurface Scattering (sunlight shining through translucent wave crests!)
                half3 sssDir = normalize(L + N * 0.48h);
                half sssBack = pow(saturate(dot(V, -sssDir)), 2.8h);
                half sssCrest = saturate((half)waveHeight * 0.85h + (1.0h - NdotV) * 0.35h);
                half3 sssContribution = _SSSColor.rgb * (sssBack * 0.65h + (half)smoothstep(0.55, 0.95, waveHeight) * 0.38h) * sssCrest;

                // Lit water body with ambient sky hemisphere bounce
                half3 litBody = waterBody * (SampleSH(N) * 0.75h + mainLight.color * (0.38h + 0.62h * NdotL)) + sssContribution * mainLight.color;

                // 3. Physically plausible Schlick Fresnel reflecting sunlit Persian Gulf sky gradient
                half fresnel = 0.03h + 0.97h * pow(1.0h - NdotV, 4.2h);
                half3 R = reflect(-V, N);
                half skyGrad = saturate(R.y * 1.8h);
                half3 skyReflect = lerp(_SkyHorizonColor.rgb, _SkyZenithColor.rgb, skyGrad);
                half3 surfaceColor = lerp(litBody, skyReflect, saturate(fresnel * 0.88h));

                // 4. Crisp sparkling afternoon sun glints (sharp micro-facet glitter + warm broad sheen)
                half3 H = normalize(L + V);
                half NdotH = saturate(dot(N, H));
                half glitter = pow(NdotH, (half)_SpecularPower) * (half)_SpecularStrength;
                half broadSheen = pow(NdotH, 24.0h) * 0.18h;
                surfaceColor += mainLight.color * (glitter + broadSheen) * (0.45h + 0.55h * (half)farSmooth);

                // 5. Crisp organic whitecap seafoam lace on steep choppy wave peaks
                float slopeSteepness = saturate(length(combinedXZ) * 0.85);
                float foamLace = saturate(fSampleA.g * 0.65 + fSampleB.g * 0.55);
                float whitecap = smoothstep(_FoamCrestThreshold, 0.98, waveHeight * 0.68 + slopeSteepness * 0.42) * foamLace;
                whitecap *= _FoamIntensity * nearDetail;

                // 6. Live Kelvin V-Wake & Bow Spray right on the Persian Gulf water behind our vessel!
                float wakeFoam = 0.0;
                float wakeSpeed = _VesselWakeData.z;
                if (wakeSpeed > 0.05)
                {
                    float relX = abs(IN.seaData.x - _VesselWakeData.x);
                    float backDist = _VesselWakeData.y - IN.seaData.z; // positive behind boat
                    float halfBeam = max(0.65, _VesselWakeData.w);

                    // Bow-cut splash collar right around hull waterline
                    float hullZ = abs(IN.seaData.z - _VesselWakeData.y);
                    float bowCollar = saturate(1.0 - abs(relX - halfBeam * 1.05) / 0.85) * saturate(1.0 - hullZ / 2.2) * 0.72;

                    // Twin Kelvin V-wake arms + frothy turbulent stern prop-wash extending 26m aft
                    if (backDist > -1.2 && backDist < 28.0)
                    {
                        float dNorm = saturate((backDist + 1.2) / 29.2);
                        float fadeBack = pow(1.0 - dNorm, 1.45);
                        float armCenter = halfBeam * 0.78 + max(0.0, backDist) * 0.27;
                        float armWidth = 0.62 + max(0.0, backDist) * 0.10;
                        float vArm = exp(-pow((relX - armCenter) / armWidth, 2.0));

                        // Churning center jet/propeller wash
                        float propWash = exp(-pow(relX / (halfBeam * 0.85 + max(0.0, backDist) * 0.09), 2.0)) * 0.78;

                        // Animate wake foam racing rapidly astern with cellular foam lace texture
                        float2 wakeUV = float2(IN.seaData.x * 0.24, (IN.seaData.y) * 0.24);
                        float wakeLace = SAMPLE_TEXTURE2D(_WaveFoamTex, sampler_WaveFoamTex, wakeUV).g;
                        float wakeLace2 = SAMPLE_TEXTURE2D(_WaveFoamTex, sampler_WaveFoamTex, wakeUV * 2.1 + float2(0.3, -t * 0.4)).g;
                        float froth = saturate(wakeLace * 0.75 + wakeLace2 * 0.65);

                        float rawWake = saturate(vArm * 1.15 + propWash) * fadeBack * saturate(wakeSpeed);
                        wakeFoam = saturate(smoothstep(0.18, 0.72, rawWake * (0.52 + 0.85 * froth)));
                    }

                    wakeFoam = saturate(max(wakeFoam, bowCollar * saturate(wakeSpeed) * (0.45 + 0.75 * foamLace)));
                }

                float totalFoam = saturate(whitecap + wakeFoam * 0.92);
                half3 foamLit = _FoamColor.rgb * (SampleSH(half3(0, 1, 0)) * 0.55h + mainLight.color * 0.65h);
                surfaceColor = lerp(surfaceColor, foamLit, (half)totalFoam);

                surfaceColor = MixFog(surfaceColor, IN.fogFactor);
                return half4(surfaceColor, 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 _WorldCurveGeo;
            float4 _WorldCurveShape;

            CBUFFER_START(UnityPerMaterial)
                half4 _DeepColor;
                half4 _MidColor;
                half4 _SSSColor;
                half4 _SkyZenithColor;
                half4 _SkyHorizonColor;
                half4 _FoamColor;
                float _TilingA;
                float _TilingB;
                float _TilingDetail;
                float _NormalStrength;
                float _WaveSpeed;
                float _SpecularPower;
                float _SpecularStrength;
                float _FoamCrestThreshold;
                float _FoamIntensity;
                half _CurvatureScale;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            float EvalSeaPathX(float s)
            {
                float u = (s - _WorldCurveShape.y) * _WorldCurveShape.z;
                if (u <= 0.0 || u >= 1.0)
                    return 0.0;

                float env = sin(3.14159265 * u);
                return _WorldCurveShape.x * (env * env) * sin(_WorldCurveShape.w * 3.14159265 * u);
            }

            Varyings DepthVert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);

                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float dz = posWS.z - _WorldCurveGeo.w;
                float sCoord = _WorldCurveGeo.x + dz;
                float pathX = EvalSeaPathX(sCoord);
                float deltaX = (pathX - _WorldCurveGeo.y) - _WorldCurveGeo.z * dz;
                posWS.x += deltaX * _CurvatureScale;

                OUT.positionCS = TransformWorldToHClip(posWS);
                return OUT;
            }

            half4 DepthFrag(Varyings IN) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
