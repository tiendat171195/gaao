"""Ảnh cá koi nhìn từ trên xuống cho hồ sen (23/12): 4 con, mỗi con 1 ô 512×256 (đuôi ở mép trái, đầu ở mép phải), vây bán trong suốt.
Vẽ hoàn toàn bằng công thức (numpy) nên không vướng bản quyền ảnh. GardenKoi uốn dải lưới theo sống lưng để cá lượn.

  python3 Tools/Blender/koi_texture.py Assets/PawAI/Resources/Garden/Textures/Koi.png [--preview xem.png]
"""
import sys
import numpy as np
from PIL import Image

W, H, SS = 512, 256, 3          # cỡ 1 ô, vẽ to gấp 3 rồi thu lại cho mép mịn


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def noise(rng, shape, sx, sy):
    """Nhiễu mượt 0..1 (làm mờ Gauss qua FFT), sx / sy = cỡ vân theo điểm ảnh."""
    f = np.fft.fft2(rng.normal(size=shape))
    fy, fx = np.fft.fftfreq(shape[0])[:, None], np.fft.fftfreq(shape[1])[None]
    n = np.real(np.fft.ifft2(f * np.exp(-2 * np.pi ** 2 * ((fx * sx) ** 2 + (fy * sy) ** 2))))
    n = (n - n.mean()) / n.std()
    return np.clip(0.5 + n * 0.2, 0, 1)


def rgb(h):
    return np.array([int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)])


def body_half(s):
    """Nửa bề ngang thân theo s (0 = mõm, 0,8 = cuống đuôi), tính theo chiều dài cá."""
    xs = [0, 0.008, 0.03, 0.07, 0.13, 0.22, 0.33, 0.46, 0.58, 0.68, 0.76, 0.84]
    ys = [0, 0.022, 0.042, 0.060, 0.078, 0.095, 0.102, 0.090, 0.067, 0.045, 0.031, 0.026]
    w = np.interp(s, xs, ys)
    k = np.ones(31) / 31            # làm tròn góc gãy, chừa mõm
    pad = np.pad(w, 15, mode='edge')
    sm = np.apply_along_axis(lambda r: np.convolve(r, k, 'valid'), -1, pad) if w.ndim == 1 else w
    return np.where(s < 0.02, w, sm)


