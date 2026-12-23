"""Bảng ảnh lá + hoa cho cây cối trong vườn (22/12): từng chiếc lá, cánh hoa dựng bằng hình khối (cong, gập theo gân, lệch màu) rồi chụp bằng Cycles.
Ra 1 ảnh FoliageAtlas.png 2048² (4 × 4 ô, ô cuối chia 4), màu thật, alpha = hình lá; LeafCell (C#) giữ đúng thứ tự ô này. Không dùng ảnh ngoài nên không vướng bản quyền.

  blender -b --factory-startup -P Tools/Blender/garden_leaves.py -- <thư mục ra> [tên ô ...] [--cell 512] [--samples 48]

Có tên ô: chỉ chụp ô đó (ghi thư mục ra/cells/<ô>.npy + .png) rồi ghép lại với các ô đã có.
"""
import bpy, sys, math, os, time
import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
ARGV = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []


def opt(name, default):
    return type(default)(ARGV[ARGV.index(name) + 1]) if name in ARGV else default


CELL, SAMPLES = opt('--cell', 512), opt('--samples', 48)
UP = np.array([0.0, 0.0, 1.0])


def lin(hexs):
    h = hexs.lstrip('#')
    c = np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)])
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


def srgb(a):
    a = np.clip(a, 0, 1)
    return np.where(a <= 0.0031308, a * 12.92, 1.055 * np.power(a, 1 / 2.4) - 0.055)


def unit(v):
    v = np.asarray(v, float)
    return v / max(1e-9, np.linalg.norm(v))


def mix(a, b, t):
    return a * (1 - t) + b * t


class Soup:
    """Gom mặt tứ giác + màu đỉnh của cả ô."""

    def __init__(self):
        self.v, self.f, self.c, self.n = [], [], [], 0

    def add(self, v, f, c):
        self.v.append(np.asarray(v, float))
        self.f.append(np.asarray(f, int) + self.n)
        self.c.append(np.asarray(c, float))
        self.n += len(v)

    def grid(self, P, C):
        """P (a, b, 3) lưới điểm, C (a, b, 3) màu."""
        a, b = P.shape[:2]
        i = np.arange(a * b).reshape(a, b)
        self.add(P.reshape(-1, 3), np.c_[i[:-1, :-1].ravel(), i[:-1, 1:].ravel(), i[1:, 1:].ravel(), i[1:, :-1].ravel()], C.reshape(-1, 3))


# ------------------------------------------------------------------------------- lá

def w_oak(t):
    e = 0.27 * np.sin(np.pi * np.clip(t, 0, 1) ** 1.15) ** 0.75
    return e * (0.78 + 0.34 * np.cos(2 * np.pi * (t * 4.1 + 0.32))) + 0.012


def w_ovate(t):
    return 0.31 * np.sin(np.pi * np.clip(t, 0, 1) ** 0.72) ** 0.9 + 0.006


def w_lance(t):
    return 0.085 * np.sin(np.pi * np.clip(t, 0, 1) ** 0.8) ** 0.8 + 0.004


def w_heart(t):
    return 0.40 * np.sin(np.pi * np.clip(t * 0.93 + 0.07, 0, 1) ** 0.6) ** 0.85 + 0.004


def w_ivy(t):
    return np.interp(t, [0, 0.04, 0.16, 0.3, 0.42, 0.55, 0.75, 1], [0.05, 0.3, 0.43, 0.26, 0.3, 0.2, 0.1, 0.0]) + 0.003


def leaf(s, rng, base, d, nrm, L, w, col, rib=1.5, fold=0.25, curl=0.6, wave=0.05, veins=7, n=12, m=3, edge=None):
    """1 chiếc lá từ `base` theo hướng `d`, mặt trên ngửa về `nrm`; cong `curl` (rad), gập chữ V theo gân, gân phụ xiên."""
    d = unit(d)
    side = unit(np.cross(d, nrm))
    nrm = np.cross(side, d)
    t = np.linspace(0, 1, n + 1)
    x = np.linspace(-1, 1, 2 * m + 1)
    ang = curl * t
    ds = L / n
    fx = np.concatenate([[0], np.cumsum(np.cos((ang[:-1] + ang[1:]) / 2) * ds)])
    fz = np.concatenate([[0], np.cumsum(-np.sin((ang[:-1] + ang[1:]) / 2) * ds)])
    hw = w(t) * L
    T, X = np.meshgrid(t, x, indexing='ij')
    wob = wave * L * np.sin(T * 9 + rng.uniform(0, 6.28)) * np.abs(X) * np.sign(X)
    bend = rng.uniform(-0.12, 0.12) * L
    P = (np.asarray(base)[None, None] + d * fx[:, None, None] + nrm * fz[:, None, None] + side * (X * hw[:, None] + (bend * t ** 2)[:, None])[..., None]
         + nrm * (np.abs(X) * hw[:, None] * fold + wob * 0.4)[..., None])
    k = np.full_like(X, 1.0) - 0.10 * np.abs(X) + 0.10 * (T - 0.5)
    k = np.where(np.abs(X) < 1e-6, rib, k)
    if veins:
        k = k * (1 + 0.10 * np.cos(2 * np.pi * veins * (T - 0.32 * np.abs(X))) * (np.abs(X) > 1e-6))
    C = np.asarray(col)[None, None] * k[..., None]
    if edge is not None:
        C = np.where((np.abs(X) > 0.99)[..., None], np.asarray(edge)[None, None], C)
    s.grid(P, C)


def twig(s, pts, r0, r1, col, sides=6):
    pts = np.asarray(pts, float)
    n = len(pts)
    P = np.zeros((n, sides + 1, 3))
    for i in range(n):
        t = unit(pts[min(n - 1, i + 1)] - pts[max(0, i - 1)])
        a = unit(np.cross(t, UP if abs(t[2]) < 0.9 else np.array([1.0, 0, 0])))
        b = np.cross(t, a)
        r = r0 + (r1 - r0) * i / (n - 1)
        for k in range(sides + 1):
            q = 2 * np.pi * k / sides
            P[i, k] = pts[i] + (a * math.cos(q) + b * math.sin(q)) * r
    s.grid(P, np.broadcast_to(np.asarray(col), P.shape) * (0.8 + 0.3 * (P[..., 2:3] > pts[:, None, 2:3])))


def vary(rng, col, amount=0.16, hue=0.10):
    h = rng.normal(0, hue)
    return np.asarray(col) * np.array([1 + h * 1.4, 1 + h * 0.3, 1 - h]) * (1 + rng.normal(0, amount))


