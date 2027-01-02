using System;
using System.Collections.Generic;
using PawAI.Core.Unity;
using UnityEngine;

namespace PawAI.Pet.View
{
    /// <summary>
    /// Thú theo loài (Phase 19) qua IPetAvatar: dựng từ bản vẽ kỹ thuật (hoặc model ngoài đúng tên xương), chuyển động bằng code
    /// THEO LOÀI:
    ///  * di chuyển: đi 4 chân (mèo, chó, hổ, cáo), lắc lư nặng nề (gấu), nhảy cóc (thỏ), lạch bạch + gật cổ (gà), bay lượn vỗ cánh
    ///    (chim, đại bàng, rồng — đứng yên lâu thì đáp xuống), trườn uốn sóng (rắn), bò chậm thò đầu (rùa);
    ///  * ăn theo kiểu ăn (nhai, liếm, gặm, mổ, nuốt chửng, xé), ngủ theo dáng thân (nằm co, rúc đầu, cuộn tròn, rụt vào mai);
    ///  * tập tính lúc rảnh theo loài (liếm lông, vươn vai, đào đất, hú, mổ đất, rỉa lông, gáy, xòe cánh, thè lưỡi, cuộn mình, rụt cổ...);
    ///  * chớp mắt, tai cụp khi buồn, vẫy đuôi khi được vuốt ve, nhìn theo điểm, run khi ốm, bẩn / nhợt màu lông.
    /// Đổi giai đoạn tiến hóa / dạng thì dựng lại bản vẽ (tỉ lệ bé - lớn khác nhau) và phóng to dần. Mặt thú nhìn về +Z.
    /// </summary>
    [DefaultExecutionOrder(40)]   // sau mọi thứ dời chỗ bé trong khung hình (đi dạo, vườn, trận): tính trước khi dời thì bàn chân, đuôi, lông trễ 1 khung và rung theo khung hình dài ngắn
    public sealed class SpeciesAvatar : MonoBehaviour, IPetAvatar
    {
        /// <summary>DEV: tắt để luôn dùng model dựng từ bản vẽ (so với model ngoài).</summary>
        public static bool UseExternalModels = true;

        /// <summary>
        /// Phase 20: thân da liền bọc xương dựng bằng code. Phase 22: TẮT mặc định — chỉ dùng model 3D theo tiến hóa (ModelDress);
        /// bật lại ở bảng DEV để so sánh. Chưa có model 3D nào (cả loài lẫn Mèo) thì vẫn dựng model ghép khối để bé không biến mất.
        /// </summary>
        public static bool UseSculpt = false;

        /// <summary>Phase 22: model 3D theo tiến hóa (Resources/Pets/Species/&lt;Loài&gt;_&lt;Giai đoạn&gt;[_&lt;Hệ&gt;], xem ModelCatalog).</summary>
        public static bool UseStageModels = true;

        private const float GrowthPerSecond = 0.35f;
        private static readonly AdultForm[] Forms = { AdultForm.Fire, AdultForm.Water, AdultForm.Light, AdultForm.Steel, AdultForm.Shadow };
        private const float HoverHeight = 0.32f;

        private PetDna _dna;
        private SpeciesDef _def;
        private SpeciesBlueprint _bp;
        private SpeciesModel.Built _built;
        private Transform _visual, _headAnchor;
        private EvolutionStage _stage = EvolutionStage.Baby;
        private AdultForm _form;
        private bool _growthSet;
        private float _scaleShown = -1f;
        private BodyLook _bodyLook = BodyLook.Default;

        /// <summary>Phong cách ngầu / dễ thương của lần dựng gần nhất; lệch quá mức này thì dựng lại (đổi dần theo cách nuôi).</summary>
        private PetStyle _style;
        private const float StyleStep = 0.08f;
        private System.Random _rnd = new System.Random(1);

        // ---- xương (null = model không có xương đó: phần chuyển động đó bỏ qua) ----
        private J _body, _chest, _shell;
        private readonly List<J> _necks = new List<J>(), _heads = new List<J>(), _jaws = new List<J>(), _eyes = new List<J>();
        private readonly List<J> _ears = new List<J>(), _tail = new List<J>(), _spine = new List<J>();
        private readonly List<float> _earSide = new List<float>();
        private readonly List<int> _tailIndex = new List<int>();
        private J[] _legs = new J[0], _lowers = new J[0];
        private J _wingL, _wingR, _tipL, _tipR;
        private float _legTop = 0.3f;

        // ---- trạng thái hoạt cảnh ----
        private AvatarPose _pose;
        private AvatarLook _look = AvatarLook.Normal;
        private Vector3? _lookAt;
        private float _speed, _phase, _moveBlend, _sleepBlend, _hover, _idleClock, _nextAct = 6f;
        private float _lookYaw, _lookPitch, _appliedDirt = -1f, _appliedPale = -1f;
        private float _swim, _swimGoal, _appliedWet = -1f;   // tắm hồ (Phase 21.5)
        private bool _bathing;
        private float _hopT = -1f, _eatT = -1f, _batheT = -1f, _refuseT = -1f, _cryT = -1f, _yawnT = -1f, _trickT = -1f, _trainT = -1f, _trainSeconds = 4f;
        private float _actT = -1f, _actSeconds = 2.5f;
        private IdleAct _act;
        private TrickKind _trick;
        private float _petted, _pettedTarget;
        private Vector3 _perch, _perchGoal;
        private float _earFlickTimer = 4f, _earFlickT = -1f;
        private BlinkRhythm _blinks;   // mắt dựng bằng khối (bản vẽ): nhịp chớp như thân da liền
        private float _lidShown = -1f;  // độ nhắm mí đã đặt cho model 3D (mí Hunyuan)
        private int _earFlickIndex;

        // ---- Phase 20.4: thân da liền dùng bộ chuyển động riêng của loài (C# thuần, IK chân, dáng đòn riêng) ----
        private CreatureMotion _cm;
        private Transform[] _rigT;
        private Vector3[] _rigRest;
        private Quaternion[] _rigA;   // Phase 22: hướng nghỉ của xương model 3D (toạ độ model), null = xương không xoay lúc nghỉ
        private int[] _rigParent;
        private Vector3[] _rigShrink;   // độ dời (m model) → toạ độ cục bộ của xương: nhân bấy nhiêu mỗi trục (bù cỡ các xương cha), tính 1 lần lúc dựng
        private int _neckI = -1, _headI = -1, _jawI = -1;

        /// <summary>
        /// Model 3D (Dat 17/12: "đuôi và mông không liền mạch với thân"): khớp gốc đuôi chỉ giữ bấy nhiêu phần góc xoay đuôi, phần còn lại
        /// dồn sang đốt thứ 2 — gốc đuôi ăn cả da mông, hạ / vẫy mạnh ở đó thì mông méo vuông + có nếp gấp.
        /// </summary>
        public const float ModelTailRootShare = 0.3f;
        private Quaternion[] _rigUpA;   // hướng nghỉ của cha THẬT của từng xương (toạ độ model): xương gốc "root" nằm dưới "Armature" xoay -90° (FBX từ Blender)
        private float _glowShown = -1f;

        /// <summary>Bộ chuyển động riêng của loài đang chạy (null = model ghép khối / model ngoài dùng hoạt cảnh Phase 19). Bảng DEV đọc được.</summary>
        public CreatureMotion Motion => _cm;

        /// <summary>Chân chạm đất, bật, đáp, nằm trong khung hình vừa rồi (<see cref="PetBodyAudio"/> đọc rồi xoá); null = thân không có bộ chuyển động.</summary>
        public System.Collections.Generic.List<BodyTouch> Touches => _cm?.Touches;

        // ---- Phase 20.4: bị hóa đá / đóng băng trong trận: thân xám đá / xanh băng và đứng im ----
        private float _stone, _frost, _stoneGoal, _frostGoal;

        /// <summary>Tô thân theo trạng thái choáng: hóa đá (0..1) / đóng băng (0..1), đổi mượt; đang bị thì đứng im.</summary>
        public void SetStatusTint(float stone, float frost)
        {
            _stoneGoal = Mathf.Clamp01(stone);
            _frostGoal = Mathf.Clamp01(frost);
        }

        /// <summary>Đang bị giữ đứng im bao nhiêu (0..1).</summary>
        private float Held => Mathf.Max(_stone, _frost);

        /// <summary>Dựng được chưa (false = PetAvatarFactory dùng thú tạm).</summary>
        public bool IsBuilt => _built != null;

        /// <summary>Bản vẽ đang dùng (bảng DEV, giáp bám người / hiệu ứng trong trận).</summary>
        public SpeciesBlueprint Blueprint => _bp;

        /// <summary>Xương theo tên chuẩn (giáp bám người, hiệu ứng trên thân, đòn đánh có tay chân — Phase 19.5).</summary>
        public Transform Bone(string name) => _built?.Bone(name);

        /// <summary>
        /// Tâm 2 mắt trong thế giới lúc này (hoạt cảnh cận mặt nhắm máy vào đây). Model không có mắt vẽ bằng shader thì lấy theo đầu; false = chưa dựng xong.
        /// </summary>
        public bool Eyes(out Vector3 left, out Vector3 right)
        {
            left = right = HeadTop;
            if (_built == null) return false;
            if (_built.EyeHead != null && _built.EyeSpots != null && _built.EyeSpots.Length >= 2)
            {
                left = _built.EyeHead.TransformPoint(_built.EyeSpots[0]);
                right = _built.EyeHead.TransformPoint(_built.EyeSpots[1]);
                return true;
            }
            Transform a = HeadAnchor;
            if (a == null) return false;
            float r = HeadRadius;
            left = a.TransformPoint(new Vector3(-0.4f * r, 0.1f * r, 0.85f * r));
            right = a.TransformPoint(new Vector3(0.4f * r, 0.1f * r, 0.85f * r));
            return true;
        }

        public SpeciesDef Species => _def;

        public Vector3 MouthPosition
        {
            get
            {
                if (_wear != null && _headAnchor != null)   // miệng thật ngay dưới mũi: điểm socket của model nằm đúng chóp mũi, đồ ngậm che mất mũi
                {
                    System.Numerics.Vector3 w = _wear.Mouth * HeadRadius;
                    return _headAnchor.TransformPoint(new Vector3(w.X, w.Y, w.Z));
                }
                Transform m = Bone(SpeciesBones.SocketMouth);
                if (m != null) return m.position;
                Transform h = Bone(SpeciesBones.Head);
                return h != null ? h.TransformPoint(new Vector3(0f, -0.05f, 0.25f)) : transform.position + Vector3.up * 0.5f;
            }
        }

        public Vector3 HeadTop
        {
            get
            {
                Transform t = Bone(SpeciesBones.SocketHeadTop);
                return t != null ? t.position + Vector3.up * 0.06f : transform.position + Vector3.up * 1f;
            }
        }

        public Transform HeadAnchor => _headAnchor;
        public float HeadRadius { get; private set; } = 0.2f;
        public HeadWear Wear => _wear;

        private HeadWear _wear;

        /// <summary>Quay HeadAnchor cho +Z trùng hướng mặt thật rồi đo chỗ đội mũ / ngậm đồ trên da đầu (gọi lúc bé còn ở dáng nghỉ).</summary>
        private void MeasureHead()
        {
            _wear = null;
            List<System.Numerics.Vector3> skin = _cm?.Fit?.HeadSkin;
            if (_headAnchor == null || skin == null || HeadRadius <= 1e-4f) return;
            System.Numerics.Quaternion f = _cm.FaceRest;
            _headAnchor.rotation = _visual.rotation * new Quaternion(f.X, f.Y, f.Z, f.W);
            float k = 1f / HeadRadius;
            for (int i = 0; i < skin.Count; i++)
            {
                Vector3 p = _headAnchor.InverseTransformPoint(_visual.TransformPoint(new Vector3(skin[i].X, skin[i].Y, skin[i].Z))) * k;
                skin[i] = new System.Numerics.Vector3(p.x, p.y, p.z);
            }
            _wear = HeadWear.Measure(skin);
            skin.Clear();   // dùng xong: trả bộ nhớ
            skin.TrimExcess();
        }

        // ------------------------------------------------------------------ dựng

        public void Build(PetDna dna)
        {
            _dna = dna ?? new PetDna();
            _def = SpeciesCatalog.Of(_dna);
            _rnd = new System.Random((int)(DnaGenerator.Mix(_dna) & 0x7FFFFFFF));
            Rebuild(_stage, _form);
        }

