// Phase 21 — phần dùng chung cho shader cảnh vật vườn (Terrain, Scenery, Foliage, Grass, Water).
// Biến toàn cục do C# đặt bằng Shader.SetGlobal* (GardenScenery / DayNightView / PondBathView):
//   _PawAIWind       xyz = hướng gió (đơn vị, mặt phẳng ngang), w = sức gió 0..1 (trời mưa gió mạnh hơn)
//   _PawAIPet        xyz = chân bé (thế giới), w = bán kính cỏ rạp quanh bé (m)
//   _PawAISee        xyz = giữa thân bé, w = bán kính lỗ nhìn xuyên tán lá (m, 0 = tắt): lá che mất bé thì thưa đi quanh bé
//   _PawAINight      0 = ban ngày .. 1 = đêm (kính cửa sổ, đèn lồng tự sáng)
//   _PawAIWater      x = độ cao mặt nước hồ, y z = tâm hồ (x, z), w = bán kính hồ
//   _PawAIRipple     xyz = chỗ gợn sóng (bé dưới nước), w = độ mạnh 0..1
//   _PawAISkyColor   màu trời phản chiếu trên mặt nước
//   _PawAIWeather    x = mưa 0..1, y = bề mặt ướt 0..1 (sẫm màu + bóng), z = mây che 0..1, w = gió giật 0..1 (GardenAtmosphere)
//   _PawAICloudShadow xy = độ trôi bóng mây (m), z = 1 / cỡ đám mây (m), w = độ đậm bóng 0..1 (0 = tắt)
//   _PawAICloudTex   ảnh bóng mây lặp liền (R = mật độ mây)
//   _PawAIBoard      xy = tâm bàn cờ vẽ trên đất (x, z), z = nửa cạnh khoảng đất (m), w = cỏ đã bị cào tróc 0..1 (G113; 0 = không có)
//   _PawAIBoardY     độ cao mặt đất ở đó
//   _PawAIBush0/1    xyz = tâm bụi đang rung (bé chui vào / đi xuyên qua), w = độ rung 0..1 (16/12)
//   _PawAISeason     x = mùa xuân 0..1 (cỏ lá non, cây trổ hoa, hoa nhỏ rải trong cỏ), w = tuyết phủ 0..1 (G112: máy chủ định mùa)
// Mọi biến mới mặc định 0 → không đổi gì (cảnh cũ vẫn y như trước khi chưa có GardenAtmosphere).
#ifndef PAWAI_SCENERY_INCLUDED
#define PAWAI_SCENERY_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

float4 _PawAIWind;
float4 _PawAIPet;
float4 _PawAISee;
float _PawAINight;
float4 _PawAIWater;
float4 _PawAIRipple;
float4 _PawAISkyColor;
float4 _PawAIWeather;
float4 _PawAICloudShadow;
float4 _PawAIBush0;
float4 _PawAIBush1;
float4 _PawAINear;
float4 _PawAISeason;
float4 _PawAIBoard;
float _PawAIBoardY;
TEXTURE2D(_PawAICloudTex);
SAMPLER(sampler_PawAICloudTex);

// Số ngẫu nhiên cố định theo ô (0..1) + nhiễu mềm 2 lớp: mép tuyết, đám hoa trong cỏ. Chỉ gọi khi có mùa / tuyết.
float2 PawAIHash2(float2 c)
{
    float3 p = frac(float3(c.xyx) * float3(0.1031, 0.1030, 0.0973));
    p += dot(p, p.yzx + 33.33);
    return frac((p.xx + p.yz) * p.zy);
}

float PawAINoise(float2 p)
{
    float2 c = floor(p), f = p - c;
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(PawAIHash2(c).x, PawAIHash2(c + float2(1.0, 0.0)).x, f.x), lerp(PawAIHash2(c + float2(0.0, 1.0)).x, PawAIHash2(c + float2(1.0, 1.0)).x, f.x), f.y);
}

// Tuyết đọng: mặt hướng lên trắng trước, mép loang theo nhiễu. `hold` = chỗ này giữ tuyết nhiều hay ít (đường mòn bị giẫm thì ít).
half PawAISnow(inout half3 albedo, inout half gloss, float3 positionWS, float3 N, half hold)
{
    half snow = saturate(_PawAISeason.w);
    if (snow <= 0.01) return 0.0;
    float n = PawAINoise(positionWS.xz * 1.7) * 0.6 + PawAINoise(positionWS.xz * 6.3) * 0.4;
    half up = smoothstep(0.15, 0.65, N.y);
    half k = up * smoothstep(1.02 - snow * hold * 1.15, 1.3 - snow * hold * 1.15, n + 0.28);
    albedo = lerp(albedo, half3(0.74, 0.79, 0.88) * (0.78 + 0.26 * n), k);
    gloss = lerp(gloss, 0.12, k);
    return k;
}

