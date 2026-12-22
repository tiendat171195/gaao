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
    public static class Program
    {
        private static string _out;
        private static string[] _only;

        public static int Main(string[] args)
        {
            _out = args.Length > 0 ? args[0] : "ui-out";
            _only = args.Skip(1).ToArray();
            Directory.CreateDirectory(_out);
            foreach (string f in Directory.GetFiles(_out, "*.json")) File.Delete(f);
            Map("map_new", 0, 0);
            Map("map_f13", 12, 0);
            Map("map_boss", 19, 0);
            Map("map_f34", 33, 0);
            Map("map_f58", 57, 0);
            Map("map_f100", 99, 0);
            Map("map_cleared", 12, 5);
            Map("map_locked", 12, 17);
            Map("map_tall", 25, 0, 1080, 2400, 90, 40);
            Map("map_tablet", 25, 0, 1536, 2048);
            Console.WriteLine("UI_OK " + _out);
            return 0;
        }

        private static bool Want(string name) => _only.Length == 0 || _only.Any(o => name.StartsWith(o));

        private static void Clear()
        {
            foreach (GameObject g in GameObject.Roots.ToArray()) UnityEngine.Object.Destroy(g);
        }

        private sealed class Wallet : ICoinWallet
        {
            public int Coins => 0;
            public void Add(int amount, string reason) { }
            public bool TrySpend(int amount, string reason) => false;
        }

        /// <summary>Tháp đã qua `floors` tầng (sao xen kẽ 3 / 2 / 3 / 1), chọn sẵn tầng `focus` (0 = tầng kế).</summary>
        private static TowerService Tower(int floors, out EvolutionService evo)
        {
            var time = new ManualTimeProvider(new DateTime(2026, 12, 22, 8, 0, 0, DateTimeKind.Utc));
            var bus = new EventBus();
            GameConfig cfg = GameConfig.CreateDefault();
            var pets = new PetService(time, new SeededRandom(31), new InMemorySaveService(new NewtonsoftSerializer()), bus, cfg);
            pets.LoadOrCreate("Kem");
            var health = new HealthService(pets, time, cfg);
            evo = new EvolutionService(pets, health, time, bus, cfg);
            var tower = new TowerService(pets, evo, health, new Wallet(), time, bus, utc => utc);
            int[] stars = { 3, 2, 3, 3, 1, 3, 2, 3, 3, 2 };
            for (int n = 1; n <= floors; n++)
            {
                TowerFloor f = TowerBook.Get(n);
                int s = stars[(n * 7 + n / 10) % stars.Length];
                tower.Complete(n, true, s >= 2 ? 0.9f : 0.2f, s >= 3 ? f.TimeTarget - 10f : f.TimeTarget + 20f, n % 3 == 0);
            }
            return tower;
        }

        private static void Map(string name, int floors, int focus, int w = 1080, int h = 1920, int top = 0, int bottom = 0)
        {
            if (!Want(name)) return;
            Clear();
            Screen.Set(w, h, top, bottom);
            TowerService tower = Tower(floors, out EvolutionService evo);
            BattleElement mine = floors >= 20 ? BattleElement.Fire : BattleElement.None;
            float power = tower.RecommendedPower(Math.Min(100, floors + 1)) * (floors % 2 == 0 ? 1.1f : 0.93f);
            TowerMap map = TowerMap.Open(tower, power, mine, true, focus > 0 ? focus : -1, _ => { }, () => { });
            UiDump.Run(1.6f);
            UiDump.Write(_out, name);
            map.Close();
        }
    }
}
