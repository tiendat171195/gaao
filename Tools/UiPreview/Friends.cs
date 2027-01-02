using System;
using System.Collections.Generic;
using System.Linq;
using PawAI.Core.Unity;
using PawAI.Garden.View;
using PawAI.Pet;
using PawAI.Walk.View;
using UnityEngine;

namespace UiPreview
{
    /// <summary>Bạn bè (GDD G103): danh sách, 1 người bạn, thêm bạn, nhắn tin, khiêu chiến, nút bấm lúc ở nhà bạn. Chữ chép theo SceneFlowFriends.</summary>
    public static partial class Program
    {
        public static FriendsPage SampleFriends(bool live) => new FriendsPage
        {
            Code = live ? "K7MP-2QXD" : null,
            Gate = live ? "Cổng vườn đang đóng · 2 người xin qua" : "Cổng vườn đang mở",
            Note = live ? null : "Bạn đang chơi không mạng, nên bạn bè ở đây là hàng xóm của game. Có máy chủ thì kết bạn được với người thật.",
            Asking = { new FriendRow { Id = "a", Name = "Chị Bống", Asking = true, Sub = "Bé Mochi, Adult · hàng xóm" } },
            Friends = live ? new List<FriendRow>
            {
                new FriendRow { Id = "b", Name = "Minh Khang", Online = true, Unread = 2, Sub = "Tối nay cho 2 bé đấu một trận không?" },
                new FriendRow { Id = "d", Name = "Một biệt danh dài hai mươi chữ", Sub = "Bé Bánh Bao, Teen · Mới quen" },
            } : new List<FriendRow>(),
            Near =
            {
                new FriendRow { Id = "home-7", Name = "Khoai2k9", Online = true, Unread = live ? 0 : 1, Sub = live ? "Bé Bơ, Teen · đang săn quái" : "Bé Bơ lên Adult rồi nè!" },
                new FriendRow { Id = "home-9", Name = "Mẹ Bống", Online = true, Sub = "Bé Tuyết, Adult · đang ở công viên" },
                new FriendRow { Id = "home-12", Name = "trang_hn", Sub = "Bé Mun, Child · Quen thân" },
            },
            Sent = { new FriendRow { Id = "e", Name = "Tiểu Gấu", Sub = "Chạm để rút lời mời" } },
            Around =
            {
                new FriendRow { Id = "home-31", Name = "Sen Mochi", Online = true, Sub = "Bé Mochi, Teen · đang leo tháp" },
                new FriendRow { Id = "home-44", Name = "Bảo Linh", Online = true, Sub = "Bé Gừng, Baby · đang ở vườn" },
            },
        };

        public static List<FriendTalkLine> SampleTalk() => new List<FriendTalkLine>
        {
            new FriendTalkLine { Event = true, Text = "Minh Khang dẫn bé qua chơi: rượt đuổi, liếm lông cho nhau." },
            new FriendTalkLine { Text = "Bé nhà bạn chạy nhanh dữ, Bơ đuổi hoài không kịp", When = "19:02" },
            new FriendTalkLine { Mine = true, Text = "Haha mai qua nữa nha", When = "19:03" },
            new FriendTalkLine { Event = true, Text = "Minh Khang thắng trận khiêu chiến!" },
            new FriendTalkLine { Text = "Tối nay cho 2 bé đấu một trận không? Lần này mình nhường cho đó, không thì tội nghiệp bé nhà bạn lắm", When = "20:15" },
            new FriendTalkLine { Mine = true, Text = "Ok!", When = "20:16" },
        };

