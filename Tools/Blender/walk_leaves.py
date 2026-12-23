"""Bảng ảnh cây cỏ hoang của tuyến đi dạo (23/12): thông ba lá, phong đỏ, cỏ hồng, cỏ lau, cánh bướm, lupin, dã quỳ, tử đằng, cỏ ba lá...
Cùng cách làm với garden_leaves.py (từng lá, cánh hoa dựng khối rồi chụp bằng Cycles), ra FoliageWild.png 2048² (4 × 4 ô, ô cuối chia 4).
WildCell (C#, Garden/Scenery/Foliage.cs) giữ đúng thứ tự ô này.

  blender -b --factory-startup -P Tools/Blender/walk_leaves.py -- <thư mục ra> [tên ô ...] [--cell 512] [--samples 48]
"""
import sys, os, math, time
import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import garden_leaves as g
from garden_leaves import lin, mix, unit, vary, leaf, twig, petal, ball, blossom, daisy, cluster, stems, w_ovate, w_lance, w_ivy, G


def side_leaves(s, rng, n, x_sd, lo, hi, wid, cols, spread=2.4, lean=0.3, curl=(0.2, 1.2), y=-0.495):
    """Lá hẹp mọc từ mép dưới, xòe ra 2 bên."""
    for k in range(n):
        x = rng.normal(0, x_sd)
        leaf(s, rng, [x, y, rng.uniform(-0.08, 0.05)], [rng.normal(0, lean) + x * spread, 1, rng.normal(0, 0.12)], [rng.normal(0, 0.8), 0, 1], rng.uniform(lo, hi),
             lambda t: wid * (1 - t ** 2.5) + 0.0008, vary(rng, cols[k % len(cols)], 0.12, 0.07), curl=rng.uniform(*curl), fold=0.3, veins=0, n=14, m=1, rib=1.12)


def at(pts, t):
    """Điểm + hướng tại t (0..1) trên cọng."""
    n = len(pts) - 1
    j = min(n - 1, int(t * n))
    p, q = np.asarray(pts[j], float), np.asarray(pts[j + 1], float)
    return p + (q - p) * (t * n - j), unit(q - p)


# ------------------------------------------------------------------------------- ô

def c_pinetuft(s, rng):
    """Túm lá thông ba lá: kim dài mềm tỏa quanh đầu cành, vài túm chồng nhau."""
    cols = [lin(c) for c in ('#587A3A', '#6B8C45', '#7E9C50', '#4C6B34')]
    spots = [(0.0, 0.02, 0.1, 1.0)] + [(0.26 * math.cos(a), 0.26 * math.sin(a), 0.02, 0.86) for a in np.linspace(0.3, 0.3 + 2 * math.pi, 7)[:-1]]
    for i, (x, y, z, k) in enumerate(spots):
        c = np.array([x, y, z])
        o = unit([x, y, 0.35])
        twig(s, [[x * 0.1, y * 0.1, -0.1], c * 0.6 + [0, 0, -0.03], c], 0.009, 0.006, G['bark'])
        for n in range(230):
            q, h = rng.uniform(0, 6.28), rng.uniform(-0.25, 1.0)
            d = unit(np.array([math.cos(q), math.sin(q), 0]) * math.sqrt(max(0, 1 - h * h)) + np.array([0, 0, h]) + o * 0.55)
            ln = 0.235 * k * rng.uniform(0.75, 1.08)
            sd = unit(np.cross(d, [0.02, 0.01, 1])) * 0.0024
            col = vary(rng, cols[rng.integers(0, 4)], 0.12, 0.07) * 1.15
            p0, p1 = c + d * 0.008, c + d * ln * 0.55
            p2 = c + d * ln + np.array([0, -0.03, -0.02]) * ln / 0.2
            s.add([p0 - sd, p0 + sd, p1 + sd, p1 - sd, p2 + sd * 0.25, p2 - sd * 0.25], [[0, 1, 2, 3], [3, 2, 4, 5]], [col * 0.6, col * 0.6, col, col, col * 1.22, col * 1.22])


def w_mlobe(t):
    return 0.2 * np.sin(np.pi * np.clip(t, 0, 1) ** 0.62) ** 0.7 * (1 + 0.16 * np.cos(2 * np.pi * (t * 3.2 + 0.25))) + 0.004


def maple_leaf(s, rng, base, d, nrm, L, col):
    d = unit(d)
    nrm = unit(np.asarray(nrm, float) - d * np.dot(nrm, d))
    side = np.cross(d, nrm)
    stalk = np.asarray(base) + d * L * 0.3
    twig(s, [base, (np.asarray(base) + stalk) / 2, stalk], 0.0028, 0.0018, np.asarray(col) * 0.8, 4)
    for a, k in ((-1.75, 0.5), (-0.88, 0.82), (0.0, 1.0), (0.88, 0.82), (1.75, 0.5)):
        q = d * math.cos(a) + side * math.sin(a)
        leaf(s, rng, stalk - q * L * 0.03, q, nrm, L * 0.72 * k, w_mlobe, np.asarray(col) * rng.uniform(0.94, 1.06), curl=rng.uniform(0.05, 0.45), fold=0.12, veins=3, n=12, m=2, rib=1.25, wave=0.02)


