using System;
using System.Collections.Generic;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Garden;
using PawAI.Garden.Scenery;
using PawAI.Garden.View;
using PawAI.Pet;
using UnityEngine;
using UnityEngine.Rendering;
using NVec2 = System.Numerics.Vector2;
using NVec3 = System.Numerics.Vector3;
using Random = UnityEngine.Random;

namespace PawAI.Walk.View
{
    /// <summary>Những gì chốn nhỏ cần từ màn đi dạo (tách khỏi hình thú, HUD nên chụp thử ngoài Unity được).</summary>
    public sealed class NookHost
    {
        public Transform Stage;
        public WalkMap Map;
        public Camera Cam;
        public GlowFx Fx;
        public WalkLeaves Leaves;

        /// <summary>Chân bé (thế giới).</summary>
        public Func<Vector3> PetFeet = () => Vector3.zero;

        /// <summary>Khổ người bé lúc ngồi (xích đu đo ván, dây theo số này).</summary>
        public Func<SitBox> PetSit = () => SitBox.Default;

        /// <summary>0 = ngày .. 1 = đêm; 0 = tạnh .. 1 = mưa rào.</summary>
        public Func<float> Night = () => 0f, Rain = () => 0f;

        public Action<PetEmote> Emote = e => { };

        /// <summary>Bé lim dim 0..1 (thở cùng, ước trước đèn).</summary>
        public Action<float> Soothe = k => { };

        /// <summary>Dòng nhắc nhẹ cuối màn hình (không chặn).</summary>
        public Action<string, float> Hint = (s, t) => { };

        /// <summary>1 đợt gió lùa qua cỏ, độ mạnh 0..1.</summary>
        public Action<float> Gust = k => { };

        /// <summary>Gợn vòng trên mặt nước (thế giới), độ mạnh 0..1.</summary>
        public Action<Vector3, float> Splash = (p, k) => { };

        /// <summary>Bé vui: tim bay + kêu 1 tiếng.</summary>
        public Action Cheer = () => { };

        /// <summary>Đàn chim gần đó bay lên.</summary>
        public Action Birds = () => { };

        /// <summary>Tên bé.</summary>
        public string Name = "Bé";
    }

    /// <summary>
    /// 8 chốn nhỏ trên đường đi dạo (23/12, Dat: "thú vị hơn... mang tính khám phá chữa lành"): dựng món cử động được (xích đu, ống chuông, đèn đất, nấm sáng,
    /// chồng đá, thuyền lá) và việc nhỏ bé cùng làm với người chơi ở đó. Không điểm, không thua, không giục: để yên thì cảnh vẫn tự đung đưa, bé vẫn vui.
    /// Chỗ đặt + lưới lấy từ <see cref="WalkNookProps"/>, phần tính ở NookActs (C# thuần).
    /// </summary>
    public sealed class WalkNookView : MonoBehaviour
    {
        private const float Near = 42f;

        private readonly List<NookPlay> _plays = new List<NookPlay>();
        private NookHost _host;
        private float _floor = -1000f;

        /// <summary>Chốn bé đang ngồi (null = đang đi).</summary>
        public NookPlay Current { get; private set; }

        /// <param name="visits">Số lần đã ghé từng chốn (theo Id) trước chuyến này.</param>
        public static WalkNookView Create(NookHost host, Func<int, int> visits)
        {
            var go = new GameObject("WalkNooks");
            go.transform.SetParent(host.Stage, false);
            var v = go.AddComponent<WalkNookView>();
            v._host = host;
            foreach (WalkNook k in host.Map.Nooks)
            {
                NookPlay p = NookPlay.For(k.Act);
                try
                {
                    p.Setup(host, k, go.transform, visits != null ? visits(k.Id) : 0);
                    v._plays.Add(p);
                }
                catch (Exception e)
                {
                    Debug.LogError("[PawAI] Chốn nhỏ " + k.Name + " dựng lỗi: " + e);   // thiếu 1 chỗ chơi thì chuyến đi vẫn tiếp tục
                }
            }
            return v;
        }

        public NookPlay Play(int nook)
        {
            foreach (NookPlay p in _plays)
                if (p.Nook.Id == nook) return p;
            return null;
        }

        /// <summary>Bé vừa tới nơi.</summary>
        public void Enter(int nook)
        {
            Leave();
            Current = Play(nook);
            Current?.Begin();
        }

        /// <summary>Bé đi tiếp.</summary>
        public void Leave()
        {
            Current?.End();
            Current = null;
        }

        private void Update()
        {
            if (_host.Cam == null) return;
            float dt = Time.deltaTime;
            Vector3 eye = _host.Stage.InverseTransformPoint(_host.Cam.transform.position);
            float floor = -1000f;
            foreach (NookPlay p in _plays)
            {
                float d = new Vector2(eye.x - p.Nook.At.X, eye.z - p.Nook.At.Y).magnitude;
                p.Show(d < Near);
                if (d < Near) p.Tick(dt, d);
                if (d < 11f && p.Nook.Act != NookAct.Cairn) floor = _host.Stage.TransformPoint(new Vector3(0f, p.Floor, 0f)).y;   // nền chốn nhỏ phẳng: quầng sáng mờ dần khi chạm đất, không bị cắt ngang
                // (mỏm đá mây thì không: đèn cửa sổ dưới thung lũng nằm thấp hơn nền này)
            }
            if (Mathf.Abs(floor - _floor) < 0.001f) return;
            _floor = floor;
            GlowFx.Tone(1f, 1f, floor);
        }

