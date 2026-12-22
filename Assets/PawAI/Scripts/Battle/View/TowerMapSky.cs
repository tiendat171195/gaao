using PawAI.Core.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Battle.View
{
    /// <summary>
    /// Trời sau cột tháp: 2 màu chuyển, trăng (hoặc mặt trời) to ngay sau tháp, sao, mây trôi, 2 lớp bóng cảnh nền trôi chậm theo cuộn, hạt sáng bay lên.
    /// Đổi khối thì màu và bóng cảnh nền chuyển dần. Nằm trong canvas con riêng: bay mỗi frame không bắt cột tháp ghép lại lưới.
    /// </summary>
    public sealed partial class TowerMap
    {
        private const int MoteCount = 12, StarCount = 22;
        private const float FarY = 900f, NearY = 690f;

        /// <summary>1 lớp bóng cảnh nền: hình + mảng đặc phía dưới. Giữ 2 bản để bản cũ mờ dần khi đổi khối.</summary>
        private sealed class SkyLayer
        {
            private readonly RectTransform _root;
            private readonly Image[] _shape = new Image[2], _ground = new Image[2];
            private readonly Vector2 _home;
            private Color _to;

            public SkyLayer(RectTransform sky, string name, Vector2 home, float w, bool flip)
            {
                _home = home;
                _root = Ui.Node(sky, name);
                float h = w * 176f / 384f;
                Ui.Place(_root, new Vector2(0.5f, 0f), home, new Vector2(w, h));
                if (flip) _root.localScale = new Vector3(-1f, 1f, 1f);
                for (int i = 1; i >= 0; i--)
                {
                    _shape[i] = Ui.Img(_root, null, Color.clear, "Shape" + i);
                    Ui.Stretch(_shape[i].rectTransform);
                    _ground[i] = Ui.Img(_root, null, Color.clear, "Ground" + i);
                    Ui.Place(_ground[i].rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, -499f), new Vector2(w, 1002f));
                }
            }

            public void To(Sprite shape, Color color)
            {
                _shape[1].sprite = _shape[0].sprite;
                Paint(1, _shape[0].color);
                _shape[0].sprite = shape;
                Paint(0, new Color(color.r, color.g, color.b, 0f));
                _to = color;
            }

            public void Blend(float k)
            {
                Paint(0, Color.Lerp(_shape[0].color, _to, k));
                Color old = _shape[1].color;
                Paint(1, new Color(old.r, old.g, old.b, k >= 1f ? 0f : old.a * (1f - k)));
                bool on = k < 1f && _shape[1].sprite != null;
                if (_shape[1].gameObject.activeSelf == on) return;
                _shape[1].gameObject.SetActive(on);
                _ground[1].gameObject.SetActive(on);
            }

            public void Shift(float y) => _root.anchoredPosition = new Vector2(_home.x, _home.y + y);

            private void Paint(int i, Color c)
            {
                _shape[i].color = c;
                _ground[i].color = c;
            }
        }

        private Image _skyLow, _skyTop, _moon, _moonGlow, _mist;
        private SkyLayer _far, _near;
        private Image[] _stars, _clouds;
        private RectTransform[] _motes;
        private Image[] _moteImg;
        private Color _lowTo, _topTo, _glowTo;
        private float _starTo, _skyT = 1f, _moteT;

        private void BuildSky()
        {
            RectTransform sky = Ui.Node(_canvas.transform, "Sky");
            Ui.Stretch(sky);
            sky.SetAsFirstSibling();
            sky.gameObject.AddComponent<Canvas>();
            _skyLow = Ui.Img(sky, null, Color.black, "Low");
            Ui.Stretch(_skyLow.rectTransform);
            _skyTop = Ui.Img(sky, TowerArt.FadeDown(), Color.black, "Top");
            Ui.Stretch(_skyTop.rectTransform, 0f, ViewH * 0.24f, 0f, 0f);
            _stars = new Image[StarCount];
            for (int i = 0; i < StarCount; i++)
            {
                float rx = Mathf.Repeat(i * 0.6180f + 0.13f, 1f), ry = Mathf.Repeat(i * 0.3819f + 0.07f, 1f), s = 4f + 5f * Mathf.Repeat(i * 0.271f, 1f);
                _stars[i] = Ui.Img(sky, UiSprites.Dot(), Color.clear, "Star");
                Ui.Place(_stars[i].rectTransform, new Vector2(rx, 0.45f + 0.55f * ry), Vector2.zero, new Vector2(s, s));
            }
            var mid = new Vector2(0.5f, 0.5f);
            _moonGlow = Ui.Img(sky, UiSprites.SoftGlow(), Color.clear, "MoonGlow");
            Ui.Place(_moonGlow.rectTransform, mid, new Vector2(TowerX, 200f), new Vector2(1900f, 1900f));
            _moon = Ui.Img(sky, TowerArt.Moon(), Color.clear, "Moon");
            Ui.Place(_moon.rectTransform, mid, new Vector2(TowerX, 200f), new Vector2(930f, 930f));
            float wide = Mathf.Max(1240f, ViewW + 200f);
            _far = new SkyLayer(sky, "Far", new Vector2(60f, FarY), wide, false);
            _mist = Ui.Img(sky, UiSprites.SoftGlow(), Color.clear, "Mist");
            Ui.Place(_mist.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 760f), new Vector2(wide * 1.5f, 620f));
            _clouds = new Image[3];
            for (int i = 0; i < _clouds.Length; i++)
            {
                _clouds[i] = Ui.Img(sky, TowerArt.Cloud(), Color.clear, "Cloud");
                float s = 1f + 0.35f * i;
                Ui.Place(_clouds[i].rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(430f * s, 150f * s));
            }
            _near = new SkyLayer(sky, "Near", new Vector2(-110f, NearY), wide * 1.2f, true);   // cùng 1 hình với lớp xa, lật ngang + to hơn cho khác nhau
            _motes = new RectTransform[MoteCount];
            _moteImg = new Image[MoteCount];
            for (int i = 0; i < MoteCount; i++)
            {
                _moteImg[i] = Ui.Img(sky, UiSprites.SoftGlow(), Color.clear, "Mote");
                _motes[i] = _moteImg[i].rectTransform;
                float s = 16f + 18f * Mathf.Repeat(i * 0.37f, 1f);
                Ui.Place(_motes[i], Vector2.zero, Vector2.zero, new Vector2(s, s));
            }
        }

        /// <summary>Chuyển trời sang khối `block` (instant = đặt thẳng).</summary>
        private void PaintSky(int block, bool instant)
        {
            TowerLook l = TowerLooks.Of(block);
            _lowTo = Prim.Hex(l.SkyLow);
            _topTo = Prim.Hex(l.SkyTop);
            _glowTo = Prim.Hex(l.Glow);
            _starTo = l.Day ? 0.1f : 0.8f;
            _far.To(TowerArt.Skyline(block), Prim.Hex(l.Far));
            _near.To(TowerArt.Skyline(block), Prim.Hex(l.Near));
            _skyT = instant ? 1f : 0f;
            if (instant) Blend(1f);
        }

        private void Blend(float k)
        {
            _skyLow.color = Color.Lerp(_skyLow.color, _lowTo, k);
            _skyTop.color = Color.Lerp(_skyTop.color, _topTo, k);
            _mist.color = Color.Lerp(_mist.color, Alpha(_lowTo, 0.55f), k);
            _moon.color = Color.Lerp(_moon.color, Alpha(Color.Lerp(_lowTo, Color.Lerp(_glowTo, Color.white, 0.4f), 0.62f), 0.62f), k);
            _moonGlow.color = Color.Lerp(_moonGlow.color, Alpha(_glowTo, 0.26f), k);
            foreach (Image c in _clouds) c.color = Color.Lerp(c.color, Alpha(Color.Lerp(_lowTo, Color.white, 0.25f), 0.3f), k);
            _far.Blend(k);
            _near.Blend(k);
            for (int i = 0; i < _stars.Length; i++)
                _stars[i].color = Color.Lerp(_stars[i].color, new Color(1f, 1f, 1f, _starTo * (0.45f + 0.55f * Mathf.Repeat(i * 0.53f, 1f))), k);
        }

        private void TickSky(float dt)
        {
            if (_skyT < 1f)
            {
                _skyT = Mathf.Min(1f, _skyT + dt * 1.8f);
                Blend(_skyT >= 1f ? 1f : 1f - Mathf.Exp(-dt * 7f));
            }
            // cảnh nền trôi chậm hơn tháp: xa ít, gần nhiều
            int b = Mathf.Max(0, _seenBlock);
            float t = Mathf.Clamp01((Scroll + FocusFromBottom - _layout.BlockY(b)) / Mathf.Max(1f, _layout.BlockH(b))) - 0.5f;
            _far.Shift(-t * 90f);
            _near.Shift(-t * 190f);
            _moon.rectTransform.anchoredPosition = _moonGlow.rectTransform.anchoredPosition = new Vector2(TowerX, 200f - t * 50f);
            // mây trôi ngang + hạt sáng bay lên, đung đưa
            _moteT += dt;
            float h = ViewH, w = ViewW + 700f;
            for (int i = 0; i < _clouds.Length; i++)
                _clouds[i].rectTransform.anchoredPosition = new Vector2(Mathf.Repeat(i * 0.43f * w + _moteT * (13f + 6f * i), w) - w * 0.5f, 420f - i * 230f - t * (60f + 40f * i));
            for (int i = 0; i < _motes.Length; i++)
            {
                float speed = 26f + 30f * Mathf.Repeat(i * 0.71f, 1f), y = Mathf.Repeat(i * 0.377f * h + _moteT * speed - Scroll * 0.35f, h);
                float x = ViewW * Mathf.Repeat(i * 0.618f, 1f) + 26f * Mathf.Sin(_moteT * 0.7f + i * 1.9f);
                _motes[i].anchoredPosition = new Vector2(x, y);
                _moteImg[i].color = Alpha(_glowTo, (0.3f + 0.3f * Mathf.Sin(_moteT * 1.7f + i)) * Mathf.Clamp01(y / 200f) + 0.14f);
            }
        }
    }
}
