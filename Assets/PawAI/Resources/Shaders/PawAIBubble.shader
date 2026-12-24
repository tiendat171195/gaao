// Bong bóng xà phòng (24/12, Dat: "đồ chơi bong bóng cũng đang xấu"): vỏ trong suốt nhìn xuyên qua được, mép rõ, màng loang màu cầu vồng trôi chậm,
// đốm nắng ở phía mặt trời + đốm hắt ngược ở đáy như bong bóng thật. Trộn premultiplied (One, OneMinusSrcAlpha). Không đổ bóng, không ghi chiều sâu.
Shader "PawAI/Bubble"
{
    Properties
    {
        _Seed ("Seed", Float) = 0
        _Tint ("Tint", Color) = (0.86, 0.95, 1, 1)
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Bubble"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Seed;
                half4 _Tint;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 film : TEXCOORD2;   // hướng trong khung bong bóng: màng xà phòng chảy theo bong bóng
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.film = v.normalOS;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS), v = normalize(GetWorldSpaceViewDir(i.positionWS)), f = normalize(i.film);
                Light sun = GetMainLight();
                half edge = 1.0 - saturate(dot(n, v));
                // độ dày màng: dày dần xuống đáy, gợn theo thời gian → dải màu giao thoa
                float t = _Time.y * 0.35 + _Seed;
                float swirl = sin(f.x * 4.1 + t) + sin(f.z * 5.3 - t * 1.3 + f.y * 3.0) + 0.6 * sin((f.x + f.z) * 8.0 + t * 0.7);
                float thick = 1.1 * edge - 0.35 * f.y + 0.13 * swirl;
                half3 rainbow = 0.5 + 0.5 * cos(6.2832 * (thick * 1.35 + half3(0.0, 0.33, 0.67)));
                half3 day = saturate(sun.color * 0.55 + SampleSH(n) * 0.9);   // đêm thì vỏ cũng tối theo
                half rim = pow(edge, 2.6);
                half body = 0.05 + 0.2 * edge + 0.62 * rim;
                half3 c = lerp(_Tint.rgb, rainbow * 1.25, 0.35 + 0.4 * edge) * day * body;
                // nắng: đốm gọn phía mặt trời, và ảnh ngược của nó hắt ở thành trong phía đối diện
                float3 h = normalize(sun.direction + v), back = normalize(v - sun.direction * 0.92);
                half glint = smoothstep(0.985, 0.995, dot(n, h)) + 0.45 * smoothstep(0.972, 0.993, dot(n, back));
                c += sun.color * glint * 1.2;
                return half4(c, saturate(body * 0.55 + glint * 0.8));
            }
            ENDHLSL
        }
    }
    FallBack Off
}
