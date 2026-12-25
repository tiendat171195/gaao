using System.Collections.Generic;

namespace PawAI.Battle
{
    /// <summary>
    /// Hướng dẫn lần đầu vào Săn quái: vài bong bóng "Mẹo" ngắn hiện lần lượt, KHÔNG chặn màn hình, trận vẫn chạy.
    /// Mỗi bước xong khi bạn làm đúng việc đó (hoặc tự qua sau MaxSeconds để không kẹt).
    /// C# thuần để test; HuntScene gọi <see cref="Tick"/> mỗi frame + <see cref="OnEvent"/> cho mỗi sự kiện trận, rồi vẽ <see cref="Text"/>.
    /// </summary>
    public sealed class HuntTutorial
    {
        public enum Step { Go = 0, Cut = 1, Seal = 2, Escape = 3, Rope = 4, Done = 5 }

        /// <summary>Mỗi bong bóng hiện ít nhất bấy nhiêu giây (đọc kịp) dù bạn đã làm xong.</summary>
        public const float MinSeconds = 1.6f;

        /// <summary>Quá bấy nhiêu giây mà chưa làm thì tự sang bước sau.</summary>
        public const float MaxSeconds = 9f;

        private static readonly Step[] Steps = { Step.Go, Step.Cut, Step.Seal, Step.Escape, Step.Rope };
        private readonly string _loopName;
        private int _index;
        private float _t;
        private bool _met;

        /// <param name="loopName">Khoanh đàn thì ra gì (vd "xoáy cào", tên chiêu hệ).</param>
        public HuntTutorial(string loopName)
        {
            _loopName = string.IsNullOrEmpty(loopName) ? "xoáy cào" : loopName;
        }

        public Step Current => _index < Steps.Length ? Steps[_index] : Step.Done;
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
                    case Step.Go: return "Chạm vào bãi: bé chạy tới đó. Chạm quái: bé tới cào";
                    case Step.Cut: return "Vẽ một đường xuyên qua đàn quái rồi nhấc tay!";
                    case Step.Seal: return "Quái đội hình trên đầu: vẽ đúng hình đó để phá ấn!";
                    case Step.Escape: return "Vùng đỏ dưới chân: vuốt nhanh để né, hoặc chạm chỗ khác";
                    case Step.Rope: return "Khoanh tròn quanh đàn: gom hết rồi " + _loopName + "!";
                    default: return null;
                }
            }
        }

        /// <summary>Sự kiện trận làm xong bước tương ứng.</summary>
        public void OnEvent(HuntEventKind kind)
        {
            switch (Current)
            {
                case Step.Go: _met |= kind == HuntEventKind.MoveTo; break;
                case Step.Cut: _met |= kind == HuntEventKind.Sweep; break;
                case Step.Seal: _met |= kind == HuntEventKind.SealBreak; break;
                case Step.Escape: _met |= kind == HuntEventKind.PerfectDodge || kind == HuntEventKind.Dodged; break;
                case Step.Rope: _met |= kind == HuntEventKind.Loop; break;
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
            _index = Steps.Length;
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