def c_maple(s, rng):
    cols = [lin(c) for c in ('#B8391F', '#D4582A', '#E07B32', '#9E2C1C', '#E79C42', '#C9482A')]
    for k in range(9):
        a = k * 2.39996
        ln = rng.uniform(0.3, 0.42)
        e = np.array([math.cos(a) * ln, math.sin(a) * ln, rng.uniform(-0.03, 0.04)])
        twig(s, [[0, 0, 0.02], e * 0.5 + [0, 0, 0.04], e], 0.007, 0.0025, lin('#6B4A3C'), 5)
    for k in range(58):
        t = (k + 0.5) / 58
        r, a = 0.41 * math.sqrt(t), k * 2.39996 + rng.normal(0, 0.25)
        o = np.array([math.cos(a), math.sin(a), 0])
        L = rng.uniform(0.125, 0.175)
        c = vary(rng, cols[rng.integers(0, 6)], 0.1, 0.05) * (0.78 + 0.3 * (1 - t))
        maple_leaf(s, rng, o * max(0, r - L * 0.75) + [0, 0, 0.17 * (1 - t) + rng.uniform(-0.03, 0.04)], o * (0.6 + 0.4 * t) + [rng.normal(0, 0.35), rng.normal(0, 0.35), rng.normal(0.05, 0.2)],
                   [rng.normal(0, 0.35), rng.normal(0, 0.35), 1], L, c)


def c_muhly(s, rng):
    """Cỏ hồng Đà Lạt: gốc lá mảnh xanh xám, phía trên là lớp bông li ti hồng bồng bềnh như khói."""
    side_leaves(s, rng, 95, 0.085, 0.3, 0.55, 0.0055, [lin(c) for c in ('#7F8F5A', '#8E9A62', '#6E8050', '#A19C66')], 2.6, 0.32)
    pal = [lin(c) for c in ('#D77F9E', '#E59BB4', '#C96A8D', '#F0B9CB', '#B95B80')]
    for k in range(58):
        u = (k + 0.5) / 58 * 2 - 1
        b = np.array([rng.normal(0, 0.05) + u * 0.05, -0.495, rng.uniform(-0.08, 0.04)])
        e = np.array([np.clip(u * 0.42 + rng.normal(0, 0.05), -0.46, 0.46), rng.uniform(0.16, 0.47) - 0.14 * u * u, rng.uniform(-0.12, 0.12)])
        pts = [b + (e - b) * t + np.array([-(e[0] - b[0]) * 0.25 * math.sin(math.pi * t), 0, 0]) for t in np.linspace(0, 1, 9)]
        twig(s, pts, 0.0019, 0.001, vary(rng, lin('#B58E77'), 0.08, 0.04), 4)
        hue = pal[rng.integers(0, 5)]
        for i in range(185):   # hạt nhỏ trên nhánh tơ
            t = 0.42 + 0.58 * rng.random() ** 0.8
            p, d = at(pts, t)
            w = 0.062 * math.sin(math.pi * min(1, (t - 0.36) / 0.68)) ** 0.7 + 0.004
            q = rng.uniform(0, 6.28)
            o = np.array([math.cos(q), rng.uniform(-0.1, 0.9), math.sin(q)])
            leaf(s, rng, p + o * w * rng.random() ** 0.6, unit(o + d * 1.2), [0, 0, 1], rng.uniform(0.015, 0.028), w_lance, vary(rng, hue, 0.12, 0.03) * (0.8 + 0.35 * t), veins=0, n=3, m=1, curl=0.1, rib=1)


def c_silver(s, rng):
    """Cỏ lau: lá dài cong + bông tơ bạc ngả 1 phía."""
    side_leaves(s, rng, 60, 0.07, 0.5, 0.95, 0.0085, [lin(c) for c in ('#7C8F4B', '#93A15A', '#6A7F42', '#B0AC6B')], 1.9, 0.26, (0.4, 1.5))
    for k in range(11):
        u = (k + 0.5) / 11 * 2 - 1
        b = np.array([u * 0.04, -0.495, 0.0])
        e = np.array([u * 0.33 + rng.normal(0, 0.03), rng.uniform(0.28, 0.45) - 0.1 * abs(u), rng.uniform(-0.05, 0.1)])
        pts = [b + (e - b) * t + np.array([-(e[0] - b[0]) * 0.2 * math.sin(math.pi * t), 0, 0]) for t in np.linspace(0, 1, 9)]
        twig(s, pts, 0.0036, 0.002, lin('#B7A777'), 5)
        sw = 1 if rng.random() < 0.7 else -1
        for i in range(170):   # tơ bông
            t = rng.uniform(0.62, 1.0)
            p, d = at(pts, t)
            w = math.sin(math.pi * min(1, (t - 0.55) / 0.52)) ** 0.6
            o = np.array([sw * rng.uniform(0.0, 1.0) + rng.normal(0, 0.25), rng.uniform(0.35, 1.1), rng.normal(0, 0.5)])
            c = mix(lin('#D8CBB2'), lin('#F6F0E4'), rng.random())
            leaf(s, rng, p, unit(o), [0, 0, 1], 0.075 * w * rng.uniform(0.6, 1.1) + 0.012, lambda q: 0.045 * (1 - q) + 0.012, c * rng.uniform(0.86, 1.02), veins=0, n=5, m=1, curl=rng.uniform(0.3, 1.2), rib=1)


