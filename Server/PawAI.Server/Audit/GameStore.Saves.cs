using System;
using System.Collections.Generic;
using Microsoft.Data.Sqlite;
using PawAI.Core;
using PawAI.Online;

namespace PawAI.Server
{
    public enum PutResult
    {
        Ok = 0,

        /// <summary>Bản mới nhất do bản game cũ gửi, số bản không khớp (luật cũ: máy đang giữ tài khoản ghi đè ở lần sau).</summary>
        Stale = 1,

        /// <summary>Bản mới nhất thuộc 1 mạch chơi khác (khôi phục bản sao lưu cũ của điện thoại, 2 máy): máy phải tải về, không được ghi đè.</summary>
        Forked = 2,
    }

    public sealed class AuditRow
    {
        public long Id, AtMs;
        public string PlayerId, Fact;
        public bool Fixed;
    }

    /// <summary>Lưu game, sổ cái và nhật ký kiểm (GDD G105).</summary>
    public sealed partial class GameStore
    {
        private const string AuditSchema = @"
CREATE TABLE IF NOT EXISTS ledgers (
  player_id TEXT PRIMARY KEY REFERENCES players(id),
  data TEXT NOT NULL,
  updated_ms INTEGER NOT NULL
);
CREATE TABLE IF NOT EXISTS audits (
  id INTEGER PRIMARY KEY AUTOINCREMENT,
  player_id TEXT NOT NULL,
  at_ms INTEGER NOT NULL,
  fixed INTEGER NOT NULL,
  fact TEXT NOT NULL
);
CREATE INDEX IF NOT EXISTS audits_player ON audits(player_id);
CREATE TABLE IF NOT EXISTS spare_saves (
  player_id TEXT NOT NULL,
  at_ms INTEGER NOT NULL,
  why TEXT NOT NULL,
  data TEXT NOT NULL
);
CREATE INDEX IF NOT EXISTS spare_player ON spare_saves(player_id);
CREATE INDEX IF NOT EXISTS matches_a ON matches(a_id, ended_ms);
CREATE INDEX IF NOT EXISTS matches_b ON matches(b_id, ended_ms);";

        /// <summary>Người được tin: lần gửi sau nhận nguyên số máy đang có làm mốc.</summary>
        public const string Trust = "trust";

        private const int KeepDays = 30, KeepSpares = 3;

        private static void OpenAudit(SqliteConnection db)
        {
            Exec(db, AuditSchema);
            if (Scalar(db, null, "SELECT COUNT(*) FROM pragma_table_info('saves') WHERE name = 'upload_id'") == 0)   // file dữ liệu có từ trước
                Exec(db, "ALTER TABLE saves ADD COLUMN upload_id TEXT;");
        }

        /// <summary>Bản lưu mới nhất (Revision 0 + Data null nếu chưa từng lưu).</summary>
        public SaveReply GetSave(string id)
        {
            lock (_gate)
            {
                using (SqliteConnection db = Open())
                using (SqliteCommand cmd = Cmd(db, null, "SELECT revision, data, updated_ms, upload_id FROM saves WHERE player_id = $id", ("$id", id)))
                using (SqliteDataReader r = cmd.ExecuteReader())
                    return r.Read() ? new SaveReply { Revision = r.GetInt64(0), Data = r.GetString(1), UpdatedUtcMs = r.GetInt64(2), Id = r.IsDBNull(3) ? null : r.GetString(3) }
                                    : new SaveReply();
            }
        }

        public void SaveHead(string id, out long revision, out string uploadId)
        {
            lock (_gate)
            {
                using (SqliteConnection db = Open()) Head(db, null, id, out revision, out uploadId);
            }
        }

        private static void Head(SqliteConnection db, SqliteTransaction tx, string id, out long revision, out string uploadId)
        {
            revision = 0;
            uploadId = null;
            using (SqliteCommand cmd = Cmd(db, tx, "SELECT revision, upload_id FROM saves WHERE player_id = $id", ("$id", id)))
            using (SqliteDataReader r = cmd.ExecuteReader())
                if (r.Read())
                {
                    revision = r.GetInt64(0);
                    uploadId = r.IsDBNull(1) ? null : r.GetString(1);
                }
        }

