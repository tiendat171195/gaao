// Mặt đất vườn / đường dạo / bãi săn (TerrainMesher.Shade; làm lại 22/12 cho giống thật).
// 4 ảnh vân dựng từ khối thật bằng Blender (Tools/Blender/garden_textures.py): cỏ, đất, sỏi, đá — màu thật, alpha = độ cao.
// Đỉnh: COLOR.rgb = màu cỏ, A = bóng râm sát vật; UV0 = (đất, đá); UV1 = (sỏi, độ sâu dưới nước, giọng đất −1 bùn .. +1 cát, mảng lớn).
// Các lớp trộn theo độ cao: chỗ giao nhau ngọn cỏ trùm lên đất, viên sỏi nhô khỏi cát — không còn mép loang mờ.
// Sân 1vs1 (DuelCourt, 23/12): độ sâu ÂM (0..−1) = đèn lồng hắt xuống đất, nhân màu nguồn sáng A của sân; sóng sáng + đèn rọi của trận
// (PawAIArena.hlsl) chạy được trên đất. Ngoài trận các biến đó bằng 0 nên vườn không đổi.
// Dưới nước: tối + ngả xanh ngọc theo độ sâu, vân nắng (caustics) trôi chậm trên đáy sỏi; sát mép nước ướt sẫm + bóng.
Shader "PawAI/Terrain"
{
    Properties
    {
        _GrassTex ("Grass (rgb, a = height)", 2D) = "gray" {}
        _DirtTex ("Dirt (rgb, a = height)", 2D) = "gray" {}
        _PebbleTex ("Pebbles (rgb, a = height)", 2D) = "gray" {}
        _RockTex ("Rock (rgb, a = height)", 2D) = "gray" {}
        _CausticTex ("Caustics (R, linear)", 2D) = "black" {}
        _GrassMean ("Grass mean colour (linear)", Vector) = (0.0795, 0.17, 0.023, 0)
        _Tiling ("1 / tile size: grass, dirt, pebble, rock", Vector) = (0.4167, 0.4167, 0.5, 0.3333)
        _SandTint ("Dirt -> dry sand (multiply)", Vector) = (1.75, 2.2, 2.45, 0)
        _MudTint ("Dirt -> pond mud (multiply)", Vector) = (0.3, 0.38, 0.42, 0)
        _DeepTint ("Deep water (multiply)", Vector) = (0.16, 0.44, 0.34, 0)
        _Relief ("Relief (dirt, pebble, rock, grass)", Vector) = (1.1, 1.5, 1.6, 0.5)
        _Blend ("Height blend width", Range(0.02, 0.6)) = 0.16
        _Caustics ("Underwater caustics", Range(0, 3)) = 1.5
        _Soak ("Watered soil (farm beds)", Range(0, 1)) = 0
        _Grain ("Soil grain, higher = finer (farm beds)", Range(1, 4)) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "PawAIScenery.hlsl"
        #include "PawAIArena.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _GrassTex_ST;
            float4 _GrassMean;
            float4 _Tiling;
            float4 _SandTint;
            float4 _MudTint;
            float4 _DeepTint;
            float4 _Relief;
            half _Blend;
            half _Caustics;
            half _Soak;
            half _Grain;
        CBUFFER_END

        TEXTURE2D(_GrassTex);
        SAMPLER(sampler_GrassTex);
        TEXTURE2D(_DirtTex);
        SAMPLER(sampler_DirtTex);
        TEXTURE2D(_PebbleTex);
        SAMPLER(sampler_PebbleTex);
        TEXTURE2D(_RockTex);
        SAMPLER(sampler_RockTex);
        TEXTURE2D(_CausticTex);
        SAMPLER(sampler_CausticTex);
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
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _FORWARD_PLUS _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                float2 uv0 : TEXCOORD0;
                float4 uv1 : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                half4 color : COLOR;
                float4 mix : TEXCOORD2;    // đất, đá, sỏi, độ sâu dưới nước
                float3 more : TEXCOORD3;   // giọng đất, mảng lớn, sương
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.color = v.color;
                o.mix = float4(v.uv0, v.uv1.xy);
                o.more = float3(v.uv1.zw, ComputeFogFactor(p.positionCS.z));
                return o;
            }

            // 1 lớp vân: màu + độ cao, thêm khối nổi theo hướng nắng (so độ cao với điểm nhích về phía nắng). Lấy mẫu có đạo hàm sẵn vì nằm trong nhánh.
            #define PAWAI_LAYER(tex, uvw, relief, col, hgt) \
            { \
                float2 uvL = uvw; \
                float2 dx = ddxs * tile, dy = ddys * tile; \
                half4 s0 = SAMPLE_TEXTURE2D_GRAD(tex, sampler##tex, uvL, dx, dy); \
                half s1 = SAMPLE_TEXTURE2D_GRAD(tex, sampler##tex, uvL + sun * (0.011 * tile), dx, dy).a; \
                col = s0.rgb * clamp(1.0 + (s0.a - s1) * relief, 0.45, 1.6); \
                hgt = s0.a; \
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 xz = i.positionWS.xz;
                float2 ddxs = ddx(xz), ddys = ddy(xz);
                float3 toSun = GetMainLight().direction;
                float2 sun = toSun.xz * rsqrt(max(1e-4, dot(toSun.xz, toSun.xz)));

                // trọng số: phần không phải đất / đá / sỏi là cỏ
                half4 w = saturate(half4(1.0 - i.mix.x - i.mix.y - i.mix.z, i.mix.x, i.mix.z, i.mix.y));   // cỏ, đất, sỏi, đá
                half4 h = half4(0.0, 0.0, 0.0, 0.0);
                half3 cg = half3(0.0, 0.0, 0.0), cd = cg, cp = cg, cr = cg;
                float tile;

                // cỏ: 2 lần lấy mẫu xoay lệch nhau, chỗ này dùng bản này chỗ kia dùng bản kia → không thấy ô lặp
                if (w.x > 0.004)
                {
                    tile = _Tiling.x;
                    float2 uvA = xz * tile;
                    float2 uvB = float2(xz.x * 0.809 - xz.y * 0.588, xz.x * 0.588 + xz.y * 0.809) * (tile * 0.83) + float2(0.31, 0.67);
                    half4 a = SAMPLE_TEXTURE2D_GRAD(_GrassTex, sampler_GrassTex, uvA, ddxs * tile, ddys * tile);
                    half4 b = SAMPLE_TEXTURE2D_GRAD(_GrassTex, sampler_GrassTex, uvB, ddxs * (tile * 0.83), ddys * (tile * 0.83));
                    half m = smoothstep(0.4, 0.6, i.more.y + (b.a - a.a) * 0.35);
                    half4 g = lerp(a, b, m);
                    cg = g.rgb * (i.color.rgb / _GrassMean.rgb);
                    // đám cỏ dày / mỏng cỡ 0,3–3 m (kênh B ảnh mây): nhìn từ trên cao đồng cỏ lốm đốm đậm nhạt như thật, không phẳng như tấm nỉ
                    if (_PawAICloudShadow.z > 0.0)
                    {
                        half clump = SAMPLE_TEXTURE2D_GRAD(_PawAICloudTex, sampler_PawAICloudTex, xz * 0.0455, ddxs * 0.0455, ddys * 0.0455).b;
                        cg *= lerp(half3(0.72, 0.8, 0.7), half3(1.28, 1.18, 1.22), clump);
                    }
                    h.x = g.a;
                    // mùa xuân: cỏ non + hoa dại li ti rải thành đám (trắng, hồng, vàng), xa quá thì nhạt dần thay vì lấm tấm
                    half spring = saturate(_PawAISeason.x);
                    if (spring > 0.01)
                    {
                        cg = PawAIFresh(cg);
                        float2 q = xz * 8.5, c = floor(q), r = PawAIHash2(c + 17.0);
                        float d = length(q - c - 0.24 - r * 0.52), px = max(length(ddxs), length(ddys)) * 8.5;
                        half patchy = smoothstep(0.42, 0.72, PawAINoise(xz * 0.33 + 5.0));
                        half pick = step(0.86 - 0.42 * patchy, PawAIHash2(c + 91.0).y);
                        half dot3 = pick * smoothstep(0.17 + px, 0.11 - px * 0.5, d) * saturate(1.4 - px * 2.2);
                        half3 petal = r.x < 0.45 ? half3(0.86, 0.84, 0.78) : r.x < 0.75 ? half3(0.84, 0.42, 0.56) : half3(0.86, 0.66, 0.12);
                        cg = lerp(cg, lerp(half3(0.8, 0.55, 0.08), petal, smoothstep(0.02, 0.06, d)), dot3 * spring);
                    }
                }
                if (w.y > 0.004)
                {
                    tile = _Tiling.y * _Grain;
                    PAWAI_LAYER(_DirtTex, xz * tile, _Relief.x * _Grain, cd, h.y)
                    cd *= lerp(half3(1.0, 1.0, 1.0), half3(0.6, 0.47, 0.37), saturate((h.y - 0.4) * 4.0) * saturate(_Grain - 1.0));   // đất xới: viên sỏi thành cục đất nâu
                    half tone = i.more.x;
                    cd *= lerp(half3(1.0, 1.0, 1.0), tone > 0.0 ? _SandTint.rgb : _MudTint.rgb, saturate(abs(tone)));
                }
                if (w.z > 0.004)
                {
                    tile = _Tiling.z;
                    PAWAI_LAYER(_PebbleTex, xz * tile, _Relief.y, cp, h.z)
                }
                if (w.w > 0.004)
                {
                    tile = _Tiling.w;
                    PAWAI_LAYER(_RockTex, xz * tile, _Relief.z, cr, h.w)
                }

                // trộn theo độ cao: lớp nào nhô cao hơn ở điểm này thì lộ ra
                half4 t = w + h * saturate(w * 6.0) * 0.75;
                half top = max(max(t.x, t.y), max(t.z, t.w)) - _Blend;
                half4 k = max(t - top, 0.0) * step(0.004, w);
                k /= max(dot(k, half4(1.0, 1.0, 1.0, 1.0)), 1e-3);
                half3 albedo = cg * k.x + cd * k.y + cp * k.z + cr * k.w;
                albedo *= 1.0 - i.color.a;

                half depth = i.mix.w;
                // ướt sẫm quanh mép nước (sỏi, cát, đất; cỏ thì không)
                half shore = 0.0;
                if (_PawAIWater.w > 0.0)
                    shore = saturate(1.0 - (i.positionWS.y - _PawAIWater.x) / 0.1) * step(distance(xz, _PawAIWater.yz), _PawAIWater.w * 1.6);
                half under = saturate(depth * 28.0);   // ngập dần từ mép nước: bật tắt theo depth > 0 thì mép bám theo ô lưới thành răng cưa
                // luống vừa tưới (_Soak): chỗ trũng đọng nước sẫm trước, hạt đất nhô lên khô hơn chút
                half soak = _Soak * k.y * saturate(1.25 - 0.5 * h.y);
                albedo *= 1.0 - max(0.42 * max(shore, under), 0.56 * soak) * (1.0 - k.x);
                if (depth > 0.001)
                {
                    // nước hấp thụ dần theo độ sâu: đỏ mất trước, còn lại xanh ngọc
                    albedo *= lerp(half3(1.0, 1.0, 1.0), _DeepTint.rgb, smoothstep(0.0, 0.8, depth));
                    // vân nắng dưới đáy: 2 lớp trôi lệch hướng, chỗ 2 sợi sáng gặp nhau thì rực lên (_CausticTex: garden_textures.py)
                    float time = _Time.y;
                    // mặt nước gợn làm lưới nắng lượn cong, không còn đoạn thẳng
                    float2 bend = float2(sin(xz.y * 5.3 + time * 0.8) + 0.6 * sin(xz.y * 11.0 - xz.x * 4.0 - time * 1.1), cos(xz.x * 5.9 - time * 0.7) + 0.6 * cos(xz.x * 12.0 + xz.y * 3.0 + time)) * 0.022;
                    float2 q1 = (xz + bend) * 0.62 + float2(time * 0.021, time * 0.012), q2 = float2(xz.y - bend.x, bend.y - xz.x) * 0.79 + float2(-time * 0.016, time * 0.019);
                    half c1 = SAMPLE_TEXTURE2D_GRAD(_CausticTex, sampler_CausticTex, q1, ddxs * 0.62, ddys * 0.62).r;
                    half c2 = SAMPLE_TEXTURE2D_GRAD(_CausticTex, sampler_CausticTex, q2, float2(ddxs.y, -ddxs.x) * 0.79, float2(ddys.y, -ddys.x) * 0.79).r;
                    half caustic = (c1 + c2) * 0.24 + min(c1, c2) * 1.7;
                    albedo *= lerp(1.0, 0.86 + caustic * _Caustics * smoothstep(0.0, 0.06, depth) * (1.0 - smoothstep(0.15, 0.8, depth)), under);
                }
                float3 N = normalize(i.normalWS);
                half wetGloss = max(shore * (1.0 - under), soak * 0.4 * smoothstep(0.33, 0.2, h.y)) * (1.0 - k.x) * 0.6;   // đất tưới: chỉ khe trũng loáng nước
                PawAISnow(albedo, wetGloss, i.positionWS, N, (1.0 - saturate(depth * 40.0)) * lerp(0.62 - 0.22 * h.y, 1.0, saturate(k.x + k.w * 0.6)) * (1.0 - _Soak * 0.5));
                half3 color = PawAILight(albedo, i.positionWS, N, i.positionCS, 0.25, wetGloss, 0.0);
                color += albedo * _ArenaGlowA.rgb * saturate(-i.mix.w);
                color += ArenaSpot(i.positionWS, N, albedo) + ArenaWave(i.positionWS, albedo);
                color = MixFog(color, i.more.z);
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
    }
    FallBack Off
}