def feather(s, rng, p, d, L, col):
    """Lá xẻ sợi của cây cánh bướm."""
    d = unit(d)
    side = unit(np.cross(d, [0.05, 0.02, 1]))
    twig(s, [p, p + d * L * 0.5, p + d * L], 0.0016, 0.0008, col, 3)
    for k in range(5):
        q = p + d * L * (0.25 + 0.15 * k)
        for sg in (-1, 1):
            e = unit(d * 0.8 + side * sg)
            twig(s, [q, q + e * L * 0.2, q + e * L * 0.36 * (1 - 0.12 * k)], 0.0013, 0.0007, col * 1.08, 3)


def c_cosmos(s, rng):
    green = [lin(c) for c in ('#6E8F45', '#7C9C4F', '#5F8040')]
    st = stems(s, rng, 24, 0.07, 0.42, 0.02, 0.42, green[0], 0.0024)
    for e, d, pts in st:
        for i in range(7):
            p, q = at(pts, 0.12 + 0.11 * i)
            feather(s, rng, p, q * 0.7 + [rng.normal(0, 0.9), 0.1, rng.normal(0, 0.4)], rng.uniform(0.09, 0.15), vary(rng, green[i % 3], 0.1, 0.05))
    pinks = [('#DE86AE', '#F5CADB'), ('#C75B92', '#EBA6C6'), ('#A83E77', '#D46FA3'), ('#F0DCE5', '#FCF5F7'), ('#E79CBD', '#F8D9E5')]
    for i, (e, d, pts) in enumerate(st):
        a, b = (lin(v) for v in pinks[i % 5])
        if i % 6 == 5:
            ball(s, e, 0.016, lin('#8E9A4A'), 1.0, 5)
            continue
        daisy(s, rng, e, [rng.normal(0, 0.45) + e[0] * 0.8, rng.uniform(0.1, 0.8), 1.0], rng.uniform(0.066, 0.082), 8, a, b, lin('#DDA832'), 0.42)


def c_lupine(s, rng):
    green = [lin(c) for c in ('#5F8540', '#6F954A', '#527638')]
    pals = [('#6A55B0', '#9A86D8', '#D9CDF2'), ('#C5629A', '#E79BC0', '#F7DCE8'), ('#5068B8', '#8B9EE2', '#D5DDF6'), ('#8E5BB2', '#BE93D8', '#EBDCF4')]
    for k in range(26):   # lá chân vịt
        u = rng.uniform(-1, 1)
        c0 = np.array([u * 0.36, rng.uniform(-0.4, -0.12) - 0.1 * abs(u), rng.uniform(-0.05, 0.1)])
        b = np.array([u * 0.08, -0.495, 0])
        twig(s, [b, (b + c0) / 2 + [u * 0.02, 0.02, 0], c0], 0.0024, 0.0016, green[k % 3], 4)
        nrm = unit([u * 0.4, rng.uniform(0.2, 0.7), 1])
        a0 = unit(np.cross(nrm, [0.3, 0.9, 0.1]))
        b0 = np.cross(nrm, a0)
        for j in range(8):
            q = j * 2 * math.pi / 8 + rng.normal(0, 0.05)
            leaf(s, rng, c0, a0 * math.cos(q) + b0 * math.sin(q) + nrm * 0.15, nrm, rng.uniform(0.075, 0.1), lambda t: 0.13 * np.sin(np.pi * np.clip(t, 0, 1) ** 0.8) ** 0.7 + 0.004, vary(rng, green[k % 3], 0.08, 0.05), curl=0.4, fold=0.4, veins=0, n=6, m=1, rib=1.3)
    for k in range(10):   # bông tháp
        u = (k + 0.5) / 10 * 2 - 1
        b, e = np.array([u * 0.1, -0.495, 0.02]), np.array([u * 0.4 + rng.normal(0, 0.02), rng.uniform(0.18, 0.47) - 0.1 * abs(u), rng.uniform(-0.05, 0.1)])
        pts = [b + (e - b) * t + np.array([-(e[0] - b[0]) * 0.2 * math.sin(math.pi * t), 0, 0]) for t in np.linspace(0, 1, 9)]
        twig(s, pts, 0.0046, 0.0022, green[k % 3], 5)
        lo, hi, tip = (lin(v) for v in pals[(k * 3) % 4])
        rows = 27
        for i in range(rows):
            t = i / (rows - 1)
            p, d = at(pts, 0.38 + 0.62 * t)
            w = 0.048 * (1 - 0.68 * t)
            n = 11 if t < 0.8 else 7
            for j in range(n):
                q = j * 2 * math.pi / n + i * 0.35
                o = np.array([math.cos(q), 0.32 + 0.5 * t, math.sin(q)])
                c = mix(mix(lo, hi, rng.random()), tip, t ** 2 * 0.7)
                leaf(s, rng, p + o * w * 0.2, unit(o), unit(np.array([0, 0.6, 1]) + o * 0.3), w * 1.02, lambda q_: 0.3 * np.sin(np.pi * np.clip(q_, 0, 1) ** 0.75) ** 0.6 + 0.01, vary(rng, c, 0.07, 0.03), curl=0.9, fold=0.7, veins=0, n=4, m=1, rib=1.05)