def cluster(s, rng, count, L0, L1, w, cols, R=0.46, lift=0.16, **kw):
    """Chùm lá xòe quanh tâm (nhìn từ đầu cành): lá ngoài ngả ra xa, lá giữa dựng về phía camera. R = bán kính chùm trong ô 1 × 1."""
    for i in range(count):
        t = (i + 0.5) / count
        r = R * math.sqrt(t) * 0.9
        a = i * 2.39996 + rng.normal(0, 0.25)
        L = rng.uniform(L0, L1)
        out = np.array([math.cos(a), math.sin(a), 0.0])
        z = lift * (1 - t) + rng.uniform(-0.05, 0.05)
        base = out * max(0.0, r - L * 0.62) + [0, 0, z]
        d = out * (0.55 + 0.5 * t) + np.array([rng.normal(0, 0.35), rng.normal(0, 0.35), 0.55 * (1 - t) + rng.normal(0, 0.18)])
        nrm = unit(np.array([rng.normal(0, 0.35), rng.normal(0, 0.35), 1.0]) + out * 0.25)
        c = vary(rng, cols[rng.integers(0, len(cols))]) * (0.62 + 0.38 * (1 - t) + 0.12 * rng.random())
        leaf(s, rng, base, d, nrm, L, w, c, curl=rng.uniform(0.3, 1.1), fold=rng.uniform(0.12, 0.4), **kw)


def spray(s, rng, twigs, gap, L0, L1, w, cols, R=0.47, z=0.13, fill=0, **kw):
    """Cành con tỏa quanh tâm, lá mọc so le 2 bên: mép chùm lởm chởm, hở vài khe như cành cây thật."""
    for k in range(twigs):
        t = (k + 0.5) / twigs
        a = k * 2.39996 + rng.normal(0, 0.22)
        ln = R * (0.62 + 0.38 * t) * rng.uniform(0.86, 1.0)
        d = np.array([math.cos(a), math.sin(a), 0.0])
        sd = np.array([-d[1], d[0], 0.0]) * rng.uniform(-0.5, 0.5)
        z0, z1 = z * (1 - t) + 0.02, z * (0.55 - 1.2 * t) + rng.uniform(-0.03, 0.03)
        pts = [d * ln * u + sd * ln * u * u * 0.5 + [0, 0, z0 + (z1 - z0) * u] for u in np.linspace(0, 1, 7)]
        twig(s, pts, 0.0055, 0.002, G['bark'], 5)
        n = max(3, int(ln / gap))
        for i in range(n + 1):
            u = 0.14 + 0.86 * i / n
            j = min(5, int(u * 6))
            p = pts[j] + (pts[j + 1] - pts[j]) * (u * 6 - j)
            q = unit(pts[j + 1] - pts[j])
            sg = 0.0 if i == n else (1.0 if i % 2 else -1.0)
            ld = q * rng.uniform(0.45, 0.8) + np.array([-q[1], q[0], 0]) * sg * rng.uniform(0.6, 1.0) + [0, 0, rng.normal(0.08, 0.28)]
            c = vary(rng, cols[rng.integers(0, len(cols))]) * (0.74 + 0.34 * (1 - t) + 0.08 * u)
            leaf(s, rng, p, ld, unit(np.array([rng.normal(0, 0.35), rng.normal(0, 0.35), 1.0])), rng.uniform(L0, L1) * (1.05 - 0.3 * u), w, c, curl=rng.uniform(0.2, 1.0), fold=rng.uniform(0.1, 0.4), **kw)
    if fill:
        cluster(s, rng, fill, L0, L1, w, cols, R=R * 0.5, lift=z * 0.8, **kw)


# ------------------------------------------------------------------------------- hoa

def petal(s, rng, base, d, nrm, L, wid, c0, c1, curl=0.5, cup=0.3, n=6, m=2, notch=0.0):
    """Cánh hoa: màu chuyển từ gốc c0 ra mép c1, đầu cánh tròn (hoặc khía)."""
    d = unit(d)
    side = unit(np.cross(d, nrm))
    nrm = np.cross(side, d)
    t, x = np.linspace(0, 1, n + 1), np.linspace(-1, 1, 2 * m + 1)
    hw = wid * np.clip(np.sin(np.pi * np.clip(0.12 + 0.8 * t, 0, 1) ** 0.9), 0.04, 1) ** 0.7
    T, X = np.meshgrid(t, x, indexing='ij')
    lt = T * L * (1 - notch * np.exp(-(X / 0.35) ** 2) * T ** 4)
    fx, fz = np.sin(curl * T) / max(curl, 1e-3) * lt / np.maximum(T, 1e-6), -(1 - np.cos(curl * T)) / max(curl, 1e-3) * lt / np.maximum(T, 1e-6)
    P = np.asarray(base)[None, None] + d * fx[..., None] + nrm * (fz + cup * X ** 2 * hw[:, None])[..., None] + side * (X * hw[:, None])[..., None]
    P[0] = np.asarray(base) + side * (x * hw[0])[:, None]
    C = mix(np.asarray(c0)[None, None], np.asarray(c1)[None, None], np.clip(T * 1.15, 0, 1)[..., None]) * (1 - 0.06 * np.cos(X * 9))[..., None]
    s.grid(P, C)


def ball(s, c, r, col, squash=1.0, n=6):
    a, b = np.meshgrid(np.linspace(0, np.pi, n + 1), np.linspace(0, 2 * np.pi, 2 * n + 1), indexing='ij')
    P = np.stack([np.sin(a) * np.cos(b), np.sin(a) * np.sin(b), np.cos(a) * squash], -1) * r + np.asarray(c)
    s.grid(P, np.broadcast_to(np.asarray(col), P.shape) * 1.0)


def blossom(s, rng, c, nrm, R, petals, c0, c1, eye, open_=0.9, wid=0.62, notch=0.12, stamens=9):
    """1 bông xòe `petals` cánh, quay mặt theo `nrm`."""
    nrm = unit(nrm)
    a = unit(np.cross(nrm, [0.3, 0.9, 0.1]))
    b = np.cross(nrm, a)
    ph = rng.uniform(0, 6.28)
    for k in range(petals):
        q = ph + 2 * np.pi * (k + rng.normal(0, 0.05)) / petals
        d = a * math.cos(q) + b * math.sin(q) + nrm * (1 - open_) * 1.4
        petal(s, rng, np.asarray(c) + nrm * 0.001 * k, d, nrm, R * rng.uniform(0.9, 1.08), R * wid, c0, np.asarray(c1) * rng.uniform(0.92, 1.05), curl=rng.uniform(0.1, 0.6), cup=0.25, notch=notch)
    if eye is not None:
        ball(s, np.asarray(c) + nrm * R * 0.07, R * 0.13, eye, 0.7, 4)
        for k in range(stamens):
            q = rng.uniform(0, 6.28)
            p = np.asarray(c) + (a * math.cos(q) + b * math.sin(q)) * R * rng.uniform(0.18, 0.4) + nrm * R * rng.uniform(0.16, 0.34)
            ball(s, p, R * 0.035, np.asarray(eye) * 1.05, 1, 3)


