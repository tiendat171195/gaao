"""Dựng model vườn bằng code (22/12, Dat: "model nào cần làm lại cho đẹp thì làm lại luôn"): cối xay gió, vòm hoa, cầu gỗ, đèn đá, đèn vườn...
Hình + vân + bóng khuất: model_kit.py. Xuất FBX nhúng ảnh + chép ảnh màu ra Resources/ModelTextures (như garden_slots.py fit).

  blender -b --factory-startup -P Tools/Blender/garden_build.py -- <thư mục FBX ra> [tên model...] [--tex 1024] [--png <thư mục ảnh xem thử>]
  vd: ... -- Assets/PawAI/Resources/Garden/Props Decor_Windmill
"""
import bpy, sys, os, math, tempfile, time
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import model_kit as mk
from model_kit import Kit, rot, norm, mix, step, fbm, noise, hexc
from garden_slots import export_fbx, copy_model_texture

ARGV = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []


def opt(name, default):
    if name not in ARGV:
        return default
    i = ARGV.index(name); v = type(default)(ARGV[i + 1]); del ARGV[i:i + 2]
    return v


TEX, PNG = opt('--tex', 1024), opt('--png', '')
OAK = lambda t: mk.wood(t, '#5A3E27', '#8E6844', '#BC9468', gray=0.12, moss=0.05)
OLD = lambda t: mk.wood(t, '#4C3E31', '#7D6A55', '#A6937A', gray=0.45, moss=0.18)


