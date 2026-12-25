using PawAI.Core;
using PawAI.Core.Unity;
using PawAI.Garden.View;
using PawAI.Pet;
using PawAI.Pet.View;
using UnityEngine;

namespace PawAI.Battle.View
{
    /// <summary>
    /// Bé khi đi săn (Phase 9.3; bãi rừng 2 chiều từ Phase 11.4): hình thú của người chơi (DNA + dáng tiến hóa + phụ kiện)
    /// chạy theo Hunter (C# thuần), quay mặt theo hướng chạy / hướng quái đang đánh. Nhoài tới khi cắn, há miệng khi tung chiêu,
    /// giật lùi khi trúng đòn, ngả người khi lướt chém. Khiên / vầng sáng / giáp theo hệ do HuntFx vẽ.
    /// </summary>
    public sealed class HunterView : MonoBehaviour
    {
        private IPetAvatar _avatar;
        private PetMoodFx _fx;
        private Transform _host, _body;
        private Vector2 _pos;
        private float _yaw, _t, _lunge, _hurt, _cast;
        private bool _dead;

        /// <summary>Cảnh diễn của Leo tháp (ra trận, thắng, chạy vào cổng): dời hình khỏi chỗ đứng trong trận / quay mặt về hướng này (mặt đất), null = theo trận.</summary>
        public Vector3 Offset;
        public Vector3? Look;

        /// <summary>Trận đã xong, luật đứng yên: bỏ dáng đòn đang dở (khỏi treo lơ lửng giữa cú vồ, chạy tại chỗ), chỉ đứng / đi theo <see cref="Offset"/>.</summary>
        public bool Resting;

        private Vector2 _slide;   // Offset trên mặt đất ở khung hình trước: dời hình cũng tính là đi

        /// <summary>Leo tháp: bé nhiễm bóng đang gồng phá vây, gồng được mấy phần 0..1 (khom người, xù lên, rung); −1 = không.</summary>
        public float Brace = -1f;

        private const float BlownTime = 0.5f;
        private float _blown;

        /// <summary>Bị sóng phá vây hất: lộn ngược ra sau 1 vòng trong lúc trượt đi.</summary>
        public void OnBlown() => _blown = BlownTime;

        /// <summary>Vẽ đường săn (G70): người chơi đang vẽ, bé rạp mình lắc mông chờ lao.</summary>
        public bool Aiming;

        private const float SkidTime = 0.24f;
        private float _skid, _aim;
        private bool _onPath;

        public IPetAvatar Avatar => _avatar;

        /// <summary>Phần thân (giáp thép gắn vào đây).</summary>
        public Transform Body => _body;

        public Vector3 Center => transform.position + Vector3.up * 0.55f;

        /// <summary>Hướng bé đang nhìn (mặt đất).</summary>
        public Vector3 Forward => new Vector3(Mathf.Sin(_yaw * Mathf.Deg2Rad), 0f, Mathf.Cos(_yaw * Mathf.Deg2Rad));

        /// <summary>Miệng (đạn hệ bay ra từ đây).</summary>
        public Vector3 Mouth => _avatar != null ? _avatar.MouthPosition : Center + Forward * 0.3f;

        /// <summary>Tiếng bước, bật nhảy, đáp đất của bé (màn trận tự đặt to nhỏ + mặt đất).</summary>
        public PetBodyAudio Steps { get; private set; }

        public static HunterView Create(Transform parent, PetService pets, EvolutionService evo)
        {
            var go = new GameObject("Hunter");
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<HunterView>();
            v._body = Prim.Group(go.transform, "Body");
            var host = new GameObject("Pet");
            host.transform.SetParent(v._body, false);
            v._host = host.transform;
            v._avatar = PetAvatarFactory.Create(host, pets.Current.Dna, PetController.UsePlaceholder);
            v._avatar.SetGrowth(evo.Look);
            AccessoryView.Attach(v._avatar, pets.Cosmetics?.Equipped ?? AccessoryKind.None);   // đi săn vẫn đeo phụ kiện
            v._fx = host.AddComponent<PetMoodFx>();
            v._fx.Init(v._avatar);
            v.Steps = PetBodyAudio.Attach(host, v._avatar, null, 0f);   // im cho tới khi màn trận bật (bản đồ tháp bày nhiều bé tí hon)
            return v;
        }

