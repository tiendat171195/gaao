using System;
using System.Collections.Generic;

namespace PawAI.Battle
{
    /// <summary>Hoạt cảnh cận mặt nào: Tuyệt chiêu (Adult trở lên) hay Bão nét (mọi tuổi, kiểu "Vẽ đường săn").</summary>
    public enum CineKind { Ultimate = 0, Storm = 1 }

    /// <summary>Mốc trong hoạt cảnh: View phát tiếng, hạt sáng, dáng của bé đúng lúc này.</summary>
    public enum CueKind
    {
        /// <summary>Màn chớp, máy nhảy vào sát mặt.</summary>
        Open,

        /// <summary>Mắt lóe sáng "ting".</summary>
        Glint,

        /// <summary>Cắt sang góc thấp: bé lấy đà gầm / vung chân.</summary>
        Act,

        /// <summary>Tiếng gầm / nhát cào bung ra, tên chiêu đập vào màn.</summary>
        Burst,

        /// <summary>Về lại bãi: trận chạy tiếp, chiêu nổ ra, máy vút lên chỗ cũ.</summary>
        Release,

        /// <summary>Máy đã về tới góc chơi.</summary>
        End,
    }

    /// <summary>Góc máy tính theo bé, để cỡ bé nào, màn hẹp hay rộng đều ra cùng 1 khung hình.</summary>
    public struct CineView
    {
        /// <summary>Độ quanh bé: 0 = máy đối diện mặt, + = lệch sang bên phải của bé.</summary>
        public float Around;

        /// <summary>Độ: + = từ trên nhìn xuống, − = máy đặt thấp ngước lên.</summary>
        public float Up;

        /// <summary>Bề ngang khung hình ở chỗ bé, tính bằng mấy lần bán kính đầu.</summary>
        public float Wide;

        /// <summary>Góc mở ống kính (độ, theo chiều dọc) và độ nghiêng máy.</summary>
        public float Fov, Roll;

        /// <summary>Máy nhắm vào đâu: 0 = giữa 2 mắt, 1 = giữa thân.</summary>
        public float Aim;

        /// <summary>Đẩy bé lên (+) / xuống (−) trong khung, phần của nửa bề cao: chừa chỗ cho tên chiêu.</summary>
        public float Lift;

        public static CineView Lerp(CineView a, CineView b, float k) => new CineView
        {
            Around = a.Around + (b.Around - a.Around) * k,
            Up = a.Up + (b.Up - a.Up) * k,
            Wide = a.Wide + (b.Wide - a.Wide) * k,
            Fov = a.Fov + (b.Fov - a.Fov) * k,
            Roll = a.Roll + (b.Roll - a.Roll) * k,
            Aim = a.Aim + (b.Aim - a.Aim) * k,
            Lift = a.Lift + (b.Lift - a.Lift) * k,
        };
    }

    /// <summary>
    /// G72 — kịch bản hoạt cảnh cận mặt của Săn quái (C# thuần, không đụng tới luật trận: trận đứng yên tới mốc Release).
    /// 2 cú máy: "mắt" (sát mặt, trôi chậm vào) → "bung" (góc thấp ngước lên, bé gầm / cào), rồi về bãi. Lần đầu trong trận quay trọn,
    /// lần sau quay bản ngắn cho khỏi ngắt nhịp; chạm màn là nhảy thẳng tới lúc chiêu nổ.
    /// </summary>
    public sealed class HuntCine
    {
        /// <summary>Phải xem ít nhất chừng này giây rồi chạm mới bỏ qua được (tay đang vẽ dở không vô tình bỏ mất cảnh).</summary>
        public const float SkipAfter = 0.15f;

        private const float FadeBars = 0.1f, RushMax = 0.19f;

        private readonly float _cut, _burst, _glint;   // giây: cắt sang cú "bung", lúc bung, lúc mắt lóe
        private readonly CineView _eye0, _eye1, _act0, _act1;
        private int _next;

        public HuntCine(CineKind kind, bool brief)
        {
            Kind = kind;
            Brief = brief;
            if (kind == CineKind.Ultimate)
            {
                _cut = brief ? 0.18f : 0.42f;   // G74: ngắn còn hơn nửa so với G72 (2,1 / 1,1 giây) — vẫn đủ cú mắt lóe + cú bung
                _glint = brief ? 0.05f : 0.17f;
                _burst = _cut + (brief ? 0.1f : 0.17f);
                Release = brief ? 0.55f : 1.1f;
                End = Release + 0.32f;
                _eye0 = new CineView { Around = 34f, Up = -7f, Wide = 3.3f, Fov = 34f, Roll = -10f, Aim = 0f, Lift = -0.04f };
                _eye1 = new CineView { Around = 12f, Up = 1f, Wide = 1.95f, Fov = 30f, Roll = -4f, Aim = 0f, Lift = -0.02f };
                _act0 = new CineView { Around = -38f, Up = -12f, Wide = 7f, Fov = 52f, Roll = 8f, Aim = 0.55f, Lift = 0.1f };
                _act1 = new CineView { Around = -14f, Up = -8f, Wide = 5.2f, Fov = 48f, Roll = 1f, Aim = 0.45f, Lift = 0.14f };
            }
            else
            {
                _cut = brief ? 0.12f : 0.26f;
                _glint = brief ? 0.04f : 0.1f;
                _burst = _cut + (brief ? 0.06f : 0.09f);
                Release = brief ? 0.36f : 0.62f;
                End = Release + 0.25f;
                _eye0 = new CineView { Around = -28f, Up = -4f, Wide = 3.1f, Fov = 34f, Roll = 9f, Aim = 0f, Lift = -0.04f };
                _eye1 = new CineView { Around = -11f, Up = 1f, Wide = 2.1f, Fov = 30f, Roll = 4f, Aim = 0f, Lift = -0.02f };
                _act0 = new CineView { Around = 22f, Up = -9f, Wide = 6.2f, Fov = 50f, Roll = -8f, Aim = 0.45f, Lift = 0.1f };
                _act1 = new CineView { Around = 9f, Up = -6f, Wide = 4.9f, Fov = 46f, Roll = -2f, Aim = 0.4f, Lift = 0.14f };
            }
        }

