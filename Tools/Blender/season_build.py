"""Đồ cảnh theo mùa (GDD G112), dựng bằng code như garden_build.py (gọi qua đó): mỗi mùa 4 món, tên file = <Mùa>_<Món>.
Mùa của từng món ghi ở Assets/PawAI/Scripts/Garden/Scenery/SeasonAssets.cs. Mặt trước món nhìn -Z, đáy ở y = 0, đơn vị mét.

  blender -b --factory-startup -P Tools/Blender/garden_build.py -- Assets/PawAI/Resources/Garden/Props Spring_Kumquat --tex 512 --png out/mua
"""
import math
import numpy as np
import model_kit as mk
from model_kit import Kit, rot, norm, mix, step, fbm, noise, hexc

PI = math.pi
V = lambda *p: np.array(p, float)


# -------------------------------------------------------------------------------------- khối nhỏ
def ball(k, r, mat, T, R=None, n=10, m=6, seed=None):
    """Khối cầu / bầu dục, r = 1 số hoặc (x, y, z)."""
    r = V(r, r, r) if np.isscalar(r) else V(*r)
    X, N, L = [], [], []
    for i in range(m + 1):
        b = -PI / 2 + PI * i / m
        for j in range(n + 1):
            a = 2 * PI * j / n; d = V(math.cos(b) * math.cos(a), math.sin(b), math.cos(b) * math.sin(a))
            X.append(d * r); N.append(norm(d / r)); L.append((r[1] * (b + PI / 2), a * max(r[0], r[2]), math.cos(b) * r[0]))
    w = n + 1; F = []
    for i in range(m):
        for j in range(n):
            q = [i * w + j, i * w + j + 1, (i + 1) * w + j + 1, (i + 1) * w + j]
            F.append([q[0], q[2], q[3]] if i == 0 else [q[0], q[1], q[2]] if i == m - 1 else q)
    k.add(X, N, F, mat, L, None, seed, R, T)


def leaf(k, base, way, up, L, W, mat, bend=0.25, n=3, tip=0.0, fat=0.45):
    """Lá / cánh 2 mặt: gốc ở base, vươn theo `way`, rộng nhất ở `fat`, cong xuống (bend > 0) hoặc cong lên."""
    way = norm(way); side = np.cross(way, up)
    side = norm(side) if np.linalg.norm(side) > 1e-3 else norm(np.cross(way, V(1, 0.2, 0)))
    nn = norm(np.cross(side, way))
    P = []
    for i in range(n):
        t = i / (n - 1)
        w = W / 2 * max(tip if t > 0.99 else 0.0, math.sin(PI * min(1, t / fat * 0.5 if t < fat else 0.5 + (t - fat) / (1 - fat) * 0.5)) ** 0.8, 0.12)
        c = base + way * L * t - nn * bend * L * t * t
        P.append([c - side * w, c + side * w])
    k.sheet(P, mat, thick=0.0016)


def bloom(k, c, face, r, petals, mat, core, cup=0.25, cr=0.3, wide=1.0, corelift=0.1, n=3):
    """Bông nhiều cánh quay mặt về `face`."""
    f = norm(face); u = norm(np.cross(f, V(0.3, 0.2, 1))); v = np.cross(f, u)
    a0 = k.rnd.uniform(0, 6)
    for i in range(petals):
        a = a0 + i * 2 * PI / petals
        d = u * math.cos(a) + v * math.sin(a)
        leaf(k, c + d * r * 0.1, d + f * cup, f, r, 2 * PI * r / petals * 0.85 * wide, mat, bend=0.12, n=n, tip=0.55 if n > 2 else 0.95, fat=0.66)
    if core:
        ball(k, (r * cr, r * cr * 0.7, r * cr), core, c + f * r * corelift, n=5, m=2)


def trunk(k, pts, r0, r1, mat, sides=7):
    k.tube(pts, [r0 + (r1 - r0) * i / (len(pts) - 1) for i in range(len(pts))], sides, mat)


def snow_cap(k, c, rx, h, rz=None, mat='snow', n=10):
    """Mũ tuyết úp: tròn trên, mép dày."""
    rz = rz or rx
    wob = k.rnd.uniform(0, 6)
    k.lathe([(0.94, -h * 0.25), (1.02, 0.0), (0.92, h * 0.5), (0.6, h * 0.88), (0.001, h)], n, mat, c, cap=(True, False), scale=(rx, rz), shape=lambda a, i: 1 + 0.07 * math.sin(a * 3 + wob) * (i < 3))


SNOW = lambda t: hexc('#F3F7FD') * (0.93 + 0.07 * fbm(t.P * 14, 2, 201))[:, None] * (0.86 + 0.14 * np.clip(t.N[:, 1] + 0.5, 0, 1))[:, None]
SOIL = lambda t: mk.flat(t, '#3E2C1E', 0.5)
GREEN = lambda a, b: (lambda t: mix(hexc(a), hexc(b), np.clip(t.S * 0.7 + 0.45 * t.L[:, 0] + (fbm(t.P * 40, 2, 205) - 0.5) * 0.5, 0, 1)))
PETAL = lambda a, b: (lambda t: mix(hexc(a), hexc(b), np.clip(t.L[:, 0] * 0.9 + (t.S - 0.5) * 0.35, 0, 1)))
WOOD = lambda t: mk.wood(t, '#5A3E27', '#8E6844', '#BC9468', gray=0.16, moss=0.04)
GLAZE = lambda base, dark: (lambda t: mix(hexc(base), hexc(dark), step(0.5, 0.8, fbm(t.P * [22, 6, 22], 3, 211)) * 0.5) * (1 + t.E * 0.3)[:, None])


def pot(k, r, h, mat, soil='soil', foot=True, band=None):
    k.lathe([(r * 0.62, 0.0), (r * 0.72, h * 0.06), (r * 0.9, h * 0.45), (r * 0.95, h * 0.78), (r * 1.06, h * 0.84), (r * 1.08, h * 0.97), (r * 1.0, h), (r * 0.9, h * 0.98), (r * 0.88, h * 0.88)], 20, mat, cap=(True, False))
    if band:
        k.lathe([(r * 0.915, h * 0.42), (r * 0.965, h * 0.47), (r * 0.975, h * 0.66), (r * 0.955, h * 0.71)], 20, band, cap=(False, False))
    k.lathe([(r * 0.9, h * 0.88), (r * 0.4, h * 0.95), (0.0, h * 0.97)], 14, soil, cap=(False, False))


# -------------------------------------------------------------------------------------- XUÂN
def kumquat():
    """Chậu quất Tết: tán tròn, quả vàng cam trĩu, nơ đỏ trên chậu gốm. Cao ~1,05 m."""
    k = Kit(301)
    pot(k, 0.23, 0.32, 'glaze', band='gold')
    for a, r in ((0.3, 0.045), (2.4, 0.035), (4.4, 0.03)):
        d = V(math.cos(a), 0, math.sin(a))
        trunk(k, [V(0, 0.28, 0) + d * 0.03, V(0, 0.45, 0) + d * 0.05, V(0, 0.62, 0) + d * 0.12, V(0, 0.8, 0) + d * 0.18], r * 0.7, 0.012, 'bark', 6)
    C, R = V(0, 0.73, 0), V(0.34, 0.33, 0.34)
    ball(k, R * 0.66, 'deep', C, n=12, m=7)
    n = 230
    for i in range(n):
        y = 1 - 1.86 * (i + 0.5) / n; a = i * 2.39996; q = math.sqrt(1 - y * y)
        d = V(q * math.cos(a), y, q * math.sin(a))
        p = C + d * R * k.rnd.uniform(0.66, 0.92)
        leaf(k, p, d + k.rnd.normal(size=3) * 0.45 + V(0, 0.15, 0), d + V(0, 0.8, 0), k.rnd.uniform(0.1, 0.135), 0.06, 'leaf', 0.2)
    for i in range(34):
        y = 0.9 - 1.5 * (i + 0.5) / 34; a = i * 2.39996 + 1; q = math.sqrt(max(0, 1 - y * y))
        ball(k, k.rnd.uniform(0.028, 0.036), 'fruit', C + V(q * math.cos(a), y, q * math.sin(a)) * R * 1.03, n=8, m=5)
    for s in (-1, 1):                                        # nơ đỏ mặt trước chậu
        k.sheet([[V(s * 0.012, 0.255, -0.25), V(s * 0.012, 0.225, -0.25)], [V(s * 0.06, 0.285, -0.262), V(s * 0.06, 0.2, -0.262)], [V(s * 0.1, 0.275, -0.235), V(s * 0.1, 0.205, -0.235)]], 'red', thick=0.008)
        k.sheet([[V(s * 0.006, 0.235, -0.252), V(s * 0.03, 0.235, -0.252)], [V(s * 0.035, 0.15, -0.245), V(s * 0.065, 0.16, -0.243)], [V(s * 0.05, 0.09, -0.225), V(s * 0.085, 0.105, -0.222)]], 'red', thick=0.006)
    ball(k, (0.022, 0.022, 0.016), 'red', V(0, 0.24, -0.258), n=8, m=4)
    return k, dict(glaze=GLAZE('#7E2F22', '#4A1A14'), gold=lambda t: mix(hexc('#D9A441'), hexc('#8A5A1C'), step(0.45, 0.55, 0.5 + 0.5 * np.sin(np.arctan2(t.P[:, 2], t.P[:, 0]) * 14)) * 0.7), soil=SOIL, bark=mk.bark, deep=lambda t: mk.flat(t, '#1E3D16', 0.3),
                   leaf=GREEN('#2F5E1E', '#6FA23A'), fruit=lambda t: mix(hexc('#F08A12'), hexc('#FFC23A'), np.clip(t.S * 0.8 + t.N[:, 1] * 0.3, 0, 1)), red=lambda t: mk.flat(t, '#C5281F', 0.15))


