// Lông thật bay theo gió cho model thú (24/12): chồng nhiều lớp vỏ mỏng lên da, mỗi lớp chỉ giữ lại những chấm là "tiết diện" của sợi lông.
// Dùng kèm PawAI/ModelSkin trên cùng SkinnedMeshRenderer: thêm N vật liệu, mỗi cái 1 lớp (_Shell = 1/N .. 1) — da chỉ bọc xương 1 lần,
// các lớp vẽ lại cùng lưới đã bọc (Unity vẽ thêm subMesh cuối cho mỗi vật liệu dư). Số lớp theo máy + khoảng cách: Pet/View/FurShell.cs.
//   * TANGENT.xyz = chiều chải lông (bọc xương cùng da nên lông xuôi theo thân lúc bé cử động), TEXCOORD2.x = dài sợi (m) — Pet/Look/FurCoat.cs;
//   * gió: cùng _PawAIWind với cây cỏ, sóng gió chạy dọc thân; quán tính: _FurSway (chạy thì lông bạt ra sau, dừng thì đổ tới);
//   * KHÔNG LỖI XUYÊN DA: gió + quán tính + chiều chải chỉ lấy phần trượt trên mặt da và bị chặn (1,35 lần phần dựng đứng, ngọn sợi lúc gió to 1,7), nên sợi lông
//     luôn nghiêng tối đa ~60° khỏi pháp tuyến — không bao giờ cắm vào da, gió mạnh cỡ nào cũng vậy;
//   * vùng không phải lông (mắt, mũi, vây, sừng, giáp: _CoatMap.r = 0), quanh mắt, chỗ ướt thì không mọc / bết ngắn.
// Vẽ sau cảnh đặc (hàng đợi trong suốt đầu tiên) có ghi độ sâu: mép lông mềm, không cần khử răng cưa. Không đổ bóng riêng (da đã đổ).
Shader "PawAI/ModelFur"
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

        [Header(Fur shells)]
        [NoScaleOffset] _FurNoise ("Strands (r = height, g = clump)", 2D) = "gray" {}
        _Shell ("Shell 0..1", Range(0, 1)) = 0.5
        _FurLen ("Length scale", Float) = 1
        _FurTile ("Strand tiling per UV", Float) = 6
        _FurSway ("Sway (world)", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-490" }

        Pass
        {
            Name "Fur"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fog

            #define PAWAI_FUR 1
            #include "PawAIModelCoat.hlsl"

            float4 _PawAIWind;      // xyz hướng gió, w sức gió 0..1 (GardenScenery / WalkSkyView / TowerStage)
            float4 _PawAIWeather;   // w = gió giật

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 comb : TANGENT;
                float2 uv : TEXCOORD0;
                float2 fur : TEXCOORD2;
                float4 rest : TEXCOORD3;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half3 fogGrow : TEXCOORD3;   // x sương, y = chỗ này có lông 0..1, z = sóng gió đang lướt qua (−1 rạp xuống .. 1 xù lên)
                float4 rest : TEXCOORD4;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                float h = _Shell;
                float3 P = TransformObjectToWorld(v.positionOS.xyz);
                float3 N = TransformObjectToWorldNormal(v.normalOS);
                float3 C = mul((float3x3)unity_ObjectToWorld, v.comb.xyz);
                C -= N * dot(C, N);
                C *= length(v.comb.xyz) / max(length(C), 1e-4);

                // gió: sóng chạy dọc thân theo hướng gió + lăn tăn từng chòm
                // tính theo chỗ trên MÌNH BÉ, không theo chỗ trong thế giới: bé đi 1,25 m/s mà sóng đứng yên giữa trời thì mỗi sợi lông quét qua 3 - 8 sóng
                // mỗi giây, cả bộ lông run lên và nhấp nháy sáng tối (Dat 25/12). Lăn tăn theo dáng nghỉ (rest) nên chân vung cũng không làm nó chạy nhanh lên
                float3 windOS = mul((float3x3)unity_WorldToObject, _PawAIWind.xyz);
                float t = _Time.y, along = dot(v.rest.xyz, windOS / max(length(windOS), 1e-4));
                float wave = sin(along * 4.6 - t * 2.9), ripple = sin(dot(v.rest.xyz, float3(8.0, 11.0, 14.0)) - t * 4.3 + wave * 0.6);
                float power = _PawAIWind.w * (1.0 + 0.8 * saturate(_PawAIWeather.w));
                float3 lean = _PawAIWind.xyz * (power * (0.8 + 0.75 * wave + 0.22 * ripple));
                lean += float3(_PawAIWind.z, 0.0, -_PawAIWind.x) * (power * 0.3 * ripple);
                lean += _FurSway.xyz * (1.0 + 0.12 * ripple);

                // chỉ trượt trên mặt da, chặn độ nghiêng: xem đầu file
                lean -= N * dot(lean, N);
                // gió thổi ngược chiều chải thì lông xù dựng lên, xuôi chiều thì rạp sát: đầu sóng gió luôn có lông phồng
                float against = saturate(-dot(C, lean)), crest = power * saturate(0.55 * wave + 0.45 * ripple);
                float3 slide = C * (0.95 - 0.7 * saturate(against + 0.6 * crest)) + lean * (0.5 + 1.7 * h);
                float m = length(slide);
                slide *= min(1.0, (1.35 + 0.35 * h * saturate(power)) / max(m, 1e-4));
                float3 dir = normalize(N + slide * (0.45 + 0.55 * h));
                float len = v.fur.x * _FurLen * (1.0 + 0.42 * saturate(crest + 0.7 * against));
                P += dir * (len * h);

                o.positionCS = TransformWorldToHClip(P);
                o.positionWS = P;
                o.normalWS = normalize(N + dir * 0.35);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.rest = dot(v.rest, v.rest) > 1e-6 ? v.rest : float4(v.positionOS.xyz * 2.0, saturate(v.positionOS.y * 1.6 + 0.1));
                o.fogGrow = half3(ComputeFogFactor(o.positionCS.z), saturate(v.fur.x * 160.0 - 0.25), clamp(power * (0.8 * wave + 0.35 * ripple), -1.0, 1.0));   // sợi dưới ~2 mm: coi như không có
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half4 coat = SAMPLE_TEXTURE2D(_CoatMap, sampler_CoatMap, i.uv);
                half3 strand = SAMPLE_TEXTURE2D(_FurNoise, sampler_FurNoise, i.uv * _FurTile).rgb;
                half h = _Shell;
                // sợi cao thấp khác nhau, chụm thành chòm: càng lên cao càng thưa và mảnh
                half tall = strand.r * 0.78h + strand.g * 0.34h + 0.1h * saturate((half)_PawAIWind.w) * (1.0h - 0.6h * h);   // gió bạt các lớp ra xa nhau: thân sợi dày thêm cho khít, khỏi lộ chấm
                half a = saturate((tall - h * 0.86h) * (2.6h + 1.2h * h)) * (1.0h - 0.4h * h * h);
                a *= i.fogGrow.y * smoothstep(0.35h, 0.75h, coat.r);
                // nhìn sượt qua mép: các lớp tách ra thành vân sọc, nên lớp ngoài mờ dần ở đó, chỉ còn ngọn sợi cao lởm chởm
                float3 V = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half graze = FaceView(i.positionWS, normalize(i.normalWS), V);
                half close = _PawAICineKey.a;   // cận mặt (G72): các lớp tách xa nhau trên màn hình, mép phải tan nhanh hơn kẻo lộ răng cưa
                a *= lerp(1.0h, saturate(graze * (2.6h - 0.7h * close) + strand.r * 0.9h - 0.35h - 0.25h * close), h);
                if (_EyeLids.z > 0.01h)   // há miệng: lông mép không che lòng miệng
                {
                    half tongue;
                    a *= 1.0h - MouthGap(i.rest.xyz, tongue);
                }
                clip(a - 0.04h);

                half4 mark = SAMPLE_TEXTURE2D(_MarkMap, sampler_CoatMap, i.uv);
                float3 N = normalize(i.normalWS), R = i.rest.xyz;
                half height = (half)i.rest.w;
                half3 albedo = CoatColor(coat, mark, R, height, strand.b);
                half shade = max(1.0h + (coat.g * 2.0h - 1.0h) * _Depth * 0.8h, 0.05h);
                albedo = albedo * shade + saturate(shade - 1.0h) * 0.035h;
                if (_EyeOn > 0.5h)
                {
                    float4 e0 = EyeFrame(R, _EyePos0, _EyeUp0, _EyeNrm0), e1 = EyeFrame(R, _EyePos1, _EyeUp1, _EyeNrm1);
                    albedo = FaceMarks(albedo, dot(e0.xyz, e0.xyz) < dot(e1.xyz, e1.xyz) ? e0.xyz : e1.xyz, strand.b, 1.0h);
                }
                albedo *= _BaseColor.rgb;

                half mud = 0.0h, wet = 0.0h;
                if (_Dirt + _Wet + _RainWet > 0.003h)
                {
                    half blob = (half)PawFbm(R * 3.1), rain;
                    mud = PawMud(albedo, R, N, height, blob, strand.b);
                    wet = PawWetness(i.positionWS, N, height, blob, rain);
                    albedo = lerp(albedo, pow(max(albedo, half3(0.0, 0.0, 0.0)), half3(1.5, 1.5, 1.5)) * 0.8, wet);
                }

                // chân lông tối, ngọn sáng: khối lông có chiều sâu; mỗi sợi đậm nhạt khác nhau 1 chút
                // sóng gió: lông lật nghiêng nên bắt sáng khác, thấy rõ từng đợt chạy dọc thân (như gió lướt đồng cỏ)
                albedo *= lerp(0.7h, 1.13h, h) * (0.93h + 0.14h * strand.b) * (1.0h + 0.22h * i.fogGrow.z * h);

                Light light = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half atten = light.shadowAttenuation * light.distanceAttenuation;
                half wrap = saturate((dot(N, light.direction) + _Wrap) / (1.0 + _Wrap));
                half3 color = albedo * (light.color * (wrap * atten) + SampleSH(N));
                // nắng xuyên qua ngọn lông ở viền (ngược sáng thì viền lông rực lên)
                half fres = pow(1.0h - graze, 3.0h);
                half through = pow(saturate(dot(-V, light.direction)), 3.0) * h;
                color += fres * _FuzzScale * (1.0 - 0.8 * wet) * (1.0 - 0.7 * mud) * lerp(albedo, half3(1.0, 1.0, 1.0), 0.2)
                         * (SampleSH(N) * 0.8 + light.color * (atten * (0.35 + 1.4 * through)));
                color = CineLight(color, albedo, N, V);
                color = EvolveLight(color, height, N, V);
                color = MixFog(color, i.fogGrow.x);
                return half4(color, a);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
