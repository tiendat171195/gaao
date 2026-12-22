namespace PawAI.Battle
{
    /// <summary>Lúc nào trùm mở miệng.</summary>
    public enum VillainCue { Enter = 0, PhaseTwo = 1, Enraged = 2, Won = 3, Fallen = 4 }

    /// <summary>
    /// Lời thoại của 10 trùm Leo tháp (22/12): bong bóng nhỏ trên đầu trùm, tự tan, không chặn màn. Mỗi trùm 1 giọng theo chủ đề khối; câu ngắn (≤ 2 dòng, \n = chỗ ngắt khi
    /// không vừa 1 dòng) và không nhắc tới loài, vì bản chỉ có Mèo thì trùm tầng 60–100 hiện là Mèo. Tầng thường im lặng.
    /// </summary>
    public static class VillainTalk
    {
        public const int MaxLength = 38;

        private static readonly string[][] Lines =
        {
            new[] { "Ai giẫm lên\nvườn nấm của ta?", "Các con nấm,\nra đây!", "Ta phun\ncho ngộp luôn!", "Về ngủ đi,\nbé con.", "Nấm của ta...\nhéo rồi..." },
            new[] { "Bước nhẹ thôi,\nkẻo dính vào ta!", "Tách ra nào,\nlũ nhờn con!", "Ọc ọc!\nTa nuốt chửng ngươi!", "Dính chặt\nrồi nhé!", "Ta... tan\nthành nước..." },
            new[] { "Ụt ịt!\nĐồi này của ta!", "Cả đàn đâu,\nhúc!", "Khói bốc lên\nmũi ta rồi!", "Về tập\nchạy thêm đi!", "Ụt...\nhúc trượt mất rồi..." },
            new[] { "Ngươi phá giấc ngủ\nngàn năm của ta.", "Pha lê,\nmọc lên!", "Càng vỡ,\nta càng sắc!", "Hang lại\nyên tĩnh rồi.", "Ánh sáng...\ntắt dần..." },
            new[] { "Nóng chưa?\nTa mới khởi động thôi!", "Núi lửa,\nthức dậy!", "Ta chảy tràn\ncả sân này!", "Nguội nhanh\nvậy sao?", "Ta...\nnguội mất rồi..." },
            new[] { "Khè... đầm này\nkhông có lối ra.", "Độc ngấm dần\nrồi đấy!", "Giờ ta\ncắn thật đây!", "Nằm nghỉ\ndưới bùn nhé.", "Bóng tối...\nbuông ta ra rồi?" },
            new[] { "Đứng im\nlà đóng băng đấy!", "Bão tuyết,\nnổi lên!", "Ta làm đông cứng\ncả tháp!", "Về sưởi ấm đi,\nbé con.", "Ấm quá...\ndễ chịu thật..." },
            new[] { "Cát sẽ xóa\ndấu chân ngươi!", "Bão cát,\ncuốn hết đi!", "Nhanh hơn nữa\nxem nào!", "Chậm quá,\nvề luyện thêm!", "Gió...\nđổi chiều rồi..." },
            new[] { "Ta gác cổng này.\nRút lui đi.", "Giờ ta mới\nđánh thật!", "Danh dự\nkhông cho ta lùi!", "Can đảm đấy.\nQuay lại sau nhé.", "Ngươi...\nxứng đáng đi tiếp." },
            new[] { "Trăm tầng,\nchỉ để gặp ta sao?", "Mọi hệ đều là\nbóng của ta!", "Đêm nay\nkhông có bình minh!", "Bóng đêm\ncòn dài lắm.", "Bình minh...\nlên rồi à..." },
        };

        /// <summary>Câu của trùm tầng này; null = tầng không có trùm (không nói).</summary>
        public static string Line(TowerFloor f, VillainCue cue) => f != null && f.Boss && f.Block >= 0 && f.Block < Lines.Length ? Lines[f.Block][(int)cue] : null;
    }
}
