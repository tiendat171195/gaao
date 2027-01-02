// Phase 21 — lá cỏ / cánh hoa / lau sậy dựng bằng hình học (FloraGen.Blade, hoa, lau sậy): màu đỉnh, 2 mặt, lay theo gió, dạt ra quanh bé.
// Màu đỉnh RGB = màu, A = độ lay (gốc 0 → ngọn 1). Pháp tuyến gần như hướng lên nên cả khóm sáng mềm, không lốm đốm mặt tối.
Shader "PawAI/Grass"
{
    Properties
    {
        _Translucency ("Translucency", Range(0, 1)) = 0.45
        _Wrap ("Wrap lighting", Range(0, 1)) = 0.6
        _WindScale ("Wind scale", Range(0, 2)) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "PawAIScenery.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half _Translucency;
            half _Wrap;
            half _WindScale;
        CBUFFER_END

        float3 GrassOffset(float3 positionWS, half weight)
        {
            // rẽ cỏ khỏi đường nhìn: chỉ ngọn lá cỏ dại cao. Lá thấp chỉ có 2 tam giác, ngọn đi xa mà lưng lá đứng yên thì lá bè ra thành mảng.
            return PawAIWind(positionWS, weight, _WindScale) + PawAIPetPush(positionWS, weight) + PawAINearPush(positionWS, saturate(weight * 4.0 - 2.0))
                 + PawAIBoardPress(positionWS);
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _FORWARD_PLUS _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                half4 color : COLOR;
                half fogFactor : TEXCOORD2;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
                positionWS += GrassOffset(positionWS, v.color.a);
                o.positionWS = positionWS;
                o.positionCS = TransformWorldToHClip(positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.color = v.color;
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 N = normalize(i.normalWS);
                half3 albedo = PawAIFresh(i.color.rgb);
                half gloss = 0.05;
                PawAISnow(albedo, gloss, i.positionWS, float3(0.0, 1.0, 0.0), 0.2 + 0.42 * saturate(i.color.a * 1.4));   // tuyết bám từ ngọn xuống
                half3 color = PawAILight(albedo, i.positionWS, N, i.positionCS, _Wrap, gloss, _Translucency);
                color = MixFog(color, i.fogFactor);
                return half4(color, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Off

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            float3 _LightDirection;
            float3 _LightPosition;

            struct ShadowAttributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
            };

            float4 ShadowVert(ShadowAttributes v) : SV_POSITION
            {
                float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
                positionWS += GrassOffset(positionWS, v.color.a);
                float3 normalWS = TransformObjectToWorldNormal(v.normalOS);
            #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                float3 lightDirectionWS = normalize(_LightPosition - positionWS);
            #else
                float3 lightDirectionWS = _LightDirection;
            #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
            #if UNITY_REVERSED_Z
                positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #else
                positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                return positionCS;
            }

            half4 ShadowFrag(float4 positionCS : SV_POSITION) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }
    FallBack Off
}
