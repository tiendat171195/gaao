using System;
using System.Collections.Generic;
using Microsoft.Data.Sqlite;
using PawAI.Core;
using PawAI.Online;

namespace PawAI.Server
{
    public enum KnockResult { Ok, NotFriends, GateOpen, TooSoon, TooManySent, TooManyWaiting }

    /// <summary>
    /// Cổng vườn (G116): mỗi người 1 dòng đóng / mở, và các lời xin qua chơi lúc cổng đóng. Giờ giấc theo đồng hồ máy chủ: chỉnh giờ điện thoại không kéo dài được lời mời.
    /// Dat 2/1: "Nếu đóng cổng thì ai muốn qua chơi phải request vào hộp thư", "Mỗi lần request hiệu lực 15p, nếu dc approve mà vào sau thời gian đó thì invite mất hiệu lực".
    /// </summary>
    public sealed partial class GameStore
    {
        private const string GateSchema = @"
CREATE TABLE IF NOT EXISTS gates (
  player_id TEXT PRIMARY KEY REFERENCES players(id),
  open INTEGER NOT NULL,
  changed_ms INTEGER NOT NULL
);
CREATE TABLE IF NOT EXISTS visit_asks (
  from_id TEXT NOT NULL REFERENCES players(id),
  to_id TEXT NOT NULL REFERENCES players(id),
  asked_ms INTEGER NOT NULL,
  state INTEGER NOT NULL,
  answered_ms INTEGER NOT NULL DEFAULT 0,
  PRIMARY KEY (from_id, to_id)
);
CREATE INDEX IF NOT EXISTS visit_asks_to ON visit_asks(to_id);";

        /// <summary>Về nhà muộn nhất bấy nhiêu phút sau lúc cổng đóng / lời mời hết hạn thì buổi chơi vẫn được tính điểm thân.</summary>
        private const long LateMs = 60 * 60000L;

        /// <summary>Cổng chưa ai đụng tới = mở, như trước khi có cổng.</summary>
        public bool GateOpen(string id)
        {
            lock (_gate)
                using (SqliteConnection db = Open()) return GateOpen(db, null, id);
        }

        private static bool GateOpen(SqliteConnection db, SqliteTransaction tx, string id) => Scalar(db, tx, "SELECT COUNT(*) FROM gates WHERE player_id = $id AND open = 0", ("$id", id)) == 0;

        /// <summary>Đóng / mở cổng. Mở ra thì ai cũng vào được nên các lời xin không cần nữa: xóa, và trả về những người cần biết.</summary>
        public List<string> SetGate(string id, bool open, DateTime now)
        {
            var told = new List<string>();
            lock (_gate)
                using (SqliteConnection db = Open())
                using (SqliteTransaction tx = db.BeginTransaction())
                {
                    Exec(db, tx, @"INSERT INTO gates (player_id, open, changed_ms) VALUES ($id, $o, $ms)
                                   ON CONFLICT(player_id) DO UPDATE SET changed_ms = CASE WHEN open = $o THEN changed_ms ELSE $ms END, open = $o",
                         ("$id", id), ("$o", open ? 1 : 0), ("$ms", NetProto.ToMs(now)));
                    if (open)
                    {
                        using (SqliteCommand cmd = Cmd(db, tx, "SELECT from_id FROM visit_asks WHERE to_id = $id AND state = 1 AND asked_ms > $ms", ("$id", id), ("$ms", Live(now))))
                        using (SqliteDataReader d = cmd.ExecuteReader())
                            while (d.Read()) told.Add(d.GetString(0));
                        Exec(db, tx, "DELETE FROM visit_asks WHERE to_id = $id", ("$id", id));
                    }
                    tx.Commit();
                }
            return told;
        }

        /// <summary>Lời xin gửi sau mốc này thì còn hiệu lực (suy ngược từ VisitRules.EndsMs).</summary>
        private static long Live(DateTime now) => NetProto.ToMs(now) - (VisitRules.EndsMs(0L, 0L));

