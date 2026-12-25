Shader "EndlessInSea/URP Curved Sea Lit"
{
    Properties
    {
        [MainTexture] _BaseMap ("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor ("Base Color", Color) = (0.5, 0.5, 0.5, 1)
        _Metallic ("Metallic", Range(0.0, 1.0)) = 0.1
        _Smoothness ("Smoothness", Range(0.0, 1.0)) = 0.5
        [NoScaleOffset] _MetallicGlossMap ("Metallic (R) Smoothness (A)", 2D) = "white" {}
        [NoScaleOffset] _BumpMap ("Normal Map", 2D) = "bump" {}
        _BumpScale ("Normal Scale", Float) = 1.0
        [NoScaleOffset] _EmissionMap ("Emission Map", 2D) = "white" {}
        [HDR] _EmissionColor ("Emission Color", Color) = (0, 0, 0, 1)
        [NoScaleOffset] _SkyCube ("Sky Reflection Cubemap", Cube) = "" {}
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
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_instancing
            #pragma shader_feature_local _NORMALMAP
            #pragma shader_feature_local _METALLICSPECGLOSSMAP
            #pragma shader_feature_local _EMISSION
            #pragma shader_feature_local _SKYCUBE

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            // Distance-baked spatial sea strait curve (tangent-frame projection — zero real-time axis warping)
            // _WorldCurveGeo:   x = travelDistance (s0), y = pathX0, z = slope0, w = originZ
            // _WorldCurveShape: x = signedAmplitude, y = curveStartS, z = invCurveLength, w = halfCycles
            float4 _WorldCurveGeo;
            float4 _WorldCurveShape;

            // Global Storm-Run atmosphere uniforms (NO lightning, NO lighthouse!)
            float  _StormMode;
            float4 _StormHazeColor;
            float  _StormFogDensity;

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap);
            SAMPLER(sampler_BumpMap);
            TEXTURE2D(_MetallicGlossMap);
            SAMPLER(sampler_MetallicGlossMap);
            TEXTURE2D(_EmissionMap);
            SAMPLER(sampler_EmissionMap);
            #ifdef _SKYCUBE
            TEXTURECUBE(_SkyCube);
            SAMPLER(sampler_SkyCube);
            #endif

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _EmissionColor;
                half _Metallic;
                half _Smoothness;
                half _BumpScale;
                half _CurvatureScale;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 tangentOS  : TANGENT;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
                float  fogFactor  : TEXCOORD3;
                #ifdef _NORMALMAP
                float4 tangentWS  : TEXCOORD4;
                #endif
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

            float3 ApplyWorldCurve(float3 posWS)
            {
                float dz = posWS.z - _WorldCurveGeo.w;
                float s = _WorldCurveGeo.x + dz;
                float pathX = EvalSeaPathX(s);
                float deltaX = (pathX - _WorldCurveGeo.y) - _WorldCurveGeo.z * dz;
                posWS.x += deltaX * _CurvatureScale;
                return posWS;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);

                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                posWS = ApplyWorldCurve(posWS);

                OUT.positionWS = posWS;
                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                #ifdef _NORMALMAP
                float3 tanWS = TransformObjectToWorldDir(IN.tangentOS.xyz);
                OUT.tangentWS = float4(tanWS, IN.tangentOS.w * GetOddNegativeScale());
                #endif
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);

                half4 texCol = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv);
                half3 albedo = texCol.rgb * _BaseColor.rgb;

                half3 N = normalize(IN.normalWS);
                #ifdef _NORMALMAP
                half3 T = normalize(IN.tangentWS.xyz);
                half3 B = normalize(cross(N, T) * IN.tangentWS.w);
                half3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, IN.uv), _BumpScale);
                N = normalize(T * normalTS.x + B * normalTS.y + N * normalTS.z);
                #endif

                half metallic = _Metallic;
                half smoothness = _Smoothness;
                #ifdef _METALLICSPECGLOSSMAP
                half4 ms = SAMPLE_TEXTURE2D(_MetallicGlossMap, sampler_MetallicGlossMap, IN.uv);
                metallic = saturate(ms.r * _Metallic);
                smoothness = saturate(ms.a * _Smoothness);
                #endif

                half3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));

                Light mainLight = GetMainLight();
                half3 L = normalize(mainLight.direction);
                half rawNdotL = dot(N, L);
                half NdotL = saturate(rawNdotL);
                half wrapDiffuse = lerp(NdotL, saturate((rawNdotL + 0.28h) / 1.28h), 0.35h);

                // Lighting & Environment Reflections (adapts cleanly to Storm-Run Rain Squall vs Daytime!)
                half3 R = reflect(-V, N);
                half fresnel = pow(1.0h - saturate(dot(N, V)), 4.0h);

                half3 ambient;
                half3 envRefl;
                half wetSpecBoost = 1.0h;

                if (_StormMode > 0.5)
                {
                    // Balanced bright overcast coastal-storm ambient & wet rain-slick sky reflection (matches 5102cb8 look!)
                    half3 stormHemi = lerp(half3(0.14h, 0.22h, 0.28h), half3(0.36h, 0.46h, 0.56h), saturate(N.y * 0.5h + 0.5h));
                    ambient = max(SampleSH(N) * 0.85h, stormHemi) * albedo;

                    half3 stormSkyRefl = lerp(half3(0.16h, 0.24h, 0.32h), half3(0.42h, 0.52h, 0.62h), saturate(R.y * 0.65h + 0.35h));
                    half wetSmooth = max(smoothness, 0.38h);
                    envRefl = stormSkyRefl * lerp(half3(0.26h, 0.26h, 0.26h), albedo, metallic) * (wetSmooth * 0.38h + fresnel * wetSmooth * 0.44h);
                    wetSpecBoost = 1.25h;
                }
                else
                {
                    half3 skyHemi = lerp(half3(0.32h, 0.50h, 0.60h), half3(0.76h, 0.86h, 0.96h), saturate(N.y * 0.5h + 0.5h));
                    ambient = max(SampleSH(N), skyHemi * 0.88h) * albedo;

                    half3 skyGrad = lerp(half3(0.42h, 0.62h, 0.74h), half3(0.82h, 0.90h, 0.98h), saturate(R.y * 0.5h + 0.5h));
                    #ifdef _SKYCUBE
                    half mip = (1.0h - smoothness) * 4.5h;
                    half3 skyEnv = SAMPLE_TEXTURECUBE_LOD(_SkyCube, sampler_SkyCube, R, mip).rgb;
                    skyEnv = lerp(skyGrad, clamp(skyEnv, 0.15h, 2.2h), 0.75h);
                    #else
                    half3 skyEnv = skyGrad;
                    #endif
                    envRefl = skyEnv * lerp(half3(0.24h, 0.24h, 0.24h), albedo, metallic) * (smoothness * 0.40h + fresnel * smoothness * 0.34h);
                }

                // Diffuse + Blinn-Phong specular scaled by Smoothness & Metallic
                half3 diffuse = albedo * mainLight.color * wrapDiffuse;
                half3 H = normalize(L + V);
                half specPow = exp2(1.0h + smoothness * 8.0h);
                half spec = pow(saturate(dot(N, H)), specPow) * (smoothness * 0.65h + metallic * 0.42h) * wetSpecBoost;
                half3 specColor = lerp(half3(1.0h, 1.0h, 1.0h), albedo, metallic);
                half3 specular = mainLight.color * specColor * spec * NdotL;

                half3 emission = _EmissionColor.rgb;
                #ifdef _EMISSION
                emission *= SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, IN.uv).rgb;
                #endif

                half3 color = ambient + envRefl + diffuse * (1.0h - metallic * 0.26h) + specular + emission;

                if (_StormMode > 0.5)
                {
                    // Crisp dark-silhouette readability for tankers, mines & buoys (matches 5102cb8 sharp ships against silver horizon!)
                    float camDist = length(_WorldSpaceCameraPos - IN.positionWS);
                    float fogDens = max(0.0004, _StormFogDensity * 0.42);
                    float stormMist = 1.0 - exp(-camDist * fogDens);
                    color = lerp(color, (half3)_StormHazeColor.rgb, (half)saturate(stormMist * 0.78));
                }
                else
                {
                    color = MixFog(color, IN.fogFactor);
                }

                return half4(color, 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float4 _WorldCurveGeo;
            float4 _WorldCurveShape;

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _EmissionColor;
                half _Metallic;
                half _Smoothness;
                half _BumpScale;
                half _CurvatureScale;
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
            };

            float EvalSeaPathX(float s)
            {
                float u = (s - _WorldCurveShape.y) * _WorldCurveShape.z;
                if (u <= 0.0 || u >= 1.0)
                    return 0.0;

                float env = smoothstep(0.0, 0.10, u) * (1.0 - smoothstep(0.86, 1.0, u));
                return _WorldCurveShape.x * env * sin(_WorldCurveShape.w * 3.14159265 * u);
            }

            Varyings ShadowVert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);

                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float dz = posWS.z - _WorldCurveGeo.w;
                float s = _WorldCurveGeo.x + dz;
                float pathX = EvalSeaPathX(s);
                float deltaX = (pathX - _WorldCurveGeo.y) - _WorldCurveGeo.z * dz;
                posWS.x += deltaX * _CurvatureScale;

                float3 normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.positionCS = TransformWorldToHClip(ApplyShadowBias(posWS, normalWS, float3(0, 1, 0)));
                return OUT;
            }

            half4 ShadowFrag(Varyings IN) : SV_Target
            {
                return 0;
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
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _EmissionColor;
                half _Metallic;
                half _Smoothness;
                half _BumpScale;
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

                float env = smoothstep(0.0, 0.10, u) * (1.0 - smoothstep(0.86, 1.0, u));
                return _WorldCurveShape.x * env * sin(_WorldCurveShape.w * 3.14159265 * u);
            }

            Varyings DepthVert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);

                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float dz = posWS.z - _WorldCurveGeo.w;
                float s = _WorldCurveGeo.x + dz;
                float pathX = EvalSeaPathX(s);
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