        private void Rebuild(EvolutionStage stage, AdultForm form)
        {
            _stage = stage;
            _form = form;
            _bp = BlueprintBuilder.For(_dna, stage, form);   // vẫn dựng bản vẽ: số liệu dáng thân, chỗ gắn giáp, tên
            ClearBuilt();
            _visual = Prim.Group(transform, "Visual");
            _cm = null;
            _rigA = null;
            _rigUpA = null;
            _neckI = _headI = _jawI = -1;
            _lidShown = -1f;
            _pupilShown = 1f;
            _sitSize = null;
            _built = UseStageModels ? ModelDress.Load(_dna, _bp, stage, form, _bodyLook, _visual, _style) : null;   // Phase 22: model 3D theo tiến hóa
            if (_built != null)
            {
                SculptSpec rig = ModelDress.Rig(_built, _visual, out Transform[] bones, out Quaternion[] rest);
                rig.HeadTopY = HeadTopOf(rig);
                _bp.Scale = _def.Size * _bodyLook.Size;   // cỡ: model đã đúng cỡ giai đoạn; lớn thêm theo cách nuôi (không theo gene Size)
                _bp = SculptProxy.Blueprint(rig, _bp);
                _cm = CreatureMotion.Create(rig, _def, (int)(DnaGenerator.Mix(_dna) & 0x7FFFFFFF));
                if (_cm != null)
                {
                    _rigT = bones;
                    _rigRest = new Vector3[bones.Length];
                    _rigA = rest;
                    _rigParent = new int[bones.Length];
                    _rigUpA = new Quaternion[bones.Length];
                    _rigShrink = new Vector3[bones.Length];
                    Quaternion toModel = Quaternion.Inverse(_visual.rotation);
                    for (int i = 0; i < bones.Length; i++)
                    {
                        _rigRest[i] = bones[i].localPosition;
                        _rigParent[i] = _cm.Rig.Parent[i];
                        Transform up = bones[i].parent;
                        _rigUpA[i] = up != null ? toModel * up.rotation : Quaternion.identity;
                        _rigShrink[i] = ShrinkOf(up, _visual);
                    }
                    _neckI = System.Array.IndexOf(_cm.Rig.Names, SpeciesBones.Neck);
                    _headI = System.Array.IndexOf(_cm.Rig.Names, SpeciesBones.Head);
                    _jawI = System.Array.IndexOf(_cm.Rig.Names, "jaw");
                    _cm.RigidMesh = true;
                    _cm.FaceRest = _built.FaceRest;   // đầu model gen sẵn ngoái lệch: bù cho nhìn thẳng (Dat 17/12)
                    _cm.TailRootShare = ModelTailRootShare;   // gốc đuôi ăn da mông: gập ít ở đó cho mông không méo
                    _cm.Fit = ModelDress.Measure(_built, _visual);   // da thật nằm ở đâu: nằm chạm đất, đầu / đuôi không xuyên
                    _cm.Flab = Mathf.Clamp01(0.3f + 0.6f * _bodyLook.Fat - 0.25f * _bodyLook.Fit + (stage <= EvolutionStage.Child ? 0.15f : 0f));
                    _cm.HardBack = ModelCatalog.HardBack(_built.File);
                    _cm.Supple = CreatureMotion.SuppleOf(stage);
                    _cm.Cute = _style.Cute;
                    _cm.Cool = _style.Cool;
                    _glowShown = -1f;
                }
            }
            if (_built == null && UseExternalModels) _built = SpeciesModel.LoadExternal(_bp, _visual);
            SculptMesh sculpt = _built == null && UseSculpt ? SculptModel.MeshFor(_dna, stage, form) : null;   // Phase 20: thân da liền (5 loài đã làm đẹp)
            if (sculpt != null)
            {
                _built = SculptModel.Build(sculpt, _visual);
                _bp = SculptProxy.Blueprint(sculpt.Spec, _bp);   // bản vẽ theo xương mới: giáp / hiệu ứng / phụ kiện đặt đúng mặt da
                _cm = CreatureMotion.Create(sculpt.Spec, _def, (int)(DnaGenerator.Mix(_dna) & 0x7FFFFFFF));
                if (_cm != null)
                {
                    _rigT = new Transform[_cm.Rig.Count];
                    _rigRest = new Vector3[_cm.Rig.Count];
                    for (int i = 0; i < _rigT.Length; i++)
                    {
                        _rigT[i] = _built.Bone(_cm.Rig.Names[i]);
                        if (_rigT[i] != null) _rigRest[i] = _rigT[i].localPosition;
                    }
                    _glowShown = -1f;
                }
            }
            if (_built == null) _built = SpeciesModel.Build(_bp, _visual);
            CacheJoints();
            MeasureHead();
            if (_scaleShown < 0f) _scaleShown = _bp.Scale;
            _visual.localScale = Vector3.one * _scaleShown;
            _appliedDirt = _appliedPale = -1f;
        }

        /// <summary>Đỉnh đầu (m, toạ độ model): điểm gắn chóp đầu, không có thì đầu + 0,1 m.</summary>
        private static float HeadTopOf(SculptSpec spec)
        {
            int top = spec.BoneIndex(SpeciesBones.SocketHeadTop);
            if (top >= 0) return spec.Bones[top].Pos.Y;
            int head = spec.BoneIndex(SpeciesBones.Head);
            return head >= 0 ? spec.Bones[head].Pos.Y + spec.HeadRadius : 0.3f;
        }

        private void CacheJoints()
        {
            J Get(string n)
            {
                Transform t = _built.Bone(n);
                return t != null ? new J(t) : null;
            }
            _body = Get(SpeciesBones.Body);
            _chest = Get(SpeciesBones.Chest);
            _shell = Get(SpeciesBones.Shell);
            _necks.Clear();
            _heads.Clear();
            _jaws.Clear();
            _eyes.Clear();
            _ears.Clear();
            _earSide.Clear();
            for (int n = 1; n <= 3; n++)
            {
                J head = Get(SpeciesBones.HeadN(n));
                if (head == null) break;
                _heads.Add(head);
                _necks.Add(Get(SpeciesBones.NeckN(n)));
                _jaws.Add(Get(SpeciesBones.JawN(n)));
                string sfx = n == 1 ? "" : "_" + n;
                foreach (string eye in new[] { SpeciesBones.EyeL + sfx, SpeciesBones.EyeR + sfx })
                {
                    J e = Get(eye);
                    if (e != null) _eyes.Add(e);
                }
                J el = Get(SpeciesBones.EarL + sfx), er = Get(SpeciesBones.EarR + sfx);
                if (el != null) { _ears.Add(el); _earSide.Add(-1f); }
                if (er != null) { _ears.Add(er); _earSide.Add(1f); }
            }
            bool bird = _bp.Plan == BodyPlan.Flyer || _bp.Plan == BodyPlan.GroundBird;
            string[] legNames = bird ? new[] { SpeciesBones.LegL, SpeciesBones.LegR }
                                     : new[] { SpeciesBones.LegFL, SpeciesBones.LegFR, SpeciesBones.LegBL, SpeciesBones.LegBR };
            var legs = new List<J>();
            var lowers = new List<J>();
            foreach (string l in legNames)
            {
                J leg = Get(l);
                if (leg == null) continue;
                legs.Add(leg);
                lowers.Add(Get(SpeciesBones.Lower(l)));
            }
            _legs = legs.ToArray();
            _lowers = lowers.ToArray();
            _wingL = Get(SpeciesBones.WingL);
            _wingR = Get(SpeciesBones.WingR);
            _tipL = Get(SpeciesBones.Tip(SpeciesBones.WingL));
            _tipR = Get(SpeciesBones.Tip(SpeciesBones.WingR));
            _tail.Clear();
            _tailIndex.Clear();
            _spine.Clear();
            foreach (KeyValuePair<string, Transform> kv in _built.Bones)
            {
                string n = kv.Key;
                if (n.StartsWith(SpeciesBones.Tail + "_", StringComparison.Ordinal))
                {
                    string[] bits = n.Split('_');   // tail_2 hoặc tail_2_5 (nhiều đuôi)
                    if (bits.Length >= 2 && int.TryParse(bits[1], out int idx))
                    {
                        _tail.Add(new J(kv.Value));
                        _tailIndex.Add(idx);
                    }
                }
                else if (n.StartsWith(SpeciesBones.Spine + "_", StringComparison.Ordinal)) _spine.Add(new J(kv.Value));
            }
            _spine.Sort((a, b) => string.CompareOrdinal(a.T.name, b.T.name));
            _legTop = Mathf.Max(0.05f, _built.LegTop > 0f ? _built.LegTop : legs.Count > 0 ? _bp.RestPosition(legNames[0]).Y : 0.12f);   // chiều cao hông (m)
            Transform headBone = _built.Bone(SpeciesBones.Head);
            _headAnchor = headBone != null ? Prim.Group(headBone, "HeadAnchor", _built.HeadCenter) : null;
            HeadRadius = _built.HeadRadius;
        }

        private void ClearBuilt()
        {
            if (_built != null)
            {
                foreach (Material m in _built.Owned)
                    if (m != null) Destroy(m);
                foreach (Mesh mesh in _built.Meshes)   // mesh tạo lúc chạy không tự mất theo GameObject
                    if (mesh != null) Destroy(mesh);
            }
            _built = null;
            if (_visual != null) Destroy(_visual.gameObject);
            _visual = null;
        }

        private void OnDestroy() => ClearBuilt();

        // ------------------------------------------------------------------ IPetAvatar

        public void SetPose(AvatarPose pose) => _pose = pose;
        public void SetMoveSpeed(float metersPerSecond) => _speed = metersPerSecond;

        public void PlayHop()
        {
            _hopT = 0f;
            _cm?.PlayHop();
        }

        /// <summary>Cảnh tự nâng thân bé theo vòng cung `seconds` giây (nhảy trong trận): chỉ diễn dáng nhảy, không nhấc thêm.</summary>
        public void PlayLeap(float seconds)
        {
            if (_cm != null) _cm.PlayLeap(seconds);
            else PlayHop();
        }

        public void PlayEat()
        {
            _eatT = 0f;
            _cm?.PlayEat();
        }

        public void PlayBathe()
        {
            _batheT = 0f;
            _cm?.PlayBathe();
        }

        public void PlayRefuse()
        {
            _refuseT = 0f;
            _cm?.PlayRefuse();
        }

        public void PlayCry()
        {
            _cryT = 0f;
            _cm?.PlayCry();
        }

        public void PlayYawn()
        {
            _yawnT = 0f;
            _cm?.PlayYawn();
        }

        public void SetLook(AvatarLook look) => _look = look;

        public void PlayEmote(PetEmote emote) => PlayEmote(emote, 0f);

        public void PlayEmote(PetEmote emote, float seconds)
        {
            if (emote == PetEmote.None) return;
            if (_cm != null) { _cm.PlayEmote(emote, seconds); return; }
            switch (emote)   // model cũ (chưa có bộ chuyển động riêng): mượn tập tính gần giống
            {
                case PetEmote.Scratch: PlayIdle(IdleAct.Scratch, PetEmotes.Seconds(emote)); break;
                case PetEmote.SadSit: case PetEmote.Content: PlayIdle(IdleAct.Sit, PetEmotes.Seconds(emote)); break;
                case PetEmote.Flop: PlayIdle(IdleAct.RollOver, PetEmotes.Seconds(emote)); break;
                case PetEmote.NodOff: case PetEmote.Sigh: PlayYawn(); break;
                case PetEmote.Rumble: case PetEmote.LickLips: PlayCry(); break;
                case PetEmote.SwipeRight: case PetEmote.SwipeLeft: PlayAttack(AttackMotion.ClawSwipe, 0.08f); break;
                default: PlayHop(); break;
            }
        }

        /// <summary>Tắm hồ (Phase 21.5): không bay, không tự làm tập tính; bơi = ngẩng đầu, chân quạt nước, đuôi duỗi (thân da liền: CreatureMotion lo).</summary>
        public void SetWater(bool bathing, float submerged, float swim)
        {
            _bathing = bathing;
            _swimGoal = bathing ? Mathf.Clamp01(swim) : 0f;
            if (_cm != null)
            {
                _cm.Bathing = bathing;
                _cm.Swim = _swimGoal;
            }
        }
        public void SetPetted(float amount) => _pettedTarget = Mathf.Clamp01(amount);
        public void LookAt(Vector3? worldPoint) => _lookAt = worldPoint;

