using System.Collections.Generic;
using PawAI.Core.Unity;
using PawAI.Pet;
using PawAI.Pet.View;
using UnityEngine;

namespace PawAI.Battle.View
{
    /// <summary>Cách thân thú ra đòn (Phase 11.2): lao tới / đứng tung chiêu từ xa / bay lên tụ lực / lướt như bóng.</summary>
    public enum AttackStyle { Dash, Cast, Rise, Blink }

    /// <summary>
    /// Thân 1 bên trong trận (thú hoặc hình nộm). Vuốt xong là chuyển động NGAY: nhún lấy đà rồi lao / nhảy / xoay tới,
    /// tới sát đối thủ đúng lúc đòn trúng (hết thời gian vung đòn), rồi lùi về. Chiêu từ xa (cầu lửa, tia sáng...) thì
    /// ngả người lấy đà rồi hất tới đúng lúc phóng; Tuyệt chiêu từ xa thì bay lên tụ lực. Giật lùi khi trúng đòn, thủ thế khi đỡ,
    /// choáng khi bị phản đòn / cắt đòn, ngã khi bị hạ. Phase 16: nhảy vòng cung, bổ xuống từ trên cao, né lướt sang bên
    /// (nghiêng người theo), bị húc kéo rơi xuống, thu mình gồng lực khi bạn giữ ngón tay.
    /// Khiên, vầng Nộ, lửa cháy... vẽ ở SkillFx. Chỉ là hình — luật nằm ở BattleSimulation.
    /// </summary>
    public sealed class FighterRig : MonoBehaviour
    {
        private const float RecoverSeconds = 0.22f;

        private Transform _body;
        private Vector3 _bodyScale = Vector3.one;
        private Transform[] _arms;
        private bool _dummyTurn;   // hình nộm model: tay gắn liền thân, vung tay = xoay người
        private Quaternion _rest = Quaternion.identity;
        private IPetAvatar _avatar;
        private Vector3 _home;
        private float _facing;

        // ra đòn: chạy theo thời gian vung đòn, tới sát đối thủ đúng lúc đòn trúng
        private MoveKind _atkMove;
        private AttackStyle _style;
        private float _atkT = -1f, _atkDur = 0.3f, _holdT, _hold, _release = 0.5f;
        private Vector3 _atkOffset;
        private float _atkLean, _atkYaw;

        // lùi về sau khi đòn trúng / bị cắt
        private Vector3 _recFrom;
        private float _recT = -1f, _recLean, _recYaw;

        private float _lungeT = -1f, _flinchT = -1f, _flinchPower, _guardT = -1f, _dizzyT = -1f;

        /// <summary>&gt; 0: bẹp xuống (lấy đà / trúng đòn), &lt; 0: vươn dài (lao tới); tự về 0.</summary>
        private float _squash;

        private bool _down;
        private float _downT;

        // Phase 16: nhảy / rơi / né / gồng lực (chạy theo sự kiện của trận, nhanh chậm theo Speed)
        private const float JumpHeight = 0.95f, DodgeReach = 0.75f;
        private float _jumpT = -1f, _jumpDur = 0.6f, _fallT = -1f, _fallFrom, _diveFrom;
        private float _dodgeT = -1f, _dodgeDur = 0.32f;
        private int _dodgeDir = 1;
        private float _charge;

        public IPetAvatar Avatar => _avatar;

        /// <summary>Điểm giữa người (để đặt hiệu ứng).</summary>
        public Vector3 Center => transform.position + Vector3.up * (0.6f * BodyScale);

        /// <summary>+1 = nhìn sang phải (thú mình), -1 = nhìn sang trái (đối thủ).</summary>
        public float Facing => _facing;

        /// <summary>Phần thân (nhún / nghiêng / xoay theo đòn) — giáp thép gắn vào đây.</summary>
        public Transform Body => _body;

