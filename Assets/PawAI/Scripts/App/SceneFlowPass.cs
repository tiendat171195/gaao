using System;
using System.Collections.Generic;
using PawAI.Core;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Economy;
using PawAI.Garden;
using PawAI.Garden.View;
using PawAI.Online;
using PawAI.Pet;
using UnityEngine;

namespace PawAI.App
{
    /// <summary>
    /// Battle pass, điểm danh, hòm thư (GDD G92, G93; Dat 26/12: "Làm phần battle pass (có free và vip) thay cho hộp thư điểm danh, hộp thư giờ sẽ chứa thông báo thật...
    /// Phần điểm danh tự động hiện lúc vào game lần đầu tiên trong ngày"). Luật ở PassService / DailyService / NoticeService, thẻ ở GardenUi.
    /// </summary>
    public static partial class SceneFlow
    {
        private static bool _passHooked;
        private static readonly List<string> _passNews = new List<string>();
        private static float _checkInWait;

        private static void HookPass()
        {
            _checkInWait = 1.6f;   // để người chơi thấy vườn + bé trước đã
            if (_passHooked) return;
            _passHooked = true;
            var bus = _services.Get<EventBus>();
            bus.Subscribe<PassPointsWon>(e =>
            {
                _passNews.Add(e.What + ": +" + e.Points + " điểm" + (e.LevelUp ? ", lên mốc " + e.Level : ""));
                if (!InFight) FlushPassNews();
            });
            bus.Subscribe<SaveFixed>(e =>   // thư mới tự có 1 dòng báo nhỏ (bên dưới), không mở thẻ nào chặn màn hình
            {
                if (_services.TryGet(out NoticeService mail))
                    mail.Post("fix" + DateTime.UtcNow.Ticks, "Máy chủ chỉnh lại vài con số",
                              "Máy chủ tính lại những gì bạn chơi từ lần gửi trước, thấy vài chỗ không khớp nên đã chỉnh:\n\n" + string.Join("\n", e.Lines) +
                              "\n\nNhững thứ khác giữ nguyên. Nếu bạn thấy không đúng, chụp lại thư này kèm tên tài khoản trong Cài đặt rồi gửi cho chúng tôi.");
            });
            bus.Subscribe<NewerSaveFound>(e => _careToasts.Insert(0, "Máy chủ có bản chơi mới hơn bản trên máy này. Đóng game rồi mở lại để chơi tiếp bản đó"));
            bus.Subscribe<NoticesChanged>(e =>
            {
                if (e.Fresh > 0 && !Guiding && AtGarden && !GardenUi.IsOpen && !_inCeremony) GardenUi.Toast("Hòm thư có " + e.Fresh + " thư mới", 3f);
            });
        }

        /// <summary>Báo điểm battle pass vừa có; đang đấu / đi dạo thì gom lại, về vườn mới báo.</summary>
        private static void FlushPassNews()
        {
            if (_passNews.Count == 0 || Garden == null || Guiding) return;   // đang học hướng dẫn: gom lại, xong mới báo (FlushCareNews gọi mỗi giây)
            GardenUi.Toast("Battle pass · " + string.Join(" · ", _passNews), Mathf.Min(6f, 2.6f + _passNews.Count));
            _passNews.Clear();
        }

        /// <summary>Có battle pass không; `waiting` = có quà mốc hoặc quà điểm danh chờ nhận (chấm đỏ).</summary>
        private static bool PassWaiting(out bool waiting)
        {
            waiting = _services.TryGet(out DailyService daily) && daily.GiftReady;
            if (!Features.BattlePass || !_services.TryGet(out PassService pass)) return false;
            waiting |= pass.Waiting > 0;
            return true;
        }

        private static bool MailWaiting => VisitAsked || _services.TryGet(out NoticeService mail) && mail.Unread > 0;

        /// <summary>
        /// Lần vào vườn đầu tiên trong ngày (hoặc đang chơi mà qua 6 giờ sáng, hoặc mở lại app sang ngày mới): bảng điểm danh tự mở, đúng 1 lần.
        /// Đang mở thẻ khác, đang học hướng dẫn, chọn mèo, lễ tiến hóa thì chờ xong mới mở. Gọi 4 lần / giây khi đang nhìn vườn.
        /// </summary>
        private static void TickCheckIn()
        {
            if ((_checkInWait -= 0.25f) > 0f) return;
            _checkInWait = 0f;
            if (!_services.TryGet(out DailyService daily) || !daily.ShouldShow) return;
            if (GardenUi.IsOpen || ActionMenu.IsOpen || _inCeremony || Garden.InOpeningHatch || _services.Get<PetService>().IsEggReady) return;
            if (Guiding || _passNews.Count > 0 || _careToasts.Count > 0 || Time.unscaledTime < _careToastFree) return;   // tin gom lúc học hướng dẫn báo xong đã
            daily.MarkShown();
            GardenUi.ShowCheckIn(daily);
        }

        public static void OpenCheckIn()
        {
            if (Garden == null || InFight || !_services.TryGet(out DailyService daily)) return;
            daily.MarkShown();
            GardenUi.ShowCheckIn(daily);
        }

        public static void OpenPass(GardenUi.PassTab tab = GardenUi.PassTab.Rewards)
        {
            if (Garden == null || InFight || !Features.BattlePass) return;
            TipDone(TipId.Daily);
            TutorialDid(TutorialSignal.MailOpened);
            ShowPass(tab, false);
        }

        private static void ShowPass(GardenUi.PassTab tab, bool fresh)
        {
            var gems = _services.Get<IGemWallet>();
            GardenUi.ShowPass(_services.Get<PassService>(), _services.Get<DailyService>(), new GardenUi.PassActions
            {
                BuyVip = OfferVip,
                PickStone = () => PickGiftStone(() => OpenPass()),
                Gems = () => gems.Gems,
                TopUp = GemsShown ? () => OpenGems(() => OpenPass()) : (Action)null,
            }, tab, fresh);
        }

        /// <summary>Mua VIP: đủ Ngọc thì hỏi lại rồi trừ, thiếu thì sang thẻ nạp rồi quay lại (<see cref="VipFlow"/>).</summary>
        private static void OfferVip() => new VipFlow
        {
            Pass = _services.Get<PassService>(), Gems = _services.Get<IGemWallet>(), Sells = () => GemsShown, TopUp = OpenGems,
            Back = fresh => ShowPass(GardenUi.PassTab.Rewards, fresh), Bought = () => Sfx.Play(SoundId.Treasure, 0.5f),
        }.Open();

        /// <summary>Chạm hòm thư (ngoài vườn hoặc trong menu chân mèo): thư của đội làm game + thư của game.</summary>
        public static void OpenMail(string open = null)
        {
            if (Garden == null || InFight) return;
            TipDone(TipId.Daily);
            TutorialDid(TutorialSignal.MailOpened);
            GardenUi.ShowMail(_services.Get<NoticeService>(), open, VisitAsks());
        }
    }
}
