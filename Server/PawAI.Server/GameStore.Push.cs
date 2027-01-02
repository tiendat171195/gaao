using System;
using Microsoft.Data.Sqlite;
using PawAI.Core;
using PawAI.Online;

namespace PawAI.Server
{
    /// <summary>1 thông báo sẽ gửi: tới máy nào, ai đang xin, hết hạn lúc nào.</summary>
    public sealed class PushPlan
    {
        public string Owner, Kind, Token, Name;
        public bool Sandbox;
        public int OffsetMinutes, Others;
        public long EndsMs;
    }

    /// <summary>Địa chỉ nhận thông báo đẩy của từng tài khoản + sổ đã gửi (để 1 người bạn xin đi xin lại không làm máy kêu mãi).</summary>
    public sealed partial class GameStore
    {
        private const string PushSchema = @"
CREATE TABLE IF NOT EXISTS push_targets (
  player_id TEXT PRIMARY KEY REFERENCES players(id),
  kind TEXT NOT NULL,
  token TEXT NOT NULL,
  offset_min INTEGER NOT NULL,
  sandbox INTEGER NOT NULL DEFAULT 0,
  at_ms INTEGER NOT NULL
);
CREATE INDEX IF NOT EXISTS push_targets_token ON push_targets(token);
CREATE TABLE IF NOT EXISTS push_log (
  owner_id TEXT NOT NULL,
  from_id TEXT NOT NULL,
  at_ms INTEGER NOT NULL
);
CREATE INDEX IF NOT EXISTS push_log_owner ON push_log(owner_id, at_ms);";

        public void SetPush(string id, PushTarget t, DateTime now)
        {
            lock (_gate)
                using (SqliteConnection db = Open())
                using (SqliteTransaction tx = db.BeginTransaction())
                {
                    Exec(db, tx, "DELETE FROM push_targets WHERE token = $t AND player_id <> $id", ("$t", t.Token), ("$id", id));   // cùng chiếc máy, tài khoản trước không nhận nữa
                    Exec(db, tx, @"INSERT INTO push_targets (player_id, kind, token, offset_min, at_ms) VALUES ($id, $k, $t, $o, $ms)
                                   ON CONFLICT(player_id) DO UPDATE SET sandbox = CASE WHEN token = $t THEN sandbox ELSE 0 END, kind = $k, token = $t, offset_min = $o, at_ms = $ms",
                         ("$id", id), ("$k", t.Kind), ("$t", t.Token), ("$o", t.OffsetMinutes), ("$ms", NetProto.ToMs(now)));
                    tx.Commit();
                }
        }

        /// <summary>Tắt thông báo đẩy (`token` khác null = chỉ khi vẫn là địa chỉ này).</summary>
        public void ClearPush(string id, string token = null)
        {
            lock (_gate)
                using (SqliteConnection db = Open()) Exec(db, null, "DELETE FROM push_targets WHERE player_id = $id AND ($t = '' OR token = $t)", ("$id", id), ("$t", token ?? ""));
        }

        /// <summary>iPhone cài từ Xcode nhận qua cổng thử của Apple: nhớ để lần sau gửi thẳng.</summary>
        public void SetPushSandbox(string id, string token, bool sandbox)
        {
            lock (_gate)
                using (SqliteConnection db = Open()) Exec(db, null, "UPDATE push_targets SET sandbox = $s WHERE player_id = $id AND token = $t", ("$s", sandbox ? 1 : 0), ("$id", id), ("$t", token));
        }

        public bool HasPush(string id)
        {
            lock (_gate)
                using (SqliteConnection db = Open()) return Scalar(db, null, "SELECT COUNT(*) FROM push_targets WHERE player_id = $id", ("$id", id)) > 0;
        }

        /// <summary>Lời xin của `from` còn chờ trả lời thì cho biết gửi gì, tới đâu. null = đã rút, đã trả lời, hết giờ, hoặc chủ vườn không nhận thông báo.</summary>
        public PushPlan PlanPush(string from, string owner, DateTime now)
        {
            lock (_gate)
                using (SqliteConnection db = Open())
                {
                    if (!ReadAsk(db, null, from, owner, out long asked, out VisitAskState state, out long answered) || state != VisitAskState.Waiting) return null;
                    long ends = VisitRules.EndsMs(asked, answered);
                    if (ends - NetProto.ToMs(now) < PushRules.TooLateSeconds * 1000L || GateOpen(db, null, owner)) return null;
                    using (SqliteCommand cmd = Cmd(db, null, "SELECT t.kind, t.token, t.offset_min, t.sandbox, p.name FROM push_targets t JOIN players p ON p.id = $f WHERE t.player_id = $o", ("$f", from), ("$o", owner)))
                    using (SqliteDataReader d = cmd.ExecuteReader())
                    {
                        if (!d.Read()) return null;
                        return new PushPlan
                        {
                            Owner = owner, Kind = d.GetString(0), Token = d.GetString(1), OffsetMinutes = d.GetInt32(2), Sandbox = d.GetInt32(3) != 0, Name = d.GetString(4), EndsMs = ends,
                            Others = (int)Scalar(db, null, "SELECT COUNT(*) FROM visit_asks WHERE to_id = $o AND from_id <> $f AND state = 1 AND asked_ms > $live", ("$o", owner), ("$f", from), ("$live", Live(now))),
                        };
                    }
                }
        }

        /// <summary>Ghi 1 thông báo vào sổ. false = quá số cho phép (<see cref="PushRules"/>), đừng gửi.</summary>
        public bool CountPush(string from, string owner, DateTime now)
        {
            long ms = NetProto.ToMs(now);
            lock (_gate)
                using (SqliteConnection db = Open())
                using (SqliteTransaction tx = db.BeginTransaction())
                {
                    long Since(double minutes, string who) => Scalar(db, tx, "SELECT COUNT(*) FROM push_log WHERE owner_id = $o AND at_ms > $ms AND ($f = '' OR from_id = $f)",
                                                                     ("$o", owner), ("$ms", ms - (long)(minutes * 60000)), ("$f", who));
                    if (Since(PushRules.SameFriendMinutes, from) > 0 || Since(60, "") >= PushRules.MaxPerHour || Since(1440, "") >= PushRules.MaxPerDay) return false;
                    Exec(db, tx, "DELETE FROM push_log WHERE at_ms < $old", ("$old", ms - 2 * 86400000L));
                    Exec(db, tx, "INSERT INTO push_log (owner_id, from_id, at_ms) VALUES ($o, $f, $ms)", ("$o", owner), ("$f", from), ("$ms", ms));
                    tx.Commit();
                    return true;
                }
        }
    }
}