        /// <summary>Cỡ thân so với thường (trùm Thám hiểm to hơn).</summary>
        public float BodyScale => _bodyScale.x;

        /// <summary>Miệng (chiêu từ xa phóng ra từ đây); hình nộm không có miệng thì lấy trước ngực.</summary>
        public Vector3 Mouth =>
            _avatar != null ? _avatar.MouthPosition : Center + new Vector3(0.3f * _facing, 0.12f, 0f) * BodyScale;

        /// <summary>Đang đầy Nộ + đã mở Tuyệt chiêu (SkillFx vẽ vầng sáng dưới chân).</summary>
        public bool RageAura { get; private set; }

        /// <summary>Đang thủ thế (vuốt xuống) — 0..1 theo nhịp khiên.</summary>
        public float GuardAmount { get; private set; }

        /// <summary>Đang ở trên cao bao nhiêu mét (nhảy / bổ xuống) — camera nâng theo.</summary>
        public float AirHeight { get; private set; }

        /// <summary>Đang lướt sang bên bao nhiêu mét vì né (+ = sang phải của thân này).</summary>
        public float DodgeOffset { get; private set; }

        /// <summary>
        /// Tốc độ trận so với giờ thật (Mode Huấn luyện chạy 0,75×, slow-mo 0,3×): động tác ra đòn chạy theo
        /// để tới sát đối thủ đúng lúc luật tính đòn trúng.
        /// </summary>
        public float Speed { get; set; } = 1f;

        public void Init(Transform body, float facing, IPetAvatar avatar, Transform[] arms = null)
        {
            _body = body;
            _bodyScale = body.localScale;   // cỡ gốc (trùm Thám hiểm to hơn): nhún / vươn nhân trên cỡ này
            _facing = facing;
            _avatar = avatar;
            _arms = arms;
            _dummyTurn = avatar == null && arms == null;
            if (_dummyTurn) _rest = body.localRotation;   // giữ hướng đặt sẵn (mặt quay về bé)
            _home = transform.localPosition;
        }

        /// <summary>
        /// Bắt đầu ra đòn: thấy chuyển động ngay frame này, chạm đối thủ sau `windup` giây.
        /// style: lao tới / tung chiêu từ xa (hất tới ở mốc `release` 0..1) / bay lên tụ lực / lướt bóng.
        /// hold: chiêu nhiều đòn (phun lửa, vòi rồng...) giữ dáng phóng thêm bấy nhiêu giây sau đòn đầu.
        /// </summary>
        public void Attack(MoveKind move, float windup, AttackStyle style = AttackStyle.Dash, float hold = 0f, float release = 0.5f, AttackMotion? motion = null)
        {
            _atkMove = move;
            _style = style;
            _atkDur = Mathf.Max(0.08f, windup);
            _atkT = 0f;
            _holdT = 0f;
            _hold = Mathf.Max(0f, hold);
            _release = Mathf.Clamp(release, 0.1f, 0.95f);
            _recT = -1f;
            _squash = move == MoveKind.Quick ? 0.14f : 0.22f;   // nhún lấy đà
            _charge = 0f;
            if (move == MoveKind.Dive)   // bổ xuống: lao từ độ cao đang có, thôi vòng cung nhảy
            {
                _diveFrom = AirHeight;
                _jumpT = _fallT = -1f;
                _squash = -0.08f;
            }
            if (_avatar is SpeciesAvatar sa)   // Phase 19.5: ra đòn bằng tay chân theo loài (cào, mổ, vỗ cánh, quất đuôi, đá hậu, siết...)
                sa.PlayAttack(motion ?? SpeciesAvatar.MotionOf(sa.Species, (int)move), _atkDur, _hold);   // Phase 20: chiêu riêng của dạng có dáng ra chiêu riêng
            else if (move == MoveKind.Ultimate || style == AttackStyle.Cast) _avatar?.PlayCry();   // há miệng phun / gầm lên
        }

