// Phase 21 — thẻ lá / hoa (TreeGen, Leafage): ảnh lá thật _LeafTex (FoliageAtlas.png, ô xem LeafCell) cắt theo alpha, 2 mặt, lay theo gió.
// Màu đỉnh RGB = hệ số nhuộm (0,5 = nguyên màu ảnh, nhân 2 ở đây), A = độ lay (gốc 0 → ngọn 1). Pháp tuyến đã bẻ ra ngoài tán (không lật mặt sau) nên tán / thảm cỏ sáng mềm như 1 khối;
// nắng xuyên qua lá khi nhìn ngược sáng. Cỏ thấp dạt ra quanh bé (_PawAIPet).
Shader "PawAI/Foliage"
{
    Properties
    {
        _LeafTex ("Leaf atlas", 2D) = "white" {}
        _Cutoff ("Alpha cutoff", Range(0, 1)) = 0.45
        _Translucency ("Translucency", Range(0, 1)) = 0.55
        _Wrap ("Wrap lighting", Range(0, 1)) = 0.5
        _WindScale ("Wind scale", Range(0, 2)) = 1
        _Flutter ("Leaf flutter", Range(0, 1)) = 0.5
        _See ("Clear around the pet when the canopy hides it", Range(0, 1)) = 1
        _Blossom ("Spring: 1 blossoms (garden atlas), -1 young maple (wild atlas)", Range(-1, 1)) = 1
        _Thin ("Fade cards seen edge-on", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest" }

        HLSLINCLUDE
        #include "PawAIScenery.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _LeafTex_ST;
            half _Cutoff;
            half _Translucency;
            half _Wrap;
            half _WindScale;
            half _Flutter;
            half _See;
            half _Thin;
            half _Blossom;
        CBUFFER_END

        TEXTURE2D(_LeafTex);
        SAMPLER(sampler_LeafTex);

        // Ảnh thu nhỏ (mip) làm lá mảnh dần rồi biến mất ở xa: bù alpha theo mức mip cho tán lá giữ nguyên độ dày.
        half LeafAlpha(float2 uv, half alpha)
        {
            float2 dx = ddx(uv * 2048.0), dy = ddy(uv * 2048.0);
            float mip = 0.5 * log2(max(max(dot(dx, dx), dot(dy, dy)), 1.0));
            return alpha * (1.0 + mip * 0.25);
        }

        // Thẻ lá / hoa nhìn gần như dọc theo mặt thẻ thì ảnh bị ép thành vệt dài sọc màu (23/12, thấy rõ ở khóm hoa sát camera đi dạo): càng nghiêng càng thưa rồi mất.
        // Đo bằng tỉ lệ 2 trục co giãn của uv trên màn hình (1 = nhìn thẳng, 0 = nhìn dọc cạnh thẻ). Chỉ phần ngọn biết lay (`sway` > 0): lá súng, lá rụng nằm bẹp thì giữ nguyên.
        half LeafFacing(float2 uv, half sway)
        {
            float2 dx = ddx(uv), dy = ddy(uv);
            float square = 2.0 * abs(dx.x * dy.y - dx.y * dy.x) / max(dot(dx, dx) + dot(dy, dy), 1e-12);
            return lerp(1.0, smoothstep(0.24, 0.42, square), _Thin * saturate(sway * 6.0));
        }

        // rootY = độ cao gốc cây trong lô lưới (UV1.x, SceneryMeshes.Lot ghi): cây trên đồi chỉ ngả theo chiều cao của chính nó, không theo độ cao quả đồi
        float3 FoliageOffset(float3 positionWS, half weight, float rootY)
        {
            // cây dựng bằng code: tán ngả nhẹ theo độ cao (thân dùng shader khác nên ngả ít cho khỏi lệch tán / thân) + bụi rung khi bé chui vào
            float height = positionWS.y - unity_ObjectToWorld._m13 - rootY;
            // hoa, lá chỉ rẽ nhẹ trước ống kính (25/12): đẩy mạnh như cỏ thì từng đỉnh của 1 bông lệch khác nhau, cánh hoa bị kéo dài thành vệt.
            // Khóm nào che đúng bé thì đã có PawAISeeThrough làm mờ
            return PawAIWindEx(positionWS, weight, _WindScale, 0.0, _Flutter) + PawAIBend(positionWS, height, _WindScale * 0.35, 0.0) * weight +
                   PawAIPetPush(positionWS, weight) + 0.25 * PawAINearPush(positionWS, weight) + PawAIBushShake(positionWS, weight) +
                   PawAIBoardPress(positionWS);
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZWrite On
            AlphaToMask On   // có MSAA: mép lá mịn; không MSAA: cắt cứng như cũ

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
                float2 uv0 : TEXCOORD0;
                float4 uv1 : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                half4 color : COLOR;
                float2 uv : TEXCOORD2;
                half2 fogSee : TEXCOORD3;   // x = sương, y = phần lá giữ lại khi che bé
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
                positionWS += FoliageOffset(positionWS, v.color.a, v.uv1.x);
                o.positionWS = positionWS;
                o.positionCS = TransformWorldToHClip(positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.color = v.color;
                o.uv = v.uv0;
                o.fogSee = half2(ComputeFogFactor(o.positionCS.z), lerp(1.0, PawAISeeThrough(positionWS), _See) * PawAINearKeep(positionWS));
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_LeafTex, sampler_LeafTex, i.uv);
                half cover = LeafAlpha(i.uv, tex.a);
                cover = saturate((cover - _Cutoff) / max(fwidth(cover), 0.0001) + 0.5);
                clip(min(cover - 0.01, min(i.fogSee.y, LeafFacing(i.uv, i.color.a)) - PawAISeeDither(i.positionCS) * 0.99));
                half3 albedo = i.color.rgb * tex.rgb * 2.0;
                float3 N = normalize(i.normalWS);
                // bóng lá chỉ lóe trên phần lá sáng của ảnh (22/12): cả tán bóng đều thì phủ 1 lớp sương trắng đục
                half gloss = 0.07 * saturate(tex.g * 7.0 - 1.0);
                // mùa xuân: chùm lá trái xoan nhỏ (táo, bụi, giàn leo) + vài chùm sồi trổ hoa trắng hồng thành từng mảng trên tán; lá còn lại xanh non
                if (_Blossom < 0.0 && i.uv.x > 0.25 && i.uv.x < 0.5 && i.uv.y < 0.25)   // phong mùa xuân: lá non xanh mạ, không còn đỏ cam
                    albedo = lerp(albedo, dot(albedo, half3(0.6, 0.55, 0.1)) * half3(0.78, 1.25, 0.34), 0.9 * saturate(_PawAISeason.x));
                half spring = saturate(_PawAISeason.x) * max(_Blossom, 0.0);
                if (spring > 0.01)
                {
                    albedo = PawAIFresh(albedo);
                    half small = step(0.25, i.uv.x) * step(i.uv.x, 0.5) * step(i.uv.y, 0.25);
                    if (small > 0.5)
                    {
                        float n = PawAINoise(i.positionWS.xz * 2.3 + i.positionWS.y * 1.9) * 0.4 + PawAINoise(i.positionWS.xz * 9.0 + i.positionWS.y * 7.0) * 0.6;
                        half k = spring * smoothstep(0.42, 0.62, n) * 0.92;
                        albedo = lerp(albedo, lerp(half3(0.72, 0.34, 0.44), half3(0.92, 0.8, 0.82), saturate(tex.g * 5.0)), k);
                    }
                }
                if (_PawAISeason.w > 0.01)   // tuyết đậu lốm đốm theo cỡ lá: kẽ lá và cánh hoa vẫn ló màu
                {
                    half3 bare = albedo;
                    float fleck = PawAINoise(i.positionWS.xz * 13.0 + i.positionWS.y * 8.0);
                    PawAISnow(albedo, gloss, i.positionWS, N, 0.9);
                    albedo = lerp(bare, albedo * (0.72 + 0.28 * saturate(tex.g * 4.0)), 0.25 + 0.65 * smoothstep(0.4, 0.62, fleck));
                }
                half3 color = PawAILight(albedo, i.positionWS, N, i.positionCS, _Wrap, gloss, _Translucency);
                color = MixFog(color, i.fogSee.x);
                return half4(color, cover);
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
                float2 uv0 : TEXCOORD0;
                float4 uv1 : TEXCOORD1;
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
                positionWS += FoliageOffset(positionWS, v.color.a, v.uv1.x);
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
                o.uv = v.uv0;
                return o;
            }

            half4 ShadowFrag(ShadowVaryings i) : SV_Target
            {
                clip(LeafAlpha(i.uv, SAMPLE_TEXTURE2D(_LeafTex, sampler_LeafTex, i.uv).a) - _Cutoff);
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
            Cull Off

            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag

            struct DepthAttributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv0 : TEXCOORD0;
                float4 uv1 : TEXCOORD1;
            };

            struct DepthVaryings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half2 see : TEXCOORD1;   // x = phần lá giữ lại khi che bé, y = độ lay
            };

            DepthVaryings DepthVert(DepthAttributes v)
            {
                DepthVaryings o;
                float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
                positionWS += FoliageOffset(positionWS, v.color.a, v.uv1.x);
                o.positionCS = TransformWorldToHClip(positionWS);
                o.uv = v.uv0;
                o.see = half2(lerp(1.0, PawAISeeThrough(positionWS), _See) * PawAINearKeep(positionWS), v.color.a);
                return o;
            }

            half DepthFrag(DepthVaryings i) : SV_Target
            {
                clip(min(LeafAlpha(i.uv, SAMPLE_TEXTURE2D(_LeafTex, sampler_LeafTex, i.uv).a) - _Cutoff, min(i.see.x, LeafFacing(i.uv, i.see.y)) - PawAISeeDither(i.positionCS) * 0.99));
                return i.positionCS.z;
            }
            ENDHLSL
        }
    }
    FallBack Off
}
