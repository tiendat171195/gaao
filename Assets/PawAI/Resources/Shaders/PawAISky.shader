// Phase 21 — vòm trời + mây (SkyGen). Không sương, không bóng, vẽ trước mọi thứ.
// Vòm: màu đỉnh R = độ cao (0 chân trời → 1 đỉnh trời) → dải màu từ _PawAISkyHorizon tới _PawAISkyTop (DayNightView đổi theo giờ).
// Mây: màu đỉnh G = 1, ảnh _CloudTex (alpha) nhuộm _PawAICloudTint (đêm tối lại, hoàng hôn ửng hồng).
// Đêm quang mây (23/12): sao li ti nhấp nháy, dải ngân hà vắt ngang trời, vầng trăng tròn có quầng, tính thẳng trong shader theo hướng nhìn
// (_PawAIStars, _PawAIMoon: SceneryUnity.NightSky đặt; trận đấu tháp đặt 0 vì có trời riêng). Không thêm lưới, không thêm lượt vẽ.
// Núi xa (SkyGen.Mountains): màu đỉnh B > 0 = độ đậm của lớp núi, R = độ cao trong lớp; pha từ chính màu trời nên lúc nào cũng ăn với trời.
Shader "PawAI/Sky"
{
    Properties
    {
        _CloudTex ("Cloud", 2D) = "white" {}
        _NoiseTex ("Water noise (Milky Way dust, moon seas)", 2D) = "gray" {}
    }

    SubShader
    {
        Tags { "RenderType" = "Background" "RenderPipeline" = "UniversalPipeline" "Queue" = "Background" "PreviewType" = "Skybox" }

        Pass
        {
            Name "Sky"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _CloudTex_ST;
                float4 _NoiseTex_ST;
            CBUFFER_END

            TEXTURE2D(_CloudTex);
            SAMPLER(sampler_CloudTex);
            TEXTURE2D(_NoiseTex);
            SAMPLER(sampler_NoiseTex);
            float4 _PawAISkyTop;
            float4 _PawAISkyHorizon;
            float4 _PawAICloudTint;
            float4 _PawAIWeather;   // x mưa, z mây
            float4 _PawAIStars;     // x = độ rõ của trời đêm 0..1
            float4 _PawAIMoon;      // xyz = hướng tới trăng, w = độ rõ 0..1

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                float2 uv0 : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 dirWS : TEXCOORD2;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.color = v.color;
                o.uv = v.uv0;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.dirWS = TransformObjectToWorld(v.positionOS.xyz) - _WorldSpaceCameraPos;
                return o;
            }

            float3 Hash3(float2 p)
            {
                float3 q = frac(p.xyx * float3(0.1031, 0.1030, 0.0973));
                q += dot(q, q.yxz + 33.33);
                return frac((q.xxy + q.yzz) * q.zyx);
            }

            // Trời đêm theo hướng d. p = d chiếu lên mặt phẳng (tròn đều quanh đỉnh trời), px = cỡ 1 điểm ảnh trên mặt phẳng đó: sao luôn cỡ 1-2 điểm ảnh, không nhấp nháy răng cưa.
            half3 NightSky(float3 d, float2 p, float px)
            {
                half3 c = 0;
                half low = smoothstep(0.02, 0.2, d.y);   // sát chân trời chìm trong sương
                // ngân hà: vòng tròn nghiêng 58 độ, 2 chân chạm đồi; bụi sáng loang lổ + khe tối ở giữa
                float b = dot(d, float3(0.0847, 0.5299, -0.8438));
                half n1 = SAMPLE_TEXTURE2D_LOD(_NoiseTex, sampler_NoiseTex, p * 0.55 + 0.13, 0).a;
                half n2 = SAMPLE_TEXTURE2D_LOD(_NoiseTex, sampler_NoiseTex, p * 1.9 + 0.4, 0).a;
                half cloudy = n1 * 0.6 + n2 * 0.4;
                half band = exp(-b * b * 24.0) * (0.75 + 0.5 * n1);
                float rift = b + (n1 - 0.5) * 0.3 + 0.02;
                half dust = band * smoothstep(0.3, 0.75, cloudy) * (1.0 - 0.6 * exp(-rift * rift * 260.0));
                c += half3(0.012, 0.018, 0.042) * band + half3(0.062, 0.07, 0.115) * dust;
                // sao: 2 lớp ô, mỗi ô tối đa 1 sao; trong dải ngân hà dày hơn
                [unroll] for (int k = 0; k < 2; k++)
                {
                    float2 g = p * (k == 0 ? 26.0 : 58.0) + k * 17.3;
                    float2 id = floor(g);
                    float3 h = Hash3(id);
                    half dense = (k == 0 ? 0.4 : 0.34) + 0.45 * band;
                    half m = saturate((h.z - 1.0 + dense) / dense);   // 0 = không có sao .. 1 = sáng nhất
                    if (m <= 0.0) continue;
                    m = m * m * m;
                    float r = length(frac(g) - 0.2 - 0.6 * h.xy) / (k == 0 ? 26.0 : 58.0);
                    float rad = px * lerp(0.75, 1.7, k == 0 ? m : m * 0.4);
                    half s = exp(-r * r / (rad * rad)) + 0.12 * m * exp(-r / (rad * 3.0));
                    s *= 0.72 + 0.28 * sin(_Time.y * (1.4 + 3.0 * h.x) + h.y * 40.0);
                    c += lerp(half3(0.72, 0.85, 1.25), half3(1.2, 1.02, 0.82), h.x) * s * (k == 0 ? 0.35 + 1.3 * m : 0.28 + 0.4 * m);
                }
                return c * low;
            }

            // Trời mây kín / mưa (23/12: mưa rào mà trời vẫn xanh trong): lớp mây xám loang lổ kéo đều ngang trời, trôi chậm, tan vào sương ở chân trời.
            half3 Overcast(half3 sky, float3 d, half over)
            {
                float2 q = d.xz / (max(d.y, 0.0) + 0.2);
                float2 drift = _Time.y * float2(0.0035, 0.002);
                half n = SAMPLE_TEXTURE2D_LOD(_NoiseTex, sampler_NoiseTex, q * 0.06 + drift, 0).a * 0.62 + SAMPLE_TEXTURE2D_LOD(_NoiseTex, sampler_NoiseTex, q * 0.17 - drift * 1.6, 0).a * 0.38;
                half y = dot(lerp(_PawAISkyHorizon.rgb, sky, 0.6), half3(0.2126, 0.7152, 0.0722));
                half high = smoothstep(0.03, 0.32, d.y);
                half3 grey = lerp(_PawAISkyHorizon.rgb, half3(0.93, 0.97, 1.05) * y * lerp(0.72, 1.3, smoothstep(0.32, 0.7, n)), high);
                return lerp(sky, grey, over * lerp(0.55, 0.94, high));
            }

            // Vầng trăng: đĩa tròn viền mịn, vệt xám mờ, quầng dịu
            half4 Moon(float3 d, float px)
            {
                float3 m = _PawAIMoon.xyz;
                float a = length(d - m);
                const float R = 0.034;
                half disc = smoothstep(R + px, R - px, a);
                half3 c = half3(0.2, 0.25, 0.38) * exp(-a * 8.0) + half3(0.38, 0.42, 0.52) * exp(-a * 26.0);
                if (disc > 0.0)
                {
                    float3 u = normalize(cross(float3(0, 1, 0), m));
                    float2 q = float2(dot(d, u), dot(d, cross(m, u))) / R;
                    half sea = SAMPLE_TEXTURE2D_LOD(_NoiseTex, sampler_NoiseTex, q * 0.16 + 0.37, 0).a;
                    half3 face = half3(1.12, 1.08, 0.98) * (0.72 + 0.4 * smoothstep(0.35, 0.62, sea)) * (0.82 + 0.18 * sqrt(saturate(1.0 - dot(q, q))));
                    c = lerp(c, face, disc);
                }
                return half4(c, disc);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dirWS);
                float2 p = d.xz / (1.0 + max(d.y, -0.5));
                float px = max(length(fwidth(p)) * 0.7, 0.0004);
                half over = smoothstep(0.5, 0.95, _PawAIWeather.z);
                if (i.color.g > 0.5)
                {
                    half4 c = SAMPLE_TEXTURE2D(_CloudTex, sampler_CloudTex, i.uv);
                    float2 rim = saturate(min(i.uv, 1.0 - i.uv) * float2(7.0, 5.0));   // mép tấm mây tan hẳn, không lộ cạnh thẳng
                    c.a *= rim.x * rim.y * (3.0 - 2.0 * rim.x) * rim.x;
                    return half4(c.rgb * _PawAICloudTint.rgb * (1.0 - 0.35 * over), c.a * 0.92 * i.color.a * (1.0 - 0.85 * over));   // mây rời chìm vào lớp mây kín
                }
                if (i.color.b > 0.01)
                {
                    // rừng núi nhìn qua lớp không khí dày: sẫm hơn trời, ngả xanh lam; sườn hứng nắng sáng hơn; chân tan vào hơi nước chân trời
                    Light sun = GetMainLight();
                    half lit = saturate(dot(normalize(i.normalWS), sun.direction) * 0.8 + 0.2);
                    half3 air = lerp(_PawAISkyHorizon.rgb, _PawAISkyTop.rgb, 0.55);
                    air = lerp(air, dot(air, half3(0.2126, 0.7152, 0.0722)) * half3(0.96, 1.0, 1.06), 0.7 * over);
                    half3 body = air * half3(0.46, 0.6, 0.62) + sun.color * lit * half3(0.085, 0.09, 0.06);
                    return half4(lerp(_PawAISkyHorizon.rgb, body, i.color.b * smoothstep(0.03, 0.9, i.color.r)), 1.0);
                }
                half h = pow(saturate(i.color.r), 0.55);
                half3 sky = lerp(_PawAISkyHorizon.rgb, _PawAISkyTop.rgb, h);
                if (_PawAIStars.x > 0.01)
                {
                    half clear = (1.0 - smoothstep(0.55, 0.95, _PawAIWeather.z)) * (1.0 - saturate(_PawAIWeather.x));
                    half4 moon = Moon(d, px) * _PawAIMoon.w * (0.25 + 0.75 * clear);
                    sky += NightSky(d, p, px) * _PawAIStars.x * clear * (1.0 - moon.a);
                    sky = lerp(sky, 0, moon.a) + moon.rgb;
                }
                if (over > 0.01) sky = Overcast(sky, d, over);
                return half4(sky, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
