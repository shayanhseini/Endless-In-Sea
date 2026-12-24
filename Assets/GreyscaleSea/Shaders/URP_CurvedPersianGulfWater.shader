Shader "EndlessInSea/URP Curved Persian Gulf Water"
{
    Properties
    {
        _WaveNormalA ("Wave Normal Map A (Normal)", 2D) = "bump" {}
        _WaveFoamTex ("Foam Lace & Height Map (R=Height, G=FoamLace, B=Micro)", 2D) = "gray" {}
        _StormCloudsFallback ("Storm Clouds Reflection Fallback", 2D) = "gray" {}

        _DeepColor ("Deep Marine Trough Color", Color) = (0.015, 0.14, 0.27, 1)
        _MidColor ("Persian Gulf Sapphire-Teal", Color) = (0.04, 0.34, 0.50, 1)
        _SSSColor ("Subsurface Turquoise Glow", Color) = (0.10, 0.72, 0.76, 1)
        _SkyZenithColor ("Sky Reflection Zenith", Color) = (0.26, 0.54, 0.84, 1)
        _SkyHorizonColor ("Sky Reflection Horizon", Color) = (0.76, 0.84, 0.92, 1)
        _FoamColor ("Whitecap & Wake Foam Color", Color) = (0.95, 0.99, 1.0, 1)

        _TilingA ("Primary Swell Tiling", Float) = 0.036
        _TilingB ("Secondary Chop Tiling", Float) = 0.074
        _TilingDetail ("Micro Glitter Tiling", Float) = 0.175
        _NormalStrength ("Wave Normal Strength", Range(0.2, 2.5)) = 1.15
        _WaveSpeed ("Wave Animation Speed", Float) = 1.0

        _SpecularPower ("Sun Glitter Sharpness", Float) = 260.0
        _SpecularStrength ("Sun Glitter Intensity", Float) = 2.4
        _FoamCrestThreshold ("Whitecap Threshold", Range(0.5, 0.98)) = 0.74
        _FoamIntensity ("Whitecap Intensity", Range(0.0, 1.5)) = 0.55
        _CurvatureScale ("Curvature Scale", Range(0.0, 1.0)) = 1.0
        _WaveSwellScale ("Vertex Swell Scale", Range(0.0, 1.0)) = 1.0
        _WakeEnabled ("Vessel Wake Enabled", Range(0.0, 1.0)) = 1.0

        _LaneHaloEnabled ("Sea-Lane Halo Enabled", Range(0.0, 1.0)) = 1.0
        _LaneHalfWidth ("Sea-Lane Half Width (m)", Float) = 11.4
        [HDR] _LaneHaloColor ("Sea-Lane Halo Color", Color) = (0.14, 0.92, 1.0, 1.0)
        [HDR] _LaneWarnColor ("Sea-Lane Proximity Color", Color) = (1.0, 0.78, 0.22, 1.0)
        _LaneHaloIntensity ("Sea-Lane Halo Intensity", Range(0.0, 2.5)) = 1.15
        [NoScaleOffset] _SkyCube ("Sky Reflection Cubemap", Cube) = "" {}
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
            #pragma shader_feature_local _SKYCUBE

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            float4 _WorldCurveGeo;
            float4 _WorldCurveShape;
            float4 _VesselWakeData;
            float4 _VesselWakeStyle;

            // Global Storm-Run Uniforms (NO lightning, NO lighthouse!)
            float  _StormMode;
            float  _StormTime;
            float4 _StormHazeColor;   // Already Linear via Shader.SetGlobalColor!
            float3 _StormLanternPos;
            float  _StormRainStrength;
            float  _StormFogDensity;

            TEXTURE2D(_WaveNormalA);
            SAMPLER(sampler_WaveNormalA);
            TEXTURE2D(_WaveFoamTex);
            SAMPLER(sampler_WaveFoamTex);
            TEXTURE2D(_StormCloudsTex);
            SAMPLER(sampler_StormCloudsTex);
            TEXTURE2D(_StormCloudsFallback);
            SAMPLER(sampler_StormCloudsFallback);
            #ifdef _SKYCUBE
            TEXTURECUBE(_SkyCube);
            SAMPLER(sampler_SkyCube);
            #endif

            CBUFFER_START(UnityPerMaterial)
                half4 _DeepColor;
                half4 _MidColor;
                half4 _SSSColor;
                half4 _SkyZenithColor;
                half4 _SkyHorizonColor;
                half4 _FoamColor;
                half4 _LaneHaloColor;
                half4 _LaneWarnColor;
                float _TilingA;
                float _TilingB;
                float _TilingDetail;
                float _NormalStrength;
                float _WaveSpeed;
                float _SpecularPower;
                float _SpecularStrength;
                float _FoamCrestThreshold;
                float _FoamIntensity;
                float _LaneHalfWidth;
                float _LaneHaloIntensity;
                half _CurvatureScale;
                half _WaveSwellScale;
                half _WakeEnabled;
                half _LaneHaloEnabled;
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
                float4 waveInfo   : TEXCOORD2; // x = crestNorm (0..1), y = displacedY, zw = analytical swell slope (dH/dx, dH/dz)
                float  fogFactor  : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float3 StormSrgbToLinear(float3 c)
            {
                float3 s = max(c, 0.0);
                return s * (s * (s * 0.305306011 + 0.682171111) + 0.012522878);
            }

            float EvalSeaPathX(float s)
            {
                float u = (s - _WorldCurveShape.y) * _WorldCurveShape.z;
                if (u <= 0.0 || u >= 1.0)
                    return 0.0;

                float env = smoothstep(0.0, 0.10, u) * (1.0 - smoothstep(0.86, 1.0, u));
                return _WorldCurveShape.x * env * sin(_WorldCurveShape.w * 3.14159265 * u);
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

            // 5-band sharpened-crest ocean swell synced 1:1 with SeaWaveField.cs (_Time.y * _WaveSpeed)
            // Returns float3(height, dH/dx, dH/dz)
            float3 EvalStormSwell(float2 p, float t)
            {
                float3 w = float3(0.0, 0.0, 0.0);

                // Wave 1: Primary diagonal roller (L=49m)
                {
                    float2 k = float2(0.0391, 0.1221);
                    float a = dot(k, p) - 1.121 * t + 0.58;
                    float s = cos(a);
                    w += 0.24 * float3(s + 0.14 * (2.0 * s * s - 1.0), -sin(a) * (1.0 + 0.56 * s) * k);
                }
                // Wave 2: Opposing cross-swell (L=33m)
                {
                    float2 k = float2(-0.0896, 0.1679);
                    float a = dot(k, p) - 1.366 * t + 1.32;
                    float s = cos(a);
                    w += 0.145 * float3(s + 0.14 * (2.0 * s * s - 1.0), -sin(a) * (1.0 + 0.56 * s) * k);
                }
                // Wave 3: Long ocean swell (L=70m)
                {
                    float2 k = float2(0.0564, 0.0697);
                    float a = dot(k, p) - 0.938 * t - 0.67;
                    float s = cos(a);
                    w += 0.125 * float3(s + 0.14 * (2.0 * s * s - 1.0), -sin(a) * (1.0 + 0.56 * s) * k);
                }
                // Wave 4: Steep wind wave (L=23m)
                {
                    float2 k = float2(-0.0408, 0.2701);
                    float a = dot(k, p) - 1.637 * t + 1.17;
                    float s = cos(a);
                    w += 0.085 * float3(s + 0.14 * (2.0 * s * s - 1.0), -sin(a) * (1.0 + 0.56 * s) * k);
                }
                // Wave 5: Oblique short wind chop (L=15m)
                {
                    float2 k = float2(0.327, 0.261);
                    float a = dot(k, p) - 2.027 * t - 0.56;
                    float s = cos(a);
                    w += 0.048 * float3(s + 0.14 * (2.0 * s * s - 1.0), -sin(a) * (1.0 + 0.56 * s) * k);
                }

                return w;
            }

            // Live animated Storm-Run sky reflection (exact sRGB match to URP_StormRunSky.shader — NO lightning!)
            float3 EvalStormSkySrgb(float3 d, float t)
            {
                float az = atan2(d.x, max(abs(d.z), 0.0001) * (d.z >= 0.0 ? 1.0 : -1.0)) * 0.159155;
                float h = max(0.0, d.y);
                float2 uv = float2(0.713 + az + t * 0.0022, 0.505 + asin(min(0.999, h)) * 0.41);
                float low = SAMPLE_TEXTURE2D_LOD(_StormCloudsFallback, sampler_StormCloudsFallback, uv * float2(1.0, 1.16) - float2(t * 0.0036, 0.06), 1.5).g;
                float cloud = SAMPLE_TEXTURE2D_LOD(_StormCloudsFallback, sampler_StormCloudsFallback, uv + float2(low - 0.5, low - 0.5) * 0.043, 1.5).g;
                float n = smoothstep(0.285, 0.81, cloud * 0.74 + low * 0.26);
                float fall = exp(-h * 6.5);

                return float3(0.032, 0.059, 0.108)
                     + float3(0.190, 0.238, 0.290) * n
                     + float3(0.210, 0.269, 0.310) * fall * (1.0 - 0.76 * n);
            }

            float EvalRainDrops(float2 p, float t)
            {
                float2 i = floor(p);
                float2 u = frac(p) - 0.5;
                float3 r = SAMPLE_TEXTURE2D(_WaveFoamTex, sampler_WaveFoamTex, (i + 0.5) * 0.00390625).rgb;
                float rt = frac(t * 1.93 + r.x);
                float len = length((u + (r.yz - 0.5) * 0.39) * float2(1.3, 1.1));
                return exp(-abs(len - rt * 0.22) * 34.0) * (1.0 - rt) * step(0.58, r.y);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);

                float3 origWS = TransformObjectToWorld(IN.positionOS.xyz);
                float sCoord;
                float3 curvedWS = ApplyWorldCurve(origWS, sCoord);

                float dzAhead = max(0.0, origWS.z - _WorldCurveGeo.w);
                float distAtten = saturate(1.0 - dzAhead / 340.0);

                // Always use _Time.y * _WaveSpeed so rendered 3D swells match SeaWaveField.cs & DepthOnly 1:1!
                float swellTime = _Time.y * _WaveSpeed;
                float3 sw = EvalStormSwell(float2(origWS.x, sCoord), swellTime);
                float displacedY = sw.x * distAtten * _WaveSwellScale;
                float2 swellSlope = sw.yz * distAtten * _WaveSwellScale;
                float crestNorm = saturate((sw.x / 0.58) * 0.5 + 0.5);

                curvedWS.y += displacedY;

                OUT.positionWS = curvedWS;
                OUT.seaData = float3(origWS.x, sCoord, origWS.z);
                OUT.waveInfo = float4(crestNorm, displacedY, swellSlope.x, swellSlope.y);
                OUT.positionCS = TransformWorldToHClip(curvedWS);
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);

                bool stormOn = (_StormMode > 0.5);
                float2 seaPos = IN.seaData.xy;
                float t = stormOn ? _StormTime : (_Time.y * _WaveSpeed);

                float3 viewDelta = IN.positionWS - _WorldSpaceCameraPos;
                float viewDist = length(viewDelta);
                half3 V = (half3)(-viewDelta / max(viewDist, 0.0001));
                float nearDetail = saturate(1.0 - viewDist / 340.0);
                float farSmooth = saturate(1.0 - viewDist / 1200.0);

                float2 uvA = seaPos * _TilingA + float2(t * 0.022, t * 0.038);
                float2 uvB = RotateUV(seaPos * _TilingB, 0.80, 0.60) + float2(-t * 0.038, t * 0.054);

                float4 nSampleA = SAMPLE_TEXTURE2D(_WaveNormalA, sampler_WaveNormalA, uvA);
                float4 nSampleB = SAMPLE_TEXTURE2D(_WaveNormalA, sampler_WaveNormalA, uvB);
                float4 fSampleA = SAMPLE_TEXTURE2D(_WaveFoamTex, sampler_WaveFoamTex, uvA * 1.15);

                float strA = _NormalStrength * (0.45 + 0.55 * farSmooth);
                float strB = _NormalStrength * 0.68 * (0.25 + 0.75 * nearDetail);
                float2 combinedXZ = (nSampleA.rg * 2.0 - 1.0) * strA + (nSampleB.rg * 2.0 - 1.0) * strB;

                if (stormOn)
                {
                    combinedXZ += IN.waveInfo.zw * 0.90;
                }

                float fSampleB_r = fSampleA.r;
                float fSampleB_g = fSampleA.g;
                if (nearDetail > 0.02)
                {
                    float2 uvC = RotateUV(seaPos * _TilingDetail, 0.52, -0.85) + float2(t * 0.068, -t * 0.056);
                    float4 nSampleC = SAMPLE_TEXTURE2D(_WaveNormalA, sampler_WaveNormalA, uvC);
                    float4 fSampleB = SAMPLE_TEXTURE2D(_WaveFoamTex, sampler_WaveFoamTex, uvB * 1.45);
                    combinedXZ += (nSampleC.rg * 2.0 - 1.0) * (_NormalStrength * 0.36 * nearDetail);
                    fSampleB_r = fSampleB.r;
                    fSampleB_g = fSampleB.g;
                }

                half3 N = normalize(half3(-combinedXZ.x, 1.0h, -combinedXZ.y));
                half NdotV = saturate(dot(N, V));
                half3 R = reflect(-V, N);
                half3 Rsky = normalize(half3(R.x, abs(R.y) + 0.025h, R.z));

                Light mainLight = GetMainLight();
                half3 L = normalize(mainLight.direction);
                half NdotL = saturate(dot(N, L));

                float waveHeight = saturate(IN.waveInfo.x * 0.52 + fSampleA.r * 0.30 + fSampleB_r * 0.24);
                float foamLace = saturate(fSampleA.g * 0.65 + fSampleB_g * 0.55);

                // Physically Distinct Aft Stern Wakes (NO dark rectangular contact box!)
                float wakeFoam = 0.0;
                float wakeTurquoise = 0.0;
                float wakeSpeed = _VesselWakeData.z * _WakeEnabled;
                float wakeRelZ = _VesselWakeData.y - IN.seaData.z;
                if (wakeSpeed > 0.05 && abs(IN.seaData.x - _VesselWakeData.x) < 12.5 && wakeRelZ > -2.5 && wakeRelZ < 38.0)
                {
                    float isUsv = _VesselWakeStyle.x;
                    float steerDrift = _VesselWakeStyle.y;
                    float sternOffset = max(1.6, _VesselWakeStyle.z);
                    float slamBoost = _VesselWakeStyle.w;
                    float halfBeam = max(0.65, _VesselWakeData.w);

                    float aftDist = (_VesselWakeData.y - sternOffset) - IN.seaData.z;

                    float hullRelX = abs(IN.seaData.x - _VesselWakeData.x);
                    float hullMidZ = IN.seaData.z - (_VesselWakeData.y - 0.65);
                    float chineMask = saturate(1.0 - abs(hullRelX - (halfBeam * 1.15 + 0.18)) / 0.52)
                                    * saturate(1.0 - abs(hullMidZ) / 1.55);
                    float chineStrength = lerp(0.58 + abs(steerDrift) * 0.42 + slamBoost * 0.45, 0.22 + slamBoost * 0.20, isUsv);
                    float chineFoam = chineMask * chineStrength * saturate(wakeSpeed) * (0.35 + 0.65 * foamLace);

                    if (aftDist > -0.35 && aftDist < 34.0)
                    {
                        float dPos = max(0.0, aftDist);
                        float sternOnset = smoothstep(-0.35, 0.85, aftDist);
                        float driftCurve = steerDrift * pow(saturate(dPos / 18.0), 1.30) * lerp(2.55, 1.35, isUsv);
                        float relX = abs(IN.seaData.x - (_VesselWakeData.x - driftCurve));

                        float2 wakeUV = float2((IN.seaData.x - _VesselWakeData.x) * 0.34, IN.seaData.y * 0.28 - t * 0.85);
                        float lace1 = SAMPLE_TEXTURE2D(_WaveFoamTex, sampler_WaveFoamTex, wakeUV).g;
                        float lace2 = SAMPLE_TEXTURE2D(_WaveFoamTex, sampler_WaveFoamTex, wakeUV * 2.35 + float2(0.41, -t * 0.55)).g;
                        float organicFroth = saturate(lace1 * 0.68 + lace2 * 0.62);

                        float sbFade = pow(saturate(1.0 - dPos / 30.0), 1.55);
                        float sbArmCenter = halfBeam * 0.68 + dPos * 0.245;
                        float sbArmWidth = 0.36 + dPos * 0.088;
                        float sbArmNorm = (relX - sbArmCenter) / sbArmWidth;
                        float sbVArm = exp(-(sbArmNorm * sbArmNorm));
                        float jL = (relX - 0.36) / (0.28 + dPos * 0.045);
                        float jR = (relX + 0.36) / (0.28 + dPos * 0.045);
                        float sbTwinJet = (exp(-(jL * jL)) + exp(-(jR * jR))) * exp(-dPos * 0.14);
                        float sbInterior = smoothstep(sbArmCenter + 0.3, sbArmCenter * 0.35, relX) * exp(-dPos * 0.065);
                        float sbFoam = (sbVArm * (0.48 + 0.62 * organicFroth) + sbTwinJet * (0.42 + 0.55 * organicFroth)
                                     + sbInterior * organicFroth * 0.22) * sbFade * (0.85 + slamBoost * 0.28);

                        float usvFade = pow(saturate(1.0 - dPos / 26.0), 1.35);
                        float usvJetNorm = relX / (0.28 + dPos * 0.048);
                        float usvJet = exp(-(usvJetNorm * usvJetNorm)) * (0.62 + 0.52 * organicFroth) * exp(-dPos * 0.055);
                        float usvArmCenter = halfBeam * 0.50 + dPos * 0.125;
                        float usvArmNorm = (relX - usvArmCenter) / (0.24 + dPos * 0.045);
                        float usvVArm = exp(-(usvArmNorm * usvArmNorm)) * (0.34 + 0.42 * organicFroth);
                        float usvInterior = smoothstep(usvArmCenter + 0.2, 0.0, relX) * exp(-dPos * 0.085) * 0.65;
                        float usvFoam = (usvJet + usvVArm) * usvFade;

                        float rawFoam = lerp(sbFoam, usvFoam, isUsv) * sternOnset * saturate(wakeSpeed);
                        wakeTurquoise = lerp(sbInterior, usvInterior, isUsv) * sternOnset * saturate(wakeSpeed) * 0.48;
                        wakeFoam = saturate(rawFoam * 0.82);
                    }

                    wakeFoam = saturate(max(wakeFoam, chineFoam * 0.55));
                }

                half3 surfaceColor;

                if (stormOn)
                {
                    // =========================================================================
                    // EXACT LINEAR-SPACE STORM-RUN OCEAN (faithful to 2334079 / hero.jpg,
                    // with NO lighthouse, NO lightning, NO dark box & clean lacy whitecaps!)
                    // =========================================================================
                    float omv = 1.0 - (float)NdotV;
                    float omv2 = omv * omv;
                    float fres = 0.032 + 0.95 * (omv2 * omv2 * sqrt(max(omv, 0.0001)));

                    float high = saturate(smoothstep(-0.34, 0.46, IN.waveInfo.y) * 0.62 + waveHeight * 0.44);
                    float shade = 0.58 + 0.42 * high;

                    // 1. Deep dark storm-teal troughs + glowing emerald-teal subsurface wave crests
                    float3 deepSrgb = float3(0.015, 0.068, 0.094) * (0.66 + high * 1.12);
                    deepSrgb += float3(0.022, 0.128, 0.135) * (high * high) * (1.0 - fres) * 0.54;

                    // 2. Live animated storm cloud sky reflection
                    float3 reflSrgb = EvalStormSkySrgb((float3)Rsky, t);
                    float3 waterSrgb = lerp(deepSrgb, reflSrgb * shade, saturate(0.16 + fres * 0.78));

                    // 3. Multi-scale Storm-Run lacy whitecap foam + wind-sheared foam streaks (fine cellular breakup, zero blotches!)
                    float2 drift = float2(0.055, 0.123) * t;
                    float nMacro = SAMPLE_TEXTURE2D(_WaveFoamTex, sampler_WaveFoamTex, (seaPos - drift) * 0.055).r;
                    float bubble = SAMPLE_TEXTURE2D(_WaveFoamTex, sampler_WaveFoamTex, (seaPos - drift * 2.0) * 0.19 + nMacro * 0.082).g;
                    float lace = SAMPLE_TEXTURE2D(_WaveFoamTex, sampler_WaveFoamTex, seaPos * 0.42 - drift * 0.7).g;
                    float streak = SAMPLE_TEXTURE2D(_WaveFoamTex, sampler_WaveFoamTex, float2(seaPos.x - 0.39 * seaPos.y, seaPos.y - t * 1.4) * float2(0.12, 0.018) + nMacro * 0.09).r;

                    float slopeSteep = saturate(length(combinedXZ) * 0.58);
                    float stormFoam = saturate((slopeSteep - 0.54) * 1.85 + (high - 0.68) * 1.05);
                    stormFoam *= smoothstep(0.24, 0.72, nMacro * 0.55 + bubble * 0.65);
                    float breaker = smoothstep(0.68, 0.96, high + (nMacro - 0.5) * 0.35) * smoothstep(0.36, 0.72, bubble * lace * 1.55);
                    stormFoam = max(stormFoam, breaker * 0.80);
                    stormFoam = saturate(stormFoam + (streak - 0.56) * 0.38 * smoothstep(0.42, 0.82, high) + (bubble - 0.52) * 0.22 + (lace - 0.52) * 0.20);
                    stormFoam = stormFoam * smoothstep(0.16, 0.54, stormFoam) * (0.38 + 0.62 * nearDetail);

                    // Aerated turquoise wake wash + Storm-Run lacy sea-foam
                    waterSrgb = lerp(waterSrgb, float3(0.06, 0.24, 0.28) * 0.78, wakeTurquoise * 0.82);
                    float totalFoam = saturate(stormFoam * 0.80 + wakeFoam * 0.88);
                    float3 milkSrgb = float3(0.54, 0.66, 0.74) * 0.68 * (0.64 + 0.56 * lace) * (0.74 + 0.28 * high);
                    waterSrgb = lerp(waterSrgb, milkSrgb, totalFoam);

                    // Raindrop surface ripple glints near camera
                    if (nearDetail > 0.35 && _StormRainStrength > 0.05)
                    {
                        float rainRipples = EvalRainDrops(seaPos * 1.85, t) * saturate((nearDetail - 0.35) * 1.8) * _StormRainStrength;
                        waterSrgb += float3(0.11, 0.16, 0.19) * rainRipples;
                    }

                    // Convert balanced Storm-Run surface cleanly into Unity Linear space!
                    float3 colLin = StormSrgbToLinear(waterSrgb);

                    // 4. Subtle cool moonlight / cloud-break facet sparkle across choppy waves
                    half3 H = normalize(L + V);
                    float NdotH = saturate(dot(N, H));
                    float nh2 = NdotH * NdotH;
                    float nh4 = nh2 * nh2;
                    float nh8 = nh4 * nh4;
                    float nh16 = nh8 * nh8;
                    float nh64 = (nh16 * nh16) * (nh16 * nh16);
                    colLin += (float3)mainLight.color * (nh64 * nh64 * 0.45 + nh16 * nh8 * 0.04) * (0.45 + 0.55 * farSmooth);

                    // 5. Warm Golden Vessel Stern Lantern Reflection dancing in the frothy wake!
                    if (_WakeEnabled > 0.5h)
                    {
                        float3 toLantern = _StormLanternPos - IN.positionWS;
                        float lDist2 = dot(toLantern, toLantern);
                        if (lDist2 < 360.0)
                        {
                            float3 lDir = toLantern * rsqrt(max(lDist2, 0.01));
                            float lDot = saturate(dot(lDir, (float3)R));
                            float l2 = lDot * lDot;
                            float l8 = (l2 * l2) * (l2 * l2);
                            float l32 = (l8 * l8) * (l8 * l8);
                            float lanternGlow = (0.10 + l32 * l8 * 2.8 + totalFoam * 0.30) / (1.0 + lDist2 * 0.095);
                            colLin += float3(1.25, 0.38, 0.06) * lanternGlow;
                        }
                    }

                    surfaceColor = (half3)colLin;
                }
                else
                {
                    // Classic sunlit Persian Gulf water fallback
                    half3 waterBody = lerp(_DeepColor.rgb, _MidColor.rgb, (half)smoothstep(0.18, 0.85, waveHeight));
                    half3 sssDir = normalize(L + N * 0.48h);
                    half sssDot = saturate(dot(V, -sssDir));
                    half sssBack = sssDot * sssDot * sssDot;
                    half sssCrest = saturate((half)waveHeight * 0.85h + (1.0h - NdotV) * 0.35h);
                    half3 sssContribution = _SSSColor.rgb * (sssBack * 0.65h + (half)smoothstep(0.55, 0.95, waveHeight) * 0.38h) * sssCrest;
                    half3 litBody = waterBody * (SampleSH(N) * 0.75h + mainLight.color * (0.38h + 0.62h * NdotL)) + sssContribution * mainLight.color;

                    half omv = 1.0h - NdotV;
                    half omv2 = omv * omv;
                    half fresnel = 0.03h + 0.97h * (omv2 * omv2);
                    half skyGrad = saturate(Rsky.y * 1.8h);
                    half3 skyFallback = lerp(_SkyHorizonColor.rgb, _SkyZenithColor.rgb, skyGrad);
                    #ifdef _SKYCUBE
                    half3 skyEnv = SAMPLE_TEXTURECUBE_LOD(_SkyCube, sampler_SkyCube, Rsky, 1.35h).rgb * 1.15h;
                    half3 skyReflect = lerp(skyFallback, clamp(skyEnv, 0.25h, 2.0h), 0.72h);
                    #else
                    half3 skyReflect = skyFallback;
                    #endif
                    surfaceColor = lerp(litBody, skyReflect, saturate(fresnel * 0.85h));

                    half3 H = normalize(L + V);
                    float NdotH = saturate(dot(N, H));
                    float nh2 = NdotH * NdotH;
                    float nh4 = nh2 * nh2;
                    float nh8 = nh4 * nh4;
                    float nh16 = nh8 * nh8;
                    half broadSheen = (half)((nh16 * nh8) * 0.18);
                    float nh32 = nh16 * nh16;
                    float nh64 = nh32 * nh32;
                    float nh128 = nh64 * nh64;
                    half glitter = (half)((nh128 * nh128) * _SpecularStrength);
                    surfaceColor += mainLight.color * (glitter + broadSheen) * (0.45h + 0.55h * (half)farSmooth);

                    float whitecap = 0.0;
                    if (nearDetail > 0.02)
                    {
                        float slopeSteepness = saturate(length(combinedXZ) * 0.85);
                        whitecap = smoothstep(_FoamCrestThreshold, 0.98, waveHeight * 0.68 + slopeSteepness * 0.42) * foamLace * _FoamIntensity * nearDetail;
                    }
                    surfaceColor = lerp(surfaceColor, _SSSColor.rgb * (mainLight.color * 0.85h + 0.25h), (half)wakeTurquoise);
                    float totalFoam = saturate(whitecap + wakeFoam * 0.84);
                    half3 foamLit = _FoamColor.rgb * (SampleSH(half3(0, 1, 0)) * 0.55h + mainLight.color * 0.65h);
                    surfaceColor = lerp(surfaceColor, foamLit, (half)totalFoam);
                }

                // 7. Clean Luminous Shader Sea-Lane Corridor Halo (crisp against storm waves!)
                if (_LaneHaloEnabled > 0.5h)
                {
                    float laneX = IN.seaData.x;
                    float sPos = IN.seaData.y;
                    float dzRel = IN.seaData.z - _VesselWakeData.y;

                    float distNearFade = smoothstep(-16.0, 2.0, dzRel);
                    float distFarFade = smoothstep(320.0, 115.0, dzRel);
                    float bayOpenFade = smoothstep(790.0, 715.0, sPos);
                    float laneMask = distNearFade * distFarFade * bayOpenFade;

                    if (laneMask > 0.002)
                    {
                        float halfW = max(6.0, _LaneHalfWidth);
                        float distLeft = abs(laneX + halfW);
                        float distRight = abs(laneX - halfW);
                        float isRightEdge = step(distRight, distLeft);
                        float distToEdge = min(distLeft, distRight);

                        if (distToEdge < 6.8 || abs(laneX) < halfW + 0.5)
                        {
                            float playerX = _VesselWakeData.x;
                            float edgeSign = lerp(-1.0, 1.0, isRightEdge);
                            float playerProximity = saturate((playerX * edgeSign - (halfW - 4.4)) / 3.4);
                            float localProx = playerProximity * smoothstep(55.0, 6.0, abs(dzRel));

                            float softHalo = 0.0;
                            float crispCore = 0.0;
                            float innerEdgeLine = 0.0;
                            float flowWave = 1.0;
                            float dashPulse = 0.0;
                            float waveMod = 1.0;
                            if (distToEdge < 6.8)
                            {
                                float hNorm = distToEdge / 2.25;
                                float cNorm = distToEdge / 0.28;
                                float iNorm = (distToEdge - 0.65) / 0.16;
                                softHalo = exp(-(hNorm * hNorm));
                                crispCore = exp(-(cNorm * cNorm));
                                innerEdgeLine = exp(-(iNorm * iNorm)) * step(abs(laneX), halfW);
                                flowWave = 0.68 + 0.32 * sin(sPos * 0.38 - t * 6.2);
                                dashPulse = smoothstep(0.15, 0.88, sin(sPos * 0.55 - t * 7.8));
                                waveMod = 0.62 + 0.52 * waveHeight + 0.18 * foamLace;
                            }

                            float corridorFloor = smoothstep(halfW + 0.5, halfW - 3.5, abs(laneX)) * 0.016 * distFarFade;
                            float stormIntensityScale = stormOn ? 0.54 : 1.0;

                            half3 haloTint = lerp(_LaneHaloColor.rgb, _LaneWarnColor.rgb, (half)(localProx * 0.72));
                            half3 coreTint = lerp(half3(0.65h, 0.96h, 1.0h), _LaneWarnColor.rgb * 1.2h, (half)(localProx * 0.65));

                            float energy = (softHalo * 0.44 * flowWave * waveMod
                                          + crispCore * (0.72 + 0.35 * dashPulse)
                                          + innerEdgeLine * 0.32 * dashPulse)
                                         * _LaneHaloIntensity * stormIntensityScale * (1.0 + localProx * 0.55) * laneMask;

                            half3 laneEmission = haloTint * (half)(softHalo * 0.46 * flowWave * waveMod * _LaneHaloIntensity * stormIntensityScale * (1.0 + localProx * 0.55) * laneMask)
                                               + coreTint * (half)((crispCore * (0.72 + 0.34 * dashPulse) + innerEdgeLine * 0.32 * dashPulse) * _LaneHaloIntensity * stormIntensityScale * (1.0 + localProx * 0.50) * laneMask)
                                               + _LaneHaloColor.rgb * (half)(corridorFloor * bayOpenFade * stormIntensityScale);

                            surfaceColor = lerp(surfaceColor, surfaceColor * 0.74h + laneEmission, saturate((half)energy * 0.78h));
                            surfaceColor += laneEmission * 0.26h;
                        }
                    }
                }

                // 8. Smooth Linear Exponential Storm Mist (synced seamlessly to _StormHazeColor — NO lighthouse shaft!)
                if (stormOn)
                {
                    float fogDens = max(0.0008, _StormFogDensity);
                    float stormMist = 1.0 - exp(-viewDist * (fogDens + 0.00025 * (1.0 - waveHeight)));
                    surfaceColor = lerp(surfaceColor, (half3)_StormHazeColor.rgb, (half)saturate(stormMist));
                }
                else
                {
                    surfaceColor = MixFog(surfaceColor, IN.fogFactor);
                }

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
                half4 _LaneHaloColor;
                half4 _LaneWarnColor;
                float _TilingA;
                float _TilingB;
                float _TilingDetail;
                float _NormalStrength;
                float _WaveSpeed;
                float _SpecularPower;
                float _SpecularStrength;
                float _FoamCrestThreshold;
                float _FoamIntensity;
                float _LaneHalfWidth;
                float _LaneHaloIntensity;
                half _CurvatureScale;
                half _WaveSwellScale;
                half _WakeEnabled;
                half _LaneHaloEnabled;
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

                float env = smoothstep(0.0, 0.10, u) * (1.0 - smoothstep(0.86, 1.0, u));
                return _WorldCurveShape.x * env * sin(_WorldCurveShape.w * 3.14159265 * u);
            }

            float EvalDepthWave(float2 p, float t)
            {
                float h = 0.0;
                { float s = cos(dot(float2(0.0391, 0.1221), p) - 1.121 * t + 0.58); h += 0.24 * (s + 0.14 * (2.0 * s * s - 1.0)); }
                { float s = cos(dot(float2(-0.0896, 0.1679), p) - 1.366 * t + 1.32); h += 0.145 * (s + 0.14 * (2.0 * s * s - 1.0)); }
                { float s = cos(dot(float2(0.0564, 0.0697), p) - 0.938 * t - 0.67); h += 0.125 * (s + 0.14 * (2.0 * s * s - 1.0)); }
                { float s = cos(dot(float2(-0.0408, 0.2701), p) - 1.637 * t + 1.17); h += 0.085 * (s + 0.14 * (2.0 * s * s - 1.0)); }
                { float s = cos(dot(float2(0.327, 0.261), p) - 2.027 * t - 0.56); h += 0.048 * (s + 0.14 * (2.0 * s * s - 1.0)); }
                return h;
            }

            Varyings DepthVert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);

                float3 origWS = TransformObjectToWorld(IN.positionOS.xyz);
                float dz = origWS.z - _WorldCurveGeo.w;
                float sCoord = _WorldCurveGeo.x + dz;
                float pathX = EvalSeaPathX(sCoord);
                float deltaX = (pathX - _WorldCurveGeo.y) - _WorldCurveGeo.z * dz;

                float3 posWS = origWS;
                posWS.x += deltaX * _CurvatureScale;
                float distAtten = saturate(1.0 - max(0.0, dz) / 340.0);
                posWS.y += EvalDepthWave(float2(origWS.x, sCoord), _Time.y * _WaveSpeed) * distAtten * _WaveSwellScale;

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
