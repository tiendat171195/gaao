using System;
using System.Collections.Generic;
using System.Text;
using System.Security.Cryptography;
using Microsoft.Data.Sqlite;
using PawAI.Core;
using PawAI.Online;

namespace PawAI.Server
{
    public enum AddFriendResult { Ok, AlreadyFriends, Self, NotFound, Full, TooManySent }

    /// <summary>
    /// Bạn bè trên SQLite (G103): mã kết bạn, lời mời, cặp bạn + điểm thân, tin nhắn, bé của mỗi người (để bạn qua thăm lúc vắng).
    /// Cặp bạn lưu 1 dòng với a &lt; b. Hủy bạn / chặn là xóa luôn tin nhắn của 2 người.
    /// </summary>
    public sealed partial class GameStore
    {
        private const string FriendSchema = @"
CREATE TABLE IF NOT EXISTS friend_codes (
  player_id TEXT PRIMARY KEY REFERENCES players(id),
  code TEXT NOT NULL UNIQUE
);
CREATE TABLE IF NOT EXISTS friend_requests (
  from_id TEXT NOT NULL REFERENCES players(id),
  to_id TEXT NOT NULL REFERENCES players(id),
  created_ms INTEGER NOT NULL,
  PRIMARY KEY (from_id, to_id)
);
CREATE INDEX IF NOT EXISTS friend_requests_to ON friend_requests(to_id);
CREATE TABLE IF NOT EXISTS friends (
  a_id TEXT NOT NULL REFERENCES players(id),
  b_id TEXT NOT NULL REFERENCES players(id),
  created_ms INTEGER NOT NULL,
  bond INTEGER NOT NULL DEFAULT 0,
  bond_day INTEGER NOT NULL DEFAULT 0,
  bond_gain INTEGER NOT NULL DEFAULT 0,
  PRIMARY KEY (a_id, b_id)
);
CREATE INDEX IF NOT EXISTS friends_b ON friends(b_id);
CREATE TABLE IF NOT EXISTS friend_blocks (
  player_id TEXT NOT NULL REFERENCES players(id),
  blocked_id TEXT NOT NULL REFERENCES players(id),
  PRIMARY KEY (player_id, blocked_id)
);
CREATE TABLE IF NOT EXISTS messages (
  id INTEGER PRIMARY KEY AUTOINCREMENT,
  from_id TEXT NOT NULL REFERENCES players(id),
  to_id TEXT NOT NULL REFERENCES players(id),
  kind INTEGER NOT NULL DEFAULT 0,
  text TEXT NOT NULL,
  created_ms INTEGER NOT NULL,
  seen INTEGER NOT NULL DEFAULT 0
);
CREATE INDEX IF NOT EXISTS messages_pair ON messages(from_id, to_id, id);
CREATE INDEX IF NOT EXISTS messages_unread ON messages(to_id, seen);
CREATE TABLE IF NOT EXISTS pet_cards (
  player_id TEXT PRIMARY KEY REFERENCES players(id),
  data TEXT NOT NULL,
  updated_ms INTEGER NOT NULL
);";

        private const string PairWhere = "a_id = MIN($x, $y) AND b_id = MAX($x, $y)";

        /// <summary>Mã kết bạn của người này (lần đầu hỏi thì tạo). Mã chỉ để tìm nhau, không đăng nhập được.</summary>
        public string FriendCode(string id)
        {
            lock (_gate)
                using (SqliteConnection db = Open())
                {
                    string have = Text(db, "SELECT code FROM friend_codes WHERE player_id = $id", ("$id", id));
                    for (int tries = 0; tries < 8 && have == null; tries++)
                    {
                        var sb = new StringBuilder(FriendRules.CodeLength);
                        for (int i = 0; i < FriendRules.CodeLength; i++) sb.Append(NetProto.CodeAlphabet[RandomNumberGenerator.GetInt32(NetProto.CodeAlphabet.Length)]);
                        if (Exec(db, null, "INSERT OR IGNORE INTO friend_codes (player_id, code) VALUES ($id, $c)", ("$id", id), ("$c", sb.ToString())) > 0) have = sb.ToString();
                    }
                    return have ?? throw new InvalidOperationException("Không tạo được mã kết bạn");
                }
        }

        public bool AreFriends(string x, string y)
        {
            lock (_gate)
                using (SqliteConnection db = Open()) return Friends(db, null, x, y);
        }

        private static bool Friends(SqliteConnection db, SqliteTransaction tx, string x, string y) =>
            x != null && y != null && Scalar(db, tx, "SELECT COUNT(*) FROM friends WHERE " + PairWhere, ("$x", x), ("$y", y)) > 0;

