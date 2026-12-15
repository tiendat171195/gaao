using System;
using System.Collections.Generic;
using System.Globalization;
using PawAI.Battle;
using PawAI.Battle.View;
using PawAI.Core;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Garden;
using PawAI.Garden.View;
using PawAI.Pet;
using PawAI.Pet.View;
using UnityEngine;

namespace PawAI.App
{
    /// <summary>
    /// Phase 12 — cho người thích chăm bé hơn đánh nhau: sổ tay của bé (tình thân, sở thích, trò, kỷ niệm, đi dạo),
    /// dạy trò bằng vuốt, bảo bé làm trò, chọn nơi đi dạo + vào màn Đi dạo, tin vui (lên cấp tình thân, món khoái, sinh nhật,
    /// kỷ niệm "lần đầu"). Chỉ nối UI với service — luật ở BondService / TrickService / MemoryService / WalkService.
    /// </summary>
    public static partial class SceneFlow
    {
        private static readonly string[] BookTabs = { "Tình thân", "Sở thích", "Trò", "Kỷ niệm", "Đi dạo", "Nhật ký", "Bộ não" };
        private static readonly List<KeyValuePair<string, string>> _careCards = new List<KeyValuePair<string, string>>();
        private static readonly List<string> _careToasts = new List<string>();
        private static int _bookTab, _seenMemories;
        private static float _careToastFree, _diaryAfter;

        private static string PetName => _services?.Get<PetService>().Current?.Name ?? "Bé";

        private static string Num(float v) => Mathf.RoundToInt(v).ToString(CultureInfo.InvariantCulture);

        private static void HookCare(ServiceLocator s)
        {
            if (Garden == null) return;
            Garden.PetBookTapped = () => OpenPetBook(_bookTab);
            Garden.BookHasNews = BookHasNews;
            Garden.EverySecond = FlushCareNews;
            Garden.TrickCommanded = DoTrick;   // chạm giữ bé + vuốt mũi tên của trò (Phase 15.2; Phase 1 gác dạy trò: vườn không nhận lệnh)
            _seenMemories = MemCount();
            _diaryAfter = Time.unscaledTime + 6f;   // vào vườn: bé ra chào trước, rồi mới mở nhật ký
            var bus = s.Get<EventBus>();
            bus.Subscribe<BondLevelUp>(OnBondLevelUp);
            bus.Subscribe<FavoriteFound>(OnFavoriteFound);
            bus.Subscribe<PetBirthday>(OnBirthday);
            bus.Subscribe<GrowthRewarded>(OnGrowthRewarded);
            bus.Subscribe<MemoryAdded>(OnMemory);
            bus.Subscribe<PetCreated>(e => _seenMemories = MemCount());
        }

        private static int MemCount() => _services != null && _services.TryGet(out MemoryService mem) ? mem.Count : 0;

        /// <summary>Trái tim trên sổ tay đập rộn ràng: có quà của bé, hoặc có kỷ niệm mới chưa xem.</summary>
        private static bool BookHasNews()
        {
            if (_services == null || !_services.TryGet(out BondService bond)) return false;
            bool diary = _services.TryGet(out DiaryService d) && d.HasUnread;
            return bond.GiftReady || (Features.Book && MemCount() > _seenMemories) || diary;   // thẻ Kỷ niệm ẩn ở Phase 1
        }

        // ------------------------------------------------------------------ tin vui (hiện khi đang ở vườn)

        private static void OnBondLevelUp(BondLevelUp e)
        {
            BondConfig c = _services.Get<PetService>().Config.Bond;
            string unlock = BondService.UnlockText(e.Level, c);
            _careCards.Add(new KeyValuePair<string, string>("Tình thân: " + BondRules.Title(e.Level) + "!",
                PetName + " và bạn đã thành " + BondRules.Title(e.Level) + (e.Coins > 0 ? " · +" + e.Coins + " Coin" : "") +
                (unlock != null ? "\nMở: " + unlock : "")));
            FlushCareNews();
        }

        private static void OnFavoriteFound(FavoriteFound e)
        {
            string what = e.Kind == FavoriteKind.Fruit ? CropNames.Of((CropKind)e.Value)
                        : e.Kind == FavoriteKind.Toy ? PawAI.Pet.ToyNames.Of((ToyKind)e.Value) : "món " + DishBook.Name((DishKind)e.Value);
            _careToasts.Insert(0, "Phát hiện: " + PetName + " mê " + what + " nhất!" + (Features.Book ? " (đã ghi vào sổ tay)" : ""));
            _careToastFree = 0f;
            FlushCareNews();
        }

        private static void OnBirthday(PetBirthday e)
        {
            _careCards.Add(new KeyValuePair<string, string>("Chúc mừng sinh nhật " + PetName + "!",
                PetName + " tròn " + MemoryLog.AgeText(e.Days) + (e.Coins > 0 ? "\nQuà mừng: +" + e.Coins + " Coin" : "") +
                (Features.Book ? "\nXem lại chặng đường của bé trong sổ tay (gốc cây cạnh ổ ngủ)." : "")));
            FlushCareNews();
        }

