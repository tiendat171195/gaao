using System;
using System.Collections.Generic;
using PawAI.Core;
using PawAI.Core.Unity;
using PawAI.Economy;
using PawAI.Garden;
using PawAI.Garden.View;
using PawAI.Pet;
using UnityEngine;

namespace UiPreview
{
    /// <summary>Battle pass, bảng điểm danh, hòm thư (GDD G92, G93), dựng bằng đúng service + UI của game.</summary>
    public static partial class Program
    {
        internal sealed class PassWorld
        {
            public ManualTimeProvider Time;
            public EventBus Bus = new EventBus();
            public PetService Pets;
            public GameCalendar Calendar;
            public EconomyService Coins;
            public ShopService Shop;
            public GemWallet Gems;
            public NoticeService Mail;
            public PassService Pass;
            public DailyService Daily;
        }

        /// <summary>Người chơi mẫu: ngày thứ `day` của Mùa 1, `points` điểm.</summary>
        internal static PassWorld World(int points, int gems = 0, bool vip = false, int day = 18, int season = 1)
        {
            Features.Reset();
            var w = new PassWorld { Time = new ManualTimeProvider(GameDay.StartUtc(GameDay.Parse(PassConfig.SeasonOne) + (season - 1) * PassConfig.SeasonDays + day - 1).AddHours(4.7)) };
            GameConfig cfg = GameConfig.CreateDefault();
            w.Pets = new PetService(w.Time, new SeededRandom(3), new InMemorySaveService(new NewtonsoftSerializer()), w.Bus, cfg);
            w.Pets.LoadOrCreate("Mochi");
            w.Pets.Daily.Salt = 12345;
            w.Calendar = new GameCalendar(w.Pets, w.Time);
            var health = new HealthService(w.Pets, w.Time, cfg);
            w.Coins = new EconomyService(w.Pets, new MockAdService(1f), w.Time, w.Bus, cfg, null, w.Calendar.Clock);
            w.Shop = new ShopService(w.Pets, health, w.Coins, w.Time, w.Bus, cfg, null, w.Calendar.Clock, 5);
            w.Gems = new GemWallet(w.Pets, w.Bus);
            w.Mail = new NoticeService(w.Pets, w.Time, w.Bus);
            w.Pass = new PassService(w.Pets, w.Calendar, w.Time, w.Bus, w.Coins, w.Shop, w.Gems, w.Mail);
            w.Daily = new DailyService(w.Pets, w.Time, w.Bus, w.Coins, GardenLayout.CreateDefault(), toLocal: w.Calendar.Clock);
            w.Pets.Daily.LastLoginDay = GameDay.Key(w.Calendar.Today - 1);
            w.Pets.Daily.Streak = 2;
            if (points > 0) w.Pass.AddPointsForDebug(points);
            if (gems > 0) w.Gems.Refund(gems, "mẫu");
            if (vip) w.Pass.BuyVip();
            return w;
        }

        internal static List<Notice> SampleNotices(DateTime now) => new List<Notice>
        {
            new Notice { Id = "3", Title = "Bảo trì máy chủ tối nay", AtUtc = now.AddHours(-2), Body = "Máy chủ nghỉ từ 23:00 tới 23:30 tối nay để nâng cấp.\nLúc đó đấu 1vs1 với người thật tạm dừng, chăm bé và các phần khác vẫn chơi bình thường.\nTiến độ của bạn không bị ảnh hưởng." },
            new Notice { Id = "2", Title = "Bản mới: battle pass và album ảnh", AtUtc = now.AddDays(-3), Body = "Bản này có battle pass theo mùa, bảng điểm danh tự mở mỗi sáng và album ảnh của bé." },
        };

        private static GardenUi.PassActions Acts(PassWorld w) => new GardenUi.PassActions { BuyVip = () => { }, TopUp = () => { }, Gems = () => w.Gems.Gems };

