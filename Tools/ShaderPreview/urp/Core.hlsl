// Bản giả tối thiểu của URP Core.hlsl — CHỈ dùng cho công cụ xem trước ngoài Unity (Tools/ShaderPreview).
// Đủ các hàm mà shader của game gọi; tên + kiểu giống URP để file .shader thật biên dịch được bằng glslang.
#ifndef PREVIEW_CORE_INCLUDED
#define PREVIEW_CORE_INCLUDED

#define CBUFFER_START(name) cbuffer name {
#define CBUFFER_END };
#define TEXTURE2D(t) Texture2D t
#define SAMPLER(s) SamplerState s
#define SAMPLE_TEXTURE2D(t, s, uv) t.Sample(s, uv)
#define SAMPLE_TEXTURE2D_LOD(t, s, uv, lod) t.SampleLevel(s, uv, lod)
#define SAMPLE_TEXTURE2D_GRAD(t, s, uv, dx, dy) t.SampleGrad(s, uv, dx, dy)
#define TRANSFORM_TEX(uv, name) ((uv).xy * name##_ST.xy + name##_ST.zw)
#define UNITY_NEAR_CLIP_VALUE -1.0

float4 _Time;
float4x4 unity_ObjectToWorld;
float4x4 unity_WorldToObject;
float4x4 unity_MatrixVP;
float3 _WorldSpaceCameraPos;
float4 _ScreenParams;        // xy = cỡ khung hình (điểm ảnh)
#define UNITY_MATRIX_VP unity_MatrixVP
float4 unity_FogParams;      // x = bắt đầu, y = hết, z = 1 nếu bật (xem trước: sương thẳng)
float4 unity_FogColor;

struct VertexPositionInputs
{
    float3 positionWS;
    float3 positionVS;
    float4 positionCS;
    float4 positionNDC;
};

float3 TransformObjectToWorld(float3 p) { return mul(unity_ObjectToWorld, float4(p, 1.0)).xyz; }
float3 TransformWorldToObject(float3 p) { return mul(unity_WorldToObject, float4(p, 1.0)).xyz; }
float4 TransformWorldToHClip(float3 p) { return mul(unity_MatrixVP, float4(p, 1.0)); }
float4 TransformObjectToHClip(float3 p) { return TransformWorldToHClip(TransformObjectToWorld(p)); }
float3 SafeNormalize(float3 v) { float d = max(1.175494351e-38, dot(v, v)); return v * rsqrt(d); }
float3 TransformObjectToWorldNormal(float3 n) { return SafeNormalize(mul(n, (float3x3)unity_WorldToObject)); }
float3 TransformObjectToWorldDir(float3 d) { return SafeNormalize(mul((float3x3)unity_ObjectToWorld, d)); }

VertexPositionInputs GetVertexPositionInputs(float3 positionOS)
{
    VertexPositionInputs o;
    o.positionWS = TransformObjectToWorld(positionOS);
    o.positionVS = o.positionWS - _WorldSpaceCameraPos;
    o.positionCS = TransformWorldToHClip(o.positionWS);
    o.positionNDC = o.positionCS;
    return o;
}

float3 GetCameraPositionWS() { return _WorldSpaceCameraPos; }
float3 GetWorldSpaceViewDir(float3 positionWS) { return _WorldSpaceCameraPos - positionWS; }
float3 GetWorldSpaceNormalizeViewDir(float3 positionWS) { return SafeNormalize(_WorldSpaceCameraPos - positionWS); }

// Sương thẳng của URP tính theo độ sâu trong khung nhìn: hệ số = (hết − z) / (hết − đầu).
// Ở đây SV_Position.z là z của clip kiểu OpenGL nên đổi ngược về độ sâu bằng unity_FogParams.w = độ sâu tương ứng (đẩy qua _ProjZ).
float4 _ProjZ;   // x = m22, y = m23 của ma trận chiếu GL (z_clip = x * z_view + y)
float ComputeFogFactor(float zClip)
{
    float zView = (zClip - _ProjZ.y) / _ProjZ.x;
    return saturate((unity_FogParams.y - zView) / max(0.001, unity_FogParams.y - unity_FogParams.x));
}
float ComputeFogIntensity(float f) { return unity_FogParams.z > 0.5 ? f : 1.0; }
float3 MixFogColor(float3 c, float3 fog, float f) { return lerp(fog, c, ComputeFogIntensity(f)); }
float3 MixFog(float3 c, float f) { return MixFogColor(c, unity_FogColor.rgb, f); }

float2 GetNormalizedScreenSpaceUV(float4 positionCS) { return positionCS.xy; }
half3 NormalizeNormalPerPixel(half3 n) { return normalize(n); }
half3 SRGBToLinear(half3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }
half3 LinearToSRGB(half3 c) { return max(1.055 * pow(max(c, 0.0), 0.416666667) - 0.055, 0.0); }
float3 ApplyShadowBias(float3 positionWS, float3 normalWS, float3 lightDirection) { return positionWS; }

#endif
