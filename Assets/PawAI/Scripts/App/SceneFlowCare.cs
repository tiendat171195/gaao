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
                    if (Guiding) break;   // hướng dẫn đang nói đúng việc đó rồi; kỷ niệm vẫn nằm trong sổ
                    _careToasts.Add("Sổ kỷ niệm: " + MemoryLog.Text(e.Entry, PetName));
                    FlushCareNews();
                    break;
            }
        }

        /// <summary>Hiện tin đang chờ: bong bóng báo (lên cấp, sinh nhật, trang nhật ký) tự xếp hàng; dòng báo nhanh lần lượt từng cái.</summary>
        private static void FlushCareNews()
        {
            if (Garden == null || InFight || _inCeremony || Guiding) return;
            if (_passNews.Count > 0 && Time.unscaledTime >= _careToastFree)   // điểm battle pass gom lúc học hướng dẫn
            {
                FlushPassNews();
                _careToastFree = Time.unscaledTime + 4.5f;
                return;
            }
            if (_careCards.Count > 0)   // bong bóng báo tự xếp hàng, không chặn bong bóng chờ đang mở
            {
                string title = _careCards[0].Key;
                var bodies = new List<string> { _careCards[0].Value };
                for (int i = 1; i < _careCards.Count && i < 2; i++) bodies.Add(_careCards[i].Key + "\n" + _careCards[i].Value);
                for (int i = 2; i < _careCards.Count; i++) _careToasts.Add(_careCards[i].Key);
                _careCards.Clear();
                Sfx.Play(SoundId.LevelUp, 0.45f);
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
            Sfx.Play(SoundId.PageTurn, 0.5f);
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
            if (!Features.Book)   // Phase 1: chỉ Tình thân (mong muốn của bé) + Nhật ký (+ trang Đi dạo: kỷ vật, bưu thiếp)
                return Features.Walks ? new[] { 0, 5, 4 } : new[] { 0, 5 };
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
            if (Features.DurableGoods || (_services.TryGet(out PetService p) && p.Cosmetics != null && p.Cosmetics.Toys.Count > 0)) parts.Add("chơi");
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
                rows.Add(BookRow.Line((weather.SeasonNow.HasValue ? SeasonCalendar.Name(weather.SeasonNow.Value) + " · " : "") + "Thời tiết hôm nay: " + weather.Forecast + " · mưa tự tưới vườn rau, tạnh mưa ban ngày có cầu vồng."));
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
                    : BookRow.Line("??? — gợi ý: " + bond.FruitHint + ". Hái quả ở vườn rau rồi cho bé ăn ở khay trước nhà gỗ để thử."),
            };
            if (bond.ToyKnown || Features.DurableGoods)   // Phase 1: chỉ có trái bóng (quầy không bán đồ chơi vườn) → món khoái có thể là món chưa có, chỉ hiện khi đã biết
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
                    : BookRow.Line("??? — gợi ý: " + bond.DishHint + ". Nấu món ở khay ăn trước nhà gỗ rồi cho bé ăn để thử."));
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
            rows.Add(BookRow.Line("Đã xem bạn đánh " + m.Fights + " trận · tự đánh " + m.AutoFights + " trận (thắng " + m.AutoWins + ").", true));
            for (int i = m.Recent.Count - 1; i >= 0; i--) rows.Add(BookRow.Line(BrainRules.FightLine(m.Recent[i])));
            if (_services.TryGet(out MindHost mind))
            {
                rows.Add(BookRow.Head("Bộ não AI"));
                rows.Add(BookRow.Line(mind.Status() + " · chỉnh ở Cài đặt ▸ Bộ não AI của bé."));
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
            List<PetSaying> first = _services.TryGet(out BrainService mind) ? mind.Data?.Sayings : null;   // G104: bộ não AI viết, giữ lúc bé lên giai đoạn
            if (first != null && first.Count > 0)
            {
                rows.Add(BookRow.Head("Những câu nói đầu tiên"));
                for (int i = first.Count - 1; i >= 0; i--)
                    rows.Add(BookRow.Line(PetController.StageName((EvolutionStage)first[i].Stage) + " · " + DiaryService.DayTitle(first[i].Day) + "\n" + first[i].Text));
            }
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

        /// <summary>Thẻ Đi dạo của sổ tay: số chuyến, bạn thú đã quen, kỷ vật bé mang về (chỉ để ngắm).</summary>
        private static List<BookRow> BookWalks()
        {
            var rows = new List<BookRow>();
            if (!_services.TryGet(out WalkService walks) || walks.Data == null) return rows;
            WalkData w = walks.Data;
            rows.Add(BookRow.Head("Dạo cùng bé · " + w.Trips + " chuyến"));
            var friends = new List<string>();
            for (int c = 0; c < WalkCatalog.CritterCount; c++)
                if (walks.Met((WalkCritter)c) > 0) friends.Add(WalkCatalog.CritterName(c) + " ×" + walks.Met((WalkCritter)c));
            rows.Add(BookRow.Line("Bạn thú đã gặp: " + (friends.Count > 0 ? string.Join(", ", friends) : "chưa có"), friends.Count == 0));
            rows.Add(new BookRow { Text = "Đi dạo một vòng " + WalkCatalog.RouteName(0), Button = "Đi dạo", Pressed = EnterWalk, Enabled = walks.CanStart(out _) });
            AlbumService book = _services.TryGet(out AlbumService a) ? a : null;
            string petId = _services.Get<PetService>().Current?.Id;
            rows.Add(new BookRow { Text = "Ảnh và bưu thiếp của những chuyến đi nằm trong album", Button = "Album", Pressed = () => OpenAlbum(), Enabled = book != null });
            rows.Add(BookRow.Head("Chốn nhỏ hai đứa tìm ra · " + walks.NooksFound + "/" + NookBook.Count));
            foreach (WalkNook k in WalkMap.For(WalkRoute.HillsAndStream).Nooks)   // chưa tìm ra: ??? + 1 câu gợi ý nhẹ
            {
                int n = walks.NookVisits(k.Id);
                if (n <= 0)
                {
                    rows.Add(BookRow.Line("???\n" + NookBook.Clue(k.Act), true));
                    continue;
                }
                string shot = petId != null ? book?.AtNook(petId, k.Id)?.Id : null;   // có tấm chụp ở đó thì mở ra xem lại được
                rows.Add(new BookRow
                {
                    Text = k.Name + (n > 1 ? "  ·  ghé " + n + " lần" : "") + "\n" + NookBook.Story(k.Act), Button = shot != null ? "Xem ảnh" : null, Pressed = () => OpenAlbum(shot),
                });
            }
            WalkExtraRows(walks, rows);
            rows.Add(BookRow.Head("Kỷ vật bé ngậm về · " + walks.KeepsakeKinds + "/" + WalkCatalog.KeepsakeCount));
            for (int k = 0; k < WalkCatalog.KeepsakeCount; k++)   // chưa tìm được thì để ??? mờ (tò mò lần sau)
            {
                int n = walks.Kept((WalkKeepsake)k);
                rows.Add(BookRow.Line(n > 0 ? WalkCatalog.KeepsakeName(k) + (n > 1 ? " ×" + n : "") : "??? (chưa tìm thấy)", n == 0));
            }
            return rows;
        }

        /// <summary>Tem, bạn tí hon, điều lạ trong sổ Đi dạo (G110). Chưa gặp thì để ??? + 1 câu gợi ý.</summary>
        private static void WalkExtraRows(WalkService walks, List<BookRow> rows)
        {
            int stamps = walks.Data.Stamps, peeks = 0;
            string next = stamps < 1 ? "Con tem đầu tiên mở ra một điều lạ mới" : stamps < 2 ? "Tem thứ 2: có bạn chỉ ra chơi ban đêm" : stamps < 3 ? "Tem thứ 3: nghe nói có cá voi bơi trên trời"
                : stamps < 4 ? "Tem thứ 4: một bạn tí hon rất hiếm" : "Đã mở hết mọi điều lạ";
            rows.Add(BookRow.Head("Tem đi dạo · " + stamps));
            rows.Add(BookRow.Line("Làm đủ 3 điều muốn ngắm trong một chuyến thì được một con tem\n" + next, stamps == 0));
            for (int k = 0; k < WalkExtras.PeekCount; k++)
                if (walks.Peeked(k) > 0) peeks++;
            rows.Add(BookRow.Head("Bạn tí hon · " + peeks + "/" + WalkExtras.PeekCount));
            for (int k = 0; k < WalkExtras.PeekCount; k++)
            {
                int n = walks.Peeked(k);
                rows.Add(BookRow.Line(n > 0 ? WalkExtras.PeekName(k) + (n > 1 ? " ×" + n : "") : "???\n" + WalkExtras.PeekClue(k), n == 0));
            }
            var seen = new List<string>();
            for (int k = 0; k < WalkExtras.WonderCount; k++)
                if (walks.Wondered(k) > 0) seen.Add(WalkExtras.WonderName(k));
            rows.Add(BookRow.Head("Điều lạ đã thấy · " + seen.Count + "/" + WalkExtras.WonderCount));
            rows.Add(BookRow.Line(seen.Count > 0 ? string.Join(", ", seen) : "Chưa thấy gì. Đi dạo nhớ ngước nhìn trời nhé", seen.Count == 0));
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
                    Sfx.Play(SoundId.UiDeny, 0.4f);
                    return;
                }
                Sfx.Note(SoundId.Note, lesson.Index, 0.45f);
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
                    Sfx.Play(SoundId.LevelUp, 0.55f);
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

        /// <summary>
        /// Dạo cùng bé (biển chỉ đường góc vườn ▸ Đi dạo): vườn tạm dừng, màn đi dạo (Walk/View/WalkStage) dựng tuyến đồi cỏ và suối
        /// sau màn mờ. Về nhà thì WalkService.Finish ghi sổ + bé vui; về giữa chừng vì lỗi dựng cảnh (trip null) thì không ghi gì.
        /// </summary>
        public static void EnterWalk()
        {
            if (InFight || Garden == null || !_services.TryGet(out WalkService walks)) return;
            TipDone(TipId.Walk);
            if (!walks.CanStart(out string why))
            {
                GardenUi.Toast(PetName + ": " + why, 2.5f);
                return;
            }
            GardenUi.Close();
            GardenUi.ClearNotices();
            PawAI.Walk.View.WalkPostcardView.HideNow();
            Garden.SetPaused(true);
            Walking = true;
            PawAI.Walk.View.WalkStage.Enter(_services, trip =>
            {
                WalkResult r = null;
                if (trip != null)
                {
                    try { r = walks.Finish(trip); }
                    catch (Exception e) { Debug.LogError("[PawAI] Ghi chuyến đi dạo lỗi: " + e); }
                }
                BattleClosed();
                if (r != null) WalkHome(walks, r, trip.AlbumPhoto);
            });
        }

        /// <summary>
        /// Về vườn (mốc 6): bưu thiếp vào album ảnh (bạn có bấm chụp thì ghi lên tấm cuối bạn chụp = `shot`), dọn ảnh nhỏ không còn bưu thiếp lẫn album nào dùng,
        /// rồi bé gửi bạn 1 tấm bưu thiếp ở góc màn (chạm mở đúng tấm đó trong album).
        /// Có bộ não AI thì bé viết 1 câu lên bưu thiếp (tới sau vài giây).
        /// </summary>
        private static void WalkHome(WalkService walks, WalkResult r, string shot)
        {
            string petId = _services.Get<PetService>().Current?.Id;
            AlbumService album = _services.TryGet(out AlbumService a) ? a : null;
            string folder = PawAI.Walk.View.WalkPhotoStore.Folder(petId);
            AlbumPhoto page = album?.AddPostcard(r.Postcard, folder, shot);
            HashSet<string> keep = walks.PhotosInUse();
            album?.KeepIn(folder, keep);
            try { PawAI.Walk.View.WalkPhotoStore.Prune(petId, keep); }
            catch (Exception e) { Debug.LogWarning("[PawAI] Dọn ảnh đi dạo lỗi: " + e.Message); }
            WalkPostcard card = r.Postcard;
            if (card == null)
            {
                GardenUi.Toast(WalkHomeLine(r), 3f);
                return;
            }
            Texture2D photo = null;
            if (!string.IsNullOrEmpty(card.Photo))
            {
                try { photo = PawAI.Walk.View.WalkPhotoStore.Load(petId, card.Photo); }
                catch (Exception e) { Debug.LogWarning("[PawAI] Đọc ảnh đi dạo lỗi: " + e.Message); }
            }
            Func<bool> ask = null;
            PawAI.Walk.View.WalkPostcardView view = null;
            if (_services.TryGet(out BrainService brain) && brain.MindReady)
            {
                string facts = walks.PostcardFacts(r);
                ask = () => brain.AskWrite(facts, text =>
                {
                    if (!walks.SetCaption(card, text)) return;
                    album?.SetPetWords(page, card.Caption);
                    if (view != null) view.SetCaption(card.Caption);
                });
            }
            view = PawAI.Walk.View.WalkPostcardView.Show(card, PetName, photo, ask, () => OpenAlbum(page?.Id));   // tấm thiếp đã kể bé mang gì về
        }

        /// <summary>Album ảnh nuôi bé (menu chân mèo ▸ Album, sổ Đi dạo, chạm bưu thiếp). photo = mở thẳng tấm này.</summary>
        private static void OpenAlbum(string photo = null)
        {
            if (Garden == null || InFight || !_services.TryGet(out AlbumService album)) return;
            PawAI.Walk.View.WalkPostcardView.HideNow();
            GardenUi.ShowAlbumBook(album, AlbumCamera.Load, photo);
        }

        /// <summary>Dòng báo khi về vườn (bưu thiếp đầy đủ ở mốc sau).</summary>
        private static string WalkHomeLine(WalkResult r)
        {
            string line = PetName + " đi dạo về rồi";
            if (r.NewNooks.Count > 0)
                line += ", tìm ra " + NookBook.Name(r.NewNooks[0]) + (r.NewNooks.Count > 1 ? " và " + (r.NewNooks.Count - 1) + " chốn nữa" : "");
            else if (r.NewKeepsake && r.Postcard != null && r.Postcard.Keepsake >= 0)
                line += ", ngậm về " + WalkCatalog.KeepsakeName(r.Postcard.Keepsake);
            else if (r.NewPeeks.Count > 0) line += ", quen thêm bạn " + WalkExtras.PeekName(r.NewPeeks[0]);
            else if (r.MoodGained >= 1f) line += ", vui hẳn lên";
            if (r.Stamp) line += ". Sổ có thêm một con tem";
            return line;
        }
    }
}