        /// <summary>Phase 23: bé lớn lên (sau lễ chạm kén) → thẻ mừng kèm quà của giai đoạn mới.</summary>
        private static void OnGrowthRewarded(GrowthRewarded e)
        {
            var evo = _services.Get<EvolutionService>();
            string next = evo.NextStage == null ? "Bé đã lớn hết cỡ. Chăm tiếp để bé có thêm sao Ultimate!"
                        : evo.IsEvolutionPending ? "Bé đủ lớn cho giai đoạn sau rồi, chạm bé lần nữa nhé!"
                        : evo.HoursToNext <= 0.0 ? "Giai đoạn sau: " + evo.NextStage.Value + (Features.Book ? " (xem điều kiện trong sổ tay)." : ".")
                        : "Giai đoạn sau: " + evo.NextStage.Value + " (" + GrowthText.Left(evo.HoursToNext) + " nếu bé khỏe, chăm tốt thì nhanh hơn).";
            if (evo.NextStage == EvolutionStage.Ultimate && !evo.IsEvolutionPending)   // sổ tay ẩn: nói luôn điều kiện Ultimate ở đây
            {
                var need = evo.UltimateNeeds;
                if (need.Count > 0) next += "\nĐể lên Ultimate bé cần: " + string.Join(", ", need) + ".";
            }
            _careCards.Add(new KeyValuePair<string, string>(PetName + " đã thành " + e.Stage + "!",
                (e.Text != null ? e.Text + "\n" : "") + next));
            FlushCareNews();
        }

        /// <summary>Kỷ niệm "lần đầu" trong vườn: báo nhẹ 1 dòng (đi dạo / lên cấp / trò mới đã có thẻ riêng).</summary>
        private static void OnMemory(MemoryAdded e)
        {
            switch (e.Entry.Kind)
            {
                case MemoryKind.FirstFeed:
                case MemoryKind.FirstBath:
                case MemoryKind.FirstCuddle:
                case MemoryKind.FirstSleep:
                case MemoryKind.FirstPlay:
                case MemoryKind.FirstFruit:
                case MemoryKind.Recovered:
                case MemoryKind.FirstWin:
                    _careToasts.Add("Sổ kỷ niệm: " + MemoryLog.Text(e.Entry, PetName));
                    FlushCareNews();
                    break;
            }
        }

        /// <summary>Hiện tin đang chờ: bong bóng báo (lên cấp, sinh nhật, trang nhật ký) tự xếp hàng; dòng báo nhanh lần lượt từng cái.</summary>
        private static void FlushCareNews()
        {
            if (Garden == null || InFight || _inCeremony) return;
            if (_careCards.Count > 0)   // bong bóng báo tự xếp hàng, không chặn bong bóng chờ đang mở
            {
                string title = _careCards[0].Key;
                var bodies = new List<string> { _careCards[0].Value };
                for (int i = 1; i < _careCards.Count && i < 2; i++) bodies.Add(_careCards[i].Key + "\n" + _careCards[i].Value);
                for (int i = 2; i < _careCards.Count; i++) _careToasts.Add(_careCards[i].Key);
                _careCards.Clear();
                Sfx.Play(SoundId.Win, 0.35f);
                GardenUi.ShowCard(title, string.Join("\n\n", bodies));
                return;
            }
            if (_careCards.Count == 0 && !GardenUi.NoticeBusy && Time.unscaledTime >= _diaryAfter && !WaitingForReflect() && ShowDiaryPage()) return;
            if (_careToasts.Count == 0 || Time.unscaledTime < _careToastFree) return;
            GardenUi.Toast(_careToasts[0], 3.2f);
            _careToasts.RemoveAt(0);
            _careToastFree = Time.unscaledTime + 3.5f;
        }

        /// <summary>
        /// AI trên máy đang viết lại trang nhật ký hôm nay (vài phút trên điện thoại): chờ tối đa ~2,5 phút sau lúc được mở để bạn
        /// đọc bản AI viết thay vì bản mẫu. Không có AI / AI lỗi thì không chờ.
        /// </summary>
        private static bool WaitingForReflect() =>
            _services.TryGet(out BrainService brain) && brain.ReflectPending && Time.unscaledTime < _diaryAfter + 150f;

        /// <summary>Trang nhật ký bé vừa viết (sang ngày mới): mở 1 lần cho bạn đọc; đọc lại trong sổ tay ▸ Nhật ký.</summary>
        private static bool ShowDiaryPage()
        {
            if (!_services.TryGet(out DiaryService diary) || !diary.HasUnread) return false;
            var pets = _services.Get<PetService>();
            if (!pets.HasPet) return false;
            string read = pets.Bond?.DiaryReadDay ?? "";
            IReadOnlyList<DiaryEntry> pages = diary.Entries;
            if (pages.Count == 0) return false;
            var unread = new List<DiaryEntry>();   // vắng lâu: trang hôm đó + trang "bé chờ bạn"
            for (int i = Math.Max(0, pages.Count - 2); i < pages.Count; i++)
                if (string.CompareOrdinal(pages[i].Day ?? "", read) > 0) unread.Add(pages[i]);
            if (unread.Count == 0) unread.Add(pages[pages.Count - 1]);
            diary.MarkRead();
            DiaryEntry last = unread[unread.Count - 1];
            Sfx.Play(SoundId.Chime, 0.3f, 1.2f);
            if (!last.Written)   // mốc 6: bé chưa có bộ não LLM nên chưa biết viết: trang tranh vẽ
            {
                GardenUi.ShowPicturePage("Nhật ký của " + pets.Current.Name, DiaryService.DayTitle(last.Day), last.Stamps, last.Mood);
                return true;
            }
            if (unread.Count > 1 && !unread[0].Written) unread.RemoveAt(0);
            string body = unread.Count == 1 ? last.Text
                        : DiaryService.DayTitle(unread[0].Day) + "\n" + unread[0].Text + "\n\n" + DiaryService.DayTitle(last.Day) + "\n" + last.Text;
            string sub = unread.Count == 1 ? DiaryService.DayTitle(last.Day)
                       : DiaryService.DayTitle(unread[0].Day) + " – " + DiaryService.DayTitle(last.Day);
            GardenUi.ShowPage("Nhật ký của " + pets.Current.Name, sub, body);
            return true;
        }