def rose(s, rng, c, nrm, R, col):
    """Hoa hồng: cánh xếp xoắn ốc, trong cụp ngoài xòe."""
    nrm = unit(nrm)
    a = unit(np.cross(nrm, [0.3, 0.9, 0.1]))
    b = np.cross(nrm, a)
    col = np.asarray(col)
    N = 24
    for k in range(N):
        t = k / (N - 1)
        q = k * 2.39996
        out = a * math.cos(q) + b * math.sin(q)
        r = R * (0.05 + 0.42 * t)
        d = out * (0.18 + 0.95 * t ** 1.4) + nrm * (1.05 - 0.92 * t)
        shade = 0.62 + 0.42 * t
        petal(s, rng, np.asarray(c) + out * r * 0.55 - nrm * R * 0.10 * t, d, nrm * (0.25 + t) - out * (1 - t), R * (0.42 + 0.28 * t), R * (0.24 + 0.26 * t),
              col * shade * 0.8, col * (shade + 0.12), curl=0.3 + 0.8 * t, cup=-0.35 + 0.2 * t, n=6, m=3)


# ------------------------------------------------------------------------------- các ô

G = {'oak': ['#45682A', '#4F7430', '#5B8036', '#3E5F27'], 'small': ['#54792F', '#628838', '#4B6E2B', '#6F9440'], 'bark': '#6B5440', 'stem': '#6E8A3C'}
G = {k: [lin(c) for c in v] if isinstance(v, list) else lin(v) for k, v in G.items()}


def c_oak(s, rng):
    spray(s, rng, 17, 0.034, 0.125, 0.175, w_oak, G['oak'], fill=16, wave=0.06, veins=5, n=18, m=2)


def c_small(s, rng):
    spray(s, rng, 19, 0.026, 0.085, 0.125, w_ovate, G['small'], fill=22, wave=0.03, veins=5, n=7, m=2)


def c_cherry(s, rng):
    for k in range(5):
        a = k * 1.2566 + 0.4
        p = np.array([math.cos(a), math.sin(a), 0]) * 0.36
        twig(s, [[0, 0, -0.06], p * 0.5 + [0, 0, -0.04], p + [0, 0, -0.05]], 0.012, 0.005, lin('#5B4238'))
    cluster(s, rng, 12, 0.10, 0.15, w_ovate, [lin('#8A8A46'), lin('#7D9145')], R=0.44, lift=0.0, wave=0.03, veins=5, n=8, m=2)
    for k in range(64):
        t = (k + 0.5) / 64
        r, a = 0.43 * math.sqrt(t), k * 2.39996 + rng.normal(0, 0.2)
        c = np.array([math.cos(a) * r, math.sin(a) * r, 0.14 * (1 - t) + rng.uniform(-0.02, 0.05)])
        pale = rng.random()
        c1 = mix(lin('#F3C3D0'), lin('#FBE9EC'), pale)
        blossom(s, rng, c, [math.cos(a) * 0.5 * t + rng.normal(0, 0.35), math.sin(a) * 0.5 * t + rng.normal(0, 0.35), 1], rng.uniform(0.05, 0.066), 5, lin('#E08CA6'), c1, lin('#E7C06A'), notch=0.2)


def c_pine(s, rng):
    pts = np.array([[0.0, y, 0.02 * math.sin(y * 5)] for y in np.linspace(-0.47, 0.40, 9)])
    twig(s, pts, 0.014, 0.006, G['bark'])
    cols = [lin(c) for c in ('#35543A', '#3F6240', '#4A6F44', '#5B7F4B')]

    def needles(p0, p1, n, L):
        ax = unit(p1 - p0)
        for i in range(n):
            t = i / n
            p = p0 + (p1 - p0) * t
            q = rng.uniform(0, 6.28)
            a = unit(np.cross(ax, UP))
            rad = a * math.cos(q) + np.cross(ax, a) * math.sin(q)
            d = unit(ax * rng.uniform(0.55, 1.0) + rad)
            ln = L * rng.uniform(0.75, 1.1) * (1 - 0.35 * t)
            sd = unit(np.cross(d, UP + 1e-3)) * 0.0024
            c = vary(rng, cols[rng.integers(0, 4)], 0.12, 0.06)
            a0, a1 = p, p + d * ln + np.array([0, 0, -0.02 * ln])
            s.add([a0 - sd, a0 + sd, a1 + sd * 0.3, a1 - sd * 0.3], [[0, 1, 2, 3]], [c * 0.7, c * 0.7, c * 1.1, c * 1.1])

    needles(pts[0], pts[-1], 420, 0.11)
    needles(pts[-2], pts[-1] + [0, 0.02, 0], 90, 0.10)
    for k in range(6):
        y = -0.36 + 0.125 * k
        for sg in (-1, 1):
            L = 0.40 * (1 - 0.105 * k)
            p0 = np.array([0, y + 0.02 * sg, 0.0])
            p1 = p0 + np.array([sg * L * 0.86, L * 0.52, rng.uniform(-0.04, 0.05)])
            twig(s, [p0, (p0 + p1) / 2, p1], 0.007, 0.003, G['bark'])
            needles(p0 + (p1 - p0) * 0.08, p1, int(230 * L / 0.4), 0.085)


def c_willow(s, rng):
    cols = [lin(c) for c in ('#7C9347', '#8BA251', '#6C8640', '#9BAF5C')]
    for k in range(7):
        x0 = -0.36 + 0.12 * k + rng.uniform(-0.02, 0.02)
        L = rng.uniform(0.78, 0.97)
        pts = [[x0 + 0.03 * math.sin(3 * t + k), 0.49 - L * t, 0.05 * math.sin(k * 2.1) + 0.02 * math.sin(4 * t)] for t in np.linspace(0, 1, 9)]
        twig(s, pts, 0.004, 0.0015, lin('#8C8A4A'), 4)
        pts = np.array(pts)
        for i in range(30):
            t = (i + 0.5) / 30
            j = min(7, int(t * 8))
            p = pts[j] + (pts[j + 1] - pts[j]) * (t * 8 - j)
            sg = 1 if i % 2 else -1
            d = np.array([sg * rng.uniform(0.35, 0.8), -1.0, rng.normal(0, 0.3)])
            leaf(s, rng, p, d, [rng.normal(0, 0.5), rng.normal(0, 0.2), 1], rng.uniform(0.10, 0.15) * (1 - 0.3 * t), w_lance, vary(rng, cols[rng.integers(0, 4)]), curl=rng.uniform(0, 0.6), veins=0, n=6, m=1)