def w_tri(t):
    return 0.24 * np.sin(np.pi * np.clip(t, 0, 1) ** 0.7) ** 0.8 + 0.006


def c_daquy(s, rng):
    """Dã quỳ: bụi lá xẻ ba thùy, hoa vàng cam to."""
    cols = [lin(c) for c in ('#4E7034', '#5E8240', '#6E924A', '#456430')]
    st = stems(s, rng, 17, 0.1, 0.42, -0.02, 0.4, lin('#7C7A44'), 0.0052)
    for e, d, pts in st:
        for i in range(9):
            p, q = at(pts, 0.1 + 0.095 * i)
            sg = 1 if i % 2 else -1
            dd = unit([sg * rng.uniform(0.6, 1.1), rng.uniform(0.0, 0.7), rng.uniform(-0.2, 0.7)])
            c = vary(rng, cols[rng.integers(0, 4)], 0.1, 0.05) * (0.7 + 0.35 * i / 8)
            L = rng.uniform(0.12, 0.17)
            nr = [rng.normal(0, 0.3), 0.55, 1]
            leaf(s, rng, p, dd, nr, L, w_tri, c, curl=0.6, fold=0.2, veins=5, n=9, m=2)
            for sg2 in (-1, 1):
                e2 = unit(dd * 0.75 + np.cross(dd, [0, 0, 1]) * sg2 * 0.7)
                leaf(s, rng, p + dd * L * 0.16, e2, nr, L * 0.6, w_tri, c * 0.95, curl=0.5, fold=0.2, veins=3, n=7, m=1)
    for i, (e, d, pts) in enumerate(st):
        big = 0.098 if i % 5 else 0.07
        nrm = unit([rng.normal(0, 0.3) + e[0] * 0.8, rng.uniform(0.15, 0.7), 1])
        daisy(s, rng, e, nrm, big * rng.uniform(0.92, 1.08), 13, lin('#D98412'), lin('#F6B92C'), lin('#C27A17'), 0.27)
        ball(s, e + nrm * big * 0.1, big * 0.2, lin('#8E5A18'), 0.6, 5)


def raceme(s, rng, top, L, w, pals):
    """1 chùm tử đằng rủ: hoa dày ở trên, nhọn dần xuống."""
    sway = rng.normal(0, 0.02)
    pts = [np.asarray(top, float) + [sway * t * t * 3, -L * t, 0.02 * math.sin(3 * t)] for t in np.linspace(0, 1, 9)]
    twig(s, pts, 0.003, 0.001, lin('#8A8A58'), 4)
    n = int(L * 215)
    for i in range(n):
        t = min(1.0, (i / n) ** 0.85 + rng.uniform(0, 0.02))
        p, d = at(pts, t)
        r = w * (1 - 0.78 * t) * (0.55 + 0.45 * min(1, t * 9)) * rng.uniform(0.75, 1.3)
        q = i * 2.39996 + rng.normal(0, 0.5)
        o = np.array([math.cos(q), rng.uniform(-0.9, 0.1), math.sin(q)])
        c = mix(lin(pals[0]), lin(pals[1]), np.clip(1 - t * 1.05 + rng.normal(0, 0.15), 0, 1))
        petal(s, rng, p + o * r * 0.35, unit(o), unit([0, 0.8, 1]), r * 0.8 + 0.004, r * 0.36 + 0.003, c * 0.8, c, curl=0.7, cup=0.35, n=4, m=1)
        if i % 2 == 0:
            petal(s, rng, p + o * r * 0.75, unit(o + [0, 0.7, 0]), unit(o + [0, 0.2, 0.8]), r * 0.55 + 0.004, r * 0.4 + 0.003, lin('#F3EAF8') * 0.95, mix(c, lin('#F7F0FB'), 0.45), curl=0.3, cup=0.2, n=3, m=1)