        /// <summary>Bé của người khác (đối thủ 1vs1): dựng từ DNA + dáng tiến hóa + phụ kiện của họ.</summary>
        public static HunterView Create(Transform parent, PetDna dna, GrowthLook look, AccessoryKind accessory, string name = "Foe")
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<HunterView>();
            v._body = Prim.Group(go.transform, "Body");
            var host = new GameObject("Pet");
            host.transform.SetParent(v._body, false);
            v._host = host.transform;
            v._avatar = PetAvatarFactory.Create(host, dna, PetController.UsePlaceholder);
            v._avatar.SetGrowth(look);
            AccessoryView.Attach(v._avatar, accessory);
            v._fx = host.AddComponent<PetMoodFx>();
            v._fx.Init(v._avatar);
            v.Steps = PetBodyAudio.Attach(host, v._avatar, null, 0f);   // im cho tới khi màn trận bật (bản đồ tháp bày nhiều bé tí hon)
            return v;
        }

        /// <summary>Ẩn / hiện hình bé (đối thủ đang ẩn mình thì mình không thấy).</summary>
        public void SetHidden(bool hidden)
        {
            if (_host != null && _host.gameObject.activeSelf == hidden) _host.gameObject.SetActive(!hidden);
        }

        /// <summary>Đặt ngay vào chỗ (lúc vào trận, không trượt từ gốc tọa độ tới).</summary>
        public void Snap(Hunter h) => Snap(h.X, h.Y, h.FaceX, h.FaceY);

        /// <summary>Đặt ngay vào chỗ (x, y) quay mặt theo (faceX, faceY).</summary>
        public void Snap(float x, float y, float faceX, float faceY)
        {
            _pos = new Vector2(x, y);
            _yaw = Mathf.Atan2(faceX, faceY) * Mathf.Rad2Deg;
            transform.localPosition = new Vector3(_pos.x, 0f, _pos.y);
        }

        /// <summary>Nhát cào này dùng chân trước trái? (đổi mỗi nhát; HuntFx vẽ vệt cào theo đúng chiều chân.)</summary>
        public bool PawLeft { get; private set; } = true;

        /// <summary>
        /// Đòn đánh thường bắt đầu (trúng sau 0,1 s). Phase 25: loài cào (mèo...) vung chân trước lên rồi cào chéo xuống thật,
        /// đổi chân mỗi nhát; loài khác vẫn lao người tới.
        /// </summary>
        /// <param name="beat">1vs1 / Leo tháp (G69): nhịp thứ mấy của chuỗi 3 nhát (2 = nhát kết: chồm mạnh hơn, cào dài hơn); -1 = đòn thường của Săn quái.</param>
        public void OnBite(HuntLook look = HuntLook.Bite, int beat = -1)
        {
            _lunge = 0.14f;
            _lungeK = beat == 2 ? 1.7f : 1f;
            if (look != HuntLook.Swipe || _avatar == null) return;
            PawLeft = !PawLeft;
            PetEmote swipe = PawLeft ? PetEmote.SwipeLeft : PetEmote.SwipeRight;
            if (beat < 0) _avatar.PlayEmote(swipe);
            else _avatar.PlayEmote(swipe, beat == 2 ? 0.36f : 0.27f);   // chuỗi nhanh: nhát sau nối liền nhát trước
        }

        private float _lungeK = 1f, _step = -1f, _stepSide, _charge;
        private bool _hop;