def koi(kind, seed):
    rng = np.random.default_rng(seed)
    w, h = W * SS, H * SS
    s = (1 - (np.arange(w) + 0.5) / w - 0.012) / 0.976           # 0 = mõm (mép phải) .. 1 = chót đuôi
    v = ((np.arange(h) + 0.5) / h - 0.5) * 0.5 / 0.976            # ngang, đơn vị = chiều dài cá
    S, V = np.meshgrid(s, v)
    A = np.abs(V)
    hw = body_half(s)[None]
    px = 1.6 / w                                                  # độ mềm của mép
    body = smooth(px, -px, A - hw) * smooth(0.85, 0.80, S) * (S > 0)

    base = {'kohaku': rgb('#F4EEE2'), 'sanke': rgb('#F1ECE2'), 'ogon': rgb('#E9B44C'), 'asagi': rgb('#8C9FB0')}[kind]
    col = np.broadcast_to(base, (h, w, 3)).copy()
    warp = (noise(rng, (h, w), 46, 34) - 0.5) * 0.11 + (noise(rng, (h, w), 12, 10) - 0.5) * 0.030

    def blob(cs, cv, rs, rv):
        return np.sqrt(((S - cs) / rs) ** 2 + ((V - cv) / rv) ** 2) + warp * 6

    red, black = rgb('#D9431C'), rgb('#22222A')
    if kind in ('kohaku', 'sanke'):
        spots = [(0.115, 0.0, 0.075, 0.055), (0.31, 0.02, 0.10, 0.085), (0.53, -0.015, 0.085, 0.07), (0.72, 0.0, 0.05, 0.04)] if kind == 'kohaku' else \
                [(0.09, 0.0, 0.06, 0.045), (0.36, -0.03, 0.12, 0.07), (0.62, 0.012, 0.07, 0.05)]
        m = np.zeros((h, w))
        for b in spots:
            m = np.maximum(m, smooth(1.03, 0.97, blob(*b)))
        col = col * (1 - m[..., None]) + (red * (0.9 + 0.2 * noise(rng, (h, w), 30, 20))[..., None]) * m[..., None]
        if kind == 'sanke':
            k = np.zeros((h, w))
            for b in [(0.25, 0.045, 0.035, 0.028), (0.47, 0.03, 0.045, 0.026), (0.45, -0.055, 0.03, 0.022), (0.66, -0.02, 0.035, 0.02), (0.18, -0.05, 0.022, 0.018)]:
                k = np.maximum(k, smooth(1.05, 0.95, blob(*b)))
            col = col * (1 - k[..., None]) + black * k[..., None]
    elif kind == 'asagi':
        flank = smooth(0.62, 0.95, A / np.maximum(hw, 1e-4)) * smooth(0.10, 0.22, S)
        col = col * (1 - flank[..., None]) + rgb('#C9552B') * flank[..., None]
        head = smooth(0.17, 0.11, S)
        col = col * (1 - head[..., None]) + rgb('#D9DDE0') * head[..., None]
    # vảy: lưới cung tròn so le, đậm hơn ở mép vảy, nhạt ở giữa
    sw, sv = 0.0235, 0.0185
    row = np.floor(V / sv + 0.5)
    fs = (S / sw + 0.5 * (row % 2)) % 1.0
    fv = V / sv - row
    edge = smooth(0.30, 0.62, np.sqrt(((fs - 0.15) * 0.8) ** 2 + (fv * 0.95) ** 2))
    amt = {'kohaku': 0.11, 'sanke': 0.10, 'ogon': 0.20, 'asagi': 0.42}[kind] * smooth(0.17, 0.24, S) * smooth(0.82, 0.7, S)
    col *= (1 - amt * edge + amt * 0.35 * (1 - edge))[..., None]
    # khối tròn của thân: hai hông tối dần, sống lưng bắt sáng; má + mang
    q = A / np.maximum(hw, 1e-4)
    col *= (1 - 0.34 * np.clip(q, 0, 1) ** 3)[..., None]
    col += (0.07 * np.exp(-(V / 0.016) ** 2) * smooth(0.03, 0.12, S) * smooth(0.8, 0.5, S))[..., None]
    gill = np.exp(-((S - 0.175 + 0.5 * A) / 0.006) ** 2) * smooth(0.02, 0.05, A)
    col *= (1 - 0.22 * gill)[..., None]
    # vây lưng: dải mảnh dọc sống lưng
    dorsal = smooth(0.011, 0.007, A) * smooth(0.33, 0.38, S) * smooth(0.64, 0.56, S)
    fin = np.clip(base * 0.92 + 0.06, 0, 1) if kind != 'asagi' else rgb('#B9A08C')
    col = col * (1 - 0.55 * dorsal[..., None]) + (fin * (0.8 + 0.25 * np.sin(S * 900)[..., None])) * 0.55 * dorsal[..., None]
    # mắt + lỗ mũi
    for side in (-1, 1):
        r = np.hypot(S - 0.072, V - side * 0.047)
        col = np.where((r < 0.0105)[..., None], rgb('#15130F'), col)
        col = np.where((np.hypot(S - 0.069, V - side * 0.0445) < 0.0032)[..., None], np.array([0.95, 0.95, 0.95]), col)
        col *= (1 - 0.4 * np.exp(-((S - 0.03) ** 2 + (V - side * 0.016) ** 2) / 0.0035 ** 2))[..., None]

    # vây: ngực (2), bụng (2), đuôi xòe 2 thùy; mảng màu nhạt, tia vây, bán trong suốt
    alpha, fins = np.zeros((h, w)), np.zeros((h, w, 3))

    def paddle(rs, rv, ang, length, wide, rays, a):
        ca, sa = np.cos(ang), np.sin(ang)
        x, y = (S - rs) * ca + (V - rv) * sa, -(S - rs) * sa + (V - rv) * ca      # x dọc vây
        t = x / length
        half = wide * np.sqrt(np.clip(np.sin(np.pi * np.clip(t, 0, 1) ** 0.62), 0, 1)) * (0.45 + 0.55 * np.clip(t * 1.6, 0, 1))
        m = smooth(px * 2, -px * 2, np.abs(y) - half) * (t > 0) * (t < 1)
        ray = 0.5 + 0.5 * np.cos(np.arctan2(y, x + length * 0.25) * rays)
        return m * a * (0.62 + 0.38 * ray) * (1 - 0.45 * np.clip(t, 0, 1)), ray

    parts = [paddle(0.205, sd * 0.078, sd * 0.98, 0.165, 0.040, 58, 0.85) for sd in (-1, 1)]
    parts += [paddle(0.475, sd * 0.070, sd * 0.72, 0.085, 0.020, 60, 0.75) for sd in (-1, 1)]
    parts += [paddle(0.775, sd * 0.012, sd * 0.24, 0.215, 0.034, 70, 0.9) for sd in (-1, 1)]
    parts += [paddle(0.775, 0.0, 0.0, 0.135, 0.026, 60, 0.85)]
    for m, ray in parts:
        fins = np.where((m > alpha)[..., None], fin * (0.82 + 0.22 * ray[..., None]), fins)
        alpha = np.maximum(alpha, m)
    if kind in ('ogon', 'asagi'):
        root = smooth(0.0, 0.06, A - hw * 0.8)
        tint = rgb('#D98F2B') if kind == 'ogon' else rgb('#C7643B')
        fins = fins * (0.55 + 0.45 * root[..., None]) + tint * (0.45 * (1 - root[..., None]))
    rgbv = np.where(body[..., None] > 0, col * body[..., None] + fins * (1 - body[..., None]), fins)
    a = np.maximum(body, alpha)
    # râu
    for side in (-1, 1):
        line = np.abs(V - side * (0.026 + 0.9 * (S - 0.012)))
        m = smooth(0.0022, 0.0010, line) * (S > 0.012) * (S < 0.034)
        rgbv = np.where((m > a)[..., None], base * 0.8, rgbv)
        a = np.maximum(a, m * 0.8)
    # thu nhỏ có nhân alpha, rồi loang màu ra ngoài mép để lọc ảnh không viền đen
    pm = np.concatenate([np.clip(rgbv, 0, 1) * a[..., None], a[..., None]], -1).reshape(H, SS, W, SS, 4).mean((1, 3))
    al = pm[..., 3]
    c, m = pm[..., :3].copy(), al.copy()
    for _ in range(24):
        nc, nm = c.copy(), m.copy()
        for ax, d in ((0, 1), (0, -1), (1, 1), (1, -1)):
            nc += np.roll(c, d, ax) * 0.5
            nm += np.roll(m, d, ax) * 0.5
        k = np.maximum(nm, 1e-6)[..., None]
        fill = (m < 1e-3)[..., None]
        c = np.where(fill, nc / k * np.minimum(nm, 0.9)[..., None], c)
        m = np.where(m < 1e-3, np.minimum(nm, 0.9), m)
    out = np.concatenate([np.clip(c / np.maximum(m, 1e-6)[..., None], 0, 1), al[..., None]], -1)
    return out


if __name__ == '__main__':
    cells = [koi('kohaku', 3), koi('sanke', 8), koi('ogon', 5), koi('asagi', 12)]
    atlas = np.zeros((H * 2, W * 2, 4))
    for i, c in enumerate(cells):
        y, x = (i // 2) * H, (i % 2) * W
        atlas[y:y + H, x:x + W] = c
    Image.fromarray((atlas * 255 + 0.5).astype(np.uint8), 'RGBA').save(sys.argv[1], optimize=True)
    print('GHI', sys.argv[1], atlas.shape)
    if '--preview' in sys.argv:
        bg = np.array([0.20, 0.36, 0.38])
        im = atlas[..., :3] * atlas[..., 3:] + bg * (1 - atlas[..., 3:])
        Image.fromarray((im * 255).astype(np.uint8)).save(sys.argv[sys.argv.index('--preview') + 1])