        /// <summary>Điểm đang nhìn là camera người chơi (ngoái nhìn chủ) — để chớp chậm "yêu".</summary>
        private bool LooksAtOwner()
        {
            if (!_lookAt.HasValue) return false;
            return MainCam() != null && (_lookAt.Value - _ownerCam.transform.position).sqrMagnitude < 0.25f;
        }

        private Camera _ownerCam;

        public void SetPerch(Vector3 localOffset)
        {
            if ((localOffset - _perchGoal).sqrMagnitude > 0.01f) _hopT = 0f;
            _perchGoal = localOffset;
            _cm?.SetPerch(new System.Numerics.Vector3(localOffset.x, localOffset.y, localOffset.z));
        }

        public void PlayTrain(float seconds)
        {
            _trainSeconds = Mathf.Max(0.5f, seconds);
            _trainT = 0f;
            _cm?.PlayTrain(seconds);
        }

        public void PlayTrick(TrickKind kind)
        {
            _trick = kind;
            _trickT = 0f;
            _cm?.PlayTrick(kind);
        }

        /// <summary>Đang diễn 1 cử chỉ nhu cầu / cảm xúc (Phase 24): lớp phản ứng chờ xong mới làm dáng của nó.</summary>
        public bool EmotePlaying => _cm != null && _cm.CurrentEmote != PetEmote.None;

        /// <summary>Đang nằm lăn hay đang bò dậy (thức): cảnh khoan dời, khoan xoay bé; muốn bé đi thì <see cref="GetUp"/> rồi chờ.</summary>
        public bool Floored => _cm != null && _cm.OnFloor;

        /// <summary>Gọi dậy: lăn sấp lại rồi đứng lên, nhanh hơn lúc tự dậy.</summary>
        public void GetUp() => _cm?.GetUp();

        /// <summary>Cảnh đang tự xoay bé theo 1 đường cong êm (đuổi đuôi): thân bám sát hướng đó.</summary>
        public bool TurnLed
        {
            set
            {
                if (_cm != null) _cm.TurnLed = value;
            }
        }

        /// <summary>G109: dáng lúc rảnh + nhịp nghỉ theo bộ não của bé (PetController nối). null = theo loài như cũ.</summary>
        public System.Func<double, IdleAct?> IdleTaste { get; set; }
        public System.Func<float> IdleRest { get; set; }

        /// <summary>Đang làm 1 dáng lúc rảnh (liếm lông, vươn vai, lăn...).</summary>
        public bool IdlePlaying => _cm != null ? _cm.IdleNow || _cm.OnFloor : _actT >= 0f;

        /// <summary>Tập tính của loài (bảng DEV / bộ não của bé gọi được). Đang làm việc khác thì bỏ qua.</summary>
        public void PlayIdle(IdleAct act, float seconds = 2.6f)
        {
            _act = act;
            _actSeconds = Mathf.Max(0.8f, seconds);
            _actT = 0f;
            _cm?.PlayIdle(act, seconds);
        }

        /// <summary>Vườn (Phase 20.5): bé muốn bay lên (chim lượn quanh cây, rồng bay một vòng) ở độ cao `height` (m, ≤ 0 = độ cao lượn thường).
        /// Loài không bay / model chưa có bộ chuyển động riêng thì bỏ qua.</summary>
        public void SetFlyWish(bool fly, float height = -1f)
        {
            if (_cm == null) return;
            _cm.FlyWish = fly;
            _cm.FlyHeight = height;
        }

        /// <summary>Vườn: đi rình 0..1 (hạ thấp người, đầu vươn, đuôi buông).</summary>
        public void SetProwl(float amount)
        {
            if (_cm != null) _cm.Prowl = Mathf.Clamp01(amount);
        }

        /// <summary>Dáng giữ lâu do vườn đặt (đều tự mượt): ngồi gọn 0..1, uốn cong người (độ, + = cong sang trái, đầu và đuôi
        /// vòng về cùng một phía như đang đuổi đuôi), nằm ngửa 0..1, nhồi đệm 0..1. Model không có bộ chuyển động riêng thì bỏ qua.</summary>
        public void SetHeld(float sit = 0f, float bend = 0f, float belly = 0f, float knead = 0f)
        {
            if (_cm == null) return;
            _cm.SitGoal = Mathf.Clamp01(sit);
            _cm.BendGoal = Mathf.Clamp(bend, -80f, 80f);
            _cm.BellyGoal = Mathf.Clamp01(belly);
            _cm.KneadGoal = Mathf.Clamp01(knead);
        }

        /// <summary>Nằm cuộn quay mặt về bên nào của bé (+1 phải, −1 trái, 0 = tự chọn).</summary>
        public float Lean
        {
            set
            {
                if (_cm != null) _cm.Lean = value;
            }
        }

        private SitBox? _sitSize;

        /// <summary>Khổ người bé lúc ngồi (m thế giới): ghế, xích đu xếp chỗ theo số này. Đo 1 lần cho mỗi dáng rồi giữ.</summary>
        public SitBox SitSize
        {
            get
            {
                if (_cm == null) return SitBox.Default;
                if (!_sitSize.HasValue) _sitSize = _cm.MeasureSit();
                return _sitSize.Value.Scaled(Mathf.Max(0.2f, _cm.Scale));
            }
        }

        /// <summary>Đang ngồi trên ván treo (xích đu): X = nửa bề ngang ván, Y = nửa chiều sâu, Z = tâm ván ở trước gốc avatar bao xa. null = không.
        /// Đuôi nằm trên ván rồi buông xuống ở mép sau, không trải phẳng giữa không trung.</summary>
        public Vector3? Plank
        {
            set
            {
                if (_cm != null) _cm.Plank = value.HasValue ? Num(value.Value) : (System.Numerics.Vector3?)null;
            }
        }

        /// <summary>Đang bay (0..1) — vườn đợi bé cất cánh / đáp xuống.</summary>
        public float Airborne => _cm != null ? _cm.Air : 0f;

        /// <summary>Giai đoạn đọc từ độ lớn tổng (Baby 0, Child ~0,18, Teen ~0,55, Adult 1); dạng = dạng nặng nhất. Đổi thì dựng lại bản vẽ.</summary>
        public void SetGrowth(GrowthLook look)
        {
            float total = look.Total;
            EvolutionStage st = look.Ultimate ? EvolutionStage.Ultimate : total >= 0.78f ? EvolutionStage.Adult : total >= 0.36f ? EvolutionStage.Teen
                              : total >= 0.09f ? EvolutionStage.Child : EvolutionStage.Baby;
            if (look.StageHint > 0 && !look.Ultimate)   // biết giai đoạn thật: đổi hình ngay lúc chạm kén (Adult chưa có dạng thì giữ cách đọc cũ)
            {
                var real = (EvolutionStage)(look.StageHint - 1);
                if (real < EvolutionStage.Adult || st >= EvolutionStage.Adult) st = real;
            }
            AdultForm f = AdultForm.None;
            float best = 0.2f;
            foreach (AdultForm k in Forms)
                if (look.Get(k) > best + 1e-4f)
                {
                    best = look.Get(k);
                    f = k;
                }
            if (st < EvolutionStage.Adult) f = AdultForm.None;
            BodyLook body = look.Body;
            bool bodyChanged = Mathf.Abs(body.Fat - _bodyLook.Fat) > 0.08f || Mathf.Abs(body.Fit - _bodyLook.Fit) > 0.08f;
            bool styleChanged = Mathf.Abs(look.Style.Cute - _style.Cute) > StyleStep || Mathf.Abs(look.Style.Cool - _style.Cool) > StyleStep;
            // giữ số của lần dựng gần nhất để so: gán lại mỗi frame thì thay đổi chậm (mập lên vài ngày) không bao giờ đủ ngưỡng để dựng lại
            if (st != _stage || f != _form || bodyChanged || styleChanged || !_growthSet)
            {
                _style = look.Style;
                _bodyLook = body;
            }
            _bodyLook.Size = body.Size;
            if (_dna == null) return;
            if (_built != null && _built.External && _rigA != null) _bp.Scale = _def.Size * body.Size;   // lớn dần theo cách nuôi (phóng to mượt)
            if (st != _stage || f != _form || ((bodyChanged || styleChanged) && _rigA != null))
            {
                if (!_growthSet) _scaleShown = -1f;   // lần đầu: hiện đúng cỡ ngay (không "lớn dần" lúc mở game)
                Rebuild(st, f);
            }
            _growthSet = true;
        }

        // ------------------------------------------------------------------ hoạt cảnh

        /// <summary>Tư thế cộng dồn mỗi frame (độ / mét local của thú).</summary>
        private struct Pose
        {
            public float HeadPitch, HeadYaw, HeadRoll, Jaw, BodyPitch, BodyRoll, Drop, FrontLeg, BackLeg, Scratch, Dig, TailWag, TailLift, Wing, Flap,
                         Curl, Sway, Retract, EarBack, NeckForward;

            /// <summary>Đòn (Phase 19.5): chân trước trái / phải giơ cào, nhảy bổng, xoay thân, chân chim đưa móng ra trước, cánh khép ra trước ngực.</summary>
            public float ClawL, ClawR, Leap, Spin, Talon, WingFwd, TailSwing;
        }

        // ------------------------------------------------------------------ đòn có tay chân + thế thủ (Phase 19.5)

        private AttackMotion _atkMotion;
        private float _atkT = -1f, _atkWindup = 0.3f, _atkHold;
        private float _guard, _guardGoal;

        /// <summary>
        /// Ra đòn bằng tay chân theo kiểu đòn của loài: lấy đà trong `windup` giây (chạm đối thủ đúng lúc hết), giữ dáng `hold` giây
        /// (đòn nhiều nhát / phun) rồi thu về. Màn đấu vẫn lo lao tới / lùi về cả thân.
        /// </summary>
        public void PlayAttack(AttackMotion motion, float windup, float hold = 0f)
        {
            _atkMotion = motion;
            _atkWindup = Mathf.Max(0.06f, windup);
            _atkHold = Mathf.Max(0f, hold);
            _atkT = 0f;
            _cm?.PlayAttack(motion, windup, hold);
        }

        /// <summary>Thôi đòn đang ra (bị cắt / bị phản đòn): thu tay chân về ngay.</summary>
        public void CancelAttack()
        {
            if (_atkT >= 0f && _atkT < _atkWindup) _atkT = _atkWindup + _atkHold;
            _cm?.CancelAttack();
        }

        /// <summary>Thế thủ theo kiểu thủ của loài (0..1, đổi mượt): co mình, khép cánh trước ngực, rụt vào mai, cuộn mình...</summary>
        public void SetGuard(float amount)
        {
            _guardGoal = Mathf.Clamp01(amount);
            _cm?.SetGuard(amount);
        }

        /// <summary>Kiểu đòn của loài theo loại đòn trong trận (đòn nhanh / mạnh / bổ xuống / chiêu hệ / Tuyệt chiêu).</summary>
        public static AttackMotion MotionOf(SpeciesDef d, int moveKind)
        {
            if (d == null) return AttackMotion.Bite;
            switch (moveKind)   // số của PawAI.Battle.MoveKind: 0 nhanh, 1 mạnh, 2/5/6 chiêu hệ, 3 Tuyệt chiêu, 4 bổ xuống
            {
                case 0: return d.Quick;
                case 1: return d.Heavy;
                case 3: return d.Ultimate;
                case 4: return d.Dive;
                default: return d.Cast;
            }
        }

