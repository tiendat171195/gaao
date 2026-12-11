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
    /// Bảng công cụ test — CHỈ có trong Editor / bản Development, bản phát hành không có (vườn thật không có số, không có nút):
    ///  * xem 4 nhu cầu, DNA, việc thú đang làm, biểu cảm, sức khỏe (bỏ bê bao lâu, hồi phục bao nhiêu)
    ///  * tua giờ, đặt nhanh trạng thái (đói / bẩn / buồn ngủ / khỏe / ngủ), chỉnh từng nhu cầu
    ///  * bệnh: Mệt / Ốm / Nguy kịch / Chết ngay, uống thuốc, trứng nở ngay
    ///  * tiến hóa: giai đoạn, dạng đang nghiêng, CareScore, điểm tập, chỉ số, lực chiến; thêm tuổi / điểm tập / chiêu
    ///  * kinh tế: số Coin, lượt quảng cáo còn lại; +/- 100 Coin, trả lại lượt quảng cáo, mở quầy hàng, giả lập hết quảng cáo
    ///  * phụ kiện / trang trí: đang đeo gì, có mấy món; nút có hết đồ (không trừ Coin)
    ///  * thú mới DNA ngẫu nhiên, đổi model Gen 1 / thú tạm, LOD0 / LOD1, shader riêng / URP Lit
    /// Mở / đóng: nút "DEV" góc trên trái, hoặc phím F1. Phím tắt: 1 / 2 / 3 tua +1 / +6 / +24 giờ, N in nhu cầu.
    /// Chỉ GỌI service (logic nằm ở PetService / DebugTimeProvider), không tự sửa luật game.
    /// </summary>
    public sealed class DebugOverlay : MonoBehaviour
    {
        private static readonly NeedType[] Needs = { NeedType.Satiety, NeedType.Hygiene, NeedType.Energy, NeedType.Mood };
        private static readonly string[] NeedNames = { "No", "Sạch", "Năng lượng", "Vui" };

        private bool _open;
        private float _scale = 1f;
        private Rect _toggleRect, _panelRect;
        private Vector2 _scroll;
        private GUIStyle _label, _small, _button, _title, _field;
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

        /// <summary>Chạm rơi vào nút DEV / bảng đang mở thì vườn bỏ qua (tọa độ Input: gốc dưới trái).</summary>
        private bool BlocksPointer(Vector2 screen)
        {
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
            _toggleRect = new Rect(8f, 8f, 64f, 32f);
            if (GUI.Button(_toggleRect, _open ? "x DEV" : "DEV", _button)) _open = !_open;
            if (!_open) return;

            _panelRect = new Rect(8f, 46f, Mathf.Min(380f, vw - 16f), Mathf.Min(640f, vh - 56f));
            GUI.Box(_panelRect, GUIContent.none);
            GUILayout.BeginArea(new Rect(_panelRect.x + 8f, _panelRect.y + 6f, _panelRect.width - 16f, _panelRect.height - 12f));
            _scroll = GUILayout.BeginScrollView(_scroll);
            GUILayout.Label("PawAI · công cụ test (bản dev)", _title);
            if (S.Get<PetService>().HasPet)
            {
                DrawPet();
                DrawNeeds();
                DrawQuickStates();
                DrawHealth();
                DrawEvolution();
                DrawBond();
                DrawLife();
                DrawBrain();
            }
            else DrawEgg();
            DrawEconomy();
            DrawServer();
            DrawNotifications();
            DrawTime();
            DrawAvatar();
            DrawSpecies();
            DrawGarden3D();
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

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
            for (int i = 0; i < Needs.Length; i++)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label($"{NeedNames[i]}: {n.Get(Needs[i]):0}", _label, GUILayout.Width(150f));
                if (GUILayout.Button("-25", _button)) pets.SetNeedForDebug(Needs[i], n.Get(Needs[i]) - 25f);
                if (GUILayout.Button("+25", _button)) pets.SetNeedForDebug(Needs[i], n.Get(Needs[i]) + 25f);
                GUILayout.EndHorizontal();
            }
            CarePerks k = pets.Perks;   // tác dụng của đồ đã mua (Phase 8.4)
            if (k.Any)
                GUILayout.Label($"Đồ đã mua: hao chậm no {k.SatietyCut:P0} · sạch {k.HygieneCut:P0} · năng lượng {k.EnergyCut:P0} · " +
                                $"vui {k.MoodCut:P0} · ngủ hồi nhanh {k.SleepBoost:P0}", _small);
        }

        private void DrawQuickStates()
        {
            var pets = S.Get<PetService>();
            GUILayout.Space(4f);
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
        }

        private void DrawHealth()
        {
            var pets = S.Get<PetService>();
            var health = S.Get<HealthService>();
            HealthConfig c = pets.Config.Health;
            GUILayout.Space(4f);
            string rec = health.IsRecovering ? $" · hồi phục {health.RecoveryProgress01 * 100f:0}%" : "";
            GUILayout.Label($"Sức khỏe: {health.Stage} · bỏ bê {health.NeglectHours:0.#} giờ · chăm kỹ {health.CarefulMarksDone}/3{rec}", _label);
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

        private void DrawEvolution()
        {
            var pets = S.Get<PetService>();
            var evo = S.Get<EvolutionService>();
            var time = S.Get<ITimeProvider>();
            EvolutionConfig c = pets.Config.Evolution;
            double age = pets.Current.AgeDays(time.UtcNow);
            GUILayout.Space(4f);
            string form = evo.Form != AdultForm.None ? "dạng " + evo.Form : "đang nghiêng " + evo.LeaningForm;
            GUILayout.Label($"Tiến hóa: {evo.Stage} · {age:0.0} ngày · {evo.GrowthHours:0.0} giờ lớn (còn {evo.HoursToNext:0.0}, thưởng hôm nay còn {evo.BonusHoursLeftToday:0.0})" +
                            (evo.IsEvolutionPending ? " · ĐANG CHỜ CHẠM KÉN" : "") + $" · {form} · CareScore {evo.CareScore:0} · chiêu {evo.LearnedSkills}/4" +
                            (evo.CanUltimate ? " · đủ điều kiện Ultimate" : ""), _label);
            GUILayout.Label("Điểm tập: " + evo.Training, _small);
            GUILayout.Label(evo.Stats.ToString(), _small);
            BattleKit kit = BattleSession.KitOf(evo);   // bộ chiêu PvP theo hệ (Phase 11): V / đỡ / Z mở dần theo giai đoạn
            GUILayout.Label("Chiêu " + ElementSkills.ElementName(kit.Element) + (BattleSession.DebugElement.HasValue ? " (ép)" : "") +
                            ": V " + FormSkills.SpecialLabel(kit) + " · đỡ " + FormSkills.GuardLabel(kit) + " · Z " + FormSkills.UltimateLabel(kit), _small);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("+1 ngày tuổi", _button)) pets.AgeForDebug(1);
            if (GUILayout.Button("+24 giờ lớn", _button)) evo.AddGrowthHoursForDebug(24);
            if (GUILayout.Button("Lên giai đoạn", _button))   // Phase 23: đủ giờ lớn rồi chạm kén luôn
            {
                if (!evo.IsEvolutionPending && evo.HoursToNext > 0) evo.AddGrowthHoursForDebug(evo.HoursToNext + 0.01);
                evo.Evolve();
            }
            if (GUILayout.Button("Thuộc 1 chiêu", _button)) evo.LearnSkill();
            if (GUILayout.Button("Đổi hệ chiêu", _button))   // thử hiệu ứng từng hệ: theo dáng thật → Lửa → Nước → Ánh Sáng → Thép → Bóng Tối
            {
                BattleElement? d = BattleSession.DebugElement;
                BattleSession.DebugElement = d == null ? BattleElement.Fire : d == BattleElement.Shadow ? (BattleElement?)null : d.Value + 1;
            }
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();   // vào sân tập nhanh (giống chạm hình nộm)
            if (GUILayout.Button("Huấn luyện", _button)) SceneFlow.EnterBattle(PawAI.Battle.BattleMode.Training, PawAI.Battle.BotLevel.Easy);
            if (GUILayout.Button("Đấu Bot Thường", _button)) SceneFlow.EnterBattle(PawAI.Battle.BattleMode.BotFight, PawAI.Battle.BotLevel.Normal);
            GUILayout.EndHorizontal();
            if (S.TryGet(out PawAI.Battle.AdventureService adv))   // Thám hiểm (Phase 7.2)
            {
                GUILayout.Label($"Thám hiểm: ★ {adv.TotalStars}/{adv.MaxStars} · màn kế {(adv.NextStage >= 0 ? adv.Stages[adv.NextStage].Code : "-")}", _small);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Bản đồ", _button)) SceneFlow.OpenAdventure();
                if (GUILayout.Button("Mở hết (1 sao)", _button)) adv.SetAllForDebug(1);
                if (GUILayout.Button("Xóa tiến độ", _button)) adv.SetAllForDebug(0);
                GUILayout.EndHorizontal();
            }
            if (S.TryGet(out DailyService daily))   // việc mỗi ngày (Phase 7.3)
            {
                var sb = new System.Text.StringBuilder();
                foreach (QuestState q in daily.Quests) sb.Append(q.Kind).Append(' ').Append(q.Progress).Append('/').Append(q.Target).Append(q.Claimed ? "✓ " : " ");
                GUILayout.Label($"Ngày {daily.Today} · chuỗi {daily.Streak} (quà ngày {daily.GiftDay}{(daily.GiftReady ? ", chưa nhận" : "")}) · kho báu còn {daily.DigsLeft}", _small);
                GUILayout.Label("Nhiệm vụ: " + sb, _small);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Sang ngày mới", _button)) daily.StartNewDayForDebug();
                if (GUILayout.Button("Xong hết nhiệm vụ", _button)) daily.CompleteAllForDebug();
                GUILayout.EndHorizontal();
            }
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("+10 Sức", _button)) evo.Training.Add(TrainingAxis.Strength, 10f);
            if (GUILayout.Button("+10 Tốc", _button)) evo.Training.Add(TrainingAxis.Speed, 10f);
            if (GUILayout.Button("+10 Chăm", _button)) evo.Training.Add(TrainingAxis.Care, 10f);
            if (GUILayout.Button("+10 Tối", _button)) evo.Training.Add(TrainingAxis.Shadow, 10f);
            GUILayout.EndHorizontal();
        }

        /// <summary>Tình thân, trò, sổ kỷ niệm, đi dạo (Phase 12).</summary>
        private void DrawBond()
        {
            if (!S.TryGet(out BondService bond)) return;
            GUILayout.Space(4f);
            GUILayout.Label($"Tình thân: {bond.Title} (cấp {bond.Level}) · {bond.Points:0}/{bond.NextAt:0} · hôm nay {bond.TodayPoints:0}/{bond.DailyCap:0}" +
                            (bond.GreetingPending ? " · chờ chào" : "") + (bond.GiftReady ? " · có quà" : ""), _label);
            GUILayout.Label($"Món khoái: {CropNames.Of(bond.FavoriteFruit)}{(bond.FruitKnown ? "" : " (chưa lộ)")} · " +
                            $"{ToyNames.Of(bond.FavoriteToy)}{(bond.ToyKnown ? "" : " (chưa lộ)")}", _small);
            TrickService tricks = S.TryGet(out TrickService t) ? t : null;
            MemoryService mem = S.TryGet(out MemoryService m) ? m : null;
            PawAI.Battle.WalkService walks = S.TryGet(out PawAI.Battle.WalkService w) ? w : null;
            GUILayout.Label((tricks != null ? $"Trò {tricks.LearnedCount}/6 (dạy còn {tricks.LessonsLeftToday} lượt)" : "") +
                            (mem != null ? $" · kỷ niệm {mem.Count}" : "") +
                            (walks != null ? $" · đi dạo còn {walks.WalksLeftToday} lượt · hoa {walks.SpeciesFound}/{WalkPlaces.FlowerCount}" +
                                             $" · điểm mốc {walks.LandmarksTotal}/{WalkPlaces.Count * PawAI.Battle.WalkLandmarks.PerPlace}" : ""), _small);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("+30 thân", _button)) bond.AddForDebug(30f);
            if (GUILayout.Button("Lên cấp thân", _button) && !bond.IsMaxLevel) bond.AddForDebug(bond.NextAt - bond.Points);
            if (GUILayout.Button("Ngày mới (thân)", _button)) bond.NewDayForDebug();
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (tricks != null && GUILayout.Button("Thuộc hết trò", _button)) tricks.LearnAllForDebug();
            if (GUILayout.Button("Sổ tay bé", _button)) SceneFlow.OpenPetBook();
            if (GUILayout.Button("Sổ chiêu", _button)) SceneFlow.OpenSkillBook();
            if (walks != null && GUILayout.Button("Đi dạo", _button)) SceneFlow.OpenWalks();
            GUILayout.EndHorizontal();
        }

        /// <summary>Đời sống của bé (Phase 13): mong muốn, bé nói, nhật ký, thời tiết, bếp.</summary>
        /// <summary>Bộ não của bé (Phase 14): tính nết, bộ não AI trên máy, cách đánh đã học, nút thử.</summary>
        private void DrawBrain()
        {
            if (!S.TryGet(out BrainService brain) || brain.Data == null) return;
            BrainData b = brain.Data;
            MindHost mind = S.TryGet(out MindHost mh) ? mh : null;
            GUILayout.Space(4f);
            var traits = new System.Text.StringBuilder("Tính nết:");
            for (int i = 0; i < BrainRules.TraitCount && i < b.Traits.Count; i++)
                traits.Append(' ').Append(BrainRules.TraitName((TraitKind)i)).Append(' ').Append(b.Traits[i].ToString("0.00"));
            GUILayout.Label(traits.ToString(), _small);
            GUILayout.Label("AI trên máy: " + (mind != null ? mind.Status() : "không có") + $" · còn {brain.CallsLeft}/{brain.Config.CallsPerDay} lượt · tổng {b.MindCallsTotal}" +
                            (brain.Thinking ? " · đang nghĩ" : "") + (brain.LastError != null ? " · lỗi gần nhất: " + brain.LastError : ""), _small);
            CombatMemory m = b.Combat;
            GUILayout.Label($"Học đánh: {m.Samples} nước · phản xạ {m.React:0.00}s · vuốt {m.Quality:0.00} · đỡ sát {m.ParryAim:0.00} · chờ {m.Gap:0.00}s · " +
                            $"{m.Fights} trận ({m.Wins} thắng) · tự đánh {m.AutoFights} ({m.AutoWins} thắng)", _small);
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
            if (mind != null && GUILayout.Button("Bộ não AI", _button)) SceneFlow.OpenMind();
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Tính nết mới", _button))   // thử bé tính khác: rút ngẫu nhiên lại 7 tính nết
                for (int i = 0; i < b.Traits.Count; i++) b.Traits[i] = UnityEngine.Random.Range(0.1f, 0.9f);
            if (GUILayout.Button("Quên cách đánh", _button))
            {
                b.Combat = new CombatMemory();
                BrainRules.Fix(b);
            }
            if (GUILayout.Button("Đấu Bot (tự đánh)", _button)) SceneFlow.EnterBattle(PawAI.Battle.BattleMode.BotFight, PawAI.Battle.BotLevel.Normal);
            GUILayout.EndHorizontal();
            if (S.TryGet(out PhotoMoments photos))   // ảnh của bé (Phase 15.4)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label($"Ảnh của bé: {PhotoStore.Count(S.Get<PetService>().Current?.Id)} · chờ chụp {photos.Count}", _small);
                if (GUILayout.Button("Chụp ảnh bé", _button)) photos.AddForDebug();   // bé thức + rảnh thì chụp sau vài giây
                GUILayout.EndHorizontal();
            }
        }

        private void DrawLife()
        {
            WishService wishes = S.TryGet(out WishService ws) ? ws : null;
            WeatherService weather = S.TryGet(out WeatherService we) ? we : null;
            DiaryService diary = S.TryGet(out DiaryService di) ? di : null;
            KitchenService kitchen = S.TryGet(out KitchenService ki) ? ki : null;
            if (wishes == null && weather == null && diary == null && kitchen == null) return;
            GUILayout.Space(4f);
            WishState w = wishes?.Current;
            GUILayout.Label("Mong muốn: " + (w != null ? WishService.Text(w) + $" (còn {wishes.SecondsLeft / 60.0:0.0} phút)" : "không") +
                            (wishes != null ? $" · hôm nay {wishes.MadeToday} · đã hiểu ý {wishes.DoneTotal}" : ""), _label);
            if (weather != null)
            {
                WeatherNow now = weather.Now;
                GUILayout.Label($"Trời: {weather.Forecast}{(now.Raining ? " · đang mưa" : "")}{(now.Rainbow ? " · cầu vồng" : "")} · " +
                                $"mây {now.Cloud01:0.00} · đất ướt {weather.WetnessNow:0.00}{(weather.ForcedForDebug.HasValue ? " (ép)" : "")}", _small);
            }
            GUILayout.Label((kitchen != null ? $"Bếp: sổ công thức {kitchen.KnownCount}/{DishBook.Count} · hộp món {kitchen.BoxTotal} phần" : "") +
                            (diary != null ? $" · nhật ký {diary.Entries.Count} trang{(diary.HasUnread ? " (có trang mới)" : "")}" : ""), _small);
            GUILayout.BeginHorizontal();
            if (wishes != null && GUILayout.Button("Bé muốn...", _button) && wishes.WishNowForDebug() == null)
                GardenUi.Toast("Chưa có điều gì bé làm được ngay");
            if (GUILayout.Button("Bé nói", _button)) SceneFlow.Garden?.Life?.Say(ChatterCue.Idle, 1f, 0f, true);
            if (diary != null && GUILayout.Button("Viết nhật ký", _button)) diary.WriteNowForDebug();
            GUILayout.EndHorizontal();
            if (weather != null)
            {
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Trời thật", _button)) Force(weather, null, false);
                if (GUILayout.Button("Nắng", _button)) Force(weather, WeatherKind.Sunny, false);
                if (GUILayout.Button("Cầu vồng", _button)) Force(weather, WeatherKind.Sunny, true);
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Mây", _button)) Force(weather, WeatherKind.Cloudy, false);
                if (GUILayout.Button("Mưa phùn", _button)) Force(weather, WeatherKind.Drizzle, false);
                if (GUILayout.Button("Mưa rào", _button)) Force(weather, WeatherKind.Showers, false);
                GUILayout.EndHorizontal();
            }
            if (kitchen == null) return;
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("+1 mỗi món", _button)) kitchen.AddDishesForDebug(1);
            if (S.TryGet(out FarmService farm) && GUILayout.Button("+3 mỗi quả", _button)) farm.AddFruitForDebug(3);
            GUILayout.EndHorizontal();
        }

        private static void Force(WeatherService weather, WeatherKind? kind, bool rainbow)
        {
            weather.ForcedForDebug = kind;
            weather.RainbowForDebug = rainbow;
            weather.Update();   // vườn thấy trời đổi ngay (bé phản ứng, mưa tưới vườn rau)
        }

        private void DrawEconomy()
        {
            if (!S.TryGet(out EconomyService eco)) return;
            GUILayout.Space(4f);
            WalletData w = S.Get<PetService>().Wallet;
            string total = w != null ? $" · đã nhận {w.Earned} / đã tiêu {w.Spent}" : "";
            GUILayout.Label($"Coin: {eco.Coins} · quảng cáo còn {eco.AdsLeftToday}/{eco.MaxAdsPerDay} lượt hôm nay{total}", _label);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("+100 Coin", _button)) eco.Add(100, "công cụ test");
            if (GUILayout.Button("-100 Coin", _button)) eco.TrySpend(Mathf.Min(100, eco.Coins), "công cụ test");
            if (GUILayout.Button("Trả lượt QC", _button)) eco.ResetAdsForDebug();
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Mở quầy hàng", _button)) SceneFlow.OpenShop();
            if (GUILayout.Button("Đấu trường", _button)) SceneFlow.OpenArena();
            if (eco.Ads is MockAdService mock && GUILayout.Button(mock.NoFill ? "QC: có lại" : "QC: hết hàng", _button))
                mock.NoFill = !mock.NoFill;
            GUILayout.EndHorizontal();
            if (!S.TryGet(out CosmeticsService cos)) return;
            CosmeticsData c = S.Get<PetService>().Cosmetics;
            if (c == null) return;
            GUILayout.Label($"Phụ kiện: đang đeo {cos.Equipped} · có {c.Accessories.Count}/{CosmeticsService.Accessories.Length} · " +
                            $"trang trí {c.Decor.Count}/{CosmeticsService.Decorations.Length}", _label);
            if (S.TryGet(out RankService rank))
            {
                GUILayout.Label($"Rank: {rank.Tier} · Elo {rank.Elo} · mùa {rank.Season}", _label);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Thắng PvP giả", _button)) rank.ApplyMatch(rank.Elo, PawAI.Battle.BattleOutcome.Win0);
                if (GUILayout.Button("Thua PvP giả", _button)) rank.ApplyMatch(rank.Elo, PawAI.Battle.BattleOutcome.Win1);
                GUILayout.EndHorizontal();
            }
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Có hết đồ (test)", _button)) cos.GrantAllForDebug();
            if (GUILayout.Button("Đổi phụ kiện", _button))   // lần lượt: không đeo -> Nơ -> Mũ -> Khăn -> Vương miện -> không đeo
            {
                AccessoryKind next = (AccessoryKind)(((int)cos.Equipped + 1) % (CosmeticsService.Accessories.Length + 1));
                if (cos.Equip(next) == CosmeticRefusal.NotOwned) cos.Equip(AccessoryKind.None);
            }
            GUILayout.EndHorizontal();
        }

        /// <summary>Máy chủ riêng: trạng thái + đổi địa chỉ (vd máy Mac trong nhà http://192.168.1.10:5080), mở lại app mới dùng.</summary>
        private void DrawServer()
        {
            S.TryGet(out OnlineService online);
            S.TryGet(out ServerNetworkManager net);
            if (online == null) GUILayout.Label("Máy chủ: chưa cấu hình · offline, PvP với người chơi ảo trên máy", _label);
            else
            {
                string err = online.State != OnlineState.Online && online.LastError != null ? " · " + online.LastError : "";
                GUILayout.Label($"Máy chủ: {online.Api.BaseUrl} · {online.State}{err}", _small);
                double offset = S.TryGet(out ServerClock clock) ? clock.OffsetSeconds : 0.0;
                GUILayout.Label($"Tài khoản {online.PlayerId} · {online.Name} · bản lưu {online.Account.SaveRevision} · lệch giờ {offset:0.0} giây", _small);
                if (net != null) GUILayout.Label($"PvP: {net.State} · ping {(net.PingMs >= 0 ? net.PingMs + " ms" : "?")}", _small);
            }
            if (_serverUrl == null) _serverUrl = OnlineService.LoadAccount(S.Get<ISaveService>()).ServerUrlOverride ?? "";
            GUILayout.BeginHorizontal();
            _serverUrl = GUILayout.TextField(_serverUrl, _field, GUILayout.Width(220f));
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

        /// <summary>Thông báo nhắc chăm thú: trạng thái + lịch sẽ hẹn nếu ẩn app ngay bây giờ + gửi thử.</summary>
        private void DrawNotifications()
        {
            if (!S.TryGet(out NotificationService notify)) return;
            string state = !notify.Supported ? "máy này không hẹn được (Editor)" : notify.Setting == null ? "chưa hỏi" : notify.Enabled ? "bật" : "tắt";
            GUILayout.Label("Thông báo: " + state + " · nếu ẩn app bây giờ sẽ hẹn:", _label);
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
            if (notify.Supported && GUILayout.Button("Thử sau 10 giây (ẩn app đi)", _button)) notify.SendTest(10);
            if (notify.Supported && notify.Setting != null && GUILayout.Button("Hỏi lại từ đầu", _button)) notify.ResetAskForDebug();
            GUILayout.EndHorizontal();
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

        private void DrawTime()
        {
            var dbg = S.Get<DebugTimeProvider>();
            GUILayout.Space(4f);
            GUILayout.Label($"Đồng hồ game lệch: +{dbg.Offset.TotalHours:0.#} giờ", _label);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("+1 giờ", _button)) Skip(1);
            if (GUILayout.Button("+6 giờ", _button)) Skip(6);
            if (GUILayout.Button("+24 giờ", _button)) Skip(24);
            GUILayout.EndHorizontal();
            if (!S.TryGet(out DayCycle day)) return;   // ngày / đêm (Phase 10.1): ép giờ trong vườn để xem nhanh
            float h = day.Hour;
            GUILayout.Label($"Giờ vườn: {(int)h:00}:{(int)((h - (int)h) * 60f):00} · {day.Phase} · tối {day.Night:0.00}" +
                            (day.IsBedtime ? " · giờ đi ngủ" : "") + (day.DebugHour.HasValue ? " (ép giờ)" : "") +
                            (day.Enabled ? "" : " · đang tắt ở hòm thư"), _label);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Giờ thật", _button)) day.DebugHour = null;
            foreach (float hour in new[] { 6f, 12f, 17.75f, 19f, 22f })
                if (GUILayout.Button(hour.ToString("0.##") + "h", _button)) day.DebugHour = hour;
            GUILayout.EndHorizontal();
            if (!S.TryGet(out FarmService farm)) return;   // vườn rau (Phase 10.2)
            var sb = new System.Text.StringBuilder("Vườn rau:");
            for (int i = 0; i < farm.PlotCount; i++)
            {
                PlotState p = farm.Plot(i);
                sb.Append(" [" + (i + 1) + "] " + (p == null || !p.Planted ? "trống"
                          : farm.Def(p.Crop).Name + " " + (farm.Progress01(i) * 100f).ToString("0") + "%" + (farm.IsWet(i) ? " ướt" : "")));
            }
            sb.Append(" · hạt " + farm.SeedTotal + " · giỏ " + farm.BasketTotal);
            GUILayout.Label(sb.ToString(), _label);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Chín hết", _button)) farm.RipenAllForDebug();
            if (GUILayout.Button("+5 hạt mỗi loại", _button)) farm.AddSeedsForDebug(5);
            GUILayout.EndHorizontal();
        }

        private void DrawAvatar()
        {
            PetController pc = SceneFlow.Garden != null ? SceneFlow.Garden.Pet : null;
            var pets = S.Get<PetService>();
            GUILayout.Space(4f);
            string kind = pc == null ? "—" : pc.Avatar is Gen1PetAvatar g
                ? $"Gen 1 · {(Gen1PetAvatar.LowDetail ? "LOD1" : "LOD0")} · {g.BodyVertexCount} đỉnh · " +
                  (Gen1PetAvatar.SimpleShaders ? "URP Lit" : "shader riêng")
                : pc.Avatar is SpeciesAvatar sp && sp.Blueprint != null
                    ? $"loài · {sp.Blueprint.Name} · {sp.Blueprint.Bones.Count} xương · {sp.Blueprint.Parts.Count} bộ phận"
                    : "thú tạm (khối)";
            GUILayout.Label($"Hình: {kind} · {_fps:0} fps", _small);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Thú mới", _button)) pets.CreateNewPet("Bé " + UnityEngine.Random.Range(1, 99));
            if (GUILayout.Button(PetController.UsePlaceholder ? "Dùng Gen 1" : "Dùng thú tạm", _button))
            {
                PetController.UsePlaceholder = !PetController.UsePlaceholder;
                Rebuild(pc, pets);
            }
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(Gen1PetAvatar.LowDetail ? "Đổi LOD0" : "Đổi LOD1", _button))
            {
                Gen1PetAvatar.LowDetail = !Gen1PetAvatar.LowDetail;
                Rebuild(pc, pets);
            }
            if (GUILayout.Button(Gen1PetAvatar.SimpleShaders ? "Shader riêng" : "URP Lit", _button))
            {
                Gen1PetAvatar.SimpleShaders = !Gen1PetAvatar.SimpleShaders;
                Rebuild(pc, pets);
            }
            GUILayout.EndHorizontal();
        }

        // ------------------------------------------------------------------ Phase 19: loài thú

        private int _idleTry, _attackTry;
        private bool _guardTry;

        /// <summary>Đổi loài / biến thể của bé (chỉ bản dev), chọn nhanh 5 bộ test, thử tập tính / đòn tay chân / thế thủ theo loài.</summary>
        private void DrawSpecies()
        {
            var pets = S.Get<PetService>();
            if (!pets.HasPet) return;
            PetData p = pets.Current;
            SpeciesDef def = SpeciesCatalog.Of(p.Dna);
            SpeciesVariant v = SpeciesCatalog.VariantOf(p.Dna);
            GUILayout.Space(4f);
            GUILayout.Label($"Loài: {def.Name} · {v?.Name} ({SpeciesCatalog.RarityName(SpeciesCatalog.RarityOf(p.Dna))}) · {def.Move}", _label);
            GUILayout.Label(PawAI.Battle.SpeciesSkills.StyleLine(BattleSession.KitOf(S.Get<EvolutionService>())), _small);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("◀ Loài", _button)) SetSpecies(p, ((int)def.Id + SpeciesCatalog.All.Length - 1) % SpeciesCatalog.All.Length, 0);
            if (GUILayout.Button("Loài ▶", _button)) SetSpecies(p, ((int)def.Id + 1) % SpeciesCatalog.All.Length, 0);
            if (GUILayout.Button("◀ Biến thể", _button)) SetSpecies(p, (int)def.Id, (p.Dna.Variant + def.Variants.Length - 1) % def.Variants.Length);
            if (GUILayout.Button("Biến thể ▶", _button)) SetSpecies(p, (int)def.Id, (p.Dna.Variant + 1) % def.Variants.Length);
            GUILayout.EndHorizontal();
            GUILayout.Label("5 bộ thú test:", _small);
            GUILayout.BeginHorizontal();
            for (int i = 0; i < SpeciesTestSets.All.Length; i++)
            {
                if (i == 3)
                {
                    GUILayout.EndHorizontal();
                    GUILayout.BeginHorizontal();
                }
                SpeciesTestSets.Set set = SpeciesTestSets.All[i];
                if (GUILayout.Button(set.Name, _button))
                {
                    p.Dna = SpeciesTestSets.Dna(set);
                    ApplyDna(p);
                }
            }
            GUILayout.EndHorizontal();
            PetController pc = SceneFlow.Garden != null ? SceneFlow.Garden.Pet : null;
            var sa = pc != null ? pc.Avatar as SpeciesAvatar : null;
            GUILayout.BeginHorizontal();
            if (sa != null && GUILayout.Button("Tập tính", _button) && def.Idles.Length > 0) sa.PlayIdle(def.Idles[_idleTry++ % def.Idles.Length]);
            if (sa != null && GUILayout.Button("Đòn tay chân", _button))
            {
                int[] moves = { 0, 1, 4, 2, 3 };   // nhanh, mạnh, bổ xuống, chiêu hệ, Tuyệt chiêu
                sa.PlayAttack(SpeciesAvatar.MotionOf(def, moves[_attackTry++ % moves.Length]), 0.45f, 0.25f);
            }
            if (sa != null && GUILayout.Button(_guardTry ? "Thôi thủ" : "Thế thủ", _button))
            {
                _guardTry = !_guardTry;
                sa.SetGuard(_guardTry ? 1f : 0f);
            }
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(PetAvatarFactory.CatFromBlueprint ? "Mèo: model Gen 1" : "Mèo: dựng bản vẽ", _button))
            {
                PetAvatarFactory.CatFromBlueprint = !PetAvatarFactory.CatFromBlueprint;
                Rebuild(pc, pets);
            }
            if (GUILayout.Button(SpeciesAvatar.UseExternalModels ? "Tắt model ngoài" : "Bật model ngoài", _button))
            {
                SpeciesAvatar.UseExternalModels = !SpeciesAvatar.UseExternalModels;
                Rebuild(pc, pets);
            }
            if (GUILayout.Button(SpeciesAvatar.UseSculpt ? "Thân da liền: BẬT" : "Thân da liền: TẮT", _button))   // Phase 20: so với model ghép khối
            {
                SpeciesAvatar.UseSculpt = !SpeciesAvatar.UseSculpt;
                Rebuild(pc, pets);
            }
            GUILayout.EndHorizontal();

            // Phase 20.5: tập tính vườn theo loài + khoe kỹ năng (bé đang rảnh trong vườn)
            GardenHabits habits = SceneFlow.Garden != null ? SceneFlow.Garden.Habits : null;
            if (habits == null || pc == null) return;
            HabitKind[] kinds = HabitService.HabitsOf(def.Id);
            GUILayout.Label($"Tập tính vườn: {string.Join(", ", kinds)} · vừa làm: {S.Get<HabitService>()?.Last}" +
                            (sa?.Motion != null ? " · chuyển động riêng: " + sa.Motion.GetType().Name : ""), _small);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Làm tập tính", _button))
            {
                HabitKind k = kinds[_habitTry++ % kinds.Length];
                if (!habits.Force(k)) GardenUi.Toast("Bé chưa làm được (đang ngủ / bận)");
            }
            if (GUILayout.Button("Khoe kỹ năng", _button) && !habits.Force(HabitKind.SkillShow)) GardenUi.Toast("Bé chưa có kỹ năng để khoe (cần hệ + lên Child)");
            if (GUILayout.Button("Tập tính ngay", _button)) S.Get<HabitService>()?.ClearCooldowns();
            GUILayout.EndHorizontal();
        }

        private static int _habitTry;

        /// <summary>
        /// Phase 21: vườn 3D (địa hình, hồ sâu, model ngoài cho cảnh vật) + tắm hồ thật theo loài.
        /// Công tắc vườn lưu lại, mở app lần sau mới dựng lại vườn (vườn chỉ dựng 1 lần lúc vào game).
        /// </summary>
        private void DrawGarden3D()
        {
            GUILayout.Label("Vườn 3D + tắm hồ", _title);
            GardenScene g = SceneFlow.Garden;
            GardenTerrain t = GardenGround.Terrain;
            GUILayout.Label(t != null
                ? $"Địa hình 3D: hồ sâu {t.Pond.MaxDepth:0.0} m, mặt nước {t.WaterLevel:0.00} m, sân sau cao {GardenTerrain.TerraceHeight:0.0} m"
                : "Đang dùng vườn khối cũ (mặt đất phẳng, tắm tại chỗ)", _small);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(SceneryModels.Enabled ? "Model ngoài cảnh: BẬT" : "Model ngoài cảnh: TẮT", _button))
            {
                SceneryModels.Enabled = !SceneryModels.Enabled;
                SceneryModels.ClearCache();
                GardenDevPrefs.Save();
                GardenUi.Toast("Đã lưu · đóng hẳn app (hoặc dừng Play) rồi mở lại để dựng lại vườn", 3f);
            }
            if (GUILayout.Button(GardenBuilder.Legacy ? "Vườn khối cũ: BẬT" : "Vườn khối cũ: TẮT", _button))
            {
                GardenBuilder.Legacy = !GardenBuilder.Legacy;
                GardenDevPrefs.Save();
                GardenUi.Toast("Đã lưu · đóng hẳn app (hoặc dừng Play) rồi mở lại để dựng lại vườn", 3f);
            }
            GUILayout.EndHorizontal();
            // Phase 1 gác 5 tính năng (Features): bật lại để test đi dạo / PvP / dạy trò / bếp / quầy hàng, lần mở app sau
            if (GUILayout.Button(GardenDevPrefs.DeferredFeatures ? "Tính năng gác lại: BẬT (" + PawAI.Core.Features.DeferredOn + "/8 đang chạy)"
                                                                 : "Tính năng gác lại: TẮT (" + PawAI.Core.Features.DeferredOn + "/8 đang chạy)", _button))
            {
                GardenDevPrefs.DeferredFeatures = !GardenDevPrefs.DeferredFeatures;
                GardenDevPrefs.Save();
                GardenUi.Toast("Đã lưu · đóng hẳn app (hoặc dừng Play) rồi mở lại để bật/tắt đi dạo, PvP, dạy trò, bếp, quầy hàng, mua hạt, sổ tay, mẹo", 3.5f);
            }
            if (t != null) DrawSceneryModels();
            DrawPropModels();

            PetController pc = g != null ? g.Pet : null;
            var pets = S.Get<PetService>();
            if (pc == null || pc.Bath == null || !pets.HasPet) return;
            PondBathView bath = pc.Bath;
            PetData p = pets.Current;
            var species = (Species)p.Dna.Species;
            GUILayout.Label($"Kiểu tắm của {SpeciesCatalog.Get(species).Name}: {BathName(BathRules.StyleOf(species))}" +
                            $" · lông ướt {bath.Wet * 100f:0}% (tới {bath.WetLine:0.00} m)" + (bath.Controls ? " · đang ở dưới hồ" : ""), _small);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Ra hồ tắm", _button) && !pc.GoToZone(ZoneType.Pond)) GardenUi.Toast("Bé đang ngủ · gọi bé dậy trước");
            if (GUILayout.Button("Loài tiếp + tắm", _button))   // thử lần lượt 12 kiểu tắm theo loài
            {
                SetSpecies(p, ((int)species + 1) % SpeciesCatalog.All.Length, 0);
                if (SceneFlow.Garden?.Pet != null && !SceneFlow.Garden.Pet.GoToZone(ZoneType.Pond)) GardenUi.Toast("Bé đang ngủ · gọi bé dậy trước");
            }
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Ướt sũng", _button)) bath.WetForDebug(0.45f);
            if (GUILayout.Button("Lau khô", _button)) bath.TowelDry();
            GUILayout.EndHorizontal();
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

        private static void Rebuild(PetController pc, PetService pets)
        {
            if (pc != null && pets.HasPet) pc.RebuildAvatar(pets.Current.Dna);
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
            _button = new GUIStyle(GUI.skin.button) { fontSize = 14, fixedHeight = 30f };
            _field = new GUIStyle(GUI.skin.textField) { fontSize = 14, fixedHeight = 30f };
        }
    }
}
#endif
