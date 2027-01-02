using System;
using System.Collections.Generic;
using System.Globalization;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Core.Unity;
using PawAI.Garden;
using PawAI.Garden.View;
using PawAI.Online;
using PawAI.Pet;
using PawAI.Walk.View;
using UnityEngine;

namespace PawAI.App
{
    /// <summary>
    /// Công viên (GDD G108): biển gỗ ▸ Ra ngoài ▸ Công viên. Có máy chủ thì gặp người chơi khác đang online dắt bé tới; không có thì chơi với bé hàng xóm của game.
    /// Luật chung ở ParkPlan / ParkHall, hình ở ParkStage; ở đây chỉ nối vào, ra và trả thưởng.
    /// </summary>
    public static partial class SceneFlow
    {
        private const string ParkMoodKey = "PawAI.Park.Mood";
        private static ParkStage _park;

        /// <summary>Đang dắt bé ở công viên.</summary>
        public static bool AtPark { get; private set; }

        public static void EnterPark()
        {
            if (!Features.Park || Garden == null || InFight || _towerMap != null) return;
            var pets = _services.Get<PetService>();
            if (!pets.HasPet) return;
            PetData me = pets.Current;
            string no = CannotGoOut(me);
            if (no != null)
            {
                GardenUi.Toast(me.Name + " " + no, 3f);
                return;
            }
            GardenUi.Close();
            GardenUi.ClearNotices();
            WalkPostcardView.HideNow();
            Garden.SetPaused(true);
            _yard?.Rest();
            AtPark = true;
            var evo = _services.Get<EvolutionService>();
            LocalFriends near = Social?.Near;
            var time = _services.Get<ITimeProvider>();
            IParkSource Local() => new LocalPark(new SeededRandom((ulong)DateTime.Now.Ticks), _services.Get<GameConfig>(), () => time.UtcNow, near == null ? (Func<IEnumerable<int>>)null : near.Ids);
            _park = ParkStage.Enter(_services, new ParkPlanIn
            {
                Mine = new VisitGuest { Name = me.Name, Dna = me.Dna, Look = evo.Look, Accessory = pets.Cosmetics?.Equipped ?? AccessoryKind.None, Stage = evo.Stage, Ways = MyWays() },
                Source = _services.Get<INetworkManager>() as ServerNetworkManager ?? Local(),
                Offline = Local,
                Ticket = MyOutingTicket,
                Knows = near == null ? (Func<int, bool>)null : near.Knows,
                Invite = near == null ? (Func<int, string>)null : near.Invite,
            }, ParkClosed);
        }

        /// <summary>Lý do bé chưa đi chơi với bé khác được (null = đi được). Dùng chung cho qua nhà bạn và công viên.</summary>
        private static string CannotGoOut(PetData me) =>
            me.IsSleeping ? "đang ngủ, chờ bé dậy đã nhé"
            : !_services.Get<HealthService>().CanTrain ? "đang ốm, khỏe lại rồi hãy đi chơi"
            : me.Needs.Energy < 8f ? "mệt quá rồi, cho bé ngủ một giấc đã nhé" : null;

        private static void ParkClosed(ParkTrip trip)
        {
            _park = null;
            AtPark = false;
            BattleClosed();
            var pets = _services.Get<PetService>();
            if (trip == null || trip.Plays + trip.Spots == 0 || !pets.HasPet) return;
            float today = ParkMoodToday(), mood = ParkRewards.Mood(trip.Plays, trip.Spots, today);
            pets.Spend(NeedType.Energy, ParkRewards.Energy(trip.Plays, trip.Spots));
            if (mood > 0f)
            {
                pets.Care(NeedType.Mood, mood);
                PlayerPrefs.SetString(ParkMoodKey, Today() + "|" + (today + mood).ToString(CultureInfo.InvariantCulture));
                PlayerPrefs.Save();
            }
            string did = trip.Plays > 0 ? "chơi với bạn " + trip.Plays + " lượt" + (trip.Spots > 0 ? ", thử " + trip.Spots + " chỗ chơi" : "") : "thử " + trip.Spots + " chỗ chơi";
            GardenUi.Toast(PetName + " " + did + " ở công viên, " + (mood > 0f ? "vui lên nhiều!" : "hôm nay vui hết cỡ rồi"), 3.4f);
        }

        private static string Today() => _services.Get<ITimeProvider>().UtcNow.ToLocalTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        private static float ParkMoodToday()
        {
            string[] s = PlayerPrefs.GetString(ParkMoodKey, "").Split('|');
            return s.Length == 2 && s[0] == Today() && float.TryParse(s[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : 0f;
        }
    }
}
