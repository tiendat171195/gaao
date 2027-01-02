using System.Text;
using PawAI.Core;
using PawAI.Core.Unity;
using PawAI.Pet;
using PawAI.Pet.View;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Bong bóng trên đầu bé (Phase 13.1-13.2), chỉ là hình:
    ///  * bong bóng nói: câu ngắn của bé (ChatterService) trên nền giấy, nảy ra, tự tắt sau vài giây;
    ///  * bong bóng mong muốn: đám mây suy nghĩ chứa hình điều bé đang mong (quả, đồ chơi, bồn tắm, trái tim, dấu chân,
    ///    ngôi sao, trăng ngủ, rương kho báu, bát món nấu). Sắp hết giờ thì nhấp nháy. Khi bé đang nói thì thu lại.
    ///    Làm đúng: bong bóng phồng lên vỡ. Quá hạn: bong bóng xẹp xuống;
    ///  * mây suy nghĩ (G104, <see cref="ThoughtCloud"/>): bé đang nghĩ gì, vì sao; hiện thì bong bóng mong muốn nhường chỗ.
    /// 28/12 (Dat: "suy nghĩ đừng cho hiện shadow"): trước đây là các khối cầu 3D trong vườn nên đổ bóng xuống cỏ, và bị màu cảnh (tone mapping)
    /// kéo từ trắng thành xám. Giờ vẽ trên lớp giao diện (dưới HUD), bám theo đầu bé trên màn hình: không bóng, màu giấy đúng như các thẻ.
    /// </summary>
    public sealed class PetTalkView : MonoBehaviour
    {
        private const int WrapChars = 20;

        /// <summary>Cỡ chữ câu nói, dấu nhỏ (khung UI rộng 1080).</summary>
        private const int TextSize = 36;

        /// <summary>Khoảng cách camera chuẩn: gần hơn thì bong bóng to theo bé, xa hơn thì nhỏ lại chút (chữ vẫn đọc được).</summary>
        private const float RefDistance = 12.5f;

        /// <summary>Lớp giao diện của bong bóng: dưới HUD vườn (45), HUD đi dạo (40) và mọi thẻ.</summary>
        private const int Order = 30;

        private PetController _pet;
        private IPetAvatar _avatar;

        /// <summary>Thân bé đang theo: bé trong vườn, hoặc bé ở màn đi dạo (BindAvatar).</summary>
        private IPetAvatar Avatar => _pet != null ? _pet.Avatar : _avatar;
        private Camera _cam;
        private Canvas _canvas;
        private RectTransform _area, _say, _wish, _icon;
        private Text _sayText;
        private float _sayT = -1f, _sayFor, _wishScale, _wishPop = -1f, _expiringFor;
        private bool _wishGone, _wishDone, _emoting;

        private ThoughtCloud _cloud;

        /// <summary>Bạn chạm đám mây suy nghĩ / mây đã tan (GardenLife nối ThoughtService).</summary>
        public System.Action ThoughtTapped { get; set; }
        public System.Action<PetThought> ThoughtFaded { get; set; }

        /// <summary>Đám mây suy nghĩ (ảnh xem thử dùng).</summary>
        public ThoughtCloud Cloud => _cloud;

        /// <summary>Đang có câu nói trên đầu bé không.</summary>
        public bool Speaking => _sayT >= 0f;

        public static PetTalkView Create(Transform parent)
        {
            var go = new GameObject("PetTalk");
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<PetTalkView>();
            v._area = Ui.Canvas("PetTalkCanvas", Order, out v._canvas, go.transform);
            v.BuildSay();
            v._cloud = new ThoughtCloud(v._area, () => v.ThoughtTapped?.Invoke()) { Faded = t => v.ThoughtFaded?.Invoke(t) };
            return v;
        }

        /// <summary>Bé đang theo (thú mới / trứng nở thì gắn lại).</summary>
        public void Bind(PetController pet)
        {
            _pet = pet;
            _avatar = null;
            if (pet != null) return;
            HideSay();
            _cloud.Clear();
            if (_wish == null) return;   // không còn bé để theo: bỏ bong bóng ngay (không chờ xẹp)
            Destroy(_wish.gameObject);
            _wish = null;
        }

        /// <summary>Dạo cùng bé: theo thân bé ở màn đi dạo (không có PetController). null = thôi theo.</summary>
        public void BindAvatar(IPetAvatar avatar)
        {
            _pet = null;
            _avatar = avatar;
            if (avatar == null) HideSay();
        }

        // ------------------------------------------------------------------ câu nói

        /// <summary>
        /// Phase 27 mốc 4: bé "nói" 1 lần. Có câu của bộ não LLM thì hiện câu + kêu khẽ; không có thì chỉ kêu đúng loài +
        /// 1 dấu nhỏ trên đầu (♪ ♥ ? …). Bé không có câu nào viết sẵn trong code.
        /// </summary>
        public void Voice(PetLine line, float seconds = 3.2f)
        {
            if (Avatar == null) return;
            PetVoicePlayer.Play(line.Mood, line.Spoken ? 0.3f : 0.5f);
            if (line.Spoken) Say(line.Text, seconds);
            else if (!line.Quiet) Emote(PetVoices.Glyph(line.Mood));
        }

        /// <summary>Dấu nhỏ trên đầu (bé chỉ kêu): hiện ngắn hơn câu nói.</summary>
        public void Emote(string glyph)
        {
            if (string.IsNullOrEmpty(glyph) || Avatar == null || (Speaking && !_emoting)) return;   // đang nói câu thật thì thôi
            Say(glyph, 0f);
            _sayFor = 1.4f;
            _emoting = true;
        }

        /// <summary>Bé nói 1 câu (null / rỗng = thôi). Câu mới thay câu đang nói.</summary>
        public void Say(string text, float seconds = 3.2f)
        {
            if (string.IsNullOrEmpty(text) || Avatar == null) return;
            _emoting = false;
            _sayText.text = Wrap(text, WrapChars, out int lines, out int longest);
            float h = lines * TextSize * 1.3f + 34f;
            float w = Mathf.Max(h + 10f, longest * TextSize * 0.56f + 60f);
            _say.sizeDelta = new Vector2(w, h);
            _sayFor = Mathf.Clamp(seconds + 0.06f * text.Length, 2.5f, 6f);   // câu dài thì đứng lâu hơn
            _sayT = 0f;
            _say.gameObject.SetActive(true);
        }

        private void HideSay()
        {
            _sayT = -1f;
            if (_say != null) _say.gameObject.SetActive(false);
        }

        /// <summary>Xuống dòng theo từ, mỗi dòng tối đa `max` ký tự.</summary>
        public static string Wrap(string text, int max, out int lines, out int longest)
        {
            var sb = new StringBuilder();
            int line = 0;
            lines = 1;
            longest = 0;
            foreach (string word in text.Split(' '))
            {
                if (word.Length == 0) continue;
                if (line > 0 && line + 1 + word.Length > max)
                {
                    sb.Append('\n');
                    lines++;
                    longest = Mathf.Max(longest, line);
                    line = 0;
                }
                else if (line > 0)
                {
                    sb.Append(' ');
                    line++;
                }
                sb.Append(word);
                line += word.Length;
            }
            longest = Mathf.Max(longest, line);
            return sb.ToString();
        }

        // ------------------------------------------------------------------ suy nghĩ (G104)

        /// <summary>Mây suy nghĩ riêng của từng bé: chấm "đang nghĩ" theo màu mắt, nhịp theo tính cách.</summary>
        public void Nature(Color eye, Personality p)
        {
            _cloud.Eye = eye;
            _cloud.Nature = p;
        }

        /// <summary>Bé đang nghĩ `t` (null = thôi). `busy` = bộ não AI đang chạy thật: hiện 3 chấm.</summary>
        public void Think(PetThought t, bool busy)
        {
            if (Avatar != null || t == null) _cloud.Show(t, busy);
        }

        // ------------------------------------------------------------------ mong muốn

        /// <summary>Bé nghĩ ra mong muốn (bong bóng nảy ra). null = bỏ bong bóng.</summary>
        public void ShowWish(WishState wish)
        {
            if (wish == null)
            {
                ClearWish(false);
                return;
            }
            if (_wish != null) Destroy(_wish.gameObject);
            _wish = BuildWish(wish);
            _wishScale = 0f;
            _wishPop = 0f;
            _wishGone = false;
            _wishDone = false;
        }

        /// <summary>Hết mong muốn: `done` = bạn làm đúng (vỡ thành tim, phần tim do PetController), false = quá hạn (xẹp xuống).</summary>
        public void ClearWish(bool done)
        {
            if (_wish == null) return;
            _wishGone = true;
            _wishDone = done;
            _wishPop = 0f;
        }

        /// <summary>Còn bao nhiêu giây thì mong muốn hết hạn (dưới 2 phút: bong bóng nhấp nháy giục bạn).</summary>
        public void SetSecondsLeft(double seconds) => _expiringFor = seconds > 0 && seconds < 120 ? 1f : 0f;

        // ------------------------------------------------------------------ chạy mỗi frame

        private void LateUpdate()
        {
            if (_cam == null) _cam = Camera.main;
            IPetAvatar avatar = Avatar;
            if (avatar == null)
            {
                if (_say != null && _say.gameObject.activeSelf) HideSay();
                if (_cloud.Visible) _cloud.Clear();
                return;
            }
            float dt = Time.deltaTime;
            Vector3 head = avatar.HeadTop;
            bool sleeping = _pet != null && (_pet.IsSleeping || _pet.InCeremony);   // lễ tiến hóa: không che bé bằng bong bóng
            bool seen = OnScreen(head, out Vector2 at, out float zoom);

            if (_sayT >= 0f)
            {
                _sayT += dt;
                float s = _sayT < 0.18f ? EaseOutBack(_sayT / 0.18f)
                        : _sayT < _sayFor ? 1f
                        : 1f - Mathf.Clamp01((_sayT - _sayFor) / 0.2f);
                _say.localScale = Vector3.one * (seen ? s * zoom : 0f);
                _say.anchoredPosition = at + new Vector2(0f, (44f + _say.sizeDelta.y * 0.5f) * zoom + Mathf.Sin(_sayT * 3f) * 2f);
                if (_sayT >= _sayFor + 0.2f || sleeping) HideSay();
            }

            _cloud.Tick(dt, at, zoom, seen, sleeping || Speaking, _area.rect.width * 0.5f);

            if (_wish == null) return;
            float goal = _wishGone || sleeping || Speaking || _cloud.Visible ? 0f : 1f;
            if (_wishGone)
            {
                _wishPop += dt;
                float t = Mathf.Clamp01(_wishPop / (_wishDone ? 0.25f : 0.5f));
                _wishScale = _wishDone ? 1f + 0.35f * t : 1f - t;   // làm đúng: phồng lên rồi vỡ; quá hạn: xẹp
                if (t >= 1f)
                {
                    Destroy(_wish.gameObject);
                    _wish = null;
                    return;
                }
            }
            else if (_wishPop >= 0f && _wishPop < 0.25f)
            {
                _wishPop += dt;
                _wishScale = EaseOutBack(Mathf.Clamp01(_wishPop / 0.25f));
            }
            else _wishScale = Mathf.MoveTowards(_wishScale, goal, dt * 4f);
            float pulse = _expiringFor > 0f && !_wishGone ? 1f + Mathf.Sin(Time.time * 9f) * 0.07f : 1f;
            _wish.localScale = Vector3.one * (_wishScale * pulse * zoom);
            _wish.gameObject.SetActive(seen && _wishScale > 0.01f);
            _wish.anchoredPosition = at + new Vector2(-WishTail.x, -WishTail.y + 14f + Mathf.Sin(Time.time * 2.2f) * 3f) * zoom;   // chấm nhỏ nhất nằm sát đầu bé
            if (_icon != null) _icon.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 2.6f) * 8f);   // hình lắc lư
        }

        /// <summary>Đầu bé nằm ở đâu trên màn hình (đơn vị giao diện, tính từ tâm vùng an toàn); false = sau lưng camera.</summary>
        private bool OnScreen(Vector3 world, out Vector2 at, out float zoom) => OnScreen(_cam, _area, world, out at, out zoom);

        /// <summary>Điểm trong cảnh → chỗ trên giao diện + mức phóng theo độ xa (dùng chung với mây của 2 bé lúc thăm vườn, G113).</summary>
        public static bool OnScreen(Camera cam, RectTransform area, Vector3 world, out Vector2 at, out float zoom)
        {
            at = Vector2.zero;
            zoom = 1f;
            if (cam == null || area == null) return false;
            Vector3 p = cam.WorldToScreenPoint(world);
            if (p.z <= 0.1f) return false;
            zoom = Mathf.Clamp(RefDistance / p.z, 0.8f, 1.3f);
            Vector3 l = area.InverseTransformPoint(new Vector3(p.x, p.y, 0f));   // canvas phủ màn hình: toạ độ thế giới của giao diện = điểm ảnh
            at = new Vector2(l.x, l.y);
            return true;
        }

        private static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            float u = t - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }

        // ------------------------------------------------------------------ dựng hình

        private static readonly Color Rim = Prim.Hex("#B98A54");

        private void BuildSay()
        {
            _say = Ui.Place(Ui.Node(_area, "Say"), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(200f, 80f));
            Image rim = Ui.Rounded(_say, Rim, 34f, "Rim");
            Ui.Stretch(rim.rectTransform, -4f, -4f, -4f, -4f);
            Tail(_say, Rim, 30f, -2f);
            Ui.Stretch(Ui.Rounded(_say, UiTheme.Card, 30f, "Paper").rectTransform);
            Tail(_say, UiTheme.Card, 22f, 2f);
            _sayText = Ui.Label(_say, "", TextSize, UiTheme.Ink, TextAnchor.MiddleCenter, true);
            _sayText.horizontalOverflow = HorizontalWrapMode.Overflow;
            Ui.Stretch(_sayText.rectTransform, 12f, 6f, 12f, 6f);
            _say.gameObject.SetActive(false);
        }

        /// <summary>Đuôi nhọn chỉ xuống bé: hình vuông xoay 45 độ, nửa trên chìm trong thân bong bóng.</summary>
        private static void Tail(RectTransform parent, Color color, float size, float y)
        {
            Image t = Ui.Img(parent, null, color, "Tail");
            Ui.Place(t.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, y), new Vector2(size, size));
            t.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        }

        /// <summary>Đám mây suy nghĩ: các cục tròn (tâm x, y + rộng, cao) và 2 chấm nhỏ dẫn xuống đầu bé. Khung UI rộng 1080.</summary>
        private static readonly Vector4[] Puffs =
        {
            new Vector4(0f, 0f, 138f, 112f), new Vector4(-52f, 14f, 84f, 80f), new Vector4(50f, 18f, 90f, 82f), new Vector4(-4f, 34f, 92f, 74f),
            new Vector4(-40f, -24f, 80f, 66f), new Vector4(40f, -24f, 80f, 66f),
            new Vector4(52f, -80f, 28f, 28f), new Vector4(74f, -108f, 17f, 17f),
        };

        private static readonly Vector2 WishTail = new Vector2(74f, -108f);

        private RectTransform BuildWish(WishState w)
        {
            RectTransform b = Ui.Place(Ui.Node(_area, "Wish"), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(180f, 150f));
            b.SetAsFirstSibling();   // câu nói nằm trên
            foreach (Vector4 p in Puffs) Puff(b, p, Rim, 3.5f);   // viền nâu mảnh của cả đám mây trước, giấy đè lên sau
            foreach (Vector4 p in Puffs) Puff(b, p, UiTheme.Card, 0f);
            Image icon = Ui.Art(b, IconOf(w), UiTheme.InkAccent, 78f);
            _icon = Ui.Place(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), icon.rectTransform.sizeDelta);
            b.localScale = Vector3.zero;
            return b;
        }

        private static void Puff(RectTransform parent, Vector4 p, Color color, float grow) =>
            Ui.Place(Ui.Img(parent, UiSprites.Dot(), color, "Puff").rectTransform, new Vector2(0.5f, 0.5f), new Vector2(p.x, p.y), new Vector2(p.z + grow * 2f, p.w + grow * 2f));

        /// <summary>Hình điều bé mong.</summary>
        public static UiIcon IconOf(WishState w)
        {
            switch (w.Kind)
            {
                case WishKind.Fruit: return FarmView.CropIcon((CropKind)Mathf.Max(0, w.Value));
                case WishKind.Toy: return (ToyKind)w.Value == ToyKind.Feather ? UiIcon.Feather : (ToyKind)w.Value == ToyKind.Bubbles ? UiIcon.BubbleToy : UiIcon.Ball;
                case WishKind.Bath: return UiIcon.Bath;
                case WishKind.Cuddle: return UiIcon.Heart;
                case WishKind.Walk: return UiIcon.Outing;
                case WishKind.Trick: return UiIcon.Star;
                case WishKind.Nap: return UiIcon.Moon;
                case WishKind.Treasure: return UiIcon.Chest;
                default: return UiIcon.Bowl;   // món nấu
            }
        }

        internal static string DishColor(int dish)
        {
            if (dish < 0 || dish >= DishBook.Count) return "#E9A04A";
            switch (DishBook.First((DishKind)dish))
            {
                case CropKind.Strawberry: return "#E35D6A";
                case CropKind.Blueberry: return "#5C6FD1";
                case CropKind.Carrot: return "#F08A2E";
                default: return "#E9A04A";
            }
        }
    }
}
