using PawAI.Core.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Battle.View
{
    /// <summary>
    /// G72 — lớp chữ của hoạt cảnh cận mặt: 2 dải đen trên dưới, tên chiêu đập vào màn trên dải nghiêng, chớp trắng lúc cắt máy, dòng "Chạm để bỏ qua".
    /// Nằm trên HUD trận (HUD mờ đi trong cảnh). Chỉ hiển thị.
    /// </summary>
    public sealed class HuntCineLook
    {
        private const float BarHeight = 0.115f;   // phần bề cao màn mỗi dải

        private readonly GameObject _go;
        private readonly RectTransform _top, _bottom, _title;
        private readonly Image _flash, _band;
        private readonly Image[] _edge = new Image[2], _glint = new Image[2];
        private readonly Text _name, _sub, _skip;
        private Color _tone = Color.white;

        public HuntCineLook(Transform parent)
        {
            Ui.Canvas("CineCanvas", 46, out Canvas canvas, parent);
            _go = canvas.gameObject;
            GraphicRaycaster ray = _go.GetComponent<GraphicRaycaster>();
            if (ray != null) Object.Destroy(ray);   // không bắt chạm: chạm bỏ qua do HuntScene đọc
            Transform full = canvas.transform;

            _title = Ui.Node(full, "Title");
            _title.anchorMin = new Vector2(0f, 0f);
            _title.anchorMax = new Vector2(1f, 0f);
            _title.pivot = new Vector2(0.5f, 0.5f);
            _title.sizeDelta = new Vector2(320f, 230f);
            _title.localRotation = Quaternion.Euler(0f, 0f, 4f);
            _band = Ui.Img(_title, null, Color.black, "Band");
            Ui.Stretch(_band.rectTransform);
            for (int i = 0; i < 2; i++)
            {
                _edge[i] = Ui.Img(_title, null, Color.white, "Edge");
                RectTransform rt = _edge[i].rectTransform;
                rt.anchorMin = new Vector2(0f, i);
                rt.anchorMax = new Vector2(1f, i);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(0f, 8f);
                _glint[i] = Ui.Img(_title, UiSprites.SoftGlow(), Color.white, "Glint");   // đốm sáng chạy dọc viền
                _glint[i].rectTransform.anchorMin = _glint[i].rectTransform.anchorMax = new Vector2(0.5f, i);
                _glint[i].rectTransform.sizeDelta = new Vector2(520f, 46f);
            }
            _sub = Ui.Fit(BattleUi.Outlined(_title, "", 36, UiTheme.OnWood, TextAnchor.MiddleCenter, 2.5f), 22);
            Ui.Place(_sub.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(940f, 50f));
            _name = Ui.Fit(BattleUi.Outlined(_title, "", 104, UiTheme.OnWood, TextAnchor.MiddleCenter, 5f), 44);
            Ui.Place(_name.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -28f), new Vector2(1010f, 140f));

            _top = Bar(full, 1f);
            _bottom = Bar(full, 0f);
            _skip = Ui.Label(_bottom, "Chạm để bỏ qua", 28, new Color(1f, 1f, 1f, 0f), TextAnchor.MiddleCenter);
            Ui.Stretch(_skip.rectTransform, 0f, 40f, 0f, 0f);
            _flash = Ui.Img(full, null, new Color(1f, 1f, 1f, 0f), "Flash");
            Ui.Stretch(_flash.rectTransform);
            foreach (Graphic g in _go.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
            _go.SetActive(false);
        }

        private static RectTransform Bar(Transform full, float y)
        {
            Image b = Ui.Img(full, null, Color.black, y > 0f ? "BarTop" : "BarBottom");
            RectTransform rt = b.rectTransform;
            rt.anchorMin = new Vector2(0f, y);
            rt.anchorMax = new Vector2(1f, y);
            rt.pivot = new Vector2(0.5f, y);
            rt.anchoredPosition = Vector2.zero;
            return rt;
        }

        public void Show(string sub, string name, Color tone)
        {
            float m = Mathf.Max(0.01f, Mathf.Max(tone.r, Mathf.Max(tone.g, tone.b)));
            _tone = new Color(tone.r / m, tone.g / m, tone.b / m);
            _sub.text = sub;
            _name.text = name;
            _sub.color = Color.Lerp(_tone, Color.white, 0.55f);
            foreach (Image e in _edge) e.color = _tone;
            _go.SetActive(true);
        }

        public void Hide()
        {
            if (_go != null) _go.SetActive(false);
        }

        public void Tick(HuntCine c)
        {
            float high = ((RectTransform)_go.transform).rect.height, bar = high * BarHeight * c.Bars;
            _top.sizeDelta = new Vector2(0f, bar);
            _bottom.sizeDelta = new Vector2(0f, bar);
            _flash.color = new Color(1f, 1f, 1f, c.Flash);
            _skip.color = new Color(1f, 1f, 1f, c.Frozen && !c.Brief ? 0.6f * Mathf.Clamp01((c.Time - HuntCine.SkipAfter) * 5f) : 0f);

            float k = c.Title;
            bool on = k > 0f;
            if (_title.gameObject.activeSelf != on) _title.gameObject.SetActive(on);
            if (!on) return;
            float hold = Mathf.Clamp01((c.Time - c.BurstAt) / Mathf.Max(0.1f, c.Release - c.BurstAt)), slam = 1f - (1f - k) * (1f - k);
            _title.anchoredPosition = new Vector2(0f, high * (BarHeight + 0.1f));
            _title.localScale = new Vector3(1f, Mathf.Max(0.02f, slam), 1f);
            _band.color = new Color(0.053f, 0.03f, 0.017f, 0.62f * slam);
            _name.rectTransform.localScale = Vector3.one * (Mathf.Lerp(2.3f, 1f, slam) + 0.06f * hold);   // đập vào rồi nở rất chậm
            _name.color = Color.Lerp(Color.white, Color.Lerp(_tone, Color.white, 0.62f), Mathf.Clamp01(hold * 3f));
            _sub.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(-420f, -24f, slam) + 48f * hold, -40f);
            for (int i = 0; i < 2; i++)
            {
                float x = Mathf.Lerp(-900f, 900f, Mathf.Clamp01(hold * 1.5f)) * (i == 0 ? 1f : -1f);
                _glint[i].rectTransform.anchoredPosition = new Vector2(x, 0f);
                _glint[i].color = new Color(1f, 1f, 1f, 0.9f);
            }
        }
    }
}
