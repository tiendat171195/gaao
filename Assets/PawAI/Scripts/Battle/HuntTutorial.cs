using System.Collections.Generic;

namespace PawAI.Battle
{
    /// <summary>
    /// Hướng dẫn lần đầu vào Săn quái: vài bong bóng "Mẹo" ngắn hiện lần lượt, KHÔNG chặn màn hình — trận vẫn chạy.
    /// Mỗi bước xong khi bạn làm đúng việc đó (hoặc tự qua sau MaxSeconds để không kẹt). Bước nào không có nút (chưa mở chiêu hệ) thì bỏ.
    /// C# thuần để test; HuntScene gọi <see cref="Tick"/> mỗi frame + <see cref="OnEvent"/> cho mỗi sự kiện trận, rồi vẽ <see cref="Text"/>.
    /// </summary>
    public sealed class HuntTutorial
    {
        public enum Step { Move = 0, Release = 1, Dodge = 2, Pounce = 3, Skill = 4, Done = 5, Cut = 6, Escape = 7, Rope = 8, Seal = 9, Go = 10 }

        /// <summary>Mỗi bong bóng hiện ít nhất bấy nhiêu giây (đọc kịp) dù bạn đã làm xong.</summary>
        public const float MinSeconds = 1.6f;

        /// <summary>Quá bấy nhiêu giây mà chưa làm thì tự sang bước sau.</summary>
        public const float MaxSeconds = 9f;

        private readonly List<Step> _steps = new List<Step>();
        private readonly string _pounceName, _skillName;
        private int _index;
        private float _t;
        private bool _met;

        /// <param name="pounceName">Tên nút Vồ của loài (vd "Vồ").</param>
        /// <param name="skillName">Tên chiêu hệ; null = chưa mở chiêu hệ (Baby) → bỏ bước chiêu.</param>
        public HuntTutorial(string pounceName, string skillName)
        {
            _pounceName = string.IsNullOrEmpty(pounceName) ? "Vồ" : pounceName;
            _skillName = skillName;
            _steps.Add(Step.Move);
            _steps.Add(Step.Release);
            _steps.Add(Step.Dodge);
            _steps.Add(Step.Pounce);
            if (!string.IsNullOrEmpty(skillName)) _steps.Add(Step.Skill);
        }

        private HuntTutorial(string loopName)
        {
            _skillName = loopName;
            _steps.Add(Step.Go);
            _steps.Add(Step.Cut);
            _steps.Add(Step.Seal);
            _steps.Add(Step.Escape);
            _steps.Add(Step.Rope);
        }

        /// <summary>Các bước của kiểu "Vẽ đường săn" (G70, chạm để chạy G74). loopName = khoanh thì ra gì (vd "Xoáy cào").</summary>
        public static HuntTutorial ForPath(string loopName) => new HuntTutorial(loopName);

        public Step Current => _index < _steps.Count ? _steps[_index] : Step.Done;
        public bool Done => Current == Step.Done;

        /// <summary>Đổi bước kể từ lần đọc trước (HuntScene vẽ lại bong bóng). Đọc xong tự về false.</summary>
        public bool Changed { get; private set; } = true;

        public void AckChanged() => Changed = false;

        /// <summary>Câu của bước hiện tại (ngắn, 1 dòng); null khi xong.</summary>
        public string Text
        {
            get
            {
                switch (Current)
                {
                    case Step.Move: return "Giữ và kéo ngón tay để bé chạy";
                    case Step.Release: return "Thả tay ra: bé tự đánh con quái gần nhất";
                    case Step.Dodge: return "Vùng đỏ: vuốt nhanh để lướt né · lóe vàng: chạm để đỡ";
                    case Step.Pounce: return "Quái đang hở: chạm màn hoặc nút " + _pounceName + "!";
                    case Step.Skill: return _skillName + ": vẽ ấn ngay chỗ quái, vẽ đẹp càng mạnh";
                    case Step.Go: return "Chạm vào bãi: bé chạy tới đó. Chạm quái: bé tới cào";
                    case Step.Cut: return "Vẽ một đường xuyên qua đàn quái rồi nhấc tay!";
                    case Step.Seal: return "Quái đội hình trên đầu: vẽ đúng hình đó để phá ấn!";
                    case Step.Escape: return "Vùng đỏ dưới chân: vuốt nhanh để né, hoặc chạm chỗ khác";
                    case Step.Rope: return "Khoanh tròn quanh đàn: gom hết rồi " + _skillName + "!";
                    default: return null;
                }
            }
        }

        /// <summary>Bé đang chạy (kéo cần điều khiển) — xong bước Move.</summary>
        public void OnMoved()
        {
            if (Current == Step.Move) _met = true;
        }

        /// <summary>Sự kiện trận: đánh trúng quái / né / vồ / tung chiêu hệ làm xong bước tương ứng.</summary>
        public void OnEvent(HuntEventKind kind)
        {
            switch (Current)
            {
                case Step.Release:
                    if (kind == HuntEventKind.Bite || kind == HuntEventKind.Lunge || kind == HuntEventKind.Hit) _met = true;
                    break;
                case Step.Dodge:
                    if (kind == HuntEventKind.Dodged || kind == HuntEventKind.Roll || kind == HuntEventKind.PerfectDodge || kind == HuntEventKind.Parry) _met = true;
                    break;
                case Step.Pounce:
                    if (kind == HuntEventKind.Pounce || kind == HuntEventKind.Parry) _met = true;
                    break;
                case Step.Skill:
                    if (kind == HuntEventKind.Skill) _met = true;
                    break;
                case Step.Go:
                    if (kind == HuntEventKind.MoveTo) _met = true;
                    break;
                case Step.Cut:
                    if (kind == HuntEventKind.Sweep) _met = true;
                    break;
                case Step.Seal:
                    if (kind == HuntEventKind.SealBreak) _met = true;
                    break;
                case Step.Escape:
                    if (kind == HuntEventKind.PerfectDodge || kind == HuntEventKind.Dodged) _met = true;
                    break;
                case Step.Rope:
                    if (kind == HuntEventKind.Loop) _met = true;
                    break;
            }
        }

        public void Tick(float dt)
        {
            if (Done) return;
            _t += dt;
            if ((_met && _t >= MinSeconds) || _t >= MaxSeconds) Next();
        }

        /// <summary>Bỏ qua hết (vd hết trận giữa chừng).</summary>
        public void Skip()
        {
            if (Done) return;
            _index = _steps.Count;
            Changed = true;
        }

        private void Next()
        {
            _index++;
            _t = 0f;
            _met = false;
            Changed = true;
        }
    }
}