        /// <summary>Nhảy lên (Jumped): bay vòng cung trong `seconds` giây của trận rồi tự đáp (Landed tới sớm thì đáp ngay).</summary>
        public void Jump(float seconds)
        {
            _jumpT = 0f;
            _jumpDur = Mathf.Max(0.1f, seconds);
            _fallT = -1f;
            _squash = 0.2f;   // nhún lấy đà
            _charge = 0f;
            if (_avatar is SpeciesAvatar sa) sa.PlayLeap(_jumpDur);   // cảnh đã nâng thân: avatar chỉ diễn dáng (đạp, co chân, vươn chân đáp)
            else _avatar?.PlayHop();
        }

        /// <summary>Chạm đất (Landed). hard = bổ xuống tới đất / bị húc kéo xuống: bẹp mạnh hơn. Còn trên cao thì rơi nhanh xuống.</summary>
        public void Land(bool hard)
        {
            if (AirHeight > 0.02f && !(_atkT >= 0f && _atkMove == MoveKind.Dive))
            {
                _fallFrom = AirHeight;
                _fallT = 0f;
            }
            _jumpT = -1f;
            _squash = Mathf.Max(_squash, hard ? 0.3f : 0.16f);
        }

        /// <summary>Né sang bên (Dodged): dir +1 = sang phải của thân này. Lướt ra rồi về trong `seconds` giây của trận.</summary>
        public void Dodge(int dir, float seconds)
        {
            _dodgeT = 0f;
            _dodgeDur = Mathf.Max(0.1f, seconds);
            _dodgeDir = dir < 0 ? -1 : 1;
            _guardT = -1f;
        }

        /// <summary>Bạn đang giữ ngón tay gồng lực (0..1, chỉ thú mình): thu mình lại, gần đủ lực thì rung nhẹ.</summary>
        public void SetCharge(float k) => _charge = Mathf.Clamp01(k);

        /// <summary>PvP qua máy chủ: vừa vuốt xong là nhún ngay trên máy mình, trong lúc chờ máy chủ chốt nét (đỡ cảm giác trễ mạng).</summary>
        public void Anticipate()
        {
            if (_atkT < 0f) _squash = Mathf.Max(_squash, 0.1f);
        }

        /// <summary>Đòn vừa chạm (trúng / bị đỡ): lùi về. Không đang ra đòn (phản đòn) thì lao nhanh tới rồi về.</summary>
        public void Strike(bool heavy)
        {
            if (_atkT >= 0f)
            {
                if (_hold > 0f) return;   // chiêu nhiều đòn: còn phun / chém tiếp, tự lùi về khi hết
                BeginRecover();
                _squash = -0.1f;
                return;
            }
            _lungeT = 0f;
            if (heavy) _avatar?.PlayHop();
        }

        /// <summary>Đòn bị cắt ngang / bị phản đòn: thôi lao, lùi về.</summary>
        public void CancelAttack()
        {
            if (_atkT >= 0f) BeginRecover();
            (_avatar as SpeciesAvatar)?.CancelAttack();
        }

        /// <summary>Giật lùi khi trúng đòn. Không hủy đòn đang ra (đòn Nhanh không cắt được đòn của mình — luật quyết định qua Interrupted).</summary>
        public void Flinch(float power)
        {
            _flinchT = 0f;
            _flinchPower = Mathf.Clamp(power, 0.3f, 1.5f);
            _squash = 0.12f * _flinchPower;
            _avatar?.PlayRefuse();
        }

        public void Guard() => _guardT = 0f;

        public void Dizzy() => _dizzyT = 0f;

        /// <summary>Đầy Nộ (và đã mở Tuyệt chiêu): SkillFx vẽ vầng sáng dưới chân.</summary>
        public void SetRageAura(bool on) => RageAura = on && !_down;

