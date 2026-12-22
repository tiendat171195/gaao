// Bóng mờ của bé (Leo tháp, 22/12): lưới bé chụp lại lúc lướt né / đỡ đòn, vẽ cộng sáng — viền sáng, giữa trong, chân tan dần.
// Màu + độ sáng đặt bằng MaterialPropertyBlock (_Color, HDR). Không nhận đèn, không đổ bóng, không ghi chiều sâu.
Shader "PawAI/Ghost"
{
    Properties
    {
        [HDR] _Color ("Color (HDR)", Color) = (0.6, 1.6, 2.6, 1)
        _Fill ("Middle brightness", Range(0, 1)) = 0.16
        _Rim ("Rim power", Range(0.5, 6)) = 1.7
        _FloorY ("Floor height (world)", Float) = -1000
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-1" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Ghost"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _FloorY;
                half _Fill;
                half _Rim;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half3 V = normalize(_WorldSpaceCameraPos - i.positionWS);
                half rim = pow(saturate(1.0 - abs(dot(normalize(i.normalWS), V))), _Rim);
                half feet = saturate((i.positionWS.y - _FloorY) * 2.5);
                return half4(_Color.rgb * ((rim + _Fill) * _Color.a * feet), 0.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
