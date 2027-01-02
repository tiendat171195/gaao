#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Economy;
using PawAI.Garden;
using PawAI.Garden.View;
using PawAI.Online;
using PawAI.Pet;
using PawAI.Pet.View;
using UnityEngine;

namespace PawAI.App
{
    /// <summary>
    /// Bảng công cụ test — CHỈ có trong Editor / bản Development, bản phát hành không có.
    /// Dat 13/12/2026: chỉ giữ phần Phase 1 cho dễ dùng. Đầu bảng: nút Lỗi (mở <see cref="ErrorConsole"/>), tua giờ, 5 tab:
    ///  * Bé: thú, 4 nhu cầu, đặt nhanh trạng thái, sức khỏe / bệnh, tình thân, mong muốn + nhật ký (hoặc trứng khi bé đã mất)
    ///  * Lớn: tiến hóa, thang hệ + điểm tập, chiêu, thử động tác + tập tính vườn
    ///  * Vườn: giờ ngày / đêm, thời tiết, vườn rau, hồ tắm, bộ não AI
    ///  * Săn: săn quái, sân tập, Coin + quà mỗi ngày
    ///  * Máy: xóa hết để chơi lại từ đầu, máy chủ, thông báo, soát model 3D, fps
    /// Mục của tính năng đang gác (đi dạo, PvP, dạy trò, bếp, quầy hàng / phụ kiện / quảng cáo, sổ tay đầy đủ, nhiệm vụ ngày,
    /// đủ 12 loài) tự hiện lại khi bật cờ tương ứng ở <see cref="Features"/> (Phase 2-3). Công tắc cũ (vườn khối, thú tạm, thân da
    /// liền, tắt model ngoài, "tính năng gác lại") đã bỏ khỏi bảng; xem lịch sử git nếu cần lại.
    /// Mở / đóng: nút "DEV" góc trên trái, hoặc phím F1. Phím tắt: 1 / 2 / 3 tua +1 / +6 / +24 giờ, N in nhu cầu.
    /// Chỉ GỌI service (logic nằm ở PetService / DebugTimeProvider), không tự sửa luật game.
    /// </summary>
    public sealed class DebugOverlay : MonoBehaviour
    {
        private static readonly NeedType[] Needs = { NeedType.Satiety, NeedType.Hygiene, NeedType.Energy, NeedType.Mood };
        private static readonly string[] NeedNames = { "No", "Sạch", "Năng lượng", "Vui" };
        private static readonly string[] TabNames = { "Bé", "Lớn", "Vườn", "Săn", "Máy" };

        private bool _open;
        private int _script;
        private int _tab;
        private float _scale = 1f;
        private Rect _toggleRect, _panelRect;
        private Vector2 _scroll;
        private GUIStyle _label, _small, _button, _title, _field, _section;
        private string _serverUrl;
        private System.Collections.Generic.List<PlannedNotification> _planCache;
        private float _planAt;
        private float _fps = 60f;

        private static ServiceLocator S => GameBootstrap.Services;

        private void OnEnable() => GardenInputRouter.PointerBlocker = BlocksPointer;

        private void OnDisable()
        {
            if (GardenInputRouter.PointerBlocker == BlocksPointer) GardenInputRouter.PointerBlocker = null;
        }

        private void Update()
        {
            _fps = Mathf.Lerp(_fps, 1f / Mathf.Max(0.0001f, Time.unscaledDeltaTime), 0.05f);
            try
            {
                if (Input.GetKeyDown(KeyCode.F1)) _open = !_open;
                if (Input.GetKeyDown(KeyCode.Alpha1)) Skip(1);
                if (Input.GetKeyDown(KeyCode.Alpha2)) Skip(6);
                if (Input.GetKeyDown(KeyCode.Alpha3)) Skip(24);
                if (Input.GetKeyDown(KeyCode.N)) LogNeeds("");
            }
            catch (InvalidOperationException)
            {
                // Input cũ đang tắt: vẫn dùng được nút DEV trên màn hình
            }
        }

        /// <summary>Chạm rơi vào nút DEV / bảng đang mở / ô báo lỗi thì vườn bỏ qua (tọa độ Input: gốc dưới trái).</summary>
        private bool BlocksPointer(Vector2 screen)
        {
            if (ErrorConsole.BlocksPointer(screen)) return true;
            var gui = new Vector2(screen.x / _scale, (Screen.height - screen.y) / _scale);
            return _toggleRect.Contains(gui) || (_open && _panelRect.Contains(gui));
        }

        private void OnGUI()
        {
            if (S == null) return;
            _scale = Mathf.Max(1f, Mathf.Min(Screen.width, Screen.height) / 540f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(_scale, _scale, 1f));
            EnsureStyles();
            float vw = Screen.width / _scale, vh = Screen.height / _scale;
            float top = (Screen.height - Screen.safeArea.yMax) / _scale + 8f;   // tránh tai thỏ / camera đục lỗ
            _toggleRect = new Rect(8f, top, 64f, 32f);
            if (GUI.Button(_toggleRect, _open ? "x DEV" : "DEV", _button)) _open = !_open;
            if (!_open) return;

            _panelRect = new Rect(8f, top + 38f, Mathf.Min(400f, vw - 16f), Mathf.Min(680f, vh - top - 46f));
            Color old = GUI.color;
            GUI.color = new Color(0.08f, 0.09f, 0.11f, 0.94f);   // nền tối đặc: chữ dễ đọc trên vườn sáng
            GUI.DrawTexture(_panelRect, Texture2D.whiteTexture);
            GUI.color = old;
            GUILayout.BeginArea(new Rect(_panelRect.x + 8f, _panelRect.y + 6f, _panelRect.width - 16f, _panelRect.height - 12f));
            DrawHeader();
            _scroll = GUILayout.BeginScrollView(_scroll);
            bool hasPet = S.Get<PetService>().HasPet;
            switch (_tab)
            {
                case 0:   // Bé: thú, nhu cầu, sức khỏe, tình thân, mong muốn, nhật ký
                    if (hasPet)
                    {
                        DrawPet();
                        DrawNeeds();
                        DrawQuickStates();
                        DrawAway();
                        DrawHealth();
                        DrawBond();
                        DrawWishDiary();
                    }
                    else DrawEgg();
                    break;
                case 1:   // Lớn: tiến hóa, thang hệ, chiêu, tập luyện, tập tính
                    if (hasPet)
                    {
                        DrawEvolution();
                        DrawMoves();
                    }
                    else DrawEgg();
                    break;
                case 2:   // Vườn: giờ, thời tiết, vườn rau, hồ tắm, bộ não AI
                    DrawDay();
                    DrawWeather();
                    DrawFarm();
                    DrawBath();
                    DrawBrain();
                    break;
                case 3:   // Săn: săn quái, sân tập, Coin, quà mỗi ngày
                    DrawHunt();
                    DrawEconomy();
                    break;
                default:   // Máy: xóa hết, máy chủ, thông báo, model, khung hình
                    DrawReset();
                    DrawServer();
                    DrawTown();
                    DrawNotifications();
                    DrawModels();
                    DrawAvatar();
                    break;
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        /// <summary>Đầu bảng: nút báo lỗi, tua giờ (dùng ở mọi tab), 5 tab.</summary>
        private void DrawHeader()
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label("PawAI · bảng test", _title);
            int errors = ErrorConsole.ErrorCount;
            if (GUILayout.Button(errors > 0 ? "Lỗi (" + errors + ")" : "Lỗi", _button, GUILayout.Width(90f))) ErrorConsole.Open();
            GUILayout.EndHorizontal();
            var dbg = S.Get<DebugTimeProvider>();
            GUILayout.BeginHorizontal();
            GUILayout.Label($"Tua giờ +{dbg.Offset.TotalHours:0.#}h", _small, GUILayout.Width(110f));
            if (GUILayout.Button("+1h", _button)) Skip(1);
            if (GUILayout.Button("+6h", _button)) Skip(6);
            if (GUILayout.Button("+24h", _button)) Skip(24);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            Color bg = GUI.backgroundColor;
            for (int i = 0; i < TabNames.Length; i++)
            {
                GUI.backgroundColor = i == _tab ? new Color(0.35f, 0.75f, 1f) : bg;
                if (GUILayout.Button(TabNames[i], _button) && _tab != i)
                {
                    _tab = i;
                    _askReset = false;
                    _scroll = Vector2.zero;
                }
            }
            GUI.backgroundColor = bg;
            GUILayout.EndHorizontal();
            GUILayout.Space(4f);
        }

        private void Section(string name)
        {
            GUILayout.Space(6f);
            GUILayout.Label(name, _section);
        }

        // ------------------------------------------------------------------ tab Bé

        private void DrawPet()
        {
            var pets = S.Get<PetService>();
            PetData p = pets.Current;
            if (p == null) return;
            var time = S.Get<ITimeProvider>();
            GUILayout.Label($"'{p.Name}' · {pets.DnaCode} · Gen {p.Dna.Gen} · {p.AgeDays(time.UtcNow):0.00} ngày tuổi", _label);
            GUILayout.Label(p.Dna.ToString(), _small);
            PetBrain brain = S.Get<PetBrain>();
            PetExpression e = S.Get<PetExpressionService>().Current;
            GUILayout.Label($"Đang: {brain.Activity}{(p.IsSleeping ? " (ngủ)" : "")} · biểu cảm: {e.Conditions} · mắt {e.EyeOpen:0.00} · " +
                            $"bẩn {e.Dirt:0.00} · ruồi {e.Flies}{(e.LookAtFood ? " · nhìn chòi ăn" : "")}", _small);
        }

        private void DrawNeeds()
        {
            var pets = S.Get<PetService>();
            PetNeeds n = pets.Current.Needs;
            Section("Nhu cầu");
            for (int i = 0; i < Needs.Length; i++)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label($"{NeedNames[i]}: {n.Get(Needs[i]):0}", _label, GUILayout.Width(150f));
                if (GUILayout.Button("-25", _button)) pets.SetNeedForDebug(Needs[i], n.Get(Needs[i]) - 25f);
                if (GUILayout.Button("+25", _button)) pets.SetNeedForDebug(Needs[i], n.Get(Needs[i]) + 25f);
                GUILayout.EndHorizontal();
            }
            CarePerks k = pets.Perks;   // tác dụng của phụ kiện / trang trí (Phase 8.4, gác ở Phase 1)
            if (Features.DurableGoods && k.Any)
                GUILayout.Label($"Đồ đã mua: hao chậm no {k.SatietyCut:P0} · sạch {k.HygieneCut:P0} · năng lượng {k.EnergyCut:P0} · " +
                                $"vui {k.MoodCut:P0} · ngủ hồi nhanh {k.SleepBoost:P0}", _small);
        }

