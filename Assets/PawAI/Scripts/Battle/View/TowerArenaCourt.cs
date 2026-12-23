using System.Collections.Generic;
using System.Threading.Tasks;
using PawAI.Core.Unity;
using PawAI.Garden.Scenery;
using PawAI.Garden.View;
using UnityEngine;
using UnityEngine.Rendering;
using NVec4 = System.Numerics.Vector4;

namespace PawAI.Battle.View
{
    /// <summary>
    /// Sân 1vs1 (23/12, Dat: "làm lại sân 1vs1 theo kiểu mới"): sới hội làng <see cref="DuelCourt"/> chạy trên khung sân tháp. Riêng của sân này:
    /// chọn buổi theo vườn, trống hội nảy theo nhịp đếm / lúc thắng, thú nhỏ ngồi xem ngoái theo trận và nhảy cẫng khi có đòn hay.
    /// </summary>
    public sealed partial class TowerArena
    {
        private readonly List<Transform> _drums = new List<Transform>();
        private readonly List<Guest> _guests = new List<Guest>();
        private float _drumT = 9f, _drumPower;
        private bool _court;

        private sealed class Guest
        {
            public GardenCritter View;
            public Vector3 Home;
            public float Yaw, Seed, HopT = 9f, HopHigh, Turn;
        }

        /// <summary>Sân 1vs1 (không phải tầng tháp).</summary>
        public bool Court => _court;

        /// <summary>Buổi đang có trong vườn (đọc lúc đèn vườn chưa bị trận mượn).</summary>
        private static CourtLight LightNow()
        {
            float high = 1f;
            foreach (Light l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) { high = -l.transform.forward.y; break; }
            return DuelCourt.LightOf(Shader.GetGlobalFloat("_PawAINight"), high);
        }

        /// <summary>Màu ô giữa cờ hội: màu hệ; chưa có hệ thì đỏ (bé mình) / lam (đối thủ).</summary>
        private static NVec4 FlagOf(BattleElement e, bool mine)
        {
            switch (e)
            {
                case BattleElement.Fire: return DuelCourt.Cloth("#E2512A");
                case BattleElement.Water: return DuelCourt.Cloth("#2E86C8");
                case BattleElement.Light: return DuelCourt.Cloth("#F0C748");
                case BattleElement.Steel: return DuelCourt.Cloth("#8FA3AD");
                case BattleElement.Shadow: return DuelCourt.Cloth("#6B4A9C");
                default: return DuelCourt.Cloth(mine ? "#D8574A" : "#3F7FB5");
            }
        }

        private static TowerArenaSpec CourtSpec(DuelSimulation sim, int me, CourtLight light) => new TowerArenaSpec
        {
            Theme = DuelCourt.Theme, Floor = (int)light, Radius = sim.Config.ArenaRadius, GateAngle = TowerDuelCam.GateAngle(sim, me),
            FlagMine = FlagOf(sim.Fighters[me].Kit.Element, true), FlagFoe = FlagOf(sim.Fighters[1 - me].Kit.Element, false),
        };

        /// <summary>
        /// Dựng sân 1vs1 trước ở luồng nền (lúc mở sảnh đấu, lúc ghép được đối thủ) để bấm vào trận không bị khựng. `me` = mình đứng bên nào;
        /// chưa cần biết đối thủ là ai: chỗ đứng của trận nào cũng như nhau, màu cờ tô sau.
        /// </summary>
        public static void PrepareCourt(int me = 0)
        {
            if (!TowerMats.Ready) return;
            var one = new HunterStats { Hp = 100f, Atk = 10f, Def = 1f, Spd = 1f };
            Ahead(CourtSpec(new DuelSimulation(one, one, new BattleKit(), new BattleKit(), 1UL), me, LightNow()));
        }

        /// <summary>Sân 1vs1; thiếu shader / lỗi → null (DuelScene dùng bãi cũ).</summary>
        public static TowerArena CreateCourt(Transform parent, Camera cam, DuelSimulation sim, int me, GlowFx glow) =>
            Create(parent, cam, CourtSpec(sim, me, LightNow()), glow);

