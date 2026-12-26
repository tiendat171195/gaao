using System;
using System.Collections.Generic;
using PawAI.Core;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Economy;
using PawAI.Pet;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Garden.View
{
    public static partial class GardenUi
    {
        private const float PassW = 984f, PassH = 1640f, PassTop = PassH * 0.5f;

        public enum PassTab { Rewards = 0, Missions = 1, CheckIn = 2 }

        public static UiIcon GoodIcon(ShopGood g)
        {
            switch (g)
            {
                case ShopGood.Kibble: return UiIcon.Kibble;
                case ShopGood.Fish: return UiIcon.Fish;
                case ShopGood.Apple: return UiIcon.Apple;
                case ShopGood.Milk: return UiIcon.Milk;
                case ShopGood.Pate: return UiIcon.Pate;
                case ShopGood.Porridge: return UiIcon.Porridge;
                case ShopGood.FireworksSmall:
                case ShopGood.FireworksBig: return UiIcon.Firework;
                case ShopGood.SkyLantern: return UiIcon.Lantern;
                case ShopGood.Medicine:
                case ShopGood.StrongMedicine: return UiIcon.Medicine;
                case ShopGood.Vitamin: return UiIcon.Vitamin;
                case ShopGood.EnergyDrink: return UiIcon.Energy;
                case ShopGood.StoneAny: return UiIcon.Stone;
                default: return ElementStones.FormOf(g) != AdultForm.None ? StoneCards.StoneIcon(ElementStones.FormOf(g)) : UiIcon.Bag;
            }
        }

        private static UiIcon MissionIcon(QuestKind k)
        {
            switch (k)
            {
                case QuestKind.Feed: return UiIcon.Feed;
                case QuestKind.Bathe: case QuestKind.Water: return UiIcon.Drop;
                case QuestKind.Cuddle: return UiIcon.Heart;
                case QuestKind.Wish: return UiIcon.Sparkle;
                case QuestKind.Talk: return UiIcon.Chat;
                case QuestKind.Workout: return UiIcon.Train;
                case QuestKind.Play: return UiIcon.Ball;
                case QuestKind.Hunt: case QuestKind.Fight: return UiIcon.Sword;
                case QuestKind.Walk: return UiIcon.Outing;
                case QuestKind.Dig: return UiIcon.Chest;
                case QuestKind.Photo: return UiIcon.Camera;
                default: return UiIcon.Star;
            }
        }

        /// <summary>"5 giờ 20 phút", "2 ngày 5 giờ".</summary>
        public static string Span(TimeSpan t)
        {
            if (t.TotalMinutes < 1) return "chưa tới 1 phút";
            if (t.TotalDays >= 1) return (int)t.TotalDays + " ngày" + (t.Hours > 0 ? " " + t.Hours + " giờ" : "");
            if (t.TotalHours >= 1) return (int)t.TotalHours + " giờ" + (t.Minutes > 0 ? " " + t.Minutes + " phút" : "");
            return (int)t.TotalMinutes + " phút";
        }

        /// <summary>Việc SceneFlow làm giúp thẻ battle pass. TopUp null = bản này không bán Ngọc (ẩn dấu cộng).</summary>
        public sealed class PassActions
        {
            public Action BuyVip, PickStone, TopUp;
            public Func<int> Gems;
        }

        /// <summary>Thẻ battle pass đang mở: thẻ nào, cuộn tới đâu.</summary>
        private sealed class PassView
        {
            public PassService Pass;
            public DailyService Daily;
            public PassActions Act;
            public Velvet Look;
            public PassTab Tab;
            public RectTransform Card, Body;
            public RectTransform List;
            public float Scroll = -1f;
        }

        /// <summary>
        /// Battle pass (GDD G92): trên cùng là quà lớn của mùa, mốc đang ở, số Ngọc; dưới là 3 thẻ Phần quà · Nhiệm vụ · Điểm danh. Nhung đổi màu theo chủ đề mùa.
        /// `fresh` = vừa mở VIP xong: hàng VIP lóe sáng 1 lần.
        /// </summary>
        public static void ShowPass(PassService pass, DailyService daily, PassActions act, PassTab tab = PassTab.Rewards, bool fresh = false)
        {
            if (pass?.Season == null) return;
            RectTransform area = Bubble("Pass");
            if (area == null) return;
            var v = new PassView { Pass = pass, Daily = daily, Act = act ?? new PassActions(), Tab = tab, Look = Velvets[PassConfig.ThemeOf(pass.Number)] };
            v.Card = LuxeCard(area, new Vector2(PassW, PassH), v.Look, pass.SeasonName, UiIcon.Pass, Close);
            PassDraw(v);
            if (fresh) VipFlash(v);
            string day = daily?.Today;
            float next = 0f;
            v.Card.gameObject.AddComponent<UiTicker>().Tick = () =>   // đang mở mà sang ngày / mùa mới: đóng, mở lại là đúng
            {
                if (Time.unscaledTime < next) return;
                next = Time.unscaledTime + 1f;
                if (daily == null || daily.Today == day) return;
                Close();
            };
        }

        private static void PassDraw(PassView v)
        {
            if (v.List != null) v.Scroll = v.List.anchoredPosition.y;
            v.List = null;
            if (v.Body != null) UnityEngine.Object.Destroy(v.Body.gameObject);
            v.Body = Ui.Node(v.Card, "Body");
            Ui.Stretch(v.Body);
            PassHero(v, PassTop - HeadH - 104f);
            PassStatus(v, PassTop - HeadH - 274f);
            PassTabs(v, PassTop - HeadH - 394f);
            float top = PassTop - HeadH - 448f;
            if (v.Tab == PassTab.Rewards) PassRewards(v, top);
            else if (v.Tab == PassTab.Missions) PassMissions(v, top - 6f);
            else CheckInDays(v.Body, v.Daily, top - 26f, PassW - 40f, true, () => PassDraw(v));
        }

        private static readonly UiIcon[] PrizeStones = { UiIcon.StoneFire, UiIcon.StoneSteel, UiIcon.StoneLight, UiIcon.StoneShadow, UiIcon.StoneWater };

        /// <summary>Quà lớn của mùa giữa vòng nguyệt quế, tên chủ đề bên trái, số Ngọc bên phải. Chạm quà lớn thì cuộn tới mốc cuối.</summary>
        private static void PassHero(PassView v, float y)
        {
            RectTransform hero = Ui.Node(v.Body, "Hero");
            Ui.Place(hero, new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(PassW - 90f, 220f));
            hero.gameObject.AddComponent<RectMask2D>();
            Image glow = Ui.Img(hero, UiSprites.SoftGlow(), new Color(v.Look.Glow.r, v.Look.Glow.g, v.Look.Glow.b, 0.55f), "Glow");
            Ui.Place(glow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 6f), new Vector2(760f, 420f));
            Image rays = Ui.Img(hero, Luxe("rays", 0f, UiSprites.SoftGlow), new Color(1f, 0.86f, 0.5f, 0.6f), "Rays");
            Ui.Place(rays.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 6f), new Vector2(620f, 620f));
            rays.gameObject.AddComponent<UiSpin>().Speed = -7f;
            Image laurel = Ui.Img(hero, Luxe("laurel", 0f, UiSprites.SoftGlow), Color.white, "Laurel");
            Ui.Place(laurel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 18f), new Vector2(448f, 180f));
            float[] px = { -98f, 98f, -52f, 52f, 0f }, py = { -4f, -4f, 12f, 12f, 22f }, ps = { 66f, 66f, 78f, 78f, 96f };
            UiIcon[] back = { PrizeStones[0], PrizeStones[4], PrizeStones[1], PrizeStones[3], PrizeStones[2] };
            for (int i = 0; i < 5; i++) Ui.Disc(hero, back[i], ps[i], new Vector2(0.5f, 0.5f), new Vector2(px[i], py[i] + 6f));
            Text cap = Ui.Shadowed(Ui.Fit(Ui.Label(hero, "Quà lớn mốc 30 VIP: chọn 1 viên đá", 29, OnVelvetGold, TextAnchor.MiddleCenter, true), 18), new Color(0.08f, 0.02f, 0.05f, 0.9f), -2.5f);
            Box(cap, new Vector2(0f, -88f), new Vector2(620f, 40f));

            Text name = Ui.Shadowed(Ui.Fit(Ui.Label(hero, PassConfig.ThemeName(v.Pass.Number), 34, OnVelvetGold, TextAnchor.MiddleLeft, true), 20), new Color(0.08f, 0.02f, 0.05f, 0.9f), -2.5f);
            Box(name, new Vector2(-328f, 62f), new Vector2(230f, 46f));
            Text left = Ui.Fit(Ui.Label(hero, v.Pass.DaysLeft <= 1 ? "Còn " + Span(v.Pass.UntilDaily) : "Còn " + v.Pass.DaysLeft + " ngày", 28, OnVelvetSoft, TextAnchor.MiddleLeft), 18);
            Box(left, new Vector2(-328f, 22f), new Vector2(230f, 40f));

            if (v.Act.Gems != null)
            {
                bool more = v.Act.TopUp != null;
                const float W = 204f, H = 74f;
                Vector2 at = new Vector2(330f, 58f);
                RectTransform purse;
                if (more)
                {
                    Button b = VelvetBtn(hero, null, at, new Vector2(W, H), 0);
                    b.name = "Gems";
                    b.onClick.AddListener(() => v.Act.TopUp());
                    purse = b.GetComponent<UiButtonLook>().Face.rectTransform;
                }
                else
                {
                    purse = Ui.Node(hero, "Gems");
                    Ui.Place(purse, new Vector2(0.5f, 0.5f), at, new Vector2(W, H));
                    Image dark = Ui.Rounded(purse, new Color(0.1f, 0.03f, 0.06f, 0.55f), H * 0.5f, "Back");
                    Ui.Stretch(dark.rectTransform);
                }
                Ui.Disc(purse, UiIcon.Gem, 46f, new Vector2(0f, 0.5f), new Vector2(42f, 1f));
                Text n = Ui.Fit(Ui.Label(purse, Ui.Number(v.Act.Gems()), 36, OnVelvet, TextAnchor.MiddleCenter, true), 20);
                Ui.Stretch(n.rectTransform, 74f, 0f, more ? 58f : 18f, 0f);
                if (more) Ui.Disc(purse, UiIcon.Plus, 34f, new Vector2(1f, 0.5f), new Vector2(-34f, 1f));
            }

            Image hit = Ui.Img(hero, null, new Color(1f, 1f, 1f, 0.004f), "Prize");
            hit.raycastTarget = true;
            Ui.Place(hit.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(400f, 210f));
            var go = hit.gameObject.AddComponent<Button>();
            go.targetGraphic = hit;
            go.transition = Selectable.Transition.None;
            go.onClick.AddListener(() =>
            {
                Sfx.Play(SoundId.UiTap, 0.3f);
                v.Tab = PassTab.Rewards;
                v.List = null;
                v.Scroll = PassConfig.Levels * PassRowH;
                PassDraw(v);
            });
        }

        /// <summary>Huy chương mốc đang ở + thanh điểm tới mốc sau.</summary>
        private static void PassStatus(PassView v, float y)
        {
            PassService p = v.Pass;
            int level = p.Level;
            bool full = level >= PassConfig.Levels;
            RectTransform strip = Ui.Node(v.Body, "Status");
            Ui.Place(strip, new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(884f, 108f));
            Image dark = Ui.Rounded(strip, new Color(0.08f, 0.02f, 0.05f, 0.42f), 40f, "Back");
            Ui.Stretch(dark.rectTransform);
            RectTransform badge = Ui.Node(strip, "Level");
            Ui.Place(badge, new Vector2(0f, 0.5f), new Vector2(64f, 0f), new Vector2(136f, 136f));
            Image medal = Ui.Img(badge, Luxe("medal", 0f, UiSprites.Dot), Color.white, "Medal");
            Ui.Stretch(medal.rectTransform);
            Text num = Ui.Label(badge, level.ToString(), 50, UiTheme.InkDark, TextAnchor.MiddleCenter, true);
            Ui.Place(num.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 8f), new Vector2(92f, 58f));
            Text cap = Ui.Label(badge, "mốc", 21, UiTheme.InkDark, TextAnchor.MiddleCenter, true);
            Ui.Place(cap.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -27f), new Vector2(80f, 26f));

            const float Left = -298f, W = 708f;
            Text line = Ui.Fit(Ui.Label(strip, full ? "Đã tới mốc cuối, giỏi quá!" : "Còn " + (PassConfig.PointsPerLevel - p.Points % PassConfig.PointsPerLevel) + " điểm tới mốc " + (level + 1), 32, OnVelvet, TextAnchor.MiddleLeft, true), 22);
            Box(line, new Vector2(Left + 250f, 24f), new Vector2(500f, 46f));
            Text pts = Ui.Fit(Ui.Label(strip, Ui.Number(p.Points) + "/" + Ui.Number(PassConfig.Levels * PassConfig.PointsPerLevel), 27, OnVelvetSoft, TextAnchor.MiddleRight), 18);
            Box(pts, new Vector2(Left + W - 110f, 24f), new Vector2(220f, 44f));
            UiBar bar = Ui.Bar(strip, new Vector2(W, 32f), UiTheme.Accent, new Color(0f, 0f, 0f, 0.5f));
            Ui.Place((RectTransform)bar.transform, new Vector2(0.5f, 0.5f), new Vector2(Left + W * 0.5f, -22f), new Vector2(W, 32f));
            bar.Set(full ? 1f : p.Points % PassConfig.PointsPerLevel / (float)PassConfig.PointsPerLevel, true);
        }

        private static void PassTabs(PassView v, float y)
        {
            int waiting = v.Pass.Waiting;
            string[] names = { "Phần quà", "Nhiệm vụ", "Điểm danh" };
            bool[] dot = { waiting > 0, false, v.Daily != null && v.Daily.GiftReady };
            const float W = 284f, Gap = 16f;
            for (int i = 0; i < 3; i++)
            {
                var tab = (PassTab)i;
                var pos = new Vector2((i - 1) * (W + Gap), y);
                Button b = v.Tab == tab ? GoldBtn(v.Body, names[i], pos, new Vector2(W, 88f), 34) : VelvetBtn(v.Body, names[i], pos, new Vector2(W, 88f), 34);
                b.onClick.AddListener(() =>
                {
                    if (v.Tab == tab) return;
                    v.Tab = tab;
                    v.List = null;
                    v.Scroll = -1f;
                    PassDraw(v);
                });
                if (dot[i]) Ui.Badge(b.transform, i == 0 ? Mathf.Min(99, waiting).ToString() : "!", new Vector2(1f, 1f), new Vector2(-14f, -10f), 42f);
            }
        }

        // ------------------------------------------------------------------ phần quà

        private const float PassRowH = 142f, PassColX = 252f, PassCellW = 384f;

        private static void PassRewards(PassView v, float top)
        {
            PassService p = v.Pass;
            float listTop = top - 66f, bottom = -PassTop + 180f, h = listTop - bottom;

            // hàng VIP nằm trên dải sẫm viền vàng, hàng thường để trần: nhìn là biết bên nào quý
            RectTransform lane = Ui.Node(v.Body, "VipLane");
            Ui.Place(lane, new Vector2(0.5f, 0.5f), new Vector2(PassColX, (top + bottom) * 0.5f - 4f), new Vector2(PassCellW + 22f, top - bottom + 14f));
            Image deep = Ui.Rounded(lane, new Color(0.08f, 0.02f, 0.06f, 0.45f), 34f, "Deep");
            Ui.Stretch(deep.rectTransform);
            LuxeSliced(lane, "rim", 40f, 30f, UiSprites.Outline, p.Vip ? Color.white : new Color(1f, 1f, 1f, 0.7f));

            Text free = Ui.Label(v.Body, "Miễn phí", 33, OnVelvet, TextAnchor.MiddleCenter, true);
            Box(free, new Vector2(-PassColX, top - 34f), new Vector2(PassCellW, 48f));
            Text vip = Ui.Shadowed(Ui.Label(v.Body, "VIP", 40, OnVelvetGold, TextAnchor.MiddleCenter, true), new Color(0.08f, 0.02f, 0.05f, 0.9f), -3f);
            Box(vip, new Vector2(PassColX + 28f, top - 34f), new Vector2(160f, 52f));
            Ui.Disc(v.Body, UiIcon.Crown, 48f, new Vector2(0.5f, 0.5f), new Vector2(PassColX - 46f, top - 32f));

            RectTransform list = ScrollBox(v.Body, new Vector2(0f, (listTop + bottom) * 0.5f), new Vector2(PassW - 72f, h), PassConfig.Levels * PassRowH);
            v.List = list;
            float max = list.sizeDelta.y - h;
            if (v.Scroll < 0f)   // mở ra là thấy ngay chỗ đang đứng: quà chưa nhận thấp nhất, không có thì mốc hiện tại
            {
                int at = p.Level;
                for (int i = p.Level; i >= 1; i--)
                    if (p.CanClaim(i, false) || p.CanClaim(i, true)) at = i;
                v.Scroll = (at - 1.6f) * PassRowH;
            }
            list.anchoredPosition = new Vector2(0f, Mathf.Clamp(v.Scroll, 0f, max));

            Image rail = Ui.Rounded(list, new Color(0.06f, 0.01f, 0.04f, 0.6f), 7f, "Rail");
            Ui.Place(rail.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -PassConfig.Levels * PassRowH * 0.5f), new Vector2(14f, PassConfig.Levels * PassRowH - PassRowH));
            float done = Mathf.Clamp(p.Points / (float)PassConfig.PointsPerLevel - 1f, 0f, PassConfig.Levels - 1f) * PassRowH;
            if (done > 0f)
            {
                Image fill = Ui.Rounded(list, UiTheme.Accent, 7f, "RailDone");
                Ui.Place(fill.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -PassRowH * 0.5f - done * 0.5f), new Vector2(14f, done));
            }
            for (int i = 1; i <= PassConfig.Levels; i++)
            {
                float y = -(i - 0.5f) * PassRowH;
                bool reached = i <= p.Level;
                RectTransform node = Ui.Node(list, "Mark" + i);
                Ui.Place(node, new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(92f, 92f));
                if (reached)
                {
                    Image medal = Ui.Img(node, Luxe("medal", 0f, UiSprites.Dot), Color.white, "Medal");
                    Ui.Stretch(medal.rectTransform);
                }
                else
                {
                    Image rim = Ui.Img(node, UiSprites.Dot(), Prim.Hex("#9C7440"), "Rim");
                    Ui.Stretch(rim.rectTransform, 10f, 10f, 10f, 10f);
                    Image face = Ui.Img(node, UiSprites.Dot(), Prim.Hex("#2C1020"), "Face");
                    Ui.Stretch(face.rectTransform, 13.5f, 13.5f, 13.5f, 13.5f);
                }
                Text n = Ui.Label(node, i.ToString(), 33, reached ? UiTheme.InkDark : OnVelvetSoft, TextAnchor.MiddleCenter, true);
                Ui.Stretch(n.rectTransform);
                PassCell(v, list, i, false, new Vector2(-PassColX, y));
                PassCell(v, list, i, true, new Vector2(PassColX, y));
            }

            float by = -PassTop + 104f;
            int waiting = p.Waiting;
            if (p.Vip)
            {
                TakeAll(new Vector2(0f, by), 872f, waiting > 0 ? "Nhận hết " + waiting + " phần quà" : p.Level == 0 ? "Chưa có quà để nhận" : "Đã nhận hết quà tới mốc " + p.Level);
                return;
            }
            TakeAll(new Vector2(-288f, by), 296f, waiting > 0 ? "Nhận hết " + waiting : p.Level == 0 ? "Chưa có quà" : "Đã nhận hết");
            Button buy = GoldBtn(v.Body, "Mở VIP · " + PassConfig.VipGems, new Vector2(156f, by), new Vector2(560f, 122f), 46, true);
            RectTransform bf = buy.GetComponent<UiButtonLook>().Face.rectTransform;
            Ui.Disc(bf, UiIcon.Crown, 66f, new Vector2(0f, 0.5f), new Vector2(72f, 2f));
            Ui.Disc(bf, UiIcon.Gem, 58f, new Vector2(1f, 0.5f), new Vector2(-72f, 1f));
            buy.onClick.AddListener(() => v.Act.BuyVip?.Invoke());

            void TakeAll(Vector2 pos, float width, string text)
            {
                Button all = waiting > 0 ? Btn(v.Body, text, UiStyle.Mint, pos, new Vector2(width, 122f), 36) : VelvetBtn(v.Body, text, pos, new Vector2(width, 122f), 32);
                all.interactable = waiting > 0;
                all.onClick.AddListener(() =>
                {
                    List<PassReward> got = p.ClaimAll();
                    if (got.Count == 0) return;
                    Toast("Đã nhận: " + PassService.TextOf(got), 4f);
                    PassDraw(v);
                    if (got.Exists(r => r.Good == ShopGood.StoneAny)) v.Act.PickStone?.Invoke();
                });
            }
        }

        /// <summary>
        /// 1 phần quà. Nhận được: viền vàng + nhãn "Nhận" (cả ô là nút). Nhận rồi: mờ + dấu tích. Chưa mở VIP: cả ô VIP mờ + ổ khóa, chạm vào thì sang mua VIP
        /// (Dat 26/12: "Battle pass vip nếu chưa nạp cũng làm mờ luôn").
        /// </summary>
        private static void PassCell(PassView v, RectTransform list, int level, bool vip, Vector2 pos)
        {
            PassService p = v.Pass;
            PassReward r = PassConfig.Reward(level, vip);
            if (!r.Any) return;
            bool can = p.CanClaim(level, vip), claimed = p.Claimed(level, vip), locked = vip && !p.Vip;
            var size = new Vector2(PassCellW, PassRowH - 16f);
            RectTransform root = Ui.Node(list, (vip ? "Vip" : "Free") + level);
            Ui.Place(root, new Vector2(0.5f, 1f), pos, size);
            Color ink, soft;
            Image edge;
            if (vip)
            {
                if (can) Glow(root, new Color(1f, 0.82f, 0.4f, 0.55f));
                Color cloth = v.Look.Cell;
                edge = Ui.Rounded(root, claimed ? Color.Lerp(cloth, Prim.Hex("#1A0812"), 0.55f) : cloth, 26f, "Face");
                edge.sprite = UiSprites.Bevel();
                Ui.Stretch(edge.rectTransform, 3f, 3f, 3f, 3f);
                LuxeSliced(root, "rim", 40f, 26f, UiSprites.Outline, claimed ? new Color(0.7f, 0.62f, 0.55f, 0.8f) : Color.white);
                ink = claimed ? new Color(1f, 0.94f, 0.81f, 0.6f) : OnVelvet;
                soft = claimed ? new Color(1f, 0.85f, 0.47f, 0.55f) : OnVelvetGold;
            }
            else
            {
                edge = Ui.Rounded(root, can ? UiTheme.Accent : Prim.Hex("#C39A5C"), 28f, "Edge");
                Ui.Stretch(edge.rectTransform);
                Image face = Ui.Rounded(root, claimed ? Prim.Hex("#D9C7A9") : can ? Prim.Hex("#FFF3CF") : UiTheme.Card, 24f, "Face");
                Ui.Stretch(face.rectTransform, can ? 6f : 3f, can ? 9f : 6f, can ? 6f : 3f, can ? 6f : 3f);
                ink = claimed ? Prim.Hex("#8C7454") : UiTheme.Ink;
                soft = claimed ? Prim.Hex("#8C7454") : UiTheme.InkSoft;
            }
            Image pic = Ui.Disc(root, r.IsCoin ? UiIcon.Coin : GoodIcon(r.Good), 72f, new Vector2(0f, 0.5f), new Vector2(64f, 1f), false, !claimed);
            float tw = size.x - 122f - (claimed || locked ? 70f : 16f);   // nhận được: nhãn "Nhận" nằm dưới, tên dùng hết bề ngang
            string name = r.IsCoin ? "Coin" : ShopCatalog.Of(r.Good).Name, count = r.IsCoin ? r.Coins.ToString() : r.Count + " " + ShopCatalog.Of(r.Good).Unit;
            Text a = Ui.Fit(Ui.Label(root, name, 31, ink, TextAnchor.LowerLeft, true), 18);
            Ui.Place(a.rectTransform, new Vector2(0f, 0.5f), new Vector2(120f + tw * 0.5f, can ? 26f : 22f), new Vector2(tw, 44f));
            Text b = Ui.Fit(Ui.Label(root, count, 28, soft, TextAnchor.UpperLeft, vip), 18);
            Ui.Place(b.rectTransform, new Vector2(0f, 0.5f), new Vector2(120f + tw * 0.5f, -22f), new Vector2(tw, 40f));
            if (claimed)
            {
                Image ok = Ui.Art(root, UiIcon.Check, UiTheme.LeafDeep, 48f, 0.85f);
                Ui.Place(ok.rectTransform, new Vector2(1f, 0.5f), new Vector2(-40f, 2f), ok.rectTransform.sizeDelta);
                return;
            }
            if (locked)
            {
                Image veil = Ui.Rounded(root, new Color(0.1f, 0.03f, 0.08f, 0.48f), 26f, "Veil");
                Ui.Stretch(veil.rectTransform);
                Image key = Ui.Art(root, UiIcon.Lock, OnVelvetGold, 42f, 0.95f);
                Ui.Place(key.rectTransform, new Vector2(1f, 0.5f), new Vector2(-40f, 2f), key.rectTransform.sizeDelta);
                Hit(() => v.Act.BuyVip?.Invoke());
                return;
            }
            if (!can) return;
            Image pill = Ui.Rounded(root, UiTheme.LeafDeep, 26f, "Take");
            Ui.Place(pill.rectTransform, new Vector2(1f, 0.5f), new Vector2(-66f, -26f), new Vector2(104f, 54f));
            Image pf = Ui.Rounded(pill.rectTransform, UiTheme.Leaf, 24f, "TakeFace");
            Ui.Stretch(pf.rectTransform, 2.5f, 5f, 2.5f, 2.5f);
            Text t = Ui.Label(pf.rectTransform, "Nhận", 29, Color.white, TextAnchor.MiddleCenter, true);
            Ui.Stretch(t.rectTransform);
            Hit(() =>
            {
                if (!p.Claim(level, vip, out PassReward got)) return;
                Toast("Đã nhận " + got.Text);
                PassDraw(v);
                if (got.Good == ShopGood.StoneAny) v.Act.PickStone?.Invoke();
            });

            void Hit(Action act)
            {
                edge.raycastTarget = true;
                var btn = root.gameObject.AddComponent<Button>();
                btn.targetGraphic = edge;
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() =>
                {
                    Sfx.Play(SoundId.UiTap, 0.3f);
                    act();
                });
            }
        }

        private static void Glow(RectTransform root, Color c)
        {
            Image g = Ui.Img(root, UiSprites.Shadow(), c, "Glow");
            g.type = Image.Type.Sliced;
            g.pixelsPerUnitMultiplier = UiSprites.ShadowRadius / 26f;
            float pad = Ui.ShadowPad / g.pixelsPerUnitMultiplier * 0.6f;
            Ui.Stretch(g.rectTransform, -pad, -pad, -pad, -pad);
        }

        /// <summary>Vừa mở VIP: ánh vàng lóe lên khắp hàng VIP rồi tan.</summary>
        private static void VipFlash(PassView v)
        {
            Image f = Ui.Img(v.Card, UiSprites.SoftGlow(), new Color(1f, 0.88f, 0.55f, 0.9f), "Flash");
            Ui.Place(f.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(PassColX - 60f, -140f), new Vector2(1000f, 1700f));
            float t = 0f;
            f.gameObject.AddComponent<UiTicker>().Tick = () =>
            {
                t += Time.unscaledDeltaTime;
                f.color = new Color(1f, 0.88f, 0.55f, 0.9f * Mathf.Clamp01(1f - t / 1.1f));
                if (t >= 1.1f) UnityEngine.Object.Destroy(f.gameObject);
            };
        }

        // ------------------------------------------------------------------ mua VIP

        /// <summary>
        /// Xác nhận mua VIP: kể đúng những gì nhận được, dùng tới khi nào, không tự gia hạn, đang có bao nhiêu Ngọc. `chosen`: 0 = mua, 1 = thôi. Thiếu Ngọc mà bản này không bán Ngọc thì nút mua khóa.
        /// </summary>
        public static void ShowVipOffer(PassService p, int gems, Action<int> chosen)
        {
            int coins = 0, goods = 0;
            for (int i = 1; i <= PassConfig.Levels; i++)
            {
                PassReward r = PassConfig.Reward(i, true);
                coins += r.Coins;
                if (!r.IsCoin && r.Good != ShopGood.StoneAny) goods += r.Count;
            }
            int days = p.DaysLeft, missing = PassConfig.VipGems - gems;
            var rows = new List<(UiIcon icon, string head, string text)>
            {
                (UiIcon.Gift, "Thêm 30 phần quà", coins + " Coin, " + goods + " món đồ ăn, vitamin, pháo hoa, đèn trời"),
                (UiIcon.Stone, "1 đá chọn hệ ở mốc 30", "Bạn chọn 1 trong 5 viên lúc nhận, dùng 1 lần khi bé lên Adult"),
                (UiIcon.Check, p.Level > 0 ? "Nhận ngay quà VIP mốc 1 tới " + p.Level : "Lên mốc nào nhận quà mốc đó", p.Level > 0 ? "Các mốc sau nhận khi bạn lên tới" : "Điểm có từ nhiệm vụ ngày và nhiệm vụ tuần"),
                (UiIcon.Clock, "Dùng tới 6 giờ sáng " + p.EndText() + ", còn " + days + " ngày", "Hết mùa là hết, không tự gia hạn"),
            };
            if (days <= PassConfig.LateDays && p.Level < PassConfig.Levels)
                rows.Add((UiIcon.Info, "Mùa này sắp hết", "Mỗi ngày lên được chừng 1 mốc, bạn tính kỹ nhé"));
            const float W = 970f, RowH = 118f;
            float h = HeadH + rows.Count * RowH + 86f + 192f, top = h * 0.5f;
            RectTransform area = Bubble("Vip");
            if (area == null) return;
            Velvet look = Velvets[PassConfig.ThemeOf(p.Number)];
            RectTransform card = LuxeCard(area, new Vector2(W, h), look, "VIP mùa " + p.Number, UiIcon.Crown, () => Pick(1));
            for (int i = 0; i < rows.Count; i++)
            {
                float y = top - HeadH - (i + 0.5f) * RowH - 6f;
                Image back = Ui.Rounded(card, new Color(0.08f, 0.02f, 0.05f, 0.4f), 30f, "Row");
                Ui.Place(back.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(W - 104f, RowH - 12f));
                Ui.Disc(card, rows[i].icon, 62f, new Vector2(0.5f, 0.5f), new Vector2(-370f, y));
                Text a = Ui.Fit(Ui.Label(card, rows[i].head, 35, OnVelvetGold, TextAnchor.MiddleLeft, true), 22);
                Box(a, new Vector2(56f, y + 21f), new Vector2(720f, 48f));
                Text b = Ui.Fit(Ui.Label(card, rows[i].text, 28, OnVelvet, TextAnchor.MiddleLeft), 19);
                Box(b, new Vector2(56f, y - 22f), new Vector2(720f, 42f));
            }
            Text have = Ui.Label(card, "Bạn đang có " + gems + " Ngọc" + (missing > 0 ? ", còn thiếu " + missing : ""), 31, missing > 0 ? Prim.Hex("#FFB49C") : OnVelvet, TextAnchor.MiddleCenter, true);
            Box(have, new Vector2(0f, -top + 206f), new Vector2(860f, 46f));
            bool on = missing <= 0;
            string label = on ? "Mua · " + PassConfig.VipGems : "Chưa đủ Ngọc";
            var at = new Vector2(-218f, -top + 106f);
            Button yes = on ? GoldBtn(card, label, at, new Vector2(420f, 118f), 40, true) : VelvetBtn(card, label, at, new Vector2(420f, 118f), 38);
            yes.interactable = on;
            if (on) Ui.Disc(yes.GetComponent<UiButtonLook>().Face.rectTransform, UiIcon.Gem, 50f, new Vector2(1f, 0.5f), new Vector2(-62f, 1f));
            yes.onClick.AddListener(() => Pick(0));
            VelvetBtn(card, "Để sau", new Vector2(218f, -top + 106f), new Vector2(420f, 118f), 38).onClick.AddListener(() => Pick(1));

            void Pick(int i)
            {
                Close();
                chosen?.Invoke(i);
            }
        }

        // ------------------------------------------------------------------ nhiệm vụ

        private static void PassMissions(PassView v, float top)
        {
            PassService p = v.Pass;
            const float RowH = 122f, HeadRow = 62f, BonusH = 62f;
            float contentH = HeadRow * 2f + (p.Daily.Count + p.Weekly.Count) * RowH + BonusH + 20f, bottom = -PassTop + 48f, h = top - bottom;
            RectTransform list = ScrollBox(v.Body, new Vector2(0f, (top + bottom) * 0.5f), new Vector2(PassW - 72f, h), contentH);
            v.List = list;
            list.anchoredPosition = new Vector2(0f, Mathf.Clamp(v.Scroll, 0f, list.sizeDelta.y - h));
            float y = 0f;
            Section("Hôm nay", "Đổi mới sau " + Span(p.UntilDaily));
            for (int i = 0; i < p.Daily.Count; i++) Row(p.Daily[i], i);
            Text all = Ui.Fit(Ui.Label(list, p.AllDailyDone ? "Xong cả " + p.Daily.Count + " nhiệm vụ, đã thêm " + PassConfig.AllDonePoints + " điểm" : "Xong cả " + p.Daily.Count + " nhiệm vụ: thêm " + PassConfig.AllDonePoints + " điểm", 28,
                                       p.AllDailyDone ? OnVelvetGold : OnVelvetSoft, TextAnchor.MiddleCenter, p.AllDailyDone), 20);
            Ui.Place(all.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -y - 24f), new Vector2(860f, 44f));
            y += BonusH;
            Section("Tuần này", "Đổi mới sau " + Span(p.UntilWeekly));
            for (int i = 0; i < p.Weekly.Count; i++) Row(p.Weekly[i], -1);

            void Section(string name, string note)
            {
                Text a = Ui.Label(list, name, 37, OnVelvetGold, TextAnchor.MiddleLeft, true);
                Ui.Place(a.rectTransform, new Vector2(0.5f, 1f), new Vector2(-260f, -y - 30f), new Vector2(360f, 50f));
                Text b = Ui.Fit(Ui.Label(list, note, 26, OnVelvetSoft, TextAnchor.MiddleRight), 18);
                Ui.Place(b.rectTransform, new Vector2(0.5f, 1f), new Vector2(180f, -y - 30f), new Vector2(520f, 44f));
                y += HeadRow;
            }

            void Row(PassMission m, int daily)
            {
                RectTransform row = Ui.Node(list, "Mission");
                Ui.Place(row, new Vector2(0.5f, 1f), new Vector2(0f, -y - RowH * 0.5f + 5f), new Vector2(880f, RowH - 14f));
                Image edge = Ui.Rounded(row, Prim.Hex("#DCC092"), 28f, "Edge");
                Ui.Stretch(edge.rectTransform);
                Image face = Ui.Rounded(row, m.Done ? Prim.Hex("#D9C7A9") : UiTheme.Card, 25f, "Face");
                Ui.Stretch(face.rectTransform, 3f, 6f, 3f, 3f);
                Ui.Disc(row, MissionIcon(m.Kind), 62f, new Vector2(0f, 0.5f), new Vector2(60f, 2f), false, !m.Done);
                bool swap = daily >= 0 && p.CanSwap(daily);
                float right = swap ? 268f : 142f, tw = 880f - 116f - right;
                Text t = Ui.Fit(Ui.Label(row, PassConfig.MissionText(m.Kind, m.Target), 32, m.Done ? UiTheme.InkSoft : UiTheme.Ink, TextAnchor.MiddleLeft, true), 20);
                Ui.Place(t.rectTransform, new Vector2(0f, 0.5f), new Vector2(116f + tw * 0.5f, m.Done ? 2f : 22f), new Vector2(tw, 48f));
                if (!m.Done)
                {
                    float bw = tw - 110f;
                    UiBar bar = Ui.Bar(row, new Vector2(bw, 22f), UiTheme.Leaf);
                    Ui.Place((RectTransform)bar.transform, new Vector2(0f, 0.5f), new Vector2(116f + bw * 0.5f, -24f), new Vector2(bw, 22f));
                    bar.Set(m.Progress / (float)Mathf.Max(1, m.Target), true);
                    Text n = Ui.Label(row, m.Progress + "/" + m.Target, 26, UiTheme.InkSoft, TextAnchor.MiddleRight, true);
                    Ui.Place(n.rectTransform, new Vector2(0f, 0.5f), new Vector2(116f + tw - 50f, -24f), new Vector2(100f, 36f));
                }
                Text pts = Ui.Label(row, "+" + m.Points, 38, m.Done ? UiTheme.LeafDeep : UiTheme.InkAccent, TextAnchor.MiddleCenter, true);
                Ui.Place(pts.rectTransform, new Vector2(1f, 0.5f), new Vector2(-70f, m.Done ? 2f : 14f), new Vector2(120f, 48f));
                if (m.Done)
                {
                    pts.rectTransform.anchoredPosition = new Vector2(-104f, 2f);
                    Image ok = Ui.Art(row, UiIcon.Check, UiTheme.LeafDeep, 46f);
                    Ui.Place(ok.rectTransform, new Vector2(1f, 0.5f), new Vector2(-42f, 2f), ok.rectTransform.sizeDelta);
                }
                else
                {
                    Text unit = Ui.Label(row, "điểm", 24, UiTheme.InkSoft);
                    Ui.Place(unit.rectTransform, new Vector2(1f, 0.5f), new Vector2(-70f, -22f), new Vector2(120f, 34f));
                }
                if (swap)
                {
                    Button b = Ui.Button(row, "Đổi", UiStyle.Light, new Vector2(116f, 78f), null, 30);
                    Ui.Place((RectTransform)b.transform, new Vector2(1f, 0.5f), new Vector2(-196f, 1f), new Vector2(116f, 78f));
                    b.onClick.AddListener(() =>
                    {
                        if (!p.Swap(daily)) return;
                        Toast("Nhiệm vụ mới: " + PassConfig.MissionText(p.Daily[daily].Kind, p.Daily[daily].Target) + ". Mỗi ngày đổi được 1 lần.", 3.5f);
                        PassDraw(v);
                    });
                }
                y += RowH;
            }
        }

        // ------------------------------------------------------------------ điểm danh

        private const float CheckInW = 960f, CheckInH = 806f;

        /// <summary>Bảng điểm danh (Dat 26/12: "tự động hiện lúc vào game lần đầu tiên trong ngày"). Bong bóng thường: chạm X hoặc chơi tiếp đều được, chưa nhận thì còn ở battle pass ▸ Điểm danh.</summary>
        public static void ShowCheckIn(DailyService daily)
        {
            if (daily == null) return;
            RectTransform area = Bubble("CheckIn");
            if (area == null) return;
            RectTransform card = BubbleCard(area, new Vector2(CheckInW, CheckInH));
            Head(card, "Điểm danh", Close, UiIcon.Calendar);
            RectTransform body = Ui.Node(card, "Body");
            Ui.Stretch(body);
            CheckInDays(body, daily, CheckInH * 0.5f - HeadH - 6f, CheckInW, false, Close);
        }

        /// <summary>7 ô quà của chuỗi ngày (hàng trên 4 ô, hàng dưới 3 ô, ngày 7 rộng gấp đôi) + nút nhận. Ngày đã điểm danh sáng + dấu tích, ngày chưa tới mờ đi,
        /// hôm nay viền mật ong (Dat 26/12: "Điểm danh không cần chú thích rule, làm mờ các ngày chưa điểm danh"). velvet = nằm trên nhung của thẻ battle pass. `after` chạy sau khi nhận.</summary>
        private static void CheckInDays(RectTransform body, DailyService daily, float top, float width, bool velvet, Action after)
        {
            if (daily == null) return;
            bool ready = daily.GiftReady;
            int today = daily.GiftDay;
            int[] coins = daily.Config.StreakCoins;
            Text head = Ui.Fit(Ui.Label(body, ready ? "Bạn đã vào game " + daily.Streak + " ngày liên tiếp" : "Hôm nay nhận rồi, mai quay lại nhé", 36, velvet ? OnVelvet : UiTheme.Ink, TextAnchor.MiddleCenter, true), 22);
            Box(head, new Vector2(0f, top - 26f), new Vector2(width - 90f, 50f));
            const float Gap = 16f;
            float H = velvet ? 262f : 206f, big = velvet ? 1.35f : 1f;
            float w = (width - 92f - Gap * 3f) / 4f, y = top - 66f - H * 0.5f;
            for (int i = 0; i < coins.Length; i++)
            {
                int day = i + 1, col = i % 4, row = i / 4;
                bool wide = day == 7, now = day == today, got = day < today || now && !ready;
                float cw = wide ? w * 2f + Gap : w, x = -(width - 92f) * 0.5f + col * (w + Gap) + cw * 0.5f;
                RectTransform cell = Ui.Node(body, "Day" + day);
                Ui.Place(cell, new Vector2(0.5f, 0.5f), new Vector2(x, y - row * (H + Gap)), new Vector2(cw, H));
                bool hot = now && ready, later = !got && !hot;
                float dim = later ? 0.38f : 1f;
                if (hot) Glow(cell, new Color(1f, 0.76f, 0.25f, 0.6f));
                Image edge = Ui.Rounded(cell, hot ? UiTheme.Accent : got ? UiTheme.LeafDeep : new Color(0.8f, 0.66f, 0.45f, velvet ? 0.55f : 0.5f), 30f, "Edge");
                Ui.Stretch(edge.rectTransform);
                Image face = Ui.Rounded(cell, hot ? Prim.Hex("#FFF3CF") : got ? Prim.Hex("#EDF4D3") : velvet ? Prim.Hex("#A8908B") : Prim.Hex("#EFE3CB"), 26f, "Face");
                Ui.Stretch(face.rectTransform, hot ? 7f : 3f, hot ? 10f : 6f, hot ? 7f : 3f, hot ? 7f : 3f);
                Color ink = later ? new Color(UiTheme.Ink.r, UiTheme.Ink.g, UiTheme.Ink.b, velvet ? 0.6f : 0.42f) : UiTheme.Ink;
                Text d = Ui.Label(cell, hot ? "Hôm nay" : "Ngày " + day, 28, hot ? UiTheme.InkAccent : got ? UiTheme.LeafDeep : ink, TextAnchor.MiddleCenter, true);
                Ui.Place(d.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(cw - 16f, 38f));
                Image pic = Ui.Disc(cell, wide ? UiIcon.Chest : UiIcon.Coin, (wide ? 80f : 66f) * big * (hot ? 1.1f : 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, 2f));
                pic.color = new Color(1f, 1f, 1f, dim);
                Text c = Ui.Label(cell, "+" + coins[i], velvet ? 42 : 36, ink, TextAnchor.MiddleCenter, true);
                Ui.Place(c.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, velvet ? 42f : 36f), new Vector2(cw - 16f, 52f));
                if (!got) continue;
                Image ok = Ui.Art(cell, UiIcon.Check, UiTheme.LeafDeep, 46f);
                Ui.Place(ok.rectTransform, new Vector2(1f, 0f), new Vector2(-34f, 40f), ok.rectTransform.sizeDelta);
            }
            Button take = Btn(body, ready ? "Nhận " + daily.GiftCoins + " Coin" : "Đã nhận hôm nay", UiStyle.Mint, new Vector2(0f, y - H * 1.5f - Gap - 88f), new Vector2(width - 92f, 116f), 42);
            Ui.Restyle(take, ready ? UiStyle.Mint : UiStyle.Light, ready);
            take.onClick.AddListener(() =>
            {
                int got = daily.ClaimGift();
                if (got > 0) Toast("+" + got + " Coin · điểm danh ngày " + daily.GiftDay + "/7");
                after?.Invoke();
            });
        }
    }
}
