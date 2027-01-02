// Phase 21 — gỗ / đá / vỏ cây / mái nhà / lõi tán lá (lưới SceneryKit, vật liệu Solid; cả kính cửa sổ + đèn lồng = Glow dùng shader này với _GlowMode = 1).
// Màu đỉnh RGB = màu, A = độ lay theo gió (cành 0 → ngọn 0,3). UV1 = (bóng, phát sáng, thớ dọc, lốm đốm).
// Vân chi tiết 3 hướng (triplanar) từ _DetailTex: R = vân mịn, G = thớ dọc (vỏ cây, gỗ), B = lốm đốm đá.
// Đá (lốm đốm = 1): kênh thớ dọc = độ phủ rêu 0..1. Thớ dọc = 2: vỏ bạch dương (trắng, vệt đen nằm ngang).
// UV0 = 10 + hướng (x, z): gỗ nằm ngang (ván cầu, tay vịn, cành lớn), thớ chạy dọc theo hướng đó; giá trị khác = gỗ đứng.
// Phát sáng: kính / đèn sáng dần khi tối (_PawAINight), ban ngày chỉ hơi ánh lên.
Shader "PawAI/Scenery"
{
    Properties
    {
        _DetailTex ("Surface detail (R fine, G streak, B speckle)", 2D) = "gray" {}
        _DetailScale ("Detail tiling (1/m)", Float) = 1.0
        _Detail ("Detail strength", Range(0, 1.5)) = 0.9
        _Relief ("Relief height (m)", Range(0, 0.05)) = 0.014
        _GlowMode ("Glow material (0/1)", Float) = 0
        [HDR] _GlowColor ("Night glow tint", Color) = (2.4, 1.9, 1.2, 1)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "PawAIScenery.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _DetailTex_ST;
            half _DetailScale;
            half _Detail;
            half _Relief;
            half _GlowMode;
            half4 _GlowColor;
        CBUFFER_END

        TEXTURE2D(_DetailTex);
        SAMPLER(sampler_DetailTex);
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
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
                float2 uv0 : TEXCOORD0;
                float4 uv1 : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                half4 color : COLOR;
                float4 surf : TEXCOORD2;
                half fogFactor : TEXCOORD3;
                float3 grain : TEXCOORD4;   // xy = hướng thớ gỗ nằm (x, z), z = 1 nếu là gỗ nằm
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
                positionWS += PawAIWind(positionWS, v.color.a, 0.35);
                o.positionWS = positionWS;
                o.positionCS = TransformWorldToHClip(positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.color = v.color;
                o.surf = v.uv1;
                float2 g = v.uv0 - 10.0;
                float lying = step(max(abs(g.x), abs(g.y)), 1.1);
                o.grain = float3(TransformObjectToWorldDir(float3(g.x, 0.0, g.y) * lying + float3(0.0, 1.0 - lying, 0.0)).xz, lying);
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 N = normalize(i.normalWS);
                float3 w = abs(N);
                w = w / max(1e-4, w.x + w.y + w.z);
                float3 p = i.positionWS * _DetailScale;
                half lying = step(0.5, i.grain.z);
                half2 g = normalize(i.grain.xy + float2(1e-4, 0.0));
                half4 dx = SAMPLE_TEXTURE2D(_DetailTex, sampler_DetailTex, lerp(p.zy, p.yz, lying));
                // vỏ bạch dương: mặt ngang gần như không có trên thân nên mượn lượt đọc đó, xoay thớ nằm ngang quanh thân (không tốn thêm lượt đọc)
                half birch = step(1.5, i.surf.z);
                half4 dy = SAMPLE_TEXTURE2D(_DetailTex, sampler_DetailTex, lerp(lerp(p.xz, float2(p.z * g.x - p.x * g.y, dot(p.xz, g)), lying), float2(p.y * 1.7, (p.x + p.z) * 1.5), birch));
                half4 dz = SAMPLE_TEXTURE2D(_DetailTex, sampler_DetailTex, lerp(p.xy, p.yx, lying));
                half fine = dx.r * w.x + dy.r * w.y + dz.r * w.z;
                half streak = dx.g * w.x + lerp(dy.r, dy.g, lying) * w.y + dz.g * w.z;   // gỗ đứng: thớ dọc chỉ trên mặt đứng
                half speck = dx.b * w.x + dy.b * w.y + dz.b * w.z;
                half gloss = i.surf.x, glow = i.surf.y, streakK = i.surf.z * (1.0 - birch), speckK = i.surf.w;
                half detail = lerp(lerp(fine, streak, streakK), speck, speckK);
                detail = lerp(detail, 0.6, smoothstep(0.55, 0.75, gloss));   // mặt bóng (đồng, kính, men, trái tim) nhẵn: không vân sần
                // đá: vân rõ gấp rưỡi (đốm khoáng, vết nứt) — trước nhìn nhẵn như củ khoai
                half3 albedo = i.color.rgb * lerp(1.0, lerp(0.4 + detail, 0.1 + detail * 1.5, speckK), _Detail);
                albedo = lerp(albedo, half3(0.034, 0.029, 0.024), birch * (1.0 - w.y) * smoothstep(0.4, 0.2, dy.g + (dy.b - 0.6) * 0.35) * 0.88);
                // rêu trên đá: kênh thớ dọc của ĐÁ (lốm đốm = 1) là độ phủ rêu. 23/12: mép rêu tan dần thành chấm theo vân đá, quanh đó đá ám xanh
                // (trước là mảng xanh cắt gọn như miếng vải dán)
                half cover = streakK * speckK, rag = (0.6 - speck) * 0.9 + (fine - 0.6) * 1.3;
                half moss = smoothstep(0.36, 0.78, cover + rag) * step(0.02, cover);
                albedo *= lerp(half3(1.0, 1.0, 1.0), half3(0.6, 0.7, 0.42), smoothstep(0.1, 0.6, cover + rag * 0.5) * step(0.02, cover) * 0.75);
                albedo = lerp(albedo, lerp(half3(0.03, 0.046, 0.011), half3(0.125, 0.152, 0.036), saturate(fine * 2.0 - 0.6)) * lerp(0.75, 1.1, streakK), moss);
                detail = lerp(detail, fine * 1.4, moss);
                gloss *= 1.0 - moss;
                float3 flat3 = N;
                half snow = PawAISnow(albedo, gloss, i.positionWS, N, 0.92 * (1.0 - glow));
                detail = lerp(detail, 0.6, snow);
                N = PawAIBump(N, i.positionWS, detail, _Relief * (1.0 - glow));
                half3 color = PawAILightWet(albedo, i.positionWS, N, flat3, i.positionCS, 0.3, gloss);
                // kính cửa sổ / đèn: tối thì sáng ấm lên (Bloom làm tỏa sáng)
                half night = saturate(_PawAINight);
                color += albedo * glow * (0.15 + night * 1.2) + _GlowColor.rgb * glow * night * _GlowMode;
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
            Cull Back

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
                positionWS += PawAIWind(positionWS, v.color.a, 0.35);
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

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag

            struct DepthAttributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
            };

            float4 DepthVert(DepthAttributes v) : SV_POSITION
            {
                float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
                positionWS += PawAIWind(positionWS, v.color.a, 0.35);
                return TransformWorldToHClip(positionWS);
            }

            half DepthFrag(float4 positionCS : SV_POSITION) : SV_Target
            {
                return positionCS.z;
            }
            ENDHLSL
        }
    }
    FallBack Off
}