def _bonsai(seed, blossoms, petal, core, size=1.0, leaves=0, snow=False):
    """Gốc mai uốn thế trong chậu sành thấp."""
    k = Kit(seed)
    k.box((0.56, 0.15, 0.36), 'pot', (0, 0.105, 0), bevel=0.025, grain=0)
    k.box((0.61, 0.035, 0.41), 'pot', (0, 0.185, 0), bevel=0.012, grain=0)
    for x in (-0.2, 0.2):
        k.box((0.1, 0.04, 0.3), 'pot', (x, 0.02, 0), bevel=0.01)
    k.box((0.53, 0.03, 0.33), 'moss', (0, 0.2, 0), bevel=0.014)
    main = [V(-0.1, 0.19, 0), V(-0.06, 0.31, 0.01), V(0.08, 0.42, -0.02), V(0.1, 0.55, 0.02), V(-0.04, 0.68, 0.03), V(-0.07, 0.82, 0.0), V(0.03, 0.96, -0.02)]
    trunk(k, main, 0.062, 0.018, 'bark', 9)
    for a in (0.6, 2.5, 4.0, 5.3):
        d = V(math.cos(a), 0, math.sin(a))
        trunk(k, [main[0] + V(0, 0.06, 0) + d * 0.02, main[0] + V(0, 0.02, 0) + d * 0.09, main[0] + V(0, 0.0, 0) + d * 0.14], 0.03, 0.01, 'bark', 5)
    tips = []
    for at, way, L in ((2, V(1, 0.25, -0.2), 0.34), (3, V(-1, 0.3, -0.4), 0.3), (4, V(-1, 0.35, 0.3), 0.32), (4, V(0.5, 0.4, -1), 0.24), (5, V(1, 0.4, 0.2), 0.3), (5, V(-0.6, 0.6, -0.5), 0.24), (6, V(0.4, 1, 0.1), 0.16), (6, V(-0.6, 0.8, 0.3), 0.16)):
        b = [main[at]]
        d = norm(way)
        for i in range(4):
            d = norm(d + k.rnd.normal(size=3) * 0.22 + V(0, 0.08, 0))
            b.append(b[-1] + d * L / 4)
        trunk(k, b, 0.02, 0.006, 'bark', 5)
        tips += [(b[i] * (1 - t) + b[i + 1] * t, d) for i in range(1, 4) for t in (0.2, 0.7)] + [(b[-1], d)]
        for j in (2, 3):
            e = norm(d + k.rnd.normal(size=3) * 0.8 + V(0, 0.3, 0)); q = b[j] + e * 0.1
            trunk(k, [b[j], b[j] + e * 0.05, q], 0.008, 0.004, 'bark', 4); tips += [(q, e), ((q + b[j]) / 2, e)]
    for i in range(blossoms):
        p, d = tips[i % len(tips)]
        o = norm(k.rnd.normal(size=3) + V(0, 0.5, -0.5))
        bloom(k, p + o * 0.024, o, k.rnd.uniform(0.034, 0.044) * size, 5, 'petal', 'core', wide=1.15)
    for i in range(leaves):
        p, d = tips[(i * 7) % len(tips)]
        leaf(k, p, d + k.rnd.normal(size=3) * 0.7, V(0, 1, 0), 0.055, 0.02, 'leaf', 0.1)
    for i in range(14):                                     # nụ
        p, d = tips[(i * 5 + 3) % len(tips)]
        ball(k, (0.01, 0.013, 0.01), 'bud', p + norm(k.rnd.normal(size=3)) * 0.015, n=5, m=3)
    if snow:
        snow_cap(k, V(0, 0.21, 0), 0.27, 0.05, 0.17, n=12)
        for p, d in tips[1::4]:
            snow_cap(k, p + V(0, 0.008, 0), 0.032, 0.022, n=7)
    return k, petal, core


def mai():
    """Chậu mai vàng ngày Tết."""
    k, p, c = _bonsai(311, 70, '#F7C21A', '#D9781C', leaves=26)
    return k, dict(pot=GLAZE('#3F6C7E', '#1F3A48'), moss=lambda t: mk.flat(t, '#5C7A2C', 0.5), bark=lambda t: mk.bark(t, '#33271E', '#63503F', '#8C7862'), petal=PETAL('#F2A90F', '#FFE04A'), core=lambda t: mk.flat(t, '#C96A14', 0.3), leaf=GREEN('#6E9A2E', '#B5522C'), bud=lambda t: mk.flat(t, '#B8C23A', 0.2))


def barrow():
    """Xe cút kít gỗ chở đầy uất kim hương và thủy tiên. Dài ~1,35 m."""
    k = Kit(321)
    for s in (-1, 1):                                        # 2 càng chạy suốt
        k.beam(V(-0.62, 0.2, s * 0.085), V(0.72, 0.42, s * 0.25), 0.045, 0.05, 'wood', bevel=0.01)
        k.beam(V(0.3, 0.36, s * 0.2), V(0.36, 0.0, s * 0.23), 0.045, 0.045, 'wood', up=(1, 0, 0), bevel=0.008)
        k.beam(V(-0.24, 0.27, s * 0.14), V(-0.27, 0.53, s * 0.25), 0.05, 0.03, 'wood', up=(0, 0, 1))
        k.beam(V(0.32, 0.36, s * 0.2), V(0.4, 0.62, s * 0.29), 0.05, 0.03, 'wood', up=(0, 0, 1))
        for j in range(3):                                   # thành xe loe ra
            t = (j + 0.5) / 3
            k.beam(V(-0.31 - 0.05 * t, 0.3 + 0.24 * t, s * (0.14 + 0.1 * t)), V(0.37 + 0.07 * t, 0.385 + 0.22 * t, s * (0.19 + 0.09 * t)), 0.085, 0.018, 'plank', up=(0, -0.38, s), bevel=0.005, jit=0.003)
    for j in range(3):
        t = (j + 0.5) / 3
        k.beam(V(-0.3 - 0.07 * t, 0.3 + 0.24 * t, -0.14 - 0.1 * t), V(-0.3 - 0.07 * t, 0.3 + 0.24 * t, 0.14 + 0.1 * t), 0.085, 0.018, 'plank', up=(-1, 0.3, 0), bevel=0.005)
        k.beam(V(0.37 + 0.07 * t, 0.385 + 0.22 * t, -0.19 - 0.09 * t), V(0.37 + 0.07 * t, 0.385 + 0.22 * t, 0.19 + 0.09 * t), 0.085, 0.018, 'plank', up=(1, 0.3, 0), bevel=0.005)
    R, c = 0.2, V(-0.58, 0.2, 0)                             # bánh xe nan
    ring = [c + V(math.cos(a), math.sin(a), 0) * (R - 0.02) for a in np.linspace(0, 2 * PI, 19)]
    k.sweep(ring, 0.05, 0.04, 'wood'); k.sweep([c + (p - c) * (R / (R - 0.02)) * 1.0 for p in ring], 0.054, 0.006, 'iron')
    for i in range(4):
        a = i * PI / 4; d = V(math.cos(a), math.sin(a), 0) * (R - 0.03)
        k.beam(c - d, c + d, 0.022, 0.022, 'wood', up=(0, 0, 1))
    k.lathe([(0.04, -0.06), (0.045, 0), (0.04, 0.06)], 10, 'wood', c, rot('x', 90)); k.lathe([(0.014, -0.11), (0.014, 0.11)], 8, 'iron', c, rot('x', 90))
    k.box((0.72, 0.1, 0.4), 'soil', (0.04, 0.5, 0), rot('z', 7), bevel=0.045)
    for i in range(40):
        x, z = -0.27 + 0.64 * ((i * 0.7549) % 1), (-0.17 + 0.34 * ((i * 0.5698 + 0.1) % 1)) * 1.05
        b = V(x, 0.53 + 0.11 * (x + 0.3), z); h = k.rnd.uniform(0.17, 0.27); top = b + V(x * 0.14 + k.rnd.uniform(-0.03, 0.03), h, z * 0.35)
        k.tube([b, (b + top) / 2 + V(0, 0.02, 0), top], [0.007, 0.006, 0.005], 4, 'stem', cap=False)
        for q in range(2):
            a = k.rnd.uniform(0, 6.3); leaf(k, b, V(math.cos(a) * 0.45, 1, math.sin(a) * 0.45), V(math.cos(a), 0.2, math.sin(a)), h * 0.85, 0.036, 'leaf', 0.25)
        m = ('red', 'pink', 'yellow', 'white')[i % 4]
        k.lathe([(0.006, 0.0), (0.028, 0.012), (0.034, 0.034), (0.03, 0.058), (0.019, 0.076), (0.006, 0.06)], 9, m, top - V(0, 0.004, 0), rot('x', k.rnd.uniform(-12, 12)), cap=(False, False), shape=lambda a, j: 1 + 0.1 * math.cos(3 * a) * (j > 1))
    T = lambda a, b: (lambda t: mix(hexc(a), hexc(b), np.clip(t.L[:, 0] * 8 + (t.S - 0.5) * 0.3, 0, 1)))
    return k, dict(wood=WOOD, plank=lambda t: mk.paint(t, base='#7FA9A0', under='#8B7C66', peel=0.34), iron=mk.iron, soil=SOIL, stem=lambda t: mk.flat(t, '#6FA23F', 0.2), leaf=GREEN('#3F7A33', '#8DBB57'), red=T('#A81E2C', '#E8455A'), pink=T('#DB6C98', '#F9BBD2'), yellow=T('#E09A18', '#FFDB4E'), white=T('#DCE0B8', '#FBF7EA'))