        /// <summary>1vs1 / Leo tháp (G69): bước chân giữa 2 chuỗi cào (bật lùi / lượn quanh) + đang gồng chiêu, để vẽ dáng tương ứng.</summary>
        public void Read(DuelFighter f, DuelConfig cfg)
        {
            _hop = f.Foot == DuelFoot.Hop;
            float life = _hop ? cfg.HopBackSeconds : cfg.CircleSeconds;
            _step = f.Foot != DuelFoot.None && f.FootLeft > 0f ? 1f - Mathf.Clamp01(f.FootLeft / Mathf.Max(0.01f, life)) : -1f;
            _stepSide = f.FootSide;
            _charge = f.CastLeft > 0f ? 1f : 0f;
        }

        /// <summary>Bấm Vồ (Phase 24): kêu 1 tiếng, thân vồng lên theo đường bay (Tick đọc Hunter.Pounce*).</summary>
        public void OnPounce() => _avatar.PlayCry();

        public void OnHurt() => _hurt = 0.25f;

        /// <summary>Tung chiêu / bắn đạn: há miệng, nhún.</summary>
        public void OnCast(bool big)
        {
            _cast = big ? 0.35f : 0.12f;
            if (big) _avatar.PlayCry();
        }

        public void OnUltimate()
        {
            _avatar.PlayHop();
            _avatar.PlayCry();
            _fx.Hearts(2);
        }

        /// <summary>Lên / xuống sân khấu của hoạt cảnh cận mặt (G72): đứng thẳng lại ngay, bỏ dáng đòn đang dở, để avatar tự diễn.</summary>
        public void OnStage(bool on)
        {
            Resting = on;
            _leapT = -1f;
            Look = on ? Forward : (Vector3?)null;   // đang quay cận mặt: đứng nguyên hướng đang nhìn, đừng xoay theo quái giữa khung hình
            if (!on)
            {
                Gaze(null);
                (_avatar as SpeciesAvatar)?.CancelAttack();
                return;
            }
            _lunge = _hurt = _cast = _skid = _aim = _blown = 0f;
            _onPath = false;
            _body.localPosition = Vector3.zero;
            _body.localRotation = Quaternion.identity;
            _body.localScale = Vector3.one;
            _avatar.SetMoveSpeed(0f);
            _avatar.SetPose(AvatarPose.Idle);
        }

        /// <summary>Quay đầu nhìn vào 1 điểm (máy quay cận mặt), null = nhìn thẳng.</summary>
        public void Gaze(Vector3? at) => (_avatar as SpeciesAvatar)?.LookAt(at);

        /// <summary>Diễn 1 dáng đòn (hoạt cảnh cận mặt): lấy đà `windup` giây, giữ `hold` giây.</summary>
        public void Act(AttackMotion motion, float windup, float hold) => (_avatar as SpeciesAvatar)?.PlayAttack(motion, windup, hold);

        /// <summary>Nhảy vút lên rồi đáp xuống đúng sau `seconds` giây (hoạt cảnh cận mặt hệ Thép: chạm đất là bung).</summary>
        public void Leap(float seconds)
        {
            (_avatar as SpeciesAvatar)?.PlayLeap(seconds);
            _leapT = 0f;
            _leapFor = seconds;
        }

        private float _leapT = -1f, _leapFor;

        public void OnWin()
        {
            _avatar.PlayHop();
            _avatar.PlayCry();
            _fx.Hearts(3);
        }

        public void OnDead()
        {
            _dead = true;
            _avatar.SetPose(AvatarPose.Sleep);
            _avatar.SetMoveSpeed(0f);
        }

        /// <summary>Thua mà còn đứng (hết giờ, bỏ cuộc): cụp tai, cúi đầu, đuôi buông.</summary>
        public void OnSad()
        {
            _avatar.SetLook(new AvatarLook { EyeOpen = 0.62f, Droop = 1f, Slump = 0.9f });
            _avatar.PlayCry();
        }

