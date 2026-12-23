using System;
using System.Numerics;

namespace PawAI.Battle
{
    /// <summary>1 tư thế máy quay của trận: nhìn vào 1 điểm trên trục giữa 2 bên, nghiêng xuống, lùi ra.</summary>
    public struct DuelView
    {
        /// <summary>Nghiêng xuống (độ), cách điểm nhìn (m), điểm nhìn cao hơn mặt sân (m), góc mở dọc (độ).</summary>
        public float Pitch, Dist, Height, Fov;

        /// <summary>Xoay thêm quanh sân (độ, dương = ngược chiều kim đồng hồ nhìn từ trên) so với hướng máy.</summary>
        public float Turn;

        /// <summary>Điểm nhìn: 0 = giữa 2 bên, 1 = bé mình.</summary>
        public float ToHero;

        /// <summary>Hướng máy: 0 = theo trục 2 bên như lúc đánh, 1 = từ bé nhìn thẳng về cổng lên tầng.</summary>
        public float ToGate;

        public static DuelView Lerp(in DuelView a, in DuelView b, float t) => new DuelView
        {
            Pitch = a.Pitch + (b.Pitch - a.Pitch) * t, Dist = a.Dist + (b.Dist - a.Dist) * t, Height = a.Height + (b.Height - a.Height) * t, Fov = a.Fov + (b.Fov - a.Fov) * t,
            Turn = a.Turn + (b.Turn - a.Turn) * t, ToHero = a.ToHero + (b.ToHero - a.ToHero) * t, ToGate = a.ToGate + (b.ToGate - a.ToGate) * t,
        };
    }

    /// <summary>
    /// Góc máy diễn của trận Leo tháp (GDD G63; C# thuần, DuelScene đọc mỗi khung hình). Lúc đánh y hệt góc 45° cũ (điều khiển tay không đổi);
    /// chỉ lúc chưa đánh hoặc đã xong mới diễn:
    ///  * ra trận: máy thấp thấy cổng + trời của nhóm tầng, lùi ra cho thấy 2 bên, tới 3 · 2 · 1 thì cất lên góc đánh (xong trước "ĐÁNH!");
    ///  * thắng: bé nhảy về trước cổng (<see cref="Podium"/>), máy hạ xuống trong vòng sân nhìn bé + cổng mở phía sau, bé ở nửa trên màn (thẻ kết quả nằm nửa dưới);
    ///  * thua / hòa: tiến lại gần bé, xoay vòng nếu cần để máy vẫn đứng trong vòng sân và còn thấy đối thủ (<see cref="LoseTurn"/>);
    ///    đối thủ cao lớn (<see cref="Loom"/>) thì máy hạ sát đất nhìn ngửa lên, thấy cả đầu nó phía sau bé.
    /// </summary>
    public static class TowerDuelCam
    {
        public const float FightPitch = 40f, FightHeight = 0.4f, FightFov = 46f;

        /// <summary>Lúc đánh máy nhìn lệch từng này độ so với trục bé → đối thủ (đối thủ nằm phải-trên khung hình). Trận 1vs1 dùng chung.</summary>
        public const float FightTurn = 38f;

        /// <summary>Máy đứng yên ở góc đánh trước "ĐÁNH!" bao lâu (giây): kịp nhìn sân trước khi điều khiển.</summary>
        public const float Settle = 0.2f;

        /// <summary>Đi từ góc đánh tới góc thắng / thua (giây) khi không phải xoay.</summary>
        public const float EndSeconds = 1.5f;

        /// <summary>Phải xoay `turn` độ thì đi lâu hơn (giây) để người chơi không chóng mặt.</summary>
        public static float MoveSeconds(float turn) => EndSeconds * (1f + Math.Min(180f, Math.Abs(turn)) / 260f);

        /// <summary>Lúc thắng máy quay cách tâm sân từng này (m): còn trong vòng đá, đèn + cây quanh viền không che bé.</summary>
        public const float EyeRoom = 4.8f;

        /// <summary>Màn càng hẹp ngang thì lùi càng xa cho đủ 2 bên.</summary>
        public static float Wide(float aspect) => 1f + Clamp(0.56f / Math.Max(0.3f, aspect) - 1f, 0f, 0.5f);

        /// <summary>Hướng đặt cổng lên tầng (rad trên mặt sân): thẳng trước mặt máy quay lúc vào trận.</summary>
        public static float GateAngle(DuelSimulation sim, int me)
        {
            DuelFighter a = sim.Fighters[me], b = sim.Fighters[1 - me];
            return (float)(Math.Atan2(b.Y - a.Y, b.X - a.X) + FightTurn * Math.PI / 180.0);
        }

