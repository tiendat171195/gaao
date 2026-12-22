// Leo tháp (22/12): mọi thứ tự sáng, không nhận ánh sáng, trong sân đấu tháp + bản đồ tháp 3D (rẻ, 1 shader cho 6 kiểu). _Mode chọn kiểu:
//   0 = dung nham: vỏ sẫm trôi chậm, mạch nóng + vùng nóng sáng rực (màu đỉnh R = gần bờ → nóng hơn)
//   1 = biển mây dưới chân tháp: cuộn chậm, mặt phía sáng rõ hơn, chớp sét loé trong mây (_ArenaGlowB)
//   2 = màng năng lượng trong cổng lên tầng: xoáy vào giữa, _Level 0 = khép (tối mờ) .. 1 = mở (sáng rực); UV0 = toạ độ trong cổng 0..1
//   3 = thẻ sáng cộng dồn: màu đỉnh RGB = màu, A × 8 = độ mạnh, _Level = nhân chung; UV0 = góc thẻ -1..1; UV1 = (nửa rộng, nửa cao của thẻ luôn quay về camera — 0,0 = thẻ đứng yên,
//       z = hình: 0 quầng sáng mềm, 1 trăng / mặt trời, 2 cột sáng, 3 sao lấp lánh, 4 ngọn lửa, 5 tia sét, 6 hào quang xoay, 7 sao băng, 8 cực quang, 9 cầu vồng; w = pha 0..1)
//   4 = nét ấn trên mặt sân: màu đỉnh R / G = độ sáng theo nguồn A / B, B = tốc độ mạch sáng chạy; UV0 = (dọc nét, ngang nét -1..1); _Level = độ sáng chung;
//       _ColA = màu nhuộm khi ra chiêu / lên thắng (rgb HDR, a = nhuộm bao nhiêu)
//   5 = thác đổ (nước, dung nham, nhựa độc, cát): UV0 = (ngang -1..1, mét dọc dòng), A đỉnh = mờ dần 2 đầu; _ColA sáng nhất, _ColB, _ColC; _ColC.a = độ đục
// Trộn premultiplied (One, OneMinusSrcAlpha): kiểu 0, 1 đục hẳn + ghi chiều sâu; 2, 5 trong suốt; 3, 4 cộng sáng.
Shader "PawAI/ArenaFlow"
{
    Properties
    {
        _NoiseTex ("Noise (R ripple, G cells, B fine, A swell)", 2D) = "gray" {}
        _Mode ("Mode", Float) = 0
        [HDR] _ColA ("Hot / lit", Color) = (2.6, 1.5, 0.5, 1)
        [HDR] _ColB ("Middle", Color) = (1.4, 0.35, 0.06, 1)
        [HDR] _ColC ("Dark", Color) = (0.05, 0.02, 0.02, 1)
        _Scale ("Tiling (1/m)", Float) = 0.12
        _Speed ("Speed", Float) = 1
        _Level ("Level", Range(0, 2)) = 1
        _Fogless ("Ignore fog (sky cards)", Float) = 0
        [HideInInspector] _ZWrite ("ZWrite", Float) = 1
        [HideInInspector] _SinkA ("Sunk sectors 0-3", Vector) = (0, 0, 0, 0)
        [HideInInspector] _SinkB ("Sunk sectors 4-7", Vector) = (0, 0, 0, 0)
        [HideInInspector] _SinkFrom ("Sunk from radius", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+10" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite [_ZWrite]
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "PawAIArena.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _NoiseTex_ST;
                half4 _ColA;
                half4 _ColB;
                half4 _ColC;
                float _Scale;
                float _Speed;
                half _Mode;
                half _Level;
                half _ZWrite;
                half _Fogless;
                float4 _SinkA;   // 8 cung vật cảnh quanh sân đã lún bao nhiêu (0..1; A = cung 0-3, B = 4-7): lửa, quầng sáng của cung nào tắt theo cung đó
                float4 _SinkB;
                float _SinkFrom; // chỉ tính các thẻ cách tâm sân xa hơn chừng này (m)
            CBUFFER_END

            TEXTURE2D(_NoiseTex);
            SAMPLER(sampler_NoiseTex);

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv0 : TEXCOORD0;
                float4 uv1 : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float4 color : COLOR;
                float3 uvFog : TEXCOORD1;
                float2 card : TEXCOORD2;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
                float t = _Time.y * _Speed;
                if (_Mode > 0.5 && _Mode < 1.5)   // biển mây phập phồng chậm
                    positionWS.y += (sin(t * 0.23 + positionWS.x * 0.11) + sin(t * 0.17 + positionWS.z * 0.13)) * 0.35;
                if (_Mode > 2.5 && _Mode < 3.5 && dot(v.uv1.xy, v.uv1.xy) > 1e-6)   // thẻ quay mặt về camera, nhích ra trước 1 chút cho khỏi cắt vào vật
                {
                    float3 toCam = normalize(_WorldSpaceCameraPos - positionWS);
                    float3 right = normalize(cross(float3(0.0, 1.0, 0.0), toCam) + float3(1e-4, 0.0, 0.0));
                    float2 q = v.positionOS.xz;
                    float turn = frac(atan2(q.y, q.x) / 6.2831853 + 1.0) * 8.0;
                    float4 pick = 1.0 - saturate(abs(fmod(floor(turn), 4.0) - float4(0.0, 1.0, 2.0, 3.0)) * 8.0);
                    v.uv1.xy *= 1.0 - dot(turn < 4.0 ? _SinkA : _SinkB, pick) * step(_SinkFrom, length(q));
                    if (v.uv1.z > 6.5 && v.uv1.z < 7.5)   // sao băng: thẻ dài lướt chéo xuống, mỗi chu kỳ hiện 1 lần
                    {
                        float3 up = cross(toCam, right), dir = normalize(right * 0.86 + up * 0.5);
                        float s = frac(t * 0.075 + v.uv1.w) * 11.0;
                        positionWS -= dir * (s * v.uv1.x * 3.2);
                        right = dir;
                        toCam = normalize(cross(right, cross(toCam, right)));
                        v.color.a *= saturate(sin(saturate(s) * 3.1416));
                    }
                    positionWS += right * (v.uv0.x * v.uv1.x) + cross(toCam, right) * (v.uv0.y * v.uv1.y) + toCam * min(0.3, v.uv1.x * 0.4);
                }
                o.positionWS = positionWS;
                o.positionCS = TransformWorldToHClip(positionWS);
                o.color = v.color;
                o.uvFog = float3(v.uv0, ComputeFogFactor(o.positionCS.z));
                o.card = v.uv1.zw;
                return o;
            }

            half4 Tex(float2 uv)
            {
                return SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, uv);
            }

            half3 Lava(float2 wp, half shore, float t)
            {
                float2 p = wp * _Scale;
                float2 drift = float2(0.011, 0.007) * t;
                float2 warp = float2(Tex(p * 0.5 + drift).a, Tex(p * 0.5 - drift + 0.37).a) - 0.5;   // vỏ uốn theo dòng
                float2 q = p + warp * 0.6;
                half vein = saturate(1.0 - abs(Tex(q * 0.85 + drift).a - 0.5) * 11.0);           // mạch lớn uốn lượn
                half thin = saturate(1.0 - abs(Tex(q * 1.9 - drift * 1.6 + 0.3).a - 0.5) * 9.0);  // mạch nhánh
                half crack = saturate(Tex(q * 1.7 + 0.21).g * 1.1 - 0.35);                       // nứt vỏ (mảng to nhỏ lẫn lộn)
                half heat = Tex(p * 0.33 - drift * 1.4 + 0.63).a;                                // vùng nóng rộng trôi chậm
                half hot = saturate((heat - 0.5) * 4.0 + shore * 0.6);
                half beat = 0.88 + 0.12 * sin(t * 0.9 + heat * 9.0);                             // phập phồng
                half k = saturate(vein * vein * 0.85 + thin * thin * 0.4 + crack * (0.12 + 0.5 * hot) + hot * hot * 0.62) * beat;
                half3 col = lerp(_ColC.rgb, _ColB.rgb, smoothstep(0.03, 0.45, k));
                return lerp(col, _ColA.rgb, smoothstep(0.5, 1.0, k));
            }

            half3 CloudSea(float2 wp, float t)
            {
                float2 p = wp * _Scale;
                float2 d = float2(0.012, 0.005) * t;
                const float2 toLight = float2(0.021, 0.013);
                half n1 = Tex(p * 0.4 + d).a, n2 = Tex(p * 0.95 - d * 1.6 + 0.31).a, n3 = Tex(p * 2.3 + d * 2.2).r;
                half h = n1 * 0.55 + n2 * 0.32 + n3 * 0.13;
                half hl = Tex(p * 0.4 + d + toLight).a * 0.55 + Tex(p * 0.95 - d * 1.6 + 0.31 + toLight * 1.6).a * 0.32 + n3 * 0.13;
                half lit = saturate(0.45 + (h - hl) * 5.5);
                half3 col = lerp(_ColC.rgb, _ColB.rgb, smoothstep(0.34, 0.62, h));
                col = lerp(col, _ColA.rgb, lit * smoothstep(0.4, 0.68, h));
                // chớp trong mây: từng vùng loé khi nguồn B sáng lên
                half cell = Tex(p * 0.17 + 0.5).a;
                return col + _ArenaGlowB.rgb * (smoothstep(0.5, 0.75, cell) * h * 0.55);
            }

            half4 Portal(float2 uv, half edgeA, float t)
            {
                float2 q = (uv * 2.0 - 1.0) * float2(1.0, 1.15);
                float r = length(q) + 1e-4;
                float a = atan2(q.y, q.x) * 0.15915494;
                // xoáy vào giữa: 2 lớp nhiễu trong toạ độ cực (mức LOD 0 để không lộ đường nối ở góc ±180°)
                half n1 = SAMPLE_TEXTURE2D_LOD(_NoiseTex, sampler_NoiseTex, float2(a * 2.0 + r * 0.55 - t * 0.04, r * 0.5 + t * 0.11), 0).a;
                half n2 = SAMPLE_TEXTURE2D_LOD(_NoiseTex, sampler_NoiseTex, float2(a * 3.0 - r * 0.8 + t * 0.06, r * 0.9 + t * 0.19), 0).r;
                half swirl = saturate((n1 * 0.65 + n2 * 0.5 - 0.38) * 2.4);
                half core = saturate(1.0 - r * 0.95);
                half level = saturate(_Level);
                half3 col = lerp(_ColC.rgb, _ColB.rgb, swirl * (0.35 + 0.65 * level));
                col += _ColA.rgb * (swirl * swirl * (0.12 + 0.75 * level) + core * core * level * 1.4) * (0.6 + 0.4 * _Level);
                half alpha = saturate(lerp(0.86, 0.95, level)) * edgeA;
                return half4(col * edgeA, alpha);
            }

            half3 Card(float2 q, half3 color, float shape, float phase, float t, half fog, inout half cover)
            {
                float r = length(q);
                half soft = saturate(1.0 - r);
                if (shape < 0.5) return color * (soft * soft * (0.35 + 0.65 * soft) * fog * (0.9 + 0.1 * sin(t * 1.7 + phase * 40.0)));   // quầng đèn
                if (shape < 1.5)   // trăng / mặt trời: đĩa sáng có vết loang nhẹ + quầng toả
                {
                    half disc = smoothstep(0.36, 0.345, r);
                    half spot = Tex(q * 0.31 + 0.2).a;
                    return color * (disc * (0.72 + 0.5 * smoothstep(0.35, 0.65, spot)) + soft * soft * soft * 0.42);
                }
                if (shape < 2.5)   // cột sáng: mềm 2 bên, đậm ở chân, tan dần lên trên (nửa cao âm = lộn ngược: tia rọi từ trên xuống)
                {
                    half side = saturate(1.0 - abs(q.x));
                    half up = saturate(0.5 - q.y * 0.5);
                    half dust = 0.75 + 0.5 * Tex(float2(q.x * 0.12 + phase, q.y * 0.16 - t * 0.02)).a;
                    return color * (side * side * up * up * smoothstep(-1.0, -0.6, q.y) * dust * fog);
                }
                if (shape < 3.5)
                {
                    half star = soft * soft * soft + 0.5 * saturate(1.0 - abs(q.x) * 9.0) * soft * soft + 0.5 * saturate(1.0 - abs(q.y) * 9.0) * soft * soft;
                    return color * (star * (0.62 + 0.38 * sin(t * (0.7 + phase * 2.2) + phase * 47.0)));
                }
                if (shape < 4.5)   // ngọn lửa: giọt bụng phình, ngọn lắc + tách lưỡi theo nhiễu, lõi vàng
                {
                    float y = q.y * 0.5 + 0.5;
                    float sway = (Tex(float2(phase * 3.1, t * 0.4 - y * 0.3)).a - 0.5) * 2.2 * y * y;
                    half lick = Tex(float2(q.x * 0.24 + phase, y * 0.34 - t * 0.8)).r;
                    float w = sqrt(saturate(y * 3.2)) * pow(max(0.0, 1.0 - y), 0.75) * 0.92;
                    half body = saturate((w - abs(q.x - sway)) * 3.0);
                    body = saturate(body * 1.35 - lick * (0.25 + 1.5 * y)) * step(0.012, y);
                    half core = saturate((w * 0.55 - abs(q.x - sway * 0.8)) * 4.0) * saturate(1.05 - y * 1.7);
                    half top = max(color.r, max(color.g, color.b));
                    cover = saturate(body * 1.6) * 0.92 * fog;   // lửa che nền sáng phía sau, khỏi bạc màu khi cộng sáng lên đá trắng
                    return (color * (body * (0.75 + 0.35 * y)) + lerp(color, half3(top, top, top), 0.38) * (core * body * 0.8)) * fog;
                }
                if (shape < 5.5)   // tia sét: đường gấp khúc loé rồi tắt
                {
                    float beat = floor(t * 0.8 + phase * 9.0), k = frac(t * 0.8 + phase * 9.0);
                    float on = step(0.62, frac(sin(beat * 12.9898 + phase * 78.233) * 43758.5453));
                    float x0 = (Tex(float2(q.y * 0.21 + beat * 0.37, beat * 0.173)).a - 0.5) * 1.1 + (Tex(float2(q.y * 1.1 + beat * 0.71, 0.31)).r - 0.5) * 0.34;
                    float d = abs(q.x - x0);
                    half glow = saturate(1.0 - d * 2.6);
                    return color * ((saturate(1.0 - d * 26.0) * 1.6 + glow * glow * 0.3) * on * exp(-k * 6.0) * (0.65 + 0.35 * sin(k * 70.0)) * saturate(2.4 - 2.4 * abs(q.y)));
                }
                if (shape < 6.5)   // hào quang: nan quạt sáng xoay chậm
                {
                    float a = atan2(q.y, q.x) * 0.15915494;
                    half r1 = SAMPLE_TEXTURE2D_LOD(_NoiseTex, sampler_NoiseTex, float2(a * 2.0 + t * 0.012, 0.23 + phase), 0).a;
                    half r2 = SAMPLE_TEXTURE2D_LOD(_NoiseTex, sampler_NoiseTex, float2(a * 5.0 - t * 0.02, 0.61 + phase), 0).a;
                    half rays = smoothstep(0.44, 0.66, r1) * 0.7 + smoothstep(0.46, 0.7, r2) * 0.45;
                    return color * ((rays * smoothstep(0.02, 0.22, r) + 0.25 * soft) * soft * soft * fog);
                }
                if (shape < 7.5)
                {
                    half head = saturate(q.x * 0.5 + 0.5);   // sao băng: đầu sáng, đuôi tan dần
                    return color * (saturate(1.0 - abs(q.y) / max(0.04, 1.0 - head * 0.2)) * (1.0 - head) * (1.0 - head) + saturate(1.0 - length(float2((q.x + 0.94) * 9.0, q.y))) * 2.0);
                }
                if (shape < 8.5)   // cực quang: màn sáng uốn lượn, chân sắc, tan dần lên trên, sọc dọc chạy ngang
                {
                    float wave = (Tex(float2(q.x * 0.19 + phase + t * 0.012, 0.37)).a - 0.5) * 0.9 + (Tex(float2(q.x * 0.47 - t * 0.02 + phase * 3.0, 0.71)).r - 0.5) * 0.24;
                    float up = (q.y + 0.42 - wave) / 1.15;
                    half foot = smoothstep(0.0, 0.07, up), fade = saturate(1.0 - up);
                    half ray = 0.55 + 0.75 * Tex(float2(q.x * 0.85 + wave * 0.6 - t * 0.03, 0.13 + phase)).r;
                    half side = 1.0 - q.x * q.x;
                    half3 tip = lerp(color, color.brg, 0.45);   // ngọn ngả sang màu khác
                    return lerp(color, tip, saturate(up * 1.3)) * (foot * fade * fade * ray * side * side);
                }
                float arc = (length(float2(q.x, q.y + 0.15)) - 0.74) * 12.0;   // cầu vồng: đỏ ngoài → tím trong
                half band = saturate(1.0 - arc * arc);
                half3 rainbow = saturate(half3(1.0 - abs(arc - 0.62) * 1.5, 1.0 - abs(arc) * 1.45, 1.0 - abs(arc + 0.6) * 1.35));
                return color * rainbow * (band * saturate(q.y * 2.2 + 0.2));
            }

            half4 Fall(float2 uv, half amount, float phase, float t)
            {
                half n1 = Tex(float2(uv.x * 0.16 + phase, uv.y * 0.13 - t * 0.34)).a;
                half n2 = Tex(float2(uv.x * 0.42 - phase, uv.y * 0.26 - t * 0.62)).r;
                half streak = saturate((n1 * 0.75 + n2 * 0.45 - 0.36) * 2.3);
                half edge = 1.0 - smoothstep(0.5, 1.0, abs(uv.x) + (n2 - 0.5) * 0.7);
                half3 col = lerp(_ColC.rgb, _ColB.rgb, streak) + _ColA.rgb * (streak * streak * streak);
                half k = edge * amount * _Level;
                return half4(col * k, k * _ColC.a);
            }

            half3 Inlay(float2 uv, half4 amount, float3 positionWS, float t)
            {
                half across = abs(uv.y);
                half core = smoothstep(0.42, 0.2, across), halo = saturate(1.0 - across);
                halo *= halo * 0.42;
                half run = 0.5 + 0.5 * sin(uv.x * 1.7 - t * 2.3 * amount.b);   // mạch sáng chạy dọc nét
                run *= run * run;
                half k = (core + halo) * (0.78 + 0.6 * run) * _Level;
                half3 lit = lerp(_ArenaGlowA.rgb * amount.r + _ArenaGlowB.rgb * amount.g, _ColA.rgb * (amount.r + amount.g), _ColA.a);
                return lit * k + ArenaWave(positionWS, half3(0.55, 0.55, 0.55)) * (core + halo);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float t = _Time.y * _Speed;
                if (_Mode > 4.5)
                {
                    half4 fall = Fall(i.uvFog.xy, i.color.a, i.card.y, t);
                    half seen = ComputeFogIntensity(i.uvFog.z);
                    return half4(lerp(unity_FogColor.rgb * fall.a, fall.rgb, seen), fall.a);
                }
                if (_Mode > 3.5)
                {
                    half3 lit = Inlay(i.uvFog.xy, i.color, i.positionWS, t) * ComputeFogIntensity(i.uvFog.z);
                    return half4(lit, 0.0);
                }
                if (_Mode > 2.5)
                {
                    half cover = 0.0;
                    half3 card = Card(i.uvFog.xy, i.color.rgb, i.card.x, i.card.y, t, lerp(ComputeFogIntensity(i.uvFog.z), 1.0, _Fogless), cover);
                    return half4(card * (i.color.a * 8.0 * _Level), cover * saturate(_Level));
                }
                if (_Mode > 1.5)
                {
                    half4 portal = Portal(i.uvFog.xy, i.color.a, t);
                    return portal;
                }
                half3 col = _Mode < 0.5 ? Lava(i.positionWS.xz, i.color.r, t) : CloudSea(i.positionWS.xz, t);
                col += ArenaWave(i.positionWS, half3(0.1, 0.1, 0.1));
                col = MixFog(col, i.uvFog.z);
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