        private void DrawQuickStates()
        {
            var pets = S.Get<PetService>();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Đói", _button)) pets.SetNeedForDebug(NeedType.Satiety, 12f);
            if (GUILayout.Button("Bẩn", _button)) pets.SetNeedForDebug(NeedType.Hygiene, 8f);
            if (GUILayout.Button("Buồn ngủ", _button)) pets.SetNeedForDebug(NeedType.Energy, 14f);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Khỏe hết", _button))
                foreach (NeedType t in Needs) pets.SetNeedForDebug(t, 85f);
            if (GUILayout.Button(pets.Current.IsSleeping ? "Đánh thức" : "Cho ngủ", _button))
                pets.SetSleeping(!pets.Current.IsSleeping);
            if (GUILayout.Button("Lưu", _button)) pets.Save();
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();   // 25/12: xem bé ngủ ở từng chỗ (đi tới đó rồi nằm như thật)
            GUILayout.Label(S.Get<PetBrain>().SleepingAt == SleepPlace.None ? "Ngủ ở:" : "Đang ngủ " + SleepSpots.Where(S.Get<PetBrain>().SleepingAt), _label);
            foreach (SleepPlace place in new[] { SleepPlace.Grass, SleepPlace.Tree, SleepPlace.Bench, SleepPlace.Hut })
                if (GUILayout.Button(place == SleepPlace.Grass ? "Cỏ" : place == SleepPlace.Tree ? "Cây" : place == SleepPlace.Bench ? "Ghế" : "Chòi", _button)) SleepAt(place);
            GUILayout.EndHorizontal();
        }

