// Phase 21 — vòm trời + mây (SkyGen). Không sương, không bóng, vẽ trước mọi thứ.
// Vòm: màu đỉnh R = độ cao (0 chân trời → 1 đỉnh trời) → dải màu từ _PawAISkyHorizon tới _PawAISkyTop (DayNightView đổi theo giờ).
// Mây: màu đỉnh G = 1, ảnh _CloudTex (alpha) nhuộm _PawAICloudTint (đêm tối lại, hoàng hôn ửng hồng).
// Núi xa (SkyGen.Mountains): màu đỉnh B > 0 = độ đậm của lớp núi, R = độ cao trong lớp; pha từ chính màu trời nên lúc nào cũng ăn với trời.
Shader "PawAI/Sky"
{
    Properties
    {
        _CloudTex ("Cloud", 2D) = "white" {}
    }

    SubShader
    {
        Tags { "RenderType" = "Background" "RenderPipeline" = "UniversalPipeline" "Queue" = "Background" "PreviewType" = "Skybox" }

        Pass
        {
            Name "Sky"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _CloudTex_ST;
            CBUFFER_END

            TEXTURE2D(_CloudTex);
            SAMPLER(sampler_CloudTex);
            float4 _PawAISkyTop;
            float4 _PawAISkyHorizon;
            float4 _PawAICloudTint;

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
                float3 normalWS : TEXCOORD1;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.color = v.color;
                o.uv = v.uv0;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                if (i.color.g > 0.5)
                {
                    half4 c = SAMPLE_TEXTURE2D(_CloudTex, sampler_CloudTex, i.uv);
                    return half4(c.rgb * _PawAICloudTint.rgb, c.a * 0.92 * i.color.a);
                }
                if (i.color.b > 0.01)
                {
                    // rừng núi nhìn qua lớp không khí dày: sẫm hơn trời, ngả xanh lam; sườn hứng nắng sáng hơn; chân tan vào hơi nước chân trời
                    Light sun = GetMainLight();
                    half lit = saturate(dot(normalize(i.normalWS), sun.direction) * 0.8 + 0.2);
                    half3 air = lerp(_PawAISkyHorizon.rgb, _PawAISkyTop.rgb, 0.55);
                    half3 body = air * half3(0.46, 0.6, 0.62) + sun.color * lit * half3(0.085, 0.09, 0.06);
                    return half4(lerp(_PawAISkyHorizon.rgb, body, i.color.b * smoothstep(0.03, 0.9, i.color.r)), 1.0);
                }
                half h = pow(saturate(i.color.r), 0.55);
                return half4(lerp(_PawAISkyHorizon.rgb, _PawAISkyTop.rgb, h), 1.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
