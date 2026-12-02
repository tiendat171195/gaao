// Phase 21 — mặt đất vườn (TerrainMesher): màu đỉnh RGB = màu trộn sẵn (cỏ / lối mòn / đất / cát ướt / đá / bùn),
// UV0 = (trọng số cỏ, trọng số đá), UV1.x = đất + cát + lối mòn, UV1.y = độ sâu dưới nước (0..1).
// Vân chi tiết lấy từ ảnh _GroundTex (R = cỏ, G = đất / cát / sỏi, B = đá nứt, A = mảng lớn) theo toạ độ thế giới XZ.
// Dưới nước: vân sáng gợn (caustics) chạy chậm; cát ướt sát mép nước hơi bóng.
Shader "PawFit/Terrain"
{
    Properties
    {
        _GroundTex ("Ground detail (R grass, G soil, B rock, A macro)", 2D) = "gray" {}
        _GroundScale ("Detail tiling (1/m)", Float) = 0.625
        _Detail ("Detail strength", Range(0, 1.5)) = 0.95
        _Caustics ("Underwater caustics", Range(0, 1)) = 0.35
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "PawFitScenery.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _GroundTex_ST;
            half _GroundScale;
            half _Detail;
            half _Caustics;
        CBUFFER_END

        TEXTURE2D(_GroundTex);
        SAMPLER(sampler_GroundTex);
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
                float4 mix : TEXCOORD2;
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
                o.mix = float4(v.uv0, v.uv1.xy);
                o.fogFactor = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = i.positionWS.xz * _GroundScale;
                half4 d = SAMPLE_TEXTURE2D(_GroundTex, sampler_GroundTex, uv);
                half4 big = SAMPLE_TEXTURE2D(_GroundTex, sampler_GroundTex, uv * 0.13 + float2(0.37, 0.71));
                half grass = saturate(i.mix.x), rock = saturate(i.mix.y), soil = saturate(1.0 - grass - rock);
                half detail = d.r * grass + d.b * rock + d.g * soil;
                half3 albedo = i.color.rgb * lerp(1.0, 0.45 + 0.95 * detail, _Detail) * lerp(0.86, 1.14, big.a);

                // dưới nước: vân sáng gợn chạy chậm (nắng xuyên qua mặt nước)
                half depth = i.mix.w;
                if (depth > 0.001)
                {
                    float t = _Time.y;
                    half c1 = SAMPLE_TEXTURE2D(_GroundTex, sampler_GroundTex, i.positionWS.xz * 0.9 + float2(t * 0.031, t * 0.017)).a;
                    half c2 = SAMPLE_TEXTURE2D(_GroundTex, sampler_GroundTex, i.positionWS.xz * 1.13 - float2(t * 0.022, t * 0.029)).a;
                    half caustic = saturate((1.0 - abs(c1 - c2) * 6.0)) * _Caustics * (1.0 - depth * 0.85);
                    albedo += caustic * half3(0.55, 0.7, 0.62);
                }
                // cát ướt sát mép nước: bóng nhẹ
                half wet = saturate(1.0 - (i.positionWS.y - _PawFitWater.x) / 0.12) * saturate(i.mix.z) * step(depth, 0.001);
                float3 N = normalize(i.normalWS);
                half3 color = PawFitLight(albedo, i.positionWS, N, i.positionCS, 0.25, wet * 0.6, 0.0);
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
    }
    FallBack Off
}
