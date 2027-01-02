using System;
using System.Collections.Generic;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Garden
{
    /// <summary>Chỗ bé chạy tới trong màn pháo hoa / đèn trời. Toạ độ thật do <see cref="ShowPlaces"/> tính.</summary>
    public enum ShowSpot
    {
        /// <summary>Đứng yên tại chỗ.</summary>
        Stay = 0,

        /// <summary>Chỗ ngồi xem cạnh hộp pháo / cạnh đèn.</summary>
        Watch,

        /// <summary>Sát hộp pháo / đèn: ghé mũi ngửi.</summary>
        Nose,

        /// <summary>Lùi ra xa vài mét, nửa đường quay lại.</summary>
        Far, Mid,

        /// <summary>Nép sát vào bạn (ngay trước ống kính).</summary>
        You,

        /// <summary>Sau trụ vòm hoa, sau ghế gỗ bên hồ, sau quầy hàng, sau gốc cây, trong bụi, góc mái chòi ngủ.</summary>
        Arch, Bench, Stall, Tree, Bush, Corner,

        /// <summary>Trước miệng bụi: chui nửa người ra.</summary>
        BushMouth,

        /// <summary>Thềm trước nhà gỗ: đủ xa để thấy trọn bầu trời.</summary>
        Porch,

        /// <summary>Chỗ tàn lửa của quả vừa nổ rơi xuống (đổi theo từng tiếng nổ).</summary>
        Ember,

        /// <summary>Ngay dưới chiếc đèn đang bay (chạy đuổi theo, tới gần hồ thì dừng).</summary>
        UnderLantern,

        /// <summary>Chạy vòng quanh hộp pháo.</summary>
        Lap,
    }

    /// <summary>Dáng giữ lâu lúc đứng một chỗ.</summary>
    public enum ShowPose { Stand, Sit, Crouch, Cower, Belly }

    /// <summary>Động tác làm 1 lần lúc vào nhịp này.</summary>
    public enum ShowAct { None, Sniff, Hop, Leap, Spin, PawWave, Wiggle, Groom, Stretch, Yawn, Scan, TailFlick, ShakeOff, Sigh, Howl, Flop }

    /// <summary>Phản xạ với mỗi tiếng nổ trong nhịp này.</summary>
    public enum ShowBang { None, Hop, Cheer, Dance, Flinch, Shiver }

    public enum ShowLook { Sky, Box, Away, You }

    /// <summary>Nhịp này bắt đầu khi nào.</summary>
    public enum ShowCue
    {
        /// <summary>N giây sau khi nhịp trước bắt đầu.</summary>
        After,

        /// <summary>N giây sau khi bé tới chỗ của nhịp trước.</summary>
        Arrived,

        /// <summary>Đúng tiếng nổ thứ N (đèn trời: 1 = đèn rời đất, 2 = đèn hóa sao).</summary>
        Bang,

        /// <summary>N giây sau khi quả cuối tắt / đèn hóa sao.</summary>
        End,
    }

    /// <summary>Góc máy. Khung hình do <see cref="ShowDirector"/> dựng.</summary>
    public enum ShowCam
    {
        /// <summary>Giữ góc của nhịp trước.</summary>
        Keep = 0,

        /// <summary>Ngước lên trời, hộp pháo + chỗ ngồi xem ở mép dưới.</summary>
        Sky,

        /// <summary>Cận mặt bé.</summary>
        Face,

        /// <summary>Sau lưng bé, nhìn ra chỗ pháo nổ / chiếc đèn.</summary>
        Back,

        /// <summary>Chạy ngang cùng bé.</summary>
        Side,

        /// <summary>Sát hộp pháo / đèn.</summary>
        Box,

        /// <summary>Từ trên trời nhìn xuống vườn.</summary>
        High,
    }

    /// <summary>1 nhịp của kịch bản.</summary>
    public sealed class ShowBeat
    {
        public ShowCue Cue;
        public float N;
        public ShowSpot Go;
        public float Speed = 1f;
        public bool Run;
        public ShowPose Pose;
        public ShowAct Act;
        public ShowLook Look;
        public ShowBang OnBang;
        public VoiceMood? Say;
        public ShowCam Cam;

        /// <summary>Chỉ đổi góc máy: bé giữ nguyên việc đang làm.</summary>
        public bool CamOnly;
    }

    /// <summary>1 kịch bản: món nào, bé đang thấy thế nào, chuỗi nhịp, dòng báo.</summary>
    public sealed class ShowScript
    {
        public string Id, Name;

        /// <summary>Dòng báo lúc mở màn ({0} = tên bé).</summary>
        public string Line;

        public ShopGood[] Goods;

        /// <summary>Phản ứng (HabitKind.Show...) mà kịch bản này diễn.</summary>
        public HabitKind Reaction;

        /// <summary>Tính cách hợp nhất với kịch bản: dễ gặp gấp 3.</summary>
        public Personality[] Fits = Array.Empty<Personality>();

        public ShowBeat[] Beats;

        public bool Plays(ShopGood g) => Array.IndexOf(Goods, g) >= 0;
    }

    /// <summary>
    /// Kịch bản bé xem pháo hoa / thả đèn (2/1, Dat: "Mấy phần bé sợ này nọ rồi, giờ chỉ còn 1 kịch bản chung. Làm nhiều kịch bản khác nhau... Auto chạy
    /// cảnh theo kịch bản từng món"). Mỗi món có bộ riêng; nỗi sợ (ShowRules) chọn nhóm, tính cách + chưa gặp gần đây chọn kịch bản trong nhóm.
    /// Bé diễn ở GardenHabits.Show, máy quay theo góc ghi ở từng nhịp. C# thuần.
    /// </summary>
    public static class ShowScripts
    {
        private static readonly ShopGood[] Small = { ShopGood.FireworksSmall }, Big = { ShopGood.FireworksBig }, Lantern = { ShopGood.SkyLantern };

        public static readonly IReadOnlyList<ShowScript> All = new[]
        {
            // ================================================================ PHÁO NHỎ: 3 quả, gọn và gần
            new ShowScript
            {
                Id = "nho-duoi-tan", Name = "Đuổi tàn lửa", Line = "{0} thấy tàn lửa rơi, lao ra vồ!", Goods = Small, Reaction = HabitKind.ShowWatch,
                Fits = new[] { Personality.Playful, Personality.Fiery },
                Beats = new[]
                {
                    Go(ShowCue.After, 0f, ShowSpot.Watch, ShowPose.Sit, ShowCam.Box),
                    Cam(ShowCue.Arrived, 0.7f, ShowCam.Sky),
                    Dash(ShowCue.Bang, 1f, ShowSpot.Ember, 1.2f, ShowPose.Crouch, ShowCam.Side, VoiceMood.Surprise),
                    Do(ShowCue.Arrived, 0.1f, ShowAct.Leap, ShowCam.Face),
                    Dash(ShowCue.Bang, 2f, ShowSpot.Ember, 1.3f, ShowPose.Crouch, ShowCam.Side, VoiceMood.Happy),
                    Do(ShowCue.Arrived, 0.1f, ShowAct.PawWave, ShowCam.Keep),
                    Go(ShowCue.Bang, 3f, ShowSpot.Stay, ShowPose.Sit, ShowCam.Back),
                    Do(ShowCue.End, 0.3f, ShowAct.Hop, ShowCam.Face, ShowLook.You, VoiceMood.Happy),
                },
            },
            new ShowScript
            {
                Id = "nho-ngoi-ngam", Name = "Ngồi ngắm", Line = "{0} ngồi ngay ngắn chờ pháo", Goods = Small, Reaction = HabitKind.ShowWatch,
                Fits = new[] { Personality.Calm, Personality.Lazy, Personality.Proud },
                Beats = new[]
                {
                    Go(ShowCue.After, 0f, ShowSpot.Nose, ShowPose.Stand, ShowCam.Box, ShowLook.Box),
                    Do(ShowCue.Arrived, 0.1f, ShowAct.Sniff, ShowCam.Box, ShowLook.Box),
                    Go(ShowCue.After, 1.2f, ShowSpot.Watch, ShowPose.Sit, ShowCam.Sky, ShowLook.Sky, ShowBang.Cheer),
                    Cam(ShowCue.Bang, 2f, ShowCam.Sky),
                    Cam(ShowCue.After, 0.9f, ShowCam.Face),
                    Cam(ShowCue.Bang, 3f, ShowCam.Sky),
                    Do(ShowCue.End, 0.2f, ShowAct.TailFlick, ShowCam.Face, ShowLook.You, VoiceMood.Content),
                },
            },
            new ShowScript
            {
                Id = "nho-giat-minh", Name = "Giật mình rồi mê", Line = "{0} tò mò ngó hộp pháo...", Goods = Small, Reaction = HabitKind.ShowWatch,
                Fits = new[] { Personality.Curious, Personality.Moody, Personality.Shy },
                Beats = new[]
                {
                    Go(ShowCue.After, 0f, ShowSpot.Nose, ShowPose.Stand, ShowCam.Box, ShowLook.Box),
                    Do(ShowCue.Arrived, 0.1f, ShowAct.Sniff, ShowCam.Box, ShowLook.Box),
                    Do(ShowCue.Bang, 1f, ShowAct.Hop, ShowCam.Face, ShowLook.Sky, VoiceMood.Surprise),
                    Dash(ShowCue.After, 0.35f, ShowSpot.Mid, 1.2f, ShowPose.Crouch, ShowCam.Side, null),
                    Go(ShowCue.Bang, 2f, ShowSpot.Stay, ShowPose.Stand, ShowCam.Back),
                    Go(ShowCue.After, 1f, ShowSpot.Watch, ShowPose.Sit, ShowCam.Sky, ShowLook.Sky, ShowBang.Cheer),
                    Cam(ShowCue.Bang, 3f, ShowCam.Sky),
                    Cam(ShowCue.After, 1.3f, ShowCam.Face),
                    Do(ShowCue.End, 0.2f, ShowAct.Hop, ShowCam.Face, ShowLook.You, VoiceMood.Ask),
                },
            },
            new ShowScript
            {
                Id = "nho-nup-vom", Name = "Núp sau vòm hoa", Line = "{0} nghe xèo xèo, bắt đầu lo lo...", Goods = Small, Reaction = HabitKind.ShowPeekTree,
                Fits = new[] { Personality.Curious, Personality.Calm },
                Beats = new[]
                {
                    Go(ShowCue.After, 0f, ShowSpot.Watch, ShowPose.Stand, ShowCam.Box, ShowLook.Box),
                    Dash(ShowCue.Bang, 1f, ShowSpot.Arch, 1.3f, ShowPose.Crouch, ShowCam.Side, VoiceMood.Surprise),
                    Hide(ShowCue.Arrived, 0.1f, ShowPose.Crouch, ShowCam.Face, ShowBang.Flinch),
                    Cam(ShowCue.Bang, 2f, ShowCam.Back),
                    Cam(ShowCue.Bang, 3f, ShowCam.Back),
                    Cam(ShowCue.After, 1.2f, ShowCam.Face),
                    Go(ShowCue.End, 0.2f, ShowSpot.Mid, ShowPose.Stand, ShowCam.Side, ShowLook.Box, ShowBang.None, VoiceMood.Ask),
                    Do(ShowCue.After, 1.6f, ShowAct.Groom, ShowCam.Face, ShowLook.You),
                },
            },
            new ShowScript
            {
                Id = "nho-bao-dan", Name = "Bạo dần", Line = "{0} sợ nhưng vẫn muốn xem...", Goods = Small, Reaction = HabitKind.ShowPeekTree,
                Fits = new[] { Personality.Proud, Personality.Fiery, Personality.Playful },
                Beats = new[]
                {
                    Go(ShowCue.After, 0f, ShowSpot.Watch, ShowPose.Stand, ShowCam.Box, ShowLook.Box),
                    Dash(ShowCue.Bang, 1f, ShowSpot.Far, 1.35f, ShowPose.Crouch, ShowCam.Side, VoiceMood.Surprise),
                    Hide(ShowCue.Arrived, 0.1f, ShowPose.Crouch, ShowCam.Face, ShowBang.Flinch),
                    Go(ShowCue.Bang, 2f, ShowSpot.Mid, ShowPose.Crouch, ShowCam.Back, ShowLook.Sky, ShowBang.Flinch),
                    Go(ShowCue.Arrived, 0.3f, ShowSpot.Watch, ShowPose.Sit, ShowCam.Side),
                    Cam(ShowCue.Bang, 3f, ShowCam.Sky),
                    Cam(ShowCue.After, 1.3f, ShowCam.Face),
                    Do(ShowCue.End, 0.2f, ShowAct.Stretch, ShowCam.Face, ShowLook.You, VoiceMood.Happy),
                },
            },
            new ShowScript
            {
                Id = "nho-chui-bui", Name = "Chui bụi", Line = "{0} dỏng tai nghe tiếng ngòi pháo", Goods = Small, Reaction = HabitKind.ShowHideBush,
                Beats = new[]
                {
                    Go(ShowCue.After, 0f, ShowSpot.Watch, ShowPose.Stand, ShowCam.Box, ShowLook.Box),
                    Dash(ShowCue.Bang, 1f, ShowSpot.BushMouth, 1.45f, ShowPose.Crouch, ShowCam.Side, VoiceMood.Surprise),
                    Go(ShowCue.Arrived, 0f, ShowSpot.Bush, ShowPose.Cower, ShowCam.Face, ShowLook.Sky, ShowBang.Shiver),
                    Cam(ShowCue.Bang, 3f, ShowCam.Back),
                    Cam(ShowCue.After, 1.5f, ShowCam.Face),
                    Go(ShowCue.End, 0.4f, ShowSpot.BushMouth, ShowPose.Crouch, ShowCam.Face, ShowLook.You, ShowBang.None, VoiceMood.Ask),
                    Do(ShowCue.Arrived, 0.5f, ShowAct.ShakeOff, ShowCam.Face, ShowLook.You),
                },
            },
            new ShowScript
            {
                Id = "nho-nep-ban", Name = "Nép vào bạn", Line = "{0} nhìn hộp pháo rồi nhìn bạn...", Goods = Small, Reaction = HabitKind.ShowHideCorner,
                Fits = new[] { Personality.Shy, Personality.Playful },
                Beats = new[]
                {
                    Go(ShowCue.After, 0f, ShowSpot.Watch, ShowPose.Stand, ShowCam.Box, ShowLook.You),
                    Dash(ShowCue.Bang, 1f, ShowSpot.You, 1.3f, ShowPose.Cower, ShowCam.Face, VoiceMood.Sad),
                    Hide(ShowCue.Arrived, 0f, ShowPose.Cower, ShowCam.Face, ShowBang.Shiver, ShowLook.You),
                    Go(ShowCue.Bang, 3f, ShowSpot.Stay, ShowPose.Crouch, ShowCam.Back, ShowLook.Sky),
                    Do(ShowCue.End, 0.2f, ShowAct.Sigh, ShowCam.Face, ShowLook.You, VoiceMood.Content),
                },
            },

            // ================================================================ PHÁO LỚN: 8 quả, rền trời, có cao trào
            new ShowScript
            {
                Id = "lon-nhay-mua", Name = "Nhảy múa dưới pháo", Line = "{0} phấn khích, chuẩn bị quẩy!", Goods = Big, Reaction = HabitKind.ShowWatch,
                Fits = new[] { Personality.Playful, Personality.Fiery },
                Beats = new[]
                {
                    Go(ShowCue.After, 0f, ShowSpot.Watch, ShowPose.Stand, ShowCam.Box, ShowLook.Sky, ShowBang.Dance),
                    Cam(ShowCue.Arrived, 0.8f, ShowCam.Sky),
                    Cam(ShowCue.Bang, 2f, ShowCam.Side),
                    Cam(ShowCue.Bang, 4f, ShowCam.Sky),
                    Cam(ShowCue.Bang, 5f, ShowCam.Face),
                    Cam(ShowCue.Bang, 6f, ShowCam.Sky),
                    Do(ShowCue.Bang, 8f, ShowAct.Leap, ShowCam.Sky, ShowLook.Sky, VoiceMood.Happy),
                    Do(ShowCue.End, 0.2f, ShowAct.Flop, ShowCam.Face, ShowLook.You, VoiceMood.Content),
                },
            },
            new ShowScript
            {
                Id = "lon-them-nha", Name = "Ngắm từ thềm nhà", Line = "{0} biết chỗ ngắm đẹp nhất", Goods = Big, Reaction = HabitKind.ShowWatch,
                Fits = new[] { Personality.Calm, Personality.Lazy, Personality.Proud },
                Beats = new[]
                {
                    Go(ShowCue.After, 0f, ShowSpot.Porch, ShowPose.Sit, ShowCam.Side, ShowLook.Sky, ShowBang.None, null, true),
                    Cam(ShowCue.Arrived, 0.4f, ShowCam.Back),
                    Cam(ShowCue.Bang, 3f, ShowCam.Face),
                    Cam(ShowCue.Bang, 5f, ShowCam.Back),
                    Cam(ShowCue.Bang, 6f, ShowCam.High),
                    Cam(ShowCue.Bang, 8f, ShowCam.Back),
                    Cam(ShowCue.After, 1.6f, ShowCam.Face),
                    Do(ShowCue.End, 0.2f, ShowAct.TailFlick, ShowCam.Face, ShowLook.You, VoiceMood.Content),
                },
            },
            new ShowScript
            {
                Id = "lon-chay-vong", Name = "Chạy vòng quanh pháo", Line = "{0} không đứng yên nổi!", Goods = Big, Reaction = HabitKind.ShowWatch,
                Fits = new[] { Personality.Curious, Personality.Fiery, Personality.Moody },
                Beats = new[]
                {
                    Go(ShowCue.After, 0f, ShowSpot.Watch, ShowPose.Sit, ShowCam.Box, ShowLook.Box),
                    Do(ShowCue.Arrived, 0.5f, ShowAct.Wiggle, ShowCam.Face, ShowLook.Box),
                    Dash(ShowCue.Bang, 1f, ShowSpot.Lap, 1.3f, ShowPose.Stand, ShowCam.Sky, VoiceMood.Happy),
                    Cam(ShowCue.Bang, 3f, ShowCam.Side),
                    Cam(ShowCue.Bang, 5f, ShowCam.Sky),
                    Go(ShowCue.Bang, 6f, ShowSpot.Watch, ShowPose.Belly, ShowCam.Sky),
                    Cam(ShowCue.Bang, 8f, ShowCam.Sky),
                    Cam(ShowCue.After, 1.3f, ShowCam.Face),
                    Go(ShowCue.End, 0.3f, ShowSpot.Stay, ShowPose.Sit, ShowCam.Face, ShowLook.You, ShowBang.None, VoiceMood.Content),
                },
            },
            new ShowScript
            {
                Id = "lon-sau-ghe", Name = "Từ vòm hoa ra ghế gỗ", Line = "{0} ngó nghiêng tìm chỗ nấp trước", Goods = Big, Reaction = HabitKind.ShowPeekTree,
                Fits = new[] { Personality.Calm, Personality.Moody, Personality.Lazy },
                Beats = new[]
                {
                    Go(ShowCue.After, 0f, ShowSpot.Watch, ShowPose.Stand, ShowCam.Box, ShowLook.Box),
                    Do(ShowCue.Arrived, 0.1f, ShowAct.Scan, ShowCam.Box, ShowLook.Away),
                    Dash(ShowCue.Bang, 1f, ShowSpot.Arch, 1.35f, ShowPose.Crouch, ShowCam.Side, VoiceMood.Surprise),
                    Hide(ShowCue.Arrived, 0.1f, ShowPose.Crouch, ShowCam.Face, ShowBang.Flinch),
                    Dash(ShowCue.Bang, 4f, ShowSpot.Bench, 1.35f, ShowPose.Crouch, ShowCam.Side, VoiceMood.Surprise),
                    Hide(ShowCue.Arrived, 0.1f, ShowPose.Crouch, ShowCam.Face, ShowBang.Flinch),
                    Cam(ShowCue.Bang, 6f, ShowCam.Back),
                    Go(ShowCue.Bang, 8f, ShowSpot.Stay, ShowPose.Sit, ShowCam.Back),
                    Cam(ShowCue.After, 1.4f, ShowCam.Face),
                    Do(ShowCue.End, 0.3f, ShowAct.Groom, ShowCam.Face, ShowLook.You, VoiceMood.Ask),
                },
            },
            new ShowScript
            {
                Id = "lon-goc-cay", Name = "Núp sau gốc cây", Line = "{0} thấy hộp pháo to quá, hơi chùn chân", Goods = Big, Reaction = HabitKind.ShowPeekTree,
                Fits = new[] { Personality.Shy, Personality.Curious },
                Beats = new[]
                {
                    Go(ShowCue.After, 0f, ShowSpot.Far, ShowPose.Crouch, ShowCam.Side, ShowLook.Box),
                    Dash(ShowCue.Bang, 1f, ShowSpot.Tree, 1.4f, ShowPose.Crouch, ShowCam.Side, VoiceMood.Surprise),
                    Hide(ShowCue.Arrived, 0.1f, ShowPose.Crouch, ShowCam.Face, ShowBang.Flinch),
                    Cam(ShowCue.Bang, 5f, ShowCam.Back),
                    Cam(ShowCue.Bang, 6f, ShowCam.Face),
                    Cam(ShowCue.Bang, 8f, ShowCam.Back),
                    Cam(ShowCue.After, 1.6f, ShowCam.Face),
                    Do(ShowCue.End, 0.2f, ShowAct.Stretch, ShowCam.Face, ShowLook.You, VoiceMood.Ask),
                },
            },
            new ShowScript
            {
                Id = "lon-bao-dan", Name = "Lấy hết can đảm", Line = "{0} đứng thật xa, mắt vẫn dán vào hộp pháo", Goods = Big, Reaction = HabitKind.ShowPeekTree,
                Fits = new[] { Personality.Proud, Personality.Playful, Personality.Fiery },
                Beats = new[]
                {
                    Go(ShowCue.After, 0f, ShowSpot.Far, ShowPose.Crouch, ShowCam.Side, ShowLook.Box, ShowBang.Flinch),
                    Cam(ShowCue.Bang, 1f, ShowCam.Face),
                    Cam(ShowCue.Bang, 2f, ShowCam.Back),
                    Go(ShowCue.Bang, 3f, ShowSpot.Mid, ShowPose.Crouch, ShowCam.Side, ShowLook.Sky, ShowBang.Flinch),
                    Cam(ShowCue.Bang, 5f, ShowCam.Back),
                    Go(ShowCue.After, 0.7f, ShowSpot.Watch, ShowPose.Sit, ShowCam.Back, ShowLook.Sky, ShowBang.Hop),
                    Cam(ShowCue.Bang, 8f, ShowCam.Sky),
                    Cam(ShowCue.After, 1.5f, ShowCam.Face),
                    Do(ShowCue.End, 0.2f, ShowAct.Hop, ShowCam.Face, ShowLook.You, VoiceMood.Happy),
                },
            },
            new ShowScript
            {
                Id = "lon-tho-dau", Name = "Trong bụi thò đầu", Line = "{0} vểnh tai, thấy không ổn rồi", Goods = Big, Reaction = HabitKind.ShowHideBush,
                Beats = new[]
                {
                    Go(ShowCue.After, 0f, ShowSpot.Watch, ShowPose.Stand, ShowCam.Box, ShowLook.Box),
                    Dash(ShowCue.Bang, 1f, ShowSpot.BushMouth, 1.45f, ShowPose.Crouch, ShowCam.Side, VoiceMood.Surprise),
                    Go(ShowCue.Arrived, 0f, ShowSpot.Bush, ShowPose.Cower, ShowCam.Face, ShowLook.Sky, ShowBang.Shiver),
                    Go(ShowCue.Bang, 5f, ShowSpot.BushMouth, ShowPose.Crouch, ShowCam.Face, ShowLook.Sky, ShowBang.Flinch, VoiceMood.Ask),
                    Cam(ShowCue.Bang, 6f, ShowCam.Back),
                    Cam(ShowCue.Bang, 8f, ShowCam.Back),
                    Cam(ShowCue.After, 1.6f, ShowCam.Face),
                    Do(ShowCue.End, 0.3f, ShowAct.ShakeOff, ShowCam.Face, ShowLook.You, VoiceMood.Content),
                },
            },
            new ShowScript
            {
                Id = "lon-chay-loan", Name = "Chạy loạn rồi trốn chòi", Line = "{0} chưa biết chuyện gì sắp xảy ra...", Goods = Big, Reaction = HabitKind.ShowHideCorner,
                Fits = new[] { Personality.Moody, Personality.Fiery, Personality.Playful },
                Beats = new[]
                {
                    Go(ShowCue.After, 0f, ShowSpot.Nose, ShowPose.Stand, ShowCam.Box, ShowLook.Box),
                    Do(ShowCue.Arrived, 0.1f, ShowAct.Sniff, ShowCam.Box, ShowLook.Box),
                    Dash(ShowCue.Bang, 1f, ShowSpot.Mid, 1.5f, ShowPose.Crouch, ShowCam.Side, VoiceMood.Surprise),
                    Dash(ShowCue.Bang, 2f, ShowSpot.Arch, 1.5f, ShowPose.Crouch, ShowCam.Side, VoiceMood.Surprise),
                    Dash(ShowCue.Bang, 3f, ShowSpot.Corner, 1.5f, ShowPose.Cower, ShowCam.Side, VoiceMood.Sad),
                    Hide(ShowCue.Arrived, 0.1f, ShowPose.Cower, ShowCam.Face, ShowBang.Shiver),
                    Cam(ShowCue.Bang, 8f, ShowCam.Back),
                    Cam(ShowCue.After, 1.6f, ShowCam.Face),
                    Do(ShowCue.End, 0.4f, ShowAct.Groom, ShowCam.Face, ShowLook.You, VoiceMood.Ask),
                },
            },
            new ShowScript
            {
                Id = "lon-sau-quay", Name = "Nấp sau quầy hàng", Line = "{0} lùi lại một bước, rồi một bước nữa...", Goods = Big, Reaction = HabitKind.ShowHideCorner,
                Fits = new[] { Personality.Shy, Personality.Lazy },
                Beats = new[]
                {
                    Go(ShowCue.After, 0f, ShowSpot.Watch, ShowPose.Stand, ShowCam.Box, ShowLook.Box),
                    Dash(ShowCue.Bang, 1f, ShowSpot.Stall, 1.45f, ShowPose.Cower, ShowCam.Side, VoiceMood.Surprise),
                    Hide(ShowCue.Arrived, 0.1f, ShowPose.Cower, ShowCam.Face, ShowBang.Shiver),
                    Go(ShowCue.Bang, 5f, ShowSpot.Stay, ShowPose.Crouch, ShowCam.Face, ShowLook.Sky, ShowBang.Flinch),
                    Cam(ShowCue.Bang, 6f, ShowCam.Back),
                    Go(ShowCue.End, 0.2f, ShowSpot.You, ShowPose.Sit, ShowCam.Side, ShowLook.You, ShowBang.None, VoiceMood.Sad, true),
                    Do(ShowCue.Arrived, 0.2f, ShowAct.Sigh, ShowCam.Face, ShowLook.You),
                },
            },

            // ================================================================ ĐÈN TRỜI: không tiếng nổ, chậm và êm
            new ShowScript
            {
                Id = "den-tien-den", Name = "Tiễn đèn", Line = "{0} ngồi cạnh, đọc điều ước cùng bạn", Goods = Lantern, Reaction = HabitKind.ShowWatch,
                Fits = new[] { Personality.Calm, Personality.Proud, Personality.Lazy },
                Beats = new[]
                {
                    Go(ShowCue.After, 0f, ShowSpot.Watch, ShowPose.Sit, ShowCam.Sky),
                    Cam(ShowCue.Bang, 1f, ShowCam.Sky),
                    Cam(ShowCue.After, 3.5f, ShowCam.Face),
                    Cam(ShowCue.After, 2.4f, ShowCam.Back),
                    Cam(ShowCue.Bang, 2f, ShowCam.Sky),
                    Do(ShowCue.End, 0.5f, ShowAct.TailFlick, ShowCam.Face, ShowLook.You, VoiceMood.Content),
                },
            },
            new ShowScript
            {
                Id = "den-chay-theo", Name = "Chạy theo đèn", Line = "{0} nhấp nhổm, muốn bắt chiếc đèn", Goods = Lantern, Reaction = HabitKind.ShowWatch,
                Fits = new[] { Personality.Playful, Personality.Fiery },
                Beats = new[]
                {
                    Go(ShowCue.After, 0f, ShowSpot.Watch, ShowPose.Crouch, ShowCam.Sky),
                    Do(ShowCue.Bang, 1f, ShowAct.Wiggle, ShowCam.Sky),
                    Dash(ShowCue.After, 1.2f, ShowSpot.UnderLantern, 0.8f, ShowPose.Stand, ShowCam.Side, VoiceMood.Happy),
                    Do(ShowCue.After, 1.4f, ShowAct.Leap, ShowCam.Keep),
                    Do(ShowCue.After, 1.6f, ShowAct.Leap, ShowCam.Keep),
                    Go(ShowCue.After, 1.5f, ShowSpot.Stay, ShowPose.Sit, ShowCam.Back),
                    Cam(ShowCue.Bang, 2f, ShowCam.Sky),
                    Do(ShowCue.End, 0.6f, ShowAct.Howl, ShowCam.Face, ShowLook.Sky, VoiceMood.Ask),
                },
            },
            new ShowScript
            {
                Id = "den-nam-ngam", Name = "Nằm ngửa ngắm sao", Line = "{0} chọn chỗ cỏ êm cạnh đèn", Goods = Lantern, Reaction = HabitKind.ShowWatch,
                Fits = new[] { Personality.Lazy, Personality.Calm, Personality.Moody },
                Beats = new[]
                {
                    Go(ShowCue.After, 0f, ShowSpot.Watch, ShowPose.Sit, ShowCam.Sky),
                    Go(ShowCue.Bang, 1f, ShowSpot.Stay, ShowPose.Sit, ShowCam.Sky),
                    Go(ShowCue.After, 2.6f, ShowSpot.Stay, ShowPose.Belly, ShowCam.Face),
                    Cam(ShowCue.After, 2.6f, ShowCam.High),
                    Cam(ShowCue.After, 2.6f, ShowCam.Sky),
                    Go(ShowCue.End, 0.3f, ShowSpot.Stay, ShowPose.Sit, ShowCam.Face, ShowLook.You, ShowBang.None, VoiceMood.Content),
                },
            },
            new ShowScript
            {
                Id = "den-so-roi-quen", Name = "Sợ đèn rồi quen", Line = "{0} thấy giấy phồng lên, giật mình!", Goods = Lantern, Reaction = HabitKind.ShowWatch,
                Fits = new[] { Personality.Shy, Personality.Moody, Personality.Curious },
                Beats = new[]
                {
                    Go(ShowCue.After, 0f, ShowSpot.Nose, ShowPose.Stand, ShowCam.Box, ShowLook.Box),
                    Dash(ShowCue.Arrived, 0.9f, ShowSpot.Mid, 1.2f, ShowPose.Cower, ShowCam.Face, VoiceMood.Surprise),
                    Go(ShowCue.Arrived, 0.6f, ShowSpot.Stay, ShowPose.Crouch, ShowCam.Back),
                    Go(ShowCue.Bang, 1f, ShowSpot.Watch, ShowPose.Sit, ShowCam.Back),
                    Cam(ShowCue.After, 3f, ShowCam.Face),
                    Cam(ShowCue.After, 2.4f, ShowCam.Sky),
                    Cam(ShowCue.Bang, 2f, ShowCam.Sky),
                    Do(ShowCue.End, 0.5f, ShowAct.Hop, ShowCam.Face, ShowLook.You, VoiceMood.Happy),
                },
            },
            new ShowScript
            {
                Id = "den-vay-chao", Name = "Vẫy chào", Line = "{0} đưa chân chạm thử vào đèn", Goods = Lantern, Reaction = HabitKind.ShowWatch,
                Fits = new[] { Personality.Curious, Personality.Proud, Personality.Playful },
                Beats = new[]
                {
                    Go(ShowCue.After, 0f, ShowSpot.Nose, ShowPose.Stand, ShowCam.Box, ShowLook.Box),
                    Do(ShowCue.Arrived, 1.4f, ShowAct.PawWave, ShowCam.Box, ShowLook.Box),
                    Go(ShowCue.After, 1f, ShowSpot.Watch, ShowPose.Sit, ShowCam.Sky),
                    Do(ShowCue.Bang, 1f, ShowAct.PawWave, ShowCam.Sky, ShowLook.Sky, VoiceMood.Ask),
                    Do(ShowCue.After, 2.2f, ShowAct.PawWave, ShowCam.Back),
                    Cam(ShowCue.After, 2.6f, ShowCam.High),
                    Cam(ShowCue.After, 2.6f, ShowCam.Back),
                    Do(ShowCue.End, 0.5f, ShowAct.Howl, ShowCam.Face, ShowLook.Sky, VoiceMood.Hello),
                },
            },
        };

        // ------------------------------------------------------------------ viết tắt cho bảng trên

        private static ShowBeat Go(ShowCue cue, float n, ShowSpot to, ShowPose pose, ShowCam cam, ShowLook look = ShowLook.Sky, ShowBang bang = ShowBang.None, VoiceMood? say = null, bool run = false) =>
            new ShowBeat { Cue = cue, N = n, Go = to, Pose = pose, Cam = cam, Look = look, OnBang = bang, Say = say, Run = run };

        private static ShowBeat Dash(ShowCue cue, float n, ShowSpot to, float speed, ShowPose pose, ShowCam cam, VoiceMood? say) =>
            new ShowBeat { Cue = cue, N = n, Go = to, Speed = speed, Run = true, Pose = pose, Cam = cam, Say = say };

        private static ShowBeat Hide(ShowCue cue, float n, ShowPose pose, ShowCam cam, ShowBang bang, ShowLook look = ShowLook.Sky) =>
            new ShowBeat { Cue = cue, N = n, Pose = pose, Cam = cam, OnBang = bang, Look = look };

        /// <summary>Làm 1 động tác tại chỗ, đứng dậy nếu đang ngồi.</summary>
        private static ShowBeat Do(ShowCue cue, float n, ShowAct act, ShowCam cam, ShowLook look = ShowLook.Sky, VoiceMood? say = null) =>
            new ShowBeat { Cue = cue, N = n, Act = act, Cam = cam, Look = look, Say = say };

        /// <summary>Chỉ đổi góc máy, bé làm tiếp việc đang làm.</summary>
        private static ShowBeat Cam(ShowCue cue, float n, ShowCam cam) => new ShowBeat { Cue = cue, N = n, Cam = cam, Go = ShowSpot.Stay, CamOnly = true };

        // ------------------------------------------------------------------ chọn kịch bản

        public static ShowScript Find(string id)
        {
            foreach (ShowScript s in All)
                if (s.Id == id) return s;
            return null;
        }

        /// <summary>
        /// Chọn kịch bản cho món `g` khi bé phản ứng `reaction`: hợp tính cách thì dễ gặp gấp 3, vừa diễn gần đây (`recent`, mới nhất ở cuối) thì nhường
        /// kịch bản khác tới lượt. Không bao giờ lặp lại đúng kịch bản lần trước nếu còn lựa chọn.
        /// </summary>
        public static ShowScript Pick(ShopGood g, HabitKind reaction, Personality who, IReadOnlyList<string> recent, double roll)
        {
            var fit = new List<ShowScript>();
            foreach (ShowScript s in All)
                if (s.Plays(g) && s.Reaction == reaction) fit.Add(s);
            if (fit.Count == 0)   // món này không có nhóm đó (đèn trời không làm bé sợ): lấy cả bộ của món
                foreach (ShowScript s in All)
                    if (s.Plays(g)) fit.Add(s);
            if (fit.Count == 0) return null;
            if (recent != null)
                for (int i = recent.Count - 1; i >= 0 && fit.Count > 1; i--) fit.RemoveAll(s => fit.Count > 1 && s.Id == recent[i]);
            double sum = 0.0;
            foreach (ShowScript s in fit) sum += Weight(s, who);
            double left = Math.Min(0.999999, Math.Max(0.0, roll)) * sum;
            foreach (ShowScript s in fit)
            {
                left -= Weight(s, who);
                if (left < 0.0) return s;
            }
            return fit[fit.Count - 1];
        }

        private static double Weight(ShowScript s, Personality who) => Array.IndexOf(s.Fits, who) >= 0 ? 3.0 : 1.0;
    }
}
