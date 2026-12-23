// 23/12 — khói bếp + sương sớm trên mặt hồ (GardenMist). Tấm mềm trộn alpha, không cần ảnh độ sâu nên nhẹ máy.
// Pháp tuyến đỉnh: y > 0,5 = tấm sương nằm ngang trên mặt nước (vân sương lấy theo tọa độ mặt đất, trôi theo gió); còn lại = cụm khói quay về camera
// (x = số riêng từng cụm để vân khói không giống nhau). Màu đỉnh RGB = màu khói, A = độ đậm. Sáng theo nắng + trời: sớm ngả vàng, đêm tối lại.
Shader "PawAI/Mist"
{
    Properties
    {
        _NoiseTex ("Noise (A swell)", 2D) = "gray" {}
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+3" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "PawAIScenery.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _NoiseTex_ST;
            CBUFFER_END

            TEXTURE2D(_NoiseTex);
            SAMPLER(sampler_NoiseTex);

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
                float4 uvNoise : TEXCOORD0;
                float3 light : TEXCOORD1;
                half2 kind : TEXCOORD2;   // x = 1 tấm sương, y = sương xa
                half4 color : COLOR;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                float3 p = TransformObjectToWorld(v.positionOS.xyz);
                bool sheet = v.normalOS.y > 0.5;
                float t = _Time.y;
                o.positionCS = TransformWorldToHClip(p);
                // sương: vân kéo dài theo chiều gió thành dải; khói: vân riêng từng cụm, cuộn chậm lên trên
                float2 w = normalize(_PawAIWind.xz + float2(1e-4, 0.0));
                float2 n = sheet ? float2(dot(p.xz, w) * 0.09 - t * 0.008, dot(p.xz, float2(-w.y, w.x)) * 0.22) + v.normalOS.x
                                 : v.uv0 * 0.42 + float2(v.normalOS.x, v.normalOS.x * 0.37 - t * 0.022);
                o.uvNoise = float4(v.uv0, n);
                Light sun = GetMainLight();
                o.light = (SampleSH(float3(0.0, 1.0, 0.0)) * 0.85 + sun.color * 0.42) * (sheet ? 1.3 : 1.0);   // sương mỏng nên hứng nắng sáng hơn khói
                o.kind = half2(sheet ? 1.0 : 0.0, ComputeFogFactor(o.positionCS.z));
                o.color = v.color;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 d = i.uvNoise.xy * 2.0 - 1.0;
                half round = saturate(1.0 - dot(d, d));
                // chỉ dùng vân lớn, mềm (A): vân mịn làm sương lợn cợn như bọt
                half n = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, i.uvNoise.zw).a * 0.6 + SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, i.uvNoise.zw * 1.7 + 0.31).a * 0.4;
                half puff = round * smoothstep(0.62, 1.25, n + round * 0.85);           // khói: rìa xù theo vân, giữa đặc
                half sheet = round * smoothstep(0.47, 0.7, n);                          // sương: từng dải loãng có khoảng hở, tan dần ra bờ
                half alpha = lerp(puff, sheet, i.kind.x) * i.color.a;
                half3 c = i.color.rgb * i.light;
                return half4(MixFog(c, i.kind.y), alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
