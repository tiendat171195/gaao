// Râu mèo (02/01/2027): sợi mảnh vẽ bằng dải luôn quay về máy. Lưới + chỗ mọc: Pet/Look/Whiskers.cs, đung đưa: Pet/Motion/WhiskerSway.cs.
//   * bề ngang tính theo ĐIỂM ẢNH: sợi nhỏ hơn 1 điểm ảnh thì giữ 1 điểm ảnh và mờ đi đúng phần thiếu, nên đứng xa râu nhạt dần chứ không đứt đoạn, không lấp lánh;
//   * màu râu riêng (trắng ngà), không ăn theo màu lông / màu hệ;
//   * ngọn cong theo _SwayL / _SwayR + gió, không chui xuống dưới mặt đất (_Floor).
// POSITION = điểm giữa sợi, NORMAL = hướng sợi, UV0 = (mép −1 / +1, gốc 0 → ngọn 1), UV2.x = bề ngang (m), UV3 = (bên, pha, dài sợi, 1 = râu mày).
Shader "PawAI/ModelWhisker"
{
    Properties
    {
        [MainColor] _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _WhiskerColor ("Whisker", Color) = (0.97, 0.955, 0.93, 1)
        _SwayL ("Tip offset, left", Vector) = (0, 0, 0, 0)
        _SwayR ("Tip offset, right", Vector) = (0, 0, 0, 0)
        _Floor ("Ground (world Y)", Float) = -1000
        _Fade ("Fade", Range(0, 1)) = 1
        _Flash ("White flash (evolution)", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-465" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Whisker"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZWrite On
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _WhiskerColor;
                float4 _SwayL;
                float4 _SwayR;
                float _Floor;
                half _Fade;
                half _Flash;
            CBUFFER_END

            float4 _PawAIWind;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                float2 fur : TEXCOORD2;
                float4 rest : TEXCOORD3;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 dirWS : TEXCOORD1;
                float4 edge : TEXCOORD2;   // x = cách giữa sợi (điểm ảnh), y = nửa bề ngang (điểm ảnh), z = đậm nhạt, w = gốc → ngọn
                float fog : TEXCOORD3;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                float t = v.uv.y, len = v.rest.z;
                float3 tip = v.rest.x < 0.0 ? _SwayL.xyz : _SwayR.xyz;
                float3 bend = tip * (v.rest.w > 0.5 ? 0.4 : 1.0);
                float3 P = TransformObjectToWorld(v.positionOS.xyz + bend * (t * t));
                float3 D = TransformObjectToWorldDir(v.normalOS + bend * (2.0 * t / max(len, 1e-4)));
                float size = length(float3(unity_ObjectToWorld._m01, unity_ObjectToWorld._m11, unity_ObjectToWorld._m21));
                // gió: mỗi sợi 1 nhịp, chỉ lay ngọn
                float gust = _PawAIWind.w * (0.6 + 0.4 * sin(_Time.y * 2.1 + v.rest.y * 0.3)), trill = sin(_Time.y * 7.3 + v.rest.y * 2.4);
                P += (_PawAIWind.xyz * (0.10 + 0.03 * trill) + float3(0.0, 0.025 * trill, 0.0)) * (gust * len * size * t * t);
                P.y = max(P.y, _Floor + 0.004 * size);

                float4 c = TransformWorldToHClip(P), c2 = TransformWorldToHClip(P + D * (0.02 * size));
                float2 along = (c2.xy / max(c2.w, 1e-4) - c.xy / max(c.w, 1e-4)) * _ScreenParams.xy;
                float2 n = float2(-along.y, along.x) / max(length(along), 1e-5);
                float perMetre = length(UNITY_MATRIX_VP[1].xyz) * 0.5 * _ScreenParams.y / max(c.w, 1e-3);
                float half0 = 0.5 * v.fur.x * size * perMetre, halfW = max(half0, 0.55);
                c.xy += n * (v.uv.x * (halfW + 0.7) * 2.0 * c.w) / _ScreenParams.xy;

                o.positionCS = c;
                o.positionWS = P;
                o.dirWS = D;
                o.edge = float4(v.uv.x * (halfW + 0.7), halfW, saturate(half0 / halfW), t);
                o.fog = ComputeFogFactor(c.z);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half a = (half)saturate(i.edge.y + 0.5 - abs(i.edge.x)) * (half)i.edge.z * (1.0h - 0.35h * (half)i.edge.w) * _Fade;
                clip(a - 0.03h);
                Light light = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half atten = light.shadowAttenuation * light.distanceAttenuation;
                // sợi tròn: sáng theo góc giữa sợi và nắng, thêm vệt bóng dọc sợi
                half3 D = normalize(i.dirWS), V = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half td = dot(D, light.direction), body = sqrt(saturate(1.0h - td * td));
                half th = dot(D, normalize(light.direction + V)), shine = pow(saturate(1.0h - th * th), 24.0h);
                half3 albedo = _WhiskerColor.rgb * _BaseColor.rgb;
                half3 color = albedo * (light.color * (atten * (0.22h + 0.5h * body)) + SampleSH(half3(0.0h, 1.0h, 0.0h)) * 0.95h) + light.color * (atten * 0.22h * shine);
                color = lerp(color, half3(2.2h, 2.1h, 1.9h), _Flash);
                color = MixFog(color, i.fog);
                return half4(color, a);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
