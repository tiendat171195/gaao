using System;
using System.Collections;
using System.Collections.Generic;
using System.Numerics;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Garden
{
    /// <summary>Trò 2 bé chơi với nhau lúc qua nhà bạn (G103). Board = cờ ca-rô vẽ trên đất (G113), chỉ có ở vườn nhà bạn.</summary>
    public enum MeetAct { Greet = 0, Chase = 1, Spar = 2, Lick = 3, Cuddle = 4, Romp = 5, Sing = 6, Rest = 7, Board = 8 }

    /// <summary>Dáng giữ lâu của 1 bé (View diễn).</summary>
    public enum MeetPose { Stand = 0, Crouch = 1, Sit = 2, Lie = 3, Belly = 4 }

    /// <summary>Cử chỉ ngắn: PlayDate báo đúng lúc, View diễn + phát tiếng.</summary>
    public enum MeetCue
    {
        Sniff = 0, Hop = 1, Wiggle = 2, Pounce = 3, Swipe = 4, Hit = 5, Dodge = 6, Tumble = 7, Tag = 8, LickOnce = 9, Hearts = 10,
        Refuse = 11, Call = 12, Trick = 13, ShakeOff = 14, Yawn = 15, Pant = 16,

        /// <summary>G111: cử chỉ của nết riêng (Arg = RitualAct).</summary>
        Quirk = 17,

        /// <summary>G113: cào đất bằng 2 chân trước / vạch 1 nét bằng móng (Arg: 0 trái, 1 phải).</summary>
        Dig = 18, Scratch = 19,
    }

    public readonly struct MeetBeat
    {
        /// <summary>Bé nào: 0 = bé nhà mình, 1 = bé nhà bạn.</summary>
        public readonly int Who;
        public readonly MeetCue Cue;

        /// <summary>Swipe: 0 trái / 1 phải; Trick: TrickKind; Hearts: số tim.</summary>
        public readonly int Arg;

        public MeetBeat(int who, MeetCue cue, int arg)
        {
            Who = who;
            Cue = cue;
            Arg = arg;
        }
    }

    /// <summary>1 bé trong buổi chơi. View ghi chỗ đứng thật (đi vòng vật cản), PlayDate ghi muốn đi đâu, nhìn đâu, dáng gì.</summary>
    public sealed class MeetPet
    {
        /// <summary>Chỗ đứng thật (x, z), View cập nhật mỗi khung hình.</summary>
        public Vector2 Pos;

        /// <summary>Từ tâm bé tới mũi / nửa bề ngang thân (m): 2 bé chạm mũi, tựa vào nhau đúng cỡ.</summary>
        public float Reach = 0.4f, Half = 0.16f;

        /// <summary>Tốc độ đi / chạy của bé này (đã nhân theo tuổi).</summary>
        public float Walk = 1f, Run = 2.4f;

        /// <summary>G111: nét riêng của bé. null = chưa biết (máy / máy chủ bản cũ).</summary>
        public PetWays Ways;

        /// <summary>G113: đầu óc chơi cờ của bé (bé nhà mình tính từ não). null = đoán theo nét riêng.</summary>
        public BoardMind Mind;

        // ---- PlayDate ghi
        public Vector2 Goal;
        public bool Moving;
        public float Speed;

        /// <summary>Đứng yên thì quay mặt về điểm này.</summary>
        public Vector2 Face;
        public MeetPose Pose;

        /// <summary>Đang được liếm / ôm: lim dim hưởng thụ 0..1.</summary>
        public float Enjoy;
    }

    /// <summary>
    /// Buổi 2 bé gặp nhau ở vườn nhà bạn (G103, C# thuần để test): lại gần hít mũi chào, rồi tự rủ nhau rượt đuổi, đánh nhau đùa, liếm lông,
    /// nằm ngủ cạnh nhau, nhảy nhót, hát đối; người chơi bấm nút thì chuyển sang trò đó. Chưa quen thì còn ngại, không cho liếm / nằm cạnh:
    /// chơi với nhau một lúc mới chịu (<see cref="Warmth"/>). Chơi nhiều thì mệt, tự tìm chỗ nằm nghỉ.
    /// G111: biết nét của bé (<see cref="MeetPet.Ways"/>) thì bé nào ra bé đó: bé dạn chạy tới trước, bé nhát đứng chờ rồi lùi; trò nào được chọn, ai rượt ai,
    /// thắng thì khoe gì, thua thì dỗi hay làm hòa đều theo tính nết; tới lúc thì làm nết riêng. Không biết nét bé nào thì chạy y như trước.
    /// Đường đi, hình, tiếng do View lo; ở đây chỉ quyết ai làm gì, lúc nào.
    /// </summary>
    public sealed partial class PlayDate
    {
        /// <summary>Bãi chơi: giữa bãi cỏ trước vườn, chỗ trống nhất (xa ao, nhà, quầy).</summary>
        public static readonly Vector2 Field = new Vector2(-0.2f, -4.6f);
        public const float FieldRadius = 3.2f;

        /// <summary>Độ quen cần có để bé chịu cho liếm lông / nằm sát.</summary>
        public const float LickFrom = 0.35f, CuddleFrom = 0.3f;

        private readonly IRandom _rng;
        private readonly Stack<IEnumerator> _run = new Stack<IEnumerator>();
        private readonly Queue<MeetBeat> _beats = new Queue<MeetBeat>();
        private readonly int[] _done = new int[9];
        private readonly string[] _name;
        private float _dt;
        private MeetAct? _ask;
        private MeetAct _last = MeetAct.Greet;
        private bool _cut;

        // ---- nét riêng (G111)
        private static readonly Manner Plain = MannerRules.From(new[] { 0.5f, 0.5f, 0.4f, 0.5f, 0.5f, 0.5f, 0.5f, 0.5f, 0.5f });
        private readonly bool _own;
        private readonly Manner[] _m;
        private readonly int _first;      // bé dạn hơn
        private readonly float _share;    // lúc lại gần nhau, bé nhà mình đi bấy nhiêu phần đường

        private readonly MeetAct? _only;
        private readonly Vector2 _field;

        /// <param name="bond">Bậc thân của 2 bé lúc tới (0 mới quen .. 3 tri kỷ).</param>
        /// <param name="only">Chỉ chơi đúng trò này 1 lượt rồi thôi (<see cref="Over"/>): 2 bé gặp nhau ở công viên.</param>
        /// <param name="field">Giữa bãi chơi (mặc định: bãi cỏ trong vườn).</param>
        public PlayDate(MeetPet mine, MeetPet theirs, string myName, string theirName, int bond, IRandom rng, MeetAct? only = null, Vector2? field = null)
        {
            _only = only;
            _field = field ?? Field;
            Mine = mine ?? throw new ArgumentNullException(nameof(mine));
            Theirs = theirs ?? throw new ArgumentNullException(nameof(theirs));
            _rng = rng ?? throw new ArgumentNullException(nameof(rng));
            _name = new[] { myName ?? "Bé", theirName ?? "Bạn" };
            _own = mine.Ways != null || theirs.Ways != null;
            _m = new[] { mine.Ways?.Manner ?? Plain, theirs.Ways?.Manner ?? Plain };
            float a = Eager(_m[0]), b = Eager(_m[1]);
            _first = a >= b ? 0 : 1;
            _share = _own ? Math.Max(0.15f, Math.Min(0.85f, a / (a + b))) : 0.5f;
            Bond = Math.Max(0, Math.Min(3, bond));
            Warmth = new[] { 0.05f, 0.4f, 0.65f, 0.9f }[Bond];
            Say = "";
            _run.Push(Main());
        }

        public MeetPet Mine { get; }
        public MeetPet Theirs { get; }
        public int Bond { get; }

        /// <summary>Quen nhau tới đâu trong buổi này 0..1 / mệt tới đâu 0..1.</summary>
        public float Warmth { get; private set; }
        public float Tired { get; private set; }

        public MeetAct Act { get; private set; }

        /// <summary>Đã chơi xong lượt duy nhất (chỉ có khi tạo với `only`).</summary>
        public bool Over { get; private set; }

        /// <summary>1 dòng kể chuyện đang diễn ra ("Kem rượt Bơ chạy vòng quanh bãi cỏ!").</summary>
        public string Say { get; private set; }

        /// <summary>Mỗi trò đã chơi trọn mấy lần.</summary>
        public int Done(MeetAct a) => _done[(int)a];

        /// <summary>Trò vừa chơi trọn 1 lần.</summary>
        public event Action<MeetAct> Finished;

        /// <summary>
        /// 2 bé không đi xuyên nhau: đứng sát quá thì mỗi bé dạt ra 1 nửa. Trả phần dạt của bé mình (bé bạn dạt ngược lại), View / test cộng vào chỗ đứng.
        /// Lúc nằm cạnh nhau thì cho sát tới tận sườn.
        /// </summary>
        public Vector2 Apart()
        {
            float min = Act == MeetAct.Cuddle ? (Mine.Half + Theirs.Half) * 0.95f : NoseGap * 0.5f;
            Vector2 d = Mine.Pos - Theirs.Pos;
            float l = d.Length();
            return l >= min ? Vector2.Zero : (l > 1e-3f ? d / l : new Vector2(1f, 0f)) * (min - l) * 0.5f;
        }

        private MeetPet this[int who] => who == 0 ? Mine : Theirs;

        /// <summary>Người chơi rủ chơi trò này: bỏ dở trò đang chơi, sang luôn.</summary>
        public void Ask(MeetAct act)
        {
            _ask = act;
            _cut = true;
        }

        public bool TryBeat(out MeetBeat beat)
        {
            beat = default;
            if (_beats.Count == 0) return false;
            beat = _beats.Dequeue();
            return true;
        }

        public void Update(float dt)
        {
            _dt = Math.Max(0f, Math.Min(0.1f, dt));
            Tired = Math.Max(0f, Tired - _dt * 0.008f);
            TickBoard();
            for (int guard = 0; guard < 16 && _run.Count > 0; guard++)   // vào cảnh con thì chạy luôn trong khung này
            {
                IEnumerator top = _run.Peek();
                if (!top.MoveNext())
                {
                    _run.Pop();
                    continue;
                }
                if (top.Current is IEnumerator child)
                {
                    _run.Push(child);
                    continue;
                }
                return;
            }
        }

        // ------------------------------------------------------------------ đạo diễn

        private IEnumerator Main()
        {
            if (_only.HasValue)
            {
                Act = _only.Value;
                if (Bond == 0 && _only != MeetAct.Greet) yield return Greet();   // lần đầu gặp: hít mũi chào nhau đã
                Act = _only.Value;
                yield return Script(_only.Value, true);
                Settle();
                Over = true;
                yield break;
            }
            yield return Greet();
            while (true)
            {
                MeetAct next = _ask ?? Choose();
                bool asked = _ask.HasValue;
                _ask = null;
                _cut = false;
                Act = next;
                IEnumerator script = Script(next, asked);
                yield return script;
                Settle();
                _last = next;
                if (_ask.HasValue) continue;
                yield return Rest(1.2f + 1.6f * Next());
            }
        }

        private IEnumerator Script(MeetAct a, bool asked)
        {
            switch (a)
            {
                case MeetAct.Greet: return Greet();
                case MeetAct.Chase: return Chase();
                case MeetAct.Spar: return Spar();
                case MeetAct.Lick: return Lick();
                case MeetAct.Cuddle: return Cuddle();
                case MeetAct.Romp: return Romp();
                case MeetAct.Sing: return Sing();
                case MeetAct.Board: return PlayBoard();
                default: return Rest(3f);
            }
        }

        /// <summary>2 bé tự chọn trò kế: mệt thì nằm, quen rồi mới liếm, không lặp trò vừa chơi.</summary>
        private MeetAct Choose()
        {
            if (Tired > 0.85f) return Warmth >= CuddleFrom ? MeetAct.Cuddle : MeetAct.Rest;
            float fresh = 1f - Tired;
            float[] w =
            {
                0f, 1.1f * fresh, 0.9f * fresh, Warmth >= LickFrom ? 0.5f + 0.6f * Warmth : 0f, Warmth >= CuddleFrom ? 0.15f + 0.9f * Tired : 0f, 0.5f * fresh, 0.35f, 0f, 0.7f,
            };
            if (_own)
                for (int i = 1; i < w.Length; i++) w[i] *= 0.5f * (PetWays.Like(_m[0], i) + PetWays.Like(_m[1], i));
            w[(int)_last] = 0f;
            float sum = 0f;
            foreach (float x in w) sum += x;
            float pick = Next() * sum;
            for (int i = 0; i < w.Length; i++)
                if (w[i] > 0f && (pick -= w[i]) <= 0f) return (MeetAct)i;
            return MeetAct.Sing;
        }

        private void Finish(MeetAct a, float warm, float tire)
        {
            _done[(int)a]++;
            if (_own && tire > 0f) tire *= 1.35f - 0.35f * (_m[0].Energy + _m[1].Energy);   // 2 bé hiếu động chơi dai hơn
            Warmth = Math.Min(1f, Warmth + warm);
            Tired = Math.Max(0f, Math.Min(1f, Tired + tire));
            Finished?.Invoke(a);
        }

        /// <summary>Hết trò (xong hoặc bị bỏ dở): 2 bé đứng dậy, thôi chạy.</summary>
        private void Settle()
        {
            for (int i = 0; i < 2; i++)
            {
                this[i].Pose = MeetPose.Stand;
                this[i].Moving = false;
                this[i].Enjoy = 0f;
            }
        }

        // ------------------------------------------------------------------ các trò

        /// <summary>Gặp nhau: lại gần, chạm mũi hít hít. Mới quen thì rón rén, giật lùi 1 nhịp rồi mới dám lại.</summary>
        private IEnumerator Greet()
        {
            Act = MeetAct.Greet;
            int shy = _own ? 1 - _first : 1;
            Say = Bond == 0 ? _name[0] + " và " + _name[1] + " nhìn nhau dò xét..." : _own ? _name[_first] + " thấy " + _name[shy] + " là chạy tới liền!" : _name[1] + " thấy " + _name[0] + " tới, chạy ra đón!";
            LookAtEachOther();
            float touch = NoseGap;
            if (Bond == 0)
            {
                for (int i = 0; i < 2; i++) this[i].Pose = !_own || _m[i].Timid > 0.45f ? MeetPose.Crouch : MeetPose.Stand;   // bé dạn cứ đứng thẳng mà đi tới
                yield return Approach(touch + 0.7f, 0.7f, 9f);
                yield return Wait(0.7f);
                Cue(1 - shy, MeetCue.Sniff);
                yield return Wait(0.5f);
                if (!_own || _m[shy].Timid > 0.45f)
                {
                    Step(shy, _own ? -0.25f - 0.5f * _m[shy].Timid : -0.45f, this[shy].Walk);
                    if (_own) Say = _name[shy] + " hơi ngại, lùi lại một chút.";
                }
                else Cue(shy, MeetCue.Hop);
                yield return Wait(0.7f);
                Mine.Pose = Theirs.Pose = MeetPose.Stand;
            }
            else
            {
                Cue(_own ? 1 - shy : 1, MeetCue.Call);
                if (Bond >= 2) Cue(_own ? shy : 0, MeetCue.Hop);
            }
            yield return Approach(touch, Bond == 0 ? 0.8f : 1f, 9f, Bond >= 2 || (_own && Bond > 0 && _m[_first].Energy > 0.65f));
            Say = _name[0] + " và " + _name[1] + " chạm mũi chào nhau.";
            Cue(0, MeetCue.Sniff);
            yield return Wait(0.35f);
            Cue(1, MeetCue.Sniff);
            yield return Wait(0.9f);
            Cue(0, MeetCue.Sniff);
            Cue(1, MeetCue.Sniff);
            yield return Wait(0.9f);
            if (Bond >= 1)
            {
                Cue(0, MeetCue.Hearts, Bond);
                Cue(1, MeetCue.Hearts, Bond);
            }
            if (_own) yield return Quirks(RitualCue.Arrive, _first);
            else
            {
                Cue(_rng.Next(2), MeetCue.Hop);
                yield return Wait(0.6f);
            }
            Finish(MeetAct.Greet, 0.05f, 0f);
        }

        /// <summary>Rượt đuổi: 1 bé lắc mông chờ, bé kia vụt chạy vòng bãi cỏ; đuổi kịp thì vồ cho lăn kềnh, rồi đổi vai.</summary>
        private IEnumerator Chase()
        {
            int hunter = Who(m => 0.6f * m.Rival + 0.4f * m.Bold), rounds = 2 + _rng.Next(2);
            for (int r = 0; r < rounds && !_cut; r++, hunter = 1 - hunter)
            {
                MeetPet h = this[hunter], p = this[1 - hunter];
                Say = _name[hunter] + " rình " + _name[1 - hunter] + "...";
                h.Pose = MeetPose.Crouch;
                h.Moving = false;
                h.Face = p.Pos;
                p.Face = h.Pos;
                Cue(hunter, MeetCue.Wiggle);
                yield return Wait(0.45f);
                Cue(1 - hunter, MeetCue.Hop);
                h.Pose = p.Pose = MeetPose.Stand;
                Say = _name[hunter] + " rượt " + _name[1 - hunter] + " chạy quanh bãi cỏ!";
                float side = Cross(p.Pos - h.Pos, p.Pos - _field) >= 0f ? 1f : -1f, t = 0f, juke = 1.6f + Next(), catchAt = 3.2f + 2.6f * Next(), heat = 1f - 0.3f * Tired;
                if (_own) catchAt *= 1f + 0.5f * (_m[1 - hunter].Energy - _m[hunter].Energy);   // bé khỏe chân chạy được lâu mới bị tóm
                while (!_cut && t < 11f)
                {
                    t += _dt;
                    juke -= _dt;
                    float gap = Vector2.Distance(h.Pos, p.Pos);
                    if (juke <= 0f && gap < 1.4f)   // sắp bị tóm: quặt ngược lại
                    {
                        side = -side;
                        juke = 1.8f + 1.4f * Next();
                    }
                    Run(p, Flee(p.Pos, h.Pos, side), p.Run * heat * (t < catchAt ? 1f : 0.72f));   // đuối dần rồi bị bắt kịp
                    Run(h, p.Pos + Dir(p.Goal - p.Pos) * Math.Min(0.35f, gap * 0.3f), Math.Max(h.Run, p.Run) * heat * (gap > 2.2f ? 1.12f : 1f));
                    if (t > 1f && gap < NoseGap + 0.12f) break;
                    yield return null;
                }
                h.Moving = p.Moving = false;
                if (_cut) yield break;
                h.Face = p.Pos;
                Cue(hunter, MeetCue.Pounce);
                yield return Wait(0.22f);
                Cue(1 - hunter, MeetCue.Tumble);
                Cue(hunter, MeetCue.Tag);
                Say = _name[hunter] + " tóm được " + _name[1 - hunter] + " rồi!";
                yield return Wait(_own ? 1f : 1.5f);
                if (_own && !_cut) yield return Boast(hunter);
                Cue(1 - hunter, MeetCue.ShakeOff);
                yield return Wait(0.8f);
                if (_own && !_cut) yield return Sulk(1 - hunter);
            }
            if (_cut) yield break;
            Say = "Hai bé chạy mệt, đứng thở hổn hển.";
            Cue(0, MeetCue.Pant);
            Cue(1, MeetCue.Pant);
            yield return Wait(1.2f);
            Finish(MeetAct.Chase, 0.15f, 0.34f);
            yield return Quirks(RitualCue.AfterPlay, _first);
        }

        /// <summary>Đánh nhau đùa: gườm nhau đi vòng, tát qua tát lại, né, vồ; cuối cùng 1 bé lăn ra chịu thua. Không mất máu, không đau.</summary>
        private IEnumerator Spar()
        {
            Say = _name[0] + " và " + _name[1] + " gườm nhau...";
            Mine.Pose = Theirs.Pose = MeetPose.Crouch;
            yield return Approach(NoseGap + 0.55f, 1f, 8f);
            float side = _rng.Next(2) == 0 ? 1f : -1f;
            for (float t = 0f; t < 1.5f && !_cut; t += _dt)   // đi vòng quanh nhau
            {
                Circle(side);
                yield return null;
            }
            Mine.Moving = Theirs.Moving = false;
            Mine.Pose = Theirs.Pose = MeetPose.Stand;
            yield return Approach(NoseGap + 0.08f, 1f, 4f);
            int blows = 5 + _rng.Next(4), who = Who(m => 0.5f * m.Rival + 0.5f * m.Bold);
            int[] score = new int[2];
            for (int i = 0; i < blows && !_cut; i++)
            {
                LookAtEachOther();
                bool leap = i > 1 && Next() < (_own ? 0.08f + 0.36f * _m[who].Bold : 0.25f);
                if (leap)
                {
                    Say = _name[who] + " chồm lên " + _name[1 - who] + "!";
                    Cue(who, MeetCue.Wiggle);
                    yield return Wait(0.45f);
                }
                else Say = _name[0] + " và " + _name[1] + " tát qua tát lại!";
                bool dodge = Next() < (_own ? 0.12f + 0.34f * _m[1 - who].Energy + 0.12f * _m[1 - who].Timid : 0.35f);
                Cue(who, leap ? MeetCue.Pounce : MeetCue.Swipe, i & 1);
                yield return Wait(0.13f);
                if (dodge)
                {
                    Cue(1 - who, MeetCue.Dodge);
                    Step(1 - who, -0.5f, this[1 - who].Run * 1.2f);
                }
                else
                {
                    score[who]++;
                    Cue(1 - who, MeetCue.Hit);
                    Step(1 - who, (leap ? -0.35f : -0.12f) - (_own ? 0.2f * _m[1 - who].Timid : 0f), this[1 - who].Run);   // bé nhát giật lùi xa hơn
                }
                yield return Wait(dodge ? 0.45f : 0.38f);
                yield return Approach(NoseGap + 0.08f, 1.3f, 3f);
                if (Next() < (_own ? 0.72f - 0.45f * (_m[who].Rival - _m[1 - who].Rival) : 0.72f)) who = 1 - who;   // bé hiếu thắng ra đòn liên tiếp
            }
            if (_cut) yield break;
            int win = score[0] == score[1] ? _rng.Next(2) : score[0] > score[1] ? 0 : 1;
            Cue(win, MeetCue.Pounce);
            yield return Wait(0.2f);
            Cue(1 - win, MeetCue.Tumble);
            this[1 - win].Pose = MeetPose.Belly;
            Say = _name[1 - win] + " lăn kềnh ra chịu thua " + _name[win] + ".";
            yield return Wait(0.9f);
            if (_own) yield return Boast(win);
            else
            {
                Cue(win, MeetCue.Hop);
                yield return Wait(1.3f);
            }
            this[1 - win].Pose = MeetPose.Stand;
            yield return Wait(0.5f);
            Cue(1 - win, MeetCue.ShakeOff);
            if (_own)
            {
                yield return Wait(0.8f);
                yield return Sulk(1 - win);
            }
            yield return Approach(NoseGap, 0.8f, 3f);
            Cue(0, MeetCue.Sniff);
            Cue(1, MeetCue.Sniff);
            Say = "Đánh xong lại chạm mũi làm hòa.";
            yield return Wait(1f);
            if (_cut) yield break;
            Finish(MeetAct.Spar, 0.12f, 0.28f);
            yield return Quirks(RitualCue.AfterPlay, win);
        }

        /// <summary>Liếm lông cho nhau, mỗi bé một lượt. Chưa quen thì bé kia né ra.</summary>
        private IEnumerator Lick()
        {
            int first = Who(m => 0.65f * m.Groomer + 0.35f * m.Close);
            if (Warmth < LickFrom)
            {
                yield return Shy(first, "liếm");
                yield break;
            }
            for (int r = 0; r < 2 && !_cut; r++)
            {
                int who = r == 0 ? first : 1 - first;
                MeetPet a = this[who], b = this[1 - who];
                Say = _name[who] + " lại gần " + _name[1 - who] + "...";
                b.Moving = false;
                b.Pose = MeetPose.Sit;
                b.Face = a.Pos;
                Vector2 cheek = Side(a, b, a.Reach + b.Half * 0.8f);   // đứng chếch bên má, mũi vừa chạm lông bé kia
                yield return Go(a, cheek, a.Walk, 0.07f, 5f);
                a.Face = b.Pos;
                Say = _name[who] + " liếm lông cho " + _name[1 - who] + ".";
                int licks = _own ? 3 + (int)Math.Round(6f * (0.65f * _m[who].Groomer + 0.35f * _m[who].Close)) : 6;   // bé kỹ tính liếm thật lâu, bé khác liếm qua loa
                bool enough = _own && _m[1 - who].Proud > 0.5f;   // bé kiêu chỉ cho liếm một chút
                if (_own) Say = _name[who] + (licks >= 7 ? " liếm lông thật kỹ cho " : licks <= 5 ? " liếm qua loa vài cái cho " : " liếm lông cho ") + _name[1 - who] + ".";
                if (enough) licks = Math.Min(licks, 4);
                for (int i = 0; i < licks && !_cut; i++)
                {
                    b.Enjoy = _own ? 0.4f + 0.6f * _m[1 - who].Close : 1f;
                    Cue(who, MeetCue.LickOnce);
                    if (!enough && (i == 2 || i == licks - 1)) Cue(1 - who, MeetCue.Hearts, 1);
                    yield return Wait(0.62f);
                }
                b.Enjoy = 0f;
                b.Pose = MeetPose.Stand;
                if (enough && !_cut)
                {
                    Say = _name[1 - who] + " rũ lông một cái: vậy đủ rồi.";
                    Cue(1 - who, MeetCue.ShakeOff);
                    yield return Wait(0.6f);
                }
                yield return Wait(0.5f);
            }
            if (_cut) yield break;
            Cue(0, MeetCue.Hearts, 2);
            Cue(1, MeetCue.Hearts, 2);
            Finish(MeetAct.Lick, 0.15f, -0.1f);
            yield return Quirks(RitualCue.AfterPet, _first);
        }

        /// <summary>Nằm sát nhau ngủ gà ngủ gật: đỡ mệt nhất.</summary>
        private IEnumerator Cuddle()
        {
            if (Warmth < CuddleFrom)
            {
                yield return Shy(_rng.Next(2), "nằm sát");
                yield break;
            }
            Say = _name[0] + " và " + _name[1] + " tìm chỗ nằm...";
            Vector2 mid = InField((Mine.Pos + Theirs.Pos) * 0.5f, 0.6f), ahead = mid + new Vector2(0.25f, -3f);   // nằm quay mặt về phía người chơi
            float half = (Mine.Half + Theirs.Half) * 0.5f + 0.03f;
            float lr = Mine.Pos.X <= Theirs.Pos.X ? -1f : 1f;   // ai đang ở bên nào thì nằm bên đó, khỏi đi xuyên nhau
            Mine.Goal = mid + new Vector2(lr * half, 0f);
            Theirs.Goal = mid - new Vector2(lr * half, 0f);
            Mine.Face = Mine.Goal;
            Theirs.Face = Theirs.Goal;
            Mine.Moving = Theirs.Moving = true;
            Mine.Speed = Mine.Walk;
            Theirs.Speed = Theirs.Walk;
            for (float t = 0f; t < 6f && !_cut && (Mine.Moving || Theirs.Moving); t += _dt)
            {
                for (int i = 0; i < 2; i++)
                    if (Vector2.Distance(this[i].Pos, this[i].Goal) < 0.06f) this[i].Moving = false;
                yield return null;
            }
            Mine.Moving = Theirs.Moving = false;
            Mine.Face = ahead;
            Theirs.Face = ahead;
            yield return Wait(0.6f);
            int sleepy = Who(m => m.Lazy);
            Cue(sleepy, MeetCue.Yawn);
            yield return Wait(0.9f);
            if (_own)   // bé ham ngủ nằm xuống trước, bé kia ngồi nhìn một lát
            {
                this[sleepy].Pose = MeetPose.Lie;
                this[1 - sleepy].Pose = MeetPose.Sit;
                Say = _name[sleepy] + " nằm xuống trước, " + _name[1 - sleepy] + " ngồi canh bên cạnh.";
                yield return Wait(0.6f + 2f * Math.Max(0f, _m[1 - sleepy].Energy - 0.3f));
            }
            Mine.Pose = Theirs.Pose = MeetPose.Lie;
            Say = _name[0] + " và " + _name[1] + " nằm sát vào nhau, lim dim ngủ.";
            for (int i = 0; i < 4 && !_cut; i++)
            {
                yield return Wait(2f);
                if (!_cut) Cue(i & 1, MeetCue.Hearts, 1);
                Tired = Math.Max(0f, Tired - 0.12f);
            }
            if (_cut) yield break;
            Mine.Pose = Theirs.Pose = MeetPose.Stand;
            yield return Wait(0.6f);
            Finish(MeetAct.Cuddle, 0.12f, -0.4f);
            yield return Quirks(RitualCue.AfterWake, 1 - _first);
        }

        /// <summary>Nhảy nhót: 1 bé làm trò, bé kia bắt chước, rồi cùng làm.</summary>
        private IEnumerator Romp()
        {
            yield return Approach(NoseGap + 0.5f, 1f, 6f);
            int lead = Who(m => 0.6f * m.Energy + 0.4f * m.Close);
            TrickKind[] show = { TrickKind.Spin, TrickKind.Jump, TrickKind.Dance };
            for (int i = 0; i < 2 && !_cut; i++)
            {
                TrickKind k = show[_rng.Next(show.Length)];
                int mine = this[lead].Ways?.AnyAct ?? -1;
                if (mine >= 0)   // có nết riêng thì khoe nết riêng, bé kia bắt chước đúng như vậy
                {
                    float time = QuirkSeconds(mine);
                    Say = _name[lead] + " " + RitualRules.ActWord(mine) + ", " + _name[1 - lead] + " bắt chước theo!";
                    LookAtEachOther();
                    Cue(lead, MeetCue.Quirk, mine);
                    yield return Wait(time);
                    Cue(1 - lead, MeetCue.Quirk, mine);
                    yield return Wait(time + 0.2f);
                    lead = 1 - lead;
                    continue;
                }
                Say = _name[lead] + " nhảy nhót, " + _name[1 - lead] + " bắt chước theo!";
                LookAtEachOther();
                Cue(lead, MeetCue.Trick, (int)k);
                yield return Wait(1.5f);
                Cue(1 - lead, MeetCue.Trick, (int)k);
                yield return Wait(1.7f);
                lead = 1 - lead;
            }
            if (_cut) yield break;
            Say = "Hai bé cùng nhảy cẫng lên!";
            for (int i = 0; i < 2; i++)
            {
                Cue(0, MeetCue.Hop);
                yield return Wait(0.18f);
                Cue(1, MeetCue.Hop);
                yield return Wait(0.55f);
            }
            Finish(MeetAct.Romp, 0.1f, 0.15f);
            yield return Quirks(RitualCue.AfterPlay, _first);
        }

        /// <summary>Hát đối: ngồi đối mặt, bé này kêu bé kia đáp, cuối cùng cùng kêu.</summary>
        private IEnumerator Sing()
        {
            yield return Approach(NoseGap + 0.45f, 0.9f, 6f);
            Mine.Pose = Theirs.Pose = MeetPose.Sit;
            LookAtEachOther();
            yield return Wait(0.7f);
            int who = Who(m => m.Chatty);
            for (int i = 0, quiet = 0; i < 5 && !_cut; i++)
            {
                bool answers = !_own || quiet > 0 || i == 0 || Next() > (_m[who].Chatty < 0.45f ? 0.6f : 0f);   // bé ít kêu lâu lâu mới đáp
                if (answers) Say = _name[who] + " kêu, " + _name[1 - who] + " nghe rồi đáp lại.";
                else
                {
                    Say = _name[1 - who] + " kêu tiếp, " + _name[who] + " ngồi nghe.";
                    who = 1 - who;
                }
                quiet = answers ? 0 : 1;
                Cue(who, MeetCue.Call);
                yield return Wait(1f + 0.3f * Next());
                who = 1 - who;
            }
            if (_cut) yield break;
            Say = _only.HasValue ? "Hai bé cùng hát vang cả bãi cỏ!" : "Hai bé cùng hát vang cả vườn!";
            Cue(0, MeetCue.Call);
            yield return Wait(0.2f);
            Cue(1, MeetCue.Call);
            yield return Wait(1.2f);
            Finish(MeetAct.Sing, 0.08f, 0.02f);
        }

        // ------------------------------------------------------------------ nét riêng (G111)

        private static float Eager(Manner m) => Math.Max(0.06f, 0.1f + 0.5f * m.Bold + 0.3f * m.Energy + 0.25f * m.Close - 0.55f * m.Timid);

        /// <summary>Bé nào làm trước: bé hợp hơn thì hay được chọn hơn nhiều. Không biết nét = may rủi đều nhau.</summary>
        private int Who(Func<Manner, float> fit)
        {
            if (!_own) return _rng.Next(2);
            float a = 0.08f + fit(_m[0]), b = 0.08f + fit(_m[1]);
            a *= a * a;
            b *= b * b;
            return Next() * (a + b) < a ? 0 : 1;
        }

        /// <summary>Cử chỉ của nết riêng kéo dài mấy giây.</summary>
        public static float QuirkSeconds(int act)
        {
            switch ((RitualAct)act)
            {
                case RitualAct.Roll: return 4.6f;
                case RitualAct.Gaze: return 2.6f;
                case RitualAct.Stretch:
                case RitualAct.LookAround:
                case RitualAct.Sing: return 2.8f;
                case RitualAct.WashFace: return 2.2f;
                case RitualAct.Shake: return 1.2f;
                default: return 1.7f;
            }
        }

        /// <summary>Tới lúc này thì bé nào có nết riêng làm nết đó, lần lượt từng bé cho dễ nhìn. Không bé nào có thì thôi.</summary>
        private IEnumerator Quirks(RitualCue cue, int first)
        {
            for (int i = 0; i < 2 && !_cut; i++)
            {
                int who = i == 0 ? first : 1 - first, act = this[who].Ways?.ActAt(cue) ?? -1;
                if (act < 0) continue;
                Say = _name[who] + " " + RitualRules.ActWord(act) + ".";
                Cue(who, MeetCue.Quirk, act);
                yield return Wait(QuirkSeconds(act));
            }
        }

        /// <summary>Thắng: nết riêng "vừa thắng trận", không có thì khoe theo tính: kiêu thì ngồi quay đi, hiếu động xoay một vòng, tình cảm liếm an ủi, còn lại nhảy lên.</summary>
        private IEnumerator Boast(int win)
        {
            Manner m = _m[win];
            int act = this[win].Ways?.ActAt(RitualCue.Won) ?? -1;
            if (act >= 0)
            {
                Say = _name[win] + " thắng rồi, " + RitualRules.ActWord(act) + "!";
                Cue(win, MeetCue.Quirk, act);
                yield return Wait(QuirkSeconds(act));
            }
            else if (m.Proud > 0.5f)
            {
                Say = _name[win] + " ngồi vênh mặt nhìn đi chỗ khác.";
                this[win].Face = this[win].Pos * 2f - this[1 - win].Pos;
                this[win].Pose = MeetPose.Sit;
                yield return Wait(1.5f);
                this[win].Pose = MeetPose.Stand;
            }
            else if (m.Energy > 0.62f)
            {
                Cue(win, MeetCue.Trick, (int)TrickKind.Spin);
                yield return Wait(1.5f);
            }
            else if (m.Close > 0.55f)
            {
                Say = _name[win] + " thương quá, liếm " + _name[1 - win] + " một cái.";
                this[win].Face = this[1 - win].Pos;
                Cue(win, MeetCue.LickOnce);
                yield return Wait(0.7f);
                Cue(1 - win, MeetCue.Hearts, 1);
                yield return Wait(0.5f);
            }
            else
            {
                Cue(win, MeetCue.Hop);
                yield return Wait(1f);
            }
            this[win].Face = this[1 - win].Pos;
        }

        /// <summary>Thua: nhát thì lùi ra xa, kiêu thì quay lưng dỗi, hiếu động đòi chơi nữa, còn lại thì thôi.</summary>
        private IEnumerator Sulk(int lost)
        {
            Manner m = _m[lost];
            MeetPet a = this[lost];
            if (m.Timid > 0.6f)
            {
                Say = _name[lost] + " lùi ra xa một chút, nhìn chừng.";
                Step(lost, -0.5f, a.Walk);
                yield return Wait(0.6f);
                a.Pose = MeetPose.Crouch;
                yield return Wait(0.8f);
                a.Pose = MeetPose.Stand;
            }
            else if (m.Proud > 0.5f || m.Rival > 0.7f)
            {
                Say = _name[lost] + " quay lưng dỗi, chưa chịu thua đâu.";
                a.Face = a.Pos * 2f - this[1 - lost].Pos;
                a.Pose = MeetPose.Sit;
                yield return Wait(1.4f);
                a.Pose = MeetPose.Stand;
                a.Face = this[1 - lost].Pos;
            }
            else if (m.Energy > 0.6f)
            {
                Say = _name[lost] + " nhảy cẫng lên đòi chơi nữa!";
                Cue(lost, MeetCue.Hop);
                yield return Wait(0.7f);
            }
        }

        /// <summary>Còn lạ: bé kia né ra, gợi ý chơi trò khác trước cho quen.</summary>
        private IEnumerator Shy(int who, string what)
        {
            yield return Approach(NoseGap + 0.1f, 0.8f, 6f);
            Cue(who, MeetCue.Sniff);
            yield return Wait(0.5f);
            Cue(1 - who, MeetCue.Refuse);
            Step(1 - who, -0.6f, this[1 - who].Walk * 1.4f);
            Say = _name[1 - who] + " còn ngại, chưa cho " + what + ". Chơi rượt đuổi cho quen đã nhé!";
            Warmth = Math.Min(1f, Warmth + 0.03f);
            yield return Wait(2.2f);
        }

        /// <summary>Nghỉ giữa 2 trò: đứng nhìn nhau, hoặc đi vài bước ngửi cỏ.</summary>
        private IEnumerator Rest(float seconds)
        {
            Act = MeetAct.Rest;
            int who = Who(m => m.Curious);
            LookAtEachOther();
            if (Tired > 0.85f)
            {
                Say = "Hai bé mệt phờ, nằm nghỉ một lát.";
                Mine.Pose = Theirs.Pose = MeetPose.Lie;
                seconds = Math.Max(seconds, 4f);
                Tired -= 0.25f;
            }
            else
            {
                MeetPet a = this[who];
                float ang = Next() * 6.2831f;
                a.Goal = InField(a.Pos + new Vector2((float)Math.Cos(ang), (float)Math.Sin(ang)) * 0.9f, 0f);
                a.Speed = a.Walk;
                a.Moving = Next() < 0.6f;
                if (a.Moving) a.Face = a.Goal;
                Cue(1 - who, MeetCue.Sniff);
                if (_own && _m[1 - who].Lazy > 0.6f) this[1 - who].Pose = MeetPose.Sit;
            }
            for (float t = 0f; t < seconds && !_ask.HasValue; t += _dt)
            {
                if (this[who].Moving && Vector2.Distance(this[who].Pos, this[who].Goal) < 0.1f) this[who].Moving = false;
                yield return null;
            }
            Settle();
        }

        // ------------------------------------------------------------------ bước nhỏ

        private float NoseGap => Mine.Reach + Theirs.Reach;

        private float Next() => (float)_rng.NextDouble();

        private void Cue(int who, MeetCue cue, int arg = 0) => _beats.Enqueue(new MeetBeat(who, cue, arg));

        private void LookAtEachOther()
        {
            Mine.Face = Theirs.Pos;
            Theirs.Face = Mine.Pos;
        }

        private IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds && !_cut; t += _dt)
            {
                for (int i = 0; i < 2; i++)
                    if (this[i].Moving && Vector2.Distance(this[i].Pos, this[i].Goal) < 0.05f) this[i].Moving = false;
                yield return null;
            }
        }

        private IEnumerator Go(MeetPet a, Vector2 to, float speed, float near, float limit)
        {
            a.Goal = to;
            a.Speed = speed;
            a.Moving = true;
            for (float t = 0f; t < limit && !_cut && Vector2.Distance(a.Pos, to) > near; t += _dt) yield return null;
            a.Moving = false;
        }

        /// <summary>2 bé cùng đi tới chỗ giữa cho tới khi cách nhau `gap`; đang đứng gần quá thì lùi ra.</summary>
        private IEnumerator Approach(float gap, float pace, float limit, bool run = false)
        {
            for (float t = 0f; t < limit && !_cut; t += _dt)
            {
                float d = Vector2.Distance(Mine.Pos, Theirs.Pos);
                if (Math.Abs(d - gap) < 0.06f) break;
                Vector2 axis = d > 0.02f ? (Theirs.Pos - Mine.Pos) / d : new Vector2(1f, 0f), mid;
                float share = d >= gap ? _share : 1f - _share, most = Math.Max(share, 1f - share);
                mid = InField(Mine.Pos + axis * ((d - gap) * share + gap * 0.5f), 0.5f);   // bé dạn đi tới nhiều hơn; đứng sát quá thì bé nhát dạt ra
                Mine.Goal = mid - axis * gap * 0.5f;
                Theirs.Goal = mid + axis * gap * 0.5f;
                bool fast = run && d > gap + 1f;
                Mine.Speed = (fast ? Mine.Run : Mine.Walk) * pace * share / most;
                Theirs.Speed = (fast ? Theirs.Run : Theirs.Walk) * pace * (1f - share) / most;
                Mine.Moving = Vector2.Distance(Mine.Pos, Mine.Goal) > 0.03f;
                Theirs.Moving = Vector2.Distance(Theirs.Pos, Theirs.Goal) > 0.03f;
                LookAtEachOther();
                yield return null;
            }
            Mine.Moving = Theirs.Moving = false;
            LookAtEachOther();
        }

        /// <summary>Dịch ra xa (âm) / lại gần (dương) bé kia `by` mét, mặt vẫn hướng về bé kia.</summary>
        private void Step(int who, float by, float speed)
        {
            MeetPet a = this[who], b = this[1 - who];
            a.Face = b.Pos;
            a.Goal = InField(a.Pos + Dir(b.Pos - a.Pos) * by, 0f);
            a.Speed = speed;
            a.Moving = true;
        }

        private void Circle(float side)
        {
            Vector2 mid = (Mine.Pos + Theirs.Pos) * 0.5f;
            for (int i = 0; i < 2; i++)
            {
                MeetPet a = this[i];
                Vector2 r = a.Pos - mid;
                a.Goal = a.Pos + Dir(new Vector2(-r.Y, r.X) * side) * 0.4f;
                a.Speed = a.Walk * 0.7f;
                a.Moving = true;
                a.Face = this[1 - i].Pos;
            }
        }

        private static void Run(MeetPet a, Vector2 to, float speed)
        {
            a.Goal = to;
            a.Speed = speed;
            a.Moving = true;
            a.Face = to;
        }

        /// <summary>Chạy trốn: vòng quanh bãi theo chiều `side`, lệch ra xa bé đuổi, không ra khỏi bãi.</summary>
        private Vector2 Flee(Vector2 me, Vector2 from, float side)
        {
            Vector2 r = me - _field;
            float len = r.Length();
            Vector2 outward = len > 0.05f ? r / len : new Vector2(1f, 0f), around = new Vector2(-outward.Y, outward.X) * side, away = Dir(me - from);
            float rim = (len / FieldRadius - 0.65f) * 2.2f;   // gần mép thì lượn vào trong, gần giữa thì dạt ra
            Vector2 d = Dir(around + away * 0.55f - outward * rim);
            Vector2 to = me + d * 1.1f, off = to - _field;
            return off.Length() > FieldRadius ? _field + Dir(off) * FieldRadius : to;
        }

        /// <summary>Chỗ `a` đứng bên má `b` để liếm, phía nào gần thì sang phía đó.</summary>
        private static Vector2 Side(MeetPet a, MeetPet b, float far)
        {
            Vector2 d = Dir(a.Pos - b.Pos), s = new Vector2(-d.Y, d.X);
            return b.Pos + Dir(d + s * 0.35f) * far;
        }

        private Vector2 InField(Vector2 p, float margin)
        {
            Vector2 d = p - _field;
            float max = FieldRadius - margin;
            return d.Length() > max ? _field + Dir(d) * max : p;
        }

        private static float Cross(Vector2 a, Vector2 b) => a.X * b.Y - a.Y * b.X;

        private static Vector2 Dir(Vector2 v)
        {
            float l = v.Length();
            return l > 1e-4f ? v / l : new Vector2(1f, 0f);
        }
    }
}