def nest():
    """Tổ chim bện rơm trên chạc cây khô, 3 trứng xanh, có chồi non. Cao ~0,95 m."""
    k = Kit(331)
    trunk(k, [V(0, -0.05, 0), V(0.01, 0.2, 0), V(-0.01, 0.45, 0.01), V(0.0, 0.66, 0)], 0.085, 0.06, 'bark', 9)
    for a in (0.5, 2.0, 3.6, 5.1):
        d = V(math.cos(a), 0, math.sin(a)); trunk(k, [V(0, 0.1, 0) + d * 0.04, V(0, 0.03, 0) + d * 0.11, V(0, -0.04, 0) + d * 0.19], 0.045, 0.015, 'bark', 6)
    tips = []
    for a, h in ((0.5, 0.3), (2.5, 0.34), (4.3, 0.26)):
        d = V(math.cos(a), 0, math.sin(a)); p = [V(0, 0.6, 0) + d * 0.02, V(0, 0.68, 0) + d * 0.13, V(0, 0.8, 0) + d * 0.22, V(0, 0.64 + h, 0) + d * 0.24]
        trunk(k, p, 0.045, 0.01, 'bark', 6); tips.append((p[-1], d)); tips.append((p[2], d))
    C = V(0, 0.75, 0)
    k.lathe([(0.03, -0.055), (0.11, -0.045), (0.165, 0.0), (0.175, 0.045), (0.145, 0.06), (0.115, 0.035), (0.06, 0.0), (0.0, -0.01)], 18, 'straw', C, cap=(True, False), shape=lambda a, i: 1 + 0.05 * math.sin(a * 7 + i))
    for i in range(74):
        a = k.rnd.uniform(0, 2 * PI); y = k.rnd.uniform(-0.04, 0.065); r = 0.168 - 0.9 * max(0, -y) + k.rnd.uniform(-0.012, 0.014); w = k.rnd.uniform(0.6, 1.3)
        p = [C + V(math.cos(a + w * t) * (r + 0.02 * (t > 0.9)), y + 0.03 * (t - 0.5) * k.rnd.uniform(-1, 1), math.sin(a + w * t) * (r + 0.02 * (t > 0.9))) for t in (0, 0.33, 0.66, 1)]
        k.tube(p, 0.0045, 3, 'straw' if i % 3 else 'twig', cap=False)
    for x, z, r in ((-0.045, -0.02, 20), (0.045, -0.03, -35), (0.0, 0.05, 70)):
        ball(k, (0.036, 0.048, 0.036), 'egg', C + V(x, 0.032, z), rot('z', 62) @ rot('y', r), n=12, m=8)
    for p, d in tips:
        for i in range(4):
            leaf(k, p, d + k.rnd.normal(size=3) * 0.7 + V(0, 0.5, 0), V(0, 1, 0), 0.075, 0.036, 'leaf', 0.15)
        bloom(k, p + V(0, 0.02, -0.01), d + V(0, 0.8, -0.4), 0.036, 5, 'petal', 'core', wide=1.15)
    def egg(t):
        s = step(0.66, 0.72, noise(t.P * 150, 221)) * 0.75
        return mix(hexc('#8FD0D2') * (0.95 + 0.1 * t.N[:, 1])[:, None], hexc('#6B4A34'), s)
    return k, dict(bark=lambda t: mk.bark(t, moss=0.35), straw=lambda t: mix(hexc('#8A6A3A'), hexc('#D3B273'), np.clip(noise(t.P * [90, 260, 90], 222) * 0.8 + t.S * 0.3, 0, 1)), twig=lambda t: mk.flat(t, '#5E4630', 0.3), egg=egg, leaf=GREEN('#6DA23A', '#A9CF5F'), petal=PETAL('#F49AB8', '#FFE6EE'), core=lambda t: mk.flat(t, '#E3B03A', 0.2))


# -------------------------------------------------------------------------------------- HẠ
def sunflowers():
    """Khóm 5 cây hướng dương, cao tới ~1,45 m."""
    k = Kit(401)
    for x, z, h, r in ((0, 0.05, 1.32, 0.17), (-0.25, -0.05, 1.05, 0.15), (0.26, -0.02, 0.98, 0.145), (-0.08, -0.2, 0.68, 0.12), (0.17, 0.2, 1.12, 0.14)):
        b, top = V(x * 0.55, 0, z * 0.55), V(x, h, z - 0.03)
        k.tube([b, b * 0.6 + top * 0.4 + V(0, 0.02, 0.02), b * 0.2 + top * 0.8 + V(0, 0.02, 0.03), top + V(0, 0, 0.02)], [0.02, 0.018, 0.015, 0.013], 6, 'stem')
        for i in range(6):
            t = 0.18 + 0.12 * i; a = i * 2.4 + x * 9; d = V(math.cos(a), 0.35, math.sin(a))
            leaf(k, b * (1 - t) + top * t, d, V(0, 1, 0), 0.24 * (1 - 0.35 * t) * (0.7 + h * 0.3), 0.15 * (1 - 0.3 * t), 'leaf', 0.4, n=4, fat=0.35)
        f = norm(V(x * 0.5, 0.28, -1)); c = top; u = norm(np.cross(f, V(0, 1, 0))); v = np.cross(f, u)
        for ring, (n, L) in enumerate(((17, 1.0), (17, 0.86))):
            for i in range(n):
                a = (i + ring * 0.5) * 2 * PI / n; d = u * math.cos(a) + v * math.sin(a)
                leaf(k, c + d * r * 0.5 + f * 0.006 * ring, d + f * (0.06 + 0.2 * ring + k.rnd.uniform(-0.05, 0.05)), f, r * 0.62 * L, r * 0.24, 'petal', 0.08, fat=0.4)
        M = np.stack([u, f, v], 1)
        k.lathe([(r * 0.56, -0.02), (r * 0.58, 0.0), (r * 0.54, 0.018), (r * 0.34, 0.026), (0.001, 0.018)], 18, 'disc', c, M, cap=(True, False))
    def disc(t):
        q = t.L[:, 2] / 0.095
        d = noise(t.P * 190, 231)
        return mix(mix(hexc('#7A5A1E'), hexc('#3A2412'), step(0.25, 0.55, q)), hexc('#A8742A'), step(0.55, 0.8, d) * 0.7)
    return k, dict(stem=lambda t: mk.flat(t, '#6C8F3A', 0.25), leaf=GREEN('#35641F', '#77A23C'), petal=PETAL('#E98A0C', '#FFD02E'), disc=disc)