        // ------------------------------------------------------------------ sổ tay của bé

        /// <summary>Sổ tay của bé (gốc cây cạnh ổ ngủ): 5 thẻ Tình thân / Sở thích / Trò / Kỷ niệm / Đi dạo.</summary>
        public static void OpenPetBook(int tab = 0)
        {
            if (Garden == null || InFight || _services == null) return;
            TutorialDid(TutorialSignal.BookOpened);
            var pets = _services.Get<PetService>();
            if (!pets.HasPet || !_services.TryGet(out BondService bond))
            {
                GardenUi.Toast(Features.Book ? "Chưa có bé để ghi sổ tay" : "Chưa có bé để viết nhật ký");
                return;
            }
            TipDone(TipId.Book);
            int[] shown = VisibleBookTabs();   // Phase 1: thẻ Trò + Đi dạo ẩn khi gác lại (Features)
            _bookTab = Array.IndexOf(shown, tab) >= 0 ? tab : 0;
            _seenMemories = MemCount();
            List<BookRow> rows;
            switch (_bookTab)
            {
                case 1: rows = BookLikes(pets, bond); break;
                case 2: rows = BookTricks(pets); break;
                case 3: rows = BookMemories(); break;
                case 4: rows = BookWalks(); break;
                case 5: rows = BookDiary(); break;
                case 6: rows = BookBrain(pets); break;
                default: rows = BookBond(pets, bond); break;
            }
            string sub = "♥ " + bond.Title + (bond.IsMaxLevel ? "" : " · " + Num(bond.Points) + "/" + Num(bond.NextAt) + " điểm") +
                         " · hôm nay +" + Num(bond.TodayPoints) + "/" + Num(bond.DailyCap);
            var names = new string[shown.Length];
            for (int i = 0; i < shown.Length; i++) names[i] = BookTabs[shown[i]];
            GardenUi.ShowBook((Features.Book ? "Sổ tay của " : "Nhật ký của ") + pets.Current.Name, sub, bond.Progress01, names, Array.IndexOf(shown, _bookTab),
                              rows, i => OpenPetBook(shown[Mathf.Clamp(i, 0, shown.Length - 1)]));
        }

        /// <summary>Chỉ số các thẻ sổ tay đang hiện (theo thứ tự BookTabs): bỏ Trò / Đi dạo khi tính năng đó gác lại.</summary>
        internal static int[] VisibleBookTabs()
        {
            if (!Features.Book) return new[] { 0, 5 };   // Phase 1: chỉ Tình thân (mong muốn của bé) + Nhật ký
            var list = new List<int>();
            for (int i = 0; i < BookTabs.Length; i++)
            {
                if (i == 2 && !Features.Tricks) continue;
                if (i == 4 && !Features.Walks) continue;
                if (i == 6) continue;   // Dat (mốc 8): không có màn "bé học được gì", bé tự nói ra thói quen của bạn
                list.Add(i);
            }
            return list.ToArray();
        }

        /// <summary>Các việc cộng điểm tình thân (dòng thẻ Tình thân), bỏ việc của tính năng đang gác lại.</summary>
        private static string BondSourcesText()
        {
            var parts = new List<string> { "cho ăn", "tắm", "vuốt ve", "ru ngủ" };
            if (Features.Shop || (_services.TryGet(out PetService p) && p.Cosmetics != null && p.Cosmetics.Toys.Count > 0)) parts.Add("chơi");
            parts.Add("ăn quả vườn");
            if (Features.Kitchen) parts.Add("nấu món");
            if (Features.Tricks) parts.Add("dạy trò");
            if (Features.Walks) parts.Add("đi dạo");
            return string.Join(", ", parts);
        }

