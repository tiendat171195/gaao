using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using PawAI.Garden;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Sửa lỗi sau lần chạy thử thứ 2 (Dat, 12/12): vuốt ve không bị thành dắt đi, câu bong bóng ngắn, lễ tiến hóa 10 giây.</summary>
    public class PlaytestRound2Tests
    {
        private static readonly Vector2 Pet = new Vector2(500, 800);
        private const float R = 60f;   // mèo Hunyuan nhỏ trên màn hình

        private static DragIntent Drag(StrokeTracker t, params Vector2[] path)
        {
            t.Begin(path[0]);
            DragIntent last = DragIntent.Undecided;
            for (int i = 1; i < path.Length; i++)
            {
                Vector2 a = path[i - 1], b = path[i];
                int n = Math.Max(1, (int)(Vector2.Distance(a, b) / 6f));
                for (int k = 1; k <= n; k++) last = t.Move(Vector2.Lerp(a, b, k / (float)n), Pet, R);
            }
            return last;
        }

        [Test]
        public void PetDrag_NoLead_AlwaysStroke_EvenLeavingTheBody()
        {
            var t = new StrokeTracker(new StrokeConfig { AllowLead = false });
            Assert.AreEqual(DragIntent.Stroke, Drag(t, Pet, Pet + new Vector2(400, 0)), "kéo trên người bé ra ngoài vẫn là vuốt, không dắt bé đi");
            Assert.Greater(t.TakePasses(), 0, "vuốt dài thì có lượt vuốt");
            Vector2 left = Pet + new Vector2(-30, -60), right = Pet + new Vector2(30, -60);   // xoa trên lưng, lệch khỏi tâm
            Assert.AreEqual(DragIntent.Stroke, Drag(t, left, right, left, right), "xoa qua lại = vuốt ve");
        }

        [Test]
        public void PetDrag_TinyJitter_StaysUndecided()
        {
            var t = new StrokeTracker(new StrokeConfig { AllowLead = false });
            Assert.AreEqual(DragIntent.Undecided, Drag(t, Pet, Pet + new Vector2(6, 0)), "rung tay khi chạm chưa phải vuốt (vẫn là chạm)");
        }

        [Test]
        public void Thought_ShortCatLines_Pass_StoryLines_Rejected()
        {
            Assert.AreEqual("Mình buồn ngủ quá à", BrainRules.CleanThought("Mình buồn ngủ quá à"));
            Assert.AreEqual("Kem thích bạn nhất!", BrainRules.CleanThought("  Kem thích bạn nhất! "));
            Assert.IsNull(BrainRules.CleanThought("Bạn đi đến cây xanh, tôi cười rất khẽ: Bạn ơi, em chưa ăn gì cả"), "câu kể chuyện trong ảnh chụp của Dat");
            Assert.IsNull(BrainRules.CleanThought("Tôi muốn ăn cá"), "xưng tôi");
            Assert.IsNull(BrainRules.CleanThought("Mình nói: \"chơi đi\""), "hội thoại có ngoặc kép");
            Assert.IsNull(BrainRules.CleanThought("Hôm nay trời đẹp quá mình muốn chạy ra vườn chơi với bạn thật lâu"), "quá 10 chữ");
            Assert.IsNull(BrainRules.CleanThought("Mình đang nghĩ..."), "câu bỏ lửng");
            Assert.IsNull(BrainRules.CleanThought("   "));
        }

        [Test]
        public void ParseThoughts_DropsStoryLines()
        {
            List<BrainThought> th = MindPrompts.ParseThoughts(
                "1. Gió mát quá đi\n2. Bạn đi đến cây xanh, tôi cười rất khẽ: Bạn ơi, em chưa...\n3. Mưa rồi bạn ơi",
                new List<int> { 0, 1, 7 }, "Kem");
            Assert.AreEqual(2, th.Count);
            Assert.AreEqual("Gió mát quá đi", th[0].Text);
            Assert.AreEqual("Mưa rồi bạn ơi", th[1].Text);
            StringAssert.Contains("không kể chuyện", MindPrompts.Thoughts(new MindPet { Name = "Kem" }, new List<int> { 0 }, null).User);
        }

        [Test]
        public void Ceremony_TenSeconds_EvolveOnceAtEight_DoneAtTen()
        {
            var c = new EvolutionCeremony();
            Assert.AreEqual(CeremonyPhase.Idle, c.Phase);
            Assert.IsTrue(c.Start());
            Assert.IsFalse(c.Start(), "đang làm lễ thì chạm thêm không bắt đầu lại");
            int evolves = 0, done = 0;
            float doneAt = -1f, evolveAt = -1f;
            var phases = new List<CeremonyPhase>();
            for (int i = 0; i < 700 && c.Running; i++)
            {
                CeremonyStep s = c.Tick(1f / 60f);
                if (!phases.Contains(c.Phase) && c.Running) phases.Add(c.Phase);
                if (s == CeremonyStep.Evolve) { evolves++; evolveAt = c.T; }
                if (s == CeremonyStep.Done) { done++; doneAt = c.T; }
                Assert.That(c.WhiteAmount, Is.InRange(0f, 1f));
            }
            Assert.AreEqual(1, evolves);
            Assert.AreEqual(1, done);
            Assert.That(evolveAt, Is.InRange(8f, 8.05f), "đổi hình lúc quả cầu trắng che kín");
            Assert.That(doneAt, Is.InRange(10f, 10.05f), "~10 giây rồi mới báo");
            CollectionAssert.AreEqual(new[] { CeremonyPhase.Gather, CeremonyPhase.Spin, CeremonyPhase.Flash, CeremonyPhase.Reveal }, phases);
            Assert.IsFalse(c.Running);
            Assert.AreEqual(CeremonyStep.None, c.Tick(1f), "xong rồi thì thôi");
        }

        [Test]
        public void Ceremony_LongFrame_StillEvolvesBeforeDone_AndCancelStops()
        {
            var c = new EvolutionCeremony();
            c.Start();
            Assert.AreEqual(CeremonyStep.Evolve, c.Tick(12f), "máy khựng 1 khung dài: vẫn đổi hình trước");
            Assert.AreEqual(CeremonyStep.Done, c.Tick(0f), "rồi mới báo xong");
            c.Start();
            c.Tick(2f);
            c.Cancel();
            Assert.IsFalse(c.Running);
            Assert.IsFalse(c.Evolved);
            Assert.AreEqual(CeremonyStep.None, c.Tick(10f));
        }

        [Test]
        public void Ceremony_WhiteFlicker_GetsStrongerThenFullWhiteAtFlash()
        {
            var c = new EvolutionCeremony();
            c.Start();
            c.Tick(1f);
            float gather = c.WhiteAmount;
            c.Tick(6.2f);   // 7.2s: cuối đoạn xoáy
            float lateSpin = c.WhiteAmount;
            c.Tick(0.6f);   // 7.8s: chớp trắng
            Assert.Less(gather, 0.2f);
            Assert.Greater(lateSpin, 0.6f, "cuối đoạn xoáy bé gần như trắng hẳn");
            Assert.AreEqual(1f, c.WhiteAmount);
        }
    }
}