def c_hydrangea(s, rng):
    cluster(s, rng, 9, 0.24, 0.3, w_ovate, G['oak'], R=0.47, lift=-0.12, veins=7, n=10, m=3)
    for k in range(150):
        t = (k + 0.5) / 150
        a, th = k * 2.39996, math.acos(1 - t * 0.93)
        n = np.array([math.sin(th) * math.cos(a), math.sin(th) * math.sin(a), math.cos(th)])
        c = n * np.array([0.37, 0.37, 0.27]) * rng.uniform(0.95, 1.04)
        g = rng.uniform(0.86, 1.0)
        blossom(s, rng, c, n + rng.normal(0, 0.16, 3), rng.uniform(0.052, 0.064), 4, lin('#DDE0D8') * g, lin('#F6F6F2') * g, lin('#CFD6B4'), wid=0.72, notch=0.05, stamens=0)


def w_lobe(t):
    return 0.13 * np.sin(np.pi * np.clip(t, 0, 1) ** 0.62) ** 0.55 + 0.012


def carrot_leaf(s, rng, x0):
    """1 tàu lá cà rốt nửa ô: cuống dài, 7 đôi nhánh xẻ hai lần thành thùy nhỏ hở nhau (thùy ≥ 5 điểm ảnh, thu nhỏ vẫn thấy lưa thưa)."""
    cols = [lin(c) for c in ('#5B8C3B', '#659642', '#6E9F48')]
    spine = np.array([[x0 + 0.01 * math.sin(4 * t), -0.49 + 0.93 * t, 0.0] for t in np.linspace(0, 1, 13)])
    twig(s, spine, 0.0068, 0.0022, lin('#8FA65A'), 5)

    def lobe(p, d, ln, c):
        leaf(s, rng, p, d, [rng.normal(0, 0.25), rng.normal(0, 0.25), 1], ln, w_lobe, c, veins=0, n=6, m=1, curl=0.25, rib=1.15, wave=0.0)

    def turn(d, a):
        c, q = math.cos(a), math.sin(a)
        return np.array([d[0] * c - d[1] * q, d[0] * q + d[1] * c, d[2]])

    def frond(p, d, ln, c):   # 1 nhánh lá chét: cọng + từng đôi thùy ba
        end = p + d * ln
        twig(s, [p, (p + end) / 2, end], 0.0034, 0.0014, c * 0.95, 4)
        pairs = max(1, int(round(ln / 0.044)))
        for j in range(pairs):
            u = 0.2 + 0.72 * j / pairs
            L = 0.225 * ln ** 0.62 * (1.2 - 0.6 * u)
            for sg in (-1, 1):
                q = p + d * (ln * (u + 0.05 * sg))
                e = turn(d, sg * rng.uniform(0.72, 0.9)) + [0, 0, rng.uniform(-0.05, 0.12)]
                lobe(q, e, L, c * rng.uniform(0.9, 1.08))
                if L > 0.034:
                    for sg2 in (-1, 1):
                        lobe(q + unit(e) * L * 0.42, turn(e, sg2 * 0.72), L * 0.52, c * rng.uniform(0.95, 1.14))
        for a in (-0.62, 0.0, 0.62):
            lobe(end - d * 0.012, turn(d, a), (0.058 if a == 0 else 0.044) * (0.72 + ln * 2), c * 1.1)

    for i in range(7):
        t = i / 6
        y = 0.33 + 0.54 * t ** 0.9
        k = y * 12
        a = min(11, int(k))
        p = spine[a] + (spine[a + 1] - spine[a]) * (k - a)
        c = vary(rng, cols[rng.integers(0, 3)], 0.05, 0.015) * (0.88 + 0.2 * t)
        for sg in (-1, 1):
            d = unit([sg * math.sin(1.02 - 0.3 * t), math.cos(1.02 - 0.3 * t), rng.normal(0.03, 0.05)])
            frond(p + [0, 0.006 * sg, 0], d, (0.205 if i else 0.18) * (1 - 0.66 * t) + 0.01, c * rng.uniform(0.94, 1.06))
    frond(spine[-3], unit(spine[-1] - spine[-3]), 0.13, vary(rng, cols[2], 0.05, 0.03))


def c_fern(s, rng):
    """Nửa trái: tàu dương xỉ (gốc dưới, ngọn trên; game uốn cong từng tàu thành khóm). Nửa phải (23/12): tàu lá cà rốt."""
    carrot_leaf(s, rng, 0.25)
    for f, (x0, hue) in enumerate(((-0.25, '#5F8A40'),)):
        N = 34
        pts = [np.array([x0 + 0.012 * math.sin(3 * t + f), -0.49 + 0.965 * t, 0.0]) for t in np.linspace(0, 1, N + 1)]
        twig(s, pts, 0.006, 0.0012, lin('#8A8E4E'), 5)
        col = lin(hue)
        for i in range(3, N + 1):
            t = i / N
            ln = 0.232 * math.sin(math.pi * min(1, 0.16 + t * 0.86)) ** 0.7 * (1.08 - 0.45 * t) + 0.006
            d = unit(pts[i] - pts[i - 1])
            c = vary(rng, col, 0.06, 0.04) * (0.86 + 0.28 * t)
            for sg in (-1, 1):
                q = unit(np.array([d[1], -d[0], 0]) * sg + d * 0.42 + [0, 0, rng.normal(-0.1, 0.05)])
                M = max(3, int(ln / 0.0125))
                twig(s, [pts[i], pts[i] + q * ln], 0.0016, 0.0006, c * 1.2, 3)
                for j in range(M):
                    u = (j + 0.5) / M
                    w2 = 0.0185 * (1 - 0.7 * u)
                    for sg2 in (-1, 1):
                        dd = unit(np.array([q[1], -q[0], 0]) * sg2 + q * 0.55)
                        leaf(s, rng, pts[i] + q * ln * u, dd, [0, 0, 1], w2 * 1.2, w_ovate, c, veins=0, n=3, m=1, curl=0.2, rib=1.2)


