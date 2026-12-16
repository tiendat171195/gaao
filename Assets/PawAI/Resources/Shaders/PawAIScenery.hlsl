// Phase 21 — phần dùng chung cho shader cảnh vật vườn (Terrain, Scenery, Foliage, Grass, Water).
// Biến toàn cục do C# đặt bằng Shader.SetGlobal* (GardenScenery / DayNightView / PondBathView):
//   _PawAIWind       xyz = hướng gió (đơn vị, mặt phẳng ngang), w = sức gió 0..1 (trời mưa gió mạnh hơn)
//   _PawAIPet        xyz = chân bé (thế giới), w = bán kính cỏ rạp quanh bé (m)
//   _PawAINight      0 = ban ngày .. 1 = đêm (kính cửa sổ, đèn lồng tự sáng)
//   _PawAIWater      x = độ cao mặt nước hồ, y z = tâm hồ (x, z), w = bán kính hồ
//   _PawAIRipple     xyz = chỗ gợn sóng (bé dưới nước), w = độ mạnh 0..1
//   _PawAISkyColor   màu trời phản chiếu trên mặt nước
//   _PawAIWeather    x = mưa 0..1, y = bề mặt ướt 0..1 (sẫm màu + bóng), z = mây che 0..1, w = gió giật 0..1 (GardenAtmosphere)
//   _PawAICloudShadow xy = độ trôi bóng mây (m), z = 1 / cỡ đám mây (m), w = độ đậm bóng 0..1 (0 = tắt)
//   _PawAICloudTex   ảnh bóng mây lặp liền (R = mật độ mây)
// Mọi biến mới mặc định 0 → không đổi gì (cảnh cũ vẫn y như trước khi chưa có GardenAtmosphere).
#ifndef PAWAI_SCENERY_INCLUDED
#define PAWAI_SCENERY_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

float4 _PawAIWind;
float4 _PawAIPet;
float _PawAINight;
float4 _PawAIWater;
float4 _PawAIRipple;
float4 _PawAISkyColor;
float4 _PawAIWeather;
float4 _PawAICloudShadow;
TEXTURE2D(_PawAICloudTex);
SAMPLER(sampler_PawAICloudTex);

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

// Mặt đất / đá / lá ướt mưa: sẫm màu, bóng lên (mặt hướng lên ướt nhiều nhất).
void PawAIWetten(inout half3 albedo, inout half gloss, float3 N)
{
    half wet = saturate(_PawAIWeather.y) * saturate(N.y * 1.5 + 0.3);
    albedo *= 1.0 - 0.32 * wet;
    gloss = max(gloss, wet * 0.55);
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

// Chiếu sáng mềm cho cảnh vật: nắng (bọc mềm `wrap`, có bóng), trời (SH), xuyên sáng cho lá / cỏ, bóng loáng `gloss`,
// đèn điểm ban đêm (đèn lồng, đèn nấm, đèn chòi) — chạy được cả Forward lẫn Forward+.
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
        half a = al.distanceAttenuation * al.shadowAttenuation;
        col += albedo * al.color * (saturate((dot(N, al.direction) + wrap) / (1.0 + wrap)) * a);
    LIGHT_LOOP_END
#endif
    return col;
}

#endif
