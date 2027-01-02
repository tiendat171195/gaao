using System;
using System.Collections.Generic;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Online
{
    /// <summary>
    /// G116 · Cổng vườn với hàng xóm của game: cổng nhà mình mở thì thỉnh thoảng có hàng xóm là bạn dắt bé ghé chơi; đóng thì lâu lâu mới có người xin qua, mỗi ngày vài lần thôi
    /// cho hộp thư khỏi đầy. Nhà họ cũng có lúc đóng cổng, mình cũng phải xin. Luật 15 phút như bạn thật (<see cref="VisitRules"/>).
    /// </summary>
    public sealed partial class LocalFriends
    {
        /// <summary>1 ngày hàng xóm tự ghé chơi / xin qua nhiều nhất bấy nhiêu lần, cách nhau ít nhất bấy nhiêu phút.</summary>
        public const int VisitsPerDay = 8, KnocksPerDay = 2, VisitGapMinutes = 6, KnockGapMinutes = 25;

        private float _gateRan;

        /// <summary>Cổng vườn nhà mình.</summary>
        public bool GateOpen => !_data.GateClosed;

        /// <summary>Đổi lúc chưa nối được máy chủ: nối được thì gửi lên.</summary>
        internal bool GateUnsent
        {
            get => _data.GateUnsent;
            set
            {
                if (_data.GateUnsent == value) return;
                _data.GateUnsent = value;
                Save();
            }
        }

        /// <summary>Máy chủ nói cổng đang đóng / mở (đổi từ máy khác của mình).</summary>
        internal void TakeGate(bool open)
        {
            if (GateOpen != open) Turn(open);
        }

        private void Turn(bool open)
        {
            _data.GateClosed = !open;
            _data.VisitMs = Now;
            foreach (LocalFriendRow r in _data.Rows) r.KnockState = 0;   // mở: ai cũng vào được; đóng: lời cho qua cũ thôi không còn
            Save();
        }

        public void SetGate(bool open, Action<FriendsReply, string> done)
        {
            if (GateOpen != open) Turn(open);
            done(Reply(0), null);
        }

        private bool Alive(long askedMs, long answeredMs) => askedMs > 0 && Now < VisitRules.EndsMs(askedMs, answeredMs) && Now >= askedMs - 60000L;

        public void Knock(string id, Action<FriendsReply, string> done)
        {
            LocalFriendRow r = Row(id, Friend);
            if (r == null)
            {
                done(null, "Không còn là bạn nữa");
                return;
            }
            bool live = Alive(r.AskedMs, r.AnsweredMs) && (r.AskState == (int)VisitAskState.Waiting || r.AskState == (int)VisitAskState.Yes);
            if (r.AskState == (int)VisitAskState.No && Now < r.AnsweredMs + VisitRules.AgainMinutes * 60000L)
            {
                done(null, "Vừa xin rồi, lát nữa hãy xin lại nhé");
                return;
            }
            if (!live && !Town.GateOpen(r.Identity, _time.UtcNow))
            {
                if (_data.Rows.FindAll(x => x.AskState == (int)VisitAskState.Waiting && Alive(x.AskedMs, 0L)).Count >= VisitRules.MaxSent)
                {
                    done(null, "Bạn đang chờ nhiều nhà trả lời quá, đợi một chút nhé");
                    return;
                }
                r.AskState = (int)VisitAskState.Waiting;
                r.AskedMs = Now;
                r.AnsweredMs = 0;
                r.ReplyMs = Now + (long)(1000.0 * (Town.At(r.Identity, _time.UtcNow).Online ? 6.0 + 35.0 * _rng.NextDouble() : Away(r.Identity, 240.0)));
                Save();
            }
            done(Reply(0), null);
        }

        public void CancelKnock(string id, Action<FriendsReply, string> done)
        {
            LocalFriendRow r = Row(id, Friend);
            if (r != null && r.AskState != 0)
            {
                r.AskState = 0;
                Save();
            }
            done(Reply(0), null);
        }

        public void AnswerKnock(string id, bool yes, Action<FriendsReply, string> done)
        {
            LocalFriendRow r = Row(id, Friend);
            if (r == null || r.KnockState != (int)VisitAskState.Waiting || !Alive(r.KnockMs, 0L))
            {
                done(Reply(0), "Lời xin này đã hết hiệu lực");
                return;
            }
            r.KnockState = (int)(yes ? VisitAskState.Yes : VisitAskState.No);
            r.KnockAnsweredMs = Now;
            if (yes) _data.VisitMs = Now;
            Save();
            done(Reply(0), null);
        }

        /// <summary>
        /// Vườn nhà mình đang chờ khách: có hàng xóm nào tới lúc này không (-1 = không). Hỏi vài giây 1 lần. Người vừa được cho qua tới trước, còn trong 15 phút mới tới;
        /// không thì cổng phải đang mở.
        /// </summary>
        public int NextVisitor(ICollection<int> here, float dt)
        {
            _gateRan += dt;
            DateTime utc = _time.UtcNow;
            foreach (LocalFriendRow r in _data.Rows)
            {
                if (r.State != Friend || r.KnockState != (int)VisitAskState.Yes) continue;
                if (!Alive(r.KnockMs, r.KnockAnsweredMs))
                {
                    r.KnockState = 0;
                    continue;
                }
                if (Now < r.KnockAnsweredMs + 6000L || here != null && here.Contains(r.Identity)) continue;
                r.KnockState = 0;
                Save();
                return r.Identity;
            }
            NewGateDay();
            if (!GateOpen || _gateRan < 50f || _data.Visits >= VisitsPerDay || Now < _data.VisitMs + VisitGapMinutes * 60000L && _data.Visits > 0 || _rng.NextDouble() > dt / 70.0) return -1;
            List<LocalFriendRow> on = _data.Rows.FindAll(r => r.State == Friend && Town.At(r.Identity, utc).Online && (here == null || !here.Contains(r.Identity)));
            if (on.Count == 0) return -1;
            _data.Visits++;
            _data.VisitMs = Now;
            Save();
            return on[_rng.Next(on.Count)].Identity;
        }

        private void NewGateDay()
        {
            if (_data.VisitDay == Today) return;
            _data.VisitDay = Today;
            _data.Visits = _data.Knocks = 0;
        }

        /// <summary>Theo giờ: hàng xóm trả lời lời xin của mình; cổng mình đóng thì lâu lâu có người xin qua.</summary>
        private void TickGate()
        {
            bool changed = false;
            foreach (LocalFriendRow r in _data.Rows)
            {
                if (r.State != Friend || r.AskState != (int)VisitAskState.Waiting || Now < r.ReplyMs) continue;
                if (!Alive(r.AskedMs, 0L)) r.AskState = 0;   // họ vào game trễ quá: lời xin đã hết hạn
                else
                {
                    r.AskState = (int)(_rng.NextDouble() < 0.72 + 0.28 * Town.LifeOf(r.Identity).Social ? VisitAskState.Yes : VisitAskState.No);
                    r.AnsweredMs = Now;
                }
                changed = true;
            }
            foreach (LocalFriendRow r in _data.Rows)
                if (r.KnockState == (int)VisitAskState.Waiting && !Alive(r.KnockMs, 0L))
                {
                    r.KnockState = 0;
                    changed = true;
                }
            if (!changed) return;
            Save();
            News?.Invoke(new FriendMsg { What = FriendMsg.List });
        }

        /// <summary>Cổng đang đóng: có hàng xóm muốn qua thì xin (20 giây hỏi 1 lần).</summary>
        private void MaybeKnock()
        {
            NewGateDay();
            if (GateOpen || _ran < 60f || _data.Knocks >= KnocksPerDay || Now < _data.VisitMs + (_data.Knocks == 0 ? 3 : KnockGapMinutes) * 60000L || _rng.NextDouble() > 0.15) return;
            if (_data.Rows.Exists(r => r.KnockState == (int)VisitAskState.Waiting)) return;
            DevKnock();
        }

        /// <summary>1 hàng xóm là bạn xin qua chơi ngay (bảng DEV, và lúc tới lượt). false = chưa có hàng xóm nào là bạn.</summary>
        public bool DevKnock()
        {
            List<LocalFriendRow> on = _data.Rows.FindAll(r => r.State == Friend && r.KnockState == 0);
            List<LocalFriendRow> playing = on.FindAll(r => Town.At(r.Identity, _time.UtcNow).Online);
            if (playing.Count > 0) on = playing;
            if (on.Count == 0 || GateOpen) return false;
            LocalFriendRow who = on[_rng.Next(on.Count)];
            who.KnockState = (int)VisitAskState.Waiting;
            who.KnockMs = _data.VisitMs = Now;
            who.KnockAnsweredMs = 0;
            _data.Knocks++;
            Save();
            News?.Invoke(new FriendMsg { What = FriendMsg.List });
            return true;
        }

        /// <summary>Bảng DEV: mọi lời xin (gửi đi, nhận được) lùi lại `minutes` phút, để thử lúc hết hạn mà khỏi chờ.</summary>
        public void DevAgeKnocks(int minutes)
        {
            foreach (LocalFriendRow r in _data.Rows)
            {
                r.AskedMs -= minutes * 60000L;
                r.KnockMs -= minutes * 60000L;
            }
            Save();
            TickGate();
            News?.Invoke(new FriendMsg { What = FriendMsg.List });
        }

        /// <summary>Bảng DEV: 1 hàng xóm là bạn để ghé chơi ngay (-1 = chưa có ai).</summary>
        public int DevVisitor(ICollection<int> here)
        {
            List<LocalFriendRow> on = _data.Rows.FindAll(r => r.State == Friend && (here == null || !here.Contains(r.Identity)));
            return on.Count == 0 ? -1 : on[_rng.Next(on.Count)].Identity;
        }

        private static int LeftSeconds(long endsMs, long now) => (int)Math.Max(0L, (endsMs - now + 999L) / 1000L);

        private void FillGate(FriendInfo f, LocalFriendRow r)
        {
            f.GateOpen = Town.GateOpen(r.Identity, _time.UtcNow);
            if (f.GateOpen == true) return;
            long again = r.AnsweredMs + VisitRules.AgainMinutes * 60000L;
            if (r.AskState == (int)VisitAskState.No && Now < again)
            {
                f.Ask = r.AskState;
                f.AskLeft = LeftSeconds(again, Now);
            }
            else if (r.AskState != (int)VisitAskState.No && r.AskState != 0 && Alive(r.AskedMs, r.AnsweredMs))
            {
                f.Ask = r.AskState;
                f.AskLeft = LeftSeconds(VisitRules.EndsMs(r.AskedMs, r.AnsweredMs), Now);
            }
        }

        private List<VisitAsk> Knocking()
        {
            var list = new List<VisitAsk>();
            foreach (LocalFriendRow r in _data.Rows)
                if (r.State == Friend && r.KnockState == (int)VisitAskState.Waiting && Alive(r.KnockMs, 0L))
                {
                    TownPerson p = Town.Of(r.Identity);
                    list.Add(new VisitAsk { Id = r.Id, Name = p.Name, PetName = p.PetName, LeftSeconds = LeftSeconds(VisitRules.EndsMs(r.KnockMs, 0L), Now) });
                }
            return list;
        }
    }
}