def parasol():
    """Ô che nắng sọc đỏ kem, dưới có tấm trải ca-rô và giỏ mây. Cao ~1,9 m."""
    k = Kit(411)
    N = 9
    P = [[V(-0.62 + 1.24 * i / N, 0.018 + 0.012 * math.sin(i * 2.1 + j * 1.3), -0.5 + 0.86 * j / 6) for j in range(7)] for i in range(N + 1)]
    k.sheet(P, 'mat', thick=0.012)
    tilt = rot('x', -13)
    O = V(0.18, 0, 0.12); ax = tilt @ V(0, 1, 0)
    k.tube([O, O + ax * 1.0, O + ax * 1.86], 0.02, 8, 'wood'); ball(k, 0.032, 'wood', O + ax * 1.88, n=8, m=5)
    n, R = 8, 0.86
    u, w = tilt @ V(1, 0, 0), tilt @ V(0, 0, 1)
    at = lambda a, r, sag=0.0: O + ax * (1.84 - 0.42 * (r / R) ** 1.55 - sag) + (u * math.cos(a) + w * math.sin(a)) * r
    for i in range(n):
        a0, a1 = 2 * PI * i / n, 2 * PI * (i + 1) / n
        P = [[at(a0 + (a1 - a0) * s, max(0.012, r * R) * (1 - 0.05 * math.sin(PI * s) * r), 0.016 * math.sin(PI * s) * r) for s in (0, 0.25, 0.5, 0.75, 1)] for r in (0, 0.3, 0.6, 0.85, 1)]
        m = 'red' if i % 2 else 'cream'
        k.sheet(P, m, thick=0.005)
        k.sheet([P[-1], [p - V(0, 0.085 * (0.55 + 0.45 * abs(math.sin(PI * 2 * s))), 0) for p, s in zip(P[-1], (0, 0.25, 0.5, 0.75, 1))]], m, thick=0.004)   # diềm
        k.tube([O + ax * 1.5, at(a0, R * 0.55, 0.02), at(a0, R * 0.98, 0.012)], 0.006, 4, 'iron', cap=False)
    c = V(-0.3, 0.03, -0.08)                                 # giỏ mây
    k.lathe([(0.13, 0), (0.15, 0.06), (0.165, 0.15), (0.172, 0.165), (0.16, 0.17), (0.145, 0.15)], 16, 'wicker', c, scale=(1.25, 0.9), cap=(True, False))
    k.lathe([(0.15, 0.13), (0.0, 0.15)], 12, 'cream', c, scale=(1.2, 0.85), cap=(False, False))
    k.tube([c + V(-0.2 * math.cos(a), 0.15 + 0.17 * math.sin(a), 0) for a in np.linspace(0, PI, 9)], 0.011, 5, 'wicker')
    for x, z in ((-0.06, -0.02), (0.05, 0.03), (0.02, -0.06)):
        ball(k, 0.045, 'apple', c + V(x, 0.175, z), n=9, m=6)
    def check(t):
        g = ((np.floor(t.L[:, 0] * 12) + 0) % 2) * 0.5 + ((np.floor(t.L[:, 1] * 9)) % 2) * 0.5
        return mix(hexc('#F4EEDF'), hexc('#4E8FBF'), g * 0.85) * (0.9 + 0.16 * noise(t.P * 260, 241))[:, None]
    wick = lambda t: mix(hexc('#7B5629'), hexc('#C99C5B'), np.clip(0.5 + 0.5 * np.sin(t.P[:, 1] * 420) * np.sign(np.sin(np.arctan2(t.P[:, 2] - c[2], t.P[:, 0] - c[0]) * 26)), 0, 1))
    k.finish_args = dict(reach=0.35, ao=0.6)
    return k, dict(mat=check, wood=WOOD, iron=mk.iron, red=lambda t: mk.cloth(t, '#D2463A'), cream=lambda t: mk.cloth(t, '#F3E8CF'), wicker=wick, apple=lambda t: mix(hexc('#B3201E'), hexc('#E6B93C'), step(0.55, 0.8, fbm(t.P * 22, 2, 242)) * 0.6))


def _rind(t, axis=1):
    """Vỏ dưa hấu: sọc lượn đậm nhạt. L của khối tiện = (dọc, vòng, bán kính)."""
    w = np.sin(t.L[:, 1] * 62 + 2.6 * (fbm(t.P * 24, 2, 251) - 0.5) * 6)
    return mix(hexc('#8DB84E'), hexc('#1F4A1C'), step(-0.1, 0.5, w)) * (0.95 + 0.1 * noise(t.P * 90, 252))[:, None]


def melons():
    """Thùng gỗ dưa hấu, 1 nửa quả và mấy miếng cắt đỏ tươi phía trước. Rộng ~0,95 m."""
    k = Kit(421)
    for y in (0.05, 0.15, 0.25):
        for s in (-1, 1):
            k.box((0.8, 0.08, 0.018), 'wood', (0, y, 0.16 + s * 0.2), bevel=0.005, jit=0.002); k.box((0.018, 0.08, 0.4), 'wood', (s * 0.395, y, 0.16), bevel=0.005, grain=2)
    for sx in (-1, 1):
        for sz in (-1, 1):
            k.box((0.035, 0.3, 0.035), 'wood', (sx * 0.37, 0.15, 0.16 + sz * 0.175), grain=1)
    k.box((0.77, 0.16, 0.37), 'hay', (0, 0.11, 0.16), bevel=0.02)
    for x, z, r, q in ((-0.21, 0.14, 0.175, 20), (0.17, 0.19, 0.19, -35), (0.0, 0.05, 0.13, 70)):
        ball(k, (r, r * 1.12, r), 'rind', V(x, 0.2 + r * 0.72, z), rot('y', q) @ rot('z', 80), n=18, m=10); k.tube([V(x, 0.2 + r * 1.68, z), V(x + 0.02, 0.2 + r * 1.68 + 0.04, z), V(x + 0.055, 0.2 + r * 1.68 + 0.045, z + 0.01)], 0.006, 5, 'stem')
    c, R = V(-0.24, 0.13, -0.24), rot('x', -62)               # nửa quả ngửa mặt cắt ra trước
    k.lathe([(1e-4, -0.14)] + [(0.14 * math.cos(b), 0.14 * math.sin(b)) for b in np.linspace(-PI / 2 + 0.25, 0, 7)], 20, 'rind', c, R, cap=(False, False))
    k.lathe([(0.14, 0.0), (0.131, 0.002), (0.0, 0.004)], 20, 'flesh', c, R, cap=(False, False))
    for x, z, y, L in ((0.12, -0.24, 18, 0.13), (0.3, -0.2, -24, 0.125), (0.2, -0.36, 50, 0.11)):      # miếng cắt tam giác đứng
        q = rot('y', y); arc = [V(L * math.sin(a), L * (1 - math.cos(a)) + 0.0, 0) for a in np.linspace(-0.62, 0.62, 7)]
        poly = [(p[0], p[1]) for p in arc] + [(0.0, L * 1.02)]
        k.prism(poly, 0.036, 'slice', V(x, 0.004, z), q)
    def slice_(t):
        r = np.hypot(t.L[:, 1] * 0 + t.L[:, 2], 0)            # khoảng tới mép vỏ: L = (y, z, x) của tấm
        d = np.hypot(t.L[:, 2], t.L[:, 0] - 0.13)
        c = mix(hexc('#E5343C'), hexc('#F6EDE0'), step(0.098, 0.112, d)); c = mix(c, hexc('#2F6A26'), step(0.113, 0.12, d))
        s = step(0.76, 0.8, noise(t.P * [95, 62, 95], 253)) * step(0.1, 0.085, d)
        return mix(c, hexc('#20140F'), s)
    def flesh(t):
        d = t.L[:, 2]; c = mix(hexc('#E5343C'), hexc('#F6EDE0'), step(0.112, 0.126, d)); c = mix(c, hexc('#2F6A26'), step(0.131, 0.137, d))
        return mix(c, hexc('#20140F'), step(0.77, 0.81, noise(t.P * 74, 254)) * step(0.11, 0.09, d) * step(0.02, 0.035, d))
    return k, dict(wood=WOOD, hay=lambda t: mix(hexc('#8F7434'), hexc('#DABF74'), noise(t.P * [160, 60, 60], 255)), rind=_rind, stem=lambda t: mk.flat(t, '#6E7A34', 0.3), slice=slice_, flesh=flesh)


