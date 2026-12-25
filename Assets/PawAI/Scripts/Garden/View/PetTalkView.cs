using System.Text;
using PawAI.Core;
using PawAI.Core.Unity;
using PawAI.Pet;
using PawAI.Pet.View;
using UnityEngine;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Bong bóng trên đầu bé (Phase 13.1-13.2), chỉ là hình:
    ///  * bong bóng nói: câu ngắn của bé (ChatterService) trên nền trắng, nảy ra, tự tắt sau vài giây;
    ///  * bong bóng mong muốn: đám mây suy nghĩ chứa hình điều bé đang mong (quả, đồ chơi, bồn tắm, trái tim, dấu chân,
    ///    ngôi sao, trăng ngủ, rương kho báu, bát món nấu). Sắp hết giờ thì nhấp nháy. Khi bé đang nói thì thu lại.
    ///    Làm đúng: bong bóng vỡ thành tim. Quá hạn: bong bóng xẹp xuống.
    /// Không phải con của thú (thú xoay thì bong bóng không xoay theo), luôn quay mặt về camera, chữ tiếng Việt có dấu.
    /// </summary>
    public sealed class PetTalkView : MonoBehaviour
    {
        private const int WrapChars = 20;
        private const float TextHeight = 0.1f;

        /// <summary>Khoảng cách camera chuẩn: xa hơn thì bong bóng to theo để chữ vẫn đọc được.</summary>
        private const float RefDistance = 12.5f;

        private PetController _pet;
        private IPetAvatar _avatar;

        /// <summary>Thân bé đang theo: bé trong vườn, hoặc bé ở màn đi dạo (BindAvatar).</summary>
        private IPetAvatar Avatar => _pet != null ? _pet.Avatar : _avatar;
        private Camera _cam;
        private Transform _say, _sayPlate, _sayCapL, _sayCapR, _sayTail, _wish, _icon;
        private TextMesh _sayText;
        private float _sayT = -1f, _sayFor, _wishScale, _wishPop = -1f, _expiringFor;
        private bool _wishGone, _wishDone, _emoting;

        /// <summary>Đang có câu nói trên đầu bé không.</summary>
        public bool Speaking => _sayT >= 0f;

        public static PetTalkView Create(Transform parent)
        {
            var go = new GameObject("PetTalk");
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<PetTalkView>();
            v.BuildSay();
            return v;
        }

        /// <summary>Bé đang theo (thú mới / trứng nở thì gắn lại).</summary>
        public void Bind(PetController pet)
        {
            _pet = pet;
            _avatar = null;
            if (pet != null) return;
            HideSay();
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
            float h = lines * TextHeight * 1.32f + 0.1f;
            float w = Mathf.Max(h + 0.12f, longest * TextHeight * 0.55f + 0.2f);   // chữ đậm rộng khoảng 0,55 cỡ chữ
            _sayPlate.localScale = new Vector3(Mathf.Max(0.01f, w - h), h, 0.03f);   // giữa vuông + 2 đầu tròn = viên thuốc
            _sayCapL.localScale = new Vector3(h, 0.015f, h);
            _sayCapR.localScale = new Vector3(h, 0.015f, h);
            _sayCapL.localPosition = new Vector3(-(w - h) * 0.5f, 0f, 0f);
            _sayCapR.localPosition = new Vector3((w - h) * 0.5f, 0f, 0f);
            _sayTail.localPosition = new Vector3(-0.05f, -h * 0.5f - 0.02f, 0f);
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
                return;
            }
            float dt = Time.deltaTime;
            Vector3 head = avatar.HeadTop;
            bool sleeping = _pet != null && (_pet.IsSleeping || _pet.InCeremony);   // lễ tiến hóa: không che bé bằng bong bóng
            Vector3 right = _cam != null ? _cam.transform.right : Vector3.right;
            float zoom = _cam != null ? Mathf.Clamp(Vector3.Distance(_cam.transform.position, head) / RefDistance, 0.75f, 1.6f) : 1f;

            if (_sayT >= 0f)
            {
                _sayT += dt;
                float s = _sayT < 0.18f ? EaseOutBack(_sayT / 0.18f)
                        : _sayT < _sayFor ? 1f
                        : 1f - Mathf.Clamp01((_sayT - _sayFor) / 0.2f);
                _say.localScale = Vector3.one * (s * zoom);
                _say.position = head + Vector3.up * ((0.3f + _sayPlate.localScale.y * 0.5f) * zoom + Mathf.Sin(_sayT * 3f) * 0.012f);
                Billboard(_say);
                if (_sayT >= _sayFor + 0.2f || sleeping) HideSay();
            }

            if (_wish == null) return;
            float goal = _wishGone || sleeping || Speaking ? 0f : 1f;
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
            _wish.gameObject.SetActive(_wishScale > 0.01f);
            _wish.position = head + Vector3.up * ((0.3f + Mathf.Sin(Time.time * 2.2f) * 0.02f) * zoom) - right * (0.3f * zoom);
            Billboard(_wish);
            if (_icon != null) _icon.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 2.6f) * 8f);   // hình lắc lư
        }

        private void Billboard(Transform t)
        {
            if (_cam == null) return;
            Vector3 d = t.position - _cam.transform.position;
            if (d.sqrMagnitude > 1e-6f) t.rotation = Quaternion.LookRotation(d);
        }

        private static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            float u = t - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }

        // ------------------------------------------------------------------ dựng hình (mặt trước hướng -Z, phía camera)

        private static Material Paper => MaterialFactory.Glow(new Color(0.97f, 0.96f, 0.93f));   // không nhận ánh sáng: tối / mưa vẫn trắng

        private void BuildSay()
        {
            _say = Prim.Group(transform, "Say");
            GameObject plate = Prim.Make(PrimitiveType.Cube, _say, Vector3.zero, Vector3.one, Color.white);
            plate.GetComponent<Renderer>().sharedMaterial = Paper;
            _sayPlate = plate.transform;
            _sayCapL = Cap(_say);
            _sayCapR = Cap(_say);
            GameObject tail = Prim.Make(PrimitiveType.Cube, _say, Vector3.zero, new Vector3(0.07f, 0.07f, 0.03f), Color.white,
                                        rotation: Quaternion.Euler(0f, 0f, 45f));
            tail.GetComponent<Renderer>().sharedMaterial = Paper;
            _sayTail = tail.transform;
            _sayText = MemorialView.Text3D(_say, new Vector3(0f, 0f, -0.02f), "", TextHeight, new Color(0.24f, 0.19f, 0.2f), FontStyle.Bold);
            _say.gameObject.SetActive(false);
        }

        /// <summary>Đầu tròn của bong bóng nói: hình trụ dẹt, mặt tròn quay về camera.</summary>
        private static Transform Cap(Transform parent)
        {
            GameObject c = Prim.Make(PrimitiveType.Cylinder, parent, Vector3.zero, Vector3.one, Color.white, rotation: Quaternion.Euler(90f, 0f, 0f));
            c.GetComponent<Renderer>().sharedMaterial = Paper;
            return c.transform;
        }

        private Transform BuildWish(WishState w)
        {
            Transform b = Prim.Group(transform, "Wish");
            // đám mây suy nghĩ: 5 cục tròn + 2 chấm nhỏ dẫn xuống đầu bé
            (float x, float y, float w, float h)[] puffs =
            {
                (0f, 0f, 0.36f, 0.3f), (-0.13f, 0.06f, 0.2f, 0.2f), (0.13f, 0.07f, 0.22f, 0.2f), (-0.1f, -0.08f, 0.2f, 0.17f), (0.11f, -0.08f, 0.2f, 0.17f),
            };
            foreach ((float x, float y, float w, float h) p in puffs) Puff(b, new Vector3(p.x, p.y, 0f), new Vector3(p.w, p.h, 0.08f));
            Puff(b, new Vector3(0.16f, -0.2f, 0f), new Vector3(0.075f, 0.075f, 0.04f));
            Puff(b, new Vector3(0.23f, -0.28f, 0f), new Vector3(0.045f, 0.045f, 0.03f));
            _icon = Prim.Group(b, "Icon", new Vector3(0f, 0f, -0.06f));
            BuildIcon(_icon, w);
            b.localScale = Vector3.zero;
            return b;
        }

        private static void Puff(Transform parent, Vector3 pos, Vector3 scale)
        {
            GameObject g = Prim.Make(PrimitiveType.Sphere, parent, pos, scale, Color.white);
            g.GetComponent<Renderer>().sharedMaterial = Paper;
        }

        /// <summary>Hình điều bé mong (khối cơ bản, cỡ khoảng 0,16 m).</summary>
        private static void BuildIcon(Transform i, WishState w)
        {
            switch (w.Kind)
            {
                case WishKind.Fruit: Fruit(i, (CropKind)Mathf.Max(0, w.Value)); break;
                case WishKind.Toy: Toy(i, (ToyKind)w.Value); break;
                case WishKind.Bath:
                    S(i, new Vector3(0f, -0.02f, 0f), new Vector3(0.1f, 0.1f, 0.04f), "#8FD3F4", 0.85f);   // bọt xà phòng
                    S(i, new Vector3(-0.06f, 0.04f, 0f), new Vector3(0.07f, 0.07f, 0.04f), "#B9E6FA", 0.85f);
                    S(i, new Vector3(0.06f, 0.05f, 0f), new Vector3(0.055f, 0.055f, 0.04f), "#D6F1FC", 0.85f);
                    S(i, new Vector3(0.025f, -0.065f, -0.01f), new Vector3(0.04f, 0.04f, 0.03f), "#6EC3EC", 0.85f);
                    break;
                case WishKind.Cuddle: Heart(i, Prim.Hex("#FF6F91"), 1f); break;
                case WishKind.Walk:   // dấu chân
                    S(i, new Vector3(0f, -0.03f, 0f), new Vector3(0.085f, 0.07f, 0.03f), "#7A5A44", 0.2f);
                    for (int k = 0; k < 4; k++)
                    {
                        float a = Mathf.Lerp(-55f, 55f, k / 3f) * Mathf.Deg2Rad;
                        S(i, new Vector3(Mathf.Sin(a) * 0.07f, 0.03f + Mathf.Cos(a) * 0.035f, 0f), new Vector3(0.032f, 0.036f, 0.025f), "#7A5A44", 0.2f);
                    }
                    break;
                case WishKind.Trick: Star(i, Prim.Hex("#F6C945")); break;
                case WishKind.Nap:   // trăng khuyết (cục tròn giấy che bớt) + chữ z
                    S(i, Vector3.zero, new Vector3(0.12f, 0.12f, 0.04f), "#F2D36B", 0.4f);
                    GameObject cut = Prim.Make(PrimitiveType.Sphere, i, new Vector3(0.045f, 0.03f, -0.012f), new Vector3(0.105f, 0.105f, 0.03f), Color.white);
                    cut.GetComponent<Renderer>().sharedMaterial = Paper;
                    C(i, new Vector3(0.075f, 0.065f, -0.04f), new Vector3(0.045f, 0.01f, 0.01f), "#6C7BB8", 0f);   // chữ z trước mặt trăng
                    C(i, new Vector3(0.075f, 0.035f, -0.04f), new Vector3(0.045f, 0.01f, 0.01f), "#6C7BB8", 0f);
                    C(i, new Vector3(0.075f, 0.05f, -0.04f), new Vector3(0.05f, 0.009f, 0.01f), "#6C7BB8", 40f);
                    break;
                case WishKind.Treasure:   // rương nhỏ có đai vàng
                    C(i, new Vector3(0f, -0.02f, 0f), new Vector3(0.15f, 0.08f, 0.06f), "#9A6235", 0f);
                    C(i, new Vector3(0f, 0.04f, 0f), new Vector3(0.155f, 0.045f, 0.065f), "#B5763F", 0f);
                    C(i, new Vector3(0f, 0.01f, -0.032f), new Vector3(0.03f, 0.13f, 0.01f), "#F2C84B", 0f);
                    C(i, new Vector3(0f, 0.005f, -0.04f), new Vector3(0.03f, 0.03f, 0.01f), "#FFE27A", 0f);
                    break;
                default:   // món nấu: bát + khói thơm
                    S(i, new Vector3(0f, -0.035f, 0f), new Vector3(0.16f, 0.08f, 0.05f), "#F4EBDD", 0.5f);
                    S(i, new Vector3(0f, -0.005f, -0.005f), new Vector3(0.13f, 0.03f, 0.04f), DishColor(w.Value), 0.6f);
                    for (int k = 0; k < 3; k++)
                        S(i, new Vector3(-0.04f + 0.04f * k, 0.045f + 0.012f * (k % 2), 0f), new Vector3(0.018f, 0.05f, 0.01f), "#DDE3EA", 0.3f);
                    break;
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

        private static void Fruit(Transform i, CropKind kind)
        {
            switch (kind)
            {
                case CropKind.Strawberry:
                    S(i, new Vector3(0f, -0.01f, 0f), new Vector3(0.11f, 0.13f, 0.05f), "#E2463F", 0.55f);
                    for (int k = 0; k < 3; k++)
                        S(i, new Vector3(-0.03f + 0.03f * k, -0.01f + 0.025f * (k % 2), -0.026f), new Vector3(0.012f, 0.014f, 0.006f), "#F7E08A", 0.3f);
                    S(i, new Vector3(0f, 0.06f, 0f), new Vector3(0.08f, 0.025f, 0.03f), "#4CAF50", 0.3f);
                    break;
                case CropKind.Carrot:
                    S(i, new Vector3(0f, -0.01f, 0f), new Vector3(0.06f, 0.15f, 0.05f), "#F08A2E", 0.4f, Quaternion.Euler(0f, 0f, -25f));
                    S(i, new Vector3(0.03f, 0.075f, 0f), new Vector3(0.02f, 0.06f, 0.015f), "#4CAF50", 0.3f, Quaternion.Euler(0f, 0f, -45f));
                    S(i, new Vector3(0.045f, 0.06f, 0f), new Vector3(0.02f, 0.055f, 0.015f), "#5DBB63", 0.3f, Quaternion.Euler(0f, 0f, -80f));
                    break;
                case CropKind.Blueberry:
                    S(i, new Vector3(-0.035f, -0.025f, 0f), new Vector3(0.075f, 0.075f, 0.05f), "#4A5BC4", 0.6f);
                    S(i, new Vector3(0.04f, -0.02f, 0f), new Vector3(0.07f, 0.07f, 0.05f), "#5668D0", 0.6f);
                    S(i, new Vector3(0f, 0.035f, -0.005f), new Vector3(0.075f, 0.075f, 0.05f), "#3E4FB5", 0.6f);
                    S(i, new Vector3(0f, 0.07f, 0f), new Vector3(0.03f, 0.015f, 0.02f), "#4CAF50", 0.3f);
                    break;
                default:   // bí ngô
                    S(i, new Vector3(0f, -0.01f, 0f), new Vector3(0.15f, 0.11f, 0.06f), "#F28C28", 0.35f);
                    S(i, new Vector3(-0.04f, -0.01f, -0.01f), new Vector3(0.06f, 0.1f, 0.05f), "#E87B1E", 0.35f);
                    S(i, new Vector3(0.04f, -0.01f, -0.01f), new Vector3(0.06f, 0.1f, 0.05f), "#E87B1E", 0.35f);
                    C(i, new Vector3(0f, 0.055f, 0f), new Vector3(0.016f, 0.03f, 0.016f), "#6B4A2B", 0f);
                    break;
            }
        }

        private static void Toy(Transform i, ToyKind kind)
        {
            switch (kind)
            {
                case ToyKind.Feather:   // cần lông vũ
                    C(i, new Vector3(-0.02f, -0.02f, 0f), new Vector3(0.012f, 0.15f, 0.012f), "#B5763F", -30f);
                    S(i, new Vector3(0.035f, 0.055f, 0f), new Vector3(0.04f, 0.1f, 0.02f), "#F06FA8", 0.4f, Quaternion.Euler(0f, 0f, -35f));
                    S(i, new Vector3(0.055f, 0.03f, -0.005f), new Vector3(0.035f, 0.08f, 0.02f), "#8E6FF0", 0.4f, Quaternion.Euler(0f, 0f, -70f));
                    break;
                case ToyKind.Bubbles:
                    foreach ((float x, float y, float d) p in new[] { (-0.04f, -0.03f, 0.08f), (0.045f, 0.01f, 0.065f), (-0.01f, 0.06f, 0.05f) })
                    {
                        S(i, new Vector3(p.x, p.y, 0f), new Vector3(p.d, p.d, 0.03f), "#BDEBFF", 0.95f);
                        S(i, new Vector3(p.x - p.d * 0.2f, p.y + p.d * 0.2f, -0.016f), new Vector3(p.d * 0.25f, p.d * 0.25f, 0.01f), "#FFFFFF", 0.9f);
                    }
                    break;
                default:   // bóng đỏ trắng
                    S(i, Vector3.zero, new Vector3(0.13f, 0.13f, 0.06f), "#E8574F", 0.5f);
                    C(i, new Vector3(0f, 0f, -0.032f), new Vector3(0.135f, 0.028f, 0.01f), "#FFFFFF", 0f);
                    S(i, new Vector3(-0.03f, 0.035f, -0.03f), new Vector3(0.025f, 0.02f, 0.01f), "#FFFFFF", 0.9f);
                    break;
            }
        }

        private static void Heart(Transform i, Color c, float s)
        {
            Prim.Make(PrimitiveType.Sphere, i, new Vector3(-0.034f, 0.025f, 0f) * s, Vector3.one * 0.075f * s, c, smoothness: 0.6f);
            Prim.Make(PrimitiveType.Sphere, i, new Vector3(0.034f, 0.025f, 0f) * s, Vector3.one * 0.075f * s, c, smoothness: 0.6f);
            Prim.Make(PrimitiveType.Cube, i, new Vector3(0f, -0.012f, 0f) * s, new Vector3(0.068f, 0.068f, 0.05f) * s, c, smoothness: 0.6f,
                      rotation: Quaternion.Euler(0f, 0f, 45f));
        }

        /// <summary>Ngôi sao 5 cánh: 5 khối thuôn xòe ra từ tâm.</summary>
        private static void Star(Transform i, Color c)
        {
            Prim.Make(PrimitiveType.Sphere, i, Vector3.zero, new Vector3(0.06f, 0.06f, 0.035f), c, smoothness: 0.6f);
            for (int k = 0; k < 5; k++)
            {
                float a = k * 72f;
                Vector3 dir = Quaternion.Euler(0f, 0f, a) * Vector3.up;
                Prim.Make(PrimitiveType.Sphere, i, dir * 0.045f, new Vector3(0.036f, 0.085f, 0.03f), c, smoothness: 0.6f,
                          rotation: Quaternion.Euler(0f, 0f, a));
            }
        }

        private static void S(Transform p, Vector3 pos, Vector3 scale, string hex, float smooth, Quaternion? rot = null) =>
            Prim.Make(PrimitiveType.Sphere, p, pos, scale, Prim.Hex(hex), smoothness: smooth, rotation: rot);

        private static void C(Transform p, Vector3 pos, Vector3 scale, string hex, float angle) =>
            Prim.Make(PrimitiveType.Cube, p, pos, scale, Prim.Hex(hex), rotation: Quaternion.Euler(0f, 0f, angle));
    }
}