// Lá cỏ non mùa xuân: chỉ nhuộm chỗ đang xanh lá, hoa và thân gỗ giữ nguyên màu.
half3 PawAIFresh(half3 albedo)
{
    half k = saturate(_PawAISeason.x) * saturate((albedo.g - max(albedo.r, albedo.b)) / max(albedo.g, 0.02) * 3.0);
    return albedo * lerp(half3(1.0, 1.0, 1.0), half3(1.16, 1.2, 0.82), k);
}

// Lay theo gió (bản đủ): `weight` = độ lay của đỉnh (gốc 0, ngọn 1), `stiff` = độ mềm (cành cứng 0,3, lá / cỏ 1),
// `phase` = lệch nhịp riêng của cụm lá 0..1, `flutter` = lá rung lăn tăn ở mép tán 0..1.
// Gió giật (_PawAIWeather.w) chạy thành từng đợt sóng dọc theo hướng gió: thấy cỏ / hoa rạp lần lượt như gió thật lướt qua vườn.
float3 PawAIWindEx(float3 positionWS, float weight, float stiff, float phase, float flutter)
{
    float t = _Time.y;
    float3 dir = _PawAIWind.xyz;
    float along = dot(positionWS.xz, dir.xz);
    float ph = dot(positionWS.xz, float2(0.37, 0.29)) + phase * 6.2832;
    float gust = 0.65 + 0.35 * sin(t * 0.43 + positionWS.x * 0.05 + positionWS.z * 0.03);
    // đợt gió giật chạy theo hướng gió (~5 m / giây), mạnh hơn khi trời mưa bão
    float wave = saturate(sin(along * 0.45 - t * 2.1) * 0.5 + 0.5);
    wave *= wave;
    float gusty = saturate(_PawAIWeather.w) * wave;
    float sway = sin(t * 1.7 + ph) * 0.6 + sin(t * 2.9 + ph * 1.7) * 0.25 + sin(t * 4.7 + ph * 3.1) * 0.08;
    float strength = max(_PawAIWind.w, 0.05) * gust * weight * stiff * (1.0 + gusty * 1.2);
    float3 off = dir * (sway * 0.12 + 0.05 + gusty * 0.09) * strength + float3(0.0, -abs(sway) * strength * 0.02, 0.0);
    // lá rung lăn tăn (nhanh, nhỏ, đủ 3 trục: mép tán lấp lánh)
    float fl = flutter * weight * (0.4 + _PawAIWind.w) * (1.0 + gusty);
    off += float3(sin(t * 9.1 + ph * 5.3), sin(t * 11.3 + ph * 4.1) * 0.6, cos(t * 8.3 + ph * 6.7)) * fl * 0.012;
    return off;
}

float3 PawAIWind(float3 positionWS, float weight, float stiff)
{
    return PawAIWindEx(positionWS, weight, stiff, 0.0, 0.0);
}

// Bóng mây trôi trên đất / cây / mặt hồ: 1 = nắng, nhỏ hơn = dưới bóng mây.
half PawAICloudShade(float3 positionWS)
{
    if (_PawAICloudShadow.w <= 0.001) return 1.0;
    float2 uv = (positionWS.xz + _PawAICloudShadow.xy) * _PawAICloudShadow.z;
    half d = SAMPLE_TEXTURE2D(_PawAICloudTex, sampler_PawAICloudTex, uv).r;
    half cover = saturate(_PawAIWeather.z);
    // mây che nhiều thì ngưỡng thấp xuống → đám bóng to hơn
    half k = smoothstep(0.78 - cover * 0.45, 0.92 - cover * 0.4, d);
    // đáy hồ dưới mặt nước: không có bóng mây (16/12, Dat: "hồ sen lâu lâu có bóng mây nhìn hơi bug" — 13/12 mới chỉ nhạt 70%,
    // nhìn qua làn nước trong vẫn thấy mảng sẫm trôi dưới đáy). Mặt nước cũng không nhận bóng mây (PawAI/Water).
    if (_PawAIWater.w > 0.0)
    {
        half under = saturate((_PawAIWater.x - positionWS.y + 0.04) * 12.0) * step(distance(positionWS.xz, _PawAIWater.yz), _PawAIWater.w * 1.35);
        k *= 1.0 - under;
    }
    return 1.0 - k * _PawAICloudShadow.w;
}

