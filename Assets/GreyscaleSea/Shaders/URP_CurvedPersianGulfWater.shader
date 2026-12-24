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

            // Distance-baked spatial curve (synced 1:1 with URP_CurvedSeaLit.shader)
            float4 _WorldCurveGeo;
            float4 _WorldCurveShape;
            // Live vessel wake parameters:
            // _VesselWakeData:  x = playerX, y = playerZ, z = speedNorm (0..1.85), w = halfBeam
            // _VesselWakeStyle: x = vesselType (0 = Speedboat, 1 = USV), y = steerDrift (-1..1), z = sternOffset, w = waveSlamFoam (0..1)
            float4 _VesselWakeData;
            float4 _VesselWakeStyle;

            // Global Storm-Run Visual Engine Uniforms (driven by StormRunAtmosphereController.cs)
            float  _StormMode;        // 0 = Classic Daytime, 1 = Full Storm-Run Night Squall
            float  _StormTime;
            float  _StormFlash;       // 0..1.7 lightning flash intensity
            float3 _StormStrikeDir;   // unit vector toward current lightning bolt
            float3 _StormBeaconPos;   // world position of lighthouse lamp
            float3 _StormBeamDir;     // unit direction of sweeping searchlight beam
            float3 _StormHazeColor;   // dynamic storm fog/haze color (brightens on flash)
            float3 _StormLanternPos;  // world position of vessel warm stern/bridge lantern
            float  _StormRainStrength;

            TEXTURE2D(_WaveNormalA);
            SAMPLER(sampler_WaveNormalA);
            TEXTURE2D(_WaveFoamTex);
            SAMPLER(sampler_WaveFoamTex);
            TEXTURE2D(_StormCloudsTex);
            SAMPLER(sampler_StormCloudsTex);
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
                float4 waveInfo   : TEXCOORD2; // x = waveCrest (0..1), y = rawWaveH (m), zw = analytical swell slope (dx, dz)
                float  fogFactor  : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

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

            // Storm-Run sharpened-crest multi-harmonic swell (exact 2nd-harmonic crest sharpening from storm-run/water.js!)
            // Synced 1:1 with SeaWaveField.cs so boats ride the exact rendered storm swells cleanly.
            float3 EvalStormSwell(float2 p, float t)
            {
                float3 w = float3(0.0, 0.0, 0.0);

                // Wave 1: primary diagonal heavy swell (L=49m)
                {
                    float2 k = float2(0.0391, 0.1221);
                    float a = dot(k, p) - 1.121 * t + 0.58;
                    float s = cos(a);
                    w += 0.24 * float3(s + 0.14 * (2.0 * s * s - 1.0), -sin(a) * (1.0 + 0.56 * s) * k);
                }
                // Wave 2: opposing cross-swell (L=33m)
                {
                    float2 k = float2(-0.0896, 0.1679);
                    float a = dot(k, p) - 1.366 * t + 1.32;
                    float s = cos(a);
                    w += 0.145 * float3(s + 0.14 * (2.0 * s * s - 1.0), -sin(a) * (1.0 + 0.56 * s) * k);
                }
                // Wave 3: long ocean roller (L=70m)
                {
                    float2 k = float2(0.0564, 0.0697);
                    float a = dot(k, p) - 0.938 * t - 0.67;
                    float s = cos(a);
                    w += 0.125 * float3(s + 0.14 * (2.0 * s * s - 1.0), -sin(a) * (1.0 + 0.56 * s) * k);
                }
                // Wave 4: steep wind chop (L=23m)
                {
                    float2 k = float2(-0.0408, 0.2701);
                    float a = dot(k, p) - 1.637 * t + 1.17;
                    float s = cos(a);
                    w += 0.085 * float3(s + 0.14 * (2.0 * s * s - 1.0), -sin(a) * (1.0 + 0.56 * s) * k);
                }
                // Wave 5: oblique short chop (L=15m)
                {
                    float2 k = float2(0.327, 0.261);
                    float a = dot(k, p) - 2.027 * t - 0.56;
                    float s = cos(a);
                    w += 0.048 * float3(s + 0.14 * (2.0 * s * s - 1.0), -sin(a) * (1.0 + 0.56 * s) * k);
                }

                return w;
            }

            // Analytical Storm-Run sky reflection color (matching URP_StormRunSky.shader!)
            half3 EvalStormSkyColor(half3 d)
            {
                float a = atan2(d.x, max(abs(d.z), 0.0001) * (d.z >= 0.0 ? 1.0 : -1.0)) * 0.159155;
                float h = max(0.0, d.y);
                float2 uv = float2(0.713 + a + _StormTime * 0.0022, 0.505 + asin(min(0.999, h)) * 0.41);
                float low = SAMPLE_TEXTURE2D_LOD(_StormCloudsTex, sampler_StormCloudsTex, uv * float2(1.0, 1.16) - float2(_StormTime * 0.0036, 0.06), 1.5).g;
                float cloud = SAMPLE_TEXTURE2D_LOD(_StormCloudsTex, sampler_StormCloudsTex, uv + float2(low - 0.5, low - 0.5) * 0.043, 1.5).g;
                float n = smoothstep(0.285, 0.81, cloud * 0.74 + low * 0.26);
                float fall = exp(-h * 6.5);
                float dist = length((float3)d - _StormStrikeDir);
                float scatter = exp(-dist * 4.5);

                float3 col = float3(0.036, 0.068, 0.122)
                           + float3(0.20, 0.255, 0.31) * n
                           + float3(0.23, 0.295, 0.345) * fall * (1.0 - 0.74 * n);
                col += float3(0.68, 0.80, 1.0) * _StormFlash * (0.048 + 0.24 * n + scatter * (0.34 + 0.58 * n));
                return (half3)col;
            }

            // Analytical Volumetric Lighthouse Searchlight Shaft (ported from storm-run/sky.js!)
            half3 EvalBeaconShaft(float3 rd, float tMax)
            {
                float3 oc = _WorldSpaceCameraPos - _StormBeaconPos;
                float a = dot(oc, _StormBeamDir);
                float b = dot(rd, _StormBeamDir);
                float den = max(0.0001, 1.0 - b * b);
                float t = clamp((a * b - dot(oc, rd)) / den, 0.0, tMax);
                float l = a + b * t;
                float width = max(1.8, 1.8 + max(l, 0.0) * 0.056);
                float q = length(oc + rd * t - _StormBeamDir * l) / width;
                float q2 = q * q;
                float energy = (0.48 * exp(-q2 * 1.98) + 0.095 * exp(-q2 * 0.18))
                             * smoothstep(0.0, 10.0, l)
                             * exp(-max(l, 0.0) * 0.0028);
                return half3(1.0h, 0.866h, 0.614h) * (half)(energy * min(1.0, t * 0.08));
            }

            // Animated Raindrop Impact Ripple Rings on water surface (ported from storm-run/water.js!)
            float EvalRainDrops(float2 p)
            {
                float2 i = floor(p);
                float2 u = frac(p) - 0.5;
                float3 r = SAMPLE_TEXTURE2D(_WaveFoamTex, sampler_WaveFoamTex, (i + 0.5) * 0.00390625).rgb;
                float rt = frac(_StormTime * 1.93 + r.x);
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

                float rawSwell;
                float2 swellSlope;
                float crestNorm;

                if (_StormMode > 0.5)
                {
                    float3 sw = EvalStormSwell(float2(origWS.x, sCoord), _StormTime);
                    rawSwell = sw.x;
                    swellSlope = sw.yz * distAtten * _WaveSwellScale;
                    crestNorm = saturate((rawSwell / 0.58) * 0.5 + 0.5);
                }
                else
                {
                    float t = _Time.y * _WaveSpeed;
                    float sw1 = sin(sCoord * 0.13 + origWS.x * 0.055 + t * 1.45);
                    float sw2 = sin(sCoord * 0.24 - origWS.x * 0.165 + t * 1.95);
                    float sw3 = sin(origWS.x * 0.21 + sCoord * 0.09 - t * 1.25);
                    rawSwell = sw1 * 0.11 + sw2 * 0.055 + sw3 * 0.035;
                    swellSlope = float2(0.0, 0.0);
                    crestNorm = saturate((sw1 * 0.55 + sw2 * 0.30 + sw3 * 0.15) * 0.5 + 0.5);
                }

                float displacedY = rawSwell * distAtten * _WaveSwellScale;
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

                float2 seaPos = IN.seaData.xy; // (origX, sCoord) — 100% locked to world travel!
                float t = (_StormMode > 0.5) ? _StormTime : (_Time.y * _WaveSpeed);

                float3 viewDelta = IN.positionWS - _WorldSpaceCameraPos;
                float viewDist = length(viewDelta);
                half3 V = (half3)(-viewDelta / max(viewDist, 0.0001));
                float nearDetail = saturate(1.0 - viewDist / 340.0);
                float farSmooth = saturate(1.0 - viewDist / 1200.0);

                // Multi-layer non-repeating scrolling ocean UVs
                float2 uvA = seaPos * _TilingA + float2(t * 0.022, t * 0.038);
                float2 uvB = RotateUV(seaPos * _TilingB, 0.80, 0.60) + float2(-t * 0.038, t * 0.054);

                float4 nSampleA = SAMPLE_TEXTURE2D(_WaveNormalA, sampler_WaveNormalA, uvA);
                float4 nSampleB = SAMPLE_TEXTURE2D(_WaveNormalA, sampler_WaveNormalA, uvB);
                float4 fSampleA = SAMPLE_TEXTURE2D(_WaveFoamTex, sampler_WaveFoamTex, uvA * 1.15);

                float stormBoost = (_StormMode > 0.5) ? 1.32 : 1.0;
                float strA = _NormalStrength * stormBoost * (0.48 + 0.52 * farSmooth);
                float strB = _NormalStrength * stormBoost * 0.78 * (0.28 + 0.72 * nearDetail);
                float2 combinedXZ = (nSampleA.rg * 2.0 - 1.0) * strA + (nSampleB.rg * 2.0 - 1.0) * strB;

                // Analytical storm swell slope folded cleanly into normal for dramatic shaded wave faces!
                if (_StormMode > 0.5)
                {
                    combinedXZ += IN.waveInfo.zw * 2.4;
                }

                float fSampleB_r = fSampleA.r;
                float fSampleB_g = fSampleA.g;
                if (nearDetail > 0.02)
                {
                    float2 uvC = RotateUV(seaPos * _TilingDetail, 0.52, -0.85) + float2(t * 0.068, -t * 0.056);
                    float4 nSampleC = SAMPLE_TEXTURE2D(_WaveNormalA, sampler_WaveNormalA, uvC);
                    float4 fSampleB = SAMPLE_TEXTURE2D(_WaveFoamTex, sampler_WaveFoamTex, uvB * 1.45);
                    combinedXZ += (nSampleC.rg * 2.0 - 1.0) * (_NormalStrength * stormBoost * 0.46 * nearDetail);
                    fSampleB_r = fSampleB.r;
                    fSampleB_g = fSampleB.g;
                }

                half3 N = normalize(half3(-combinedXZ.x, 1.0h, -combinedXZ.y));
                half NdotV = saturate(dot(N, V));
                half3 R = reflect(-V, N);
                half3 Rsky = normalize(half3(R.x, abs(R.y) + 0.02h, R.z));

                Light mainLight = GetMainLight();
                half3 L = normalize(mainLight.direction);
                half NdotL = saturate(dot(N, L));

                float waveHeight = saturate(IN.waveInfo.x * 0.52 + fSampleA.r * 0.30 + fSampleB_r * 0.24);
                float foamLace = saturate(fSampleA.g * 0.65 + fSampleB_g * 0.55);

                half3 surfaceColor;
                float whitecap = 0.0;

                if (_StormMode > 0.5)
                {
                    // =========================================================================
                    // STORM-RUN OCEAN SHADING (Direct Port of StarKnightt/storm-run/src/sea/water.js)
                    // =========================================================================
                    half omv = 1.0h - NdotV;
                    half omv2 = omv * omv;
                    half fres = 0.032h + 0.95h * (omv2 * omv2 * sqrt(max(omv, 0.0001h)));

                    float high = saturate(smoothstep(-0.32, 0.48, IN.waveInfo.y) * 0.72 + waveHeight * 0.42);
                    half shade = (half)(0.58 + 0.42 * high);

                    // 1. Deep storm-teal body + glowing translucent emerald-teal wave crests!
                    half3 deep = half3(0.018h, 0.076h, 0.104h) * (half)(0.64 + high * 1.15 + _StormFlash * 1.12);
                    deep += half3(0.024h, 0.145h, 0.152h) * (half)(high * high) * (1.0h - fres) * (half)(0.52 + _StormFlash * 0.95);

                    // 2. Live procedural Storm Sky reflection (animated storm clouds + lightning scatter!)
                    half3 refl = EvalStormSkyColor(Rsky);
                    surfaceColor = lerp(deep, refl * shade, saturate(0.18h + fres * 0.78h));

                    // 3. Electric Lightning Specular Glint across stormy wave facets
                    float strikeDot = saturate(dot((float3)R, _StormStrikeDir));
                    float sd2 = strikeDot * strikeDot;
                    float sd4 = sd2 * sd2;
                    float sd8 = sd4 * sd4;
                    float sd16 = sd8 * sd8;
                    float strikeSpec = (sd16 * sd16 * sd8 * sd4 * sd2) * (_StormFlash + 0.065);
                    surfaceColor += half3(0.52h, 0.68h, 0.84h) * (half)strikeSpec;

                    // 4. Sweeping Golden Lighthouse Beam Reflection across the sea!
                    float3 toBeacon = _StormBeaconPos - IN.positionWS;
                    float beaconDist = max(length(toBeacon), 1.0);
                    float3 lightDir = toBeacon / beaconDist;
                    float beamAlign = saturate(dot(-lightDir, _StormBeamDir));
                    float ba4 = (beamAlign * beamAlign) * (beamAlign * beamAlign);
                    float ba16 = (ba4 * ba4) * (ba4 * ba4);
                    float ba64 = (ba16 * ba16) * (ba16 * ba16);
                    float litBeam = ba64 * ba16;
                    float bRefl = saturate(dot((float3)R, lightDir));
                    float br4 = (bRefl * bRefl) * (bRefl * bRefl);
                    float br16 = (br4 * br4) * (br4 * br4);
                    float beaconSpec = (br16 * br16 * br16 * br4) * (0.28 + litBeam * 3.4) * min(1.0, 220.0 / beaconDist);
                    surfaceColor += half3(1.0h, 0.84h, 0.58h) * (half)(beaconSpec + litBeam * 0.16);

                    // 5. Storm-Run Multi-Scale Lacy Whitecap Foam + Wind-Sheared Foam Streaks!
                    float2 drift = float2(0.055, 0.123) * t;
                    float nMacro = SAMPLE_TEXTURE2D(_WaveFoamTex, sampler_WaveFoamTex, (seaPos - drift) * 0.036).r;
                    float bubble = SAMPLE_TEXTURE2D(_WaveFoamTex, sampler_WaveFoamTex, (seaPos - drift * 2.0) * 0.17 + nMacro * 0.082).g;
                    float lace = SAMPLE_TEXTURE2D(_WaveFoamTex, sampler_WaveFoamTex, seaPos * 0.42 - drift * 0.7).g;
                    // Wind-sheared elongated foam streaks stretched along storm wind!
                    float streak = SAMPLE_TEXTURE2D(_WaveFoamTex, sampler_WaveFoamTex, float2(seaPos.x - 0.39 * seaPos.y, seaPos.y - t * 1.4) * float2(0.11, 0.016) + nMacro * 0.09).r;

                    float slopeSteep = saturate(length(combinedXZ) * 0.56);
                    float stormFoam = saturate((slopeSteep - 0.46) * 2.15 + (high - 0.62) * 1.25);
                    stormFoam *= smoothstep(0.16, 0.68, nMacro + 0.26 * bubble);
                    float breaker = smoothstep(0.62, 0.94, high + (nMacro - 0.5) * 0.45) * smoothstep(0.28, 0.62, bubble);
                    stormFoam = max(stormFoam, breaker * 0.92);
                    stormFoam = saturate(stormFoam + (streak - 0.52) * 0.52 * smoothstep(0.32, 0.75, high) + (bubble - 0.5) * 0.32 + (lace - 0.49) * 0.30);
                    stormFoam = stormFoam * smoothstep(0.10, 0.48, stormFoam) * (0.45 + 0.55 * nearDetail);
                    whitecap = stormFoam * 0.92;

                    // 6. Animated Raindrop Splash Ripple Rings sparkling near camera
                    if (nearDetail > 0.35 && _StormRainStrength > 0.05)
                    {
                        float rainRipples = EvalRainDrops(seaPos * 1.85) * saturate((nearDetail - 0.35) * 1.8) * _StormRainStrength;
                        surfaceColor += half3(0.14h, 0.20h, 0.24h) * (half)rainRipples;
                    }
                }
                else
                {
                    // Classic sunlit Persian Gulf water path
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

                    if (nearDetail > 0.02)
                    {
                        float slopeSteepness = saturate(length(combinedXZ) * 0.85);
                        whitecap = smoothstep(_FoamCrestThreshold, 0.98, waveHeight * 0.68 + slopeSteepness * 0.42) * foamLace * _FoamIntensity * nearDetail;
                    }
                }

                // 6. Physically Distinct Aft Stern Wakes (Speedboat planing V-wake vs USV waterjet)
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

                // Contact occlusion directly beneath the vessel hull (grounds the boat visually in storm swells!)
                if (_StormMode > 0.5 && _WakeEnabled > 0.5h)
                {
                    float hx = (IN.seaData.x - _VesselWakeData.x) * 0.58;
                    float hz = (IN.seaData.z - _VesselWakeData.y) * 0.22;
                    float contact = length(float2(hx, hz));
                    surfaceColor *= (half)(0.46 + 0.54 * smoothstep(0.68, 1.55, contact));
                }

                // Aerated turquoise under-glow inside the wake + crisp Storm-Run milky foam!
                half3 wakeUnderCol = (_StormMode > 0.5)
                    ? half3(0.06h, 0.26h, 0.30h) * (half)(0.75 + _StormFlash * 0.7)
                    : (_SSSColor.rgb * (mainLight.color * 0.85h + 0.25h));
                surfaceColor = lerp(surfaceColor, wakeUnderCol, (half)wakeTurquoise);

                float totalFoam = saturate(whitecap + wakeFoam * 0.88);
                half3 foamLit = (_StormMode > 0.5)
                    ? (half3(0.56h, 0.69h, 0.78h) * (half)(0.68 + _StormFlash * 0.64) * (half)(0.62 + 0.65 * foamLace) * (half)(0.74 + 0.28 * waveHeight))
                    : (_FoamColor.rgb * (SampleSH(half3(0, 1, 0)) * 0.55h + mainLight.color * 0.65h));
                surfaceColor = lerp(surfaceColor, foamLit, (half)totalFoam);

                // Warm amber vessel lantern reflection shimmering across the frothy stern wake (Storm-Run signature!)
                if (_StormMode > 0.5 && _WakeEnabled > 0.5h)
                {
                    float3 toLantern = _StormLanternPos - IN.positionWS;
                    float lDist2 = dot(toLantern, toLantern);
                    if (lDist2 < 420.0)
                    {
                        float3 lDir = toLantern * rsqrt(max(lDist2, 0.01));
                        float lDot = saturate(dot(lDir, (float3)R));
                        float l2 = lDot * lDot;
                        float l8 = (l2 * l2) * (l2 * l2);
                        float l32 = (l8 * l8) * (l8 * l8);
                        float lanternGlow = (0.12 + l32 * l8 * 3.1 + totalFoam * 0.34) / (1.0 + lDist2 * 0.085);
                        surfaceColor += half3(1.0h, 0.48h, 0.12h) * (half)lanternGlow;
                    }
                }

                // 7. Clean Luminous Shader Sea-Lane Corridor Halo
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

                            float corridorFloor = smoothstep(halfW + 0.5, halfW - 3.5, abs(laneX)) * 0.024 * distFarFade;
                            float stormIntensityScale = (_StormMode > 0.5) ? 0.72 : 1.0;

                            half3 haloTint = lerp(_LaneHaloColor.rgb, _LaneWarnColor.rgb, (half)(localProx * 0.72));
                            half3 coreTint = lerp(half3(0.76h, 0.99h, 1.0h), _LaneWarnColor.rgb * 1.25h, (half)(localProx * 0.65));

                            float energy = (softHalo * 0.44 * flowWave * waveMod
                                          + crispCore * (0.72 + 0.35 * dashPulse)
                                          + innerEdgeLine * 0.32 * dashPulse)
                                         * _LaneHaloIntensity * stormIntensityScale * (1.0 + localProx * 0.55) * laneMask;

                            half3 laneEmission = haloTint * (half)(softHalo * 0.48 * flowWave * waveMod * _LaneHaloIntensity * stormIntensityScale * (1.0 + localProx * 0.55) * laneMask)
                                               + coreTint * (half)((crispCore * (0.78 + 0.36 * dashPulse) + innerEdgeLine * 0.34 * dashPulse) * _LaneHaloIntensity * stormIntensityScale * (1.0 + localProx * 0.50) * laneMask)
                                               + _LaneHaloColor.rgb * (half)(corridorFloor * bayOpenFade * stormIntensityScale);

                            surfaceColor = lerp(surfaceColor, surfaceColor * 0.68h + laneEmission, saturate((half)energy * 0.82h));
                            surfaceColor += laneEmission * 0.32h;
                        }
                    }
                }

                // 8. Storm Atmospheric Mist + Volumetric Lighthouse Searchlight Shaft!
                if (_StormMode > 0.5)
                {
                    float stormMist = 1.0 - exp(-viewDist * (0.00175 + 0.00055 * (1.0 - waveHeight)));
                    surfaceColor = lerp(surfaceColor, (half3)_StormHazeColor, (half)saturate(stormMist));
                    surfaceColor += EvalBeaconShaft(viewDelta / max(viewDist, 0.0001), viewDist);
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
            float  _StormMode;
            float  _StormTime;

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
