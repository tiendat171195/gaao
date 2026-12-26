using PawAI.Core.Unity;
using UnityEngine;

namespace PawAI.Pet.View
{
    /// <summary>Tư thế lặp lại của thú.</summary>
    public enum AvatarPose { Idle, Walk, Run, Sleep }

    /// <summary>Biểu cảm theo nhu cầu (Phase 1.3) — View tự vẽ, gameplay chỉ đưa số.</summary>
    public struct AvatarLook
    {
        /// <summary>1 = mắt mở to, 0 = nhắm.</summary>
        public float EyeOpen;

        /// <summary>0 = sạch, 1 = rất bẩn.</summary>
        public float Dirt;

        /// <summary>0 = tai / đuôi bình thường, 1 = cụp hẳn.</summary>
        public float Droop;

        /// <summary>Mức ốm: 0 = khỏe, 0.3 = mệt, 0.65 = ốm, 1 = nguy kịch (lông nhợt, run).</summary>
        public float Sick;

        /// <summary>Lông ướt (Phase 21.5): 0 = khô, 1 = ướt sũng (sẫm màu, bóng nước, lông xẹp).</summary>
        public float Wet;

        /// <summary>Mực ướt (m tính từ chân): phần thân thấp hơn mực này ướt, cao hơn vẫn khô (lội tới bụng thì chỉ ướt chân + bụng).</summary>
        public float WetLine;

        /// <summary>Ướt mưa 0..1: ướt từ trên xuống (lưng, đầu trước), lông bết túm, đọng giọt nước. Khác Wet (tắm, ướt từ dưới lên).</summary>
        public float RainWet;

        /// <summary>Phase 24 — ủ rũ 0..1 (buồn / kiệt sức): đầu cúi, cổ hạ, đuôi buông, bước nặng nề.</summary>
        public float Slump;

        /// <summary>Phase 24 — tung tăng 0..1 (vui, đủ đầy): đầu ngẩng, đuôi dựng, bước nảy.</summary>
        public float Bounce;

        /// <summary>Phase 24 — lảo đảo 0..1 (buồn ngủ díp mắt): thân + đầu nghiêng qua lại chậm.</summary>
        public float Sway;

        /// <summary>Phase 24 — nghiêng người vào khúc cua -1..1 (+ = đang rẽ phải).</summary>
        public float Lean;

        public static AvatarLook Normal => new AvatarLook { EyeOpen = 1f };
    }

    /// <summary>
    /// Phần HÌNH của thú. Gameplay chỉ gọi interface này nên đổi model (thú tạm → Gen 1 → Gen 2)
    /// chỉ cần viết 1 lớp mới implement IPetAvatar, không sửa gameplay.
    /// </summary>
    public interface IPetAvatar
    {
        void Build(PetDna dna);
        void SetPose(AvatarPose pose);
        void SetMoveSpeed(float metersPerSecond);
        void PlayHop();
        void PlayEat();
        void PlayBathe();
        void PlayRefuse();

        /// <summary>Kêu (đòi ăn): ngẩng đầu, há miệng.</summary>
        void PlayCry();

        /// <summary>Ngáp (buồn ngủ).</summary>
        void PlayYawn();

        /// <summary>Phase 24: 1 cử chỉ nói nhu cầu / cảm xúc (bụng sôi, thở dài, gãi, gà gật, nằm phịch, lắc mông, no nê...).</summary>
        void PlayEmote(PetEmote emote);

        /// <summary>Như <see cref="PlayEmote(PetEmote)"/> nhưng 1 lượt kéo dài `seconds` giây (bữa ăn: 1 lượt nhai = cả miếng).</summary>
        void PlayEmote(PetEmote emote, float seconds);

        /// <summary>Tập ở sân tập (đấm hình nộm) trong `seconds` giây.</summary>
        void PlayTrain(float seconds);