        public void Knockout()
        {
            _down = true;
            _downT = 0f;
            Land(true);
            _charge = 0f;
            RageAura = false;
            CancelAttack();
            if (_avatar != null)
            {
                _avatar.SetPose(AvatarPose.Sleep);
                _avatar.SetLook(new AvatarLook { EyeOpen = 0f, Droop = 1f });
            }
        }

        public void Cheer() => _avatar?.PlayCry();

        private void BeginRecover()
        {
            _recFrom = _atkOffset;
            _recLean = _atkLean;
            _recYaw = _atkYaw;
            _recT = 0f;
            _atkT = -1f;
        }

        private static float EaseOut(float t) => 1f - (1f - t) * (1f - t);

        private static float EaseInOut(float t) => t * t * (3f - 2f * t);

        /// <summary>Dáng ra đòn ở tiến độ p (0..1) của thời gian vung đòn; p = 1 là lúc chạm đối thủ.</summary>
        private void AttackPose(float p, out Vector3 off, out float lean, out float yaw)
        {
            float f = _facing;
            yaw = 0f;
            if (_style == AttackStyle.Cast)   // đứng tại chỗ: ngả người lấy đà rồi hất tới đúng lúc phóng chiêu
            {
                if (p < _release)
                {
                    float c = EaseOut(p / _release);
                    off = new Vector3(-0.12f * c * f, 0.03f * c, 0f);
                    lean = -15f * c;
                }
                else
                {
                    float q = Mathf.Clamp01((p - _release) / 0.25f);
                    off = new Vector3((-0.12f + 0.32f * EaseOut(q)) * f, 0.03f * (1f - q), 0f);
                    lean = -15f + 27f * EaseOut(q);
                }
                return;
            }
            if (_style == AttackStyle.Rise)   // bay lên tụ lực (rung), phóng Tuyệt chiêu từ trên cao rồi đáp xuống
            {
                float c = EaseOut(Mathf.Clamp01(p / 0.7f));
                float q = Mathf.Clamp01((p - 0.7f) / 0.3f);
                off = new Vector3((Mathf.Sin(Time.time * 60f) * 0.02f * (1f - q) - 0.08f * c + 0.16f * q) * f, 0.55f * c - 0.08f * q, 0f);
                lean = -10f * c + 22f * q;
                return;
            }
            if (_style == AttackStyle.Blink)   // lướt như bóng: thu mình rồi vụt tới rất nhanh
            {
                if (p < 0.55f)
                {
                    float c = p / 0.55f;
                    off = new Vector3(-0.06f * c * f, -0.05f * c, 0f);
                    lean = -6f * c;
                }
                else
                {
                    float q = (p - 0.55f) / 0.45f;
                    off = new Vector3((-0.06f + 1.05f * q * q) * f, -0.05f * (1f - q), 0f);
                    lean = 18f * q;
                }
                return;
            }
            switch (_atkMove)
            {
                case MoveKind.Quick:   // phóng thẳng tới
                    off = new Vector3(0.75f * EaseOut(p) * f, 0f, 0f);
                    lean = 16f * p;
                    break;
                case MoveKind.Heavy:   // nhún xuống rồi bật nhảy tới
                    if (p < 0.4f)
                    {
                        float c = p / 0.4f;
                        off = new Vector3(-0.1f * c * f, -0.06f * c, 0f);
                        lean = -10f * c;
                    }
                    else
                    {
                        float q = (p - 0.4f) / 0.6f;
                        off = new Vector3((-0.1f + 0.95f * EaseOut(q)) * f, Mathf.Sin(q * Mathf.PI) * 0.38f, 0f);
                        lean = 22f * q;
                    }
                    break;
                case MoveKind.Special:   // vừa xoay 1 vòng vừa lao tới
                case MoveKind.Special2:
                case MoveKind.Special3:
                    off = new Vector3(0.8f * EaseOut(p) * f, Mathf.Sin(p * Mathf.PI) * 0.12f, 0f);
                    lean = 10f * p;
                    yaw = (_atkMove == MoveKind.Special2 ? 720f : 360f) * EaseInOut(p);   // chiêu lốc xoáy: xoay 2 vòng
                    break;
                case MoveKind.Dive:   // bổ xuống: lao chéo từ trên cao xuống đầu đối thủ, nhanh dần
                {
                    float q = p * p;
                    off = new Vector3(0.85f * q * f, _diveFrom * (1f - q) + 0.15f * Mathf.Sin(p * Mathf.PI), 0f);
                    lean = 38f * p;
                    break;
                }
                default:   // Tuyệt chiêu: bay lên tụ lực (rung) rồi lao bổ xuống đối thủ
                    if (p < 0.6f)
                    {
                        float c = p / 0.6f;
                        off = new Vector3((Mathf.Sin(Time.time * 70f) * 0.025f - 0.08f * c) * f, 0.32f * EaseOut(c), 0f);
                        lean = -12f * c;
                    }
                    else
                    {
                        float q = (p - 0.6f) / 0.4f;
                        off = new Vector3((-0.08f + 1.03f * q * q) * f, 0.32f * (1f - q), 0f);
                        lean = 25f * q;
                    }
                    break;
            }
        }