        private static List<BookRow> BookBond(PetService pets, BondService bond)
        {
            BondConfig c = pets.Config.Bond;
            var rows = new List<BookRow>
            {
                BookRow.Head("Tình thân: " + bond.Title),
                new BookRow
                {
                    Text = bond.IsMaxLevel ? "Hai bạn đã là Tri kỷ — thân nhất rồi!"
                         : "Còn " + Num(bond.NextAt - bond.Points) + " điểm nữa là thành " + BondRules.Title(bond.Level + 1),
                    Fill = bond.Progress01,
                },
                BookRow.Line("Hôm nay đã thân thêm " + Num(bond.TodayPoints) + "/" + Num(bond.DailyCap) + " điểm. Làm đủ thứ việc cho bé (" + BondSourcesText() +
                             ") — mỗi việc tối đa " + Num(c.SourceDailyCap) + " điểm 1 ngày."),
            };
            if (_services.TryGet(out WishService wishes))   // mong muốn của bé (Phase 13.1)
            {
                WishState w = wishes.Current;
                rows.Add(BookRow.Head("Điều bé đang mong"));
                if (w != null)
                {
                    int mins = Mathf.Max(1, Mathf.CeilToInt((float)(wishes.SecondsLeft / 60.0)));
                    rows.Add(BookRow.Line(WishService.Text(w) + " — cách làm: " + WishService.HowTo(w) + " (còn " + mins + " phút)"));
                }
                else
                    rows.Add(BookRow.Line("Bây giờ " + PetName + " chưa mong gì. Thỉnh thoảng bé sẽ nghĩ ra 1 điều (bong bóng trên đầu bé): làm đúng " +
                                          "thì bé vui hẳn + " + wishes.Config.Coins + " Coin."));
                rows.Add(BookRow.Line("Đã hiểu ý bé " + wishes.DoneTotal + " lần · hôm nay bé đã mong " + wishes.MadeToday + "/" + wishes.Config.PerDay + " điều."));
                string day = DayIntentLine();
                if (day != null) rows.Add(BookRow.Line(day));
            }
            if (_services.TryGet(out WeatherService weather))   // thời tiết (Phase 13.3)
                rows.Add(BookRow.Line("Thời tiết hôm nay: " + weather.Forecast + " · mưa tự tưới vườn rau, tạnh mưa ban ngày có cầu vồng."));
            if (bond.GiftReady)
                rows.Add(new BookRow
                {
                    Text = "Hôm nay " + PetName + " có quà cho bạn (hộp quà trước ổ ngủ)", Button = "Mở quà",
                    Pressed = () =>
                    {
                        GardenUi.Close();
                        Garden?.OpenGift();
                    },
                });
            rows.Add(BookRow.Head("Mỗi cấp mở điều mới"));
            for (int l = 1; l <= BondRules.MaxLevel(c); l++)
            {
                bool got = bond.Level >= l;
                string unlock = BondService.UnlockText(l, c) ?? "";
                int coins = c.LevelCoins != null && l < c.LevelCoins.Length ? c.LevelCoins[l] : 0;
                string what = coins > 0 ? (unlock.Length > 0 ? unlock + " · " : "") + "+" + coins + " Coin" : unlock.Length > 0 ? unlock : "—";
                rows.Add(BookRow.Line((got ? "✓ " : "") + BondRules.Title(l) + " (" + Num(c.LevelAt[l]) + " điểm): " + what, !got));
            }
            rows.Add(BookRow.Line("Vắng cả ngày không chăm bé thì bé buồn, mất ít điểm — nhưng cấp đã đạt không bao giờ mất."));
            return rows;
        }

        private static List<BookRow> BookLikes(PetService pets, BondService bond)
        {
            PetData p = pets.Current;
            Personality per = p.Hidden?.Personality ?? Personality.Calm;
            BondData b = pets.Bond;
            bool hasToys = pets.Cosmetics != null && pets.Cosmetics.Toys.Count > 0;
            var rows = new List<BookRow>
            {
                BookRow.Head("Tính cách: " + PersonalityNames.Of(per)),
                BookRow.Line(p.Name + " " + PersonalityNames.Blurb(per) + "."),
                BookRow.Head("Quả khoái"),
                bond.FruitKnown
                    ? BookRow.Line(CropNames.Of(bond.FavoriteFruit) + " — " + p.Name + " mê lắm! (đã được ăn " + b.FavoriteFruitTimes + " lần)")
                    : BookRow.Line("??? — gợi ý: " + bond.FruitHint + ". Hái quả ở vườn rau rồi cho bé ăn ở giỏ quả cạnh chòi ăn để thử."),
            };
            if (bond.ToyKnown || Features.Shop)   // Phase 1: chỉ có trái bóng (quầy hàng gác) → món khoái có thể là món chưa có, chỉ hiện khi đã biết
            {
                rows.Add(BookRow.Head("Đồ chơi khoái"));
                rows.Add(bond.ToyKnown
                    ? BookRow.Line(PawAI.Pet.ToyNames.Of(bond.FavoriteToy) + " — chơi món này bé vui gấp bội (đã chơi " + b.FavoriteToyTimes + " lần)")
                    : BookRow.Line("??? — gợi ý: " + bond.ToyHint + (hasToys ? ". Chơi lần lượt từng món đồ chơi với bé xem."
                                                                             : ". Mua đồ chơi ở quầy hàng rồi chơi cùng bé để thử.")));
            }
            if (Features.Kitchen && _services.TryGet(out KitchenService kitchen))   // món khoái + sổ công thức (Phase 13.4; Phase 1 gác bếp)
            {
                rows.Add(BookRow.Head("Món khoái"));
                rows.Add(bond.DishKnown
                    ? BookRow.Line(DishBook.Name(bond.FavoriteDish) + " (" + DishBook.Recipe(bond.FavoriteDish) + ") — " + p.Name +
                                   " mê nhất! (đã được ăn " + b.FavoriteDishTimes + " lần)")
                    : BookRow.Line("??? — gợi ý: " + bond.DishHint + ". Nấu món ở giỏ quả cạnh chòi ăn rồi cho bé ăn để thử."));
                rows.Add(BookRow.Head("Sổ công thức · " + kitchen.KnownCount + "/" + DishBook.Count + " món"));
                foreach (DishKind d in KitchenService.Kinds)
                {
                    int n = kitchen.InBox(d);
                    rows.Add(kitchen.Known(d)
                        ? BookRow.Line(DishBook.Name(d) + " = " + DishBook.Recipe(d) + " · " + kitchen.Def(d).Effect + (n > 0 ? " · trong hộp: " + n : ""))
                        : BookRow.Line("??? = " + DishBook.Recipe(d) + " (chưa nấu bao giờ)", true));
                }
            }
            rows.Add(BookRow.Line(Features.Kitchen ? "Cho bé đúng món khoái: bé vui gấp bội và thân với bạn hơn."
                                                   : "Cho bé đúng quả khoái: bé vui gấp bội và thân với bạn hơn."));
            return rows;
        }