        /// <summary>Làm 1 trò (Phase 12.2): ngồi, xoay vòng, nhảy cao, lăn tròn, cúi chào, nhảy múa (dài TrickMotion.Seconds).</summary>
        void PlayTrick(TrickKind kind);

        /// <summary>
        /// Đang được vuốt ve (0 = không, 1 = đang vuốt; đổi mượt): nhắm mắt lim dim, nghiêng đầu dụi theo tay,
        /// vẫy đuôi nhanh, tai thả lỏng (Phase 8.2).
        /// </summary>
        void SetPetted(float amount);

        /// <summary>
        /// Ngồi lên chỗ cao (ghế gỗ, Phase 8.4): dời phần hình đi `localOffset` (trục local của thú) so với chỗ đứng, nhảy lên / xuống
        /// mượt + co chân ngồi. Vector3.zero = đứng trên đất.
        /// </summary>
        void SetPerch(Vector3 localOffset);

        /// <summary>
        /// Đang tắm hồ (Phase 21.5; gọi mỗi frame lúc tắm, (false, 0, 0) khi lên bờ xong): không bay, không tự làm tập tính;
        /// `submerged` = phần thân chìm 0..1, `swim` = đang bơi 0..1 (nổi: ngẩng đầu khỏi mặt nước, chân quạt nước, đuôi duỗi ra sau).
        /// </summary>
        void SetWater(bool bathing, float submerged, float swim);

        /// <summary>Hình dáng theo giai đoạn tiến hóa (gọi mỗi frame; đổi mượt).</summary>
        void SetGrowth(GrowthLook look);

        void SetLook(AvatarLook look);

        /// <summary>Quay đầu nhìn 1 điểm trong thế giới; null = nhìn thẳng.</summary>
        void LookAt(Vector3? worldPoint);

        /// <summary>Vị trí miệng (đồ ăn bay vào đây).</summary>
        Vector3 MouthPosition { get; }

        /// <summary>Đỉnh đầu (chỗ hiện bong bóng / Zzz).</summary>
        Vector3 HeadTop { get; }

        /// <summary>
        /// Chỗ gắn phụ kiện (Phase 5.2): nằm ở tâm đầu, xoay / co giãn theo đầu. Trục local: +Y lên trên, +Z hướng mặt.
        /// null nếu chưa dựng xong.
        /// </summary>
        Transform HeadAnchor { get; }

        /// <summary>Bán kính đầu tính theo đơn vị local của <see cref="HeadAnchor"/> (để phụ kiện vừa khít đầu).</summary>
        float HeadRadius { get; }

        /// <summary>Chỗ đội mũ, cài nơ, ngậm đồ đo trên da đầu thật (khung <see cref="HeadAnchor"/>, đơn vị <see cref="HeadRadius"/>); null = không đo được, đặt theo bán kính.</summary>
        HeadWear Wear { get; }
    }

    /// <summary>Màu thú suy ra từ DNA — dùng chung cho thú tạm và model Gen 1.</summary>
    public static class DnaVisuals
    {
        // bảng 12 màu mắt (chỉ số = gene EyeColor)
        private static readonly string[] EyeHex =
        {
            "#2FB3C2", "#E9B23B", "#58A6E6", "#EA4450", "#4CC38A", "#A66BFF",
            "#F28C28", "#F06AA8", "#2E6BD8", "#F4C430", "#8FD3C0", "#8A5A3B",
        };

        public static Color Fur(PetDna d) =>
            Color.HSVToRGB(d.FurHue / 64f, 0.12f + d.FurSat / 7f * 0.68f, 0.35f + d.FurVal / 7f * 0.6f);

        public static Color Belly(PetDna d) => Color.Lerp(Fur(d), Color.white, 0.15f + d.BellyTone / 3f * 0.65f);

        public static Color Points(PetDna d) =>
            Color.Lerp(Fur(d), new Color(0.12f, 0.08f, 0.07f), 0.3f + d.PawsDark / 3f * 0.5f);