        private void AttackPose(float dt, ref Pose p)
        {
            if (_atkT < 0f) return;
            _atkT += dt;
            float u = Mathf.Clamp01(_atkT / _atkWindup), after = _atkT - _atkWindup;
            float rec = after <= _atkHold ? 0f : Mathf.Clamp01((after - _atkHold) / 0.28f);
            if (rec >= 1f)
            {
                _atkT = -1f;
                return;
            }
            // lấy đà: lên dần tới 70% thời gian, giữ, rồi bung ra; chạm: bật ra cuối lúc lấy đà, giữ khi phun / đòn nhiều nhát, thu về
            float ant = after < 0f ? Mathf.Clamp01(u / 0.7f) * (u < 0.85f ? 1f : Mathf.Clamp01((1f - u) / 0.15f)) : 0f;
            float hit = after < 0f ? Mathf.Clamp01((u - 0.8f) / 0.2f) : 1f - rec;
            bool bird = _bp.Plan == BodyPlan.Flyer || _bp.Plan == BodyPlan.GroundBird;
            if (_atkMotion == AttackMotion.Gaze)   // Phase 20 (model ghép khối): nhìn chằm chằm — cúi thấp, vươn đầu, tai dựng
            {
                p.HeadPitch += 10f * ant + 4f * hit;
                p.NeckForward += 0.04f * Mathf.Max(ant, hit);
                p.Drop -= _legTop * 0.1f * Mathf.Max(ant, hit);
                return;
            }
            switch (Legacy(_atkMotion))
            {
                case AttackMotion.Bite:   // ngửa đầu há miệng rồi vươn cổ táp
                    p.HeadPitch += -20f * ant + 14f * hit;
                    p.NeckForward += -0.03f * ant + 0.08f * hit;
                    p.Jaw += 38f * ant + 6f * hit;
                    break;
                case AttackMotion.ClawSwipe:   // nhổm người, giơ chân trước phải rồi cào chéo xuống
                    p.BodyPitch += -18f * ant - 6f * hit;
                    p.ClawR += -100f * ant + 35f * hit;
                    p.BodyRoll += -10f * hit;
                    p.HeadPitch += 8f * hit;
                    break;
                case AttackMotion.DoubleClaw:   // cào trái rồi cào phải
                {
                    float left = Mathf.Sin(Mathf.Clamp01(u / 0.55f) * Mathf.PI) * (after < 0f ? 1f : 0f);
                    p.BodyPitch += -16f * Mathf.Max(ant, left) - 6f * hit;
                    p.ClawL += -95f * left;
                    p.ClawR += -100f * ant * Mathf.Clamp01((u - 0.4f) / 0.3f) + 35f * hit;
                    p.BodyRoll += 10f * left - 10f * hit;
                    break;
                }
                case AttackMotion.Pounce:   // hạ thấp người rồi vồ 2 chân trước
                    p.Drop -= _legTop * 0.35f * ant;
                    p.BodyPitch += 10f * ant - 18f * hit;
                    p.FrontLeg += 20f * ant - 75f * hit;
                    p.BackLeg += 25f * ant - 20f * hit;
                    p.Leap += 0.12f * hit * (1f - rec);
                    p.Jaw += 25f * hit;
                    break;
                case AttackMotion.Tackle:   // cúi đầu húc vai
                    p.HeadPitch += 25f * ant + 35f * hit;
                    p.BodyPitch += 8f * ant + 10f * hit;
                    p.Drop -= _legTop * 0.12f * ant;
                    p.NeckForward += 0.05f * hit;
                    break;
                case AttackMotion.Peck:   // rụt cổ rồi mổ phập xuống
                    p.NeckForward += -0.05f * ant + 0.1f * hit;
                    p.HeadPitch += -25f * ant + 42f * hit;
                    p.Jaw += 18f * ant;
                    break;
                case AttackMotion.WingBuffet:   // xòe cánh vỗ mạnh về trước
                    p.Wing = Mathf.Max(p.Wing, Mathf.Max(ant, hit));
                    p.Flap += 60f * ant - 45f * hit;
                    p.WingFwd += 55f * hit;
                    p.BodyPitch += -10f * ant + 8f * hit;
                    break;
                case AttackMotion.TalonDive:   // vút lên, đưa móng chân ra trước bổ xuống
                    p.Wing = Mathf.Max(p.Wing, Mathf.Max(ant, hit));
                    p.Flap += 50f * ant;
                    p.Leap += 0.15f * ant;
                    p.Talon += -75f * hit;
                    p.FrontLeg += -60f * hit;
                    p.BodyPitch += -25f * hit;
                    break;
                case AttackMotion.TailWhip:   // xoay người quất đuôi
                    p.Spin += -35f * ant + 360f * hit * (after < 0f ? 1f : 1f - rec);
                    p.TailSwing += 70f * Mathf.Max(ant, hit);
                    p.TailLift += 15f * hit;
                    break;
                case AttackMotion.Kick:
                    if (bird)   // gà đá cựa: bật lên đá móng ra trước
                    {
                        p.Leap += 0.12f * hit;
                        p.Talon += -80f * hit;
                        p.Wing = Mathf.Max(p.Wing, hit);
                        p.Flap += 40f * hit;
                    }
                    else   // thỏ đá hậu: quay lưng lại, 2 chân sau đá thốc ra sau
                    {
                        p.Spin += 180f * Mathf.Clamp01(u / 0.6f) * (after < 0f ? 1f : 1f - rec);
                        p.BackLeg += 85f * hit;
                        p.BodyPitch += 20f * hit;
                        p.FrontLeg += -15f * hit;
                    }
                    break;
                case AttackMotion.CoilStrike:   // cuộn mình, rụt cổ, rồi phóng mổ
                    p.Curl += 30f * ant;
                    p.NeckForward += -0.08f * ant + 0.18f * hit;
                    p.HeadPitch += -20f * ant + 15f * hit;
                    p.Jaw += 30f * ant + 10f * hit;
                    break;
                case AttackMotion.Constrict:   // quấn siết
                    p.Curl += 30f * ant + 45f * hit;
                    p.Sway += Mathf.Sin(_atkT * 14f) * 12f * Mathf.Max(ant, hit);
                    p.Jaw += 15f * hit;
                    break;
                case AttackMotion.ShellSpin:   // rụt vào mai rồi xoay tít lao tới
                    p.Retract += 0.12f * Mathf.Max(ant, hit);
                    p.Drop -= _legTop * 0.4f * Mathf.Max(ant, hit);
                    p.Spin += 720f * hit * (after < 0f ? 1f : 1f - rec);
                    break;
                case AttackMotion.BodySlam:   // chồm đứng lên 2 chân sau rồi đổ ập xuống
                    p.BodyPitch += -35f * ant + 22f * hit;
                    p.FrontLeg += -60f * ant + 12f * hit;
                    p.HeadPitch += -10f * ant + 15f * hit;
                    p.Leap += 0.05f * ant;
                    p.Jaw += 20f * ant;
                    break;
                case AttackMotion.Breath:   // hít vào, vươn cổ há miệng phun
                    p.HeadPitch += -15f * ant + 5f * hit;
                    p.BodyPitch += -6f * ant;
                    p.NeckForward += -0.02f * ant + 0.06f * hit;
                    p.Jaw += 10f * ant + 40f * hit;
                    p.Wing = Mathf.Max(p.Wing, 0.4f * hit);
                    break;
                case AttackMotion.Roar:   // cúi rồi ngẩng gầm
                    p.HeadPitch += 10f * ant - 30f * hit;
                    p.Jaw += 38f * hit;
                    p.FrontLeg += -15f * hit;
                    p.EarBack += hit;
                    break;
                case AttackMotion.HopStomp:   // nhún, bật cao rồi dậm xuống
                    p.Drop -= _legTop * 0.22f * ant;
                    p.Leap += 0.2f * Mathf.Sin(Mathf.Clamp01(u) * Mathf.PI) * (after < 0f ? 1f : 0f);
                    p.FrontLeg += 20f * hit;
                    p.BackLeg += -30f * ant;
                    break;
            }
        }

        /// <summary>6 dáng tung chiêu Phase 20 trên model ghép khối (loài chưa có thân da liền / bảng DEV tắt thân da liền) mượn dáng gần nhất.</summary>
        private static AttackMotion Legacy(AttackMotion m)
        {
            switch (m)
            {
                case AttackMotion.FeatherVolley:
                case AttackMotion.WingStorm:
                    return AttackMotion.WingBuffet;
                case AttackMotion.Spit:
                    return AttackMotion.Breath;
                case AttackMotion.Spin:
                    return AttackMotion.TailWhip;
                case AttackMotion.Stalk:
                    return AttackMotion.Pounce;
                default:
                    return m;
            }
        }

        /// <summary>Dáng thủ theo kiểu thủ của loài.</summary>
        private void GuardPose(float dt, ref Pose p)
        {
            _guard = Mathf.MoveTowards(_guard, _guardGoal, dt * (_guardGoal > _guard ? 9f : 4f));
            float g = _guard;
            if (g <= 0f) return;
            switch (_def.Defense)
            {
                case DefenseStyle.FeatherShield:   // xù lông, 2 cánh khép trước ngực
                    p.Wing = Mathf.Max(p.Wing, 0.6f * g);
                    p.WingFwd += 50f * g;
                    p.HeadPitch += 10f * g;
                    break;
                case DefenseStyle.WingWrap:   // cánh lớn khép kín trước người
                    p.Wing = Mathf.Max(p.Wing, 0.8f * g);
                    p.WingFwd += 80f * g;
                    p.HeadPitch += 15f * g;
                    break;
                case DefenseStyle.ShellGuard:   // rụt đầu chân vào mai
                    p.Retract += 0.12f * g;
                    p.Drop -= _legTop * 0.35f * g;
                    p.FrontLeg -= 30f * g;
                    p.BackLeg += 30f * g;
                    break;
                case DefenseStyle.ScaleHarden:   // cuộn mình, vảy dựng
                    p.Curl += 28f * g;
                    p.HeadPitch -= 10f * g;
                    p.NeckForward -= 0.05f * g;
                    break;
                default:   // thú có lông / da dày: hạ thấp người, cúi đầu, tai cụp
                    p.Drop -= _legTop * 0.14f * g;
                    p.HeadPitch += 12f * g;
                    p.EarBack += 0.8f * g;
                    p.BodyPitch += 4f * g;
                    break;
            }
        }

