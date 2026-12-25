using System.Collections.Generic;
using PawAI.Core;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using UnityEngine;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Đèn trời (26/12, Dat: "Thả đèn trời thì cho ghi điều ước"): giấy phồng lên, đèn sáng từ trong ra, lơ lửng ngang tầm mắt vài giây cho đọc điều ước,
    /// bay lên chậm rãi rồi hóa thành một ngôi sao. Mặt có chữ luôn quay về phía bạn. Đường bay + góc máy ở <see cref="SkyStage"/>.
    /// </summary>
    public sealed partial class ToyShowView
    {
        /// <summary>Đèn to gấp mấy lần model trên kệ (model cao 0,55 m; đèn thật cao hơn bé).</summary>
        private const float LanternScale = 1.75f;

        /// <summary>Mặt giấy viết được (m, trước khi phóng): bề ngang, bề cao, tâm cao hơn tâm đèn bao nhiêu.</summary>
        private const float PaperWide = 0.29f, PaperTall = 0.3f, PaperUp = 0.055f;

        /// <summary>Xoay vỏ đèn để mặt giấy phẳng nhất quay ra phía chữ (độ).</summary>
        private const float ShellTurn = 30f;

        private static readonly Color Ink = new Color(0.33f, 0.12f, 0.05f);

        private Transform _lantern, _paper, _flame;
        private readonly List<Material> _paperMats = new List<Material>();
        private readonly List<TextMesh> _words = new List<TextMesh>();
        private float _emberAcc;

        /// <summary>Vị trí đèn (tâm).</summary>
        public Vector3 LanternAt => _lantern != null ? _lantern.position : At;

        private void BuildLantern(string wish)
        {
            _lantern = Prim.Group(transform, "Lantern", V(SkyStage.Lantern(0f)));
            _paper = Prim.Group(_lantern, "Paper");
            Transform shell = Prim.Group(_paper, "Shell");
            shell.localRotation = Quaternion.Euler(0f, ShellTurn, 0f);
            if (PropModels.Mount(ShopCatalog.Of(_good).Slot, shell) is PropMount m)
            {
                _flame = m.Part("Flame");
                if (_flame == null)
                {
                    _flame = Prim.Group(_paper, "Flame");
                    _flame.localPosition = new Vector3(0f, m.Min.y + m.Height * 0.15f, 0f);
                }
                foreach (Renderer r in m.Model.GetComponentsInChildren<Renderer>(true))   // vật liệu riêng để thắp sáng, không đụng tới đèn trên kệ
                {
                    var own = new Material(r.sharedMaterial);
                    r.sharedMaterial = own;
                    _paperMats.Add(own);
                }
            }
            else   // chưa có model: lồng giấy cam (thân trụ, đỉnh tròn), vành tre dưới đáy, ngọn lửa sáng bên trong
            {
                Prim.Make(PrimitiveType.Cylinder, _paper, new Vector3(0f, 0.02f, 0f), new Vector3(0.34f, 0.2f, 0.34f), Prim.Hex("#F4A04A"), smoothness: 0.1f);
                Prim.Make(PrimitiveType.Sphere, _paper, new Vector3(0f, 0.2f, 0f), new Vector3(0.34f, 0.2f, 0.34f), Prim.Hex("#F6B160"), smoothness: 0.1f);
                Prim.Make(PrimitiveType.Cylinder, _paper, new Vector3(0f, -0.18f, 0f), new Vector3(0.3f, 0.008f, 0.3f), Prim.Hex("#8A6A3E"));
                _flame = Prim.Group(_paper, "Flame", new Vector3(0f, -0.12f, 0f));
            }
            Write(wish);
            _glow.range = 9f;
            _glowColor = new Color(1f, 0.66f, 0.32f);
        }

        /// <summary>Viết điều ước lên mặt giấy: mỗi dòng 1 TextMesh nằm phẳng ngay trước mặt đèn (đèn luôn quay mặt này về camera).</summary>
        private void Write(string wish)
        {
            List<string> lines = WishRules.Layout(WishRules.Clean(wish), PaperTall / PaperWide, out float size);
            float em = size * PaperWide, step = em * WishRules.LineHeight, y = PaperUp + (lines.Count - 1) * 0.5f * step;
            foreach (string line in lines)
            {
                TextMesh t = MemorialView.Text3D(_paper, new Vector3(0f, y, -0.205f), line, em, Ink, FontStyle.Normal);
                _words.Add(t);
                y -= step;
            }
        }

        private void TickLantern(float dt)
        {
            if (_lantern == null) return;
            Vector3 at = Stage(SkyStage.Lantern(_t));
            _lantern.position = at;
            LookAt = at;
            float puff = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_t / SkyStage.Inflate));
            float gone = Mathf.Clamp01((_t - (Seconds - 1.6f)) / 1.2f);   // cuối đường bay: thu lại thành 1 đốm sáng
            float s = LanternScale * (1f - gone * gone);
            _lantern.localScale = new Vector3(s * Mathf.Lerp(0.82f, 1f, puff), s * Mathf.Lerp(0.3f, 1f, puff), s * Mathf.Lerp(0.82f, 1f, puff));
            Camera cam = Camera.main;
            Vector3 look = cam != null ? at - cam.transform.position : _away;
            look.y = 0f;
            if (look.sqrMagnitude > 0.01f)   // mặt có chữ (−Z) quay về camera, đung đưa rất nhẹ
                _lantern.rotation = Quaternion.LookRotation(look.normalized, Vector3.up) * Quaternion.Euler(Mathf.Sin(_t * 1.1f) * 2.5f, Mathf.Sin(_t * 0.8f) * 5f, Mathf.Cos(_t * 0.9f) * 2.5f);
            float fly = Mathf.Clamp01((_t - SkyStage.Inflate - SkyStage.Hover) / 1f), night = puff * (0.94f + 0.06f * Mathf.Sin(_t * 9f) * Mathf.Sin(_t * 5.3f));
            foreach (Material m in _paperMats) DecorBuilder.LightLantern(m, m.color, night * 0.62f);
            Color ink = Ink;
            ink.a = Mathf.Clamp01((_t - 0.9f) / 0.9f) * (1f - gone);   // giấy phồng tới đâu chữ hiện tới đó
            foreach (TextMesh t in _words) t.color = ink;
            if (Bangs == 0 && fly > 0f)   // rời đất bay lên: bé ngước nhìn theo
            {
                Bangs = 1;
                LastBang = 0f;
                Sfx.Play(SoundId.Sparkle, 0.35f);
            }
            Vector3 fire = _flame != null ? _flame.position : at;
            _fx.Draw(new Glow { Pos = fire, Size = 0.34f * s, Color = new Color(3f, 1.9f, 0.7f) * (night * (1f - gone)), Shape = GlowShape.Dot });
            _fx.Draw(new Glow { Pos = at, Size = 2.1f * s, Color = new Color(1f, 0.46f, 0.14f) * (0.34f * night * (1f - gone * 0.5f)), Shape = GlowShape.Dot });   // quầng ấm quanh đèn
            _glow.transform.position = fire + Vector3.down * 0.35f;
            _glowPower = 2.4f * night * (1f - gone);
            for (int n = Rate(ref _emberAcc, 5f * fly * (1f - gone), dt); n > 0; n--)   // tàn lửa li ti rơi lại phía sau
                _fx.Emit(new Glow
                {
                    Pos = fire + Random.insideUnitSphere * 0.1f, Vel = new Vector3(Random.Range(-0.12f, 0.12f), -0.25f, Random.Range(-0.12f, 0.12f)), Color = new Color(2.8f, 1.5f, 0.4f), EndColor = new Color(1.4f, 0.4f, 0.1f),
                    Size = 0.05f, EndSize = 0.02f, Life = Random.Range(1f, 1.8f), Drag = 0.4f, Shape = GlowShape.Dot,
                });
            float star = Mathf.Clamp01((_t - (Seconds - 0.9f)) / 0.5f);
            if (star > 0f)   // đèn hóa thành ngôi sao: lóe to rồi dịu dần
            {
                float after = Mathf.Clamp01((_t - Seconds) / 2.2f), big = Mathf.Lerp(0.75f, 0.32f, after) * star;
                _fx.Draw(new Glow { Pos = at, Size = 2.2f * big, Color = new Color(3f, 2.6f, 1.8f, 1f - after), Shape = GlowShape.Star, Angle = _t * 12f });
                _fx.Draw(new Glow { Pos = at, Size = 0.8f * big, Color = new Color(3f, 2.8f, 2.4f, 1f - after), Shape = GlowShape.Dot });
                if (Bangs == 1)
                {
                    Bangs = 2;
                    Sfx.Play(SoundId.Star, 0.4f);
                }
            }
        }

        private void OnDestroy()
        {
            foreach (Material m in _paperMats)
                if (m != null) Destroy(m);
        }
    }
}