        public CineKind Kind { get; }

        /// <summary>Bản ngắn (từ lần thứ 2 trong trận).</summary>
        public bool Brief { get; }

        /// <summary>Giây trận chạy tiếp / giây máy về tới góc chơi.</summary>
        public float Release { get; }
        public float End { get; }

        public float Cut => _cut;
        public float BurstAt => _burst;

        public float Time { get; private set; }

        /// <summary>Trận còn đứng yên, bé đang diễn trước máy.</summary>
        public bool Frozen => Time < Release;
        public bool Done => Time >= End;

        /// <summary>Chạm để bỏ qua: nhảy tới lúc chiêu nổ ra (các mốc ở giữa bỏ hết).</summary>
        public bool Skip()
        {
            if (Time < SkipAfter || !Frozen) return false;
            Time = Release;
            _next = (int)CueKind.Release;
            Skipped = true;
            return true;
        }

        public bool Skipped { get; private set; }

        private float At(CueKind c)
        {
            switch (c)
            {
                case CueKind.Open: return 0f;
                case CueKind.Glint: return _glint;
                case CueKind.Act: return _cut;
                case CueKind.Burst: return _burst;
                case CueKind.Release: return Release;
                default: return End;
            }
        }

        /// <summary>Trôi thêm `dt` giây thật, thêm vào `cues` các mốc vừa qua (đúng thứ tự, mỗi mốc 1 lần).</summary>
        public void Tick(float dt, List<CueKind> cues)
        {
            Time += Math.Max(0f, dt);
            while (_next <= (int)CueKind.End && Time >= At((CueKind)_next)) cues.Add((CueKind)_next++);
        }

        /// <summary>Đang ở cú máy cận mắt?</summary>
        public bool OnEyes => Time < _cut;

        /// <summary>Góc máy lúc này (chỉ dùng khi <see cref="Frozen"/>).</summary>
        public CineView View
        {
            get
            {
                if (OnEyes) return CineView.Lerp(_eye0, _eye1, EaseOut(Time / _cut));
                float k = Clamp01((Time - _cut) / (Release - _cut));
                CineView v = CineView.Lerp(_act0, _act1, EaseOut(k));
                // bung: máy giật lùi 1 cái rồi lại trôi vào
                float hit = Time - _burst;
                if (hit >= 0f) v.Wide *= 1f + 0.2f * (float)Math.Exp(-hit * 9f) * (float)Math.Cos(hit * 22f);
                // sát lúc về bãi: máy lao thẳng vào mắt bé rồi chớp trắng, nối liền với chiêu nổ
                float lasts = Math.Min(RushMax, 0.6f * (Release - _burst)), rush = Clamp01((Time - Release + lasts) / lasts);
                return CineView.Lerp(v, _eye1, rush * rush * rush);
            }
        }

        /// <summary>Sức bung 0..1: nhảy lên 1 ở mốc Burst rồi tắt dần (phông rực, bụi bắn).</summary>
        public float Burst01 => Time < _burst ? 0f : (float)Math.Exp(-(Time - _burst) * 2.6f);

        /// <summary>Mắt lóe: 0..1..0 quanh mốc Glint.</summary>
        public float Glint01
        {
            get
            {
                float d = Math.Abs(Time - _glint - 0.05f) / 0.16f;
                return OnEyes && d < 1f ? 1f - d * d : 0f;
            }
        }

        /// <summary>2 dải đen trên dưới (và HUD mờ đi) 0..1.</summary>
        public float Bars => Smooth(Time / FadeBars) * (1f - Smooth((Time - Release) / (End - Release) * 1.4f));

        /// <summary>Máy quay về góc chơi tới đâu: 0 lúc Release → 1 lúc End.</summary>
        public float Home => Smooth((Time - Release) / (End - Release));

        /// <summary>Màn chớp trắng 0..1: lúc vào cảnh, lúc cắt máy (nhẹ), lúc chiêu nổ.</summary>
        public float Flash
        {
            get
            {
                float a = Fade(Time, 0.13f), b = 0.45f * Fade(Time - _cut, 0.1f), c = 0.7f * Fade(Time - _burst, 0.1f), d = Fade(Time - Release, 0.2f);
                return Math.Max(Math.Max(a, b), Math.Max(c, d));
            }
        }

        /// <summary>Tên chiêu: 0 chưa hiện; 0..1 đang đập vào; 1 yên. Trận chạy tiếp rồi thì chữ còn nán lại 1 nhịp, tắt hẳn lúc End (G74: cảnh ngắn đi mà vẫn kịp đọc).</summary>
        public float Title => Skipped ? 0f : Clamp01((Time - _burst) / 0.1f) * (1f - Clamp01(((Time - Release) / (End - Release) - 0.45f) / 0.55f));

        private static float Fade(float t, float life) => t < 0f || t >= life ? 0f : (1f - t / life) * (1f - t / life);
        private static float Clamp01(float x) => x < 0f ? 0f : x > 1f ? 1f : x;
        private static float Smooth(float x)
        {
            x = Clamp01(x);
            return x * x * (3f - 2f * x);
        }

        private static float EaseOut(float x)
        {
            x = 1f - Clamp01(x);
            return 1f - x * x * x;
        }
    }
}