        private void Update()
        {
            if (_built == null || _visual == null) return;
            _stone = Mathf.MoveTowards(_stone, _stoneGoal, Time.deltaTime * 5f);
            _frost = Mathf.MoveTowards(_frost, _frostGoal, Time.deltaTime * 5f);
            if (_cm != null)
            {
                UpdateCreature(Time.deltaTime * (1f - 0.97f * Held));   // hóa đá / đóng băng: đứng im đúng tư thế đang có
                return;
            }
            float dt = Time.deltaTime * (1f - 0.97f * Held), time = Time.time;
            bool sleep = _pose == AvatarPose.Sleep;
            Locomotion loco = _def.Move;
            bool flyer = loco == Locomotion.Fly;
            _sleepBlend = Mathf.MoveTowards(_sleepBlend, sleep ? 1f : 0f, dt * 1.4f);
            _moveBlend = Mathf.MoveTowards(_moveBlend, Mathf.Clamp01(_speed / 1.3f), dt * 4f);
            _swim = Mathf.MoveTowards(_swim, _swimGoal, dt * 2.5f);
            float rate = loco == Locomotion.Lumber ? 2f : loco == Locomotion.Crawl ? 1.4f : loco == Locomotion.Waddle ? 4.4f : loco == Locomotion.Hop ? 2.6f
                       : loco == Locomotion.Slither ? 2.2f : flyer ? 3.2f : 3f;
            _phase += dt * (rate + _speed * (loco == Locomotion.Crawl ? 1.5f : 4f)) * (0.3f + 0.7f * Mathf.Max(_moveBlend, _swim));   // bơi: chân quạt đều
            var p = new Pose();
            float m = _moveBlend * (1f - _sleepBlend);

            // ---- di chuyển theo loài ----
            Vector3 pos = Vector3.zero;
            float hopY = 0f;
            switch (loco)
            {
                case Locomotion.Hop:   // thỏ: nhảy cóc 2 chân sau cùng lúc
                {
                    float c = Mathf.Sin(_phase * 2f);
                    hopY = Mathf.Max(0f, c) * 0.12f * m;
                    p.BodyPitch += -c * 8f * m;
                    p.BackLeg += -Mathf.Max(0f, c) * 40f * m;
                    p.FrontLeg += Mathf.Max(0f, c) * 25f * m;
                    break;
                }
                case Locomotion.Waddle:   // gà: lạch bạch + gật cổ ra trước
                    p.BodyRoll += Mathf.Sin(_phase) * 8f * m;
                    p.NeckForward += Mathf.Sin(_phase * 2f) * 0.03f * m;
                    hopY = Mathf.Abs(Mathf.Sin(_phase)) * 0.03f * m;
                    break;
                case Locomotion.Lumber:   // gấu: lắc lư nặng nề, đầu đung đưa thấp
                    p.BodyRoll += Mathf.Sin(_phase) * 5f * m;
                    p.HeadYaw += Mathf.Sin(_phase) * 6f * m;
                    p.HeadPitch += 6f * m;
                    hopY = Mathf.Abs(Mathf.Sin(_phase)) * 0.025f * m;
                    break;
                case Locomotion.Crawl:   // rùa: bò chậm, đầu thò ra thụt vào
                    p.NeckForward += (0.02f + Mathf.Sin(_phase) * 0.02f) * m;
                    break;
                case Locomotion.Slither:   // rắn: cả thân uốn sóng (xem dưới)
                    p.Sway += Mathf.Sin(_phase) * 6f * (0.3f + m);
                    break;
                case Locomotion.Fly:
                    break;
                default:   // đi 4 chân: nhún nhẹ theo bước
                    hopY = Mathf.Abs(Mathf.Sin(_phase)) * 0.04f * m;
                    break;
            }

            // bay: lượn lên khi đang đi / vừa đi, đứng yên lâu thì đáp xuống, ngủ thì đáp hẳn
            if (m > 0.05f) _idleClock = 0f;
            else _idleClock += dt;
            float hoverGoal = flyer && !sleep && !_bathing && (m > 0.05f || _idleClock < 2.5f || _actT >= 0f && _act == IdleAct.SpreadWings) ? HoverHeight : 0f;
            _hover = Mathf.MoveTowards(_hover, hoverGoal, dt * 0.7f);
            float airborne = Mathf.Clamp01(_hover / HoverHeight);
            if (flyer)
            {
                p.Wing = airborne;
                p.Flap = airborne * Mathf.Sin(time * (_bp.Plan == BodyPlan.Dragon ? 6f : 13f)) * (_bp.Plan == BodyPlan.Dragon ? 28f : 55f);
                hopY += airborne * Mathf.Sin(time * 3f) * 0.025f;
                p.BodyPitch += airborne * 10f * m;   // chúi mũi về trước khi bay tới
            }

            // ---- việc đang làm ----
            float hop = 0f, wiggle = 0f, punch = 0f;
            Vector3 squash = Vector3.one;
            if (_hopT >= 0f)
            {
                _hopT += dt / 0.45f;
                float t = Mathf.Clamp01(_hopT);
                hop = 4f * 0.28f * t * (1f - t);
                float s = Mathf.Sin(t * Mathf.PI);
                squash = new Vector3(1f - 0.06f * s, 1f + 0.1f * s, 1f - 0.06f * s);
                p.Flap += s * 40f;
                p.Wing = Mathf.Max(p.Wing, s);
                if (_hopT >= 1f) _hopT = -1f;
            }
            if (_batheT >= 0f)   // tắm: lắc mình rũ nước
            {
                _batheT += dt / 2.4f;
                wiggle = Mathf.Sin(_batheT * 45f) * 14f * (1f - _batheT);
                p.Wing = Mathf.Max(p.Wing, 0.5f * (1f - _batheT));
                if (_batheT >= 1f) _batheT = -1f;
            }
            if (_eatT >= 0f)
            {
                _eatT += dt / 1.6f;
                Eat(Mathf.Clamp01(_eatT), ref p);
                if (_eatT >= 1f) _eatT = -1f;
            }
            if (_refuseT >= 0f)   // lắc đầu từ chối
            {
                _refuseT += dt / 0.7f;
                p.HeadYaw += Mathf.Sin(_refuseT * Mathf.PI * 6f) * 28f * (1f - _refuseT);
                if (_refuseT >= 1f) _refuseT = -1f;
            }
            if (_cryT >= 0f)   // kêu: ngẩng đầu há miệng
            {
                _cryT += dt / 0.8f;
                float s = Mathf.Sin(Mathf.Clamp01(_cryT) * Mathf.PI);
                p.HeadPitch -= s * 25f;
                p.Jaw += s * 25f;
                if (_cryT >= 1f) _cryT = -1f;
            }
            if (_yawnT >= 0f)   // ngáp: ngửa đầu chậm, há to
            {
                _yawnT += dt / 1.3f;
                float s = Mathf.Sin(Mathf.Clamp01(_yawnT) * Mathf.PI);
                p.HeadPitch -= s * 18f;
                p.Jaw += s * 32f;
                if (_yawnT >= 1f) _yawnT = -1f;
            }
            if (_trainT >= 0f)   // tập: ra đòn nhanh vào hình nộm (cắn / cào / mổ theo loài)
            {
                _trainT += dt / _trainSeconds;
                punch = Mathf.Max(0f, Mathf.Sin(_trainT * _trainSeconds * Mathf.PI * 2.2f));
                p.HeadPitch += punch * 15f;
                p.Jaw += punch * 20f;
                p.FrontLeg -= punch * 45f;
                p.Flap += punch * 30f;
                if (_trainT >= 1f) _trainT = -1f;
            }
            AttackPose(dt, ref p);
            GuardPose(dt, ref p);
            // tập tính lúc rảnh theo loài
            bool busy = _eatT >= 0f || _trickT >= 0f || _trainT >= 0f || _batheT >= 0f || _cryT >= 0f || _yawnT >= 0f || _atkT >= 0f || _guard > 0.01f;
            if (_actT < 0f && !busy && !sleep && !_bathing && m < 0.05f && _def.Idles != null && _def.Idles.Length > 0 && (_nextAct -= dt) <= 0f)
            {
                PlayIdle(IdleTaste?.Invoke(_rnd.NextDouble()) ?? _def.Idles[_rnd.Next(_def.Idles.Length)], 2.2f + (float)_rnd.NextDouble() * 1.6f);
                _nextAct = (6f + (float)_rnd.NextDouble() * 7f) * (IdleRest?.Invoke() ?? 1f);
            }
            if (_actT >= 0f)
            {
                if (busy || sleep || m > 0.2f) _actT = -1f;
                else
                {
                    _actT += dt / _actSeconds;
                    Idle(_act, Mathf.Clamp01(_actT), ref p);
                    if (_actT >= 1f) _actT = -1f;
                }
            }

            // ngủ theo dáng thân
            if (_sleepBlend > 0f) SleepPose(_sleepBlend, ref p);

            // nhìn theo điểm
            float targetYaw = 0f, targetPitch = 0f;
            if (_lookAt.HasValue && _sleepBlend < 0.5f)
            {
                Vector3 local = transform.InverseTransformPoint(_lookAt.Value);
                targetYaw = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -60f, 60f);
                targetPitch = Mathf.Clamp(-Mathf.Atan2(local.y - 0.6f, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg, -25f, 25f);
            }
            _lookYaw = Mathf.Lerp(_lookYaw, targetYaw, 1f - Mathf.Exp(-dt * 6f));
            _lookPitch = Mathf.Lerp(_lookPitch, targetPitch, 1f - Mathf.Exp(-dt * 6f));
            p.HeadYaw += _lookYaw;
            p.HeadPitch += _lookPitch * 0.6f;

            // trò (Phase 12.2) dùng chung TrickMotion
            var trick = new TrickPose();
            if (_trickT >= 0f)
            {
                _trickT += dt / TrickMotion.Seconds(_trick);
                trick = TrickMotion.At(_trick, _trickT);
                if (_trickT >= 1f) _trickT = -1f;
                p.HeadPitch += trick.HeadPitch;
                p.Jaw += trick.Mouth * 30f;
                p.FrontLeg -= trick.FrontFold * 70f;
                p.BackLeg += trick.BackFold * 70f;
                p.Wing = Mathf.Max(p.Wing, Mathf.Abs(trick.Lift) > 0.05f ? 1f : 0f);
            }

            // vuốt ve: dụi đầu, lim dim, vẫy đuôi nhanh, tai thả lỏng
            _petted = Mathf.MoveTowards(_petted, _pettedTarget, dt * 3f);
            float nuzzle = Mathf.Sin(time * 1.6f) * 14f * _petted;
            p.HeadRoll += nuzzle;
            p.HeadPitch -= _petted * 6f;
            p.EarBack += _petted * 0.5f;

            // bơi (Phase 21.5): ngẩng đầu khỏi mặt nước, ngực ngửa nhẹ, tai cụp, đuôi duỗi, cánh khép, dập dềnh
            if (_swim > 0f)
            {
                p.HeadPitch -= 16f * _swim;
                p.BodyPitch -= 6f * _swim;
                p.EarBack += 0.3f * _swim;
                p.NeckForward += 0.02f * _swim;
                p.TailWag *= 1f - 0.6f * _swim;
                p.Wing *= 1f - _swim;
                hopY = hopY * (1f - 0.8f * _swim) + Mathf.Sin(time * 3.4f) * 0.012f * _swim;
            }

            // ---- áp vào thân ----
            _perch = Vector3.MoveTowards(_perch, _perchGoal, dt * 2.2f);
            float breathe = Mathf.Sin(time * (sleep ? 1.8f : 2.6f)) * (sleep ? 0.025f : 0.012f);
            pos += new Vector3(0f, hopY + hop + _hover + p.Drop * _scaleShown, punch * 0.1f) + _perch;
            float shiver = _look.Sick >= 0.5f ? Mathf.Sin(time * 55f) * 2.2f * _look.Sick : 0f;
            pos.y += p.Leap * _scaleShown;
            Quaternion rot = Quaternion.Euler(0f, wiggle + p.Spin, shiver + nuzzle * 0.2f);
            TrickMotion.Apply(trick, ref pos, ref rot);
            _visual.localPosition = pos;
            _visual.localRotation = rot;
            float goal = _bp.Scale;
            _scaleShown = Mathf.MoveTowards(_scaleShown, goal, dt * GrowthPerSecond);
            _visual.localScale = Vector3.Scale(squash, new Vector3(1f, 1f + trick.Squash + breathe, 1f)) * _scaleShown;

            _body?.Set(p.BodyPitch, 0f, p.BodyRoll);
            _chest?.Set(p.BodyPitch * 0.5f, p.Sway * 0.5f, 0f);
            ApplyLegs(Mathf.Max(m, 0.85f * _swim), loco, ref p);
            ApplyHeads(time, ref p);
            ApplyEyes(dt, sleep);
            ApplyEars(dt, time, ref p);
            ApplyTail(time, m, ref p);
            ApplyWings(time, ref p);
            ApplySpine(time, m, ref p);
            ApplyFx(time);
            ApplyTint();
            ApplyWet();
        }