        public static Color Eye(PetDna d) => Prim.Hex(EyeHex[d.EyeColor % EyeHex.Length]);

        /// <summary>Màu hoa văn (sọc / đốm): sẫm hơn lông, lệch màu theo gene PatternHue.</summary>
        public static Color Pattern(PetDna d)
        {
            float h = d.FurHue / 64f + (d.PatternHue - 3.5f) / 7f * 0.12f;
            h -= Mathf.Floor(h);
            float s = Mathf.Clamp01(0.25f + d.FurSat / 7f * 0.6f);
            float v = 0.12f + d.FurVal / 7f * 0.3f;
            return Color.HSVToRGB(h, s, v);
        }

        /// <summary>Chóp tai: lông pha màu chân theo gene EarTipDark.</summary>
        public static Color EarTip(PetDna d) => Color.Lerp(Fur(d), Points(d), d.EarTipDark / 3f);

        /// <summary>Mặt trong tai: hồng nhạt pha 1 chút màu lông.</summary>
        public static Color EarInner(PetDna d) => Color.Lerp(Prim.Hex("#F2B3AC"), Fur(d), 0.18f);
    }

    /// <summary>
    /// Thú TẠM dựng bằng khối cơ bản (Phase 1.2): thân, đầu, mắt, tai / sừng / đuôi theo DNA, màu theo DNA,
    /// hiệu ứng bằng code (nhún bước chân, nhảy, ăn, tắm, lắc đầu, ngủ). Phase 1.3 thay bằng model Gen 1.
    /// Mặt thú nhìn về +Z (hướng tiến của Unity).
    /// </summary>
    public sealed class PlaceholderPetAvatar : MonoBehaviour, IPetAvatar
    {
        private float _petted, _pettedTarget;
        private Vector3 _perch, _perchGoal;
        private Transform _visual;
        private Transform _head;
        private Transform[] _legs;
        private Transform[] _eyes;
        private Vector3 _eyeScale;
        private AvatarPose _pose;
        private float _speed;
        private float _phase;
        private float _hopT = -1f, _eatT = -1f, _batheT = -1f, _refuseT = -1f, _cryT = -1f, _yawnT = -1f, _trickT = -1f;
        private TrickKind _trick;
        private AvatarLook _look = AvatarLook.Normal;
        private Vector3? _lookAt;
        private float _lookYaw;
        private float _grow = 1f, _growTarget = 1f, _trainT = -1f, _trainSeconds = 4f;
        private float _swim, _swimGoal;

        public Vector3 MouthPosition => _head != null ? _head.TransformPoint(new Vector3(0f, -0.15f, 0.45f)) : transform.position;
        public Vector3 HeadTop => _head != null ? _head.position + Vector3.up * 0.45f : transform.position + Vector3.up * 1.2f;
        public Transform HeadAnchor => _head;
        public float HeadRadius { get; private set; } = 0.25f;
        public HeadWear Wear => null;

