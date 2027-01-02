using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PawAI.Battle;
using PawAI.Battle.View;
using PawAI.Core;
using PawAI.Pet;
using UnityEngine;

namespace UiPreview
{
    /// <summary>Các cảnh giao diện cần xem: bản đồ tháp ở nhiều mức tiến độ / nhiều cỡ màn.</summary>
    public static partial class Program
    {
        private static string _out;
        private static string[] _only;

        public static int Main(string[] args)
        {
            _out = args.Length > 0 ? args[0] : "ui-out";
            _only = args.Skip(1).ToArray();
            Resources.Loader = UiDump.LoadImage;
            if (_only.Length > 0 && _only[0] == "glyphs")   // khoảng cách có dấu của mọi icon (384 × 384 số thực, dòng trên cùng trước): Tools/Icons/puff.py nặn thành khối
            {
                Directory.CreateDirectory(_out);
                foreach (PawAI.Core.Unity.UiIcon i in Enum.GetValues(typeof(PawAI.Core.Unity.UiIcon)))
                    using (var w = new BinaryWriter(File.Create(Path.Combine(_out, i + ".sdf"))))
                        for (int y = 0; y < 384; y++)
                            for (int x = 0; x < 384; x++) w.Write(PawAI.Core.Unity.UiIcons.Dist(i, (x + 0.5f) / 192f - 1f, 1f - (y + 0.5f) / 192f));
                return 0;
            }
            if (_only.Length > 1 && _only[0] == "catscenes")   // file cảnh PetPreview cho 4 bé của màn chọn mèo
            {
                CatScenes(_out, _only.Skip(1));
                return 0;
            }
            if (_only.Length > 1 && _only[0] == "townscenes")   // file cảnh PetPreview cho vài bé hàng xóm (G114)
            {
                TownScenes(_out, _only[1], _only.Length > 2 ? int.Parse(_only[2]) : 8);
                return 0;
            }
            Directory.CreateDirectory(_out);
            foreach (string f in Directory.GetFiles(_out, "*.json")) File.Delete(f);
            if (Directory.Exists(Path.Combine(_out, "3d")))
                foreach (string f in Directory.GetFiles(Path.Combine(_out, "3d"), "*.json")) File.Delete(f);
            Stage();
            Map("map_new", 0, 0);
            Map("map_f4", 3, 0);
            Map("map_f13", 12, 0);
            Map("map_boss", 19, 0);
            Map("map_f34", 33, 0);
            Map("map_f45", 44, 0);
            Map("map_f50", 49, 0);
            Map("map_f58", 57, 0);
            Map("map_f66", 65, 0);
            Map("map_f77", 76, 0);
            Map("map_f86", 85, 0);
            Map("map_f97", 96, 0);
            Map("map_f100", 99, 0);
            Map("map_cleared", 12, 5);
            Map("map_locked", 12, 17);
            Map("map_tall", 25, 0, 1080, 2400, 90, 40);
            Map("map_tablet", 25, 0, 1536, 2048);
            Climb("climb", 15);
            Climb("climbboss", 30);
            Enter("enter", 19);
            Monsters();
            Fights();
            Courts();
            HuntsPath();
            HuntsCine();
            Casts();
            Bouts();
            WalkHuds();
            GardenHuds();
            Lobbies();
            HuntMaps();
            CatPicks();
            PassHuds();
            FriendHuds();
            foreach (string f in UiDump.Faults) Console.WriteLine("NÚT KHÔNG ĂN: " + f);
            Console.WriteLine((UiDump.Faults.Count == 0 ? "UI_OK " : "UI_LỖI ") + _out);
            return UiDump.Faults.Count == 0 ? 0 : 1;
        }

        private static bool Want(string name) => _only.Length == 0 || _only.Any(o => o.EndsWith("=") ? name == o.TrimEnd('=') : name.StartsWith(o)) || name.StartsWith("*");   // * = cảnh dựng làm nền cho cảnh khác

        private sealed class Wallet : ICoinWallet
        {
            public int Coins => 0;
            public void Add(int amount, string reason) { }
            public bool TrySpend(int amount, string reason) => false;
        }

        /// <summary>Tháp đã qua `floors` tầng (sao xen kẽ 3 / 2 / 3 / 1), chọn sẵn tầng `focus` (0 = tầng kế).</summary>
        private static PetService _pets;
        private static InMemorySaveService _save;

        private static TowerService Tower(int floors, out EvolutionService evo)
        {
            var time = new ManualTimeProvider(new DateTime(2026, 12, 22, 8, 0, 0, DateTimeKind.Utc));
            var bus = new EventBus();
            GameConfig cfg = GameConfig.CreateDefault();
            var pets = new PetService(time, new SeededRandom(31), _save = new InMemorySaveService(new NewtonsoftSerializer()), bus, cfg);
            pets.LoadOrCreate("Kem");
            _pets = pets;
            var health = new HealthService(pets, time, cfg);
            evo = new EvolutionService(pets, health, time, bus, cfg);
            pets.Current.Growth.Stage = StageAt(floors);
            pets.Current.Growth.Form = StageAt(floors) >= EvolutionStage.Adult ? AdultForm.Fire : AdultForm.None;
            var tower = new TowerService(pets, evo, health, new Wallet(), bus);
            int[] stars = { 3, 2, 3, 3, 1, 3, 2, 3, 3, 2 };
            for (int n = 1; n <= floors; n++)
            {
                TowerFloor f = TowerBook.Get(n);
                int s = stars[(n * 7 + n / 10) % stars.Length];
                tower.Complete(n, true, s >= 2 ? 0.9f : 0.2f, s >= 3 ? f.TimeTarget - 10f : f.TimeTarget + 20f, n % 3 == 0);
            }
            return tower;
        }

