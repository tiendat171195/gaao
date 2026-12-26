using System;
using System.Collections.Generic;
using System.IO;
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

        /// <summary>Mở màn chọn với lứa `seed`; `log` ghi các việc màn gọi ra. Dùng chung cho Tools/UiTapTests.</summary>
        internal static List<PetDna> OpenCatPick(ulong seed, List<string> log, bool egg = false)
        {
            string shots = Environment.GetEnvironmentVariable("CAT_SHOTS");
            var rng = new SeededRandom(seed);
            var four = new List<PetDna>(egg ? EggLitter(seed) : Litter(seed));
            ulong at = seed;
            int left = CatLitter.MaxRerolls, focus = 0;
            bool grown = false;
            Texture Shot(int i, bool teen, string o = "") => shots == null ? null : UiDump.LoadFile(Path.Combine(shots, (egg ? "e" : "") + at + "_" + i + (teen ? "_teen" : "_baby") + o + ".png"));
            GardenUi.ShowCatPick(new GardenUi.CatPick
            {
                Title = egg ? "Chọn bé mèo mới" : "Chọn bé mèo của bạn",
                Lead = egg ? "Trong trứng là bé nào?\nCả 4 bé đều mang gene đôi tai của Mochi." : "Bộ lông, màu mắt và dáng tai theo bé cả đời.\nBạn thích bé nào nhất?",
                Options = () => four, Tile = i => Shot(i, false, "_o"), Big = () => Shot(focus, grown),
                Framed = a => { },
                Focus = i =>
                {
                    focus = i;
                    log?.Add("xem " + i);
                },
                Grown = g =>
                {
                    grown = g;
                    log?.Add(g ? "lớn" : "nhỏ");
                },
                Turn = x => log?.Add("xoay"), RerollsLeft = () => left,
                Reroll = () =>
                {
                    left--;
                    at++;
                    List<PetDna> next = shots != null ? Litter(at) : CatLitter.Roll(rng, before: four);
                    four.Clear();
                    four.AddRange(next);
                    log?.Add("đổi");
                },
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
            Shot("chonmeo_2", () => UiTap.TapText(CatWords.Short(Litter(CatSeed).Find(d => d.Ear == EarType.Round))));
            Shot("chonmeo_3", () =>
            {
                UiTap.TapText(CatWords.Short(Litter(CatSeed).Find(d => d.Ear == EarType.Folded)));
                UiTap.TapText("Lúc lớn");
                UiTap.TapText(CatWords.Short(Litter(CatSeed).Find(d => d.Ear == EarType.Folded)));   // ảnh tĩnh: chọn lại để lấy hình lúc lớn
            });
            Shot("chonmeo_dai", null, 1080, 2400, 90, 40);
            Shot("chonmeo_bang", null, 1536, 2048);
            Shot("chonmeo_trung", () => UiTap.TapText("Tam Thể"), egg: true, seed: 3);
        }

        private static ulong CatSeed => ulong.TryParse(Environment.GetEnvironmentVariable("CAT_SEED"), out ulong s) ? s : 6UL;
    }
}
