// Hạt sáng (URP) cho hiệu ứng chiêu (Phase 11.2): lửa, nước, tia sáng, tia lửa thép, khói tím...
// Màu lấy từ màu đỉnh (vertex color, HDR > 1 thì Bloom làm tỏa sáng) nhân độ đậm (kênh alpha) của texture
// tạo bằng code (GlowFx: chấm mềm / vòng / vệt / sao 4 cánh trong 1 tấm). Trộn kiểu premultiplied (One, OneMinusSrcAlpha):
// TEXCOORD1.x = độ đục của hạt — 0 = cộng sáng thuần (tia lửa, lõi), > 0 = che bớt nền phía sau (thân lửa cam,
// nước xanh, khói tím tối) nên vẫn rõ màu trên nền trời sáng ban ngày. Cả màn chỉ 1 lần vẽ cho mọi hạt.
// Không nhận ánh sáng, không đổ bóng, không ghi chiều sâu.
Shader "PawFit/GlowAdd"
{
    Properties
    {
        [MainTexture] _MainTex ("Atlas", 2D) = "white" {}
        _Gain ("Gain", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "GlowAdd"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half _Gain;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float2 opacity : TEXCOORD1;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float opacity : TEXCOORD1;
                float4 color : COLOR;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                o.opacity = saturate(v.opacity.x);
                o.color = v.color;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                // alpha của đỉnh = độ mờ dần của hạt; nhân thẳng vào màu (premultiplied)
                half m = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a * saturate(i.color.a);
                return half4(i.color.rgb * (m * _Gain), m * i.opacity);
            }
            ENDHLSL
        }
    }
}