        public void Build(PetDna dna)
        {
            if (_visual != null) Destroy(_visual.gameObject);
            Color fur = DnaVisuals.Fur(dna), belly = DnaVisuals.Belly(dna), points = DnaVisuals.Points(dna);
            Color dark = new Color(0.08f, 0.06f, 0.07f);
            _visual = Prim.Group(transform, "Visual");

            // thân nằm dọc trục Z, to / nhỏ theo gene Chubby
            float chubby = 1f + dna.Chubby / 15f * 0.25f;
            float legLen = 0.14f + dna.LegLength / 15f * 0.1f;
            float bodyY = legLen + 0.24f;
            Prim.Make(PrimitiveType.Capsule, _visual, new Vector3(0f, bodyY, 0f), new Vector3(0.5f * chubby, 0.42f, 0.5f * chubby),
                      fur, rotation: Quaternion.Euler(90f, 0f, 0f), name: "Body");
            Prim.Make(PrimitiveType.Sphere, _visual, new Vector3(0f, bodyY - 0.06f, 0.12f), new Vector3(0.36f, 0.3f, 0.4f) * chubby, belly, name: "Belly");

            // 4 chân (xoay quanh khớp hông khi bước)
            _legs = new Transform[4];
            int i = 0;
            foreach (float z in new[] { 0.22f, -0.22f })
            foreach (float x in new[] { 0.13f, -0.13f })
            {
                Transform hip = Prim.Group(_visual, "Leg", new Vector3(x * chubby, legLen + 0.05f, z));
                Prim.Make(PrimitiveType.Cylinder, hip, new Vector3(0f, -legLen * 0.5f - 0.02f, 0f), new Vector3(0.11f, legLen * 0.5f + 0.03f, 0.11f), points);
                _legs[i++] = hip;
            }

            // đầu (to / nhỏ theo gene HeadSize)
            float hs = 0.5f + dna.HeadSize / 15f * 0.14f;
            HeadRadius = hs * 0.5f;
            _head = Prim.Group(_visual, "Head", new Vector3(0f, bodyY + 0.3f, 0.34f));
            Prim.Make(PrimitiveType.Sphere, _head, Vector3.zero, Vector3.one * hs, fur);
            Prim.Make(PrimitiveType.Sphere, _head, new Vector3(0f, -0.07f, 0.2f), new Vector3(0.22f, 0.17f, 0.17f), belly, name: "Muzzle");
            Prim.Make(PrimitiveType.Sphere, _head, new Vector3(0f, -0.03f, 0.29f), Vector3.one * 0.055f, dark, smoothness: 0.6f, name: "Nose");
            _eyeScale = new Vector3(0.1f, 0.1f, 0.06f);
            _eyes = new Transform[2];
            for (int s = 0; s < 2; s++)
            {
                float side = s == 0 ? 1f : -1f;
                Transform eye = Prim.Make(PrimitiveType.Sphere, _head, new Vector3(0.1f * side, 0.06f, 0.21f), _eyeScale,
                                          DnaVisuals.Eye(dna), smoothness: 0.85f, name: "Eye").transform;
                Prim.Make(PrimitiveType.Sphere, eye, new Vector3(0f, 0f, 0.45f), new Vector3(0.55f, 0.6f, 0.5f), dark, smoothness: 0.9f, name: "Pupil");
                _eyes[s] = eye;
                BuildEar(dna, side, hs, fur, points);
            }
            BuildHorns(dna, hs);
            BuildTail(dna, bodyY, fur, points);
        }

        private void BuildEar(PetDna dna, float side, float hs, Color fur, Color points)
        {
            Color tip = Color.Lerp(fur, points, dna.EarTipDark / 3f);
            Vector3 pos = new Vector3(0.14f * side, hs * 0.42f, -0.02f);
            switch (dna.Ear)
            {
                case EarType.Pointed:
                    Prim.Make(PrimitiveType.Cube, _head, pos, new Vector3(0.13f, 0.13f, 0.04f), tip, rotation: Quaternion.Euler(0f, 0f, 45f + 10f * side));
                    break;
                case EarType.Round:
                    Prim.Make(PrimitiveType.Sphere, _head, pos, new Vector3(0.15f, 0.15f, 0.05f), tip);
                    break;
                case EarType.Folded:
                    Prim.Make(PrimitiveType.Cube, _head, pos + new Vector3(0f, -0.03f, 0.05f), new Vector3(0.13f, 0.1f, 0.04f), tip,
                              rotation: Quaternion.Euler(-55f, 0f, 45f));
                    break;
                default: // Fin
                    Prim.Make(PrimitiveType.Cube, _head, pos + new Vector3(0.04f * side, -0.04f, -0.04f), new Vector3(0.05f, 0.12f, 0.2f), tip,
                              rotation: Quaternion.Euler(-30f, 0f, -20f * side));
                    break;
            }
        }