def pool():
    """Bể phao tròn 2 tầng xanh trắng, nước trong, vịt cao su. Rộng ~1,1 m."""
    k = Kit(431)
    ring = lambda y, R, r, m, n=26: k.lathe([(R + r * math.cos(b), y + r * math.sin(b)) for b in np.linspace(-PI, PI, 11)], n, m, cap=(False, False))
    ring(0.075, 0.47, 0.075, 'blue'); ring(0.2, 0.47, 0.072, 'white')
    k.lathe([(0.42, 0.155), (0.2, 0.158), (0.0, 0.157)], 22, 'water', cap=(False, False))
    c = V(-0.1, 0.16, -0.06); q = rot('y', 28)
    T = lambda p: c + q @ V(*p)
    k.lathe([(0.001, -0.035), (0.09, -0.025), (0.125, 0.015), (0.115, 0.055), (0.06, 0.08), (0.001, 0.085)], 16, 'duck', c, q, cap=(False, False), scale=(0.85, 1.12))
    k.add([T(p) for p in ((-0.045, 0.05, 0.1), (0.045, 0.05, 0.1), (0, 0.12, 0.175), (0, 0.02, 0.12))], [q @ norm(V(*n)) for n in ((-1, 0.4, 0.2), (1, 0.4, 0.2), (0, 1, 0.5), (0, -0.4, 1))], [[0, 1, 2], [0, 2, 3], [1, 2, 3]], 'duck', [(0, 0, 0)] * 4)
    ball(k, 0.072, 'duck', T((0, 0.14, -0.07)), n=14, m=9)
    k.lathe([(0.001, -0.014), (0.03, -0.008), (0.034, 0.002), (0.02, 0.012), (0.001, 0.014)], 10, 'beak', T((0, 0.132, -0.145)), q, cap=(False, False), scale=(1.0, 1.15))
    for s in (-1, 1):
        ball(k, 0.0125, 'eye', T((s * 0.036, 0.158, -0.129)), n=7, m=5); ball(k, (0.02, 0.036, 0.062), 'duck', T((s * 0.103, 0.045, 0.02)), q, n=9, m=6)
    ball(k, 0.1, 'beach', V(0.22, 0.2, 0.12), rot('z', 30) @ rot('x', 20), n=18, m=10)
    def beach(t):
        i = np.floor(((np.arctan2((t.P - V(0.22, 0.2, 0.12)) @ (rot('z', 30) @ rot('x', 20))[:, 2], (t.P - V(0.22, 0.2, 0.12)) @ (rot('z', 30) @ rot('x', 20))[:, 0]) / (2 * PI)) + 0.5) * 6).astype(int) % 6
        cs = [hexc(h) for h in ('#E5484A', '#F6F1E4', '#F2B632', '#F6F1E4', '#3C8FC4', '#F6F1E4')]
        return np.stack([np.choose(i, [c[j] for c in cs]) for j in range(3)], 1)
    def water(t):
        n = fbm(t.P * [13, 1, 13], 2, 262); return mix(hexc('#3FA7C9'), hexc('#C9F0F6'), step(0.06, 0.0, np.abs(n - 0.5)) * 0.6)
    band = lambda a, b: (lambda t: mix(hexc(a), hexc(b), step(0.72, 0.76, 0.5 + 0.5 * np.sin(np.arctan2(t.P[:, 2], t.P[:, 0]) * 12)) * step(0.45, 0.47, np.hypot(t.P[:, 0], t.P[:, 2]))))
    k.finish_args = dict(dirt=0.1, ao=0.6)
    return k, dict(blue=band('#4FB0DC', '#F7FBFF'), white=band('#F4F8FA', '#F58FA8'), water=water, duck=lambda t: mk.flat(t, '#FFCF2B', 0.05), beak=lambda t: mk.flat(t, '#F07E1E', 0.05), eye=lambda t: mk.flat(t, '#17130F', 0.0), beach=beach)


# -------------------------------------------------------------------------------------- THU
def star_lantern():
    """Đèn ông sao trung thu cắm trên cán tre: sao 5 cánh giấy bóng đỏ, vành tròn, tua vàng. Cao ~1,55 m."""
    k = Kit(501)
    k.tube([V(0, -0.05, 0.02), V(0.01, 0.5, 0.02), V(0, 0.92, 0.02)], 0.016, 7, 'bamboo')
    C, R = V(0, 1.17, 0), 0.34
    tip = [C + V(math.sin(i * 2 * PI / 5) * R, math.cos(i * 2 * PI / 5) * R, 0) for i in range(5)]
    dip = [C + V(math.sin((i + 0.5) * 2 * PI / 5) * R * 0.4, math.cos((i + 0.5) * 2 * PI / 5) * R * 0.4, 0) for i in range(5)]
    for s in (-1, 1):
        h = C + V(0, 0, s * 0.1)
        for i in range(5):
            for p, q, m in ((tip[i], dip[i], 'red'), (dip[i - 1], tip[i], 'red2')):
                n = np.cross(p - h, q - h); n = norm(n if n[2] * s > 0 else -n)
                k.add([h, p, q], [n] * 3, [[0, 1, 2]], m, [(0, 0, 0), (1, 0, 0), (1, 1, 0)])
            k.tube([h, tip[i]], 0.0055, 4, 'bamboo', cap=False); k.tube([h, dip[i]], 0.0045, 4, 'bamboo', cap=False)
    for i in range(5):
        k.tube([tip[i], dip[i], tip[(i + 1) % 5]], 0.006, 4, 'bamboo', cap=False)
    k.sweep([C + V(math.sin(a), math.cos(a), 0) * (R + 0.012) for a in np.linspace(0, 2 * PI, 29)], 0.045, 0.006, 'gold')
    for i in range(20):                                      # hoa giấy viền vành
        a = i * 2 * PI / 20; bloom(k, C + V(math.sin(a), math.cos(a), 0) * (R + 0.03) + V(0, 0, -0.01), V(math.sin(a) * 0.5, math.cos(a) * 0.5, -1), 0.03, 5, 'pink' if i % 2 else 'green', None, cup=0.35)
    for i in (1, 2, 3, 4):
        p = C + V(math.sin(i * 2 * PI / 5), math.cos(i * 2 * PI / 5), 0) * (R + 0.02)
        ball(k, 0.014, 'gold', p - V(0, 0.02, 0), n=7, m=4)
        for j in range(5):
            x = (j - 2) * 0.006; k.sheet([[p + V(x - 0.003, -0.025, 0), p + V(x + 0.003, -0.025, 0)], [p + V(x * 1.9 - 0.003, -0.13, 0), p + V(x * 1.9 + 0.003, -0.13, 0)]], 'tassel', thick=0.004)
    k.lathe([(0.1, 0.0), (0.09, 0.05), (0.05, 0.07), (0.02, 0.075)], 12, 'stone', V(0, -0.02, 0.02))
    paper = lambda a, b: (lambda t: mix(hexc(a), hexc(b), np.clip(1.1 - t.L[:, 0] * 1.1, 0, 1)) * (0.94 + 0.12 * fbm(t.P * 30, 2, 271))[:, None])
    k.finish_args = dict(ao=0.35, dirt=0.15)
    return k, dict(bamboo=lambda t: mk.flat(t, '#C9A85C', 0.3), red=paper('#D0201F', '#FF8A3A'), red2=paper('#B31518', '#F7652E'), gold=lambda t: mk.flat(t, '#F0B429', 0.15), pink=lambda t: mk.flat(t, '#F285A8', 0.1), green=lambda t: mk.flat(t, '#58B56B', 0.1), tassel=lambda t: mk.flat(t, '#F6C445', 0.15), stone=mk.stone)


def _pumpkin(k, c, r, h, mat='pumpkin', yaw=0.0, n=32):
    k.lathe([(0.001, h * 0.1), (r * 0.5, 0.0), (r * 0.9, h * 0.2), (r, h * 0.5), (r * 0.88, h * 0.82), (r * 0.5, h * 0.99), (r * 0.16, h * 0.92), (0.001, h * 0.88)], n, mat, c, rot('y', yaw), cap=(False, False), shape=lambda a, i: 1 - 0.13 * (0.5 + 0.5 * math.cos(a * 8)) ** 2)
    k.tube([c + V(0, h * 0.88, 0), c + V(0.005, h * 1.08, 0), c + V(0.035, h * 1.2, 0.01)], [r * 0.14, r * 0.09, r * 0.08], 6, 'stalk')


