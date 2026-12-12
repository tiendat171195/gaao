// Shader da cho model 3D làm bằng tool gen (Meshy...) — Phase 22 (URP, SkinnedMeshRenderer).
// Texture gốc của model (_BaseMap) + màu DNA của từng con:
//   * lông = vùng texture ít bão hòa, không quá tối (lông kem / xám của model chưa có hệ): đổi sang màu lông DNA (_FurColor),
//     chỉ tô phần lông kem (giáp thép xám, tai hồng, phần màu hệ giữ nguyên); giữ sáng tối / sợi lông của texture (nhân theo độ sáng so với _FurRef); _TintAmount = mức đổi (model hệ để thấp hơn: giữ màu hệ);
//   * vùng rực + sáng (vằn than hồng, chóp sừng lửa...) phát sáng theo _GlowFromTex;
// _BaseColor nhân màu (bẩn / nhợt khi ốm / hóa đá do SpeciesAvatar chỉnh), _Wet + _WetLine: lông ướt tới mực nước.
Shader "PawAI/ModelSkin"
{
    Properties
    {
        [MainTexture] _BaseMap ("Texture", 2D) = "white" {}
        [MainColor] _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _FurColor ("Fur color (DNA)", Color) = (1, 1, 1, 1)
        _FurRef ("Fur reference brightness", Range(0.05, 1)) = 0.8
        _TintAmount ("Fur tint amount", Range(0, 1)) = 1
        _GlowFromTex ("Glow from bright saturated texels", Range(0, 4)) = 0
        _Wet ("Wet", Range(0, 1)) = 0
        _WetLine ("Wet line (world Y)", Float) = -1000
        _Wrap ("Wrap lighting", Range(0, 1)) = 0.45
        _FuzzScale ("Fuzz rim", Range(0, 2)) = 0.8
        _Flash ("White flash (evolution)", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half4 _FurColor;
            half _FurRef;
            half _TintAmount;
            half _GlowFromTex;
            half _Wet;
            float _WetLine;
            half _Wrap;
            half _FuzzScale;
            half _Flash;
        CBUFFER_END

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);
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
                float2 uv : TEXCOORD0;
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
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.fogFactor = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half3 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                half mx = max(tex.r, max(tex.g, tex.b)), mn = min(tex.r, min(tex.g, tex.b));
                half sat = (mx - mn) / max(mx, 1e-3h);
                half lum = dot(tex, half3(0.299h, 0.587h, 0.114h));

                // lông gốc = kem nhạt: ít bão hòa + không quá tối + hơi ấm + ngả vàng chứ không ngả hồng.
                // Bỏ qua: mắt, mũi / tai hồng, sừng đen, vằn rực, vây, cánh vàng, và giáp thép xám (trung tính, không ấm).
                half warm = smoothstep(0.05h, 0.09h, (tex.r - tex.b) / max(mx, 1e-3h));
                half yel = smoothstep(-0.03h, 0.03h, (tex.g - tex.b) - (tex.r - tex.g) * 0.5h);
                half furMask = saturate(1.0h - max(sat - 0.2h, 0.0h) * 5.0h) * smoothstep(0.12h, 0.3h, lum) * warm * yel;
                half3 fur = _FurColor.rgb * saturate(lum / max(_FurRef, 0.05h)) * 1.0h;
                half3 albedo = lerp(tex, fur, furMask * _TintAmount) * _BaseColor.rgb;

                half wet = _Wet * saturate((_WetLine - (float)i.positionWS.y) * 20.0 + 0.5);
                albedo = lerp(albedo, pow(max(albedo, half3(0.0, 0.0, 0.0)), half3(1.5, 1.5, 1.5)) * 0.8, wet);

                float3 N = normalize(i.normalWS);
                float3 V = GetWorldSpaceNormalizeViewDir(i.positionWS);
                Light light = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half atten = light.shadowAttenuation * light.distanceAttenuation;
                half ndl = dot(N, light.direction);
                half wrap = saturate((ndl + _Wrap) / (1.0 + _Wrap));
                half3 diffuse = albedo * light.color * (wrap * atten);
                half3 ambient = albedo * SampleSH(N);

                half fres = pow(1.0 - saturate(dot(N, V)), 3.0);
                half3 fuzz = fres * _FuzzScale * (1.0 - 0.8 * wet) * lerp(albedo, half3(1.0, 1.0, 1.0), 0.45)
                             * (SampleSH(N) * 0.8 + light.color * (0.35 * atten));

                half3 H = SafeNormalize(light.direction + V);
                half spec = pow(saturate(dot(N, H)), 60.0) * (0.06 + wet * 0.8) * atten;

                // phát sáng: vùng rực + sáng của texture (vằn than hồng, chóp sừng lửa), nhấp nháy nhẹ
                half glowMask = smoothstep(0.55h, 0.8h, sat) * smoothstep(0.45h, 0.75h, mx);
                half pulse = 1.0 + 0.25 * sin(_Time.y * 4.0 + i.positionWS.y * 9.0);
                half3 glow = tex * glowMask * _GlowFromTex * pulse;

                half3 color = diffuse + ambient + fuzz + spec * light.color + glow;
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