        /// <summary>
        /// Bộ não của bé (Phase 14): tính nết (đổi dần theo cách bạn nuôi), bé tự giới thiệu, thói quen của bạn bé nhận ra,
        /// điều bé nhớ, cách đánh bé học từ bạn + trận gần đây, bộ não AI có đang bật không.
        /// </summary>
        private static List<BookRow> BookBrain(PetService pets)
        {
            var rows = new List<BookRow>();
            BrainData b = pets.Brain;
            if (b == null) return rows;
            string name = PetName;
            DayIntent it = _services.TryGet(out BrainService brainSvc) ? brainSvc.ChosenToday : null;
            if (it != null)
            {
                rows.Add(BookRow.Head("Hôm nay " + name + " mong nhất"));
                rows.Add(BookRow.Line(Cap(it.Label) + " — “" + it.Reason + "”" + (it.FromMind ? " (bé tự nghĩ bằng AI)" : "")));
                rows.Add(BookRow.Line(it.Done ? "✓ Bạn đã chiều bé rồi, bé nhớ lắm!"
                                              : "Cách làm: " + WishService.HowTo(new WishState { Kind = (WishKind)it.Kind, Value = it.Value }) +
                                                ". Bé sẽ đòi điều này trước tiên, chiều bé thì bé vui thêm + nhớ mãi.", it.Done));
            }
            rows.Add(BookRow.Head("Tính nết của " + name));
            rows.Add(BookRow.Line(BrainRules.Describe(b, 4) + "."));
            rows.Add(BookRow.Line("Tính nết đổi dần theo cách bạn nuôi: hay chơi thì ham chơi hơn, " + (Features.Walks ? "hay đi dạo thì tò mò hơn, " : "") + "thắng trận thì " +
                                  "hiếu thắng hơn, vắng lâu thì bé bám bạn hơn...", true));
            rows.Add(BookRow.Head(name + " tự giới thiệu"));
            rows.Add(BookRow.Line(BrainRules.Summary(name, b)));
            rows.Add(BookRow.Head(name + " để ý thói quen của bạn"));
            List<string> habits = BrainRules.HabitLines(b);
            if (habits.Count == 0) rows.Add(BookRow.Line("Bé chưa nhận ra thói quen nào. Ghé vườn đều đặn, bé sẽ nhớ giờ bạn hay tới.", true));
            foreach (string h in habits) rows.Add(BookRow.Line(h));
            rows.Add(BookRow.Head("Điều " + name + " nhớ"));
            if (b.Memories.Count == 0) rows.Add(BookRow.Line("Chưa có gì. Những chuyện lớn (" + (Features.Walks ? "lần đầu đi dạo, " : "lần đầu ăn quả vườn, ") + "thắng trận, bạn vắng lâu...) bé sẽ nhớ.", true));
            for (int i = b.Memories.Count - 1; i >= 0; i--) rows.Add(BookRow.Line(b.Memories[i].Text));
            CombatMemory m = b.Combat;
            rows.Add(BookRow.Head("Cách đánh " + name + " học từ bạn"));
            rows.Add(BookRow.Line(BrainRules.StyleLine(m)));
            rows.Add(BookRow.Line("Đã xem bạn đánh " + m.Fights + " trận · tự đánh " + m.AutoFights + " trận (thắng " + m.AutoWins + "). " +
                                  "Đấu hình nộm có nút \"Bé tự đánh\": bé đánh theo cách đã học, Coin thắng còn một nửa.", true));
            for (int i = m.Recent.Count - 1; i >= 0; i--) rows.Add(BookRow.Line(BrainRules.FightLine(m.Recent[i])));
            if (_services.TryGet(out MindHost mind))
            {
                rows.Add(BookRow.Head("Bộ não AI"));
                rows.Add(BookRow.Line(mind.Status() + " · chỉnh ở hòm thư ▸ Bộ não AI của bé."));
            }
            return rows;
        }

        /// <summary>1 dòng điều bé mong nhất hôm nay cho thẻ Tình thân (null = hôm nay chưa có).</summary>
        private static string DayIntentLine()
        {
            DayIntent it = _services.TryGet(out BrainService brain) ? brain.ChosenToday : null;
            if (it == null) return null;
            return "Cả ngày hôm nay bé mong nhất: " + it.Label + (it.Done ? " ✓ (bạn đã chiều bé)" : Features.Book ? " — xem sổ tay ▸ Bộ não" : "");
        }

        private static string Cap(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);

