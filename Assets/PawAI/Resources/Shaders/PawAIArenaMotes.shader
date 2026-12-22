// Leo tháp (22/12, Dat: "hiệu ứng nhiều"): hạt bay lơ lửng quanh sân đấu + bản đồ tháp 3D (bào tử, cánh hoa, tuyết, tàn lửa, mưa, cát, đốm hồn...).
// GPU tự tính hết: 1 lưới vài trăm thẻ, 1 lệnh vẽ, CPU không đụng tới. Mỗi thẻ có 1 chỗ ngẫu nhiên trong hộp _Box quanh _Center,
// trôi theo _Drift và quấn vòng khi ra khỏi hộp nên camera đi tới đâu hạt có tới đó.
//   POSITION = chỗ ngẫu nhiên 0..1; UV0 = góc thẻ -1..1; UV1 = 4 số ngẫu nhiên 0..1
//   _Sway = (đung đưa m, nhịp, tốc độ xoay, độ dài vệt); _Size = (nhỏ nhất, lớn nhất m, độ nhấp nháy, mờ dần khi gần camera m)
//   _Shape: 0 đốm sáng, 1 cánh hoa, 2 bông tuyết, 3 vệt (mưa, cát bay), 4 đám mờ (sương, bụi), 5 sao lấp lánh
Shader "PawAI/ArenaMotes"
{
    Properties
    {
        _Center ("Box centre", Vector) = (0, 3, 0, 0)
        _Box ("Box size (m)", Vector) = (16, 7, 16, 0)
        _Drift ("Drift (m/s)", Vector) = (0.1, 0.25, 0, 0)
        _Sway ("Sway m, rate, spin, streak length", Vector) = (0.4, 0.6, 1, 6)
        _Size ("Size min, max, flicker, near fade", Vector) = (0.03, 0.09, 0.4, 2)
        [HDR] _ColA ("Colour A", Color) = (1, 1, 1, 1)
        [HDR] _ColB ("Colour B", Color) = (1, 1, 1, 1)
        _Shape ("Shape", Float) = 0
        _Amount ("Share shown", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+20" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Center;
                float4 _Box;
                float4 _Drift;
                float4 _Sway;
                float4 _Size;
                half4 _ColA;
                half4 _ColB;
                float _Shape;
                float _Amount;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv0 : TEXCOORD0;
                float4 uv1 : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                float4 r = v.uv1;
                float t = _Time.y;
                float3 box = max(_Box.xyz, 0.01);
                float3 drift = _Drift.xyz * (0.65 + 0.7 * r.x);
                float3 q = frac(v.positionOS.xyz + (drift * t - _Center.xyz) / box);
                float3 p = _Center.xyz + (q - 0.5) * box;
                float beat = t * _Sway.y;
                p.x += sin(beat * (0.6 + 0.8 * r.y) + r.z * 6.2832) * _Sway.x;
                p.z += sin(beat * (0.7 + 0.6 * r.w) + r.y * 6.2832) * _Sway.x;
                p.y += sin(beat * 1.3 + r.x * 6.2832) * _Sway.x * 0.4;

                float3 edge = saturate((0.5 - abs(q - 0.5)) * 8.0);
                float3 toCam = _WorldSpaceCameraPos - p;
                float dist = max(0.01, length(toCam));
                toCam /= dist;
                float fade = edge.x * edge.y * edge.z * step(frac(r.w * 7.31 + r.x * 3.17), _Amount) * saturate((dist - _Size.w) * 0.7);
                float s = lerp(_Size.x, _Size.y, r.z * r.z);
                float3 right = normalize(cross(float3(0.0, 1.0, 0.0), toCam) + float3(1e-4, 0.0, 0.0));
                float3 up = cross(toCam, right);
                float2 c = v.uv0;
                if (_Shape > 2.5 && _Shape < 3.5)   // vệt: nằm dọc hướng bay
                {
                    float3 along = drift - toCam * dot(drift, toCam);
                    up = normalize(along + float3(0.0, 1e-4, 0.0));
                    right = cross(up, toCam);
                    p += right * (c.x * s * 0.16) + up * (c.y * s * _Sway.w);
                }
                else
                {
                    float a = r.y * 6.2832 + t * _Sway.z * (r.x - 0.5) * 2.0, ca = cos(a), sa = sin(a);
                    float flip = _Shape > 0.5 && _Shape < 1.5 ? 0.25 + 0.75 * abs(sin(t * 1.7 * (0.6 + r.w) + r.z * 6.2832)) : 1.0;   // cánh hoa lật
                    float2 e = float2(c.x * flip * ca - c.y * sa, c.x * flip * sa + c.y * ca) * s;
                    p += right * e.x + up * e.y;
                }
                o.positionCS = TransformWorldToHClip(p);
                half blink = 1.0 - _Size.z * (0.5 + 0.5 * sin(t * (1.6 + 4.0 * r.y) + r.z * 40.0));
                fade *= blink * ComputeFogIntensity(ComputeFogFactor(o.positionCS.z));
                if (fade < 0.004) o.positionCS = float4(0.0, 0.0, -10.0, 1.0);   // thẻ tắt hẳn: khỏi tốn điểm ảnh
                o.color = float4(lerp(_ColA.rgb, _ColB.rgb, r.x), fade);
                o.uv = c;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 q = i.uv;
                float r = length(q);
                half soft = saturate(1.0 - r), a = i.color.a;
                half3 col = i.color.rgb;
                if (_Shape < 0.5) return half4(col * ((soft * soft * 0.5 + smoothstep(0.42, 0.18, r)) * a), 0.0);
                if (_Shape < 1.5)
                {
                    half leaf = smoothstep(1.0, 0.86, length(float2(q.x * 1.55, q.y * (1.0 + 0.25 * q.y)))) * a;
                    return half4(col * (0.72 + 0.35 * q.y + 0.12 * step(abs(q.x), 0.05)) * leaf, leaf);
                }
                if (_Shape < 2.5)
                {
                    half snow = smoothstep(1.0, 0.35, r) * a;
                    return half4(col * snow, snow);
                }
                if (_Shape < 3.5)
                {
                    half line1 = saturate(1.0 - abs(q.x)) * saturate(1.0 - q.y * q.y) * a;
                    return half4(col * line1, line1 * 0.25);
                }
                if (_Shape < 4.5)
                {
                    half puff = soft * soft * 0.32 * a;
                    return half4(col * puff, puff);
                }
                half star = soft * soft * soft + 0.6 * saturate(1.0 - abs(q.x) * 8.0) * soft * soft + 0.6 * saturate(1.0 - abs(q.y) * 8.0) * soft * soft;
                return half4(col * (star * a), 0.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