// Gồ ghề theo độ nổi `h` (0..1) đọc từ ảnh vân, cao thấp `amp` mét: nghiêng pháp tuyến theo đạo hàm màn hình nên không cần ảnh normal riêng
// (22/12: vỏ cây, đá, đá lát đổ bóng rãnh đúng hướng nắng từng giờ).
float3 PawAIBump(float3 N, float3 positionWS, float h, float amp)
{
    float3 px = ddx(positionWS), py = ddy(positionWS);
    float3 rx = cross(py, N), ry = cross(N, px);
    float det = dot(px, rx);
    float3 g = (ddx(h) * rx + ddy(h) * ry) * (amp * (det < 0.0 ? -1.0 : 1.0));
    float3 n = abs(det) * N - clamp(g, -abs(det) * 1.6, abs(det) * 1.6);
    return normalize(n + N * 1e-9);
}

// Mặt đất / đá / lá ướt mưa: sẫm màu, bóng lên (mặt hướng lên ướt nhiều nhất).
void PawAIWetten(inout half3 albedo, inout half gloss, float3 N)
{
    half wet = saturate(_PawAIWeather.y) * saturate(N.y * 1.5 + 0.3);
    albedo *= 1.0 - 0.32 * wet;
    gloss = max(gloss, wet * 0.55);
}

// Tán lá che mất bé (23/12: rặng liễu phủ lên cầu gỗ): lá nằm giữa camera và bé thưa dần thành chấm quanh bé, ngoài lỗ nhìn vẫn nguyên tán.
// Chỉ tán cao quá đầu bé: bụi, khóm hoa thấp giữ nguyên (bé trốn trong bụi thì vẫn kín). Tính ở đỉnh lưới.
// Trả về phần lá giữ lại: 1 = nguyên, 0 = bỏ hẳn (ngay trước mặt bé).
half PawAISeeThrough(float3 positionWS)
{
    if (_PawAISee.w <= 0.01) return 1.0;
    float3 toPet = _PawAISee.xyz - _WorldSpaceCameraPos;
    float len = length(toPet);
    if (len < 1.0 || len > 40.0) return 1.0;
    float3 dir = toPet / len, d = positionWS - _WorldSpaceCameraPos;
    float along = dot(d, dir);
    float off = length(d - dir * along) * len / max(along, 0.5);   // lệch khỏi tia nhìn, quy về chỗ bé đứng
    float tall = smoothstep(0.75, 1.15, positionWS.y - _PawAISee.y);
    return 1.0 - tall * smoothstep(0.55, 1.3, len - along) * smoothstep(_PawAISee.w, _PawAISee.w * 0.45, off);
}

// Chấm nhiễu đều theo điểm ảnh, so với phần giữ lại để bỏ bớt điểm lá.
half PawAISeeDither(float4 positionCS)
{
    return frac(52.9829189 * frac(dot(positionCS.xy, float2(0.06711056, 0.00583715))));
}

// Cỏ / lá thấp rạp ra quanh bé (bé đi tới đâu cỏ dạt tới đó).
float3 PawAIPetPush(float3 positionWS, float weight)
{
    float3 d = positionWS - _PawAIPet.xyz;
    float h = d.y;
    d.y = 0.0;
    float dist = length(d);
    float k = saturate(1.0 - dist / max(0.01, _PawAIPet.w)) * saturate(1.0 - h / 0.9);
    k *= k;
    float3 dirH = dist > 1e-3 ? d / dist : float3(0.0, 0.0, 0.0);
    return (dirH * 0.16 + float3(0.0, -0.06, 0.0)) * k * weight;
}

// Cỏ + hoa dại ở chỗ 2 bé cào ra làm bàn cờ: kéo hẳn xuống dưới mặt đất, ra tới mép thì cao dần lại như cũ. Tán cây trên cao không bị đụng tới.
float3 PawAIBoardPress(float3 positionWS)
{
    if (_PawAIBoard.w <= 0.001) return float3(0.0, 0.0, 0.0);
    float size = _PawAIBoard.z, r = size * 0.45, up = positionWS.y - _PawAIBoardY;
    float2 q = abs(positionWS.xz - _PawAIBoard.xy) - (size - r);
    float outside = length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - r + 0.05 * sin(positionWS.x * 7.0 + 1.3) * sin(positionWS.z * 8.0);
    return float3(0.0, -(up + 0.12) * step(up, 0.6) * _PawAIBoard.w * (1.0 - smoothstep(-0.07, 0.07, outside)), 0.0);
}