        /// <summary>Bé vừa tới giai đoạn của tầng kế.</summary>
        private static EvolutionStage StageAt(int floors) => TowerBook.Get(Math.Min(TowerConfig.Floors, floors + 1)).Stage;

        /// <summary>Đèn nắng + máy quay của vườn (bản đồ mượn rồi trả).</summary>
        private static void Stage()
        {
            var cam = new GameObject("Main Camera").AddComponent<Camera>();
            Camera.main = cam;
            new GameObject("Sun").AddComponent<Light>();
        }

        private static TowerMap Open(int floors, int focus, out TowerService tower, Action<int> fight = null)
        {
            foreach (GameObject g in GameObject.Roots.ToArray())
                if (g.name != "Main Camera" && g.name != "Sun") UnityEngine.Object.Destroy(g);
            tower = Tower(floors, out EvolutionService evo);
            BattleElement mine = BattleSession.KitOf(evo).Element;   // như SceneFlow: Child / Teen chưa có hệ
            GrowthLook look = Look(evo.Stage, evo.Form);
            var cast = new TowerMapCast
            {
                Name = "Kem",
                Mine = t => HunterView.Create(t, MyDna, look, AccessoryKind.None),
                Foe = (t, f) => HunterView.Create(t, FoeDna(f), Look(f.Stage, f.Stage >= EvolutionStage.Adult ? (AdultForm)(int)f.Element : AdultForm.None), AccessoryKind.None),
            };
            return TowerMap.Open(tower, evo.Power, mine, true, focus > 0 ? focus : -1, fight ?? (_ => { }), () => { }, cast);
        }

        /// <summary>Cho Tools/UiTapTests: mở bản đồ tháp đã qua `floors` tầng, chạm giữa nút Vào trận; trả về tầng được gọi (0 = chạm không ăn).</summary>
        internal static int TapTower(int floors)
        {
            Resources.Loader = UiDump.LoadImage;
            Stage();
            int got = 0;
            TowerMap map = Open(floors, 0, out _, n => got = n);
            RunReady(1.9f);
            UiTap.TapText("Vào trận");
            for (int i = 0; i < 90 && got == 0; i++) UiDump.Run(1f / 30f);
            if (map != null) map.Close();
            return got;
        }

        private static readonly PetDna MyDna = DnaGenerator.Random(new SeededRandom(6UL, 23UL), 1, Species.Cat, 0);

        /// <summary>Như SceneFlow.TowerFoeDna / TowerFoeLook.</summary>
        private static PetDna FoeDna(TowerFloor f) => DnaGenerator.Random(new SeededRandom((ulong)f.Number * 7919UL + 17UL, 23UL), 1, Species.Cat, 0);
        private static GrowthLook Look(EvolutionStage stage, AdultForm form) => EvolutionRules.LookOf(stage, form, GameConfig.CreateDefault().Evolution);

        /// <summary>Chạy `seconds` giây sau khi mọi khối tháp đã lên hình (lưới dựng ở luồng nền).</summary>
        private static void RunReady(float seconds)
        {
            for (int i = 0; i < 600 && TowerMapWorld.Pending; i++)
            {
                UiDump.Run(1f / 60f, 1f / 60f);
                System.Threading.Thread.Sleep(10);
            }
            UiDump.Run(seconds);
        }

        private static void Write(string name, float at)
        {
            SceneDump.Write(Path.Combine(_out, "3d"), name, TowerMapWorld.Origin + Vector3.up * PawAI.Garden.Scenery.TowerSpireMath.Height(at));
            UiDump.Write(_out, name, "3d/" + name + "_main.png");
        }

        private static void Map(string name, int floors, int focus, int w = 1080, int h = 1920, int top = 0, int bottom = 0)
        {
            if (!Want(name)) return;
            Screen.Set(w, h, top, bottom);
            TowerMap map = Open(floors, focus, out TowerService tower);
            RunReady(1.9f);
            Write(name, focus > 0 ? focus : tower.NextFloor);
            map.Close();
        }

        /// <summary>Vừa thắng tầng `won`: bé nhảy lên, pháo hoa, sóng sáng, tầng kế mở (chụp 4 lúc).</summary>
        private static void Climb(string name, int won)
        {
            if (!Want(name)) return;
            Screen.Set(1080, 1920);
            Open(won - 1, 0, out _).Close();
            TowerMap map = Open(won, 0, out _);
            RunReady(0f);
            float[] at = { 1.15f, 0.5f, 0.45f, 0.9f };
            for (int i = 0; i < at.Length; i++)
            {
                UiDump.Run(at[i]);
                Write(name + (i + 1), won + Math.Min(1f, i * 0.4f));
            }
            map.Close();
        }

        /// <summary>Bấm Đánh: máy quay phóng vào cửa.</summary>
        private static void Enter(string name, int floors)
        {
            if (!Want(name)) return;
            Screen.Set(1080, 1920);
            TowerMap map = Open(floors, 0, out TowerService tower);
            RunReady(1.5f);
            foreach (GameObject g in GameObject.Roots.ToArray())
                foreach (UnityEngine.UI.Button b in g.GetComponentsInChildren<UnityEngine.UI.Button>(false))
                    if (b.gameObject.name == "Fight") b.onClick.Invoke();
            UiDump.Run(0.36f);
            Write(name, tower.NextFloor);
            map.Close();
        }
    }
}