        /// <summary>
        /// Tư thế → chỗ đặt máy + điểm nhìn, theo khung sân (x, z = mặt sân; y = cao). `mid` = giữa 2 bên, `hero` = bé mình, `gate` = chân cổng,
        /// `facing` = hướng máy lúc đánh trên mặt sân (rad).
        /// </summary>
        public static void Place(in DuelView v, Vector2 mid, Vector2 hero, Vector2 gate, float facing, out Vector3 eye, out Vector3 look)
        {
            double turn = Wrap(Math.Atan2(gate.Y - hero.Y, gate.X - hero.X) - facing);   // xoay theo đường ngắn
            double a = facing + turn * v.ToGate + v.Turn * Math.PI / 180.0, p = v.Pitch * Math.PI / 180.0;
            Vector2 at = Vector2.Lerp(mid, hero, v.ToHero);
            look = new Vector3(at.X, v.Height, at.Y);
            float flat = (float)Math.Cos(p) * v.Dist;
            eye = look + new Vector3(-(float)Math.Cos(a) * flat, (float)Math.Sin(p) * v.Dist, -(float)Math.Sin(a) * flat);
            eye.Y = Math.Max(eye.Y, 0.35f);
        }

        /// <summary>Góc lúc đánh: 2 bên cách nhau `gap` m.</summary>
        public static DuelView Fight(float gap, float aspect) =>
            new DuelView { Pitch = FightPitch, Dist = Clamp(8.5f + gap * 1.15f, 9f, 16f) * Wide(aspect), Height = FightHeight, Fov = FightFov };

        /// <summary>Ra trận ở giây `t`; `vs` = màn VS dài bao lâu, `total` = tới "ĐÁNH!".</summary>
        public static DuelView Intro(float t, float vs, float total, in DuelView fight, float aspect)
        {
            float w = Wide(aspect);
            var near = new DuelView { Pitch = 7f, Dist = 9f * w, Height = 3.1f, Fov = 54f, Turn = -15f };
            var low = new DuelView { Pitch = 12f, Dist = 14.6f * w, Height = 2.3f, Fov = 51f };
            if (t <= vs) return DuelView.Lerp(near, low, EaseOut(t / Math.Max(0.01f, vs)));
            return DuelView.Lerp(low, fight, Smooth((t - vs) / Math.Max(0.01f, total - Settle - vs)));
        }

        /// <summary>Thắng `t` giây trước: `from` = góc lúc vừa xong, `turn` = <see cref="WinTurn"/>.</summary>
        public static DuelView Win(float t, in DuelView from, float aspect, float turn)
        {
            float move = MoveSeconds(turn);
            var hero = new DuelView { Pitch = WinPitch, Dist = WinDist(aspect), Height = -0.1f, Fov = 50f, ToHero = 1f, ToGate = 1f, Turn = 5f * (float)Math.Sin(Math.Max(0f, t - move) * 0.32f) };
            return DuelView.Lerp(from, hero, Smooth(t / move));
        }

        /// <summary>Thắng: máy phải xoay bao nhiêu độ (−180..180) từ hướng đang nhìn `facing` (rad) sang hướng bé → cổng.</summary>
        public static float WinTurn(float facing, Vector2 hero, Vector2 gate) => (float)(Wrap(Math.Atan2(gate.Y - hero.Y, gate.X - hero.X) - facing) * 180.0 / Math.PI);

        private static double Wrap(double a) => a - Math.Floor((a + Math.PI) / (2.0 * Math.PI)) * 2.0 * Math.PI;

        private const float WinPitch = 8f;

        private static float WinDist(float aspect) => 6.4f * (1f + (Wide(aspect) - 1f) * 0.6f);

        /// <summary>Lúc thắng máy quay lùi sau chỗ đứng ăn mừng bao xa trên mặt sân (m).</summary>
        public static float WinBack(float aspect) => WinDist(aspect) * (float)Math.Cos(WinPitch * Math.PI / 180.0);

