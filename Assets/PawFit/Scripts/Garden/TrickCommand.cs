using System;
using System.Collections.Generic;
using PawFit.Pet;

namespace PawFit.Garden
{
    /// <summary>Kết quả sau mỗi mũi tên của lệnh trò.</summary>
    public enum CommandStep
    {
        /// <summary>Còn là đầu chuỗi của 1 trò đã thuộc: chờ mũi tên tiếp.</summary>
        Waiting = 0,

        /// <summary>Đúng hết chuỗi của 1 trò đã thuộc: bé làm trò.</summary>
        Match = 1,

        /// <summary>Đúng chuỗi của 1 trò bé chưa thuộc.</summary>
        NotLearned = 2,

        /// <summary>Không trò nào bắt đầu như vậy: bé ngơ ngác.</summary>
        Unknown = 3,
    }

    /// <summary>
    /// Bảo bé làm trò bằng vuốt ngay trong vườn (Phase 15.2, C# thuần): chạm giữ bé → bé chờ lệnh → vuốt chuỗi mũi tên của trò
    /// (cùng chuỗi như lúc dạy) ở đâu cũng được. Không trò nào là đầu chuỗi của trò khác nên khớp đủ chuỗi là làm luôn.
    /// </summary>
    public sealed class TrickCommand
    {
        private readonly List<TrickArrow> _arrows = new List<TrickArrow>();
        private readonly HashSet<TrickKind> _known;

        public TrickCommand(IEnumerable<TrickKind> known)
        {
            _known = new HashSet<TrickKind>(known ?? Array.Empty<TrickKind>());
        }

        public IReadOnlyList<TrickArrow> Arrows => _arrows;

        /// <summary>Trò vừa khớp (Match) hoặc trò chưa thuộc vừa khớp (NotLearned).</summary>
        public TrickKind? Matched { get; private set; }

        /// <summary>Thêm 1 mũi tên vừa vuốt.</summary>
        public CommandStep Feed(TrickArrow arrow)
        {
            _arrows.Add(arrow);
            bool prefix = false;
            foreach (TrickDef d in TrickBook.All)
            {
                if (!StartsWith(d.Arrows)) continue;
                bool known = _known.Contains(d.Kind);
                if (_arrows.Count == d.Arrows.Length)
                {
                    Matched = d.Kind;
                    return known ? CommandStep.Match : CommandStep.NotLearned;
                }
                if (known) prefix = true;
            }
            return prefix ? CommandStep.Waiting : CommandStep.Unknown;
        }

        /// <summary>"↑ →" (bong bóng trên đầu bé hiện mũi tên bạn vừa vuốt).</summary>
        public string Text()
        {
            var parts = new string[_arrows.Count];
            for (int i = 0; i < parts.Length; i++) parts[i] = TrickBook.ArrowText(_arrows[i]);
            return string.Join(" ", parts);
        }

        private bool StartsWith(TrickArrow[] seq)
        {
            if (seq == null || _arrows.Count > seq.Length) return false;
            for (int i = 0; i < _arrows.Count; i++)
                if (seq[i] != _arrows[i]) return false;
            return true;
        }
    }
}
