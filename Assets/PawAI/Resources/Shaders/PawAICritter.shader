// 23/12 — thú nhỏ trong vườn (vịt, nai, thỏ: model 1 lưới, không có xương): shader tự gập lưới theo vài khớp mềm nên thú gật đầu, ngoảnh nhìn,
// cúi gặm cỏ, vểnh tai, bước bốn chân. Chiếu sáng giống PawAI/Model (nắng bọc, bóng mây, ướt mưa).
// Mọi số đo tính trong khung thân: mét, gốc giữa hai chân trên mặt đất, +Z = đầu, +Y = lên. _Fit0..2 = 3 hàng ma trận đỉnh lưới → khung thân
// (GardenCritter đặt 1 lần lúc gắn model).
//   _JointA/B/C = khớp gập trước sau, từ gốc ra ngọn (vd cổ → đầu → tai): x, y = chỗ khớp (cao, trước), z = trục phần ngọn nghiêng về trước (radian),
//                 w = nửa bề rộng vùng chuyển mềm. _Bend.xyz = góc từng khớp (radian, dương = cúi về trước), _Bend.w = ngoảnh ngang ở khớp B.
//   _LegF / _LegB = chân trước / sau: khớp hông (cao, trước), z = nửa bề dày vùng chân theo chiều dọc thân, w = độ cao khớp gối (0 = không có chân).
//   _Swing / _Knee = góc 4 chân (trước trái, trước phải, sau trái, sau phải): đưa cả chân / gập ống chân.
Shader "PawAI/Critter"
{
    Properties
    {
        _BaseMap ("Base map", 2D) = "white" {}
        [MainColor] _BaseColor ("Base color", Color) = (1, 1, 1, 1)
        _Fit0 ("Mesh to body row 0", Vector) = (1, 0, 0, 0)
        _Fit1 ("Mesh to body row 1", Vector) = (0, 1, 0, 0)
        _Fit2 ("Mesh to body row 2", Vector) = (0, 0, 1, 0)
        _JointA ("Joint A (y, z, tilt, soft)", Vector) = (0, 0, 0, 0)
        _JointB ("Joint B (y, z, tilt, soft)", Vector) = (0, 0, 0, 0)
        _JointC ("Joint C (y, z, tilt, soft)", Vector) = (0, 0, 0, 0)
        _Bend ("Bend A, B, C + turn B", Vector) = (0, 0, 0, 0)
        _LegF ("Front legs (y, z, half, knee)", Vector) = (0, 0, 0, 0)
        _LegB ("Back legs (y, z, half, knee)", Vector) = (0, 0, 0, 0)
        _Swing ("Leg swing FL FR BL BR", Vector) = (0, 0, 0, 0)
        _Knee ("Knee bend FL FR BL BR", Vector) = (0, 0, 0, 0)
        _Wrap ("Wrap lighting", Range(0, 1)) = 0.35
        _Gloss ("Gloss", Range(0, 1)) = 0.05
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "PawAIScenery.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            float4 _Fit0;
            float4 _Fit1;
            float4 _Fit2;
            float4 _JointA;
            float4 _JointB;
            float4 _JointC;
            float4 _Bend;
            float4 _LegF;
            float4 _LegB;
            float4 _Swing;
            float4 _Knee;
            half _Wrap;
            half _Gloss;
        CBUFFER_END

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);

        // gập quanh trục ngang tại `pivot` (cao, trước): góc dương = phần trên đổ về trước, phần trước chúc xuống
        void Pitch(inout float3 q, inout float3 n, float2 pivot, float angle)
        {
            float s, c;
            sincos(angle, s, c);
            float2 r = q.yz - pivot;
            q.yz = pivot + float2(r.x * c - r.y * s, r.x * s + r.y * c);
            n.yz = float2(n.y * c - n.z * s, n.y * s + n.z * c);
        }

        float JointWeight(float3 rest, float4 joint)
        {
            if (joint.w <= 0.0) return 0.0;
            float s, c;
            sincos(joint.z, s, c);
            return smoothstep(-joint.w, joint.w, dot(rest.yz - joint.xy, float2(c, s)));
        }

        void Leg(inout float3 q, inout float3 n, float3 rest, float4 leg, float2 swing, float2 knee)
        {
            if (leg.z <= 0.0) return;
            float side = smoothstep(-leg.z * 0.25, leg.z * 0.25, rest.x);
            float along = smoothstep(leg.z * 1.5, leg.z, abs(rest.z - leg.y));
            float hip = along * smoothstep(leg.x + leg.z * 0.3, leg.x - leg.z * 1.1, rest.y);
            float shin = along * smoothstep(leg.w + leg.z * 0.4, leg.w - leg.z * 0.4, rest.y);
            Pitch(q, n, float2(leg.w, leg.y), lerp(knee.x, knee.y, side) * shin);
            Pitch(q, n, leg.xy, lerp(swing.x, swing.y, side) * hip);
        }

        // đỉnh + pháp tuyến (khung lưới) → sau khi gập khớp
        void CritterPose(inout float3 positionOS, inout float3 normalOS)
        {
            float4 p = float4(positionOS, 1.0);
            float3 rest = float3(dot(_Fit0, p), dot(_Fit1, p), dot(_Fit2, p)), q = rest;
            float3 n = float3(dot(_Fit0.xyz, normalOS), dot(_Fit1.xyz, normalOS), dot(_Fit2.xyz, normalOS));
            Leg(q, n, rest, _LegF, _Swing.xy, _Knee.xy);
            Leg(q, n, rest, _LegB, _Swing.zw, _Knee.zw);
            // ngọn trước, gốc sau: khớp gốc cuốn theo cả phần ngọn đã gập
            Pitch(q, n, _JointC.xy, _Bend.z * JointWeight(rest, _JointC));
            float b = JointWeight(rest, _JointB), s, c;
            Pitch(q, n, _JointB.xy, _Bend.y * b);
            sincos(_Bend.w * b, s, c);
            float2 r = float2(q.x, q.z - _JointB.y);
            q.xz = float2(r.x * c + r.y * s, _JointB.y - r.x * s + r.y * c);
            n.xz = float2(n.x * c + n.z * s, n.z * c - n.x * s);
            Pitch(q, n, _JointA.xy, _Bend.x * JointWeight(rest, _JointA));
            float k = 1.0 / max(dot(_Fit0.xyz, _Fit0.xyz), 1e-8);   // nghịch đảo: xoay + co giãn đều
            q -= float3(_Fit0.w, _Fit1.w, _Fit2.w);
            positionOS = (q.x * _Fit0.xyz + q.y * _Fit1.xyz + q.z * _Fit2.xyz) * k;
            normalOS = n.x * _Fit0.xyz + n.y * _Fit1.xyz + n.z * _Fit2.xyz;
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
                CritterPose(v.positionOS.xyz, v.normalOS);
                float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionWS = positionWS;
                o.positionCS = TransformWorldToHClip(positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = TRANSFORM_TEX(v.uv0, _BaseMap);
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor;
                half3 color = PawAILight(tex.rgb, i.positionWS, normalize(i.normalWS), i.positionCS, _Wrap, _Gloss, 0.0);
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

            struct ShadowVaryings
            {
                float4 positionCS : SV_POSITION;
            };

            ShadowVaryings ShadowVert(ShadowAttributes v)
            {
                ShadowVaryings o;
                CritterPose(v.positionOS.xyz, v.normalOS);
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
                o.positionCS = positionCS;
                return o;
            }

            half4 ShadowFrag(ShadowVaryings i) : SV_Target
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
                float3 normalOS : NORMAL;
            };

            struct DepthVaryings
            {
                float4 positionCS : SV_POSITION;
            };

            DepthVaryings DepthVert(DepthAttributes v)
            {
                DepthVaryings o;
                CritterPose(v.positionOS.xyz, v.normalOS);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                return o;
            }

            half DepthFrag(DepthVaryings i) : SV_Target
            {
                return i.positionCS.z;
            }
            ENDHLSL
        }
    }
    FallBack Off
}