        private void Update()
        {
            if (_body == null) return;
            float dt = Time.deltaTime;
            Vector3 offset = Vector3.zero;
            float lean = 0f, yaw = 0f;
            if (_atkT >= 0f)
            {
                _atkT += dt * Mathf.Max(0.05f, Speed) / _atkDur;
                AttackPose(Mathf.Clamp01(_atkT), out _atkOffset, out _atkLean, out _atkYaw);
                // không có sự kiện trúng (hết trận...) / chiêu nhiều đòn phun xong: tự lùi về
                if (_atkT >= 1f && (_holdT += dt * Mathf.Max(0.05f, Speed)) > Mathf.Max(0.12f, _hold)) BeginRecover();
                else
                {
                    offset += _atkOffset;
                    lean += _atkLean;
                    yaw += _atkYaw;
                }
            }
            if (_recT >= 0f)
            {
                _recT += dt / RecoverSeconds;
                float r = EaseOut(Mathf.Clamp01(_recT));
                offset += Vector3.Lerp(_recFrom, Vector3.zero, r);
                lean += Mathf.Lerp(_recLean, 0f, r);
                yaw += Mathf.LerpAngle(_recYaw, 0f, r);
                if (_recT >= 1f) _recT = -1f;
            }
            if (_lungeT >= 0f)  // phản đòn: lao tới rồi lùi về
            {
                _lungeT += dt / 0.28f;
                float t = Mathf.Clamp01(_lungeT);
                offset.x += Mathf.Sin(t * Mathf.PI) * 0.55f * _facing;
                lean += Mathf.Sin(t * Mathf.PI) * 14f;
                if (_lungeT >= 1f) _lungeT = -1f;
            }
            if (_flinchT >= 0f) // giật lùi
            {
                _flinchT += dt / 0.35f;
                float t = Mathf.Clamp01(_flinchT);
                offset.x -= Mathf.Sin(t * Mathf.PI) * 0.25f * _flinchPower * _facing;
                offset.y += Mathf.Sin(t * Mathf.PI) * 0.06f * _flinchPower;
                lean -= Mathf.Sin(t * Mathf.PI) * 12f * _flinchPower;
                if (_flinchT >= 1f) _flinchT = -1f;
            }
            // Phase 16: nhảy vòng cung / rơi xuống / né lướt sang bên
            float air = 0f, roll = 0f;
            float speed = Mathf.Max(0.05f, Speed);
            if (_jumpT >= 0f)
            {
                _jumpT += dt * speed / _jumpDur;
                float u = Mathf.Clamp01(_jumpT);
                air = JumpHeight * BodyScale * 4f * u * (1f - u);
                lean += Mathf.Lerp(-10f, 12f, u);   // ngả ra sau lúc bay lên, chúi tới lúc xuống
                _squash = Mathf.Min(_squash, -0.05f * Mathf.Sin(u * Mathf.PI));   // duỗi người trên không
                if (_jumpT >= 1f)
                {
                    _jumpT = -1f;
                    air = 0f;
                }
            }
            else if (_fallT >= 0f)
            {
                _fallT += dt * speed / 0.14f;
                float u = Mathf.Clamp01(_fallT);
                air = _fallFrom * (1f - u * u);
                if (_fallT >= 1f) _fallT = -1f;
            }
            offset.y += air;
            AirHeight = air + (_atkT >= 0f && _atkMove == MoveKind.Dive ? Mathf.Max(0f, _atkOffset.y) : 0f);
            float side = 0f;
            if (_dodgeT >= 0f)
            {
                _dodgeT += dt * speed / _dodgeDur;
                float u = Mathf.Clamp01(_dodgeT);
                side = Mathf.Sin(u * Mathf.PI) * DodgeReach * BodyScale;
                if (_dodgeT >= 1f)
                {
                    _dodgeT = -1f;
                    side = 0f;
                }
            }
            DodgeOffset = side * _dodgeDir;
            float zDir = -_dodgeDir * _facing;   // bên phải của thân này = Cross(lên, hướng nhìn) = trục z ngược hướng nhìn
            offset.z += zDir * side;
            roll = zDir * 20f * (side / (DodgeReach * BodyScale));   // nghiêng người theo hướng lướt
            if (_charge > 0f && _atkT < 0f)   // gồng lực: thu mình, gần đủ thì rung
            {
                _squash = Mathf.Max(_squash, 0.16f * _charge);
                lean -= 8f * _charge;
                if (_charge > 0.85f) offset.x += Mathf.Sin(Time.unscaledTime * 70f) * 0.012f;
            }
            float wobble = 0f;
            if (_dizzyT >= 0f)  // choáng: lắc lư
            {
                _dizzyT += dt / 1f;
                wobble = Mathf.Sin(_dizzyT * 30f) * 8f * (1f - _dizzyT);
                if (_dizzyT >= 1f) _dizzyT = -1f;
            }
            float shield = 0f;
            if (_guardT >= 0f)  // thủ thế khi đỡ: thu mình, ngả nhẹ ra sau (khiên theo hệ vẽ ở SkillFx)
            {
                _guardT += dt / 0.45f;
                shield = Mathf.Sin(Mathf.Clamp01(_guardT) * Mathf.PI);
                if (_guardT >= 1f) _guardT = -1f;
                lean -= 7f * shield;
                _squash = Mathf.Max(_squash, 0.07f * shield);
            }
            GuardAmount = shield;
            if (_down)
            {
                _downT = Mathf.Min(1f, _downT + dt / 0.6f);
                lean = -80f * _downT;
                offset.y -= 0.15f * _downT;
            }
            _squash *= Mathf.Exp(-dt * 12f);
            if (_atkT >= 0f && _atkT > 0.3f) _squash = Mathf.Min(_squash, -0.06f);   // đang lao: vươn dài ra
            _body.localScale = Vector3.Scale(_bodyScale, new Vector3(1f + _squash * 0.5f, 1f - _squash, 1f + _squash * 0.5f));
            transform.localPosition = _home + offset;
            if (_dummyTurn) yaw += Mathf.Max(0f, lean) * 3.2f;   // hình nộm vung tay: xoay người theo đòn
            _body.localRotation = Quaternion.Euler(wobble + roll, yaw, lean * _facing * -1f) * _rest;
            if (_arms != null)   // hình nộm vung tay khi đánh
                for (int i = 0; i < _arms.Length; i++)
                    _arms[i].localRotation = Quaternion.Euler(0f, 0f, (i == 0 ? 1f : -1f) * (30f + Mathf.Max(0f, lean) * 3f));
        }
    }