        /// <summary>Lời hàng xóm lấy thẳng từ NeighbourTalk (G114), không chép tay.</summary>
        public static List<FriendTalkLine> SampleNearTalk()
        {
            var rng = new PawAI.Core.SeededRandom(4);
            var s = new PawAI.Online.TalkScene { Pet = "Tuyết", MyPet = "Mochi", Voice = PawAI.Online.TownVoice.Lively, Doing = PawAI.Online.TownDoing.Park, Stage = PawAI.Pet.EvolutionStage.Adult, Elo = 1064, Hour = 19.4 };
            var all = new List<FriendTalkLine>();
            int minute = 12;
            void Say(string t, bool mine)
            {
                if (!mine) s.Recent.Add(t);
                all.Add(new FriendTalkLine { Text = t, Mine = mine, When = "19:" + (minute++).ToString("00") });
            }
            Say(PawAI.Online.NeighbourTalk.Open(PawAI.Online.TalkOpen.AtPark, s, rng), false);
            foreach (string q in new[] { "Đang làm gì đó?", "Bé khỏe không?", "Bạn là người thật hả?" })
            {
                Say(q, true);
                Say(PawAI.Online.NeighbourTalk.Reply(q, s, rng), false);
            }
            return all;
        }

        public static void OpenFriend(Action<int> pick) => GardenUi.ShowChoice("Minh Khang", "Mochi và Bơ: Bạn thân (thêm 42 điểm thân nữa là lên bậc).\nĐang chơi · Elo 1180", new[]
        {
            "Qua nhà chơi · các bé gặp nhau ở vườn nhà Minh Khang", "Nhắn tin · 2 tin chưa đọc", "Khiêu chiến · đấu giao hữu, không tính Elo", "Hủy kết bạn", "Quay lại",
        }, pick, null, new[] { UiIcon.Home, UiIcon.Chat, UiIcon.Sword, UiIcon.Close, UiIcon.Back });

        /// <summary>2 lời xin qua chơi trong hòm thư (G116), chữ chép theo SceneFlowYard.VisitAsks.</summary>
        public static MailAsks SampleAsks(Action<string, bool> answer, params int[] minutes)
        {
            string[] names = { "Minh Khang", "Hàng xóm Khoai2k9", "Một biệt danh dài hai mươi chữ" }, pets = { "Bơ", "Bơ Lạc", "Bánh Bao" };
            return new MailAsks
            {
                List = () => minutes.Select((m, i) => new MailAsk { Id = "v" + i, Title = names[i] + " xin qua chơi", Sub = "Dắt theo bé " + pets[i], Left = () => "còn " + minutes[i] + " phút" }).ToList(),
                Answer = answer,
            };
        }

        /// <summary>Chạm cổng vườn (G116), chữ chép theo SceneFlowYard.OpenGate.</summary>
        public static void OpenGate(bool open, int asks, int guests, Action<int> pick)
        {
            var labels = new List<string>();
            var icons = new List<UiIcon>();
            void Add(string l, UiIcon i)
            {
                labels.Add(l);
                icons.Add(i);
            }
            if (open) Add("Đóng cổng", UiIcon.Lock);
            else
            {
                Add(asks + guests > 0 ? "Mở cổng · bạn bè qua lúc nào cũng được" : "Mở cổng", UiIcon.Home);
                if (asks > 0) Add("Xem lời xin · " + asks + " người đang chờ", UiIcon.Mail);
                if (guests > 0) Add("Tiễn khách về · các bé chơi nốt rồi về", UiIcon.Outing);
            }
            Add("Để sau", UiIcon.Close);
            string who = guests == 0 ? "" : "\nĐang có " + guests + " bé qua chơi.";
            GardenUi.ShowChoice(open ? "Cổng vườn đang mở" : "Cổng vườn đang đóng", (open ? "Bạn bè dắt bé qua chơi lúc nào cũng được, nhiều nhất 4 bé cùng lúc. Đóng cổng thì ai muốn qua phải gửi lời xin vào hòm thư của bạn."
                : "Ai muốn qua chơi thì gửi lời xin vào hòm thư của bạn, mỗi lời xin có hiệu lực 15 phút.") + who, labels.ToArray(), pick, null, icons.ToArray());
        }