def c_rose(s, rng):
    cluster(s, rng, 40, 0.15, 0.21, w_ovate, [lin('#3F6330'), lin('#4C7237'), lin('#5A7F3C')], lift=0.02, wave=0.04, veins=6, n=9, m=2)
    for x, y, r, h in ((-0.14, 0.10, 0.155, '#EFA7B6'), (0.19, 0.15, 0.125, '#F4BFC8'), (0.05, -0.18, 0.15, '#EC9CAE'), (-0.27, -0.16, 0.10, '#F6CCD2'), (0.31, -0.10, 0.085, '#EFA7B6')):
        rose(s, rng, [x, y, 0.16], [x * 0.7, y * 0.7, 1], r, lin(h))


def c_hosta(s, rng):
    """2 lá ngọc trâm cạnh nhau, mỗi lá nửa ô: 1 lá viền kem, 1 lá xanh lam."""
    for f, (x0, hue, rim) in enumerate(((-0.25, '#64904E', '#E3E6BE'), (0.25, '#56855A', None))):
        c = lin(hue)
        twig(s, [[x0, -0.5, 0], [x0, -0.36, 0.0]], 0.011, 0.009, c * 1.25, 6)
        leaf(s, rng, [x0, -0.40, 0], [0, 1, 0], [0, 0, 1], 0.86, lambda t: 0.262 * np.sin(np.pi * np.clip(t, 0, 1) ** 0.6) ** 0.72 + 0.002, c, curl=0.12, fold=0.10, wave=0.05, veins=13, n=60, m=14,
             edge=None if rim is None else mix(c, lin(rim), 0.85), rib=1.35)

def c_ivy(s, rng):
    cluster(s, rng, 60, 0.16, 0.24, w_ivy, [lin('#3A5A2C'), lin('#456833'), lin('#54783A'), lin('#35522B')], wave=0.03, veins=3, n=16, m=3, rib=1.7)


def c_reeds(s, rng):
    cols = [lin(c) for c in ('#5F7F3A', '#6F8E42', '#829A4C', '#53712F')]
    for k in range(34):
        x = rng.normal(0, 0.10)
        ln, lean = rng.uniform(0.55, 0.96), rng.normal(0, 0.16) + x * 0.9
        leaf(s, rng, [x, -0.49, rng.uniform(-0.05, 0.05)], [lean, 1, rng.normal(0, 0.05)], [rng.normal(0, 0.8), 0, 1], ln, lambda t: 0.014 * (1 - t ** 3) + 0.001, vary(rng, cols[k % 4], 0.12, 0.08), curl=rng.uniform(0.0, 0.5), fold=0.3, veins=0, n=14, m=1, rib=1.15)
    for k in range(5):
        x, top = -0.22 + 0.11 * k + rng.uniform(-0.03, 0.03), rng.uniform(0.22, 0.46)
        b = np.array([x * 0.45, -0.49, 0.02])
        e = np.array([x, top, 0.05])
        twig(s, [b, (b + e) / 2 + [0.01, 0, 0], e], 0.006, 0.004, lin('#8A9450'), 5)
        twig(s, [e - [0, 0.17, 0], e - [0, 0.15, 0], e - [0, 0.03, 0], e], 0.012, 0.012, lin('#6A4328'), 8)
        ball(s, e, 0.0125, lin('#7A5030'), 1, 5)
        twig(s, [e, e + [0.002, 0.05, 0]], 0.003, 0.0015, lin('#A99662'), 4)


def c_wild(s, rng):
    cols = [lin(c) for c in ('#64843A', '#768F43', '#8E9C50', '#5A7833')]
    for k in range(70):
        x = rng.normal(0, 0.09)
        lean = rng.normal(0, 0.32) + x * 2.2
        leaf(s, rng, [x, -0.49, rng.uniform(-0.05, 0.05)], [lean, 1, rng.normal(0, 0.1)], [rng.normal(0, 0.8), 0, 1], rng.uniform(0.4, 0.85), lambda t: 0.009 * (1 - t ** 2.5) + 0.0008, vary(rng, cols[k % 4], 0.13, 0.09), curl=rng.uniform(0.2, 1.3), fold=0.3, veins=0, n=14, m=1, rib=1.1)
    for k in range(11):   # bông cỏ mềm rủ
        x = rng.normal(0, 0.05)
        lean, top = rng.normal(0, 0.3), rng.uniform(0.28, 0.46)
        b, e = np.array([x, -0.49, 0.03]), np.array([x + lean * 0.8, top, 0.05])
        pts = [b + (e - b) * t + np.array([lean * 0.12 * t * t, -0.05 * abs(lean) * t * t, 0]) for t in np.linspace(0, 1, 8)]
        twig(s, pts, 0.0028, 0.0015, lin('#A39A62'), 4)
        for i in range(60):
            t = rng.uniform(0.70, 1.0)
            j = min(6, int(t * 7))
            p = pts[j] + (pts[j + 1] - pts[j]) * (t * 7 - j)
            d = np.array([rng.normal(0, 0.7), rng.uniform(0.3, 1), rng.normal(0, 0.7)])
            leaf(s, rng, p, d, [0, 0, 1], rng.uniform(0.02, 0.036), w_lance, vary(rng, lin('#CDBB8A'), 0.1, 0.04), veins=0, n=3, m=1, curl=0.1, rib=1)


def c_azalea(s, rng):
    cluster(s, rng, 62, 0.12, 0.18, w_ovate, [lin('#456A30'), lin('#537A37'), lin('#618840')], lift=0.05, wave=0.03, veins=5, n=8, m=2)
    for k in range(26):
        t = (k + 0.5) / 26
        r, a = 0.41 * math.sqrt(t), k * 2.39996 + rng.normal(0, 0.25)
        pink = rng.random()
        c1 = mix(lin('#E98FAE'), lin('#F7CBD8'), pink)
        blossom(s, rng, [math.cos(a) * r, math.sin(a) * r, 0.17 * (1 - t) + 0.05], [math.cos(a) * 0.6 * t, math.sin(a) * 0.6 * t, 1], rng.uniform(0.062, 0.08), 5, mix(c1, lin('#C9527F'), 0.6), c1, lin('#F2DDB0'), wid=0.55, notch=0.03, stamens=5)


