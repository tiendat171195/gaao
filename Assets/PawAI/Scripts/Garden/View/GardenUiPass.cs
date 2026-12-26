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
        private const float PassW = 984f, PassH = 1540f, PassTop = PassH * 0.5f;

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

        /// <summary>Thẻ battle pass đang mở: thẻ nào, cuộn tới đâu.</summary>
        private sealed class PassView
        {
            public PassService Pass;
            public DailyService Daily;
            public Action BuyVip, PickStone;
            public PassTab Tab;
            public RectTransform Card, Body;
            public RectTransform List;
            public float Scroll = -1f;
        }

        /// <summary>
        /// Battle pass (GDD G92): đầu thẻ là mốc + điểm, dưới là 3 thẻ Phần quà · Nhiệm vụ · Điểm danh. `buyVip` mở thẻ xác nhận mua, `pickStone` mở thẻ chọn viên đá vừa nhận (SceneFlowPass).
        /// </summary>
        public static void ShowPass(PassService pass, DailyService daily, Action buyVip, PassTab tab = PassTab.Rewards, Action pickStone = null)
        {
            if (pass?.Season == null) return;
            RectTransform area = Bubble("Pass");
            if (area == null) return;
            var v = new PassView { Pass = pass, Daily = daily, BuyVip = buyVip, PickStone = pickStone, Tab = tab, Card = BubbleCard(area, new Vector2(PassW, PassH)) };
            Head(v.Card, pass.SeasonName, Close, UiIcon.Pass);
            PassDraw(v);
            string day = daily?.Today;
            float next = 0f;
            v.Card.gameObject.AddComponent<UiTicker>().Tick = () =>   // đang mở mà sang ngày / mùa mới, hoặc việc trong vườn vừa xong: vẽ lại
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
            PassStatus(v, PassTop - HeadH - 62f);
            PassTabs(v, PassTop - HeadH - 184f);
            float top = PassTop - HeadH - 242f;
            if (v.Tab == PassTab.Rewards) PassRewards(v, top);
            else if (v.Tab == PassTab.Missions) PassMissions(v, top);
            else CheckInDays(v.Body, v.Daily, top - 20f, PassW, () => PassDraw(v));
        }

        /// <summary>Mốc đang ở + thanh điểm tới mốc sau + còn mấy ngày.</summary>
        private static void PassStatus(PassView v, float y)
        {
            PassService p = v.Pass;
            int level = p.Level;
            bool full = level >= PassConfig.Levels;
            RectTransform badge = Ui.Node(v.Body, "Level");
            Ui.Place(badge, new Vector2(0.5f, 0.5f), new Vector2(-400f, y), new Vector2(112f, 112f));
            Image rim = Ui.Img(badge, UiSprites.Dot(), UiTheme.AccentDeep, "Rim");
            Ui.Stretch(rim.rectTransform);
            Image face = Ui.Img(badge, UiSprites.Dot(), UiTheme.Accent, "Face");
            Ui.Stretch(face.rectTransform, 5f, 5f, 5f, 5f);
            Text num = Ui.Label(badge, level.ToString(), 52, UiTheme.InkDark, TextAnchor.MiddleCenter, true);
            Ui.Place(num.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 9f), new Vector2(100f, 60f));
            Text cap = Ui.Label(badge, "mốc", 22, UiTheme.InkDark, TextAnchor.MiddleCenter, true);
            Ui.Place(cap.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -29f), new Vector2(90f, 28f));

            const float Left = -320f, W = 764f;
            Text line = Ui.Fit(Ui.Label(v.Body, full ? "Đã tới mốc cuối, giỏi quá!" : "Còn " + (PassConfig.PointsPerLevel - p.Points % PassConfig.PointsPerLevel) + " điểm tới mốc " + (level + 1), 32, UiTheme.Ink, TextAnchor.MiddleLeft, true), 22);
            Box(line, new Vector2(Left + 230f, y + 28f), new Vector2(460f, 46f));
            Text left = Ui.Fit(Ui.Label(v.Body, p.DaysLeft <= 1 ? "Hết mùa sau " + Span(p.UntilDaily) : "Còn " + p.DaysLeft + " ngày", 28, UiTheme.InkSoft, TextAnchor.MiddleRight), 18);
            Box(left, new Vector2(Left + W - 150f, y + 28f), new Vector2(300f, 46f));
            UiBar bar = Ui.Bar(v.Body, new Vector2(W, 34f), UiTheme.Leaf);
            Ui.Place((RectTransform)bar.transform, new Vector2(0.5f, 0.5f), new Vector2(Left + W * 0.5f, y - 22f), new Vector2(W, 34f));
            bar.Set(full ? 1f : p.Points % PassConfig.PointsPerLevel / (float)PassConfig.PointsPerLevel, true);
        }

        private static void PassTabs(PassView v, float y)
        {
            int waiting = v.Pass.Waiting;
            string[] names = { "Phần quà", "Nhiệm vụ", "Điểm danh" };
            bool[] dot = { waiting > 0, false, v.Daily != null && v.Daily.GiftReady };
            const float W = 288f, Gap = 16f;
            for (int i = 0; i < 3; i++)
            {
                var tab = (PassTab)i;
                Button b = Btn(v.Body, names[i], v.Tab == tab ? UiStyle.Sun : UiStyle.Light, new Vector2((i - 1) * (W + Gap), y), new Vector2(W, 88f), 34);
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

        private const float PassRowH = 142f;

        private static void PassRewards(PassView v, float top)
        {
            PassService p = v.Pass;
            Text free = Ui.Label(v.Body, "Thường", 32, UiTheme.Ink, TextAnchor.MiddleCenter, true);
            Box(free, new Vector2(-256f, top - 24f), new Vector2(380f, 44f));
            Text vip = Ui.Label(v.Body, p.Vip ? "VIP đã mở" : "VIP", 32, UiTheme.InkAccent, TextAnchor.MiddleCenter, true);
            Box(vip, new Vector2(256f, top - 24f), new Vector2(380f, 44f));
            float listTop = top - 52f, bottom = -PassTop + 168f, h = listTop - bottom;
            RectTransform list = ScrollBox(v.Body, new Vector2(0f, (listTop + bottom) * 0.5f), new Vector2(PassW - 48f, h), PassConfig.Levels * PassRowH);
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

            Image rail = Ui.Rounded(list, UiTheme.PaperCell, 6f, "Rail");
            Ui.Place(rail.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -PassConfig.Levels * PassRowH * 0.5f), new Vector2(12f, PassConfig.Levels * PassRowH - PassRowH));
            float done = Mathf.Clamp(p.Points / (float)PassConfig.PointsPerLevel - 1f, 0f, PassConfig.Levels - 1f) * PassRowH;
            if (done > 0f)
            {
                Image fill = Ui.Rounded(list, UiTheme.Leaf, 6f, "RailDone");
                Ui.Place(fill.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -PassRowH * 0.5f - done * 0.5f), new Vector2(12f, done));
            }
            for (int i = 1; i <= PassConfig.Levels; i++)
            {
                float y = -(i - 0.5f) * PassRowH;
                bool reached = i <= p.Level;
                RectTransform node = Ui.Node(list, "Mark" + i);
                Ui.Place(node, new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(76f, 76f));
                Image rim = Ui.Img(node, UiSprites.Dot(), reached ? UiTheme.LeafDeep : Prim.Hex("#CDA36C"), "Rim");
                Ui.Stretch(rim.rectTransform);
                Image face = Ui.Img(node, UiSprites.Dot(), reached ? UiTheme.Leaf : UiTheme.PaperDeep, "Face");
                Ui.Stretch(face.rectTransform, 4f, 4f, 4f, 4f);
                Text n = Ui.Label(node, i.ToString(), 34, reached ? Color.white : UiTheme.InkSoft, TextAnchor.MiddleCenter, true);
                Ui.Stretch(n.rectTransform);
                PassCell(v, list, i, false, new Vector2(-256f, y));
                PassCell(v, list, i, true, new Vector2(256f, y));
            }

            float by = -PassTop + 90f;
            int waiting = p.Waiting;
            bool both = !p.Vip;
            Button all = Btn(v.Body, waiting > 0 ? "Nhận hết " + waiting + " phần quà" : p.Level == 0 ? "Chưa có quà để nhận" : "Đã nhận hết quà tới mốc " + p.Level, waiting > 0 ? UiStyle.Mint : UiStyle.Light,
                             new Vector2(both ? -228f : 0f, by), new Vector2(both ? 436f : 892f, 112f), 34);
            Ui.Restyle(all, waiting > 0 ? UiStyle.Mint : UiStyle.Light, waiting > 0);
            all.onClick.AddListener(() =>
            {
                List<PassReward> got = p.ClaimAll();
                if (got.Count == 0) return;
                Toast("Đã nhận: " + PassService.TextOf(got), 4f);
                PassDraw(v);
                if (got.Exists(r => r.Good == ShopGood.StoneAny)) v.PickStone?.Invoke();
            });
            if (!both) return;
            Button buy = Btn(v.Body, "Mở VIP · " + PassConfig.VipGems, UiStyle.Sun, new Vector2(228f, by), new Vector2(436f, 112f), 38);
            Ui.Disc(buy.transform, UiIcon.Gem, 46f, new Vector2(0.5f, 0.5f), new Vector2(162f, 4f));
            buy.onClick.AddListener(() => v.BuyVip?.Invoke());
        }

        /// <summary>1 phần quà: nhận được thì viền mật ong + nhãn "Nhận" (cả ô là nút), nhận rồi thì mờ + dấu tích, VIP chưa mở thì có ổ khóa.</summary>
        private static void PassCell(PassView v, RectTransform list, int level, bool vip, Vector2 pos)
        {
            PassService p = v.Pass;
            PassReward r = PassConfig.Reward(level, vip);
            if (!r.Any) return;
            bool can = p.CanClaim(level, vip), claimed = p.Claimed(level, vip), locked = vip && !p.Vip;
            var size = new Vector2(396f, PassRowH - 16f);
            RectTransform root = Ui.Node(list, (vip ? "Vip" : "Free") + level);
            Ui.Place(root, new Vector2(0.5f, 1f), pos, size);
            Image edge = Ui.Rounded(root, can ? UiTheme.Accent : Prim.Hex("#DCC092"), 28f, "Edge");
            Ui.Stretch(edge.rectTransform);
            Image face = Ui.Rounded(root, claimed ? UiTheme.PaperOff : can ? Prim.Hex("#FFF3CF") : UiTheme.Card, 24f, "Face");
            Ui.Stretch(face.rectTransform, can ? 6f : 3f, can ? 9f : 6f, can ? 6f : 3f, can ? 6f : 3f);
            Ui.Disc(root, r.IsCoin ? UiIcon.Coin : GoodIcon(r.Good), 70f, new Vector2(0f, 0.5f), new Vector2(62f, 2f), false, !claimed);
            bool side = can || claimed || locked;
            float tw = size.x - 124f - (can ? 122f : side ? 78f : 14f);
            string name = r.IsCoin ? "Coin" : ShopCatalog.Of(r.Good).Name, count = r.IsCoin ? r.Coins.ToString() : r.Count + " " + ShopCatalog.Of(r.Good).Unit;
            Text a = Ui.Fit(Ui.Label(root, name, 31, claimed ? UiTheme.InkOff : UiTheme.Ink, TextAnchor.LowerLeft, true), 18);
            Ui.Place(a.rectTransform, new Vector2(0f, 0.5f), new Vector2(120f + tw * 0.5f, 22f), new Vector2(tw, 44f));
            Text b = Ui.Fit(Ui.Label(root, count, 28, claimed ? UiTheme.InkOff : UiTheme.InkSoft, TextAnchor.UpperLeft), 18);
            Ui.Place(b.rectTransform, new Vector2(0f, 0.5f), new Vector2(120f + tw * 0.5f, -22f), new Vector2(tw, 40f));
            if (claimed) Ui.Art(root, UiIcon.Check, UiTheme.LeafDeep, 48f, 0.8f);
            else if (!can && locked) Ui.Art(root, UiIcon.Lock, UiTheme.InkSoft, 44f, 0.75f);
            if (claimed || !can && locked)
            {
                var mark = (RectTransform)root.GetChild(root.childCount - 1);
                Ui.Place(mark, new Vector2(1f, 0.5f), new Vector2(-40f, 2f), mark.sizeDelta);
            }
            if (!can) return;
            Image pill = Ui.Rounded(root, UiTheme.LeafDeep, 26f, "Take");
            Ui.Place(pill.rectTransform, new Vector2(1f, 0.5f), new Vector2(-66f, 2f), new Vector2(100f, 56f));
            Image pf = Ui.Rounded(pill.rectTransform, UiTheme.Leaf, 24f, "TakeFace");
            Ui.Stretch(pf.rectTransform, 2.5f, 5f, 2.5f, 2.5f);
            Text t = Ui.Label(pf.rectTransform, "Nhận", 30, Color.white, TextAnchor.MiddleCenter, true);
            Ui.Stretch(t.rectTransform);
            edge.raycastTarget = true;
            var btn = root.gameObject.AddComponent<Button>();
            btn.targetGraphic = edge;
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() =>
            {
                if (!p.Claim(level, vip, out PassReward got)) return;
                Sfx.Play(SoundId.UiTap, 0.3f);
                Toast("Đã nhận " + got.Text);
                PassDraw(v);
                if (got.Good == ShopGood.StoneAny) v.PickStone?.Invoke();
            });
        }

        // ------------------------------------------------------------------ mua VIP

        /// <summary>
        /// Xác nhận mua VIP: kể đúng những gì nhận được, dùng tới khi nào, không tự gia hạn, đang có bao nhiêu Ngọc. `chosen`: 0 = mua (hoặc đi nạp nếu thiếu), 1 = thôi.
        /// </summary>
        public static void ShowVipOffer(PassService p, int gems, bool canTopUp, Action<int> chosen)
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
            const float W = 960f, RowH = 112f;
            float h = HeadH + rows.Count * RowH + 70f + 172f, top = h * 0.5f;
            RectTransform area = Bubble("Vip");
            if (area == null) return;
            RectTransform card = BubbleCard(area, new Vector2(W, h));
            Head(card, "VIP tháng " + p.Season.Id % 100, () => Pick(1), UiIcon.Crown);
            for (int i = 0; i < rows.Count; i++)
            {
                float y = top - HeadH - (i + 0.5f) * RowH + 4f;
                Ui.Disc(card, rows[i].icon, 64f, new Vector2(0.5f, 0.5f), new Vector2(-396f, y));
                Text a = Ui.Fit(Ui.Label(card, rows[i].head, 35, UiTheme.Ink, TextAnchor.MiddleLeft, true), 22);
                Box(a, new Vector2(55f, y + 22f), new Vector2(780f, 48f));
                Text b = Ui.Fit(Ui.Label(card, rows[i].text, 28, UiTheme.InkSoft, TextAnchor.MiddleLeft), 20);
                Box(b, new Vector2(55f, y - 21f), new Vector2(780f, 42f));
            }
            Text have = Ui.Label(card, "Bạn đang có " + gems + " Ngọc" + (missing > 0 ? ", còn thiếu " + missing : ""), 31, missing > 0 ? UiTheme.InkBad : UiTheme.Ink, TextAnchor.MiddleCenter, true);
            Box(have, new Vector2(0f, -top + 190f), new Vector2(860f, 46f));
            bool on = missing <= 0 || canTopUp;
            Button yes = Btn(card, missing <= 0 ? "Mua · " + PassConfig.VipGems : canTopUp ? "Nạp thêm Ngọc" : "Chưa đủ Ngọc", UiStyle.Mint, new Vector2(-222f, -top + 92f), new Vector2(424f, 116f), 38);
            Ui.Restyle(yes, UiStyle.Mint, on);
            if (missing <= 0) Ui.Disc(yes.transform, UiIcon.Gem, 46f, new Vector2(0.5f, 0.5f), new Vector2(130f, 4f));
            yes.onClick.AddListener(() => Pick(0));
            Btn(card, "Để sau", UiStyle.Light, new Vector2(222f, -top + 92f), new Vector2(424f, 116f), 38).onClick.AddListener(() => Pick(1));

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
            float contentH = HeadRow * 2f + (p.Daily.Count + p.Weekly.Count) * RowH + BonusH + 20f, bottom = -PassTop + 44f, h = top - bottom;
            RectTransform list = ScrollBox(v.Body, new Vector2(0f, (top + bottom) * 0.5f), new Vector2(PassW - 48f, h), contentH);
            v.List = list;
            list.anchoredPosition = new Vector2(0f, Mathf.Clamp(v.Scroll, 0f, list.sizeDelta.y - h));
            float y = 0f;
            Section("Hôm nay", "Đổi mới sau " + Span(p.UntilDaily));
            for (int i = 0; i < p.Daily.Count; i++) Row(p.Daily[i], i);
            Text all = Ui.Fit(Ui.Label(list, p.AllDailyDone ? "Xong cả " + p.Daily.Count + " nhiệm vụ, đã thêm " + PassConfig.AllDonePoints + " điểm" : "Xong cả " + p.Daily.Count + " nhiệm vụ: thêm " + PassConfig.AllDonePoints + " điểm", 28,
                                       p.AllDailyDone ? UiTheme.LeafDeep : UiTheme.InkSoft, TextAnchor.MiddleCenter, p.AllDailyDone), 20);
            Ui.Place(all.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -y - 24f), new Vector2(860f, 44f));
            y += BonusH;
            Section("Tuần này", "Đổi mới sau " + Span(p.UntilWeekly));
            for (int i = 0; i < p.Weekly.Count; i++) Row(p.Weekly[i], -1);

            void Section(string name, string note)
            {
                Text a = Ui.Label(list, name, 36, UiTheme.Ink, TextAnchor.MiddleLeft, true);
                Ui.Place(a.rectTransform, new Vector2(0.5f, 1f), new Vector2(-260f, -y - 30f), new Vector2(360f, 50f));
                Text b = Ui.Fit(Ui.Label(list, note, 26, UiTheme.InkSoft, TextAnchor.MiddleRight), 18);
                Ui.Place(b.rectTransform, new Vector2(0.5f, 1f), new Vector2(180f, -y - 30f), new Vector2(520f, 44f));
                y += HeadRow;
            }

            void Row(PassMission m, int daily)
            {
                RectTransform row = Ui.Node(list, "Mission");
                Ui.Place(row, new Vector2(0.5f, 1f), new Vector2(0f, -y - RowH * 0.5f + 5f), new Vector2(892f, RowH - 14f));
                Image edge = Ui.Rounded(row, Prim.Hex("#DCC092"), 28f, "Edge");
                Ui.Stretch(edge.rectTransform);
                Image face = Ui.Rounded(row, m.Done ? UiTheme.PaperOff : UiTheme.Card, 25f, "Face");
                Ui.Stretch(face.rectTransform, 3f, 6f, 3f, 3f);
                Ui.Disc(row, MissionIcon(m.Kind), 62f, new Vector2(0f, 0.5f), new Vector2(60f, 2f), false, !m.Done);
                bool swap = daily >= 0 && p.CanSwap(daily);
                float right = swap ? 268f : 142f, tw = 892f - 116f - right;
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

        private const float CheckInW = 960f, CheckInH = 850f;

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
            CheckInDays(body, daily, CheckInH * 0.5f - HeadH - 6f, CheckInW, Close);
        }

        /// <summary>7 ô quà của chuỗi ngày (hàng trên 4 ô, hàng dưới 3 ô, ngày 7 rộng gấp đôi) + nút nhận. `after` chạy sau khi nhận.</summary>
        private static void CheckInDays(RectTransform body, DailyService daily, float top, float width, Action after)
        {
            if (daily == null) return;
            bool ready = daily.GiftReady;
            int today = daily.GiftDay;
            int[] coins = daily.Config.StreakCoins;
            Text head = Ui.Fit(Ui.Label(body, ready ? "Bạn đã vào game " + daily.Streak + " ngày liên tiếp" : "Hôm nay nhận rồi, mai quay lại nhé", 34, UiTheme.Ink, TextAnchor.MiddleCenter, true), 22);
            Box(head, new Vector2(0f, top - 24f), new Vector2(width - 90f, 48f));
            Text note = Ui.Fit(Ui.Label(body, "Ngày mới bắt đầu lúc 6 giờ sáng (GMT+7). Lỡ 1 ngày thì lùi 1 bậc.", 26, UiTheme.InkSoft), 18);
            Box(note, new Vector2(0f, top - 66f), new Vector2(width - 90f, 40f));
            const float Gap = 16f, H = 206f;
            float w = (width - 92f - Gap * 3f) / 4f, y = top - 102f - H * 0.5f;
            for (int i = 0; i < coins.Length; i++)
            {
                int day = i + 1, col = i % 4, row = i / 4;
                bool wide = day == 7, now = day == today, got = day < today || now && !ready;
                float cw = wide ? w * 2f + Gap : w, x = -(width - 92f) * 0.5f + col * (w + Gap) + cw * 0.5f;
                RectTransform cell = Ui.Node(body, "Day" + day);
                Ui.Place(cell, new Vector2(0.5f, 0.5f), new Vector2(x, y - row * (H + Gap)), new Vector2(cw, H));
                bool hot = now && ready;
                Image edge = Ui.Rounded(cell, hot ? UiTheme.Accent : Prim.Hex("#DCC092"), 30f, "Edge");
                Ui.Stretch(edge.rectTransform);
                Image face = Ui.Rounded(cell, got ? UiTheme.PaperOff : hot ? Prim.Hex("#FFF3CF") : UiTheme.Card, 26f, "Face");
                Ui.Stretch(face.rectTransform, hot ? 7f : 3f, hot ? 10f : 6f, hot ? 7f : 3f, hot ? 7f : 3f);
                Text d = Ui.Label(cell, hot ? "Hôm nay" : "Ngày " + day, 28, got ? UiTheme.InkOff : hot ? UiTheme.InkAccent : UiTheme.InkSoft, TextAnchor.MiddleCenter, true);
                Ui.Place(d.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(cw - 16f, 38f));
                Ui.Disc(cell, wide ? UiIcon.Chest : UiIcon.Coin, wide ? 80f : 66f, new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), false, !got);
                Text c = Ui.Label(cell, "+" + coins[i], 36, got ? UiTheme.InkOff : UiTheme.Ink, TextAnchor.MiddleCenter, true);
                Ui.Place(c.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 36f), new Vector2(cw - 16f, 46f));
                if (!got) continue;
                Image ok = Ui.Art(cell, UiIcon.Check, UiTheme.LeafDeep, 62f);
                Ui.Place(ok.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), ok.rectTransform.sizeDelta);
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