// Camera đi dạo thấp ngang tầm bé (23/12): cỏ lau, hoa cao giữa ống kính và bé rẽ sang 2 bên + cúi xuống, như người đi sau lưng bé gạt cỏ.
// _PawAINear: xyz = chỗ camera, w = bán kính rẽ (0 = tắt, mọi cảnh khác). `weight` = độ lay của đỉnh (gốc 0 đứng yên).
float3 PawAINearPush(float3 positionWS, float weight)
{
    if (_PawAINear.w <= 0.01) return float3(0.0, 0.0, 0.0);
    float2 a = _PawAINear.xz, ab = _PawAIPet.xz - a;
    float t = saturate(dot(positionWS.xz - a, ab) / max(dot(ab, ab), 0.01));
    float2 d = positionWS.xz - (a + ab * t);
    float dist = length(d);
    float k = saturate(1.0 - dist / (_PawAINear.w * lerp(1.0, 0.42, t))) * saturate(1.0 - (positionWS.y - _PawAINear.y - 0.2) / 0.9);
    // chỉ rẽ phần nhô lên gần đường nhìn từ camera tới bé: cỏ thấp dưới chân giữ nguyên (đẩy cả nó thì thành mảng xanh nằm bẹp quanh bé)
    float sight = lerp(_PawAINear.y - 0.5, _PawAIPet.y + 0.2, t);
    k = k * (2.0 - k) * saturate(weight * 1.4) * smoothstep(-0.08, 0.2, positionWS.y - sight);
    // ngọn cỏ nằm ngay giữa đường nhìn: 2 mép lá mà rẽ về 2 phía thì lá bị kéo toác ra, nên chỉ cúi rạp xuống đất
    float side = smoothstep(0.05, 0.32, dist);
    return float3(d.x, 0.0, d.y) / max(dist, 1e-3) * (0.5 * side * k) - float3(0.0, lerp(0.75, 0.24, side) * k, 0.0);
}

// Bụi hoa, lá sát ống kính (người chơi kéo camera ra giữa khóm hoa): trong khoảng 1,2 m quanh camera thì tan hẳn, không để vài bông phủ nửa màn hình.
// Trả về phần giữ lại 0..1.
half PawAINearKeep(float3 positionWS)
{
    if (_PawAINear.w <= 0.01) return 1.0;
    return smoothstep(1.08, 1.24, length(positionWS - _PawAINear.xyz));
}

// Cả cây ngả theo gió (16/12, Dat: "cây đung đưa theo gió"): đỉnh cây cao ngả xa hơn hẳn gốc (như cành dầm uốn cong),
// đung đưa chậm qua lại + ngả hẳn theo hướng gió khi đợt gió lùa qua (_PawAIWeather.w). `height` = cao hơn gốc vật bao nhiêu mét,
// `stiff` = độ mềm (thông 0,35, cây thường 0,5, hoa 1). Đỉnh cây 4 m: ~10 cm lúc gió nhẹ, ~30–40 cm khi gió lùa.
float3 PawAIBend(float3 positionWS, float height, float stiff, float phase)
{
    float h = clamp(height, 0.0, 8.0);
    if (h <= 0.001 || stiff <= 0.001) return float3(0.0, 0.0, 0.0);
    float t = _Time.y;
    float3 dir = _PawAIWind.xyz;
    float along = dot(positionWS.xz, dir.xz);
    float wave = saturate(sin(along * 0.45 - t * 2.1) * 0.5 + 0.5);
    wave *= wave;
    float gusty = saturate(_PawAIWeather.w) * wave;
    float ph = phase * 6.2832 + dot(floor(positionWS.xz * 0.5), float2(1.7, 2.3));
    float rock = 0.45 + 0.55 * sin(t * 0.85 + ph) * (0.8 + 0.2 * sin(t * 0.37 + ph * 1.3));
    float amt = 0.04 * h * h * stiff * (max(_PawAIWind.w, 0.05) * rock + gusty * 1.2);
    amt = min(amt, 0.12 * h);
    // giữ thân không dài ra: ngả bao nhiêu thì hạ đầu xuống chút
    return dir * amt - float3(0.0, amt * amt / (2.0 * max(h, 0.5)), 0.0);
}

