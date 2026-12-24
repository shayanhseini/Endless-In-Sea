Shader "EndlessInSea/URP Storm-Run Driving Rain"
{
    Properties
    {
        _RainAlpha ("Rain Opacity", Range(0.0, 1.0)) = 0.44
        _StreakWidth ("Streak Width (m)", Float) = 0.012
        _StreakLength ("Streak Length Scale", Float) = 0.019
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent+30"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Name "StormDrivingRain"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float _StormTime;
            float _StormFlash;
            float _StormRainStrength;

            CBUFFER_START(UnityPerMaterial)
                float _RainAlpha;
                float _StreakWidth;
                float _StreakLength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv0        : TEXCOORD0;
                float2 uv1        : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4  color      : COLOR;
                float2 fadeUV     : TEXCOORD0;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 s = IN.positionOS.xyz;
                float k = IN.uv0.x;
                float along = IN.uv0.y;
                float side = IN.uv1.x;

                float3 boxSize = float3(38.0, 24.0, 38.0);
                float3 wind = float3(7.0 + k * 2.2, -25.0 - k * 7.0, -5.5);

                float3 rel = frac((s * boxSize + wind * _StormTime - _WorldSpaceCameraPos) / boxSize);
                float3 centerWS = (rel - 0.5) * boxSize + _WorldSpaceCameraPos;

                float dist = distance(_WorldSpaceCameraPos, centerWS);
                float3 viewDir = normalize(_WorldSpaceCameraPos - centerWS);
                float3 windDir = normalize(wind);
                float3 rightDir = normalize(cross(viewDir, windDir));

                float streakLen = (_StreakLength + 0.010 * k);
                float3 worldPos = centerWS
                                + wind * (along * streakLen)
                                + rightDir * (side * _StreakWidth * (0.75 + 0.55 * k));

                float distMask = smoothstep(1.4, 3.4, dist) * (1.0 - smoothstep(10.5, 22.0, dist));
                float alpha = distMask * (0.08 + k * 0.28) * _RainAlpha * max(0.0, _StormRainStrength);

                // Linear-calibrated cool storm-silver raindrop sheen (brightens naturally during lightning!)
                float3 rainLin = float3(0.28, 0.42, 0.54) + float3(0.45, 0.56, 0.72) * _StormFlash;

                OUT.positionCS = TransformWorldToHClip(worldPos);
                OUT.color = half4((half3)rainLin, (half)alpha);
                OUT.fadeUV = float2(side, along + 0.5);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float across = 1.0 - abs(IN.fadeUV.x);
                float alongFade = smoothstep(0.0, 0.25, IN.fadeUV.y) * smoothstep(1.0, 0.65, IN.fadeUV.y);
                half a = IN.color.a * (half)(across * alongFade);
                return half4(IN.color.rgb, a);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
