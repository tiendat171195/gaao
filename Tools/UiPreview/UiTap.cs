using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UiPreview
{
    /// <summary>
    /// Chạm thử như thật (26/12: thẻ Leo tháp / 1vs1 nhìn đúng mà bấm không ăn, ảnh chụp không thấy được): dò như GraphicRaycaster + EventSystem của Unity.
    /// Lớp canvas cao trước, trong 1 lớp thì hình vẽ sau trước; chỉ hình bật raycastTarget; CanvasGroup tắt blocksRaycasts thì xuyên qua; khung cắt (RectMask2D) thì ngoài khung không nhận;
    /// trúng hình nào thì đi ngược lên cha tìm nút.
    /// </summary>
    public static class UiTap
    {
        /// <summary>Hình trên cùng nhận chạm ở điểm này (điểm ảnh, gốc dưới trái); null = lọt xuống cảnh 3D.</summary>
        public static Graphic Top(Vector2 at)
        {
            var canvases = new List<Canvas>();
            foreach (GameObject g in GameObject.Roots) Find(g, canvases);
            foreach (Canvas c in canvases.OrderByDescending(x => x.sortingOrder))
            {
                if (c.gameObject.GetComponent<GraphicRaycaster>() is null) continue;
                Graphic hit = null;
                Walk((RectTransform)c.transform, at, ref hit);
                if (!(hit is null)) return hit;
            }
            return null;
        }

        /// <summary>Nút nhận cú chạm ở điểm này (null = không nút nào).</summary>
        public static Button At(Vector2 at)
        {
            Graphic g = Top(at);
            for (Transform t = g?.transform; !(t is null); t = t.parent)
            {
                Button b = t.gameObject.GetComponent<Button>();
                if (!(b is null)) return b;
            }
            return null;
        }

        /// <summary>Chạm thật vào điểm này: nút nhận được và đang bấm được thì chạy.</summary>
        public static bool Tap(Vector2 at)
        {
            Button b = At(at);
            if (b is null || !Live(b)) return false;
            b.onClick.Invoke();
            return true;
        }

        /// <summary>Chạm giữa dòng chữ này (nhãn nút, tên thẻ).</summary>
        public static bool TapText(string text)
        {
            foreach (Text t in Shown<Text>())
                if (t.text == text) return Tap(Centre(t.rectTransform));
            throw new InvalidOperationException("Không thấy chữ \"" + text + "\" trên màn");
        }

        public static bool Sees(string text) => Shown<Text>().Any(t => t.text == text);

        /// <summary>Có chữ nào đang hiện chứa đoạn này không.</summary>
        public static bool Mentions(string part) => Shown<Text>().Any(t => t.text != null && t.text.Contains(part));

        /// <summary>Mọi nút đang hiện và bấm được mà chạm giữa nút lại không tới nó: "nút: lý do". Nút nằm dưới lớp canvas khác (thẻ đang mở che) và vùng "Outside" (chạm ra ngoài để đóng) thì bỏ qua.</summary>
        public static List<string> Faults()
        {
            var bad = new List<string>();
            foreach (Button b in Shown<Button>())
            {
                var rt = (RectTransform)b.transform;
                Vector2 at = Centre(rt);
                if (!Live(b) || b.gameObject.name == "Outside" || at.x < 0f || at.y < 0f || at.x > Screen.width || at.y > Screen.height || Clipped(rt, at)) continue;
                string name = Path(rt) + (b.GetComponentsInChildren<Text>(false).FirstOrDefault() is Text t ? " \"" + t.text + "\"" : "");
                Graphic top = Top(at);
                if (!(top is null) && top.transform.IsUnder(rt)) continue;
                if (!b.GetComponentsInChildren<Graphic>(false).Any(g => g.enabled && g.raycastTarget)) bad.Add(name + ": không có hình nào nhận chạm");
                else if (top is null || CanvasOf(top.transform) == CanvasOf(rt)) bad.Add(name + ": bị " + (top is null ? "nhóm tắt chạm" : Path(top.transform)) + " che");
            }
            return bad;
        }

        private static IEnumerable<T> Shown<T>() where T : Component
        {
            foreach (GameObject g in GameObject.Roots.ToArray())
                if (g.activeSelf)
                    foreach (T c in g.GetComponentsInChildren<T>(false))
                        if (c.gameObject.activeInHierarchy && Alpha(c.transform) > 0.3f) yield return c;
        }

        private static float Alpha(Transform t)
        {
            float a = 1f;
            for (; !(t is null); t = t.parent)
                if (t.gameObject.GetComponent<CanvasGroup>() is CanvasGroup g) a *= g.alpha;
            return a;
        }

        private static bool Live(Button b)
        {
            if (!b.interactable || !b.enabled) return false;
            for (Transform t = b.transform; !(t is null); t = t.parent)
                if (t.gameObject.GetComponent<CanvasGroup>() is CanvasGroup g && (!g.interactable || !g.blocksRaycasts)) return false;
            return true;
        }

        private static bool Clipped(Transform t, Vector2 at)
        {
            for (; !(t is null); t = t.parent)
                if (!(t.gameObject.GetComponent<RectMask2D>() is null) && !Inside((RectTransform)t, at)) return true;
            return false;
        }

        private static bool IsUnder(this Transform t, Transform root)
        {
            for (; !(t is null); t = t.parent)
                if (t == root) return true;
            return false;
        }

        private static Transform CanvasOf(Transform t)
        {
            while (!(t is null) && t.gameObject.GetComponent<Canvas>() is null) t = t.parent;
            return t;
        }

        private static string Path(Transform t)
        {
            string s = t.gameObject.name;
            for (int i = 0; i < 3 && !(t.parent is null); i++) s = (t = t.parent).gameObject.name + "/" + s;
            return s;
        }

        private static bool Inside(RectTransform r, Vector2 at) => RectTransformUtility.RectangleContainsScreenPoint(r, at, null);

        /// <summary>Tâm khung trên màn (khung không xoay).</summary>
        public static Vector2 Centre(RectTransform r)
        {
            float x = r.rect.x + r.rect.width * 0.5f, y = r.rect.y + r.rect.height * 0.5f;
            for (RectTransform t = r; ; t = (RectTransform)t.parent)
            {
                x *= t.localScale.x;
                y *= t.localScale.y;
                if (!(t.parent is RectTransform)) return new Vector2((x + Screen.CanvasW * t.pivot.x) * Screen.width / Screen.CanvasW, (y + Screen.CanvasH * t.pivot.y) * Screen.height / Screen.CanvasH);
                Vector2 p = t.PivotInParent();
                x += p.x;
                y += p.y;
            }
        }

        private static void Find(GameObject g, List<Canvas> l)
        {
            if (g.Dead || !g.activeSelf) return;
            if (g.GetComponent<Canvas>() is Canvas c)
            {
                l.Add(c);
                return;
            }
            foreach (Transform t in g.transform.Kids) Find(t.gameObject, l);
        }

        private static void Walk(RectTransform rt, Vector2 at, ref Graphic hit)
        {
            GameObject g = rt.gameObject;
            if (g.Dead || !g.activeSelf) return;
            if (g.GetComponent<CanvasGroup>() is CanvasGroup cg && !cg.blocksRaycasts) return;
            if (!(g.GetComponent<RectMask2D>() is null) && !Inside(rt, at)) return;
            foreach (Component c in g.Parts)
                if (c is Graphic gr && gr.enabled && gr.raycastTarget && Inside(rt, at)) hit = gr;
            foreach (Transform t in rt.Kids)
                if (t is RectTransform k) Walk(k, at, ref hit);
        }
    }
}
