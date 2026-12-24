Shader "EndlessInSea/URP Storm-Run Skybox"
{
    Properties
    {
        _CloudsFallback ("Storm Clouds Texture", 2D) = "gray" {}
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Background"
            "RenderType" = "Background"
            "PreviewType" = "Skybox"
            "RenderPipeline" = "UniversalPipeline"
        }
        Cull Off
        ZWrite Off

        Pass
        {
            Name "StormRunSky"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_StormCloudsTex);
            SAMPLER(sampler_StormCloudsTex);
            TEXTURE2D(_CloudsFallback);
            SAMPLER(sampler_CloudsFallback);

            float  _StormMode;
            float  _StormTime;
            float4 _StormHazeColor; // Linear space via Shader.SetGlobalColor

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 viewDirWS  : TEXCOORD0;
            };

            float3 StormSrgbToLinear(float3 c)
            {
                float3 s = max(c, 0.0);
                return s * (s * (s * 0.305306011 + 0.682171111) + 0.012522878);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.viewDirWS = IN.positionOS.xyz;
                float3 worldPos = _WorldSpaceCameraPos + IN.positionOS.xyz * 800.0;
                OUT.positionCS = TransformWorldToHClip(worldPos);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 d = normalize(IN.viewDirWS);
                bool stormOn = (_StormMode > 0.5);
                float t = stormOn ? _StormTime : _Time.y;
                float3 hazeLin = stormOn
                    ? _StormHazeColor.rgb
                    : StormSrgbToLinear(float3(0.56, 0.78, 0.93));

                // Dual-layer domain-warped animated maritime clouds (vibrant daylight coastal squall)
                float az = atan2(d.x, max(abs(d.z), 0.0001) * (d.z >= 0.0 ? 1.0 : -1.0)) * 0.159155;
                float h = max(0.0, d.y);
                float2 uv = float2(0.713 + az + t * 0.0022, 0.505 + asin(min(0.999, h)) * 0.41);

                float low = stormOn
                    ? SAMPLE_TEXTURE2D(_StormCloudsTex, sampler_StormCloudsTex, uv * float2(1.0, 1.16) - float2(t * 0.0036, 0.06)).g
                    : SAMPLE_TEXTURE2D(_CloudsFallback, sampler_CloudsFallback, uv * float2(1.0, 1.16) - float2(t * 0.0036, 0.06)).g;
                float cloud = stormOn
                    ? SAMPLE_TEXTURE2D(_StormCloudsTex, sampler_StormCloudsTex, uv + float2(low - 0.5, low - 0.5) * 0.043).g
                    : SAMPLE_TEXTURE2D(_CloudsFallback, sampler_CloudsFallback, uv + float2(low - 0.5, low - 0.5) * 0.043).g;

                float cloudDensity = cloud * 0.72 + low * 0.28;
                float n = smoothstep(0.28, 0.82, cloudDensity);
                float thick = smoothstep(0.54, 0.94, cloud);
                float fall = exp(-h * 4.2);

                // Vibrant Persian Gulf daylight azure sky peeking cleanly between dramatic sunlit storm clouds
                float3 skyBlue = lerp(float3(0.54, 0.79, 0.95), float3(0.17, 0.45, 0.80), saturate(pow(h, 0.55)));
                float3 cloudLit = lerp(float3(0.88, 0.93, 0.98), float3(0.42, 0.55, 0.70), thick * 0.74);
                float3 skySrgb = lerp(skyBlue, cloudLit, n * 0.84);

                // Warm coastal sunlight breaking behind the moving clouds
                Light mainLight = GetMainLight();
                float3 sunDir = normalize(mainLight.direction);
                float sunDot = saturate(dot(d, sunDir));
                float sunBreak = pow(sunDot, 5.0) * 0.22 + pow(sunDot, 22.0) * 0.20;
                skySrgb += float3(1.0, 0.95, 0.84) * sunBreak * (1.0 - thick * 0.48);

                // Bright luminous horizon glow so the sea meets a lively, airy daytime skyline
                skySrgb = lerp(skySrgb, float3(0.58, 0.80, 0.94), fall * 0.52);

                float3 colLin = StormSrgbToLinear(saturate(skySrgb));

                // Tight horizon blend right at sea edge
                colLin = lerp(hazeLin, colLin, smoothstep(-0.008, 0.045, d.y));
                return half4((half3)colLin, 1.0h);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
