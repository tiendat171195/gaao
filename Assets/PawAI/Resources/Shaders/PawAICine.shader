// G72 — phông năng lượng sau lưng bé trong hoạt cảnh cận mặt (HuntScene.Cine): 1 tấm phủ kín khung hình, vẽ hết bằng công thức, không cần ảnh.
// Mỗi hệ 1 kiểu (_Mode): 0 vệt lao ngang (Bão nét, bé chưa có hệ) · 1 biển lửa bốc lên · 2 xoáy nước, sóng bạc · 3 tia nắng + vòng hào quang
// · 4 thép nguội, vảy lục giác + ánh quét · 5 xoáy khói tím quanh nhật thực.
// _Floor = 1: tấm nằm dưới chân bé (đất tối, ánh hệ hắt lên quanh chân, vết nứt sáng), mép tan vào phông.
// Hàng 2505: sau trời (trời đè lên mọi thứ không ghi độ sâu), trước lớp lông 2510.
// Chỉ vẽ trong hoạt cảnh (lúc đó máy không vẽ bãi, cây, quái), nên không cộng thêm tải vào trận.
Shader "PawAI/Cine"
{
    Properties
    {
        _Deep ("Deep (linear)", Vector) = (0.05, 0.02, 0.05, 1)
        _Main ("Main (linear HDR)", Vector) = (2, 0.6, 0.1, 1)
        _Core ("Core (linear HDR)", Vector) = (3, 1.8, 0.5, 1)
        _Mode ("Element", Float) = 1
        _T ("Clock", Float) = 0
        _Burst ("Burst 0..1", Range(0, 1)) = 0
        _Glow ("Halo behind the head", Range(0, 2)) = 1
        _Aspect ("Width / height", Float) = 0.5625
        _Mid ("Head on screen (uv)", Vector) = (0.5, 0.55, 0, 0)
        _Floor ("Floor", Float) = 0
        [HideInInspector] _Src ("Src", Float) = 1
        [HideInInspector] _Dst ("Dst", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-495" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend [_Src] [_Dst], One Zero
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Deep;
                half4 _Main;
                half4 _Core;
                float _Mode;
                float _T;
                half _Burst;
                half _Glow;
                float _Aspect;
                float4 _Mid;
                half _Floor;
                half _Src;
                half _Dst;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv0 : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv0;
                return o;
            }

            float Hash(float2 p)
            {
                float3 q = frac(float3(p.xyx) * 0.1031);
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
            }

            float Fbm(float2 p)
            {
                float s = Noise(p) * 0.5;
                p = float2(p.x * 1.6 + p.y * 1.2, p.y * 1.6 - p.x * 1.2) + 3.1;
                s += Noise(p) * 0.27;
                p = float2(p.x * 1.6 + p.y * 1.2, p.y * 1.6 - p.x * 1.2) + 1.7;
                return s + Noise(p) * 0.15;
            }

            // vệt kéo dài từ tâm ra ngoài: `n` múi quanh vòng, mỗi múi chạy ra 1 tốc độ
            float Streaks(float a, float r, float n, float speed, float sharp)
            {
                float k = (a / 6.2831853 + 0.5) * n, id = floor(k), f = abs(frac(k) - 0.5) * 2.0;
                float h = Hash(float2(id, 7.0)), run = frac(h * 5.0 + _T * speed * (0.6 + 0.8 * h) - r * 0.55);
                return smoothstep(sharp, 0.0, f) * step(0.5, h) * smoothstep(0.0, 0.25, run) * smoothstep(1.0, 0.35, run);
            }

            half3 Ramp(float x)   // tối → màu hệ → lõi
            {
                half3 c = lerp(_Deep.rgb, _Main.rgb, (half)smoothstep(0.12, 0.62, x));
                return lerp(c, _Core.rgb, (half)smoothstep(0.62, 1.05, x));
            }

            half3 Fire(float2 p, float2 d, float r)
            {
                float2 w = float2(Fbm(p * 2.1 + float2(0.0, -_T * 1.2)), Fbm(p * 2.1 + float2(5.2, -_T * 1.5))) - 0.46;
                // 2 lớp lưỡi lửa: lớp xa to, chậm, đỏ sẫm; lớp gần mảnh, nhanh, sáng. Sống lửa = chỗ nhiễu đổi dấu nên có nét, không thành mây
                float far = Fbm(p * float2(2.6, 1.0) + w * 1.5 + float2(0.0, -_T * 1.8));
                float near = Fbm(p * float2(5.2, 1.7) + w * 2.6 + float2(2.0, -_T * 3.6));
                float ridge = pow(saturate(1.0 - abs(near - 0.45) * 6.5), 2.0);
                float height = 0.62 - p.y * 0.4 + 0.22 * exp(-d.x * d.x * 3.0) + 0.25 * _Burst;     // càng lên cao càng thưa, cao nhất ở sau lưng
                float body = smoothstep(0.62, 0.05, far + 0.5 - height);
                half3 c = lerp(_Deep.rgb, _Main.rgb * half3(0.7, 0.34, 0.2), (half)body);
                c = lerp(c, _Main.rgb, (half)(ridge * body * 0.85));
                return c + _Core.rgb * (half)(ridge * ridge * body * smoothstep(0.55, 0.1, far + 0.42 - height) * (0.5 + 0.5 * _Burst));
            }

            half3 Water(float2 p, float2 d, float r)
            {
                float a = atan2(d.y, d.x), warp = Fbm(p * 2.2 + _T * 0.25) - 0.45;
                float s = a * 3.0 + 9.0 * sqrt(r + 0.05) - _T * 3.0 + warp * 2.6;                   // 3 nhánh xoáy, mỗi nhánh 1 đường bọt mảnh
                float band = 0.5 + 0.5 * sin(s), crest = pow(band, 14.0), crest2 = pow(saturate(0.5 + 0.5 * sin(s * 2.0 + 2.2 + warp * 4.0)), 22.0);
                float net = pow(saturate(1.0 - abs(Fbm(p * 4.6 + float2(_T * 0.35, warp * 2.0)) - 0.46) * 9.0), 3.0);   // vân sáng đáy nước
                float fade = smoothstep(1.9, 0.15, r);
                half3 c = _Deep.rgb + _Main.rgb * (half)((0.1 + 0.5 * band * band) * fade);
                return c + _Core.rgb * (half)((crest * 0.55 + crest2 * 0.22) * fade * (0.8 + 0.8 * _Burst) + 0.16 * net * fade);
            }

            /// Bụi sao rải rác: mỗi ô vài phần trăm có 1 đốm tròn lóe 4 cánh, nằm lệch trong ô.
            float Motes(float2 q, float cut)
            {
                float2 i = floor(q), f = frac(q) - 0.5 - (float2(Hash(i + 17.0), Hash(i + 43.0)) - 0.5) * 0.4, e = abs(f);
                return step(cut, Hash(i)) * (exp(-dot(f, f) * 90.0) + 0.7 * exp(-e.x * e.y * 700.0 - (e.x + e.y) * 9.0) * smoothstep(0.3, 0.1, max(e.x, e.y)));
            }

            half3 Halo(float2 p, float2 d, float r)
            {
                float a = atan2(d.y, d.x), t = _T * 0.35;
                float ray = Noise(float2(cos(a + t), sin(a + t)) * 5.0) * Noise(float2(cos(a - t * 1.7), sin(a - t * 1.7)) * 9.0 + 4.0);
                ray = smoothstep(0.12, 0.62, ray) * smoothstep(2.0, 0.1, r);
                float ring = exp(-abs(r - 0.6 - 0.05 * _Burst) * 46.0), ring2 = exp(-abs(r - 0.7) * 90.0) * step(0.35, frac((a + t * 2.0) * 5.7295779));
                float dust = Motes((p + float2(0.0, -_T * 0.12)) * 22.0, 0.975) * smoothstep(1.7, 0.2, r);
                return Ramp(0.2 + 0.32 * smoothstep(1.5, 0.0, r) + 0.42 * ray + 0.2 * _Burst) + _Core.rgb * (half)(ring * 0.75 + ring2 * 0.5 + dust * 0.9);
            }

            half3 Steel(float2 p, float2 d, float r)
            {
                float2 q = p * 5.2, s = float2(1.0, 1.7320508);                                      // lưới lục giác
                float2 h1 = frac(q / s) * s - s * 0.5, h2 = frac((q + s * 0.5) / s) * s - s * 0.5;
                float2 g = dot(h1, h1) < dot(h2, h2) ? h1 : h2;
                float2 id = q - g;
                float edge = 0.5 - max(abs(g.x), dot(abs(g), float2(0.5, 0.8660254)));
                float lit = Hash(id * 1.37), wave = sin(length(id / 5.2 - (p - d)) * 9.0 - _T * 7.0) * 0.5 + 0.5;
                float sweep = pow(saturate(1.0 - abs(frac(dot(p, float2(0.42, 0.24)) - _T * 0.55) - 0.5) * 4.2), 3.0);
                half3 c = _Deep.rgb * (half)(1.0 + 1.4 * lit) + _Main.rgb * (half)(0.16 * lit * wave + 0.34 * sweep);
                c += _Core.rgb * (half)(smoothstep(0.045, 0.0, edge) * (0.1 + 0.5 * wave * smoothstep(1.6, 0.2, r) + 0.6 * _Burst));
                return c + _Core.rgb * (half)(Streaks(atan2(d.y, d.x), r, 70.0, 1.6, 0.5) * smoothstep(0.35, 1.1, r) * 0.35);
            }

            half3 Eclipse(float2 p, float2 d, float r)
            {
                float a = atan2(d.y, d.x), tw = a + 1.5 / (r + 0.35) - _T * 0.9;
                float smoke = Fbm(float2(cos(tw), sin(tw)) * (1.5 + r * 1.3) + float2(r * 2.4 - _T * 0.7, 0.0));
                float ring = exp(-abs(r - 0.62) * 24.0) * (0.55 + 0.9 * Noise(float2(cos(a - _T), sin(a - _T)) * 4.0));
                float flare = exp(-abs(r - 0.62) * 7.0) * smoothstep(0.4, 0.8, Noise(float2(cos(a + _T * 0.4), sin(a + _T * 0.4)) * 8.0));
                float star = Motes(p * 24.0, 0.975) * (0.5 + 0.5 * sin(_T * 6.0 + p.x * 40.0));
                half3 c = Ramp((smoke - 0.16) * 0.95 * smoothstep(0.35, 0.95, r) + 0.08);
                c *= (half)lerp(0.25, 1.0, smoothstep(0.42, 0.66, r));                               // lòng nhật thực đen
                return c + _Core.rgb * (half)(ring * (0.9 + _Burst) + flare * 0.32 + star * 0.8);
            }

            half3 Dash(float2 p, float2 d, float r)
            {
                float2 q = float2(p.x * 0.94 + p.y * 0.34, p.y * 0.94 - p.x * 0.34);                 // vệt lao chéo, nhiều hàng nhanh chậm
                float row = q.y * 26.0, id = floor(row), h = Hash(float2(id, 3.0)), f = abs(frac(row) - 0.5) * 2.0;
                float run = frac(q.x * (0.22 + 0.3 * h) + h * 9.0 + _T * (1.6 + 2.4 * h));
                float line1 = smoothstep(0.85, 0.1, f) * smoothstep(0.0, 0.1, run) * smoothstep(0.62, 0.1, run) * step(0.35, h);
                float row2 = q.y * 9.0, h2 = Hash(float2(floor(row2), 11.0)), run2 = frac(q.x * 0.2 + h2 * 5.0 + _T * (0.9 + h2));
                float wide = smoothstep(1.0, 0.2, abs(frac(row2) - 0.5) * 2.0) * smoothstep(0.0, 0.3, run2) * smoothstep(1.0, 0.3, run2);
                half3 c = Ramp(0.2 + 0.34 * wide + 0.2 * smoothstep(1.4, 0.0, r) + 0.2 * _Burst);
                return c + _Core.rgb * (half)(line1 * (0.32 + 0.4 * _Burst));
            }

            half3 Back(float2 uv)
            {
                float2 p = (uv - 0.5) * 2.0 * float2(_Aspect, 1.0), d = (uv - _Mid.xy) * 2.0 * float2(_Aspect, 1.0);
                float r = length(d);
                half3 c;
                if (_Mode < 0.5) c = Dash(p, d, r);
                else if (_Mode < 1.5) c = Fire(p, d, r);
                else if (_Mode < 2.5) c = Water(p, d, r);
                else if (_Mode < 3.5) c = Halo(p, d, r);
                else if (_Mode < 4.5) c = Steel(p, d, r);
                else c = Eclipse(p, d, r);
                c += _Main.rgb * (half)(exp(-r * r * 5.0) * 0.24) * _Glow;                             // quầng sau đầu: tách bé khỏi phông
                c += _Core.rgb * (half)(Streaks(atan2(d.y, d.x), r, 90.0, 2.6, 0.6) * smoothstep(0.35, 1.1, r) * 0.7) * _Burst;   // bung: vạch tốc độ bắn ra
                c *= (half)(1.0 - 0.5 * smoothstep(0.7, 1.25, length(p * float2(0.9, 0.85))));       // 4 góc tối lại như phim
                return c;
            }

            half4 Ground(float2 uv)
            {
                float2 p = (uv - 0.5) * 2.0;
                p *= 2.35;                                                                              // tấm đất rộng (máy đặt sát đất vẫn nằm trong), hoa văn gom quanh bé
                float r = length(p), crack = 1.0 - saturate(abs(Fbm(p * 4.5) - 0.46) * (26.0 - 14.0 * _Burst));
                half3 c = _Deep.rgb * 0.55h + _Main.rgb * (half)(0.2 * exp(-r * 4.0) * (1.0 + 1.5 * _Burst));
                c += (_Main.rgb * 0.6h + _Core.rgb * 0.3h) * (half)(crack * exp(-r * 3.2) * (0.35 + 1.3 * _Burst));
                c *= (half)(1.0 - 0.62 * exp(-dot(p, p) * 46.0));                                     // bóng ngay dưới bé
                return half4(c, (half)smoothstep(2.35, 1.3, r));
            }

            half4 Frag(Varyings i) : SV_Target
            {
                if (_Floor > 0.5h) return Ground(i.uv);
                return half4(Back(i.uv), 1.0h);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
