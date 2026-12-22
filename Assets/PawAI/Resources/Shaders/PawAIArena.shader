// Sân đấu Leo tháp (22/12): đá lát, viền sân, đất đá + vật cảnh quanh sân (TowerArenaScenery).
// Như PawAI/Scenery (màu đỉnh × vân chi tiết 3 hướng, nắng mềm có bóng, môi trường) + ánh sáng riêng của chủ đề nướng sẵn ở đỉnh.
// Màu đỉnh RGB = màu (tuyến tính), A = độ lay theo gió. UV0 = (hắt sáng nguồn A, hắt sáng nguồn B).
// UV1 = (bóng, tự sáng theo màu của chính nó, thớ dọc, lốm đốm).
// Bản đồ tháp 3D (TowerSpire) dùng chung: phần nguyên của UV1.w = số thứ tự tầng trong khối (1..10; 0 = luôn sáng), tầng lớn hơn _LitFloor chìm
// trong bóng tối (nhân _LockTint, tắt đèn); _OwnGlow = 1 thì lấy 2 nguồn sáng của vật liệu (_GlowA / _GlowB) vì 2 khối màu khác nhau cùng hiện.
Shader "PawAI/Arena"
{
    Properties
    {
        _DetailTex ("Surface detail (R fine, G streak, B speckle)", 2D) = "gray" {}
        _DetailScale ("Detail tiling (1/m)", Float) = 0.9
        _Detail ("Detail strength", Range(0, 1.5)) = 0.85
        _OwnGlow ("Use own glow colours", Float) = 0
        [HDR] _GlowA ("Glow A", Color) = (0, 0, 0, 1)
        [HDR] _GlowB ("Glow B", Color) = (0, 0, 0, 1)
        _LitFloor ("Lit up to floor", Float) = 100
        [HDR] _LockTint ("Locked tint", Color) = (0.2, 0.2, 0.3, 1)
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "PawAIScenery.hlsl"
        #include "PawAIArena.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _DetailTex_ST;
            half4 _GlowA;
            half4 _GlowB;
            half4 _LockTint;
            float _LitFloor;
            half _OwnGlow;
            half _DetailScale;
            half _Detail;
            half _Cull;
        CBUFFER_END

        TEXTURE2D(_DetailTex);
        SAMPLER(sampler_DetailTex);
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
                float3 glowFog : TEXCOORD3;   // xy = hắt sáng nguồn A / B, z = sương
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
                o.glowFog = float3(v.uv0, ComputeFogFactor(o.positionCS.z));
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 N = normalize(i.normalWS);
                if (_Cull < 0.5 && dot(N, _WorldSpaceCameraPos - i.positionWS) < 0.0) N = -N;   // vải, lá 2 mặt: pháp tuyến quay về phía người nhìn
                float3 w = abs(N);
                w = w / max(1e-4, w.x + w.y + w.z);
                float3 p = i.positionWS * _DetailScale;
                half4 dx = SAMPLE_TEXTURE2D(_DetailTex, sampler_DetailTex, p.zy);
                half4 dy = SAMPLE_TEXTURE2D(_DetailTex, sampler_DetailTex, p.xz);
                half4 dz = SAMPLE_TEXTURE2D(_DetailTex, sampler_DetailTex, p.xy);
                half fine = dx.r * w.x + dy.r * w.y + dz.r * w.z;
                half streak = dx.g * w.x + dy.r * w.y + dz.g * w.z;   // thớ dọc chỉ trên mặt đứng
                half speck = dx.b * w.x + dy.b * w.y + dz.b * w.z;
                float floorId = floor(max(0.0, i.surf.w - 0.001));
                half dark = saturate(floorId - _LitFloor);   // tầng còn khóa
                half gloss = i.surf.x, emit = i.surf.y, streakK = i.surf.z, speckK = i.surf.w - floorId;
                half detail = lerp(lerp(fine, streak, streakK), speck, speckK);
                half3 albedo = i.color.rgb * lerp(1.0, 0.55 + 0.75 * detail, _Detail);
                half3 color = PawAILight(albedo, i.positionWS, N, i.positionCS, 0.3, gloss, 0.0);
                half3 glowA = lerp(_ArenaGlowA.rgb, _GlowA.rgb, _OwnGlow), glowB = lerp(_ArenaGlowB.rgb, _GlowB.rgb, _OwnGlow);
                color += albedo * (glowA * i.glowFog.x + glowB * i.glowFog.y);
                color += i.color.rgb * emit;
                color *= lerp(half3(1.0, 1.0, 1.0), _LockTint.rgb, dark);
                color += ArenaSpot(i.positionWS, N, albedo);
                color += ArenaWave(i.positionWS, albedo);
                color = MixFog(color, i.glowFog.z);
                color = ArenaMist(color, i.positionWS);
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
