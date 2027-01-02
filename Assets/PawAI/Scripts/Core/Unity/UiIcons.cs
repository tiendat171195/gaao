using System.Collections.Generic;
using UnityEngine;

namespace PawAI.Core.Unity
{
    /// <summary>Icon vẽ bằng code (Phase 18): màu trắng, tô bằng Image.color.</summary>
    public enum UiIcon
    {
        Coin = 0, Heart, Star, Home, Close, Back, Next, Pin, Eye, Mail, Gear, Paw, Bolt, Clock, Lock, Check, Book, Bag, Leaf, Drop,
        Moon, Sun, Play, Pause, Sparkle, Trophy, Sword, Shield, Flame, Plus, Info, Gift, Chat, Compass, Apple, Ball, Map, Up, Down, Camera,
        Fish, Bowl, Milk, Chevron,   // 17/12: khay đồ ăn chọn món (cá, tô hạt / cháo, sữa) + mũi tên hàng lựa chọn
        Skull, Crown, Chest, Tower,   // 22/12: bản đồ tháp (trùm, danh hiệu, rương, tầng cao nhất)
        Feed, Outing, Train, Kibble, Pate, Porridge, Lantern, Firework, Medicine, Vitamin, Energy,   // 25/12: chỉ có hình màu (UiArt)
        Sound, Music, Bell, Phone, Tag,   // 25/12: thẻ Cài đặt
        Strawberry, Carrot, Blueberry, Pumpkin,   // 25/12: quả vườn ở chỗ cho ăn + thẻ luống rau (chỉ có hình màu)
        Stone, Gem,   // 26/12: đá chọn hệ (cụm 5 viên), Ngọc Mắt Mèo (chỉ có hình màu)
        StoneFire, StoneWater, StoneLight, StoneSteel, StoneShadow,   // 26/12: từng viên đá theo hệ (chỉ có hình màu)
        Pass, Calendar,   // 26/12: battle pass (vé có sao), điểm danh (tờ lịch)
        Feather, Bath, BubbleToy,   // 28/12: bóng suy nghĩ của bé: cần lông vũ, bọt tắm, máy thổi bong bóng (chỉ có hình màu)
        Hand, Heartbreak, Rain, Snooze, Comb,   // 2/1: mây suy nghĩ (G104): bàn tay bạn, tim vỡ (không thích), mây mưa, Zzz, lược chải lông
        Grid,   // 2/1: bàn cờ ca-rô (G113)
        FireworkSmall, StrongMedicine,   // 2/1: hộp pháo nhỏ, thuốc đặc trị có hình riêng (trước dùng chung hình với hộp lớn, thuốc cảm)
    }

    /// <summary>
    /// Icon màu (25/12): chụp từ chính model đồ vật trong game rồi viền giấy như miếng dán hoặc nặn từ nét icon (Tools/Icons), nằm ở Resources/UI/Icons.
    /// Icon nào không có hình màu thì dùng nét 1 màu của <see cref="UiIcons"/>.
    /// </summary>
    public static class UiArt
    {
        private static readonly Dictionary<UiIcon, Sprite> Cache = new Dictionary<UiIcon, Sprite>();

        /// <summary>Tên file hình của icon (không đuôi), dùng chung cho UI/Icons và ảnh xoay UI/Items; null = chỉ có nét 1 màu.</summary>
        public static string FileName(UiIcon i) => File(i);

        private static string File(UiIcon i)
        {
            switch (i)
            {
                case UiIcon.Feed: case UiIcon.Bowl: return "feed";
                case UiIcon.Ball: return "ball";
                case UiIcon.Chat: return "chat";
                case UiIcon.Outing: case UiIcon.Compass: return "out";
                case UiIcon.Train: return "train";
                case UiIcon.Book: return "diary";
                case UiIcon.Mail: return "mail";
                case UiIcon.Kibble: return "kibble";
                case UiIcon.Fish: return "fish";
                case UiIcon.Apple: return "apple";
                case UiIcon.Milk: return "milk";
                case UiIcon.Pate: return "pate";
                case UiIcon.Porridge: return "porridge";
                case UiIcon.Lantern: return "lantern";
                case UiIcon.Firework: return "fire";
                case UiIcon.Medicine: return "med";
                case UiIcon.Vitamin: return "vita";
                case UiIcon.Energy: return "energy";
                case UiIcon.Bag: return "bag";
                case UiIcon.Coin: return "coin";
                case UiIcon.Gift: return "gift";
                case UiIcon.Chest: return "chest";
                case UiIcon.Paw: case UiIcon.Close: case UiIcon.Back: case UiIcon.Next: case UiIcon.Chevron: return null;   // dấu hiệu bấm: giữ nét 1 màu
                default: return i.ToString().ToLowerInvariant();   // nặn từ chính nét icon (Tools/Icons/puff.py)
            }
        }

        /// <summary>Hình màu của icon, null nếu chưa có.</summary>
        public static Sprite Get(UiIcon icon)
        {
            if (Cache.TryGetValue(icon, out Sprite s)) return s;
            string f = File(icon);
            Texture2D t = f == null ? null : Resources.Load<Texture2D>("UI/Icons/" + f);
            s = t == null ? null : Sprite.Create(t, new Rect(0f, 0f, t.width, t.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, Vector4.zero);
            return Cache[icon] = s;
        }
    }