        private static void GateHuds()
        {
            Garden("cong_mo", h => OpenGate(true, 0, 2, i => { }));
            Garden("cong_dong_vang", h => OpenGate(false, 0, 0, i => { }));
            Garden("cong_dong", h => OpenGate(false, 2, 1, i => { }));
            Garden("cong_thu", h => GardenUi.ShowMail(World(0).Mail, null, SampleAsks(null, 14, 6)));
            Garden("cong_khach", h => GardenUi.ShowGuest("Rủ bé Bơ chơi gì?", "Bé của Minh Khang", a => { }));
            Garden("cong_xin", h => GardenUi.ShowChoice("Minh Khang", "Mochi và Bơ: Bạn thân (thêm 42 điểm thân nữa là lên bậc).\nĐang chơi · Elo 1180", new[]
            {
                "Xin qua chơi · cổng nhà Minh Khang đang đóng", "Nhắn tin", "Khiêu chiến · đấu giao hữu, không tính Elo", "Hủy kết bạn", "Quay lại",
            }, i => { }, null, new[] { UiIcon.Mail, UiIcon.Chat, UiIcon.Sword, UiIcon.Close, UiIcon.Back }));
        }

        /// <summary>
        /// Vườn đang có 4 bé khách (G116). Ảnh nền 3d/cong_dongkhach.png = GardenShot -visit=0.9,0.3,8,khách=4 -size=1080x1920, ảnh "cung_luc"; bảng tên đặt đúng chỗ các bé đứng lúc đó.
        /// </summary>
        private static void CrowdHud() => Garden("cong_dongkhach", h =>
        {
            UnityEngine.Object.Destroy(h.gameObject);
            Camera cam = Camera.main;
            Vector3 was = cam.transform.position;
            Quaternion turn = cam.transform.rotation;
            float fov = cam.fieldOfView;
            cam.fieldOfView = 40f;
            cam.transform.rotation = Quaternion.Euler(50f, 0f, 0f);
            cam.transform.position = new Vector3(0.35f, 0.5f, -7.7f) - cam.transform.forward * 14.5f;
            VisitHud v = VisitHud.Create("Vườn nhà Minh Khang", "Kem và Bơ · Bạn thân · 5 bé");
            v.Say("Bơ nhìn kỹ cả bàn...");
            v.Who("Rủ bé Bơ · chạm bé khác để đổi");
            UiDump.Run(0.2f);
            (string tag, float x, float z)[] pets = { ("Bơ · Minh Khang", 1.25f, -5.45f), ("Mochi · Lan", 1.3f, -9.75f), ("Khoai · Tuấn", 2.15f, -9.2f), ("Tí · trang_hn (hàng xóm)", 0.14f, -8.09f) };
            for (int i = 0; i < pets.Length; i++)
            {
                v.Over.Tags.Add(i, pets[i].tag, false);
                Vector3 head = new Vector3(pets[i].x, 0.66f, pets[i].z), p = cam.WorldToScreenPoint(head);
                head = cam.ScreenPointToRay(new Vector3(p.x - 540f, p.y - 960f, 0f)).GetPoint(p.z);   // giao diện xem thử lấy gốc ở giữa màn
                v.Over.Tags.Place(i, cam, head, 30f);
            }
            v.Over.Tags.Pick(0);
            cam.transform.position = was;
            cam.transform.rotation = turn;
            cam.fieldOfView = fov;
        }, "3d/cong_dongkhach.png");