        /// <summary>
        /// Ghi bản lưu mới nếu nó nối tiếp bản mới nhất. `check` chạy trong cùng giao dịch: nhận sổ cái cũ (null = chưa có) + hàm đếm trận thắng, trả sổ cái mới.
        /// `check` = null: chỉ cất (bản game cũ, hoặc không đọc được).
        /// </summary>
        public PutResult PutSave(string id, SavePut put, DateTime now, Func<string, Func<long, int>, AuditResult> check, out long revision, out AuditResult audit)
        {
            audit = null;
            long ms = NetProto.ToMs(now);
            lock (_gate)
            {
                using (SqliteConnection db = Open())
                using (SqliteTransaction tx = db.BeginTransaction())
                {
                    Head(db, tx, id, out long current, out string head);
                    revision = current;
                    bool mine = current == 0 || put.BaseRevision >= current   // lớn hơn = dữ liệu máy chủ vừa được khôi phục từ bản cũ: máy người chơi mới hơn
                                || put.Id != null && head != null && put.Known != null && put.Known.Contains(head);   // lần trước máy chủ nhận rồi mà máy không nghe được trả lời
                    if (!mine)
                    {
                        if (put.Id == null || head == null) return PutResult.Stale;
                        Spare(db, tx, id, put.Data, "fork", ms);
                        Note(db, tx, id, ms, true, "Máy gửi bản cũ hơn bản trên máy chủ: giữ bản trên máy chủ");
                        tx.Commit();
                        return PutResult.Forked;
                    }
                    if (check != null)
                    {
                        string was = Text(db, tx, "SELECT data FROM ledgers WHERE player_id = $id", ("$id", id));
                        audit = check(was, since => (int)Scalar(db, tx, @"SELECT COUNT(*) FROM matches WHERE ended_ms >= $ms AND friendly = 0 AND (a_id = $id AND outcome = 1 OR b_id = $id AND outcome = 2)",
                                                                ("$ms", since), ("$id", id)));
                        if (audit?.Next != null)
                            Exec(db, tx, @"INSERT INTO ledgers (player_id, data, updated_ms) VALUES ($id, $d, $ms) ON CONFLICT(player_id) DO UPDATE SET data = $d, updated_ms = $ms",
                                 ("$id", id), ("$d", audit.Next.Write()), ("$ms", ms));
                        if (audit != null)
                            foreach (string f in audit.Facts) Note(db, tx, id, ms, audit.Fix != null, f);
                        if (audit?.Fix != null) Spare(db, tx, id, put.Data, "fix", ms);
                    }
                    revision = Math.Max(current, put.BaseRevision) + 1;
                    Exec(db, tx, @"INSERT INTO saves (player_id, revision, data, updated_ms, upload_id) VALUES ($id, $rev, $data, $ms, $up)
                                   ON CONFLICT(player_id) DO UPDATE SET revision = $rev, data = $data, updated_ms = $ms, upload_id = $up",
                         ("$id", id), ("$rev", revision), ("$data", put.Data), ("$ms", ms), ("$up", put.Id));
                    tx.Commit();
                    return PutResult.Ok;
                }
            }
        }

        private static void Note(SqliteConnection db, SqliteTransaction tx, string id, long ms, bool wasFixed, string fact) =>
            Exec(db, tx, "INSERT INTO audits (player_id, at_ms, fixed, fact) VALUES ($id, $ms, $f, $t)", ("$id", id), ("$ms", ms), ("$f", wasFixed ? 1 : 0),
                 ("$t", fact.Length > 200 ? fact.Substring(0, 200) : fact));

        /// <summary>Cất bản máy vừa gửi (vài bản gần nhất) để còn lấy lại nếu người chơi bị oan.</summary>
        private static void Spare(SqliteConnection db, SqliteTransaction tx, string id, string data, string why, long ms)
        {
            Exec(db, tx, "INSERT INTO spare_saves (player_id, at_ms, why, data) VALUES ($id, $ms, $w, $d)", ("$id", id), ("$ms", ms), ("$w", why), ("$d", data));
            Exec(db, tx, "DELETE FROM spare_saves WHERE player_id = $id AND rowid NOT IN (SELECT rowid FROM spare_saves WHERE player_id = $id ORDER BY at_ms DESC, rowid DESC LIMIT " + KeepSpares + ")",
                 ("$id", id));
        }

        /// <summary>Dọn nhật ký kiểm và bản cất quá 30 ngày.</summary>
        public void SweepAudits(DateTime now)
        {
            long ms = NetProto.ToMs(now.AddDays(-KeepDays));
            lock (_gate)
            {
                using (SqliteConnection db = Open())
                {
                    Exec(db, null, "DELETE FROM audits WHERE at_ms < $ms", ("$ms", ms));
                    Exec(db, null, "DELETE FROM spare_saves WHERE at_ms < $ms", ("$ms", ms));
                }
            }
        }

        /// <summary>Sổ cái của người chơi. null = chưa kiểm lần nào.</summary>
        public Ledger GetLedger(string id)
        {
            lock (_gate)
            {
                using (SqliteConnection db = Open())
                {
                    string d = Text(db, null, "SELECT data FROM ledgers WHERE player_id = $id", ("$id", id));
                    return d == null || d == Trust ? null : Ledger.Read(d);
                }
            }
        }

        /// <summary>Lần gửi sau của người này: nhận nguyên số máy đang có.</summary>
        public bool TrustNext(string id, DateTime now)
        {
            lock (_gate)
            {
                using (SqliteConnection db = Open())
                {
                    if (Scalar(db, null, "SELECT COUNT(*) FROM players WHERE id = $id", ("$id", id)) == 0) return false;
                    Exec(db, null, "INSERT INTO ledgers (player_id, data, updated_ms) VALUES ($id, $d, $ms) ON CONFLICT(player_id) DO UPDATE SET data = $d, updated_ms = $ms",
                         ("$id", id), ("$d", Trust), ("$ms", NetProto.ToMs(now)));
                    return true;
                }
            }
        }

        /// <summary>Nhật ký kiểm, mới nhất trước (`id` = null: của mọi người).</summary>
        public List<AuditRow> Audits(string id, int max)
        {
            var list = new List<AuditRow>();
            lock (_gate)
            {
                using (SqliteConnection db = Open())
                using (SqliteCommand cmd = Cmd(db, null, "SELECT id, player_id, at_ms, fixed, fact FROM audits WHERE $id IS NULL OR player_id = $id ORDER BY id DESC LIMIT $n", ("$id", id), ("$n", max)))
                using (SqliteDataReader r = cmd.ExecuteReader())
                    while (r.Read()) list.Add(new AuditRow { Id = r.GetInt64(0), PlayerId = r.GetString(1), AtMs = r.GetInt64(2), Fixed = r.GetInt64(3) != 0, Fact = r.GetString(4) });
            }
            return list;
        }

        private static string Text(SqliteConnection db, SqliteTransaction tx, string sql, params (string, object)[] args)
        {
            using (SqliteCommand cmd = Cmd(db, tx, sql, args)) return cmd.ExecuteScalar() as string;
        }
    }
}
