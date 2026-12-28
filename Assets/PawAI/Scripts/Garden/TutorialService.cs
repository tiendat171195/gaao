using System;
using System.Collections.Generic;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Garden
{
    /// <summary>
    /// Các bước hướng dẫn người mới. Phase 23 rút còn: nở trứng (hoặc lời chào khi học lại) → đặt tên → chạm đất → vuốt ve → cho ăn →
    /// tắm → gieo hạt → quà. Các bước cũ (ổ ngủ, Coin, quầy hàng, hòm thư, sổ tay, sân tập, ra ngoài) thành mẹo theo ngữ cảnh;
    /// giữ số cũ vì bước đang dở được lưu bằng số.
    /// </summary>
    public enum TutorialStep
    {
        Welcome = 0, Name = 1, Move = 2, Pet = 3, Feed = 4, Bathe = 5, Sleep = 6, Coins = 7, Shop = 8, Mail = 9, Book = 10,
        Farm = 11, Training = 12, Outside = 13, Finish = 14, Hatch = 15, Plant = 16,
    }

    /// <summary>Chỗ lớp hướng dẫn chỉ tay vào (View đổi ra tọa độ màn hình).</summary>
    public enum TutorialTarget { None, Pet, Ground, FoodTray, Pond, Bed, Shop, Mailbox, BookStand, Farm, Dummy, Signpost, HudPet, HudCoins, HudMail, Egg }

    /// <summary>Cử chỉ bàn tay minh họa: chạm, xoa qua lại, kéo từ chỗ này thả sang chỗ kia.</summary>
    public enum TutorialGesture { None, Tap, Rub, Drag, DoubleTap }

    /// <summary>Việc người chơi vừa làm (App / View / sự kiện chăm sóc báo vào).</summary>
    public enum TutorialSignal { Named, Moved, Petted, Fed, Bathed, ShopOpened, MailOpened, BookOpened, Hatched, Planted }

    /// <summary>
    /// 1 bước làm thử có 3 nhịp (27/12, Dat: "đang bị gấp quá, ví dụ cho ăn thì phải chờ ăn xong"): Ask = nhắc bạn làm; Watch = bạn làm rồi,
    /// chờ bé làm xong hẳn; Rest = bé vừa xong, nghỉ một nhịp cho bạn đọc rồi mới sang bước sau.
    /// </summary>
    public enum TutorialPhase { Ask, Watch, Rest }

    /// <summary>1 thẻ hướng dẫn: chữ, chỗ chỉ tay, cử chỉ minh họa, chờ việc gì (null = bấm nút).</summary>
    public sealed class TutorialCard
    {
        public TutorialStep Step;
        public string Title, Body, Button;
        public TutorialTarget Target, DragTo;
        public TutorialGesture Gesture;
        public TutorialSignal? WaitFor;

        /// <summary>Tối màn (bước giới thiệu) hay để sáng (bước làm thử: cần thấy rõ vườn để chạm / kéo).</summary>
        public bool Dim;
    }

    public sealed class TutorialConfig
    {
        /// <summary>Coin thưởng khi đi hết hướng dẫn (bỏ qua giữa chừng thì không có).</summary>
        public int RewardCoins = 60;

        /// <summary>Tên bé lúc mới cài game: bé còn tên này thì có bước đặt tên.</summary>
        public string DefaultPetName = "Kem";

        /// <summary>Bước làm thử: chờ bấy nhiêu giây mà chưa làm được (vd bé đang ốm không chịu tắm) thì hiện nút "Tiếp" để khỏi kẹt.</summary>
        public float ContinueAfterSeconds = 25f;

        /// <summary>Bé xong việc rồi thì đứng yên thêm bấy nhiêu giây (liếm mép, nhảy lên mừng) mới coi là xong hẳn.</summary>
        public float CalmSeconds = 0.8f;

        /// <summary>Chờ bé quá bấy nhiêu giây (bữa ăn dài nhất khoảng 50 giây) thì hiện nút "Tiếp": lỡ bé kẹt ở đâu bạn vẫn đi tiếp được.</summary>
        public float WatchMaxSeconds = 60f;

        /// <summary>Bé bỏ dở bữa: chờ bé quay lại ăn nốt, quá bấy nhiêu giây thì hiện nút "Tiếp".</summary>
        public float LeftoverSeconds = 12f;

        /// <summary>Cảnh mở đầu: chạm / xoa quả trứng bấy nhiêu lần thì trứng nứt, bé nở.</summary>
        public int HatchTaps = 3;
    }

    /// <summary>
    /// Kịch bản hướng dẫn người mới từng bước (C# thuần, Phase 18, rút gọn ở Phase 23 — Docs/PACING_PROPOSAL.md mục 4):
    /// nở trứng (người chơi mới; học lại thì là lời chào) → đặt tên → chạm đất → vuốt ve → cho ăn → tắm → gieo hạt → quà (Coin + 1 giờ lớn).
    /// Bước giới thiệu chờ bấm "Tiếp"; bước làm thử chờ đúng việc đó (người chơi làm thật trong vườn), rồi chờ bé làm xong hẳn và nghỉ một nhịp
    /// mới sang bước sau (<see cref="TutorialPhase"/>). Làm trước rồi thì tới bước đó tự qua. Lưu bước đang làm ở cài đặt của máy (tắt game giữa chừng, mở lại làm tiếp). Bỏ qua được (Hòm thư ▸ Xem lại hướng dẫn để học lại).
    /// Người chơi cũ (đã có mẹo từng hiện) không bị hướng dẫn lại. Xong thì các mẹo cùng nội dung coi như đã xem.
    /// </summary>
    public sealed class TutorialService : IDisposable
    {
        private static readonly TutorialStep[] All =
        {
            TutorialStep.Hatch, TutorialStep.Welcome, TutorialStep.Name, TutorialStep.Move, TutorialStep.Pet, TutorialStep.Feed,
            TutorialStep.Bathe, TutorialStep.Plant, TutorialStep.Finish,
        };

        /// <summary>
        /// Mẹo có cùng nội dung với hướng dẫn: xong hướng dẫn thì coi như đã xem (không nhắc lại). Ổ ngủ, quầy hàng, quà ngày, sổ tay,
        /// sân tập, thám hiểm, đi dạo, đấu trường không còn trong hướng dẫn: mẹo của chúng hiện đúng lúc (Phase 23).
        /// </summary>
        public static readonly TipId[] CoveredTips =
        {
            TipId.Move, TipId.Pet, TipId.Lead, TipId.Feed, TipId.Bathe, TipId.Farm,
        };

        private readonly SettingsService _settings;
        private readonly PetService _pets;
        private readonly TipService _tips;
        private readonly TutorialConfig _cfg;
        private readonly IDisposable _careSub, _plantSub, _orderSub;
        private int _eggTaps;
        private readonly HashSet<TutorialSignal> _early = new HashSet<TutorialSignal>();
        private readonly List<TutorialStep> _seq = new List<TutorialStep>();
        private bool _started;
        private float _waited, _watched, _shownFor, _calm, _leftFor;
        private bool _asleep, _wasBusy, _refused, _mealLeft;
        private string _text = "";

        public TutorialService(SettingsService settings, PetService pets, EventBus bus, TipService tips = null, TutorialConfig cfg = null)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _pets = pets ?? throw new ArgumentNullException(nameof(pets));
            if (bus == null) throw new ArgumentNullException(nameof(bus));
            _tips = tips;
            _cfg = cfg ?? new TutorialConfig();
            // người chơi cũ (đã từng thấy mẹo trước khi có hướng dẫn này): coi như đã học
            List<string> seen = _settings.Current.SeenTips;
            if (!_settings.TutorialDone && _settings.TutorialStep == 0 && seen != null && seen.Count > 0) _settings.SetTutorial(0, true);
            _plantSub = bus.Subscribe<CropPlanted>(e => Signal(TutorialSignal.Planted));
            _orderSub = bus.Subscribe<FarmOrdered>(e =>   // chọn hạt xong là qua nhịp chờ: bé chạy ra gieo rồi tưới
            {
                if (e.Job == FarmJob.Sow) Signal(TutorialSignal.Planted);
            });
            _careSub = bus.Subscribe<CareDone>(e =>
            {
                bool refused = e.Result != CareResult.Ok;
                if (refused && _pets.HasPet && _pets.Current.IsSleeping) return;   // bé đang ngủ: thẻ chỉ cách gọi bé dậy, chưa qua bước
                if (e.Kind == CareKind.Feed) Signal(TutorialSignal.Fed, refused);   // bé no mà lắc đầu cũng tính: bạn đã biết cách
                else if (e.Kind == CareKind.Bathe) Signal(TutorialSignal.Bathed, refused);
                else if (!refused && (e.Kind == CareKind.Wipe || e.Kind == CareKind.Pet && e.Reason == CareActionService.StrokeReason))
                    Signal(TutorialSignal.Petted);   // phải xoa thật; chạm 1 cái chưa phải vuốt ve
            });
            if (_tips != null) _tips.Acted += OnTipActed;
        }

        public TutorialConfig Config => _cfg;

        /// <summary>Đang hướng dẫn (đã bắt đầu, chưa xong / bỏ qua).</summary>
        public bool Active => _started && !_settings.TutorialDone;

        /// <summary>Đã xong / đã bỏ qua (không hướng dẫn nữa trừ khi Xem lại).</summary>
        public bool Done => _settings.TutorialDone;

        /// <summary>Bắt đầu được (chưa xong, đã có bé).</summary>
        public bool CanStart => !_settings.TutorialDone && _pets.HasPet;

        public TutorialStep Step { get; private set; }

        /// <summary>Thứ tự bước đang làm (1..Count) và tổng số bước.</summary>
        public int Index => Math.Max(0, _seq.IndexOf(Step)) + 1;
        public int Count => _seq.Count;

        public TutorialPhase Phase { get; private set; }

        /// <summary>Bé đang dở việc gì bạn nhờ (App nối vào PetController.Doing). null = không biết, coi như bé rảnh.</summary>
        public Func<PetDoing> PetNow { get; set; }

        private PetDoing Now => PetNow != null ? PetNow() : PetDoing.Free;

        private static bool Busy(PetDoing d) => d != PetDoing.Free && d != PetDoing.Asleep;

        /// <summary>Bé đang làm việc bạn vừa bảo: View cất bàn tay chỉ đường.</summary>
        public bool PetBusy => Busy(Now);

        private string PetName => _pets.HasPet ? _pets.Current.Name : "bé";

        /// <summary>Thẻ của bước đang làm, đúng nhịp đang ở.</summary>
        public TutorialCard Card
        {
            get
            {
                TutorialCard c = CardOf(Step, PetName, _settings.Current.TutorialRewarded ? 0 : _cfg.RewardCoins);
                if (Phase == TutorialPhase.Ask)
                {
                    if (!_asleep) return c;
                    c.Body = PetName + " ngủ mất rồi. Chạm 2 lần vào bé để gọi bé dậy, rồi mình làm tiếp nhé.";
                    c.Target = TutorialTarget.Pet;
                    c.Gesture = TutorialGesture.DoubleTap;
                    return c;
                }
                bool towel = _text == TowelText;   // chỉ lúc này bạn có việc để làm
                c.Body = _text;
                c.Dim = false;
                c.Target = towel ? TutorialTarget.Pet : TutorialTarget.None;
                c.Gesture = towel ? TutorialGesture.Rub : TutorialGesture.None;
                c.DragTo = TutorialTarget.None;
                return c;
            }
        }

        /// <summary>Bước làm thử chờ đủ lâu thì có nút "Tiếp" (không bị kẹt nếu chưa làm được, hoặc bé làm mãi không xong).</summary>
        public bool CanContinue =>
            Phase != TutorialPhase.Ask ? _watched >= _cfg.WatchMaxSeconds || _leftFor >= _cfg.LeftoverSeconds
                                       : CardOf(Step, "", 0).WaitFor == null || _waited >= _cfg.ContinueAfterSeconds;

        /// <summary>Đổi bước / xong (View vẽ lại).</summary>
        public event Action Changed;

        /// <summary>Hết hướng dẫn: số Coin thưởng (0 = bỏ qua giữa chừng). App cộng Coin + báo.</summary>
        public event Action<int> Completed;

        /// <summary>Bắt đầu (hoặc làm tiếp bước đã lưu). Không có bé / đã xong thì thôi.</summary>
        public void Start()
        {
            if (_started || !CanStart) return;
            _seq.Clear();
            var saved = (TutorialStep)Math.Max(0, Math.Min((int)TutorialStep.Plant, _settings.TutorialStep));
            bool named = _pets.Current.Name != _cfg.DefaultPetName;
            // nở trứng: chỉ người chơi mới (chưa nhận quà hướng dẫn, chưa có bia mộ, chưa qua bước nào); học lại thì là lời chào
            bool hatch = saved == TutorialStep.Hatch ||
                         (saved == TutorialStep.Welcome && !_settings.Current.TutorialRewarded && _pets.Memorials.Count == 0);
            foreach (TutorialStep s in All)
            {
                if (s == TutorialStep.Hatch && !hatch) continue;
                if (s == TutorialStep.Welcome && hatch) continue;
                if (s == TutorialStep.Name && named && saved != TutorialStep.Name) continue;
                _seq.Add(s);
            }
            Step = _seq.Contains(saved) ? saved : Resume(saved);
            _eggTaps = 0;
            _started = true;
            _early.Clear();
            Enter();
            Changed?.Invoke();
        }

        /// <summary>Bước nở trứng: còn bấy nhiêu lần chạm nữa thì trứng nở (0 = đã nở / không ở bước này).</summary>
        public int EggTapsLeft => Active && Step == TutorialStep.Hatch ? Math.Max(0, _cfg.HatchTaps - _eggTaps) : 0;

        /// <summary>Người chơi chạm / xoa quả trứng ở cảnh mở đầu. Trả true khi lần chạm này làm trứng nứt (View chạy cảnh nở rồi báo Hatched).</summary>
        public bool TapEgg()
        {
            if (EggTapsLeft <= 0) return false;
            _eggTaps++;
            return EggTapsLeft == 0;
        }

        /// <summary>Cho thời gian trôi lúc thẻ đang hiện: đếm giờ chờ, xem bé đã làm xong chưa.</summary>
        public void Update(float seconds)
        {
            if (!Active) return;
            float dt = Math.Max(0f, seconds);
            PetDoing now = Now;
            bool button = CanContinue, changed = false;
            if (Phase == TutorialPhase.Ask)
            {
                _waited += dt;
                bool asleep = now == PetDoing.Asleep && NeedsAwake(Step);
                changed = asleep != _asleep;
                _asleep = asleep;
            }
            else
            {
                _watched += dt;
                _shownFor += dt;
                bool busy = Busy(now);
                _calm = busy ? 0f : _calm + dt;
                _wasBusy |= busy;
                if (now == PetDoing.MealLeft) _mealLeft = true;
                else if (now == PetDoing.Eating) _mealLeft = false;
                _leftFor = now == PetDoing.MealLeft ? _leftFor + dt : 0f;
                bool read = _shownFor >= ReadTime.Of(_text), done = !busy && read && _calm >= _cfg.CalmSeconds;
                if (done)
                {
                    string rest = Phase == TutorialPhase.Watch && (_wasBusy || Step == TutorialStep.Plant) ? RestText(Step, PetName, _refused, _mealLeft) : null;
                    if (rest == null)
                    {
                        Advance();
                        return;
                    }
                    Phase = TutorialPhase.Rest;
                    Say(rest);
                    changed = true;
                }
                else if (busy && Phase == TutorialPhase.Watch)
                {
                    string want = WatchText(Step, PetName, now, _refused, _mealLeft);
                    if (want != _text && (read || want == TowelText))   // chờ khăn chỉ vài giây: nói ngay
                    {
                        Say(want);
                        changed = true;
                    }
                }
            }
            if (changed || button != CanContinue) Changed?.Invoke();   // đổi lời, hoặc vừa hiện nút "Tiếp"
        }

        private void Say(string text)
        {
            _text = text;
            _shownFor = 0f;
        }

        /// <summary>Vào đầu 1 bước.</summary>
        private void Enter()
        {
            Phase = TutorialPhase.Ask;
            _waited = _watched = _shownFor = _calm = _leftFor = 0f;
            _wasBusy = _refused = _mealLeft = false;
            _text = "";
            _asleep = Now == PetDoing.Asleep && NeedsAwake(Step);
        }

        /// <summary>
        /// Bạn vừa làm đúng việc: chờ bé làm xong. Lưu luôn bước sau: tắt game lúc bé đang ăn thì mở lại không bắt cho ăn lần nữa.
        /// </summary>
        private void Watch(bool refused)
        {
            Phase = TutorialPhase.Watch;
            _refused = refused;
            Say(WatchText(Step, PetName, Now, refused, false));
            _settings.SetTutorial((int)_seq[NextIndex()], false);
            Changed?.Invoke();
        }

        /// <summary>Bước này bé phải thức mới làm được (vuốt ve thì bé ngủ cũng được).</summary>
        private static bool NeedsAwake(TutorialStep s) => s == TutorialStep.Move || s == TutorialStep.Feed || s == TutorialStep.Bathe || s == TutorialStep.Plant;

        /// <summary>Bấm nút trên thẻ ("Tiếp" / "Bắt đầu" / "Nhận quà"). Bước làm thử chỉ qua được khi đã chờ đủ lâu.</summary>
        public void Next()
        {
            if (!Active || !CanContinue) return;
            Advance();
        }

        /// <summary>
        /// Người chơi vừa làm 1 việc. Đúng việc bước đang chờ thì chờ bé làm xong rồi mới qua bước; việc của bước sau thì nhớ lại (tới nơi tự qua).
        /// `refused` = bé lắc đầu không chịu (no rồi, đang ốm).
        /// </summary>
        public void Signal(TutorialSignal s, bool refused = false)
        {
            if (!Active) return;
            if (CardOf(Step, "", 0).WaitFor != s) _early.Add(s);
            else if (Phase == TutorialPhase.Ask) Watch(refused);
        }

        /// <summary>Bỏ qua cả hướng dẫn (không có quà). Hòm thư ▸ Xem lại hướng dẫn để học lại từ đầu.</summary>
        public void Skip()
        {
            if (!Active) return;
            Finish(0);
        }

        /// <summary>Hòm thư ▸ Xem lại hướng dẫn: học lại từ đầu (không có quà lần nữa nếu đã nhận).</summary>
        public void Restart()
        {
            _settings.SetTutorial(0, false);
            _started = false;
            _early.Clear();
            Start();
        }

        public void Dispose()
        {
            _careSub?.Dispose();
            _plantSub?.Dispose();
            _orderSub?.Dispose();
            if (_tips != null) _tips.Acted -= OnTipActed;
        }

        private void OnTipActed(TipId id)
        {
            if (id == TipId.Move) Signal(TutorialSignal.Moved);
        }

        /// <summary>Bước đã lưu không còn trong kịch bản (bản cũ 15 bước): làm tiếp ở bước còn lại gần nhất.</summary>
        private TutorialStep Resume(TutorialStep saved)
        {
            if (saved == TutorialStep.Hatch || saved == TutorialStep.Welcome) return _seq[0];
            int old = (int)saved;
            if (old >= (int)TutorialStep.Sleep && old <= (int)TutorialStep.Finish) return TutorialStep.Plant;   // đã qua 6 bước đầu của bản cũ
            return _seq[0];
        }

        private void Advance()
        {
            int i = NextIndex();
            if (i >= _seq.Count)
            {
                Finish(_settings.Current.TutorialRewarded ? 0 : _cfg.RewardCoins);
                return;
            }
            Step = _seq[i];
            Enter();
            _settings.SetTutorial((int)Step, false);
            Changed?.Invoke();
        }

        /// <summary>Bước sau (bỏ những bước bạn đã làm trước rồi). = Count nếu hết.</summary>
        private int NextIndex()
        {
            int i = _seq.IndexOf(Step) + 1;
            while (i < _seq.Count && CardOf(_seq[i], "", 0).WaitFor is TutorialSignal s && _early.Contains(s)) i++;
            return i;
        }

        private void Finish(int reward)
        {
            _settings.SetTutorial((int)TutorialStep.Finish, true);
            if (reward > 0) _settings.MarkTutorialRewarded();
            if (_tips != null)
                foreach (TipId t in CoveredTips) _tips.Done(t);   // hướng dẫn đã chỉ rồi: mẹo cùng nội dung khỏi nhắc lại
            Changed?.Invoke();
            Completed?.Invoke(reward);
        }

        private const string TowelText = "Bé ướt sũng, đang ngồi chờ bạn. Xoa qua xoa lại trên người bé để lau khô nhé.";

        /// <summary>Lời trong lúc chờ bé làm: bé đang làm gì, kèm 1 điều đáng nhớ.</summary>
        private static string WatchText(TutorialStep step, string pet, PetDoing now, bool refused, bool mealLeft)
        {
            switch (step)
            {
                case TutorialStep.Hatch: return "Bé nở rồi, chào bạn kìa! Mình đặt tên cho bé nhé.";
                case TutorialStep.Name: return "Từ giờ bé tên là " + pet + ". Gọi tên bé mỗi ngày nhé!";
                case TutorialStep.Move: return pet + " đang chạy tới chỗ bạn chạm.";
                case TutorialStep.Pet: return pet + " lim dim, gừ gừ, vui hẳn lên. Cứ xoa tiếp, xong thì nhấc tay.";
                case TutorialStep.Feed:
                    if (refused) return pet + " no rồi nên lắc đầu. Lúc nào đói bé sẽ hay ngó về phía khay, khi đó cho ăn nhé.";
                    if (mealLeft || now == PetDoing.MealLeft) return pet + " bỏ dở bữa rồi. Để bé rảnh một chút, bé tự quay lại ăn nốt.";
                    return pet + " đang ăn, mình chờ bé ăn xong nhé. Bé đói sẽ hay ngó về phía khay.";
                case TutorialStep.Bathe:
                    if (refused) return pet + " đang ốm nên không chịu xuống nước. Bé khỏi rồi mình tắm sau nhé.";
                    if (now == PetDoing.TowelWait || now == PetDoing.Petted) return TowelText;
                    if (now == PetDoing.Drying) return pet + " đang tự làm khô lông, chờ bé một chút nhé.";
                    return pet + " đang tắm, mình chờ bé lên bờ nhé. Bé lấm lem, có ruồi bay quanh là cần tắm rồi.";
                case TutorialStep.Plant: return pet + " ra gieo hạt, xong thì ngậm lá sen đi múc nước tưới. Luống nào có giọt nước là cây khát, chạm vào để bé đi tưới nhé.";
                default: return "";
            }
        }

        /// <summary>Lời lúc bé vừa xong (null = không cần, sang bước sau luôn).</summary>
        private static string RestText(TutorialStep step, string pet, bool refused, bool mealLeft)
        {
            if (refused) return null;
            switch (step)
            {
                case TutorialStep.Move: return pet + " tới rồi! Kéo 1 ngón trên mặt đất để nhìn chỗ khác trong vườn.";
                case TutorialStep.Pet: return pet + " thích lắm! Mỗi ngày nhớ vuốt ve bé nhé.";
                case TutorialStep.Feed: return mealLeft ? "Không sao, lúc nào đói bé lại ăn tiếp." : pet + " ăn xong rồi, no bụng!";
                case TutorialStep.Bathe: return "Sạch bong rồi! Chạm 2 lần vào chòi ngủ hay chòi ăn thì bé cũng ra đó.";
                case TutorialStep.Plant: return "Khoảng 1 ngày là dâu chín. Chạm luống để " + pet + " hái, bé thích ăn lắm, lại lớn nhanh hơn.";
                default: return null;
            }
        }

        /// <summary>Thẻ của 1 bước (chữ tiếng Việt, chỗ chỉ tay, cử chỉ minh họa).</summary>
        public static TutorialCard CardOf(TutorialStep step, string petName, int reward)
        {
            string pet = string.IsNullOrEmpty(petName) ? "bé" : petName;
            switch (step)
            {
                case TutorialStep.Hatch:
                    return new TutorialCard
                    {
                        Step = step, Title = "Chào mừng tới PawAI!", Body = "Bé mèo của bạn đang nằm trong quả trứng giữa ổ. Chạm vào trứng vài lần để giúp bé chui ra nhé!",
                        Target = TutorialTarget.Egg, Gesture = TutorialGesture.Tap, WaitFor = TutorialSignal.Hatched, Button = "Tiếp",
                    };
                case TutorialStep.Welcome:
                    return Info(step, "Chào mừng tới PawAI!",
                                "Đây là bé thú cưng của bạn. Bé không biết nói, nhưng sẽ cho bạn biết bé đói, bẩn, buồn ngủ hay đang vui " +
                                "qua dáng điệu và nét mặt. Mình cùng làm quen nhé!", TutorialTarget.Pet, "Bắt đầu");
                case TutorialStep.Name:
                    return new TutorialCard
                    {
                        Step = step, Title = "Đặt tên cho bé", Body = "Một cái tên thật xinh để gọi bé mỗi ngày.", Button = "Đặt tên",
                        Target = TutorialTarget.Pet, WaitFor = TutorialSignal.Named, Dim = true,
                    };
                case TutorialStep.Move:
                    return Try(step, "Đi lại trong vườn", "Chạm xuống bãi cỏ, " + pet + " sẽ chạy tới chỗ đó.",
                               TutorialTarget.Ground, TutorialGesture.Tap, TutorialSignal.Moved);
                case TutorialStep.Pet:
                    return Try(step, "Vuốt ve " + pet, "Xoa qua xoa lại trên người " + pet + ".",
                               TutorialTarget.Pet, TutorialGesture.Rub, TutorialSignal.Petted);
                case TutorialStep.Feed:
                    return Try(step, "Cho bé ăn", "Chạm khay đồ ăn trước nhà gỗ rồi chọn món, " + pet + " sẽ ra ăn.",
                               TutorialTarget.FoodTray, TutorialGesture.Tap, TutorialSignal.Fed);
                case TutorialStep.Bathe:
                    return Try(step, "Tắm cho bé", "Chạm 2 lần vào hồ nước, " + pet + " sẽ chạy ra hồ tắm.",
                               TutorialTarget.Pond, TutorialGesture.DoubleTap, TutorialSignal.Bathed);
                case TutorialStep.Sleep:
                    return Info(step, "Giờ đi ngủ", "Bé ngáp, mắt lờ đờ là buồn ngủ: bé tự nằm ngủ trên cỏ, dưới bóng cây hay trên ghế gỗ. Muốn bé vào chòi thì chạm 2 lần vào chòi ngủ. Ban đêm bé ngủ sớm hơn. " +
                                "Chạm vào bé đang ngủ là bé dậy chơi tiếp.", TutorialTarget.Bed, "Tiếp");
                case TutorialStep.Coins:
                    return Info(step, "Coin của bạn", "Coin có được từ quà mỗi ngày, kho báu, quà của bé, săn quái và các trận đấu. Chạm vào đây cũng mở được quầy hàng.",
                                TutorialTarget.HudCoins, "Tiếp");
                case TutorialStep.Shop:
                    return Try(step, "Quầy hàng", "Chạm vào quầy hàng để xem: đồ ăn cho bé, thuốc, vitamin, nước tăng lực, pháo hoa và đèn trời.",
                               TutorialTarget.Shop, TutorialGesture.Tap, TutorialSignal.ShopOpened);
                case TutorialStep.Mail:
                    return Try(step, Features.BattlePass ? "Battle pass" : "Hòm thư",
                               (Features.BattlePass ? "Nút chân mèo góc dưới ▸ Battle pass: làm nhiệm vụ kiếm điểm, lên mốc là có quà." : "Nút chân mèo góc dưới ▸ Hòm thư: tin của game.") +
                               " Chấm đỏ là có thứ chờ bạn.",
                               TutorialTarget.HudMail, TutorialGesture.Tap, TutorialSignal.MailOpened);
                case TutorialStep.Book:
                    return Try(step, "Sổ tay của " + pet, "Chạm tên bé để mở sổ tay: tình thân, món khoái, dạy bé làm trò, nhật ký và kỷ niệm.",
                               TutorialTarget.HudPet, TutorialGesture.Tap, TutorialSignal.BookOpened);
                case TutorialStep.Plant:
                    return Try(step, "Gieo hạt dâu", "Chạm luống đất trống rồi chọn hạt dâu, " + pet + " sẽ ra gieo.",
                               TutorialTarget.Farm, TutorialGesture.Tap, TutorialSignal.Planted);
                case TutorialStep.Farm:
                    return Info(step, "Vườn rau", "Chạm luống đất: bé sẽ ra gieo hạt, tưới nước, bắt sâu, chín thì hái. Quả hái được để trong giỏ cạnh khay ăn — " +
                                "bé thích lắm, còn nấu thành món ngon được.", TutorialTarget.Farm, "Tiếp");
                case TutorialStep.Training:
                    return Info(step, "Sân sau", "Chạm hình nộm để bé ra cào móng, khoe chiêu" + (Features.Pvp || Features.Tower ? ". Chạm cổng có 2 thanh kiếm để đấu 1vs1 hoặc leo tháp" : "") + ".",
                                TutorialTarget.Dummy, "Tiếp");
                case TutorialStep.Outside:
                    return Info(step, "Ra ngoài chơi", "Cổng vườn ở góc phải phía trước dẫn ra ngoài: đi dạo khám phá cùng bé, hoặc săn quái rừng. Hòm thư đứng ngay cạnh cổng.", TutorialTarget.Signpost, "Tiếp");   // Dat 16/12 bật lại PvP + Leo tháp
                default:
                    return Info(TutorialStep.Finish, "Bạn giỏi quá!", "Bạn đã biết cách chăm " + pet + " rồi. " +
                                (reward > 0 ? "Đây là quà chào mừng: +" + reward + " Coin và 1 giờ lớn cho bé. " : "") +
                                (Features.Walks ? "Mỗi lần chăm, chơi, đi dạo, " : "Mỗi lần chăm, chơi, ") + "bé lại lớn nhanh hơn một chút. Chăm bé thật tốt nhé!",
                                TutorialTarget.None, reward > 0 ? "Nhận quà" : "Xong");
            }
        }

        private static TutorialCard Info(TutorialStep step, string title, string body, TutorialTarget target, string button) =>
            new TutorialCard { Step = step, Title = title, Body = body, Target = target, Button = button, Dim = true };

        private static TutorialCard Try(TutorialStep step, string title, string body, TutorialTarget target, TutorialGesture gesture,
                                        TutorialSignal wait, TutorialTarget dragTo = TutorialTarget.None) =>
            new TutorialCard
            {
                Step = step, Title = title, Body = body, Target = target, Gesture = gesture, WaitFor = wait, DragTo = dragTo, Button = "Tiếp",
            };
    }
}