    /// <summary>
    /// Bộ icon dựng bằng hàm khoảng cách có dấu (SDF) trên khung 128 × 128 (mép mịn, phóng to vẫn nét): Coin, tim, sao, nhà, đóng,
    /// quay lại, ghim bản đồ, mắt, thư, bánh răng, dấu chân, tia sét, đồng hồ, ổ khóa, dấu tích, sổ, túi, lá, giọt nước, trăng, mặt trời,
    /// phát / dừng, lấp lánh (AI), cúp, kiếm, khiên, lửa, cộng, thông tin, quà, bong bóng chat, la bàn, quả táo, bóng, bản đồ, lên / xuống, máy ảnh,
    /// sọ có sừng (trùm), vương miện, rương, tháp.
    /// Dựng lần đầu dùng rồi giữ lại.
    /// </summary>
    public static class UiIcons
    {
        private const int Size = 128;
        private static readonly Dictionary<UiIcon, Sprite> Cache = new Dictionary<UiIcon, Sprite>();

        public static Sprite Get(UiIcon icon)
        {
            if (Cache.TryGetValue(icon, out Sprite s) && s != null) return s;
            const float k = Size * 0.5f;
            s = UiSprites.Make(Size, Size, (px, py) => Mathf.Clamp01(0.5f - Dist(icon, px / k, py / k) * k), Vector4.zero);
            Cache[icon] = s;
            return s;
        }