# -------------------------------------------------------------------------------------- cối xay gió
def windmill():
    """Cối xay 8 cạnh kiểu nông trại: móng đá, thân ván sơn kem đã cũ, chóp lợp ngói gỗ, 4 cánh giàn căng vải. Cao 3,6 m; "Blades" quay quanh trục Z."""
    k = Kit(11)
    r0, y0, r1, y1 = 0.60, 0.52, 0.425, 2.36
    rad = lambda y: r0 + (r1 - r0) * (y - y0) / (y1 - y0)
    oct_ = [math.radians(22.5 + 45 * i) for i in range(8)]
    # móng: khối tiện + đá hộc chen nhau từng lớp
    k.lathe([(0.63, 0.0), (0.615, 0.5)], 16, 'mortar', cap=(False, True))
    for row, (y, h, n) in enumerate(((0.0, 0.2, 13), (0.195, 0.17, 14), (0.36, 0.165, 13))):
        for i in range(n):
            a = (i + 0.5 * (row % 2) + k.rnd.uniform(-0.08, 0.08)) * 2 * math.pi / n
            if abs(math.sin(a) + 1) < 0.09 and row < 3:
                continue                                      # chừa chỗ cửa (mặt -Z)
            w = 2 * math.pi * 0.63 / n * k.rnd.uniform(0.84, 0.95)
            c = np.array([math.cos(a), 0, math.sin(a)]) * (0.625 + k.rnd.uniform(0, 0.02))
            k.box((w, h * k.rnd.uniform(0.86, 0.95), 0.16), 'stone', c + (0, y + h / 2, 0), rot('y', 90 - math.degrees(a)), bevel=0.022, grain=0, jit=0.011)
    k.lathe([(0.67, 0.505), (0.665, 0.55), (0.6, 0.565)], 16, 'stone', cap=(True, False))   # gờ đá trên móng
    # thân: ván chồng mí nằm ngang, mỗi hàng 1 khung 8 cạnh loe nhẹ ở mép dưới
    rows = 13
    for i in range(rows):
        a0, a1 = y0 + 0.03 + (y1 - y0 - 0.03) * i / rows, y0 + 0.03 + (y1 - y0 - 0.03) * (i + 1) / rows
        lo, hi = rad(a0) + 0.022, rad(a1) + 0.004
        for s in range(8):
            t0, t1 = oct_[s], oct_[(s + 1) % 8]
            d0, d1 = np.array([math.cos(t0), 0, math.sin(t0)]), np.array([math.cos(t1), 0, math.sin(t1)])
            n = norm(d0 + d1)
            f0, f1, f2, f3 = d0 * lo + (0, a0, 0), d1 * lo + (0, a0, 0), d1 * hi + (0, a1, 0), d0 * hi + (0, a1, 0)
            w = np.linalg.norm(f1 - f0)
            g0, g1 = d0 * (rad(a0) - 0.004) + (0, a0, 0), d1 * (rad(a0) - 0.004) + (0, a0, 0)
            nn = norm(n + np.array([0, 0.12, 0]))
            k.add([f0, f1, f2, f3, g0, g1, f1, f0], [nn] * 4 + [(0, -1, 0)] * 4, [[0, 1, 2, 3], [4, 5, 6, 7]], 'paint',
                  [(0, 0, 0), (w, 0, 0), (w, a1 - a0, 0), (0, a1 - a0, 0), (0, 0, 0.02), (w, 0, 0.02), (w, 0, 0), (0, 0, 0)], [0, 1])
    for s in range(8):                                        # nẹp góc
        d = np.array([math.cos(oct_[s]), 0, math.sin(oct_[s])])
        k.beam(d * (r0 + 0.018) + (0, y0 + 0.03, 0), d * (r1 + 0.018) + (0, y1, 0), 0.07, 0.05, 'paint2', up=d, bevel=0.008)
    # chóp: sàn mái + 6 hàng ngói gỗ
    k.lathe([(0.47, 2.33), (0.56, 2.36), (0.56, 2.40), (0.5, 2.42)], 16, 'dark')
    prof = [(0.60, 2.35), (0.545, 2.52), (0.47, 2.69), (0.375, 2.85), (0.27, 2.99), (0.165, 3.11), (0.05, 3.21)]
    k.lathe([(a - 0.05, b) for a, b in prof], 12, 'dark', cap=(True, True))
    for i, n in enumerate((19, 17, 15, 12, 9, 6)):
        (ra, ya), (rb, yb) = prof[i], prof[i + 1]
        for j in range(n):
            a = (j + 0.5 * (i % 2) + k.rnd.uniform(-0.06, 0.06)) * 2 * math.pi / n
            d = np.array([math.cos(a), 0, math.sin(a)])
            p0, p1 = d * (ra + 0.012) + (0, ya - k.rnd.uniform(0.0, 0.028), 0), d * (rb - 0.012) + (0, yb + 0.035, 0)
            w = 2 * math.pi * ra / n * k.rnd.uniform(0.92, 1.03)
            ln = np.linalg.norm(p1 - p0); x = (p1 - p0) / ln
            y = norm(d - x * (d @ x)); z = np.cross(x, y)
            k.box((ln, 0.022, w), 'shingle', (p0 + p1) / 2, np.stack([x, y, z], 1), bevel=0.0, grain=0, jit=0.004, taper=rb / ra if i < 5 else 0.45)
    k.lathe([(0.0, 3.17), (0.075, 3.19), (0.07, 3.225), (0.03, 3.25), (0.026, 3.33), (0.058, 3.37), (0.058, 3.41), (0.018, 3.445), (0.012, 3.56), (0.0, 3.6)], 10, 'iron', cap=(False, False))
    # cửa vòm gỗ + khung đá + bậc thềm (mặt -Z)
    zf = -0.655
    k.prism([(-0.19, 0.03), (0.19, 0.03), (0.19, 0.72)] + [(0.19 * math.cos(a), 0.72 + 0.19 * math.sin(a)) for a in np.linspace(0, math.pi, 9)[1:-1]] + [(-0.19, 0.72)], 0.07, 'door', (0, 0, zf))
    for x in (-0.095, 0.0, 0.095):
        k.box((0.012, 0.8, 0.008), 'iron', (x + 0.047, 0.42, zf - 0.034), bevel=0)
    for y in (0.24, 0.66):
        k.box((0.3, 0.028, 0.014), 'iron', (-0.03, y, zf - 0.04), bevel=0.003)
    k.lathe([(0.0, 0), (0.018, 0.004), (0.02, 0.014), (0.0, 0.026)], 8, 'iron', (0.13, 0.45, zf - 0.038), rot('x', -90), cap=(False, False))
    for sx in (-1, 1):
        for j, y in enumerate((0.115, 0.345, 0.57)):
            k.box((0.1 + 0.02 * (j % 2), 0.215, 0.15), 'stone', (sx * 0.25, y, zf + 0.01), bevel=0.014, grain=1, jit=0.006)
    for a in np.linspace(12, 168, 7):
        c, s = math.cos(math.radians(a)), math.sin(math.radians(a))
        k.box((0.105, 0.095, 0.15), 'stone', (c * 0.245, 0.72 + s * 0.245, zf + 0.01), rot('z', a - 90 + 90), bevel=0.012, grain=0, jit=0.006)
    k.box((0.62, 0.09, 0.34), 'stone', (0, 0.03, zf - 0.19), bevel=0.02, grain=0, jit=0.012)
    # cửa sổ chớp ở mặt -Z, 1 cửa nhỏ mỗi bên hông
    def window(yaw, y, w, h, shut):
        R = rot('y', yaw); r = rad(y) * math.cos(math.radians(22.5)) + 0.012
        at = lambda x, yy, z: R @ np.array([x, yy, -r - z])
        k.box((w, h, 0.02), 'glass', at(0, y, 0.012), R, bevel=0)
        for sx in (-1, 1):
            k.box((0.035, h + 0.07, 0.045), 'trim', at(sx * (w / 2 + 0.012), y, 0.024), R, bevel=0.005, grain=1)
        k.box((w + 0.1, 0.035, 0.05), 'trim', at(0, y + h / 2 + 0.015, 0.026), R, bevel=0.005)
        k.box((w + 0.13, 0.03, 0.085), 'trim', at(0, y - h / 2 - 0.02, 0.045), R, bevel=0.005)
        k.box((0.016, h, 0.016), 'trim', at(0, y, 0.026), R, bevel=0, grain=1)
        k.box((w, 0.016, 0.016), 'trim', at(0, y + 0.01, 0.026), R, bevel=0)
        if shut:
            for sx in (-1, 1):
                k.box((w * 0.52, h + 0.04, 0.02), 'shutter', at(sx * (w * 0.5 + 0.035 + w * 0.26), y, 0.028), R @ rot('y', sx * -7), bevel=0.004, grain=1)
                for q in (-0.28, 0, 0.28):
                    k.box((w * 0.44, 0.018, 0.01), 'shutter', at(sx * (w * 0.5 + 0.035 + w * 0.26), y + q * h, 0.043), R @ rot('y', sx * -7), bevel=0)
    window(0, 1.42, 0.24, 0.3, True)
    window(90, 1.1, 0.2, 0.24, False); window(-90, 1.1, 0.2, 0.24, False)
    # trục quạt
    hub = np.array([0, 2.56, -0.74]); k.pivot['Blades'] = hub
    k.lathe([(0.085, 0), (0.08, 0.06), (0.062, 0.1), (0.058, 0.4)], 10, 'oak', hub + (0, 0, 0.42), rot('x', -90))
    k.box((0.26, 0.24, 0.16), 'dark', (0, 2.56, -0.5), bevel=0.014)
    k.part = 'Blades'
    k.box((0.15, 0.15, 0.15), 'oak', hub, bevel=0.02)
    k.lathe([(0.088, -0.035), (0.092, -0.03), (0.092, -0.01), (0.088, -0.005)], 10, 'iron', hub + (0, 0, -0.06), rot('x', -90))
    k.lathe([(0.0, 0.0), (0.045, 0.01), (0.05, 0.03), (0.0, 0.06)], 10, 'iron', hub + (0, 0, -0.07), rot('x', -90), cap=(False, False))
    for i in range(4):
        R = rot('z', 45 + 90 * i)
        at = lambda x, y, z: hub + R @ np.array([x, y, z])
        k.beam(at(0, -0.04, -0.02), at(0, 1.30, -0.02), 0.05, 0.045, 'oak', up=(0, 0, 1), bevel=0.007, taper=0.62)
        k.beam(at(0.29, 0.27, -0.012), at(0.27, 1.27, -0.012), 0.022, 0.018, 'oak', up=(0, 0, 1), bevel=0)
        k.beam(at(0.15, 0.27, -0.012), at(0.14, 1.27, -0.012), 0.016, 0.014, 'oak', up=(0, 0, 1), bevel=0)
        for q in range(8):
            y = 0.29 + q * 0.138
            k.beam(at(-0.045, y, -0.012), at(0.305 - 0.002 * q, y, -0.012), 0.02, 0.016, 'oak', up=(0, 0, 1), bevel=0)
        g = np.zeros((6, 4, 3))                               # vải căng trên giàn, chừa 2 ô đầu cánh, phồng nhẹ
        for a in range(6):
            for b in range(4):
                u, v = a / 5, b / 3
                g[a, b] = at(0.025 + v * 0.245, 0.31 + u * (0.70 - 0.05 * math.sin(math.pi * v)), -0.03 - 0.04 * math.sin(math.pi * v) * math.sin(math.pi * (0.1 + u * 0.8)))
        k.sheet(g, 'cloth', thick=0.006)
    k.part = ''
    return k, dict(
        mortar=lambda t: mk.stone(t, '#7B756A', '#57524A', '#918A7C', moss=0.4), stone=lambda t: mk.stone(t, moss=0.42), paint=lambda t: mk.paint(t, peel=0.32),
        paint2=lambda t: mk.paint(t, base='#DED6C2', peel=0.45), dark=lambda t: mk.wood(t, '#33271C', '#503D2C', '#6B543E', gray=0.2),
        shingle=lambda t: mk.wood(t, '#4E3C2D', '#7E6148', '#A98A69', gray=0.42, vary=0.34, wear=0.0, moss=0.32), iron=mk.iron, oak=OAK,
        door=lambda t: mk.wood(t, '#42505A', '#5F7681', '#86A0A6', gray=0.12, rings=70), trim=lambda t: mk.paint(t, base='#EFE9DA', peel=0.2),
        shutter=lambda t: mk.paint(t, base='#6E8F98', under='#8B8270', peel=0.22), glass=lambda t: mk.flat(t, '#2C3A44', 0.3) + 0.05 * step(0.0, 0.3, t.L[:, 1])[:, None], cloth=mk.cloth)