        /// <summary>
        /// Thân da liền (Phase 20.4): đưa trạng thái của avatar vào bộ chuyển động riêng của loài (C# thuần), rồi chép xoay / dời của từng xương,
        /// vị trí / xoay / co giãn cả thân, độ mở mắt và mắt lóe sáng ra Transform. Bẩn / ốm vẫn tô màu như cũ.
        /// </summary>
        private void UpdateCreature(float dt)
        {
            _cm.Speed = _speed;
            _cm.Sleep = _pose == AvatarPose.Sleep;
            _cm.PettedGoal = _pettedTarget;
            _cm.LookEyeOpen = _look.EyeOpen;
            _cm.Droop = _look.Droop;
            _cm.Sick = _look.Sick;
            _cm.Mood = new BodyMood { Slump = _look.Slump, Bounce = _look.Bounce, Sway = _look.Sway, Lean = _look.Lean };
            _cm.Bathing = _bathing;
            _cm.Swim = _swimGoal;
            _scaleShown = Mathf.MoveTowards(_scaleShown, _bp.Scale, dt * GrowthPerSecond);
            _cm.Scale = _scaleShown;
            bool flat = Flattened();
            if (_lookAt.HasValue && !flat)
            {
                Vector3 l = transform.InverseTransformPoint(_lookAt.Value);
                _cm.LookAt = new System.Numerics.Vector3(l.x, l.y, l.z);
            }
            else _cm.LookAt = null;
            _cm.OwnerGaze = LooksAtOwner();
            _cm.IdleTaste = IdleTaste;
            _cm.IdleRest = IdleRest?.Invoke() ?? 1f;
            if (flat) _cm.Solids = null;
            else Surroundings(dt);
            _cm.Update(dt);
            if (_cm.Broken)   // số hỏng (không được phép xảy ra): giữ dáng đang hiện, dựng lại bộ chuyển động từ đầu chứ không đưa số hỏng vào xương
            {
                if (Time.time < _mendAt) return;
                _mendAt = Time.time + 2f;
                Debug.LogWarning("[PawAI] Bộ chuyển động của " + (_built.File ?? name) + " ra số hỏng, dựng lại");
                Rebuild(_stage, _form);
                return;
            }

            CreatureRig rig = _cm.Rig;
            for (int i = 0; i < _rigT.Length; i++)
            {
                Transform t = _rigT[i];
                if (t == null) continue;
                System.Numerics.Quaternion q = rig.Local[i];
                System.Numerics.Vector3 o = rig.Offset[i];
                var lq = new Quaternion(q.X, q.Y, q.Z, q.W);
                var lo = new Vector3(o.X, o.Y, o.Z);
                if (_rigA != null)
                {
                    System.Numerics.Quaternion mq = ModelPose.Local(rig, i, _neckI, _headI, _jawI, _cm.NeckShareLeft);   // hàm há bớt, cổ gánh 1 phần góc đầu
                    lq = new Quaternion(mq.X, mq.Y, mq.Z, mq.W);
                    // model 3D (Phase 22): xương có hướng nghỉ A riêng. Xoay của bộ xương động (cha nghỉ = trục model) đổi sang hướng của xương thật:
                    // local = A_cha⁻¹ · xoay · A_con, dời tính theo trục model rồi đổi sang trục cha thật (chia cỡ cha).
                    // cha nghỉ lấy theo cha THẬT trong cây xương (xương gốc: "Armature" đứng yên, đã xoay -90° quanh X khi nhập FBX Blender).
                    // Trước đây xương gốc coi cha = trục model (identity) nên cả con mèo bị dựng đứng 90° và đi sai hướng (bản chạy thử 12/12).
                    int p = _rigParent[i];
                    Quaternion ap = _rigUpA != null ? _rigUpA[i] : p >= 0 ? _rigA[p] : Quaternion.identity;
                    Quaternion inv = Quaternion.Inverse(ap);
                    t.localRotation = inv * lq * _rigA[i];
                    t.localPosition = _rigRest[i] + Vector3.Scale(inv * lo, _rigShrink[i]);
                    continue;
                }
                t.localRotation = lq;
                t.localPosition = _rigRest[i] + lo;
            }
            System.Numerics.Quaternion rr = _cm.RootRot;
            _visual.localPosition = new Vector3(_cm.RootPos.X, _cm.RootPos.Y, _cm.RootPos.Z);
            _visual.localRotation = new Quaternion(rr.X, rr.Y, rr.Z, rr.W);
            _visual.localScale = new Vector3(_cm.RootScale.X, _cm.RootScale.Y, _cm.RootScale.Z) * _scaleShown;

            var eye = new Vector3(1f, Mathf.Lerp(0.12f, 1f, _cm.EyeOpen), 1f);
            foreach (J e in _eyes) e.T.localScale = eye;
            ModelLids.Apply(_built, 1f - _cm.EyeOpen, ref _lidShown);   // model 3D: mí lông khép theo độ mở mắt (chớp, lim dim, ngủ)
            ModelLids.Aim(_built);
            UpdateGaze(flat, dt);
            float glow = _cm.EyeGlow;
            if (Mathf.Abs(glow - _glowShown) > 0.02f)
            {
                _glowShown = glow;
                for (int i = 0; i < _built.Eyes.Count; i++)
                    if (_built.Eyes[i] != null) _built.Eyes[i].SetColor("_IrisColor", _built.EyeBase[i] * (1f + 2.6f * glow));
                foreach (Material m in _built.PaintedEyes)
                    if (m != null) m.SetFloat("_EyeGlow", _built.EyeGlow + 2.2f * glow);
            }
            if (_gaze != null) _built.Whiskers?.Tick(WhiskerSway.MoodOf(_gaze.Alert, _gaze.Happy, _gaze.Tired, _cm.EyeOpen), transform.position.y, Time.deltaTime);
            ApplyPupils();
            ApplyTint();
            ApplyWet();
            if (_built.Fur != null)
            {
                Vector3 mid = _visual.position + Vector3.up * (0.4f * _scaleShown);
                System.Numerics.Vector3 lean = _furSway.Step(Num(mid), Time.deltaTime);   // trong thế giới: chạy, nhảy, bị hất đều làm lông bạt đi
                _built.Fur.Tick(MainCam(), mid, _visual.lossyScale.y, Mathf.Max(_look.Wet, _look.RainWet), lean, Time.deltaTime);
            }
        }

        /// <summary>
        /// Xương cha phóng to / thu nhỏ theo từng trục bao nhiêu so với cả hình (nhân dồn từ `bone` lên tới `top`), trả nghịch đảo.
        /// Tính theo cỡ CỤC BỘ lúc dựng, không chia cỡ thế giới mỗi khung: cả bé bị thu về cỡ 0 trong 1 khung là 0/0 → mọi xương nhận NaN
        /// (máy thật 25/12: "localPosition assign attempt ... NaN" ở đủ mọi xương), lại đỡ mấy trăm phép đọc cỡ thế giới mỗi khung.
        /// </summary>
        private static Vector3 ShrinkOf(Transform bone, Transform top)
        {
            Vector3 x = Vector3.right, y = Vector3.up, z = Vector3.forward;
            for (Transform t = bone; t != null && t != top; t = t.parent)
            {
                Quaternion q = t.localRotation;
                Vector3 s = t.localScale;
                x = q * Vector3.Scale(s, x);
                y = q * Vector3.Scale(s, y);
                z = q * Vector3.Scale(s, z);
            }
            return new Vector3(ModelPose.Shrink(x.magnitude), ModelPose.Shrink(y.magnitude), ModelPose.Shrink(z.magnitude));
        }

        private static bool _flatTold;
        private float _mendAt;

        /// <summary>Có vật cha nào đang thu bé về cỡ ~0 không: lúc đó không nhìn thấy bé, cũng không đổi được toạ độ thế giới ↔ bé, nên thôi đo chung quanh.</summary>
        private bool Flattened()
        {
            Vector3 k = transform.lossyScale;
            if (Mathf.Min(Mathf.Abs(k.x), Mathf.Min(Mathf.Abs(k.y), Mathf.Abs(k.z))) > 1e-3f) return false;   // NaN cũng rơi xuống dưới
            if (Debug.isDebugBuild && !_flatTold)   // bản DEV: ghi 1 lần ai làm việc đó (nút "Cả cảnh báo" trong bảng lỗi)
            {
                _flatTold = true;
                string who = "";
                for (Transform t = transform; t != null; t = t.parent) who += "/" + t.name + " " + t.localScale;
                Debug.LogWarning("[PawAI] Bé đang bị thu về cỡ 0: " + who);
            }
            return true;
        }

        private readonly FurSway _furSway = new FurSway();

        /// <summary>Lớp lông bay đang vẽ mấy lớp (bảng DEV); 0 = không có / đang tắt vì ở xa.</summary>
        public int FurLayers => _built?.Fur?.Shown ?? 0;

        /// <summary>Bé đứng ở sân khấu riêng có máy quay riêng (màn chọn mèo): số lớp lông + ánh mắt tính theo máy này. null = máy chính.</summary>
        public Camera ViewFrom { get; set; }

        private Camera MainCam()
        {
            if (ViewFrom != null) return _ownerCam = ViewFrom;
            if (_ownerCam == null || !_ownerCam.enabled) _ownerCam = Camera.main;   // đổi cảnh (vườn / đi dạo) thì lấy camera mới
            return _ownerCam;
        }

        // ------------------------------------------------------------------ chỗ đứng, gió, vật cứng quanh bé (24/12)

        private static readonly int WindId = Shader.PropertyToID("_PawAIWind");
        private static readonly Collider[] Near = new Collider[24];
        private readonly List<Solid> _solids = new List<Solid>();
        private float _solidTimer;
        private Vector3 _solidAt;

        /// <summary>Layer chỉ để bắt chạm (GardenBuilder.TapOnlyLayer): không phải vật cứng.</summary>
        private const int TapOnlyLayer = 30;

        /// <summary>Báo cho bộ chuyển động: bé đang ở đâu, quay hướng nào, gió thổi ra sao, quanh bé có vật cứng gì.</summary>
        private void Surroundings(float dt)
        {
            float scale = Mathf.Max(1e-4f, transform.lossyScale.y);   // cảnh thu nhỏ (bản đồ tháp...): tính theo cỡ của avatar
            Vector3 at = transform.position / scale, f = transform.forward;
            float yaw = f.x * f.x + f.z * f.z > 1e-6f ? Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg : transform.eulerAngles.y;
            _cm.Place(new System.Numerics.Vector3(at.x, at.y, at.z), yaw);

            Vector4 w = Shader.GetGlobalVector(WindId);   // cùng luồng gió với cây cỏ (GardenScenery, WalkSkyView, TowerStage đặt)
            float t = Time.time, gust = w.w * (1.6f + 0.9f * Mathf.Sin(t * 1.3f + at.x) + 0.6f * Mathf.Sin(t * 3.1f + at.z * 2f));
            _cm.Wind = new System.Numerics.Vector3(w.x * gust, 0f, w.z * gust);

            if (Mathf.Abs(scale - 1f) > 0.05f)
            {
                _cm.Solids = null;
                return;
            }
            _cm.Solids = _solids;
            _solidTimer -= dt;
            if (_solidTimer > 0f && (transform.position - _solidAt).sqrMagnitude < 0.03f) return;
            _solidTimer = 0.2f;
            _solidAt = transform.position;
            _solids.Clear();
            MotionSolids.Near(new System.Numerics.Vector3(at.x, at.y, at.z), 1.3f, _solids);
            int n = Physics.OverlapSphereNonAlloc(transform.position + Vector3.up * 0.3f, 1.2f, Near, ~(1 << TapOnlyLayer), QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                if (ToSolid(Near[i], out Solid s)) _solids.Add(s);
                Near[i] = null;
            }
        }

        /// <summary>Collider → khối cứng. Bỏ qua: chính bé, đồ chơi đang lăn (có Rigidbody động), mặt đất dạng lưới.</summary>
        private bool ToSolid(Collider c, out Solid s)
        {
            s = default;
            if (c == null || transform.IsChildOf(c.transform) || c.transform.IsChildOf(transform)) return false;
            if (c.attachedRigidbody != null && !c.attachedRigidbody.isKinematic) return false;
            if (c.GetComponentInParent<SpeciesAvatar>() != null) return false;
            Transform t = c.transform;
            Vector3 k = t.lossyScale;
            k = new Vector3(Mathf.Abs(k.x), Mathf.Abs(k.y), Mathf.Abs(k.z));
            switch (c)
            {
                case BoxCollider b:
                {
                    Vector3 h = Vector3.Scale(b.size, k) * 0.5f;
                    if (h.x > 4f || h.z > 4f) return false;   // nền sân, sàn lớn
                    s = Solid.Box(Num(t.TransformPoint(b.center)), Num(h), new System.Numerics.Quaternion(t.rotation.x, t.rotation.y, t.rotation.z, t.rotation.w));
                    return true;
                }
                case SphereCollider b:
                    s = Solid.Ball(Num(t.TransformPoint(b.center)), b.radius * Mathf.Max(k.x, Mathf.Max(k.y, k.z)));
                    return true;
                case CapsuleCollider b:
                {
                    if (b.direction != 1 || t.up.y < 0.9f)   // trụ nằm (thân gỗ ngã): lấy hộp bao theo trục của nó
                    {
                        float r = b.radius * Mathf.Max(k.x, k.z), half = b.height * 0.5f;
                        Vector3 h = b.direction == 0 ? new Vector3(half * k.x, r, r) : b.direction == 1 ? new Vector3(r, half * k.y, r) : new Vector3(r, r, half * k.z);
                        s = Solid.Box(Num(t.TransformPoint(b.center)), Num(h), new System.Numerics.Quaternion(t.rotation.x, t.rotation.y, t.rotation.z, t.rotation.w));
                        return true;
                    }
                    s = Solid.Post(Num(t.TransformPoint(b.center)), b.radius * Mathf.Max(k.x, k.z), b.height * 0.5f * k.y);
                    return true;
                }
                default:
                    return false;
            }
        }

        private static System.Numerics.Vector3 Num(Vector3 v) => new System.Numerics.Vector3(v.x, v.y, v.z);