        private void OnDestroy()
        {
            if (_floor > -999f) GlowFx.Tone();
        }
    }

    /// <summary>1 chốn nhỏ: phần chung (dựng lưới, đổi toạ độ, đo chỗ chạm). Mỗi việc nhỏ là 1 lớp con trong NookPlays.</summary>
    public abstract class NookPlay
    {
        protected NookHost H;
        protected Transform Root;
        protected Vector3 Fwd, Side;

        /// <summary>Số lần đã ghé trước chuyến này.</summary>
        protected int Before;

        public WalkNook Nook { get; private set; }

        /// <summary>Bé đang ở đây; ở được bao lâu (giây).</summary>
        public bool Here { get; private set; }
        public float Since { get; private set; }

        /// <summary>Người chơi đã chạm vào chưa + lần chạm gần nhất cách đây bao lâu (giây).</summary>
        public bool Touched { get; private set; }
        public float Quiet { get; private set; }

        /// <summary>Việc nhỏ đã trọn (đã thắp đèn, đặt đá, đủ nhịp thở...): để yên thì bé tự đi tiếp.</summary>
        public virtual bool Settled => Touched;

        /// <summary>Lời mời khi bé vừa tới.</summary>
        public abstract string Invite { get; }

        /// <summary>Tới nơi bao lâu thì hiện lời mời (giây): ngắm cảnh, đọc tên chốn trước đã.</summary>
        public virtual float InviteAfter => 4.4f;

        /// <summary>Đặt tay xuống đây rồi kéo là chơi với món ở đó (chuông, nấm, mặt nước, cánh hoa); false = kéo để nhìn quanh như thường.</summary>
        public virtual bool Grabs(Vector2 screen) => false;

        /// <summary>Mặt đất (hoặc mặt nước) ở đây cao bao nhiêu, toạ độ trong cảnh.</summary>
        public virtual float Floor => H.Map.Height(Nook.At.X, Nook.At.Y);

        /// <summary>Chỗ bé dõi mắt nhìn (thế giới), null = nhìn cảnh.</summary>
        public virtual Vector3? Gaze => null;

        /// <summary>Khổ tấm ván bé đang ngồi (SpeciesAvatar.Plank), null = không phải ván treo.</summary>
        public virtual Vector3? Plank => null;

        /// <summary>Bé đang cưỡi / ngồi trên món gì đó: vị trí chân + hướng (toạ độ trong cảnh). false = đứng trên đất.</summary>
        public virtual bool Seat(out Vector3 at, out Quaternion facing)
        {
            at = default;
            facing = Quaternion.identity;
            return false;
        }

        public static NookPlay For(NookAct act)
        {
            switch (act)
            {
                case NookAct.Swing: return new SwingPlay();
                case NookAct.Breathe: return new BreathePlay();
                case NookAct.Chimes: return new ChimesPlay();
                case NookAct.Lamps: return new LampsPlay();
                case NookAct.Glow: return new GlowPlay();
                case NookAct.Cairn: return new CairnPlay();
                case NookAct.LeafBoat: return new BoatPlay();
                default: return new PetalsPlay();
            }
        }

        public void Setup(NookHost host, WalkNook nook, Transform parent, int before)
        {
            H = host;
            Nook = nook;
            Before = before;
            NVec2 d = WalkNookProps.Dir(nook);
            Fwd = new Vector3(d.X, 0f, d.Y);
            Side = new Vector3(d.Y, 0f, -d.X);
            Root = new GameObject("Nook_" + nook.Act).transform;
            Root.SetParent(parent, false);
            Build();
        }

        public void Show(bool on)
        {
            if (Root.gameObject.activeSelf != on) Root.gameObject.SetActive(on);
        }

        public void Begin()
        {
            Here = true;
            Since = 0f;
            Touched = false;
            Quiet = 0f;
            Enter();
        }

        public void End()
        {
            if (!Here) return;
            Here = false;
            Leave();
        }

        /// <param name="distance">Máy quay cách chỗ ngồi bao xa (m).</param>
        public void Tick(float dt, float distance)
        {
            if (Here)
            {
                Since += dt;
                Quiet += dt;
            }
            Step(dt, distance);
        }

        /// <summary>Chạm 1 cái. Trả về true nếu chỗ chạm có gì đó đáp lại.</summary>
        public bool Tap(Vector2 screen)
        {
            if (!Here || !OnTap(screen)) return false;
            Touched = true;
            Quiet = 0f;
            return true;
        }