    /// <summary>
    /// Hình nộm trong trận tập: đúng con ở sân tập ngoài vườn (model vải bố + khăn theo mức, 23/12); tay gắn liền thân nên lúc đánh xoay cả người vung tay.
    /// Thiếu file model thì dựng khối gỗ + vải như cũ.
    /// </summary>
    public static class DummyBuilder
    {
        private static readonly string[] Colors = { "#7BC67B", "#F2C84B", "#E06A5A" };

        public static Transform Build(Transform parent, BotLevel level, out Transform[] arms)
        {
            Transform body = Prim.Group(parent, "DummyBody");
            arms = null;
            if (Garden.View.GardenBuilder.DummyModel(body, Mathf.Clamp((int)level, 0, 2)) != null) return body;
            Color wood = Prim.Hex("#B9865A");
            Color cloth = Prim.Hex(Colors[Mathf.Clamp((int)level, 0, 2)]);
            Prim.Make(PrimitiveType.Cylinder, body, new Vector3(0f, 0.08f, 0f), new Vector3(0.5f, 0.08f, 0.5f), Prim.Hex("#7A5236"));
            Prim.Make(PrimitiveType.Cylinder, body, new Vector3(0f, 0.45f, 0f), new Vector3(0.09f, 0.4f, 0.09f), wood);
            Prim.Make(PrimitiveType.Capsule, body, new Vector3(0f, 0.95f, 0f), new Vector3(0.5f, 0.38f, 0.42f), cloth);
            Prim.Make(PrimitiveType.Sphere, body, new Vector3(0f, 1.5f, 0f), Vector3.one * 0.34f, Prim.Hex("#E8D9C4"));
            // mặt bia: vòng đỏ trắng
            Prim.Make(PrimitiveType.Cylinder, body, new Vector3(0f, 1.5f, -0.16f), new Vector3(0.24f, 0.01f, 0.24f), Prim.Hex("#E2463F"),
                      rotation: Quaternion.Euler(90f, 0f, 0f));
            Prim.Make(PrimitiveType.Cylinder, body, new Vector3(0f, 1.5f, -0.17f), new Vector3(0.14f, 0.01f, 0.14f), Color.white,
                      rotation: Quaternion.Euler(90f, 0f, 0f));
            var list = new List<Transform>();
            foreach (float side in new[] { -1f, 1f })
            {
                Transform arm = Prim.Group(body, "Arm", new Vector3(0.24f * side, 1.1f, 0f));
                Prim.Make(PrimitiveType.Cylinder, arm, new Vector3(0.18f * side, 0f, 0f), new Vector3(0.07f, 0.2f, 0.07f), wood,
                          rotation: Quaternion.Euler(0f, 0f, 90f));
                list.Add(arm);
            }
            arms = list.ToArray();
            return body;
        }
    }

