using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Chọn 1 trong 4 mẫu mèo (26/12): 4 bé khác nhau rõ, lưu lại được, bé tạm không lớn / không đói lúc chưa chọn, trứng mới cũng được chọn.</summary>
    public sealed class CatLitterTests
    {
        private static readonly DateTime Start = new DateTime(2026, 12, 26, 3, 0, 0, DateTimeKind.Utc);

        private sealed class World
        {
            public readonly ManualTimeProvider Time = new ManualTimeProvider(Start);
            public readonly EventBus Bus = new EventBus();
            public readonly InMemorySaveService Save = new InMemorySaveService(new NewtonsoftSerializer());
            public readonly GameConfig Cfg = GameConfig.CreateDefault();
            public readonly List<PetData> Created = new List<PetData>();
            public PetService Pets;

            public World(ulong seed = 5) => Open(seed);

            /// <summary>Mở lại game từ cùng file lưu.</summary>
            public PetService Open(ulong seed = 99)
            {
                Pets = new PetService(Time, new SeededRandom(seed), Save, Bus, Cfg);
                Bus.Subscribe<PetCreated>(e => Created.Add(e.Pet));
                Pets.LoadOrCreate("Kem", offerChoice: true);
                return Pets;
            }
        }

        private static float Closest(IList<PetDna> four)
        {
            float min = float.MaxValue;
            for (int i = 0; i < four.Count; i++)
                for (int k = i + 1; k < four.Count; k++) min = Math.Min(min, CatLitter.Difference(four[i], four[k]));
            return min;
        }

        [Test]
        public void Four_cats_of_four_breeds_always_look_different()
        {
            var gaps = new List<float>();
            ulong worst = 0;
            for (ulong seed = 1; seed <= 400; seed++)
            {
                List<PetDna> four = CatLitter.Roll(new SeededRandom(seed));
                Assert.That(four.Count, Is.EqualTo(CatLitter.Count));
                Assert.That(four.Select(d => d.Variant).Distinct().Count(), Is.EqualTo(4), "4 giống khác nhau");
                Assert.That(four.Select(d => d.Ear).Distinct().Count(), Is.EqualTo(4), "4 dáng tai khác nhau");
                Assert.That(four.All(d => d.Variant != 5 || d.Ear == EarType.Fin), "Linh Miêu không cụp tai");
                foreach (PetDna d in four)
                {
                    d.Validate();
                    Assert.That(d.Species, Is.EqualTo((int)Species.Cat));
                }
                gaps.Add(Closest(four));
                if (gaps[gaps.Count - 1] <= gaps.Min()) worst = seed;
            }
            gaps.Sort();
            TestContext.WriteLine("cặp giống nhau nhất: thấp nhất " + gaps[0] + " (mầm " + worst + ")" + ", 1% " + gaps[4] + ", giữa " + gaps[200]);
            Assert.That(gaps[0], Is.GreaterThan(0.5f), "không lứa nào có 2 bé na ná nhau");
        }

        [Test]
        public void Every_breed_turns_up_and_a_reroll_brings_the_unseen_ones()
        {
            var seen = new HashSet<int>();
            for (ulong seed = 1; seed <= 60; seed++)
            {
                var rng = new SeededRandom(seed);
                List<PetDna> a = CatLitter.Roll(rng), b = CatLitter.Roll(rng, before: a);
                foreach (PetDna d in a) seen.Add(d.Variant);
                Assert.That(a.Concat(b).Select(d => d.Variant).Distinct().Count(), Is.EqualTo(6), "2 lứa liền nhau thấy đủ 6 giống");
                Assert.That(b.Any(x => a.Any(y => x.Equals(y))), Is.False, "không lặp lại bé vừa xem");
                Assert.That(Closest(b), Is.GreaterThan(0.5f));
            }
            Assert.That(seen.Count, Is.EqualTo(6));
        }

        [Test]
        public void New_player_picks_and_gets_exactly_that_cat()
        {
            for (int pick = 0; pick < 4; pick++)
            {
                var w = new World((ulong)pick + 11);
                Assert.That(w.Pets.IsChoosing);
                string temp = w.Pets.Current.Id;
                PetDna want = w.Pets.Litter.Options[pick].Clone();
                w.Time.Advance(TimeSpan.FromMinutes(7));
                w.Created.Clear();
                Assert.That(w.Pets.ChooseFromLitter(pick), Is.EqualTo(want));
                Assert.That(w.Pets.IsChoosing, Is.False);
                Assert.That(w.Pets.Current.Dna, Is.EqualTo(want));
                Assert.That(w.Pets.Current.Id, Is.Not.EqualTo(temp));
                Assert.That(w.Pets.Current.BornAtUtc, Is.EqualTo(w.Time.UtcNow), "chào đời lúc được chọn");
                Assert.That(w.Created.Count, Is.EqualTo(1), "vườn dựng lại đúng bé này");
                Assert.That(DnaCodec.Decode(w.Pets.DnaCode), Is.EqualTo(want));
                w.Open();
                Assert.That(w.Pets.IsChoosing, Is.False, "mở lại không hỏi nữa");
                Assert.That(w.Pets.Current.Dna, Is.EqualTo(want));
            }
        }

        [Test]
        public void Quitting_on_the_pick_screen_keeps_the_same_four_and_nobody_starves()
        {
            var w = new World();
            Assert.That(w.Pets.RerollLitter());
            List<PetDna> four = w.Pets.Litter.Options.Select(d => d.Clone()).ToList();
            w.Time.Advance(TimeSpan.FromDays(12));   // bỏ đó quá hạn mất của 1 bé thật
            w.Pets.Tick();
            w.Open();
            w.Pets.Tick();
            Assert.That(w.Pets.IsChoosing);
            Assert.That(w.Pets.Litter.Options, Is.EqualTo(four));
            Assert.That(w.Pets.RerollsLeft, Is.EqualTo(CatLitter.MaxRerolls - 1));
            Assert.That(w.Pets.LastAwayHours, Is.Zero, "không có lời 'trong lúc bạn vắng'");
            Assert.That(w.Pets.Memorials, Is.Empty);
            w.Pets.ChooseFromLitter(2);
            Assert.That(w.Pets.Current.Needs.Satiety, Is.EqualTo(w.Cfg.Needs.StartValue));
            w.Time.Advance(TimeSpan.FromHours(3));
            w.Pets.Tick();
            Assert.That(w.Pets.Current.Needs.Satiety, Is.LessThan(w.Cfg.Needs.StartValue), "chọn xong thì giờ chạy");
        }

        [Test]
        public void Rerolls_run_out()
        {
            var w = new World();
            for (int i = 0; i < CatLitter.MaxRerolls; i++) Assert.That(w.Pets.RerollLitter());
            Assert.That(w.Pets.RerollsLeft, Is.Zero);
            List<PetDna> last = w.Pets.Litter.Options;
            Assert.That(w.Pets.RerollLitter(), Is.False);
            Assert.That(w.Pets.Litter.Options, Is.SameAs(last));
        }

        [Test]
        public void Bad_pick_changes_nothing()
        {
            var w = new World();
            Assert.That(w.Pets.ChooseFromLitter(-1), Is.Null);
            Assert.That(w.Pets.ChooseFromLitter(4), Is.Null);
            Assert.That(w.Pets.IsChoosing);
            w.Pets.ChooseFromLitter(0);
            PetData pet = w.Pets.Current;
            Assert.That(w.Pets.ChooseFromLitter(1), Is.Null, "chọn rồi thì thôi");
            Assert.That(w.Pets.Current, Is.SameAs(pet));
        }

        [Test]
        public void Old_player_with_a_pet_is_not_asked()
        {
            var w = new World();
            w.Pets.ChooseFromLitter(0);
            Assert.That(w.Pets.OpenLitter(), Is.Null);
            var plain = new PetService(w.Time, new SeededRandom(1), new InMemorySaveService(new NewtonsoftSerializer()), new EventBus(), w.Cfg);
            plain.LoadOrCreate("Kem");
            Assert.That(plain.IsChoosing, Is.False);
        }

        [Test]
        public void After_a_pet_dies_the_egg_offers_four_that_share_its_trait()
        {
            for (ulong seed = 1; seed <= 24; seed++)
            {
                var w = new World(seed);
                w.Pets.ChooseFromLitter((int)(seed % 4));
                PetDna old = w.Pets.Current.Dna.Clone();
                w.Pets.SetNeglectForDebug(2000);
                w.Time.Advance(TimeSpan.FromMinutes(1));
                w.Pets.Tick();
                Assert.That(w.Pets.HasPet, Is.False);
                Assert.That(w.Pets.EggNeedsChoice, Is.False, "chưa tới lúc nở thì chưa chọn");
                Assert.That(w.Pets.OpenLitter(), Is.Null);
                w.Pets.MakeEggReadyForDebug();
                Assert.That(w.Pets.EggNeedsChoice);
                LitterData l = w.Pets.OpenLitter();
                Assert.That(w.Pets.IsChoosing, Is.False, "không có bé nào đứng giờ");
                foreach (PetDna d in l.Options) Assert.That(EggFactory.SameTrait(d, old, w.Pets.Egg.Trait), w.Pets.Egg.Trait + " giữ từ bé cũ");
                Assert.That(l.Options.Select(d => d.Variant).Distinct().Count(), Is.EqualTo(4));
                Assert.That(l.Options.Select(d => d.Ear).Distinct().Count(), Is.EqualTo(w.Pets.Egg.Trait == InheritedTrait.Ears ? 1 : 4), "tai: " + w.Pets.Egg.Trait);
                Assert.That(w.Pets.RerollLitter());
                foreach (PetDna d in w.Pets.Litter.Options) Assert.That(EggFactory.SameTrait(d, old, w.Pets.Egg.Trait));
                List<PetDna> four = w.Pets.Litter.Options.Select(d => d.Clone()).ToList();
                Assert.That(Closest(four), Is.GreaterThan(0.2f), "chung 1 nét vẫn phân biệt được: " + w.Pets.Egg.Trait);
                w.Open();   // tắt game ở màn chọn
                Assert.That(w.Pets.OpenLitter().Options, Is.EqualTo(four));
                w.Pets.ChooseFromLitter(3);
                Assert.That(w.Pets.EggNeedsChoice, Is.False);
                w.Open();   // tắt game sau khi chọn, trước khi đặt tên
                Assert.That(w.Pets.EggNeedsChoice, Is.False);
                Assert.That(w.Pets.HatchEgg("Bơ").Dna, Is.EqualTo(four[3]));
                Assert.That(w.Pets.Litter, Is.Null);
            }
        }

        [Test]
        public void No_reminders_are_planned_before_the_first_pick()
        {
            var w = new World();
            var os = new FakeOs();
            var n = new NotificationService(new SettingsService(w.Save, w.Bus), w.Pets, w.Time, w.Cfg, new ExpressionConfig(), os, () => TimeSpan.FromHours(7));
            Assert.That(n.Preview(), Is.Empty);
            w.Pets.ChooseFromLitter(1);
            Assert.That(n.Preview(), Is.Not.Empty);
        }

        private sealed class FakeOs : INotificationScheduler
        {
            public bool Supported => true;
            public void RequestPermission(Action<bool> done) => done(true);
            public void Replace(IReadOnlyList<PlannedNotification> plan, DateTime nowUtc) { }
            public void ClearAll() { }
            public void OpenSystemSettings() { }
        }

        [Test]
        public void Words_name_only_what_the_eye_sees()
        {
            var lines = new HashSet<string>();
            for (ulong seed = 1; seed <= 200; seed++)
                foreach (PetDna d in CatLitter.Roll(new SeededRandom(seed)))
                {
                    string line = CatWords.Line(d);
                    lines.Add(line);
                    Assert.That(line.Length, Is.LessThanOrEqualTo(56), line);
                    Assert.That(CatWords.Short(d).Length, Is.LessThanOrEqualTo(9));
                }
            Assert.That(lines.Count, Is.GreaterThan(150));
            for (int h = 0; h < 64; h++) Assert.That(CatWords.Hue(h), Is.Not.Empty);
            Assert.That(CatWords.Trait(InheritedTrait.Horns), Is.Null, "mèo chưa có sừng: không hứa");
        }
    }
}
