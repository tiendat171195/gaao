using System;
using System.Collections.Generic;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Garden.View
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
            RectTransform area = Mode("DrawPad", 0.86f);   // chế độ riêng: vẽ ở đâu cũng được nên chặn vườn
            if (area == null) return;
            RectTransform root = Ui.Node(area, "Pad");
            Ui.Stretch(root);
            RectTransform head = Ui.Card(root, new Vector2(1000f, 250f), UiTheme.Paper, 44f, true, "Head");
            head.anchorMin = head.anchorMax = head.pivot = new Vector2(0.5f, 1f);
            head.anchoredPosition = new Vector2(0f, -30f);
            Image badge = Ui.Rounded(head, UiTheme.Main(UiStyle.Grape), 40f, "Badge");
            Ui.Place(badge.rectTransform, new Vector2(0f, 0.5f), new Vector2(84f, 0f), new Vector2(112f, 112f));
            Image star = Ui.Icon(badge.rectTransform, UiIcon.Sparkle, Color.white, 70f);
            Ui.Place(star.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(70f, 70f));
            Text tt = Ui.Fit(Ui.Label(head, title, 48, UiTheme.Ink, TextAnchor.MiddleLeft, true), 26);
            Ui.Stretch(tt.rectTransform, 168f, 132f, 30f, 22f);
            Text th = Ui.Fit(Ui.Label(head, help, 29, UiTheme.InkSoft, TextAnchor.UpperLeft), 18);
            Ui.Stretch(th.rectTransform, 168f, 18f, 30f, 118f);

            Image padBack = Ui.Rounded(root, new Color(1f, 1f, 1f, 0.06f), 60f, "PadBack");
            Ui.Place(padBack.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), new Vector2(PadSize + 80f, PadSize + 80f));
            Image padRing = Ui.Img(padBack.rectTransform, UiSprites.Ring(3), new Color(1f, 1f, 1f, 0.12f), "Ring");
            Ui.Stretch(padRing.rectTransform, 30f, 30f, 30f, 30f);
            RectTransform pad = padBack.rectTransform;

            // mẫu hình: chia đều nét thành PadDots chấm (chấm đầu to, xanh lá = chỗ bắt đầu)
            List<Vector2> path = Resample(ghost01, PadDots);
            var ghost = new List<GameObject>();
            for (int i = 0; i < path.Count; i++)
            {
                bool first = i == 0;
                Image d = Dot(pad, path[i], first ? 46f : 18f, first ? new Color(0.45f, 1f, 0.55f, 0.95f) : new Color(1f, 1f, 1f, 0.35f));
                ghost.Add(d.gameObject);
            }
            Image runner = Dot(pad, path.Count > 0 ? path[0] : Vector2.zero, 38f, new Color(1f, 0.88f, 0.35f, 0.95f));
            ghost.Add(runner.gameObject);

            Text verdict = Ui.Fit(Ui.Label(root, "Vẽ thử đi!", 44, UiTheme.Gold, TextAnchor.MiddleCenter, true), 24);
            Ui.Place(verdict.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -330f), new Vector2(1000f, 110f));
            Ui.Outlined(verdict, new Color(0f, 0f, 0f, 0.35f), 2f);
            Text count = Ui.Label(root, "", 32, new Color(0.85f, 0.85f, 0.92f));
            Ui.Place(count.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -420f), new Vector2(1000f, 60f));

            // nút: Ẩn mẫu + nút của bên gọi, xếp 1 hàng dưới cùng
            int n = 1 + (buttons?.Length ?? 0);
            float bw = Mathf.Min(320f, 980f / n - 20f);
            var buttonRects = new List<RectTransform>();
            bool hidden = false;
            for (int i = 0; i < n; i++)
            {
                int index = i - 1;
                UiStyle style = i == 0 ? UiStyle.Grape : i == n - 1 ? UiStyle.Light : UiTheme.Cycle[(i - 1) % UiTheme.Cycle.Length];
                Button b = Ui.Button(root, i == 0 ? "Ẩn mẫu" : buttons[index], style, new Vector2(bw, 112f), i == 0 ? UiIcon.Eye : (UiIcon?)null, 34);
                var br = (RectTransform)b.transform;
                br.anchorMin = br.anchorMax = new Vector2(0.5f, 0f);
                br.anchoredPosition = new Vector2((i - (n - 1) * 0.5f) * (bw + 20f), 120f);
                buttonRects.Add(br);
                if (i == 0)
                {
                    Button self0 = b;
                    b.onClick.AddListener(() =>
                    {
                        hidden = !hidden;   // đố: ẩn mẫu, tự vẽ theo trí nhớ
                        foreach (GameObject g in ghost) g.SetActive(!hidden);
                        Ui.SetLabel(self0, hidden ? "Hiện mẫu" : "Ẩn mẫu");
                        verdict.text = hidden ? "Nhớ hình chưa? Vẽ lại không nhìn mẫu nhé" : "Vẽ theo mẫu";
                        verdict.color = UiTheme.Gold;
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
            GameObject self = _open;
            float clock = 0f;
            root.gameObject.AddComponent<UiTicker>().Tick = () =>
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
                        Image dot = Dot(Root, Vector2.zero, 26f, new Color(1f, 1f, 1f, 0.9f));
                        dot.rectTransform.anchorMin = dot.rectTransform.anchorMax = Vector2.zero;
                        dot.rectTransform.anchoredPosition = s.Position * k;
                        dot.transform.SetParent(root, true);
                        trail.Add((dot, 1.2f));
                        break;
                    case PointerPhase.Ended:
                        if (!tracking) break;
                        tracking = false;
                        samples.Add(new DrawSample { Pos = s.Position, Time = s.Time });
                        if (samples.Count < 2 || judge == null) break;
                        DrawVerdict v = judge(samples);
                        verdict.text = v.Text ?? "";
                        verdict.color = v.Ok ? UiTheme.Gold : new Color(1f, 0.6f, 0.55f);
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
            Image img = Ui.Img(parent, UiSprites.Dot(), color, "Dot");
            Ui.Place(img.rectTransform, new Vector2(0.5f, 0.5f), pos, new Vector2(size, size));
            return img;
        }
    }
}
