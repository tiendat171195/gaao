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
// Làm lại 16/12 (Dat: "hồ sen vẫn thế, tôi cần suối chạy thật"): mặt nước không còn nhận bóng mây (đáy hồ cũng không — PawAIScenery.hlsl),
// bỏ dải mây soi ở mép hồ (ảnh bóng mây dán lên nhìn như vệt lạ); màu hồ sen xanh ngọc. Suối: _NoiseTex = TextureGen.WaterNoise
// (R gợn mịn, G ô bọt, B nhiễu mịn, A sóng lớn). UV1.xy = hướng nước chảy (thế giới x, z). 2 lớp gợn kéo dài dọc dòng trôi xuôi
// theo tốc độ (B màu đỉnh) + gờ nước sáng + bọt li ti trôi theo dòng, mép suối bọt viền; đoạn thác (tốc độ > 1,15) thành vệt trắng
// dài đổ xuống. Vũng dưới chân thác: gợn tròn dồn dập + bọt (_PawAIFall). Cửa suối đổ vào hồ: gợn loang + bọt trôi ra giữa hồ (_PawAIInflow).
// 16/12 lần 2 (Dat: "làm dòng nước nhìn thật hơn, ao nước cũng vậy"): phản chiếu theo Fresnel (nhìn xuống thấy trong, nhìn xiên soi trời),
// mép xa của ao soi hàng cây xanh sẫm (ao có cây quanh bờ), vân nắng lăn tăn dưới đáy chỗ nước nông (caustics: 2 lớp gợn chồng nhau),
// thêm 1 lớp gợn mịn cho mặt ao, ánh nắng loang mềm quanh chấm lấp lánh, nước nông trong hơn (thấy đáy sỏi), suối tương phản rõ hơn.
// 22/12 (Dat: vườn "yên bình hơn, giống thật hơn"): hồ hết màu xanh đen. Nước trong: mép nông mờ dần vào sỏi (không còn viền cắt),
// xuống sâu ngả xanh ngọc; trời soi nhạt hơn và hàng cây quanh bờ soi bóng xanh dịu ở nửa xa; vân nắng dưới đáy hồ chuyển sang PawAI/Terrain
// (vẽ ngay trên sỏi), shader này chỉ còn vẽ vân nắng cho suối.
// 23/12: _Mirror = phần soi trời cố định; vũng nước mưa (SceneryUnity.PuddleMat) nông, đáy đất nâu nên soi trời mạnh hơn ao, sát mép (độ sâu 0) chỉ là đất ướt sẫm.
// 23/12 lần 2: ao sen trên đường đi dạo soi ảnh vòng bờ thật (_RingTex, WaterMirror.cs ghi 1 lần lúc dựng cảnh): cây, dải hoa bên kia bờ in xuống nước, rung theo gợn.
// Nước bắn (bé vọc nước, chuồn chuồn chấm đuôi): _PawAISplash0..2 = (x, độ mạnh, z, tuổi giây) → gợn vòng loang ra + vòng bọt lúc mới bắn.

