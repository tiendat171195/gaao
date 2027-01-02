// Phần chung của da (ModelSkin) và lớp lông bay (ModelFur): số của vật liệu, nhiễu, màu lông theo DNA, bùn, ướt.
// Hai shader dùng chung nên sợi lông luôn cùng màu với da ngay dưới nó.
#ifndef PAWAI_MODEL_COAT_INCLUDED
#define PAWAI_MODEL_COAT_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST;
    half4 _BaseColor;
    half4 _FurColor;
    half _FurRef;
    half _TintAmount;
    half _GlowFromTex;
    half _Wet;
    float _WetLine;
    half _RainWet;
    half _Dirt;
    half4 _DirtColor;
    half _Wrap;
    half _FuzzScale;
    half _Flash;
    half _HasCoat;
    half4 _LightColor;
    half4 _MarkColor;
    half4 _PointColor;
    half4 _PatchA;
    half4 _PatchB;
    half4 _CoatAmt;
    half4 _PointAmt;
    float4 _PatchAmt;
    half4 _Blush;
    half4 _WarPaint;
    half _Depth;
    half _EyeOn;
    float4 _EyePos0, _EyeUp0, _EyeNrm0;
    float4 _EyePos1, _EyeUp1, _EyeNrm1;
    half4 _Iris0, _Iris1;
    half4 _EyeShape;
    half4 _EyeLook;
    float4 _EyeTurn;     // hướng đầu lúc này: quaternion toạ độ nghỉ → thế giới (SpeciesAvatar đặt mỗi khung)
    float4 _EyeGaze;     // tâm mống mắt lệch trong khe mắt: mắt 0 (x, y), mắt 1 (x, y) — EyeGaze.cs
    half4 _EyeLids;      // mí trên hạ, mí dưới đẩy lên (phần của nửa mắt), miệng há 0..1, 0
    half _EyeGlow;
    half _Close;
    float4 _NosePos;
    half4 _NoseColor;    // a = cỡ mũi / cỡ mặt (đổi toạ độ mũi sang toạ độ đường miệng)
#if defined(PAWAI_FUR)
    float _Shell;        // lớp vỏ thứ mấy: 0 = sát da .. 1 = đầu sợi
    float _FurLen;       // hệ số dài sợi (cỡ bé; lông ướt / bẩn thì bết ngắn lại)
    float _FurTile;      // lặp ảnh sợi lông trên 1 đơn vị UV (mọi model cùng cỡ sợi)
    float4 _FurSway;     // lông ngả theo quán tính: hướng thế giới × độ ngả (FurSway.cs)
#endif
CBUFFER_END

// G72 — đèn sân khấu của hoạt cảnh cận mặt (HuntScene.Cine đặt chung cho mọi vật liệu; ngoài hoạt cảnh a = 0 thì như không có):
// nắng thường tối xuống, 1 đèn chính rọi mặt + viền sáng màu hệ hắt từ phía sau.
half4 _PawAICineKey;    // rgb đèn chính, a = mức 0..1
half4 _PawAICineRim;    // rgb viền sáng
float4 _PawAICineDir;   // hướng tới đèn chính (thế giới)

// Lòng miệng (0..1) tại điểm nghỉ R: dải giữa môi trên và hàm dưới, chỗ da bị kéo giãn khi hàm hạ xuống. Miệng ngậm thì 0.
half MouthGap(float3 R, out half tongue)
{
    float3 d = (R - _NosePos.xyz) * (_NosePos.w * _NoseColor.a), ax = normalize(float3(_EyePos1.x - _EyePos0.x, 0.0, _EyePos1.z - _EyePos0.z));
    float side = abs(dot(d, ax)), deep = abs(dot(d, cross(ax, float3(0, 1, 0)))), down = -d.y - (0.29 + 0.12 * smoothstep(0.0, 0.34, side));
    tongue = (half)(smoothstep(0.025, 0.055, down) * smoothstep(0.17, 0.09, side));
    return (half)(smoothstep(-0.03, 0.0, down) * smoothstep(0.115, 0.075, down) * smoothstep(0.36, 0.2, side) * step(deep, 0.5)) * smoothstep(0.02h, 0.3h, _EyeLids.z);
}

half4 _PawAIEvolve;    // lễ tiến hóa: rgb = màu ánh sáng của bé, a = mạnh bao nhiêu (0 = chưa đặt)

