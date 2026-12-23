// Vườn sống động — model ngoài có ảnh riêng (Hunyuan3D, Meshy... xuất PBR): ảnh màu _BaseMap × _BaseColor, cắt alpha (lá / hoa thẻ),
// chiếu sáng mềm như cảnh vật code (PawAILight: nắng bọc, xuyên sáng lá, bóng mây trôi, ướt mưa) và LAY THEO GIÓ:
//   - _BakedWind = 1: UV3 x = độ lay từng đỉnh (game tự tính theo dáng model: gốc / thân đứng yên, tán + ngọn lay), y = pha cụm lá
//     (SceneryModels nướng vào bản sao lưới lúc dựng vườn — cần Read/Write; gộp lô vẽ vẫn giữ).
//   - _BakedWind = 0 (lưới không Read/Write): độ lay theo độ cao trong khung lưới (_ModelMinY, _ModelHeight do game đặt), _Trunk = phần thân cứng.
// _Sway = sức lay chung (cây 0,5, hoa 1, đá 0), _Flutter = lá rung lăn tăn, _PetPush = hoa / cỏ dạt ra khi bé đi qua.
// Cánh bướm cũng dùng shader này (_Sway = 0, 2 mặt).
// _Glow (23/12): lồng đèn giấy thắp sáng từ bên trong — chỗ nhìn thẳng sáng nhất, mép tối dần, nan tre + tua sẫm màu thì gần như không sáng.
Shader "PawAI/Model"
{
    Properties
    {
        _BaseMap ("Base map", 2D) = "white" {}
        [MainColor] _BaseColor ("Base color", Color) = (1, 1, 1, 1)   // [MainColor]: Material.color đọc / ghi _BaseColor (không có _Color)
        [Toggle] _AlphaClip ("Alpha clip", Float) = 0
        _Cutoff ("Alpha cutoff", Range(0, 1)) = 0.5
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
        _Sway ("Wind sway", Range(0, 2)) = 0
        _Trunk ("Stiff trunk fraction", Range(0, 0.95)) = 0.3
        _Flutter ("Leaf flutter", Range(0, 1)) = 0
        _PetPush ("Pet push", Range(0, 1)) = 0
        _BakedWind ("Baked wind in UV3", Float) = 0
        _ModelMinY ("Model min Y (object)", Float) = 0
        _ModelHeight ("Model height (object)", Float) = 1
        _Wrap ("Wrap lighting", Range(0, 1)) = 0.3
        _Translucency ("Translucency", Range(0, 1)) = 0
        _Gloss ("Gloss", Range(0, 1)) = 0.06
        _Glow ("Lit from inside", Range(0, 2)) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "PawAIScenery.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half _AlphaClip;
            half _Cutoff;
            half _Sway;
            half _Trunk;
            half _Flutter;
            half _PetPush;
            half _BakedWind;
            float _ModelMinY;
            float _ModelHeight;
            half _Wrap;
            half _Translucency;
            half _Gloss;
            half _Glow;
        CBUFFER_END

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);

        // độ lay (x) + pha (y) của 1 đỉnh
        float2 ModelWind(float3 positionOS, float2 baked)
        {
            if (_BakedWind > 0.5) return baked;
            float h = saturate((positionOS.y - _ModelMinY) / max(1e-3, _ModelHeight));
            float up = saturate((h - _Trunk) / max(0.05, 1.0 - _Trunk));
            return float2(pow(up, 1.4), 0.0);
        }

        float3 ModelOffset(float3 positionOS, float3 positionWS, float2 baked)
        {
            if (_Sway <= 0.001) return float3(0.0, 0.0, 0.0);
            float2 w = ModelWind(positionOS, baked);
            // cả cây ngả theo độ cao so với gốc vật (16/12); bụi rung khi bé chui vào (_PetPush > 0: bụi, hoa, cỏ cao)
            float height = positionWS.y - unity_ObjectToWorld._m13;
            return PawAIWindEx(positionWS, w.x, _Sway, w.y, _Flutter) + PawAIBend(positionWS, height, _Sway, 0.0) +
                   PawAIPetPush(positionWS, w.x * _PetPush) + PawAIBushShake(positionWS, saturate(w.x * 2.0) * step(0.001, _PetPush));
        }

        void ModelClip(float2 uv)
        {
            if (_AlphaClip > 0.5) clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).a * _BaseColor.a - _Cutoff);
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]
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
                float2 uv0 : TEXCOORD0;
                float2 uv3 : TEXCOORD3;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half fogFactor : TEXCOORD3;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
                positionWS += ModelOffset(v.positionOS.xyz, positionWS, v.uv3);
                o.positionWS = positionWS;
                o.positionCS = TransformWorldToHClip(positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = TRANSFORM_TEX(v.uv0, _BaseMap);
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 Frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor;
                if (_AlphaClip > 0.5) clip(tex.a - _Cutoff);
                float3 N = normalize(i.normalWS);
                N = front ? N : -N;   // 2 mặt (lá thẻ, cánh bướm)
                half3 color = PawAILight(tex.rgb, i.positionWS, N, i.positionCS, _Wrap, _Gloss, _Translucency);
                half face = saturate(dot(N, normalize(GetCameraPositionWS() - i.positionWS)));
                color += tex.rgb * (0.25 + tex.rgb) * half3(1.9, 1.35, 0.8) * (_Glow * (0.35 + 0.95 * face * face));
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
            Cull [_Cull]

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
                float2 uv0 : TEXCOORD0;
                float2 uv3 : TEXCOORD3;
            };

            struct ShadowVaryings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            ShadowVaryings ShadowVert(ShadowAttributes v)
            {
                ShadowVaryings o;
                float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
                positionWS += ModelOffset(v.positionOS.xyz, positionWS, v.uv3);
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
                o.positionCS = positionCS;
                o.uv = TRANSFORM_TEX(v.uv0, _BaseMap);
                return o;
            }

            half4 ShadowFrag(ShadowVaryings i) : SV_Target
            {
                ModelClip(i.uv);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag

            struct DepthAttributes
            {
                float4 positionOS : POSITION;
                float2 uv0 : TEXCOORD0;
                float2 uv3 : TEXCOORD3;
            };

            struct DepthVaryings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            DepthVaryings DepthVert(DepthAttributes v)
            {
                DepthVaryings o;
                float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
                positionWS += ModelOffset(v.positionOS.xyz, positionWS, v.uv3);
                o.positionCS = TransformWorldToHClip(positionWS);
                o.uv = TRANSFORM_TEX(v.uv0, _BaseMap);
                return o;
            }

            half DepthFrag(DepthVaryings i) : SV_Target
            {
                ModelClip(i.uv);
                return i.positionCS.z;
            }
            ENDHLSL
        }
    }
    FallBack Off
}
