using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PawAI.Core;
using PawAI.Garden.View;
using PawAI.Pet;
using UnityEngine;

namespace UiPreview
{
    /// <summary>
    /// Màn chọn 1 trong 4 mẫu mèo (26/12): đúng ShowCatPick của game. Hình bé trong game là máy quay trực tiếp (CatPickBooth); ở đây lấy ảnh dựng sẵn bằng
    /// Tools/Blender/cat_pick_render.py: biến CAT_SHOTS = thư mục có &lt;mầm&gt;_&lt;bé&gt;_&lt;baby|teen&gt;.png.
    /// </summary>
    public static partial class Program
    {
        internal static List<PetDna> Litter(ulong seed) => CatLitter.Roll(new SeededRandom(seed));

        /// <summary>Lứa trong trứng của bé cũ tai cụp: cả 4 bé tai cụp.</summary>
        private static List<PetDna> EggLitter(ulong seed) => CatLitter.Roll(new SeededRandom(seed), parent: new PetDna { Ear = EarType.Folded }, trait: InheritedTrait.Ears);

        /// <summary>Ghi file cảnh cho Tools/PetPreview: từng bé của các lứa mầm `seeds`, lúc nhỏ + lúc lớn.</summary>
        private static void CatScenes(string dir, IEnumerable<string> seeds)
        {
            Directory.CreateDirectory(dir);
            foreach (string s in seeds)
            {
                List<PetDna> four = s[0] == 'e' ? EggLitter(ulong.Parse(s.Substring(1))) : Litter(ulong.Parse(s));   // "e5" = lứa trong trứng
                for (int i = 0; i < four.Count; i++)
                    for (int k = i + 1; k < four.Count; k++) Console.WriteLine("  khác nhau " + i + "-" + k + ": " + CatLitter.Difference(four[i], four[k]).ToString("0.00"));
                for (int i = 0; i < four.Count; i++)
                {
                    Console.WriteLine(s + "_" + i + " " + SpeciesCatalog.NameOf(four[i]) + ": " + CatWords.Line(four[i]) + "  " + DnaCodec.Encode(four[i]));
                    foreach (bool teen in new[] { false, true })
                    {
                        string name = s + "_" + i + (teen ? "_teen" : "_baby");
                        File.WriteAllText(Path.Combine(dir, name + ".json"), "{ \"name\": \"" + name + "\", \"cols\": 1, \"pets\": [ { \"model\": \"" + (teen ? "Cat_Teen" : "Cat_Baby") + "\", \"dna\": \"" +
                                          DnaCodec.Encode(four[i]) + "\", \"cute\": " + (teen ? "0.25" : "0.6") + ", \"cool\": 0, \"yaw\": 150, \"fur\": 0 } ] }");
                    }
                }
            }
        }

        /// <summary>"townscenes yyyy-MM-ddTHH:mm [số bé]": vài hàng xóm (G114) đang chơi đúng giờ đó (giờ Việt Nam), bé từ Baby tới Teen. Ra file cảnh như trên + towns.txt (tên, bé, giai đoạn, đang làm gì, câu nhắn đầu).</summary>
        private static void TownScenes(string dir, string when, int count)
        {
            Directory.CreateDirectory(dir);
            DateTime utc = DateTime.SpecifyKind(DateTime.Parse(when, System.Globalization.CultureInfo.InvariantCulture), DateTimeKind.Utc).AddHours(-7);
            var rng = new SeededRandom(12);
            List<int> on = PawAI.Online.Town.Playing(utc).Where(i => PawAI.Online.Town.StageAt(PawAI.Online.Town.LifeOf(i), utc) <= EvolutionStage.Teen).ToList();
            var lines = new List<string>();
            for (int n = 0; n < count && on.Count > 0; n++)
            {
                int who = on[rng.Next(on.Count)];
                on.Remove(who);
                PawAI.Online.TownPerson p = PawAI.Online.Town.Of(who);
                EvolutionStage stage = PawAI.Online.Town.StageAt(p.Life, utc);
                PawAI.Online.TownNow now = PawAI.Online.Town.At(who, utc);
                string name = "h" + n + (stage >= EvolutionStage.Teen ? "_teen" : "_baby");
                File.WriteAllText(Path.Combine(dir, name + ".json"), "{ \"name\": \"" + name + "\", \"cols\": 1, \"pets\": [ { \"model\": \"" + (stage >= EvolutionStage.Teen ? "Cat_Teen" : "Cat_Baby") + "\", \"dna\": \"" +
                                  p.DnaCode + "\", \"cute\": " + (stage >= EvolutionStage.Teen ? "0.25" : "0.6") + ", \"cool\": 0, \"yaw\": 150, \"fur\": 0 } ] }");
                var scene = new PawAI.Online.TalkScene { Pet = p.PetName, MyPet = "Mochi", Voice = p.Life.Voice, Doing = now.Doing, Stage = stage, Hour = PawAI.Online.Town.HourOf(utc), Elo = 1000 };
                lines.Add(string.Join("\t", name, p.Name, p.PetName, stage, PawAI.Online.Town.Describe(now.Doing), PawAI.Online.NeighbourTalk.Reply("Đang làm gì đó?", scene, rng)));
            }
            File.WriteAllLines(Path.Combine(dir, "towns.txt"), lines);
            Console.WriteLine(string.Join("\n", lines));
        }

