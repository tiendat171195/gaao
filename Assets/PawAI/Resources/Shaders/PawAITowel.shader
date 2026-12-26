// Khăn bông lau khô bé sau tắm (26/12, Dat: "Làm lại model khăn lau ... Đang không thật"). Lưới: TowelGen.Sheet (vải đang rủ) / TowelGen.Folded (khăn gấp).
//   * _Shell = 0: mặt vải đặc, đổ bóng; _Shell 0..1: các lớp vỏ vẽ chồng lên cùng lưới, mỗi lớp chỉ giữ ngọn vòng bông cao hơn nó → mép khăn tơi, không sắc như giấy.
//     Mỗi lớp là 1 vật liệu thêm vào MeshRenderer (Unity vẽ lại phần lưới cuối), như PawAI/ModelFur.
//   * _DesignTex: màu khăn + alpha = chỗ có vòng bông (dải dệt, viền may phẳng thì không mọc). _TerryTex: R cao, G ngọn sáng, B mảng bông ngả hướng, A tơ.
//   * UV0 = (dọc bề dài khăn, bề rộng) 0..1; UV1.z = mặt dưới, UV1.w = khe tối giữa các lớp khăn gấp.
Shader "PawAI/Towel"
{
    Properties
    {
        [NoScaleOffset] _DesignTex ("Design (rgb, a = pile)", 2D) = "white" {}
        [NoScaleOffset] _TerryTex ("Terry loops (linear)", 2D) = "gray" {}
        _Tile ("Terry tiles over the towel (u, v)", Vector) = (9, 6, 0, 0)
        _Pile ("Pile height (m, object space)", Float) = 0.0042
        _Shell ("Shell 0..1", Range(0, 1)) = 0
        _Relief ("Relief height (m)", Range(0, 0.02)) = 0.0035
        _Damp ("Damp 0..1 (warm wash cloth)", Range(0, 1)) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "PawAIScenery.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _Tile;
            float _Pile;
            half _Shell;
            half _Relief;
            half _Damp;
            half _SrcBlend;
            half _DstBlend;
        CBUFFER_END

        TEXTURE2D(_DesignTex);
        SAMPLER(sampler_DesignTex);
        TEXTURE2D(_TerryTex);
        SAMPLER(sampler_TerryTex);
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On
            Blend [_SrcBlend] [_DstBlend], One OneMinusSrcAlpha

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
                float4 uv1 : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half2 sideFog : TEXCOORD3;   // x = khe tối, y = sương
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                // ngọn vòng bông rũ xuống 1 chút theo trọng lượng
                float3 n = v.normalOS;
                float3 p = v.positionOS.xyz + (n + float3(0.0, -0.25 * _Shell, 0.0)) * (_Pile * _Shell);
                o.positionWS = TransformObjectToWorld(p);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(n);
                o.uv = v.uv0;
                o.sideFog = half2(v.uv1.w, ComputeFogFactor(o.positionCS.z));
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half4 design = SAMPLE_TEXTURE2D(_DesignTex, sampler_DesignTex, i.uv);
                float2 t = i.uv * _Tile.xy;
                half4 terry = SAMPLE_TEXTURE2D(_TerryTex, sampler_TerryTex, t);
                half lay = terry.b * 0.5h + SAMPLE_TEXTURE2D(_TerryTex, sampler_TerryTex, t * 0.31 + 0.37).b * 0.5h - 0.5h;   // mảng bông ngả hướng: mặt khăn loang sáng tối nhẹ
                float3 N = normalize(i.normalWS), V = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half graze = 1.0h - saturate(abs(dot(N, V)));
                half a = 1.0h;
                if (_Shell > 0.001h)
                {
                    a = saturate((terry.r + lay * 0.3h - _Shell * 0.86h) * 3.5h) * design.a;
                    a *= 1.0h - 0.35h * _Shell * _Shell;
                    clip(a - 0.04h);
                }
                float3 flat3 = N;
                N = PawAIBump(N, i.positionWS, lerp(terry.a * 0.25h, terry.r, design.a), _Relief * (1.0h - 0.6h * graze));
                half shade = 0.86h + 0.18h * _Shell + 0.34h * lay * design.a + 0.08h * _Shell * terry.g;
                shade *= lerp(1.0h, 0.72h + 0.4h * terry.r, design.a * (1.0h - _Shell));   // chân vòng bông tối hơn ngọn
                shade *= 1.0h - 0.16h * _Damp;   // khăn ấm nhúng nước vắt ráo: sẫm hơn chút, bóng rất nhẹ
                half3 albedo = design.rgb * shade * (1.0h - 0.62h * i.sideFog.x);
                half3 color = PawAILightWet(albedo, i.positionWS, N, flat3, i.positionCS, 0.45h, 0.14h * _Damp);
                // tơ bông ở mép bắt nắng: viền khăn sáng mềm
                Light light = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half rim = graze * graze * graze * design.a * (1.0h - i.sideFog.x);
                color += albedo * (rim * 0.45h) * (SampleSH(flat3) + light.color * (light.shadowAttenuation * (0.25h + 0.6h * saturate(dot(-V, light.direction)))));
                color = MixFog(color, i.sideFog.y);
                return half4(color, a);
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
