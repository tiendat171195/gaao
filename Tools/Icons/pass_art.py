"""
Hình của thẻ battle pass (GDD G92, 26/12): khung gỗ nạm vàng, nhung chần, tia sáng, huy chương, nút vàng. Vẽ thẳng bằng code, không lấy từ nguồn nào.
    python3 Tools/Icons/pass_art.py [thư mục ra]          (mặc định Assets/PawAI/Resources/UI/Pass)
Cạnh hình đều là lũy thừa của 2 để Unity không co giãn lại lúc nhập.
"""
import math, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Assets/PawAI/Resources/UI/Pass')
LIGHT = np.array([-.42, .74, .55]); LIGHT /= np.linalg.norm(LIGHT)
hexc = lambda h: np.array([int(h[i:i + 2], 16) for i in (1, 3, 5)], float) / 255
GOLD = [hexc(h) for h in ('#4E2606', '#8E5212', '#CF8E2A', '#F6C65A', '#FFE9A6', '#FFFBE8')]
K = 2   # vẽ to rồi thu nhỏ


def ramp(cols, t):
    t = np.clip(t, 0, 1) * (len(cols) - 1)
    i = np.minimum(t.astype(int), len(cols) - 2)
    c = np.array(cols)
    return c[i] + (c[i + 1] - c[i]) * (t - i)[..., None]


def blur(a, r):
    m = int(3 * r) + 1
    k = np.exp(-.5 * (np.arange(-m, m + 1) / r) ** 2); k /= k.sum()
    for ax in (0, 1):
        p = np.pad(a, [(m, m) if i == ax else (0, 0) for i in (0, 1)], mode='edge')
        a = sum(w * (p[i:i + a.shape[0]] if ax == 0 else p[:, i:i + a.shape[1]]) for i, w in enumerate(k))
    return a


def grid(w, h):
    y, x = np.mgrid[0:h, 0:w]
    return x + .5 - w / 2, h / 2 - y - .5


def box(x, y, hx, hy, r):
    """khoảng cách có dấu, > 0 bên trong"""
    qx, qy = np.abs(x) - (hx - r), np.abs(y) - (hy - r)
    return -(np.hypot(np.maximum(qx, 0), np.maximum(qy, 0)) + np.minimum(np.maximum(qx, qy), 0) - r)


def gold(height, mask, bright=0.0, sharp=1.0):
    """khối vàng từ bản đồ độ cao: sáng theo hướng đèn + dải phản chiếu"""
    gy, gx = np.gradient(height)
    n = np.dstack([-gx * sharp, gy * sharp, np.ones_like(height)])
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    lam = (n * LIGHT).sum(2)
    t = .50 + .62 * (lam - .55) + .16 * np.sin(n[..., 1] * 5.2 + n[..., 0] * 2) + bright
    spec = np.clip((n * (LIGHT + np.array([0, 0, 1])) / np.linalg.norm(LIGHT + np.array([0, 0, 1]))).sum(2), 0, 1) ** 60
    c = ramp(GOLD, t)
    c = c + (1 - c) * (.55 * spec)[..., None]
    return np.dstack([np.clip(c, 0, 1), np.clip(mask, 0, 1)])


def over(a, b):
    """b đè lên a"""
    ba, aa = b[..., 3:], a[..., 3:]
    o = ba + aa * (1 - ba)
    rgb = (b[..., :3] * ba + a[..., :3] * aa * (1 - ba)) / np.maximum(o, 1e-5)
    return np.dstack([rgb, o])


def flat(col, a):
    return np.dstack([np.broadcast_to(hexc(col), a.shape + (3,)), np.clip(a, 0, 1)])