        private static void FriendHuds()
        {
            GateHuds();
            CrowdHud();
            Garden("ban_danhsach", h => GardenUi.ShowFriends(() => SampleFriends(true), new FriendsActs()));
            Garden("ban_hangxom", h => GardenUi.ShowFriends(() => SampleFriends(false), new FriendsActs()));
            Garden("ban_trong", h => GardenUi.ShowFriends(() => new FriendsPage { Code = "K7MP-2QXD" }, new FriendsActs()));
            Garden("ban_mot", h => OpenFriend(i => { }));
            Garden("ban_them", h => GardenUi.AskFriendCode((c, a) => a("Không có ai dùng mã này"), null));
            Garden("ban_chat", h => GardenUi.ShowFriendTalk("Minh Khang", null, () => 1, SampleTalk, t => true, 160, null));
            Garden("ban_chatmoi", h => GardenUi.ShowFriendTalk("Khoai2k9", "Hàng xóm của game · đang săn quái", () => 1, () => new List<FriendTalkLine>(), t => true, 160, null));
            Garden("ban_chathangxom", h => GardenUi.ShowFriendTalk("Mẹ Bống", "Hàng xóm của game · đang ở công viên", () => 1, SampleNearTalk, t => true, 160, null));
            Garden("ban_quanhday", h => GardenUi.ShowChoice("Sen Mochi", "Bé Mochi, Teen.\nHàng xóm của game · đang leo tháp · Elo 1064", new[] { "Kết bạn", "Quay lại" }, i => { }, new[] { true, true }, new[] { UiIcon.Heart, UiIcon.Back }));
            Garden("ban_moi_dau", h => GardenUi.ShowDuelAsk("Minh Khang khiêu chiến!", "Minh Khang và bé Bơ (Elo 1180) rủ bạn đấu giao hữu, không tính Elo.", 30f, "Nhận lời", () => { }, "Từ chối", () => { }));
            Garden("ban_cho_dau", h => GardenUi.ShowDuelAsk("Khiêu chiến Minh Khang", "Đã gửi lời mời, chờ Minh Khang trả lời...", 30f, null, null, "Thôi", () => { }));
            Garden("ban_tham", h =>
            {
                UnityEngine.Object.Destroy(h.gameObject);
                VisitHud v = VisitHud.Create("Vườn nhà Minh Khang", "Mochi và Bơ · Bạn thân");
                v.Say("Mochi rượt Bơ chạy quanh bãi cỏ!");
            });
            BoardHuds();
            Park("vien_dao", p => p.Note("Chạm bãi cỏ để dắt Mochi đi, chạm bé khác để rủ chơi"));
            Park("vien_noi", p => p.TogglePhrases());
            Park("vien_cho", p => p.TogglePlaces());
            Park("vien_ru", p => p.Invite("Bé Bơ rủ chơi rượt đuổi", 0.7f));
            Park("vien_be", p => p.ShowCard(new ParkCard { Title = "Rủ bé Bơ chơi gì?", Sub = "Bé của Minh Khang", Friend = "Kết bạn với Minh Khang" }));
            Park("vien_hangxom", p => p.ShowCard(new ParkCard { Title = "Rủ bé Mít chơi gì?", Sub = "Bé của Mẹ Bống · hàng xóm của game", Friend = "Kết bạn với Mẹ Bống" }));
            Park("vien_choi", p => p.Tell("Mochi rượt Bơ chạy quanh bãi cỏ!", true));
        }

        /// <summary>
        /// Cờ ca-rô lúc thăm vườn (G113): mây suy nghĩ trên đầu 2 bé. Ảnh nền: 3d/co_*.png = GardenShot -cpu -board=... góc at_-0.2_-5.45_0_50_12.5
        /// cỡ 1080x1920, nên máy quay ở đây đặt y như vậy để mây rơi đúng đầu bé. Chữ trong mây chỉ là ví dụ (máy này không chạy được LLM).
        /// </summary>
        private static void BoardHuds()
        {
            ThoughtBoard Cells(string nine, int mark, int look, bool chosen = false) => new ThoughtBoard
            {
                Cells = nine.Select(c => c == 'X' ? 1 : c == 'O' ? 2 : 0).ToArray(), Mark = mark, Look = look, Chosen = chosen,
            };
            BoardHud("co_khon", 0, new PetThought { Key = "board", Board = Cells("OO..X....", 1, 2, true) }, false, "Mochi thấy Bơ sắp thắng, chạy tới chặn!");
            BoardHud("co_kho", 0, new PetThought { Key = "board", Pics = { ThoughtPic.Ball } }, false, "Mochi đang nghĩ đâu đâu...");
            BoardHud("co_ai", 0, new PetThought { Key = "board", Board = Cells("X...O....", 1, 8) }, true, "Mochi nhìn kỹ cả bàn...");
            BoardHud("co_chu", 0, new PetThought { Key = "board", Board = Cells("X...O....", 1, 8, true), Words = "Góc này kẹp được bạn Bơ nè" }, false, "Mochi chọn một góc.");
            BoardHud("co_thang", 0, new PetThought { Key = "say", Words = "Con thắng rồi, mẹ thấy chưa" }, false, "Mochi thắng! Mochi 1, Bơ 0.");
        }