        private void BuildHorns(PetDna dna, float hs)
        {
            if (dna.HornCount <= 0) return;
            Color horn = new Color(0.93f, 0.88f, 0.78f);
            float len = dna.Horn == HornShape.Long ? 0.16f : 0.1f;
            float tilt = dna.Horn == HornShape.Curved ? -35f : -8f;
            float[] xs = dna.HornCount == 1 ? new[] { 0f } : dna.HornCount == 2 ? new[] { -0.08f, 0.08f } : new[] { -0.1f, 0f, 0.1f };
            foreach (float x in xs)
                Prim.Make(PrimitiveType.Capsule, _head, new Vector3(x, hs * 0.48f, 0.08f), new Vector3(0.05f, len * 0.5f, 0.05f), horn,
                          smoothness: 0.5f, rotation: Quaternion.Euler(tilt, 0f, x * -150f));
        }

        private void BuildTail(PetDna dna, float bodyY, Color fur, Color points)
        {
            Transform tail = Prim.Group(_visual, "Tail", new Vector3(0f, bodyY + 0.05f, -0.42f));
            switch (dna.Tail)
            {
                case TailType.Puff:
                    Prim.Make(PrimitiveType.Sphere, tail, Vector3.zero, Vector3.one * 0.2f, Color.Lerp(fur, Color.white, 0.4f));
                    break;
                case TailType.Fox:
                    Prim.Make(PrimitiveType.Capsule, tail, new Vector3(0f, 0.15f, -0.12f), new Vector3(0.2f, 0.22f, 0.2f), fur,
                              rotation: Quaternion.Euler(-40f, 0f, 0f));
                    break;
                case TailType.Fin:
                    Prim.Make(PrimitiveType.Cube, tail, new Vector3(0f, 0.08f, -0.14f), new Vector3(0.04f, 0.22f, 0.26f), points,
                              rotation: Quaternion.Euler(-25f, 0f, 0f));
                    break;
                case TailType.Curl:
                    Prim.Make(PrimitiveType.Capsule, tail, new Vector3(0f, 0.16f, -0.06f), new Vector3(0.08f, 0.14f, 0.08f), fur,
                              rotation: Quaternion.Euler(-10f, 0f, 0f));
                    Prim.Make(PrimitiveType.Sphere, tail, new Vector3(0f, 0.3f, 0.02f), Vector3.one * 0.12f, fur);
                    break;
                default: // Tuft
                    Prim.Make(PrimitiveType.Capsule, tail, new Vector3(0f, 0.08f, -0.2f), new Vector3(0.06f, 0.2f, 0.06f), fur,
                              rotation: Quaternion.Euler(-60f, 0f, 0f));
                    Prim.Make(PrimitiveType.Sphere, tail, new Vector3(0f, 0.2f, -0.36f), Vector3.one * 0.12f, points);
                    break;
            }
        }

        private void OnDestroy()
        {
            if (_visual != null) Destroy(_visual.gameObject);
        }

        public void SetPose(AvatarPose pose) => _pose = pose;
        public void SetMoveSpeed(float metersPerSecond) => _speed = metersPerSecond;
        public void PlayHop() => _hopT = 0f;
        public void PlayEat() => _eatT = 0f;
        public void PlayBathe() => _batheT = 0f;
        public void PlayRefuse() => _refuseT = 0f;
        public void PlayCry() => _cryT = 0f;
        public void PlayYawn() => _yawnT = 0f;

        public void PlayEmote(PetEmote emote, float seconds) => PlayEmote(emote);

        /// <summary>Thú tạm: mượn ngáp / kêu / nhảy cho cử chỉ (đủ để nhận ra, model thật mới diễn kỹ).</summary>
        public void PlayEmote(PetEmote emote)
        {
            switch (emote)
            {
                case PetEmote.None: break;
                case PetEmote.Sigh: case PetEmote.NodOff: case PetEmote.Flop: case PetEmote.SadSit: _yawnT = 0f; break;
                case PetEmote.Rumble: case PetEmote.LickLips: _cryT = 0f; break;
                case PetEmote.Scratch: case PetEmote.ShakeOff: _refuseT = 0f; break;
                default: _hopT = 0f; break;
            }
        }