        /// <summary>
        /// Mời kết bạn bằng mã. Họ đã mời mình trước thì thành bạn luôn (`friends` = true). Bị chặn cũng trả NotFound: không để lộ là bị chặn.
        /// </summary>
        public AddFriendResult AddFriend(string me, string code, DateTime now, out string other, out bool friends)
        {
            other = null;
            friends = false;
            lock (_gate)
                using (SqliteConnection db = Open())
                using (SqliteTransaction tx = db.BeginTransaction())
                {
                    string id = null;
                    using (SqliteCommand cmd = Cmd(db, tx, "SELECT player_id FROM friend_codes WHERE code = $c", ("$c", code)))
                        id = cmd.ExecuteScalar() as string;
                    if (id == null) return AddFriendResult.NotFound;
                    if (id == me) return AddFriendResult.Self;
                    if (Friends(db, tx, me, id)) return AddFriendResult.AlreadyFriends;
                    if (Scalar(db, tx, "SELECT COUNT(*) FROM friend_blocks WHERE player_id = $o AND blocked_id = $me", ("$o", id), ("$me", me)) > 0) return AddFriendResult.NotFound;
                    if (FriendCount(db, tx, me) >= FriendRules.MaxFriends) return AddFriendResult.Full;
                    Exec(db, tx, "DELETE FROM friend_blocks WHERE player_id = $me AND blocked_id = $o", ("$o", id), ("$me", me));   // tự mời lại người mình từng chặn = bỏ chặn
                    other = id;
                    if (Scalar(db, tx, "SELECT COUNT(*) FROM friend_requests WHERE from_id = $o AND to_id = $me", ("$o", id), ("$me", me)) > 0)
                    {
                        if (FriendCount(db, tx, id) >= FriendRules.MaxFriends) return AddFriendResult.Full;
                        Befriend(db, tx, me, id, now);
                        friends = true;
                    }
                    else
                    {
                        if (Scalar(db, tx, "SELECT COUNT(*) FROM friend_requests WHERE from_id = $me", ("$me", me)) >= FriendRules.MaxSent) return AddFriendResult.TooManySent;
                        Exec(db, tx, "INSERT OR IGNORE INTO friend_requests (from_id, to_id, created_ms) VALUES ($me, $o, $ms)", ("$me", me), ("$o", id), ("$ms", NetProto.ToMs(now)));
                    }
                    tx.Commit();
                    return AddFriendResult.Ok;
                }
        }

        /// <summary>Nhận lời mời của `from`. false = không có lời mời này, hoặc 1 trong 2 người đã đủ bạn (`full`).</summary>
        public bool AcceptFriend(string me, string from, DateTime now, out bool full)
        {
            full = false;
            lock (_gate)
                using (SqliteConnection db = Open())
                using (SqliteTransaction tx = db.BeginTransaction())
                {
                    if (Scalar(db, tx, "SELECT COUNT(*) FROM friend_requests WHERE from_id = $o AND to_id = $me", ("$o", from), ("$me", me)) == 0) return false;
                    full = FriendCount(db, tx, me) >= FriendRules.MaxFriends || FriendCount(db, tx, from) >= FriendRules.MaxFriends;
                    if (full) return false;
                    Befriend(db, tx, me, from, now);
                    tx.Commit();
                    return true;
                }
        }

        private static long FriendCount(SqliteConnection db, SqliteTransaction tx, string id) =>
            Scalar(db, tx, "SELECT COUNT(*) FROM friends WHERE a_id = $id OR b_id = $id", ("$id", id));

        private static void Befriend(SqliteConnection db, SqliteTransaction tx, string x, string y, DateTime now)
        {
            Exec(db, tx, "INSERT OR IGNORE INTO friends (a_id, b_id, created_ms) VALUES (MIN($x, $y), MAX($x, $y), $ms)", ("$x", x), ("$y", y), ("$ms", NetProto.ToMs(now)));
            Exec(db, tx, "DELETE FROM friend_requests WHERE (from_id = $x AND to_id = $y) OR (from_id = $y AND to_id = $x)", ("$x", x), ("$y", y));
        }

