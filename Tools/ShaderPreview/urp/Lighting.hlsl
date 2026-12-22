// Bản giả tối thiểu của URP Lighting.hlsl cho Tools/ShaderPreview: 1 đèn mặt trời có bóng (PCF 3x3), môi trường 3 màu (trời / ngang / đất).
#ifndef PREVIEW_LIGHTING_INCLUDED
#define PREVIEW_LIGHTING_INCLUDED

struct Light
{
    half3 direction;
    half3 color;
    float distanceAttenuation;
    half shadowAttenuation;
};

struct InputData
{
    float3 positionWS;
    float2 normalizedScreenSpaceUV;
};

float4 _MainLightPosition;     // hướng tới mặt trời
half4 _MainLightColor;
float4x4 _MainLightWorldToShadow;
float4 _MainLightShadowParams; // x = độ đậm, y = 1 / cỡ ảnh, z = bias
float4 _AmbSky, _AmbEquator, _AmbGround;
Texture2D _MainLightShadowmapTexture;
SamplerState sampler_MainLightShadowmapTexture;

float4 TransformWorldToShadowCoord(float3 positionWS)
{
    float4 c = mul(_MainLightWorldToShadow, float4(positionWS, 1.0));
    return float4(c.xyz / c.w * 0.5 + 0.5, 1.0);
}

half PreviewShadow(float4 sc)
{
    if (sc.x <= 0.0 || sc.x >= 1.0 || sc.y <= 0.0 || sc.y >= 1.0 || sc.z >= 1.0) return 1.0;
    half lit = 0.0;
    for (int j = -2; j <= 2; j++)
    for (int i = -2; i <= 2; i++)
    {
        float d = _MainLightShadowmapTexture.SampleLevel(sampler_MainLightShadowmapTexture, sc.xy + float2(i, j) * _MainLightShadowParams.y, 0.0).r;
        lit += sc.z - _MainLightShadowParams.z <= d ? 1.0 : 0.0;
    }
    return lerp(1.0, lit / 25.0, _MainLightShadowParams.x);
}

Light GetMainLight()
{
    Light l;
    l.direction = _MainLightPosition.xyz;
    l.color = _MainLightColor.rgb;
    l.distanceAttenuation = 1.0;
    l.shadowAttenuation = 1.0;
    return l;
}

Light GetMainLight(float4 shadowCoord)
{
    Light l = GetMainLight();
    l.shadowAttenuation = PreviewShadow(shadowCoord);
    return l;
}

// Môi trường kiểu Trilight của Unity (gần đúng SH bậc 2)
half3 SampleSH(float3 n)
{
    float y = n.y;
    half3 c = _AmbEquator.rgb;
    c = lerp(c, _AmbSky.rgb, saturate(y) * saturate(y) * 0.35 + saturate(y) * 0.65);
    c = lerp(c, _AmbGround.rgb, saturate(-y) * saturate(-y) * 0.35 + saturate(-y) * 0.65);
    return c;
}

#endif