        private void BuildCourt(TowerArenaScene s, System.Func<SceneryMat, Material> mat, ShadowCastingMode cast)
        {
            _runeFull = _look.Night > 0.6f ? 0.8f : _look.Night > 0.1f ? 0.6f : 0.4f;   // ban ngày dấu chân là vôi trắng, ấn sáng chỉ phớt; ra chiêu mới bừng
            foreach (NVec4 d in s.DrumAt)
            {
                MeshRenderer r = Add(s.Drum, transform, mat, cast, true);
                if (r == null) continue;
                r.transform.localPosition = new Vector3(d.X, d.Y, d.Z);
                r.transform.localRotation = Quaternion.Euler(0f, d.W, 0f);
                _drums.Add(r.transform);
            }
            for (int i = 0; i < s.Guests.Count; i++)
            {
                CourtGuest g = s.Guests[i];
                CritterRig rig = g.Kind == CourtGuestKind.Rabbit ? CritterRig.Rabbit : g.Kind == CourtGuestKind.Duck ? CritterRig.Duck : CritterRig.Duckling;
                GardenCritter c = GardenCritter.Create(rig, transform, "Guest_" + g.Kind + i, 0f, !_low);
                if (c == null) continue;
                var one = new Guest { View = c, Home = new Vector3(g.Pos.X, g.Pos.Y, g.Pos.Z), Yaw = g.Yaw, Seed = i * 1.7f };
                c.Root.localPosition = one.Home;
                c.Root.localRotation = Quaternion.Euler(0f, g.Yaw, 0f);
                _guests.Add(one);
            }
        }

        /// <summary>Đánh trống hội: 2 mặt trống nảy, khách giật mình nhổm lên nếu đánh mạnh.</summary>
        public void Drum(float power = 1f)
        {
            _drumT = 0f;
            _drumPower = power;
            foreach (Transform d in _drums) Dust(d.position + d.forward * -0.3f, 0.35f, 3);
        }

        /// <summary>Khách reo: nhảy cẫng lên, mỗi con lệch nhau chút.</summary>
        public void Cheer(float power = 1f)
        {
            for (int i = 0; i < _guests.Count; i++)
            {
                Guest g = _guests[i];
                if (g.HopT < 0.3f) continue;
                g.HopT = -0.05f * (i % 4) - 0.03f * i;
                g.HopHigh = (0.1f + 0.05f * Mathf.Abs(Mathf.Sin(g.Seed * 3f))) * power;
            }
        }

        /// <summary>Khách nhìn theo trận: `at` = chỗ đang đánh.</summary>
        private void TickCourt(float dt)
        {
            if (_drumT < 1.2f)
            {
                _drumT += dt;
                float k = _drumPower * Mathf.Exp(-_drumT * 7f) * Mathf.Cos(_drumT * 34f);
                foreach (Transform d in _drums) d.localScale = new Vector3(1f + 0.07f * k, 1f - 0.05f * k, 1f + 0.05f * k);
            }
            foreach (Guest g in _guests)
            {
                g.HopT += dt;
                float t = g.HopT, hop = 0f, squash = 0f;
                if (t > 0f && t < 0.62f)   // 2 cú nhảy ngắn dần
                {
                    float u = t < 0.34f ? t / 0.34f : (t - 0.34f) / 0.28f, high = t < 0.34f ? 1f : 0.55f;
                    hop = 4f * u * (1f - u) * high * g.HopHigh;
                    squash = u < 0.12f || u > 0.9f ? 0.1f : -0.06f;
                }
                g.View.Root.localPosition = g.Home + Vector3.up * hop;
                g.View.Body.localScale = new Vector3(1f + squash * 0.6f, 1f - squash, 1f + squash * 0.6f);
                Vector3 to = Watch - (transform.position + g.Home);
                float want = to.sqrMagnitude > 0.01f ? Mathf.Clamp(Mathf.DeltaAngle(g.Yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg), -55f, 55f) : 0f;
                g.Turn = Mathf.MoveTowards(g.Turn, want, dt * 70f);
                g.View.Root.localRotation = Quaternion.Euler(0f, g.Yaw + g.Turn * 0.45f, 0f);
                float breath = Mathf.Sin(_clock * 2.2f + g.Seed);
                g.View.Bend(0.02f * breath, 0.05f * breath, 0f, g.Turn * 0.5f * Mathf.Deg2Rad);
            }
        }

        /// <summary>Chỗ đang đánh (giữa 2 bên), DuelScene đặt mỗi khung hình.</summary>
        public Vector3 Watch { get; set; }

        private void FreeCourt()
        {
            foreach (Guest g in _guests) g.View.Destroy();
            _guests.Clear();
        }
    }
}