        public void SetLook(AvatarLook look) => _look = look;
        public void SetPetted(float amount) => _pettedTarget = Mathf.Clamp01(amount);

        /// <summary>Thú tạm: bơi = ngẩng đầu + chân quạt nước (không có lông ướt).</summary>
        public void SetWater(bool bathing, float submerged, float swim) => _swimGoal = bathing ? Mathf.Clamp01(swim) : 0f;

        public void SetPerch(Vector3 localOffset)
        {
            if ((localOffset - _perchGoal).sqrMagnitude > 0.01f) _hopT = 0f;   // nhảy lên / xuống ghế
            _perchGoal = localOffset;
        }

        public void PlayTrain(float seconds)
        {
            _trainSeconds = Mathf.Max(0.5f, seconds);
            _trainT = 0f;
        }

        public void PlayTrick(TrickKind kind)
        {
            _trick = kind;
            _trickT = 0f;
        }

        /// <summary>Thú tạm: lớn lên = to ra (Adult to hơn Baby ~40%), Ultimate to thêm chút.</summary>
        public void SetGrowth(GrowthLook look) => _growTarget = (1f + 0.4f * Mathf.Clamp01(look.Total)) * (look.Ultimate ? 1.08f : 1f);
        public void LookAt(Vector3? worldPoint) => _lookAt = worldPoint;

        private void Update()
        {
            if (_visual == null) return;
            float dt = Time.deltaTime;
            bool sleep = _pose == AvatarPose.Sleep;

            // bước chân: nhún thân + vung chân theo tốc độ; bơi (Phase 21.5): chân quạt nước đều kể cả khi đứng yên
            _swim = Mathf.MoveTowards(_swim, _swimGoal, dt * 2.5f);
            _phase += dt * (3f + _speed * 5f + _swim * 3f);
            float moving = Mathf.Max(Mathf.Clamp01(_speed / 1.5f), _swim * 0.8f);
            float bob = sleep ? 0f : Mathf.Abs(Mathf.Sin(_phase)) * moving * 0.06f * (1f - 0.7f * _swim);
            float swing = Mathf.Sin(_phase) * moving * 35f;
            for (int i = 0; i < _legs.Length; i++)
                _legs[i].localRotation = Quaternion.Euler(i == 0 || i == 3 ? swing : -swing, 0f, 0f);

            float hop = 0f;
            Vector3 squash = Vector3.one;
            if (_hopT >= 0f)   // nhảy lên khi được chạm
            {
                _hopT += dt / 0.45f;
                float t = Mathf.Clamp01(_hopT);
                hop = 4f * 0.28f * t * (1f - t);
                float s = Mathf.Sin(t * Mathf.PI);
                squash = new Vector3(1f - 0.06f * s, 1f + 0.1f * s, 1f - 0.06f * s);
                if (_hopT >= 1f) _hopT = -1f;
            }
            float wiggle = 0f;
            if (_batheT >= 0f)  // lắc mình khi tắm
            {
                _batheT += dt / 2.4f;
                wiggle = Mathf.Sin(_batheT * 45f) * 14f * (1f - _batheT);
                if (_batheT >= 1f) _batheT = -1f;
            }
            float headPitch = 0f;
            if (_eatT >= 0f)    // cúi đầu ăn
            {
                _eatT += dt / 1.5f;
                headPitch = Mathf.Abs(Mathf.Sin(_eatT * Mathf.PI * 4f)) * 28f;
                if (_eatT >= 1f) _eatT = -1f;
            }
            float headYaw = 0f;
            if (_refuseT >= 0f) // lắc đầu từ chối
            {
                _refuseT += dt / 0.7f;
                headYaw = Mathf.Sin(_refuseT * Mathf.PI * 6f) * 28f * (1f - _refuseT);
                if (_refuseT >= 1f) _refuseT = -1f;
            }
            if (_cryT >= 0f)    // kêu: ngẩng đầu
            {
                _cryT += dt / 0.8f;
                headPitch -= Mathf.Sin(Mathf.Clamp01(_cryT) * Mathf.PI) * 25f;
                if (_cryT >= 1f) _cryT = -1f;
            }
            if (_yawnT >= 0f)   // ngáp: ngửa đầu chậm
            {
                _yawnT += dt / 1.3f;
                headPitch -= Mathf.Sin(Mathf.Clamp01(_yawnT) * Mathf.PI) * 18f;
                if (_yawnT >= 1f) _yawnT = -1f;
            }
            float targetYaw = 0f;   // quay đầu nhìn theo điểm (vd. chòi ăn khi đói)
            if (_lookAt.HasValue)
            {
                Vector3 local = transform.InverseTransformPoint(_lookAt.Value);
                targetYaw = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -60f, 60f);
            }
            _lookYaw = Mathf.Lerp(_lookYaw, targetYaw, 1f - Mathf.Exp(-dt * 6f));
            headYaw += _lookYaw;