        /// <summary>Xin qua chơi lúc cổng đóng. Đang có lời xin còn hiệu lực thì giữ nguyên, không tính lại 15 phút.</summary>
        public KnockResult Knock(string me, string owner, DateTime now)
        {
            long ms = NetProto.ToMs(now), live = Live(now);
            lock (_gate)
                using (SqliteConnection db = Open())
                using (SqliteTransaction tx = db.BeginTransaction())
                {
                    if (!Friends(db, tx, me, owner)) return KnockResult.NotFriends;
                    if (GateOpen(db, tx, owner)) return KnockResult.GateOpen;
                    if (ReadAsk(db, tx, me, owner, out long asked, out VisitAskState state, out long answered))
                    {
                        if (asked > live && (state == VisitAskState.Waiting || state == VisitAskState.Yes)) return KnockResult.Ok;
                        if (state == VisitAskState.No && ms < answered + VisitRules.AgainMinutes * 60000L || state == VisitAskState.None && ms < answered + 60000L) return KnockResult.TooSoon;
                    }
                    if (Scalar(db, tx, "SELECT COUNT(*) FROM visit_asks WHERE from_id = $me AND state = 1 AND asked_ms > $ms", ("$me", me), ("$ms", live)) >= VisitRules.MaxSent) return KnockResult.TooManySent;
                    if (Scalar(db, tx, "SELECT COUNT(*) FROM visit_asks WHERE to_id = $o AND state = 1 AND asked_ms > $ms", ("$o", owner), ("$ms", live)) >= VisitRules.MaxWaiting) return KnockResult.TooManyWaiting;
                    Exec(db, tx, "DELETE FROM visit_asks WHERE asked_ms < $old", ("$old", ms - 86400000L));
                    Exec(db, tx, "INSERT INTO visit_asks (from_id, to_id, asked_ms, state) VALUES ($me, $o, $ms, 1) ON CONFLICT(from_id, to_id) DO UPDATE SET asked_ms = $ms, state = 1, answered_ms = 0",
                         ("$me", me), ("$o", owner), ("$ms", ms));
                    tx.Commit();
                    return KnockResult.Ok;
                }
        }

        private static bool ReadAsk(SqliteConnection db, SqliteTransaction tx, string from, string to, out long asked, out VisitAskState state, out long answered)
        {
            asked = answered = 0;
            state = VisitAskState.None;
            using (SqliteCommand cmd = Cmd(db, tx, "SELECT asked_ms, state, answered_ms FROM visit_asks WHERE from_id = $f AND to_id = $t", ("$f", from), ("$t", to)))
            using (SqliteDataReader d = cmd.ExecuteReader())
            {
                if (!d.Read()) return false;
                asked = d.GetInt64(0);
                state = (VisitAskState)d.GetInt32(1);
                answered = d.GetInt64(2);
                return true;
            }
        }

        /// <summary>Rút lời xin đang chờ (hoặc thôi không qua nữa). true = có lời xin để rút.</summary>
        public bool CancelKnock(string me, string owner, DateTime now)
        {
            lock (_gate)
                using (SqliteConnection db = Open())
                    return Exec(db, null, "UPDATE visit_asks SET state = 0, answered_ms = $ms WHERE from_id = $me AND to_id = $o AND state IN (1, 2)", ("$me", me), ("$o", owner), ("$ms", NetProto.ToMs(now))) > 0;
        }

        /// <summary>Chủ vườn trả lời. false = lời xin này không còn (đã hết 15 phút, đã rút).</summary>
        public bool AnswerKnock(string me, string from, bool yes, DateTime now)
        {
            lock (_gate)
                using (SqliteConnection db = Open())
                    return Exec(db, null, "UPDATE visit_asks SET state = $s, answered_ms = $ms WHERE from_id = $f AND to_id = $me AND state = 1 AND asked_ms > $live",
                                ("$s", yes ? (int)VisitAskState.Yes : (int)VisitAskState.No), ("$ms", NetProto.ToMs(now)), ("$f", from), ("$me", me), ("$live", Live(now))) > 0;
        }