PUMPKIN = lambda a, b: (lambda t: mix(hexc(a), hexc(b), np.clip(0.5 + 0.5 * np.cos(t.L[:, 1] * 0 + t.S * 6) * 0.3 + (fbm(t.P * 11, 3, 281) - 0.5) * 1.2, 0, 1)) * (0.72 + 0.28 * np.clip(t.A, 0, 1))[:, None])


def harvest():
    """Kiện rơm buộc dây, bí ngô to nhỏ và bắp ngô. Rộng ~1,1 m."""
    k = Kit(511)
    for c, q in ((V(0.02, 0.19, 0.12), 4), (V(-0.06, 0.53, 0.16), -9)):
        s = (0.84, 0.37, 0.42) if c[1] < 0.3 else (0.66, 0.31, 0.38)
        R = rot('y', q); k.box(s, 'hay', c, R, bevel=0.035, jit=0.012)
        for x in (-0.22, 0.22):
            k.sweep([c + R @ V(x * s[0] / 0.84, a, b) for a, b in ((-s[1] / 2, -s[2] / 2 - 0.006), (s[1] / 2 + 0.006, -s[2] / 2 - 0.006), (s[1] / 2 + 0.006, s[2] / 2))], 0.014, 0.012, 'rope', side=R @ V(1, 0, 0))
        for i in range(64):                                  # cọng rơm chìa ra
            f = k.rnd.randint(0, 3); p = V(k.rnd.uniform(-0.5, 0.5) * s[0], k.rnd.uniform(-0.5, 0.5) * s[1], -s[2] / 2)
            if f == 1: p = V(p[0], s[1] / 2, k.rnd.uniform(-0.5, 0.5) * s[2])
            if f == 2: p = V(s[0] / 2 * (1 if i % 2 else -1), p[1], k.rnd.uniform(-0.5, 0.5) * s[2])
            d = norm(k.rnd.normal(size=3) * 0.6 + norm(p) * 1.1 + V(0.5 * k.rnd.choice([-1, 1]), 0, 0)); p = c + R @ p
            k.sheet([[p, p + V(0, 0.006, 0)], [p + R @ d * 0.07, p + R @ d * 0.07 + V(0, 0.005, 0)]], 'straw', thick=0.002)
    _pumpkin(k, V(-0.3, 0, -0.25), 0.2, 0.27, yaw=15); _pumpkin(k, V(0.15, 0, -0.27), 0.14, 0.17, 'pale', 50); _pumpkin(k, V(0.42, 0, -0.16), 0.115, 0.15, yaw=80); _pumpkin(k, V(0.3, 0.375, 0.06), 0.1, 0.13, yaw=10)
    for x, a in ((-0.02, 24), (0.03, -14)):                  # bắp ngô dựa vào rơm
        q = rot('z', a) @ rot('x', 24); b = V(x, 0.02, -0.19)
        k.lathe([(0.018, 0.0), (0.034, 0.05), (0.033, 0.14), (0.02, 0.2), (0.001, 0.215)], 10, 'corn', b, q, cap=(True, False))
        for j in range(4):
            d = j * PI / 2 + 0.5; leaf(k, b, q @ V(math.cos(d) * 0.35, 1, math.sin(d) * 0.35), q @ V(math.cos(d), 0.1, math.sin(d)), 0.18, 0.055, 'husk', 0.5)
    hay = lambda t: mix(hexc('#8A6C2C'), hexc('#E3C675'), np.clip(noise(t.L * [26, 190, 190] + t.S[:, None] * 9, 282) * 0.85 + fbm(t.P * 9, 2, 283) * 0.35 - 0.1, 0, 1))
    corn = lambda t: hexc('#F2B92C') * (0.62 + 0.5 * np.abs(np.sin(t.P[:, 1] * 260) * np.sin(t.L[:, 1] * 150)) ** 0.5)[:, None]
    return k, dict(hay=hay, straw=lambda t: mk.flat(t, '#D9B964', 0.4), rope=mk.rope, pumpkin=PUMPKIN('#D9610F', '#F7982E'), pale=PUMPKIN('#DCCB9C', '#F6EED2'), stalk=lambda t: mk.flat(t, '#6B6B33', 0.4), corn=corn, husk=GREEN('#B9A558', '#E4D590'))


MAPLE = [(0, 1.0), (0.13, 0.62), (0.34, 0.72), (0.3, 0.5), (0.62, 0.5), (0.48, 0.3), (0.56, 0.12), (0.24, 0.12), (0.0, 0.0)]
MAPLE = MAPLE + [(-x, y) for x, y in MAPLE[-2:0:-1]]


def maple_leaf(k, c, n, size, mat, spin):
    n = norm(n); u = norm(np.cross(n, V(0.2, 0.1, 1))); v = np.cross(n, u)
    a, b = u * math.cos(spin) + v * math.sin(spin), v * math.cos(spin) - u * math.sin(spin)
    P = [c + (a * x + b * (y - 0.4)) * size + n * size * 0.22 * (x * x) for x, y in MAPLE]; m = c + n * 0.004; s = k.rnd.rand(); N = len(P)
    for side in (1, -1):
        k.add([m + n * 0.001 * side] + [p + n * 0.001 * side for p in P], [n * side] * (N + 1), [[0, 1 + i, 1 + (i + 1) % N] for i in range(N)], mat, [(0, 0, 0)] + [(1, x, y) for x, y in MAPLE], None, s)


def leaf_pile():
    """Đống lá phong vừa quét, cái cào tre dựa bên. Rộng ~1,1 m."""
    k = Kit(521)
    h = lambda x, z: 0.34 * max(0.0, 1 - (x * x / 0.3 + z * z / 0.22)) ** 0.9
    k.lathe([(0.5, 0.0), (0.42, 0.09), (0.28, 0.21), (0.13, 0.28), (0.001, 0.3)], 16, 'under', cap=(False, False), scale=(1.0, 0.86), shape=lambda a, i: 1 + 0.06 * math.sin(a * 4 + i))
    for i in range(112):
        r, a = math.sqrt((i + 0.5) / 112) * 1.04, i * 2.39996
        x, z = r * 0.55 * math.cos(a), r * 0.47 * math.sin(a); y = h(x, z)
        n = V(x * 1.6, 0.75, z * 1.9) + k.rnd.normal(size=3) * 0.33
        maple_leaf(k, V(x, y + 0.02 + k.rnd.uniform(0, 0.02), z), n, k.rnd.uniform(0.13, 0.185), ('red', 'orange', 'gold', 'orange')[i % 4], k.rnd.uniform(0, 6.3))
    top, low = V(0.5, 1.12, 0.26), V(0.28, 0.27, -0.13)        # cào tre
    k.tube([top, (top + low) / 2, low], 0.014, 7, 'wood')
    d = norm(low - top); s = norm(np.cross(d, V(0.2, 0.3, -1)))
    for i in range(9):
        t = (i - 4) / 4; p = low + d * 0.2 + s * 0.17 * t; k.tube([low, (low + p) / 2 + s * 0.02 * t, p, p + V(0, -0.025, -0.03)], 0.0055, 4, 'wood')
    k.beam(low + d * 0.11 - s * 0.1, low + d * 0.11 + s * 0.1, 0.014, 0.01, 'wood')
    L = lambda a, b: (lambda t: mix(hexc(a), hexc(b), np.clip(t.S * 0.8 + (1 - t.L[:, 0]) * 0.35, 0, 1)) * (1 - 0.22 * step(0.03, 0.0, np.abs(t.L[:, 1])) * t.L[:, 0])[:, None])
    return k, dict(under=lambda t: mix(hexc('#6E2A12'), hexc('#C8701F'), fbm(t.P * 24, 2, 291)), red=L('#A52316', '#E0492A'), orange=L('#D0601A', '#F59A35'), gold=L('#D99A1E', '#F7D257'), wood=lambda t: mk.wood(t, '#7A5E33', '#B08E55', '#DABB80', gray=0.1))