        /// <summary>Khoảng cách có dấu tới hình icon (khung -1..1, y hướng lên; âm = bên trong).</summary>
        public static float Dist(UiIcon icon, float x, float y)
        {
            switch (icon)
            {
                case UiIcon.Coin:   // đồng xu: vòng khắc mảnh + tia lấp lánh giữa mặt xu
                {
                    float coin = Max(Circle(x, y, 0f, 0f, 0.88f), -(Mathf.Abs(Circle(x, y, 0f, 0f, 0.68f)) - 0.035f));
                    float spark = Min(Rhombus(x, y, 0.5f, 0.15f), Rhombus(x, y, 0.15f, 0.5f));
                    return Max(coin, -spark);
                }
                case UiIcon.Heart:
                {
                    const float s = 0.62f;
                    return Heart(x * s, (y + 0.86f) * s) / s;
                }
                case UiIcon.Star: return Star5(x, y + 0.06f, 0.95f, 0.46f);
                case UiIcon.Home:
                {
                    float roof = Tri(x, y, -0.88f, 0.02f, 0.88f, 0.02f, 0f, 0.86f) - 0.04f;
                    float body = Box(x, y, 0f, -0.36f, 0.62f, 0.42f, 0.07f);
                    return Max(Min(roof, body), -Box(x, y, 0f, -0.52f, 0.17f, 0.27f, 0.08f));
                }
                case UiIcon.Close: return Min(Seg(x, y, -0.58f, -0.58f, 0.58f, 0.58f, 0.13f), Seg(x, y, -0.58f, 0.58f, 0.58f, -0.58f, 0.13f));
                case UiIcon.Back: return Min(Seg(x, y, 0.32f, 0.64f, -0.32f, 0f, 0.14f), Seg(x, y, -0.32f, 0f, 0.32f, -0.64f, 0.14f));
                case UiIcon.Next: return Min(Seg(x, y, -0.32f, 0.64f, 0.32f, 0f, 0.14f), Seg(x, y, 0.32f, 0f, -0.32f, -0.64f, 0.14f));
                case UiIcon.Up: return Min(Seg(x, y, -0.64f, -0.32f, 0f, 0.32f, 0.14f), Seg(x, y, 0f, 0.32f, 0.64f, -0.32f, 0.14f));
                case UiIcon.Down: return Min(Seg(x, y, -0.64f, 0.32f, 0f, -0.32f, 0.14f), Seg(x, y, 0f, -0.32f, 0.64f, 0.32f, 0.14f));
                case UiIcon.Pin:
                {
                    float head = Teardrop(x, y, 0f, 0.26f, 0.56f, 1.18f, 180f);
                    return Max(head, -Circle(x, y, 0f, 0.26f, 0.22f));
                }
                case UiIcon.Eye:
                {
                    float lens = Max(Circle(x, y, 0f, -0.75f, 1.15f), Circle(x, y, 0f, 0.75f, 1.15f));
                    return Min(Max(lens, -Circle(x, y, 0f, 0f, 0.37f)), Circle(x, y, 0f, 0f, 0.2f));
                }
                case UiIcon.Mail:
                {
                    float body = Box(x, y, 0f, 0f, 0.86f, 0.6f, 0.12f);
                    float flap = Min(Seg(x, y, -0.68f, 0.42f, 0f, -0.08f, 0.07f), Seg(x, y, 0f, -0.08f, 0.68f, 0.42f, 0.07f));
                    return Max(body, -flap);
                }
                case UiIcon.Gear:
                {
                    float r = Mathf.Sqrt(x * x + y * y), a = Mathf.Atan2(y, x);
                    float t = Mathf.Clamp(Mathf.Cos(a * 8f) * 2.5f, -1f, 1f) * 0.5f + 0.5f;
                    return Max(r - (0.6f + 0.2f * t), -Circle(x, y, 0f, 0f, 0.26f));
                }
                case UiIcon.Paw:
                {
                    float pad = (Mathf.Sqrt(x * x / 1.3f + (y + 0.34f) * (y + 0.34f)) - 0.43f) * 0.95f;
                    float toes = Min(Min(Circle(x, y, -0.57f, 0.2f, 0.17f), Circle(x, y, -0.21f, 0.53f, 0.19f)),
                                     Min(Circle(x, y, 0.21f, 0.53f, 0.19f), Circle(x, y, 0.57f, 0.2f, 0.17f)));
                    return Min(pad, toes);
                }
                case UiIcon.Bolt:
                    return Min(Tri(x, y, 0.18f, 0.96f, -0.58f, -0.06f, 0.1f, -0.06f), Tri(x, y, -0.1f, 0.06f, 0.58f, 0.06f, -0.18f, -0.96f)) - 0.02f;
                case UiIcon.Clock:
                    return Min(Mathf.Abs(Circle(x, y, 0f, 0f, 0.78f)) - 0.1f, Min(Seg(x, y, 0f, 0f, 0f, 0.48f, 0.09f), Seg(x, y, 0f, 0f, 0.34f, 0f, 0.09f)));
                case UiIcon.Lock:
                {
                    float shackle = Max(Mathf.Abs(Circle(x, y, 0f, 0.28f, 0.38f)) - 0.1f, -(y - 0.28f));
                    shackle = Min(shackle, Min(Seg(x, y, -0.38f, 0.28f, -0.38f, -0.02f, 0.1f), Seg(x, y, 0.38f, 0.28f, 0.38f, -0.02f, 0.1f)));
                    float body = Box(x, y, 0f, -0.36f, 0.64f, 0.46f, 0.12f);
                    float hole = Min(Circle(x, y, 0f, -0.28f, 0.12f), Box(x, y, 0f, -0.46f, 0.05f, 0.13f, 0.04f));
                    return Min(shackle, Max(body, -hole));
                }
                case UiIcon.Check: return Min(Seg(x, y, -0.62f, 0.02f, -0.18f, -0.45f, 0.14f), Seg(x, y, -0.18f, -0.45f, 0.68f, 0.5f, 0.14f));
                case UiIcon.Book:
                    return Min(Box(x, y, -0.45f, 0f, 0.4f, 0.64f, 0.09f), Box(x, y, 0.45f, 0f, 0.4f, 0.64f, 0.09f));
                case UiIcon.Bag:
                {
                    float body = Box(x, y, 0f, -0.22f, 0.72f, 0.6f, 0.14f);
                    float handle = Max(Mathf.Abs(Circle(x, y, 0f, 0.38f, 0.32f)) - 0.09f, -(y - 0.38f));
                    return Min(body, handle);
                }
                case UiIcon.Leaf:
                {
                    float u = (x + y) * 0.7071f, v = (y - x) * 0.7071f;
                    float lens = Max(Circle(u, v, 0.08f, -0.55f, 0.95f), Circle(u, v, 0.08f, 0.55f, 0.95f));
                    float stem = Seg(x, y, -0.5f, -0.5f, -0.86f, -0.86f, 0.07f);
                    return Max(Min(lens, stem), -Seg(x, y, -0.45f, -0.45f, 0.48f, 0.48f, 0.035f));
                }
                case UiIcon.Drop:   // giọt nước (cạnh tiếp tuyến, không gãy) + vệt sáng cong bên trái dưới
                {
                    float shine = Max(Mathf.Abs(Circle(x, y, 0f, -0.3f, 0.36f)) - 0.065f, Max(x + 0.12f, y + 0.18f));
                    return Max(Teardrop(x, y, 0f, -0.3f, 0.58f, 1.24f, 0f), -shine);
                }
                case UiIcon.Moon: return Max(Circle(x, y, 0f, 0f, 0.82f), -Circle(x, y, 0.38f, 0.28f, 0.68f));
                case UiIcon.Sun:
                {
                    float d = Circle(x, y, 0f, 0f, 0.42f);
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * Mathf.PI / 4f, c = Mathf.Cos(a), s = Mathf.Sin(a);
                        d = Min(d, Seg(x, y, c * 0.62f, s * 0.62f, c * 0.88f, s * 0.88f, 0.08f));
                    }
                    return d;
                }
                case UiIcon.Play: return Tri(x, y, -0.42f, 0.66f, -0.42f, -0.66f, 0.72f, 0f) - 0.06f;
                case UiIcon.Pause: return Min(Box(x, y, -0.3f, 0f, 0.15f, 0.62f, 0.07f), Box(x, y, 0.3f, 0f, 0.15f, 0.62f, 0.07f));
                case UiIcon.Sparkle:
                    return Min(Min(Rhombus(x, y, 0.88f, 0.26f), Rhombus(x, y, 0.26f, 0.88f)),
                               Min(Rhombus(x - 0.62f, y - 0.62f, 0.26f, 0.08f), Rhombus(x - 0.62f, y - 0.62f, 0.08f, 0.26f)));
                case UiIcon.Trophy:
                {
                    float bowl = Max(Circle(x, y, 0f, 0.38f, 0.56f), y - 0.72f);
                    float handles = Min(Mathf.Abs(Circle(x, y, -0.56f, 0.46f, 0.22f)) - 0.07f, Mathf.Abs(Circle(x, y, 0.56f, 0.46f, 0.22f)) - 0.07f);
                    float stem = Box(x, y, 0f, -0.34f, 0.1f, 0.2f, 0.03f), foot = Box(x, y, 0f, -0.68f, 0.44f, 0.13f, 0.06f);
                    return Min(Min(bowl, handles), Min(stem, foot));
                }
                case UiIcon.Sword:
                {
                    float blade = Min(Seg(x, y, -0.42f, -0.42f, 0.62f, 0.62f, 0.11f), Tri(x, y, 0.55f, 0.72f, 0.72f, 0.55f, 0.9f, 0.9f));
                    float guard = Seg(x, y, -0.66f, -0.16f, -0.16f, -0.66f, 0.09f);
                    float grip = Seg(x, y, -0.45f, -0.45f, -0.74f, -0.74f, 0.08f);
                    return Min(Min(blade, guard), Min(grip, Circle(x, y, -0.82f, -0.82f, 0.11f)));
                }
                case UiIcon.Shield:   // 2 vòng giao nhau = mũi nhọn phía dưới, cắt phẳng phía trên
                    return Max(Max(Circle(x, y, -0.56f, 0.38f, 1.26f), Circle(x, y, 0.56f, 0.38f, 1.26f)), y - 0.74f) - 0.03f;
                case UiIcon.Flame:   // ngọn lửa 3 lưỡi (giữa cao ngả phải, 2 bên ngả ra ngoài) + lõi lửa khoét ở đáy — khác hẳn giọt nước
                {
                    float main = Teardrop(x, y, 0f, -0.36f, 0.56f, 1.32f, -5f);
                    float left = Teardrop(x, y, -0.34f, -0.3f, 0.25f, 0.74f, 26f);
                    float right = Teardrop(x, y, 0.36f, -0.36f, 0.22f, 0.64f, -28f);
                    float outer = SMin(SMin(main, left, 0.12f), right, 0.12f);
                    return Max(outer, -Teardrop(x, y, 0.02f, -0.5f, 0.23f, 0.62f, -4f));
                }
                case UiIcon.Plus: return Min(Seg(x, y, -0.62f, 0f, 0.62f, 0f, 0.14f), Seg(x, y, 0f, -0.62f, 0f, 0.62f, 0.14f));
                case UiIcon.Info:
                    return Max(Circle(x, y, 0f, 0f, 0.86f), -Min(Circle(x, y, 0f, 0.4f, 0.11f), Box(x, y, 0f, -0.18f, 0.085f, 0.3f, 0.06f)));
                case UiIcon.Gift:
                {
                    float box = Min(Box(x, y, 0f, -0.3f, 0.7f, 0.52f, 0.08f), Box(x, y, 0f, 0.3f, 0.82f, 0.16f, 0.06f));
                    box = Max(box, -Box(x, y, 0f, -0.1f, 0.07f, 0.95f, 0.02f));
                    float bow = Min(Mathf.Abs(Circle(x, y, -0.22f, 0.62f, 0.18f)) - 0.06f, Mathf.Abs(Circle(x, y, 0.22f, 0.62f, 0.18f)) - 0.06f);
                    return Min(box, bow);
                }
                case UiIcon.Chat: return Min(Box(x, y, 0f, 0.12f, 0.86f, 0.6f, 0.26f), Tri(x, y, -0.46f, -0.34f, -0.04f, -0.34f, -0.58f, -0.86f));
                case UiIcon.Compass:
                {
                    float ring = Mathf.Abs(Circle(x, y, 0f, 0f, 0.8f)) - 0.08f;
                    float u = (x + y) * 0.7071f, v = (y - x) * 0.7071f;
                    return Min(ring, Rhombus(u, v, 0.18f, 0.6f));
                }
                case UiIcon.Apple:
                {
                    float body = Min(Circle(x, y, -0.27f, -0.16f, 0.56f), Circle(x, y, 0.27f, -0.16f, 0.56f));
                    body = Max(body, Circle(x, y, 0f, -0.2f, 0.84f));
                    float stem = Seg(x, y, 0f, 0.36f, 0.12f, 0.74f, 0.07f);
                    float u = (x - 0.32f + y - 0.62f) * 0.7071f, v = (y - 0.62f - (x - 0.32f)) * 0.7071f;
                    float leaf = Max(Circle(u, v, 0f, -0.15f, 0.26f), Circle(u, v, 0f, 0.15f, 0.26f));
                    return Min(Min(body, stem), leaf);
                }
                case UiIcon.Ball:
                {
                    float ball = Circle(x, y, 0f, 0f, 0.84f);
                    float seams = Min(Mathf.Abs(Circle(x, y, -1.05f, 0f, 0.82f)) - 0.05f, Mathf.Abs(Circle(x, y, 1.05f, 0f, 0.82f)) - 0.05f);
                    return Max(ball, -seams);
                }
                case UiIcon.Map:
                {
                    float folds = Min(Min(Box(x, y, -0.55f, 0f, 0.25f, 0.7f, 0.04f), Box(x, y, 0f, 0.06f, 0.25f, 0.7f, 0.04f)), Box(x, y, 0.55f, 0f, 0.25f, 0.7f, 0.04f));
                    return Max(folds, -Min(Box(x, y, -0.29f, 0f, 0.02f, 0.9f, 0f), Box(x, y, 0.27f, 0f, 0.02f, 0.9f, 0f)));
                }
                case UiIcon.Camera:
                {
                    float body = Min(Box(x, y, 0f, -0.1f, 0.86f, 0.56f, 0.14f), Box(x, y, -0.22f, 0.5f, 0.3f, 0.16f, 0.06f));
                    return Min(Max(body, -Circle(x, y, 0f, -0.1f, 0.36f)), Circle(x, y, 0f, -0.1f, 0.2f));
                }
                case UiIcon.Fish:   // thân hình lá (2 cung tròn) + đuôi tam giác bên phải, mắt khoét
                {
                    float body = Max(Circle(x, y, -0.18f, -0.46f, 0.8f), Circle(x, y, -0.18f, 0.46f, 0.8f));
                    float tail = Tri(x, y, 0.36f, 0f, 0.9f, 0.46f, 0.9f, -0.46f);
                    return Max(Min(body, tail), -Circle(x, y, -0.5f, 0.1f, 0.1f));
                }
                case UiIcon.Bowl:   // tô: nửa đĩa dưới + vành + chân, 3 hạt nhô trên miệng tô
                {
                    float bowl = Max(Circle(x, y, 0f, 0.02f, 0.8f), y - 0.02f);
                    bowl = Min(bowl, Box(x, y, 0f, 0.06f, 0.9f, 0.08f, 0.06f));
                    bowl = Min(bowl, Box(x, y, 0f, -0.8f, 0.34f, 0.08f, 0.04f));
                    float food = Min(Min(Circle(x, y, -0.36f, 0.3f, 0.22f), Circle(x, y, 0.04f, 0.38f, 0.25f)), Circle(x, y, 0.42f, 0.28f, 0.2f));
                    return Min(bowl, Max(food, 0.2f - y));   // hạt chỉ phần nhô trên vành (chừa khe sáng)
                }
                case UiIcon.Milk:   // chai sữa: thân bo góc, cổ, nắp; khoét 1 sọc nhãn
                {
                    float bottle = Min(Box(x, y, 0f, -0.24f, 0.46f, 0.62f, 0.2f), Box(x, y, 0f, 0.5f, 0.24f, 0.2f, 0.05f));
                    bottle = Min(bottle, Box(x, y, 0f, 0.78f, 0.3f, 0.1f, 0.05f));
                    return Max(bottle, -Max(Mathf.Abs(y + 0.12f) - 0.07f, Mathf.Abs(x) - 0.3f));
                }
                case UiIcon.Chevron: return Min(Seg(x, y, -0.22f, 0.55f, 0.3f, 0f, 0.13f), Seg(x, y, 0.3f, 0f, -0.22f, -0.55f, 0.13f));
                case UiIcon.Skull:   // sọ có sừng: vòm sọ + hàm, 2 hốc mắt xếch, mũi, khe răng
                {
                    float head = SMin(Circle(x, y, 0f, 0.1f, 0.56f), Box(x, y, 0f, -0.44f, 0.34f, 0.24f, 0.1f), 0.12f);
                    float ax = Mathf.Abs(x);
                    float horn = Max(Circle(ax, y, 0.5f, 0.62f, 0.42f), -Circle(ax, y, 0.32f, 0.78f, 0.42f));
                    float eye = Rhombus(ax - 0.25f - (y - 0.02f) * 0.35f, y - 0.02f, 0.2f, 0.17f) - 0.03f;
                    float nose = Tri(ax, y, 0f, -0.16f, 0.09f, -0.32f, -0.09f, -0.32f);
                    float teeth = Min(Seg(ax, y, 0f, -0.52f, 0f, -0.7f, 0.025f), Seg(ax, y, 0.16f, -0.52f, 0.16f, -0.7f, 0.025f));
                    return Max(Min(head, horn), -Min(Min(eye, nose), teeth));
                }
                case UiIcon.Crown:
                {
                    float ax = Mathf.Abs(x);
                    float body = Box(x, y, 0f, -0.42f, 0.66f, 0.2f, 0.06f);
                    float spikes = Min(Tri(ax, y, -0.36f, -0.3f, 0.36f, -0.3f, 0f, 0.62f), Tri(ax, y, 0.18f, -0.3f, 0.66f, -0.3f, 0.76f, 0.42f));
                    float gems = Min(Circle(x, y, 0f, 0.68f, 0.12f), Circle(ax, y, 0.78f, 0.48f, 0.11f));
                    return Max(Min(Min(body, spikes), gems), -(Mathf.Abs(y + 0.28f) - 0.03f + Max(0f, ax - 0.56f)));
                }
                case UiIcon.Chest:   // rương: nắp vòm + thân, khe nắp, ổ khóa
                {
                    float lid = Max(Circle(x, y * 1.25f, 0f, 0.02f, 0.82f), -(y - 0.06f));
                    float body = Box(x, y, 0f, -0.36f, 0.8f, 0.34f, 0.08f);
                    float strap = Mathf.Abs(Mathf.Abs(x) - 0.5f) - 0.035f;
                    float latch = Box(x, y, 0f, -0.06f, 0.15f, 0.2f, 0.05f);
                    float gap = Mathf.Abs(y - 0.02f) - 0.045f;
                    float d = Max(Max(Min(lid, body), -gap), -strap);
                    return Min(Max(d, -(latch - 0.06f)), Max(latch, -Circle(x, y, 0f, -0.08f, 0.06f)));
                }
                case UiIcon.Tower:   // tháp: thân thuôn, lỗ châu mai, cửa vòm, 2 cửa sổ
                {
                    float w = 0.36f + (0.3f - y) * 0.1f;
                    float body = Max(Mathf.Abs(x) - w, Mathf.Abs(y + 0.26f) - 0.62f);
                    float top = Box(x, y, 0f, 0.46f, 0.56f, 0.17f, 0.04f);
                    float notch = Min(Box(x, y, -0.2f, 0.64f, 0.09f, 0.14f, 0f), Box(x, y, 0.2f, 0.64f, 0.09f, 0.14f, 0f));
                    float door = Min(Circle(x, y, 0f, -0.52f, 0.15f), Box(x, y, 0f, -0.74f, 0.15f, 0.22f, 0f));
                    float win = Box(x, y, 0f, 0f, 0.075f, 0.15f, 0.07f);
                    return Max(Max(Min(body, top), -notch), -Min(door, win));
                }
                case UiIcon.Sound:   // loa + 2 vạch tiếng
                {
                    float cone = Min(Box(x, y, -0.58f, 0f, 0.2f, 0.24f, 0.05f), Min(Tri(x, y, -0.72f, 0f, -0.02f, 0.62f, -0.02f, -0.62f), Box(x, y, -0.12f, 0f, 0.12f, 0.5f, 0.05f)) - 0.04f);
                    float wave = Min(Mathf.Abs(Circle(x, y, -0.05f, 0f, 0.48f)) - 0.075f, Mathf.Abs(Circle(x, y, -0.05f, 0f, 0.8f)) - 0.075f);
                    return Min(cone, Max(wave, Mathf.Abs(y) * 0.8f - (x + 0.05f) * 0.6f));
                }
                case UiIcon.Music:   // 2 nốt nối thanh ngang
                    return Min(Min(Circle(x, y, -0.46f, -0.52f, 0.28f), Circle(x, y, 0.46f, -0.36f, 0.28f)),
                               Min(Min(Seg(x, y, -0.27f, -0.5f, -0.27f, 0.58f, 0.09f), Seg(x, y, 0.65f, -0.34f, 0.65f, 0.72f, 0.09f)), Seg(x, y, -0.27f, 0.5f, 0.65f, 0.66f, 0.17f)));
                case UiIcon.Bell:
                {
                    float dome = SMin(Circle(x, y, 0f, 0.22f, 0.46f), Max(Mathf.Abs(x) - (0.5f - (y + 0.1f) * 0.32f), Mathf.Abs(y + 0.16f) - 0.32f), 0.1f);
                    return Min(Min(dome, Box(x, y, 0f, -0.52f, 0.76f, 0.1f, 0.1f)), Min(Circle(x, y, 0f, -0.72f, 0.17f), Circle(x, y, 0f, 0.74f, 0.13f)));
                }
                case UiIcon.Phone:
                    return Min(Max(Box(x, y, 0f, 0f, 0.5f, 0.86f, 0.14f), -Box(x, y, 0f, 0.08f, 0.36f, 0.56f, 0.04f)), Tri(x, y, -0.16f, 0.34f, -0.16f, -0.18f, 0.24f, 0.08f) - 0.03f);
                case UiIcon.Tag:   // thẻ tên có lỗ xỏ dây
                {
                    float body = Min(Box(x, y, 0.16f, 0f, 0.68f, 0.46f, 0.1f), Tri(x, y, -0.9f, 0f, -0.46f, 0.44f, -0.46f, -0.44f));
                    return Max(Max(body, -Circle(x, y, -0.5f, 0f, 0.12f)), -Min(Seg(x, y, -0.1f, 0.14f, 0.58f, 0.14f, 0.05f), Seg(x, y, -0.1f, -0.14f, 0.36f, -0.14f, 0.05f)));
                }
                case UiIcon.Pass:   // vé nghiêng, 2 mép khoét tròn, ngôi sao khoét giữa + đường xé
                {
                    const float c = 0.966f, s = 0.259f;   // nghiêng 15 độ
                    float u = x * c + y * s, v = -x * s + y * c;
                    float body = Max(Box(u, v, 0f, 0f, 0.92f, 0.56f, 0.1f), -Min(Circle(u, v, -0.92f, 0f, 0.19f), Circle(u, v, 0.92f, 0f, 0.19f)));
                    float tear = Min(Box(u, v, 0.5f, 0.36f, 0.035f, 0.09f, 0.03f), Min(Box(u, v, 0.5f, 0.02f, 0.035f, 0.09f, 0.03f), Box(u, v, 0.5f, -0.32f, 0.035f, 0.09f, 0.03f)));
                    return Max(body, -Min(Star5(u + 0.18f, v + 0.02f, 0.37f, 0.46f), tear));
                }
                case UiIcon.Calendar:   // tờ lịch 2 khoen, dấu tích giữa trang
                {
                    float page = Max(Box(x, y, 0f, -0.08f, 0.76f, 0.74f, 0.14f), -Box(x, y, 0f, 0.32f, 0.8f, 0.045f, 0.01f));
                    float rings = Min(Seg(x, y, -0.36f, 0.86f, -0.36f, 0.6f, 0.09f), Seg(x, y, 0.36f, 0.86f, 0.36f, 0.6f, 0.09f));
                    float tick = Min(Seg(x, y, -0.32f, -0.26f, -0.08f, -0.5f, 0.085f), Seg(x, y, -0.08f, -0.5f, 0.36f, 0f, 0.085f));
                    return Max(Min(page, rings), -tick);
                }
                case UiIcon.Hand:   // bàn tay xoè: 4 ngón + ngón cái, lòng bàn tay
                {
                    float palm = Box(x, y, 0.04f, -0.36f, 0.44f, 0.42f, 0.26f);
                    float fingers = Min(Min(Seg(x, y, -0.3f, -0.1f, -0.36f, 0.5f, 0.125f), Seg(x, y, -0.06f, 0f, -0.08f, 0.72f, 0.13f)),
                                        Min(Seg(x, y, 0.19f, 0f, 0.22f, 0.66f, 0.125f), Seg(x, y, 0.4f, -0.1f, 0.5f, 0.44f, 0.11f)));
                    return Min(SMin(palm, Seg(x, y, -0.32f, -0.42f, -0.72f, -0.02f, 0.13f), 0.1f), fingers);
                }
                case UiIcon.Heartbreak:   // trái tim nứt zíc zắc, 2 nửa hơi tách nhau
                {
                    float side = x < 0f ? 1f : -1f, hx = x + side * 0.05f;
                    const float s = 0.62f;
                    float heart = Heart(hx * s, (y + 0.86f) * s) / s;
                    float crack = Min(Min(Seg(x, y, 0.04f, 0.8f, -0.16f, 0.32f, 0.055f), Seg(x, y, -0.16f, 0.32f, 0.14f, 0.06f, 0.055f)),
                                      Min(Seg(x, y, 0.14f, 0.06f, -0.12f, -0.28f, 0.055f), Seg(x, y, -0.12f, -0.28f, 0.02f, -0.9f, 0.055f)));
                    return Max(heart, -crack);
                }
                case UiIcon.Rain:   // mây + 3 giọt
                {
                    float cloud = Min(Min(Circle(x, y, -0.38f, 0.22f, 0.34f), Circle(x, y, 0.06f, 0.44f, 0.44f)), Min(Circle(x, y, 0.5f, 0.24f, 0.32f), Box(x, y, 0.05f, 0.08f, 0.72f, 0.2f, 0.19f)));
                    float drops = Min(Min(Seg(x, y, -0.4f, -0.34f, -0.5f, -0.62f, 0.09f), Seg(x, y, 0.1f, -0.42f, -0.02f, -0.78f, 0.09f)), Seg(x, y, 0.54f, -0.34f, 0.44f, -0.62f, 0.09f));
                    return Min(cloud, drops);
                }
                case UiIcon.Snooze:   // Zzz to dần
                {
                    float Z(float cx, float cy, float h, float r) =>
                        Min(Min(Seg(x, y, cx - h, cy + h, cx + h, cy + h, r), Seg(x, y, cx + h, cy + h, cx - h, cy - h, r)), Seg(x, y, cx - h, cy - h, cx + h, cy - h, r));
                    return Min(Min(Z(0.42f, 0.42f, 0.32f, 0.12f), Z(-0.48f, -0.14f, 0.22f, 0.095f)), Z(0.16f, -0.64f, 0.15f, 0.075f));
                }
                case UiIcon.Comb:   // lược: sống + 6 răng
                {
                    float d = Box(x, y, 0f, 0.42f, 0.86f, 0.24f, 0.16f);
                    for (int i = 0; i < 6; i++) d = Min(d, Seg(x, y, -0.7f + i * 0.28f, 0.3f, -0.7f + i * 0.28f, -0.6f, 0.075f));
                    return d;
                }
                case UiIcon.Grid:   // bàn cờ ca-rô: 4 đường kẻ + 1 dấu X + 1 dấu O
                {
                    float d = Min(Min(Seg(x, y, -0.3f, -0.86f, -0.3f, 0.86f, 0.065f), Seg(x, y, 0.3f, -0.86f, 0.3f, 0.86f, 0.065f)),
                                  Min(Seg(x, y, -0.86f, -0.3f, 0.86f, -0.3f, 0.065f), Seg(x, y, -0.86f, 0.3f, 0.86f, 0.3f, 0.065f)));
                    d = Min(d, Min(Seg(x, y, -0.77f, 0.47f, -0.47f, 0.77f, 0.075f), Seg(x, y, -0.77f, 0.77f, -0.47f, 0.47f, 0.075f)));
                    return Min(d, Mathf.Abs(Circle(x, y, 0.62f, -0.62f, 0.15f)) - 0.065f);
                }
                default: return Circle(x, y, 0f, 0f, 0.8f);
            }
        }

