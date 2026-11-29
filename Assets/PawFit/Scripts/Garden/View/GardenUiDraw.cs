using System;
using System.Collections.Generic;
using PawFit.Core.Audio;
using PawFit.Core.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace PawFit.Garden.View
{
    /// <summary>1 điểm của nét vẽ trên bảng luyện vẽ: pixel màn hình (gốc dưới trái) + thời điểm (giây).</summary>
    public struct DrawSample
    {
        public Vector2 Pos;
        public double Time;
    }

    /// <summary>Kết quả chấm 1 lần vẽ (bên gọi chấm): dòng chữ, có tính là đúng không, dòng đếm số lần.</summary>
    public struct DrawVerdict
    {
        public string Text;
        public bool Ok;
        public string Count;
    }

    public static partial class GardenUi
    {
        private const int PadDots = 48;
        private const float PadSize = 700f;

        /// <summary>
        /// Bảng luyện vẽ (Phase 16.3): tiêu đề + cách vẽ, mẫu hình to giữa màn (chấm mờ dọc nét, chấm xanh lá = chỗ bắt đầu,
        /// chấm vàng chạy theo chiều vẽ). Vẽ ở đâu cũng được (trừ nút); nhấc tay thì `judge` chấm rồi hiện kết quả, vết vẽ đổi vàng (đúng)
        /// / đỏ (chưa đúng). Nút đầu "Ẩn mẫu" = tự vẽ theo trí nhớ (bấm lại để hiện). `pressed(i)` nhận chỉ số trong `buttons` của bên gọi;
        /// bảng không tự đóng khi bấm nút.
        /// </summary>
        public static void ShowDrawPad(string title, string help, IList<Vector2> ghost01, Func<List<DrawSample>, DrawVerdict> judge,
                                       string[] buttons, Action<int> pressed)
        {
            Close();
            RectTransform root = Panel(Root, "DrawPad", new Color(0.05f, 0.05f, 0.08f, 0.93f));
            Stretch(root);
            Sfx.Play(SoundId.UiOpen, 0.3f);
            Label(root, title, 56, FontStyle.Bold, Color.white, new Vector2(0f, 820f), new Vector2(1000f, 90f));
            Label(root, help, 32, FontStyle.Normal, new Color(0.85f, 0.85f, 0.9f), new Vector2(0f, 715f), new Vector2(980f, 130f));
            RectTransform pad = Panel(root, "Pad", new Color(1f, 1f, 1f, 0.04f));
            Place(pad, new Vector2(0f, 170f), new Vector2(PadSize + 60f, PadSize + 60f));
            pad.GetComponent<Image>().raycastTarget = false;

            // mẫu hình: chia đều nét thành PadDots chấm (chấm đầu to, xanh lá = chỗ bắt đầu)
            List<Vector2> path = Resample(ghost01, PadDots);
            var ghost = new List<GameObject>();
            for (int i = 0; i < path.Count; i++)
            {
                bool first = i == 0;
                Image d = Dot(pad, path[i], first ? 44f : 18f, first ? new Color(0.45f, 1f, 0.55f, 0.95f) : new Color(1f, 1f, 1f, 0.35f));
                ghost.Add(d.gameObject);
            }
            Image runner = Dot(pad, path.Count > 0 ? path[0] : Vector2.zero, 38f, new Color(1f, 0.88f, 0.35f, 0.95f));
            ghost.Add(runner.gameObject);

            Text verdict = Label(root, "Vẽ thử đi!", 44, FontStyle.Bold, new Color(1f, 0.88f, 0.4f), new Vector2(0f, -330f), new Vector2(1000f, 110f));
            Text count = Label(root, "", 32, FontStyle.Normal, new Color(0.78f, 0.78f, 0.84f), new Vector2(0f, -420f), new Vector2(1000f, 60f));

            // nút: Ẩn mẫu + nút của bên gọi, xếp 1 hàng dưới cùng
            int n = 1 + (buttons?.Length ?? 0);
            float bw = Mathf.Min(320f, 980f / n - 20f);
            var buttonRects = new List<RectTransform>();
            bool hidden = false;
            for (int i = 0; i < n; i++)
            {
                int index = i - 1;
                Color c = i == 0 ? new Color(0.62f, 0.45f, 0.8f) : i == n - 1 ? new Color(0.42f, 0.42f, 0.48f) : ChoiceColors[(i - 1) % ChoiceColors.Length];
                Button b = Button(root, i == 0 ? "Ẩn mẫu" : buttons[index], c, new Vector2((i - (n - 1) * 0.5f) * (bw + 20f), -720f), new Vector2(bw, 110f), 34);
                buttonRects.Add((RectTransform)b.transform);
                if (i == 0)
                {
                    Text label = b.GetComponentInChildren<Text>();
                    b.onClick.AddListener(() =>
                    {
                        hidden = !hidden;   // đố: ẩn mẫu, tự vẽ theo trí nhớ
                        foreach (GameObject g in ghost) g.SetActive(!hidden);
                        label.text = hidden ? "Hiện mẫu" : "Ẩn mẫu";
                        verdict.text = hidden ? "Nhớ hình chưa? Vẽ lại không nhìn mẫu nhé" : "Vẽ theo mẫu";
                        verdict.color = new Color(1f, 0.88f, 0.4f);
                    });
                }
                else b.onClick.AddListener(() => pressed?.Invoke(index));
            }

            // đọc nét vẽ: chạm xuống ghi điểm, kéo thì để vết, nhấc tay thì chấm
            IPointerInput input = new LegacyPointerInput();
            var samples = new List<DrawSample>();
            var trail = new List<(Image img, float t)>();
            bool tracking = false;
            Vector2 lastDot = Vector2.zero;
            GameObject self = root.gameObject;
            float clock = 0f;
            self.AddComponent<UiTicker>().Tick = () =>
            {
                if (_open != self) return;
                float dt = Time.unscaledDeltaTime;
                clock += dt;
                if (path.Count > 1 && !hidden)   // chấm vàng chạy theo chiều vẽ của mẫu
                {
                    float u = Mathf.Clamp01((clock % 1.7f) / 1.4f);
                    runner.rectTransform.anchoredPosition = path[Mathf.Min(path.Count - 1, Mathf.FloorToInt(u * (path.Count - 1)))];
                }
                for (int i = trail.Count - 1; i >= 0; i--)   // vết vẽ mờ dần
                {
                    (Image img, float t) = trail[i];
                    t -= dt;
                    if (t <= 0f)
                    {
                        UnityEngine.Object.Destroy(img.gameObject);
                        trail.RemoveAt(i);
                        continue;
                    }
                    img.rectTransform.localScale = Vector3.one * Mathf.Clamp01(t / 0.6f);
                    trail[i] = (img, t);
                }
                PointerSample s = input.Read();
                float k = _canvas != null && _canvas.scaleFactor > 0f ? 1f / _canvas.scaleFactor : 1f;
                switch (s.Phase)
                {
                    case PointerPhase.Began:
                        tracking = true;
                        foreach (RectTransform br in buttonRects)
                            if (RectTransformUtility.RectangleContainsScreenPoint(br, s.Position, null)) tracking = false;
                        samples.Clear();
                        if (!tracking) break;
                        samples.Add(new DrawSample { Pos = s.Position, Time = s.Time });
                        lastDot = s.Position;
                        break;
                    case PointerPhase.Moved:
                        if (!tracking) break;
                        samples.Add(new DrawSample { Pos = s.Position, Time = s.Time });
                        if ((s.Position - lastDot).sqrMagnitude < 100f) break;   // mỗi ~10 điểm ảnh 1 chấm vết
                        lastDot = s.Position;
                        Image dot = Dot(root, Vector2.zero, 24f, new Color(1f, 1f, 1f, 0.85f));
                        dot.rectTransform.anchorMin = dot.rectTransform.anchorMax = Vector2.zero;
                        dot.rectTransform.anchoredPosition = s.Position * k;
                        trail.Add((dot, 1.2f));
                        break;
                    case PointerPhase.Ended:
                        if (!tracking) break;
                        tracking = false;
                        samples.Add(new DrawSample { Pos = s.Position, Time = s.Time });
                        if (samples.Count < 2 || judge == null) break;
                        DrawVerdict v = judge(samples);
                        verdict.text = v.Text ?? "";
                        verdict.color = v.Ok ? new Color(1f, 0.85f, 0.35f) : new Color(1f, 0.55f, 0.5f);
                        count.text = v.Count ?? "";
                        Color tint = v.Ok ? new Color(1f, 0.85f, 0.3f, 0.95f) : new Color(1f, 0.35f, 0.3f, 0.95f);
                        for (int i = 0; i < trail.Count; i++)
                        {
                            trail[i].img.color = tint;
                            trail[i] = (trail[i].img, Mathf.Max(trail[i].t, 0.6f));
                        }
                        Sfx.Play(v.Ok ? SoundId.Chime : SoundId.Wrong, v.Ok ? 0.35f : 0.25f, v.Ok ? 1.2f : 1f);
                        break;
                }
            };
            _open = self;
        }

        /// <summary>Chia đều đường gấp khúc (khung 0..1, y hướng lên) thành `count` điểm, đổi ra tọa độ trong khung mẫu.</summary>
        private static List<Vector2> Resample(IList<Vector2> pts, int count)
        {
            var res = new List<Vector2>();
            if (pts == null || pts.Count == 0) return res;
            float total = 0f;
            for (int i = 1; i < pts.Count; i++) total += Vector2.Distance(pts[i - 1], pts[i]);
            for (int j = 0; j < count; j++)
            {
                float want = total * j / Mathf.Max(1, count - 1);
                Vector2 p = pts[pts.Count - 1];
                for (int i = 1; i < pts.Count; i++)
                {
                    float seg = Vector2.Distance(pts[i - 1], pts[i]);
                    if (want <= seg)
                    {
                        p = Vector2.Lerp(pts[i - 1], pts[i], seg > 0f ? want / seg : 0f);
                        break;
                    }
                    want -= seg;
                }
                res.Add(new Vector2((p.x - 0.5f) * PadSize, (p.y - 0.5f) * PadSize));
            }
            return res;
        }

        private static Image Dot(Transform parent, Vector2 pos, float size, Color color)
        {
            RectTransform rt = Panel(parent, "Dot", color);
            Place(rt, pos, new Vector2(size, size));
            Image img = rt.GetComponent<Image>();
            img.sprite = UiSprites.Dot();
            img.raycastTarget = false;
            return img;
        }
    }
}