        private static readonly List<GemPack> SamplePacks = new List<GemPack> { new GemPack { Gems = 50, Price = "49.000 ₫" }, new GemPack { Gems = 110, Price = "99.000 ₫" }, new GemPack { Gems = 240, Price = "199.000 ₫" } };

        private static void PassHuds()
        {
            for (int s = 2; s <= 4; s++)
            {
                int season = s;
                Garden("pass_mua" + s, h => { PassWorld w = World(640, 130, false, 9, season); GardenUi.ShowPass(w.Pass, w.Daily, Acts(w)); });
            }
            Garden("pass_nap", h => GemCards.Packs(40, SamplePacks, null, false, i => { }, new GemNeed { Cost = PassConfig.VipGems, What = "mở VIP mùa 1" }));
            void Do(PassWorld w, params QuestKind[] kinds)
            {
                foreach (IReadOnlyList<PassMission> l in new[] { w.Pass.Daily, w.Pass.Weekly })
                    for (int i = 0; i < l.Count; i++)
                        if (i % 2 == 0) l[i].Progress = i == 0 ? l[i].Target : l[i].Target / 2;
            }
            Garden("pass_menu", h => OpenMenu(h.MailButton));
            Garden("pass_qua", h =>
            {
                PassWorld w = World(1240, 130);
                for (int i = 1; i <= 9; i++) w.Pass.Claim(i, false, out _);
                GardenUi.ShowPass(w.Pass, w.Daily, Acts(w));
            });
            Garden("pass_vip", h =>
            {
                PassWorld w = World(1240, 130, true);
                for (int i = 1; i <= 10; i++)
                {
                    w.Pass.Claim(i, false, out _);
                    w.Pass.Claim(i, true, out _);
                }
                GardenUi.ShowPass(w.Pass, w.Daily, Acts(w));
            });
            Garden("pass_moi", h => { PassWorld w = World(0, 0, false, 1); GardenUi.ShowPass(w.Pass, w.Daily, Acts(w)); });
            Garden("pass_cuoi", h => { PassWorld w = World(3000, 130, true); GardenUi.ShowPass(w.Pass, w.Daily, Acts(w)); UiDump.Run(0.6f); UiTap.TapText("Nhận hết 46 phần quà"); });
            Garden("pass_nhiemvu", h =>
            {
                PassWorld w = World(1240, 130);
                Do(w);
                GardenUi.ShowPass(w.Pass, w.Daily, Acts(w), GardenUi.PassTab.Missions);
            });
            Garden("pass_diemdanh", h => { PassWorld w = World(1240); GardenUi.ShowPass(w.Pass, w.Daily, Acts(w), GardenUi.PassTab.CheckIn); });
            Garden("pass_mua", h => { PassWorld w = World(1240, 130); GardenUi.ShowVipOffer(w.Pass, w.Gems.Gems, i => { }); });
            Garden("pass_muatre", h => { PassWorld w = World(1240, 140, false, 30); GardenUi.ShowVipOffer(w.Pass, w.Gems.Gems, i => { }); });
            Garden("diemdanh", h => GardenUi.ShowCheckIn(World(0).Daily));
            Garden("hopthu", h =>
            {
                PassWorld w = World(1430, 130, false, 30);
                w.Mail.Receive(SampleNotices(w.Time.UtcNow));
                w.Pass.BuyVip();
                w.Time.Advance(TimeSpan.FromDays(8));
                w.Pass.Refresh();
                w.Mail.MarkRead("s:2");
                GardenUi.ShowMail(w.Mail);
            });
            Garden("hopthu_doc", h =>
            {
                PassWorld w = World(0);
                w.Mail.Receive(SampleNotices(w.Time.UtcNow));
                GardenUi.ShowMail(w.Mail, "s:3");
            });
            Garden("hopthu_trong", h => GardenUi.ShowMail(World(0).Mail));
        }
    }
}