def stems(s, rng, n, x_sd, spread, top0, top1, col, r=0.0026):
    """Cọng hoa mọc từ mép dưới ô, xòe ra; trả về (đầu cọng, hướng ngọn)."""
    out = []
    for k in range(n):
        u = (k + 0.5) / n * 2 - 1
        x = rng.normal(0, x_sd)
        top = rng.uniform(top0, top1) - 0.10 * abs(u) ** 2
        e = np.array([float(np.clip(u * spread + rng.normal(0, 0.03), -0.44, 0.44)), top, rng.uniform(-0.08, 0.12)])
        b = np.array([x + u * 0.05, -0.495, 0.0])
        pts = [b + (e - b) * t + np.array([-(e[0] - b[0]) * 0.22 * math.sin(math.pi * t), 0, 0.02 * math.sin(3 * t)]) for t in np.linspace(0, 1, 8)]
        twig(s, pts, r, r * 0.6, vary(rng, col, 0.08, 0.05), 4)
        out.append((e, unit(np.asarray(pts[-1]) - np.asarray(pts[-2])), pts))
    return out


def c_lavender(s, rng):
    cols = [lin(c) for c in ('#6D8060', '#7B8F69', '#5E7352')]
    for k in range(85):   # lá xám xanh, hẹp
        x = rng.normal(0, 0.10)
        leaf(s, rng, [x, -0.495, rng.uniform(-0.08, 0.05)], [rng.normal(0, 0.45) + x * 2.5, 1, rng.normal(0, 0.15)], [rng.normal(0, 0.8), 0, 1], rng.uniform(0.18, 0.40), lambda t: 0.030 * np.sin(np.pi * np.clip(t, 0, 1) ** 0.7) ** 0.8 + 0.002, vary(rng, cols[k % 3], 0.1, 0.05), curl=rng.uniform(0, 0.7), fold=0.3, veins=0, n=8, m=1, rib=1.15)
    pal = [lin(c) for c in ('#7F69B8', '#9079C8', '#6B57A3', '#A28FD6')]
    for e, d, _ in stems(s, rng, 34, 0.05, 0.42, 0.16, 0.47, lin('#87986A')):
        n = rng.integers(8, 12)
        for i in range(n):
            t = i / (n - 1)
            p = e - d * (0.19 * (1 - t)) + 0
            w = 0.0165 * math.sin(math.pi * (0.16 + 0.76 * t)) ** 0.6
            for j in range(7):
                q = j * 0.8976 + i * 0.45
                a = unit(np.cross(d, [0, 0, 1]))
                o = a * math.cos(q) + np.cross(d, a) * math.sin(q)
                leaf(s, rng, p + o * w * 0.35, o + d * 0.75, d * 0.4 + [0, 0, 0.6], w * 1.25, w_ovate, vary(rng, pal[rng.integers(0, 4)], 0.10, 0.05), veins=0, n=3, m=1, curl=0.2, rib=1.1)


def daisy(s, rng, c, nrm, R, n, c0, c1, eye, wid=0.2):
    nrm = unit(nrm)
    a = unit(np.cross(nrm, [0.3, 0.9, 0.1]))
    b = np.cross(nrm, a)
    for k in range(n):
        q = 2 * math.pi * (k + rng.normal(0, 0.12)) / n
        d = a * math.cos(q) + b * math.sin(q) + nrm * rng.uniform(-0.05, 0.22)
        petal(s, rng, np.asarray(c) + nrm * 0.0006 * k + d * R * 0.12, d, nrm, R * rng.uniform(0.82, 0.96), R * wid, c0, np.asarray(c1) * rng.uniform(0.94, 1.04), curl=rng.uniform(0.0, 0.5), cup=0.12, n=5, m=1)
    ball(s, np.asarray(c) + nrm * R * 0.05, R * 0.26, eye, 0.55, 5)


