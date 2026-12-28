using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Pet;
using PawAI.Pet.View;
using UnityEngine;
using UnityEngine.AI;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Bữa ăn từ từ (Dat 16/12): bạn đặt tô / đĩa / chén xuống đất (kéo từ khay, chọn món ở khay, giỏ quả, hộp món, túi bánh cối xay),
    /// bé chạy tới đứng trước đồ đựng và ăn từng miếng theo <see cref="MealPlan"/> (luật ở <see cref="MealRules"/>):
    /// hạt cúi ngoạm nhai rộp rộp (16/12 tối: bữa chậm hơn ~3 lần, tiếng nhai khớp nhịp hàm — xem MealCues), cá nghiêng đầu gặm còn xương, quả cắn từng miếng còn lõi, sữa liếm chụt chụt mặt sữa hạ dần.
    /// Háu ăn: nhanh, rúc mặt lắc đầu, vụn văng ra cỏ, liếm sạch đẩy tô xê dịch, mép dính sữa / vụn. Từ tốn: chậm, ngẩng nhai nhìn quanh,
    /// xong ngồi rửa mặt. Bạn gọi / dắt bé đi giữa bữa thì phần thừa nằm lại trong tô, lúc rảnh bé tự quay lại ăn nốt (1 phút thì dọn).
    /// </summary>
    public sealed partial class PetController
    {
        private enum MealPhase { None, Approach, Eating, Left }

        private const float LeftoverSeconds = 60f;
        private const int MaxResumes = 2;

        private MealPhase _mealPhase;
        private MealView _dish;
        private MealPlan _plan;
        private float _mealT, _approachLeft, _leftLeft, _leftFor;
        private int _stepIdx = -1, _resumes;
        private Vector3 _mealStand;
        private bool _mealCut;
        private readonly System.Random _mealRng = new System.Random();

        /// <summary>Luật bữa ăn + khát (GardenScene gắn lúc sinh bé). null = ăn kiểu cũ (vẫn chạy được).</summary>
        public MealService Meals { get; set; }

        /// <summary>Đang có bữa (đang tới tô hoặc đang ăn): không nhận đồ ăn mới.</summary>
        public bool InMeal => _mealPhase == MealPhase.Approach || _mealPhase == MealPhase.Eating;

        /// <summary>
        /// Bé đang dở việc gì bạn nhờ (hướng dẫn đầu game chờ bé xong hẳn): việc bộ não biết + bữa ăn (kể cả phần bỏ dở) + tay đang xoa + ngồi chờ khăn.
        /// </summary>
        public PetDoing Doing
        {
            get
            {
                if (_dead || _brain == null) return PetDoing.Free;
                if (_stroking) return PetDoing.Petted;
                if (_bath != null && _bath.WaitingForTowel) return PetDoing.TowelWait;
                if (InMeal) return PetDoing.Eating;
                PetDoing d = _brain.Doing;
                if (d != PetDoing.Free) return d;
                if (Habit?.Order != null) return PetDoing.Chore;   // đang làm việc vườn rau bạn nhờ
                if (_bathHeld) return PetDoing.Bathing;   // bị gọi giữa chừng: còn đang lội lên bờ
                return _mealPhase == MealPhase.Left ? PetDoing.MealLeft : PetDoing.Free;
            }
        }

        /// <summary>Đang ăn (bảng DEV): món + cách ăn + còn bao nhiêu.</summary>
        public string MealDebug => _plan == null || _mealPhase == MealPhase.None ? "—"
            : _plan.Food + " · " + _plan.Style + " · " + _mealPhase + " · " + (_dish != null ? Mathf.RoundToInt(_dish.Portion * 100f) + "%" : "?");

        /// <summary>
        /// Cho ăn 1 món trên khay chòi ăn, đặt đồ đựng ở `dishAt` (mặt đất). Đang ăn dở / no / ngủ thì không (lắc đầu).
        /// Bé ốm thì khay đưa cháo. true = bé sẽ tới ăn.
        /// </summary>
        public bool TryServe(FoodKind kind, Vector3 dishAt)
        {
            if (_dead || _avatar == null) return false;
            if (InMeal)
            {
                GardenUi.Toast("Bé đang ăn dở, chờ bé ăn xong nhé", 2f);
                return false;
            }
            NoteMeal();
            FoodKind served = kind;
            CareResult r = Meals != null ? Meals.FeedTray(kind, out served) : _care.Feed();
            if (r != CareResult.Ok)
            {
                PetVoicePlayer.Play(VoiceMood.Refuse, 0.45f);   // lắc đầu "hông ăn đâu"
                return false;
            }
            ServeMeal(served, dishAt, null, false);
            return true;
        }

        /// <summary>
        /// Đặt 1 bữa đã tính luật xong (quả vườn, món nấu, bánh cối xay...) xuống `dishAt`: bé tới ăn từ từ.
        /// `record` = ghi bữa + khát vào MealService (TryServe đã ghi rồi thì false). `fruit` = ô model của quả (quả vườn).
        /// </summary>
        public void ServeMeal(FoodKind kind, Vector3 dishAt, Color? tint = null, bool record = true, string fruit = null)
        {
            if (_dead || _avatar == null) return;
            if (record) Meals?.Ate(kind);
            if (_mealPhase != MealPhase.None) EndMeal(0f);   // còn tô cũ (bỏ dở): dọn
            if (record) NoteMeal();
            bool tray = OnTray(dishAt);
            _dish = MealView.Create(transform.parent, kind, tray ? dishAt : Ground(dishAt), tint, fruit);
            if (tray) _dish.PlaceInTray(transform.position);
            _plan = Meals != null ? Meals.PlanFor(kind, _mealRng) : MealRules.Plan(FoodBook.Of(kind), EatManner.Steady, _mealRng, new MealConfig());
            _mealT = 0f;
            _stepIdx = -1;
            _resumes = 0;
            _mealCut = false;
            Sfx.Play(SoundId.Place, 0.45f);   // cạch: đặt tô xuống
            Approach();
        }

        /// <summary>Tính chỗ đứng trước đồ đựng (mõm vừa chạm món) rồi bảo bé chạy tới.</summary>
        private void Approach()
        {
            Vector3 dish = _dish.transform.position;
            Vector3 from = transform.position - dish;
            from.y = 0f;
            if (from.sqrMagnitude < 1e-4f) from = -transform.forward;
            Vector3 mouth = _avatar.MouthPosition - transform.position;
            mouth.y = 0f;
            float reach = Mathf.Clamp(mouth.magnitude + 0.04f, 0.25f, 0.85f);
            _mealStand = dish + from.normalized * (reach + _dish.Radius * 0.35f);
            if (NavMesh.SamplePosition(_mealStand, out NavMeshHit hit, 1f, NavMesh.AllAreas)) _mealStand = hit.position;
            _mealPhase = MealPhase.Approach;
            _approachLeft = 9f;
            _admirePoint = _dish.Mouth;
            _admireT = 1f;
            if (GroundDistance(_mealStand) < 0.2f || !MoveTo(_mealStand)) BeginEating();
        }

        private void BeginEating()
        {
            if (_plan == null || _dish == null)
            {
                _mealPhase = MealPhase.None;
                return;
            }
            _mealPhase = MealPhase.Eating;
            _stepIdx = -1;
            _brain.OnFed(_plan.TotalSeconds - _mealT + 0.35f);
        }

        /// <summary>Mỗi frame (sau bộ não): đi tới tô, ăn từng nhịp, bị gọi đi thì để phần thừa, rảnh thì quay lại ăn nốt.</summary>
        private void UpdateMeal(float dt)
        {
            if (_mealPhase == MealPhase.None) return;
            if (_dish == null)
            {
                _mealPhase = MealPhase.None;
                return;
            }
            switch (_mealPhase)
            {
                case MealPhase.Approach:
                {
                    _approachLeft -= dt;
                    _admirePoint = _dish.Mouth;
                    _admireT = Mathf.Max(_admireT, 0.2f);
                    float d = GroundDistance(_mealStand);
                    if (d < 0.25f) BeginEating();
                    else if (!IsGoingTo(_mealStand, 0.3f) || _approachLeft <= 0f)
                    {
                        if (d < 0.8f && _brain.Activity != PetActivity.Led && _brain.Activity != PetActivity.Sleeping) BeginEating();   // gần đủ: ăn luôn
                        else Leave();   // bạn bảo bé đi chỗ khác
                    }
                    break;
                }
                case MealPhase.Eating:
                {
                    if (_brain.Activity != PetActivity.Eating)
                    {
                        if (_mealT >= _plan.TotalSeconds - 0.5f) FinishMeal();
                        else Leave();   // bị gọi / dắt / bế đi giữa bữa
                        break;
                    }
                    _mealT += dt;
                    FaceTowards(_dish.transform.position);
                    _admirePoint = _dish.Mouth;
                    _admireT = Mathf.Max(_admireT, 0.2f);
                    int idx = _plan.StepAt(_mealT);
                    if (idx < 0)
                    {
                        FinishMeal();
                        break;
                    }
                    if (idx != _stepIdx)
                    {
                        _stepIdx = idx;
                        PlayMealStep(_plan.Steps[idx]);
                    }
                    UpdateChewCycle(_plan.Steps[idx]);
                    _dish.SetPortion(_plan.PortionAt(_mealT));
                    break;
                }
                case MealPhase.Left:
                {
                    _leftLeft -= dt;
                    _leftFor += dt;
                    if (_leftLeft <= 0f)
                    {
                        EndMeal(0f);
                        break;
                    }
                    if (_leftFor > 4f && _resumes < MaxResumes && IsFree && !_brain.IsMoving)   // rảnh rồi: quay lại ăn nốt
                    {
                        _resumes++;
                        Approach();
                    }
                    break;
                }
            }
        }

        private void Leave()
        {
            _mealPhase = MealPhase.Left;
            _mealCut = true;
            _leftLeft = LeftoverSeconds;
            _leftFor = 0f;
        }

        private bool MealPoses => _avatar is SpeciesAvatar sa && sa.Motion is QuadMotion;

        private void PlayMealStep(MealStep s)
        {
            bool gobble = _plan.Style == EatManner.Gobble;
            PetEmote e = s.Emote;
            _cues = null;
            switch (s.Kind)
            {
                case MealStepKind.Bite:
                    StartChewCycle(e, s.Seconds);
                    _dish.Touch(gobble);
                    if (s.Spill > 0) _dish.Spill(s.Spill, _avatar.MouthPosition, gobble);
                    break;
                case MealStepKind.Pause:   // ngẩng lên nuốt, liếm mép, ngó quanh (từ tốn)
                    PlayMealPose(e);
                    if (_plan.Style == EatManner.Dainty)
                    {
                        _admirePoint = _cam != null ? _cam.transform.position : transform.position + transform.forward;
                        _admireT = s.Seconds * 0.8f;
                    }
                    Sfx.PlayVaried(SoundId.Swallow, 0.22f, 0.08f);
                    break;
                case MealStepKind.Finish:
                    if (gobble)   // liếm sạch tô, đẩy tô xê dịch
                    {
                        _dish.Nudge(0.12f);
                        StartChewCycle(e, s.Seconds);
                    }
                    else
                    {
                        PlayMealPose(e);
                        if (e == PetEmote.WashFace) PetVoicePlayer.Play(VoiceMood.Content, 0.25f, 0.08f);
                        else Sfx.PlayVaried(SoundId.Swallow, 0.24f, 0.08f);
                    }
                    break;
            }
        }

        private void PlayMealPose(PetEmote e, float seconds = 0f)
        {
            if (MealPoses) _avatar.PlayEmote(e, seconds);
            else if (PetEmotes.IsMeal(e) && e != PetEmote.WashFace) _avatar.PlayEat();   // thân chưa có dáng ăn riêng: cúi ăn kiểu cũ
            else _avatar.PlayEmote(e == PetEmote.WashFace ? PetEmote.Content : e);
        }

        // ---- 16/12 tối (Dat: "ăn nhanh quá", "âm thanh ăn không ăn nhập"): 1 miếng = 1..vài lượt cử chỉ ăn liền nhau,
        //      tiếng nhai phát đúng lúc hàm khép trong từng lượt (MealCues), không còn 1 đoạn tiếng dài lệch nhịp mỗi miếng

        // ---- 17/12 (Dat: "giảm tốc độ ăn của bé lại (hình ảnh) chứ không phải tăng số giây"): thời lượng bữa giữ nguyên,
        //      mỗi miếng giờ là đúng 1 lượt cử chỉ kéo dãn bằng cả miếng (MealCues.CycleSeconds), hàm nhai thưa hơn (QuadMotion),
        //      không còn cúi-ngẩng 2 lượt ngắn dồn dập trong 1 miếng

        private MealCue[] _cues;
        private int _cueIdx;
        private float _cycleStart;
        private float _cycleLen;

        private void StartChewCycle(PetEmote e, float stepSeconds)
        {
            _cycleStart = _mealT;
            _cycleLen = MealCues.CycleSeconds(e, stepSeconds);
            _cueIdx = 0;
            _cues = MealCues.For(_plan.Food, e);
            PlayMealPose(e, _cycleLen);
        }

        /// <summary>Mỗi frame lúc ăn: phát tiếng nhai đúng lúc hàm khép trong lượt (lượt dài bằng cả miếng).</summary>
        private void UpdateChewCycle(MealStep s)
        {
            if (_cues == null) return;
            float el = _mealT - _cycleStart;
            float v = _plan.Style == EatManner.Gobble ? 0.42f : _plan.Style == EatManner.Dainty ? 0.24f : 0.32f;
            while (_cueIdx < _cues.Length && el >= _cues[_cueIdx].At * _cycleLen)
            {
                MealCue c = _cues[_cueIdx++];
                Sfx.PlayVaried(c.Sound, v * c.Gain, 0.09f);
            }
            if (el >= _cycleLen) _cues = null;   // hết lượt: chờ miếng sau
        }

        /// <summary>Ăn hết bữa: tô nằm lại vài giây rồi lặn; ăn vội thì mép dính sữa / vụn 1 lúc. Ngồi no nê / liếm mép do OnNeedActivityChanged lo.</summary>
        private void FinishMeal()
        {
            _dish?.SetPortion(0f);
            if (_plan != null && _plan.MessyFace && _avatar != null) MessyMouth.Stick(_avatar, _dish != null ? _dish.CrumbColor : Color.white, _plan.Food == FoodKind.Milk || _plan.Food == FoodKind.Porridge);
            EndMeal(_plan != null && _plan.Style == EatManner.Gobble ? 2.5f : 4f);
        }

        private void EndMeal(float fadeDelay)
        {
            if (_dish != null) _dish.Finish(fadeDelay);
            _dish = null;
            _mealPhase = MealPhase.None;
        }

        /// <summary>Bé vừa thôi ăn vì bị gọi đi giữa bữa (không ngồi no nê / liếm mép, cũng không giành lại lệnh của bạn).</summary>
        private bool MealCutShort => _mealCut && _mealPhase == MealPhase.Left;

        /// <summary>Món bày vào khay trước nhà gỗ (không thả xuống đất).</summary>
        private static bool OnTray(Vector3 p) =>
            GardenBuilder.TrayFloor is Vector3 t && new Vector2(p.x - t.x, p.z - t.z).sqrMagnitude < 0.09f;

        /// <summary>Mặt đất dưới điểm này (NavMesh; không có thì giữ độ cao bé đang đứng).</summary>
        private Vector3 Ground(Vector3 p)
        {
            if (NavMesh.SamplePosition(p, out NavMeshHit hit, 2f, NavMesh.AllAreas)) return hit.position;
            p.y = transform.position.y;
            return p;
        }

        private void OnDisable()
        {
            if (_dish != null) _dish.Finish(0f);
            _dish = null;
            _mealPhase = MealPhase.None;
        }
    }

    /// <summary>Ăn vội xong: mép dính ria sữa / vụn bánh vài giây (bám theo đầu bé) rồi tan.</summary>
    public sealed class MessyMouth : MonoBehaviour
    {
        private IPetAvatar _avatar;
        private float _t;
        private const float Seconds = 7f;

        public static void Stick(IPetAvatar avatar, Color color, bool milk)
        {
            Transform head = avatar.HeadAnchor;
            if (head == null) return;
            var root = new GameObject("MessyMouth").transform;
            root.SetParent(head, true);
            root.position = avatar.MouthPosition;
            float r = Mathf.Max(0.04f, avatar.HeadRadius * 0.28f);
            if (milk)
            {
                Prim.Make(PrimitiveType.Sphere, root, new Vector3(-r * 0.6f, 0f, 0f), new Vector3(r * 1.3f, r * 0.45f, r * 0.8f), Color.white, smoothness: 0.8f);
                Prim.Make(PrimitiveType.Sphere, root, new Vector3(r * 0.6f, 0f, 0f), new Vector3(r * 1.3f, r * 0.45f, r * 0.8f), Color.white, smoothness: 0.8f);
                Prim.Make(PrimitiveType.Sphere, root, new Vector3(r * 0.3f, -r * 0.5f, 0f), Vector3.one * r * 0.35f, Color.white, smoothness: 0.9f);   // giọt sữa
            }
            else
                for (int i = 0; i < 4; i++)
                    Prim.Make(PrimitiveType.Cube, root, new Vector3((i - 1.5f) * r * 0.5f, (i % 2) * r * 0.25f, 0f), Vector3.one * r * 0.3f, color,
                              rotation: Quaternion.Euler(i * 30f, i * 50f, 0f));
            root.gameObject.AddComponent<MessyMouth>()._avatar = avatar;
        }

        private void Update()
        {
            _t += Time.deltaTime;
            if (_t > Seconds - 1f) transform.localScale = Vector3.one * Mathf.Clamp01(Seconds - _t);
            if (_t >= Seconds || _avatar == null) Destroy(gameObject);
        }
    }
}
