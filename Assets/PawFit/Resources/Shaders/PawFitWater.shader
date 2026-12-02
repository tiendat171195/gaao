// Phase 21 — mặt nước hồ + suối + thác (TerrainMesher.PondWater / StreamWater).
// Màu đỉnh: R = độ sâu 0..1 (nông trong xanh ngọc → sâu xanh thẫm, đục dần), G = bọt (sát bờ, thác), B = tốc độ chảy (0 = hồ, > 0 = suối), A = độ đục.
// UV0.x = quãng đường dọc suối (vân nước chảy xuôi dòng). Sóng nhỏ + pháp tuyến từ nhiễu cuộn (_NoiseTex.A), phản chiếu màu trời (_PawFitSkyColor),
// lấp lánh nắng, bọt bờ chập chờn, gợn sóng tròn quanh bé khi bé ở dưới nước (_PawFitRipple). Vẽ trong suốt sau vật đặc nên thấy thân bé chìm dưới nước.
Shader "PawFit/Water"
{
    Properties
    {
        _NoiseTex ("Noise (A)", 2D) = "gray" {}
        _ShallowColor ("Shallow", Color) = (0.22, 0.56, 0.55, 1)
        _DeepColor ("Deep", Color) = (0.03, 0.15, 0.2, 1)
        _FoamColor ("Foam", Color) = (0.93, 0.97, 0.97, 1)
        _WaveStrength ("Wave normal strength", Range(0, 3)) = 1.2
        _Sparkle ("Sun sparkle", Range(0, 4)) = 2.2
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-10" "IgnoreProjector" = "True" }

        HLSLINCLUDE
        #include "PawFitScenery.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _NoiseTex_ST;
            half4 _ShallowColor;
            half4 _DeepColor;
            half4 _FoamColor;
            half _WaveStrength;
            half _Sparkle;
        CBUFFER_END

        TEXTURE2D(_NoiseTex);
        SAMPLER(sampler_NoiseTex);
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                float2 uv0 : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half4 color : COLOR;
                float2 uv : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                half fogFactor : TEXCOORD3;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
                float t = _Time.y;
                half still = v.color.b > 0.05 ? 0.4 : 1.0;   // suối phẳng hơn, hồ gợn sóng nhẹ
                positionWS.y += (sin(t * 1.3 + positionWS.x * 2.1) * 0.5 + sin(t * 1.7 + positionWS.z * 2.7) * 0.5) * 0.006 * still * (1.0 - v.color.g);
                o.positionWS = positionWS;
                o.positionCS = TransformWorldToHClip(positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.color = v.color;
                o.uv = v.uv0;
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half Height(float2 uv)
            {
                return SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, uv).a;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float t = _Time.y;
                half depth = saturate(i.color.r), foamV = saturate(i.color.g), speed = i.color.b;
                bool stream = speed > 0.05;
                float2 uvA, uvB;
                if (stream)
                {
                    uvA = float2(i.uv.x * 0.9 - t * speed * 0.55, i.uv.y * 0.35);
                    uvB = float2(i.uv.x * 1.6 - t * speed * 0.9, i.uv.y * 0.55 + 0.37);
                }
                else
                {
                    uvA = i.positionWS.xz * 0.32 + float2(t * 0.021, t * 0.013);
                    uvB = i.positionWS.xz * 0.57 - float2(t * 0.017, t * 0.024);
                }
                const float e = 0.012;
                half hA = Height(uvA), hB = Height(uvB);
                float2 grad = float2(Height(uvA + float2(e, 0)) - hA + Height(uvB + float2(e, 0)) - hB,
                                     Height(uvA + float2(0, e)) - hA + Height(uvB + float2(0, e)) - hB) / e;
                // gợn sóng tròn quanh bé (bé lội / bơi / té nước)
                float2 rd = i.positionWS.xz - _PawFitRipple.xz;
                float rdist = length(rd);
                half ring = sin(rdist * 26.0 - t * 7.0) * exp(-rdist * 2.2) * saturate(_PawFitRipple.w);
                grad += (rdist > 1e-3 ? rd / rdist : float2(0, 0)) * ring * 6.0;
                float3 N = normalize(float3(-grad.x * 0.012 * _WaveStrength, 1.0, -grad.y * 0.012 * _WaveStrength));

                float3 V = GetWorldSpaceNormalizeViewDir(i.positionWS);
                Light light = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half shadow = lerp(0.55, 1.0, light.shadowAttenuation);
                half3 baseCol = lerp(_ShallowColor.rgb, _DeepColor.rgb, pow(depth, 0.75));
                baseCol *= (SampleSH(float3(0, 1, 0)) * 0.6 + light.color * shadow * 0.55);
                half fres = pow(1.0 - saturate(dot(N, V)), 4.0);
                half3 sky = _PawFitSkyColor.rgb;
                half3 color = lerp(baseCol, sky, saturate(fres * 0.75 + 0.06));
                half3 H = SafeNormalize(light.direction + V);
                color += light.color * pow(saturate(dot(N, H)), 220.0) * _Sparkle * shadow;
                // bọt: sát bờ chập chờn theo nhiễu, thác / chỗ chảy xiết trắng xóa, vòng sóng quanh bé
                half n = Height(i.positionWS.xz * 1.7 + float2(t * 0.05, -t * 0.04));
                half foam = saturate((foamV + (n - 0.5) * 0.5 - 0.35) * 2.5);
                if (stream) foam = max(foam, saturate(foamV * (0.6 + Height(uvB * 2.0) * 0.8)));
                foam = max(foam, saturate(ring * 1.5) * 0.6);
                color = lerp(color, _FoamColor.rgb * (light.color * shadow * 0.8 + SampleSH(float3(0, 1, 0))), foam);
                half alpha = lerp(0.34, 0.93, pow(depth, 0.7));
                alpha = max(alpha, foam * 0.95) * i.color.a;
                alpha = saturate(alpha + fres * 0.25);
                color = MixFog(color, i.fogFactor);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