def mums():
    """3 chậu cúc đại đóa mùa thu: vàng, đồng, trắng. Rộng ~0,95 m."""
    k = Kit(531)
    for x, z, s, m in ((-0.24, 0.05, 1.0, 'yellow'), (0.25, 0.06, 0.92, 'bronze'), (0.02, -0.2, 0.74, 'white')):
        r, h, o = 0.155 * s, 0.2 * s, V(x, 0, z)
        k.lathe([(r * 0.66, 0.0), (r * 0.92, h * 0.78), (r * 1.06, h * 0.8), (r * 1.08, h * 0.98), (r * 0.95, h), (r * 0.9, h * 0.9)], 16, 'clay', o, cap=(True, False))
        C, R = o + V(0, h + 0.1 * s, 0), V(0.23, 0.2, 0.23) * s
        ball(k, R * 0.8, 'deep', C, n=12, m=7)
        for i in range(26):
            a = i * 2.39996 + 0.4; y = k.rnd.uniform(-0.5, 0.05); q = math.sqrt(1 - y * y); d = V(q * math.cos(a), y, q * math.sin(a)); leaf(k, C + d * R * 0.72, d, V(0, 1, 0), 0.1 * s, 0.05 * s, 'leaf', 0.25)
        for i in range(20):
            y = 1 - 1.15 * (i + 0.4) / 20; a = i * 2.39996; q = math.sqrt(max(0, 1 - y * y)); d = V(q * math.cos(a), y, q * math.sin(a)); p = C + d * R * 0.98; n = norm(d + V(0, 0.25, -0.1))
            w = 0.066 * s * k.rnd.uniform(0.9, 1.12)
            bloom(k, p - n * 0.01, n, w, 9, m, None, cup=0.1, wide=1.25, n=2); bloom(k, p + n * 0.006, n, w * 0.66, 7, m, m + '2', cup=0.55, cr=0.55, corelift=0.35, wide=1.3, n=2)
    P = lambda a, b: (lambda t: mix(hexc(a), hexc(b), np.clip(0.1 + t.S * 0.3 + 0.7 * t.L[:, 0], 0, 1)))
    D = lambda h: (lambda t: mk.flat(t, h, 0.3))
    return k, dict(clay=mk.clay, deep=lambda t: mk.flat(t, '#23401B', 0.3), leaf=GREEN('#335A24', '#6D9040'), yellow=P('#D98E0B', '#FFD83D'), bronze=P('#9C3412', '#EC7A33'), white=P('#D7CFA6', '#FFFDF2'), yellow2=D('#E8A414'), bronze2=D('#B8481A'), white2=D('#E9DFA8'))


# -------------------------------------------------------------------------------------- ĐÔNG
def snowman():
    """Người tuyết quàng khăn đỏ, mũ len xanh, mũi cà rốt, tay cành cây. Cao ~1,25 m."""
    k = Kit(601)
    lump = lambda s: (lambda a, i: 1 + 0.025 * math.sin(a * 3 + i * 1.7 + s))
    def snowball(c, r, s):
        k.lathe([(max(1e-4, r * math.cos(b)), r * 0.95 * math.sin(b)) for b in np.linspace(-PI / 2, PI / 2, 12)], 20, 'snow', c, cap=(False, False), shape=lump(s))
    snowball(V(0, 0.3, 0), 0.36, 0); snowball(V(0, 0.73, 0), 0.25, 2); snowball(V(0, 1.05, -0.01), 0.185, 4)
    snow_cap(k, V(0, 0.01, 0), 0.5, 0.1, 0.45, n=26)
    k.lathe([(0.03, 0.0), (0.026, 0.05), (0.012, 0.13), (0.001, 0.16)], 9, 'carrot', V(0, 1.05, -0.175), rot('x', -96) @ rot('z', 4), cap=(True, False))
    for s in (-1, 1):
        ball(k, 0.022, 'coal', V(s * 0.065, 1.1, -0.172), n=8, m=5)
        ball(k, (0.032, 0.02, 0.01), 'blush', V(s * 0.11, 1.03, -0.15), rot('y', -s * 34), n=8, m=4)
        b = V(s * 0.2, 0.78, 0); e = V(s * 0.5, 0.95, -0.06); k.tube([b, (b + e) / 2 + V(0, -0.01, 0), e], [0.016, 0.013, 0.008], 6, 'twig')
        for d in (V(s * 0.08, 0.07, 0), V(s * 0.1, 0.0, -0.03), V(s * 0.02, 0.1, -0.02)):
            k.tube([e - (e - b) * 0.08, e + d * 0.8], [0.008, 0.004], 5, 'twig')
    for i in range(5):
        a = (i - 2) * 0.28; ball(k, 0.011, 'coal', V(math.sin(a) * 0.1, 0.985 + 0.018 * (i - 2) ** 2 * 0.55, -0.168 + 0.006 * abs(i - 2)), n=6, m=4)
    for y, z in ((0.81, -0.238), (0.71, -0.25), (0.61, -0.226)):
        ball(k, 0.02, 'coal', V(0, y, z), n=8, m=5)
    for j in range(2):                                       # khăn quàng
        k.lathe([(0.16, -0.035), (0.205, -0.02), (0.21, 0.015), (0.165, 0.035)], 20, 'scarf', V(0, 0.885 + j * 0.032, -0.005), rot('x', 5 - j * 6), cap=(False, False))
    for x, L in ((0.07, 0.26), (0.13, 0.2)):
        k.sheet([[V(x - 0.035, 0.89, -0.195), V(x + 0.035, 0.89, -0.17)], [V(x - 0.03, 0.89 - L * 0.4, -0.265), V(x + 0.045, 0.89 - L * 0.4, -0.235)], [V(x - 0.03, 0.89 - L, -0.27), V(x + 0.05, 0.89 - L, -0.235)]], 'scarf', thick=0.014)
    q = rot('z', -7); c = V(0.005, 1.145, 0)                 # mũ len
    k.lathe([(0.172, -0.01), (0.186, 0.0), (0.188, 0.045), (0.172, 0.055)], 20, 'rib', c, q, cap=(True, False))
    k.lathe([(0.17, 0.045), (0.168, 0.09), (0.13, 0.15), (0.06, 0.185), (0.001, 0.19)], 20, 'knit', c, q, cap=(False, False)); ball(k, 0.048, 'pom', c + q @ V(0, 0.215, 0), n=12, m=8)
    knit = lambda a, b, f: (lambda t: mix(hexc(a), hexc(b), step(0.3, 0.7, 0.5 + 0.5 * np.sin(t.P[:, 1] * f))) * (0.82 + 0.3 * np.abs(np.sin(np.arctan2(t.P[:, 2], t.P[:, 0]) * 44)))[:, None])
    return k, dict(snow=SNOW, carrot=lambda t: mix(hexc('#EE7A1B'), hexc('#B9500E'), step(0.6, 0.7, noise(t.P * [20, 20, 190], 301)) * 0.6), coal=lambda t: mk.flat(t, '#1B1A1D', 0.2), blush=lambda t: mk.flat(t, '#F3B3B4', 0.05), twig=mk.bark, scarf=lambda t: mix(hexc('#C9302C'), hexc('#F3E7D2'), step(0.62, 0.68, 0.5 + 0.5 * np.sin(np.arctan2(t.P[:, 2], t.P[:, 0]) * 9 + (t.P[:, 1] < 0.84) * t.P[:, 1] * 90)) * 0.9) * (0.86 + 0.2 * noise(t.P * 190, 302))[:, None],
                   rib=knit('#F1E8D6', '#E6DAC2', 50), knit=knit('#2E6E8E', '#EFE6D3', 105), pom=lambda t: hexc('#F4ECDD') * (0.78 + 0.35 * noise(t.P * 130, 303))[:, None])


