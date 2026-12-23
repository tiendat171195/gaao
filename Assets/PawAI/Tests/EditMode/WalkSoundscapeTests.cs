using System;
using System.Numerics;
using NUnit.Framework;
using PawAI.Core.Audio;
using PawAI.Garden;

namespace PawAI.Tests
{
    /// <summary>Tiếng theo từng chỗ trên đường đi dạo (23/12): suối, thác, ao theo khoảng cách; lá, gió, chim theo cảnh.</summary>
    public class WalkSoundscapeTests
    {
        private static readonly WalkMap Map = WalkMap.For(WalkRoute.HillsAndStream);

        private static WalkTones On(int edge, float s, float wind = 0.25f, float swell = 0f, float night = 0f, float rain = 0f) =>
            WalkSoundscape.At(Map, Map.Edges[edge].Point(s), WalkZones.At(edge, s), wind, swell, night, rain);

        [Test]
        public void Every_Tone_Stays_In_Range_Along_The_Whole_Route()
        {
            for (int e = 0; e < Map.Edges.Count; e++)
                for (float s = 0f; s < Map.Edges[e].Length; s += 1.5f)
                    foreach (float swell in new[] { 0f, 1f })
                    {
                        WalkTones t = On(e, s, 0.8f, swell, 0f, 0.5f);
                        Assert.That(t.Stream, Is.InRange(0f, 0.6f));
                        Assert.That(t.Pond, Is.InRange(0f, 0.2f));
                        Assert.That(t.Leaves, Is.InRange(0f, 0.6f));
                        Assert.That(t.Wind, Is.InRange(0.4f, 2.3f));
                        Assert.That(t.Birds, Is.InRange(0.3f, 1.3f));
                    }
        }

        [Test]
        public void Water_Gets_Louder_Towards_The_Falls_And_Is_Silent_Up_On_The_Hill()
        {
            WalkNook falls = Map.Nooks[(int)NookAct.Breathe];
            float at = WalkSoundscape.At(Map, falls.At, WalkZone.Falls, 0.2f, 0f, 0f, 0f).Stream;
            WalkTones along = On(1, 40f), start = On(1, 12f), hill = On(4, 3f);
            Assert.Greater(at, 0.45f, "ngồi cạnh thác phải nghe rõ thác");
            Assert.Greater(at, along.Stream, "dọc suối nhỏ hơn ở thác");
            Assert.Greater(along.Stream, start.Stream, "càng xuống suối càng rõ");
            Assert.Less(hill.Stream, 0.1f, "lên đỉnh đồi thác chỉ còn vọng rất xa");
            Assert.Greater(hill.Wind, along.Wind * 1.5f, "đỉnh đồi nhiều gió hơn ven suối");
        }

        [Test]
        public void Birch_Wood_Rustles_More_Than_The_Open_Meadow_And_Gusts_Lift_It()
        {
            WalkTones birch = On(1, 84f), meadow = On(0, 36f), gust = On(1, 84f, 0.25f, 1f);
            Assert.AreEqual(WalkZone.Birch, WalkZones.At(1, 84f));
            Assert.AreEqual(WalkZone.Meadow, WalkZones.At(0, 36f));
            Assert.Greater(birch.Leaves, meadow.Leaves * 2f);
            Assert.Greater(gust.Leaves, birch.Leaves * 1.8f);
            Assert.Greater(gust.Wind, birch.Wind);
        }

        [Test]
        public void Pond_Is_Heard_Only_Near_The_Pond()
        {
            WalkNook boat = Map.Nooks[(int)NookAct.LeafBoat];
            Assert.Greater(WalkSoundscape.At(Map, boat.At, WalkZone.Pond, 0.2f, 0f, 0f, 0f).Pond, 0.12f);
            Assert.AreEqual(0f, On(0, 10f).Pond, 1e-4f);
        }

        [Test]
        public void Far_Calls_Belong_To_The_Woods_And_Stop_At_Night_Or_In_Rain()
        {
            WalkTones pine = On(3, 40f);
            Assert.AreEqual(WalkZone.Pine, WalkZones.At(3, 40f));
            Assert.Greater(pine.Dove, 0.5f);
            Assert.Greater(pine.Pecker, 0.3f);
            Assert.AreEqual(0f, On(3, 40f, night: 1f).Dove);
            Assert.AreEqual(0f, On(3, 40f, rain: 1f).Pecker);
        }

        [Test]
        public void Dove_And_Woodpecker_Sound_Like_Notes_And_Knocks()
        {
            float[] dove = SoundSynth.Sound(SoundId.Dove), peck = SoundSynth.Sound(SoundId.Pecker);
            // cu gáy: 4 tiếng tách nhau bằng khoảng lặng; gõ kiến: tràng nhiều nhát dồn dập rồi tắt
            Assert.AreEqual(4, Bursts(dove, 0.05f, 0.05f), "số tiếng cu gáy");
            Assert.Greater(Peaks(peck, 0.12f, 0.03f), 9, "số nhát gõ kiến");
            float head = Energy(peck, 0f, 0.5f), tail = Energy(peck, 0.8f, 0.5f);
            Assert.Greater(head, tail * 6f, "tràng gõ phải nhỏ dần");
        }

        private static float Energy(float[] b, float from, float len)
        {
            float e = 0f;
            for (int i = (int)(from * SoundSynth.Rate); i < Math.Min(b.Length, (int)((from + len) * SoundSynth.Rate)); i++) e += b[i] * b[i];
            return e;
        }

        /// <summary>Số cụm tiếng: đường bao vượt `level`, cách nhau ít nhất `gap` giây im.</summary>
        private static int Bursts(float[] b, float level, float gap)
        {
            int n = 0;
            float quiet = 99f, dt = 1f / SoundSynth.Rate;
            foreach (float v in b)
            {
                if (Math.Abs(v) > level)
                {
                    if (quiet > gap) n++;
                    quiet = 0f;
                }
                else quiet += dt;
            }
            return n;
        }

        /// <summary>Số đỉnh năng lượng (cửa sổ 6 ms) cao hơn `level` × đỉnh lớn nhất và cách nhau ≥ `gap` giây.</summary>
        private static int Peaks(float[] b, float level, float gap)
        {
            int w = (int)(0.006f * SoundSynth.Rate), count = b.Length / w, n = 0;
            var e = new float[count];
            float top = 0f, last = -9f;
            for (int i = 0; i < count; i++)
            {
                for (int k = 0; k < w; k++) e[i] += b[i * w + k] * b[i * w + k];
                top = Math.Max(top, e[i]);
            }
            for (int i = 1; i + 1 < count; i++)
            {
                float t = i * 0.006f;
                if (e[i] < top * level * level || e[i] < e[i - 1] || e[i] <= e[i + 1] || t - last < gap) continue;
                last = t;
                n++;
            }
            return n;
        }
    }
}