# -------------------------------------------------------------------------------------- vòm hoa
def flower_arch():
    """Vòm cổng vườn sơn trắng ngà đã cũ: 2 bên giàn mắt cáo, mái cong thanh ngang. Hoa hồng leo + lá do game mọc lên (DecorBuilder.ArchRoses). Cao 2,9 m."""
    k = Kit(21)
    W, D, H = 0.93, 0.21, 2.02
    for sx in (-1, 1):
        for sz in (-1, 1):
            k.box((0.085, H - 0.06, 0.085), 'white', (sx * W, 0.06 + (H - 0.06) / 2, sz * D), bevel=0.01, grain=1)
            k.box((0.21, 0.16, 0.21), 'stone', (sx * W, 0.055, sz * D), rot('y', k.rnd.uniform(-9, 9)), bevel=0.022, jit=0.008)
        for y, h in ((0.27, 0.06), (1.9, 0.07)):
            k.box((0.05, h, D * 2 - 0.08), 'white', (sx * W, y, 0), bevel=0.006, grain=2)
        for z in (-0.07, 0.07):
            k.box((0.018, 1.6, 0.03), 'white', (sx * W + 0.006, 1.085, z), bevel=0.0, grain=1)
        for i in range(8):
            k.box((0.018, 0.03, D * 2 - 0.06), 'white', (sx * W - 0.008, 0.45 + i * 0.185, 0), bevel=0.0, grain=2)
    n = 10
    arc = [np.array([W * math.cos(a), H - 0.02 + 0.80 * math.sin(a), 0]) for a in np.linspace(0, math.pi, 17)]
    for sz in (-1, 1):
        k.sweep([p + (0, 0, sz * D) for p in arc], 0.05, 0.085, 'white')
    for i in range(1, 2 * n, 2):                       # thanh ngang trên mái vòm
        a = math.pi * i / (2 * n)
        p = np.array([(W + 0.055) * math.cos(a), H - 0.02 + 0.855 * math.sin(a), 0])
        k.beam(p + (0, 0, -0.31), p + (0, 0, 0.31), 0.045, 0.035, 'white', up=norm(np.array([math.cos(a), math.sin(a), 0])), bevel=0.005)
    for sx in (-1, 1):
        k.box((0.13, 0.03, D * 2 + 0.13), 'white', (sx * (W + 0.005), H + 0.0, 0), bevel=0.006, grain=2)
    return k, dict(white=lambda t: mk.paint(t, base='#EDE6D6', under='#8B7C66', peel=0.28), stone=lambda t: mk.stone(t, moss=0.5))


# -------------------------------------------------------------------------------------- cầu gỗ qua suối
BRIDGE = dict(L=2.7, W=1.16, rise=0.27, y0=0.07)       # trùng GardenSpots.Bridge* trong game (mặt cầu đi được dựng theo cùng công thức)