def snow_fir():
    """Cây thông nhỏ trong thùng gỗ, cành đọng tuyết, quả châu và dây đèn, sao vàng. Cao ~1,7 m."""
    k = Kit(611)
    k.lathe([(0.17, 0.0), (0.205, 0.26), (0.19, 0.26), (0.18, 0.2)], 12, 'wood', smooth=False, cap=(True, False))
    for y in (0.06, 0.2):
        k.lathe([(0.17 + 0.035 * y / 0.26 + 0.006, y), (0.17 + 0.035 * (y + 0.025) / 0.26 + 0.007, y + 0.025)], 12, 'iron', cap=(False, False), smooth=False)
    k.lathe([(0.185, 0.215), (0.1, 0.245), (0.0, 0.25)], 12, 'snow', cap=(False, False)); k.tube([V(0, 0.2, 0), V(0, 0.9, 0), V(0, 1.5, 0)], [0.045, 0.03, 0.012], 7, 'bark')
    layers = 7
    for j in range(layers):
        t = j / (layers - 1); y = 0.5 + 0.98 * t; R = 0.46 * (1 - t) ** 0.9 + 0.1; drop = 0.13 * (1 - t) + 0.05; n = 11 - j
        k.lathe([(R * 0.72, y - drop * 0.62), (R * 0.36, y), (0.01, y + 0.13)], 14, 'deep', cap=(False, False), shape=lambda a, i, n=n: 1 + 0.12 * math.cos(a * n))
        for i in range(n):
            a = (i + 0.5 * (j % 2)) * 2 * PI / n + j; d = V(math.cos(a), 0, math.sin(a)); w = R * 0.62
            b = V(0, y + 0.035, 0) + d * R * 0.12; way = d + V(0, -drop / R * 0.9, 0)
            leaf(k, b, way, V(0, 1, 0), R * 1.02, w, 'needle', 0.06, n=5, fat=0.42)
            leaf(k, b + V(0, 0.016, 0) + d * R * 0.1, way, V(0, 1, 0), R * 0.84, w * 0.62, 'snow', 0.05, n=4, fat=0.5)
            if (i + j) % 2 == 0 and j < 6:
                p = b + way / np.linalg.norm(way) * R * 0.98; ball(k, 0.032 if (i + j) % 4 else 0.027, ('red', 'gold', 'blue')[(i + j * 2) % 3], p - V(0, 0.03, 0), n=8, m=5)
    c = V(0, 1.66, 0)
    tip = [c + V(math.sin(i * PI / 5), math.cos(i * PI / 5), 0) * (0.1 if i % 2 == 0 else 0.042) for i in range(10)]
    for s in (-1, 1):
        for i in range(10):
            p, q, h = tip[i], tip[(i + 1) % 10], c + V(0, 0, s * 0.03); n = np.cross(p - h, q - h); n = norm(n if n[2] * s > 0 else -n); k.add([h, p, q], [n] * 3, [[0, 1, 2]], 'star', [(0, 0, 0)] * 3)
    for i in range(30):                                      # bóng đèn nhỏ chạy xoắn
        t = i / 29; a = t * 2 * PI * 4.2; r = (0.46 * (1 - t) ** 0.9 + 0.1) * 0.86; ball(k, 0.014, 'bulb', V(math.cos(a) * r, 0.44 + 1.0 * t, math.sin(a) * r), n=6, m=4)
    def needle(t):
        rib = np.abs(np.sin((t.L[:, 0] * 46 + np.abs(t.L[:, 1] - 0.5) * 24))) ; return mix(hexc('#17381F'), hexc('#4D8048'), np.clip(rib * 0.7 + t.L[:, 0] * 0.3 + (t.S - 0.5) * 0.25, 0, 1))
    shiny = lambda h: (lambda t: hexc(h) * (0.8 + 0.45 * np.clip(t.N[:, 1], -0.3, 1))[:, None])
    return k, dict(wood=WOOD, iron=mk.iron, bark=mk.bark, snow=SNOW, deep=lambda t: mk.flat(t, '#16311B', 0.3), needle=needle, red=shiny('#CC2B2B'), gold=shiny('#E5AE33'), blue=shiny('#3E86BF'), star=lambda t: mk.flat(t, '#FFCB3D', 0.05), bulb=lambda t: mk.flat(t, '#FFF1B8', 0.0))


def sled():
    """Xe trượt tuyết gỗ, thanh trượt đỏ cong, chở hộp quà và bó củi. Dài ~1,25 m."""
    k = Kit(621)
    for s in (-1, 1):
        z = s * 0.2; p = [V(0.58, 0.03, z), V(0.2, 0.025, z), V(-0.3, 0.025, z)] + [V(-0.45 - 0.13 * math.sin(a), 0.155 - 0.13 * math.cos(a), z) for a in np.linspace(0.1, 2.9, 8)]
        k.sweep(p, 0.035, 0.03, 'red', side=(0, 0, 1))
        for x in (-0.25, 0.1, 0.43):
            k.beam(V(x, 0.04, z), V(x, 0.2, z * 0.93), 0.035, 0.035, 'red', up=(1, 0, 0))
        k.beam(V(-0.46, 0.205, z * 0.93), V(0.58, 0.205, z * 0.93), 0.035, 0.03, 'wood')
    for i in range(5):
        k.box((1.0, 0.02, 0.076), 'wood', (0.07, 0.23, (i - 2) * 0.083), bevel=0.006, jit=0.002)
    k.tube([V(-0.52, 0.27, -0.2), V(-0.68, 0.2, -0.1), V(-0.76, 0.1, 0.02), V(-0.68, 0.2, 0.12), V(-0.52, 0.27, 0.2)], 0.01, 6, 'rope')
    k.box((0.34, 0.25, 0.3), 'gift', (-0.13, 0.367, 0.0), rot('y', 8), bevel=0.01); R = rot('y', 8)
    k.box((0.05, 0.256, 0.306), 'ribbon', (-0.13, 0.367, 0.0), R, bevel=0.004); k.box((0.346, 0.256, 0.05), 'ribbon', (-0.13, 0.367, 0.0), R, bevel=0.004)
    for s in (-1, 1):
        k.tube([V(-0.13, 0.5, 0) + R @ V(s * x, y, 0) for x, y in ((0.0, 0.0), (0.06, 0.06), (0.11, 0.05), (0.09, 0.0), (0.01, 0.0))], 0.014, 6, 'ribbon', squash=0.6)
    for i, (x, y, z) in enumerate(((0.33, 0.285, -0.1), (0.33, 0.285, 0.005), (0.33, 0.285, 0.11), (0.33, 0.375, -0.045), (0.33, 0.375, 0.06), (0.33, 0.46, 0.008))):
        k.tube([V(x - 0.19 + 0.01 * (i % 3), y, z), V(x + 0.19 - 0.008 * (i % 2), y, z)], 0.048, 9, 'bark', capmat='cut')
    k.sweep([V(0.33, 0.36 + 0.155 * math.cos(a) - 0.01, 0.005 + 0.168 * math.sin(a)) for a in np.linspace(-1.9, 1.9, 12)], 0.018, 0.012, 'rope', side=(1, 0, 0))
    snow_cap(k, V(-0.15, 0.49, 0.06), 0.13, 0.035, 0.085); snow_cap(k, V(0.33, 0.5, 0.01), 0.15, 0.04, 0.05); snow_cap(k, V(0.47, 0.235, -0.16), 0.08, 0.03, 0.05)
    cut = lambda t: mix(hexc('#D9B27C'), hexc('#8A5D35'), step(0.4, 0.9, 0.5 + 0.5 * np.sin(np.hypot(t.L[:, 1], t.L[:, 2]) * 700)) * 0.6)
    return k, dict(red=lambda t: mk.paint(t, base='#B93A2E', under='#7C5A3C', peel=0.2), wood=WOOD, rope=mk.rope, gift=lambda t: mix(hexc('#2F6B4F'), hexc('#F2EAD6'), step(0.3, 0.26, np.hypot((t.P[:, 0] * 17 + np.floor(t.P[:, 1] * 17) * 0.5 + t.P[:, 2] * 17) % 1 - 0.5, (t.P[:, 1] * 17) % 1 - 0.5)) * 0.85), ribbon=lambda t: mk.flat(t, '#D9A63A', 0.12), bark=mk.bark, cut=cut, snow=SNOW)


def red_plum():
    """Chậu mai đỏ nở giữa tuyết."""
    k, p, c = _bonsai(631, 62, '', '', size=0.95, snow=True)
    return k, dict(pot=GLAZE('#D8D5C8', '#8A8C86'), moss=lambda t: mk.flat(t, '#5C6A3C', 0.5), bark=lambda t: mk.bark(t, '#241B18', '#4C3D35', '#75645A'), petal=PETAL('#A3142B', '#EF5A72'), core=lambda t: mk.flat(t, '#F0C04A', 0.2), bud=lambda t: mk.flat(t, '#A51C32', 0.2), snow=SNOW)


MODELS = {'Spring_Kumquat': kumquat, 'Spring_Mai': mai, 'Spring_Barrow': barrow, 'Spring_Nest': nest,
          'Summer_Sunflowers': sunflowers, 'Summer_Parasol': parasol, 'Summer_Melons': melons, 'Summer_Pool': pool,
          'Autumn_StarLantern': star_lantern, 'Autumn_Harvest': harvest, 'Autumn_LeafPile': leaf_pile, 'Autumn_Mums': mums,
          'Winter_Snowman': snowman, 'Winter_Fir': snow_fir, 'Winter_Sled': sled, 'Winter_RedPlum': red_plum}
