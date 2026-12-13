// Phase 21 — mặt nước hồ + suối + thác (TerrainMesher.PondWater / StreamWater).
// Màu đỉnh: R = độ sâu 0..1 (nông trong xanh ngọc → sâu xanh thẫm, đục dần), G = bọt (sát bờ, thác), B = tốc độ chảy (0 = hồ, > 0 = suối), A = độ đục.
// UV0.x = quãng đường dọc suối (vân nước chảy xuôi dòng). Sóng nhỏ + pháp tuyến từ nhiễu cuộn (_NoiseTex.A), phản chiếu màu trời (_PawAISkyColor),
// lấp lánh nắng, bọt bờ chập chờn, gợn sóng tròn quanh bé khi bé ở dưới nước (_PawAIRipple). Vẽ trong suốt sau vật đặc nên thấy thân bé chìm dưới nước.
// Vườn sống động: vệt sóng loang sau lưng bé đang bơi (_PawAIWake0..2), giọt mưa lốm đốm vòng gợn khắp mặt hồ / suối (_PawAIWeather.x),
// mưa thì mặt nước sẫm lại, bớt lấp lánh.
// Làm lại 13/12 (Dat: "hồ ao sen lâu lâu có bóng mây nhìn hơi bug"): bản cũ dán ảnh mây theo tọa độ mặt đất lên mặt hồ (mảng trắng trôi
// không khớp mây nào trên trời, nhòe theo sóng) và DayNightView đặt đĩa "bóng trăng" sáng + sao bằng khối lên mặt hồ dù trời không có trăng.
// Giờ mặt hồ soi trời thật theo hướng nhìn như gương: dải màu chân trời → đỉnh trời (_PawAISkyHorizon / _PawAISkyTop, giống vòm trời),
// mây chỉ soi ở tia phản chiếu thấp (vòng mây trên trời nằm sát chân trời), trời nhiều mây thì cả mặt hồ trắng đục đều; đêm sao lấp lánh
// tính trong shader theo hướng phản chiếu (đứng yên trên trời, không còn khối dán). Bóng mây lướt qua mặt nước mềm hơn trên đất
// (mặt nước chủ yếu là phản chiếu trời): chỉ sẫm nhẹ + tắt lấp lánh nắng.
Shader "PawAI/Water"
{
    Properties
    {
        _NoiseTex ("Noise (A)", 2D) = "gray" {}
        _ShallowColor ("Shallow", Color) = (0.2, 0.5, 0.5, 1)
        _DeepColor ("Deep", Color) = (0.03, 0.15, 0.2, 1)
        _FoamColor ("Foam", Color) = (0.93, 0.97, 0.97, 1)
        _WaveStrength ("Wave normal strength", Range(0, 3)) = 0.7
        _Sparkle ("Sun sparkle", Range(0, 4)) = 1.0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-10" "IgnoreProjector" = "True" }

        HLSLINCLUDE
        #include "PawAIScenery.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _NoiseTex_ST;
            half4 _ShallowColor;
            half4 _DeepColor;
            half4 _FoamColor;
            half _WaveStrength;
            half _Sparkle;
        CBUFFER_END

        TEXTURE2D(_NoiseTex);
        SAMPLER(sampler_NoiseTex);

        // vệt sóng sau lưng bé (xyz = chỗ, w = độ gợn 0..1), GardenScenery đặt
        float4 _PawAIWake0;
        float4 _PawAIWake1;
        float4 _PawAIWake2;
        // vòm trời (DayNightView đặt, dùng chung với PawAI/Sky): chân trời / đỉnh trời / màu mây
        float4 _PawAISkyHorizon;
        float4 _PawAISkyTop;
        float4 _PawAICloudTint;

        float WaterHash(float2 p)
        {
            p = frac(p * float2(0.1031, 0.1030));
            p += dot(p, p.yx + 33.33);
            return frac((p.x + p.y) * p.x);
        }

        // gợn sóng giọt mưa: mỗi ô `cell` m 1 giọt rơi ở chỗ ngẫu nhiên, vòng sóng loang ra rồi tắt; `rain` = tỉ lệ ô có giọt
        float2 RainRipples(float2 p, float t, float cell, float rain, float seed)
        {
            float2 g = 0;
            float2 c = floor(p / cell);
            for (int j = 0; j <= 1; j++)
            for (int k = 0; k <= 1; k++)
            {
                float2 id = c + float2(j, k) - 1.0 + step(0.5, frac(p / cell));   // 2×2 ô gần điểm nhất
                float h = WaterHash(id + seed);
                if (h > rain) continue;
                float2 center = (id + 0.2 + 0.6 * float2(WaterHash(id * 1.7 + seed + 3.1), WaterHash(id * 2.3 + seed + 7.7))) * cell;
                float life = frac(t * 0.9 + h * 7.0);
                float2 d = p - center;
                float r = length(d);
                float radius = life * cell * 0.55;
                float band = r - radius;
                float w = sin(band * 60.0) * exp(-band * band * 900.0) * (1.0 - life);
                g += (r > 1e-3 ? d / r : 0) * w;
            }
            return g;
        }

        float WakeRing(float2 p, float4 wake, float t)
        {
            float2 d = p - wake.xz;
            float r = length(d);
            return sin(r * 18.0 - t * 5.0) * exp(-r * 1.6) * saturate(wake.w);
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog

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
                float3 positionWS : TEXCOORD0;
                half4 color : COLOR;
                float2 uv : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                half fogFactor : TEXCOORD3;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
                float t = _Time.y;
                half still = v.color.b > 0.05 ? 0.4 : 1.0;   // suối phẳng hơn, hồ gợn sóng nhẹ
                positionWS.y += (sin(t * 1.3 + positionWS.x * 2.1) * 0.5 + sin(t * 1.7 + positionWS.z * 2.7) * 0.5) * 0.006 * still * (1.0 - v.color.g);
                o.positionWS = positionWS;
                o.positionCS = TransformWorldToHClip(positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.color = v.color;
                o.uv = v.uv0;
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half Height(float2 uv)
            {
                return SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, uv).a;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float t = _Time.y;
                half depth = saturate(i.color.r), foamV = saturate(i.color.g), speed = i.color.b;
                bool stream = speed > 0.05;
                float2 uvA, uvB;
                if (stream)
                {
                    uvA = float2(i.uv.x * 0.9 - t * speed * 0.55, i.uv.y * 0.35);
                    uvB = float2(i.uv.x * 1.6 - t * speed * 0.9, i.uv.y * 0.55 + 0.37);
                }
                else
                {
                    uvA = i.positionWS.xz * 0.32 + float2(t * 0.021, t * 0.013);
                    uvB = i.positionWS.xz * 0.57 - float2(t * 0.017, t * 0.024);
                }
                const float e = 0.012;
                half hA = Height(uvA), hB = Height(uvB);
                float2 grad = float2(Height(uvA + float2(e, 0)) - hA + Height(uvB + float2(e, 0)) - hB,
                                     Height(uvA + float2(0, e)) - hA + Height(uvB + float2(0, e)) - hB) / e;
                // gợn sóng tròn quanh bé (bé lội / bơi / té nước)
                float2 rd = i.positionWS.xz - _PawAIRipple.xz;
                float rdist = length(rd);
                half ring = sin(rdist * 26.0 - t * 7.0) * exp(-rdist * 2.2) * saturate(_PawAIRipple.w);
                grad += (rdist > 1e-3 ? rd / rdist : float2(0, 0)) * ring * 6.0;
                // vệt sóng loang sau lưng bé bơi
                float2 wp = i.positionWS.xz;
                half wake = 0;
                [unroll] for (int wi = 0; wi < 3; wi++)
                {
                    float4 wk = wi == 0 ? _PawAIWake0 : (wi == 1 ? _PawAIWake1 : _PawAIWake2);
                    if (wk.w <= 0.01) continue;
                    float2 wd = wp - wk.xz;
                    float wr = length(wd);
                    half wring = WakeRing(wp, wk, t);
                    wake += abs(wring);
                    grad += (wr > 1e-3 ? wd / wr : float2(0, 0)) * wring * 4.0;
                }
                // giọt mưa lốm đốm khắp mặt nước (2 lớp ô lệch nhau)
                half rain = saturate(_PawAIWeather.x);
                if (rain > 0.01)
                {
                    grad += RainRipples(wp, t, 0.55, rain * 0.85, 1.0) * 5.0;
                    grad += RainRipples(wp + 0.27, t * 1.13 + 0.4, 0.38, rain * 0.6, 17.0) * 4.0;
                }
                float3 N = normalize(float3(-grad.x * 0.012 * _WaveStrength, 1.0, -grad.y * 0.012 * _WaveStrength));

                float3 V = GetWorldSpaceNormalizeViewDir(i.positionWS);
                Light light = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half cloudShade = PawAICloudShade(i.positionWS);
                // bóng cây / nhà như cũ; bóng mây trên mặt nước nhẹ hơn trên đất (mặt nước chủ yếu là phản chiếu trời)
                half shadow = lerp(0.6, 1.0, light.shadowAttenuation) * lerp(1.0, cloudShade, 0.5);
                half3 baseCol = lerp(_ShallowColor.rgb, _DeepColor.rgb, pow(depth, 0.75));
                baseCol *= (SampleSH(float3(0, 1, 0)) * 0.6 + light.color * shadow * 0.55);
                half fres = pow(1.0 - saturate(dot(N, V)), 4.0);

                // soi trời theo hướng nhìn (gương): tia phản chiếu càng dựng → càng gần đỉnh trời
                float3 Rf = reflect(-V, N);
                half up = saturate(Rf.y);
                half3 skyHor = _PawAISkyHorizon.rgb, skyTop = _PawAISkyTop.rgb;
                if (dot(skyHor, skyHor) + dot(skyTop, skyTop) < 1e-5) { skyHor = _PawAISkyColor.rgb; skyTop = _PawAISkyColor.rgb; }   // chưa có vòm trời
                half3 sky = lerp(skyHor, skyTop, smoothstep(0.02, 0.6, up));
                half cover = saturate(_PawAIWeather.z);
                half3 cloudCol = _PawAICloudTint.a > 0.0 ? _PawAICloudTint.rgb : half3(0.92, 0.93, 0.95);
                if (_PawAICloudShadow.z > 0.0)
                {
                    // vòng mây trên trời nằm thấp sát chân trời: chỉ tia phản chiếu thấp (mép hồ phía xa) mới thấy mây, trôi chậm theo gió
                    float az = atan2(Rf.z, Rf.x) * 0.15915;   // -0.5..0.5 (×3 → ảnh lặp liền, không có đường nối)
                    float2 cuv = float2(az * 3.0 + _PawAICloudShadow.x * 0.0015, up * 1.4 + 0.37);
                    half cd = SAMPLE_TEXTURE2D_LOD(_PawAICloudTex, sampler_PawAICloudTex, cuv, 0).r;
                    half band = smoothstep(0.0, 0.05, up) * (1.0 - smoothstep(0.18, 0.4, up));
                    half low = smoothstep(0.55 - cover * 0.3, 0.85 - cover * 0.3, cd) * band;
                    sky = lerp(sky, cloudCol, low * 0.8);
                }
                sky = lerp(sky, cloudCol * 0.9, cover * 0.5);   // trời nhiều mây: mặt hồ trắng đục đều, không loang lổ
                sky *= 1.0 - rain * 0.25;
                half3 color = lerp(baseCol, sky, saturate(fres * 0.8 + 0.08));
                // đêm: sao lấp lánh soi trên mặt hồ (theo hướng phản chiếu: sao đứng yên trên trời, gợn theo sóng)
                half night = saturate(_PawAINight);
                if (night > 0.05 && rain < 0.5)
                {
                    float2 sp = Rf.xz / max(Rf.y, 0.2) * 9.0;
                    float2 sc = floor(sp);
                    float sh = WaterHash(sc + 11.7);
                    if (sh > 0.93)
                    {
                        float2 sf = frac(sp) - (0.3 + 0.4 * float2(WaterHash(sc + 3.1), WaterHash(sc + 7.3)));
                        half star = exp(-dot(sf, sf) * 160.0) * (0.55 + 0.45 * sin(t * (2.0 + sh * 6.0) + sh * 40.0));
                        color += half3(1.0, 1.0, 1.15) * star * smoothstep(0.15, 0.65, night) * (1.0 - cover) * (1.0 - rain * 2.0);
                    }
                }
                half3 H = SafeNormalize(light.direction + V);
                // lấp lánh nắng: chấm nhỏ, có trần (13/12: trước đây gắt quá thành vệt trắng loang khắp mặt hồ)
                half glint = pow(saturate(dot(N, H)), 400.0) * _Sparkle * shadow * cloudShade * (1.0 - rain * 0.7);
                color += light.color * min(glint, 0.55);
                // bọt: sát bờ chập chờn theo nhiễu, thác / chỗ chảy xiết trắng xóa, vòng sóng quanh bé
                half n = Height(i.positionWS.xz * 1.7 + float2(t * 0.05, -t * 0.04));
                half foam = saturate((foamV + (n - 0.5) * 0.5 - 0.35) * 2.5);
                if (stream) foam = max(foam, saturate(foamV * (0.6 + Height(uvB * 2.0) * 0.8)));
                foam = max(foam, saturate(ring * 1.5) * 0.6);
                foam = max(foam, saturate(wake * 1.2 - 0.2) * 0.45);
                foam *= 0.55;   // bọt mép nước chỉ là viền mỏng mờ, không phủ trắng cả vùng nước nông
                half3 foamCol = _FoamColor.rgb * saturate(light.color * shadow * 0.7 + SampleSH(float3(0, 1, 0)) * 0.8);
                color = lerp(color, foamCol, foam);
                // nước nông vẫn ra màu nước (không trong suốt tới mức thấy rõ cát nhạt bên dưới thành mảng trắng đục)
                half alpha = lerp(0.52, 0.94, pow(depth, 0.6));
                alpha = max(alpha, foam * 0.95) * i.color.a;
                alpha = saturate(alpha + fres * 0.25);
                color = MixFog(color, i.fogFactor);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
