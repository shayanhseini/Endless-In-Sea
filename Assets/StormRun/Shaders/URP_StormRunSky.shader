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

            TEXTURE2D(_StormCloudsTex);
            SAMPLER(sampler_StormCloudsTex);
            TEXTURE2D(_CloudsFallback);
            SAMPLER(sampler_CloudsFallback);

            float  _StormMode;
            float  _StormTime;
            float4 _StormHazeColor; // Already Linear via Shader.SetGlobalColor!

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 viewDirWS  : TEXCOORD0;
            };

            // Exact Unity fast sRGB -> Linear conversion so storm-run sRGB constants match Linear URP 1:1!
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
                    : StormSrgbToLinear(float3(0.252, 0.317, 0.392));

                // Dual-layer domain-warped storm cloud canopy (exact StarKnightt/storm-run look, NO lightning, NO lighthouse)
                float az = atan2(d.x, max(abs(d.z), 0.0001) * (d.z >= 0.0 ? 1.0 : -1.0)) * 0.159155;
                float h = max(0.0, d.y);
                float2 uv = float2(0.713 + az + t * 0.0022, 0.505 + asin(min(0.999, h)) * 0.41);

                float low = stormOn
                    ? SAMPLE_TEXTURE2D(_StormCloudsTex, sampler_StormCloudsTex, uv * float2(1.0, 1.16) - float2(t * 0.0036, 0.06)).g
                    : SAMPLE_TEXTURE2D(_CloudsFallback, sampler_CloudsFallback, uv * float2(1.0, 1.16) - float2(t * 0.0036, 0.06)).g;
                float cloud = stormOn
                    ? SAMPLE_TEXTURE2D(_StormCloudsTex, sampler_StormCloudsTex, uv + float2(low - 0.5, low - 0.5) * 0.043).g
                    : SAMPLE_TEXTURE2D(_CloudsFallback, sampler_CloudsFallback, uv + float2(low - 0.5, low - 0.5) * 0.043).g;

                float n = smoothstep(0.285, 0.81, cloud * 0.74 + low * 0.26);
                float fall = exp(-h * 6.5);

                // Exact Storm-Run moody overcast canopy + luminous silver-mist horizon glow
                float3 skySrgb = float3(0.032, 0.059, 0.108)
                               + float3(0.190, 0.238, 0.290) * n
                               + float3(0.210, 0.269, 0.310) * fall * (1.0 - 0.76 * n);

                float3 colLin = StormSrgbToLinear(skySrgb);

                // Seamless horizon blend into exact Linear _StormHazeColor (zero horizon seam!)
                colLin = lerp(hazeLin, colLin, smoothstep(-0.022, 0.075, d.y));
                return half4((half3)colLin, 1.0h);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
