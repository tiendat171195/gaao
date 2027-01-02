using System.Collections.Generic;
using PawAI.Core.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Garden.View
{
    /// <summary>Bảng tên + bong bóng câu nói trên đầu từng bé, dùng chung cho công viên (G108) và vườn có khách (G116). Nơi gọi đặt chỗ mỗi khung hình.</summary>
    public sealed class PetTags
    {
        private sealed class Tag
        {
            public RectTransform Root, Say;
            public Text Label, SayText;
            public Color Ink;
            public float Age = -1f, For;
        }

        private static readonly Color Rim = Prim.Hex("#B98A54"), Pill = new Color(0.235f, 0.145f, 0.085f, 0.8f);

        private readonly RectTransform _layer;
        private readonly Dictionary<int, Tag> _tags = new Dictionary<int, Tag>();

        public PetTags(RectTransform layer)
        {
            _layer = layer;
        }

        /// <param name="text">null = không có bảng tên (bé nhà mình), chỉ có bong bóng.</param>
        /// <param name="friend">Đã là bạn: chữ vàng + trái tim.</param>
        public void Add(int n, string text, bool friend)
        {
            Remove(n);
            var t = new Tag { Root = Ui.Node(_layer, "Pet" + n) };
            t.Root.SetAsLastSibling();
            Ui.Place(t.Root, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10f, 46f));
            if (!string.IsNullOrEmpty(text))
            {
                Image back = Ui.Rounded(t.Root, Pill, 23f, "Back");
                Ui.Stretch(back.rectTransform);
                t.Ink = friend ? UiTheme.Gold : UiTheme.OnWood;
                t.Label = Ui.Label(t.Root, text, 26, t.Ink, TextAnchor.MiddleCenter, true);
                t.Label.supportRichText = false;
                t.Label.horizontalOverflow = HorizontalWrapMode.Overflow;
                t.Root.sizeDelta = new Vector2(Mathf.Max(70f, t.Label.preferredWidth + 36f), 46f);
                Ui.Stretch(t.Label.rectTransform, friend ? 30f : 8f, 0f, 8f, 0f);
                if (friend)
                {
                    t.Root.sizeDelta += new Vector2(30f, 0f);
                    Image heart = Ui.Icon(t.Root, UiIcon.Heart, UiTheme.HeartPink, 26f);
                    Ui.Place(heart.rectTransform, new Vector2(0f, 0.5f), new Vector2(26f, 0f), new Vector2(26f, 26f));
                }
            }
            t.Say = Ui.Node(t.Root, "Say");
            Ui.Place(t.Say, new Vector2(0.5f, 1f), new Vector2(0f, 62f), new Vector2(200f, 78f));
            Ui.Stretch(Ui.Rounded(t.Say, Rim, 30f, "Rim").rectTransform, -4f, -4f, -4f, -4f);
            Tail(t.Say, Rim, 28f, -2f);
            Ui.Stretch(Ui.Rounded(t.Say, UiTheme.Card, 27f, "Paper").rectTransform);
            Tail(t.Say, UiTheme.Card, 20f, 2f);
            t.SayText = Ui.Label(t.Say, "", 32, UiTheme.Ink, TextAnchor.MiddleCenter, true);
            t.SayText.horizontalOverflow = HorizontalWrapMode.Overflow;
            Ui.Stretch(t.SayText.rectTransform, 10f, 4f, 10f, 4f);
            t.Say.gameObject.SetActive(false);
            _tags[n] = t;
        }

        private static void Tail(RectTransform parent, Color color, float size, float y)
        {
            Image t = Ui.Img(parent, null, color, "Tail");
            Ui.Place(t.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, y), new Vector2(size, size));
            t.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        }

        public void Remove(int n)
        {
            if (!_tags.TryGetValue(n, out Tag t)) return;
            _tags.Remove(n);
            Object.Destroy(t.Root.gameObject);
        }

        public void Clear()
        {
            foreach (Tag t in _tags.Values) Object.Destroy(t.Root.gameObject);
            _tags.Clear();
        }

        /// <summary>Bé đang được chọn để rủ chơi: bảng tên của bé đó sáng vàng.</summary>
        public void Pick(int n)
        {
            foreach (KeyValuePair<int, Tag> t in _tags)
                if (t.Value.Label != null) t.Value.Label.color = t.Key == n ? UiTheme.Gold : t.Value.Ink;
        }

        public void Bubble(int n, string text)
        {
            if (!_tags.TryGetValue(n, out Tag t)) return;
            t.SayText.text = text;
            t.Say.sizeDelta = new Vector2(Mathf.Max(90f, t.SayText.preferredWidth + 56f), 78f);
            t.Age = 0f;
            t.For = 3f + 0.05f * text.Length;
            t.Say.gameObject.SetActive(true);
            t.Root.SetAsLastSibling();
        }

        /// <summary>Đặt bảng tên trên đầu bé; khuất / xa quá thì ẩn.</summary>
        public void Place(int n, Camera cam, Vector3 head, float far)
        {
            if (!_tags.TryGetValue(n, out Tag t)) return;
            bool on = OnScreen(_layer, cam, head, out Vector2 at, out float depth) && depth < far;
            if (t.Root.gameObject.activeSelf != on) t.Root.gameObject.SetActive(on);
            if (!on) return;
            float zoom = Mathf.Clamp(7f / depth, 0.62f, 1f);
            t.Root.localScale = Vector3.one * zoom;
            t.Root.anchoredPosition = at + new Vector2(0f, 40f * zoom);
        }

        public static bool OnScreen(RectTransform layer, Camera cam, Vector3 world, out Vector2 at, out float depth)
        {
            at = Vector2.zero;
            depth = 0f;
            if (cam == null) return false;
            Vector3 p = cam.WorldToScreenPoint(world);
            depth = p.z;
            if (p.z <= 0.3f) return false;
            Vector3 l = layer.InverseTransformPoint(new Vector3(p.x, p.y, 0f));
            at = new Vector2(l.x, l.y);
            return true;
        }

        /// <summary>Gọi mỗi khung hình: bong bóng câu nói bật lên rồi tan.</summary>
        public void Tick(float dt)
        {
            foreach (Tag t in _tags.Values)
            {
                if (t.Age < 0f) continue;
                t.Age += dt;
                float s = t.Age < 0.18f ? UiPop.EaseOutBack(t.Age / 0.18f) : 1f - Mathf.Clamp01((t.Age - t.For) / 0.2f);
                t.Say.localScale = Vector3.one * s;
                if (t.Age < t.For + 0.2f) continue;
                t.Age = -1f;
                t.Say.gameObject.SetActive(false);
            }
        }
    }
}