def bridge():
    """Cầu gỗ vồng nhỏ bắc ngang suối (dọc trục X): ván ngang, 2 dầm cong, tay vịn cong, đá kê 2 đầu."""
    k = Kit(31)
    L, W, rise, y0 = BRIDGE['L'], BRIDGE['W'], BRIDGE['rise'], BRIDGE['y0']
    top = lambda x: y0 + rise * (1 - (2 * x / L) ** 2)
    slope = lambda x: math.degrees(math.atan(-8 * rise * x / L ** 2))
    for sz in (-1, 1):                                  # dầm cong đỡ dưới ván
        xs = np.linspace(-L / 2 + 0.02, L / 2 - 0.02, 9)
        for a, b in zip(xs[:-1], xs[1:]):
            k.beam((a, top(a) - 0.105, sz * (W / 2 - 0.09)), (b, top(b) - 0.105, sz * (W / 2 - 0.09)), 0.08, 0.13, 'beam', bevel=0.008, over=0.006)
    n = 18
    for i in range(n):
        x = -L / 2 + (i + 0.5) * L / n
        k.box((W + k.rnd.uniform(-0.035, 0.035), 0.036, L / n * k.rnd.uniform(0.9, 0.96)), 'plank', (x, top(x) - 0.018 + k.rnd.uniform(-0.003, 0.003), k.rnd.uniform(-0.01, 0.01)),
              rot('z', slope(x)) @ rot('x', k.rnd.uniform(-0.6, 0.6)) @ rot('y', 90 + k.rnd.uniform(-0.8, 0.8)), bevel=0.006, grain=0, jit=0.003)
    px = [-1.2, -0.42, 0.42, 1.2]
    for sz in (-1, 1):
        z = sz * (W / 2 - 0.005)
        for x in px:                                    # trụ lan can
            h = 0.60 if abs(x) > 1 else 0.55
            k.box((0.075, h + 0.2, 0.075), 'beam', (x, top(x) + h / 2 - 0.1, z), rot('z', slope(x) * 0.35), bevel=0.009, grain=1)
            if abs(x) > 1:
                k.lathe([(0.052, 0), (0.056, 0.012), (0.05, 0.03), (0.02, 0.05), (0.0, 0.055)], 8, 'beam', (x + (0.02 if x < 0 else -0.02) * 0, top(x) + h - 0.005, z), cap=(True, False))
        rail = lambda x: top(x) + 0.49 - 0.02 * (x / 1.2) ** 2
        xs = np.linspace(-1.2, 1.2, 9)
        for a, b in zip(xs[:-1], xs[1:]):
            k.beam((a, rail(a), z), (b, rail(b), z), 0.062, 0.045, 'plank', bevel=0.009, over=0.006)
            k.beam((a, rail(a) - 0.23, z), (b, rail(b) - 0.23, z), 0.03, 0.03, 'plank', bevel=0.0, over=0.004)
    for sx in (-1, 1):                                  # đá kê đầu cầu + bậc đá
        k.box((0.3, 0.12, W + 0.12), 'stone', (sx * (L / 2 + 0.11), 0.0, 0), rot('y', sx * 2), bevel=0.024, grain=2, jit=0.012)
        for sz in (-1, 1):
            k.rock((0.34, 0.24, 0.3), 'stone', (sx * (L / 2 - 0.06), 0.03, sz * (W / 2 + 0.13)), rot('y', k.rnd.uniform(0, 180)), 7)
    return k, dict(beam=lambda t: mk.wood(t, '#3E2E20', '#6B4F37', '#93735A', gray=0.24, moss=0.25), stone=lambda t: mk.stone(t, moss=0.62),
                   plank=lambda t: mk.wood(t, '#51402F', '#87694D', '#B59877', gray=0.34, vary=0.24, moss=0.2))


# -------------------------------------------------------------------------------------- đèn đá bên hồ
def stone_lantern():
    """Đèn đá vườn 6 cạnh, thân thấp, mái xòe cong góc. Phần "Glow" = giấy trong ô đèn, tối tự sáng. Cao 1,0 m."""
    k = Kit(41)
    hexa = lambda r, y: (r, y)
    k.lathe([(0.265, -0.04), (0.265, 0.055), (0.24, 0.085)], 6, 'stone', smooth=False)
    k.lathe([(0.185, 0.085), (0.175, 0.115), (0.115, 0.15), (0.098, 0.19)], 12, 'stone', cap=(False, False))
    k.lathe([(0.098, 0.19), (0.09, 0.27), (0.112, 0.285), (0.112, 0.31), (0.09, 0.325), (0.096, 0.41)], 12, 'stone', cap=(False, False))
    k.lathe([(0.1, 0.40), (0.15, 0.435), (0.225, 0.47), (0.232, 0.52), (0.205, 0.535)], 6, 'stone', smooth=False)
    for i in range(6):                                  # hộp đèn: 6 trụ góc + ngưỡng trên dưới
        a = math.radians(60 * i)
        k.box((0.042, 0.215, 0.05), 'stone', (math.cos(a) * 0.14, 0.64, math.sin(a) * 0.14), rot('y', -60 * i), bevel=0.006, grain=1)
        b = math.radians(60 * i + 30)
        for y, h in ((0.55, 0.036), (0.735, 0.034)):
            k.box((0.03, h, 0.125), 'stone', (math.cos(b) * 0.125, y, math.sin(b) * 0.125), rot('y', -60 * i - 30), bevel=0.004, grain=2)
    R = 0.35
    def curl(V):                                         # góc mái vểnh lên
        r = np.hypot(V[:, 0], V[:, 2]); a = np.arctan2(V[:, 2], V[:, 0])
        V = V.copy(); V[:, 1] += 0.045 * np.clip(r / R, 0, 1.2) ** 4 * (0.5 + 0.5 * np.cos(6 * a)); return V
    k.lathe([(0.12, 0.745), (R * 0.97, 0.742), (R, 0.765), (R * 0.96, 0.785), (0.225, 0.835), (0.115, 0.895), (0.07, 0.91)], 24, 'stone', cap=(True, False), warp=curl,
            shape=lambda a, i: 1.0 if i in (0, 5, 6) else math.cos(math.radians(30)) / math.cos((a % math.radians(60)) - math.radians(30)))
    k.lathe([(0.062, 0.9), (0.075, 0.915), (0.05, 0.93), (0.058, 0.95), (0.05, 0.975), (0.022, 0.995), (0.0, 1.0)], 10, 'stone', cap=(False, False))
    k.part = 'Glow'
    k.lathe([(0.112, 0.545), (0.112, 0.735)], 6, 'paper', cap=(False, False), smooth=False)
    k.part = ''
    return k, dict(stone=lambda t: mk.stone(t, '#9C988D', '#67645B', '#C4C0B3', moss=0.52, vary=0.03, lichen=0.8), paper=lambda t: mk.flat(t, '#F3DDB0', 0.1))


# -------------------------------------------------------------------------------------- đèn bão cạnh ổ
def storm_lantern(k, x, y):
    """Thân đèn bão: bình dầu, 2 ống khung, chụp tôn, quai xách, bóng thủy tinh (phần "Glow"). Đáy ở y, cao 0,40 m kể cả quai."""
    k.tube([(x + 0.062 * math.cos(a), y + 0.32 + 0.082 * math.sin(a), 0) for a in np.linspace(0, math.pi, 8)], 0.004, 4, 'iron', cap=False)
    k.lathe([(0.07, y), (0.078, y + 0.012), (0.078, y + 0.055), (0.066, y + 0.075), (0.036, y + 0.085), (0.036, y + 0.105)], 12, 'tin', (x, 0, 0), cap=(True, True))
    k.lathe([(0.045, y + 0.265), (0.052, y + 0.275), (0.044, y + 0.295), (0.034, y + 0.30), (0.034, y + 0.33), (0.05, y + 0.337), (0.04, y + 0.36), (0.012, y + 0.372)], 12, 'tin', (x, 0, 0))
    for s in (-1, 1):
        k.tube([(x + s * 0.062, y + 0.06, 0), (x + s * 0.083, y + 0.1, 0), (x + s * 0.083, y + 0.25, 0), (x + s * 0.064, y + 0.30, 0), (x + s * 0.035, y + 0.315, 0)], 0.0075, 6, 'tin', cap=False)
    k.tube([(x + 0.06 * math.cos(a), y + 0.19, 0.06 * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 13)], 0.003, 4, 'iron', cap=False)
    k.part = 'Glow'
    k.lathe([(0.034, y + 0.102), (0.05, y + 0.13), (0.058, y + 0.165), (0.056, y + 0.2), (0.046, y + 0.24), (0.04, y + 0.268)], 14, 'glass', (x, 0, 0), cap=(False, False))
    k.part = ''


