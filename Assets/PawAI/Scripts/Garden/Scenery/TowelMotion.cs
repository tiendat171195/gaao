using System;
using System.Numerics;

namespace PawAI.Garden.Scenery
{
    /// <summary>
    /// Chiếc khăn lau bé làm gì mỗi khung hình (26/12), C# thuần, tọa độ của bé: khăn gấp nằm trên cỏ cạnh bé (bé ngồi chờ lau) → tay nhấc lên, khăn bung ra
    /// vắt qua lưng → chà theo tay → nhấc khỏi lưng rồi biến đi (hoặc gấp lại chỗ cũ nếu bé còn chờ). View chỉ đưa lưới lên màn hình.
    /// </summary>
    public sealed class TowelMotion
    {
        public readonly BodyShell Body = new BodyShell();
        public readonly TowelCloth Cloth = new TowelCloth();
        public readonly TowelGen.Sheet Sheet = new TowelGen.Sheet();

        public readonly TowelGen.Style Style;

        /// <summary>Có vật phủ trên lưng bé (chăn lúc ốm): khăn nằm trên mặt này. null = nằm trên người bé.</summary>
        public IClothBody Over;

        public TowelMotion(TowelGen.Style style = null) => Style = style ?? TowelGen.Bath;

        private const float CarrySeconds = 0.5f, LeaveSeconds = 0.3f;

        private bool _wiping, _offered, _live, _flat;
        private float _show, _carry, _spin, _spinVel, _angle, _z, _lastX, _lastZ, _size, _grip;

        /// <summary>Khăn vải đang hiện (đang lau / đang cất).</summary>
        public bool Draped => _live;

        /// <summary>Khăn gấp trên cỏ hiện bao nhiêu 0..1.</summary>
        public float FoldShown { get; private set; }

        public bool Showing => _live || FoldShown > 0.01f || _wiping || _offered || AutoLeft > 0f;

        /// <summary>Khăn to gấp mấy lần khăn chuẩn: theo bề ngang thân bé, bé lưng ngắn đầu to thì nhỏ bớt cho vừa phần lưng trống.</summary>
        public float Scale
        {
            get
            {
                float wide = Body.Half / TowelGen.BodyHalf;
                if (Style.Wrap) return Clamp(Math.Min(wide * 1.05f, Math.Min((Body.MaxZ - Body.MinZ) * 0.95f, Body.Back * 1.7f) / Style.Length), 0.3f, 3f);   // trùm: mông tới vai
                float fit = Body.Back * 0.95f / Style.Length;
                return Clamp(Math.Min(wide, Math.Max(fit, wide * 0.85f)), 0.3f, 3f);
            }
        }

        /// <summary>Chỗ tay đang ấn trên lưng.</summary>
        public Vector3 Contact => Body.Point(Cloth.HandZ, Cloth.HandAngle, Cloth.Offset);

        /// <summary>Chỗ đặt khăn gấp: trên cỏ, bên phải bé, ngang chân trước, hơi xoay cho tự nhiên.</summary>
        public Vector3 FoldAt => new Vector3(Body.Half + Style.Length * 0.5f * Scale + 0.05f * Scale, 0f, Body.MinZ + (Body.MaxZ - Body.MinZ) * 0.6f);

        public const float FoldYaw = 14f;

        /// <summary>Bé ngồi chờ lau: khăn gấp nằm cạnh bé.</summary>
        public void Offer()
        {
            _offered = true;
            _wiping = false;
        }

        /// <summary>
        /// Tay đang xoa ở `hand` (tọa độ của bé). `wet` 0..1 = lông còn ướt bao nhiêu (ướt thì lông bết sát da, khô dần thì phồng, khăn nằm cao hơn).
        /// </summary>
        public void Rub(Vector3 hand, float wet)
        {
            if (!Body.Ready) Body.Round(0.1f, 0.45f, -0.35f, 0.35f);
            float back = Body.Back, reach = Style.Length * Scale * 0.42f;
            float home = Style.Wrap ? Body.Along(Body.MinZ + 0.03f * Scale, 0.5f * Style.Length * Scale) : 0f;   // khăn trùm: giữa khăn nằm ở đây thì mép sau vừa tới gốc đuôi
            float lo = Body.MinZ + 0.24f * back, hi = Math.Max(lo + 0.12f * back, Body.MinZ + back - reach);
            if (Style.Wrap) (lo, hi) = (home - 0.28f * Style.Length * Scale, home + 0.2f * Style.Length * Scale);
            _z = Clamp(hand.Z, lo, hi);   // giữa lưng: tránh đầu, đuôi
            _grip = Style.Wrap ? 0.68f * (_z - home) : 0f;   // tay chà đi 1 đoạn thì cả tấm khăn chỉ trượt theo 1/3, chỗ dưới tay dồn nếp
            float sway = Style.Wrap ? 0.4f : 0.6f;   // khăn trùm lệch ít thôi: 2 bên hông luôn được phủ
            _angle = Clamp(0.7f * (float)Math.Atan2(hand.X - Body.CenterX(_z), Math.Max(0.4f * Body.Half, hand.Y - Body.CenterY(_z))), -sway, sway);
            Cloth.Offset = Scale * (0.0085f + 0.0095f * (1f - Clamp(wet, 0f, 1f)));
            if (!_wiping || !_live) Begin(hand);
            _spinVel += ((hand.X - _lastX) * 9f + (hand.Z - _lastZ) * 5f) / Scale;   // chà qua lại: khăn xoay nhẹ theo cổ tay
            _lastX = hand.X;
            _lastZ = hand.Z;
            _wiping = true;
            _offered = false;
        }