def c_wisteria(s, rng):
    cluster(s, rng, 0, 0.1, 0.1, w_ovate, [lin('#7A9A4A')])
    for k in range(34):   # lá kép ở trên
        x = rng.uniform(-0.46, 0.46)
        p = np.array([x, 0.49 - rng.uniform(0, 0.06), rng.uniform(-0.12, 0.02)])
        d = unit([rng.normal(0, 0.8), rng.uniform(-1.0, 0.0), rng.uniform(-0.1, 0.4)])
        for j in range(5):
            for sg in (-1, 1):
                q = p + d * (0.02 + 0.026 * j)
                leaf(s, rng, q, unit(d * 0.6 + np.cross(d, [0, 0, 1]) * sg), [rng.normal(0, 0.3), 0.4, 1], rng.uniform(0.05, 0.07), w_ovate, vary(rng, lin('#7C9E4C'), 0.1, 0.06), veins=0, n=5, m=1, curl=0.5)
    for k, (x, L) in enumerate(((-0.36, 0.62), (-0.22, 0.86), (-0.07, 0.7), (0.07, 0.94), (0.2, 0.66), (0.34, 0.82), (-0.29, 0.44), (0.13, 0.5), (0.42, 0.5), (-0.44, 0.42))):
        raceme(s, rng, [x, 0.485, 0.02 + 0.05 * (k % 3)], L, 0.066 * rng.uniform(0.9, 1.1), ('#8E6CC6', '#C9B3EA') if k % 3 else ('#A585D6', '#DCCBF2'))


def trefoil(s, rng, c, R, col, nrm=(0, 0, 1)):
    nrm = unit(nrm)
    a = unit(np.cross(nrm, [0.3, 0.9, 0.1]))
    b = np.cross(nrm, a)
    ph = rng.uniform(0, 6.28)
    for k in range(3):
        q = ph + k * 2.0944
        d = a * math.cos(q) + b * math.sin(q)
        petal(s, rng, c, d, nrm, R, R * 0.52, col * 0.72, col, curl=0.35, cup=0.18, n=6, m=2, notch=0.12)
        m = np.asarray(c) + d * R * 0.55 + nrm * 0.004
        sd = np.cross(nrm, d)
        for sg in (-1, 1):   # vệt nhạt chữ V
            twig(s, [m, m + sd * sg * R * 0.18 - d * R * 0.1, m + sd * sg * R * 0.34 - d * R * 0.24], R * 0.035, R * 0.02, mix(col, lin('#D9E6BE'), 0.5), 3)


def c_clover(s, rng):
    """Thảm cỏ ba lá nhìn từ trên."""
    cols = [lin(c) for c in ('#4F7F38', '#5E9042', '#437031', '#6D9E4C')]
    for k in range(300):
        t = (k + 0.5) / 300
        r, a = 0.455 * math.sqrt(t) * rng.uniform(0.94, 1.02), k * 2.39996 + rng.normal(0, 0.3)
        c = np.array([math.cos(a) * r, math.sin(a) * r, rng.uniform(0, 0.08) * (1.2 - t)])
        trefoil(s, rng, c, rng.uniform(0.032, 0.05), vary(rng, cols[k % 4], 0.12, 0.06) * (0.72 + 3.2 * c[2]), [rng.normal(0, 0.25), rng.normal(0, 0.25), 1])
    for k in range(17):
        r, a = 0.42 * math.sqrt(rng.random()), rng.uniform(0, 6.28)
        c = np.array([math.cos(a) * r, math.sin(a) * r, 0.11])
        for j in range(46):
            h = 1 - (j + 0.5) / 46 * 1.05
            q = j * 2.39996
            d = np.array([math.cos(q) * math.sqrt(1 - h * h), math.sin(q) * math.sqrt(1 - h * h), h])
            w = mix(lin('#EFDDE2'), lin('#FBF8F2'), max(0, h))
            petal(s, rng, c + d * 0.008, d, unit([d[0], d[1], 0.4]), 0.021, 0.0045, w * 0.85, w, curl=0.2, n=3, m=1)


def c_needles(s, rng):
    """Nền rừng thông nhìn từ trên: kim khô nâu cam, vài quả thông, cành nhỏ."""
    cols = [lin(c) for c in ('#A56A3A', '#8C5630', '#BE8450', '#74482C', '#CB9A62')]
    for k in range(1150):
        r, a, q = 0.485 * rng.random() ** 0.72 * (0.7 + 0.3 * rng.random()), rng.uniform(0, 6.28), rng.uniform(0, 6.28)
        p, d = np.array([math.cos(a) * r, math.sin(a) * r, rng.uniform(0, 0.02)]), np.array([math.cos(q), math.sin(q), rng.normal(0, 0.08)])
        L, sd = rng.uniform(0.07, 0.13), np.array([-d[1], d[0], 0]) * 0.0022
        b = np.array([-d[1], d[0], 0]) * rng.normal(0, 0.014)
        c = vary(rng, cols[k % 5], 0.14, 0.05)
        s.add([p - sd, p + sd, p + d * L * 0.5 + b + sd, p + d * L * 0.5 + b - sd, p + d * L + sd * 0.4, p + d * L - sd * 0.4], [[0, 1, 2, 3], [3, 2, 4, 5]], [c * 0.8, c * 0.8, c, c, c * 1.1, c * 1.1])
    cone(s, rng, [0.2, 0.13, 0.03], unit([rng.normal(), rng.normal(), 0.15]), 0.036)