LANTERN = dict(iron=mk.iron, tin=lambda t: mk.iron(t, '#5E7A6E', 0.55), glass=lambda t: mk.flat(t, '#F4DFB4', 0.06))


def hut_lamp():
    """Đèn bão treo cạnh cửa nhà trên giá gỗ gắn tường (tường ở phía -X). Gốc = giữa bóng đèn, khớp điểm Anchor_Lamp của nhà."""
    k = Kit(55)
    k.finish_args = dict(ground=False)                   # treo trên tường: không có mặt đất che đáy
    k.box((0.035, 0.3, 0.07), 'beam', (-0.195, 0.2, 0), bevel=0.006, grain=1)
    k.beam((-0.2, 0.285, 0), (0.05, 0.285, 0), 0.035, 0.04, 'beam', bevel=0.006)
    k.beam((-0.19, 0.12, 0), (-0.05, 0.27, 0), 0.026, 0.03, 'beam', bevel=0.004)
    k.tube([(0, 0.27, 0), (0, 0.215, 0)], 0.005, 5, 'iron')
    storm_lantern(k, 0.0, -0.185)
    return k, dict(LANTERN, beam=OAK)


def night_lamp():
    """Đèn bão treo trên cành gỗ cắm đất, đá chèn chân. Phần "Glow" = bóng thủy tinh, tối tự sáng. Cao 1,05 m."""
    k = Kit(51)
    k.tube([(0, -0.05, 0), (0.012, 0.25, 0.004), (-0.008, 0.55, 0.0), (0.004, 0.82, -0.004), (0.0, 1.05, 0.0)], [0.043, 0.038, 0.034, 0.031, 0.027], 8, 'bark', capmat='cut')
    k.tube([(0.0, 0.93, 0), (0.09, 0.965, 0.0), (0.18, 0.985, 0.0), (0.255, 0.985, 0.0)], [0.024, 0.021, 0.019, 0.016], 7, 'bark', capmat='cut')
    k.tube([(0.0, 0.76, 0), (0.07, 0.86, 0), (0.12, 0.965, 0)], [0.016, 0.014, 0.012], 6, 'bark')
    for i in range(6):
        a = i * 1.05 + 0.3
        s = k.rnd.uniform(0.11, 0.17)
        k.rock((s, s * 0.7, s * 0.85), 'stone', (math.cos(a) * 0.1, s * 0.2, math.sin(a) * 0.1), rot('y', k.rnd.uniform(0, 180)), 7)
    k.tube([(0.215, 0.972, 0), (0.215, 0.90, 0)], 0.005, 5, 'iron')
    storm_lantern(k, 0.215, 0.50)
    return k, dict(LANTERN, bark=lambda t: mk.bark(t, moss=0.2), cut=OAK, stone=lambda t: mk.stone(t, moss=0.5))


# -------------------------------------------------------------------------------------- đồ quanh nhà
def barrel():
    """Thùng gỗ hứng nước mưa, 3 đai sắt, mặt nước gần đầy + lá rơi. Cao 0,78 m."""
    k = Kit(61)
    H, n = 0.78, 15
    r = lambda y: 0.262 + 0.052 * math.sin(math.pi * np.clip(y / H, 0, 1))
    ys = np.linspace(0, H, 6)
    for i in range(n):
        a0, a1 = 2 * math.pi * (i + 0.03) / n, 2 * math.pi * (i + 0.97) / n
        V, N, L = [], [], []
        for y in ys:
            for a in (a0, a1):
                am = (a0 + a1) / 2
                d = np.array([math.cos(a), 0, math.sin(a)]); m = np.array([math.cos(am), 0, math.sin(am)])
                V.append(d * r(y) + (0, y, 0)); N.append(norm(d * 0.7 + m * 0.3)); L.append((y, (a - a0) * 0.29, 0.02))
        F = [[2 * j, 2 * j + 1, 2 * j + 3, 2 * j + 2] for j in range(5)]
        s = k.rnd.rand()
        k.add(V, N, F, 'stave', L, None, s)
        d0, d1 = np.array([math.cos(a0), 0, math.sin(a0)]), np.array([math.cos(a1), 0, math.sin(a1)])
        t = k.rnd.uniform(-0.006, 0.006)
        ro, ri = r(H), r(H) - 0.028
        k.add([d0 * ro + (0, H, 0), d1 * ro + (0, H, 0), d1 * ri + (0, H + t * 0, 0), d0 * ri + (0, H, 0)], [(0, 1, 0)] * 4, [[0, 1, 2, 3]], 'stave', [(0, 0, 0), (0, 0.11, 0), (0, 0.11, 0.028), (0, 0, 0.028)], [1.0], s)
        k.add([d0 * ri + (0, H, 0), d1 * ri + (0, H, 0), d1 * ri + (0, H - 0.09, 0), d0 * ri + (0, H - 0.09, 0)], [-(d0 + d1) / 2] * 4, [[0, 1, 2, 3]], 'wet', [(0, 0, 0), (0, 0.11, 0), (0.09, 0.11, 0), (0.09, 0, 0)], None, s)
    k.lathe([(r(y) - 0.012, y) for y in np.linspace(0.0, H - 0.02, 5)], n, 'wet', cap=(False, False))   # lõi tối sau khe ván
    for y in (0.085, 0.3, 0.52, 0.7):
        k.lathe([(r(y - 0.018) + 0.005, y - 0.018), (r(y + 0.018) + 0.005, y + 0.018)], n, 'iron', cap=(False, False))
    k.lathe([(0.25, H - 0.075), (0.0, H - 0.075)], 14, 'water', cap=(False, False))
    return k, dict(stave=lambda t: mk.wood(t, '#4A3524', '#7A5A3E', '#A5805C', gray=0.2, moss=0.12), wet=lambda t: mk.wood(t, '#2C2219', '#463626', '#5E4A35', gray=0.1), iron=lambda t: mk.iron(t, rust=0.7),
                   water=lambda t: mix(hexc('#2F4A4E'), hexc('#7FA3A6'), step(0.35, 0.8, fbm(t.P * 5, 2, 7)) * 0.7))


