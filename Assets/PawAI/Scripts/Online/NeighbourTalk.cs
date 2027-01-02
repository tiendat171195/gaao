using System;
using System.Collections.Generic;
using System.Text;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Online
{
    /// <summary>Người hàng xóm đang nhắn tin: họ là ai, bé ra sao, đang làm gì lúc này. Câu nào kể chuyện cũng lấy từ đây nên luôn khớp với thứ người chơi thấy trong game.</summary>
    public sealed class TalkScene
    {
        public string Pet, MyPet;
        public TownVoice Voice;
        public TownDoing Doing;
        public EvolutionStage Stage;
        public FriendBond Bond;
        public int Elo;

        /// <summary>Giờ Việt Nam 0..24.</summary>
        public double Hour;

        /// <summary>Mấy câu gần nhất của chính họ: không nói lại.</summary>
        public List<string> Recent = new List<string>();
    }

    /// <summary>Họ tự nhắn trước vì chuyện gì.</summary>
    public enum TalkOpen { Hello = 0, Daily = 1, StageUp = 2, AtPark = 3, WantDuel = 4, Missed = 5, AfterVisit = 6, AfterTheyLost = 7, AfterTheyWon = 8, AfterDraw = 9, NewFriend = 10, Accepted = 11 }

    /// <summary>
    /// Hàng xóm nhắn tin (GDD G114): bắt ý trong tin của bạn rồi trả lời theo đúng lúc đó (họ đang ở đâu, bé mấy tuổi, mấy giờ), mỗi người một giọng.
    /// Đây là lời của chủ nhà hàng xóm, không phải lời của bé. Luật cứng:
    ///  * hỏi có phải người thật không thì nói thật là hàng xóm của game;
    ///  * không bao giờ nhắc chuyện nạp, mua, VIP; không xin và không cho số điện thoại, địa chỉ; không tán tỉnh;
    ///  * ai nói tới chuyện tự làm đau mình thì không đùa, chỉ tới người giúp được.
    /// </summary>
    public static class NeighbourTalk
    {
        private sealed class Topic
        {
            public string[] Keys;
            public Func<TalkScene, string[]> Says;

            /// <summary>Nói nguyên văn, không thêm bớt theo giọng.</summary>
            public bool Plain;
        }

        private static Topic T(string[] keys, params string[] says) => new Topic { Keys = keys, Says = _ => says };
        private static Topic T(string[] keys, Func<TalkScene, string[]> says) => new Topic { Keys = keys, Says = says };
        private static Topic P(string[] keys, params string[] says) => new Topic { Keys = keys, Says = _ => says, Plain = true };
        private static string[] A(params string[] says) => says;

        /// <summary>Xét lần lượt từ trên xuống: chuyện nghiêm túc trước, chuyện phiếm sau.</summary>
        private static readonly Topic[] Topics =
        {
            P(new[] { "tự tử", "muốn tự tử", "tự sát", "muốn chết", "tự hại", "không muốn sống", "chết quách", "rạch tay", "tự làm đau" },
              "Mình chỉ là hàng xóm trong game nên không giúp được chuyện lớn vậy, mà mình lo cho bạn. Bạn gọi ngay cho người bạn tin nhé, nguy cấp thì 115, dưới 18 tuổi thì 111."),
            P(new[] { "người thật", "là bot", "bot", "robot", "người máy", "là máy", "máy à", "máy hả", "ai à", "ai hả", "là ai", "con ai", "chatgpt", "npc", "ảo", "acc ảo", "fake", "trí tuệ nhân tạo", "do game", "thật hay ảo", "thật hay giả", "thật hay máy" },
              "Mình là hàng xóm do game tạo ra, không phải người thật đâu nha. Mà bé {pet} với {mypet} chơi với nhau thì vui thật!",
              "Không phải người thật đâu, mình là hàng xóm của game. Cửa vườn nhà {pet} thì lúc nào cũng mở nha.",
              "Nói thật nè: mình là nhân vật của game, ở nhà kế bên thôi. Bạn cứ dẫn {mypet} qua chơi nha."),
            T(new[] { "bé mấy tuổi", "bé bao nhiêu tuổi", "bé nhiêu tuổi", "bé bao lớn", "bé mấy ngày" }, HowBig),
            P(new[] { "số điện thoại", "sđt", "sdt", "zalo", "facebook", "fb", "insta", "tiktok", "địa chỉ", "sống ở đâu", "nhà ở đâu", "quê ở đâu", "ở tỉnh nào", "ở thành phố nào", "ngoài đời", "gặp mặt", "mấy tuổi", "bao nhiêu tuổi", "nhiêu tuổi", "số phone", "link" },
              "Mình chỉ ở trong game thôi nên không có mấy cái đó. Mà bạn cũng đừng gửi số điện thoại hay địa chỉ cho ai trong game nha.",
              "Mình là hàng xóm trong game nên ngoài đời không gặp được đâu. Muốn gặp thì dẫn {mypet} qua vườn nhà {pet} nha."),
            P(new[] { "nạp", "ngọc", "vip", "mua gói", "tiền thật", "thẻ cào" },
              "Mấy chuyện đó mình không rành, mình chỉ lo cho bé {pet} ăn ngủ thôi. Không có vẫn chơi vui mà.",
              "Mình không biết gì về chuyện đó đâu, hỏi mình chuyện bé mèo thì được nha."),
            P(new[] { "người yêu", "hẹn hò", "crush", "cưới", "yêu bạn", "yêu em", "yêu anh", "hôn", "sexy", "nude" },
              "Thôi mình chỉ nói chuyện mèo thôi nha. Bé {pet} đang gãi cửa đòi chơi nè.",
              "Chuyện đó thì không nha, mình chỉ là hàng xóm trong game. Kể mình nghe {mypet} hôm nay sao rồi đi."),
            P(new[] { "đồ ngu", "ngu quá", "ngu thế", "ngu vậy", "cút", "đồ điên", "đm", "dm", "vcl", "vl", "cc", "đồ khùng", "óc chó", "im đi" },
              "Nói nhẹ nhàng với nhau thôi nha, {pet} nghe thấy là cụp tai đó.", "Ơ, bình tĩnh nào. Hít một hơi rồi ra vuốt {mypet} cái đi."),

            T(new[] { "đang làm gì", "làm gì đó", "làm gì đấy", "làm gì vậy", "làm gì thế", "làm j", "đang đâu", "ở đâu", "đang chơi gì" }, WhatNow),
            T(new[] { "công viên" }, s => s.Doing == TownDoing.Park ? A("Mình đang ở công viên luôn nè, ra đi!", "Ra liền đi, {pet} đang chạy vòng vòng quanh đài phun nước.")
                                                                  : A("Lát nữa mình cũng dắt {pet} ra. Bé mê cái bạt nhún lắm.", "Công viên chiều tối đông vui lắm, sáng sớm thì mát.")),
            T(new[] { "khiêu chiến", "đấu", "thách", "pk", "solo", "1vs1", "so găng" },
              s => s.Stage < EvolutionStage.Teen ? A("Bé {pet} còn nhỏ xíu, chưa ra sân được. Chờ bé lớn nha!", "{pet} mới {stage} thôi, để bé lớn thêm chút rồi đấu.")
                                                 : A("Chơi luôn! Bấm Khiêu chiến đi, {pet} khởi động rồi.", "Thua không được dỗi nha!", "Nhào vô! Elo mình {elo} thôi, nhẹ tay nha.", "Được, mà {pet} dạo này lên tay lắm đó.")),
            T(new[] { "qua chơi", "sang chơi", "qua nhà", "sang nhà", "thăm", "ghé", "nhà mình chơi", "nhà tui chơi" },
              "Cửa vườn mở sẵn, dẫn {mypet} qua chơi nha!", "Qua đi, {pet} đang ngóng bạn nó kìa.", "Ừa, lát {pet} dậy là hai đứa quậy banh vườn."),
            T(new[] { "rượt", "đuổi bắt", "đánh nhau", "liếm", "ôm nhau" }, "Hai đứa nó mà gặp nhau là chạy không ngừng luôn.", "{pet} về nhà mệt lăn ra ngủ, vui lắm.", "Coi chừng {pet} cào trộm {mypet} nha, nó hay đùa dai."),
            T(new[] { "elo", "rank", "hạng", "bậc", "top" },
              s => s.Stage < EvolutionStage.Teen ? A("{pet} chưa đủ lớn để đấu, mình chưa có hạng gì hết.") : A("Mình đang {elo} Elo thôi, lên rồi lại tuột.", "{elo} Elo nè. Mới thua một trận đau.", "Khoảng {elo}, đấu cho vui là chính.")),
            T(new[] { "giai đoạn", "tiến hóa", "lớn chưa", "lớn tới đâu", "baby", "child", "teen", "adult", "ultimate", "cấp mấy" }, HowBig),
            T(new[] { "tên gì", "tên bé", "bé tên", "bạn tên" }, "Bé nhà mình tên {pet} đó.", "{pet}! Gọi là nó chạy tới liền, trừ lúc ngủ."),
            T(new[] { "ngủ", "khuya", "buồn ngủ", "g9", "ngu ngon", "buon ngu", "di ngu" },
              s => s.Hour >= 20.5 || s.Hour < 4 ? A("{pet} cũng ngáp ngắn ngáp dài rồi. Ngủ ngon nha!", "Ngủ sớm đi, mai cho 2 bé chơi tiếp.", "Ừ, khuya rồi. Bé {mypet} ngủ chưa?")
                                                : A("Giờ này mà ngủ hả, sướng ghê. {pet} cũng vừa dậy.", "{pet} ngủ trưa xong tỉnh như sáo luôn.")),
            T(new[] { "ăn", "đói", "cá", "hạt", "pate", "cơm" }, "{pet} vừa xơi hết tô hạt, giờ nằm lăn ra rồi.", "Nghe tới ăn là {pet} chạy tới liền.", "{pet} kén ăn lắm, có cá là hết tô, không có thì ngó rồi đi.",
              "Cho {mypet} ăn chưa? Nhà mình cứ tới bữa là {pet} ngồi canh tô."),
            T(new[] { "tắm", "dơ", "bẩn" }, "{pet} ghét tắm lắm, mỗi lần tắm là một trận chiến.", "Tắm xong nhớ lau khô nha, {pet} có lần rũ nước ướt hết người mình."),
            T(new[] { "ốm", "bệnh", "sốt" }, "Ôi, cho bé nghỉ nhiều rồi uống thuốc nha. Mau khỏe!", "Thương quá. Khỏi rồi lại qua chơi nhé.", "{pet} từng ốm một trận, mình chăm kỹ hai ngày là khỏe lại à."),
            T(new[] { "trồng", "rau", "tưới", "dâu", "bí ngô", "cà rốt", "vườn" }, "Luống dâu nhà mình mới ra trái, {pet} rình suốt.", "Nhớ tưới đều nha, mình quên một bữa là cây héo queo.", "Vườn bên đó hoa nở chưa? Bên mình bướm nhiều lắm."),
            T(new[] { "săn", "quái", "heo rừng", "tháp", "boss" }, s => s.Doing == TownDoing.Hunt || s.Doing == TownDoing.Tower ? A("Đang đánh dở nè, con này lì quá.", "Chờ xíu, mình qua màn này đã.") : A("Mình kẹt một màn hoài, chắc phải tập né nhiều hơn.", "{pet} gặp quái là xù lông, mà đánh cũng ra gì lắm.")),
            T(new[] { "mưa", "nắng", "nóng", "lạnh", "tuyết" }, "Trời này {pet} chỉ muốn cuộn tròn trong chòi.", "{pet} mê ngồi ngó mưa lắm, cả tiếng không nhúc nhích.", "Nóng quá là {pet} ra hồ nghịch nước."),
            T(new[] { "buồn", "chán", "khóc", "mệt", "stress", "áp lực", "cô đơn" }, "Ôm {mypet} một cái đi, hồi mình mệt cũng hay làm vậy. Có gì kể mình nghe nha.", "Nghỉ một chút nha, hôm nay vậy là đủ rồi.", "Thương. Dẫn {mypet} ra hồ ngồi ngắm cá cho nhẹ đầu đi."),
            T(new[] { "sinh nhật", "năm mới", "tết", "giáng sinh", "noel", "trung thu" }, "Chúc bạn với {mypet} thật nhiều niềm vui nha!", "Vui quá! {pet} cũng chúc {mypet} ăn ngon ngủ kỹ."),
            T(new[] { "thi", "học bài", "bài tập", "đi học", "đi làm", "công việc", "họp" }, "Cố lên nha! Xong việc rồi về chơi với {mypet}.", "Lo việc trước đi, {mypet} chờ được mà."),
            T(new[] { "dễ thương", "cute", "đẹp", "xinh", "đáng yêu" }, "Cảm ơn nha! {mypet} nhà bạn cũng dễ thương mà.", "Nghe khen là {pet} vểnh râu lên liền.", "Hai đứa đứng cạnh nhau nhìn cưng muốn xỉu."),
            T(new[] { "giỏi", "ghê", "đỉnh", "xịn", "hay quá", "chúc mừng" }, "Cũng nhờ {pet} chăm ăn đó.", "Hên thôi à.", "Cảm ơn nha, vui cả ngày luôn!"),
            T(new[] { "cảm ơn", "cám ơn", "thank", "thanks", "tks" }, "Có gì đâu nè!", "Hàng xóm với nhau mà.", "Khách sáo ghê."),
            T(new[] { "xin lỗi", "sorry" }, "Không sao đâu nha.", "Có gì đâu mà xin lỗi, {pet} quên liền à."),
            T(new[] { "tạm biệt", "bye", "pp", "đi nha", "off", "mai gặp", "hẹn gặp" }, "Bye nha, mai gặp!", "Ừa, đi cẩn thận. {pet} vẫy đuôi chào kìa.", "Gặp lại sau nha!"),
            T(new[] { "khỏe không", "sao rồi", "thế nào", "ổn không" }, "Khỏe re! {pet} mới chạy mấy vòng quanh vườn xong.", "{pet} khỏe, chỉ có mình là mệt vì chạy theo nó.", "Vẫn ổn. {mypet} dạo này sao?"),
            T(new[] { "chào", "hello", "hi", "alo", "ê", "hế lô", "hey" },
              s => s.Hour < 10.5 && s.Hour >= 4 ? A("Chào buổi sáng! {mypet} dậy chưa?", "Sáng vui nha! {pet} đòi ăn từ 6 giờ.")
                 : s.Hour >= 18 ? A("Chào bạn! Hôm nay {mypet} ngoan không?", "Chào hàng xóm! Tối nay rảnh không, cho hai bé chơi.")
                 : A("Chào bạn! Hôm nay bé khỏe không?", "Chào hàng xóm! Vườn bên đó hoa nở chưa?")),
            T(new[] { "haha", "hihi", "hehe", "kkk", "kaka", "=))", ":))" }, "Haha, {pet} nghe tiếng cười cũng ngó qua kìa.", "Cười gì dữ vậy, kể nghe với!"),
            T(new[] { "ok", "oke", "okie", "ừ", "ừa", "uk", "dạ", "vâng" }, "Chốt vậy nha!", "Ok nè.", "Vậy đi ha."),
        };

        private static readonly string[] Small =
        {
            "Hihi, {pet} nghe tiếng tin nhắn là vểnh tai lên.", "Ừa! Bữa nào cho 2 bé rượt nhau một trận nữa đi.", "Nãy {pet} đuổi bướm té lăn cù, cười quá trời.", "Chờ xíu, {pet} đang nằm đè lên tay mình nè.",
            "Nghe vui ghê. Kể thêm đi!", "Vậy hả? Hồi {pet} nhỏ cũng y chang.", "Ừ, để mình nghĩ đã. {pet} cứ dụi đầu hoài không tập trung được.", "Chuyện đó mình chưa nghe luôn đó.",
        };

        private static readonly string[] Asked = { "Câu này khó ghê, để mình hỏi {pet} đã.", "Mình cũng không chắc nữa. {mypet} thì sao?", "Chắc vậy đó. Mà sao bạn hỏi vậy?", "Hmm, mình chịu luôn." };
        private static readonly string[] Close = { "{pet} cứ ra hàng rào ngóng {mypet} hoài đó.", "Hai đứa nó giờ thân như anh em rồi ha.", "Có {mypet} ở kế bên vui hẳn ra." };

        private static string[] HowBig(TalkScene s) => s.Stage == EvolutionStage.Ultimate
            ? A("{pet} lên {stage} rồi, nhìn oai lắm mà vẫn đòi bế.", "{stage} rồi đó. Nuôi lâu mới thấy thương.")
            : A("{pet} đang {stage}, ăn khỏe lắm.", "Đang {stage}. Chăm đều là lớn à.", "{stage} thôi, mình ngóng bé lớn từng ngày.");

        private static string[] WhatNow(TalkScene s)
        {
            switch (s.Doing)
            {
                case TownDoing.Garden: return A("Đang ở vườn chăm {pet} nè. Bạn thì sao?", "Mình đang chải lông cho {pet}.", "Tưới mấy luống rau, {pet} chạy theo phá.");
                case TownDoing.Park: return A("Đang dắt {pet} ở công viên, ra chơi không?", "Ở công viên nè, {pet} đang chiếm cái bạt nhún.");
                case TownDoing.Hunt: return A("Đang đi săn quái với {pet}, màn này khó quá.", "Săn quái nè, xíu xong mình nhắn.");
                case TownDoing.Arena: return A("Đang đấu 1vs1, tay run quá trời.", "Mình đang ở đấu trường, {pet} hăng lắm.");
                case TownDoing.Tower: return A("Đang leo tháp, kẹt một tầng hoài.", "Leo tháp nè, {pet} còn hăng hơn mình.");
                case TownDoing.Walk: return A("Đang dắt {pet} đi dạo ngắm cảnh.", "Đi dạo nè, mát lắm.");
                default: return A("Mình đang bận tay xíu, lát vào chơi với {pet} sau.", "Đang lo việc nhà thôi, {pet} thì ngủ.");
            }
        }

        private static string[] Opening(TalkOpen why, TalkScene s)
        {
            switch (why)
            {
                case TalkOpen.Hello:
                    return s.Hour >= 4 && s.Hour < 10.5 ? A("Sáng nay {pet} dậy trước mình luôn. {mypet} dậy chưa?", "Chào buổi sáng nha!", "Mới sáng mà {pet} đã chạy khắp vườn rồi.")
                         : s.Hour >= 10.5 && s.Hour < 14 ? A("Trưa rồi, {mypet} ăn gì chưa?", "{pet} ăn no xong nằm ngửa bụng, nhìn buồn cười lắm.", "Trưa nắng quá, {pet} trốn dưới gốc cây.")
                         : s.Hour >= 17.5 || s.Hour < 2 ? A("Tối nay rảnh không, cho hai bé chơi chút đi.", "Hôm nay của {mypet} sao rồi?", "{pet} vừa ngủ một giấc dậy, giờ tỉnh queo.")
                         : A("Chiều nay {pet} quậy quá trời. {mypet} có ngoan không?", "Ê, {mypet} đang làm gì đó?");
                case TalkOpen.Daily:
                    return A("Nãy {pet} đuổi theo con bướm rồi té xuống hồ, ướt nhẹp.", "{pet} mới tự nghĩ ra trò giấu đồ chơi, mình tìm muốn xỉu.", "Luống dâu nhà mình chín rồi, {pet} ngồi canh từ sáng.",
                             "Hôm nay {pet} ngồi ngó con vịt ở hồ cả buổi.", "{pet} học đâu ra cái nết khều chân mình mỗi lần đòi ăn.", "Mình mới đi dạo với {pet} về, cảnh chiều đẹp lắm.", "{pet} leo lên ghế ngồi cạnh mình nãy giờ không chịu xuống.");
                case TalkOpen.StageUp:
                    return A("{pet} nhà mình vừa lên {stage} rồi nè!", "Khoe chút: {pet} lên {stage} rồi, nhìn lớn hẳn luôn!", "{pet} {stage} rồi đó, nhanh ghê. Bữa nào dẫn {mypet} qua coi nha.");
                case TalkOpen.AtPark: return A("Mình đang dắt {pet} ở công viên nè, {mypet} ra chơi không?", "Công viên đang vui lắm, {pet} đang tìm bạn chơi.");
                case TalkOpen.WantDuel: return A("Đấu một trận không? {pet} đang hăng.", "Mình vừa đấu xong mấy trận, còn sung. Bạn rảnh thì khiêu chiến mình nha.");
                case TalkOpen.Missed: return A("Lâu rồi {mypet} chưa qua, {pet} ra cổng ngó hoài.", "Bữa nào dẫn {mypet} qua nữa nha, {pet} nhắc bạn nó đó.");
                case TalkOpen.AfterVisit:
                    return A("Hai đứa chơi vui ghê, {mypet} về là {pet} lăn ra ngủ liền.", "{pet} cứ đứng ngoài cổng ngó theo {mypet} đó.", "Mai lại qua nha! {pet} còn sung lắm.", "Vườn mình te tua rồi, mà vui.");
                case TalkOpen.AfterTheyLost: return A("Thua tâm phục khẩu phục. {mypet} đánh hay quá!", "Ây da, {pet} đang ngồi liếm lông cho đỡ quê kìa.", "Lần sau {pet} phục thù nha!");
                case TalkOpen.AfterTheyWon: return A("Hay quá! {mypet} suýt nữa là lật kèo rồi.", "{pet} thắng mà cũng thở hết hơi. Đấu lại không?", "May thôi à, {mypet} né ghê quá.");
                case TalkOpen.AfterDraw: return A("Hòa luôn! Hai đứa ngang cơ rồi.", "Chưa phân thắng bại, bữa nào đấu tiếp nha.");
                case TalkOpen.Accepted: return A("Mình nhận lời rồi nè! {pet} với {mypet} làm bạn nha.", "Kết bạn rồi đó, rảnh dẫn {mypet} qua chơi!", "Chào bạn! Hồi nãy thấy {mypet} dễ thương quá.");
                default: return A("Chào bạn hàng xóm mới! Rảnh thì dẫn {mypet} qua nhà mình chơi nha.", "Chào nha! Nhà mình có {pet}, hai đứa chắc hợp nhau lắm.", "Làm quen nha! {pet} nhà mình thích có bạn lắm.");
            }
        }

        // ------------------------------------------------------------------

        /// <summary>Trả lời 1 tin nhắn.</summary>
        public static string Reply(string said, TalkScene s, IRandom rng)
        {
            string text = Norm(said);
            foreach (string joke in Hyperbole) text = text.Replace(joke, " ").Replace(Bare(joke), " ");
            bool bare = text == Bare(text);   // gõ không dấu: so cả khóa không dấu
            foreach (Topic t in Topics)
                foreach (string k in t.Keys)
                    if (text.Contains(Norm(k)) || bare && k.Length >= 4 && Array.IndexOf(NotBare, k) < 0 && text.Contains(Norm(Bare(k)))) return Finish(Pick(t.Says(s), s, rng), s, rng, t.Plain);
            string[] from = s.Bond >= FriendBond.Close && rng.Next(3) == 0 ? Close : (said ?? "").IndexOf('?') >= 0 || text.EndsWith(" không ", StringComparison.Ordinal) ? Asked : Small;
            return Finish(Pick(from, s, rng), s, rng, false);
        }

        /// <summary>Bỏ dấu thì trùng với chữ khác ("tu tu" = từ từ, "cuoi" = cười, "do ngu" = đồ ngủ): chỉ nhận khi gõ có dấu.</summary>
        private static readonly string[] NotBare = { "tự tử", "cưới", "đồ ngu", "ngu quá", "ngu thế", "ngu vậy", "đỉnh", "tháp", "thách", "hạng", "nắng", "là máy", "máy à", "ai à" };

        /// <summary>Họ tự nhắn trước.</summary>
        public static string Open(TalkOpen why, TalkScene s, IRandom rng) => Finish(Pick(Opening(why, s), s, rng), s, rng, false);

        /// <summary>Chữ thường, dấu câu thành khoảng trắng, có khoảng trắng 2 đầu: so nguyên chữ ("cá" không trúng "các"). Mặt cười giữ nguyên.</summary>
        private static string Norm(string s)
        {
            if (s == "=))" || s == ":))") return s;
            var b = new StringBuilder(" ");
            string low = (s ?? "").ToLowerInvariant();
            foreach (char ch in low) b.Append(char.IsLetterOrDigit(ch) ? ch : ' ');
            string flat = b.Append(' ').ToString();
            while (flat.Contains("  ")) flat = flat.Replace("  ", " ");
            return low.Contains("))") ? flat + (low.Contains("=))") ? "=))" : ":))") : flat;
        }

        /// <summary>"Đói muốn chết", "cười muốn chết": nói quá cho vui, không phải chuyện nghiêm trọng.</summary>
        private static readonly string[] Hyperbole =
        {
            " đói muốn chết ", " cười muốn chết ", " nóng muốn chết ", " lạnh muốn chết ", " buồn ngủ muốn chết ", " cưng muốn chết ", " thương muốn chết ", " thèm muốn chết ", " ngon muốn chết ", " no muốn chết ",
        };

        private const string Marked = "àáảãạăằắẳẵặâầấẩẫậèéẻẽẹêềếểễệìíỉĩịòóỏõọôồốổỗộơờớởỡợùúủũụưừứửữựỳýỷỹỵđ", Unmarked = "aaaaaaaaaaaaaaaaaeeeeeeeeeeeiiiiiooooooooooooooooouuuuuuuuuuuyyyyyd";

        /// <summary>Bỏ dấu tiếng Việt (chữ thường).</summary>
        private static string Bare(string s)
        {
            var b = new StringBuilder(s);
            for (int i = 0; i < b.Length; i++)
            {
                int at = Marked.IndexOf(b[i]);
                if (at >= 0) b[i] = Unmarked[at];
            }
            return b.ToString();
        }

        private static string Pick(string[] from, TalkScene s, IRandom rng)
        {
            int at = rng.Next(from.Length);
            for (int i = 0; i < from.Length; i++)   // câu vừa nói rồi thì chọn câu khác
            {
                string line = from[(at + i) % from.Length];
                if (!s.Recent.Exists(r => Same(r, Fill(line, s)))) return line;
            }
            return from[at];
        }

        /// <summary>Giọng riêng chỉ sửa đầu, cuối câu nên so phần giữa.</summary>
        private static bool Same(string a, string b) => a != null && b.Length > 8 && a.IndexOf(b.Substring(2, Math.Min(18, b.Length - 4)), StringComparison.OrdinalIgnoreCase) >= 0;

        private static string Fill(string line, TalkScene s)
        {
            string t = line.Replace("bé {pet}", "{pet}").Replace("Bé {pet}", "{pet}").Replace("bé {mypet}", "{mypet}")
                           .Replace("{pet}", "bé " + s.Pet).Replace("{mypet}", string.IsNullOrEmpty(s.MyPet) ? "bé nhà bạn" : "bé " + s.MyPet)
                           .Replace("{stage}", ElementSkills.StageName((int)s.Stage)).Replace("{elo}", s.Elo.ToString(System.Globalization.CultureInfo.InvariantCulture));
            var b = new StringBuilder(t);   // viết hoa đầu câu
            bool start = true;
            for (int i = 0; i < b.Length; i++)
            {
                if (start && char.IsLetter(b[i]))
                {
                    b[i] = char.ToUpperInvariant(b[i]);
                    start = false;
                }
                else if (b[i] == '.' || b[i] == '!' || b[i] == '?') start = true;
                else if (!char.IsWhiteSpace(b[i])) start = false;
            }
            return b.ToString();
        }

        private static string Finish(string line, TalkScene s, IRandom rng, bool plain)
        {
            string t = Fill(line, s);
            if (plain) return t;
            switch (s.Voice)
            {
                case TownVoice.Short:   // nhắn cụt, chữ thường
                    int cut = t.IndexOfAny(new[] { '.', '!' });
                    if (cut >= 12 && cut < t.Length - 1 && rng.Next(3) > 0) t = t.Substring(0, cut + 1);
                    return char.ToLowerInvariant(t[0]) + t.Substring(1).TrimEnd('.');
                case TownVoice.Lively:
                    if (t.EndsWith(".", StringComparison.Ordinal)) t = t.TrimEnd('.') + "!";
                    return rng.Next(5) == 0 ? "Hihi, " + char.ToLowerInvariant(t[0]) + t.Substring(1) : t;
                case TownVoice.Joker: return rng.Next(3) == 0 ? t.TrimEnd('.') + " haha" : t;
                case TownVoice.Gentle: return rng.Next(4) == 0 && !t.EndsWith("?", StringComparison.Ordinal) ? "Bạn ơi, " + char.ToLowerInvariant(t[0]) + t.Substring(1) : t;
                default: return t;
            }
        }

        /// <summary>Mọi câu họ có thể nói (test soát: không câu nào rủ mua, nhận là người thật, xin thông tin riêng).</summary>
        public static IEnumerable<string> AllLines()
        {
            var scenes = new List<TalkScene>();
            foreach (TownDoing d in (TownDoing[])Enum.GetValues(typeof(TownDoing)))
                foreach (EvolutionStage st in (EvolutionStage[])Enum.GetValues(typeof(EvolutionStage)))
                    foreach (double h in new[] { 7.0, 12.0, 16.0, 21.0 }) scenes.Add(new TalkScene { Pet = "Mun", MyPet = "Kem", Doing = d, Stage = st, Hour = h, Elo = 1000 });
            var seen = new HashSet<string>();
            foreach (TalkScene s in scenes)
            {
                foreach (Topic t in Topics)
                    foreach (string line in t.Says(s)) seen.Add(Fill(line, s));
                foreach (TalkOpen o in (TalkOpen[])Enum.GetValues(typeof(TalkOpen)))
                    foreach (string line in Opening(o, s)) seen.Add(Fill(line, s));
            }
            foreach (string[] list in new[] { Small, Asked, Close })
                foreach (string line in list) seen.Add(Fill(line, scenes[0]));
            return seen;
        }
    }
}
