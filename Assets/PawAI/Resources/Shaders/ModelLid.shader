// Mí mắt cho model 3D Hunyuan (mắt vẽ sẵn trong texture) — tấm mí mỏng ôm mặt đầu, nướng bằng Tools/Blender/eye_lids.py,
// nạp bằng ModelLids (PawAI.Pet.View). Màu đỉnh = màu lông quanh mắt (sRGB) → tô màu lông DNA y như ModelSkin (_FurColor, _FurRef, _TintAmount).
// UV0 = toạ độ mí (r, s): mắt nằm trong -1..1. _Close: 0 = mở (game tắt hẳn renderer), 1 = nhắm.
// Chỉ vẽ phần đã khép: mí trên hạ xuống, mí dưới nhích lên, gặp nhau hơi dưới tâm mắt thành đường cong ◡; sát mép mí là viền mi tối.
// Công thức khép mí phải giống EyeLidData.Cover / Alpha (C#) và ảnh xem trước của eye_lids.py.
// _BaseColor (ốm nhợt / hóa đá), _Dirt, _Wet/_WetLine, _RainWet, _Flash: SpeciesAvatar đặt chung với lông nên mí không lệch màu thân.
Shader "PawAI/ModelLid"
{
    Properties
    {
        [MainColor] _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _FurColor ("Fur color (DNA)", Color) = (1, 1, 1, 1)
        _FurRef ("Fur reference brightness", Range(0.05, 1)) = 0.8
        _TintAmount ("Fur tint amount", Range(0, 1)) = 1
        _Close ("Close", Range(0, 1)) = 0
        _LashColor ("Lash color", Color) = (0.12, 0.1, 0.1, 1)
        _Wet ("Wet", Range(0, 1)) = 0
        _WetLine ("Wet line (world Y)", Float) = -1000
        _RainWet ("Rain wet", Range(0, 1)) = 0
        _Dirt ("Dirt", Range(0, 1)) = 0
        _Wrap ("Wrap lighting", Range(0, 1)) = 0.45
        _Flash ("White flash (evolution)", Range(0, 1)) = 0
    }

    SubShader
    {
        // vẽ sau thân (trong suốt, không ghi độ sâu) để mép mí mờ dần vào lông
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-10" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZWrite Off
            ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _FurColor;
                half _FurRef;
                half _TintAmount;
                half _Close;
                half4 _LashColor;
                half _Wet;
                float _WetLine;
                half _RainWet;
                half _Dirt;
                half _Wrap;
                half _Flash;
            CBUFFER_END

            // giống EyeLidData (C#)
            #define LID_REACH 1.32
            #define LID_FADE 1.1
            #define LID_MEET (-0.12)
            #define LID_BOW 0.24
            #define LID_LASH 0.1

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 color : COLOR;
                float2 lid : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 lid : TEXCOORD2;
                half3 color : TEXCOORD3;
                half fogFactor : TEXCOORD4;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.lid = v.lid;
            #if defined(UNITY_COLORSPACE_GAMMA)
                o.color = saturate(v.color.rgb);
            #else
                o.color = SRGBToLinear(saturate(v.color.rgb));   // màu file là sRGB, như texture lông
            #endif
                o.fogFactor = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float r = i.lid.x, s = i.lid.y;
                float close = saturate(_Close);
                float bow = LID_BOW * close * (1.0 - r * r);
                float topE = LID_REACH + (LID_MEET - LID_REACH) * close - bow;
                float botE = -LID_REACH + (LID_MEET + LID_REACH) * close - bow;
                float cover = max(s - topE, botE - s);
                float aa = max(fwidth(s), 1e-4);
                float inside = saturate(cover / aa + 0.5);                          // mép mí khử răng cưa
                float rad = sqrt(r * r + s * s);
                float alpha = inside * saturate(1.0 - (rad - LID_FADE) / (LID_REACH - LID_FADE));
                clip(alpha - 0.004);

                // màu lông như ModelSkin: vùng kem nhạt đổi sang lông DNA, giữ sáng tối
                half3 tex = i.color;
                // dò vùng kem trên giá trị sRGB như ModelSkin (màu đỉnh đã đổi sang tuyến tính ở Vert)
            #if defined(UNITY_COLORSPACE_GAMMA)
                half3 st = tex;
            #else
                half3 st = pow(max(tex, half3(0.0, 0.0, 0.0)), half3(0.4545, 0.4545, 0.4545));
            #endif
                half mx = max(st.r, max(st.g, st.b)), mn = min(st.r, min(st.g, st.b));
                half sat = (mx - mn) / max(mx, 1e-3h);
                half lum = dot(st, half3(0.299h, 0.587h, 0.114h));
                half warm = smoothstep(0.05h, 0.09h, (st.r - st.b) / max(mx, 1e-3h));
                half yel = smoothstep(-0.03h, 0.03h, (st.g - st.b) - (st.r - st.g) * 0.5h);
                half furMask = saturate(1.0h - max(sat - 0.2h, 0.0h) * 5.0h) * smoothstep(0.12h, 0.3h, lum) * warm * yel;
                half3 fur = _FurColor.rgb * saturate(lum / max(_FurRef, 0.05h)) * saturate(lum / max(_FurRef, 0.05h));
                half3 albedo = lerp(tex, fur, furMask * _TintAmount) * _BaseColor.rgb;

                // viền mi tối sát mép (mảnh dần ở 2 khoé mắt), hơi mềm
                half lash = (1.0h - smoothstep(LID_LASH * 0.35, LID_LASH, cover)) * saturate(1.2h - abs(r) * 0.55h);
                albedo = lerp(albedo, _LashColor.rgb, lash * 0.85h);

                // bẩn / ướt như lông quanh đó (đơn giản: xỉn bụi, sẫm khi ướt)
                albedo = lerp(albedo, dot(albedo, half3(0.3h, 0.55h, 0.15h)) * half3(0.78h, 0.72h, 0.64h), _Dirt * 0.35h);
                half wet = max(_Wet * saturate((_WetLine - (float)i.positionWS.y) * 20.0 + 0.5), _RainWet);
                albedo = lerp(albedo, pow(max(albedo, half3(0.0, 0.0, 0.0)), half3(1.5, 1.5, 1.5)) * 0.8, wet);

                float3 N = normalize(i.normalWS);
                Light light = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half atten = light.shadowAttenuation * light.distanceAttenuation;
                half wrap = saturate((dot(N, light.direction) + _Wrap) / (1.0 + _Wrap));
                half3 color = albedo * light.color * (wrap * atten) + albedo * SampleSH(N);
                color = lerp(color, half3(2.4h, 2.35h, 2.2h), _Flash);
                color = MixFog(color, i.fogFactor);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