        /// <summary>Trượt mượt tới (x, y) + quay mặt. Trả tốc độ (m/s) để chọn dáng đi / chạy.</summary>
        private float Follow(float x, float y, float faceX, float faceY, bool dash, float dt, float glue = 24f)
        {
            _t += dt;
            Vector2 prev = _pos + _slide;
            _pos = Vector2.Lerp(_pos, new Vector2(x, y), 1f - Mathf.Exp(-dt * glue));
            _slide = new Vector2(Offset.x, Offset.z);
            float v = dt > 0f ? (_pos + _slide - prev).magnitude / dt : 0f;
            transform.localPosition = new Vector3(_pos.x, 0f, _pos.y) + Offset;
            if (Look.HasValue)
            {
                faceX = Look.Value.x;
                faceY = Look.Value.z;
            }
            float want = Mathf.Atan2(faceX, faceY) * Mathf.Rad2Deg;   // hình thú nhìn về +z
            _yaw = Mathf.LerpAngle(_yaw, want, 1f - Mathf.Exp(-dt * (dash ? 30f : 14f)));
            _host.localRotation = Quaternion.Euler(0f, _yaw, 0f);
            return v;
        }

        public void Tick(Hunter h, float dt)
        {
            bool roll = h.Action == HunterAction.Roll && h.RollLeft > 0f;
            bool path = h.Action == HunterAction.Path;
            float v = Follow(h.X, h.Y, h.FaceX, h.FaceY, !Resting && (h.Action == HunterAction.Dash || roll || path), dt, path || _skid > 0f ? 55f : 24f);
            if (_dead || Resting)
            {
                float k = 1f - Mathf.Exp(-dt * 12f);
                _body.localPosition = Vector3.Lerp(_body.localPosition, Vector3.zero, k);
                _body.localRotation = Quaternion.Slerp(_body.localRotation, Quaternion.identity, k);
                _body.localScale = Vector3.Lerp(_body.localScale, Vector3.one, k);
                if (_leapT >= 0f)
                {
                    _leapT += dt;
                    float up = Mathf.Clamp01((_leapT - 0.05f) / Mathf.Max(0.05f, _leapFor - 0.05f));
                    _body.localPosition = Vector3.up * (4f * up * (1f - up) * 0.38f);
                    if (_leapT >= _leapFor) _leapT = -1f;
                }
                if (!_dead) Stride(v);
                return;
            }

            // nhoài tới khi cắn, giật lùi khi bị đánh, nhún khi tung chiêu, ngả người khi lướt chém
            _lunge = Mathf.Max(0f, _lunge - dt);
            _hurt = Mathf.Max(0f, _hurt - dt);
            _cast = Mathf.Max(0f, _cast - dt);
            float lunge = _lunge > 0f ? Mathf.Sin(_lunge / 0.14f * Mathf.PI) * 0.25f * _lungeK : 0f;
            float knock = _hurt > 0f ? -Mathf.Sin(_hurt / 0.25f * Mathf.PI) * 0.22f : 0f;
            Vector3 fwd = Forward;
            float hop = _cast > 0f ? Mathf.Sin(Mathf.Clamp01(_cast / 0.35f) * Mathf.PI) * 0.12f : 0f;
            bool pounce = h.Action == HunterAction.Pounce;
            float arc = 0f, tilt = 0f;
            if (pounce && !h.PounceLanded)   // vồ: bay vồng lên, chúi đầu xuống khi gần đáp
            {
                float k = Mathf.Clamp01(h.PounceT / Mathf.Max(0.01f, h.PounceDur));
                arc = Mathf.Sin(k * Mathf.PI) * 0.55f;
                tilt = Mathf.Lerp(-22f, 30f, k);
            }
            else if (pounce) tilt = 30f * Mathf.Max(0f, 1f - h.PounceT / 0.18f);   // vừa đáp: đè xuống con mồi
            bool dash = h.Action == HunterAction.Dash;
            Vector3 side = new Vector3(fwd.z, 0f, -fwd.x);
            if (roll)   // G60 lướt né: cuộn tròn 1 vòng sát đất (G60), người co lại
            {
                float k = Mathf.Clamp01(h.RollT / Mathf.Max(0.01f, h.RollT + h.RollLeft));
                _body.localPosition = Vector3.up * (Mathf.Sin(k * Mathf.PI) * 0.18f);
                _body.localRotation = Quaternion.AngleAxis(360f * k, side);
                _body.localScale = new Vector3(0.88f, 0.82f, 0.88f);
                _avatar.SetMoveSpeed(8f);
                _avatar.SetPose(AvatarPose.Run);
                return;
            }
            if (_onPath && !path) _skid = SkidTime;   // vừa hết đường: phanh kít
            _onPath = path;
            _skid = path ? 0f : Mathf.Max(0f, _skid - dt);
            _aim = Mathf.MoveTowards(_aim, Aiming && !path ? 1f : 0f, dt * 8f);
            if (path)   // lao theo nét vẽ: người dài ra, rạp sát đất, nhấp nhô theo sải chân
            {
                float gallop = Mathf.Sin(_t * 38f);
                _body.localPosition = Vector3.up * (0.05f + 0.05f * gallop);
                _body.localRotation = Quaternion.AngleAxis(10f + 7f * gallop, side);
                _body.localScale = new Vector3(0.9f, 0.88f, 1.2f);
                _avatar.SetMoveSpeed(9f);
                _avatar.SetPose(AvatarPose.Run);
                return;
            }
            if (_skid > 0f && _lunge <= 0f && _hurt <= 0f)   // phanh: ngả ra sau, ghì thấp
            {
                float k = _skid / SkidTime;
                _body.localPosition = fwd * (0.1f * k);
                _body.localRotation = Quaternion.AngleAxis(-15f * k, side);
                _body.localScale = new Vector3(1f + 0.06f * k, 1f - 0.12f * k, 1f - 0.04f * k);
                Stride(0f);
                return;
            }
            if (_aim > 0f && _lunge <= 0f && _hurt <= 0f && _cast <= 0f)
            {
                float wag = Mathf.Sin(_t * 17f) * _aim;
                _body.localPosition = side * (0.03f * wag);
                _body.localRotation = Quaternion.AngleAxis(6f * wag, Vector3.up) * Quaternion.AngleAxis(9f * _aim, side);
                _body.localScale = new Vector3(1f + 0.05f * _aim, 1f - 0.11f * _aim, 1f + 0.02f * _aim);
                Stride(v);
                return;
            }
            _blown = Mathf.Max(0f, _blown - dt);
            if (_blown > 0f)
            {
                float k = 1f - _blown / BlownTime, spin = 1f - (1f - k) * (1f - k);
                _body.localPosition = Vector3.up * (Mathf.Sin(k * Mathf.PI) * 0.5f);
                _body.localRotation = Quaternion.AngleAxis(-360f * spin, side);
                _body.localScale = new Vector3(0.94f, 0.9f, 0.94f);
                _avatar.SetMoveSpeed(6f);
                _avatar.SetPose(AvatarPose.Run);
                return;
            }
            if (Brace >= 0f)
            {
                _body.localPosition = side * (Mathf.Sin(_t * 74f) * 0.014f * (0.4f + Brace));
                _body.localRotation = Quaternion.AngleAxis(12f * Brace, side);
                _body.localScale = new Vector3(1f + 0.1f * Brace, 1f - 0.14f * Brace, 1f + 0.05f * Brace);
                _avatar.SetMoveSpeed(0f);
                _avatar.SetPose(AvatarPose.Idle);
                return;
            }
            if (_step >= 0f || _charge > 0f)   // G69: bật lùi vồng lên ngửa người / lượn nghiêng vào trong; gồng: thu mình, run lên
            {
                float up = _step >= 0f && _hop ? Mathf.Sin(_step * Mathf.PI) : 0f, lean = _step >= 0f && !_hop ? Mathf.Sin(_step * Mathf.PI) * 13f * _stepSide : 0f, crouch = _step < 0f ? _charge : 0f;
                _body.localPosition = fwd * (lunge + knock) + Vector3.up * (0.34f * up) + side * (Mathf.Sin(_t * 80f) * 0.012f * crouch);
                _body.localRotation = Quaternion.AngleAxis(-16f * up - 9f * crouch, side) * Quaternion.AngleAxis(lean, fwd);
                _body.localScale = new Vector3(1f + 0.07f * crouch, 1f - 0.1f * crouch + 0.05f * up, 1f + 0.03f * crouch);
                Stride(v);
                return;
            }
            _body.localPosition = fwd * (lunge + knock) + Vector3.up * (hop + arc);
            _body.localRotation = dash ? Quaternion.AngleAxis(20f, side) : pounce ? Quaternion.AngleAxis(tilt, side) : Quaternion.identity;
            _body.localScale = dash ? new Vector3(0.92f, 0.92f, 1.12f) : pounce && !h.PounceLanded ? new Vector3(0.9f, 0.95f, 1.18f) : Vector3.one;

            Stride(dash || (pounce && !h.PounceLanded) ? 7f : v);
        }

