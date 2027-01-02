// Shader da cho model 3D gen bằng tool (Hunyuan 3D...) — URP, SkinnedMeshRenderer. Texture gốc của model (_BaseMap) + DNA của từng con.
// Bộ lông theo DNA (_HasCoat = 1): 2 ảnh vùng nướng sẵn cùng UV với model (Tools/Blender/coat_masks.py), số do CoatLook (C#) tính từ gene:
//   * _CoatMap  R lông đổi màu được · G sáng tối + sợi lông · B vùng sáng (cằm, ngực, bụng) · A chóp (bàn chân, tai, đuôi);
//   * _MarkMap  R vằn · G đốm · B mặt nạ · A vệt trắng giữa mặt;
//   * mảng tam thể: nhiễu 3D theo mầm của từng bé nên mỗi bé 1 kiểu;
//   * mắt vẽ thẳng bằng shader theo khung mắt trong file mí (Resources/Pets/Lids): nét ở mọi cự ly, đổi màu / dáng / đồng tử theo gene
//     + phong cách, chớp mắt bằng _Close (không cần tấm mí rời).
// Model chưa nướng ảnh vùng (_HasCoat = 0): tô 1 màu lông lên vùng kem của ảnh. Vùng kem phải dò trên giá trị sRGB của ảnh: dự án chạy
// không gian màu Linear nên texture đọc ra là số tuyến tính, dò thẳng trên đó thì chỉ còn nửa bộ lông được tô (lỗi "thú trắng" 12/2026).
// Vùng rực + sáng (vằn than hồng, chóp sừng lửa...) phát sáng theo _GlowFromTex;
// _BaseColor nhân màu (nhợt khi ốm / hóa đá do SpeciesAvatar chỉnh), _Wet + _WetLine: lông ướt tới mực nước (tắm).
// Lông bẩn / lông ướt mưa (vẽ theo "tọa độ nghỉ" UV3 do PetModelPostprocessor nướng lúc import, nên vết cố định trên thân):
//   * _Dirt: bùn bám từ bàn chân + bụng leo dần lên theo độ bẩn, vài vệt bùn bắn lên lưng, lông xỉn bụi, chỗ bùn lì (mất viền lông tơ);
//   * _RainWet: mưa ướt từ trên xuống (lưng, đầu ướt trước), lông bết thành từng túm, giọt nước đọng lấp lánh;
//   * lông ướt (tắm hay mưa) đều sẫm màu, bết túm, bóng nước. Model chưa có UV3 thì dùng vị trí đỉnh làm tọa độ thay.
Shader "PawAI/ModelSkin"
{
    Properties
    {
        [MainTexture] _BaseMap ("Texture", 2D) = "white" {}
        [MainColor] _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _FurColor ("Fur color (DNA)", Color) = (1, 1, 1, 1)
        _FurRef ("Fur reference brightness", Range(0.05, 1)) = 0.8
        _TintAmount ("Fur tint amount", Range(0, 1)) = 1
        _GlowFromTex ("Glow from bright saturated texels", Range(0, 4)) = 0
        _Wet ("Wet", Range(0, 1)) = 0
        _WetLine ("Wet line (world Y)", Float) = -1000
        _RainWet ("Rain wet (top-down)", Range(0, 1)) = 0
        _Dirt ("Dirt", Range(0, 1)) = 0
        _DirtColor ("Mud color", Color) = (0.32, 0.23, 0.15, 1)
        _Wrap ("Wrap lighting", Range(0, 1)) = 0.45
        _FuzzScale ("Fuzz rim", Range(0, 2)) = 0.8

        [Header(Coat from DNA)]
        [NoScaleOffset] _CoatMap ("Coat zones (linear)", 2D) = "black" {}
        [NoScaleOffset] _MarkMap ("Coat marks (linear)", 2D) = "black" {}
        _HasCoat ("Has coat maps", Float) = 0
        _LightColor ("Light zone", Color) = (1, 0.96, 0.9, 1)
        _MarkColor ("Stripes / spots", Color) = (0.3, 0.2, 0.15, 1)
        _PointColor ("Points (paws, ears, tail, mask)", Color) = (0.25, 0.18, 0.15, 1)
        _PatchA ("Calico patch A", Color) = (0.9, 0.5, 0.2, 1)
        _PatchB ("Calico patch B", Color) = (0.15, 0.13, 0.15, 1)
        _CoatAmt ("light, stripes, spots, mask", Vector) = (0, 0, 0, 0)
        _PointAmt ("paws, ears, tail, blaze", Vector) = (0, 0, 0, 0)
        _PatchAmt ("patch A, patch B, seed, scale", Vector) = (0, 0, 0, 2)
        _Blush ("Blush (a = amount)", Color) = (1, 0.45, 0.45, 0)
        _WarPaint ("War paint (a = amount)", Color) = (1, 0.3, 0.1, 0)
        _Depth ("Fur contrast", Range(0, 2)) = 1

        [Header(Painted eyes)]
        _EyeOn ("Paint eyes", Float) = 0
        _EyePos0 ("Eye 0 rest pos, 1/a", Vector) = (0, 0, 0, 1)
        _EyeUp0 ("Eye 0 up, side", Vector) = (0, 1, 0, -1)
        _EyeNrm0 ("Eye 0 normal, b/a", Vector) = (0, 0, 1, 0.7)
        _EyePos1 ("Eye 1 rest pos, 1/a", Vector) = (0, 0, 0, 1)
        _EyeUp1 ("Eye 1 up, side", Vector) = (0, 1, 0, 1)
        _EyeNrm1 ("Eye 1 normal, b/a", Vector) = (0, 0, 1, 0.7)
        _Iris0 ("Iris 0", Color) = (0.9, 0.65, 0.2, 1)
        _Iris1 ("Iris 1", Color) = (0.9, 0.65, 0.2, 1)
        _EyeShape ("top, bottom, tilt, brow", Vector) = (1, 1, 0, 0)
        _EyeLook ("pupil, iris, liner, catchlight", Vector) = (0.5, 0.8, 0.12, 1)
        _EyeTurn ("head turn", Vector) = (0, 0, 0, 1)
        _EyeGaze ("iris offset eye 0 xy, eye 1 xy", Vector) = (0, 0, 0, 0)
        _EyeLids ("upper lid drop, lower lid raise", Vector) = (0.13, 0, 0, 0)
        _EyeGlow ("Iris glow", Range(0, 3)) = 0
        _NosePos ("Nose rest pos, 1/size", Vector) = (0, 0, 0, 0)
        _NoseColor ("Nose", Color) = (0.86, 0.5, 0.48, 1)
        _Close ("Eyes closed", Range(0, 1)) = 0
        _Flash ("White flash (evolution)", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "PawAIModelCoat.hlsl"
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
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                float4 rest : TEXCOORD3;   // tọa độ nghỉ (PetModelPostprocessor): xyz -1..1, w = độ cao 0..1
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half fogFactor : TEXCOORD3;
                float4 rest : TEXCOORD4;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                // chưa nướng UV3 (model cũ / model khác): lấy vị trí đỉnh làm tọa độ, độ cao ước theo trục Y
                o.rest = dot(v.rest, v.rest) > 1e-6 ? v.rest
                       : float4(v.positionOS.xyz * 2.0, saturate(v.positionOS.y * 1.6 + 0.1));
                o.fogFactor = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            struct EyeHit
            {
                half3 color;     // mống mắt + con ngươi + mí (chưa tính nắng)
                half cover;      // độ phủ
                half3 gloss;     // bóng giác mạc: trời phản chiếu, đốm sáng, nắng gắt
                half iris;       // phần mống mắt (để phát sáng)
                half3 lit;       // sáng gom qua giác mạc hắt lên nửa dưới mống mắt
                float open;      // khoảng cách tới mép mí (đơn vị nửa bề ngang mắt; > 0 = trong mắt)
                float3 cheek;    // toạ độ quanh mắt (má hồng, vệt chiến binh)
            };

            // Mắt mèo như thật, vẽ trong toạ độ nghỉ (đơn vị = nửa bề ngang mắt; x > 0 = phía thái dương, y lên):
            //  * khe mắt hình hạnh nhân: khoé trong thấp + rãnh lệ, khoé ngoài cao hơn; mí trên che nhẹ mép mống mắt, lên xuống theo ánh nhìn;
            //  * 2 mống mắt trượt theo chỗ bé đang nhìn (gz, EyeGaze.cs), nằm SAU giác mạc nên còn trượt thêm theo góc nhìn;
            //  * mống mắt lõm như cái phễu: thớ, vành sáng quanh con ngươi, viền ngoài sẫm mềm, đáy hứng sáng rực lên, đỉnh nằm trong bóng mí;
            //  * con ngươi hình thoi dọc, mở to thì tròn dần, sâu chứ không phải chấm đen phẳng;
            //  * giác mạc là mặt cầu ướt: trời phản chiếu + 2 đốm sáng luôn còn trong khe mắt dù nhìn từ trên xuống hay ngang mặt.
            // dRx, dRy = đạo hàm màn hình của toạ độ nghỉ (khử răng cưa); _EyeTurn = hướng đầu lúc này.
            EyeHit PaintEye(float3 R, float3 dRx, float3 dRy, float3 V, float3 L, half3 sun, float4 pos, float4 up, float4 nrm, half3 iris, float2 gz)
            {
                EyeHit o = (EyeHit)0;
                float4 fr = EyeFrame(R, pos, up, nrm);
                float x = fr.x, s = fr.y, ar = nrm.w;
                o.cheek = fr.xyz;
                o.open = -9.0;
                if (abs(fr.z) > 1.9 || abs(x) > 2.6 || abs(s) > 2.2) return o;

                // ---- khe mắt
                float u = clamp(x, -1.0, 1.0), b1 = 1.0 - u * u;
                // máy nhìn từ trên xuống (máy vườn) thì khoé ngoài nằm lùi ra sau trông như xếch lên, mắt bẹt lại: bù bớt để bé không hoá cau có
                float above = saturate(dot(V, TurnBy(_EyeTurn, up.xyz)));
                float mid = (0.03 + _EyeShape.z - above * (0.12 + 0.45 * abs(nrm.x))) * u - 0.05;
                float ut = u - 0.07 * b1, ub = u + 0.06 * b1;                            // mí trên cao nhất lệch ra ngoài, mí dưới sâu nhất lệch vào trong
                float bt = saturate(1.0 - ut * ut), bb = saturate(1.0 - ub * ub);
                float ht = ar * _EyeShape.x * (1.0 - _EyeShape.w * saturate(0.55 - 0.62 * x)), hb = ar * _EyeShape.y * 0.88;
                ht *= 1.0 - _EyeLids.x + 0.6 * gz.y + 0.32 * above;                      // mí trên theo mắt: ngước lên thì mở, nhìn xuống thì cụp
                hb *= 1.0 - _EyeLids.y * (1.0 + 0.35 * u) + 0.25 * min(-gz.y, 0.0);      // vui: mí dưới đẩy lên
                float top = mid + ht * pow(bt, 0.58), bot = mid - hb * pow(bb, 0.64);
                float meet = lerp(bot, top, 0.16), shut = saturate(_Close);             // nhắm: mí trên hạ xuống gặp mí dưới
                top = lerp(top, meet, shut);
                bot = lerp(bot, meet, shut * shut);
                // chia cho độ dốc: viền mí dày đều cả ở 2 khoé
                float kt = ht * 1.16 * abs(ut) * pow(max(bt, 0.03), -0.42) * (1.0 - shut), kb = hb * 1.28 * abs(ub) * pow(max(bb, 0.03), -0.36);
                float dt = (top - s) / sqrt(1.0 + kt * kt), db = (s - bot) / sqrt(1.0 + kb * kb);
                float open = min(dt, db) - max(abs(x) - 1.0, 0.0);
                o.open = open;

                float3 side = cross(up.xyz, nrm.xyz) * up.w;
                float2 qx = float2(dot(dRx, side), dot(dRx, up.xyz)) * pos.w, qy = float2(dot(dRy, side), dot(dRy, up.xyz)) * pos.w;
                float aa = max(0.75 * max(length(qx), length(qy)), 1e-4);
                half inside = (half)(smoothstep(-aa, aa, open) * step(0.001, top - bot));
                // viền mí: trên dày như hàng mi và dày dần ra khoé ngoài, dưới chỉ là 1 đường da mảnh
                float upper = smoothstep(-0.2, 0.32, (s - mid) / max(ar, 0.3));
                float w = _EyeLook.z * lerp(0.4, 1.1, upper) * lerp(0.75, 1.3, saturate(x * 0.5 + 0.5));
                half rim = (half)(smoothstep(-w - 0.05 - aa, -w + aa, open) * lerp(0.72, 1.0, upper));
                rim *= (half)smoothstep(0.24 + w, 0.1 + w, max(s - top, bot - s));                                 // 2 khoé rất dốc: không để viền kéo thành gai dọc
                rim *= (half)lerp(1.0, smoothstep(w + 0.07, w - 0.02, length(float2(max(abs(x) - 0.98, 0.0), max(max(s - top, bot - s), 0.0)))), smoothstep(0.86, 0.96, abs(x)));
                // rãnh lệ: khoé trong kéo dài xuống phía mũi, thon dần
                float2 c0 = float2(x + 0.96, s + 0.16 + _EyeShape.z), dir = float2(-0.7, -0.714);
                float along = clamp(dot(c0, dir), 0.0, 0.2);
                half duct = (half)smoothstep(0.04 + aa, -aa, length(c0 - dir * along) - lerp(0.075, 0.012, along / 0.2));
                o.cover = max(max(inside, rim), duct * 0.75h);
                if (o.cover < 0.003h) return o;

                // ---- hướng ngang / dọc của mắt ngoài đời
                float3 T = TurnBy(_EyeTurn, side), B = TurnBy(_EyeTurn, up.xyz), F = TurnBy(_EyeTurn, nrm.xyz);
                float2 Vt = float2(dot(V, T), dot(V, B)) / max(dot(V, F), 0.4);
                Vt *= min(1.0, 1.1 / max(length(Vt), 1e-3));

                // ---- mống mắt (nằm sau giác mạc)
                float ir = lerp(ar, 1.0, 0.58) * _EyeLook.y;
                float2 eye = float2(x, s - mid * 0.4 + 0.03) - gz, q = (eye - Vt * 0.1) / ir;
                float rad = length(q);
                float2 a = q / max(rad, 1e-3);
                float thread = (PawNoise3(float3(a * 9.0, rad * 1.4)) - 0.5) * 0.7 + (PawNoise3(float3(a * 26.0, rad * 2.6 + 4.0)) - 0.5) * 0.7;
                float fleck = PawNoise3(float3(a * 3.0, rad * 2.2 + 9.0)) - 0.5;
                float pw = max(_EyeLook.x, 0.05), wide = smoothstep(0.4, 0.8, pw), ph = lerp(0.76, pw, wide);
                float2 pq = q / float2(pw, ph);
                float fp = lerp(abs(pq.x), pq.x * pq.x, wide) + pq.y * pq.y - 1.0;                                 // hẹp = hình thoi cong nhọn 2 đầu, giãn = bầu dục
                float gp = length(float2(lerp(1.0, 2.0 * abs(pq.x), wide) / pw, 2.0 * pq.y / ph));
                float dp = fp / max(gp, 0.8);                                                                      // cách mép con ngươi bao xa
                half3 base = lerp(dot(iris, half3(0.3h, 0.59h, 0.11h)).xxx, iris, 1.08h);
                half3 c = base * (0.74h + 0.4h * (half)fleck);
                c = lerp(c, base * half3(0.84h, 1.12h, 0.95h) * 1.15h + 0.035h, (half)smoothstep(0.24, 0.02, dp) * 0.7h);   // vành sáng ngả xanh quanh con ngươi
                c *= 1.0h + (half)(thread * smoothstep(0.02, 0.2, dp) * smoothstep(1.02, 0.8, rad));
                c = lerp(c, base * base * 0.34h, (half)smoothstep(0.66, 0.98, rad) * 0.88h);                        // viền ngoài sẫm, đậm màu hơn chứ không xám
                float2 Lt = float2(dot(L, T), dot(L, B));
                half3 amb = SampleSH(float3(0.0, 1.0, 0.0));
                // nắng / trời đi qua giác mạc cong, gom lại ở phía đối diện: nửa dưới mống mắt rực lên
                float2 far = -normalize(Lt + float2(0.0, 0.55));
                half caustic = (half)(smoothstep(0.05, 0.95, dot(q, far)) * smoothstep(1.04, 0.72, rad));
                o.lit = base * caustic * (sun * 0.36h + amb * 0.6h);
                c = lerp(c, half3(0.05h, 0.036h, 0.03h) + base * 0.04h, (half)smoothstep(0.96, 1.05, rad));         // lòng trắng mèo gần như khuất, tối
                float ps = 0.05 + aa / ir;
                half pupil = (half)smoothstep(ps, -ps, dp);
                o.iris = inside * (1.0h - pupil) * (half)smoothstep(1.0, 0.7, rad);
                o.lit *= inside * (1.0h - pupil);
                c = lerp(c, half3(0.006h, 0.0055h, 0.008h) + base * 0.012h * (half)saturate(0.5 - pq.y), pupil);
                half shade = (half)(smoothstep(-0.03, 0.4 * ar, dt)), low = (half)smoothstep(-0.02, 0.12, db);     // bóng mí
                c *= lerp(0.24h, 1.0h, shade) * lerp(0.6h, 1.0h, low);
                o.lit *= shade;
                half3 skin = half3(0.03h, 0.021h, 0.019h);
                o.color = lerp(skin, c, inside);

                // ---- giác mạc ướt
                float2 dome = float2(x, s - mid);
                float3 Nc = normalize(lerp(F, V, 0.35) + T * (dome.x * 0.52) + B * (dome.y * 0.52));
                float3 back = reflect(-V, Nc);
                half nv = (half)saturate(dot(Nc, V));
                half sky = (half)smoothstep(0.3, 0.95, back.y + 0.2 * (PawNoise3(back * 5.0) - 0.5));            // trời ở trên, viền cây lởm chởm
                half lid = (half)smoothstep(0.0, 0.1, dt);
                // đốm sáng: chỗ mặt cầu hắt nguồn sáng về máy, nhưng kẹp lại trong khe mắt nên góc nào cũng còn. Cả 2 mắt cùng 1 phía như đời thật
                float3 right = SafeNormalize(cross(V, float3(0.0, 1.0, 0.0)));
                float3 key = SafeNormalize(V * 2.0 + SafeNormalize(V + float3(0.0, 0.42, 0.0) - right * 0.3));
                float3 lean = key / max(dot(key, F), 0.35) - F;
                float roomy = max(top - bot, 0.0);
                float2 hot = float2(clamp(dot(lean, T) * 0.75, -0.36, 0.36), clamp(dot(lean, B) * 0.75, -0.1, 0.3) * ar);
                hot = lerp(hot, gz + float2(dot(right, T) < 0.0 ? 0.2 : -0.2, 0.26 * ar), 0.5);                  // nằm vắt qua mép trên con ngươi
                hot.y = min(hot.y, ht * 0.62);
                float big = 0.15 * _EyeLook.w * ar * saturate(roomy / (0.7 * ar));
                float2 h1 = (dome - hot) * float2(1.0, 0.86), h2 = dome - (gz * 1.4 - hot * float2(0.95, 1.0) - float2(0.0, 0.1 * ar));
                half spot = (half)smoothstep(big * 1.12 + aa, big * 0.72 - aa * 0.5, length(h1));
                half dot2 = (half)smoothstep(big * 0.5 + aa, big * 0.12, length(h2));
                half window = (half)(smoothstep(0.62, 0.05, length((dome - float2(hot.x * 0.6, 0.62 * ht)) / float2(0.85, 0.62 * ar)))); // khoảng trời mờ trên nửa trên mắt
                half glint = (half)pow(saturate(dot(Nc, normalize(L + V))), 420.0);
                half tear = (half)(smoothstep(0.0, 0.03, db) * smoothstep(0.1, 0.04, db) * saturate(1.0 - x * x));   // mép nước mắt trên mí dưới
                half3 key3 = max(amb * 0.7h + sun * 0.55h, half3(0.42h, 0.44h, 0.5h));                           // đêm vẫn còn tia sáng trong mắt
                o.gloss = inside * (amb * (sky * (0.08h + 0.5h * pow(1.0h - nv, 3.0h)) * lid + 0.16h * tear + 0.13h * window * lid)
                                    + key3 * (spot * 1.7h + dot2 * 0.4h) * lid + sun * glint * lid * 1.4h);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half3 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                half3 st = ToSrgb(tex);   // dò vùng theo màu nhìn thấy của ảnh, không theo số tuyến tính
                half mx = max(st.r, max(st.g, st.b)), mn = min(st.r, min(st.g, st.b));
                half sat = (mx - mn) / max(mx, 1e-3h);
                half lum = dot(st, half3(0.299h, 0.587h, 0.114h));

                // lông gốc = kem nhạt: ít bão hòa + không quá tối + hơi ấm + ngả vàng chứ không ngả hồng.
                // Bỏ qua: mắt, mũi / tai hồng, sừng đen, vằn rực, vây, cánh vàng, và giáp thép xám (trung tính, không ấm).
                half warm = smoothstep(0.05h, 0.09h, (st.r - st.b) / max(mx, 1e-3h));
                half yel = smoothstep(-0.03h, 0.03h, (st.g - st.b) - (st.r - st.g) * 0.5h);
                half furMask = saturate(1.0h - max(sat - 0.2h, 0.0h) * 5.0h) * smoothstep(0.12h, 0.3h, lum) * warm * yel;

                float3 N = normalize(i.normalWS);
                float3 R = i.rest.xyz;
                half height = (half)i.rest.w;
                half blob = (half)PawFbm(R * 3.1);        // mảng lớn (bùn loang, vùng ướt)
                half fine = (half)PawNoise3(R * 23.0);    // hạt nhỏ (bụi, vết bắn)

                half3 fur;
                if (_HasCoat > 0.5h)
                {
                    half4 coat = SAMPLE_TEXTURE2D(_CoatMap, sampler_BaseMap, i.uv);
                    half4 mark = SAMPLE_TEXTURE2D(_MarkMap, sampler_BaseMap, i.uv);
                    half grain = (half)PawNoise3(R * 64.0);
                    furMask = coat.r;
                    fur = CoatColor(coat, mark, R, height, grain);
                    half shade = max(1.0h + (coat.g * 2.0h - 1.0h) * _Depth, 0.05h);   // sáng tối + sợi lông
                    fur = fur * shade + saturate(shade - 1.0h) * 0.035h;               // lông đen vẫn thấy sợi sáng
                }
                else fur = _FurColor.rgb * saturate(lum / max(_FurRef, 0.05h)) * saturate(lum / max(_FurRef, 0.05h));
                half3 albedo = lerp(tex, fur, furMask * _TintAmount);

                // mắt + má: vẽ trong toạ độ nghỉ nên dính đúng mặt khi bé cử động
                float3 V = GetWorldSpaceNormalizeViewDir(i.positionWS);
                Light light = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half atten = light.shadowAttenuation * light.distanceAttenuation;
                float3 dRx = ddx(R), dRy = ddy(R);
                half eyeCover = 0.0h, eyeIris = 0.0h, noseWet = 0.0h, noseShine = 0.0h;
                half3 eyeGloss = half3(0.0, 0.0, 0.0);
                if (_EyeOn > 0.5h)
                {
                    half3 sun = light.color * atten;
                    EyeHit e0 = PaintEye(R, dRx, dRy, V, light.direction, sun, _EyePos0, _EyeUp0, _EyeNrm0, _Iris0.rgb, _EyeGaze.xy);
                    EyeHit e1 = PaintEye(R, dRx, dRy, V, light.direction, sun, _EyePos1, _EyeUp1, _EyeNrm1, _Iris1.rgb, _EyeGaze.zw);
                    if (dot(e1.cheek, e1.cheek) < dot(e0.cheek, e0.cheek)) e0 = e1;
                    albedo = FaceMarks(albedo, e0.cheek, fine, furMask);
                    albedo = EyeFur(albedo, e0.cheek, e0.open, fine, furMask);
                    albedo = lerp(albedo, e0.color, e0.cover);
                    eyeCover = e0.cover;
                    eyeIris = e0.iris;
                    eyeGloss = e0.gloss + e0.lit;

                    // mũi: tam giác bo góc úp ngược, sống giữa + đốm ướt
                    if (_NosePos.w > 0.0)
                    {
                        float3 ax = normalize(float3(_EyePos1.x - _EyePos0.x, 0.0, _EyePos1.z - _EyePos0.z)), d = (R - _NosePos.xyz) * _NosePos.w;
                        float2 q = float2(dot(d, ax), d.y);
                        float wide = 0.98 - 0.62 * saturate(0.35 - q.y);                            // trên rộng, dưới thon
                        float r = length(float2(q.x / wide, (q.y + 0.04) / 0.68));
                        half n = (half)(smoothstep(1.06, 0.92, r) * step(abs(dot(d, cross(ax, float3(0, 1, 0)))), 2.2));
                        half3 nc = _NoseColor.rgb * (0.82h + 0.3h * (half)saturate(q.y + 0.5)) * (1.0h - 0.35h * (half)(smoothstep(0.1, 0.03, abs(q.x)) * smoothstep(0.1, -0.4, q.y)));
                        nc *= 1.0h - 0.55h * (half)smoothstep(0.24, 0.12, length((float2(abs(q.x), q.y) - float2(0.5, -0.2)) * float2(1.0, 1.5)));      // lỗ mũi
                        albedo = lerp(albedo, nc, n);
                        noseShine = n * 0.3h * (half)smoothstep(0.34, 0.1, length((q - float2(-0.28, 0.3)) * float2(0.8, 1.6)));
                        noseWet = n;

                        // lòng miệng: chỉ hiện lúc há (_EyeLids.z), đúng dải da bị kéo giãn giữa môi trên và hàm dưới (HeadRig.JawShare)
                        if (_EyeLids.z > 0.01h)
                        {
                            half tongue, gap = MouthGap(R, tongue);
                            albedo = lerp(albedo, lerp(half3(0.16, 0.03, 0.035), half3(0.62, 0.24, 0.25), tongue), gap);
                        }
                    }
                }
                albedo *= _BaseColor.rgb;

                half mud = PawMud(albedo, R, N, height, blob, fine);
                half wetRain, wet = PawWetness(i.positionWS, N, height, blob, wetRain);
                // lông bết: vệt túm lông chạy dọc thân (kéo dài theo trục đứng), rãnh giữa các túm tối hơn
                half clump = (half)PawNoise3(float3(R.x * 70.0, R.y * 14.0, R.z * 70.0));
                half groove = smoothstep(0.4h, 0.75h, clump);
                albedo = lerp(albedo, pow(max(albedo, half3(0.0, 0.0, 0.0)), half3(1.5, 1.5, 1.5)) * 0.8, wet);
                albedo *= 1.0h - wet * 0.16h * groove;
                // giọt nước đọng trên lông (chủ yếu mặt trên)
                half drop = smoothstep(0.86h, 0.93h, (half)PawNoise3(R * 31.0 + 5.0)) * saturate(N.y + 0.4h) * wetRain;

                half ndl = dot(N, light.direction);
                half wrap = saturate((ndl + _Wrap) / (1.0 + _Wrap));
                half3 diffuse = albedo * light.color * (wrap * atten);
                half3 ambient = albedo * SampleSH(N);

                half fres = pow(1.0h - FaceView(i.positionWS, N, V), 3.0h);
                half3 fuzz = fres * _FuzzScale * (1.0 - 0.8 * wet) * (1.0 - 0.7 * mud) * (1.0 - eyeCover) * lerp(albedo, half3(1.0, 1.0, 1.0), _HasCoat > 0.5h ? 0.2 : 0.45)
                             * (SampleSH(N) * 0.8 + light.color * (0.35 * atten));

                half3 H = SafeNormalize(light.direction + V);
                half nh = saturate(dot(N, H));
                half spec = pow(nh, 60.0) * (0.06 * (1.0 - mud) + wet * (0.35 + 0.3 * (1.0 - groove))) * atten;
                spec += pow(nh, 18.0) * drop * 2.2 * atten;                                   // giọt nước lóe sáng
                half3 dropGlint = drop * (SampleSH(reflect(-V, N)) * 0.6 + 0.08);           // giọt phản chiếu trời

                // phát sáng: vùng rực + sáng của texture (vằn than hồng, chóp sừng lửa), nhấp nháy nhẹ
                half glowMask = smoothstep(0.55h, 0.8h, sat) * smoothstep(0.45h, 0.75h, mx) * (1.0h - eyeCover) * (_HasCoat > 0.5h ? 1.0h - furMask : 1.0h);
                half pulse = 1.0 + 0.25 * sin(_Time.y * 4.0 + i.positionWS.y * 9.0);
                half3 glow = tex * glowMask * _GlowFromTex * pulse;

                // mắt ướt: bóng giác mạc; mống mắt tự sáng rất nhẹ để đọc được trong bóng râm
                half3 lamp = light.color * (0.35h + 0.65h * atten) + SampleSH(N);
                glow += eyeGloss + eyeIris * albedo * (0.1h + _EyeGlow) + noseShine * lamp * 0.85h + noseWet * pow(nh, 40.0) * atten * light.color * 0.12h;

                half3 color = CineLight(diffuse + ambient + fuzz + spec * light.color + dropGlint, albedo, N, V) + glow;
                color = EvolveLight(color, height, N, V);   // lễ tiến hóa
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

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma vertex NormalsVert
            #pragma fragment NormalsFrag
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT

            struct NormalsAttributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct NormalsVaryings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
            };

            NormalsVaryings NormalsVert(NormalsAttributes v)
            {
                NormalsVaryings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }

            half4 NormalsFrag(NormalsVaryings i) : SV_Target
            {
            #if defined(_GBUFFER_NORMALS_OCT)
                float3 n = normalize(i.normalWS);
                float2 oct = PackNormalOctQuadEncode(n);
                half3 packed = PackFloat2To888(saturate(oct * 0.5 + 0.5));
                return half4(packed, 0.0);
            #else
                return half4(NormalizeNormalPerPixel(i.normalWS), 0.0);
            #endif
            }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Lit"
}
