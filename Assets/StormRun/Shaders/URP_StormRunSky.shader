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
            float3 _StormBeaconPos;
            float3 _StormBeamDir;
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

            // Analytical volumetric lighthouse searchlight cone (Linear-calibrated for ACES Filmic!)
            float3 EvalBeaconShaftLinear(float3 rd, float tMax)
            {
                float3 oc = _WorldSpaceCameraPos - _StormBeaconPos;
                float a = dot(oc, _StormBeamDir);
                float b = dot(rd, _StormBeamDir);
                float den = max(0.0001, 1.0 - b * b);
                float t = clamp((a * b - dot(oc, rd)) / den, 0.0, tMax);
                float l = a + b * t;
                float width = max(2.0, 2.0 + max(l, 0.0) * 0.055);
                float q = length(oc + rd * t - _StormBeamDir * l) / width;
                float q2 = q * q;
                float energy = (0.46 * exp(-q2 * 1.98) + 0.085 * exp(-q2 * 0.18))
                             * smoothstep(0.0, 10.0, l)
                             * exp(-max(l, 0.0) * 0.0028);
                return float3(1.15, 0.78, 0.34) * (energy * min(1.0, t * 0.08));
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
                    : StormSrgbToLinear(float3(0.252, 0.317, 0.392));

                // Dual-layer domain-warped storm cloud canopy (exact port of storm-run/src/sky.js)
                float az = atan2(d.x, max(abs(d.z), 0.0001) * (d.z >= 0.0 ? 1.0 : -1.0)) * 0.159155;
                float h = max(0.0, d.y);
                float2 uv = float2(0.713 + az + t * 0.0022, 0.505 + asin(min(0.999, h)) * 0.41);

                // Always sample _CloudsFallback safely in Edit Mode and _StormCloudsTex when bound at runtime
                float low = stormOn
                    ? SAMPLE_TEXTURE2D(_StormCloudsTex, sampler_StormCloudsTex, uv * float2(1.0, 1.16) - float2(t * 0.0036, 0.06)).g
                    : SAMPLE_TEXTURE2D(_CloudsFallback, sampler_CloudsFallback, uv * float2(1.0, 1.16) - float2(t * 0.0036, 0.06)).g;
                float cloud = stormOn
                    ? SAMPLE_TEXTURE2D(_StormCloudsTex, sampler_StormCloudsTex, uv + float2(low - 0.5, low - 0.5) * 0.043).g
                    : SAMPLE_TEXTURE2D(_CloudsFallback, sampler_CloudsFallback, uv + float2(low - 0.5, low - 0.5) * 0.043).g;

                float n = smoothstep(0.285, 0.81, cloud * 0.74 + low * 0.26);
                float fall = exp(-h * 6.5);
                float dist = length(d - strike);
                float scatter = exp(-dist * 4.5);

                // Compute exact storm-run sRGB sky color first, then convert cleanly to Unity Linear space!
                float3 skySrgb = float3(0.032, 0.059, 0.108)
                               + float3(0.190, 0.238, 0.290) * n
                               + float3(0.210, 0.269, 0.310) * fall * (1.0 - 0.76 * n);
                skySrgb += float3(0.68, 0.79, 1.0) * flash * (0.042 + 0.215 * n + scatter * (0.32 + 0.56 * n));

                float3 colLin = StormSrgbToLinear(skySrgb);

                // Crisp electric HDR Forked Lightning Bolt projected into storm sky on flash!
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
                        colLin += float3(0.58, 0.82, 1.35) * (boltLight * 2.6 + 0.16 * exp(-abs(x) * 26.0)) * flash;
                    }
                }

                // Seamless horizon blend into exact Linear _StormHazeColor (zero horizon seam!)
                colLin = lerp(hazeLin, colLin, smoothstep(-0.022, 0.075, d.y));
                if (stormOn)
                {
                    colLin += EvalBeaconShaftLinear(d, 900.0);
                }

                return half4((half3)colLin, 1.0h);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
