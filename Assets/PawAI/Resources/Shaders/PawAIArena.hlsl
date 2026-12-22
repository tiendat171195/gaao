// Sân đấu Leo tháp (22/12) — phần dùng chung của PawAI/Arena (đá, vật cảnh) và PawAI/ArenaFlow (dung nham, biển mây, cổng).
// Biến toàn cục do TowerArena (C#) đặt mỗi khung hình trong lúc ở sân tháp:
//   _ArenaGlowA / B  rgb = màu 2 nguồn sáng riêng của chủ đề (HDR: nấm, pha lê, dung nham, đèn...). Mỗi đỉnh lưới mang sẵn độ hắt sáng của
//                    từng nguồn (UV0 x = A, y = B, TowerArenaScenery nướng lúc dựng) nên đổi 1 màu là cả sân sáng theo, không tốn đèn điểm.
//   _ArenaWave       xy = tâm (x, z thế giới), z = bán kính, w = độ mạnh: vòng sáng chạy trên mặt sân + vật cảnh (ra trận, đỡ đòn, chiêu lớn)
//   _ArenaWaveColor  rgb = màu, w = bề rộng dải (m); w âm = sóng leo dọc tháp: _ArenaWave.z là độ cao dải sáng (bản đồ tháp 3D)
//   _ArenaMist       x = độ cao bắt đầu mù (thế giới), y = sâu thêm bao nhiêu mét thì mù kín, z = độ đậm tối đa (0 = tắt)
//   _ArenaMistColor  rgb = màu mù dưới chân tháp
//   _ArenaSpot       xyz = chỗ đèn rọi, w = bán kính (m, 0 = tắt); _ArenaSpotColor rgb = màu HDR: 1 đèn điểm rẻ (cột sáng tầng đang tới lượt, chiêu lớn)
// Chưa đặt (0) thì không đổi gì.
#ifndef PAWAI_ARENA_INCLUDED
#define PAWAI_ARENA_INCLUDED

float4 _ArenaGlowA;
float4 _ArenaGlowB;
float4 _ArenaWave;
float4 _ArenaWaveColor;
float4 _ArenaMist;
float4 _ArenaMistColor;
float4 _ArenaSpot;
float4 _ArenaSpotColor;

// Vòng sáng lan trên mặt sân: dải mềm quanh bán kính hiện tại, đuôi mờ dần vào trong.
half3 ArenaWave(float3 positionWS, half3 albedo)
{
    if (_ArenaWave.w <= 0.001) return half3(0.0, 0.0, 0.0);
    float2 d = positionWS.xz - _ArenaWave.xy;
    float dist = _ArenaWaveColor.w < 0.0 ? positionWS.y : length(d) + abs(positionWS.y) * 0.35;
    float w = max(0.05, abs(_ArenaWaveColor.w));
    float x = (_ArenaWave.z - dist) / w;          // > 0 = phía trong vòng / dưới dải
    half front = saturate(1.0 - abs(x));
    half tail = saturate(1.0 - x * 0.28) * step(0.0, x);
    half k = front * front + tail * tail * 0.22;
    return (albedo + 0.06) * _ArenaWaveColor.rgb * (k * _ArenaWave.w);
}

half3 ArenaSpot(float3 positionWS, float3 N, half3 albedo)
{
    if (_ArenaSpot.w <= 0.01) return half3(0.0, 0.0, 0.0);
    float3 d = _ArenaSpot.xyz - positionWS;
    float d2 = dot(d, d);
    half k = saturate(1.0 - d2 / (_ArenaSpot.w * _ArenaSpot.w));
    half ndl = dot(N, d) / sqrt(max(1e-4, d2));
    return albedo * _ArenaSpotColor.rgb * (k * k * saturate(ndl * 0.7 + 0.3));
}

// Mù dưới chân tháp: càng thấp hơn mặt sân càng chìm vào màu mù (cảm giác đang ở trên cao).
half3 ArenaMist(half3 color, float3 positionWS)
{
    if (_ArenaMist.z <= 0.001) return color;
    half m = saturate((_ArenaMist.x - positionWS.y) / max(0.05, _ArenaMist.y));
    return lerp(color, _ArenaMistColor.rgb, m * m * (3.0 - 2.0 * m) * _ArenaMist.z);
}

#endif