Shader "PawAI/Water"
{
    Properties
    {
        _NoiseTex ("Water noise (R ripple, G foam cells, B fine, A swell)", 2D) = "gray" {}
        _ShallowColor ("Shallow", Color) = (0.30, 0.50, 0.40, 1)
        _DeepColor ("Deep", Color) = (0.075, 0.27, 0.22, 1)
        _FoamColor ("Foam", Color) = (0.93, 0.97, 0.97, 1)
        _WaveStrength ("Wave normal strength", Range(0, 3)) = 0.7
        _Sparkle ("Sun sparkle", Range(0, 4)) = 1.0
        _Mirror ("Sky mirror (pond 0.09, rain puddle higher)", Range(0, 1)) = 0.09
        _RingTex ("Panorama of the shore seen from the pond (lower half: colour, A cover; upper half: distance / 64 m)", 2D) = "black" {}
        _RingAt ("Panorama centre x, z, first guess of the shore distance (0 = none), top tan", Vector) = (0, 0, 0, 1)
        _RingBlur ("Panorama blur (mip; big lake seen from far = softer)", Range(0, 3)) = 0.6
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
            half _Mirror;
            float4 _RingAt;
            half _RingBlur;
        CBUFFER_END

        TEXTURE2D(_NoiseTex);
        SAMPLER(sampler_NoiseTex);
        TEXTURE2D(_RingTex);
        SAMPLER(sampler_RingTex);

        // vệt sóng sau lưng bé (xyz = chỗ, w = độ gợn 0..1), GardenScenery đặt
        float4 _PawAIWake0;
        float4 _PawAIWake1;
        float4 _PawAIWake2;
        // vòm trời (DayNightView đặt, dùng chung với PawAI/Sky): chân trời / đỉnh trời / màu mây
        float4 _PawAISkyHorizon;
        float4 _PawAISkyTop;
        float4 _PawAICloudTint;
        // cửa suối đổ vào hồ: xy = chỗ (x, z), zw = hướng nước chảy vào hồ × độ mạnh (GardenScenery đặt; 0 = không có)
        float4 _PawAIInflow;
        // chân thác: xyz = chỗ nước đổ xuống vũng, w = độ mạnh (GardenScenery đặt; 0 = không có)
        float4 _PawAIFall;
        // nước bắn: x, độ mạnh 0..1, z, tuổi (giây; ≥ 1,6 = tắt) — GardenScenery.Splash
        float4 _PawAISplash0;
        float4 _PawAISplash1;
        float4 _PawAISplash2;
        // đàn vịt (GardenDucks đặt): Box = tâm (x, z), bán kính vùng có sóng, số con (0 = không có); từng con: xy = chỗ, zw = hướng × độ mạnh (0,2 = nổi yên .. 1 = bơi nhanh)
        float4 _PawAIDuckBox;
        float4 _PawAIDuck0;
        float4 _PawAIDuck1;
        float4 _PawAIDuck2;
        float4 _PawAIDuck3;

        // nước quanh 1 con vịt: vòng gợn sát thân + vài gợn cong mềm ngay sau đuôi, tan hết trong chừng một thân vịt. Trả về sóng (âm dương, để sáng / sẫm),
        // cộng độ dốc vào `grad`, `under` = bóng thân soi xuống nước. 27/12 (Dat: "vịt có các vệt sau đuôi"): bỏ 2 cánh sóng chữ V, chúng thành đường kẻ thẳng dài hơn 1 m
        half DuckWake(float2 wp, float4 k, float2 body, float t, inout float2 grad, inout half under)
        {
            float2 d = wp - k.xy;
            float s = max(length(k.zw), 0.05);
            float2 f = k.zw / s, r = float2(f.y, -f.x);
            float a = dot(d, f), b = dot(d, r);
            float e = length(float2(a / body.x, b / body.y));
            float gap = max((e - 1.0) * body.y, 0.0);                       // cách mép thân (m)
            half near = cos(gap * 95.0 - t * (3.0 + s * 4.0)) * exp(-gap * 20.0) * (0.45 + 0.55 * s) * step(0.9, e);
            float2 tail = float2(a + body.x * 0.55, b);                      // tính từ gốc đuôi
            float far = length(tail), wide = body.y * 0.9 + far * 0.35;
            half soft = cos(far * 46.0 - t * 5.0) * exp(-b * b / (wide * wide)) * exp(-far / body.x * 2.2) * smoothstep(0.0, body.x * 0.5, -tail.x) * saturate(s * 1.4 - 0.3) * 0.5;
            grad += (dot(d, d) > 1e-6 ? normalize(d) : f) * near * 3.0 + (f * tail.x + r * tail.y) / max(far, 1e-3) * soft * 3.0;
            under = max(under, saturate(1.7 - e * 0.85));
            return near * 0.6 + soft * 0.6;
        }

        #define RING_FAR 64.0
        // tia phản chiếu từ điểm q (tính từ tâm ao) theo hướng dir, tan góc ngước `rise`, gặp vật cách tâm ao `away` m: chỗ đó nằm đâu trong ảnh vòng bờ (x = hướng 0..1, y = độ cao 0..1)
        float2 RingUv(float2 q, float2 dir, float rise, float away)
        {
            float b = dot(q, dir);
            float reach = sqrt(max(b * b - dot(q, q) + away * away, 0.0)) - b;
            float2 at = q + dir * reach;
            return float2(atan2(at.y, at.x) / 6.2831853, clamp(rise * reach / (away * _RingAt.w), 0.01, 0.97));
        }

        float RingFar(float2 uv)
        {
            return max(SAMPLE_TEXTURE2D_LOD(_RingTex, sampler_RingTex, float2(uv.x, 0.5 + 0.5 * uv.y), 0).r * RING_FAR, 7.0);
        }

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
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _FORWARD_PLUS _CLUSTER_LIGHT_LOOP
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
                half4 color : COLOR;
                float2 uv : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                half fogFactor : TEXCOORD3;
                float3 flow : TEXCOORD4;   // xy = hướng chảy, z = suối / thác / ao lớn của tuyến đi dạo (0 = nước trong vườn; 1 = suối sẫm soi cây; thác thêm sợi nước; ao thoáng soi trời)
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
                float t = _Time.y;
                bool stream = v.color.b > 0.05;
                half still = stream ? 0.4 : 1.0;   // suối phẳng hơn, hồ gợn sóng nhẹ
                positionWS.y += (sin(t * 1.3 + positionWS.x * 2.1) * 0.5 + sin(t * 1.7 + positionWS.z * 2.7) * 0.5) * 0.006 * still * (1.0 - v.color.g);
                // suối: gợn nhỏ chạy xuôi dòng (mặt nước nhấp nhô trôi theo dòng, không đứng yên như tấm kính)
                if (stream) positionWS.y += sin(v.uv0.x * 13.0 - t * v.color.b * 9.0) * 0.006 * (1.0 - smoothstep(1.15, 1.8, v.color.b));
                o.positionWS = positionWS;
                o.positionCS = TransformWorldToHClip(positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.color = v.color;
                o.uv = v.uv0;
                o.flow = v.uv1.xyz;
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 Tex(float2 uv)
            {
                return SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, uv);
            }

            half Height(float2 uv)
            {
                return Tex(uv).a;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float t = _Time.y;
                half depth = saturate(i.color.r), foamV = saturate(i.color.g), speed = i.color.b;
                bool stream = speed > 0.05;
                half fallK = stream ? smoothstep(1.15, 1.8, speed) : 0.0;   // 1 = đoạn thác dựng đứng
                float2 wp = i.positionWS.xz;
                float2 grad = 0;          // độ dốc mặt nước (thế giới x, z) → pháp tuyến
                half flowFoam = 0;        // bọt trôi theo dòng / vệt trắng thác
                half crest = 0;           // gờ nước sáng trôi xuôi dòng
                half strand = 1;          // thác: độ đặc của từng dải nước rơi (0 = khe hở)
                half wide = saturate(i.flow.z);
                half lanes = 0;           // sọc dòng chảy: vệt sáng mảnh dọc dòng trôi xuôi (16/12 tối: nhìn xa / ban đêm vẫn thấy nước chảy)
                if (stream)
                {
                    float2 fdir = i.flow.xy;
                    fdir = dot(fdir, fdir) > 1e-6 ? normalize(fdir) : float2(0, -1);
                    float2 side = float2(-fdir.y, fdir.x);
                    float along = i.uv.x, across = i.uv.y;
                    float k = lerp(1.0, 0.45, fallK);   // thác: vân kéo dài thêm
                    // 2 lớp gợn kéo dài dọc dòng, trôi xuôi dòng nhanh chậm khác nhau → thấy rõ nước đang chảy
                    float2 s1 = float2(across * 0.9 + 0.13, along * 0.42 * k - t * speed * 0.55);
                    float2 s2 = float2(across * 1.4 + 0.61, along * 0.7 * k - t * speed * 0.85);
                    const float e = 0.01;
                    half h1 = Tex(s1).r, h2 = Tex(s2).r;
                    half dU = (Tex(s1 + float2(e, 0)).r - h1) * 0.6 + (Tex(s2 + float2(e, 0)).r - h2) * 0.4;
                    half dV = (Tex(s1 + float2(0, e)).r - h1) * 0.6 + (Tex(s2 + float2(0, e)).r - h2) * 0.4;
                    grad = (side * dU * 0.7 + fdir * dV * 1.3) / e * lerp(3.0, 1.0, fallK);
                    crest = smoothstep(0.57, 0.74, h1 * 0.6 + h2 * 0.4) * (1.0 - fallK);
                    // bọt li ti (ô Voronoi kênh G) trôi theo dòng, dày ở 2 mép + chỗ chảy xiết
                    half edge = abs(across - 0.5) * 2.0;
                    float2 fb = float2(across * 0.8 + 0.31, along * 0.55 * k - t * speed * 0.7);
                    half cells = Tex(fb).g;
                    // 3-5 làn sáng ngang dòng, mỗi vệt dài ~0,5 m, trôi ~0,55 m/giây (bằng lá trôi), mờ dần sát bờ
                    half l1 = Tex(float2(across * 0.55 + 0.17, along * 0.2 * k - t * speed * 0.24)).r;
                    half l2 = Tex(float2(across * 0.8 + 0.53, along * 0.3 * k - t * speed * 0.4)).r;
                    lanes = smoothstep(0.58, 0.74, l1 * 0.55 + l2 * 0.45) * (1.0 - fallK) * (1.0 - edge * 0.6);
                    // vân ô nhân với nhiễu mịn: lưới đứt thành đốm bọt rời, không thành "kính nứt"
                    half froth = Tex(float2(across * 2.3 + 0.11, along * 1.6 * k - t * speed * 0.62)).b;
                    flowFoam = saturate(cells * 1.5 * smoothstep(0.35, 0.75, froth) - 0.2) * saturate(foamV * 1.4 + 0.02);
                    // thác: vệt trắng dài đổ xuống, chảy nhanh, xen chút nước trong
                    if (fallK > 0.01)
                    {
                        // từng dải nước rơi: sợi trắng mảnh xen khe trong thấy vách đá, 2 mép màn nước rách ra
                        // thác lớn (đi dạo, 23/12): thêm sợi theo bề ngang, trắng đục dần xuống chân
                        float ax = across * (1.0 + i.flow.z);
                        if (wide > 0.5) ax += (Tex(float2(across * 0.9 + 0.3, along * 0.12 - t * 0.35)).r - 0.5) * 0.5;   // sợi nước ngoằn ngoèo, không thẳng hàng như tôn
                        half w1 = Tex(float2(ax * 1.3 + 0.2, along * 0.16 - t * 0.95)).r;
                        half w2 = Tex(float2(ax * 2.9 + 0.4, along * 0.24 - t * 1.4)).r;
                        half w3 = Tex(float2(ax * 5.3 + 0.7, along * 0.3 - t * 1.9)).r;
                        half white = smoothstep(0.36, 0.68, w1 * 0.4 + w2 * 0.35 + w3 * 0.25);
                        half thread = saturate(white * 1.15 + 0.12);
                        if (wide > 0.5)
                        {
                            half w4 = Tex(float2(ax * 1.9 + 0.1, along * 0.45 - t * 1.6)).b;
                            white = smoothstep(0.43, 0.6, w1 * 0.3 + w2 * 0.4 + w3 * 0.15 + w4 * 0.15);
                            white = saturate(white * (0.7 + 0.3 * foamV) + foamV * foamV * (0.18 + 0.5 * w4));
                            thread = saturate(0.4 + white * 0.7);   // giữa các sợi trắng vẫn có màng nước trong mỏng
                        }
                        strand = lerp(1.0, thread * (1.0 - smoothstep(0.62, 1.0, edge + (w2 - 0.5) * 0.7)), fallK);
                        flowFoam = lerp(flowFoam, white * 0.85 + 0.1, fallK);
                    }
                }
                else
                {
                    float2 uvA = wp * 0.32 + float2(t * 0.021, t * 0.013);
                    float2 uvB = wp * 0.57 - float2(t * 0.017, t * 0.024);
                    const float e = 0.012;
                    half hA = Height(uvA), hB = Height(uvB);
                    grad = float2(Height(uvA + float2(e, 0)) - hA + Height(uvB + float2(e, 0)) - hB,
                                  Height(uvA + float2(0, e)) - hA + Height(uvB + float2(0, e)) - hB) / e;
                    // lớp gợn mịn lăn tăn theo gió (mặt ao không phẳng lì như kính)
                    float2 uvC = wp * 1.9 + float2(t * 0.06, -t * 0.045);
                    half hC = Tex(uvC).r;
                    grad += float2(Tex(uvC + float2(e, 0)).r - hC, Tex(uvC + float2(0, e)).r - hC) / e * 0.35;
                }
                // nước bắn: gợn vòng loang ra từ chỗ chân bé khều / chuồn chuồn chấm đuôi, vòng bọt lúc mới bắn
                half splashFoam = 0;
                [unroll] for (int si = 0; si < 3; si++)
                {
                    float4 sp4 = si == 0 ? _PawAISplash0 : (si == 1 ? _PawAISplash1 : _PawAISplash2);
                    float age = sp4.w;
                    if (age >= 1.6) continue;
                    float2 sd = wp - sp4.xz;
                    float sr = length(sd);
                    float sRad = age * 0.55 + 0.02;
                    float sBand = sr - sRad;
                    half fade = (1.0 - age / 1.6) * saturate(sp4.y);
                    half sw = sin(sBand * 55.0) * exp(-sBand * sBand * 260.0) * fade;
                    sw += sin(sr * 40.0 - age * 14.0) * exp(-sr * 6.0) * fade * 0.4 * step(sr, sRad);   // gợn lăn tăn bên trong vòng
                    grad += (sr > 1e-3 ? sd / sr : float2(0, 0)) * sw * 7.0;
                    splashFoam = max(splashFoam, exp(-sBand * sBand * 500.0) * saturate(1.0 - age * 2.2) * saturate(sp4.y * 1.4 - 0.3));
                }
                // gợn sóng tròn quanh bé (bé lội / bơi / té nước)
                float2 rd = wp - _PawAIRipple.xz;
                float rdist = length(rd);
                half ring = sin(rdist * 26.0 - t * 7.0) * exp(-rdist * 2.2) * saturate(_PawAIRipple.w);
                grad += (rdist > 1e-3 ? rd / rdist : float2(0, 0)) * ring * 6.0;
                // vệt sóng loang sau lưng bé bơi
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
                // vịt bơi: gợn sát thân + gợn mềm sau đuôi
                half duck = 0, duckUnder = 0;
                if (!stream && _PawAIDuckBox.w > 0.5 && distance(wp, _PawAIDuckBox.xy) < _PawAIDuckBox.z)
                {
                    const float2 big = float2(0.17, 0.085), small = float2(0.062, 0.038);
                    duck = DuckWake(wp, _PawAIDuck0, big, t, grad, duckUnder);
                    if (_PawAIDuckBox.w > 1.5) duck += DuckWake(wp, _PawAIDuck1, small, t, grad, duckUnder) * 0.7;
                    if (_PawAIDuckBox.w > 2.5) duck += DuckWake(wp, _PawAIDuck2, small, t, grad, duckUnder) * 0.7;
                    if (_PawAIDuckBox.w > 3.5) duck += DuckWake(wp, _PawAIDuck3, small, t, grad, duckUnder) * 0.7;
                }
                // cửa suối: gợn loang ra + bọt trôi ra giữa hồ theo hướng nước chảy vào
                half inflowFoam = 0;
                float inflowK = length(_PawAIInflow.zw);
                if (!stream && inflowK > 0.01)
                {
                    float2 idir = _PawAIInflow.zw / inflowK;
                    float2 ip = wp - _PawAIInflow.xy;
                    float ir = length(ip);
                    half iring = sin(ir * 22.0 - t * 4.2) * exp(-ir * 1.5) * inflowK;
                    grad += (ir > 1e-3 ? ip / ir : float2(0, 0)) * iring * 4.0;
                    half fan = saturate(dot(ir > 1e-3 ? ip / ir : idir, idir) * 0.6 + 0.55);
                    float2 bp = ip - idir * t * 0.16;
                    half bub = Tex(bp * 2.7).g * smoothstep(0.4, 0.75, Tex(bp.yx * 1.9 + 0.37).b);   // đốm bọt nhỏ rời nhau, tan nhanh
                    inflowFoam = saturate(bub * 1.5 - 0.35) * exp(-ir * 2.8) * fan * inflowK;
                }
                // vũng dưới chân thác: gợn tròn dồn dập + bọt sủi
                half poolFoam = 0;
                if (stream && _PawAIFall.w > 0.01)
                {
                    float2 fp = wp - _PawAIFall.xz;
                    float fr = length(fp);
                    half below = step(i.positionWS.y, _PawAIFall.y + 0.12) * (1.0 - fallK);
                    half fring = sin(fr * 34.0 - t * 9.0) * exp(-fr * 3.0) * _PawAIFall.w * below;
                    grad += (fr > 1e-3 ? fp / fr : float2(0, 0)) * fring * 6.0;
                    half churn = Tex(fp * 1.4 + float2(t * 0.23, -t * 0.31)).g;
                    poolFoam = saturate(exp(-fr * 3.6) * (0.55 + churn * 0.7)) * _PawAIFall.w * below;
                }
                // giọt mưa lốm đốm khắp mặt nước (2 lớp ô lệch nhau)
                half rain = saturate(_PawAIWeather.x);
                if (rain > 0.01)
                {
                    grad += RainRipples(wp, t, 0.55, rain * 0.85, 1.0) * 5.0;
                    grad += RainRipples(wp + 0.27, t * 1.13 + 0.4, 0.38, rain * 0.6, 17.0) * 4.0;
                }
                float3 baseN = stream ? normalize(i.normalWS) : float3(0, 1, 0);
                float3 N = normalize(baseN + float3(-grad.x, 0.0, -grad.y) * (0.012 * _WaveStrength));

                float3 V = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half night = saturate(_PawAINight);
                Light light = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                // bóng cây / nhà như cũ; KHÔNG nhận bóng mây (16/12)
                half shadow = lerp(0.6, 1.0, light.shadowAttenuation);
                half3 shallow = stream ? _ShallowColor.rgb * 1.12 + half3(0.02, 0.04, 0.03) : _ShallowColor.rgb;   // suối trong hơn, sáng hơn
                half3 baseCol = lerp(shallow, _DeepColor.rgb, pow(depth, 0.75));
                if (stream) baseCol = lerp(baseCol, lerp(half3(0.17, 0.23, 0.15), half3(0.045, 0.12, 0.09), depth), wide);   // suối rừng: nước trong, sẫm dần theo độ sâu
                baseCol *= (SampleSH(float3(0, 1, 0)) * 0.6 + light.color * shadow * 0.55);
                // Fresnel (Schlick, nước F0 ≈ 0,02): nhìn thẳng xuống thấy trong, nhìn xiên ra xa soi trời như gương
                half nv = saturate(dot(N, V));
                half fres = 0.02 + 0.98 * pow(1.0 - nv, 5.0);
                half cover = saturate(_PawAIWeather.z);

                // soi trời theo hướng nhìn (gương): tia phản chiếu càng dựng → càng gần đỉnh trời
                float3 Rf = reflect(-V, N);
                half up = saturate(Rf.y);
                half3 skyHor = _PawAISkyHorizon.rgb, skyTop = _PawAISkyTop.rgb;
                if (dot(skyHor, skyHor) + dot(skyTop, skyTop) < 1e-5) { skyHor = _PawAISkyColor.rgb; skyTop = _PawAISkyColor.rgb; }   // chưa có vòm trời
                half3 sky = lerp(skyHor, skyTop, smoothstep(0.05, 1.0, up) * 0.55);   // mặt ao gợn nên soi cả mảng trời, nhạt hơn đúng đỉnh trời
                // tia phản chiếu gần sát mặt nước = soi hàng cây / bờ cỏ quanh ao (xanh sẫm), không phải chân trời trống
                half treeLine = stream ? smoothstep(0.42, 0.04, up + (Height(wp * 0.31) - 0.5) * 0.4) * 0.62 : smoothstep(0.8, 0.25, up + (Height(wp * 0.23 + 0.4) - 0.5) * 0.5) * 0.85;
                half openK = stream ? 0.0 : wide;   // ao thoáng: hàng cây chỉ soi ở vệt sát bờ xa
                treeLine = lerp(treeLine, stream ? smoothstep(0.78, 0.22, up + (Height(wp * 0.27) - 0.5) * 0.6) * 0.88 : smoothstep(0.34, 0.1, up + (Height(wp * 0.23 + 0.4) - 0.5) * 0.3) * 0.6, wide);
                half3 treeLight = SampleSH(float3(0, 1, 0)) * 0.7 + light.color * 0.35;
                half ringOn = stream ? 0.0 : step(0.01, _RingAt.z);
                sky = lerp(sky, half3(0.13, 0.22, 0.09) * treeLight, treeLine * (1.0 - night * 0.6) * (1.0 - ringOn));
                half shoreK = 0;
                if (ringOn > 0.5)
                {
                    // ao có ảnh vòng bờ (WaterMirror): dò 2 lần xem tia phản chiếu chạm cây cách bao xa, rồi soi đúng cây, dải hoa, bờ cỏ ở đó
                    float2 q = wp - _RingAt.xy;
                    float run = max(length(Rf.xz), 1e-3);
                    float2 dir = Rf.xz / run;
                    float rise = max(Rf.y, 0.0) / run;
                    // hồ dài: điểm ở đầu hồ thì vật bị soi luôn nằm xa tâm hơn chính nó; dò khoảng cách ở đó hay nhảy qua lại (răng cưa) nên chuyển dần sang 1 quãng cố định
                    float past = length(q) + 0.5, endK = smoothstep(0.55, 0.85, past / _RingAt.z), flat = _RingAt.z * 2.4;
                    float2 ruv = RingUv(q, dir, rise, max(lerp(_RingAt.z, flat, endK), past));
                    ruv = RingUv(q, dir, rise, max(lerp(RingFar(ruv), flat, endK), past));
                    ruv = RingUv(q, dir, rise, max(lerp(RingFar(ruv), flat, endK), past));
                    half4 shore = SAMPLE_TEXTURE2D_LOD(_RingTex, sampler_RingTex, float2(ruv.x, ruv.y * 0.5), _RingBlur);
                    shoreK = shore.a;
                    // trời soi đúng dải màu của vòm trời, chỉ lay rất nhẹ theo gợn (không thành mảng loang như bóng mây)
                    sky = lerp(skyHor, skyTop, pow(saturate(lerp(V.y, up, 0.25)), 0.55));
                    sky = lerp(sky, shore.rgb * treeLight * 0.9, shoreK * (1.0 - night * 0.35));
                }
                half3 cloudCol = _PawAICloudTint.a > 0.0 ? _PawAICloudTint.rgb : half3(0.92, 0.93, 0.95);
                sky = lerp(sky, cloudCol * 0.9, cover * 0.35);   // trời nhiều mây: mặt nước nhạt đều, không loang lổ
                sky *= 1.0 - rain * 0.25;
                half mirror = fres * 0.9 + openK * 0.3 * (1.0 - ringOn) + (stream ? 0.05 : _Mirror * lerp(1.0, saturate(depth * 8.0), step(0.2, _Mirror)));
                mirror = lerp(mirror, _Mirror + 0.8 * smoothstep(0.74, 0.18, V.y), ringOn);   // ao lặng: nửa xa in rõ bóng cây với trời, dưới chân thì trong thấy cá
                half3 color = lerp(baseCol, sky, saturate(mirror));
                // sóng vịt rẽ: sườn hứng trời sáng lên, sườn khuất sẫm lại; sát bụng vịt nước tối đi
                color *= 1.0 + min(duck, 0.0) * 0.35 - duckUnder * 0.3;
                color += (skyHor * 0.2 + light.color * shadow * 0.07) * max(duck, 0.0);
                // suối: gờ nước bắt sáng trời + nắng, trôi xuôi dòng
                half calm = 1.0 - wide * 0.55;
                color += (sky * 0.3 + light.color * shadow * 0.16) * crest * calm;
                if (stream && wide > 0.5 && fallK < 0.99)
                {
                    half slope = dot(grad, normalize(V.xz + 1e-4)) * 0.11 * (1.0 - fallK);
                    color += (sky * 0.5 + light.color * shadow * 0.08) * saturate(slope - 0.12);
                    color *= 1.0 - 0.35 * saturate(-slope - 0.1);
                }
                color += calm * (sky * 0.22 + light.color * shadow * 0.14 + SampleSH(float3(0, 1, 0)) * 0.14 + half3(0.03, 0.045, 0.05) * night) * lanes;
                // đêm: sao lấp lánh soi trên mặt hồ (theo hướng phản chiếu: sao đứng yên trên trời, gợn theo sóng)
                if (night > 0.05 && rain < 0.5 && !stream)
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
                // lấp lánh nắng: chấm nhỏ, có trần; suối lấp lánh nhiều hơn (gợn dày, chạy theo dòng)
                half glintPow = stream ? 220.0 : 400.0;
                half glint = pow(saturate(dot(N, H)), glintPow) * _Sparkle * shadow * (1.0 - rain * 0.7) * (1.0 - cover * 0.6);
                color += light.color * min(glint * (stream ? 1.4 : 1.0), stream ? 0.7 : 0.55);
                // ánh nắng loang mềm quanh chấm lấp lánh (mặt nước bóng, không chỉ vài chấm sáng)
                color += light.color * pow(saturate(dot(N, H)), 48.0) * 0.12 * shadow * (1.0 - rain * 0.7) * (1.0 - cover * 0.7) * (1.0 - night);
                // đêm: đèn đá, đèn lồng quanh hồ soi bóng vàng xuống mặt nước, vệt sáng lung linh theo sóng
                half lampGlint = 0;
#if defined(_ADDITIONAL_LIGHTS) || defined(_FORWARD_PLUS) || defined(_CLUSTER_LIGHT_LOOP)
                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                uint pixelLightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    Light al = GetAdditionalLight(lightIndex, i.positionWS);
                    half la = min(al.distanceAttenuation, 1.0);
                    half ls = saturate(dot(N, SafeNormalize(al.direction + V)));
                    half lg = pow(ls, 260.0) * 1.6 + pow(ls, 40.0) * 0.22;
                    color += al.color * (la * 0.03 + lg * min(la * 3.0, 1.0));
                    lampGlint += lg * min(la * 3.0, 1.0);
                LIGHT_LOOP_END
#endif
                // bọt: sát bờ chập chờn theo nhiễu, suối bọt trôi theo dòng, thác trắng xóa, vũng chân thác sủi bọt, cửa suối, vòng sóng quanh bé
                half n = Height(wp * 1.7 + float2(t * 0.05, -t * 0.04));
                half foam = saturate((foamV + (n - 0.5) * 0.5 - 0.35) * 2.5) * (stream ? 0.5 : 1.0);
                foam = max(foam, saturate(ring * 1.5) * 0.6);
                foam = max(foam, saturate(wake * 1.2 - 0.2) * 0.45);
                foam *= 0.55;   // bọt mép hồ chỉ là viền mỏng mờ, không phủ trắng cả vùng nước nông
                if (stream) foam *= 1.0 - wide * (1.0 - fallK);   // suối đi dạo: mép nước trong, chỉ có bọt trôi theo dòng
                foam = max(foam, flowFoam * lerp(0.75, 0.95, fallK));
                foam = max(foam, poolFoam * 0.85);
                foam = max(foam, inflowFoam * 0.7);
                foam = max(foam, splashFoam * 0.8);
                if (stream) foam *= lerp(1.0, 0.72, wide * (1.0 - fallK) * smoothstep(0.75, 0.2, foamV));   // suối rừng: bọt thưa, chỉ dày ở chỗ xiết
                half3 foamCol = _FoamColor.rgb * saturate(light.color * shadow * 0.7 + SampleSH(float3(0, 1, 0)) * 0.8);
                foamCol *= 1.0 + 0.3 * wide * fallK;   // nước đổ trắng xóa, hắt sáng
                if (stream) foamCol = max(foamCol, _FoamColor.rgb * 0.3);   // đêm: bọt suối vẫn mờ mờ trắng, thấy trôi
                color = lerp(color, foamCol, foam);
                // nước nông vẫn ra màu nước (không trong suốt tới mức thấy rõ cát nhạt bên dưới thành mảng trắng đục)
                half alpha = stream ? saturate(lerp(0.14, 0.75, depth) + (crest + lanes) * 0.25) * smoothstep(0.0, 0.12, depth)
                                    : lerp(0.2, 0.9, smoothstep(0.02, 0.75, depth)) * smoothstep(0.0, 0.03, depth);   // nông: trong veo, thấy đáy sỏi
                // đi dạo (23/12): nước rừng trong, mép loang lổ theo sỏi rồi tan hẳn, không thành đường kẻ
                half shoal = depth;
                if (stream && wide > 0.01)
                {
                    shoal += (Tex(wp * 0.9).r - 0.5) * 0.16;
                    alpha = lerp(alpha, saturate(lerp(0.03, 0.62, smoothstep(0.0, 1.0, shoal)) + (crest + lanes) * 0.22) * smoothstep(0.0, 0.2, shoal), wide * (1.0 - fallK));
                }
                half film = lerp(1.0, strand, fallK * wide);   // mép màn nước rách theo sợi, không lộ cạnh lưới
                alpha *= film;
                alpha = max(alpha, 0.92 * fallK * strand);
                half wet = smoothstep(0.0, stream ? 0.12 : 0.03, max(depth, fallK));   // mép nước tan vào sỏi, không có viền cắt
                if (stream) wet = lerp(wet, smoothstep(0.02, 0.26, max(shoal, fallK)), wide);
                alpha = max(alpha, foam * 0.95 * (stream ? wet * strand : 1.0)) * i.color.a;
                alpha = saturate(alpha + (fres * 0.5 * film + lampGlint + abs(duck) * 0.4 + duckUnder * 0.55) * wet * i.color.a);
                color = MixFog(color, i.fogFactor);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