        // ------------------------------------------------------------------ hàm hình (theo Inigo Quilez, khung đơn vị)

        private static float Min(float a, float b) => a < b ? a : b;
        private static float Max(float a, float b) => a > b ? a : b;

        /// <summary>Hợp mượt 2 hình (chỗ nối bo tròn bán kính ~k).</summary>
        private static float SMin(float a, float b, float k)
        {
            float h = Mathf.Clamp01(0.5f + 0.5f * (b - a) / k);
            return b + (a - b) * h - k * h * (1f - h);
        }

        /// <summary>
        /// Giọt: đáy tròn tâm (cx, cy) bán kính r, chóp nhọn cách tâm h; 2 cạnh tiếp tuyến với đáy nên không gãy khúc.
        /// a = độ nghiêng (độ, dương = chóp ngả sang trái).
        /// </summary>
        private static float Teardrop(float x, float y, float cx, float cy, float r, float h, float a)
        {
            float rad = a * 0.0174532925f, c = Mathf.Cos(rad), s = Mathf.Sin(rad);
            float dx = x - cx, dy = y - cy;
            float lx = dx * c + dy * s, ly = -dx * s + dy * c;
            float k = r / h, tx = r * Mathf.Sqrt(1f - k * k), ty = r * k;
            return Min(Circle(lx, ly, 0f, 0f, r), Tri(lx, ly, -tx, ty, tx, ty, 0f, h));
        }

