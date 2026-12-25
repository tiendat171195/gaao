using System;
using System.Collections.Generic;

namespace PawAI.Core.Audio
{
    /// <summary>
    /// Mọi tiếng ngắn trong game (24/12, G73): mỗi mục là 1 nhóm file Resources/Audio/Sfx/&lt;tên&gt;_&lt;bản&gt;. Tên mục = tên file:
    /// thêm tiếng mới thì thêm file, thêm mục ở đây và 1 dòng trong <see cref="SoundBank"/>.
    /// </summary>
    public enum SoundId
    {
        // ---- chân, thân bé
        StepGrass, StepDirt, StepStone, StepWood, StepSand, StepLeaves, StepWater,
        JumpUp, LandSoft, LandHeavy, LieDown, Shuffle, ShakeFur, ShakeWater, Scratch, Sniff, Sigh, Rumble,
        // ---- tay bạn chạm vào bé
        StrokeFur, PatSoft, Boop,
        // ---- giọng mèo
        CatMeow, CatTrill, CatChirp, CatMeowAsk, CatMewSad, CatYawn, CatMrr, CatMew, CatGrumble, CatRefuse, CatAttack, CatHurt, CatYowl,
        // ---- ăn uống
        ChewDry, BiteDry, BiteCrisp, ChewSoft, TearSoft, LapOne, Swallow, Gulp,
        // ---- nước, đất, cây, đồ vật
        SplashBig, SplashSmall, WaterStir, WaterDrop, Bubble, WaterPour, Dig, Rake, BushRustle, Flutter, Sprout, PlantPop, Place,
        BallBounce, Throw, Swish, Firework, Fuse, Shutter, Creak, StoneSet, LampLight, Breeze, Frog,
        BirdA, BirdB, BirdC, Owl, Dove, Pecker,
        // ---- nốt nhạc của các chốn nhỏ trên đường dạo
        GlowNote, ChimeTube, Bowl,
        // ---- giao diện, phần thưởng
        UiTap, UiOpen, UiClose, PageTurn, UiDeny, CoinGain, CoinSpend, Success, Sparkle, Star, Note, Treasure, LevelUp, Tick, CountBeat, Discover,
        // ---- trận đấu
        WhooshQuick, Claw, WhooshHeavy, WhooshSpecial, Dash, Pounce, HitLight, HitHeavy, HitCrit, Block, Counter, Guard, Wrong,
        Combo2, Combo3, Combo4, Combo5, RageFull, UltCharge, KO,
        FireRoar, WaterHit, Zap, Anvil, DarkWhoosh, LightHit, Boom, Thunder, Boing, Drum,
        MonsterPop, MonsterRoar, MonsterHurt, SealBreak, DrawOk, WaveIn, Heal,
        // ---- nhạc hiệu ngắn (stereo)
        Fight, Win, Lose, BossIn, Evolve,
    }

    public enum LoopId { Wind, Pond, Bath, Sleep, Purr, Crickets, Rain, Stream, Leaves }

    /// <summary>Nhạc nền. Garden tự đổi sang GardenNight khi vườn tối (xem Sfx.Night).</summary>
    public enum MusicId { None, Garden, GardenNight, Walk, Battle, Hunt, Boss }

    /// <summary>Nhóm tiếng: mỗi nhóm có mức to chung và luật nhường nhau riêng.</summary>
    public enum SoundBus { Ui, Voice, Body, World, Battle, Stinger }

    /// <summary>1 dòng trong bảng tiếng.</summary>
    public readonly struct SoundInfo
    {
        /// <summary>Số bản thu khác nhau: mỗi lần phát bốc 1 bản khác bản vừa nghe.</summary>
        public readonly int Variants;
        public readonly SoundBus Bus;
        /// <summary>Tối đa bấy nhiêu tiếng này kêu chồng nhau; thêm nữa thì tiếng cũ nhất nhường chỗ.</summary>
        public readonly int Voices;
        /// <summary>2 lần phát liền nhau cách nhau ít nhất (giây): cả đàn quái trúng đòn cùng lúc không thành 1 tiếng nổ chói.</summary>
        public readonly float Gap;
        /// <summary>Lệch cao độ ngẫu nhiên thêm mỗi lần phát (±): tiếng động thì có, nốt nhạc thì không.</summary>
        public readonly float Drift;
        /// <summary>Nhạc nền nhường bao nhiêu (0 = không, 0,6 = còn 40%) trong bao lâu (giây).</summary>
        public readonly float Duck, DuckSeconds;

        public SoundInfo(int variants, SoundBus bus, int voices, float gap, float drift, float duck, float duckSeconds)
        {
            Variants = variants;
            Bus = bus;
            Voices = voices;
            Gap = gap;
            Drift = drift;
            Duck = duck;
            DuckSeconds = duckSeconds;
        }
    }

