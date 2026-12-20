Shader "EndlessInSea/URP Tactical Energy Shield"
{
    Properties
    {
        [HDR] _RimColor ("Rim Glow Color", Color) = (0.14, 0.94, 1.0, 1.0)
        [HDR] _HexColor ("Hex Grid Color", Color) = (0.28, 0.98, 1.0, 1.0)
        [HDR] _CoreTint ("Interior Tint", Color) = (0.04, 0.42, 0.65, 1.0)
        [HDR] _WarningColor ("Warning Color", Color) = (1.0, 0.64, 0.12, 1.0)
        [HDR] _HitColor ("Impact Flash Color", Color) = (0.85, 0.99, 1.0, 1.0)

        _FresnelPower ("Fresnel Power", Range(1.2, 6.0)) = 3.1
        _RimIntensity ("Rim Intensity", Range(0.2, 3.0)) = 1.45
        _CenterOpacity ("Center Opacity", Range(0.0, 0.25)) = 0.018

        _HexScale ("Hex Grid Scale", Range(4.0, 28.0)) = 13.5
        _HexLineWidth ("Hex Line Width", Range(0.015, 0.14)) = 0.048
        _HexOpacity ("Hex Grid Opacity", Range(0.0, 1.5)) = 0.58

        _ScanSpeed ("Scan Wave Speed", Range(0.0, 4.0)) = 1.35
        _ScanWidth ("Scan Wave Width", Range(0.03, 0.35)) = 0.12

        _WaterlineCutoff ("Waterline Local Y", Range(-0.5, 0.1)) = -0.22
        _WaterlineSoftness ("Waterline Softness", Range(0.01, 0.2)) = 0.065
        _WaterlineGlow ("Waterline Ring Glow", Range(0.0, 2.5)) = 1.15

        _DeployProgress ("Deploy Progress", Range(0.0, 1.0)) = 1.0
        _WarningFactor ("Warning Factor", Range(0.0, 1.0)) = 0.0
        _HitFlash ("Hit Flash", Range(0.0, 1.0)) = 0.0
        _RechargePos ("Recharge Wave Pos", Range(-1.5, 1.5)) = -1.5
        _Dissolve ("Shatter Dissolve", Range(0.0, 1.0)) = 0.0
        _OverallAlpha ("Overall Alpha", Range(0.0, 1.0)) = 1.0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent+20"
            "IgnoreProjector" = "True"
        }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _RimColor;
            half4 _HexColor;
            half4 _CoreTint;
            half4 _WarningColor;
            half4 _HitColor;
            half _FresnelPower;
            half _RimIntensity;
            half _CenterOpacity;
            half _HexScale;
            half _HexLineWidth;
            half _HexOpacity;
            half _ScanSpeed;
            half _ScanWidth;
            half _WaterlineCutoff;
            half _WaterlineSoftness;
            half _WaterlineGlow;
            half _DeployProgress;
            half _WarningFactor;
            half _HitFlash;
            half _RechargePos;
            half _Dissolve;
            half _OverallAlpha;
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
            float3 normalOS   : TEXCOORD3;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        float2 PosMod(float2 x, float2 y)
        {
            return x - y * floor(x / y);
        }

        // Crisp 2D Hexagonal Honeycomb SDF -> returns (edgeDist, cellHash)
        float2 EvalHexGrid(float2 p)
        {
            const float2 s = float2(1.0, 1.7320508);
            const float2 hs = s * 0.5;
            float2 a = PosMod(p, s) - hs;
            float2 b = PosMod(p - hs, s) - hs;

            float2 gv = dot(a, a) < dot(b, b) ? a : b;
            float2 id = p - gv;

            float2 ag = abs(gv);
            float hexDist = max(dot(ag, normalize(s)), ag.x);
            float edge = 0.5 - hexDist;

            float cellHash = frac(sin(dot(floor(id * 2.0 + 0.5), float2(127.1, 311.7))) * 43758.5453);
            return float2(edge, cellHash);
        }

        // Seamless triplanar-blended hex pattern on ellipsoid (zero pole pinching, crisp everywhere)
        float2 EvalTriplanarHex(float3 posOS, float3 normalOS, float scale)
        {
            // Slightly stretch coordinates so hexes appear equilateral on an elongated boat dome
            float3 p = posOS * float3(1.0, 0.85, 1.65) * scale;
            float3 w = max(abs(normalize(normalOS)), float3(0.0001, 0.0001, 0.0001));
            w = pow(w, 4.0);
            w /= max(0.0001, w.x + w.y + w.z);

            float2 hx = EvalHexGrid(p.zy);
            float2 hy = EvalHexGrid(p.xz);
            float2 hz = EvalHexGrid(p.xy);

            float edge = hx.x * w.x + hy.x * w.y + hz.x * w.z;
            float hash = hx.y * w.x + hy.y * w.y + hz.y * w.z;
            return float2(edge, hash);
        }

        Varyings ShieldVert(Attributes IN)
        {
            Varyings OUT;
            UNITY_SETUP_INSTANCE_ID(IN);
            UNITY_TRANSFER_INSTANCE_ID(IN, OUT);

            // Subtle breathing displacement along normal during hit flash or deploy
            float3 posOS = IN.positionOS.xyz;
            float pulseDisp = _HitFlash * 0.025 * sin(_Time.y * 42.0 + posOS.z * 14.0);
            posOS += normalize(IN.normalOS) * pulseDisp;

            OUT.posOS = IN.positionOS.xyz;
            OUT.normalOS = IN.normalOS;
            OUT.positionWS = TransformObjectToWorld(posOS);
            OUT.positionCS = TransformWorldToHClip(OUT.positionWS);
            OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
            return OUT;
        }

        half4 EvalShieldFragment(Varyings IN, half isBackFace)
        {
            // Normalized dome coordinates (unit sphere OS ranges [-0.5, +0.5])
            float yOS = IN.posOS.y;
            float zOS = IN.posOS.z;

            // 1. Clean waterline base cutout + glowing sea-surface energy skirt
            float baseMask = smoothstep(_WaterlineCutoff - _WaterlineSoftness, _WaterlineCutoff + _WaterlineSoftness, yOS);
            if (baseMask <= 0.003)
                discard;

            // 2. Activation deployment sweep from waterline up to canopy top
            float deployLine = lerp(_WaterlineCutoff - 0.05, 0.56, _DeployProgress);
            float deployMask = 1.0 - smoothstep(deployLine - 0.07, deployLine + 0.02, yOS);
            float depD = (yOS - deployLine) * 24.0;
            float deployRing = exp(-(depD * depD)) * step(0.01, _DeployProgress) * step(_DeployProgress, 0.995);
            if (deployMask <= 0.003)
                discard;

            // 3. View-dependent Schlick Fresnel (crystal-clear interior, brilliant tactical rim)
            half3 N = normalize(IN.normalWS) * (isBackFace > 0.5h ? -1.0h : 1.0h);
            half3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));
            half ndotv = saturate(dot(N, V));
            half oneMinusNdotV = max(0.0001h, 1.0h - ndotv);
            half fresnel = pow(oneMinusNdotV, _FresnelPower);
            half tightRim = pow(oneMinusNdotV, _FresnelPower * 2.1h);

            // 4. Procedural Triplanar Hexagonal Forcefield Grid
            float2 hex = EvalTriplanarHex(IN.posOS, IN.normalOS, _HexScale);
            float hexEdge = 1.0 - smoothstep(_HexLineWidth * 0.35, _HexLineWidth, hex.x);
            float cellHash = hex.y;

            // Shatter dissolve per-hex cell on impact block
            if (_Dissolve > 0.001)
            {
                float cellGate = cellHash * 0.72 + (0.5 - yOS) * 0.28;
                float dissolveEdge = smoothstep(_Dissolve - 0.14, _Dissolve, cellGate);
                if (dissolveEdge <= 0.01)
                    discard;
                // Bright plasma edge right as each hex shatters
                float crackGlow = (1.0 - dissolveEdge) * 2.2;
                hexEdge = saturate(hexEdge + crackGlow);
            }

            // 5. Continuous upward energy scan wave + gentle cell shimmer
            float scanCoord = frac(yOS * 1.15 - _Time.y * _ScanSpeed * 0.38);
            float scanD = (scanCoord - 0.5) / max(0.02, _ScanWidth);
            float scanBand = exp(-(scanD * scanD));
            float cellShimmer = 0.55 + 0.45 * sin(_Time.y * 2.8 + cellHash * 18.0 + zOS * 6.0);

            // 6. Bow-to-stern recharge wave on Shield timer extension
            float rechD = (zOS - _RechargePos) * 7.5;
            float rechargeBand = exp(-(rechD * rechD));

            // 7. Waterline glowing contact rim where dome meets Persian Gulf waves
            float wlD = (yOS - (_WaterlineCutoff + 0.03)) * 16.0;
            float waterlineBand = exp(-(wlD * wlD)) * _WaterlineGlow;

            // 8. Dynamic color palette (Electric Naval Cyan -> Amber Warning -> White-Cyan Impact)
            half warnPulse = _WarningFactor * (0.55h + 0.45h * sin(_Time.y * 14.0));
            half3 activeRimCol = lerp(_RimColor.rgb, _WarningColor.rgb, warnPulse);
            half3 activeHexCol = lerp(_HexColor.rgb, _WarningColor.rgb * 1.15h, warnPulse);
            half3 activeCoreCol = lerp(_CoreTint.rgb, _WarningColor.rgb * 0.5h, warnPulse);

            // Keep center crystal-clear over the boat; concentrate hex grid along rim, scanline, and recharge wave
            half hexVisibility = saturate(fresnel * 0.88h + scanBand * 0.55h + rechargeBand * 0.95h + _HitFlash * 0.95h + 0.06h);
            half hexContribution = hexEdge * _HexOpacity * hexVisibility * (0.72h + 0.28h * cellShimmer);

            half3 col = activeCoreCol * (_CenterOpacity * 1.6h)
                      + activeRimCol * (fresnel * _RimIntensity)
                      + half3(0.88h, 0.99h, 1.0h) * (tightRim * 0.85h)
                      + activeHexCol * (hexContribution * 1.35h)
                      + activeHexCol * (scanBand * (0.20h + fresnel * 0.55h))
                      + half3(0.75h, 0.98h, 1.0h) * (waterlineBand * (0.45h + fresnel * 0.65h))
                      + half3(0.85h, 1.0h, 1.0h) * (deployRing * 1.8h + rechargeBand * 1.35h);

            // White-cyan plasma surge on mine/missile block
            col = lerp(col, _HitColor.rgb * 1.75h, saturate(_HitFlash * (0.65h + hexEdge * 0.45h)));

            half alpha = _CenterOpacity
                       + fresnel * 0.62h
                       + tightRim * 0.28h
                       + hexContribution * 0.52h
                       + scanBand * (0.07h + fresnel * 0.18h)
                       + waterlineBand * 0.40h
                       + deployRing * 0.72h
                       + rechargeBand * 0.46h
                       + _HitFlash * 0.42h;

            // Back-face inner shell is subtle (26%) to create rich volumetric depth without muddying the boat
            if (isBackFace > 0.5h)
            {
                col *= 0.65h;
                alpha *= 0.24h;
            }

            alpha = saturate(alpha) * baseMask * deployMask * _OverallAlpha * (1.0h - _Dissolve * 0.75h);
            return half4(col, alpha);
        }
        ENDHLSL

        // Pass 1: Subtle inner hollow-dome shell (back faces)
        Pass
        {
            Name "ShieldInnerShell"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex ShieldVert
            #pragma fragment FragBack
            #pragma multi_compile_instancing

            half4 FragBack(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                return EvalShieldFragment(IN, 1.0h);
            }
            ENDHLSL
        }

        // Pass 2: Primary outer holographic Fresnel + Hex Grid barrier (front faces)
        Pass
        {
            Name "ShieldOuterShell"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex ShieldVert
            #pragma fragment FragFront
            #pragma multi_compile_instancing

            half4 FragFront(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                return EvalShieldFragment(IN, 0.0h);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
