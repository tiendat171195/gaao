// Shader da cho model 3D làm bằng tool gen (Meshy...) — Phase 22 (URP, SkinnedMeshRenderer).
// Texture gốc của model (_BaseMap) + màu DNA của từng con:
//   * lông = vùng texture ít bão hòa, không quá tối (lông kem / xám của model chưa có hệ): đổi sang màu lông DNA (_FurColor),
//     chỉ tô phần lông kem (giáp thép xám, tai hồng, phần màu hệ giữ nguyên); giữ sáng tối / sợi lông của texture (nhân theo độ sáng so với _FurRef); _TintAmount = mức đổi (model hệ để thấp hơn: giữ màu hệ);
//   * vùng rực + sáng (vằn than hồng, chóp sừng lửa...) phát sáng theo _GlowFromTex;
// _BaseColor nhân màu (nhợt khi ốm / hóa đá do SpeciesAvatar chỉnh), _Wet + _WetLine: lông ướt tới mực nước (tắm).
// Lông bẩn / lông ướt mưa (vẽ theo "tọa độ nghỉ" UV3 do PetModelPostprocessor nướng lúc import, nên vết cố định trên thân):
//   * _Dirt: bùn bám từ bàn chân + bụng leo dần lên theo độ bẩn, vài vệt bùn bắn lên lưng, lông xỉn bụi, chỗ bùn lì (mất viền lông tơ);
//   * _RainWet: mưa ướt từ trên xuống (lưng, đầu ướt trước), lông bết thành từng túm, giọt nước đọng lấp lánh;
//   * lông ướt (tắm hay mưa) đều sẫm màu, bết túm, bóng nước. Model chưa có UV3 thì dùng vị trí đỉnh làm tọa độ thay.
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
        _RainWet ("Rain wet (top-down)", Range(0, 1)) = 0
        _Dirt ("Dirt", Range(0, 1)) = 0
        _DirtColor ("Mud color", Color) = (0.32, 0.23, 0.15, 1)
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
            half _RainWet;
            half _Dirt;
            half4 _DirtColor;
            half _Wrap;
            half _FuzzScale;
            half _Flash;
        CBUFFER_END

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);

        // nhiễu giá trị 3D (không cần texture): cho vết bùn, túm lông ướt, giọt nước
        float PawHash13(float3 p)
        {
            p = frac(p * 0.1031);
            p += dot(p, p.zyx + 31.32);
            return frac((p.x + p.y) * p.z);
        }

        float PawNoise3(float3 p)
        {
            float3 i = floor(p), f = frac(p);
            float3 u = f * f * (3.0 - 2.0 * f);
            float a = PawHash13(i), b = PawHash13(i + float3(1, 0, 0));
            float c = PawHash13(i + float3(0, 1, 0)), d = PawHash13(i + float3(1, 1, 0));
            float e = PawHash13(i + float3(0, 0, 1)), g = PawHash13(i + float3(1, 0, 1));
            float h = PawHash13(i + float3(0, 1, 1)), k = PawHash13(i + float3(1, 1, 1));
            return lerp(lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y), lerp(lerp(e, g, u.x), lerp(h, k, u.x), u.y), u.z);
        }

        float PawFbm(float3 p)
        {
            return PawNoise3(p) * 0.55 + PawNoise3(p * 2.13 + 7.1) * 0.3 + PawNoise3(p * 4.7 + 3.3) * 0.15;
        }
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
                float4 rest : TEXCOORD3;   // tọa độ nghỉ (PetModelPostprocessor): xyz -1..1, w = độ cao 0..1
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half fogFactor : TEXCOORD3;
                float4 rest : TEXCOORD4;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                // chưa nướng UV3 (model cũ / model khác): lấy vị trí đỉnh làm tọa độ, độ cao ước theo trục Y
                o.rest = dot(v.rest, v.rest) > 1e-6 ? v.rest
                       : float4(v.positionOS.xyz * 2.0, saturate(v.positionOS.y * 1.6 + 0.1));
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

                float3 N = normalize(i.normalWS);
                float3 R = i.rest.xyz;
                half height = (half)i.rest.w;
                half blob = (half)PawFbm(R * 3.1);        // mảng lớn (bùn loang, vùng ướt)
                half fine = (half)PawNoise3(R * 23.0);    // hạt nhỏ (bụi, vết bắn)

                // --- bẩn: bùn từ bàn chân + bụng leo lên theo độ bẩn, vài vệt bắn, bụi làm xỉn cả bộ lông ---
                half dirt = _Dirt;
                half under = saturate(-N.y * 0.9 + 0.1) * smoothstep(0.65h, 0.25h, height);    // bụng, mặt dưới
                half climb = (1.0h - height) * 1.15h + under * 0.45h + (blob - 0.5h) * 0.9h + (fine - 0.5h) * 0.15h;  // chân ~1, lưng ~0
                half mud = smoothstep(1.18h - dirt * 0.7h, 1.32h - dirt * 0.7h, climb) * step(0.02h, dirt);
                half splat = smoothstep(0.93h - dirt * 0.13h, 0.96h - dirt * 0.13h, PawNoise3(R * 9.0 + 11.0))
                             * smoothstep(0.25h, 0.6h, dirt);
                mud = saturate(max(mud, splat * 0.85h));
                half3 mudCol = _DirtColor.rgb * (0.75h + 0.5h * fine) * lerp(0.7h, 1.0h, smoothstep(0.04h, 0.35h, height));   // sát đất bùn đậm hơn
                half dust = dirt * 0.38h * (0.6h + 0.8h * blob);
                half3 dusty = lerp(albedo, dot(albedo, half3(0.3h, 0.55h, 0.15h)) * half3(0.86h, 0.8h, 0.72h), 0.5h) * 0.9h;
                albedo = lerp(albedo, dusty, dust);
                albedo = lerp(albedo, mudCol, mud * (0.68h + 0.27h * fine));

                // --- ướt: tắm (dưới mực nước) hoặc mưa (từ trên xuống: lưng, đầu ướt trước) ---
                half wetLine = _Wet * saturate((_WetLine - (float)i.positionWS.y) * 20.0 + 0.5);
                half rainCover = saturate(N.y * 0.55h + 0.62h + (blob - 0.5h) * 0.6h + height * 0.25h);
                half wetRain = saturate(_RainWet * 1.25h * rainCover - (1.0h - _RainWet) * 0.15h);
                half wet = max(wetLine, wetRain);
                // lông bết: vệt túm lông chạy dọc thân (kéo dài theo trục đứng), rãnh giữa các túm tối hơn
                half clump = (half)PawNoise3(float3(R.x * 70.0, R.y * 14.0, R.z * 70.0));
                half groove = smoothstep(0.4h, 0.75h, clump);
                albedo = lerp(albedo, pow(max(albedo, half3(0.0, 0.0, 0.0)), half3(1.5, 1.5, 1.5)) * 0.8, wet);
                albedo *= 1.0h - wet * 0.16h * groove;
                // giọt nước đọng trên lông (chủ yếu mặt trên)
                half drop = smoothstep(0.86h, 0.93h, (half)PawNoise3(R * 31.0 + 5.0)) * saturate(N.y + 0.4h) * wetRain;

                float3 V = GetWorldSpaceNormalizeViewDir(i.positionWS);
                Light light = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half atten = light.shadowAttenuation * light.distanceAttenuation;
                half ndl = dot(N, light.direction);
                half wrap = saturate((ndl + _Wrap) / (1.0 + _Wrap));
                half3 diffuse = albedo * light.color * (wrap * atten);
                half3 ambient = albedo * SampleSH(N);

                half fres = pow(1.0 - saturate(dot(N, V)), 3.0);
                half3 fuzz = fres * _FuzzScale * (1.0 - 0.8 * wet) * (1.0 - 0.7 * mud) * lerp(albedo, half3(1.0, 1.0, 1.0), 0.45)
                             * (SampleSH(N) * 0.8 + light.color * (0.35 * atten));

                half3 H = SafeNormalize(light.direction + V);
                half nh = saturate(dot(N, H));
                half spec = pow(nh, 60.0) * (0.06 * (1.0 - mud) + wet * (0.35 + 0.3 * (1.0 - groove))) * atten;
                spec += pow(nh, 18.0) * drop * 2.2 * atten;                                   // giọt nước lóe sáng
                half3 dropGlint = drop * (SampleSH(reflect(-V, N)) * 0.6 + 0.08);           // giọt phản chiếu trời

                // phát sáng: vùng rực + sáng của texture (vằn than hồng, chóp sừng lửa), nhấp nháy nhẹ
                half glowMask = smoothstep(0.55h, 0.8h, sat) * smoothstep(0.45h, 0.75h, mx);
                half pulse = 1.0 + 0.25 * sin(_Time.y * 4.0 + i.positionWS.y * 9.0);
                half3 glow = tex * glowMask * _GlowFromTex * pulse;

                half3 color = diffuse + ambient + fuzz + spec * light.color + dropGlint + glow;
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