            float punch = 0f;   // tập: lao tới đấm
            if (_trainT >= 0f)
            {
                _trainT += dt / _trainSeconds;
                punch = Mathf.Max(0f, Mathf.Sin(_trainT * _trainSeconds * Mathf.PI * 2.2f));
                headPitch += punch * 15f;
                if (_trainT >= 1f) _trainT = -1f;
            }
            _grow = Mathf.MoveTowards(_grow, _growTarget, dt * 0.15f);
            float breathe = sleep ? Mathf.Sin(Time.time * 2f) * 0.02f : 0f;
            _perch = Vector3.MoveTowards(_perch, _perchGoal, dt * 2.2f);   // lên / xuống ghế gỗ (Phase 8.4)
            var trick = new TrickPose();   // đang làm trò (Phase 12.2)
            if (_trickT >= 0f)
            {
                _trickT += dt / TrickMotion.Seconds(_trick);
                trick = TrickMotion.At(_trick, _trickT);
                if (_trickT >= 1f) _trickT = -1f;
            }
            Vector3 pos = new Vector3(0f, bob + hop + (sleep ? -0.1f : 0f), punch * 0.12f) + _perch;
            _visual.localScale = Vector3.Scale(squash, sleep ? new Vector3(1.08f, 0.8f + breathe, 1.05f) : new Vector3(1f, 1f + trick.Squash, 1f)) * _grow;
            float shiver = _look.Sick >= 0.5f ? Mathf.Sin(Time.time * 55f) * 2.2f * _look.Sick : 0f;   // ốm: run lẩy bẩy
            _petted = Mathf.MoveTowards(_petted, _pettedTarget, dt * 3f);   // được vuốt ve: dụi đầu, lim dim mắt
            float nuzzle = Mathf.Sin(Time.time * 1.6f) * 14f * _petted;
            Quaternion rot = Quaternion.Euler(0f, wiggle, shiver + nuzzle * 0.3f);
            TrickMotion.Apply(trick, ref pos, ref rot);
            _visual.localPosition = pos;
            _visual.localRotation = rot;
            _head.localRotation = Quaternion.Euler(headPitch + trick.HeadPitch + (sleep ? 20f : 0f) - _petted * 6f - _swim * 16f, headYaw, nuzzle);
            float open = sleep ? 0f : Mathf.Clamp01(_look.EyeOpen) * (1f - 0.75f * _petted);
            Vector3 eye = new Vector3(_eyeScale.x, _eyeScale.y * Mathf.Lerp(0.15f, 1f, open), _eyeScale.z);   // ngủ: nhắm mắt
            foreach (Transform e in _eyes) e.localScale = eye;
        }
    }
}
