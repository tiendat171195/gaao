// 23/12 — khói bếp + sương sớm trên mặt hồ (GardenMist). Tấm mềm trộn alpha, không cần ảnh độ sâu nên nhẹ máy.
// Pháp tuyến đỉnh: y > 0,5 = tấm sương nằm ngang trên mặt nước (vân sương lấy theo tọa độ mặt đất, trôi theo gió); còn lại = cụm khói quay về camera
// (x = số riêng từng cụm để vân khói không giống nhau; z khác 0 = độ cao mặt đất + 200: khói tan dần khi xuống sát đất). Màu đỉnh RGB = màu khói, A = độ đậm. Sáng theo nắng + trời: sớm ngả vàng, đêm tối lại.
Shader "PawAI/Mist"
{
    Properties
    {
        _NoiseTex ("Noise (R wisps, A swell)", 2D) = "gray" {}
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
                half4 kind : TEXCOORD2;   // x = 1 tấm sương, y = sương xa, z = cách mặt đất (1 = xa đất), w = 1 cuộn to mềm
                half4 color : COLOR;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                float3 p = TransformObjectToWorld(v.positionOS.xyz);
                bool sheet = v.normalOS.y > 0.5;
                float t = _Time.y;
                o.positionCS = TransformWorldToHClip(p);
                // sương: vân hơi dài theo chiều gió, trôi chậm; khói: vân riêng từng cụm, cuộn chậm lên trên
                float2 w = normalize(_PawAIWind.xz + float2(1e-4, 0.0));
                // tấm sương lớn (biển mây trong thung lũng, đi dạo): z = độ phóng vân (nhỏ hơn 1 = cuộn to, mềm)
                float k = v.normalOS.z > 0.01 ? v.normalOS.z : 1.0;
                float2 n = sheet ? float2(dot(p.xz, w) * 0.11 * k - t * 0.009 * (0.4 + 0.6 * k), dot(p.xz, float2(-w.y, w.x)) * 0.16 * k) + v.normalOS.x
                                 : v.uv0 * 0.42 + float2(v.normalOS.x, v.normalOS.x * 0.37 - t * 0.022);
                o.uvNoise = float4(v.uv0, n);
                Light sun = GetMainLight();
                o.light = (SampleSH(float3(0.0, 1.0, 0.0)) * 0.85 + sun.color * 0.42) * (sheet ? 1.55 : 1.0);   // sương mỏng nên hứng nắng sáng hơn khói
                o.kind = half4(sheet ? 1.0 : 0.0, ComputeFogFactor(o.positionCS.z), !sheet && abs(v.normalOS.z) > 0.5 ? (p.y - (v.normalOS.z - 200.0)) * 1.1 : 1.0, sheet && v.normalOS.z > 0.01 ? 1.0 : 0.0);
                o.color = v.color;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 d = i.uvNoise.xy * 2.0 - 1.0;
                half round = saturate(1.0 - dot(d, d));
                half big = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, i.uvNoise.zw).a;
                // khói: chỉ vân lớn, mềm (vân mịn làm khói lợn cợn như bọt). Sương: cuộn ~1 m (R) bẻ cong theo vân lớn, có khoảng hở nhìn thấy mặt nước
                float2 q = lerp(i.uvNoise.zw * 1.7 + 0.31, i.uvNoise.zw + half2(big - 0.5, 0.5 - big) * 0.3, i.kind.x);
                half4 s = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, q);
                half puff = round * smoothstep(0.62, 1.25, big * 0.6 + s.a * 0.4 + round * 0.85);      // khói: rìa xù theo vân, giữa đặc
                half sheet = round * smoothstep(0.4, 0.72, s.r * 0.62 + big * 0.38);                   // sương: từng cuộn loãng, tan dần ra bờ
                half sea = saturate(round * 1.6) * smoothstep(0.25, 0.8, s.a * 0.5 + big * 0.5);       // biển mây: chỉ vân lớn, đặc ở giữa
                sheet = lerp(sheet, sea, i.kind.w);
                half alpha = lerp(puff, sheet, i.kind.x) * i.color.a * smoothstep(0.0, 1.0, i.kind.z);
                half3 c = i.color.rgb * i.light;
                return half4(MixFog(c, i.kind.y), alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