        /// <summary>
        /// Ánh nhìn (26/12, Dat: "mắt vẫn hơi vô hồn"): 2 mắt cùng nhắm vào chỗ bé đang để ý, rảnh thì đưa mắt quanh vườn hay ngước nhìn bạn.
        /// Gọi sau khi xương đầu đã đặt.
        /// </summary>
        private void UpdateGaze(bool flat, float dt)
        {
            if (_built == null || _built.PaintedEyes.Count == 0 || _built.EyeHead == null || _built.EyeSpots == null || _built.EyeSpots.Length == 0) return;
            if (_gaze == null) _gaze = new EyeGaze((int)(DnaGenerator.Mix(_dna) & 0xFFFFFF));
            Vector3 eyes = Vector3.zero;
            foreach (Vector3 e in _built.EyeSpots) eyes += _built.EyeHead.TransformPoint(e) / _built.EyeSpots.Length;
            Quaternion q = _built.EyeHead.rotation * _built.EyeRest;
            _gaze.Head = System.Numerics.Quaternion.Normalize(new System.Numerics.Quaternion(q.x, q.y, q.z, q.w)) * _cm.FaceRest;
            _gaze.Target = _lookAt.HasValue && !flat ? Num(_lookAt.Value - eyes) : (System.Numerics.Vector3?)null;
            Camera cam = MainCam();
            Vector3 to = cam != null ? cam.transform.position - eyes : Vector3.zero;
            _gaze.Owner = cam != null && to.sqrMagnitude < 15f * 15f ? Num(to) : (System.Numerics.Vector3?)null;
            _gaze.Light = 1f - Mathf.Clamp01(Shader.GetGlobalFloat("_PawAINight"));
            float fight = Mathf.Max(_guard, _atkT >= 0f ? 1f : 0f);
            _gaze.Alert = Mathf.Max(fight, Mathf.Clamp01(_speed / 5f));
            _gaze.Happy = Mathf.Max(_petted, 0.5f * Mathf.Clamp01(_look.Bounce)) * (1f - fight);
            _gaze.Tired = Mathf.Clamp01(Mathf.Max(_look.Droop, _look.Sick)) * (1f - fight);
            _gaze.Step(dt);
            ModelLids.Look(_built, _gaze, _cm != null ? ModelPose.MouthOpen(_cm.Rig, _jawI) : 0f);
        }

        private EyeGaze _gaze;

        /// <summary>
        /// Con ngươi (mắt vẽ bằng shader): sáng thì thu lại, tối thì giãn, thấy thứ mới thì giãn một nhịp (<see cref="EyeGaze.Pupil"/>);
        /// được vuốt ve thì giãn tròn long lanh, thủ thế / ra đòn thì co thành khe.
        /// </summary>
        private void ApplyPupils()
        {
            if (_built == null || _built.PaintedEyes.Count == 0) return;
            float fight = Mathf.Max(_guard, _atkT >= 0f ? 1f : 0f), love = _petted * (1f - fight);
            _pupilK = Mathf.MoveTowards(_pupilK, 1f + 0.45f * love - 0.45f * fight, Time.deltaTime * 2.2f);
            float k = _pupilK * (_gaze != null ? _gaze.Pupil : 1f);
            if (Mathf.Abs(k - _pupilShown) < 0.004f) return;
            _pupilShown = k;
            Vector4 v = _built.EyeLook;
            v.x = Mathf.Clamp(v.x * k, 0.1f, 0.84f);
            foreach (Material m in _built.PaintedEyes)
                if (m != null) m.SetVector(EyeLookId, v);
        }

        private static readonly int EyeLookId = Shader.PropertyToID("_EyeLook");
        private float _pupilK = 1f, _pupilShown = 1f;

        /// <summary>
        /// Lông ướt (Phase 21.5): da liền (shader CreatureSkin có _Wet + _WetLine) ướt tới đúng mực nước theo độ cao thế giới;
        /// vật liệu khác (model dựng từ bản vẽ, URP Lit) thì ApplyTint sẫm màu đều theo phần thân bị ướt.
        /// </summary>
        private void ApplyWet()
        {
            float wet = Mathf.Clamp01(_look.Wet), rain = Mathf.Clamp01(_look.RainWet);
            if (wet < 0.002f && _appliedWet < 0.002f && rain < 0.002f && _appliedRain < 0.002f) return;
            float worldLine = transform.position.y + Mathf.Max(0f, _look.WetLine);
            for (int i = 0; i < _built.Tint.Count; i++)
            {
                Material m = _built.Tint[i];
                if (m == null || !m.HasProperty("_Wet")) continue;
                m.SetFloat("_Wet", wet);
                m.SetFloat("_WetLine", worldLine);
                if (m.HasProperty("_RainWet")) m.SetFloat("_RainWet", rain);
            }
            if (Mathf.Abs(wet - _appliedWet) > 0.02f || Mathf.Abs(rain - _appliedRain) > 0.02f
                || (wet < 0.002f && _appliedWet >= 0.002f) || (rain < 0.002f && _appliedRain >= 0.002f))
            {
                _appliedWet = wet;
                _appliedRain = rain;
                _appliedDirt = -1f;   // ApplyTint pha lại màu
            }
        }

        private float _appliedRain;

        private void ApplyLegs(float m, Locomotion loco, ref Pose p)
        {
            if (_legs.Length == 0) return;
            float s = Mathf.Sin(_phase);
            bool bird = _legs.Length == 2;
            float amp = loco == Locomotion.Lumber ? 22f : loco == Locomotion.Crawl ? 18f : bird ? 30f : 28f;
            float tuck = _hover > 0.02f ? Mathf.Clamp01(_hover / HoverHeight) : 0f;   // đang bay: co chân
            for (int i = 0; i < _legs.Length; i++)
            {
                bool front = !bird && i < 2;
                // đi chéo cặp (trước trái + sau phải); chim: 2 chân so le; thỏ: 2 chân sau cùng nhịp (đã cộng ở BackLeg)
                float sign = bird ? (i == 0 ? 1f : -1f) : (i == 0 || i == 3 ? 1f : -1f);
                float swing = loco == Locomotion.Hop || loco == Locomotion.Slither ? 0f : sign * s * amp * m;
                float extra = front ? p.FrontLeg : p.BackLeg;
                if (!front && i == 3) extra += p.Scratch;
                if (front) extra += (i == 0 ? 1f : -1f) * p.Dig + (i == 0 ? p.ClawL : p.ClawR);
                if (bird) extra += p.Talon;
                float pitch = swing + extra + (bird ? tuck * 55f : tuck * (front ? -35f : 35f));
                _legs[i].Set(pitch, 0f, 0f);
                J low = i < _lowers.Length ? _lowers[i] : null;
                if (low != null)
                {
                    float bend = Mathf.Abs(Mathf.Min(0f, swing)) * 0.6f + (bird ? tuck * 40f : 0f) + Mathf.Abs(extra) * 0.4f;
                    low.Set(front ? bend : -bend, 0f, 0f);
                }
            }
        }

        private void ApplyHeads(float time, ref Pose p)
        {
            for (int i = 0; i < _heads.Count; i++)
            {
                float own = _heads.Count > 1 ? Mathf.Sin(time * 1.3f + i * 2.1f) * 8f : 0f;   // nhiều đầu: mỗi đầu ngó 1 kiểu
                _heads[i].Set(p.HeadPitch + own * 0.4f, p.HeadYaw + own, p.HeadRoll);
                J neck = i < _necks.Count ? _necks[i] : null;
                if (neck != null)
                {
                    neck.Set(p.HeadPitch * 0.25f, p.HeadYaw * 0.3f + p.Sway, 0f);
                    neck.Move(new Vector3(0f, -p.Retract * 0.4f, p.NeckForward - p.Retract));
                }
                J jaw = i < _jaws.Count ? _jaws[i] : null;
                jaw?.Set(Mathf.Clamp(p.Jaw, 0f, 40f), 0f, 0f);
            }
        }

        private void ApplyEyes(float dt, bool sleep)
        {
            if (_eyes.Count == 0) return;
            if (_blinks == null) _blinks = new BlinkRhythm(new System.Random(_rnd.Next()));
            _blinks.Content = Mathf.Clamp01(_look.Bounce + _petted * 0.8f);
            _blinks.Sleepy = Mathf.Clamp01(Mathf.Max((1f - Mathf.Clamp01(_look.EyeOpen)) * 1.6f, _look.Sway));
            _blinks.AtOwner = LooksAtOwner() || _petted > 0.35f;
            _blinks.Paused = sleep || _sleepBlend > 0.5f;
            _blinks.Update(dt);
            float blink = _blinks.Shut;
            float open = sleep ? 0f : Mathf.Clamp01(_look.EyeOpen) * (1f - 0.75f * _petted) * (1f - blink);
            open = Mathf.Lerp(open, 0f, _sleepBlend);
            var s = new Vector3(1f, Mathf.Lerp(0.12f, 1f, open), 1f);
            foreach (J e in _eyes) e.T.localScale = s;
        }

        private void ApplyEars(float dt, float time, ref Pose p)
        {
            if (_ears.Count == 0) return;
            if (_earFlickT < 0f && (_earFlickTimer -= dt) <= 0f)
            {
                _earFlickT = 0f;
                _earFlickIndex = _rnd.Next(_ears.Count);
                _earFlickTimer = 3f + (float)_rnd.NextDouble() * 5f;
            }
            float flick = 0f;
            if (_earFlickT >= 0f)
            {
                _earFlickT += dt / 0.3f;
                flick = Mathf.Sin(Mathf.Clamp01(_earFlickT) * Mathf.PI * 2f) * 18f;
                if (_earFlickT >= 1f) _earFlickT = -1f;
            }
            float droop = Mathf.Clamp01(_look.Droop + p.EarBack * 0.6f + _sleepBlend * 0.5f);
            for (int i = 0; i < _ears.Count; i++)
            {
                float side = _earSide[i];
                float f = i == _earFlickIndex ? flick : 0f;
                _ears[i].Set(-droop * 25f + Mathf.Sin(time * 2f + i) * 2f, 0f, -side * (droop * 28f + f));
            }
        }

        private void ApplyTail(float time, float m, ref Pose p)
        {
            if (_tail.Count == 0) return;
            float happy = 1f - _look.Droop;
            float wagRate = 2.5f + 7f * _petted + p.TailWag * 6f;
            float amp = (6f + 14f * _petted + 6f * m + p.TailWag * 20f) * (0.4f + 0.6f * happy) * (1f - 0.8f * _sleepBlend);
            float lift = p.TailLift - _look.Droop * 18f - _sleepBlend * 10f;
            float swing = p.TailSwing;   // quất đuôi (đòn): cả đuôi vung ngang
            for (int i = 0; i < _tail.Count; i++)
            {
                int idx = _tailIndex[i];
                float wave = Mathf.Sin(time * wagRate - idx * 0.7f) * amp * (0.5f + idx * 0.25f);
                _tail[i].Set(lift * (idx == 0 ? 1f : 0.4f), wave + swing * (idx == 0 ? 0.6f : 0.25f), 0f);
            }
        }

        private void ApplyWings(float time, ref Pose p)
        {
            if (_wingL == null || _wingR == null) return;
            bool dragon = _bp.Plan == BodyPlan.Dragon;
            float spread = Mathf.Clamp01(p.Wing);
            float flap = p.Flap;
            if (dragon)   // cánh rồng lúc nghỉ đã giương: chỉ vỗ quanh tư thế nghỉ, ngủ thì khép xuống, thủ thì ôm ra trước
            {
                float fold = _sleepBlend * 35f;
                _wingL.Set(Quaternion.AngleAxis(p.WingFwd, Vector3.up) * Quaternion.AngleAxis(-flap + fold, Vector3.forward));
                _wingR.Set(Quaternion.AngleAxis(-p.WingFwd, Vector3.up) * Quaternion.AngleAxis(flap - fold, Vector3.forward));
                return;
            }
            // chim: nghỉ = khép dọc thân; xòe = xoay ngang ra 2 bên rồi vỗ lên xuống
            float yaw = 85f * spread + p.WingFwd;   // khép ra trước ngực (thủ / vỗ cánh tới trước)
            _wingL.Set(Quaternion.AngleAxis(-flap * spread, Vector3.forward) * Quaternion.AngleAxis(yaw, Vector3.up));
            _wingR.Set(Quaternion.AngleAxis(flap * spread, Vector3.forward) * Quaternion.AngleAxis(-yaw, Vector3.up));
            float tip = Mathf.Sin(time * 13f + 0.6f) * 12f * spread;
            _tipL?.Set(0f, 0f, -tip);
            _tipR?.Set(0f, 0f, tip);
        }

        /// <summary>Rắn: sóng chạy dọc đốt sống (trườn), cuộn mình khi nghỉ / ngủ.</summary>
        private void ApplySpine(float time, float m, ref Pose p)
        {
            if (_spine.Count == 0) return;
            float amp = 6f + 16f * m;
            for (int i = 0; i < _spine.Count; i++)
            {
                float wave = Mathf.Sin(_phase * 2f - i * 0.9f) * amp + Mathf.Sin(time * 0.8f + i) * 2f;
                _spine[i].Set(0f, wave + p.Curl, 0f);
            }
        }