        /// <summary>Nhật ký của bé (Phase 13.2): trang mới nhất trên cùng.</summary>
        private static List<BookRow> BookDiary()
        {
            var rows = new List<BookRow>();
            if (!_services.TryGet(out DiaryService diary)) return rows;
            IReadOnlyList<DiaryEntry> pages = diary.Entries;
            diary.MarkRead();
            rows.Add(BookRow.Head("Nhật ký của " + PetName + " · " + pages.Count + " trang"));
            rows.Add(BookRow.Line("Mỗi ngày " + PetName + " có 1 trang kể lại hôm đó (sang ngày mới bạn đọc được; bé chưa biết viết thì vẽ tranh). Sổ giữ " +
                                  DiaryService.MaxPages + " trang gần nhất."));
            if (pages.Count == 0) rows.Add(BookRow.Line("Chưa có trang nào. Ngày mai bé sẽ viết trang đầu tiên!", true));
            for (int i = pages.Count - 1; i >= 0; i--)
            {
                rows.Add(BookRow.Head(DiaryService.DayTitle(pages[i].Day)));
                rows.Add(pages[i].Written ? BookRow.Line(pages[i].Text) : BookRow.Picture(pages[i].Stamps, pages[i].Mood));
            }
            return rows;
        }

        private static List<BookRow> BookTricks(PetService pets)
        {
            var rows = new List<BookRow>();
            if (!_services.TryGet(out TrickService tricks)) return rows;
            EvolutionConfig e = pets.Config.Evolution;
            rows.Add(BookRow.Head("Đã thuộc " + tricks.LearnedCount + "/" + TrickBook.Count + " trò"));
            rows.Add(BookRow.Line("Thuộc " + e.UltimateTricksNeeded + " trò cũng đủ điều kiện lên Ultimate như thuộc 4 chiêu đấu (vẫn cần tròn " +
                                  Num(e.UltimateAtDays) + " ngày lớn, chăm tốt, 7 ngày không ốm)." + (tricks.EnoughForUltimate ? " ✓ Bé đã đủ trò!" : "")));
            rows.Add(BookRow.Line("Hôm nay còn " + tricks.LessonsLeftToday + " lượt dạy · bé vui và no thì dễ làm theo (bây giờ: " +
                                  Mathf.RoundToInt(tricks.SuccessChance * 100f) + "%)."));
            if (tricks.LearnedCount > 0)
                rows.Add(BookRow.Line("Ra lệnh ngay trong vườn: chạm giữ bé nửa giây (bé đứng nhìn bạn, hiện dấu ?), rồi vuốt mũi tên của trò ở đâu " +
                                      "cũng được — lúc đó camera đứng yên. Vuốt sai thì bé lắc đầu."));
            foreach (TrickDef d in TrickBook.All)
            {
                TrickKind k = d.Kind;
                if (tricks.Knows(k) || !tricks.IsUnlocked(k)) continue;
                if (!tricks.CanTeach(k, out string why)) rows.Add(BookRow.Line("Chưa dạy được: " + why + ".", true));
                break;
            }
            foreach (TrickDef d in TrickBook.All)
            {
                TrickKind k = d.Kind;
                bool known = tricks.Knows(k), open = tricks.IsUnlocked(k);
                string head = d.Name + "   " + TrickBook.ArrowsText(d) + "\n";
                if (known)
                    rows.Add(new BookRow { Text = head + "Đã thuộc · bé " + d.Look, Button = "Làm", Pressed = () => DoTrick(k), Enabled = tricks.CanPerform(k, out _) });
                else if (open)
                    rows.Add(new BookRow
                    {
                        Text = head + "Đã làm đúng " + tricks.Reps(k) + "/" + tricks.Config.RepsToLearn + " lần · bé sẽ " + d.Look,
                        Button = "Dạy", Pressed = () => StartLesson(k), Enabled = tricks.CanTeach(k, out _),
                    });
                else rows.Add(BookRow.Line(d.Name + "\nCần thân tới " + BondRules.Title(d.BondLevel) + " bé mới chịu học", true));
            }
            return rows;
        }

        private static List<BookRow> BookMemories()
        {
            var rows = new List<BookRow>();
            if (!_services.TryGet(out MemoryService mem)) return rows;
            rows.Add(BookRow.Head("Sổ kỷ niệm · " + mem.Count + " dòng"));
            int next = mem.NextBirthday(out double left);
            if (next > 0) rows.Add(BookRow.Line("Sinh nhật kế: tròn " + MemoryLog.AgeText(next) + " (còn " + Math.Max(1, (int)Math.Ceiling(left)) + " ngày)"));
            IReadOnlyList<MemoryEntry> list = mem.Entries;
            for (int i = list.Count - 1; i >= 0; i--)
                rows.Add(BookRow.Line(list[i].AtUtc.ToLocalTime().ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) + " · " + mem.Text(list[i])));
            return rows;
        }