def cone(s, rng, c, ax, R):
    """Quả thông: vảy xếp xoắn ốc."""
    ax = unit(ax)
    a = unit(np.cross(ax, [0.2, 0.1, 1]))
    b = np.cross(ax, a)
    for k in range(70):
        t = (k + 0.5) / 70
        q = k * 2.39996
        o = a * math.cos(q) + b * math.sin(q)
        rr = R * math.sin(math.pi * (0.12 + 0.8 * t)) ** 0.8
        p = np.asarray(c) + ax * (t - 0.5) * R * 2.3 + o * rr * 0.45
        col = mix(lin('#94694A'), lin('#D0A578'), 0.25 + rng.random() * 0.7)
        petal(s, rng, p, unit(o + ax * 0.45), unit(ax * 0.8 - o * 0.3), rr * 0.75 + 0.004, R * 0.24, col * 0.6, col, curl=0.3, cup=0.3, n=3, m=1)


def c_vine(s, rng):
    """Dây leo rủ từ trên cao."""
    cols = [lin(c) for c in ('#5D8A3C', '#6E9B47', '#4E7734', '#82AB56')]
    for k in range(9):
        x0, L = -0.4 + 0.1 * k + rng.uniform(-0.02, 0.02), rng.uniform(0.45, 0.97)
        pts = [np.array([x0 + 0.03 * math.sin(4 * t + k), 0.49 - L * t, 0.05 * math.sin(k * 2.1) + 0.02 * math.sin(5 * t)]) for t in np.linspace(0, 1, 10)]
        twig(s, pts, 0.0036, 0.0014, lin('#7C7446'), 4)
        n = int(L * 26)
        for i in range(n):
            t = (i + 0.4) / n
            p, d = at(pts, t)
            sg = 1 if i % 2 else -1
            leaf(s, rng, p, unit([sg * rng.uniform(0.5, 1), rng.uniform(-0.9, -0.1), rng.uniform(0, 0.4)]), unit([rng.normal(0, 0.3), 0.35, 1]), rng.uniform(0.07, 0.1) * (1.1 - 0.45 * t), (w_ivy, w_ovate)[k % 2],
                 vary(rng, cols[rng.integers(0, 4)], 0.1, 0.06), veins=3, n=9, m=2, curl=rng.uniform(0.2, 0.8), rib=1.4)


def c_mix(s, rng):
    """Cỏ hoa đồng nội lẫn lộn: cúc trắng, thanh cúc xanh, mao lương, cỏ bông."""
    side_leaves(s, rng, 95, 0.15, 0.3, 0.72, 0.0068, [lin(c) for c in ('#64873A', '#789846', '#587A34', '#8E9F52')], 1.7, 0.28)
    st = stems(s, rng, 40, 0.13, 0.44, -0.12, 0.4, lin('#7B9148'), 0.0021)
    for i, (e, d, pts) in enumerate(st):
        nrm = [rng.normal(0, 0.4) + e[0] * 0.8, rng.uniform(0.2, 1.0), 1.0]
        k = i % 8
        if k in (0, 3, 6):
            daisy(s, rng, e, nrm, rng.uniform(0.04, 0.05), 15, lin('#E4E1D4'), lin('#FCFBF6'), lin('#E3AE2C'), 0.18)
        elif k in (1, 5):
            daisy(s, rng, e, nrm, rng.uniform(0.036, 0.044), 11, lin('#4A5CC0'), lin('#8296EC'), lin('#3A3A7E'), 0.28)
        elif k == 2:
            blossom(s, rng, e, nrm, 0.031, 5, lin('#E0A41C'), lin('#F8D850'), lin('#C98E1A'), wid=0.66, notch=0.0, stamens=6)
        elif k == 4:
            blossom(s, rng, e, nrm, 0.042, 5, lin('#C4301F'), lin('#EE5A3E'), lin('#33281F'), wid=0.78, notch=0.02, stamens=8)
        else:
            for j in range(34):   # bông cỏ
                p, q = at(pts, rng.uniform(0.72, 1))
                leaf(s, rng, p, unit([rng.normal(0, 0.7), rng.uniform(0.3, 1), rng.normal(0, 0.7)]), [0, 0, 1], rng.uniform(0.018, 0.03), w_lance, vary(rng, lin('#D3C290'), 0.1, 0.04), veins=0, n=3, m=1, curl=0.1, rib=1)


