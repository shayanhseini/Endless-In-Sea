Shader "EndlessInSea/URP Curved Sea Lit"
{
    Properties
    {
        [MainTexture] _BaseMap ("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor ("Base Color", Color) = (0.5, 0.5, 0.5, 1)
        _Metallic ("Metallic", Range(0.0, 1.0)) = 0.1
        _Smoothness ("Smoothness", Range(0.0, 1.0)) = 0.5
        [HDR] _EmissionColor ("Emission Color", Color) = (0, 0, 0, 1)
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

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            // Distance-baked spatial sea strait curve (tangent-frame projection — zero real-time axis warping)
            // _WorldCurveGeo:   x = travelDistance (s0), y = pathX0, z = slope0, w = originZ
            // _WorldCurveShape: x = signedAmplitude, y = curveStartS, z = invCurveLength, w = halfCycles
            float4 _WorldCurveGeo;
            float4 _WorldCurveShape;

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _EmissionColor;
                half _Metallic;
                half _Smoothness;
                half _CurvatureScale;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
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
                half3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));

                Light mainLight = GetMainLight();
                half3 L = normalize(mainLight.direction);
                half NdotL = saturate(dot(N, L));

                // Ambient hemisphere / SH lighting
                half3 ambient = SampleSH(N) * albedo;

                // Diffuse + Blinn-Phong specular scaled by Smoothness & Metallic
                half3 diffuse = albedo * mainLight.color * NdotL;
                half3 H = normalize(L + V);
                half specPow = exp2(1.0 + _Smoothness * 8.0);
                half spec = pow(saturate(dot(N, H)), specPow) * (_Smoothness * 0.65h + _Metallic * 0.35h);
                half3 specular = mainLight.color * spec * NdotL;

                half3 color = ambient + diffuse * (1.0h - _Metallic * 0.35h) + specular + _EmissionColor.rgb;
                color = MixFog(color, IN.fogFactor);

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