        private void Stride(float speed)
        {
            _avatar.SetMoveSpeed(speed);
            _avatar.SetPose(speed > 2.4f ? AvatarPose.Run : speed > 0.15f ? AvatarPose.Walk : AvatarPose.Idle);
        }
    }
}

namespace PawAI.Battle.View
{
    /// <summary>Túi hạt giống quái rơi ra (Phase 10.3): bật lên khỏi chỗ quái ngã, lơ lửng 1 chút rồi bay vào bé và nhỏ dần.</summary>
    public sealed class SeedPickup : MonoBehaviour
    {
        private System.Func<Vector3> _target;
        private Vector3 _from;
        private float _t;

        public static void Spawn(Transform parent, Vector3 at, System.Func<Vector3> target)
        {
            var go = new GameObject("SeedPickup");
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            Prim.Make(PrimitiveType.Sphere, go.transform, Vector3.zero, new Vector3(0.2f, 0.24f, 0.2f), Prim.Hex("#C08A4A"), smoothness: 0.2f);
            Prim.Make(PrimitiveType.Cylinder, go.transform, new Vector3(0f, 0.13f, 0f), new Vector3(0.1f, 0.02f, 0.1f), Prim.Hex("#8A5A2B"));
            Prim.Make(PrimitiveType.Sphere, go.transform, new Vector3(0.04f, 0.19f, 0f), new Vector3(0.1f, 0.03f, 0.06f), Prim.Hex("#7CC36B"),
                      rotation: Quaternion.Euler(0f, 0f, 30f));
            SeedPickup p = go.AddComponent<SeedPickup>();
            p._from = at;
            p._target = target;
        }

        private void Update()
        {
            _t += Time.deltaTime;
            if (_t < 0.45f)   // bật lên + xoay
            {
                float k = _t / 0.45f;
                transform.position = _from + Vector3.up * (Mathf.Sin(k * Mathf.PI * 0.5f) * 0.6f);
                transform.rotation = Quaternion.Euler(0f, _t * 360f, 0f);
                return;
            }
            float f = Mathf.Clamp01((_t - 0.45f) / 0.4f);   // bay vào bé
            Vector3 top = _from + Vector3.up * 0.6f;
            Vector3 to = _target != null ? _target() : top;
            transform.position = Vector3.Lerp(top, to, f * f);
            transform.localScale = Vector3.one * (1f - 0.8f * f);
            if (f >= 1f) Destroy(gameObject);
        }
    }
}