def c_poppy(s, rng):
    cols = [lin(c) for c in ('#6C8A4C', '#7B9958', '#5E7C42')]
    for k in range(60):   # lá xẻ ở gốc
        x = rng.normal(0, 0.13)
        leaf(s, rng, [x, -0.495, rng.uniform(-0.08, 0.05)], [rng.normal(0, 0.5) + x * 2.0, 1, rng.normal(0, 0.15)], [rng.normal(0, 0.6), 0, 1], rng.uniform(0.18, 0.36),
             lambda t: 0.06 * np.sin(np.pi * np.clip(t, 0, 1) ** 0.8) ** 0.7 * (0.62 + 0.4 * np.cos(2 * np.pi * t * 6)) + 0.004, vary(rng, cols[k % 3], 0.1, 0.05), curl=rng.uniform(0.2, 1.0), veins=0, n=20, m=2)
    for i, (e, d, pts) in enumerate(stems(s, rng, 21, 0.1, 0.42, -0.08, 0.42, lin('#7F9650'), 0.0026)):
        nrm = unit([rng.normal(0, 0.35) + e[0] * 0.9, rng.uniform(0.25, 1.0), 0.9])
        if i % 7 == 6:   # nụ cúi
            ball(s, e + [0.01, -0.012, 0], 0.017, lin('#7E9A55'), 1.4, 5)
            continue
        a, b = (('#C8321F', '#F0603F'), ('#D8431F', '#F5794B'), ('#C22A2A', '#EA5550'), ('#E2682A', '#F9A05A'))[i % 4]
        blossom(s, rng, e, nrm, rng.uniform(0.066, 0.084), 5, lin(a), lin(b), lin('#2E241E'), open_=0.78, wid=0.82, notch=0.02, stamens=13)


def c_iris(s, rng):
    """Diên vĩ xanh tím mọc mé nước."""
    side_leaves(s, rng, 44, 0.12, 0.5, 0.86, 0.0135, [lin(c) for c in ('#5E8A46', '#6F9B52', '#4F7A3C')], 1.4, 0.16, (0.0, 0.5))
    for i, (e, d, pts) in enumerate(stems(s, rng, 10, 0.07, 0.36, 0.08, 0.38, lin('#6E914C'), 0.0042)):
        lo, hi = ((lin('#4A4CB4'), lin('#8088E0')), (lin('#6A48A8'), lin('#A488DA')), (lin('#3E57B0'), lin('#86A0E6')))[i % 3]
        nr = unit([rng.normal(0, 0.3), 0.55, 1])
        for k in range(3):   # 3 cánh rủ có vệt vàng
            q = k * 2.0944 + rng.uniform(0, 0.5)
            o = unit([math.cos(q), -0.15, math.sin(q) * 0.8 + 0.35])
            petal(s, rng, e, o, unit([0, 1, 0.5]), 0.088, 0.034, mix(lo, lin('#F2C84B'), 0.7), hi, curl=1.5, cup=0.1, n=8, m=2)
            q += 1.047
            petal(s, rng, e, unit([math.cos(q) * 0.5, 1, math.sin(q) * 0.5]), nr, 0.078, 0.03, lo, hi * 1.05, curl=0.35, cup=0.3, n=7, m=2)


def puffball(s, rng, c, R):
    """Bông bồ công anh: cầu tơ trắng."""
    for k in range(150):
        h, q = 1 - 2 * (k + 0.5) / 150, k * 2.39996
        d = np.array([math.cos(q) * math.sqrt(1 - h * h), math.sin(q) * math.sqrt(1 - h * h), h])
        sd = unit(np.cross(d, [0.1, 0.2, 1])) * 0.0011
        w = lin('#F1EFE8') * (0.62 + 0.48 * (0.5 + 0.5 * d[1]))   # khối cầu: trên sáng, dưới xám (ở xa ảnh lọc theo alpha thành hình tròn đặc, không có khối thì trông như cái đĩa)
        s.add([c + d * R * 0.1 - sd, c + d * R * 0.1 + sd, c + d * R * 0.8 + sd, c + d * R * 0.8 - sd], [[0, 1, 2, 3]], [w * 0.75] * 4)
        a = unit(np.cross(d, [0.3, 0.8, 0.2]))
        b = np.cross(d, a)
        for j in range(6):
            u = j * 1.0472
            e = unit(d * 0.5 + a * math.cos(u) + b * math.sin(u)) * R * 0.27
            z = unit(np.cross(e, d)) * 0.0013
            p = c + d * R * 0.8
            s.add([p - z, p + z, p + e + z * 0.6, p + e - z * 0.6], [[0, 1, 2, 3]], [w * 0.95, w * 0.95, w * 1.05, w * 1.05])
    ball(s, c, R * 0.2, lin('#8A7448'), 1, 4)


def c_dandelion(s, rng):
    cols = [lin(c) for c in ('#55803A', '#659046', '#4A7233')]
    for k in range(58):
        x = rng.normal(0, 0.14)
        leaf(s, rng, [x, -0.495, rng.uniform(-0.08, 0.06)], [rng.normal(0, 0.8) + x * 2.4, 0.75, rng.normal(0, 0.2)], [rng.normal(0, 0.5), 0.3, 1], rng.uniform(0.2, 0.38),
             lambda t: 0.10 * np.sin(np.pi * np.clip(t, 0, 1) ** 1.1) ** 0.7 * (0.72 + 0.34 * (1 - 2 * np.abs((t * 5.5) % 1 - 0.5))) + 0.006, vary(rng, cols[k % 3], 0.1, 0.05), curl=rng.uniform(0.6, 1.5), veins=0, n=22, m=2, rib=1.4)
    for i, (e, d, pts) in enumerate(stems(s, rng, 19, 0.1, 0.42, -0.16, 0.34, lin('#8F9A55'), 0.0048)):
        if i % 7 == 3:
            puffball(s, rng, e + [0, 0.03, 0.05], rng.uniform(0.056, 0.066))
            continue
        nrm = unit([rng.normal(0, 0.3) + e[0], rng.uniform(0.3, 1.1), 0.9])
        for ring in range(4):
            daisy(s, rng, e + nrm * 0.006 * ring, nrm, 0.066 * (1 - 0.18 * ring), 20 - 3 * ring, lin('#E2A313'), lin('#F9D544'), lin('#E0A41C'), 0.13)