        private static float Circle(float x, float y, float cx, float cy, float r)
        {
            float dx = x - cx, dy = y - cy;
            return Mathf.Sqrt(dx * dx + dy * dy) - r;
        }

        private static float Box(float x, float y, float cx, float cy, float hx, float hy, float r) =>
            UiSprites.RoundBox(x - cx, y - cy, hx, hy, Mathf.Min(r, Mathf.Min(hx, hy)));

        private static float Seg(float x, float y, float ax, float ay, float bx, float by, float r)
        {
            float pax = x - ax, pay = y - ay, bax = bx - ax, bay = by - ay;
            float h = Mathf.Clamp01((pax * bax + pay * bay) / Mathf.Max(1e-6f, bax * bax + bay * bay));
            float dx = pax - bax * h, dy = pay - bay * h;
            return Mathf.Sqrt(dx * dx + dy * dy) - r;
        }

        private static float Tri(float px, float py, float x0, float y0, float x1, float y1, float x2, float y2)
        {
            float e0x = x1 - x0, e0y = y1 - y0, e1x = x2 - x1, e1y = y2 - y1, e2x = x0 - x2, e2y = y0 - y2;
            float v0x = px - x0, v0y = py - y0, v1x = px - x1, v1y = py - y1, v2x = px - x2, v2y = py - y2;
            float h0 = Mathf.Clamp01((v0x * e0x + v0y * e0y) / (e0x * e0x + e0y * e0y));
            float h1 = Mathf.Clamp01((v1x * e1x + v1y * e1y) / (e1x * e1x + e1y * e1y));
            float h2 = Mathf.Clamp01((v2x * e2x + v2y * e2y) / (e2x * e2x + e2y * e2y));
            float q0x = v0x - e0x * h0, q0y = v0y - e0y * h0, q1x = v1x - e1x * h1, q1y = v1y - e1y * h1, q2x = v2x - e2x * h2, q2y = v2y - e2y * h2;
            float s = Mathf.Sign(e0x * e2y - e0y * e2x);
            float d0 = q0x * q0x + q0y * q0y, s0 = s * (v0x * e0y - v0y * e0x);
            float d1 = q1x * q1x + q1y * q1y, s1 = s * (v1x * e1y - v1y * e1x);
            float d2 = q2x * q2x + q2y * q2y, s2 = s * (v2x * e2y - v2y * e2x);
            float d = Mathf.Min(d0, Mathf.Min(d1, d2)), sg = Mathf.Min(s0, Mathf.Min(s1, s2));
            return -Mathf.Sqrt(d) * Mathf.Sign(sg);
        }

