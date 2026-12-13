// Shader da thú Phase 20 (URP) cho thân da liền dựng bằng code (Sculptor, SkinnedMeshRenderer):
//   vertex color RGB = màu đã tô sẵn từng đỉnh (lông, vằn, đốm, vảy...), A = độ phát sáng (vằn than hồng, lửa, đốm sao, đốm độc)
//   UV0.x = bóng, UV0.y = ánh kim (giáp thép), UV1.x = lông tơ ở viền (giả lông mềm), UV1.y = nhiễu cố định (vết bẩn không trôi khi cử động)
// Ánh sáng "bọc" mềm + viền sáng lông tơ + bóng; _BaseColor nhân màu (bẩn / nhợt khi ốm do SpeciesAvatar chỉnh).
Shader "PawAI/CreatureSkin"
{
    Properties
    {
        [MainColor] _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _Dirt ("Dirt", Range(0, 1)) = 0
        _DirtColor ("Dirt color", Color) = (0.36, 0.28, 0.2, 1)
        _Wet ("Wet", Range(0, 1)) = 0
        _WetLine ("Wet line (world Y)", Float) = -1000
        _RainWet ("Rain wet (top-down)", Range(0, 1)) = 0
        _Wrap ("Wrap lighting", Range(0, 1)) = 0.45
        _FuzzScale ("Fuzz rim", Range(0, 2)) = 1
        [HDR] _GlowScale ("Glow strength", Float) = 2.2
        _GlowPulse ("Glow pulse", Range(0, 1)) = 0
        _Flash ("White flash (evolution)", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half4 _DirtColor;
            half _Dirt;
            half _Wet;
            float _WetLine;
            half _RainWet;
            half _Wrap;
            half _FuzzScale;
            half _GlowScale;
            half _GlowPulse;
            half _Flash;
        CBUFFER_END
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
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                float2 uv0 : TEXCOORD0;
                float2 uv1 : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                half4 color : COLOR;
                float4 surf : TEXCOORD2;
                half fogFactor : TEXCOORD3;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.color = v.color;
                o.surf = float4(v.uv0, v.uv1);
                o.fogFactor = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half3 albedo = i.color.rgb * _BaseColor.rgb;
                half gloss = (half)i.surf.x, metal = (half)i.surf.y, fuzzK = (half)i.surf.z, noise = (half)i.surf.w;

                // bẩn: mảng lấm lem cố định theo đỉnh
                half dirtEdge = 1.0 - 0.55 * _Dirt;
                half blotch = smoothstep(dirtEdge, dirtEdge + 0.1, noise) * step(0.001, _Dirt);
                albedo = lerp(albedo, _DirtColor.rgb, blotch * 0.8);

                // ướt (Phase 21.5): phần thân dưới mực ướt (_WetLine, độ cao thế giới) sẫm màu + đậm màu, lông xẹp (bớt viền lông tơ),
                // bóng nước; mép mực ướt mềm ~5 cm. Lông khô dần thì _Wet giảm về 0.
                half wet = _Wet * saturate((_WetLine - (float)i.positionWS.y) * 20.0 + 0.5);
                // mưa: ướt từ trên xuống (lưng, đầu trước), loang theo nhiễu đỉnh
                half rainCover = saturate(normalize(i.normalWS).y * 0.55 + 0.62 + (noise - 0.5) * 0.6);
                wet = max(wet, saturate(_RainWet * 1.25 * rainCover - (1.0 - _RainWet) * 0.15));
                albedo = lerp(albedo, pow(max(albedo, half3(0.0, 0.0, 0.0)), half3(1.5, 1.5, 1.5)) * 0.8, wet);

                float3 N = normalize(i.normalWS);
                float3 V = GetWorldSpaceNormalizeViewDir(i.positionWS);
                Light light = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half atten = light.shadowAttenuation * light.distanceAttenuation;

                half ndl = dot(N, light.direction);
                half wrap = saturate((ndl + _Wrap) / (1.0 + _Wrap));
                half3 diffuseCol = albedo * (1.0 - 0.75 * metal);
                half3 diffuse = diffuseCol * light.color * (wrap * atten);
                half3 ambient = diffuseCol * SampleSH(N) + albedo * metal * 0.25;

                // viền sáng lông tơ (càng nhìn xiên càng sáng)
                half fres = pow(1.0 - saturate(dot(N, V)), 3.0);
                half3 fuzz = fres * fuzzK * _FuzzScale * (1.0 - 0.8 * wet) * lerp(albedo, half3(1.0, 1.0, 1.0), 0.45)
                             * (SampleSH(N) * 0.8 + light.color * (0.35 * atten));

                // bóng: vảy / mỏ / sừng / giáp (giáp thép: bóng nhuộm màu kim loại)
                half3 H = SafeNormalize(light.direction + V);
                half power = lerp(12.0, 64.0, gloss);
                half spec = pow(saturate(dot(N, H)), power) * gloss * atten * 1.4;
                spec += pow(saturate(dot(N, H)), 60.0) * wet * 0.8 * atten;   // lông / da ướt bóng nước
                half3 specCol = lerp(half3(1.0, 1.0, 1.0), albedo, metal) * light.color;
                half3 env = metal * albedo * SampleSH(reflect(-V, N)) * 0.6;

                // phát sáng: màu của chính chỗ đó, nhấp nháy nhẹ theo thời gian
                half pulse = 1.0 + _GlowPulse * 0.35 * sin(_Time.y * 4.0 + i.positionWS.y * 9.0);
                half3 glow = i.color.rgb * i.color.a * _GlowScale * pulse;

                half3 color = diffuse + ambient + fuzz + spec * specCol + env + glow;
                color = lerp(color, half3(2.4h, 2.35h, 2.2h), _Flash);   // lễ tiến hóa: bé trắng sáng rực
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
            };

            float4 ShadowVert(ShadowAttributes v) : SV_POSITION
            {
                float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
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

            float4 DepthVert(float4 positionOS : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(positionOS.xyz);
            }

            half DepthFrag(float4 positionCS : SV_POSITION) : SV_Target
            {
                return positionCS.z;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma vertex NormalsVert
            #pragma fragment NormalsFrag
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT

            struct NormalsAttributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct NormalsVaryings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
            };

            NormalsVaryings NormalsVert(NormalsAttributes v)
            {
                NormalsVaryings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }

            half4 NormalsFrag(NormalsVaryings i) : SV_Target
            {
            #if defined(_GBUFFER_NORMALS_OCT)
                float3 n = normalize(i.normalWS);
                float2 oct = PackNormalOctQuadEncode(n);
                half3 packed = PackFloat2To888(saturate(oct * 0.5 + 0.5));
                return half4(packed, 0.0);
            #else
                return half4(NormalizeNormalPerPixel(i.normalWS), 0.0);
            #endif
            }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Lit"
}
