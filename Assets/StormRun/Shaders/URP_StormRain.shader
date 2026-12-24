Shader "EndlessInSea/URP Storm-Run Driving Rain"
{
    Properties
    {
        _RainAlpha ("Rain Opacity", Range(0.0, 1.0)) = 0.52
        _StreakWidth ("Streak Width (m)", Float) = 0.014
        _StreakLength ("Streak Length Scale", Float) = 0.020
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
                // positionOS.xyz = random seed (0..1) per raindrop
                // uv0.x = random speed/alpha variant k (0..1), uv0.y = longitudinal endpoint (-0.5..+0.5)
                // uv1.x = transverse width side (-1..+1)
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
                float along = IN.uv0.y; // -0.5 .. +0.5
                float side = IN.uv1.x;  // -1 .. +1

                // Exact Storm-Run wind-slanted rain volume wrapping seamlessly around the camera!
                float3 boxSize = float3(38.0, 24.0, 38.0);
                float3 wind = float3(7.0 + k * 2.2, -25.0 - k * 7.0, -5.5);

                float3 rel = frac((s * boxSize + wind * _StormTime - _WorldSpaceCameraPos) / boxSize);
                float3 centerWS = (rel - 0.5) * boxSize + _WorldSpaceCameraPos;

                // Keep rain cleanly above sea level
                float dist = distance(_WorldSpaceCameraPos, centerWS);
                float3 viewDir = normalize(_WorldSpaceCameraPos - centerWS);
                float3 windDir = normalize(wind);
                float3 rightDir = normalize(cross(viewDir, windDir));

                float streakLen = (_StreakLength + 0.011 * k);
                float3 worldPos = centerWS
                                + wind * (along * streakLen)
                                + rightDir * (side * _StreakWidth * (0.75 + 0.6 * k));

                float distMask = smoothstep(1.1, 3.0, dist) * (1.0 - smoothstep(10.5, 22.0, dist));
                float alpha = distMask * (0.10 + k * 0.34) * _RainAlpha * max(0.0, _StormRainStrength);

                float3 rainCol = float3(0.62, 0.76, 0.86) + _StormFlash * 0.38;

                OUT.positionCS = TransformWorldToHClip(worldPos);
                OUT.color = half4((half3)rainCol, (half)alpha);
                OUT.fadeUV = float2(side, along + 0.5);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                // Soft tapered streak ends & core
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
