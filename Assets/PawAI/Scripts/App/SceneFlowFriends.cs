using System;
using System.Collections.Generic;
using System.Globalization;
using PawAI.Battle;
using PawAI.Battle.View;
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
    /// Bạn bè (GDD G103): danh sách, thêm bạn bằng mã, nhắn tin, khiêu chiến, qua thăm nhà bạn. Luật + dữ liệu ở SocialService / FriendRules,
    /// các bé chơi với nhau ở PlayDate + YardVisit; ở đây chỉ nối các thẻ, màn với nhau. Cổng vườn, khách qua nhà mình: SceneFlowYard.cs.
    /// </summary>
    public static partial class SceneFlow
    {
        /// <summary>Trận với bạn: mã bạn (rủ đấu lại) + dòng phụ dưới tên đối thủ.</summary>
        private sealed class FriendDuel
        {
            public string Id, Title;
        }

        private static bool _friendsHooked;
        private static VisitReport _visit;

        /// <summary>Đang dẫn bé qua nhà bạn.</summary>
        public static bool Visiting { get; private set; }

        private static SocialService Social => Features.Friends && _services != null && _services.TryGet(out SocialService s) ? s : null;
        private static bool FriendsOn => Social != null;
        private static bool FriendsWaiting => Social != null && Social.Waiting > 0;

        /// <summary>Thẻ bé của mình cho bạn bè xem (qua thăm, đấu lúc mình vắng). null = chưa có bé / vườn chưa mở.</summary>
        public static FriendPet MyFriendPet()
        {
            if (_services == null || !_services.TryGet(out PetService pets) || !pets.HasPet) return null;
            int decor = 0;
            if (pets.Cosmetics != null)
                foreach (DecorKind d in pets.Cosmetics.Decor) decor |= 1 << (int)d;
            return new FriendPet { Ticket = MyOutingTicket(), Decor = decor };
        }

        /// <summary>Vé bé đi chơi với bé khác (công viên, nhà bạn): kèm nét riêng. Vé tìm trận thì không kèm.</summary>
        private static NetTicket MyOutingTicket()
        {
            NetTicket t = NetTicket.From(MyTicket());
            t.Ways = MyWays()?.Write();
            t.Board = MyBoardMind()?.Write();
            return t;
        }

        /// <summary>G113: bé mình khôn cỡ nào lúc chơi cờ, tính từ bộ não.</summary>
        private static BoardMind MyBoardMind()
        {
            var pets = _services.Get<PetService>();
            return pets.HasPet ? BoardMind.Of(pets.Brain, pets.Current.Hidden?.Seed ?? 1U, (int)(pets.Current.Growth?.Stage ?? EvolutionStage.Baby)) : null;
        }

        /// <summary>Panel DEV: bé mình chơi cờ cỡ nào (khôn chung, 5 điều đã biết, thành tích, lượt hỏi AI hôm nay).</summary>
        public static string BoardForDebug()
        {
            BoardMind m = MyBoardMind();
            if (m == null) return "chưa có bé";
            BoardMemory k = _services.Get<PetService>().Brain?.Board ?? new BoardMemory();
            string S(BoardSkill s) => Mathf.RoundToInt(m[s] * 100f).ToString();
            return $"khôn {Mathf.RoundToInt(m.Wit * 100f)} · nhìn ra nước thắng {S(BoardSkill.Finish)}, chặn {S(BoardSkill.Block)}, chọn ô tốt {S(BoardSkill.Place)}, giăng bẫy {S(BoardSkill.Trap)}, tính trước {S(BoardSkill.Foresee)}" +
                   $" · thắng {k.Wins} thua {k.Losses} / {k.Games} ván · hôm nay hỏi AI {k.AsksToday} nước";
        }

        /// <summary>G111: nét của bé mình lúc này, tính từ bộ não.</summary>
        private static PetWays MyWays()
        {
            var pets = _services.Get<PetService>();
            return pets.HasPet ? PetWays.Of(pets.Brain, (int)(pets.Current.Growth?.Stage ?? EvolutionStage.Baby)) : null;
        }

        /// <summary>Bảng DEV: gặp 1 bé cùng dáng nhưng trái tính hẳn với bé mình, ngay trong vườn, khỏi cần bạn bè.</summary>
        public static bool MeetOppositeForDebug()
        {
            var pets = _services.Get<PetService>();
            PetWays mine = MyWays();
            if (mine == null || Garden == null || Garden.Pet == null || InFight || _towerMap != null || Visiting) return false;
            _visit = null;
            GardenUi.Close();
            NetTicket t = MyOutingTicket();
            PetWays theirs = PetWays.Opposite(mine);
            ParkPet host = ParkCards.OfYard(t, "DEV");
            host.PetName = "Trái Tính";
            host.Ways = theirs.Write();
            host.Mind = BoardMind.Make(MyBoardMind().Wit > 0.5f ? 0.12f : 0.9f, theirs.Manner).Write();   // bé mình khôn thì gặp bé khờ, và ngược lại
            return GoVisit(new YardVisitIn
            {
                Owner = "dev", Title = "DEV: 2 bé trái tính", Sub = MannerRules.Describe(theirs.Manner), Offline = () => HomeOf(host, 1, false),
            }, new VisitPlan(), () => Visiting = false);
        }

        /// <summary>Vườn nhà này chạy ngay trong máy. `crowd` = thỉnh thoảng có hàng xóm khác cũng ghé chơi.</summary>
        private static LocalYard HomeOf(ParkPet host, int bond, bool crowd)
        {
            var time = _services.Get<ITimeProvider>();
            var rng = new SeededRandom((ulong)DateTime.Now.Ticks);
            Func<int> company = null;
            if (crowd)
                company = () =>
                {
                    List<int> on = Town.Playing(time.UtcNow);
                    int who = on.Count == 0 ? -1 : on[rng.Next(on.Count)];
                    return who == host.Who ? -1 : who;
                };
            return new LocalYard(rng, _services.Get<GameConfig>(), () => time.UtcNow, host, bond, company);
        }

        private static bool GoVisit(YardVisitIn visit, VisitPlan home, Action closed)
        {
            visit.Mine = MyVisitLook;
            visit.Ticket = MyOutingTicket;
            visit.Ready = BoardBrain;
            _yard?.Rest();
            Visiting = true;
            if (Garden.BeginVisit(home, () => YardVisit.Create(Garden, _services.Get<GardenConfig>(), _services.Get<GameConfig>(), visit, Garden.EndVisit), closed) != null) return true;
            return Visiting = false;
        }

        private static void HookFriends()
        {
            SocialService social = Social;
            if (social == null || _friendsHooked) return;
            _friendsHooked = true;
            social.NewLine += (f, l) => FriendToast(f.Name + ": " + Short(l.Text, 60));
            if (social.Near != null) social.Near.WantsDuel = NearWantsDuel;
            social.NewRequest += f => FriendToast((f.IsNear() ? "Hàng xóm " : "") + f.Name + " muốn kết bạn với bạn. Mở chân mèo, chọn Bạn bè để xem nhé");
            HookYard(social);
            if (!(_services.Get<INetworkManager>() is ServerNetworkManager net)) return;
            net.Challenged += OnChallenged;
            net.ChallengeEnded += OnChallengeEnded;
            net.MatchFound += OnFriendlyFound;
        }

        /// <summary>Báo 1 dòng khi đang ngắm vườn; đang bận (đấu, mở thẻ, học hướng dẫn) thì thôi, đã có chấm đỏ ở nút chân mèo.</summary>
        private static void FriendToast(string text)
        {
            if (AtGarden && !GardenUi.IsOpen && !Guiding && !_inCeremony) GardenUi.Toast(text, 3.6f);
        }

        private static string Short(string s, int max) => s == null ? "" : s.Length <= max ? s : s.Substring(0, max - 1).TrimEnd() + "…";

        // ------------------------------------------------------------------ danh sách

        public static void OpenFriends()
        {
            SocialService social = Social;
            if (Garden == null || InFight || social == null) return;
            social.CloseChat();
            social.Refresh();
            GardenUi.ShowFriends(FriendsPageNow, new FriendsActs
            {
                Open = OpenFriend,
                Accept = id => social.Accept(id, err => Said(err, "Đã là bạn của nhau! Dẫn bé qua chơi đi nào")),
                Refuse = id => social.Remove(id, false, err => Said(err, null)),
                Add = () => GardenUi.AskFriendCode((code, answer) => social.Add(code, err =>
                {
                    answer(err);
                    if (err == null) GardenUi.Toast("Đã gửi lời mời kết bạn", 2.6f);
                }), OpenFriends),
                Gate = OpenGate,
                CopyCode = () =>
                {
                    GUIUtility.systemCopyBuffer = FriendRules.FormatCode(social.Code);
                    GardenUi.Toast("Đã chép mã " + FriendRules.FormatCode(social.Code) + ", dán gửi cho bạn bè nhé");
                },
            });
        }

        private static void Said(string err, string ok)
        {
            string t = err ?? ok;
            if (t != null) GardenUi.Toast(t, 3f);
        }

        private static FriendsPage FriendsPageNow()
        {
            SocialService social = Social;
            var page = new FriendsPage
            {
                Code = social.Live && social.Code != null ? FriendRules.FormatCode(social.Code) : null,
                Gate = social.GateOpen ? "Cổng vườn đang mở" : "Cổng vườn đang đóng" + (social.Visits.Count > 0 ? " · " + social.Visits.Count + " người xin qua" : ""),
                Note = social.Live ? social.Error ?? (social.Loaded ? null : "Đang nối máy chủ...")
                                   : "Bạn đang chơi không mạng, nên bạn bè ở đây là hàng xóm của game. Có máy chủ thì kết bạn được với người thật.",
            };
            if (social.Live && page.Note == null && social.Friends.Count > 0 && social.Near != null && !HasPeople(social)) page.Note = "Gửi mã cho bạn bè để gặp nhau trong game. Trong lúc chờ thì có hàng xóm của game chơi cùng.";
            foreach (FriendInfo f in social.Requests)
                page.Asking.Add(new FriendRow { Id = f.Id, Name = f.Name, Asking = true, Sub = PetLineOf(f) + (f.IsNear() ? " · " + Town.Tag : "") });
            foreach (FriendInfo f in social.Friends)
                (f.IsNear() ? page.Near : page.Friends).Add(new FriendRow
                {
                    Id = f.Id, Name = f.Name, Online = f.Online, Unread = f.Unread,
                    Sub = f.Unread > 0 && f.Last != null ? Short(f.Last.Text, 48) : GateLineOf(f) ?? PetLineOf(f) + " · " + (f.IsNear() && f.Online ? DoingOf(f) : FriendRules.NameOf(FriendRules.Level(f.Bond))),
                });
            page.Near.Sort((a, b) => Rank(b) - Rank(a));
            if (social.Near != null)
                foreach (FriendInfo f in social.Near.Around(3)) page.Around.Add(new FriendRow { Id = f.Id, Name = f.Name, Online = true, Sub = PetLineOf(f) + " · " + DoingOf(f) });
            foreach (FriendInfo f in social.Sent)
                page.Sent.Add(new FriendRow { Id = f.Id, Name = f.Name, Sub = "Chạm để rút lời mời" });
            int v = 17;
            void Mix(string s) => v = unchecked(v * 31 + (s ?? "").GetHashCode());
            Mix(page.Code);
            Mix(page.Gate);
            Mix(page.Note);
            foreach (List<FriendRow> rows in new[] { page.Asking, page.Friends, page.Near, page.Sent, page.Around })
            {
                Mix("|");
                foreach (FriendRow r in rows) Mix(r.Id + r.Name + r.Sub + r.Online + r.Unread);
            }
            page.Version = v;
            return page;
        }

        /// <summary>Đang xin qua nhà này: tới đâu rồi (null = không xin).</summary>
        private static string GateLineOf(FriendInfo f)
        {
            switch (Social.AskOf(f))
            {
                case VisitAskState.Waiting: return "Đã xin qua chơi, chờ trả lời";
                case VisitAskState.Yes: return "Cho qua chơi · còn " + Left(Social.LeftOf(f));
                default: return null;
            }
        }

        private static int Rank(FriendRow r) => r.Unread > 0 ? 2 : r.Online ? 1 : 0;   // có tin chưa đọc, rồi đang chơi, lên trước

        private static bool HasPeople(SocialService social)
        {
            foreach (FriendInfo f in social.Friends)
                if (!f.IsNear()) return true;
            return false;
        }

        /// <summary>Hàng xóm đang làm gì: "đang săn quái".</summary>
        private static string DoingOf(FriendInfo f) => Town.Describe((TownDoing)(f.Doing ?? 0));

        private static string PetNameOf(FriendInfo f) => f.Pet?.Ticket != null ? f.Pet.Ticket.PetName : null;

        private static string PetLineOf(FriendInfo f)
        {
            string pet = PetNameOf(f);
            return pet == null ? "Chưa có bé" : "Bé " + pet + ", " + ElementSkills.StageName(f.Pet.Ticket.Stage);
        }

        // ------------------------------------------------------------------ 1 người bạn

        private static void OpenFriend(string id)
        {
            SocialService social = Social;
            FriendInfo f = social.Find(id);
            if (f == null)
            {
                FriendInfo sent = null;
                foreach (FriendInfo s in social.Sent)
                    if (s.Id == id) sent = s;
                if (sent == null)
                {
                    OpenAround(id);
                    return;
                }
                GardenUi.ShowChoice(sent.Name, sent.Name + " chưa trả lời lời mời kết bạn của bạn.", new[] { "Rút lời mời", "Để sau" }, i =>
                {
                    if (i == 0) social.Remove(id, false, err => Said(err, "Đã rút lời mời"));
                    OpenFriends();
                });
                return;
            }
            FriendBond bond = FriendRules.Level(f.Bond);
            int next = FriendRules.ToNext(f.Bond);
            string mine = _services.Get<PetService>().Current?.Name ?? "Bé nhà bạn", pet = PetNameOf(f);
            string body = (pet == null ? f.Name + " chưa có bé." : mine + " và " + pet + ": " + FriendRules.NameOf(bond) + (next > 0 ? " (thêm " + next + " điểm thân nữa là lên bậc)" : "") + ".")
                          + "\n" + (f.IsNear() ? "Hàng xóm của game · " + (f.Online ? DoingOf(f) : Seen(f.SeenMs).ToLowerInvariant()) : f.Online ? "Đang chơi" : Seen(f.SeenMs)) + " · Elo " + f.Elo;
            VisitAskState ask = social.AskOf(f);
            bool walkIn = social.CanWalkIn(f);
            string visit = ask == VisitAskState.Yes ? "Qua nhà chơi · " + f.Name + " cho qua, còn " + Left(social.LeftOf(f))
                : walkIn ? "Qua nhà chơi · các bé gặp nhau ở vườn nhà " + f.Name
                : ask == VisitAskState.Waiting ? "Rút lời xin · đang chờ " + f.Name + " trả lời, còn " + Left(social.LeftOf(f))
                : ask == VisitAskState.No ? "Xin qua chơi · " + f.Name + " đang bận, " + Left(social.LeftOf(f)) + " nữa xin lại được"
                : "Xin qua chơi · cổng nhà " + f.Name + " đang đóng";
            GardenUi.ShowChoice(f.Name, body, new[]
            {
                visit,
                "Nhắn tin" + (f.Unread > 0 ? " · " + f.Unread + " tin chưa đọc" : ""),
                "Khiêu chiến · đấu giao hữu, không tính Elo",
                "Hủy kết bạn",
                "Quay lại",
            }, i =>
            {
                switch (i)
                {
                    case 0:
                        if (walkIn) VisitFriend(id);
                        else if (ask == VisitAskState.Waiting) social.CancelKnock(id, err => Said(err, "Đã rút lời xin"));
                        else AskVisit(f);
                        break;
                    case 1: OpenFriendTalk(id); break;
                    case 2: ChallengeFriend(id); break;
                    case 3: AskUnfriend(f); break;
                    default: OpenFriends(); break;
                }
            }, new[] { pet != null && ask != VisitAskState.No, true, pet != null, true, true }, new[] { walkIn ? UiIcon.Home : UiIcon.Mail, UiIcon.Chat, UiIcon.Sword, UiIcon.Close, UiIcon.Back });
        }

        /// <summary>Cổng nhà bạn đang đóng: gửi lời xin vào hòm thư của họ.</summary>
        private static void AskVisit(FriendInfo f)
        {
            Social.Knock(f.Id, err =>
            {
                FriendInfo now = Social.Find(f.Id);
                Said(err, Social.CanWalkIn(now) ? f.Name + " vừa mở cổng, qua được luôn" : "Đã gửi lời xin vào hòm thư của " + f.Name + ", có hiệu lực " + VisitRules.Minutes + " phút");
                if (err == null && AtGarden) OpenFriend(f.Id);
            });
        }

        /// <summary>1 hàng xóm đang chơi quanh đây, chưa quen: xem bé rồi kết bạn.</summary>
        private static void OpenAround(string id)
        {
            SocialService social = Social;
            FriendInfo f = null;
            foreach (FriendInfo a in social.Near?.Around(3) ?? new List<FriendInfo>())
                if (a.Id == id) f = a;
            if (f == null)   // vừa đổi lượt
            {
                OpenFriends();
                return;
            }
            GardenUi.ShowChoice(f.Name, PetLineOf(f) + ".\nHàng xóm của game · " + DoingOf(f) + " · Elo " + f.Elo, new[] { "Kết bạn", "Quay lại" }, i =>
            {
                if (i == 0) GardenUi.Toast(social.Near.Invite(int.Parse(f.Id.Substring(f.Id.IndexOf('-') + 1), CultureInfo.InvariantCulture)), 3f);
                OpenFriends();
            }, new[] { true, true }, new[] { UiIcon.Heart, UiIcon.Back });
        }

        private static string Seen(long ms)
        {
            if (ms <= 0) return "Đang vắng";
            double min = (_services.Get<ITimeProvider>().UtcNow - DateTimeOffset.FromUnixTimeMilliseconds(ms).UtcDateTime).TotalMinutes;
            return min < 2 ? "Vừa mới chơi" : min < 60 ? "Chơi " + (int)min + " phút trước" : min < 60 * 24 ? "Chơi " + (int)(min / 60) + " giờ trước" : "Chơi " + (int)(min / 60 / 24) + " ngày trước";
        }

        private static void AskUnfriend(FriendInfo f)
        {
            SocialService social = Social;
            void Cut(bool block) => social.Remove(f.Id, block, err =>
            {
                Said(err, block ? "Đã chặn " + f.Name : "Đã hủy kết bạn với " + f.Name);
                OpenFriends();
            });
            const string Lost = "Tin nhắn và điểm thân của 2 bé sẽ mất.";
            if (!f.IsNear())
                GardenUi.ShowChoice("Hủy kết bạn với " + f.Name + "?", Lost, new[] { "Hủy kết bạn", "Hủy và chặn · không gửi lời mời cho bạn được nữa", "Thôi" }, i =>
                {
                    if (i < 2) Cut(i == 1);
                    else OpenFriend(f.Id);
                });
            else
                GardenUi.ShowChoice("Hủy kết bạn với " + f.Name + "?", Lost, new[] { "Hủy kết bạn", "Thôi" }, i =>
                {
                    if (i == 0) Cut(false);
                    else OpenFriend(f.Id);
                });
        }

        // ------------------------------------------------------------------ nhắn tin

        private static void OpenFriendTalk(string id)
        {
            SocialService social = Social;
            FriendInfo f = social.Find(id);
            if (f == null) return;
            social.OpenChat(id);
            GardenUi.ShowFriendTalk(f.Name, f.IsNear() ? "Hàng xóm của game · " + (f.Online ? DoingOf(f) : Seen(f.SeenMs).ToLowerInvariant()) : null, () => social.ChatVersion, TalkLines,
                text => social.Say(text, err => GardenUi.Toast("Chưa gửi được: " + err, 3f)), FriendRules.TextMax, () =>
                {
                    social.CloseChat();
                    OpenFriend(id);
                });
        }

        private static IList<FriendTalkLine> TalkLines()
        {
            SocialService social = Social;
            var list = new List<FriendTalkLine>();
            if (!social.LinesLoaded)
            {
                list.Add(new FriendTalkLine { Event = true, Text = social.ChatError ?? "Đang tải tin nhắn..." });
                return list;
            }
            int from = Mathf.Max(0, social.Lines.Count - 80);   // khung chat chỉ dựng 80 tin gần nhất cho nhẹ
            for (int i = from; i < social.Lines.Count; i++)
            {
                FriendLine l = social.Lines[i];
                DateTime at = DateTimeOffset.FromUnixTimeMilliseconds(l.Ms).LocalDateTime;
                list.Add(new FriendTalkLine
                {
                    Mine = l.Mine, Event = l.Kind != (int)FriendLineKind.Text, Text = l.Text,
                    When = (at.Date == DateTime.Now.Date ? "" : at.Day + "/" + at.Month + " ") + at.ToString("HH:mm", CultureInfo.InvariantCulture),
                });
            }
            return list;
        }

        /// <summary>TickHud gọi: thẻ chat đã đóng thì tin tới sau mới tính là chưa đọc.</summary>
        private static void TickFriends()
        {
            if (!GardenUi.FriendTalkOpen) Social?.CloseChat();
            TickNearDuel();
        }

        // ------------------------------------------------------------------ khiêu chiến

        /// <summary>
        /// Bạn đang chơi: gửi lời mời, chờ 30 giây, nhận lời thì vào đấu thật. Bạn vắng (hoặc hàng xóm): đấu với bé của bạn do máy điều khiển, nói rõ trước.
        /// Cả 2 đều là đấu giao hữu: không Elo, không Coin.
        /// </summary>
        public static void ChallengeFriend(string id)
        {
            FriendInfo f = Social?.Find(id);
            if (f == null || Garden == null || InFight) return;
            if (!RankService.CanPlayRanked(_services.Get<PetService>(), _services.Get<HealthService>(), out string reason))
            {
                GardenUi.Toast("Chưa đấu được: bé " + reason, 3f);
                return;
            }
            if (f.IsNear())
            {
                ChallengeNear(f);
                return;
            }
            if (Social.Live && f.Online && _services.Get<INetworkManager>() is ServerNetworkManager net)
            {
                PetSentThen(() =>
                {
                    if (!AtGarden || !_services.Get<PetService>().HasPet) return;
                    if (net.Challenge(id, MyTicket()))
                        GardenUi.ShowDuelAsk("Khiêu chiến " + f.Name, "Đã gửi lời mời, chờ " + f.Name + " trả lời...", (float)FriendRules.ChallengeSeconds + 3f, null, null, "Thôi", net.StopChallenge);
                    else OfferPuppet(f, f.Name + " đang vắng.");
                });
                return;
            }
            OfferPuppet(f, Social.Live ? f.Name + " đang vắng." : "");
        }

        /// <summary>Máy chủ chỉ nhận bé nó đã kiểm (GDD G105): gửi bé lúc này lên trước rồi mới mời / nhận lời, như lúc tìm trận.</summary>
        private static void PetSentThen(Action go)
        {
            if (!_services.TryGet(out OnlineService online))
            {
                go();
                return;
            }
            bool done = false;
            online.WhenSent(() =>
            {
                done = true;
                if (Garden != null && Social != null) go();
            });
            if (!done) GardenUi.Toast("Đang gửi dữ liệu bé, chờ chút nhé...", 1.6f);
        }

        private static void OfferPuppet(FriendInfo f, string why)
        {
            string pet = PetNameOf(f);
            if (pet == null)
            {
                GardenUi.Toast(f.Name + " chưa có bé để đấu", 3f);
                return;
            }
            GardenUi.ShowChoice("Đấu với bé " + pet, (why.Length > 0 ? why + " " : "") + "Máy sẽ điều khiển bé " + pet + " của " + f.Name + ". Không tính Elo, không có Coin.",
                new[] { "Vào đấu", "Thôi" }, i =>
                {
                    if (i != 0 || Garden == null || InFight) return;
                    OpponentInfo o = SocialService.Opponent(f, _services.Get<GameConfig>());
                    StartDuel(o, (ulong)DateTime.UtcNow.Ticks, null, true, new FriendDuel { Id = f.Id, Title = "Máy điều khiển" });
                });
        }

        // ---- hàng xóm của game (G114): họ trả lời như người đang chơi, trận chạy trên máy, vẫn là giao hữu ----

        private static string _askedNear;
        private static float _nearAnswerAt;
        private static DuelAnswer _nearAnswer;

        private static void ChallengeNear(FriendInfo f)
        {
            if (f.Pet.Ticket.Stage < (int)EvolutionStage.Teen)
            {
                GardenUi.Toast("Bé " + PetNameOf(f) + " còn nhỏ, chờ lên Teen rồi đấu nhé", 3f);
                return;
            }
            if (!f.Online)
            {
                OfferPuppet(f, f.Name + " đang vắng.");
                return;
            }
            _askedNear = f.Id;
            _nearAnswer = Social.Near.AskDuel(f.Id);
            _nearAnswerAt = Time.unscaledTime + _nearAnswer.Seconds;
            GardenUi.ShowDuelAsk("Khiêu chiến " + f.Name, "Đã gửi lời mời, chờ " + f.Name + " trả lời...", (float)FriendRules.ChallengeSeconds, null, null, "Thôi", () => _askedNear = null);
        }

        private static void TickNearDuel()
        {
            if (_askedNear == null || Time.unscaledTime < _nearAnswerAt) return;
            FriendInfo f = Social?.Find(_askedNear);
            _askedNear = null;
            if (!GardenUi.DuelAskOpen) return;   // đã sang việc khác
            GardenUi.Close();
            if (f == null) return;
            if (_nearAnswer.Yes) StartNearDuel(f);
            else GardenUi.Toast(f.Name + " " + _nearAnswer.Why, 2.8f);
        }

        private static void StartNearDuel(FriendInfo f)
        {
            if (Garden == null || InFight || !CanEnterDuel(null)) return;
            StartDuel(SocialService.Opponent(f, _services.Get<GameConfig>()), (ulong)DateTime.UtcNow.Ticks, null, true, new FriendDuel { Id = f.Id, Title = "Hàng xóm · Elo " + f.Elo });
        }

        /// <summary>Hàng xóm rủ đấu (mỗi ngày nhiều nhất 1 lần, chỉ lúc đang ngắm vườn).</summary>
        private static bool NearWantsDuel(FriendInfo f)
        {
            if (!AtGarden || Guiding || _inCeremony || GardenUi.CapturesInput || GardenUi.IsOpen || !RankService.CanPlayRanked(_services.Get<PetService>(), _services.Get<HealthService>(), out _)) return false;
            GardenUi.ShowDuelAsk(f.Name + " khiêu chiến!", "Hàng xóm " + f.Name + " và bé " + PetNameOf(f) + " (Elo " + f.Elo + ") rủ bạn đấu giao hữu, không tính Elo.", (float)FriendRules.ChallengeSeconds,
                "Nhận lời", () => StartNearDuel(f), "Từ chối", () => { });
            return true;
        }

        private static void NearDueled(string id, BattleOutcome mine)
        {
            if (LocalFriends.IsNear(id)) Social?.Near?.Dueled(id, mine == BattleOutcome.Draw ? 0.5 : mine == BattleOutcome.Win0 ? 1.0 : 0.0);
        }

        private static void OnChallenged(DuelAskMsg m)
        {
            var net = (ServerNetworkManager)_services.Get<INetworkManager>();
            bool can = AtGarden && !Guiding && !_inCeremony && !GardenUi.CapturesInput && RankService.CanPlayRanked(_services.Get<PetService>(), _services.Get<HealthService>(), out _);
            if (!can)
            {
                net.Answer(m.Id, null);
                return;
            }
            GardenUi.ShowDuelAsk(m.Name + " khiêu chiến!", m.Name + " và bé " + m.PetName + " (Elo " + m.Elo + ") rủ bạn đấu giao hữu, không tính Elo.", (float)FriendRules.ChallengeSeconds,
                "Nhận lời", () => PetSentThen(() =>
                {
                    if (!AtGarden || !_services.Get<PetService>().HasPet) net.Answer(m.Id, null);   // chờ gửi mà đã sang màn khác
                    else if (!net.Answer(m.Id, MyTicket())) GardenUi.Toast("Chưa nối được máy chủ, bạn thử lại nhé", 3f);
                }), "Từ chối", () => net.Answer(m.Id, null));
        }

        private static void OnChallengeEnded(string id, string why)
        {
            if (GardenUi.DuelAskOpen) GardenUi.Close();
            if (InFight) return;
            FriendInfo f = Social?.Find(id);
            string name = f?.Name ?? "Bạn ấy";
            switch (why)
            {
                case DuelAskMsg.Stop: GardenUi.Toast(name + " đã rút lời khiêu chiến", 2.6f); break;
                case DuelAskMsg.Offline when f != null: OfferPuppet(f, name + " vừa rời game."); break;
                case DuelAskMsg.Timeout: GardenUi.Toast(name + " chưa trả lời kịp", 2.6f); break;
                case DuelAskMsg.Unchecked: GardenUi.Toast("Máy chủ chưa nhận dữ liệu mới của bé, bạn thử lại sau vài giây nhé", 3f); break;
                case DuelAskMsg.Busy: GardenUi.Toast(name + " đang bận đấu trận khác", 2.6f); break;
                default: GardenUi.Toast(name + " chưa đấu được lúc này", 2.6f); break;
            }
        }

        /// <summary>Cả 2 đã nhận lời: vào thẳng trận (cùng đường với trận xếp hạng qua máy chủ).</summary>
        private static void OnFriendlyFound(MatchInfo match)
        {
            if (!match.Friendly) return;
            if (GardenUi.DuelAskOpen) GardenUi.Close();
            CloseTower();
            if (Visiting && Garden != null) Garden.EndVisit();
            if (_park != null) _park.CloseNow();
            if (!CanEnterDuel(_services.Get<INetworkManager>())) return;
            StartDuel(match.Opponent, match.Seed, match.Feed, false, new FriendDuel { Id = match.Opponent.PlayerId, Title = "Đấu giao hữu · Elo " + match.Opponent.Elo });
        }

        private static DuelReward FriendReward(NetMatchFeed feed)
        {
            var r = new DuelReward();
            if (feed != null && feed.End == null) r.Notes.Add(feed.Lost ? "Mất kết nối máy chủ" : "Bỏ cuộc");
            r.Notes.Add("Đấu giao hữu: không tính Elo");
            return r;
        }

        // ------------------------------------------------------------------ qua thăm nhà bạn

        /// <summary>
        /// Dẫn bé qua nhà bạn: các bé gặp nhau ở vườn nhà bạn, tự chơi với nhau hoặc theo nút bạn bấm. Bạn đang ngắm vườn thì gặp đúng bé của họ lúc này, vắng thì gặp bản gửi lên lần cuối.
        /// Cổng đóng mà chưa được cho qua thì mở thẻ bạn để xin.
        /// </summary>
        public static void VisitFriend(string id)
        {
            SocialService social = Social;
            FriendInfo f = social?.Find(id);
            if (f?.Pet?.Ticket == null || Garden == null || InFight || _towerMap != null) return;
            var pets = _services.Get<PetService>();
            if (!pets.HasPet || Garden.Pet == null) return;
            PetData me = pets.Current;
            string no = CannotGoOut(me);
            if (no != null)
            {
                GardenUi.Toast(me.Name + " " + no, 3f);
                return;
            }
            if (!social.CanWalkIn(f))
            {
                OpenFriend(id);
                return;
            }
            NetTicket pet = f.Pet.Ticket;
            FriendBond bond = FriendRules.Level(f.Bond);
            _visit = new VisitReport();
            GardenUi.Close();
            GardenUi.ClearNotices();
            PawAI.Walk.View.WalkPostcardView.HideNow();
            ParkPet host = ParkCards.OfYard(pet, f.Name);
            bool near = f.IsNear();
            if (near)
            {
                host.Bot = true;
                host.Who = LocalFriends.NumberOf(id);
            }
            GoVisit(new YardVisitIn
            {
                Owner = id,
                Source = near ? null : _services.Get<INetworkManager>() as ServerNetworkManager,
                Offline = () => HomeOf(host, (int)bond, near),
                Title = "Vườn nhà " + f.Name,
                Sub = me.Name + " và " + pet.PetName + " · " + FriendRules.NameOf(bond),
                Played = Count,
            }, new VisitPlan { Decor = f.Pet.Decor, GateOpen = f.GateOpen != false }, () => VisitClosed(f.Id, me.Name, pet.PetName));
        }

        /// <summary>
        /// G113 · Nối bộ não của bé mình vào ván cờ ca-rô (ở nhà bạn hoặc ngay vườn nhà mình): AI trên máy chọn giữa mấy ô bé thấy hay như nhau, xong ván thì bé nhớ thắng thua + bài học,
        /// và AI nói 1 câu về ván vừa rồi. Máy chưa có AI thì bé vẫn nghĩ bằng não, chỉ không có chữ.
        /// </summary>
        private static void BoardBrain(YardCrew crew)
        {
            if (!_services.TryGet(out BrainService brain)) return;
            crew.BoardBegan += (meet, side, foe) =>
            {
                PlayDate date = meet.Date;
                date.AskMind = brain.AskBoard;
                date.LessonUsed += brain.UsedLesson;
                date.BoardPlayed += g =>
                {
                    brain.KeepBoard(g, (side == 0 ? date.Mine : date.Theirs).Mind?.Wit ?? 0.5f, side);
                    brain.AskWrite(BoardRules.EndFacts(g, side, foe), crew.Speak, () => crew.Session != null);
                };
                void Over(ParkMeet m, CastPlay _)
                {
                    if (m != meet) return;
                    crew.Cast.Ended -= Over;
                    brain.RememberBoard(foe, date.BoardWins(side), date.BoardWins(1 - side), date.BoardDraws);
                }
                crew.Cast.Ended += Over;
            };
        }

        private static void Count(MeetAct a)
        {
            if (_visit != null) Count(_visit, a);
        }

        private static void Count(VisitReport r, MeetAct a)
        {
            switch (a)
            {
                case MeetAct.Chase: r.Chase++; break;
                case MeetAct.Spar: r.Spar++; break;
                case MeetAct.Lick: r.Lick++; break;
                case MeetAct.Cuddle: r.Cuddle++; break;
                case MeetAct.Romp: r.Romp++; break;
                case MeetAct.Sing: r.Sing++; break;
                case MeetAct.Board: r.Board++; break;
            }
        }

        /// <summary>Về nhà: bé hơi mệt theo số trò đã chơi, 2 bé thân thêm, bé vui lên theo số điểm thân vừa nhận.</summary>
        private static void VisitClosed(string id, string mine, string theirs)
        {
            Visiting = false;
            VisitReport r = _visit;
            _visit = null;
            FlushPassNews();
            FlushUnlockToast();
            FlushCareNews();
            if (r == null || r.Total == 0) return;
            var pets = _services.Get<PetService>();
            if (pets.HasPet)
                pets.Spend(NeedType.Energy, Mathf.Clamp(2f * (r.Chase + r.Spar + r.Romp) - 2f * r.Cuddle, 0f, 12f));
            FriendBond before = FriendRules.Level(Social.Find(id)?.Bond ?? 0);
            Social.Visited(id, r, (gained, err) =>
            {
                if (err != null)
                {
                    FriendToast("Chưa ghi được điểm thân: " + err);
                    return;
                }
                if (gained > 0 && pets.HasPet) pets.Care(NeedType.Mood, Mathf.Min(24f, 2f * gained));   // hết điểm thân trong ngày thì không cộng nữa: qua lại liên tục không làm bé vui mãi
                FriendBond now = FriendRules.Level(Social.Find(id)?.Bond ?? 0);
                FriendToast(now > before ? mine + " và " + theirs + " giờ là " + FriendRules.NameOf(now) + "!"
                          : gained > 0 ? mine + " và " + theirs + " thân nhau hơn (+" + gained + ")"
                          : mine + " chơi với " + theirs + " vui quá! Hôm nay 2 bé đã thân hết mức, mai lại qua nhé");
            });
        }
    }
}