def wood_pile():
    """Kệ củi khô có mái ngói gỗ nhỏ, kê sát vách nhà. Dài 1,35 m, cao 1,15 m."""
    k = Kit(71)
    W, D = 1.3, 0.42
    for x in (-W / 2, W / 2):
        for z, h in ((-D / 2, 1.0), (D / 2, 1.12)):
            k.box((0.06, h + 0.04, 0.06), 'post', (x, h / 2 - 0.02, z), bevel=0.007, grain=1)
        k.box((0.05, 0.05, D), 'post', (x, 0.12, 0), bevel=0.005, grain=2)
    for z in (-D / 2 + 0.06, D / 2 - 0.06):
        k.box((W, 0.045, 0.05), 'post', (0, 0.12, z), bevel=0.005)
    rows = [(0.0, 9), (0.5, 8), (0.0, 9), (0.4, 8), (0.1, 9), (0.55, 7)]
    y = 0.15
    for o, n in rows:
        x = -W / 2 + 0.09 + o * 0.07
        hh = 0.0
        for i in range(n):
            r = k.rnd.uniform(0.052, 0.07)
            if x + r > W / 2 - 0.035:
                break
            q = k.rnd.uniform(-0.035, 0.035)
            c = np.array([x + r, y + r * 0.98 + k.rnd.uniform(-0.004, 0.006), 0])
            sq = k.rnd.uniform(0.82, 1.0)
            k.tube([c + (0, 0, -D / 2 - 0.03 + q), c + (k.rnd.uniform(-0.01, 0.01), 0, D / 2 + 0.03 + q)], [r, r * k.rnd.uniform(0.92, 1.05)], 8, 'bark', capmat='cut', squash=sq)
            x += 2 * r + 0.004; hh = max(hh, r)
        y += 0.112
    for z in (-0.2, 0.0, 0.2):                           # đòn tay
        k.box((W + 0.2, 0.03, 0.04), 'post', (0, 1.07 + z * 0.28, z * 1.05), bevel=0.004)
    n = 9
    for row in range(3):
        for i in range(n):
            x = -W / 2 - 0.09 + (i + 0.5 + 0.25 * (row % 2)) * (W + 0.18) / n
            z = -0.2 + row * 0.2
            k.box(((W + 0.18) / n * k.rnd.uniform(0.92, 1.02), 0.02, 0.27), 'shingle', (x, 1.105 + z * 0.28 + 0.012, z), rot('x', -math.degrees(math.atan(0.28)) - 3), bevel=0.0, grain=2, jit=0.004)
    return k, dict(post=lambda t: mk.wood(t, '#463424', '#73573E', '#9A7A5B', gray=0.3, moss=0.12), bark=lambda t: mk.bark(t, '#46382C', '#7A6652', '#A08B75', 0.05),
                   cut=lambda t: mk.wood(t, '#A87C4E', '#D2A877', '#EBCB9E', rings=130, gray=0.04, vary=0.12, wear=0),
                   shingle=lambda t: mk.wood(t, '#4E3C2D', '#7E6148', '#A98A69', gray=0.42, vary=0.34, wear=0.0, moss=0.38))


def pots():
    """3 chậu đất nung to nhỏ (cây trong chậu do game mọc: GardenDressing)."""
    k = Kit(81)
    for (x, z, r, h) in ((0.0, 0.0, 0.2, 0.34), (0.37, -0.09, 0.145, 0.24), (0.13, -0.33, 0.12, 0.17)):
        k.lathe([(r * 0.66, 0.0), (r * 0.9, h * 0.78), (r * 1.0, h * 0.79), (r * 1.04, h * 0.83), (r * 1.04, h * 0.97), (r * 1.0, h), (r * 0.9, h), (r * 0.86, h * 0.9)], 18, 'clay', (x, 0, z), cap=(False, False))
        k.lathe([(r * 0.88, h * 0.9), (r * 0.4, h * 0.94), (0.0, h * 0.95)], 14, 'soil', (x, 0, z), cap=(False, False))
        k.lathe([(r * 0.86, 0.0), (r * 0.98, 0.012), (r * 1.0, 0.03), (r * 0.94, 0.03), (r * 0.7, 0.018)], 18, 'clay', (x, 0, z), cap=(False, False))
    return k, dict(clay=mk.clay, soil=lambda t: mk.flat(t, '#3E2C1E', 0.5))


