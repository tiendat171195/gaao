// Phase 21 — phần dùng chung cho shader cảnh vật vườn (Terrain, Scenery, Foliage, Grass, Water).
// Biến toàn cục do C# đặt bằng Shader.SetGlobal* (GardenScenery / DayNightView / PondBathView):
//   _PawFitWind       xyz = hướng gió (đơn vị, mặt phẳng ngang), w = sức gió 0..1 (trời mưa gió mạnh hơn)
//   _PawFitPet        xyz = chân bé (thế giới), w = bán kính cỏ rạp quanh bé (m)
//   _PawFitNight      0 = ban ngày .. 1 = đêm (kính cửa sổ, đèn lồng tự sáng)
//   _PawFitWater      x = độ cao mặt nước hồ, y z = tâm hồ (x, z), w = bán kính hồ
//   _PawFitRipple     xyz = chỗ gợn sóng (bé dưới nước), w = độ mạnh 0..1
//   _PawFitSkyColor   màu trời phản chiếu trên mặt nước
#ifndef PAWFIT_SCENERY_INCLUDED
#define PAWFIT_SCENERY_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

float4 _PawFitWind;
float4 _PawFitPet;
float _PawFitNight;
float4 _PawFitWater;
float4 _PawFitRipple;
float4 _PawFitSkyColor;

// Lay theo gió: `weight` = độ lay của đỉnh (màu đỉnh A: gốc 0, ngọn 1), `stiff` = độ mềm (cành cứng 0,3, lá / cỏ 1).
float3 PawFitWind(float3 positionWS, float weight, float stiff)
{
    float t = _Time.y;
    float phase = dot(positionWS.xz, float2(0.37, 0.29));
    float gust = 0.65 + 0.35 * sin(t * 0.43 + positionWS.x * 0.05 + positionWS.z * 0.03);
    float sway = sin(t * 1.7 + phase) * 0.6 + sin(t * 2.9 + phase * 1.7) * 0.25 + sin(t * 4.7 + phase * 3.1) * 0.08;
    float3 dir = _PawFitWind.xyz;
    float strength = max(_PawFitWind.w, 0.05) * gust * weight * stiff;
    return dir * (sway * 0.12 + 0.05) * strength + float3(0.0, -abs(sway) * strength * 0.02, 0.0);
}

// Cỏ / lá thấp rạp ra quanh bé (bé đi tới đâu cỏ dạt tới đó).
float3 PawFitPetPush(float3 positionWS, float weight)
{
    float3 d = positionWS - _PawFitPet.xyz;
    float h = d.y;
    d.y = 0.0;
    float dist = length(d);
    float k = saturate(1.0 - dist / max(0.01, _PawFitPet.w)) * saturate(1.0 - h / 0.9);
    k *= k;
    float3 dirH = dist > 1e-3 ? d / dist : float3(0.0, 0.0, 0.0);
    return (dirH * 0.16 + float3(0.0, -0.06, 0.0)) * k * weight;
}

// Chiếu sáng mềm cho cảnh vật: nắng (bọc mềm `wrap`, có bóng), trời (SH), xuyên sáng cho lá / cỏ, bóng loáng `gloss`,
// đèn điểm ban đêm (đèn lồng, đèn nấm, đèn chòi) — chạy được cả Forward lẫn Forward+.
half3 PawFitLight(half3 albedo, float3 positionWS, float3 N, float4 positionCS, half wrap, half gloss, half translucency)
{
    float3 V = GetWorldSpaceNormalizeViewDir(positionWS);
    Light light = GetMainLight(TransformWorldToShadowCoord(positionWS));
    half atten = light.shadowAttenuation * light.distanceAttenuation;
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