        /// <summary>Lửa / sao / khói: phập phồng + xoay nhẹ (model ngoài có thể bỏ, game vẫn thêm hiệu ứng hạt ở Phase 19.5).</summary>
        private void ApplyFx(float time)
        {
            for (int i = 0; i < _built.Fx.Count; i++)
            {
                Transform t = _built.Fx[i];
                if (t == null) continue;
                float k = 1f + Mathf.Sin(time * 9f + i * 1.7f) * 0.08f;
                t.localScale = new Vector3(k, 1f + Mathf.Sin(time * 11f + i) * 0.12f, k);
            }
        }

        /// <summary>Bẩn: lông xỉn màu; ốm: lông nhợt (pha xám). Chỉ đổi khi thay đổi đủ nhiều.</summary>
        private void ApplyTint()
        {
            float dirt = Mathf.Clamp01(_look.Dirt), pale = Mathf.Clamp01(_look.Sick);
            if (Mathf.Abs(dirt - _appliedDirt) < 0.02f && Mathf.Abs(pale - _appliedPale) < 0.02f && Mathf.Abs(_stone - _appliedStone) < 0.02f
                && Mathf.Abs(_frost - _appliedFrost) < 0.02f) return;
            _appliedDirt = dirt;
            _appliedPale = pale;
            _appliedStone = _stone;
            _appliedFrost = _frost;
            var mud = new Color(0.45f, 0.36f, 0.27f);
            // ướt (Phase 21.5) cho vật liệu không có _Wet: sẫm đều theo phần thân dưới mực ướt
            float body = Mathf.Max(0.2f, HeadTop.y - transform.position.y);
            float wetDark = Mathf.Max(0f, _appliedWet) * Mathf.Clamp01(_look.WetLine / body) * 0.32f;
            float rainDark = Mathf.Max(0f, _appliedRain) * 0.26f;   // ướt mưa (vật liệu không có _RainWet): sẫm đều
            for (int i = 0; i < _built.Tint.Count; i++)
            {
                // shader có _Dirt (ModelSkin / CreatureSkin) tự vẽ bùn bám chân, bụng, vệt bắn; còn lại pha màu bùn đều
                bool dirtShader = _built.Tint[i].HasProperty("_Dirt");
                if (dirtShader) _built.Tint[i].SetFloat("_Dirt", dirt);
                Color c = dirtShader ? _built.TintBase[i] : Color.Lerp(_built.TintBase[i], mud, dirt * 0.45f);
                float g = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
                c = Color.Lerp(c, new Color(g, g, g), pale * 0.55f);
                c = Color.Lerp(c, new Color(0.6f, 0.58f, 0.56f), _stone * 0.85f);   // hóa đá: xám đá
                c = Color.Lerp(c, new Color(0.72f, 0.9f, 1f), _frost * 0.6f);       // đóng băng: xanh băng
                if (!_built.Tint[i].HasProperty("_Wet")) c = new Color(c.r * (1f - wetDark), c.g * (1f - wetDark), c.b * (1f - wetDark), c.a);
                if (!_built.Tint[i].HasProperty("_RainWet")) c = new Color(c.r * (1f - rainDark), c.g * (1f - rainDark), c.b * (1f - rainDark), c.a);
                MatColor.Set(_built.Tint[i], c);
            }
        }

        private float _appliedStone = -1f, _appliedFrost = -1f;

        /// <summary>Ăn theo kiểu ăn của loài.</summary>
        private void Eat(float t, ref Pose p)
        {
            float bell = Mathf.Sin(t * Mathf.PI);
            switch (_def.Eat)
            {
                case EatStyle.Peck:   // mổ lia lịa
                    p.HeadPitch += Mathf.Abs(Mathf.Sin(t * Mathf.PI * 7f)) * 45f * bell;
                    p.NeckForward += bell * 0.04f;
                    break;
                case EatStyle.Lap:   // liếm: gật nhanh, há nhẹ
                    p.HeadPitch += 30f * bell + Mathf.Sin(t * 60f) * 4f;
                    p.Jaw += Mathf.Abs(Mathf.Sin(t * 30f)) * 10f * bell;
                    break;
                case EatStyle.Nibble:   // gặm: cúi, hàm rung nhanh
                    p.HeadPitch += 25f * bell;
                    p.Jaw += Mathf.Abs(Mathf.Sin(t * 45f)) * 8f * bell;
                    break;
                case EatStyle.Gulp:   // nuốt chửng: vươn cổ, há to rồi nuốt
                    p.NeckForward += bell * 0.06f;
                    p.Jaw += (t < 0.5f ? Mathf.Sin(t * 2f * Mathf.PI) : 0f) * 38f;
                    p.HeadPitch += 15f * bell;
                    break;
                case EatStyle.Tear:   // xé: cúi rồi giật đầu lên
                    p.HeadPitch += (Mathf.Sin(t * Mathf.PI * 4f) * 25f + 20f) * bell;
                    p.Jaw += Mathf.Abs(Mathf.Sin(t * Mathf.PI * 4f)) * 22f * bell;
                    break;
                default:   // nhai
                    p.HeadPitch += Mathf.Abs(Mathf.Sin(t * Mathf.PI * 4f)) * 28f;
                    p.Jaw += Mathf.Abs(Mathf.Sin(t * Mathf.PI * 8f)) * 16f * bell;
                    break;
            }
        }

        /// <summary>Tập tính rảnh rỗi (t = 0..1 trong thời gian tập tính).</summary>
        private void Idle(IdleAct act, float t, ref Pose p)
        {
            float bell = Mathf.Sin(t * Mathf.PI), osc = Mathf.Sin(t * Mathf.PI * 8f);
            switch (act)
            {
                case IdleAct.Groom:   // liếm lông: quay đầu ra sau
                    p.HeadYaw += 55f * bell;
                    p.HeadPitch += 25f * bell + osc * 4f;
                    p.Jaw += Mathf.Abs(osc) * 8f * bell;
                    break;
                case IdleAct.Stretch:   // vươn vai: duỗi chân trước, hạ ngực
                    p.FrontLeg -= 45f * bell;
                    p.BodyPitch += 12f * bell;
                    p.Jaw += 12f * bell;
                    break;
                case IdleAct.TailFlick:
                case IdleAct.TailSweep:
                    p.TailWag += bell * (act == IdleAct.TailSweep ? 1.2f : 0.7f);
                    p.TailLift += 10f * bell;
                    break;
                case IdleAct.Sniff:   // hít hít mặt đất
                    p.HeadPitch += 30f * bell + osc * 3f;
                    p.NeckForward += 0.03f * bell;
                    break;
                case IdleAct.Scratch:   // gãi bằng chân sau
                    p.Scratch -= (40f + Mathf.Sin(t * 70f) * 18f) * bell;
                    p.HeadRoll += 15f * bell;
                    break;
                case IdleAct.Dig:   // đào đất bằng 2 chân trước
                    p.Dig += Mathf.Sin(t * 50f) * 30f * bell;
                    p.HeadPitch += 22f * bell;
                    break;
                case IdleAct.Howl:   // hú / gầm
                case IdleAct.Crow:   // gáy
                case IdleAct.SmokePuff:   // rồng phả khói
                    p.HeadPitch -= 38f * bell;
                    p.Jaw += 30f * bell;
                    if (act == IdleAct.Crow) p.Wing = Mathf.Max(p.Wing, 0.6f * bell);
                    break;
                case IdleAct.ThumpFoot:   // thỏ dậm chân
                    p.BackLeg -= Mathf.Max(0f, osc) * 30f * bell;
                    break;
                case IdleAct.EarTwitch:
                    p.EarBack += Mathf.Abs(osc) * bell;
                    break;
                case IdleAct.PeckGround:   // mổ đất
                    p.HeadPitch += Mathf.Abs(Mathf.Sin(t * Mathf.PI * 6f)) * 45f * bell;
                    break;
                case IdleAct.Preen:   // rỉa lông cánh
                    p.HeadYaw += 70f * bell;
                    p.HeadPitch += 20f * bell + osc * 5f;
                    p.Wing = Mathf.Max(p.Wing, 0.25f * bell);
                    break;
                case IdleAct.Sing:   // hót: nghiêng đầu, mỏ khép mở
                    p.HeadRoll += Mathf.Sin(t * Mathf.PI * 2f) * 15f;
                    p.Jaw += Mathf.Abs(Mathf.Sin(t * 26f)) * 14f * bell;
                    p.HeadPitch -= 10f * bell;
                    break;
                case IdleAct.ScanAround:   // ngó quanh
                case IdleAct.Pace:
                    p.HeadYaw += Mathf.Sin(t * Mathf.PI * 2f) * 55f;
                    break;
                case IdleAct.SpreadWings:   // xòe cánh khoe
                    p.Wing = Mathf.Max(p.Wing, bell);
                    p.Flap += Mathf.Sin(t * 20f) * 20f * bell;
                    break;
                case IdleAct.TongueFlick:   // rắn thè lưỡi
                    p.Jaw += Mathf.Max(0f, Mathf.Sin(t * Mathf.PI * 6f)) * 10f;
                    p.HeadPitch -= 8f * bell;
                    break;
                case IdleAct.CoilRest:   // cuộn mình nghỉ
                    p.Curl += 22f * bell;
                    break;
                case IdleAct.Sway:   // rắn đung đưa nửa thân trên
                    p.Sway += Mathf.Sin(t * Mathf.PI * 3f) * 14f;
                    break;
                case IdleAct.Retract:   // rùa rụt cổ
                    p.Retract += 0.12f * bell;
                    break;
                case IdleAct.Sunbathe:   // phơi nắng: nằm xuống, ngẩng mặt
                    p.Drop -= _legTop * 0.5f * bell;
                    p.HeadPitch -= 18f * bell;
                    p.FrontLeg -= 50f * bell;
                    p.BackLeg += 50f * bell;
                    break;
                case IdleAct.Sit:   // ngồi xuống
                    p.BackLeg += 65f * bell;
                    p.BodyPitch -= 22f * bell;
                    p.Drop -= _legTop * 0.25f * bell;
                    break;
                case IdleAct.RollOver:   // lăn ra đất
                    p.BodyRoll += 160f * bell;
                    p.Drop -= _legTop * 0.6f * bell;
                    break;
            }
        }

        /// <summary>Ngủ theo dáng thân: nằm co (thú 4 chân), rúc đầu (chim), cuộn tròn (rắn), rụt vào mai (rùa).</summary>
        private void SleepPose(float k, ref Pose p)
        {
            switch (_bp.Plan)
            {
                case BodyPlan.Serpent:
                    p.Curl += 26f * k;
                    p.HeadPitch += 30f * k;
                    p.NeckForward -= 0.05f * k;
                    break;
                case BodyPlan.Shelled:
                    p.Retract += 0.12f * k;
                    p.Drop -= _legTop * 0.6f * k;
                    p.FrontLeg -= 40f * k;
                    p.BackLeg += 40f * k;
                    break;
                case BodyPlan.Flyer:
                case BodyPlan.GroundBird:
                    p.HeadPitch += 30f * k;
                    p.HeadYaw += 35f * k;
                    p.NeckForward -= 0.04f * k;
                    p.Drop -= _legTop * 0.7f * k;
                    break;
                default:
                    p.Drop -= _legTop * 0.8f * k;
                    p.FrontLeg -= 70f * k;
                    p.BackLeg += 70f * k;
                    p.HeadPitch += 22f * k;
                    break;
            }
        }

        /// <summary>1 xương + tư thế nghỉ (vị trí / góc lúc dựng): hoạt cảnh = độ lệch so với tư thế nghỉ, xoay quanh trục của xương cha.</summary>
        private sealed class J
        {
            public readonly Transform T;
            private readonly Vector3 _pos;
            private readonly Quaternion _rot;

            public J(Transform t)
            {
                T = t;
                _pos = t.localPosition;
                _rot = t.localRotation;
            }

            public void Set(float pitch, float yaw, float roll) => T.localRotation = Quaternion.Euler(pitch, yaw, roll) * _rot;
            public void Set(Quaternion delta) => T.localRotation = delta * _rot;
            public void Move(Vector3 offset) => T.localPosition = _pos + offset;
        }
    }
}