def bird_house():
    """Nhà chim trên cọc gỗ: vách ván, lỗ tròn, mái ngói gỗ, que đậu. Cao 1,95 m."""
    k = Kit(91)
    k.box((0.075, 1.5, 0.075), 'post', (0, 0.72, 0), rot('z', 1.2), bevel=0.01, grain=1)
    for s in (-1, 1):
        k.beam((s * 0.02, 1.2, 0), (s * 0.12, 1.45, 0), 0.03, 0.03, 'post', up=(0, 0, 1), bevel=0.0)
    k.box((0.36, 0.03, 0.34), 'post', (0, 1.475, 0), bevel=0.005)
    w, d, h, g = 0.25, 0.24, 0.2, 0.12
    y0 = 1.49
    for z in (-d / 2, d / 2):
        k.prism([(-w / 2, y0), (w / 2, y0), (w / 2, y0 + h), (0, y0 + h + g), (-w / 2, y0 + h)], 0.022, 'wall', (0, 0, z), grain=1)
    for s in (-1, 1):
        k.box((0.022, h, d), 'wall', (s * (w / 2 - 0.011), y0 + h / 2, 0), bevel=0.0, grain=1)
    k.lathe([(0.046, 0), (0.046, 0.006), (0.032, 0.007)], 14, 'post', (0, y0 + 0.165, -d / 2 - 0.011), rot('x', -90), cap=(False, False))
    k.lathe([(0.033, 0.0), (0.0, 0.0001)], 12, 'hole', (0, y0 + 0.165, -d / 2 - 0.015), rot('x', -90), cap=(False, False))
    k.tube([(0, y0 + 0.085, -d / 2), (0, y0 + 0.085, -d / 2 - 0.075)], 0.008, 6, 'post')
    ang = math.degrees(math.atan2(g, w / 2))
    for s in (-1, 1):
        ux = np.array([s * math.cos(math.radians(ang)), -math.sin(math.radians(ang)), 0])
        n = np.array([s * math.sin(math.radians(ang)), math.cos(math.radians(ang)), 0])
        ridge = np.array([0, y0 + h + g + 0.012, 0])
        k.box((0.215, 0.012, d + 0.1), 'post', ridge + ux * 0.1075, np.stack([ux, n, np.cross(ux, n)], 1), bevel=0, grain=2)
        for row in range(3):
            for i in range(4):
                z = -(d + 0.1) / 2 + (i + 0.5) * (d + 0.1) / 4
                c = ridge + ux * (0.195 - row * 0.067) + n * (0.012 + 0.004 * row) + (0, 0, z)
                k.box((0.092, 0.012, (d + 0.1) / 4 * k.rnd.uniform(0.9, 1.0)), 'shingle', c, np.stack([ux, n, np.cross(ux, n)], 1) @ rot('z', s * 0 + (4 if s > 0 else 4)), bevel=0, grain=0, jit=0.003)
    k.box((0.035, 0.016, d + 0.12), 'post', (0, y0 + h + g + 0.03, 0), bevel=0.004, grain=2)
    for i in range(5):
        a = i * 1.26; s = k.rnd.uniform(0.1, 0.16)
        k.rock((s, s * 0.7, s * 0.9), 'stone', (math.cos(a) * 0.1, s * 0.18, math.sin(a) * 0.1), rot('y', k.rnd.uniform(0, 180)), 7)
    return k, dict(post=OLD, wall=lambda t: mk.paint(t, base='#8FB0A8', under='#8B7C66', peel=0.36), hole=lambda t: mk.flat(t, '#120D09', 0.0), stone=lambda t: mk.stone(t, moss=0.5),
                   shingle=lambda t: mk.wood(t, '#5A4030', '#8C6A4C', '#B4936F', gray=0.3, vary=0.3, wear=0, moss=0.3))


# -------------------------------------------------------------------------------------- dây lồng đèn
def lantern_string():
    """Dây lồng đèn lụa kiểu Hội An: 2 cọc gỗ mộc chạc chữ Y, thừng võng tự nhiên, 3 lồng khác dáng (tròn / củ tỏi / thuôn) có nan tre + tua rua.
    Phần "Lantern0".."Lantern2" gốc ở điểm treo trên dây (game đung đưa + thắp sáng ban đêm). Cao 2,4 m."""
    k = Kit(71)
    H, X = 2.06, 1.3
    rope = lambda x: H - 0.16 * (1 - (x / X) ** 2) + 0.03 * math.sin(x * 2.2)
    for s in (-1, 1):
        lean = 0.03 * s
        k.tube([(s * X + lean * 0.6, -0.06, 0), (s * X + lean * 0.2 + 0.012, 0.5, 0.012), (s * X - 0.008, 1.05, -0.01), (s * X + 0.006, 1.6, 0.006), (s * X, 2.03, 0)],
               [0.072, 0.062, 0.056, 0.051, 0.049], 9, 'bark', cap=False)
        for d, r, h in ((-1, 0.036, 2.33), (1, 0.041, 2.40)):          # chạc chữ Y đỡ dây
            k.tube([(s * X, 1.985, 0), (s * X + d * 0.035, 2.12, 0.0), (s * X + d * 0.085, h, 0.012 * d)], [r + 0.006, r, r * 0.82], 7, 'bark', capmat='cut')
        k.tube([(s * X - 0.03, 0.92 + 0.2 * s, -0.03), (s * X - 0.075, 0.965 + 0.2 * s, -0.075)], [0.019, 0.016], 6, 'bark', capmat='cut')   # mấu cành cắt cụt
        for j in range(3):                                   # thừng quấn cọc + đuôi dây buông
            y = 1.955 - j * 0.026
            k.tube([(s * X + 0.056 * math.cos(a), y + 0.007 * math.sin(a * 1.0 + j), 0.056 * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 10)], 0.0135, 5, 'rope', cap=False)
        k.tube([(s * X + 0.02 * s, 1.93, -0.062), (s * X + 0.034 * s, 1.85, -0.078), (s * X + 0.026 * s, 1.74, -0.07)], [0.012, 0.012, 0.015], 5, 'rope')
        for a, w in ((0.5, 0.2), (2.5, 0.16), (4.4, 0.18)):
            k.rock((w, w * 0.72, w * 0.82), 'stone', (s * X + math.cos(a) * 0.12, w * 0.2, math.sin(a) * 0.12), rot('y', k.rnd.uniform(0, 180)), 7)
    xs = np.linspace(-X, X, 21)
    k.tube([(x, rope(x), 0) for x in xs], 0.0145, 6, 'rope', cap=False)
    # dáng bầu lồng: (bán kính, cao tính từ đáy bầu)
    shapes = [([(0.075, 0), (0.135, 0.035), (0.178, 0.095), (0.19, 0.155), (0.178, 0.215), (0.135, 0.275), (0.075, 0.31)], '#C5241F'),
              ([(0.062, 0), (0.115, 0.03), (0.172, 0.085), (0.196, 0.15), (0.182, 0.215), (0.13, 0.285), (0.088, 0.345), (0.07, 0.395)], '#E2741C'),
              ([(0.07, 0), (0.115, 0.04), (0.146, 0.11), (0.156, 0.19), (0.148, 0.27), (0.116, 0.35), (0.07, 0.395)], '#E9B233')]
    mats = {}
    for i, (prof, col) in enumerate(shapes):
        x = -0.75 + 0.75 * i
        prof = [(r * 1.2, v * 1.2) for r, v in prof]
        top, h = rope(x), prof[-1][1]
        y = top - 0.15 - h                                   # đáy bầu
        k.part = 'Lantern%d' % i
        k.pivot[k.part] = np.array([x, top, 0.0])
        k.tube([(x + 0.017 * math.cos(a), top + 0.004 + 0.02 * math.sin(a), 0) for a in np.linspace(0, 2 * math.pi, 9)], 0.0045, 4, 'rope', cap=False)   # vòng móc qua dây
        k.tube([(x, top - 0.018, 0), (x, top - 0.115, 0)], 0.0045, 4, 'rope', cap=False)
        ribs = (14, 14, 12)[i]
        lobes = lambda a, j, n=ribs: 1 - 0.055 * abs(math.sin(a * n / 2)) ** 1.5       # lụa võng nhẹ giữa 2 nan
        k.lathe([(r, y + v) for r, v in prof], ribs * 2, 'silk%d' % i, (x, 0, 0), cap=(False, False), shape=lobes)
        r0, r1 = prof[0][0], prof[-1][0]
        k.lathe([(r1 + 0.004, y + h - 0.012), (r1 + 0.012, y + h + 0.002), (r1 + 0.008, y + h + 0.02), (r1 * 0.6, y + h + 0.03), (0.016, y + h + 0.045), (0.008, y + h + 0.062)], 12, 'lac', (x, 0, 0), cap=(False, False))
        k.lathe([(0.012, y - 0.03), (r0 * 0.62, y - 0.024), (r0 + 0.009, y - 0.014), (r0 + 0.012, y), (r0 + 0.003, y + 0.012)], 12, 'lac', (x, 0, 0), cap=(True, False))
        k.lathe([(0.0, y - 0.066), (0.015, y - 0.055), (0.015, y - 0.04), (0.004, y - 0.028)], 8, 'bead', (x, 0, 0), cap=(False, False))      # hạt gỗ
        k.lathe([(0.025, y - 0.205), (0.021, y - 0.13), (0.015, y - 0.085), (0.017, y - 0.075), (0.007, y - 0.062)], 9, 'tuft%d' % i, (x, 0, 0), cap=(True, False))
        mats['silk%d' % i] = lambda t, c=col, q=(x, y, y + h, 0.0), n=ribs: mk.silk(t, c, q, n)
        mats['tuft%d' % i] = lambda t, c=col: hexc(c) * (0.55 + 0.75 * noise(t.P * [230, 9, 230], 121))[:, None]
    k.part = ''
    return k, dict(mats, rope=mk.rope, bark=lambda t: mk.bark(t, '#4A392B', '#7D6650', '#A68E72', moss=0.12), cut=OAK, stone=lambda t: mk.stone(t, moss=0.5),
                   lac=lambda t: mk.wood(t, '#2E1A10', '#4B2C1B', '#6B432A', gray=0.0, vary=0.04, wear=0.5), bead=lambda t: mk.flat(t, '#D9A441', 0.06))


