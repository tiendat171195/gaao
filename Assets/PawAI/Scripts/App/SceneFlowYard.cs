using System;
using System.Collections.Generic;
using System.Globalization;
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
    /// Cổng vườn + tiếp khách (GDD G116). Dat 2/1: "Làm thêm phần đóng cổng để ko ai qua vườn. Mở cổng thì bạn bè qua dc. Cho nhiều người qua cùng lúc dc. Nhưng các phần game
    /// như tic tac toe thì chỉ 1 trận cùng thời điểm thôi", "Nếu đóng cổng thì ai muốn qua chơi phải request vào hộp thư", "Mỗi lần request hiệu lực 15p, nếu dc approve mà vào
    /// sau thời gian đó thì invite mất hiệu lực". Luật ở SocialService / ParkHall / VisitRules, hình ở GardenGateView / YardHost / YardVisit; ở đây chỉ nối lại.
    /// </summary>
    public static partial class SceneFlow
    {
        private static YardHost _yard;
        private static readonly Dictionary<int, VisitReport> _hosted = new Dictionary<int, VisitReport>();   // hàng xóm đang ở đây đã chơi gì với bé mình

        private static void HookYard(SocialService social)
        {
            if (Garden.Gate != null)
            {
                Garden.Gate.Tapped = OpenGate;
                Garden.Gate.Set(social.GateOpen, true);
            }
            Garden.MailAsks = () => VisitAsked;
            social.Changed += () =>
            {
                if (Garden != null && Garden.Gate != null && !Visiting) Garden.Gate.Set(social.GateOpen);
            };
            social.Knocked += v => FriendToast((LocalFriends.IsNear(v.Id) ? "Hàng xóm " : "") + v.Name + " xin dắt bé " + v.PetName + " qua chơi. Mở hòm thư để trả lời nhé");
            social.KnockAnswered += (f, a) => FriendToast(
                a == VisitAskState.Yes ? (f.GateOpen == true ? f.Name + " mở cổng rồi, dắt bé qua chơi đi!" : f.Name + " cho qua rồi! Dắt bé qua trong " + Left(social.LeftOf(f)) + " nữa nhé")
                : a == VisitAskState.No ? f.Name + " chưa tiếp khách được lúc này" : "Lời xin qua nhà " + f.Name + " đã hết hiệu lực");
            LocalFriends near = social.Near;
            var time = _services.Get<ITimeProvider>();
            _yard = YardHost.Create(Garden, _services.Get<GardenConfig>(), _services.Get<GameConfig>(), new YardHostIn
            {
                Source = _services.Get<INetworkManager>() as ServerNetworkManager,
                Offline = () => new LocalYard(new SeededRandom((ulong)DateTime.Now.Ticks), _services.Get<GameConfig>(), () => time.UtcNow),
                Ticket = MyOutingTicket,
                Mine = MyVisitLook,
                AtHome = () => AtGarden && !Guiding && !_inCeremony,
                Busy = () => !_services.Get<PetService>().HasPet ? "" : _services.Get<PetService>().Current.IsSleeping ? ParkMsg.Asleep : CannotGoOut(_services.Get<PetService>().Current) != null ? "" : null,
                Neighbour = near == null ? (Func<ICollection<int>, float, int>)null : near.NextVisitor,
                Note = t => FriendToast(t),
                Tapped = OpenGuest,
                Played = HostPlayed,
                Went = HostWent,
                Ready = BoardBrain,
            });
        }

        /// <summary>Hình bé mình để dắt đi chơi với bé khác.</summary>
        private static VisitGuest MyVisitLook()
        {
            var pets = _services.Get<PetService>();
            if (!pets.HasPet) return null;
            var evo = _services.Get<EvolutionService>();
            return new VisitGuest { Name = pets.Current.Name, Dna = pets.Current.Dna, Look = evo.Look, Accessory = pets.Cosmetics?.Equipped ?? AccessoryKind.None, Stage = evo.Stage, Ways = MyWays(), Mind = MyBoardMind() };
        }

        private static string Left(int seconds) => seconds < 60 ? seconds + " giây" : (seconds + 30) / 60 + " phút";

        // ------------------------------------------------------------------ đóng / mở cổng

        /// <summary>Chạm cổng vườn (hoặc hàng Cổng vườn ở thẻ Bạn bè): đang mở hay đóng, đổi 1 chạm.</summary>
        public static void OpenGate()
        {
            SocialService social = Social;
            if (Garden == null || InFight || social == null) return;
            bool open = social.GateOpen;
            int guests = _yard != null ? _yard.Guests.Count : 0;
            string who = guests == 0 ? "" : "\nĐang có " + guests + " bé qua chơi.";
            var options = new List<string>();
            var icons = new List<UiIcon>();
            var go = new List<Action>();
            void Add(string label, UiIcon icon, Action act)
            {
                options.Add(label);
                icons.Add(icon);
                go.Add(act);
            }
            bool more = !open && (guests > 0 || social.Visits.Count > 0);   // chỉ 2 nút thì chữ phải gọn
            if (open) Add("Đóng cổng", UiIcon.Lock, () => SetGate(false));
            else
            {
                Add(more ? "Mở cổng · bạn bè qua lúc nào cũng được" : "Mở cổng", UiIcon.Home, () => SetGate(true));
                if (social.Visits.Count > 0) Add("Xem lời xin · " + social.Visits.Count + " người đang chờ", UiIcon.Mail, () => OpenMail());
                if (guests > 0) Add("Tiễn khách về · các bé chơi nốt rồi về", UiIcon.Outing, () => SetGate(false));
            }
            Add("Để sau", UiIcon.Close, () => { });
            string body = open
                ? "Bạn bè dắt bé qua chơi lúc nào cũng được, nhiều nhất " + YardPlan.Guests + " bé cùng lúc. Đóng cổng thì ai muốn qua phải gửi lời xin vào hòm thư của bạn." + who
                : "Ai muốn qua chơi thì gửi lời xin vào hòm thư của bạn, mỗi lời xin có hiệu lực " + VisitRules.Minutes + " phút." + who;
            if (social.GateNeedsNewServer) body += "\nMáy chủ chưa cập nhật nên đóng cổng mới chặn được hàng xóm của game.";
            GardenUi.ShowChoice(open ? "Cổng vườn đang mở" : "Cổng vườn đang đóng", body, options.ToArray(), i =>
            {
                if (i >= 0 && i < go.Count) go[i]();
            }, null, icons.ToArray());
        }

        private static void SetGate(bool open)
        {
            SocialService social = Social;
            if (social == null) return;
            int guests = _yard != null ? _yard.Guests.Count : 0;
            if (!open) _yard?.SendHome();
            social.SetGate(open, err =>
            {
                if (err != null && !social.GateNeedsNewServer) GardenUi.Toast("Chưa báo được máy chủ, có mạng lại là game tự gửi", 3f);
            });
            GardenUi.Toast(open ? "Cổng mở rồi, bạn bè qua chơi được" : guests > 0 ? "Cổng đóng rồi. Các bé khách chơi nốt rồi về" : "Cổng đóng rồi, ai muốn qua sẽ gửi lời xin", 3f);
        }

        /// <summary>Ai đang xin qua chơi, cho hòm thư.</summary>
        private static MailAsks VisitAsks()
        {
            SocialService social = Social;
            if (social == null) return null;
            return new MailAsks
            {
                List = () =>
                {
                    var rows = new List<MailAsk>();
                    foreach (VisitAsk v in social.Visits)
                    {
                        VisitAsk ask = v;
                        rows.Add(new MailAsk { Id = v.Id, Title = (LocalFriends.IsNear(v.Id) ? "Hàng xóm " : "") + v.Name + " xin qua chơi", Sub = "Dắt theo bé " + v.PetName, Left = () => "còn " + Left(social.LeftOf(ask)) });
                    }
                    return rows;
                },
                Answer = (id, yes) =>
                {
                    string name = null;
                    foreach (VisitAsk v in social.Visits)
                        if (v.Id == id) name = v.Name;
                    social.AnswerKnock(id, yes, err => GardenUi.Toast(err ?? (yes ? "Đã mời " + name + " qua chơi" : "Đã nhắn " + name + " để hôm khác"), 2.8f));
                },
            };
        }

        private static bool VisitAsked => Social != null && Social.Visits.Count > 0;

        // ------------------------------------------------------------------ khách đang ở vườn nhà mình

        private static void OpenGuest(ParkPet p)
        {
            if (Garden == null || InFight || _yard == null) return;
            string me = _services.Get<PetService>().Current?.Name ?? "Bé";
            GardenUi.ShowGuest("Rủ bé " + p.PetName + " chơi gì?", "Bé của " + p.Name + (p.Bot ? " · hàng xóm của game" : ""), act =>
            {
                if (_services.Get<PetService>().Current?.IsSleeping == true) GardenUi.Toast(me + " đang ngủ, chờ bé dậy đã nhé", 2.6f);
                else _yard.Ask(p.N, act);
            });
        }

        /// <summary>Bé mình chơi trọn 1 trò với khách ngay ở nhà: mệt một chút, vui lên, chung trần vui trong ngày với công viên. Không có Coin, giờ lớn.</summary>
        private static void HostPlayed(MeetAct act, ParkPet with)
        {
            if (act == MeetAct.Greet) return;
            var pets = _services.Get<PetService>();
            if (!pets.HasPet) return;
            if (act != MeetAct.Cuddle) pets.Spend(NeedType.Energy, ParkRewards.Energy(1, 0));
            float today = ParkMoodToday(), mood = ParkRewards.Mood(1, 0, today);
            if (mood > 0f)
            {
                pets.Care(NeedType.Mood, mood);
                PlayerPrefs.SetString(ParkMoodKey, Today() + "|" + (today + mood).ToString(CultureInfo.InvariantCulture));
                PlayerPrefs.Save();
            }
            if (!with.Bot || with.Who == null) return;   // bạn thật: máy của họ báo điểm thân lúc về
            if (!_hosted.TryGetValue(with.Who.Value, out VisitReport r)) _hosted[with.Who.Value] = r = new VisitReport();
            Count(r, act);
        }

        private static void HostWent(ParkPet p)
        {
            if (!p.Bot || p.Who == null || !_hosted.TryGetValue(p.Who.Value, out VisitReport r)) return;
            _hosted.Remove(p.Who.Value);
            string id = LocalFriends.IdOf(p.Who.Value);
            if (Social?.Find(id) != null && r.Total > 0) Social.Visited(id, r, (_, __) => { });
        }

        // ------------------------------------------------------------------ bảng DEV

        /// <summary>1 hàng xóm là bạn dắt bé qua ngay.</summary>
        public static string DevVisitor()
        {
            if (_yard == null || Social?.Near == null || _yard.Crew?.Session == null || !_yard.Crew.Session.Online) return "vườn chưa sẵn sàng đón khách";
            var here = new List<int>();
            foreach (ParkPet p in _yard.Guests)
                if (p.Who != null) here.Add(p.Who.Value);
            int who = Social.Near.DevVisitor(here);
            if (who < 0) return "chưa có hàng xóm nào là bạn";
            _yard.Bring(who);
            return "đã mời, tối đa " + ParkHall.MaxNear + " hàng xóm cùng lúc";
        }

        /// <summary>1 hàng xóm xin qua chơi ngay (cổng phải đang đóng).</summary>
        public static string DevKnock() => Social?.Near == null ? "mục Bạn bè đang tắt" : Social.Near.DevKnock() ? "có lời xin mới trong hòm thư" : "cần đóng cổng và có hàng xóm là bạn";

        /// <summary>Mọi lời xin già thêm 14 phút: thử lúc sắp hết hạn.</summary>
        public static void DevAgeKnocks() => Social?.Near?.DevAgeKnocks(VisitRules.Minutes - 1);

        /// <summary>Dòng trạng thái cho bảng DEV.</summary>
        public static string YardForDebug()
        {
            ParkSession s = _yard?.Crew?.Session;
            return "cổng " + (Social != null && Social.GateOpen ? "mở" : "đóng") + " · " + (s == null ? "chưa mở phiên" : !s.Online ? "đang nối" : (s.Live ? "máy chủ" : "trong máy") + ", " + _yard.Guests.Count + " khách");
        }
    }
}