    /// <summary>Hiệu ứng nhỏ trong trận: tia văng, vòng sáng, vệt chém, chữ nổi lên — tự hủy.</summary>
    public sealed class FxBurst : MonoBehaviour
    {
        private readonly List<Transform> _bits = new List<Transform>();
        private readonly List<Vector3> _vel = new List<Vector3>();
        private float _t, _life = 0.6f;
        private Transform _ring;
        private Transform _slash;
        private float _slashLen, _slashWidth;
        private TextMesh _text;
        private Vector3 _textStart;

        /// <summary>Quay mặt về camera (chữ, vòng, vệt chém) — màn đấu dọc nhìn từ sau lưng bé, màn săn nhìn từ trên.</summary>
        private bool _face;
        private float _spin;

        public static void Spark(Transform parent, Vector3 at, Color color, int count, float speed = 2.2f)
        {
            var fx = new GameObject("Spark").AddComponent<FxBurst>();
            fx.transform.SetParent(parent, true);
            fx.transform.position = at;
            for (int i = 0; i < count; i++)
            {
                float a = i / (float)count * Mathf.PI * 2f;
                Transform b = Prim.Make(PrimitiveType.Sphere, fx.transform, Vector3.zero, Vector3.one * 0.06f, color, smoothness: 0.9f).transform;
                fx._bits.Add(b);
                fx._vel.Add(new Vector3(Mathf.Cos(a), Mathf.Sin(a) * 0.8f + 0.4f, Mathf.Sin(a * 3f) * 0.4f) * speed);
            }
        }

