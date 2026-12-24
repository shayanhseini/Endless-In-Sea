Shader "EndlessInSea/URP Persian Gulf Coastline"
{
    Properties
    {
        _RockMap ("Fractured Cliff Rock Albedo", 2D) = "white" {}
        [NoScaleOffset] _RockNormal ("Fractured Cliff Rock Normal", 2D) = "bump" {}
        _SandMap ("Coastal Coral Sand Albedo", 2D) = "white" {}
        [NoScaleOffset] _SandNormal ("Coastal Coral Sand Normal", 2D) = "bump" {}

        _RockTint ("Cliff Rock Tint", Color) = (0.86, 0.78, 0.67, 1)
        _SandTint ("Beach Sand Tint", Color) = (0.95, 0.89, 0.76, 1)
        _CrestTint ("High Ridge Dust Tint", Color) = (0.90, 0.85, 0.76, 1)
        _HazeColor ("Horizon Sea Mist Color", Color) = (0.75, 0.83, 0.90, 1)

        _WorldTileScale ("World Macro Tile Scale", Float) = 0.024
        _DetailTileScale ("World Detail Tile Scale", Float) = 0.085
        _BumpStrength ("Rock Normal Strength", Range(0.0, 2.0)) = 1.15

        _SeaLevelY ("Sea Level World Y", Float) = -3.0
        _WetBandHeight ("Wet Shoreline Height (m)", Range(0.2, 4.0)) = 1.85
        _ShoreFoamHeight ("Shoreline Surf Foam Height (m)", Range(0.0, 1.5)) = 0.48
        _CliffSlopeMin ("Cliff Blend Slope Min (N.y)", Range(0.3, 0.95)) = 0.64
        _CliffSlopeMax ("Cliff Blend Slope Max (N.y)", Range(0.4, 0.99)) = 0.87
        _CrestHeightStart ("High Ridge Height Start (m)", Float) = 11.0
        _CrestHeightEnd ("High Ridge Height End (m)", Float) = 24.0

        _HazeStart ("Aerial Haze Start Dist (m)", Float) = 180.0
        _HazeEnd ("Aerial Haze End Dist (m)", Float) = 1250.0
        _HazeStrength ("Aerial Haze Strength", Range(0.0, 0.95)) = 0.68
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

            TEXTURE2D(_RockMap);
            SAMPLER(sampler_RockMap);
            TEXTURE2D(_RockNormal);
            SAMPLER(sampler_RockNormal);
            TEXTURE2D(_SandMap);
            SAMPLER(sampler_SandMap);
            TEXTURE2D(_SandNormal);
            SAMPLER(sampler_SandNormal);

            // Global Storm-Run atmosphere uniforms (Linear _StormHazeColor matches Unity fog!)
            float  _StormMode;
            float  _StormFlash;
            float4 _StormHazeColor;
            float3 _StormBeaconPos;
            float3 _StormBeamDir;

            CBUFFER_START(UnityPerMaterial)
                half4 _RockTint;
                half4 _SandTint;
                half4 _CrestTint;
                half4 _HazeColor;
                float _WorldTileScale;
                float _DetailTileScale;
                half  _BumpStrength;
                float _SeaLevelY;
                float _WetBandHeight;
                float _ShoreFoamHeight;
                float _CliffSlopeMin;
                float _CliffSlopeMax;
                float _CrestHeightStart;
                float _CrestHeightEnd;
                float _HazeStart;
                float _HazeEnd;
                half  _HazeStrength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float3 posOS      : TEXCOORD2;
                float  fogFactor  : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);

                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionWS = posWS;
                OUT.posOS = IN.positionOS.xyz;
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);

                half3 geoN = normalize(IN.normalWS);
                float hAboveSea = IN.positionWS.y - _SeaLevelY;

                // World-stable object-space coordinates prevent texture swimming during slow horizon parallax
                // while completely eliminating UV stretching across 300m cliffs!
                float3 p = IN.posOS;

                // Triplanar-style seamless projection weights (top XZ vs cliff flanks XY / ZY)
                float2 uvTop = p.xz * _WorldTileScale;
                float2 uvSide = (abs(geoN.x) > abs(geoN.z))
                    ? float2(p.z * _WorldTileScale, p.y * _WorldTileScale * 1.45)
                    : float2(p.x * _WorldTileScale, p.y * _WorldTileScale * 1.45);
                float2 uvDetail = uvTop * (_DetailTileScale / max(_WorldTileScale, 0.001)) + float2(0.37, 0.61);

                // Sample crisp fractured sedimentary rock + warm Persian Gulf coral sand (zero zebra stripes!)
                half3 rockMacro = SAMPLE_TEXTURE2D(_RockMap, sampler_RockMap, uvSide).rgb;
                half3 rockDetail = SAMPLE_TEXTURE2D(_RockMap, sampler_RockMap, uvDetail).rgb;
                half3 rockAlbedo = rockMacro * lerp(half3(1.0h, 1.0h, 1.0h), rockDetail * 1.38h, 0.45h) * _RockTint.rgb;

                half3 sandMacro = SAMPLE_TEXTURE2D(_SandMap, sampler_SandMap, uvTop * 1.35).rgb;
                half3 sandAlbedo = sandMacro * _SandTint.rgb;

                // Perturb surface normal softly using rock micro-relief for authentic sunlit crags
                half3 nRockTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_RockNormal, sampler_RockNormal, uvSide), _BumpStrength);
                half3 nSandTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_SandNormal, sampler_SandNormal, uvTop * 1.35), _BumpStrength * 0.45h);

                // Slope + elevation masks: gentle beaches = coral sand, steep cliffs = weathered rock, high peaks = arid crest dust
                float cliffMask = 1.0 - smoothstep(_CliffSlopeMin, _CliffSlopeMax, geoN.y);
                float lowBeachMask = 1.0 - smoothstep(1.2, 6.2, hAboveSea);
                float rockWeight = saturate(cliffMask * 0.92 + (1.0 - lowBeachMask) * 0.48);
                float crestMask = smoothstep(_CrestHeightStart, _CrestHeightEnd, hAboveSea) * smoothstep(0.62, 0.90, geoN.y);

                // Subtle geological rock strata variation (organic, non-repetitive, soft contrast)
                float strata = 0.94 + 0.06 * sin(hAboveSea * 0.85 + rockDetail.r * 3.2);
                half3 baseAlbedo = lerp(sandAlbedo, rockAlbedo * (half)strata, (half)rockWeight);
                baseAlbedo = lerp(baseAlbedo, baseAlbedo * _CrestTint.rgb * 1.08h, (half)(crestMask * 0.55));

                // Build realistic world normal perturbation without requiring mesh tangents
                half3 nBlendTS = lerp(nSandTS, nRockTS, (half)rockWeight);
                half3 upVec = abs(geoN.y) < 0.99h ? half3(0.0h, 1.0h, 0.0h) : half3(1.0h, 0.0h, 0.0h);
                half3 T = normalize(cross(upVec, geoN));
                half3 B = cross(geoN, T);
                half3 N = normalize(T * nBlendTS.x + B * nBlendTS.y + geoN * max(0.35h, nBlendTS.z));

                // Natural wet shoreline darkening right where land meets the Persian Gulf water!
                float wetMask = 1.0 - smoothstep(0.0, max(_WetBandHeight, 0.1), max(0.0, hAboveSea));
                baseAlbedo *= (half)lerp(1.0, 0.58, wetMask * 0.88);

                // Soft lapping white coastal surf foam ribbon cleanly hugging the waterline (y = -0.15..+_ShoreFoamHeight)
                float foamWave = 0.82 + 0.18 * sin(p.x * 0.14 + p.z * 0.11 + _Time.y * 1.15);
                float shoreFoam = (1.0 - smoothstep(-0.08, max(_ShoreFoamHeight, 0.08), abs(hAboveSea - 0.06))) * foamWave;
                shoreFoam *= saturate(0.55 + 0.45 * rockDetail.r);
                baseAlbedo = lerp(baseAlbedo, half3(0.92h, 0.95h, 0.97h), (half)(shoreFoam * 0.62));

                // Matte natural desert rock/sand lighting (ZERO plastic glare; slight damp sheen ONLY on wet shoreline!)
                Light mainLight = GetMainLight();
                half3 L = normalize(mainLight.direction);
                half3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));
                half rawNdotL = dot(N, L);
                half NdotL = saturate(rawNdotL);
                half wrapDiff = lerp(NdotL, saturate((rawNdotL + 0.22h) / 1.22h), 0.30h);

                half3 skyHemi = lerp(half3(0.36h, 0.48h, 0.56h), half3(0.76h, 0.85h, 0.94h), saturate(N.y * 0.5h + 0.5h));
                half3 ambient = max(SampleSH(N), skyHemi * 0.82h) * baseAlbedo;
                half3 diffuse = baseAlbedo * mainLight.color * wrapDiff * 0.96h;

                // Subtle wet-shore specular glint ONLY in wet zone (dry rock stays authentically matte!)
                half3 H = normalize(L + V);
                float ndh = saturate(dot(N, H));
                float ndh2 = ndh * ndh;
                float ndh8 = (ndh2 * ndh2) * (ndh2 * ndh2);
                half wetSpec = (half)(ndh8 * ndh8) * (half)(wetMask * 0.22) * NdotL;

                half3 color = ambient + diffuse + mainLight.color * wetSpec;

                float camDist = length(_WorldSpaceCameraPos - IN.positionWS);
                if (_StormMode > 0.5)
                {
                    // Storm-Run wet-slate headland lighting (Linear-space calibrated — matches wide.jpg!)
                    half lum = dot(baseAlbedo, half3(0.30h, 0.59h, 0.11h));
                    half3 stormRock = lerp(baseAlbedo, half3(lum * 0.78h, lum * 0.85h, lum * 0.96h), 0.78h);
                    half3 stormAmb = lerp(half3(0.020h, 0.032h, 0.048h), half3(0.055h, 0.078h, 0.105h), saturate(N.y * 0.5h + 0.5h));
                    stormAmb *= (half)(1.0 + _StormFlash * 0.95);
                    half3 stormSlate = stormRock * (stormAmb + mainLight.color * wrapDiff * 0.55h) + mainLight.color * wetSpec * 0.65h;

                    // Golden lighthouse searchlight wash across nearby cliffs
                    float3 fromBeacon = IN.positionWS - _StormBeaconPos;
                    float bDist = max(length(fromBeacon), 1.0);
                    float beamHit = saturate(dot(fromBeacon / bDist, _StormBeamDir));
                    float bh4 = (beamHit * beamHit) * (beamHit * beamHit);
                    float bh16 = (bh4 * bh4) * (bh4 * bh4);
                    stormSlate += half3(1.10h, 0.74h, 0.32h) * (half)(bh16 * bh16 * 1.15 * saturate(1.0 - bDist / 420.0));

                    float stormMist = 1.0 - exp(-camDist * 0.00175);
                    color = lerp(stormSlate, (half3)_StormHazeColor.rgb, (half)saturate(stormMist));
                }
                else
                {
                    // Authentic sunlit Persian Gulf maritime aerial perspective
                    float aerial = smoothstep(_HazeStart, _HazeEnd, camDist) * _HazeStrength;
                    float heightMist = 1.0 - smoothstep(0.0, 26.0, max(0.0, hAboveSea));
                    aerial = saturate(aerial * (0.82 + 0.28 * heightMist));
                    color = lerp(color, _HazeColor.rgb, (half)aerial);
                    color = MixFog(color, IN.fogFactor);
                }

                return half4(color, 1.0h);
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