        /// <summary>GDD G107: thử như thật "thoát game rồi mở lại" mà không phải chờ + sổ của lần vắng vừa rồi.</summary>
        private void DrawAway()
        {
            var boot = GetComponent<GameBootstrap>();
            if (boot == null) return;
            Section("Lúc bạn vắng");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("30 giây", _button)) boot.PretendAway(TimeSpan.FromSeconds(30));
            if (GUILayout.Button("2 phút", _button)) boot.PretendAway(TimeSpan.FromMinutes(2));
            if (GUILayout.Button("10 phút", _button)) boot.PretendAway(TimeSpan.FromMinutes(10));
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("2 giờ", _button)) boot.PretendAway(TimeSpan.FromHours(2));
            if (GUILayout.Button("Tới 7h sáng", _button)) boot.PretendAway(UntilMorning(S.Get<ITimeProvider>().UtcNow.ToLocalTime()));
            if (GUILayout.Button("3 ngày", _button)) boot.PretendAway(TimeSpan.FromDays(3));
            GUILayout.EndHorizontal();
            AwayLog log = S.Get<PetService>().Current?.Away;
            if (log == null) return;
            GUILayout.Label($"Vắng {AwayStory.Span(log.Hours)}: {AwayStory.Join(AwayStory.Did(log, 12))}. Lúc bạn về: {AwayStory.NameOf(log.Now, log.NowWhat)}", _small);
        }

        private static TimeSpan UntilMorning(DateTime local)
        {
            DateTime seven = local.Date.AddHours(7);
            return (seven > local ? seven : seven.AddDays(1)) - local;
        }

        private void SleepAt(SleepPlace place)
        {
            PetController pet = SceneFlow.Garden != null ? SceneFlow.Garden.Pet : null;
            var brain = S.Get<PetBrain>();
            if (pet == null) return;
            var pos = new System.Numerics.Vector2(pet.transform.position.x, pet.transform.position.z);
            S.Get<PetService>().SetNeedForDebug(NeedType.Energy, 30f);
            if (place == SleepPlace.Hut) brain.CommandUseZone(ZoneType.Bed, pos);
            else brain.SleepForDebug(place, pos);
        }

        private void DrawHealth()
        {
            var pets = S.Get<PetService>();
            var health = S.Get<HealthService>();
            HealthConfig c = pets.Config.Health;
            Section("Sức khỏe");
            string rec = health.IsRecovering ? $" · hồi phục {health.RecoveryProgress01 * 100f:0}%" : "";
            GUILayout.Label($"{health.Stage} · bỏ bê {health.NeglectHours:0.#} giờ · chăm kỹ {health.CarefulMarksDone}/3{rec}", _label);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Mệt", _button)) pets.SetNeglectForDebug(c.TiredAfterHours + 1);
            if (GUILayout.Button("Ốm", _button)) pets.SetNeglectForDebug(c.SickAfterHours + 1);
            if (GUILayout.Button("Nguy kịch", _button)) pets.SetNeglectForDebug(c.CriticalAfterHours + 1);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Chết", _button)) pets.SetNeglectForDebug(c.DeathAfterHours + 1);
            if (GUILayout.Button("Uống thuốc", _button)) health.GiveMedicine();
            if (GUILayout.Button("Khỏi bệnh", _button)) pets.SetNeglectForDebug(0);
            GUILayout.EndHorizontal();
        }

        /// <summary>Tình thân (Phase 12). Trò / kỷ niệm / đi dạo / đồ chơi khoái chỉ hiện khi tính năng đó bật lại (Phase 2+).</summary>
        private void DrawBond()
        {
            if (!S.TryGet(out BondService bond)) return;
            Section("Tình thân");
            GUILayout.Label($"{bond.Title} (cấp {bond.Level}) · {bond.Points:0}/{bond.NextAt:0} · hôm nay {bond.TodayPoints:0}/{bond.DailyCap:0}" +
                            (bond.GreetingPending ? " · chờ chào" : "") + (bond.GiftReady ? " · có quà" : ""), _label);
            GUILayout.Label($"Quả khoái: {CropNames.Of(bond.FavoriteFruit)}{(bond.FruitKnown ? "" : " (chưa lộ)")}" +
                            (Features.DurableGoods ? $" · đồ chơi khoái: {ToyNames.Of(bond.FavoriteToy)}{(bond.ToyKnown ? "" : " (chưa lộ)")}" : ""), _small);
            TrickService tricks = Features.Tricks && S.TryGet(out TrickService t) ? t : null;
            MemoryService mem = Features.Book && S.TryGet(out MemoryService m) ? m : null;
            WalkService walks = Features.Walks && S.TryGet(out WalkService w) ? w : null;
            if (tricks != null || mem != null || walks != null)
                GUILayout.Label((tricks != null ? $"Trò {tricks.LearnedCount}/6 (dạy còn {tricks.LessonsLeftToday} lượt)" : "") +
                                (mem != null ? $" · kỷ niệm {mem.Count}" : "") +
                                (walks != null ? $" · đi dạo {walks.TripsToday} chuyến hôm nay{(walks.RewardedToday ? " (đã tính)" : "")} · kỷ vật {walks.KeepsakeKinds}/{WalkCatalog.KeepsakeCount}" : ""), _small);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("+30 thân", _button)) bond.AddForDebug(30f);
            if (GUILayout.Button("Lên cấp thân", _button) && !bond.IsMaxLevel) bond.AddForDebug(bond.NextAt - bond.Points);
            if (GUILayout.Button("Ngày mới", _button)) bond.NewDayForDebug();
            GUILayout.EndHorizontal();
            if (tricks == null && walks == null) return;
            GUILayout.BeginHorizontal();
            if (tricks != null && GUILayout.Button("Thuộc hết trò", _button)) tricks.LearnAllForDebug();
            if (walks != null && GUILayout.Button("Đi dạo", _button)) SceneFlow.EnterWalk();
            if (GUILayout.Button("Công viên", _button)) SceneFlow.EnterPark();
            GUILayout.EndHorizontal();
        }

        /// <summary>Mong muốn của bé + nhật ký suy nghĩ hằng ngày (Phase 13, giữ ở Phase 1).</summary>
        private void DrawWishDiary()
        {
            WishService wishes = S.TryGet(out WishService ws) ? ws : null;
            DiaryService diary = S.TryGet(out DiaryService di) ? di : null;
            if (wishes == null && diary == null) return;
            Section("Mong muốn · nhật ký");
            WishState w = wishes?.Current;
            GUILayout.Label("Mong muốn: " + (w != null ? WishService.Text(w) + $" (còn {wishes.SecondsLeft / 60.0:0.0} phút)" : "không") +
                            (wishes != null ? $" · hôm nay {wishes.MadeToday} · đã hiểu ý {wishes.DoneTotal}" : ""), _label);
            if (diary != null) GUILayout.Label($"Nhật ký {diary.Entries.Count} trang{(diary.HasUnread ? " (có trang mới)" : "")}", _small);
            GUILayout.BeginHorizontal();
            if (wishes != null && GUILayout.Button("Bé muốn...", _button) && wishes.WishNowForDebug() == null)
                GardenUi.Toast("Chưa có điều gì bé làm được ngay");
            if (GUILayout.Button("Bé nói", _button)) SceneFlow.Garden?.Life?.Say(ChatterCue.Idle, 1f, 0f, true);
            if (diary != null && GUILayout.Button("Viết nhật ký", _button)) diary.WriteNowForDebug();
            GUILayout.EndHorizontal();
            if (GUILayout.Button("Mở Nhật ký của bé", _button)) SceneFlow.OpenPetBook();
        }

        private void DrawEgg()
        {
            var pets = S.Get<PetService>();
            var time = S.Get<ITimeProvider>();
            EggData egg = pets.Egg;
            GUILayout.Label($"Thú đã mất · {pets.Memorials.Count} bia mộ", _label);
            if (egg == null) return;
            double left = (egg.ReadyAtUtc - time.UtcNow).TotalHours;
            GUILayout.Label(left > 0 ? $"Trứng nở sau {left:0.0} giờ · thừa hưởng {egg.Trait} từ '{egg.ParentName}'"
                                     : $"Trứng đã sẵn sàng — chạm vào trứng trong ổ · thừa hưởng {egg.Trait}", _label);
            GUILayout.Label(DnaCodec.Encode(egg.Dna) + " · " + egg.Dna, _small);
            if (GUILayout.Button("Trứng nở được ngay", _button)) pets.MakeEggReadyForDebug();
        }

        // ------------------------------------------------------------------ tab Lớn

        private void DrawEvolution()
        {
            var pets = S.Get<PetService>();
            var evo = S.Get<EvolutionService>();
            var time = S.Get<ITimeProvider>();
            double age = pets.Current.AgeDays(time.UtcNow);
            Section("Tiến hóa");
            string form = evo.Form != AdultForm.None ? "dạng " + evo.Form : "đang nghiêng " + evo.LeaningForm;
            GUILayout.Label($"{evo.Stage} · {age:0.0} ngày · {evo.GrowthHours:0.0} giờ lớn (còn {evo.HoursToNext:0.0}, thưởng hôm nay còn {evo.BonusHoursLeftToday:0.0})" +
                            (evo.IsEvolutionPending ? " · ĐANG CHỜ CHẠM KÉN" : "") + $" · {form} · CareScore {evo.CareScore:0} · chiêu {evo.LearnedSkills}/4" +
                            (evo.CanUltimate ? " · đủ điều kiện Ultimate" : ""), _label);
            GUILayout.Label(evo.BathGrowthHoursLeft > 0.0 ? $"Tắm: {evo.BathGrowthHoursLeft:0.0} giờ nữa mới lại được cộng giờ lớn" : "Tắm: lần tới được cộng giờ lớn", _small);
            GUILayout.Label(evo.SleepGrowthHoursLeft > 0.0 ? $"Ngủ: {evo.SleepGrowthHoursLeft:0.0} giờ nữa mới lại được cộng giờ lớn" : "Ngủ: giấc tới được cộng giờ lớn", _small);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("+1 ngày tuổi", _button)) pets.AgeForDebug(1);
            if (GUILayout.Button("+24 giờ lớn", _button)) evo.AddGrowthHoursForDebug(24);
            if (GUILayout.Button("Lên giai đoạn", _button))   // Phase 23: đủ giờ lớn rồi chạm kén luôn
            {
                if (!evo.IsEvolutionPending && evo.HoursToNext > 0) evo.AddGrowthHoursForDebug(evo.HoursToNext + 0.01);
                evo.Evolve();
            }
            GUILayout.EndHorizontal();
            if (evo.Stage < EvolutionStage.Adult && !evo.AsksElement && GUILayout.Button("Tới lúc chọn hệ (Teen chờ chạm)", _button))   // thử đá chọn hệ G89
            {
                for (int i = 0; i < 4 && !evo.AsksElement; i++)
                {
                    if (evo.IsEvolutionPending) evo.Evolve();
                    else evo.AddGrowthHoursForDebug(evo.HoursToNext + 0.01);
                }
            }

            Section("Hệ · tập luyện");
            ElementBreakdown eb = evo.ElementBreakdown;   // Phase 26: thang đo hệ (Lửa / Nước / Sáng / Thép / Tối)
            if (eb != null)
            {
                string Row(float[] v) => $"{v[0]:P0}/{v[1]:P0}/{v[2]:P0}/{v[3]:P0}/{v[4]:P0}";
                GUILayout.Label("L/N/S/T/B · tổng " + Row(eb.Total), _label);
                GUILayout.Label("tập " + Row(eb.Training) + " · tập tính " + Row(eb.Habit) + " · bé muốn " + Row(eb.Desire), _small);
            }
            GUILayout.Label("Điểm tập: " + evo.Training + $" · chỉ số +{evo.TrainedBonus:P0}", _small);
            GUILayout.Label("Phong cách: " + evo.Look.Style + (PetStyleRules.Force.HasValue ? " (ép)" : ""), _small);
            GUILayout.BeginHorizontal();   // xem 2 hướng hình ảnh ngay, không phải nuôi vài ngày
            if (GUILayout.Button("Theo cách nuôi", _button)) PetStyleRules.Force = null;
            if (GUILayout.Button("Dễ thương", _button)) PetStyleRules.Force = new PetStyle(1f, 0f);
            if (GUILayout.Button("Ngầu", _button)) PetStyleRules.Force = new PetStyle(0f, 1f);
            if (GUILayout.Button("Cả 2", _button)) PetStyleRules.Force = new PetStyle(1f, 1f);
            GUILayout.EndHorizontal();
            GUILayout.Label(evo.Stats.ToString(), _small);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("+10 Sức", _button)) evo.Training.Add(TrainingAxis.Strength, 10f);
            if (GUILayout.Button("+10 Tốc", _button)) evo.Training.Add(TrainingAxis.Speed, 10f);
            if (GUILayout.Button("+10 Chăm", _button)) evo.Training.Add(TrainingAxis.Care, 10f);
            if (GUILayout.Button("+10 Tối", _button)) evo.Training.Add(TrainingAxis.Shadow, 10f);
            GUILayout.EndHorizontal();

            Section("Chiêu");
            BattleKit kit = BattleSession.KitOf(evo);   // bộ chiêu theo hệ: V / đỡ / Z mở dần theo giai đoạn
            GUILayout.Label(ElementSkills.ElementName(kit.Element) + (BattleSession.DebugElement.HasValue ? " (ép)" : "") +
                            ": V " + FormSkills.SpecialLabel(kit) + " · đỡ " + FormSkills.GuardLabel(kit) + " · Z " + FormSkills.UltimateLabel(kit), _small);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Đổi hệ chiêu", _button))   // thử hiệu ứng từng hệ: theo dáng thật → Lửa → Nước → Ánh Sáng → Thép → Bóng Tối
            {
                BattleElement? d = BattleSession.DebugElement;
                BattleSession.DebugElement = d == null ? BattleElement.Fire : d == BattleElement.Shadow ? (BattleElement?)null : d.Value + 1;
            }
            GUILayout.EndHorizontal();
        }

        private int _idleTry, _attackTry, _jumpTry;
        private bool _guardTry;
        private static int _habitTry;
        private static PetDna _realDna;

        /// <summary>Thử động tác của bé (Mèo ở Phase 1) + tập tính vườn. Đổi loài / biến thể chỉ hiện khi bật đủ 12 loài (Phase 2+).</summary>
        private void DrawMoves()
        {
            var pets = S.Get<PetService>();
            PetData p = pets.Current;
            SpeciesDef def = SpeciesCatalog.Of(p.Dna);
            Section("Động tác · tập tính");
            if (Features.AllSpecies)
            {
                SpeciesVariant v = SpeciesCatalog.VariantOf(p.Dna);
                GUILayout.Label($"Loài: {def.Name} · {v?.Name} ({SpeciesCatalog.RarityName(SpeciesCatalog.RarityOf(p.Dna))}) · {def.Move}", _label);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("◀ Loài", _button)) SetSpecies(p, ((int)def.Id + SpeciesCatalog.All.Length - 1) % SpeciesCatalog.All.Length, 0);
                if (GUILayout.Button("Loài ▶", _button)) SetSpecies(p, ((int)def.Id + 1) % SpeciesCatalog.All.Length, 0);
                if (GUILayout.Button("Biến thể ▶", _button)) SetSpecies(p, (int)def.Id, (p.Dna.Variant + 1) % def.Variants.Length);
                GUILayout.EndHorizontal();
            }
            GUILayout.BeginHorizontal();   // xem bộ lông / mắt / dáng của DNA khác ngay trên bé (nhớ DNA thật để trả lại)
            if (GUILayout.Button("DNA ngẫu nhiên", _button))
            {
                _realDna = _realDna ?? p.Dna;
                p.Dna = DnaGenerator.Random(new SeededRandom((ulong)DateTime.UtcNow.Ticks), _realDna.Gen, (Species)_realDna.Species);
                ApplyDna(p);
            }
            if (GUILayout.Button("Giống ▶", _button))
            {
                _realDna = _realDna ?? p.Dna.Clone();
                SetSpecies(p, p.Dna.Species, (p.Dna.Variant + 1) % def.Variants.Length);
            }
            if (_realDna != null && GUILayout.Button("Trả DNA thật", _button))
            {
                p.Dna = _realDna;
                _realDna = null;
                ApplyDna(p);
            }
            GUILayout.EndHorizontal();
            GUILayout.Label(PawAI.Battle.SpeciesSkills.StyleLine(BattleSession.KitOf(S.Get<EvolutionService>())), _small);
            PetController pc = SceneFlow.Garden != null ? SceneFlow.Garden.Pet : null;
            var sa = pc != null ? pc.Avatar as SpeciesAvatar : null;
            if (sa != null)
            {
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Tập tính", _button) && def.Idles.Length > 0) sa.PlayIdle(def.Idles[_idleTry++ % def.Idles.Length]);
                if (GUILayout.Button("Đòn", _button))
                {
                    int[] moves = { 0, 1, 4, 2, 3 };   // nhanh, mạnh, bổ xuống, chiêu hệ, Tuyệt chiêu
                    sa.PlayAttack(SpeciesAvatar.MotionOf(def, moves[_attackTry++ % moves.Length]), 0.45f, 0.25f);
                }
                if (GUILayout.Button(_guardTry ? "Thôi thủ" : "Thế thủ", _button))
                {
                    _guardTry = !_guardTry;
                    sa.SetGuard(_guardTry ? 1f : 0f);
                }
                GUILayout.EndHorizontal();
            }

            if (sa?.Motion is FelineMotion cat)   // 24/12: xem từng kiểu nằm / nhảy / cào, lông và gió
            {
                GUILayout.Label($"Nằm: {(cat.RestWish < 0 ? "tự chọn" : ((FelineMotion.RestStyle)cat.RestWish).ToString())} · lông {sa.FurLayers} lớp" + (FurShell.Force >= 0 ? " (ép)" : "") +
                                $" · da rung {cat.FleshOffset * 1000f:0} mm · né vật {cat.Pushed * 100f:0} cm", _small);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Kiểu nằm ▶", _button)) cat.RestWish = cat.RestWish >= 4 ? -1 : cat.RestWish + 1;
                if (GUILayout.Button("Kiểu nhảy ▶", _button)) cat.PlayHop((CreatureMotion.JumpKind)(_jumpTry++ % 5));
                if (GUILayout.Button("Cào", _button)) sa.PlayAttack(AttackMotion.ClawSwipe, 0.31f);
                if (GUILayout.Button("Lớp lông ▶", _button))
                {
                    int[] n = { -1, 0, 5, 8, 12 };   // −1 = tự chọn theo khoảng cách + máy
                    FurShell.Force = n[(Array.IndexOf(n, FurShell.Force) + 1) % n.Length];
                }
                GUILayout.EndHorizontal();
            }

            GardenHabits habits = SceneFlow.Garden != null ? SceneFlow.Garden.Habits : null;   // Phase 20.5: tập tính vườn + khoe kỹ năng
            if (habits == null || pc == null) return;
            HabitKind[] kinds = HabitService.HabitsOf(def.Id);
            GUILayout.Label($"Tập tính vườn: {string.Join(", ", kinds)} · vừa làm: {S.Get<HabitService>()?.Last}", _small);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Làm tập tính", _button))
            {
                HabitKind k = kinds[_habitTry++ % kinds.Length];
                if (!habits.Force(k)) GardenUi.Toast("Bé chưa làm được (đang ngủ / bận)");
            }
            if (GUILayout.Button("Khoe kỹ năng", _button) && !habits.Force(HabitKind.SkillShow)) GardenUi.Toast("Bé chưa có kỹ năng để khoe (cần tiến hóa vào hệ, lên Adult)");
            if (GUILayout.Button("Bỏ chờ", _button)) S.Get<HabitService>()?.ClearCooldowns();
            GUILayout.EndHorizontal();
            // vườn 16/12: trốn bụi, tưới rau bằng lá sen, bắt sâu, đi vệ sinh
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Trốn bụi", _button) && !habits.Force(HabitKind.HideBush)) GardenUi.Toast("Bé chưa làm được (đang ngủ / bận)");
            if (GUILayout.Button("Tưới rau", _button) && S.TryGet(out FarmService farmDev))
            {
                int dry = farmDev.DryPlot();
                if (dry < 0) GardenUi.Toast("Không có luống nào đang lớn mà khô");
                else GardenUi.Toast("Nhờ bé tưới luống " + (dry + 1) + ": " + habits.AskFarm(dry, FarmJob.Water));
            }
            if (GUILayout.Button("Thả sâu", _button) && S.TryGet(out FarmService farmBug))
            {
                bool added = false;
                for (int i = 0; i < farmBug.PlotCount && !added; i++) added = farmBug.AddPest(i);
                GardenUi.Toast(added ? "Có sâu bò tới vườn rau" : "Cần luống đã nhú mầm, chưa chín");
            }
            GUILayout.EndHorizontal();
            if (S.TryGet(out ToiletService toiletDev))
            {
                ToiletData td = toiletDev.Data;
                GUILayout.Label($"Vệ sinh: buồn {td?.Urge:0.00} · quen góc cát {toiletDev.Learned:P0} · bãi trên cỏ {toiletDev.MessCount} · góc cát bẩn {td?.Dirt}", _small);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Buồn đi ngay", _button)) toiletDev.DebugSet(1f);
                if (GUILayout.Button("Đã quen góc cát", _button)) toiletDev.DebugSet(td?.Urge ?? 0f, 7);
                if (GUILayout.Button("Chưa quen", _button)) toiletDev.DebugSet(td?.Urge ?? 0f, 0);
                GUILayout.EndHorizontal();
            }
            if (S.TryGet(out MealService mealDev))   // Dat 16/12: bữa ăn từ từ + khát nước
            {
                PetController mpc = SceneFlow.Garden != null ? SceneFlow.Garden.Pet : null;
                GUILayout.Label($"Ăn: kiểu {mealDev.Style}{(mealDev.StyleOverride.HasValue ? " (ép)" : "")} · háu ăn {mealDev.Greed:0.00} · khát {mealDev.Thirst:0.00}" +
                                $" · bữa {(mpc != null ? mpc.MealDebug : "—")}", _small);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Khát ngay", _button)) mealDev.DebugThirst(1f);
                if (GUILayout.Button("Hết khát", _button)) mealDev.DebugThirst(0f);
                if (GUILayout.Button("Đói (no 20)", _button) && S.TryGet(out PetService petsMeal) && petsMeal.HasPet)
                {
                    petsMeal.SetNeedForDebug(NeedType.Satiety, 20f);
                    GardenUi.Toast("Bé đói rồi · chạm khay ở chòi ăn để chọn món");
                }
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Ăn: theo tính", _button)) mealDev.StyleOverride = null;
                if (GUILayout.Button("Ép háu ăn", _button)) mealDev.StyleOverride = EatManner.Gobble;
                if (GUILayout.Button("Ép vừa", _button)) mealDev.StyleOverride = EatManner.Steady;
                if (GUILayout.Button("Ép từ tốn", _button)) mealDev.StyleOverride = EatManner.Dainty;
                GUILayout.EndHorizontal();
            }
        }

        // ------------------------------------------------------------------ tab Vườn

        private void DrawDay()
        {
            if (!S.TryGet(out DayCycle day)) return;   // ngày / đêm (Phase 10.1): ép giờ trong vườn để xem nhanh
            Section("Ngày · đêm");
            float h = day.Hour;
            GUILayout.Label($"Giờ vườn: {(int)h:00}:{(int)((h - (int)h) * 60f):00} · {day.Phase} · tối {day.Night:0.00}" +
                            (day.IsBedtime ? " · giờ đi ngủ" : "") + (day.DebugHour.HasValue ? " (ép giờ)" : "") +
                            (day.Enabled ? "" : " · đang tắt ở Cài đặt"), _label);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Thật", _button)) day.DebugHour = null;
            foreach (float hour in new[] { 6f, 12f, 17.75f, 19f, 22f })
                if (GUILayout.Button(hour.ToString("0.##") + "h", _button)) day.DebugHour = hour;
            GUILayout.EndHorizontal();
        }

        private void DrawWeather()
        {
            if (!S.TryGet(out WeatherService weather)) return;
            Section("Thời tiết");
            WeatherNow now = weather.Now;
            GUILayout.Label($"{weather.Forecast}{(now.Raining ? " · đang mưa" : now.Snowing ? " · đang rơi tuyết" : "")}{(now.Rainbow ? " · cầu vồng" : "")} · " +
                            $"mây {now.Cloud01:0.00} · đất ướt {weather.WetnessNow:0.00}{(weather.ForcedForDebug.HasValue ? " (ép)" : "")}", _small);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Thật", _button)) Force(weather, null, false);
            if (GUILayout.Button("Nắng", _button)) Force(weather, WeatherKind.Sunny, false);
            if (GUILayout.Button("Cầu vồng", _button)) Force(weather, WeatherKind.Sunny, true);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Mây", _button)) Force(weather, WeatherKind.Cloudy, false);
            if (GUILayout.Button("Mưa phùn", _button)) Force(weather, WeatherKind.Drizzle, false);
            if (GUILayout.Button("Mưa rào", _button)) Force(weather, WeatherKind.Showers, false);
            if (GUILayout.Button("Tuyết", _button)) Force(weather, WeatherKind.Snow, false);
            GUILayout.EndHorizontal();
            if (!S.TryGet(out SeasonService seasons)) return;
            GUILayout.Label(SeasonCalendar.Name(seasons.Now) + (seasons.ForcedForDebug.HasValue ? " (ép)" : seasons.Steps.Count > 0 ? " (lịch máy chủ)" : " (chưa có lịch)"), _small);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Mùa thật", _button)) seasons.ForcedForDebug = null;
            for (int i = 0; i < SeasonCalendar.Count; i++)
                if (GUILayout.Button(SeasonCalendar.Name((YearSeason)i).Substring(4), _button)) seasons.ForcedForDebug = (YearSeason)i;
            GUILayout.EndHorizontal();
        }

        private static void Force(WeatherService weather, WeatherKind? kind, bool rainbow)
        {
            weather.ForcedForDebug = kind;
            weather.RainbowForDebug = rainbow;
            weather.Update();   // vườn thấy trời đổi ngay (bé phản ứng, mưa tưới vườn rau)
        }

        /// <summary>Vườn rau (Phase 10.2). Bếp (món nấu) chỉ hiện khi bật lại (Phase 2+).</summary>
        private void DrawFarm()
        {
            if (!S.TryGet(out FarmService farm)) return;
            Section("Vườn rau");
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < farm.PlotCount; i++)
            {
                PlotState p = farm.Plot(i);
                sb.Append("[" + (i + 1) + "] " + (p == null || !p.Planted ? "trống"
                          : farm.Def(p.Crop).Name + " " + (farm.Progress01(i) * 100f).ToString("0") + "%" + (farm.IsWet(i) ? " ướt" : "")) + "  ");
            }
            sb.Append("· hạt " + farm.SeedTotal + " · giỏ " + farm.BasketTotal);
            GUILayout.Label(sb.ToString(), _small);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Chín hết", _button)) farm.RipenAllForDebug();
            if (GUILayout.Button("+5 hạt", _button)) farm.AddSeedsForDebug(5);
            if (GUILayout.Button("+3 mỗi quả", _button)) farm.AddFruitForDebug(3);
            GUILayout.EndHorizontal();
            if (!Features.Kitchen || !S.TryGet(out KitchenService kitchen)) return;
            GUILayout.Label($"Bếp: sổ công thức {kitchen.KnownCount}/{DishBook.Count} · hộp món {kitchen.BoxTotal} phần", _small);
            if (GUILayout.Button("+1 mỗi món", _button)) kitchen.AddDishesForDebug(1);
        }

        /// <summary>Tắm hồ thật (Phase 21).</summary>
        private void DrawBath()
        {
            PetController pc = SceneFlow.Garden != null ? SceneFlow.Garden.Pet : null;
            var pets = S.Get<PetService>();
            if (pc == null || pc.Bath == null || !pets.HasPet) return;
            Section("Hồ tắm");
            PondBathView bath = pc.Bath;
            var species = (Species)pets.Current.Dna.Species;
            GUILayout.Label($"Kiểu quen: {BathName(BathRules.StyleOf(species))} · lông ướt {bath.Wet * 100f:0}% (tới {bath.WetLine:0.00} m)" +
                            (bath.Controls ? " · đang ở dưới hồ" : ""), _small);
            GUILayout.Label($"Lần tắm gần nhất (bộ não chọn): {bath.ChoiceText}" + (bath.WaitingForTowel ? " · đang chờ bạn lau khăn" : ""), _small);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Ra hồ tắm", _button) && !pc.GoToZone(ZoneType.Pond)) GardenUi.Toast("Bé đang ngủ · gọi bé dậy trước");
            if (GUILayout.Button("Ướt sũng", _button)) bath.WetForDebug(0.45f);
            if (GUILayout.Button("Lau khô", _button)) bath.TowelDry();
            GUILayout.EndHorizontal();
        }

        /// <summary>Bộ não của bé (Phase 14): tính nết, AI trên máy, câu nghĩ, điều mong hôm nay. Học đánh PvP + ảnh của bé chỉ hiện khi bật lại.</summary>
        private void DrawBrain()
        {
            if (!S.TryGet(out BrainService brain) || brain.Data == null) return;
            BrainData b = brain.Data;
            MindHost mind = S.TryGet(out MindHost mh) ? mh : null;
            Section("Bộ não AI");
            var traits = new System.Text.StringBuilder("Tính nết:");
            for (int i = 0; i < BrainRules.TraitCount && i < b.Traits.Count; i++)
                traits.Append(' ').Append(BrainRules.TraitName((TraitKind)i)).Append(' ').Append(b.Traits[i].ToString("0.00"));
            GUILayout.Label(traits.ToString(), _small);
            GUILayout.Label("AI trên máy: " + (mind != null ? mind.Status() : "không có") + $" · còn {brain.CallsLeft}/{brain.Config.CallsPerDay} lượt · tổng {b.MindCallsTotal}" +
                            (brain.Thinking ? " · đang nghĩ" : "") + (brain.LastError != null ? " · lỗi gần nhất: " + brain.LastError : ""), _small);
            var speed = new System.Text.StringBuilder("Tốc độ nghĩ (phiên này):");
            for (int k = 0; k <= (int)MindKind.Decide; k++)
            {
                MindStat st = brain.StatOf((MindKind)k);
                if (st == null) continue;
                speed.Append($" {(MindKind)k} {st.Calls}× tb {st.AvgMs / 1000f:0.0}s max {st.MaxMs / 1000f:0.0}s" + (st.Fails > 0 ? $" hỏng {st.Fails}" : "") + " ·");
            }
            GUILayout.Label(speed.Length > 26 ? speed.ToString().TrimEnd('·', ' ') : speed + " chưa nghĩ lần nào", _small);
            if (Features.Pvp)
            {
                CombatMemory m = b.Combat;
                GUILayout.Label($"Học đánh: {m.Samples} nước · phản xạ {m.React:0.00}s · vuốt {m.Quality:0.00} · đỡ sát {m.ParryAim:0.00} · chờ {m.Gap:0.00}s · " +
                                $"{m.Fights} trận ({m.Wins} thắng) · tự đánh {m.AutoFights} ({m.AutoWins} thắng)", _small);
            }
            int hour = brain.UsualVisitHour;
            GUILayout.Label($"Câu nghĩ sẵn {b.Thoughts.Count} · nhớ {b.Memories.Count} điều · giờ hay ghé {(hour >= 0 ? hour + "h" : "chưa rõ")}" +
                            (b.Plan != null ? " · chiến thuật: " + b.Plan.Tactic + (b.Plan.FromMind ? " (AI)" : "") : ""), _small);
            DayIntent today = b.Intent;
            GUILayout.Label("Hôm nay mong nhất: " + (today == null || today.Kind < 0 ? "chưa có" : today.Label + (today.Pending ? " (đang chờ AI chọn)" : "") +
                            (today.FromMind ? " · AI chọn" : " · luật chọn") + (today.Done ? " · đã được chiều" : "") + " · ngày " + today.Day), _small);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Việc hôm nay", _button)) brain.PlanDayNowForDebug();   // chọn lại điều mong nhất hôm nay (nhờ AI nếu có)
            if (GUILayout.Button("Ngẫm lại", _button) && !brain.ReflectNowForDebug()) GardenUi.Toast("Chưa có trang nhật ký nào (bấm Viết nhật ký trước)");
            if (GUILayout.Button("Nghĩ câu nói", _button)) brain.ThinkNowForDebug();
            GUILayout.EndHorizontal();
            if (S.TryGet(out ThoughtService think))   // G104: mây suy nghĩ
            {
                PetThought now = think.Now;
                int stage = (int)(S.Get<PetService>().Current?.Growth?.Stage ?? EvolutionStage.Baby);
                GUILayout.Label($"Mây suy nghĩ: còn {brain.ThinksLeft} lượt nghĩ, {brain.DecidesLeft} lượt phân vân · câu dài tối đa {ThoughtRules.MaxWords(stage)} chữ" +
                                (now == null ? "" : " · đang nghĩ: " + string.Join(" > ", now.Pics) + (now.Facts != null ? " · " + now.Facts : "")), _small);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Nghĩ ngay", _button) && !think.ThinkNowForDebug()) GardenUi.Toast("Bé đang ngủ hoặc đang nghĩ dở");
                if (GUILayout.Button("Phân vân ngay", _button) && !think.PonderNowForDebug()) GardenUi.Toast("Cần bộ não AI + từ 2 việc bé đang muốn (đừng đang mưa)");
                if (GUILayout.Button("Nói câu đầu", _button)) think.ForgetFirstForDebug();
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                foreach (DemoLife life in new[] { DemoLife.WaterBuddy, DemoLife.NightLoner })   // so 2 bé nuôi khác nhau: bấm rồi "Nghĩ ngay" / tắm / vuốt
                    if (GUILayout.Button("Nuôi thử: " + ThoughtDemo.NameOf(life), _button))
                    {
                        ThoughtDemo.Raise(b, life, S.Get<ITimeProvider>().UtcNow, u => u.ToLocalTime());
                        if (S.TryGet(out InstinctService fresh)) fresh.RefreshManner();
                        GardenUi.Toast("Não của bé giờ như đã nuôi " + ThoughtDemo.Days + " ngày: " + ThoughtDemo.NameOf(life));
                    }
                GUILayout.EndHorizontal();
            }
            if (S.TryGet(out RitualService rituals) && S.TryGet(out InstinctService ways))   // G109: dáng điệu theo não + nết riêng
            {
                GUILayout.Label("Dáng điệu: " + (ways.Manner == null ? "chưa có" : MannerRules.Describe(ways.Manner)), _small);
                GUILayout.Label($"Nết riêng {b.Rituals.Count}/{RitualRules.Max} · đã sống {b.RitualLived} lúc từ nết trước", _small);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Thêm nết riêng", _button) && !rituals.GrowNowForDebug()) GardenUi.Toast("Bé đang nghĩ dở hoặc mây còn đang hiện, chờ vài giây rồi bấm lại");
                if (GUILayout.Button("Gặp bé trái tính", _button) && !SceneFlow.MeetOppositeForDebug()) GardenUi.Toast("Bé đang bận, về vườn rồi bấm lại");
                GUILayout.EndHorizontal();
                GUILayout.Label("Cờ ca-rô: " + SceneFlow.BoardForDebug(), _small);   // G113
                for (int i = 0; i < b.Rituals.Count; i++)
                    if (GUILayout.Button("Làm thử: " + RitualRules.Label(b.Rituals[i]), _button)) rituals.ShowForDebug(i);
            }
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Tính nết mới", _button))   // thử bé tính khác: rút ngẫu nhiên lại 7 tính nết
                for (int i = 0; i < b.Traits.Count; i++) b.Traits[i] = UnityEngine.Random.Range(0.1f, 0.9f);
            if (mind != null && GUILayout.Button("Bộ não AI", _button)) SceneFlow.OpenMind();
            if (Features.Pvp && GUILayout.Button("Quên cách đánh", _button))
            {
                b.Combat = new CombatMemory();
                BrainRules.Fix(b);
            }
            GUILayout.EndHorizontal();
            if (Features.Book && S.TryGet(out PhotoMoments photos))   // ảnh của bé (Phase 15.4) nằm trong sổ tay đầy đủ
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label($"Ảnh của bé: {PhotoStore.Count(S.Get<PetService>().Current?.Id)} · chờ chụp {photos.Count}", _small);
                if (GUILayout.Button("Chụp ảnh bé", _button)) photos.AddForDebug();
                GUILayout.EndHorizontal();
            }
        }

        // ------------------------------------------------------------------ tab Săn

        /// <summary>Săn quái (Thám hiểm, Phase 7.2). Đấu Bot chỉ hiện khi PvP bật lại.</summary>
        private void DrawHunt()
        {
            Section("Săn quái");
            if (S.TryGet(out PawAI.Battle.AdventureService adv))
            {
                GUILayout.Label($"★ {adv.TotalStars}/{adv.MaxStars} · màn kế {(adv.NextStage >= 0 ? adv.Stages[adv.NextStage].Code : "-")}", _label);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Bản đồ", _button)) SceneFlow.OpenAdventure();
                if (GUILayout.Button("Mở hết (1 sao)", _button)) adv.SetAllForDebug(1);
                if (GUILayout.Button("Xóa tiến độ", _button)) adv.SetAllForDebug(0);
                GUILayout.EndHorizontal();
                GUILayout.Label("Vào thẳng màn:", _small);
                for (int i = 0; i < adv.Stages.Count; i++)
                {
                    if (i % 10 == 0) GUILayout.BeginHorizontal();   // mỗi map 1 hàng
                    if (GUILayout.Button(adv.Stages[i].Code, _button)) SceneFlow.EnterAdventure(i);
                    if (i % 10 == 9 || i == adv.Stages.Count - 1) GUILayout.EndHorizontal();
                }
                var hunt = FindAnyObjectByType<PawAI.Battle.View.HuntScene>();
                if (hunt != null)   // G72: xem hoạt cảnh cận mặt của từng hệ ngay, khỏi nuôi tới Adult
                {
                    GUILayout.Label("Xem hoạt cảnh cận mặt:", _small);
                    GUILayout.BeginHorizontal();
                    foreach (PawAI.Battle.BattleElement el in PawAI.Battle.ElementSkills.Elements)
                        if (GUILayout.Button(PawAI.Battle.ElementSkills.ElementName(el), _button)) hunt.PlayCineForDebug(PawAI.Battle.CineKind.Ultimate, el);
                    if (GUILayout.Button("Bão nét", _button)) hunt.PlayCineForDebug(PawAI.Battle.CineKind.Storm, PawAI.Battle.BattleElement.None);
                    GUILayout.EndHorizontal();
                }
            }
            GUILayout.BeginHorizontal();
            if (Features.Pvp && S.Get<PetService>().HasPet && GUILayout.Button("Đấu tập 1vs1", _button))
                SceneFlow.EnterDuelPractice();
            GUILayout.EndHorizontal();
            if (S.TryGet(out PawAI.Battle.TowerService tower))   // Leo tháp (G53): nút DEV chạy được cả khi cờ tắt (để test)
            {
                Section("Leo tháp" + (Features.Tower ? "" : " (đang gác)"));
                GUILayout.Label($"Cao nhất: tầng {tower.Highest} · ★ {tower.TotalStars}/300 · {tower.Title ?? "chưa có danh hiệu"}", _small);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Bản đồ tháp", _button)) SceneFlow.OpenTower();
                if (S.Get<PetService>().HasPet && GUILayout.Button("Đánh tầng kế", _button)) SceneFlow.EnterTowerFloor(tower.NextFloor);
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Qua 9 tầng", _button)) tower.SetAllForDebug(9);
                if (GUILayout.Button("Mở hết (1 sao)", _button)) tower.SetAllForDebug(100);
                if (GUILayout.Button("Xóa tiến độ", _button)) tower.SetAllForDebug(0);
                GUILayout.EndHorizontal();
            }
        }

        /// <summary>Coin (điểm danh + thưởng săn quái). Quảng cáo / quầy hàng / phụ kiện / đấu trường / rank / nhiệm vụ ngày chỉ hiện khi bật lại.</summary>
        private void DrawEconomy()
        {
            if (!S.TryGet(out EconomyService eco)) return;
            Section("Coin · quà mỗi ngày");
            WalletData w = S.Get<PetService>().Wallet;
            string total = w != null ? $" · đã nhận {w.Earned} / đã tiêu {w.Spent}" : "";
            GUILayout.Label($"Coin: {eco.Coins}{total}" + (Features.ShopAds ? $" · quảng cáo còn {eco.AdsLeftToday}/{eco.MaxAdsPerDay}" : ""), _label);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("+100 Coin", _button)) eco.Add(100, "công cụ test");
            if (GUILayout.Button("-100 Coin", _button)) eco.TrySpend(Mathf.Min(100, eco.Coins), "công cụ test");
            GUILayout.EndHorizontal();
            if (S.TryGet(out DailyService daily))   // quà mở game theo chuỗi ngày (Phase 7.3); nhiệm vụ ngày gác ở Phase 1
            {
                GUILayout.Label($"Ngày {daily.Today} · chuỗi {daily.Streak} (quà ngày {daily.GiftDay}{(daily.GiftReady ? ", chưa nhận" : "")}) · kho báu còn {daily.DigsLeft}", _small);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Điểm danh lại (ngày mới)", _button)) daily.StartNewDayForDebug();   // bảng điểm danh tự mở lại khi về vườn
                if (GUILayout.Button("Lấy hôm nay làm mốc", _button)) S.Get<GameCalendar>().ResetForDebug();   // sau khi tua giờ rồi trả về giờ thật
                GUILayout.EndHorizontal();
            }
            if (Features.BattlePass && S.TryGet(out PassService pass) && pass.Season != null)   // battle pass + hòm thư (GDD G92, G93)
            {
                GUILayout.Label($"{pass.SeasonName}: {pass.Points} điểm, mốc {pass.Level}{(pass.Vip ? ", VIP" : "")} · còn {pass.DaysLeft} ngày · {pass.Waiting} quà chờ nhận", _small);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("+100 điểm", _button)) pass.AddPointsForDebug(100);
                if (GUILayout.Button("Xong 1 nhiệm vụ", _button)) pass.FinishOneForDebug();
                if (GUILayout.Button("Sang mùa mới", _button)) pass.NextSeasonForDebug();
                if (GUILayout.Button("Thư thử", _button))
                    S.Get<NoticeService>().Post("dev" + System.DateTime.UtcNow.Ticks, "Thư thử từ bảng DEV", "Đây là thư để thử hòm thư.\nThư thật gửi từ máy chủ, xem Server/README.md mục 7.");
                GUILayout.EndHorizontal();
            }
            if (Features.Shop)
            {
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Mở quầy hàng", _button)) SceneFlow.OpenShop();
                if (Features.ShopAds && GUILayout.Button("Trả lượt QC", _button)) eco.ResetAdsForDebug();
                if (Features.ShopAds && eco.Ads is MockAdService mock && GUILayout.Button(mock.NoFill ? "QC: có lại" : "QC: hết hàng", _button))
                    mock.NoFill = !mock.NoFill;
                GUILayout.EndHorizontal();
                if (S.TryGet(out ShopService shop))   // quầy làm lại 18/12: túi đồ + pháo hoa
                {
                    var bag = new System.Text.StringBuilder();
                    foreach (ShopGoodDef d in shop.InBag()) bag.Append(d.Name).Append(' ').Append(shop.Count(d.Good)).Append(" · ");
                    GUILayout.Label("Túi: " + (bag.Length > 0 ? bag.ToString() : "trống ") + $"bát cứu đói còn {shop.RationsLeftToday}", _small);
                    GUILayout.BeginHorizontal();
                    if (GUILayout.Button("+đồ ăn", _button))
                        foreach (ShopGoodDef d in ShopCatalog.OnShelf(ShopShelf.Food)) shop.DebugGive(d.Good, d.Pack);
                    if (GUILayout.Button("+thuốc/pháo", _button))
                    {
                        foreach (ShopGoodDef d in ShopCatalog.OnShelf(ShopShelf.Care)) shop.DebugGive(d.Good, 1);
                        foreach (ShopGoodDef d in ShopCatalog.OnShelf(ShopShelf.Toy)) shop.DebugGive(d.Good, 1);
                    }
                    if (GUILayout.Button("Hết đồ ăn", _button))
                        foreach (ShopGoodDef d in ShopCatalog.OnShelf(ShopShelf.Food)) shop.DebugGive(d.Good, -shop.Count(d.Good));
                    if (GUILayout.Button("Túi đồ", _button)) SceneFlow.OpenBag();
                    GUILayout.EndHorizontal();
                    GUILayout.BeginHorizontal();   // ép phản ứng khi đốt pháo (null = theo tính cách bé)
                    GUILayout.Label("Pháo: " + (shop.ReactionOverride?.ToString() ?? "theo tính"), _small);
                    if (GUILayout.Button("Đổi phản ứng", _button))
                        shop.ReactionOverride = shop.ReactionOverride == null ? ShowReaction.Admire
                                              : shop.ReactionOverride == ShowReaction.HideCorner ? (ShowReaction?)null
                                              : (ShowReaction)((int)shop.ReactionOverride.Value + 1);
                    if (GUILayout.Button("Bắn pháo lớn", _button))
                    {
                        shop.DebugGive(ShopGood.FireworksBig, 1);
                        UseRefusal r = shop.Use(ShopGood.FireworksBig);
                        if (r != UseRefusal.None) GardenUi.Toast("Chưa bắn được: " + r);
                    }
                    GUILayout.EndHorizontal();
                    GUILayout.BeginHorizontal();   // xem lần lượt từng kịch bản pháo hoa / đèn trời
                    ShowScript pick = ShowScripts.All[_script % ShowScripts.All.Count];
                    GUILayout.Label("Kịch bản " + (_script % ShowScripts.All.Count + 1) + "/" + ShowScripts.All.Count + ": " + pick.Name, _small);
                    if (GUILayout.Button("Kế", _button)) _script++;
                    if (GUILayout.Button("Diễn", _button))
                    {
                        GardenHabits.ForceScript = pick.Id;
                        shop.DebugGive(pick.Goods[0], 1);
                        UseRefusal r = shop.Use(pick.Goods[0]);
                        GardenHabits.ForceScript = null;
                        if (r != UseRefusal.None) GardenUi.Toast("Chưa diễn được: " + r);
                    }
                    GUILayout.EndHorizontal();
                }
                DrawPayments();
                if (S.TryGet(out CosmeticsService cos) && S.Get<PetService>().Cosmetics is CosmeticsData c)
                {
                    GUILayout.Label($"Phụ kiện: đang đeo {cos.Equipped} · có {c.Accessories.Count}/{CosmeticsService.Accessories.Length} · " +
                                    $"trang trí {c.Decor.Count}/{CosmeticsService.Decorations.Length}", _small);
                    GUILayout.BeginHorizontal();
                    if (GUILayout.Button("Có hết đồ", _button)) cos.GrantAllForDebug();
                    if (GUILayout.Button("Đổi phụ kiện", _button))   // lần lượt: không đeo -> Nơ -> Mũ -> Khăn -> Vương miện -> không đeo
                    {
                        AccessoryKind next = (AccessoryKind)(((int)cos.Equipped + 1) % (CosmeticsService.Accessories.Length + 1));
                        if (cos.Equip(next) == CosmeticRefusal.NotOwned) cos.Equip(AccessoryKind.None);
                    }
                    GUILayout.EndHorizontal();
                }
            }
            if (Features.Pvp)
            {
                if (GUILayout.Button("Đấu trường", _button)) SceneFlow.OpenArena();
                if (S.TryGet(out RankService rank))
                {
                    GUILayout.Label($"Rank: {rank.Tier} · Elo {rank.Elo} · mùa {rank.Season}", _small);
                    GUILayout.BeginHorizontal();
                    if (GUILayout.Button("Thắng PvP giả", _button)) rank.ApplyMatch(rank.Elo, PawAI.Battle.BattleOutcome.Win0);
                    if (GUILayout.Button("Thua PvP giả", _button)) rank.ApplyMatch(rank.Elo, PawAI.Battle.BattleOutcome.Win1);
                    GUILayout.EndHorizontal();
                }
            }
        }

        /// <summary>Thử nạp tiền (GDD G90): cửa hàng giả ra kết quả gì, giả mất mạng, đổi sang cửa hàng thật (sandbox).</summary>
        private void DrawPayments()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (!S.TryGet(out PaymentService pay)) return;
            S.TryGet(out ShopService shop);
            GUILayout.Label("Nạp tiền: " + (pay.Store == null ? "không có cửa hàng" : pay.Store.Name + " · " + pay.Store.State) + " · mua Ngọc: " + pay.CheckBuy(StoreProducts.Gems50) +
                            $" · đơn chờ {pay.Waiting} · đã giao {S.Get<PetService>().Purchases?.Keys.Count ?? 0}", _small);
            GUILayout.BeginHorizontal();
            if (shop != null && GUILayout.Button("+1 đá mỗi hệ", _button)) foreach (AdultForm f in EvolutionRules.Forms) shop.DebugGive(ElementStones.Of(f), 1);
            if (GUILayout.Button("+50 Ngọc", _button)) S.Get<IGemWallet>().Refund(50, "DEV");
            if (GUILayout.Button("Thẻ mua đá", _button)) SceneFlow.OpenStones();
            if (GUILayout.Button("Thẻ mua Ngọc", _button)) SceneFlow.OpenGems();
            if (S.TryGet(out TestStore test))
            {
                if (GUILayout.Button("Kết quả: " + test.Outcome, _button)) test.Outcome = (TestOutcome)(((int)test.Outcome + 1) % 4);
                if (S.TryGet(out TestReceiptChecker fake) && GUILayout.Button(fake.Offline ? "Máy chủ: mất mạng" : "Máy chủ: có", _button)) fake.Offline = !fake.Offline;
            }
            GUILayout.EndHorizontal();
            bool real = PlayerPrefs.GetInt(GameBootstrap.RealStoreKey, 0) == 1;
            if (!Application.isEditor && GUILayout.Button(real ? "Về cửa hàng giả (mở lại app)" : "Dùng cửa hàng thật, đơn thử (mở lại app)", _button))
            {
                PlayerPrefs.SetInt(GameBootstrap.RealStoreKey, real ? 0 : 1);
                PlayerPrefs.Save();
                GardenUi.Toast("Tắt hẳn rồi mở lại app để đổi cửa hàng");
            }