        private static float Star5(float x, float y, float r, float rf)
        {
            const float k1x = 0.809016994f, k1y = -0.587785252f, k2x = -k1x, k2y = k1y;
            x = Mathf.Abs(x);
            float d1 = Mathf.Max(k1x * x + k1y * y, 0f);
            x -= 2f * d1 * k1x;
            y -= 2f * d1 * k1y;
            float d2 = Mathf.Max(k2x * x + k2y * y, 0f);
            x -= 2f * d2 * k2x;
            y -= 2f * d2 * k2y;
            x = Mathf.Abs(x);
            y -= r;
            float bax = rf * -k1y, bay = rf * k1x - 1f;
            float h = Mathf.Clamp((x * bax + y * bay) / (bax * bax + bay * bay), 0f, r);
            float dx = x - bax * h, dy = y - bay * h;
            return Mathf.Sqrt(dx * dx + dy * dy) * Mathf.Sign(y * bax - x * bay);
        }

        private static float Heart(float x, float y)
        {
            x = Mathf.Abs(x);
            if (y + x > 1f)
            {
                float dx = x - 0.25f, dy = y - 0.75f;
                return Mathf.Sqrt(dx * dx + dy * dy) - 0.35355339f;
            }
            float ax = x, ay = y - 1f;
            float m = 0.5f * Mathf.Max(x + y, 0f), bx = x - m, by = y - m;
            return Mathf.Sqrt(Mathf.Min(ax * ax + ay * ay, bx * bx + by * by)) * Mathf.Sign(x - y);
        }

        private static float Rhombus(float x, float y, float bx, float by)
        {
            x = Mathf.Abs(x);
            y = Mathf.Abs(y);
            float qx = bx - 2f * x, qy = by - 2f * y;
            float h = Mathf.Clamp((qx * bx - qy * by) / (bx * bx + by * by), -1f, 1f);
            float dx = x - 0.5f * bx * (1f - h), dy = y - 0.5f * by * (1f + h);
            return Mathf.Sqrt(dx * dx + dy * dy) * Mathf.Sign(x * by + y * bx - bx * by);
        }
    }
}