// Bé sáng lên khi tiến hóa (_Flash 0..1): viền lông bắt sáng trước, ánh sáng dâng từ bàn chân lên tai rồi mới đầy. Đầy rồi vẫn còn khối
// (trên sáng dưới dịu, viền rực) nên luôn nhận ra bé, không thành mảng trắng phẳng.
half3 EvolveLight(half3 color, half height, float3 N, float3 V)
{
    if (_Flash < 0.002h) return color;
    half3 tint = _PawAIEvolve.a > 0.01h ? _PawAIEvolve.rgb * _PawAIEvolve.a : half3(1.0h, 0.94h, 0.84h);
    half rim = pow(1.0h - saturate((half)dot(N, V)), 2.0h), fill = saturate(_Flash * 1.55h - 0.55h * saturate(height));
    half3 body = tint * (0.42h + 0.3h * (half)N.y) + color * (0.5h + tint * 0.5h);   // còn giữ mặt mũi, hoa văn dưới lớp sáng
    return lerp(color, body, fill * fill) + tint * (rim * 1.5h * smoothstep(0.0h, 0.45h, _Flash));
}

// Da nhìn thẳng (1) hay nhìn sượt qua mép (0), cho viền lông bắt sáng. Chỗ da bị kéo giãn mạnh (gáy lúc cúi đầu ngủ, nách lúc duỗi chân) thì
// pháp tuyến theo xương không quay kịp mặt da: ở đó lấy hướng mặt lưới thật, không thì cả mảng gáy sáng xám như viền (thấy rõ ở mèo đen).
half FaceView(float3 P, float3 N, float3 V)
{
    half n = saturate((half)dot(N, V)), face = abs((half)dot(normalize(cross(ddy(P), ddx(P))), V));
    return lerp(n, saturate(face * 1.5h), smoothstep(0.08h, 0.3h, face - n));
}

half3 CineLight(half3 color, half3 albedo, float3 N, float3 V)
{
    half k = _PawAICineKey.a;
    if (k < 0.004h) return color;
    half nk = (half)dot(N, _PawAICineDir.xyz), wrap = saturate((nk + 0.4h) / 1.4h);
    half edge = pow(1.0h - saturate((half)dot(N, V)), 2.6h);
    color = lerp(color, color * 0.3h + albedo * _PawAICineKey.rgb * (wrap * wrap), k);
    return color + _PawAICineRim.rgb * ((0.35h + 0.65h * albedo) * (edge * saturate(0.75h - 0.6h * nk) * k));
}

TEXTURE2D(_BaseMap);
SAMPLER(sampler_BaseMap);
TEXTURE2D(_CoatMap);
TEXTURE2D(_MarkMap);
#if defined(PAWAI_FUR)
TEXTURE2D(_FurNoise);
SAMPLER(sampler_FurNoise);
SAMPLER(sampler_CoatMap);   // lớp lông không đọc _BaseMap nên không mượn được sampler_BaseMap (Metal / GLES / Vulkan báo "Unrecognized sampler")
#endif

// nhiễu giá trị 3D (không cần texture): cho vết bùn, túm lông ướt, giọt nước
float PawHash13(float3 p)
{
    p = frac(p * 0.1031);
    p += dot(p, p.zyx + 31.32);
    return frac((p.x + p.y) * p.z);
}

float PawNoise3(float3 p)
{
    float3 i = floor(p), f = frac(p);
    float3 u = f * f * (3.0 - 2.0 * f);
    float a = PawHash13(i), b = PawHash13(i + float3(1, 0, 0));
    float c = PawHash13(i + float3(0, 1, 0)), d = PawHash13(i + float3(1, 1, 0));
    float e = PawHash13(i + float3(0, 0, 1)), g = PawHash13(i + float3(1, 0, 1));
    float h = PawHash13(i + float3(0, 1, 1)), k = PawHash13(i + float3(1, 1, 1));
    return lerp(lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y), lerp(lerp(e, g, u.x), lerp(h, k, u.x), u.y), u.z);
}

float PawFbm(float3 p)
{
    return PawNoise3(p) * 0.55 + PawNoise3(p * 2.13 + 7.1) * 0.3 + PawNoise3(p * 4.7 + 3.3) * 0.15;
}

// ngưỡng mềm quanh "t" (hoa văn nướng sẵn dạng độ cao: 0,5 = mép)
half Cut(half v, half t, half soft) { return smoothstep(t - soft, t + soft, v); }

// Giá trị sRGB của màu đọc từ texture (dự án Linear đọc ra số tuyến tính)
half3 ToSrgb(half3 c)
{
#if defined(UNITY_COLORSPACE_GAMMA)
    return c;
#else
    return pow(max(c, half3(0.0, 0.0, 0.0)), half3(0.4545, 0.4545, 0.4545));
#endif
}