def save(name, a, size):
    im = Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype('uint8'), 'RGBA').convert('RGBa').resize(size, Image.LANCZOS).convert('RGBA')
    im.save(os.path.join(OUT, name + '.png'), optimize=True)
    print(name, im.size, os.path.getsize(os.path.join(OUT, name + '.png')) // 1024, 'KB')


def noise(w, h, cell, seed, tile=False):
    r = np.random.default_rng(seed)
    g = r.random((-(-h // cell) + 1, -(-w // cell) + 1)).astype('float32')
    if tile: g[-1] = g[0]; g[:, -1] = g[:, 0]
    y, x = np.mgrid[0:h, 0:w] / cell
    i, j = y.astype(int), x.astype(int)
    f, k = y - i, x - j
    f, k = f * f * (3 - 2 * f), k * k * (3 - 2 * k)
    return (g[i, j] * (1 - k) + g[i, j + 1] * k) * (1 - f) + (g[i + 1, j] * (1 - k) + g[i + 1, j + 1] * k) * f


def paw(d, x, y, s, fill=255):
    """dấu chân mèo: 1 đệm + 4 ngón"""
    e = lambda cx, cy, rx, ry: d.ellipse((x + (cx - rx) * s, y + (cy - ry) * s, x + (cx + rx) * s, y + (cy + ry) * s), fill=fill)
    e(0, .30, .46, .37); e(-.26, .42, .24, .24); e(.26, .42, .24, .24)
    e(-.62, -.10, .19, .25); e(-.23, -.44, .20, .27); e(.23, -.44, .20, .27); e(.62, -.10, .19, .25)


def stroke(d, pts, w0, w1):
    n = len(pts)
    for i, (x, y) in enumerate(pts):
        r = (w0 + (w1 - w0) * i / (n - 1)) / 2
        d.ellipse((x - r, y - r, x + r, y + r), fill=255)


def spiral(cx, cy, r0, r1, a0, a1, n=220):
    return [(cx + (r0 + (r1 - r0) * t) * math.cos(a0 + (a1 - a0) * t), cy + (r0 + (r1 - r0) * t) * math.sin(a0 + (a1 - a0) * t)) for t in np.linspace(0, 1, n)]


# ------------------------------------------------------------------ khung thẻ: gỗ óc chó, gờ vàng, chỉ vàng mảnh, góc cuộn + dấu chân

def frame():
    n = 512 * K
    x, y = grid(n, n)
    x, y = x / K, y / K
    d = box(x, y, 254, 254, 58)
    a = np.clip(d * K + .5, 0, 1)
    grain = noise(n, n, 6 * K, 3) * .5 + noise(n, n, 40 * K, 4) * .5
    wood = ramp([hexc('#24100A'), hexc('#4A2415'), hexc('#7A4426')], .35 + .5 * (grain - .5) + .28 * np.clip(y / 250, -1, 1) + .35 * np.clip(1 - np.abs(d - 5) / 3, 0, 1))
    img = np.dstack([wood, a * np.clip((24 - d) * K + .5, 0, 1)])
    # gờ vàng 17..39
    c = np.clip(1 - np.abs(d - 28) / 11, 0, 1)
    h = np.sqrt(np.clip(1 - (1 - c) ** 2, 0, 1)) * 9 * K
    img = over(img, flat('#1A0A05', .75 * np.clip(1 - np.abs(d - 28) / 15, 0, 1) ** .5))
    img = over(img, gold(blur(h, 1.2 * K), np.clip((11 - np.abs(d - 28)) * K + .5, 0, 1)))
    # bóng đổ của khung vào lòng thẻ + chỉ vàng
    img = over(img, flat('#0C0408', .55 * np.clip(1 - (d - 38) / 26, 0, 1) ** 2 * (d > 38)))
    line = np.clip(1.6 - np.abs(d - 52), 0, 1)
    # góc
    m = Image.new('L', (n, n)); dr = ImageDraw.Draw(m)
    k = K
    for sx in (0, 1):
        q = Image.new('L', (n, n)); g = ImageDraw.Draw(q)
        # 2 dải cuộn đi dọc 2 cạnh từ góc trên trái
        for flip in (0, 1):
            pts = spiral(136, 66, 3, 17, math.pi * 3.1, math.pi * .5) + [(136 - 30 * t, 83 - 5 * t) for t in np.linspace(0, 1, 60)]
            leaf = [(150 + 26 * t, 78 - 14 * t * t) for t in np.linspace(0, 1, 60)]
            for p, w0, w1 in ((pts, 4.5, 8), (leaf, 8, 1.5)):
                p = [(v, u) for u, v in p] if flip else p
                stroke(g, [(u * k, v * k) for u, v in p], w0 * k, w1 * k)
        paw(g, 76 * k, 77 * k, 26 * k)
        m = Image.fromarray(np.maximum(np.asarray(m), np.asarray(q)))
        m = m.transpose(Image.FLIP_LEFT_RIGHT)
    m = np.asarray(m).astype(float) / 255
    m = np.maximum(m, m[::-1])
    line = line * (1 - np.clip(blur(m, 7 * K) * 6, 0, 1))
    img = over(img, flat('#E9B550', line * .9))
    sh = np.roll(blur(m, 3 * K), 3 * K, axis=0)
    img = over(img, flat('#0C0408', np.clip(sh * 1.1, 0, .6) * (d > 30)))
    img = over(img, gold(blur(blur(m, 2.2 * K) * 9 * K, 1), m, .10, 1.25))
    save('frame', img, (512, 512))


# ------------------------------------------------------------------ nhung chần quả trám, ghép liền được, xám để nhân màu

def velvet():
    n = 256 * K
    y, x = np.mgrid[0:n, 0:n] / (n / 2)         # 2 × 2 ô trám
    u, v = (x + y), (x - y)
    fu, fv = np.abs((u % 1) - .5) * 2, np.abs((v % 1) - .5) * 2    # 1 ở đường chần
    ridge = np.maximum(fu, fv)
    h = 1 - np.maximum(fu ** 5, fv ** 5) * .9 - (fu * fv) ** 4 * .5
    gy, gx = np.gradient(blur(np.tile(h, (3, 3)), 2 * K)[n:2 * n, n:2 * n] * 26 * K)
    lam = .5 + .5 * np.tanh((gx * .42 * -1 * -1 + gy * .8) * 1.2)
    t = .74 + .30 * (lam - .5) - .20 * np.clip((ridge - .86) / .14, 0, 1) ** 2 + .05 * (noise(n, n, 4, 5, True) - .5)
    stud = np.hypot(np.minimum(fu, 9) - 1, np.minimum(fv, 9) - 1)
    img = np.dstack([np.repeat(np.clip(t, 0, 1)[..., None], 3, 2), np.ones((n, n))])
    # cúc vàng ở giao điểm: xám sáng (vẫn nhân màu nhung nên chìm vừa phải)
    c = np.clip(1 - stud / .115, 0, 1)
    img[..., :3] += (np.sqrt(c) * .30)[..., None]
    save('velvet', img, (256, 256))


# ------------------------------------------------------------------ tia sáng xoay chậm sau vương miện

def rays():
    n = 512 * K
    x, y = grid(n, n)
    r, a = np.hypot(x, y) / (n / 2), np.arctan2(y, x)
    w = np.zeros_like(r)
    for i in range(16):
        c, wide = i * math.tau / 16, (.115 if i % 2 == 0 else .06)
        dd = np.abs((a - c + math.pi) % math.tau - math.pi)
        w = np.maximum(w, np.clip(1 - dd / wide, 0, 1) ** .8 * (1 if i % 2 == 0 else .6))
    al = w * np.clip(1 - r, 0, 1) ** 1.25 * np.clip(r / .1, 0, 1) * .75 + .55 * np.clip(1 - r / .55, 0, 1) ** 2.2
    save('rays', np.dstack([np.ones((n, n, 3)), np.clip(al, 0, 1)]), (512, 512))


# ------------------------------------------------------------------ huy chương số mốc: vành răng cưa vàng, lòng men sẫm

def medal(name='medal', lobes=18, core=True):
    n = 256 * K
    x, y = grid(n, n)
    x, y = x / K, y / K
    r, a = np.hypot(x, y), np.arctan2(y, x)
    R = 116 + 5.5 * np.cos(a * lobes)
    d = R - r
    c = np.clip(d / 9, 0, 1)
    h = np.sqrt(1 - (1 - c) ** 2) * 8
    inner = 84 if core else 0
    if core:
        e = np.clip((r - inner) / 8, 0, 1); h = np.minimum(h, np.sqrt(1 - (1 - e) ** 2) * 8)
        bead = np.clip(1 - np.hypot(((a / math.tau * 30) % 1 - .5) * math.tau * 99 / 30, r - 99) / 5.5, 0, 1)
        h = h + np.sqrt(bead) * 5
    img = flat('#1B0A05', np.clip(d * K + 3, 0, 1) * .0)
    img = over(img, gold(blur(h * K, .9 * K), np.clip(d * K + .5, 0, 1), .06))
    if core:
        g = ramp([hexc('#FFF3C4'), hexc('#F8C957'), hexc('#D8902A')], np.clip(.42 - y / 170, 0, 1))
        img = over(img, np.dstack([g, np.clip((inner - r) * K + .5, 0, 1)]))
        img = over(img, flat('#7A4310', np.clip(1.6 - np.abs(r - inner), 0, 1) * .9))
        img = over(img, flat('#FFFFFF', .5 * np.clip(1 - np.hypot(x / 62, (y - 46) / 26), 0, 1)))
    save(name, img, (256, 256))


# ------------------------------------------------------------------ mặt nút vàng (9 mảnh; mặt bên do UI vẽ) và viền vàng rỗng (9 mảnh)

def plaque():
    n = 128 * K
    x, y = grid(n, n)
    x, y = x / K, y / K
    d = box(x, y + 0, 63, 63, 34)
    t = np.clip((y + 63) / 126, 0, 1)
    d2 = d
    base = ramp([hexc('#D98A1E'), hexc('#F2B338'), hexc('#FFD972'), hexc('#FFEFB4')], np.clip(t * 1.02, 0, 1))
    gloss = np.clip((y - 6) / 4, 0, 1) * np.clip((d2 - 5) / 3, 0, 1) * .20
    base = base + (1 - base) * gloss[..., None]
    rim = np.clip(1.8 - np.abs(d2 - 3.6), 0, 1)
    base = base + (np.array([1, .98, .86]) - base) * (rim * (.25 + .7 * np.clip(y / 40, 0, 1)))[..., None]
    img = np.dstack([base, np.clip(d2 * K + .5, 0, 1)])
    save('plaque', img, (128, 128))


def rim():
    n = 128 * K
    x, y = grid(n, n)
    x, y = x / K, y / K
    d = box(x, y, 63, 63, 32)
    c = np.clip(1 - np.abs(d - 4.2) / 4.2, 0, 1)
    img = flat('#14060A', .45 * np.clip(1 - (d - 8) / 9, 0, 1) ** 2 * (d > 7.5))
    img = over(img, gold(blur(np.sqrt(1 - (1 - c) ** 2) * 4.5 * K, .7 * K), np.clip((4.4 - np.abs(d - 4.2)) * K + .5, 0, 1), .08))
    save('rim', img, (128, 128))


# ------------------------------------------------------------------ biển đầu đề: gỗ sơn mài sẫm viền vàng (9 mảnh)

def sign():
    w, h = 512 * K, 128 * K
    x, y = grid(w, h)
    x, y = x / K, y / K
    d = box(x, y, 254, 61, 26)
    g = noise(w, h, 5 * K, 8) * .4 + noise(w, h, 64 * K, 9) * .6
    wood = ramp([hexc('#1D0B08'), hexc('#3F1A12'), hexc('#6B3320')], .42 + .28 * (g - .5) + .34 * y / 61)
    img = np.dstack([wood, np.clip(d * K + .5, 0, 1)])
    sheen = np.clip(1 - np.abs(y - 30) / 16, 0, 1) ** 2 * np.clip((d - 12) / 6, 0, 1) * .16
    img[..., :3] += sheen[..., None]
    c = np.clip(1 - np.abs(d - 7) / 6, 0, 1)
    img = over(img, gold(blur(np.sqrt(1 - (1 - c) ** 2) * 6 * K, .9 * K), np.clip((6 - np.abs(d - 7)) * K + .5, 0, 1), .04))
    img = over(img, flat('#E9B550', np.clip(1.2 - np.abs(d - 19), 0, 1) * .75))
    save('sign', img, (512, 128))


# ------------------------------------------------------------------ gối nhung + bệ vàng cho quà lớn, ánh vàng bụi

def stage():
    w, h = 512 * K, 256 * K
    x, y = grid(w, h)
    x, y = x / K, y / K
    img = np.zeros((h, w, 4))
    # 2 nhánh nguyệt quế vàng ôm 2 bên
    m = Image.new('L', (w, h)); g = ImageDraw.Draw(m)
    for s in (-1, 1):
        for i in range(11):
            t = i / 10
            a = math.radians(-78 + 128 * t)
            cx, cy = 256 + s * (132 + 58 * math.cos(a) + 10 * t), 128 - (112 * math.sin(a) + 6)
            if i < 10: stroke(g, [(cx * K, cy * K), ((256 + s * (132 + 58 * math.cos(a + .223) + 10 * (t + .1))) * K, (128 - (112 * math.sin(a + .223) + 6)) * K)], 5 * K, 4 * K)
            for o in (-1, 1):
                L, W = 33 - 9 * t, 8.6 - 2 * t
                b = a + math.pi / 2 + o * .62
                pts = []
                for k in range(25):
                    q = k / 24
                    pts.append((q * L, W * math.sin(math.pi * q ** .8)))
                pts += [(p, -q) for p, q in pts[::-1]]
                g.polygon([((cx + s * (math.cos(b) * p - math.sin(b) * q)) * K, (cy - (math.sin(b) * p + math.cos(b) * q)) * K) for p, q in pts], fill=255)
    m = np.asarray(m).astype(float) / 255
    img = over(img, flat('#0C0408', np.clip(np.roll(blur(m, 4 * K), 4 * K, 0), 0, .55)))
    img = over(img, gold(blur(blur(m, 2 * K) * 9 * K, 1), m, .06, 1.2))
    save('laurel', img, (512, 256))


for f in (frame, velvet, rays, medal, plaque, rim, sign, stage): f()