        public static void Ring(Transform parent, Vector3 at, Color color)
        {
            var fx = new GameObject("Ring").AddComponent<FxBurst>();
            fx.transform.SetParent(parent, true);
            fx.transform.position = at;
            fx._ring = Prim.Make(PrimitiveType.Sphere, fx.transform, Vector3.zero, Vector3.zero, color, smoothness: 0.9f).transform;
            fx._life = 0.4f;
            fx.FaceCamera(0f);
        }

        /// <summary>Vệt chém: vạch sáng vụt dài ra rồi mảnh dần (nghiêng `angleDeg` độ trên mặt màn hình).</summary>
        public static void Slash(Transform parent, Vector3 at, Color color, float angleDeg, float length = 0.9f, float width = 0.07f)
        {
            var fx = new GameObject("Slash").AddComponent<FxBurst>();
            fx.transform.SetParent(parent, true);
            fx.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, 0f, angleDeg));
            fx._slash = Prim.Make(PrimitiveType.Cube, fx.transform, Vector3.zero, Vector3.zero, color, smoothness: 0.9f).transform;
            fx._slashLen = length;
            fx._slashWidth = width;
            fx._life = 0.24f;
            fx.FaceCamera(angleDeg);
        }

        public static void Popup(Transform parent, Vector3 at, string text, Color color, float height = 0.22f)
        {
            var fx = new GameObject("Popup").AddComponent<FxBurst>();
            fx.transform.SetParent(parent, true);
            fx.transform.position = at;
            fx._text = Garden.View.MemorialView.Text3D(fx.transform, Vector3.zero, text, height, color, FontStyle.Bold);
            fx._textStart = fx._text.transform.localPosition;
            fx._life = 0.9f;
            fx.FaceCamera(0f);
        }

        private void FaceCamera(float spin)
        {
            _face = true;
            _spin = spin;
            Camera cam = Camera.main;
            if (cam != null) transform.rotation = cam.transform.rotation * Quaternion.Euler(0f, 0f, spin);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _t += dt;
            float k = Mathf.Clamp01(_t / _life);
            if (_face)
            {
                Camera cam = Camera.main;
                if (cam != null) transform.rotation = cam.transform.rotation * Quaternion.Euler(0f, 0f, _spin);
            }
            for (int i = 0; i < _bits.Count; i++)
            {
                _vel[i] += Vector3.up * (-5f * dt);
                _bits[i].localPosition += _vel[i] * dt;
                _bits[i].localScale = Vector3.one * 0.06f * (1f - k);
            }
            if (_ring != null) _ring.localScale = new Vector3(1f, 1f, 0.2f) * (0.3f + 1.2f * k) * (1f - k);
            if (_slash != null)
            {
                float grow = Mathf.Clamp01(k / 0.35f), thin = 1f - Mathf.Clamp01((k - 0.35f) / 0.65f);
                _slash.localScale = new Vector3(_slashLen * grow, _slashWidth * thin, _slashWidth * thin);
            }
            if (_text != null)
            {
                _text.transform.localPosition = _textStart + Vector3.up * (0.4f * k);
                _text.transform.localScale = Vector3.one * (k < 0.15f ? k / 0.15f : 1f);
            }
            if (_t >= _life) Destroy(gameObject);
        }
    }
}
