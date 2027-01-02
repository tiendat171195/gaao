using System;
using System.Collections.Generic;
using PawAI.Garden.Scenery;
using PawAI.Garden.View;
using UnityEngine;
using UnityEngine.Rendering;
using NVec3 = System.Numerics.Vector3;
using NVec4 = System.Numerics.Vector4;
using Object = UnityEngine.Object;

namespace PawAI.Battle.View
{
    /// <summary>Trời, đèn, sương của cảnh tháp ở 1 khung hình. Mọi màu là số tuyến tính (TowerArenaLook / SpireLook đã đổi sẵn), không phải mã sRGB.</summary>
    internal struct TowerAir
    {
        public NVec4 Sun, AmbSky, AmbSide, AmbGround, Fog, SkyTop, SkyLow, Cloud, GlowA, GlowB, Mist;

        /// <summary>Hướng tia nắng (từ đèn đi xuống).</summary>
        public NVec3 SunDir;

        /// <summary>x = độ cao bắt đầu mù, y = sâu thêm bao nhiêu mét thì mù kín, z = đậm tối đa.</summary>
        public NVec3 MistRange;

        public float Shadow, FogStart, FogEnd, Night, Wind;
    }

    /// <summary>
    /// Mượn đèn nắng, ánh sáng môi trường, sương, biến shader và máy quay của vườn cho cảnh tháp (bản đồ 3D, sân đấu), xong thì trả lại y nguyên.
    /// Vườn đang tạm dừng nhưng vài phần vẫn ghi biến gió / thời tiết mỗi khung hình → người dùng gọi <see cref="Apply"/> trong LateUpdate.
    /// </summary>
    internal sealed class TowerRig
    {
        private static readonly string[] Sky = { "_PawAISkyHorizon", "_PawAISkyTop", "_PawAISkyColor", "_PawAICloudTint", "_PawAIWind", "_PawAIWeather", "_PawAISeason", "_PawAICloudShadow", "_PawAIStars", "_PawAIMoon" };
        private static readonly string[] Own = { "_ArenaGlowA", "_ArenaGlowB", "_ArenaWave", "_ArenaWaveColor", "_ArenaMist", "_ArenaMistColor", "_ArenaSpot", "_ArenaSpotColor" };

        private readonly Camera _cam;
        private readonly Light _sun;
        private readonly Vector4[] _sky0 = new Vector4[Sky.Length];
        private readonly Vector3 _camPos;
        private readonly Quaternion _camRot, _sunRot;
        private readonly float _camFov, _camFar, _camNear, _sunPower, _sunShadow, _fogStart, _fogEnd, _night;
        private readonly Color _camBack, _sunColor, _ambSky, _ambSide, _ambGround, _fogColor;
        private readonly bool _fog;
        private readonly FogMode _fogMode;
        private readonly AmbientMode _ambMode;
        private bool _done;

        public Camera Cam => _cam;

        public TowerRig(Camera cam)
        {
            _cam = cam;
            foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) { _sun = l; break; }
            if (_cam != null)
            {
                _camPos = _cam.transform.position;
                _camRot = _cam.transform.rotation;
                _camFov = _cam.fieldOfView;
                _camFar = _cam.farClipPlane;
                _camNear = _cam.nearClipPlane;
                _camBack = _cam.backgroundColor;
            }
            if (_sun != null)
            {
                _sunRot = _sun.transform.rotation;
                _sunColor = _sun.color;
                _sunPower = _sun.intensity;
                _sunShadow = _sun.shadowStrength;
            }
            _ambMode = RenderSettings.ambientMode;
            _ambSky = RenderSettings.ambientSkyColor;
            _ambSide = RenderSettings.ambientEquatorColor;
            _ambGround = RenderSettings.ambientGroundColor;
            _fog = RenderSettings.fog;
            _fogMode = RenderSettings.fogMode;
            _fogColor = RenderSettings.fogColor;
            _fogStart = RenderSettings.fogStartDistance;
            _fogEnd = RenderSettings.fogEndDistance;
            for (int i = 0; i < Sky.Length; i++) _sky0[i] = Shader.GetGlobalVector(Sky[i]);
            _night = Shader.GetGlobalFloat("_PawAINight");
        }