        private void Begin(Vector3 hand)
        {
            _lastX = hand.X;
            _lastZ = hand.Z;
            if (_live) return;   // đang cất dở mà xoa tiếp: hạ khăn xuống lại
            _size = Scale;
            Cloth.Resize(Style.Width * _size, Style.Length * _size);
            Cloth.HandZ = _z;
            Cloth.GripZ = _grip;
            Cloth.Spine = Style.Wrap ? 0.3f : 0f;
            Cloth.Shawl = Style.Wrap ? Clamp(Body.MinZ + 0.94f * (Body.MaxZ - Body.MinZ) - Body.Along(Body.MinZ, Style.Length * _size), 0f, 0.3f * Style.Length * _size) : 0f;
            Cloth.Rough = Style.Wrap ? 0.6f : 0.3f;
            Cloth.HandAngle = _angle;
            Cloth.Twist = _spin = _spinVel = 0f;
            Cloth.Lift = 0f;
            _live = true;
            _flat = FoldShown < 0.5f;
            if (_flat)
            {
                Cloth.StartAbove(Body, 0.1f * _size);
                Cloth.CarryFrom = Contact + new Vector3(0f, 0.1f * _size, 0f);
                _carry = 0.35f;
                _show = 0f;
            }
            else   // nhấc khăn đang gấp trên cỏ: vải bung ra trên đường tới lưng bé
            {
                Cloth.StartFrom((u, v) => FoldToPet(TowelGen.FoldPoint(u, v, out _)));
                Cloth.CarryFrom = FoldAt + new Vector3(0f, 0.03f * _size, 0f);
                _carry = 0f;
                _show = 1f;
                FoldShown = 0f;
            }
        }

        /// <summary>Điểm của khăn gấp chuẩn → tọa độ của bé.</summary>
        public Vector3 FoldToPet(Vector3 p)
        {
            float a = FoldYaw * (float)Math.PI / 180f, c = (float)Math.Cos(a), s = (float)Math.Sin(a);
            return FoldAt + new Vector3(p.X * c + p.Z * s, p.Y, p.Z * c - p.X * s) * Scale;
        }

        /// <summary>Tự lau 1 lượt (khăn ấm lúc bé ốm: bạn chỉ chạm 1 cái): hạ xuống lưng, chà qua lại vài nhát rồi cất. Gọi lại lúc đang lau thì lau tiếp thêm.</summary>
        public const float AutoSeconds = 1.5f;

        /// <summary>Đang tự lau (còn bao nhiêu giây).</summary>
        public float AutoLeft { get; private set; }
        private float _autoT;

        public void WipeOnce()
        {
            if (AutoLeft <= 0f && !_live) _autoT = 0f;
            AutoLeft = AutoSeconds;
        }

        private void Auto(float dt)
        {
            if (AutoLeft <= 0f) return;
            AutoLeft -= dt;
            _autoT += dt;
            if (AutoLeft <= 0f)
            {
                Hide();
                return;
            }
            float s = Math.Max(0f, _autoT - 0.25f), h = Body.Half, back = Body.Back;   // chờ khăn chạm lưng rồi mới chà
            float z = Body.MinZ + back * (0.52f - 0.2f * (float)Math.Cos(s * 3.1f));
            Rub(new Vector3(Body.CenterX(z) + h * 0.85f * (float)Math.Sin(s * 10f), Body.CenterY(z) + h, z), 0f);
        }

        /// <summary>Cất khăn (cả khăn gấp).</summary>
        public void Hide()
        {
            AutoLeft = 0f;
            _wiping = false;
            _offered = false;
        }

        /// <summary>Mỗi khung hình. true = lưới <see cref="Sheet"/> vừa đổi.</summary>
        public bool Update(float dt)
        {
            Auto(dt);
            FoldShown = Toward(FoldShown, _offered && !_live ? 1f : 0f, dt * 4f);
            if (!_live) return false;
            _show = Toward(_show, _wiping ? 1f : 0f, _wiping ? dt * 5f : dt / LeaveSeconds);
            if (!_wiping && _show <= 0f)
            {
                _live = false;
                return false;
            }
            if (_wiping) _carry = Math.Min(1f, _carry + dt / CarrySeconds);
            float k = 1f - (float)Math.Exp(-dt * 16f);
            Cloth.Carry = _carry;
            Cloth.HandZ += (_z - Cloth.HandZ) * k;
            Cloth.GripZ += (_grip - Cloth.GripZ) * k;
            Cloth.HandAngle += (_angle - Cloth.HandAngle) * k;
            float t = Math.Min(dt, 0.05f);
            _spinVel += (-_spin * 70f - _spinVel * 10f) * t;
            float turn = Style.Wrap ? 0.14f : 0.28f;
            _spin = Clamp(_spin + _spinVel * t, -turn, turn);
            Cloth.Twist = _spin;
            Cloth.Press = _wiping ? 1f : 0f;
            Cloth.Lift = _wiping ? 0f : 0.16f * _size * Ease(1f - _show);
            Cloth.Update(dt, Body, Over ?? Body);
            Sheet.Fill(Cloth, Style.Thick * _size, Contact + new Vector3(0f, Cloth.Lift, 0f), _wiping ? 0.6f + 0.4f * Ease(_show) : Ease(Math.Min(1f, _show * 1.4f)));
            return true;
        }

        private static float Ease(float x) => x * x * (3f - 2f * x);
        private static float Clamp(float x, float a, float b) => x < a ? a : x > b ? b : x;
        private static float Toward(float x, float to, float d) => x < to ? Math.Min(to, x + d) : Math.Max(to, x - d);
    }
}
