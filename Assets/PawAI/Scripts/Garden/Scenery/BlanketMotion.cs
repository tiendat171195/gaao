using System;
using System.Collections.Generic;
using System.Numerics;

namespace PawAI.Garden.Scenery
{
    /// <summary>
    /// Chăn đắp lúc bé ốm nằm ngủ (27/12, Dat: "Đổi luôn cái chăn"; trước là 1 khối hộp cam). Chăn bông rơi nhẹ từ trên xuống, phủ theo dáng đang nằm, chừa đầu.
    /// Rủ xong thì thôi tính vải (bé ngủ hàng giờ, không tốn máy): chăn chỉ phập phồng theo xương thân (nhịp thở). Bé trở mình, đổi kiểu nằm thì vải lại được tính vài giây.
    /// Tọa độ của bé. C# thuần.
    /// </summary>
    public sealed class BlanketMotion
    {
        public readonly LieShell Body = new LieShell();
        public readonly TowelCloth Cloth = new TowelCloth { FloorY = -10f, Rough = 0.85f };
        public readonly TowelGen.Sheet Sheet = new TowelGen.Sheet(TowelGen.Blanket);

        /// <summary>Rủ ít nhất bấy nhiêu giây; bé nằm yên được <see cref="StillSeconds"/> thì dừng.</summary>
        private const float SettleSeconds = 2.4f, StillSeconds = 1.1f, LeaveSeconds = 0.35f;

        /// <summary>Xương thân dời quá bấy nhiêu mét so với lúc chăn nằm yên = bé trở mình.</summary>
        private const float Turned = 0.035f;

        private readonly Vector3[] _rest = new Vector3[TowelCloth.Count];
        private readonly float[] _weight = new float[TowelCloth.Count * MaxAnchors];
        private const int MaxAnchors = 6;
        private readonly Vector3[] _anchor = new Vector3[MaxAnchors], _last = new Vector3[MaxAnchors];
        private int _anchors;
        private float _show, _simT, _stillT, _size;
        private bool _on, _live, _resting;
        private Vector3 _pin;

        public bool Showing => _live;

        /// <summary>Đang đắp (chưa cất).</summary>
        public bool Laid => _on;

        /// <summary>Vải đang rủ (cần đo hình bé đều tay), false = chăn đã nằm yên.</summary>
        public bool Settling => _live && _on && !_resting;

        /// <summary>Chăn đã nằm yên, chỉ còn phập phồng theo nhịp thở.</summary>
        public bool Still => _live && _on && _resting;

        /// <summary>Chăn to gấp mấy lần chăn chuẩn.</summary>
        public float Scale => _size;

        /// <summary>Nửa bề dày chăn (m): mặt trên chăn cách lớp hạt vải bấy nhiêu.</summary>
        public float HalfThick => TowelGen.Blanket.Thick * 0.5f * _size;

        /// <summary>Đắp chăn (gọi sau khi <see cref="Body"/> đã đo). `snug` = chỗ hẹp (đệm trong chòi, ghế): chăn gọn lại, không thò ra ngoài.</summary>
        public void Lay(bool snug)
        {
            if (_on || !Body.Ready) return;
            _on = _live = true;
            _resting = false;
            _simT = _stillT = _show = 0f;
            _size = Math.Max(0.35f, Math.Min(2.5f, Body.Bulk / 0.42f)) * (snug ? 0.84f : 1f);
            Cloth.Resize(TowelGen.Blanket.Width * _size, TowelGen.Blanket.Length * _size);
            Cloth.Offset = 0.012f * _size + HalfThick;
            Plan(true);
            _planT = 0.4f;
            float top = Body.Floor(Body.Center.X, Body.Center.Y) + Body.Tall + 0.16f * _size;
            Cloth.StartFrom((u, v) =>
            {
                Vector2 at = Place(u, v);
                float bend = (u - 0.5f) * (u - 0.5f);
                return new Vector3(at.X, top - 0.42f * _size * bend + 0.008f * _size * (float)Math.Sin(v * 13f + u * 7f), at.Y);
            });
            _pin = new Vector3(_mid.X, top, _mid.Y);
        }

        public void TakeOff() => _on = false;