        private static List<BookRow> BookWalks()
        {
            var rows = new List<BookRow>();
            if (!_services.TryGet(out WalkService walks)) return rows;
            rows.Add(BookRow.Head("Đi dạo · hôm nay còn " + walks.WalksLeftToday + "/" + walks.Config.WalksPerDay + " lượt"));
            rows.Add(BookRow.Line("Sổ hoa ép: " + walks.SpeciesFound + "/" + WalkPlaces.FlowerCount + " loài · bạn nhỏ đã quen: " + walks.FriendsMade + "/" + WalkPlaces.Count +
                                  " · điểm mốc: " + walks.LandmarksTotal + "/" + WalkPlaces.Count * WalkLandmarks.PerPlace));
            for (int i = 0; i < WalkPlaces.Count; i++)
            {
                int place = i;
                WalkPlaceDef p = WalkPlaces.Def(i);
                bool open = walks.IsUnlocked(i);
                int meets = walks.FriendMeets(i);
                string friend = meets > 0 ? "Bạn " + p.Friend + ": đã gặp " + meets + " lần" : open ? "Bạn nhỏ ở đây: chưa gặp" : "Bạn nhỏ ở đây: ???";
                string flowers = Flower(walks, i * 2) + " · " + Flower(walks, i * 2 + 1);
                string text = p.Name + (open ? " — " + p.Blurb : " (cần " + BondRules.Title(p.BondLevel) + ")") + "\n" + friend + "\nHoa: " + flowers;
                if (open) text += "\n" + Explore(walks, i);
                var row = open ? new BookRow { Text = text, Button = "Đi dạo", Pressed = () => EnterWalk(place), Enabled = walks.CanStart(place, out _) }
                               : BookRow.Line(text, true);
                if (open) row.Fill = walks.Explored01(i);
                rows.Add(row);
            }
            return rows;
        }

        /// <summary>"Khám phá 34% · điểm mốc 2/6: Cối xay gió, Cây sồi già, ???..." (Phase 17).</summary>
        private static string Explore(WalkService walks, int place)
        {
            var names = new List<string>();
            for (int k = 0; k < WalkLandmarks.PerPlace; k++)
                names.Add(walks.LandmarkFound(place, k) ? WalkLandmarks.Def(place, k).Name : "???");
            return "Khám phá " + Mathf.FloorToInt(walks.Explored01(place) * 100f + 1e-3f) + "% · điểm mốc " + walks.LandmarksFound(place) + "/" +
                   WalkLandmarks.PerPlace + ": " + string.Join(", ", names);
        }

        private static string Flower(WalkService walks, int species)
        {
            int n = walks.FlowerCount(species);
            return n > 0 ? WalkPlaces.FlowerName(species) + " ×" + n : "??? (chưa ép)";
        }

        // ------------------------------------------------------------------ dạy trò / bảo bé làm trò

        /// <summary>
        /// Dạy 1 trò: lớp phủ hiện chuỗi mũi tên to; vuốt đúng thứ tự (ở đâu cũng được) thì bé thử làm theo — làm được thì +1 lần đúng,
        /// đủ số lần là thuộc. Bé ngơ ngác (làm hỏng) thì không tính. Vuốt sai mũi tên = làm lại chuỗi từ đầu.
        /// </summary>
        private static void StartLesson(TrickKind kind)
        {
            if (Garden == null || !_services.TryGet(out TrickService tricks)) return;
            if (!tricks.CanTeach(kind, out string why))
            {
                GardenUi.Toast("Chưa dạy được: " + why);
                return;
            }
            TrickDef def = TrickBook.Def(kind);
            var lesson = new TrickLesson(def);
            var arrows = new string[def.Arrows.Length];
            for (int i = 0; i < arrows.Length; i++) arrows[i] = TrickBook.ArrowText(def.Arrows[i]);
            string name = PetName;
            float busyUntil = 0f;
            LessonView view = GardenUi.ShowLesson("Dạy " + name + " trò " + def.Name,
                "Vuốt theo đúng thứ tự mũi tên (vuốt ở đâu cũng được). Đủ chuỗi thì bé thử làm theo — làm đúng " + tricks.Config.RepsToLearn +
                " lần là thuộc trò.", arrows, new[] { "Xong" }, i =>
                {
                    GardenUi.Close();
                    OpenPetBook(2);
                });
            void Count() => view.SetCount("Đã làm đúng " + tricks.Reps(kind) + "/" + tricks.Config.RepsToLearn + " lần · hôm nay còn " +
                                          tricks.LessonsLeftToday + " lượt dạy");
            Count();
            view.SetStatus(name + " đang chờ bạn ra hiệu...");
            view.Swiped = a =>
            {
                if (Time.unscaledTime < busyUntil || tricks.Knows(kind)) return;   // bé đang làm trò / đã thuộc
                LessonStep step = lesson.Feed(a);
                view.Progress(lesson.Index, step == LessonStep.Wrong);
                if (step == LessonStep.Wrong)
                {
                    view.SetStatus("Sai mũi tên rồi, làm lại từ đầu nhé");
                    Sfx.PlayVaried(SoundId.Wrong, 0.25f);
                    return;
                }
                Sfx.Play(SoundId.UiTap, 0.35f, 1f + 0.12f * lesson.Index);
                if (step != LessonStep.Complete) return;
                lesson.Reset();
                TrickAttempt r = tricks.Teach(kind);
                if (r.Refused)
                {
                    view.SetStatus("Chưa dạy được: " + r.Why);
                    view.Progress(0, false);
                    return;
                }
                busyUntil = Time.unscaledTime + TrickMotion.Seconds(kind) + 0.3f;
                if (r.Success) Garden?.Pet?.PerformTrick(kind, r.Learned ? 4 : 2);
                else Garden?.Pet?.Puzzled();
                if (r.Learned)
                {
                    bool enough = tricks.EnoughForUltimate;
                    view.SetStatus(name + " thuộc trò " + def.Name + " rồi! Giỏi quá!" + (enough ? " Đủ trò để lên Ultimate rồi đó" : ""));
                    Sfx.Play(SoundId.Win, 0.45f);
                }
                else if (r.Success) view.SetStatus("Giỏi quá! " + name + " làm được rồi — thưởng bé 1 miếng bánh");
                else view.SetStatus(name + " ngơ ngác chưa hiểu... ra hiệu lại nhé (bé vui / no thì học nhanh hơn)");
                if (!r.Learned && tricks.LessonsLeftToday <= 0) view.SetStatus("Hôm nay " + name + " học đủ rồi, mai học tiếp nhé");
                view.Progress(0, false);
                Count();
            };
        }

