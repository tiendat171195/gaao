using System.Collections.Generic;
using PawAI.Core.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Battle.View
{
    /// <summary>
    /// Số sát thương + chữ nổi của trận Leo tháp (GDD G63), vẽ trên HUD thay chữ 3D cũ: viền đậm nên đọc được trên nền sáng, bật to rồi thu về, toả ra
    /// 2 bên cho khỏi đè nhau. Chí mạng to + vàng, bé mình mất máu thì đỏ, chiêu trúng nhiều nhịp thì cộng dồn vào 1 số.
    /// Nhãn ("Khắc hệ!", "Choáng!") có giờ nghỉ nên không lặp dồn dập. Chữ dùng lại xoay vòng, nằm ở canvas con để HUD chính khỏi dựng lại mỗi khung hình.
    /// </summary>
    public sealed class DuelNumbers
    {
        private const int Max = 16;
        private const float Merge = 0.15f, MergeMax = 0.55f;
        private static readonly Color Hurt = Prim.Hex("#FF6A70"), HurtHot = Prim.Hex("#FF3D52"), Crit = Prim.Hex("#FFD23F"), Healed = Prim.Hex("#7CF29A");
        private static readonly float[] Fan = { 0.2f, -0.9f, 1f, -0.3f, 0.65f, -1.25f, 1.3f, -0.6f };

        private sealed class Item
        {
            public RectTransform Rect;
            public Text Label;
            public CanvasGroup Group;
            public Vector3 World;    // bám chỗ trúng đòn ngoài sân: máy quay dời thì chữ dời theo
            public Vector2 Drift;
            public float Lift, Age, Life, Size, Punch, Born, Half;   // Half = nửa bề ngang chữ (chưa nhân cỡ)
            public bool On, Crit, Word;
        }

        private readonly Canvas _canvas;
        private readonly RectTransform _root;
        private readonly List<Item> _all = new List<Item>();
        private readonly Item[] _last = new Item[2];
        private readonly float[] _sum = new float[2], _heal = new float[2];
        private readonly Dictionary<string, float> _rest = new Dictionary<string, float>();
        private float _clock;
        private int _fan;
        private Camera _cam;

        public DuelNumbers(Canvas canvas)
        {
            _canvas = canvas;
            _root = Ui.Node(canvas.transform, "Numbers");
            Ui.Stretch(_root);
            _root.SetAsFirstSibling();   // dưới thẻ máu, thẻ thao tác, chữ lớn
            _root.gameObject.AddComponent<Canvas>();
        }

        /// <summary>Bên `victim` mất `amount` máu ở `at`. mine = bé mình (đỏ).</summary>
        public void Damage(int victim, Vector3 at, float amount, bool crit, bool mine)
        {
            victim = victim == 1 ? 1 : 0;
            Item it = _last[victim];
            if (it != null && it.On && !it.Word && it.Crit == crit && it.Age < Merge && _clock - it.Born < MergeMax)   // đòn nhiều nhịp: cộng dồn, nảy lại
            {
                _sum[victim] += amount;
                it.Age = 0.02f;
                it.Label.text = Number(_sum[victim]);
                it.Half = it.Label.preferredWidth * 0.5f;
                return;
            }
            _sum[victim] = amount;
            float side = Fan[_fan++ % Fan.Length];
            it = Show(at, Number(amount), mine ? crit ? HurtHot : Hurt : crit ? Crit : Color.white, crit ? 1.12f : 0.74f, crit ? 0.95f : 0.7f, crit ? 1.9f : 1.45f, new Vector2(side * 110f, crit ? 74f : 58f), 0f);
            it.Crit = crit;
            _last[victim] = it;
        }

        /// <summary>Hồi máu: hút máu từng chút thì gom tới 3% máu tối đa mới hiện 1 số, khỏi rải "+1" khắp màn.</summary>
        public void Heal(int side, Vector3 at, float amount, float max)
        {
            side = side == 1 ? 1 : 0;
            _heal[side] += amount;
            if (_heal[side] < Mathf.Max(1f, max * 0.03f)) return;
            Show(at, "+" + Number(_heal[side]), Healed, 0.66f, 0.9f, 1.4f, new Vector2(Fan[_fan++ % Fan.Length] * 60f, 84f), 0f);
            _heal[side] = 0f;
        }

        /// <summary>Nhãn ngắn trên đầu 1 bên. rest = nghỉ bấy nhiêu giây mới hiện lại đúng chữ đó.</summary>
        public void Say(Vector3 at, string text, Color c, float size, float rest = 0f)
        {
            if (rest > 0f)
            {
                if (_rest.TryGetValue(text, out float until) && _clock < until) return;
                _rest[text] = _clock + rest;
            }
            float lift = 0f;
            if (_cam != null)
            {
                Vector2 p = OnCanvas(at);
                for (int turn = 0; turn < 3; turn++)   // đang có nhãn khác cùng chỗ: xếp lên trên
                    foreach (Item o in _all)
                    {
                        if (!o.On || !o.Word) continue;
                        Vector2 q = OnCanvas(o.World);
                        if (Mathf.Abs(q.x - p.x) < 300f && Mathf.Abs(q.y + o.Lift - p.y - lift) < 54f) lift = q.y + o.Lift + 56f - p.y;
                    }
            }
            Item it = Show(at, text, c, size, 1f, 1.3f, new Vector2(0f, 10f), lift);
            it.Word = true;
        }

        private Vector2 OnCanvas(Vector3 world)
        {
            float k = _canvas.scaleFactor > 0f ? 1f / _canvas.scaleFactor : 1f;
            Vector3 s = _cam.WorldToScreenPoint(world);
            return new Vector2(s.x * k, s.y * k);
        }

        private static string Number(float v) => Mathf.Max(1, Mathf.RoundToInt(v)).ToString();

        private Item Show(Vector3 at, string text, Color c, float size, float life, float punch, Vector2 drift, float lift)
        {
            Item it = Take();
            it.Label.text = text;
            it.Half = it.Label.preferredWidth * 0.5f;
            it.Label.color = c;
            it.World = at;
            it.Size = size;
            it.Life = life;
            it.Punch = punch;
            it.Drift = drift;
            it.Lift = lift;
            it.Age = 0f;
            it.Born = _clock;
            it.Crit = it.Word = false;
            it.On = true;
            it.Group.alpha = 0f;   // chưa có chỗ: khung hình này Tick đặt rồi mới hiện
            it.Rect.gameObject.SetActive(true);
            it.Rect.SetAsLastSibling();
            return it;
        }

        private Item Take()
        {
            Item old = null;
            foreach (Item i in _all)
            {
                if (!i.On) return i;
                if (old == null || i.Age / i.Life > old.Age / old.Life) old = i;
            }
            if (_all.Count >= Max) return old;
            var n = new Item { Label = BattleUi.Outlined(_root, "", 60, Color.white, TextAnchor.MiddleCenter, 3.5f) };
            n.Label.raycastTarget = false;
            n.Rect = n.Label.rectTransform;
            n.Rect.anchorMin = n.Rect.anchorMax = Vector2.zero;
            n.Rect.sizeDelta = new Vector2(700f, 90f);
            n.Group = n.Label.gameObject.AddComponent<CanvasGroup>();
            n.Group.blocksRaycasts = false;
            _all.Add(n);
            return n;
        }

        /// <summary>Gọi sau khi đã đặt máy quay.</summary>
        public void Tick(float dt, Camera cam)
        {
            _cam = cam;
            _clock += dt;
            float k = _canvas.scaleFactor > 0f ? 1f / _canvas.scaleFactor : 1f, wide = _root.rect.width;
            foreach (Item it in _all)
            {
                if (!it.On) continue;
                it.Age += dt;
                if (it.Age >= it.Life)
                {
                    it.On = false;
                    it.Rect.gameObject.SetActive(false);
                    continue;
                }
                float t = it.Age / it.Life, ease = 1f - (1f - t) * (1f - t), p = Mathf.Clamp01(it.Age / 0.12f);
                Vector3 s = cam.WorldToScreenPoint(it.World);
                float z = it.Size * Mathf.Lerp(it.Punch, 1f, p * (2f - p)), x = s.x * k + it.Drift.x * ease, edge = it.Half * it.Size + 16f;
                if (wide > edge * 2f) x = Mathf.Clamp(x, edge, wide - edge);   // bé sát mép màn: chữ vẫn nằm trọn trong màn
                it.Rect.anchoredPosition = new Vector2(x, s.y * k + it.Lift + it.Drift.y * ease);
                it.Rect.localScale = new Vector3(z, z, 1f);
                it.Group.alpha = s.z > 0f ? Mathf.Clamp01((1f - t) / 0.3f) : 0f;
            }
        }
    }
}