        /// <summary>Chỗ của (u, v) khi chăn trải ngay ngắn: v = 1 là mép trên phía đầu, u chạy ngang.</summary>
        public Vector2 Place(float u, float v) => _mid + _ahead * ((v - 0.5f) * Cloth.Length) + new Vector2(_ahead.Y, -_ahead.X) * ((u - 0.5f) * Cloth.Width);

        private Vector2 _mid, _ahead = Vector2.UnitY;
        private float _planT;

        /// <summary>
        /// Chọn chỗ đắp: thử vài hướng và vài chỗ quanh thân, lấy chỗ phủ được nhiều thân nhất mà không trùm lên đầu (bé cuộn tròn, ngửa bụng, vẹo người đều vừa).
        /// Mép trên kéo tới tận cằm: giữa mép bị đầu đẩy lùi lại, 2 góc ôm vòng qua vai.
        /// </summary>
        private void Plan(bool first)
        {
            const int nu = 9, nv = 8;
            // chăn rủ xuống 2 bên hông nên phần che được hẹp hơn khổ chăn
            float across = Math.Max(0.4f * Cloth.Width, Cloth.Width - 1.1f * Body.Tall), along = Math.Max(0.6f * Cloth.Length, Cloth.Length - 0.35f * Body.Tall);
            var head = new Vector2(Body.Head.X, Body.Head.Z);
            float r = Body.HeadRadius * 0.8f, best = float.MinValue, angle = (float)Math.Atan2(Body.Ahead.X, Body.Ahead.Y);
            Vector2 mid = Body.Center, ahead = Body.Ahead;
            for (int turn = -3; turn <= 3; turn++)
            {
                float a = angle + turn * 0.3f;
                Vector2 d = new Vector2((float)Math.Sin(a), (float)Math.Cos(a)), side = new Vector2(d.Y, -d.X);
                for (int fwd = -4; fwd <= 4; fwd++)
                for (int sway = -3; sway <= 3; sway++)
                {
                    Vector2 c = Body.Center + d * (fwd * 0.05f * _size) + side * (sway * 0.05f * _size);
                    float score = -0.012f * Math.Abs(turn) - 0.004f * Math.Abs(sway);
                    if (!first) score -= 0.25f * Vector2.Distance(c, _mid) + 0.05f * (1f - Vector2.Dot(d, _ahead));   // đang đắp: chỉ dời khi thật sự đáng
                    for (int i = 0; i < nu; i++)
                    for (int k = 0; k < nv; k++)
                    {
                        Vector2 p = c + side * ((i / (nu - 1f) - 0.5f) * across) + d * ((k / (nv - 1f) - 0.5f) * along);
                        if (Body.HeadRadius > 0f && Vector2.DistanceSquared(p, head) < r * r) score -= 0.022f;
                        else score += (Body.Height(p.X, p.Y) - Body.Floor(p.X, p.Y)) / (nu * nv);
                    }
                    if (score <= best) continue;
                    (best, mid, ahead) = (score, c, d);
                }
            }
            (_mid, _ahead) = (mid, ahead);
        }

        /// <summary>Mỗi khung hình. `anchors` = chỗ các xương thân lúc này (tọa độ của bé). true = lưới <see cref="Sheet"/> vừa đổi.</summary>
        public bool Update(float dt, IReadOnlyList<Vector3> anchors)
        {
            if (!_live) return false;
            _show = Math.Max(0f, Math.Min(1f, _show + (_on ? dt * 3.5f : -dt / LeaveSeconds)));
            if (!_on && _show <= 0f)
            {
                _live = _resting = false;
                return false;
            }
            if (_on)
            {
                float moved = Moved(anchors);
                if (_resting && moved > Turned)
                {
                    _resting = false;   // trở mình: rủ lại từ chỗ đang nằm
                    _simT = _stillT = 0f;
                }
                if (!_resting) Settle(dt, moved, anchors);
                else Breathe(anchors);
            }
            float ease = _show * _show * (3f - 2f * _show);
            Sheet.Fill(Cloth, TowelGen.Blanket.Thick * _size, _pin + new Vector3(0f, _on ? 0f : 0.12f * _size * (1f - ease), 0f), _on ? 0.72f + 0.28f * ease : ease);
            return true;
        }

