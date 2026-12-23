// Vườn sống động — vệt nắng xuyên tán cây (god ray giả, nhẹ máy): tấm dải cộng sáng, mềm 2 mép (UV0.x 0..1 ngang),
// đậm ở trên (UV0.y = 1, sát tán cây) tan dần xuống đất (UV0.y = 0). Trong 1 tấm là nhiều tia mảnh đậm nhạt xen nhau, trôi chậm theo lá lay
// (22/12: trước là 1 tấm trắng đục đều + chấm to, nhìn như lớp sương dán lên cỏ). Bụi phấn trong nắng: GardenAtmosphere.EmitMotes.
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

            float ShaftNoise(float x)
            {
                float i = floor(x), f = frac(x);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(frac(sin(i * 127.1) * 43758.5453), frac(sin((i + 1.0) * 127.1) * 43758.5453), f);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                if (_Intensity <= 0.001) return 0;
                float t = _Time.y;
                half across = smoothstep(0.0, 0.3, i.uv.x) * smoothstep(1.0, 0.7, i.uv.x);
                half down = smoothstep(0.0, 0.8, i.uv.y) * smoothstep(1.0, 0.8, i.uv.y);
                // tia mảnh lọt qua kẽ lá: 2 lớp vân ngang trôi ngược nhau (lá đung đưa che bớt nắng)
                float seed = i.color.a * 37.0;
                half rays = smoothstep(0.42, 0.85, ShaftNoise(i.uv.x * 6.0 + seed + t * 0.07)) + 0.6 * smoothstep(0.45, 0.9, ShaftNoise(i.uv.x * 15.0 + seed * 3.0 - t * 0.11));
                half a = across * down * rays * i.color.a * i.fade * _Intensity;
                half3 col = _Color.rgb * half3(1.0, 0.86, 0.5) * i.color.rgb * (a * 0.1);   // vàng ấm, rất nhẹ: cộng trắng lên lá thành ra khói
                col = MixFogColor(col, half3(0, 0, 0), i.fogFactor);
                return half4(col, 0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