        /// <summary>
        /// Chỗ bé đứng ăn mừng (toạ độ sân; `gate` = chân cổng): trên đường ra cổng, sao cho máy quay nằm trong vòng sân.
        /// Cột pha lê / cột đèn của luật bãi chắn đường nhìn thì dịch sang bên; `down` = chỗ đối thủ đang nằm (sân 1vs1: nằm lại chứ không tan) cũng tránh ra.
        /// </summary>
        public static void Podium(DuelSimulation sim, float gateX, float gateY, float aspect, out float x, out float y, Vector2? down = null)
        {
            float far = Math.Max(0.1f, Length(gateX, gateY)), gx = gateX / far, gy = gateY / far, back = WinBack(aspect), start = back - EyeRoom, best = float.MaxValue;
            x = gx * start;
            y = gy * start;
            for (int i = 0; i < 13; i++)      // lệch ngang 0, ±0,4 … ±2,4
                for (int j = 0; j < 4; j++)   // gần cổng thêm 0 … 1,2
                {
                    float side = (i + 1) / 2 * (i % 2 == 0 ? 0.4f : -0.4f), up = start + j * 0.4f;
                    float px = gx * up - gy * side, py = gy * up + gx * side, dx = gateX - px, dy = gateY - py, d = Math.Max(0.1f, Length(dx, dy));
                    dx /= d;
                    dy /= d;
                    float ex = px - dx * back, ey = py - dy * back;
                    float cost = Math.Abs(side) + j * 0.3f + Math.Max(0f, 0.9f - Room(sim, ex, ey, px + dx * 0.8f, py + dy * 0.8f)) * 6f + Math.Max(0f, Length(ex, ey) - EyeRoom - 0.15f) * 4f;
                    if (down.HasValue) cost += Math.Max(0f, 1.15f - FromLine(down.Value.X, down.Value.Y, px, py, ex, ey)) * 3f;
                    if (cost >= best - 1e-4f) continue;
                    best = cost;
                    x = px;
                    y = py;
                }
        }

        /// <summary>Đoạn a → b cách vật dựng đứng gần nhất trên sân (cột pha lê, cột đèn) bao nhiêu mét (âm = chạm).</summary>
        public static float Room(DuelSimulation sim, float ax, float ay, float bx, float by)
        {
            float room = 9f;
            foreach (ArenaObstacle o in sim.Pillars) room = Math.Min(room, FromLine(o.X, o.Y, ax, ay, bx, by) - o.Radius);
            foreach (DuelPatch p in sim.Patches)
                if (p.Fixed && p.Kind == DuelHazard.Darkness) room = Math.Min(room, FromLine(p.X, p.Y, ax, ay, bx, by) - 0.25f);
            return room;
        }

        private static float FromLine(float x, float y, float ax, float ay, float bx, float by)
        {
            float vx = bx - ax, vy = by - ay, t = Clamp(((x - ax) * vx + (y - ay) * vy) / Math.Max(1e-4f, vx * vx + vy * vy), 0f, 1f);
            return Length(x - ax - vx * t, y - ay - vy * t);
        }

        private static float Length(float x, float y) => (float)Math.Sqrt(x * x + y * y);

        /// <summary>Đối thủ cao `height` m thì lúc thua máy hạ thấp bao nhiêu phần (0 = nhìn xuống như thường, 1 = ngửa lên hết mức).</summary>
        public static float Loom(float height) => Clamp((height - 1.4f) / 1f, 0f, 1f);

        private static float LosePitch(float loom) => 30f - 20f * loom;

        /// <summary>Lúc thua máy lùi sau bé bao xa trên mặt sân (m): hạ thấp mấy cũng đứng đúng chỗ đó, khỏi lọt ra ngoài vòng sân.</summary>
        private static float LoseBack(float aspect) => 4.94f * (1f + (Wide(aspect) - 1f) * 0.6f);

        /// <summary>Thua / hòa `t` giây trước; `turn` = <see cref="LoseTurn"/> tính lúc vừa xong, `loom` = <see cref="Loom"/> của đối thủ.</summary>
        public static DuelView Lose(float t, in DuelView from, float aspect, float turn, float loom = 0f)
        {
            float move = MoveSeconds(turn);
            var close = new DuelView
            {
                Pitch = LosePitch(loom), Dist = LoseBack(aspect) / (float)Math.Cos(LosePitch(loom) * Math.PI / 180.0), Height = -0.62f + 1.3f * loom, Fov = LoseFov + 8f * loom, ToHero = 1f, Turn = turn + 3f * (float)Math.Sin(Math.Max(0f, t - move) * 0.25f),
            };
            return DuelView.Lerp(from, close, Smooth(t / move));
        }

        private const float LoseFov = 46f;

        /// <summary>Đầu bé cách tâm thân bao xa (m); đối thủ đứng cạnh chừa đầu bé ra thêm bấy nhiêu ngoài nửa thân nó.</summary>
        private const float HeadOut = 0.5f, HeadRoom = 0.35f;

        /// <summary>Hòa: 2 bé đứng cạnh nhau trước cổng, mỗi bé lệch tâm khung hình bấy nhiêu mét.</summary>
        public const float PairSide = 0.5f;

        /// <summary>Thua: đối thủ đi bộ tới cạnh bé cách `far` m mất mấy giây.</summary>
        public static float StrollSeconds(float far) => 0.6f + 0.26f * Math.Max(0f, far);

        /// <summary>Thua: chỗ đối thủ đứng cạnh bé cách bé bao xa về phía sau (m), theo bề ngang nó.</summary>
        private static float Beside(float body) => 0.55f + 1.1f * body;

