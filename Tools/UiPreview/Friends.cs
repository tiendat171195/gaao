using System;
using System.Collections.Generic;
using PawAI.Core.Unity;
using PawAI.Garden.View;
using UnityEngine;

namespace UiPreview
{
    /// <summary>Bạn bè (GDD G102): danh sách, 1 người bạn, thêm bạn, nhắn tin, khiêu chiến, nút bấm lúc ở nhà bạn. Chữ chép theo SceneFlowFriends.</summary>
    public static partial class Program
    {
        public static FriendsPage SampleFriends(bool live) => new FriendsPage
        {
            Code = live ? "K7MP-2QXD" : null,
            Note = live ? null : "Bạn đang chơi không mạng, nên bạn bè ở đây là hàng xóm của game. Có máy chủ thì kết bạn được với người thật.",
            Asking = { new FriendRow { Id = "a", Name = "Chị Bống", Asking = true, Sub = "Bé Mochi, Trưởng thành" } },
            Friends =
            {
                new FriendRow { Id = "b", Name = "Minh Khang", Online = live, Unread = 2, Sub = "Tối nay cho 2 bé đấu một trận không?" },
                new FriendRow { Id = "c", Name = "Khoai2k9", Online = live, Sub = "Bé Bơ, Thiếu niên · Bạn thân" },
                new FriendRow { Id = "d", Name = "Một biệt danh dài hai mươi chữ", Sub = "Bé Bánh Bao, Thiếu niên · Mới quen" },
            },
            Sent = { new FriendRow { Id = "e", Name = "Tiểu Gấu", Sub = "Chạm để rút lời mời" } },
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

        public static void OpenFriend(Action<int> pick) => GardenUi.ShowChoice("Minh Khang", "Mochi và Bơ: Bạn thân (thêm 42 điểm thân nữa là lên bậc).\nĐang chơi · Elo 1180", new[]
        {
            "Qua nhà chơi · 2 bé gặp nhau ở vườn nhà Minh Khang", "Nhắn tin · 2 tin chưa đọc", "Khiêu chiến · đấu giao hữu, không tính Elo", "Hủy kết bạn", "Quay lại",
        }, pick, null, new[] { UiIcon.Home, UiIcon.Chat, UiIcon.Sword, UiIcon.Close, UiIcon.Back });

        private static void FriendHuds()
        {
            Garden("ban_danhsach", h => GardenUi.ShowFriends(() => SampleFriends(true), new FriendsActs()));
            Garden("ban_hangxom", h => GardenUi.ShowFriends(() => SampleFriends(false), new FriendsActs()));
            Garden("ban_trong", h => GardenUi.ShowFriends(() => new FriendsPage { Code = "K7MP-2QXD" }, new FriendsActs()));
            Garden("ban_mot", h => OpenFriend(i => { }));
            Garden("ban_them", h => GardenUi.AskFriendCode((c, a) => a("Không có ai dùng mã này"), null));
            Garden("ban_chat", h => GardenUi.ShowFriendTalk("Minh Khang", null, () => 1, SampleTalk, t => true, 160, null));
            Garden("ban_chatmoi", h => GardenUi.ShowFriendTalk("Khoai2k9", "Hàng xóm của game, trả lời bằng câu có sẵn", () => 1, () => new List<FriendTalkLine>(), t => true, 160, null));
            Garden("ban_moi_dau", h => GardenUi.ShowDuelAsk("Minh Khang khiêu chiến!", "Minh Khang và bé Bơ (Elo 1180) rủ bạn đấu giao hữu, không tính Elo.", 30f, "Nhận lời", () => { }, "Từ chối", () => { }));
            Garden("ban_cho_dau", h => GardenUi.ShowDuelAsk("Khiêu chiến Minh Khang", "Đã gửi lời mời, chờ Minh Khang trả lời...", 30f, null, null, "Thôi", () => { }));
            Garden("ban_tham", h =>
            {
                UnityEngine.Object.Destroy(h.gameObject);
                VisitHud v = VisitHud.Create("Vườn nhà Minh Khang", "Mochi và Bơ · Bạn thân");
                v.Say("Mochi rượt Bơ chạy quanh bãi cỏ!");
            });
        }
    }
}