// Lông theo DNA. `fine` = nhiễu hạt mịn: mép hoa văn lởm chởm như lông, không phải nét cắt.
half3 CoatColor(half4 coat, half4 mark, float3 R, half height, half fine)
{
    half jag = (fine - 0.5h) * 0.16h;
    half light = Cut(coat.b + jag * 0.7h, 1.02h - _CoatAmt.x, 0.13h) * saturate(_CoatAmt.x * 8.0h) * smoothstep(0.03h, 0.2h, coat.b);
    half3 c = _FurColor.rgb * (1.0h + (coat.b - 0.35h) * 0.16h);          // sống lưng đậm hơn sườn 1 chút

    half marks = Cut(mark.r + jag, 0.62h - _CoatAmt.y * 0.2h, 0.075h) * saturate(_CoatAmt.y * 1.6h);
    marks = max(marks, Cut(mark.g + jag, 0.66h - _CoatAmt.z * 0.16h, 0.06h) * saturate(_CoatAmt.z * 1.6h));
    c = lerp(c, _MarkColor.rgb, marks * (1.0h - 0.8h * light));

    if (_PatchAmt.x + _PatchAmt.y > 0.0)                                   // tam thể: mảng to, bờ rõ
    {
        float3 q = R * _PatchAmt.w + float3(_PatchAmt.z, _PatchAmt.z * 1.7, _PatchAmt.z * 0.6);
        half a = Cut((half)PawFbm(q) + jag * 0.35h, 0.72h - 0.34h * (half)_PatchAmt.x, 0.018h);
        half b = Cut((half)PawFbm(q.zxy + 9.3) + jag * 0.35h, 0.72h - 0.34h * (half)_PatchAmt.y, 0.018h);
        c = lerp(c, _PatchA.rgb, a);
        c = lerp(c, _PatchB.rgb, b);
    }
    c = lerp(c, _LightColor.rgb, light);

    // chóp: bàn chân (thấp), tai (cao + phía trước), đuôi (phía sau)
    half paw = smoothstep(0.42h, 0.3h, height);
    half rear = smoothstep(-0.2h, -0.32h, (half)R.z) * (1.0h - paw);
    half ear = saturate(1.0h - paw - rear);
    half amt = paw * _PointAmt.x + rear * _PointAmt.z + ear * _PointAmt.y;
    half tipAmt = smoothstep(1.0h - amt, 1.45h - amt, coat.a + jag) * saturate(amt * 4.0h);
    half mask = smoothstep(1.0h - _CoatAmt.w, 1.5h - _CoatAmt.w, mark.b + jag) * saturate(_CoatAmt.w * 4.0h);
    c = lerp(c, _PointColor.rgb, saturate(max(tipAmt, mask)) * 0.94h);

    half blaze = Cut(mark.a + jag, 0.62h - 0.2h * _PointAmt.w, 0.1h) * saturate(_PointAmt.w * 3.0h);
    return lerp(c, _LightColor.rgb, blaze);
}

// Bẩn: bùn từ bàn chân + bụng leo lên theo độ bẩn, vài vệt bắn, bụi làm xỉn cả bộ lông. Trả độ phủ bùn.
half PawMud(inout half3 albedo, float3 R, float3 N, half height, half blob, half fine)
{
    half dirt = _Dirt;
    half under = saturate(-N.y * 0.9 + 0.1) * smoothstep(0.65h, 0.25h, height);    // bụng, mặt dưới
    half climb = (1.0h - height) * 1.15h + under * 0.45h + (blob - 0.5h) * 0.9h + (fine - 0.5h) * 0.15h;  // chân ~1, lưng ~0
    half mud = smoothstep(1.18h - dirt * 0.7h, 1.32h - dirt * 0.7h, climb) * step(0.02h, dirt);
    half splat = smoothstep(0.93h - dirt * 0.13h, 0.96h - dirt * 0.13h, PawNoise3(R * 9.0 + 11.0))
                 * smoothstep(0.25h, 0.6h, dirt);
    mud = saturate(max(mud, splat * 0.85h));
    half3 mudCol = _DirtColor.rgb * (0.75h + 0.5h * fine) * lerp(0.7h, 1.0h, smoothstep(0.04h, 0.35h, height));   // sát đất bùn đậm hơn
    half dust = dirt * 0.38h * (0.6h + 0.8h * blob);
    half3 dusty = lerp(albedo, dot(albedo, half3(0.3h, 0.55h, 0.15h)) * half3(0.86h, 0.8h, 0.72h), 0.5h) * 0.9h;
    albedo = lerp(albedo, dusty, dust);
    albedo = lerp(albedo, mudCol, mud * (0.68h + 0.27h * fine));
    return mud;
}