        /// <summary>Bảo bé làm 1 trò đã thuộc (đóng sổ tay để xem bé làm).</summary>
        private static void DoTrick(TrickKind kind)
        {
            if (Garden == null || !_services.TryGet(out TrickService tricks)) return;
            TrickAttempt r = tricks.Perform(kind);
            if (r.Refused)
            {
                GardenUi.Toast("Chưa làm được: " + r.Why);
                return;
            }
            GardenUi.Close();
            Garden.Pet?.PerformTrick(kind, r.Rewarded ? 2 : 1);
            GardenUi.Toast(PetName + " làm trò " + TrickBook.Name(kind) + "!" + (r.Rewarded ? " (bé vui + thân bạn hơn)" : ""), 2.2f);
        }

        // ------------------------------------------------------------------ đi dạo

        /// <summary>Chọn nơi đi dạo (biển chỉ đường góc vườn ▸ Đi dạo cùng bé): 5 nơi mở dần theo tình thân.</summary>
        public static void OpenWalks()
        {
            if (Garden == null || InFight || !_services.TryGet(out WalkService walks)) return;
            TipDone(TipId.Walk);
            var pets = _services.Get<PetService>();
            var labels = new List<string>();
            var enabled = new List<bool>();
            var actions = new List<Action>();
            for (int i = 0; i < WalkPlaces.Count; i++)
            {
                int place = i;
                WalkPlaceDef p = WalkPlaces.Def(i);
                bool open = walks.IsUnlocked(i);
                labels.Add(p.Name + (open ? " · " + Mathf.FloorToInt(walks.Explored01(i) * 100f + 1e-3f) + "% · " + walks.LandmarksFound(i) + "/" + WalkLandmarks.PerPlace + " mốc" +
                                            (walks.FriendMeets(i) > 0 ? " ♥" : "")
                                          : " (cần " + BondRules.Title(p.BondLevel) + ")"));
                enabled.Add(open && walks.CanStart(i, out _));
                actions.Add(() => EnterWalk(place));
            }
            labels.Add("Sổ hoa ép & bạn nhỏ");
            enabled.Add(true);
            actions.Add(() => OpenPetBook(4));
            labels.Add("Quay lại");
            enabled.Add(true);
            actions.Add(OpenAdventure);
            WalkConfig c = walks.Config;
            float energy = pets.HasPet ? pets.Current.Needs.Energy : 0f;
            string body = "Nhìn bằng mắt bé đi khám phá: mỗi nơi 1 vùng đất riêng với 6 điểm mốc, đi tới đâu bản đồ mở tới đó (lần sau vẫn còn). " +
                          "Nhặt hoa, hạt giống, Coin, ghé nhà bạn nhỏ — không quái, không mất máu.\nHôm nay còn " + walks.WalksLeftToday + "/" +
                          c.WalksPerDay + " lượt · năng lượng bé " + Num(energy) + " (mỗi lượt tốn " + Num(c.EnergyCost) + ")";
            if (!walks.CanStart(0, out string why)) body += "\nChưa đi được: " + why + ".";
            GardenUi.ShowChoice("Đi dạo cùng " + PetName, body, labels.ToArray(), i => actions[i]?.Invoke(), enabled.ToArray());
        }

        /// <summary>Vào màn Đi dạo (vườn tạm dừng). Về nhà: thẻ kết quả, còn lượt + bé còn sức thì có nút Đi dạo tiếp.</summary>
        public static void EnterWalk(int place)
        {
            if (InFight || Garden == null || !_services.TryGet(out WalkService walks)) return;
            if (!walks.CanStart(place, out string why))
            {
                GardenUi.ShowCard("Chưa đi dạo được", "Chưa đi được: " + why + ".");
                return;
            }
            CancelSearch();   // đang tìm trận PvP mà đi dạo thì thôi tìm
            WalkSession session = walks.Start(place, (ulong)DateTime.UtcNow.Ticks);
            if (session == null) return;
            var opt = new WalkOptions
            {
                Lines = r => new List<string> { "Hôm nay còn " + walks.WalksLeftToday + "/" + walks.Config.WalksPerDay + " lượt đi dạo" },
                Next = () => walks.CanStart(place, out _)
                    ? new KeyValuePair<string, Action>("Đi dạo tiếp", () => EnterWalk(place))
                    : default,
            };
            GardenUi.Close();
            GardenUi.ClearNotices();
            Garden.SetPaused(true);
            Walk = WalkScene.Enter(_services, session, opt, BattleClosed);
        }
    }
}