        private static void BoardHud(string name, int who, PetThought t, bool busy, string say) => Garden(name, h =>
        {
            UnityEngine.Object.Destroy(h.gameObject);
            Camera cam = Camera.main;
            Vector3 was = cam.transform.position;
            Quaternion turn = cam.transform.rotation;
            float fov = cam.fieldOfView;
            cam.fieldOfView = 40f;
            cam.transform.rotation = Quaternion.Euler(50f, 0f, 0f);
            cam.transform.position = new Vector3(-0.2f, 0.5f, -5.45f) - cam.transform.forward * 12.5f;
            VisitHud v = VisitHud.Create("Vườn nhà Minh Khang", "Mochi và Bơ · Bạn thân");
            v.Over.Nature(who, PawAI.Core.Unity.Prim.Hex(CoatLook.EyeHex[0]), Personality.Curious);
            v.Say(say);
            v.Over.Think(who, t, busy);
            Vector3 head = new Vector3(who == 0 ? -1.43f : 1.03f, 0.68f, -5.45f), p = cam.WorldToScreenPoint(head);
            head = cam.ScreenPointToRay(new Vector3(p.x - 540f, p.y - 960f, 0f)).GetPoint(p.z);   // giao diện xem thử lấy gốc ở giữa màn
            for (int i = 0; i < 40; i++) v.Over.TickCloud(who, cam, head, 1f / 20f);
            cam.transform.position = was;
            cam.transform.rotation = turn;
            cam.fieldOfView = fov;
        }, "3d/" + name + ".png");

        /// <summary>Công viên (G108). Bảng tên, câu nói đặt tại chỗ cố định thay cho vị trí trên đầu bé.</summary>
        private static void Park(string name, Action<ParkHud> then) => Garden(name, h =>
        {
            UnityEngine.Object.Destroy(h.gameObject);
            ParkHud p = ParkHud.Create(null);
            p.SetFade(0f, 0f, null);
            p.Status("3 người đang ở đây · 1 hàng xóm");
            for (int i = 0; i < 8; i++) p.SpotCount(i, i % 3);
            p.AddPet(1, "Bơ · Minh Khang", true);
            p.AddPet(2, "Mít · Mẹ Bống", false);
            p.Bubble(1, "Chơi với nhau không?");
            Camera cam = Camera.main != null ? Camera.main : new GameObject("Cam").AddComponent<Camera>();
            Vector3 At(float u, float v, float d)
            {
                float t = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * d * 2f;
                return cam.transform.position + cam.transform.forward * d + cam.transform.right * ((u - 1f) * t * cam.aspect) + cam.transform.up * ((v - 1f) * t);
            }
            then(p);
            UiDump.Run(0.3f);   // ở đây gốc giao diện nằm giữa màn (Unity thật nằm góc dưới trái) nên At lùi nửa màn
            p.PlacePet(1, cam, At(0.62f, 0.6f, 6f), 20f);
            p.PlacePet(2, cam, At(0.25f, 0.7f, 9f), 20f);
            p.PlaceSpot(2, cam, At(0.3f, 0.82f, 8f), true);
        });
    }
}