MODELS = {'Decor_Lanterns': lantern_string, 'Decor_Windmill': windmill, 'Decor_FlowerArch': flower_arch, 'Garden_Bridge': bridge, 'Garden_StoneLantern': stone_lantern, 'Garden_NightLamp': night_lamp, 'Garden_HutLamp': hut_lamp,
          'Garden_Barrel': barrel, 'Garden_WoodPile': wood_pile, 'Garden_Pots': pots, 'Garden_BirdHouse': bird_house}



def picture(obs, path):
    """Ảnh xem thử (Cycles, trời sáng + nắng chéo) nhìn từ góc camera vườn."""
    s = bpy.context.scene
    s.render.engine = 'CYCLES'; s.cycles.device = 'CPU'; s.cycles.samples = 12; s.cycles.use_denoising = False
    s.render.resolution_x, s.render.resolution_y = 480, 620
    w = bpy.data.worlds.new('w'); s.world = w; w.use_nodes = True
    w.node_tree.nodes['Background'].inputs[0].default_value = (0.62, 0.74, 0.95, 1); w.node_tree.nodes['Background'].inputs[1].default_value = 0.8
    sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); sun.data.energy = 3.2; sun.data.angle = 0.03; sun.rotation_euler = (math.radians(48), 0, math.radians(-38)); s.collection.objects.link(sun)
    bpy.ops.mesh.primitive_plane_add(size=30); g = bpy.context.active_object
    m = bpy.data.materials.new('g'); m.use_nodes = True; m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (0.09, 0.16, 0.035, 1); g.data.materials.append(m)
    P = np.concatenate([[(o.matrix_world @ v.co)[:] for v in o.data.vertices] for o in obs]); lo, hi = P.min(0), P.max(0); c = (lo + hi) / 2; size = max(hi[2] - lo[2], (hi[0] - lo[0]) * 1.25, 0.6)
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); s.collection.objects.link(cam); s.camera = cam; cam.data.angle = math.radians(36)
    from mathutils import Vector
    d = size / 2 / math.tan(math.radians(18)) * 1.25; a = math.radians(26)
    for i, yaw in enumerate((18, 205)):
        q = math.radians(yaw)
        cam.location = Vector(c) + Vector((math.sin(q) * math.cos(a), -math.cos(q) * math.cos(a), math.sin(a))) * d   # file: mặt trước = -Y của Blender (+Z của Unity)
        cam.rotation_euler = (Vector(c) - cam.location).to_track_quat('-Z', 'Y').to_euler()
        s.render.filepath = '%s_%d.png' % (path, i); bpy.ops.render.render(write_still=True)


def main():
    out = ARGV[0]
    names = [a for a in ARGV[1:] if not a.startswith('--')] or list(MODELS)
    for n in names:
        t0 = time.time()
        bpy.ops.wm.read_factory_settings(use_empty=True)
        kit, shaders = MODELS[n]()
        obs = mk.finish(kit, n, shaders, TEX, tempfile.mkdtemp(), **getattr(kit, "finish_args", {}))
        path = os.path.join(out, n + '.fbx')
        export_fbx(path, obs, embed=True)
        copy_model_texture(path)
        if PNG:
            os.makedirs(PNG, exist_ok=True); bpy.context.view_layer.update(); picture(obs, os.path.join(PNG, n))
        print('XONG %s %.0f giây' % (n, time.time() - t0))


main()
