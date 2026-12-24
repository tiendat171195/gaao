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

            // 1 mắt trong toạ độ nghỉ: trả màu (rgb) + độ phủ (a); `shine` = đốm sáng; `cheek` = toạ độ quanh mắt cho má hồng / vệt chiến binh
            half4 PaintEye(float3 R, float4 pos, float4 up, float4 nrm, half3 iris, out half shine, out half glow, out float3 cheek)
            {
                float4 fr = EyeFrame(R, pos, up, nrm);
                float x = fr.x, s = fr.y, z = fr.z, r = fr.w, ar = nrm.w;              // x > 0 = phía ngoài (thái dương)
                cheek = fr.xyz;
                shine = 0.0h;
                glow = 0.0h;
                if (abs(z) > 1.7 || abs(x) > 2.2 || abs(s) > 2.0) return half4(0.0, 0.0, 0.0, 0.0);

                float bow = saturate(1.0 - x * x), t = s - _EyeShape.z * x;            // nghiêng: khoé ngoài hất lên
                float top = ar * _EyeShape.x * pow(bow, 0.52) * (1.0 - _EyeShape.w * saturate(0.62 - 0.62 * x));   // mày cau: mí trên sụp phía trong
                float bot = -ar * _EyeShape.y * pow(bow, 0.62);
                float meet = ar * (-0.12 - 0.34 * bow);                                // nhắm: 2 mí gặp nhau thành đường cong
                float close = saturate(_Close);
                top = lerp(top, meet, close);
                bot = lerp(bot, meet, close);
                float open = min(top - t, t - bot) - max(abs(x) - 0.96, 0.0) * 1.6;
                float aa = max(fwidth(open), 1e-4);
                half inside = (half)smoothstep(-aa, aa, open) * (half)step(0.001, top - bot);
                float w = _EyeLook.z * lerp(0.5, 1.0, smoothstep(-0.1, 0.35, t / ar)) * lerp(0.8, 1.35, saturate(x * 0.5 + 0.5));
                half liner = (half)smoothstep(-w - aa, -w + aa, open);

                float ir = ar * _EyeLook.y;
                float2 q = float2(x - 0.02, s - ar * 0.04) / ir;
                float rad = length(q);
                float ray = PawNoise3(float3(normalize(q + 1e-4) * 7.0, rad * 1.5));
                half3 c = iris * (0.62h + 0.5h * (half)ray);
                c = lerp(c, iris * 1.9h + 0.03h, (half)(saturate(0.25 - q.y * 0.95) * smoothstep(0.98, 0.5, rad)) * 0.75h);   // nửa dưới mống mắt sáng trong
                c = lerp(c, iris * 0.16h, (half)smoothstep(0.76, 1.0, rad));
                c = lerp(c, iris * 0.05h + 0.004h, (half)smoothstep(0.98, 1.03, rad));
                float pw = max(_EyeLook.x, 0.05);
                float pup = length(q / float2(pw, lerp(0.8, pw, saturate(pw * 1.5))));
                half pupil = (half)smoothstep(1.0 + aa * 3.0, 1.0 - aa * 3.0 - 0.04, pup);
                c = lerp(c, half3(0.006, 0.005, 0.008), pupil);
                c *= 1.0h - 0.62h * (half)smoothstep(0.42 * ar, 0.0, top - t);         // bóng mí trên
                glow = inside * (1.0h - pupil) * (half)smoothstep(1.05, 0.6, rad);

                float2 h = float2(r, s) / ir;                                         // đốm sáng: cùng phía ở cả 2 mắt
                float big = length((h - float2(-0.3, 0.36)) / float2(0.25, 0.3)), small = length((h - float2(0.32, -0.36)) / 0.13);
                shine = inside * (half)max(smoothstep(1.0, 0.8, big / max(_EyeLook.w, 0.01)), 0.65 * smoothstep(1.0, 0.7, small / max(_EyeLook.w, 0.01)));
                c = lerp(half3(0.012, 0.009, 0.01), c, inside);
                return half4(c, max(inside, liner));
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
                half4 eye = half4(0.0, 0.0, 0.0, 0.0);
                half shine = 0.0h, eyeGlow = 0.0h, noseWet = 0.0h;
                if (_EyeOn > 0.5h)
                {
                    half s0, s1, g0, g1;
                    float3 c0, c1;
                    half4 e0 = PaintEye(R, _EyePos0, _EyeUp0, _EyeNrm0, _Iris0.rgb, s0, g0, c0);
                    half4 e1 = PaintEye(R, _EyePos1, _EyeUp1, _EyeNrm1, _Iris1.rgb, s1, g1, c1);
                    bool second = e1.a > e0.a;
                    eye = second ? e1 : e0;
                    shine = max(s0, s1);
                    eyeGlow = max(g0, g1);
                    albedo = FaceMarks(albedo, dot(c0, c0) < dot(c1, c1) ? c0 : c1, fine, furMask);
                    albedo = lerp(albedo, eye.rgb, eye.a);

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
                        shine += n * 0.3h * (half)smoothstep(0.34, 0.1, length((q - float2(-0.28, 0.3)) * float2(0.8, 1.6)));
                        noseWet = n;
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

                float3 V = GetWorldSpaceNormalizeViewDir(i.positionWS);
                Light light = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half atten = light.shadowAttenuation * light.distanceAttenuation;
                half ndl = dot(N, light.direction);
                half wrap = saturate((ndl + _Wrap) / (1.0 + _Wrap));
                half3 diffuse = albedo * light.color * (wrap * atten);
                half3 ambient = albedo * SampleSH(N);

                half fres = pow(1.0 - saturate(dot(N, V)), 3.0);
                half3 fuzz = fres * _FuzzScale * (1.0 - 0.8 * wet) * (1.0 - 0.7 * mud) * (1.0 - eye.a) * lerp(albedo, half3(1.0, 1.0, 1.0), _HasCoat > 0.5h ? 0.2 : 0.45)
                             * (SampleSH(N) * 0.8 + light.color * (0.35 * atten));

                half3 H = SafeNormalize(light.direction + V);
                half nh = saturate(dot(N, H));
                half spec = pow(nh, 60.0) * (0.06 * (1.0 - mud) + wet * (0.35 + 0.3 * (1.0 - groove))) * atten;
                spec += pow(nh, 18.0) * drop * 2.2 * atten;                                   // giọt nước lóe sáng
                half3 dropGlint = drop * (SampleSH(reflect(-V, N)) * 0.6 + 0.08);           // giọt phản chiếu trời

                // phát sáng: vùng rực + sáng của texture (vằn than hồng, chóp sừng lửa), nhấp nháy nhẹ
                half glowMask = smoothstep(0.55h, 0.8h, sat) * smoothstep(0.45h, 0.75h, mx) * (1.0h - eye.a) * (_HasCoat > 0.5h ? 1.0h - furMask : 1.0h);
                half pulse = 1.0 + 0.25 * sin(_Time.y * 4.0 + i.positionWS.y * 9.0);
                half3 glow = tex * glowMask * _GlowFromTex * pulse;

                // mắt: giác mạc ướt — bóng gắt theo nắng, đốm sáng vẽ sẵn, mống mắt sáng nhẹ để đọc được trong bóng râm
                half3 lamp = light.color * (0.35h + 0.65h * atten) + SampleSH(N);
                glow += shine * lamp * 0.85h + noseWet * pow(nh, 40.0) * atten * light.color * 0.12h;
                glow += eye.a * (pow(nh, 220.0) * atten * light.color * 0.12h + eye.rgb * eyeGlow * (0.22h + _EyeGlow));

                half3 color = diffuse + ambient + fuzz + spec * light.color + dropGlint + glow;
                color = lerp(color, half3(2.4h, 2.35h, 2.2h), _Flash);   // lễ tiến hóa: bé trắng sáng rực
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
