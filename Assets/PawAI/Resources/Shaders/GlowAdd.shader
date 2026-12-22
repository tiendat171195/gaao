// Hạt sáng (URP) cho hiệu ứng chiêu (Phase 11.2): lửa, nước, tia sáng, tia lửa thép, khói tím...
// Màu lấy từ màu đỉnh (vertex color, HDR > 1 thì Bloom làm tỏa sáng) nhân độ đậm (kênh alpha) của texture
// tạo bằng code (GlowFx: chấm mềm / vòng / vệt / sao 4 cánh trong 1 tấm). Trộn kiểu premultiplied (One, OneMinusSrcAlpha):
// TEXCOORD1.x = độ đục của hạt — 0 = cộng sáng thuần (tia lửa, lõi), > 0 = che bớt nền phía sau (thân lửa cam,
// nước xanh, khói tím tối) nên vẫn rõ màu trên nền trời sáng ban ngày. Cả màn chỉ 1 lần vẽ cho mọi hạt.
// Phase 25: tấm texture 8×2 ô; kênh R = vùng "nóng" (lõi lưỡi lửa, mép vệt chém, lằn móng) → màu đẩy về trắng sáng
// theo _Hot, nên vệt chém cam vẫn có lõi trắng chói như thật.
// 22/12: TEXCOORD1.y = số mét mờ dần khi hạt chạm mặt sân cao _FloorY (0 = không): quầng nổ to khỏi bị mặt sân cắt thành đường thẳng.
// Không nhận ánh sáng, không đổ bóng, không ghi chiều sâu.
Shader "PawAI/GlowAdd"
{
    Properties
    {
        [MainTexture] _MainTex ("Atlas", 2D) = "white" {}
        _Gain ("Gain", Float) = 1
        _Hot ("White-hot core", Range(0, 2)) = 1
        _FloorY ("Soft floor height (world)", Float) = -1000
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
                half _Hot;
                float _FloorY;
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
                float2 opacity : TEXCOORD1;   // x = độ đục, y = độ hiện theo độ cao so với mặt sân
                float4 color : COLOR;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                float3 world = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(world);
                o.uv = v.uv;
                o.opacity = float2(saturate(v.opacity.x), v.opacity.y > 0.0 ? (world.y - _FloorY) / v.opacity.y : 1.0);
                o.color = v.color;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                // alpha của đỉnh = độ mờ dần của hạt; nhân thẳng vào màu (premultiplied)
                half4 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                half m = t.a * saturate(i.color.a) * saturate(i.opacity.y);
                half3 c = i.color.rgb;
                half peak = max(c.r, max(c.g, c.b));
                c = lerp(c, peak.xxx * 1.1h, saturate(t.r * _Hot));   // lõi nóng → trắng, giữ độ sáng HDR
                return half4(c * (m * _Gain), m * i.opacity.x);
            }
            ENDHLSL
        }
    }
}