        private float Moved(IReadOnlyList<Vector3> anchors)
        {
            if (anchors == null) return 0f;
            float far = 0f;
            if (_resting)
                for (int i = 0; i < Math.Min(_anchors, anchors.Count); i++) far = Math.Max(far, Vector3.Distance(anchors[i], _anchor[i]));
            else
                for (int i = 0; i < Math.Min(MaxAnchors, anchors.Count); i++)
                {
                    far = Math.Max(far, Vector3.Distance(anchors[i], _last[i]));
                    _last[i] = anchors[i];
                }
            return far;
        }

        private void Settle(float dt, float moved, IReadOnlyList<Vector3> anchors)
        {
            _simT += dt;
            _stillT = moved > 0.1f * Math.Max(dt, 1e-3f) + 1e-4f ? 0f : _stillT + dt;
            // bé trở mình thì chăn được kéo theo về chỗ ngay ngắn, gần cuối thả ra cho rủ tự nhiên
            Cloth.GuideK = _simT < 1.2f || _stillT < StillSeconds * 0.45f ? 0.015f : 0f;
            if (Cloth.GuideK > 0f && (_planT -= dt) <= 0f)
            {
                _planT = 0.4f;
                Plan(false);
            }
            if (Cloth.GuideK > 0f)
                for (int i = 0; i < TowelCloth.Nu; i++)
                for (int k = 0; k < TowelCloth.Nv; k++) Cloth.Guide[TowelCloth.At(i, k)] = Place(i / (TowelCloth.Nu - 1f), k / (TowelCloth.Nv - 1f));
            Cloth.Update(dt, Body);
            _pin = Cloth.Pos[TowelCloth.At(TowelCloth.Nu / 2, TowelCloth.Nv / 2)];
            if (_simT >= SettleSeconds && _stillT >= StillSeconds || _simT > 12f) Freeze(anchors);
        }

        private void Freeze(IReadOnlyList<Vector3> anchors)
        {
            _resting = true;
            _anchors = anchors != null ? Math.Min(MaxAnchors, anchors.Count) : 0;
            Array.Copy(Cloth.Pos, _rest, TowelCloth.Count);
            for (int i = 0; i < _anchors; i++) _anchor[i] = anchors[i];
            for (int a = 0; a < TowelCloth.Count; a++)
            {
                Vector3 p = _rest[a];
                float lift = Body.Tall > 0.01f ? (p.Y - Cloth.Offset - Body.Floor(p.X, p.Z)) / (0.5f * Body.Tall) : 0f;   // phần nằm trên đất thì đứng yên
                lift = Math.Max(0f, Math.Min(1f, lift));
                float sum = 0f;
                for (int i = 0; i < _anchors; i++)
                {
                    float w = 1f / (0.004f + Vector3.DistanceSquared(p, _anchor[i]));
                    _weight[a * MaxAnchors + i] = w;
                    sum += w;
                }
                for (int i = 0; i < _anchors; i++) _weight[a * MaxAnchors + i] *= lift / sum;
            }
        }

        /// <summary>Chăn nằm yên: mỗi điểm nhích theo các xương gần nó.</summary>
        private void Breathe(IReadOnlyList<Vector3> anchors)
        {
            for (int a = 0; a < TowelCloth.Count; a++)
            {
                Vector3 p = _rest[a];
                for (int i = 0; i < _anchors; i++) p += (anchors[i] - _anchor[i]) * _weight[a * MaxAnchors + i];
                Cloth.Pos[a] = p;
            }
        }

        private readonly LieShell _surface = new LieShell();
        private readonly List<Vector3> _all = new List<Vector3>();

        /// <summary>
        /// Mặt trên của chăn để khăn ấm lau lên: phần trên lưng bé (không lấy mép trải trên đất) thêm vào `into`, các điểm đo của <see cref="BodyShell"/> (chỗ tay chà);
        /// trả về cả mặt chăn cho vải khăn nằm lên, null = không có chăn.
        /// </summary>
        public IClothBody Top(List<Vector3> into)
        {
            if (!_live || !_on || _simT <= 0f && !_resting) return null;
            MeshData m = Sheet.Mesh;
            _all.Clear();
            for (int a = 0; a < TowelGen.Sheet.Fu * TowelGen.Sheet.Fv; a++)
            {
                Vector3 p = m.Pos[a];
                _all.Add(p);
                if (p.Y - Body.Floor(p.X, p.Z) > 0.4f * Body.Tall) into.Add(p);
            }
            _surface.Measure(_all, null, null, Body.Floor);
            return _surface;
        }
    }
}