        /// <summary>Hủy bạn / từ chối lời mời / rút lời mời (gì đang có giữa 2 người thì xóa). `block` = chặn luôn. true nếu có thay đổi.</summary>
        public bool RemoveFriend(string me, string other, bool block)
        {
            lock (_gate)
                using (SqliteConnection db = Open())
                using (SqliteTransaction tx = db.BeginTransaction())
                {
                    if (Scalar(db, tx, "SELECT COUNT(*) FROM players WHERE id = $o", ("$o", other)) == 0 || me == other) return false;
                    int n = Exec(db, tx, "DELETE FROM friends WHERE " + PairWhere, ("$x", me), ("$y", other));
                    n += Exec(db, tx, "DELETE FROM friend_requests WHERE (from_id = $x AND to_id = $y) OR (from_id = $y AND to_id = $x)", ("$x", me), ("$y", other));
                    Exec(db, tx, "DELETE FROM messages WHERE (from_id = $x AND to_id = $y) OR (from_id = $y AND to_id = $x)", ("$x", me), ("$y", other));
                    Exec(db, tx, "DELETE FROM visit_asks WHERE (from_id = $x AND to_id = $y) OR (from_id = $y AND to_id = $x)", ("$x", me), ("$y", other));
                    if (block && n > 0) n += Exec(db, tx, "INSERT OR IGNORE INTO friend_blocks (player_id, blocked_id) VALUES ($x, $y)", ("$x", me), ("$y", other));
                    tx.Commit();
                    return n > 0;
                }
        }