        /// <summary>
        /// Thua: xoay máy quanh bé bao nhiêu độ + chỗ đối thủ bước tới đứng cạnh bé (`x`, `y`; đã đứng chỗ đẹp thì ở nguyên). Máy phải nằm trong vòng sân
        /// — ngoài đó là cây, đá, đèn —, cột / đối thủ không chắn giữa, đối thủ lọt trọn khung hình và không đi xuyên bé / xuyên cột; góc nào cũng đạt
        /// thì chọn góc phải xoay + đi ít nhất. `facing` = hướng máy đang nhìn trên mặt sân (rad).
        /// </summary>
        public static float LoseTurn(DuelSimulation sim, int me, float facing, float aspect, out float x, out float y)
        {
            DuelFighter hero = sim.Fighters[me], foe = sim.Fighters[1 - me];
            float back = LoseBack(aspect), body = Math.Max(0.55f, foe.Size), half = (float)Math.Tan(LoseFov * Math.PI / 360.0) * aspect, deep = Beside(body);
            float aside = Clamp(half * (back + deep) - body - 0.05f, 0f, 0.5f), gap = Length(foe.X - hero.X, foe.Y - hero.Y), clear = Math.Min(0.85f, gap - 0.05f), best = float.MaxValue, turn = 0f;
            float headX = hero.X + hero.Body.FaceX * HeadOut, headY = hero.Y + hero.Body.FaceY * HeadOut;   // bé nằm / đứng quay mặt về đâu thì đầu ở đó: đối thủ không giẫm lên
            x = foe.X;
            y = foe.Y;
            for (int i = 0; i < 36; i++)   // 0, ±10, ±20 … 180
            {
                float d = (i + 1) / 2 * (i % 2 == 0 ? 10f : -10f), a = facing + d * (float)Math.PI / 180f, cx = (float)Math.Cos(a), cy = (float)Math.Sin(a);
                float ex = hero.X - cx * back, ey = hero.Y - cy * back;
                float cam = Math.Abs(d) / 120f + Math.Max(0f, Length(ex, ey) - EyeRoom - 0.9f) * 20f + Math.Max(0f, 0.8f - Room(sim, ex, ey, hero.X, hero.Y)) * 16f;
                for (int j = 0; j < 3; j++)   // đứng nguyên / sau lưng bé lệch trái / lệch phải
                {
                    float side = j == 1 ? aside : -aside, px = j == 0 ? foe.X : hero.X + cx * deep - cy * side, py = j == 0 ? foe.Y : hero.Y + cy * deep + cx * side;
                    float dx = px - ex, dy = py - ey, far = dx * cx + dy * cy, off = Math.Abs(dx * cy - dy * cx);   // cách máy bao xa về phía trước / sang bên
                    float cut = far < 0.6f ? 1f : Clamp((off + body - half * far) / (2f * body), 0f, 1f);   // phần thân lọt ra ngoài mép khung hình
                    float cost = cam + cut * 6f + (j == 0 ? Math.Max(0f, gap - deep - 0.6f) * 0.5f + Math.Max(0f, 0.95f - gap) * 6f : Length(px - foe.X, py - foe.Y) * 0.1f)
                                 + (far < back ? Math.Max(0f, 0.9f - FromLine(px, py, ex, ey, hero.X, hero.Y)) * 8f : 0f)
                                 + Math.Max(0f, HeadRoom + body - Length(px - headX, py - headY)) * 2.4f
                                 + (j == 0 ? 0f : Math.Max(0f, Length(px, py) + 0.4f - sim.Config.ArenaRadius) * 8f + Math.Min(3f, Math.Max(0f, body * 0.7f - Room(sim, foe.X, foe.Y, px, py)) * 8f)
                                                 + Math.Max(0f, clear - FromLine(hero.X, hero.Y, foe.X, foe.Y, px, py)) * 16f);
                    if (cost >= best - 1e-4f) continue;
                    best = cost;
                    turn = d;
                    x = px;
                    y = py;
                }
            }
            return turn;
        }

        /// <summary>Hệ số lao vào cổng 0..1 (chậm rồi vọt).</summary>
        public static float Rush(float t01)
        {
            float t = Clamp(t01, 0f, 1f);
            return t * t * (0.35f + 0.65f * t);
        }

        private static float Clamp(float v, float lo, float hi) => v < lo ? lo : v > hi ? hi : v;

        private static float Smooth(float t)
        {
            t = Clamp(t, 0f, 1f);
            return t * t * t * (t * (t * 6f - 15f) + 10f);
        }

        private static float EaseOut(float t)
        {
            t = 1f - Clamp(t, 0f, 1f);
            return 1f - t * t * t;
        }
    }
}