#endif
        }

        // ------------------------------------------------------------------ tab Máy

        private bool _askReset;

        /// <summary>Dat 26/12: xóa hết để chơi lại từ đầu như mới cài. Hỏi lại 1 lần vì không lấy lại được.</summary>
        private void DrawReset()
        {
            Section("Chơi lại từ đầu");
            if (!_askReset)
            {
                if (GUILayout.Button("Xóa hết, chơi lại từ đầu", _button)) _askReset = true;
                return;
            }
            GUILayout.Label("Xóa bé, Coin, Ngọc, đá, túi đồ, vườn, tiến độ, album trong game và cài đặt. Không lấy lại được.", _label);
            GUILayout.Label("Giữ lại: bộ não AI đã tải (tải lại rất lâu), ảnh trong thư viện của máy, địa chỉ máy chủ gõ ở dưới.", _small);
            GUILayout.BeginHorizontal();
            Color bg = GUI.backgroundColor;
            GUI.backgroundColor = new Color(1f, 0.45f, 0.4f);
            if (GUILayout.Button("Xóa hết", _button))
            {
                _askReset = false;
                string error = DevReset.EraseAndRestart(OnlineService.LoadAccount(S.Get<ISaveService>()).ServerUrlOverride);
                if (error != null) GardenUi.Toast("Chưa xóa được: " + error);
            }
            GUI.backgroundColor = bg;
            if (GUILayout.Button("Thôi", _button)) _askReset = false;
            GUILayout.EndHorizontal();
        }

        /// <summary>Máy chủ riêng: trạng thái + đổi địa chỉ (vd máy Mac trong nhà http://192.168.1.10:5080), mở lại app mới dùng.</summary>
        private void DrawServer()
        {
            S.TryGet(out OnlineService online);
            S.TryGet(out ServerNetworkManager net);
            Section("Máy chủ");
            if (online == null) GUILayout.Label("Chưa cấu hình · chơi offline", _label);
            else
            {
                string err = online.State != OnlineState.Online && online.LastError != null ? " · " + online.LastError : "";
                GUILayout.Label($"{online.Api.BaseUrl} · {online.State}{err}", _small);
                double offset = S.TryGet(out ServerClock clock) ? clock.OffsetSeconds : 0.0;
                GUILayout.Label($"Tài khoản {online.PlayerId} · {online.Name} · bản lưu {online.Account.SaveRevision} · lệch giờ {offset:0.0} giây", _small);
                if (Features.Pvp && net != null) GUILayout.Label($"PvP: {net.State} · ping {(net.PingMs >= 0 ? net.PingMs + " ms" : "?")}", _small);
            }
            if (_serverUrl == null) _serverUrl = OnlineService.LoadAccount(S.Get<ISaveService>()).ServerUrlOverride ?? "";
            GUILayout.BeginHorizontal();
            _serverUrl = GUILayout.TextField(_serverUrl, _field, GUILayout.Width(240f));
            if (GUILayout.Button("Lưu", _button))
            {
                string url = ServerUrl.Clean(_serverUrl);
                if (online != null) online.SetServerUrlOverride(url);
                else OnlineService.SetServerUrlOverride(S.Get<ISaveService>(), url);
                _serverUrl = url ?? "";
                GardenUi.Toast(url == null ? "Bỏ địa chỉ gõ tay: mở lại app để dùng địa chỉ trong bản build"
                                           : "Đã lưu " + url + ". Tắt hẳn rồi mở lại app để nối");
            }
            GUILayout.EndHorizontal();
            if (online != null && online.State != OnlineState.Online && GUILayout.Button("Nối lại máy chủ", _button)) online.OnResume();
        }

        /// <summary>Hàng xóm của game (GDD G114): bao nhiêu người đang chơi lúc này, gọi sẵn vài chuyện khỏi chờ.</summary>
        private void DrawTown()
        {
            if (!S.TryGet(out SocialService social) || social.Near == null) return;
            Section("Hàng xóm");
            if (_townCount == null || Time.unscaledTime >= _townAt)   // quét cả xóm: 10 giây một lần
            {
                DateTime now = S.Get<ITimeProvider>().UtcNow;
                _townCount = $"{Town.Size} nhà · đang chơi {Town.Playing(now).Count}, ở công viên {Town.Playing(now, TownDoing.Park).Count} · ở Việt Nam là {Town.HourOf(now):0.0} giờ";
                _townAt = Time.unscaledTime + 10f;
            }
            GUILayout.Label(_townCount, _small);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Thêm lời mời", _button)) social.Near.DevArrive();
            if (GUILayout.Button("Nhắn trước", _button) && !social.Near.DevTalk()) GardenUi.Toast("Chưa có hàng xóm nào là bạn");
            if (GUILayout.Button("Rủ đấu", _button) && !social.Near.DevDuel()) GardenUi.Toast("Cần 1 hàng xóm có bé từ Teen, và bạn đang ở vườn");
            GUILayout.EndHorizontal();
            GUILayout.Label("Vườn nhà (G116): " + SceneFlow.YardForDebug(), _small);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Ghé chơi", _button)) GardenUi.Toast(SceneFlow.DevVisitor());
            if (GUILayout.Button("Xin qua", _button)) GardenUi.Toast(SceneFlow.DevKnock());
            if (GUILayout.Button("Lời xin +14 phút", _button)) SceneFlow.DevAgeKnocks();
            GUILayout.EndHorizontal();
        }

        private string _townCount;
        private float _townAt;

        /// <summary>Thông báo nhắc chăm thú: trạng thái + lịch sẽ hẹn nếu ẩn app ngay bây giờ + gửi thử.</summary>
        private void DrawNotifications()
        {
            if (!S.TryGet(out NotificationService notify)) return;
            Section("Thông báo");
            string state = !notify.Supported ? "máy này không hẹn được (Editor)" : notify.Setting == null ? "chưa hỏi" : notify.Enabled ? "bật" : "tắt";
            if (S.TryGet(out PawAI.Online.VisitPush push)) GUILayout.Label("Bạn xin qua chơi (máy chủ gửi): " + push.Status, _small);
            GUILayout.Label(state + " · nếu ẩn app bây giờ sẽ hẹn:", _small);
            TimeSpan offset = DateTime.Now - DateTime.UtcNow;
            if (_planCache == null || Time.unscaledTime >= _planAt)   // mô phỏng 8 ngày tới: tính lại mỗi giây là đủ
            {
                _planCache = notify.Preview();
                _planAt = Time.unscaledTime + 1f;
            }
            System.Collections.Generic.List<PlannedNotification> plan = _planCache;
            for (int i = 0; i < plan.Count && i < 4; i++)
                GUILayout.Label("  " + (plan[i].FireUtc + offset).ToString("dd/MM HH:mm") + " · " + plan[i].Title + " — " + plan[i].Body, _small);
            if (plan.Count == 0) GUILayout.Label("  (không có gì)", _small);
            GUILayout.BeginHorizontal();
            if (notify.Supported && GUILayout.Button("Thử sau 10 giây", _button)) notify.SendTest(10);
            if (notify.Supported && notify.Setting != null && GUILayout.Button("Hỏi lại từ đầu", _button)) notify.ResetAskForDebug();
            GUILayout.EndHorizontal();
        }

        private void DrawModels()
        {
            Section("Model 3D");
            GardenTerrain t = GardenGround.Terrain;
            if (t != null) DrawSceneryModels();
            DrawPropModels();
        }

        private void DrawAvatar()
        {
            Section("Khác");
            PetController pc = SceneFlow.Garden != null ? SceneFlow.Garden.Pet : null;
            string kind = pc == null ? "—"
                : pc.Avatar is SpeciesAvatar sp && sp.Blueprint != null ? $"{sp.Blueprint.Name} · {sp.Blueprint.Bones.Count} xương" : "thú tạm (khối)";
            GUILayout.Label($"Hình: {kind} · {_fps:0} fps · màn hình luôn sáng", _small);
            FrameGuard guard = FrameGuard.Current;
            if (guard != null)   // so bằng mắt + so fps từng nấc độ nét cảnh 3D
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label("Độ nét cảnh: nấc " + guard.Level + (guard.Auto ? " (tự chỉnh)" : " (ép)"), _small, GUILayout.Width(170f));
                if (GUILayout.Button("Tự", _button)) guard.Force(-1);
                if (GUILayout.Button("Nét", _button)) guard.Force(0);
                if (GUILayout.Button("Vừa", _button)) guard.Force(1);
                if (GUILayout.Button("Nhẹ", _button)) guard.Force(2);
                GUILayout.EndHorizontal();
            }
            if (S.Get<PetService>().HasPet && SceneFlow.AtGarden && GUILayout.Button("Màn chọn 4 mèo (thay bé này)", _button))
            {
                GardenUi.Close();
                S.Get<PetService>().OfferLitter();
                SceneFlow.PickStarter();
            }
            if (GUILayout.Button("Thú mới (DNA ngẫu nhiên)", _button)) S.Get<PetService>().CreateNewPet("Bé " + UnityEngine.Random.Range(1, 99));
        }

        /// <summary>Soát model cảnh vật ngoài của lần dựng vườn này: cỡ đo được, số tam giác, lệch gì (Phase 21.6, Docs/GARDEN_SPEC.md).</summary>
        private void DrawSceneryModels()
        {
            var reps = SceneryModels.Reports;
            if (reps.Count == 0)
            {
                GUILayout.Label("Model ngoài: chưa có (đặt FBX vào Resources/Garden/Models/<Tên ô>, xem Docs/GARDEN_SPEC.md)", _small);
                return;
            }
            int bad = 0;
            foreach (SceneryModelReport r in reps)
                if (!r.Ok) bad++;
            GUILayout.Label($"Model ngoài: {reps.Count} file · " + (bad == 0 ? "đều đạt" : bad + " file cần sửa (chi tiết trong Console)"), _small);
            for (int i = 0; i < reps.Count && i < 10; i++)
            {
                SceneryModelReport r = reps[i];
                Vector3 sz = r.Size;
                GUILayout.Label((r.Ok ? "✓ " : "! ") + r.File + $": {sz.x:0.00} × {sz.y:0.00} × {sz.z:0.00} m, {r.Tris:N0} tam giác — " + r.Verdict, _small);
            }
            if (reps.Count > 10) GUILayout.Label($"… và {reps.Count - 10} file nữa (xem Console)", _small);
        }

        /// <summary>Soát model đồ vật ngoài (Resources/Garden/Props): cỡ file → cỡ game đã co về, tam giác, lệch gì, phần chưa tách.</summary>
        private void DrawPropModels()
        {
            var reps = PawAI.Core.Unity.PropModels.Reports;
            if (reps.Count == 0)
            {
                GUILayout.Label("Model đồ vật: chưa có (đặt FBX vào Resources/Garden/Props/<Tên>, xem Docs/MODEL_GEN_PLAN.md)", _small);
                return;
            }
            int bad = 0;
            foreach (PawAI.Core.Unity.PropModelReport r in reps)
                if (!r.Ok) bad++;
            GUILayout.Label($"Model đồ vật: {reps.Count} file · " + (bad == 0 ? "đều đạt" : bad + " file cần sửa (chi tiết trong Console)"), _small);
            for (int i = 0; i < reps.Count && i < 10; i++)
            {
                PawAI.Core.Unity.PropModelReport r = reps[i];
                GUILayout.Label((r.Ok ? "✓ " : "! ") + r.File + $": {r.Tris:N0} tam giác — " + r.Verdict, _small);
            }
            if (reps.Count > 10) GUILayout.Label($"… và {reps.Count - 10} file nữa (xem Console)", _small);
        }

        private static string BathName(BathStyle s)
        {
            switch (s)
            {
                case BathStyle.Dip: return "nhúng chân rồi lên (sợ ướt)";
                case BathStyle.Splash: return "đứng chỗ nông xòe cánh té nước";
                case BathStyle.Swim: return "bơi 1 vòng chỗ sâu, ló đầu";
                case BathStyle.Soak: return "ngâm mình sâu, phun nước lên trời";
                case BathStyle.SwimFar: return "bơi ra xa giữa hồ, ngụp cả người";
                default: return "lội ngập bụng, nhảy té nước";
            }
        }

        private static void SetSpecies(PetData p, int species, int variant)
        {
            p.Dna.Species = species;
            p.Dna.Variant = variant;
            ApplyDna(p);
        }

        /// <summary>DNA vừa đổi (bảng DEV): dựng lại hình + lưu.</summary>
        private static void ApplyDna(PetData p)
        {
            S.Get<EventBus>().Publish(new PetDnaChanged(p));
            S.Get<PetService>().Save();
        }

        private static void Skip(int hours)
        {
            S.Get<DebugTimeProvider>().Advance(TimeSpan.FromHours(hours));
            S.Get<PetService>().Tick();
            LogNeeds("Tua +" + hours + " giờ · ");
        }

        private static void LogNeeds(string prefix)
        {
            PetData p = S.Get<PetService>().Current;
            if (p == null)
            {
                Debug.Log("[PawAI] " + prefix + "thú đã mất, đang chờ trứng nở");
                return;
            }
            PetNeeds n = p.Needs;
            Debug.Log($"[PawAI] {prefix}no {n.Satiety:0} / sạch {n.Hygiene:0} / năng lượng {n.Energy:0} / vui {n.Mood:0}" +
                      (p.IsSleeping ? " · đang ngủ" : ""));
        }

        private void EnsureStyles()
        {
            if (_label != null) return;
            _label = new GUIStyle(GUI.skin.label) { fontSize = 14, wordWrap = true };
            _small = new GUIStyle(GUI.skin.label) { fontSize = 12, wordWrap = true };
            _title = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold };
            _section = new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold };
            _section.normal.textColor = new Color(0.55f, 0.85f, 1f);
            _button = new GUIStyle(GUI.skin.button) { fontSize = 14, fixedHeight = 30f };
            _field = new GUIStyle(GUI.skin.textField) { fontSize = 14, fixedHeight = 30f };
        }
    }
}
#endif