        /// <summary>Đặt trời + đèn + sương của khung hình này. `flash` 0..1 = chớp loé (sét): nắng và môi trường sáng bừng.</summary>
        public void Apply(in TowerAir a, float flash = 0f)
        {
            if (_done) return;
            if (_sun != null)
            {
                float power = Mathf.Max(0.001f, Mathf.Max(a.Sun.X, Mathf.Max(a.Sun.Y, a.Sun.Z)));
                _sun.color = Srgb(a.Sun / power);
                _sun.intensity = power * (1f + 1.6f * flash);
                _sun.shadowStrength = a.Shadow;
                if (a.SunDir.LengthSquared() > 0.01f) _sun.transform.rotation = Quaternion.LookRotation(TowerMats.V(a.SunDir));
            }
            float lift = 1f + 0.8f * flash;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Srgb(a.AmbSky * lift);
            RenderSettings.ambientEquatorColor = Srgb(a.AmbSide * lift);
            RenderSettings.ambientGroundColor = Srgb(a.AmbGround * lift);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Srgb(a.Fog);
            RenderSettings.fogStartDistance = a.FogStart;
            RenderSettings.fogEndDistance = a.FogEnd;
            if (_cam != null) _cam.backgroundColor = Srgb(a.Fog);
            // số tuyến tính đặt thẳng bằng vector: không bị đổi hệ màu thêm lần nào
            Shader.SetGlobalVector("_PawAISkyHorizon", TowerMats.V(a.SkyLow));
            Shader.SetGlobalVector("_PawAISkyTop", TowerMats.V(a.SkyTop));
            Shader.SetGlobalVector("_PawAISkyColor", TowerMats.V(NVec4.Lerp(a.SkyLow, a.SkyTop, 0.5f)));
            Shader.SetGlobalVector("_PawAICloudTint", TowerMats.V(a.Cloud));
            Shader.SetGlobalVector("_PawAIWind", new Vector4(0.8f, 0f, 0.6f, a.Wind));
            Shader.SetGlobalVector("_PawAIWeather", new Vector4(0f, 0f, 0f, a.Wind * 0.4f));
            Shader.SetGlobalVector("_PawAISeason", Vector4.zero);   // tháp có trời riêng: không theo mùa, không tuyết
            Shader.SetGlobalVector("_PawAICloudShadow", new Vector4(0f, 0f, 0.02f, 0f));
            Shader.SetGlobalFloat("_PawAINight", a.Night);
            Shader.SetGlobalVector("_PawAIStars", Vector4.zero);   // cảnh tháp có sao, trăng riêng
            Shader.SetGlobalVector("_PawAIMoon", Vector4.zero);
            Shader.SetGlobalVector("_ArenaGlowA", TowerMats.V(a.GlowA));
            Shader.SetGlobalVector("_ArenaGlowB", TowerMats.V(a.GlowB));
            Shader.SetGlobalVector("_ArenaMist", new Vector4(a.MistRange.X, a.MistRange.Y, a.MistRange.Z, 0f));
            Shader.SetGlobalVector("_ArenaMistColor", TowerMats.V(a.Mist));
        }

        /// <summary>Vòng / dải sáng chạy qua mặt đá. `width` âm = dải leo dọc tháp, khi đó `radius` là độ cao.</summary>
        public static void Wave(Vector3 center, float radius, float strength, Color hdr, float width)
        {
            Shader.SetGlobalVector("_ArenaWave", new Vector4(center.x, center.z, radius, strength));
            Shader.SetGlobalVector("_ArenaWaveColor", new Vector4(hdr.r, hdr.g, hdr.b, width));
        }

        /// <summary>Đèn điểm rẻ rọi lên đá (bán kính 0 = tắt).</summary>
        public static void Spot(Vector3 at, float radius, Color hdr)
        {
            Shader.SetGlobalVector("_ArenaSpot", new Vector4(at.x, at.y, at.z, radius));
            Shader.SetGlobalVector("_ArenaSpotColor", new Vector4(hdr.r, hdr.g, hdr.b, 1f));
        }

        /// <summary>Trả đèn, trời, sương, máy quay về như lúc mượn (gọi nhiều lần cũng chỉ trả 1 lần).</summary>
        public void Restore()
        {
            if (_done) return;
            _done = true;
            if (_cam != null)
            {
                _cam.transform.SetPositionAndRotation(_camPos, _camRot);
                _cam.fieldOfView = _camFov;
                _cam.farClipPlane = _camFar;
                _cam.nearClipPlane = _camNear;
                _cam.backgroundColor = _camBack;
            }
            if (_sun != null)
            {
                _sun.transform.rotation = _sunRot;
                _sun.color = _sunColor;
                _sun.intensity = _sunPower;
                _sun.shadowStrength = _sunShadow;
            }
            RenderSettings.ambientMode = _ambMode;
            RenderSettings.ambientSkyColor = _ambSky;
            RenderSettings.ambientEquatorColor = _ambSide;
            RenderSettings.ambientGroundColor = _ambGround;
            RenderSettings.fog = _fog;
            RenderSettings.fogMode = _fogMode;
            RenderSettings.fogColor = _fogColor;
            RenderSettings.fogStartDistance = _fogStart;
            RenderSettings.fogEndDistance = _fogEnd;
            for (int i = 0; i < Sky.Length; i++) Shader.SetGlobalVector(Sky[i], _sky0[i]);
            Shader.SetGlobalFloat("_PawAINight", _night);
            foreach (string n in Own) Shader.SetGlobalVector(n, Vector4.zero);
        }

        /// <summary>Số tuyến tính → màu Unity (đèn, sương, môi trường nhận mã sRGB).</summary>
        private static Color Srgb(NVec4 c) => new Color(Mathf.Max(0f, c.X), Mathf.Max(0f, c.Y), Mathf.Max(0f, c.Z), 1f).gamma;
    }
}
