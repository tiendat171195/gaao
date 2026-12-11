// Vườn sống động — vệt nắng xuyên tán cây (god ray giả, nhẹ máy): tấm dải cộng sáng, mềm 2 mép (UV0.x 0..1 ngang),
// đậm ở trên (UV0.y = 1, sát tán cây) nhạt dần xuống đất (UV0.y = 0), lăn tăn bụi phấn trôi trong vệt nắng.
// Mờ đi khi camera nhìn dọc theo tấm (không lộ cạnh), khi tới gần camera, và tắt hẳn khi _Intensity = 0 (đêm, mưa, u ám).
// Màu đỉnh RGB = màu nắng, A = độ đậm riêng từng vệt. GardenAtmosphere đặt _Intensity / _Color theo giờ + thời tiết.
Shader "PawAI/SunShaft"
{
    Properties
    {
        _Color ("Sun color", Color) = (1, 0.92, 0.72, 1)
        _Intensity ("Intensity", Range(0, 2)) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+5" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Intensity;
            CBUFFER_END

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
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half fade : TEXCOORD2;
                half fogFactor : TEXCOORD3;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
                float3 N = normalize(TransformObjectToWorldNormal(v.normalOS));
                float3 V = GetWorldSpaceNormalizeViewDir(positionWS);
                half face = abs(dot(N, V));                        // nhìn chính diện tấm mới thấy rõ
                half nearCam = saturate((distance(positionWS, GetCameraPositionWS()) - 1.5) / 4.0);
                o.fade = smoothstep(0.15, 0.6, face) * nearCam;
                o.positionWS = positionWS;
                o.positionCS = TransformWorldToHClip(positionWS);
                o.color = v.color;
                o.uv = v.uv0;
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            float ShaftHash(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                if (_Intensity <= 0.001) return 0;
                float t = _Time.y;
                half across = smoothstep(0.0, 0.35, i.uv.x) * smoothstep(1.0, 0.65, i.uv.x);
                half down = smoothstep(0.0, 0.55, i.uv.y) * smoothstep(1.0, 0.92, i.uv.y);
                // vệt sáng chập chờn nhẹ (lá đung đưa che bớt nắng)
                half flicker = 0.82 + 0.18 * sin(t * 1.3 + i.positionWS.x * 2.0 + i.uv.x * 5.0);
                // bụi phấn: chấm nhỏ trôi chậm xuống trong vệt nắng
                float2 g = float2(i.uv.x * 14.0, i.uv.y * 22.0 + t * 0.35);
                float2 c = floor(g);
                float2 f = frac(g) - 0.5;
                half mote = ShaftHash(c) > 0.86 ? saturate(1.0 - length(f) * 3.2) : 0.0;
                half a = across * down * flicker * i.color.a * i.fade * _Intensity;
                half3 col = _Color.rgb * i.color.rgb * (a * 0.22 + mote * a * 0.9);
                col = MixFogColor(col, half3(0, 0, 0), i.fogFactor);
                return half4(col, 0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