        /// <summary>Đang kéo ngón tay (từ `from` tới `to`, pixel).</summary>
        public void Drag(Vector2 from, Vector2 to)
        {
            if (!Here || !OnDrag(from, to)) return;
            Touched = true;
            Quiet = 0f;
        }

        /// <summary>Nhấc tay.</summary>
        public virtual void Release() { }

        /// <summary>Chạm vào bé: true = chốn này có cách đáp riêng (mỏm đá: bé gọi vọng thung lũng).</summary>
        public virtual bool TapPet() => false;

        protected abstract void Build();
        protected virtual void Enter() { }
        protected virtual void Leave() { }
        protected abstract void Step(float dt, float distance);
        protected virtual bool OnTap(Vector2 screen) => false;
        protected virtual bool OnDrag(Vector2 from, Vector2 to) => false;

        // ------------------------------------------------------------------ đồ nghề chung

        protected static Vector3 V(NVec3 p) => new Vector3(p.X, p.Y, p.Z);

        protected Vector3 World(Vector3 local) => H.Stage.TransformPoint(local);

        protected Vector3 Ground(Vector3 p, float up = 0f) => new Vector3(p.x, H.Map.Height(p.x, p.z) + up, p.z);

        protected Vector3 SeatAt(float ahead = 0f, float right = 0f, float up = 0f)
        {
            Vector3 p = new Vector3(Nook.At.X, 0f, Nook.At.Y) + Fwd * ahead + Side * right;
            return Ground(p, up);
        }

        protected Transform Piece(MeshData m, Transform parent, Vector3 at, bool shadows = true)
        {
            GameObject go = SceneryUnity.Spawn(m, parent, m.Name, shadows ? ShadowCastingMode.On : ShadowCastingMode.Off);
            if (go == null) go = new GameObject(m.Name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            return go.transform;
        }

        /// <summary>Đổi điểm trong thế giới ra pixel; false = sau lưng máy quay.</summary>
        protected bool Screen(Vector3 world, out Vector2 at)
        {
            Vector3 p = H.Cam.WorldToScreenPoint(world);
            at = new Vector2(p.x, p.y);
            return p.z > 0.05f;
        }

        /// <summary>Bề ngang ngón tay (pixel) theo cỡ màn hình.</summary>
        protected static float Finger => UnityEngine.Screen.height * 0.035f;

        /// <summary>Điểm chạm chiếu xuống mặt phẳng ngang cao `y` (toạ độ trong cảnh).</summary>
        protected bool OnPlane(Vector2 screen, float y, out Vector3 at)
        {
            Ray ray = H.Cam.ScreenPointToRay(screen);
            Vector3 o = H.Stage.InverseTransformPoint(ray.origin), d = ray.direction;
            at = default;
            if (d.y > -0.01f) return false;
            float t = (y - o.y) / d.y;
            if (t < 0f || t > 60f) return false;
            at = o + d * t;
            return true;
        }

        /// <summary>Điểm trong không khí ngay dưới ngón tay, cách máy quay `depth` m (toạ độ trong cảnh).</summary>
        protected Vector3 InAir(Vector2 screen, float depth)
        {
            Ray ray = H.Cam.ScreenPointToRay(screen);
            return H.Stage.InverseTransformPoint(ray.origin + ray.direction * depth);
        }

        /// <summary>Khoảng cách (pixel) từ điểm chạm tới đoạn a–b trên màn hình.</summary>
        protected static float ToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float l = ab.sqrMagnitude, t = l > 1e-4f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / l) : 0f;
            return (p - a - ab * t).magnitude;
        }

        protected float Pan(Vector3 world) => Screen(world, out Vector2 s) ? Mathf.Clamp((s.x / Mathf.Max(1f, UnityEngine.Screen.width) - 0.5f) * 1.2f, -0.7f, 0.7f) : 0f;

        /// <summary>Đốm sáng nhỏ bay lên quanh `at` (thế giới).</summary>
        protected void Rise(Vector3 at, float radius, int count, Color color, float size = 0.05f, float speed = 0.35f, float life = 2.2f)
        {
            for (int i = 0; i < count; i++)
            {
                Vector2 r = Random.insideUnitCircle * radius;
                H.Fx.Emit(new Glow
                {
                    Pos = at + new Vector3(r.x, Random.Range(0f, 0.12f), r.y), Vel = new Vector3(r.x * 0.2f, speed * Random.Range(0.6f, 1.3f), r.y * 0.2f), Color = color,
                    EndColor = new Color(color.r, color.g, color.b, 0f), Size = size * Random.Range(0.6f, 1.3f), EndSize = size * 0.3f, Life = life * Random.Range(0.7f, 1.2f), FadeIn = 0.15f, Drag = 0.4f, Shape = GlowShape.Dot,
                });
            }
        }

        protected static float Smooth(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        /// <summary>Tiếng nghe nhỏ dần theo khoảng cách: 1 khi bé ở đây, 0 khi xa `far` m.</summary>
        protected static float Hear(float distance, float far) => 1f - Smooth(3f, far, distance);
    }
}