        /// <summary>Danh sách bạn + lời mời của `me` (Online do PvpHub điền).</summary>
        public FriendsReply FriendsOf(string me, DateTime now)
        {
            var r = new FriendsReply { Code = FriendCode(me) };
            int day = GameDay.Of(now);
            const string cols = "p.id, p.name, p.elo, p.seen_ms, c.data";
            lock (_gate)
                using (SqliteConnection db = Open())
                {
                    using (SqliteCommand cmd = Cmd(db, null, "SELECT " + cols + @", f.bond, f.bond_day, f.bond_gain,
                            (SELECT COUNT(*) FROM messages m WHERE m.from_id = p.id AND m.to_id = $me AND m.seen = 0)
                            FROM friends f JOIN players p ON p.id = CASE WHEN f.a_id = $me THEN f.b_id ELSE f.a_id END
                            LEFT JOIN pet_cards c ON c.player_id = p.id WHERE f.a_id = $me OR f.b_id = $me ORDER BY f.created_ms", ("$me", me)))
                    using (SqliteDataReader d = cmd.ExecuteReader())
                        while (d.Read())
                        {
                            FriendInfo f = ReadInfo(d);
                            f.Bond = d.GetInt32(5);
                            f.BondToday = d.GetInt32(6) == day ? d.GetInt32(7) : 0;
                            f.Unread = d.GetInt32(8);
                            r.Friends.Add(f);
                        }
                    foreach (FriendInfo f in r.Friends)
                    {
                        List<FriendLine> last = Lines(db, me, f.Id, 1);
                        f.Last = last.Count > 0 ? last[0] : null;
                    }
                    foreach ((List<FriendInfo> list, string mine, string theirs) in new[] { (r.Requests, "to_id", "from_id"), (r.Sent, "from_id", "to_id") })
                        using (SqliteCommand cmd = Cmd(db, null, "SELECT " + cols + " FROM friend_requests q JOIN players p ON p.id = q." + theirs +
                                                                 " LEFT JOIN pet_cards c ON c.player_id = p.id WHERE q." + mine + " = $me ORDER BY q.created_ms DESC LIMIT 50", ("$me", me)))
                        using (SqliteDataReader d = cmd.ExecuteReader())
                            while (d.Read()) list.Add(ReadInfo(d));
                    FillGates(db, me, r, now);
                }
            return r;
        }

        private static FriendInfo ReadInfo(SqliteDataReader d) => new FriendInfo
        {
            Id = d.GetString(0),
            Name = d.GetString(1),
            Elo = d.GetInt32(2),
            SeenMs = d.GetInt64(3),
            Pet = d.IsDBNull(4) ? null : NetProto.Read<FriendPet>(d.GetString(4)),
        };

        /// <summary>null = xóa (bé mất, chưa có bé mới).</summary>
        public void PutPet(string me, FriendPet pet, DateTime now)
        {
            lock (_gate)
                using (SqliteConnection db = Open())
                    if (pet == null) Exec(db, null, "DELETE FROM pet_cards WHERE player_id = $id", ("$id", me));
                    else Exec(db, null, "INSERT INTO pet_cards (player_id, data, updated_ms) VALUES ($id, $d, $ms) ON CONFLICT(player_id) DO UPDATE SET data = $d, updated_ms = $ms",
                              ("$id", me), ("$d", NetProto.Write(pet)), ("$ms", NetProto.ToMs(now)));
        }

        // ------------------------------------------------------------------ tin nhắn

        /// <summary>Các tin gần nhất của 2 người, cũ trước; đánh dấu đã đọc.</summary>
        public FriendChat Chat(string me, string other)
        {
            lock (_gate)
                using (SqliteConnection db = Open())
                {
                    Exec(db, null, "UPDATE messages SET seen = 1 WHERE from_id = $o AND to_id = $me AND seen = 0", ("$o", other), ("$me", me));
                    return new FriendChat { Lines = Lines(db, me, other, 100) };
                }
        }

        private static List<FriendLine> Lines(SqliteConnection db, string me, string other, int count)
        {
            var list = new List<FriendLine>();
            using (SqliteCommand cmd = Cmd(db, null, @"SELECT id, from_id, kind, text, created_ms FROM messages WHERE (from_id = $x AND to_id = $y) OR (from_id = $y AND to_id = $x)
                                                       ORDER BY id DESC LIMIT $n", ("$x", me), ("$y", other), ("$n", count)))
            using (SqliteDataReader d = cmd.ExecuteReader())
                while (d.Read()) list.Add(new FriendLine { Id = d.GetInt64(0), Mine = d.GetString(1) == me, Kind = d.GetInt32(2), Text = d.GetString(3), Ms = d.GetInt64(4) });
            list.Reverse();
            return list;
        }

        /// <summary>Người này vừa nhắn bao nhiêu tin trong 1 phút qua (chống spam).</summary>
        public int RecentLines(string from, DateTime now)
        {
            lock (_gate)
                using (SqliteConnection db = Open())
                    return (int)Scalar(db, null, "SELECT COUNT(*) FROM messages WHERE from_id = $f AND kind = 0 AND created_ms > $ms", ("$f", from), ("$ms", NetProto.ToMs(now) - 60000));
        }

        /// <summary>Ghi 1 tin (Mine = false: bản gửi cho người nhận). Chỉ giữ LinesKept tin gần nhất của cặp này. null nếu 2 người không còn là bạn.</summary>
        public FriendLine AddLine(string from, string to, FriendLineKind kind, string text, DateTime now)
        {
            lock (_gate)
                using (SqliteConnection db = Open())
                using (SqliteTransaction tx = db.BeginTransaction())
                {
                    if (!Friends(db, tx, from, to)) return null;
                    long ms = NetProto.ToMs(now);
                    Exec(db, tx, "INSERT INTO messages (from_id, to_id, kind, text, created_ms) VALUES ($f, $t, $k, $x, $ms)", ("$f", from), ("$t", to), ("$k", (int)kind), ("$x", text), ("$ms", ms));
                    long id = Scalar(db, tx, "SELECT last_insert_rowid()");
                    Exec(db, tx, @"DELETE FROM messages WHERE id IN (SELECT id FROM messages WHERE (from_id = $x AND to_id = $y) OR (from_id = $y AND to_id = $x)
                                   ORDER BY id DESC LIMIT -1 OFFSET $n)", ("$x", from), ("$y", to), ("$n", FriendRules.LinesKept));
                    tx.Commit();
                    return new FriendLine { Id = id, Kind = (int)kind, Text = text, Ms = ms };
                }
        }

        /// <summary>1 buổi qua thăm: cộng điểm thân theo FriendRules (có mức tối đa mỗi ngày game). -1 = không phải bạn.</summary>
        public int AddBond(string me, string other, VisitReport visit, DateTime now)
        {
            int day = GameDay.Of(now);
            lock (_gate)
                using (SqliteConnection db = Open())
                using (SqliteTransaction tx = db.BeginTransaction())
                {
                    if (!Friends(db, tx, me, other)) return -1;
                    int today = (int)Scalar(db, tx, "SELECT CASE WHEN bond_day = $d THEN bond_gain ELSE 0 END FROM friends WHERE " + PairWhere, ("$x", me), ("$y", other), ("$d", day));
                    int gain = FriendRules.Gain(visit, today);
                    Exec(db, tx, "UPDATE friends SET bond = bond + $g, bond_day = $d, bond_gain = $t WHERE " + PairWhere, ("$x", me), ("$y", other), ("$g", gain), ("$d", day), ("$t", today + gain));
                    tx.Commit();
                    return gain;
                }
        }

        private static string Text(SqliteConnection db, string sql, params (string, object)[] args)
        {
            using (SqliteCommand cmd = Cmd(db, null, sql, args)) return cmd.ExecuteScalar() as string;
        }
    }
}