// Bụi cây rung khi bé chui vào / lách qua (2 chỗ cùng lúc): lá xô lắc nhanh rồi lặng dần (C# giảm w).
float3 PawAIBushShake(float3 positionWS, float weight)
{
    float3 off = float3(0.0, 0.0, 0.0);
    float t = _Time.y;
    [unroll] for (int i = 0; i < 2; i++)
    {
        float4 b = i == 0 ? _PawAIBush0 : _PawAIBush1;
        if (b.w <= 0.001) continue;
        float2 d = positionWS.xz - b.xz;
        float k = saturate(1.0 - length(d) / 1.15) * b.w * weight;
        float ph = dot(positionWS.xz, float2(3.1, 2.7));
        off += float3(sin(t * 23.0 + ph), sin(t * 17.0 + ph * 1.3) * 0.4, cos(t * 21.0 + ph * 0.7)) * 0.045 * k;
    }
    return off;
}

// Chiếu sáng mềm cho cảnh vật: nắng (bọc mềm `wrap`, có bóng), trời (SH), xuyên sáng cho lá / cỏ, bóng loáng `gloss`,
// đèn điểm ban đêm (đèn lồng, đèn nấm, đèn chòi) — chạy được cả Forward lẫn Forward+.
half3 PawAILight(half3 albedo, float3 positionWS, float3 N, float4 positionCS, half wrap, half gloss, half translucency);

// Như dưới, cho bề mặt có vân nổi: `S` = pháp tuyến lưới chưa cộng vân. Trời mưa thì màng nước phẳng theo mặt lớn, soi trời ở góc xiên;
// để màng nước ăn theo vân sần thì gỗ, đá ướt lấm tấm chấm trắng (23/12).
half3 PawAILightWet(half3 albedo, float3 positionWS, float3 N, float3 S, float4 positionCS, half wrap, half gloss)
{
    half film = saturate(_PawAIWeather.y) * saturate(S.y * 1.5 + 0.3);
    if (film < 0.01) return PawAILight(albedo, positionWS, N, positionCS, wrap, gloss, 0.0);
    float3 V = GetWorldSpaceNormalizeViewDir(positionWS);
    Light light = GetMainLight(TransformWorldToShadowCoord(positionWS));
    half atten = light.shadowAttenuation * light.distanceAttenuation * PawAICloudShade(positionWS);
    half3 col = albedo * (1.0 - 0.36 * film) * (light.color * (saturate((dot(N, light.direction) + wrap) / (1.0 + wrap)) * atten) + SampleSH(N));
    half rim = 1.0 - saturate(dot(S, V));
    rim *= rim;
    col += light.color * (pow(saturate(dot(S, SafeNormalize(light.direction + V))), 60.0) * film * atten * 0.3);
    return col + _PawAISkyColor.rgb * (film * (0.02 + 0.3 * rim * rim));
}

half3 PawAILight(half3 albedo, float3 positionWS, float3 N, float4 positionCS, half wrap, half gloss, half translucency)
{
    float3 V = GetWorldSpaceNormalizeViewDir(positionWS);
    Light light = GetMainLight(TransformWorldToShadowCoord(positionWS));
    half atten = light.shadowAttenuation * light.distanceAttenuation * PawAICloudShade(positionWS);
    PawAIWetten(albedo, gloss, N);
    half ndl = dot(N, light.direction);
    half diff = saturate((ndl + wrap) / (1.0 + wrap));
    half3 col = albedo * light.color * (diff * atten);
    half back = saturate(dot(-V, light.direction)) * translucency;
    col += albedo * light.color * (back * atten * 0.45);
    half3 H = SafeNormalize(light.direction + V);
    col += light.color * (pow(saturate(dot(N, H)), lerp(16.0, 96.0, gloss)) * gloss * atten * 0.55);
    col += albedo * SampleSH(N);
#if defined(_ADDITIONAL_LIGHTS) || defined(_FORWARD_PLUS) || defined(_CLUSTER_LIGHT_LOOP)
    InputData inputData = (InputData)0;
    inputData.positionWS = positionWS;
    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(positionCS);
    uint pixelLightCount = GetAdditionalLightsCount();
    LIGHT_LOOP_BEGIN(pixelLightCount)
        Light al = GetAdditionalLight(lightIndex, positionWS);
        half a = min(al.distanceAttenuation, 2.5) * al.shadowAttenuation;   // sát bóng đèn: chặn lại cho vỏ đèn khỏi cháy trắng
        col += albedo * al.color * (saturate((dot(N, al.direction) + wrap) / (1.0 + wrap)) * a);
    LIGHT_LOOP_END
#endif
    return col;
}

#endif