    /// <summary>
    /// Bảng tiếng của game (C# thuần): mỗi tiếng có mấy bản thu, thuộc nhóm nào, kêu chồng tối đa mấy lần, có bắt nhạc nhường không.
    /// File âm thanh dựng ngoài game (Tools/AudioForge) từ bản thu thật có giấy phép dùng thương mại — xem Docs/AUDIO_CREDITS.md.
    /// </summary>
    public static class SoundBank
    {
        public const string SfxFolder = "Audio/Sfx/", LoopFolder = "Audio/Loop/", MusicFolder = "Audio/Music/", StingerFolder = "Audio/Stinger/";

        private static readonly SoundInfo[] Table = Build();

        public static SoundInfo Info(SoundId id) => Table[(int)id];

        public static int Variants(SoundId id) => Table[(int)id].Variants;

        /// <summary>Đường dẫn trong Resources (không đuôi file).</summary>
        public static string Path(SoundId id, int variant) =>
            (Table[(int)id].Bus == SoundBus.Stinger ? StingerFolder : SfxFolder) + id + "_" + variant;

        public static string Path(LoopId id) => LoopFolder + id;

        public static string Path(MusicId id) => id == MusicId.None ? null : MusicFolder + id;

        // 4 bậc Rê - Mi - Sol - La: 4 nốt chung của mọi bài nhạc nền trong game, nốt thưởng rơi vào lúc nào cũng thuận tai với nhạc
        private static readonly int[] Ladder = { 0, 2, 5, 7 };

        /// <summary>
        /// Cao độ của nốt thứ `step` khi đếm tăng dần (liên chiêu, sao, nét vẽ trúng thêm con nữa...): leo theo thang âm 4 nốt chung của
        /// mọi bài nhạc nền, lên quá 2 quãng tám thì đứng ở nốt cao nhất.
        /// </summary>
        public static float Step(int step)
        {
            int s = Math.Max(0, Math.Min(step, Ladder.Length * 2));
            return Semitones(Ladder[s % Ladder.Length] + 12 * (s / Ladder.Length));
        }

        public static float Semitones(float n) => (float)Math.Pow(2.0, n / 12.0);

        /// <summary>Bài đang cần phát: vườn đổi sang bài đêm khi tối hẳn; giữa 2 mốc thì giữ bài đang phát (không nhấp nháy lúc hoàng hôn).</summary>
        public static MusicId ForNight(MusicId wanted, MusicId playing, float night)
        {
            if (wanted != MusicId.Garden) return wanted;
            if (night >= 0.65f) return MusicId.GardenNight;
            return night <= 0.4f || playing != MusicId.GardenNight ? MusicId.Garden : MusicId.GardenNight;
        }