        /// <summary>Mở màn chọn với lứa `seed`; `log` ghi các việc màn gọi ra. Dùng chung cho Tools/UiTapTests.</summary>
        internal static List<PetDna> OpenCatPick(ulong seed, List<string> log, bool egg = false)
        {
            string shots = Environment.GetEnvironmentVariable("CAT_SHOTS");
            var four = new List<PetDna>(egg ? EggLitter(seed) : Litter(seed));
            int focus = 0;
            Texture Shot(int i, string o = "") => shots == null ? null : UiDump.LoadFile(Path.Combine(shots, (egg ? "e" : "") + seed + "_" + i + "_baby" + o + ".png"));
            GardenUi.ShowCatPick(new GardenUi.CatPick
            {
                Title = egg ? "Chọn bé mèo mới" : "Chọn bé mèo của bạn",
                Lead = egg ? "Trong trứng là bé nào?\nCả 4 bé đều mang gene đôi tai của Mochi." : "Bộ lông, màu mắt và dáng tai theo bé cả đời.\nBạn thích bé nào nhất?",
                Options = four, Tile = i => Shot(i, "_o"), Big = () => Shot(focus),
                Framed = a => { },
                Focus = i =>
                {
                    focus = i;
                    log?.Add("xem " + i);
                },
                Turn = x => log?.Add("xoay"),
                Chosen = i => log?.Add("chọn " + i),
            });
            return four;
        }

        private static void CatPicks()
        {
            void Shot(string name, Action act, int w = 1080, int h = 1920, int top = 0, int bottom = 0, bool egg = false, ulong seed = 0)
            {
                if (!Want(name)) return;
                GardenUi.Close();
                foreach (GameObject g in GameObject.Roots.ToArray())
                    if (g.name != "Main Camera" && g.name != "Sun") UnityEngine.Object.Destroy(g);
                Screen.Set(w, h, top, bottom);
                OpenCatPick(seed > 0 ? seed : CatSeed, null, egg);
                UiDump.Run(0.5f);
                act?.Invoke();
                UiDump.Run(0.8f);
                UiDump.Write(_out, name, null);
                GardenUi.Close();
            }
            Shot("chonmeo_1", null);
            Shot("chonmeo_2", () => UiTap.TapText(CatWords.Short(Litter(CatSeed).Find(d => d.Ear == EarType.Folded))));
            Shot("chonmeo_dai", null, 1080, 2400, 90, 40);
            Shot("chonmeo_bang", null, 1536, 2048);
            Shot("chonmeo_trung", () => UiTap.TapText("Tam Thể"), egg: true, seed: 3);
        }

        private static ulong CatSeed => ulong.TryParse(Environment.GetEnvironmentVariable("CAT_SEED"), out ulong s) ? s : 5UL;
    }
}