// Ướt: tắm (dưới mực nước) hoặc mưa (từ trên xuống: lưng, đầu ướt trước). rain = riêng phần ướt vì mưa.
half PawWetness(float3 P, float3 N, half height, half blob, out half rain)
{
    half wetLine = _Wet * saturate((_WetLine - (float)P.y) * 20.0 + 0.5);
    half rainCover = saturate(N.y * 0.55h + 0.62h + (blob - 0.5h) * 0.6h + height * 0.25h);
    rain = saturate(_RainWet * 1.25h * rainCover - (1.0h - _RainWet) * 0.15h);
    return max(wetLine, rain);
}

// Khung 1 mắt trong toạ độ nghỉ: x > 0 = phía thái dương, y lên, z = lệch khỏi mặt phẳng mắt (đơn vị = nửa bề ngang mắt); w = x chưa đổi dấu
float4 EyeFrame(float3 R, float4 pos, float4 up, float4 nrm)
{
    float3 d = R - pos.xyz;
    float r = dot(d, cross(up.xyz, nrm.xyz)) * pos.w;
    return float4(r * up.w, dot(d, up.xyz) * pos.w, dot(d, nrm.xyz) * pos.w, r);
}

float3 TurnBy(float4 q, float3 v) { return v + 2.0 * cross(q.xyz, cross(q.xyz, v) + q.w * v); }

// Lông sát mắt của mèo thật: quầng nhạt quanh mí (rõ ở phía trên + dưới), mèo vằn có thêm đường "kẻ mắt" từ khoé ngoài ra má.
half3 EyeFur(half3 albedo, float3 ck, float open, half fine, half furMask)
{
    half band = (half)(smoothstep(-0.62, -0.16, open + (fine - 0.5) * 0.12) * step(abs(ck.z), 1.9)) * furMask;
    albedo = lerp(albedo, albedo * 1.22h + 0.03h, band * 0.75h);
    // hốc mắt: lông sát mí chìm trong bóng, đậm hơn ở khoé trong — mắt nằm TRONG mặt chứ không dán lên
    albedo *= 1.0h - (half)(smoothstep(-0.3, 0.0, open) * step(abs(ck.z), 1.9) * (0.34 - 0.16 * clamp(ck.x, -1.0, 1.0)));
    float2 d = ck.xy - float2(1.0, 0.04 + _EyeShape.z), dir = float2(0.96, -0.28);
    float along = clamp(dot(d, dir), 0.0, 1.05);
    half line1 = (half)(smoothstep(0.1, 0.0, length(d - dir * along) - 0.1 * (1.0 - along / 1.05) + (fine - 0.5) * 0.08) * step(abs(ck.z), 1.9));
    return lerp(albedo, _MarkColor.rgb, line1 * furMask * saturate(_CoatAmt.y * 1.4h) * 0.7h);
}

// Má hồng: dưới - ngoài mỗi mắt; vệt chiến binh: 2 nét vát dưới mắt. ck = khung của mắt gần nhất.
half3 FaceMarks(half3 albedo, float3 ck, half fine, half furMask)
{
    ck *= 0.8;   // toạ độ theo bề ngang mắt; mắt thật nhỏ hơn mắt vẽ cũ nên nới ra cho má hồng + vệt giữ nguyên cỡ
    float2 bl = (ck.xy - float2(0.55, -1.5)) / float2(1.05, 0.72);
    half blush = (half)smoothstep(1.0, 0.0, dot(bl, bl)) * (half)step(abs(ck.z), 2.4) * _Blush.a;
    albedo = lerp(albedo, lerp(albedo * _Blush.rgb * 1.35h, _Blush.rgb * 0.85h, 0.3h), blush * furMask);   // lông sậm vẫn ra hồng chứ không đỏ gắt
    float along = ck.x * 0.94 - ck.y * 0.34, across = ck.y * 0.94 + ck.x * 0.34;
    float slash = min(abs(across + 1.16), abs(across + 1.76)) + (fine - 0.5) * 0.12;
    float len = across < -1.46 ? 0.7 : 0.98;
    half paint = (half)(smoothstep(0.22, 0.15, slash + 0.18 * saturate(abs(along - 0.75) / len)) * smoothstep(len, len - 0.12, abs(along - 0.75)))
                 * (half)step(abs(ck.z), 2.6) * _WarPaint.a;
    return lerp(albedo, _WarPaint.rgb, paint * furMask);
}

#endif
