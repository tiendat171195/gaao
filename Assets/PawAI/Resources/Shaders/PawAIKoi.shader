// 23/12 — cá koi trong hồ sen (GardenKoi, ảnh Koi.png). Vẽ SAU mặt nước: mặt nước không ghi độ sâu nên cá nằm dưới vẫn qua phép thử, còn lá súng, đá, bờ
// đã vẽ trước thì che cá đúng. Cá tự mờ dần + ngả xanh theo độ sâu, nhìn xiên ra xa thì chìm vào ánh trời soi trên mặt nước, mưa lấm tấm thì mờ bớt.
// Màu đỉnh: RGB = nhuộm (0 = bóng cá dưới đáy), A = độ đậm. Đèn đá, lồng đèn ban đêm soi được cá.
Shader "PawAI/Koi"
{
    Properties
    {
        _MainTex ("Koi atlas (4 fish, alpha = shape)", 2D) = "white" {}
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-8" "IgnoreProjector" = "True" }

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
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _FORWARD_PLUS _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #include "PawAIScenery.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
            CBUFFER_END

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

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
                float3 normalWS : TEXCOORD1;
                half4 color : COLOR;
                float3 uvFog : TEXCOORD2;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                float3 p = TransformObjectToWorld(v.positionOS.xyz);
                // mặt nước gợn bẻ cong ánh sáng: hình cá rung rinh nhẹ, càng sâu càng rung
                float deep = saturate((_PawAIWater.x - p.y) * 3.0);
                p.xz += float2(sin(_Time.y * 1.9 + p.z * 9.0), cos(_Time.y * 1.6 + p.x * 8.0)) * 0.006 * deep;
                o.positionWS = p;
                o.positionCS = TransformWorldToHClip(p);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.color = v.color;
                o.uvFog = float3(v.uv0, ComputeFogFactor(o.positionCS.z));
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uvFog.xy);
                float depth = max(0.0, _PawAIWater.x - i.positionWS.y);
                half3 c = PawAILight(tex.rgb * i.color.rgb, i.positionWS, normalize(i.normalWS), i.positionCS, 0.5, 0.0, 0.0);
                c *= lerp(half3(1.0, 1.0, 1.0), half3(0.45, 0.82, 0.78), saturate(depth * 2.0));   // nước ăn bớt màu đỏ
                half nv = saturate(GetWorldSpaceNormalizeViewDir(i.positionWS).y);
                half seen = lerp(0.96, 0.3, smoothstep(0.02, 0.62, depth)) * (1.0 - 0.85 * pow(1.0 - nv, 4.0)) * (1.0 - 0.35 * saturate(_PawAIWeather.x));
                return half4(MixFog(c, i.uvFog.z), tex.a * i.color.a * seen);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
