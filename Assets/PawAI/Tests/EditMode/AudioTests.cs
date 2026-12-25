using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using PawAI.Core.Audio;

namespace PawAI.Tests
{
    /// <summary>
    /// Âm thanh thu thật (G73): bảng tiếng khớp đúng file trong Resources/Audio, độ dài hợp lý, nốt thưởng leo thang, nhạc đêm không nhấp nháy.
    /// (To nhỏ, vỡ tiếng, chỗ nối vòng: Tools/AudioForge/check.py đo trên sóng âm.)
    /// </summary>
    public class AudioTests
    {
        private static T[] All<T>() => (T[])Enum.GetValues(typeof(T));

        /// <summary>Thư mục Resources của repo (test chạy trong Unity hay dòng lệnh đều tìm được).</summary>
        internal static string ResourcesFolder()
        {
            foreach (string start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
                for (var dir = new DirectoryInfo(start); dir != null; dir = dir.Parent)
                {
                    string p = Path.Combine(dir.FullName, "Assets", "PawAI", "Resources");
                    if (Directory.Exists(Path.Combine(p, "Audio"))) return p;
                }
            Assert.Fail("không thấy Resources/Audio");
            return null;
        }

        /// <summary>Đọc đầu file OGG Vorbis: số kênh, tần số mẫu, số giây (vị trí mẫu của trang cuối).</summary>
        internal static (int channels, int rate, float seconds) Ogg(string path)
        {
            byte[] b = File.ReadAllBytes(path);
            Assert.Greater(b.Length, 200, path);
            Assert.AreEqual("OggS", System.Text.Encoding.ASCII.GetString(b, 0, 4), path + " không phải OGG");
            int id = 27 + b[26];
            Assert.AreEqual("vorbis", System.Text.Encoding.ASCII.GetString(b, id + 1, 6), path + " không phải Vorbis");
            int rate = BitConverter.ToInt32(b, id + 12), last = -1;
            for (int i = b.Length - 27; i >= 0 && last < 0; i--)
                if (b[i] == 'O' && b[i + 1] == 'g' && b[i + 2] == 'g' && b[i + 3] == 'S') last = i;
            return (b[id + 11], rate, BitConverter.ToInt64(b, last + 6) / (float)rate);
        }

        private static string File_(string resource) => Path.Combine(ResourcesFolder(), resource.Replace('/', Path.DirectorySeparatorChar) + ".ogg");

        [Test]
        public void EverySound_HasExactlyItsTakes_AndSaneLength()
        {
            foreach (SoundId id in All<SoundId>())
            {
                SoundInfo info = SoundBank.Info(id);
                Assert.Greater(info.Variants, 0, id + " chưa có trong bảng");
                Assert.Greater(info.Voices, 0, id.ToString());
                for (int v = 0; v < info.Variants; v++)
                {
                    string path = File_(SoundBank.Path(id, v));
                    Assert.IsTrue(File.Exists(path), "thiếu " + SoundBank.Path(id, v));
                    (int channels, int rate, float seconds) = Ogg(path);
                    bool sting = info.Bus == SoundBus.Stinger;
                    Assert.AreEqual(sting ? 2 : 1, channels, path);
                    Assert.AreEqual(44100, rate, path);
                    Assert.That(seconds, Is.InRange(0.03f, sting ? 7.5f : 3.6f), id + "#" + v);
                    if (info.Bus == SoundBus.Ui) Assert.Less(seconds, 2.8f, id + ": tiếng phản hồi phải gọn");
                }
                Assert.IsFalse(File.Exists(File_(SoundBank.Path(id, info.Variants))), id + ": có bản thu thừa, bảng chưa cập nhật");
            }
        }

        [Test]
        public void NoOrphanFile_InAudioFolders()
        {
            var known = new HashSet<string>();
            foreach (SoundId id in All<SoundId>())
                for (int v = 0; v < SoundBank.Variants(id); v++) known.Add(Path.GetFullPath(File_(SoundBank.Path(id, v))));
            foreach (LoopId id in All<LoopId>()) known.Add(Path.GetFullPath(File_(SoundBank.Path(id))));
            foreach (MusicId id in All<MusicId>())
                if (id != MusicId.None) known.Add(Path.GetFullPath(File_(SoundBank.Path(id))));
            foreach (string f in Directory.GetFiles(Path.Combine(ResourcesFolder(), "Audio"), "*.ogg", SearchOption.AllDirectories))
                Assert.IsTrue(known.Contains(Path.GetFullPath(f)), "file không tiếng nào dùng: " + f);
        }

        [Test]
        public void SoundsHeardOften_HaveSeveralTakes()
        {
            foreach (SoundId id in new[] { SoundId.StepGrass, SoundId.StepDirt, SoundId.StepStone, SoundId.StepWood, SoundId.StepSand, SoundId.StepLeaves, SoundId.StepWater,
                                           SoundId.StrokeFur, SoundId.PatSoft, SoundId.ChewDry, SoundId.ChewSoft, SoundId.LapOne, SoundId.CatMeow, SoundId.CatMew,
                                           SoundId.CatChirp, SoundId.CatTrill, SoundId.Claw, SoundId.HitLight, SoundId.HitHeavy, SoundId.MonsterPop })
                Assert.GreaterOrEqual(SoundBank.Variants(id), 3, id + ": nghe liên tục, 1–2 bản thì nhàm");
        }

        [Test]
        public void Loops_AndMusic_Exist_LongEnough()
        {
            foreach (LoopId id in All<LoopId>())
                Assert.Greater(Ogg(File_(SoundBank.Path(id))).seconds, id == LoopId.Purr ? 2f : 6f, id + ": vòng quá ngắn, tai nhận ra chỗ lặp");
            foreach (MusicId id in All<MusicId>())
            {
                if (id == MusicId.None) continue;
                (int channels, int _, float seconds) = Ogg(File_(SoundBank.Path(id)));
                Assert.AreEqual(2, channels, id.ToString());
                Assert.Greater(seconds, 60f, id + ": nhạc nền dưới 1 phút nghe rất mau chán");
            }
            Assert.IsNull(SoundBank.Path(MusicId.None));
        }

        [Test]
        public void Step_ClimbsLadder_ThenHolds()
        {
            Assert.AreEqual(1f, SoundBank.Step(0), 1e-4f);
            Assert.AreEqual(1f, SoundBank.Step(-3), 1e-4f, "bước âm = nốt gốc");
            for (int i = 0; i < 8; i++) Assert.Greater(SoundBank.Step(i + 1), SoundBank.Step(i), "nốt sau cao hơn nốt trước");
            Assert.AreEqual(2f, SoundBank.Step(4), 1e-4f, "đủ 4 nốt thì lên 1 quãng tám");
            Assert.AreEqual(SoundBank.Step(8), SoundBank.Step(50), 1e-4f, "cao nhất 2 quãng tám, không chói");
        }

        [Test]
        public void NightMusic_SwitchesOnce_NoFlicker()
        {
            MusicId playing = MusicId.Garden;
            int changes = 0;
            foreach (float n in new[] { 0f, 0.3f, 0.5f, 0.62f, 0.55f, 0.66f, 0.6f, 0.5f, 0.45f, 0.7f, 1f, 0.6f, 0.41f, 0.39f, 0.5f, 0.6f, 0f })
            {
                MusicId now = SoundBank.ForNight(MusicId.Garden, playing, n);
                if (now != playing) changes++;
                playing = now;
            }
            Assert.AreEqual(2, changes, "ngày → đêm → ngày: đổi đúng 2 lần dù ánh sáng dập dềnh");
            Assert.AreEqual(MusicId.Battle, SoundBank.ForNight(MusicId.Battle, MusicId.GardenNight, 1f), "đang đánh thì đêm cũng nhạc trận");
            Assert.AreEqual(MusicId.None, SoundBank.ForNight(MusicId.None, MusicId.Garden, 1f));
        }

        [Test]
        public void Stingers_AndUltimate_MakeMusicStepBack()
        {
            foreach (SoundId id in new[] { SoundId.Win, SoundId.Lose, SoundId.Evolve, SoundId.BossIn, SoundId.KO, SoundId.UltCharge })
            {
                Assert.Greater(SoundBank.Info(id).Duck, 0.2f, id + ": nhạc nền phải nhường");
                Assert.Greater(SoundBank.Info(id).DuckSeconds, 0.5f, id.ToString());
            }
            Assert.AreEqual(0f, SoundBank.Info(SoundId.HitLight).Duck, "đòn thường không bóp nhạc liên tục");
            Assert.AreEqual(0f, SoundBank.Info(SoundId.StepGrass).Duck);
        }
    }
}