def c_meadow(s, rng):
    """16 đầu hoa đồng nội nhìn thẳng (4 × 4 ô con, game đặt từng bông ngửa lên trời): hàng dưới cùng cánh bướm hồng, rồi cúc trắng, hoa xanh tím, hàng trên vàng / đỏ."""
    white, eye = (lin('#E4E1D4'), lin('#FCFBF6')), lin('#E3AE2C')
    pinks = [('#DE86AE', '#F5CADB'), ('#C75B92', '#E9A0C2'), ('#A83E77', '#D46FA3'), ('#EBC9D8', '#FBF0F4')]
    for i in range(16):
        c = [(i % 4 + 0.5) * 0.25 - 0.5, (i // 4 + 0.5) * 0.25 - 0.5, 0.05]
        n = [rng.normal(0, 0.14), rng.normal(0, 0.14), 1]
        row, col = i // 4, i % 4
        if row == 0:
            a, b = (lin(v) for v in pinks[col])
            daisy(s, rng, c, n, 0.112, 8, a, b, lin('#DDA832'), 0.42)
        elif row == 1:
            daisy(s, rng, c, n, (0.108, 0.1, 0.11, 0.092)[col], (19, 16, 22, 14)[col], *white, eye, (0.16, 0.19, 0.14, 0.2)[col])
        elif row == 2:
            a, b, e = (('#3F55B0', '#7088E0', '#39397A'), ('#5A67C2', '#94A2EA', '#40407C'), ('#7A5AB4', '#B296DE', '#D8B048'), ('#8E77C4', '#CDBCEC', '#E0BC58'))[col]
            daisy(s, rng, c, n, (0.1, 0.096, 0.1, 0.1)[col], (12, 11, 24, 20)[col], lin(a), lin(b), lin(e), (0.28, 0.3, 0.13, 0.15)[col])
        elif col < 2:
            blossom(s, rng, c, n, 0.095, 5, lin('#E0A41C'), lin('#F8D850'), lin('#C98E1A'), wid=0.66, notch=0.0, stamens=9)
        else:
            a, b = (('#C4301F', '#EE5A3E'), ('#D9701E', '#F6A44A'))[col - 2]
            blossom(s, rng, c, n, 0.1, 5, lin(a), lin(b), lin('#33281F') if col == 2 else lin('#D99A1E'), wid=0.78, notch=0.02, stamens=11)


def c_lotusleaf(s, rng):
    """Lá sen nhìn từ trên: tròn, lõm giữa, gân tỏa tia, mép gợn."""
    disc(s, rng, 0.475, [lin('#4F7F4C'), lin('#6C9A60')], lin('#A9C290'), 21, notch=0.0, wavy=0.03, dish=0.09)


def c_fallen(s, rng):
    """Lá rụng quanh gốc cây (nhìn từ trên)."""
    cols = [lin(c) for c in ('#A9803C', '#C09A48', '#8C6A34', '#8F9448', '#B4703A')]
    for k in range(34):
        r, a, q = 0.45 * math.sqrt(rng.random()), rng.uniform(0, 6.28), rng.uniform(0, 6.28)
        leaf(s, rng, [math.cos(a) * r, math.sin(a) * r, 0.02 + 0.001 * k], [math.cos(q), math.sin(q), 0], [rng.normal(0, 0.35), rng.normal(0, 0.35), 1], rng.uniform(0.09, 0.14), (w_oak, w_ovate)[k % 2], vary(rng, cols[k % 5], 0.12, 0.08), curl=rng.uniform(0.2, 1.0), veins=5, n=14, m=2)


def c_petals(s, rng):
    """Cánh hoa + lá rụng trên cỏ (nhìn từ trên)."""
    for k in range(130):
        r, a = 0.47 * math.sqrt(rng.random()) * (0.6 + 0.4 * rng.random()), rng.uniform(0, 6.28)
        q = rng.uniform(0, 6.28)
        c = mix(lin('#F1BECB'), lin('#FAE6EA'), rng.random())
        petal(s, rng, [math.cos(a) * r, math.sin(a) * r, 0.01 + rng.uniform(0, 0.01)], [math.cos(q), math.sin(q), rng.normal(0, 0.15)], [rng.normal(0, 0.3), rng.normal(0, 0.3), 1], rng.uniform(0.024, 0.034), 0.013, c * 0.85, c, curl=0.5, notch=0.2, n=4, m=2)
    for k in range(7):
        r, a, q = 0.4 * math.sqrt(rng.random()), rng.uniform(0, 6.28), rng.uniform(0, 6.28)
        leaf(s, rng, [math.cos(a) * r, math.sin(a) * r, 0.02], [math.cos(q), math.sin(q), 0], [rng.normal(0, 0.3), rng.normal(0, 0.3), 1], rng.uniform(0.07, 0.1), w_ovate, lin(('#B58A3E', '#C9A24B', '#8E9A48')[k % 3]), curl=0.5, veins=5)


def disc(s, rng, R, cols, rib, ribs, notch=0.35, wavy=0.012, dish=0.0):
    A, B = 24, 181
    r, a = np.linspace(0, 1, A), np.linspace(notch / 2, 2 * np.pi - notch / 2, B)
    Q, W = np.meshgrid(r, a, indexing='ij')
    ph = rng.uniform(0, 6.28, 4)
    rr = R * Q * (1 + 0.012 * np.sin(5 * W + ph[0]) * Q)
    z = 0.02 + wavy * Q ** 3 * np.sin(7 * W + ph[1]) + wavy * 0.6 * Q ** 3 * np.sin(13 * W + ph[2]) + dish * (Q ** 1.5 - 1)
    P = np.stack([rr * np.sin(W), rr * -np.cos(W), z], -1)
    tone = 0.5 + 0.25 * np.sin(3 * W + ph[3]) + 0.25 * np.sin(9 * Q + 2 * W)
    C = mix(cols[0], cols[1], np.clip(tone, 0, 1)[..., None])
    u = np.abs(((W / (2 * np.pi) * ribs) % 1) - 0.5) * 2   # 1 = giữa 2 gân, 0 = trên gân
    line = np.exp(-((1 - u) * Q * 14) ** 2) * (1 - 0.7 * Q)
    fork = np.exp(-((np.abs(u - 0.45)) * Q * 18) ** 2) * np.clip(Q - 0.45, 0, 1) * 0.9
    C = mix(C, np.asarray(rib), np.clip(line * 0.8 + fork * 0.5, 0, 0.85)[..., None])
    C = C * (1 - 0.10 * np.cos(u * np.pi) * Q)[..., None]
    C = mix(C, lin('#A8924C'), (np.clip(Q - 0.955, 0, 0.045) / 0.045 * 0.5)[..., None])
    s.grid(P, C)


def c_lilypad(s, rng):
    disc(s, rng, 0.475, [lin('#4B7436'), lin('#6B9446')], lin('#A8BE74'), 17)


CELLS = [('oak', c_oak), ('small', c_small), ('cherry', c_cherry), ('pine', c_pine),
         ('willow', c_willow), ('hydrangea', c_hydrangea), ('fern', c_fern), ('rose', c_rose),
         ('hosta', c_hosta), ('ivy', c_ivy), ('reeds', c_reeds), ('wild', c_wild),
         ('azalea', c_azalea), ('lavender', c_lavender), ('meadow', c_meadow), ('petals', c_petals),
         ('fallen', c_fallen), ('lotusleaf', c_lotusleaf), ('lilypad', c_lilypad)]


def place(i):
    """Ô thứ i nằm ở đâu trên ảnh (cột, hàng từ dưới lên, cỡ theo ô 512): 15 ô lớn, ô cuối chia 4 ô nhỏ (nhìn từ trên, vẽ bé trên màn hình)."""
    if i < 15:
        return i % 4, i // 4, 1.0
    k = i - 15
    return 3 + 0.5 * (k % 2), 3 + 0.5 * (k // 2), 0.5


# ------------------------------------------------------------------------------- chụp

def render(soup, size, translucent=0.22):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.render.engine = 'CYCLES'
    sc.cycles.device = 'CPU'
    sc.cycles.samples = SAMPLES
    sc.cycles.use_denoising = False
    sc.cycles.max_bounces = 3
    sc.cycles.diffuse_bounces = 2
    sc.render.film_transparent = True
    sc.render.resolution_x = sc.render.resolution_y = size
    sc.view_settings.view_transform = 'Raw'
    # trời sáng nhất ở phía camera: mặt lá ngửa sáng đúng màu, mặt nghiêng / nằm dưới tối dần → chùm lá có khối
    sc.world = bpy.data.worlds.new('w')
    sc.world.use_nodes = True
    nt = sc.world.node_tree
    bg = nt.nodes['Background']
    bg.inputs['Color'].default_value = (1, 1, 1, 1)
    tc, sep = nt.nodes.new('ShaderNodeTexCoord'), nt.nodes.new('ShaderNodeSeparateXYZ')
    ramp = nt.nodes.new('ShaderNodeMapRange')
    ramp.inputs['From Min'].default_value, ramp.inputs['From Max'].default_value = -0.3, 1.0
    ramp.inputs['To Min'].default_value, ramp.inputs['To Max'].default_value = 0.25, 1.36
    nt.links.new(tc.outputs['Generated'], sep.inputs[0])
    nt.links.new(sep.outputs['Z'], ramp.inputs['Value'])
    nt.links.new(ramp.outputs[0], bg.inputs['Strength'])
    m = bpy.data.materials.new('leaf')
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    out, at = nt.nodes.new('ShaderNodeOutputMaterial'), nt.nodes.new('ShaderNodeAttribute')
    at.attribute_name = 'Col'
    dif, tr, mx = nt.nodes.new('ShaderNodeBsdfDiffuse'), nt.nodes.new('ShaderNodeBsdfTranslucent'), nt.nodes.new('ShaderNodeMixShader')
    mx.inputs[0].default_value = translucent
    nt.links.new(at.outputs['Color'], dif.inputs['Color'])
    nt.links.new(at.outputs['Color'], tr.inputs['Color'])
    nt.links.new(dif.outputs[0], mx.inputs[1])
    nt.links.new(tr.outputs[0], mx.inputs[2])
    nt.links.new(mx.outputs[0], out.inputs[0])
    V, F, C = np.concatenate(soup.v), np.concatenate(soup.f), np.clip(np.concatenate(soup.c), 0, 1)
    me = bpy.data.meshes.new('m')
    me.vertices.add(len(V))
    me.vertices.foreach_set('co', V.astype(np.float32).ravel())
    me.loops.add(len(F) * 4)
    me.loops.foreach_set('vertex_index', F.astype(np.int32).ravel())
    me.polygons.add(len(F))
    me.polygons.foreach_set('loop_start', np.arange(0, len(F) * 4, 4, dtype=np.int32))
    me.polygons.foreach_set('loop_total', np.full(len(F), 4, np.int32))
    me.polygons.foreach_set('use_smooth', np.full(len(F), True))
    me.update(calc_edges=True)
    ca = me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT')
    ca.data.foreach_set('color', np.c_[C, np.ones(len(C))].astype(np.float32).ravel())
    me.materials.append(m)
    sc.collection.objects.link(bpy.data.objects.new('m', me))
    cam = bpy.data.objects.new('Cam', bpy.data.cameras.new('Cam'))
    sc.collection.objects.link(cam)
    cam.data.type, cam.data.ortho_scale, cam.location = 'ORTHO', 1.0, (0, 0, 3)
    sc.camera = cam
    sc.render.image_settings.file_format, sc.render.image_settings.color_depth = 'OPEN_EXR', '32'
    sc.render.filepath = os.path.join(bpy.app.tempdir, 'c.exr')
    bpy.ops.render.render(write_still=True)
    im = bpy.data.images.load(sc.render.filepath)
    im.colorspace_settings.name = 'Non-Color'
    im.alpha_mode = 'CHANNEL_PACKED'
    a = np.empty(size * size * 4, np.float32)
    im.pixels.foreach_get(a)
    return a.reshape(size, size, 4), len(F)


def bleed(a):
    """RGB (nhân sẵn alpha) → màu thật, lan màu mép lá ra vùng trong suốt để ảnh thu nhỏ không viền tối."""
    rgb, w = a[..., :3].copy(), a[..., 3:4].copy()
    pyr = [(rgb, w)]
    while pyr[-1][0].shape[0] > 1:
        r, k = pyr[-1]
        h = r.shape[0] // 2
        pyr.append((r.reshape(h, 2, h, 2, 3).mean((1, 3)), k.reshape(h, 2, h, 2, 1).mean((1, 3))))
    col = pyr[-1][0] / np.maximum(pyr[-1][1], 1e-4)
    for r, k in reversed(pyr[:-1]):
        up = col.repeat(2, 0).repeat(2, 1)
        t = np.clip(k * 3, 0, 1)
        col = up * (1 - t) + r / np.maximum(k, 1e-4) * t
    return col


def save_png(path, rgba):
    h, w = rgba.shape[:2]
    im = bpy.data.images.new('o', w, h, alpha=True, float_buffer=False)
    im.alpha_mode = 'CHANNEL_PACKED'
    im.colorspace_settings.name = 'Non-Color'
    im.pixels.foreach_set(np.clip(rgba, 0, 1).astype(np.float32).ravel())
    im.filepath_raw, im.file_format = path, 'PNG'
    im.save()


def atlas(cells_, file, seed):
    """Chụp từng ô rồi ghép thành <thư mục ra>/<file>.png (dùng chung với walk_leaves.py)."""
    out = ARGV[0]
    cells = os.path.join(out, 'cells')
    os.makedirs(cells, exist_ok=True)
    names = [n for n, _ in cells_]
    pick = [a for a in ARGV[1:] if a in names]
    for i, (name, fn) in enumerate(cells_):
        if pick and name not in pick or '--join' in ARGV:
            continue
        t0 = time.time()
        s = Soup()
        fn(s, np.random.default_rng(seed + i))
        a, faces = render(s, CELL)
        o = np.concatenate([srgb(bleed(a)), a[..., 3:4]], -1)
        np.save(os.path.join(cells, name + '.npy'), o.astype(np.float32))
        k = o[..., 3] > 0.45
        print('Ô', name, faces, 'mặt, phủ', round(float(k.mean()), 2), 'màu tuyến tính', [round(float(x), 3) for x in (a[..., :3][k] / a[..., 3:4][k]).mean(0)], round(time.time() - t0, 1), 's', flush=True)
    if all(os.path.exists(os.path.join(cells, n + '.npy')) for n in names):
        W = np.zeros((CELL * 4, CELL * 4, 4), np.float32)
        for i, n in enumerate(names):
            o = np.load(os.path.join(cells, n + '.npy'))
            cx, cy, k = place(i)
            if k < 1:   # thu nhỏ theo alpha
                h = CELL // 2
                q = o.reshape(h, 2, h, 2, 4)
                al = q[..., 3:4].mean((1, 3))
                o = np.concatenate([(q[..., :3] * np.maximum(q[..., 3:4], 1e-3)).sum((1, 3)) / np.maximum(q[..., 3:4], 1e-3).sum((1, 3)), al], -1)
            o[:2, :, 3] = o[-2:, :, 3] = 0   # viền ô trong suốt: ảnh thu nhỏ không lem sang ô bên
            o[:, :2, 3] = o[:, -2:, 3] = 0
            x, y, m = int(cx * CELL), int(cy * CELL), o.shape[0]
            W[y:y + m, x:x + m] = o
        save_png(os.path.join(out, file + '.png'), W)
        print('GHI', os.path.join(out, file + '.png'), W.shape, flush=True)


if __name__ == '__main__':
    atlas(CELLS, 'FoliageAtlas', 100)
