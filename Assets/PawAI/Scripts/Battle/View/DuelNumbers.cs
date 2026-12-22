using System.Collections.Generic;
using PawAI.Core.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Battle.View
{
    /// <summary>
    /// Số sát thương + chữ nổi của trận Leo tháp (GDD G63), vẽ trên HUD thay chữ 3D cũ: viền đậm nên đọc được trên nền sáng, bật to rồi thu về, toả ra
    /// 2 bên cho khỏi đè nhau. Chí mạng to + vàng, bé mình mất máu thì đỏ, chiêu trúng nhiều nhịp thì cộng dồn vào 1 số.
    /// Nhãn ("Khắc hệ!", "Choáng!") có giờ nghỉ nên không lặp dồn dập, tự xếp chồng thành hàng, né chữ lớn giữa màn + dấu ! của quái (<see cref="Keep"/>) và không chui sau cụm đồng hồ ở trên (<see cref="Ceiling"/>). Chữ dùng lại xoay vòng, nằm ở canvas con để HUD chính khỏi dựng lại mỗi khung hình.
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
            public float From, Shift, Age, Life, Size, Punch, Born, Half;   // Half = nửa bề ngang chữ (chưa nhân cỡ); Shift = đang dời lên / xuống để khỏi đè nhãn khác
            public bool On, Crit, Word, Up;   // Up: đang dời lên trên để tránh (đổi chiều chỉ khi chiều kia gần hơn hẳn, khỏi nhảy qua nhảy lại)
        }

        private readonly Canvas _canvas;
        private readonly RectTransform _root;
        private readonly List<Item> _all = new List<Item>();
        private readonly Item[] _last = new Item[2];
        private readonly float[] _sum = new float[2], _heal = new float[2];
        private readonly Dictionary<string, float> _rest = new Dictionary<string, float>();
        private readonly List<Item> _words = new List<Item>(), _digits = new List<Item>();
        private readonly List<Vector4> _taken = new List<Vector4>();   // chỗ đã có chữ: tâm x, tâm y, nửa ngang, nửa cao
        private float _clock;
        private int _fan;

        /// <summary>Chỗ đã có hình / chữ khác, mỗi khung hình ghi lại trước <see cref="Tick"/>: tâm x, tâm y, nửa ngang, nửa cao (đơn vị canvas, gốc ở góc trái dưới).</summary>
        public readonly List<Vector4> Keep = new List<Vector4>();

        /// <summary>Phần trên cùng của màn dành cho thẻ máu + đồng hồ (đơn vị canvas, tính từ mép trên): nhãn không lên tới đó.</summary>
        public float Ceiling;

        /// <summary>Chừa chỗ cho 1 vật ngoài sân cao từ `low` tới `top` (dấu ! của quái).</summary>
        public void KeepWorld(Camera cam, Vector3 top, Vector3 low, float half)
        {
            Vector3 a = cam.WorldToScreenPoint(top), b = cam.WorldToScreenPoint(low);
            if (a.z <= 0f || b.z <= 0f) return;
            float k = _canvas.scaleFactor > 0f ? 1f / _canvas.scaleFactor : 1f;
            Keep.Add(new Vector4((a.x + b.x) * 0.5f * k, (a.y + b.y) * 0.5f * k, half, Mathf.Abs(a.y - b.y) * 0.5f * k));
        }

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
            it = Show(at, Number(amount), mine ? crit ? HurtHot : Hurt : crit ? Crit : Color.white, crit ? 1.12f : 0.74f, crit ? 0.95f : 0.7f, crit ? 1.9f : 1.45f, new Vector2(side * 110f, crit ? 74f : 58f));
            it.Crit = crit;
            it.From = side * 70f;   // 2 đòn sát nhau: 2 số đứng 2 bên, khỏi đọc nhầm thành 1 số
            _last[victim] = it;
        }

        /// <summary>Hồi máu: hút máu từng chút thì gom tới 3% máu tối đa mới hiện 1 số, khỏi rải "+1" khắp màn.</summary>
        public void Heal(int side, Vector3 at, float amount, float max)
        {
            side = side == 1 ? 1 : 0;
            _heal[side] += amount;
            if (_heal[side] < Mathf.Max(1f, max * 0.03f)) return;
            Show(at, "+" + Number(_heal[side]), Healed, 0.66f, 0.9f, 1.4f, new Vector2(Fan[_fan++ % Fan.Length] * 60f, 84f));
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
            Item it = Show(at, text, c, size, 1f, 1.3f, new Vector2(0f, 10f));
            it.Word = true;
        }

        /// <summary>Cất ngay 1 nhãn (có nhãn khác nói rõ hơn thay nó).</summary>
        public void Drop(string text)
        {
            foreach (Item it in _all)
                if (it.On && it.Word && it.Label.text == text) Hide(it);
        }

        /// <summary>Trận xong: mọi chữ mờ nhanh, nhường chỗ cho chữ THẮNG / THUA.</summary>
        public void Fade()
        {
            foreach (Item it in _all)
                if (it.On) it.Age = Mathf.Max(it.Age, it.Life * 0.8f);
        }

        private static void Hide(Item it)
        {
            it.On = false;
            it.Rect.gameObject.SetActive(false);
        }

        private static string Number(float v) => Mathf.Max(1, Mathf.RoundToInt(v)).ToString();

        private Item Show(Vector3 at, string text, Color c, float size, float life, float punch, Vector2 drift)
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
            it.From = it.Shift = 0f;
            it.Age = 0f;
            it.Born = _clock;
            it.Crit = it.Word = false;
            it.Up = true;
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
            _clock += dt;
            float k = _canvas.scaleFactor > 0f ? 1f / _canvas.scaleFactor : 1f, wide = _root.rect.width;
            _words.Clear();
            _digits.Clear();
            foreach (Item it in _all)
            {
                if (!it.On) continue;
                bool fresh = it.Age <= 0f;
                it.Age += dt;
                if (it.Age >= it.Life)
                {
                    Hide(it);
                    continue;
                }
                float t = it.Age / it.Life, ease = 1f - (1f - t) * (1f - t), p = Mathf.Clamp01(it.Age / 0.12f);
                Vector3 s = cam.WorldToScreenPoint(it.World);
                float z = it.Size * Mathf.Lerp(it.Punch, 1f, p * (2f - p)), x = s.x * k + it.From + it.Drift.x * ease, edge = it.Half * it.Size + 16f;
                if (wide > edge * 2f) x = Mathf.Clamp(x, edge, wide - edge);   // bé sát mép màn: chữ vẫn nằm trọn trong màn
                it.Rect.anchoredPosition = new Vector2(x, s.y * k + it.Drift.y * ease);
                it.Rect.localScale = new Vector3(z, z, 1f);
                it.Group.alpha = s.z > 0f ? Mathf.Clamp01((1f - t) / 0.3f) : 0f;
                if (s.z <= 0f) continue;
                if (fresh) it.Shift = float.NaN;   // vừa hiện: vào thẳng chỗ trống, không trượt
                if (!it.Word)
                {
                    _digits.Add(it);
                    continue;
                }
                int n = _words.Count;
                while (n > 0 && _words[n - 1].Born > it.Born) n--;
                _words.Insert(n, it);
            }
            Stack(dt);
        }

        /// <summary>Xếp nhãn: cái hiện trước giữ chỗ, cái sau dời lên hoặc xuống, bên nào gần hơn (bên trên chạm cụm đồng hồ thì phải xuống).</summary>
        private void Stack(float dt)
        {
            _taken.Clear();
            _taken.AddRange(Keep);
            float top = _root.rect.height - Ceiling;
            foreach (Item it in _words) _taken.Add(Settle(it, dt, 40f, top, float.PositiveInfinity));
            foreach (Item it in _digits) Settle(it, dt, 30f, top, 130f);   // số nhường nhãn: bay lên gặp chữ thì dừng ngay dưới chữ
        }

        /// <summary>Dời 1 chữ tới chỗ trống gần nhất; phải dời quá `most` thì thôi, để nguyên. Trả về chỗ nó chiếm.</summary>
        private Vector4 Settle(Item it, float dt, float height, float top, float most)
        {
            Vector2 at = it.Rect.anchoredPosition;
            float half = it.Half * it.Size, tall = height * it.Size;
            float up = Free(at, half, tall, 1f, top), down = Free(at, half, tall, -1f, top);
            bool fresh = float.IsNaN(it.Shift);
            it.Up = Mathf.Abs(up) <= Mathf.Abs(down) + (fresh ? 0f : it.Up ? 50f : -50f);
            float move = it.Up ? up : down;
            if (Mathf.Abs(move) > most) move = 0f;
            it.Shift = fresh ? move : Mathf.MoveTowards(it.Shift, move, dt * Mathf.Max(900f, Mathf.Abs(move - it.Shift) * 18f));   // đang bị che thì chui ra thật nhanh
            at.y += it.Shift;
            it.Rect.anchoredPosition = at;
            return new Vector4(at.x, at.y, half, tall);
        }

        /// <summary>Dời theo 1 chiều bao nhiêu thì hết đè lên chỗ đã có; vô cực = chiều đó hết chỗ.</summary>
        private float Free(Vector2 at, float half, float tall, float way, float top)
        {
            float move = Mathf.Min(0f, top - tall - at.y);
            for (int turn = 0; turn < _taken.Count; turn++)
            {
                bool clear = true;
                foreach (Vector4 o in _taken)
                {
                    if (Mathf.Abs(at.x - o.x) >= half + o.z || Mathf.Abs(at.y + move - o.y) >= tall + o.w - 0.5f) continue;
                    move = o.y + way * (tall + o.w) - at.y;
                    clear = false;
                }
                if (clear) break;
            }
            return way > 0f && at.y + move + tall > top + 1f ? float.PositiveInfinity : move;
        }
    }
}