        private static SoundInfo[] Build()
        {
            var t = new SoundInfo[Enum.GetValues(typeof(SoundId)).Length];
            void Add(SoundBus bus, int voices, float gap, float drift, params (SoundId id, int n)[] list)
            {
                foreach ((SoundId id, int n) in list) t[(int)id] = new SoundInfo(n, bus, voices, gap, drift, 0f, 0f);
            }
            void Duck(SoundId id, float amount, float seconds)
            {
                SoundInfo i = t[(int)id];
                t[(int)id] = new SoundInfo(i.Variants, i.Bus, i.Voices, i.Gap, i.Drift, amount, seconds);
            }
            Add(SoundBus.Body, 6, 0.03f, 0.05f,
                (SoundId.StepGrass, 8), (SoundId.StepDirt, 5), (SoundId.StepStone, 5), (SoundId.StepWood, 5), (SoundId.StepSand, 5), (SoundId.StepLeaves, 6),
                (SoundId.StepWater, 6));
            Add(SoundBus.Body, 3, 0.08f, 0.06f,
                (SoundId.JumpUp, 3), (SoundId.LandSoft, 4), (SoundId.LandHeavy, 3), (SoundId.LieDown, 3), (SoundId.Shuffle, 4), (SoundId.ShakeFur, 3),
                (SoundId.ShakeWater, 3), (SoundId.Scratch, 3), (SoundId.Sniff, 3), (SoundId.Sigh, 2), (SoundId.Rumble, 3));
            Add(SoundBus.Body, 4, 0.05f, 0.05f,
                (SoundId.StrokeFur, 6), (SoundId.PatSoft, 5), (SoundId.Boop, 4));
            Add(SoundBus.Voice, 2, 0.12f, 0.02f,
                (SoundId.CatMeow, 5), (SoundId.CatTrill, 4), (SoundId.CatChirp, 4), (SoundId.CatMeowAsk, 3), (SoundId.CatMewSad, 3), (SoundId.CatYawn, 2),
                (SoundId.CatMrr, 3), (SoundId.CatMew, 4), (SoundId.CatGrumble, 3), (SoundId.CatRefuse, 3), (SoundId.CatAttack, 4), (SoundId.CatHurt, 3),
                (SoundId.CatYowl, 2));
            Add(SoundBus.Body, 3, 0.05f, 0.05f,
                (SoundId.ChewDry, 8), (SoundId.BiteDry, 4), (SoundId.BiteCrisp, 3), (SoundId.ChewSoft, 7), (SoundId.TearSoft, 3), (SoundId.LapOne, 7),
                (SoundId.Swallow, 3), (SoundId.Gulp, 2));
            Add(SoundBus.World, 4, 0.04f, 0.05f,
                (SoundId.SplashBig, 3), (SoundId.SplashSmall, 5), (SoundId.WaterStir, 4), (SoundId.WaterDrop, 4), (SoundId.Bubble, 5), (SoundId.WaterPour, 2),
                (SoundId.Dig, 3), (SoundId.Rake, 3), (SoundId.BushRustle, 4), (SoundId.Flutter, 3), (SoundId.Sprout, 3), (SoundId.PlantPop, 3),
                (SoundId.Place, 3));
            Add(SoundBus.World, 4, 0.04f, 0.04f,
                (SoundId.BallBounce, 3), (SoundId.Throw, 3), (SoundId.Swish, 4), (SoundId.Firework, 3), (SoundId.Fuse, 1), (SoundId.Shutter, 2),
                (SoundId.Creak, 3), (SoundId.StoneSet, 3), (SoundId.LampLight, 1), (SoundId.Breeze, 3), (SoundId.Frog, 3));
            Add(SoundBus.World, 3, 0.05f, 0.03f,
                (SoundId.BirdA, 5), (SoundId.BirdB, 4), (SoundId.BirdC, 3), (SoundId.Owl, 2), (SoundId.Dove, 3), (SoundId.Pecker, 3));
            Add(SoundBus.World, 10, 0f, 0f,
                (SoundId.GlowNote, 1), (SoundId.ChimeTube, 1), (SoundId.Bowl, 1));
            Add(SoundBus.Ui, 4, 0.03f, 0f,
                (SoundId.UiTap, 3), (SoundId.UiOpen, 1), (SoundId.UiClose, 1), (SoundId.PageTurn, 2), (SoundId.UiDeny, 1), (SoundId.CoinGain, 3),
                (SoundId.CoinSpend, 2), (SoundId.Success, 1), (SoundId.Sparkle, 3), (SoundId.Star, 1), (SoundId.Note, 1), (SoundId.Treasure, 1),
                (SoundId.LevelUp, 1), (SoundId.Tick, 1), (SoundId.CountBeat, 1), (SoundId.Discover, 1));
            Add(SoundBus.Battle, 5, 0.035f, 0.05f,
                (SoundId.WhooshQuick, 4), (SoundId.Claw, 3), (SoundId.WhooshHeavy, 3), (SoundId.WhooshSpecial, 2), (SoundId.Dash, 3), (SoundId.Pounce, 3),
                (SoundId.HitLight, 4), (SoundId.HitHeavy, 4), (SoundId.HitCrit, 3), (SoundId.Block, 3));
            Add(SoundBus.Battle, 3, 0.05f, 0f,
                (SoundId.Counter, 2), (SoundId.Guard, 1), (SoundId.Wrong, 1), (SoundId.Combo2, 1), (SoundId.Combo3, 1), (SoundId.Combo4, 1),
                (SoundId.Combo5, 1), (SoundId.RageFull, 1), (SoundId.UltCharge, 1), (SoundId.KO, 1));
            Add(SoundBus.Battle, 4, 0.05f, 0.05f,
                (SoundId.FireRoar, 3), (SoundId.WaterHit, 3), (SoundId.Zap, 3), (SoundId.Anvil, 3), (SoundId.DarkWhoosh, 2), (SoundId.LightHit, 3),
                (SoundId.Boom, 3), (SoundId.Thunder, 2), (SoundId.Boing, 2), (SoundId.Drum, 1));
            Add(SoundBus.Battle, 5, 0.045f, 0.06f,
                (SoundId.MonsterPop, 5), (SoundId.MonsterRoar, 3), (SoundId.MonsterHurt, 3), (SoundId.SealBreak, 3));
            Add(SoundBus.Battle, 2, 0.08f, 0f,
                (SoundId.DrawOk, 1), (SoundId.WaveIn, 1), (SoundId.Heal, 1));
            Add(SoundBus.Stinger, 1, 0.3f, 0f,
                (SoundId.Fight, 1), (SoundId.Win, 1), (SoundId.Lose, 1), (SoundId.BossIn, 1), (SoundId.Evolve, 1));
            Duck(SoundId.UltCharge, 0.45f, 1.1f);
            Duck(SoundId.KO, 0.6f, 1.6f);
            Duck(SoundId.Fight, 0.35f, 1.2f);
            Duck(SoundId.BossIn, 0.5f, 2.2f);
            Duck(SoundId.Win, 0.85f, 4.6f);
            Duck(SoundId.Lose, 0.85f, 4.2f);
            Duck(SoundId.Evolve, 0.9f, 5f);
            Duck(SoundId.LevelUp, 0.6f, 1.6f);
            Duck(SoundId.Discover, 0.45f, 1.8f);
            Duck(SoundId.CatYowl, 0.3f, 0.8f);
            return t;
        }
    }
}