        /// <summary>Lúc này `guest` bước vào vườn của `owner` được không: là bạn, và cổng mở hoặc đã được cho qua mà chưa quá 15 phút từ lúc xin.</summary>
        public bool MayVisit(string guest, string owner, DateTime now, out bool friends)
        {
            lock (_gate)
                using (SqliteConnection db = Open())
                {
                    friends = Friends(db, null, guest, owner);
                    if (!friends) return false;
                    return GateOpen(db, null, owner) || ReadAsk(db, null, guest, owner, out long asked, out VisitAskState state, out long answered) && state == VisitAskState.Yes && NetProto.ToMs(now) < VisitRules.EndsMs(asked, answered);
                }
        }

        /// <summary>Buổi chơi vừa xong có tính điểm thân không: cổng đang mở, mới đóng chưa lâu, hoặc vừa rồi có lời mời.</summary>
        public bool VisitCounts(string guest, string owner, DateTime now)
        {
            long ms = NetProto.ToMs(now);
            lock (_gate)
                using (SqliteConnection db = Open())
                    return GateOpen(db, null, owner) || Scalar(db, null, "SELECT changed_ms FROM gates WHERE player_id = $id", ("$id", owner)) > ms - LateMs
                        || ReadAsk(db, null, guest, owner, out long asked, out VisitAskState state, out long answered) && state == VisitAskState.Yes && ms < VisitRules.EndsMs(asked, answered) + LateMs;
        }

        /// <summary>Điểm thân của 2 người (0 = không phải bạn).</summary>
        public int BondPoints(string x, string y)
        {
            lock (_gate)
                using (SqliteConnection db = Open()) return x == null || y == null ? 0 : (int)Scalar(db, null, "SELECT COALESCE((SELECT bond FROM friends WHERE " + PairWhere + "), 0)", ("$x", x), ("$y", y));
        }

        /// <summary>Thẻ bé người này gửi lên lần cuối (null = chưa có bé).</summary>
        public FriendPet PetCard(string id)
        {
            lock (_gate)
                using (SqliteConnection db = Open())
                {
                    string data = Text(db, "SELECT data FROM pet_cards WHERE player_id = $id", ("$id", id));
                    return data == null ? null : NetProto.Read<FriendPet>(data);
                }
        }

        /// <summary>Điền phần cổng vườn vào danh sách bạn: cổng nhà mình, ai đang xin qua, cổng từng nhà bạn, lời xin mình đã gửi.</summary>
        private static void FillGates(SqliteConnection db, string me, FriendsReply r, DateTime now)
        {
            long ms = NetProto.ToMs(now);
            int Left(long asked, long answered) => (int)Math.Max(0L, (VisitRules.EndsMs(asked, answered) - ms + 999L) / 1000L);
            r.GateOpen = GateOpen(db, null, me);
            r.Visits = new List<VisitAsk>();
            using (SqliteCommand cmd = Cmd(db, null, @"SELECT q.from_id, p.name, c.data, q.asked_ms, q.answered_ms FROM visit_asks q JOIN players p ON p.id = q.from_id
                                                       LEFT JOIN pet_cards c ON c.player_id = q.from_id WHERE q.to_id = $me AND q.state = 1 AND q.asked_ms > $live ORDER BY q.asked_ms", ("$me", me), ("$live", Live(now))))
            using (SqliteDataReader d = cmd.ExecuteReader())
                while (d.Read())
                    r.Visits.Add(new VisitAsk
                    {
                        Id = d.GetString(0), Name = d.GetString(1), PetName = d.IsDBNull(2) ? null : NetProto.Read<FriendPet>(d.GetString(2))?.Ticket?.PetName, LeftSeconds = Left(d.GetInt64(3), d.GetInt64(4)),
                    });
            foreach (FriendInfo f in r.Friends)
            {
                f.GateOpen = GateOpen(db, null, f.Id);
                if (f.GateOpen == true || !ReadAsk(db, null, me, f.Id, out long asked, out VisitAskState state, out long answered)) continue;
                int left = Left(asked, answered);
                if (state == VisitAskState.No && ms < answered + VisitRules.AgainMinutes * 60000L) left = (int)((answered + VisitRules.AgainMinutes * 60000L - ms + 999L) / 1000L);   // còn bao lâu mới xin lại được
                else if (left == 0 || state == VisitAskState.None || state == VisitAskState.No) continue;
                f.Ask = (int)state;
                f.AskLeft = left;
            }
        }
    }
}
