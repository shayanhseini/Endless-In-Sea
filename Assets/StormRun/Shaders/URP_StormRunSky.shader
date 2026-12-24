Shader "EndlessInSea/URP Storm-Run Skybox"
{
    Properties
    {
        _CloudsFallback ("Storm Clouds Texture", 2D) = "gray" {}
        _BoltFallback ("Lightning Bolt Fallback", 2D) = "black" {}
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
            TEXTURE2D(_StormBoltTex);
            SAMPLER(sampler_StormBoltTex);
            TEXTURE2D(_CloudsFallback);
            SAMPLER(sampler_CloudsFallback);

            float  _StormMode;
            float  _StormTime;
            float  _StormFlash;
            float3 _StormStrikeDir;
            float4 _StormHazeColor; // Linear space via Shader.SetGlobalColor — matches RenderSettings.fogColor 1:1!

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
                float flash = stormOn ? _StormFlash : 0.0;
                float3 strike = stormOn ? _StormStrikeDir : normalize(float3(-0.32, 0.20, 0.92));
                float3 hazeLin = stormOn
                    ? _StormHazeColor.rgb
                    : StormSrgbToLinear(float3(0.46, 0.54, 0.62));

                // Dual-layer domain-warped storm cloud canopy (ported from StarKnightt/storm-run/src/sky.js)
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
                float fall = exp(-h * 5.8);
                float dist = length(d - strike);
                float scatter = exp(-dist * 4.5);

                // Dramatic storm clouds balanced nicely for the Persian Gulf ocean horizon
                float3 skySrgb = float3(0.065, 0.105, 0.165)
                               + float3(0.215, 0.268, 0.330) * n
                               + float3(0.265, 0.335, 0.395) * fall * (1.0 - 0.70 * n);
                skySrgb += float3(0.68, 0.80, 1.0) * flash * (0.048 + 0.23 * n + scatter * (0.34 + 0.56 * n));

                float3 colLin = StormSrgbToLinear(skySrgb);

                // Crisp Forked Lightning Bolt on flash
                if (flash > 0.015)
                {
                    float3 strikeFlat = normalize(float3(strike.x, 0.0, strike.z));
                    float x = dot(d.xz, float2(strikeFlat.z, -strikeFlat.x));
                    float2 boltUV = float2(0.5 + x * 1.27, 1.0 - d.y * 1.97);
                    if (dot(d, strike) > 0.68 && abs(x) < 0.39 && boltUV.y > 0.0 && boltUV.y < 1.0)
                    {
                        float boltLight = SAMPLE_TEXTURE2D(_StormBoltTex, sampler_StormBoltTex, boltUV).r
                                        * smoothstep(0.0, 0.035, 1.0 - boltUV.y)
                                        * (1.0 - smoothstep(0.50, 1.0, 1.0 - boltUV.y));
                        colLin += float3(0.58, 0.82, 1.35) * (boltLight * 2.5 + 0.16 * exp(-abs(x) * 26.0)) * flash;
                    }
                }

                // Tight, crisp horizon seam blend ONLY at the very edge of the sea (no milky grey fog band!)
                colLin = lerp(hazeLin, colLin, smoothstep(-0.008, 0.042, d.y));
                return half4((half3)colLin, 1.0h);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
