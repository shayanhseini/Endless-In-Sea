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
            float4 _StormHazeColor; // Linear ~ (0.252, 0.317, 0.392) via Shader.SetGlobalColor

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 viewDirWS  : TEXCOORD0;
            };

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
                float3 haze = stormOn ? _StormHazeColor.rgb : float3(0.252, 0.317, 0.392);

                // Exact 5102cb8 smoky-silver storm cloud canopy & luminous mist horizon (NO lightning, NO lighthouse!)
                float az = atan2(d.x, max(abs(d.z), 0.0001) * (d.z >= 0.0 ? 1.0 : -1.0)) * 0.159155;
                float h = max(0.0, d.y);
                float2 uv = float2(0.713 + az + t * 0.0022, 0.505 + asin(min(0.999, h)) * 0.41);

                float low = stormOn
                    ? SAMPLE_TEXTURE2D(_StormCloudsTex, sampler_StormCloudsTex, uv * float2(1.0, 1.16) - float2(t * 0.0036, 0.06)).g
                    : SAMPLE_TEXTURE2D(_CloudsFallback, sampler_CloudsFallback, uv * float2(1.0, 1.16) - float2(t * 0.0036, 0.06)).g;
                float cloud = stormOn
                    ? SAMPLE_TEXTURE2D(_StormCloudsTex, sampler_StormCloudsTex, uv + float2(low - 0.5, low - 0.5) * 0.043).g
                    : SAMPLE_TEXTURE2D(_CloudsFallback, sampler_CloudsFallback, uv + float2(low - 0.5, low - 0.5) * 0.043).g;

                float n = smoothstep(0.26, 0.80, cloud * 0.74 + low * 0.26);
                float fall = exp(-h * 6.2);

                // Dramatic smoky-slate storm canopy + luminous misty horizon with subtle warm silver-gold break in clouds
                float3 col = float3(0.032, 0.060, 0.112)
                           + float3(0.195, 0.248, 0.305) * n
                           + float3(0.245, 0.305, 0.352) * fall * (1.0 - 0.72 * n);

                // Natural warm-silver overcast sky break toward right-forward horizon (adds atmospheric depth without any lighthouse!)
                float3 breakDir = normalize(float3(0.42, 0.09, 0.90));
                float breakDot = saturate(dot(d, breakDir));
                float cloudBreak = pow(breakDot, 5.0) * exp(-h * 4.5) * (1.0 - 0.55 * n);
                col += float3(0.22, 0.20, 0.15) * cloudBreak;

                // Seamless blend into exact horizon mist color
                col = lerp(haze, col, smoothstep(-0.022, 0.072, d.y));
                return half4((half3)col, 1.0h);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