# ô nhỏ nhìn từ trên

def c_maplefall(s, rng):
    cols = [lin(c) for c in ('#B8391F', '#D4582A', '#E07B32', '#9E2C1C', '#E79C42', '#8E5A2E')]
    for k in range(30):
        r, a, q = 0.42 * math.sqrt(rng.random()), rng.uniform(0, 6.28), rng.uniform(0, 6.28)
        maple_leaf(s, rng, [math.cos(a) * r, math.sin(a) * r, 0.02 + 0.002 * k], [math.cos(q), math.sin(q), 0], [rng.normal(0, 0.3), rng.normal(0, 0.3), 1], rng.uniform(0.12, 0.17), vary(rng, cols[k % 6], 0.12, 0.05))


def c_moss(s, rng):
    cols = [lin(c) for c in ('#5E7F2C', '#73963A', '#4C6A24', '#8AA84A')]
    for k in range(2600):
        r, a = 0.47 * math.sqrt(rng.random()) * (0.75 + 0.25 * rng.random()), rng.uniform(0, 6.28)
        p = np.array([math.cos(a) * r, math.sin(a) * r, 0.1 * (1 - (r / 0.47) ** 2) + 0.03 * math.sin(r * 30) * math.cos(a * 5)])
        d = unit([rng.normal(0, 0.8), rng.normal(0, 0.8), 1.0])
        for j in range(3):
            q = j * 2.09 + rng.uniform(0, 1)
            leaf(s, rng, p, d + np.array([math.cos(q), math.sin(q), 0]) * 0.9, [0, 0, 1], rng.uniform(0.026, 0.044), w_ovate, vary(rng, cols[k % 4], 0.16, 0.06) * (0.95 + 4.5 * max(0, p[2])), veins=0, n=2, m=1, curl=0.4, rib=1.2)


def c_duckweed(s, rng):
    """Bèo tấm + vài hoa trắng li ti trên mặt nước."""
    cols = [lin(c) for c in ('#7FA23E', '#93B44E', '#6B9036')]
    for k in range(520):
        r, a = 0.46 * math.sqrt(rng.random()) * (0.55 + 0.45 * rng.random()), rng.uniform(0, 6.28)
        c = np.array([math.cos(a) * r, math.sin(a) * r, 0.01])
        col = vary(rng, cols[k % 3], 0.1, 0.05)
        ph = rng.uniform(0, 6.28)
        for j in range(3):
            q = ph + j * 2.0944
            petal(s, rng, c, [math.cos(q), math.sin(q), 0], [0, 0, 1], 0.017, 0.0085, col * 0.85, col, curl=0.1, cup=0.1, n=4, m=1)
    for k in range(9):
        r, a = 0.36 * math.sqrt(rng.random()), rng.uniform(0, 6.28)
        blossom(s, rng, [math.cos(a) * r, math.sin(a) * r, 0.03], [0, 0, 1], 0.03, 5, lin('#E9E6D8'), lin('#FCFBF6'), lin('#E3AE2C'), stamens=5)


def c_purplefall(s, rng):
    for k in range(150):
        r, a, q = 0.47 * math.sqrt(rng.random()) * (0.6 + 0.4 * rng.random()), rng.uniform(0, 6.28), rng.uniform(0, 6.28)
        c = mix(lin('#A585D6'), lin('#E2D3F4'), rng.random())
        petal(s, rng, [math.cos(a) * r, math.sin(a) * r, 0.01 + rng.uniform(0, 0.01)], [math.cos(q), math.sin(q), rng.normal(0, 0.15)], [rng.normal(0, 0.3), rng.normal(0, 0.3), 1], rng.uniform(0.026, 0.038), 0.014, c * 0.85, c, curl=0.5, n=4, m=2)


CELLS = [('pinetuft', c_pinetuft), ('maple', c_maple), ('muhly', c_muhly), ('silver', c_silver),
         ('cosmos', c_cosmos), ('lupine', c_lupine), ('daquy', c_daquy), ('wisteria', c_wisteria),
         ('clover', c_clover), ('needles', c_needles), ('vine', c_vine), ('mix', c_mix),
         ('poppy', c_poppy), ('iris', c_iris), ('dandelion', c_dandelion), ('maplefall', c_maplefall),
         ('moss', c_moss), ('duckweed', c_duckweed), ('purplefall', c_purplefall)]

if __name__ == '__main__':
    g.atlas(CELLS, 'FoliageWild', 300)
