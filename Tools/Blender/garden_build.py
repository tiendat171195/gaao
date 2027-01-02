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


TEX, PNG, SPP = opt('--tex', 1024), opt('--png', ''), opt('--spp', 12)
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
            k.box((0.21, 0.40, 0.21), 'stone', (sx * W, -0.065, sz * D), rot('y', k.rnd.uniform(-9, 9)), bevel=0.022, jit=0.008)   # chôn sâu 26 cm: chân phía hồ đứng trên bờ dốc vẫn chạm đất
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
        k.beam(p + (0, 0, -0.245), p + (0, 0, 0.245), 0.045, 0.035, 'white', up=norm(np.array([math.cos(a), math.sin(a), 0])), bevel=0.005)   # đầu thanh bằng mép khung: thò ra là lòi khỏi lá như mấy cục trắng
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


# -------------------------------------------------------------------------------------- góc cát cào
ZEN = (-0.44, 0.40)      # tâm cụm đá đứng trong bãi (khớp SandBed.Stones: rãnh cào chạy vòng quanh)


def _sand_rim(a):
    """Mép bãi cát lượn: góc → bán kính (m)."""
    return 1.02 + 0.045 * math.sin(2 * a + 0.6) + 0.03 * math.sin(3 * a + 2.1) + 0.018 * math.sin(5 * a + 4.0)


def sand_corner():
    """Góc cát đi vệ sinh: đá rêu ôm phía sau, cụm đá đứng trong bãi, cái cào tre gác lên đá (phần "Rake", gốc ở đầu cào: game cầm cào kéo qua bãi).
    24/12: mặt cát + ụ cát bé vùi là lưới sống trong game (SandBed.cs), không còn là tấm phẳng trong model. Phía trước (-Z) để trống cho bé bước vào."""
    k = Kit(91)
    # đá viền: to nhỏ xen nhau, ôm hai bên + phía sau, lún trong cát
    for i, (deg, s, h) in enumerate(((-8, 0.17, 0.6), (9, 0.27, 0.75), (28, 0.2, 0.65), (46, 0.33, 0.8), (66, 0.19, 0.6), (83, 0.28, 0.7), (103, 0.21, 0.8), (121, 0.35, 0.75), (141, 0.2, 0.6),
                                     (158, 0.29, 0.8), (177, 0.18, 0.6), (192, 0.23, 0.7))):
        a = math.radians(deg + k.rnd.uniform(-3, 3))
        r = _sand_rim(a) * k.rnd.uniform(0.97, 1.05)
        k.rock((s, s * h, s * 0.82), 'stone', (math.cos(a) * r, s * h * 0.16, math.sin(a) * r * 0.92), rot('y', k.rnd.uniform(0, 180)) @ rot('x', k.rnd.uniform(-8, 8)), 8)
    # cụm đá trong bãi: 1 hòn đứng, 1 hòn vừa, 1 hòn nằm
    for (w, h, d), (x, z), turn in (((0.2, 0.36, 0.17), (0.0, 0.03), 20), ((0.17, 0.19, 0.15), (0.14, -0.05), 70), ((0.2, 0.1, 0.14), (-0.08, -0.13), 130)):
        k.rock((w, h, d), 'zen', (ZEN[0] + x, h * 0.36, ZEN[1] + z), rot('y', turn) @ rot('z', 6), 9)
    # cào tre: đầu cào nằm trên cát bên phải, cán gác lên hòn đá viền
    k.part = 'Rake'
    head, grip = np.array([0.60, 0.075, -0.34]), np.array([0.985, 0.225, 0.36])
    k.pivot['Rake'] = head
    d = norm(grip - head)
    s = norm(np.cross([0, 1, 0], d))
    k.tube([head, head + (grip - head) * 0.5, grip], [0.0165, 0.0155, 0.014], 7, 'bamboo')
    k.beam(head - s * 0.175, head + s * 0.175, 0.032, 0.03, 'bamboo', bevel=0.005)
    for i in range(6):
        p = head + s * (i - 2.5) * 0.062
        k.beam(p + (0, 0.004, 0), p - d * 0.03 + (0, -0.05, 0), 0.015, 0.013, 'bamboo', bevel=0.002, taper=0.6)
    k.part = ''
    k.finish_args = dict(dirt=0.0, reach=0.35, ground=-0.12)
    return k, dict(bamboo=lambda t: mk.wood(t, '#8A6A3C', '#BE9A5E', '#E3C78E', rings=40, gray=0.08, vary=0.08),
                   stone=lambda t: mk.stone(t, moss=0.42), zen=lambda t: mk.stone(t, '#8C8B84', '#55564F', '#B9B8AC', moss=0.55, vary=0.05, lichen=0.7))


# -------------------------------------------------------------------------------------- máy thổi bong bóng
def _brass(t):
    """Đồng thau đã dùng lâu: vàng ấm, chỗ khuất ngả nâu, lốm đốm xỉn."""
    g = noise(t.P * [90, 90, 90], 171)
    c = mix(hexc('#A8742C'), hexc('#F0C767'), np.clip(0.55 + 0.35 * t.N[:, 1] + (g - 0.5) * 0.25, 0, 1))
    return mix(c, hexc('#6B4A26'), step(0.6, 0.85, fbm(t.P * 17, 3, 172)) * 0.45)


def bubble_machine():
    """Máy thổi bong bóng kiểu đồ chơi cổ: thùng gỗ sơn bạc hà đai đồng đứng trên 3 chân, loa kèn đồng cong lên thổi ra phía trước, tay quay gỗ bên phải.
    Cao 0,9 m; phần "Crank" quay quanh trục X; miệng loa ở (0, 0,82, -0,17)."""
    k = Kit(113)
    n, y0, y1 = 14, 0.12, 0.47
    r = lambda y: 0.185 + 0.034 * math.sin(math.pi * np.clip((y - y0) / (y1 - y0), 0, 1))
    ys = np.linspace(y0, y1, 5)
    for i in range(n):                                       # ván thùng, khe hở nhỏ giữa 2 ván
        a0, a1 = 2 * math.pi * (i + 0.035) / n, 2 * math.pi * (i + 0.965) / n
        d0, d1 = np.array([math.cos(a0), 0, math.sin(a0)]), np.array([math.cos(a1), 0, math.sin(a1)])
        m = norm(d0 + d1)
        V, N, L = [], [], []
        for y in ys:
            for j, d in enumerate((d0, d1)):
                V.append(d * r(y) + (0, y, 0)); N.append(norm(d * 0.7 + m * 0.3)); L.append((y, j * 0.085, 0.02))
        k.add(V, N, [[2 * j, 2 * j + 1, 2 * j + 3, 2 * j + 2] for j in range(4)], 'mint', L)
    k.lathe([(r(y) - 0.01, y) for y in np.linspace(y0, y1, 4)], n, 'dark', cap=(True, False))
    for y in (y0 + 0.035, y1 - 0.04):                        # đai đồng
        k.lathe([(r(y - 0.016) + 0.002, y - 0.016), (r(y) + 0.008, y - 0.010), (r(y) + 0.008, y + 0.010), (r(y + 0.016) + 0.002, y + 0.016)], 22, 'brass', cap=(False, False))
    k.lathe([(0.2, y1 - 0.006), (0.215, y1 + 0.004), (0.215, y1 + 0.024), (0.2, y1 + 0.034), (0.10, y1 + 0.05), (0.075, y1 + 0.052)], 24, 'lid', cap=(False, True))   # nắp gỗ
    for i in range(3):                                       # 3 chân tiện choãi ra
        a = math.radians(-90 + 120 * i + 60)
        d = np.array([math.cos(a), 0, math.sin(a)])
        k.tube([d * 0.135 + (0, 0.15, 0), d * 0.18 + (0, 0.07, 0), d * 0.215 + (0, 0.018, 0)], [0.027, 0.021, 0.026], 8, 'lid')
        k.rock((0.062, 0.04, 0.062), 'brass', d * 0.217 + (0, 0.016, 0), None, 0)
    # loa kèn: cổ đồng từ giữa nắp vươn lên rồi cong ra trước, miệng loe
    path, rad = [], []
    for u in np.linspace(0, 1, 13):
        a = u * math.radians(62)                              # nghiêng dần về phía trước
        path.append((0, y1 + 0.045 + 0.30 * math.sin(a) / math.sin(math.radians(62)), 0.045 - 0.21 * (1 - math.cos(a)) / (1 - math.cos(math.radians(62)))))
        rad.append(0.030 + 0.012 * u + 0.082 * max(0.0, (u - 0.45) / 0.55) ** 2.3)
    path, rad = np.array(path), np.array(rad)
    k.tube(path, rad, 18, 'brass', cap=False)
    inner = Kit(5)                                           # lòng loa: cùng ống, nhỏ hơn 5 mm, mặt quay vào trong
    inner.tube(path[5:], rad[5:] - 0.005, 18, 'horn', cap=False)
    k.add(inner.V[0], -inner.N[0], inner.F, 'horn', inner.L[0])
    k.lathe([(0.0, 0.0), (rad[5] - 0.004, 0.0)], 12, 'dark', path[5], cap=(False, False))
    out = norm(path[-1] - path[-2])
    Rm = np.stack([np.array([1.0, 0, 0]), out, np.cross([1.0, 0, 0], out)], 1)
    k.lathe([(rad[-1] - 0.008, -0.004), (rad[-1] + 0.004, -0.008), (rad[-1] + 0.012, 0.0), (rad[-1] + 0.004, 0.009), (rad[-1] - 0.008, 0.004)], 22, 'brass', path[-1], Rm, cap=(False, False))  # viền miệng
    k.lathe([(0.052, 0), (0.052, 0.016), (0.04, 0.024)], 16, 'brass', (0, y1 + 0.046, 0.045), cap=(False, False))
    # khung đỡ trục + tay quay bên phải: đĩa đồng 5 nan, núm gỗ đỏ
    k.lathe([(0.045, 0), (0.045, 0.014), (0.026, 0.03), (0.0, 0.03)], 14, 'brass', (r(0.31) - 0.004, 0.31, 0), rot('z', -90), cap=(False, False))
    k.part = 'Crank'
    c = np.array([r(0.31) + 0.045, 0.31, 0.0])
    k.pivot['Crank'] = c
    k.tube([c + (-0.03, 0, 0), c + (0.018, 0, 0)], 0.013, 8, 'brass')
    ring = [c + (0, 0.092 * math.cos(q), 0.092 * math.sin(q)) for q in np.linspace(0, 2 * math.pi, 21)]
    k.tube(ring, 0.0085, 6, 'brass', cap=False)
    for i in range(5):
        q = 2 * math.pi * i / 5
        k.tube([c, c + (0, 0.09 * math.cos(q), 0.09 * math.sin(q))], [0.008, 0.0062], 5, 'brass', cap=False)
    k.lathe([(0.0, 0.0), (0.016, 0.004), (0.02, 0.03), (0.024, 0.052), (0.016, 0.066), (0.0, 0.07)], 10, 'knob', c + (0.006, 0.092, 0), rot('z', -90), cap=(False, False))
    k.part = ''
    k.finish_args = dict(dirt=0.18, reach=0.3)
    return k, dict(mint=lambda t: mk.paint(t, '#7CC9B4', '#A67B52', peel=0.16), dark=lambda t: mk.wood(t, '#2C2219', '#463626', '#5E4A35', gray=0.1), lid=lambda t: mk.wood(t, '#6A4527', '#A06C3E', '#CE9A62', gray=0.04, vary=0.08),
                   brass=_brass, horn=lambda t: mix(hexc('#C9566E'), hexc('#F3A9B0'), step(0.68, 0.84, t.P[:, 1] - 0.4 * t.P[:, 2])), knob=lambda t: mk.paint(t, '#D2453A', '#8A3A28', peel=0.08))


# -------------------------------------------------------------------------------------- gốc cây đặt sổ tay của bé
def _rings(t):
    """Mặt cưa: vòng năm lệch tâm, vết nứt tỏa ra, viền ngoài sẫm mưa nắng."""
    x, z = t.P[:, 0] + 0.018, t.P[:, 2] - 0.012
    a, r0 = np.arctan2(z, x), np.hypot(x, z)
    r = r0 * (1 + 0.05 * np.sin(2 * a + 1) + 0.03 * np.sin(3 * a + 2.2)) + (fbm(t.P * 9, 2, 141) - 0.5) * 0.016
    k = np.clip(0.5 + 0.34 * np.sin(2 * np.pi * r * 62) + (noise(t.P * 190, 142) - 0.5) * 0.5 + (fbm(t.P * 14, 2, 143) - 0.5) * 0.5, 0, 1)
    c = mix(hexc('#8E6640'), hexc('#DDB986'), k)
    for q, w, l in ((0.5, 0.011, 0.17), (2.3, 0.009, 0.2), (3.9, 0.012, 0.19), (5.3, 0.008, 0.14)):
        da = np.abs((a - q + 0.05 * np.sin(r0 * 60) + np.pi) % (2 * np.pi) - np.pi) * r0
        c = c * (1 - 0.6 * step(w * 0.45, 0.0, da) * step(0.012, 0.05, r0) * step(l, l * 0.7, r0))[:, None]
    c = mix(c, c * np.array([0.62, 0.6, 0.58]), step(0.155, 0.205, r0) * 0.7)
    return mk.add_moss(t, c, 0.12)


def _page(t):
    """Trang sổ: giấy ngà, bên trái vài dòng chữ tay, bên phải dấu chân mèo + trái tim. L = (ngang từ gáy, dọc từ mép dưới, bên)."""
    u, v, side = t.L[:, 0], t.L[:, 1], t.L[:, 2]
    c = hexc('#F7EDD6') * (0.95 + 0.07 * noise(t.P * 160, 151))[:, None]
    c = mix(c, hexc('#DCC59A'), step(0.35, 0.75, fbm(t.P * 13, 2, 152)) * 0.25 + step(0.128, 0.142, u) * 0.18)
    ink = np.zeros(len(u))
    for i in range(8):                                     # dòng chữ: nét mảnh lượn, đứt quãng thành từng chữ
        y = 0.170 - i * 0.0185
        on = side < 0 if i < 8 else np.zeros(len(u), bool)
        on = on | ((side > 0) & (i >= 6))
        wave = 0.0030 * np.sin(u * 1500 + i * 9) * (0.5 + 0.5 * np.sin(u * 410 + i * 3))
        word = step(0.36, 0.44, noise(np.stack([u * 74 + i * 13, np.full(len(u), i * 3.7), side], 1), 153))
        end = 0.128 if i % 3 != 2 else 0.085
        ink = np.maximum(ink, on * step(0.0021, 0.0009, np.abs(v - y - wave)) * word * step(0.012, 0.016, u) * step(end, end - 0.004, u))
    c = mix(c, hexc('#4A3B34'), ink * 0.82)
    def blob(cx, cy, rx, ry, turn=0.0):
        a, b = u - cx, v - cy
        q, s = math.cos(turn), math.sin(turn)
        return step(1.12, 0.92, np.hypot((a * q + b * s) / rx, (b * q - a * s) / ry)) * (side > 0)
    paw = np.maximum.reduce([blob(0.066, 0.118, 0.0165, 0.0135), blob(0.043, 0.136, 0.0062, 0.0085, 0.4), blob(0.058, 0.146, 0.0064, 0.0092, 0.1), blob(0.075, 0.146, 0.0064, 0.0092, -0.1),
                             blob(0.090, 0.135, 0.0062, 0.0085, -0.4)])
    c = mix(c, hexc('#C98A72'), paw * (0.62 + 0.3 * noise(t.P * 210, 154)))
    a, b = (u - 0.112) / 0.0105, (v - 0.166) / 0.0105
    heart = step(0.12, -0.05, (a * a + b * b - 0.8) ** 3 - a * a * b ** 3 * 1.4) * (side > 0)
    return mix(c, hexc('#D9596C'), heart * 0.85)


def notebook_stump():
    """Gốc cây rêu cưa phẳng, trên đặt cuốn sổ tay bìa da đang mở, dây đánh dấu đỏ, bút chì; nấm nhỏ mọc ở chân. Cao 0,44 m."""
    k = Kit(97)
    roots = [(0.35, 0.34, 1.0), (1.55, 0.3, 0.8), (2.55, 0.36, 1.05), (3.75, 0.3, 0.9), (4.75, 0.32, 1.0), (5.65, 0.26, 0.7)]
    flare = [0.42, 0.34, 0.2, 0.09, 0.03, 0.0, 0.0]
    def shape(a, i):
        s = sum(g * math.exp(-(((a - q + math.pi) % (2 * math.pi) - math.pi) / w) ** 2) for q, w, g in roots)
        return 1 + flare[i] * s + 0.018 * math.sin(a * 9 + i * 0.4) + 0.012 * math.sin(a * 5 + 1)
    k.lathe([(0.235, -0.05), (0.232, 0.015), (0.222, 0.075), (0.212, 0.16), (0.206, 0.27), (0.208, 0.37), (0.212, 0.402)], 30, 'trunk', cap=(False, False), shape=shape)
    k.lathe([(0.212, 0.402), (0.204, 0.41), (0.196, 0.405)], 30, 'trunk', cap=(False, False), shape=lambda a, i: shape(a, 6))
    k.lathe([(0.2, 0.404), (0.1, 0.4055), (0.0, 0.406)], 30, 'cut', cap=(False, False), shape=lambda a, i: shape(a, 6))
    for q, w, g in roots:                                  # rễ bò ra đất
        x, z = math.cos(q), math.sin(q)
        bend = k.rnd.uniform(-0.05, 0.05)
        k.tube([(x * 0.2, 0.06, z * 0.2), (x * 0.27 - z * bend, 0.035, z * 0.27 + x * bend), (x * 0.325 - z * bend * 2, -0.03, z * 0.325 + x * bend * 2)], [0.046, 0.034, 0.014], 7, 'bark')
    # sổ: 2 bìa da + 2 xấp trang cong, hơi xoay cho tự nhiên. Người đọc đứng ở -Z.
    B, at = rot('y', -9), np.array([0.0, 0.4065, 0.0])
    for s in (-1, 1):
        k.box((0.150, 0.0055, 0.214), 'leather', at + B @ np.array([s * 0.0775, 0.005, 0]), B @ rot('z', s * 1.6), bevel=0.0022, grain=2)
        us = np.array([0.0, 0.05, 0.14, 0.3, 0.52, 0.76, 1.0])
        hs = 0.0085 + 0.0225 * us ** 0.36 * (1 - 0.62 * us ** 2.1)
        W, D = 0.142, 0.200
        V, N, L, F = [], [], [], []
        for i, (u, h) in enumerate(zip(us, hs)):
            j0, j1 = max(0, i - 1), min(len(us) - 1, i + 1)
            slope = (hs[j1] - hs[j0]) / ((us[j1] - us[j0]) * W)
            for v in (0.0, 1.0):
                V.append((s * (0.001 + u * W), h, (v - 0.5) * D)); N.append((-s * slope, 1, 0)); L.append((u * W, v * D, s))
            if i:
                F.append([2 * i - 2, 2 * i - 1, 2 * i + 1, 2 * i])
        k.add(V, norm(np.array(N)), F, 'page', L, None, None, B, at)
        for v, nz in ((0.0, -1), (1.0, 1)):                # 2 đầu xấp giấy + mép ngoài
            V = [(s * (0.001 + u * W), h, (v - 0.5) * D) for u, h in zip(us, hs)] + [(s * (0.001 + u * W), 0.006, (v - 0.5) * D) for u in us]
            m = len(us)
            k.add(V, [(0, 0, nz)] * len(V), [[i, i + 1, m + i + 1, m + i] for i in range(m - 1)], 'edges', [(p[1], p[0], 0) for p in V], None, None, B, at)
        V = [(s * (0.001 + W), hs[-1], -D / 2), (s * (0.001 + W), hs[-1], D / 2), (s * (0.001 + W), 0.006, D / 2), (s * (0.001 + W), 0.006, -D / 2)]
        k.add(V, [(s, 0, 0)] * 4, [[0, 1, 2, 3]], 'edges', [(p[1], p[2], 0) for p in V], None, None, B, at)
    k.box((0.012, 0.005, 0.214), 'leather', at + (0, 0.0035, 0), B, bevel=0.0015, grain=2)
    path = [(0.004, 0.0165, 0.02), (0.006, 0.0165, -0.06), (0.012, 0.015, -0.104), (0.018, 0.0045, -0.122), (0.022, 0.002, -0.150), (0.03, 0.0015, -0.172)]
    k.sheet([[at + B @ (np.array(p) + (x, 0, 0)) for x in (-0.0045, 0.0045)] for p in path], 'ribbon', thick=0.0012)
    a, b = np.array([0.088, 0.4125, 0.128]), np.array([-0.035, 0.4125, 0.158])      # bút chì nằm sau sổ
    k.tube([a, b], 0.0048, 6, 'pencil', capmat='lead')
    k.tube([b, b + (b - a) * 0.13], [0.0048, 0.0012], 6, 'wood', capmat='lead')
    for (x, z), h, r in (((-0.215, -0.180), 0.092, 0.040), ((-0.268, -0.150), 0.062, 0.029), ((-0.172, -0.236), 0.05, 0.024), ((0.262, -0.150), 0.06, 0.03)):
        lean = np.array([x, 0, z]) * 0.05 / 0.28
        k.tube([(x, -0.01, z), (x + lean[0] * 0.5, h * 0.5, z + lean[2] * 0.5), (x + lean[0], h, z + lean[2])], [r * 0.42, r * 0.32, r * 0.27], 6, 'stem', cap=False)
        k.lathe([(r * 0.24, h - r * 0.12), (r * 0.95, h - r * 0.2), (r, h - r * 0.05), (r * 0.8, h + r * 0.32), (r * 0.42, h + r * 0.55), (0, h + r * 0.62)], 10, 'cap', (x + lean[0], 0, z + lean[2]), cap=(False, False))
    def trunk(t):                                          # vỏ quanh thân: khung vân theo góc quanh trục, liền mạch giữa các khoanh
        a = np.arctan2(t.P[:, 2], t.P[:, 0])
        t.L = np.stack([t.P[:, 1], np.cos(a) * 0.21, np.sin(a) * 0.21], 1)
        return mk.bark(t, '#3E3025', '#6E5845', '#99836B', moss=0.3)
    def cap(t):
        c = mix(hexc('#A85B2C'), hexc('#D8955A'), fbm(t.P * 60, 2, 161))
        return mix(c, hexc('#EFE0C4'), step(-0.05, -0.5, t.N[:, 1]) * 0.9 + step(0.86, 0.92, noise(t.P * 190, 162)) * 0.6)
    k.finish_args = dict(reach=0.3)
    return k, dict(bark=lambda t: mk.bark(t, '#3E3025', '#6E5845', '#99836B', moss=0.3), trunk=trunk, cut=_rings, page=_page, leather=lambda t: hexc('#7A3E2A') * (0.78 + 0.4 * fbm(t.P * 90, 3, 163))[:, None] * (1 + t.E * 0.35)[:, None],
                   edges=lambda t: hexc('#E9DCBD') * (0.84 + 0.2 * noise(t.L * [2600, 20, 1], 164))[:, None], ribbon=lambda t: mk.flat(t, '#B8323A', 0.1), pencil=lambda t: mk.flat(t, '#D9A137', 0.05),
                   lead=lambda t: mk.flat(t, '#4A4441', 0.05), wood=lambda t: mk.flat(t, '#E2BE8C', 0.08), stem=lambda t: mk.flat(t, '#EADFC8', 0.12), cap=cap)


# -------------------------------------------------------------------------------------- bóng cao su
def rubber_ball():
    """Bóng cao su sọc múi, đường kính 16 cm: đỏ đất, kem, vàng nghệ, xanh cổ vịt; đường nối gờ, xước nhẹ vì lăn ngoài vườn."""
    k = Kit(103)
    R, T = 0.08, rot('x', 34) @ rot('z', 24)
    k.lathe([(R * math.cos(b), R * math.sin(b)) for b in np.linspace(-math.pi / 2, math.pi / 2, 13)], 20, 'rubber', cap=(False, False), R=T)
    def rubber(t):
        q = t.P @ T                                        # về trục gốc của bóng
        a, pole = np.arctan2(q[:, 2], q[:, 0]) / (2 * np.pi) + 0.5, np.degrees(np.arcsin(np.clip(np.abs(q[:, 1]) / R, 0, 1)))
        cols = [hexc(h) for h in ('#C2402F', '#F2E7D0', '#DE9C31', '#F2E7D0', '#2F7C86', '#F2E7D0')]
        i = np.floor(a * 6).astype(int) % 6
        c = np.stack([np.choose(i, [cc[ch] for cc in cols]) for ch in range(3)], 1)
        c = mix(c, hexc('#F2E7D0'), step(71.5, 73.5, pole))
        seam = np.minimum(np.abs(a * 6 - np.round(a * 6)) / 6 * 2 * np.pi * np.cos(np.radians(pole)) * R, np.abs(pole - 72.5) * np.pi / 180 * R)
        seam = np.where(pole > 72.5, np.abs(pole - 72.5) * np.pi / 180 * R, seam)
        c = c * (1 - 0.42 * step(0.0016, 0.0006, seam) + 0.1 * step(0.0036, 0.002, seam))[:, None]
        scuff = step(0.62, 0.74, fbm(q * [30, 90, 30] + 7, 3, 171)) * 0.35 + step(0.7, 0.8, noise(q * 160, 172)) * 0.12
        c = mix(c, c * 0.72 + hexc('#8C7A58') * 0.14, scuff)
        return c * (0.95 + 0.1 * fbm(q * 26, 2, 173))[:, None]
    k.finish_args = dict(ground=False, dirt=0.0, ao=0.0)
    return k, dict(rubber=rubber)


# -------------------------------------------------------------------------------------- rương kho báu
def treasure_chest():
    """Rương gỗ sồi cũ nắp vòm: ván ngang, đai sắt tán đinh, góc đồng, ổ khóa đồng. 0,40 × 0,30 × 0,28 m. Phần "Lid" gốc ở bản lề (mép sau)."""
    k = Kit(107)
    W, H, D, LH = 0.4, 0.2, 0.28, 0.1
    def rivet(p, d, r=0.0075):
        d = norm(np.array(d, float)); u = norm(np.cross([0, 1, 0.1], d)); w = np.cross(d, u)
        k.lathe([(r, 0.0), (r * 0.85, r * 0.45), (0.0, r * 0.75)], 6, 'iron', p, np.stack([u, d, w], 1), cap=(False, False))
    for j in range(3):
        y = 0.036 + j * 0.0645
        for s in (-1, 1):
            k.box((W, 0.061, 0.018), 'oak', (0, y, s * (D / 2 - 0.009)), bevel=0.004, jit=0.0012)
            k.box((0.018, 0.061, D - 0.036), 'oak', (s * (W / 2 - 0.009), y, 0), bevel=0.003, grain=2, jit=0.001)
    k.box((W - 0.03, 0.016, D - 0.03), 'dark', (0, 0.012, 0), bevel=0.0)
    for s in (-1, 1):
        for x in (-0.118, 0.118):
            k.box((0.034, H + 0.002, 0.005), 'iron', (x, H / 2 + 0.002, s * (D / 2 + 0.002)), bevel=0.0015)
            for y in (0.035, 0.1, 0.165):
                rivet((x, y, s * (D / 2 + 0.004)), (0, 0, s))
        for z in (-1, 1):                                  # góc đồng trên + dưới
            for y, h in ((0.028, 0.05), (H - 0.03, 0.055)):
                k.box((0.052, h, 0.004), 'brass', (s * (W / 2 - 0.022), y, z * (D / 2 + 0.0022)), bevel=0.0012)
                k.box((0.004, h, 0.052), 'brass', (s * (W / 2 + 0.0022), y, z * (D / 2 - 0.022)), bevel=0.0012)
        k.tube([(s * (W / 2 + 0.004), 0.135, -0.045), (s * (W / 2 + 0.02), 0.118, -0.036), (s * (W / 2 + 0.024), 0.1, 0.0), (s * (W / 2 + 0.02), 0.118, 0.036), (s * (W / 2 + 0.004), 0.135, 0.045)], 0.005, 5, 'iron', cap=False)
    k.box((0.07, 0.062, 0.006), 'brass', (0, H - 0.036, -D / 2 - 0.003), bevel=0.002)
    k.box((0.009, 0.022, 0.0025), 'dark', (0, H - 0.042, -D / 2 - 0.0063), bevel=0.0)
    k.part = 'Lid'
    k.pivot['Lid'] = np.array([0.0, H, D / 2])
    m, hd = 6, D / 2 + 0.004
    arc = [(-math.cos(a) * hd, H + 0.012 + math.sin(a) * (LH - 0.02)) for a in np.linspace(0, math.pi, m + 1)]
    for i in range(m):                                     # ván cong ghép vòm, chạy dọc bề ngang rương
        (z0, y0), (z1, y1) = arc[i], arc[i + 1]
        ang = math.degrees(math.atan2(y1 - y0, z1 - z0))
        k.box((W + 0.008, 0.013, math.hypot(z1 - z0, y1 - y0) + 0.0015), 'oak', (0, (y0 + y1) / 2, (z0 + z1) / 2), rot('x', -ang), bevel=0.003, jit=0.0008)
    poly = [(z, y - H) for z, y in arc]
    for s in (-1, 1):
        k.prism([(z * 0.97, (y - 0.004) if y > 0.014 else 0.001) for z, y in poly], 0.016, 'oak', (s * (W / 2 - 0.008), H, 0), rot('y', -90), grain=0)
        k.sweep([(s * 0.118, y + 0.0085, z * 1.035) for z, y in arc], 0.034, 0.005, 'iron', side=(1, 0, 0))
        for i in (1, 3, 5):
            z, y = arc[i]
            rivet((s * 0.118, y + 0.0115, z * 1.04), (0, y - H, z * 0.9))
        k.sweep([(s * (W / 2 - 0.006), y + 0.0085, z * 1.035) for z, y in arc], 0.026, 0.005, 'brass', side=(1, 0, 0))
    k.box((W + 0.01, 0.018, 0.012), 'oak', (0, H + 0.0095, -hd + 0.003), bevel=0.003)
    k.box((0.046, 0.066, 0.007), 'brass', (0, H + 0.004, -hd - 0.006), bevel=0.0025)
    rivet((0, H + 0.024, -hd - 0.0095), (0, 0, -1), 0.009)
    k.part = ''
    brass = lambda t: mix(hexc('#8A6224'), hexc('#E0B352'), np.clip(fbm(t.P * 40, 3, 181) * 1.1 + t.E * 0.4, 0, 1)) * (0.9 + 0.2 * noise(t.P * 220, 182))[:, None]
    k.finish_args = dict(ground=False, reach=0.16, dirt=0.0)
    return k, dict(oak=lambda t: mk.wood(t, '#3E2412', '#7A4A28', '#B27C48', gray=-0.32, wear=0.5, vary=0.14), dark=lambda t: mk.flat(t, '#21150D', 0.1), iron=lambda t: mk.iron(t, '#46423E', 0.5), brass=brass)


# -------------------------------------------------------------------------------------- món trong tô ăn
def porridge():
    """Cháo trắng trong tô: mặt cháo sánh có hạt gạo nở, hành lá thái, cà rốt hạt lựu. Rộng 0,31 m, đáy ở lòng tô."""
    k = Kit(109)
    k.lathe([(0.128, 0.0), (0.152, 0.03), (0.155, 0.046), (0.148, 0.053), (0.1, 0.057), (0.045, 0.060), (0.0, 0.061)], 24, 'rice', cap=(False, False), shape=lambda a, i: 1 + (0.012 * math.sin(3 * a + i) if i < 5 else 0))
    top = lambda r: 0.0595 - 0.0055 * (r / 0.12) ** 2
    for i in range(17):
        a, r = k.rnd.uniform(0, 6.283), 0.115 * math.sqrt(k.rnd.rand())
        q = k.rnd.uniform(0.0055, 0.009)
        k.lathe([(q * 0.62, 0.0), (q, 0.001), (q * 0.95, 0.0055), (q * 0.55, 0.0045)], 7, 'onion', (math.cos(a) * r, top(r), math.sin(a) * r), rot('x', k.rnd.uniform(-22, 22)) @ rot('z', k.rnd.uniform(-22, 22)), cap=(False, False))
    for i in range(9):
        a, r = k.rnd.uniform(0, 6.283), 0.12 * math.sqrt(k.rnd.rand())
        s = k.rnd.uniform(0.008, 0.012)
        k.box((s, s * 0.8, s), 'carrot', (math.cos(a) * r, top(r) + 0.001, math.sin(a) * r), rot('y', k.rnd.uniform(0, 90)) @ rot('x', k.rnd.uniform(-25, 25)), bevel=0.0012)
    def rice(t):
        P = t.P
        c = hexc('#EADBB6') * (0.93 + 0.12 * fbm(P * 26, 3, 191))[:, None]
        for q, sd in ((0.0, 192), (0.9, 193), (1.9, 194), (2.6, 195)):                  # hạt gạo nở: đốm dài đủ hướng
            u, w = P[:, 0] * math.cos(q) + P[:, 2] * math.sin(q), P[:, 2] * math.cos(q) - P[:, 0] * math.sin(q)
            n = noise(np.stack([u * 95, w * 230, P[:, 1] * 60], 1), sd)
            c = mix(c, hexc('#FFF8E6'), step(0.70, 0.80, n) * 0.85)
            c = c * (1 - 0.1 * step(0.60, 0.69, n) * step(0.72, 0.69, n))[:, None]
        return c
    k.finish_args = dict(ground=False, dirt=0.0, reach=0.05)
    return k, dict(rice=rice, onion=lambda t: mix(hexc('#4E8A35'), hexc('#A9CF7C'), noise(t.P * 160, 196)), carrot=lambda t: mk.flat(t, '#E07A2E', 0.15))


def pate():
    """Pate trong tô: khối pate xay hồng nâu còn vân khuôn hộp, lấm tấm thịt, lá mùi tây đặt trên. Rộng 0,27 m."""
    k = Kit(113)
    k.lathe([(0.120, 0.0), (0.133, 0.014), (0.134, 0.05), (0.127, 0.064), (0.112, 0.071), (0.108, 0.066), (0.05, 0.070), (0.0, 0.071)], 24, 'meat', cap=(False, False),
            shape=lambda a, i: 1 + 0.012 * math.sin(4 * a + i * 1.7) + 0.008 * math.sin(9 * a + i))
    for i in range(3):                                     # lá mùi tây 3 chẽ
        a = math.radians(-50 + i * 50)
        d, s = np.array([math.sin(a), 0, math.cos(a)]), np.array([math.cos(a), 0, -math.sin(a)])
        o = np.array([0.012, 0.074, -0.02])
        P = [[o + d * u * 0.05 + s * w * 0.019 * math.sin(math.pi * min(1, u * 0.86 + 0.1)) * (1 + 0.35 * math.sin(u * 21)) + np.array([0, 0.012 * u - 0.006 * abs(w), 0]) for w in (-1, 0, 1)] for u in np.linspace(0, 1, 6)]
        k.sheet(P, 'leaf', thick=0.0012)
    k.tube([(0.012, 0.073, -0.02), (0.006, 0.073, -0.048)], 0.0018, 5, 'leaf')
    def meat(t):
        n, g = fbm(t.P * 34, 3, 201), noise(t.P * 210, 202)
        c = mix(hexc('#93573F'), hexc('#C98A6B'), np.clip(n * 1.15 - 0.05 + (g - 0.5) * 0.4, 0, 1))
        c = mix(c, hexc('#E9C4A2'), step(0.80, 0.86, noise(t.P * 95, 203)) * 0.6)
        return mix(c, hexc('#5E3526'), step(0.84, 0.9, noise(t.P * 120, 204)) * 0.55)
    k.finish_args = dict(ground=False, dirt=0.0, reach=0.06)
    return k, dict(meat=meat, leaf=lambda t: mix(hexc('#2F6B2A'), hexc('#7DB256'), fbm(t.P * 80, 2, 205)))


# -------------------------------------------------------------------------------------- chốn nhỏ trên đường đi dạo (23/12)
def _square(a):
    """Hệ số bán kính để khối tiện thành hình vuông (cạnh = 2 x bán kính)."""
    q = math.radians(90)
    return 1 / math.cos((a + math.radians(45)) % q - math.radians(45))


def cat_shrine():
    """Miếu mèo đá trong rừng thông: 2 bậc đá, miếu nhỏ mái cong góc phủ rêu, bên trong là tượng mèo đá đeo yếm đỏ. 1,10 x 1,36 x 0,95 m, mặt trước nhìn -Z."""
    k = Kit(211)
    k.box((1.10, 0.13, 0.95), 'stone', (0, 0.045, 0.02), bevel=0.02, grain=0, jit=0.012)
    k.box((0.86, 0.11, 0.74), 'stone', (0, 0.16, 0.05), bevel=0.018, grain=0, jit=0.01)
    y0, y1, w, d = 0.215, 0.80, 0.62, 0.52
    k.box((w, y1 - y0, 0.075), 'stone', (0, (y0 + y1) / 2, 0.05 + d / 2), bevel=0.01, grain=1, jit=0.004)
    for s in (-1, 1):
        k.box((0.075, y1 - y0, d - 0.06), 'stone', (s * (w / 2 - 0.035), (y0 + y1) / 2, 0.055), bevel=0.01, grain=1, jit=0.004)
        k.box((0.10, y1 - y0 + 0.01, 0.10), 'stone', (s * (w / 2 - 0.02), (y0 + y1) / 2, 0.05 - d / 2), bevel=0.014, grain=1, jit=0.004)   # 2 trụ trước
        k.box((0.14, 0.05, 0.14), 'stone', (s * (w / 2 - 0.02), y0 + 0.02, 0.05 - d / 2), bevel=0.012, grain=0)
        k.beam((s * (w / 2 - 0.05), y1 - 0.10, 0.05 - d / 2), (s * (w / 2 - 0.17), y1 - 0.012, 0.05 - d / 2), 0.07, 0.035, 'stone', bevel=0.008)   # góc cửa vát
    k.box((w + 0.10, 0.075, 0.11), 'stone', (0, y1 - 0.005, 0.05 - d / 2), bevel=0.012, grain=0, jit=0.003)
    k.box((w + 0.12, 0.05, d + 0.14), 'stone', (0, y1 + 0.045, 0.05), bevel=0.012, grain=0)
    R = 0.50
    def curl(V):                                       # 4 góc mái cong vểnh lên
        r = np.maximum(np.abs(V[:, 0]) / 1.0, np.abs(V[:, 2] - 0.05) / 0.9)
        c = np.minimum(np.abs(V[:, 0]) / 1.0, np.abs(V[:, 2] - 0.05) / 0.9) / np.maximum(r, 1e-4)
        V = V.copy(); V[:, 1] += 0.085 * np.clip(r / R, 0, 1.1) ** 3 * c ** 3; return V
    k.lathe([(0.30, 0.86), (R * 0.97, 0.862), (R, 0.89), (R * 0.965, 0.915), (0.36, 0.975), (0.24, 1.055), (0.15, 1.15), (0.115, 1.20)], 32, 'roof', T=(0, 0, 0.05), cap=(True, True), scale=(1.0, 0.9), warp=curl,
            shape=lambda a, i: _square(a))
    k.box((0.27, 0.05, 0.22), 'stone', (0, 1.205, 0.05), bevel=0.014)
    k.lathe([(0.055, 1.225), (0.085, 1.25), (0.092, 1.275), (0.07, 1.31), (0.03, 1.345), (0.0, 1.362)], 14, 'stone', T=(0, 0, 0.05), cap=(False, False))
    # tượng mèo ngồi: thân quả lê, đầu tròn, tai, đuôi vòng trước chân
    z, yb = -0.015, 0.215
    k.lathe([(0.118, yb), (0.135, yb + 0.03), (0.135, yb + 0.085), (0.112, yb + 0.15), (0.086, yb + 0.2), (0.07, yb + 0.225)], 18, 'cat', T=(0, 0, z), cap=(False, False), scale=(0.92, 1.0))
    k.lathe([(0.0, -0.088), (0.05, -0.075), (0.086, -0.03), (0.092, 0.005), (0.08, 0.045), (0.045, 0.076), (0.0, 0.086)], 18, 'cat', T=(0, yb + 0.29, z - 0.012), cap=(False, False), scale=(1.08, 0.94))
    for s in (-1, 1):
        k.lathe([(0.036, 0), (0.024, 0.036), (0.004, 0.072)], 4, 'cat', T=(s * 0.056, yb + 0.35, z - 0.006), R=rot('z', -s * 14), cap=(False, True), scale=(1, 0.62), smooth=False)
        k.tube([(s * 0.044, yb + 0.13, z - 0.075), (s * 0.044, yb + 0.06, z - 0.108), (s * 0.044, yb + 0.018, z - 0.122)], [0.034, 0.029, 0.031], 8, 'cat')
        k.lathe([(0.0, -0.022), (0.03, -0.012), (0.034, 0.004), (0.0, 0.02)], 8, 'cat', T=(s * 0.044, yb + 0.018, z - 0.138), cap=(False, False), scale=(1, 1.25))
        k.lathe([(0.0, -0.01), (0.011, 0.0), (0.0, 0.01)], 6, 'ink', T=(s * 0.034, yb + 0.298, z - 0.094), cap=(False, False), scale=(0.9, 0.5))   # mắt
    k.lathe([(0.0, -0.012), (0.026, -0.004), (0.022, 0.012), (0.0, 0.018)], 8, 'cat', T=(0, yb + 0.268, z - 0.09), cap=(False, False), scale=(1.1, 0.7))
    k.lathe([(0.0, -0.006), (0.009, 0.0), (0.0, 0.006)], 5, 'ink', T=(0, yb + 0.277, z - 0.109), cap=(False, False))
    k.tube([(0.105, yb + 0.03, z + 0.06), (0.15, yb + 0.03, z - 0.02), (0.125, yb + 0.028, z - 0.105), (0.06, yb + 0.026, z - 0.145)], [0.03, 0.03, 0.026, 0.018], 8, 'cat')
    # yếm đỏ + chuông đồng
    k.tube([(0.078 * math.cos(a), yb + 0.222 + 0.008 * math.sin(a), z + 0.078 * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 17)], 0.0105, 6, 'cloth', cap=False)
    P = [[(x * (0.055 + 0.02 * v), yb + 0.215 - 0.085 * v + 0.012 * abs(x) ** 2 * v, z - 0.083 - 0.036 * v + 0.016 * x * x) for x in np.linspace(-1, 1, 7)] for v in np.linspace(0, 1, 5)]
    k.sheet(P, 'cloth', thick=0.006)
    k.lathe([(0.0, -0.013), (0.0125, -0.004), (0.0125, 0.004), (0.0, 0.013)], 8, 'brass', T=(0, yb + 0.212, z - 0.098), cap=(False, False))
    # chén nước + mấy viên sỏi khách qua đường đặt
    k.lathe([(0.022, 0.0), (0.045, 0.022), (0.05, 0.036), (0.044, 0.036), (0.03, 0.018), (0.0, 0.014)], 12, 'glaze', T=(0.17, 0.215, -0.24), cap=(True, False))
    for x, q, r in ((-0.2, -0.25, 0.05), (-0.255, -0.21, 0.036), (-0.185, -0.205, 0.03)):
        k.rock((r * 1.5, r, r * 1.3), 'stone', (x, 0.215 + r * 0.42, q), rot('y', x * 900))
    k.finish_args = dict(reach=0.4)
    return k, dict(stone=lambda t: mk.stone(t, '#98948A', '#625F56', '#BFBBAE', moss=0.62, vary=0.06, lichen=0.8), roof=lambda t: mk.stone(t, '#8A877E', '#56544C', '#B2AEA2', moss=0.95, vary=0.02, lichen=0.7),
                   cat=lambda t: mk.stone(t, '#ABA79C', '#7A766C', '#CECABE', moss=0.12, vary=0.0, lichen=0.35), ink=lambda t: mk.flat(t, '#3A3833', 0.05), brass=lambda t: mk.flat(t, '#C99A3E', 0.1),
                   cloth=lambda t: hexc('#B7322F') * (0.8 + 0.3 * fbm(t.P * 40, 3, 211))[:, None], glaze=lambda t: mk.flat(t, '#D8E2DC', 0.06))


def hollow_tree():
    """Gốc cổ thụ rỗng ruột: thân gãy ngọn lởm chởm, cửa hốc hình vòm phía -Z, vách trong tối, rễ bò, nấm quạt bám vỏ. Rộng ~2,2 m, cao ~2,3 m."""
    k = Kit(223)
    H, W, N, M = 1.12, 0.74, 40, 18
    roots = [(0.25, 0.30, 0.9), (1.25, 0.26, 0.7), (2.15, 0.30, 1.0), (3.15, 0.28, 0.8), (3.95, 0.2, 0.75), (5.5, 0.2, 0.75)]
    a0 = -math.pi / 2                                    # giữa cửa hốc nhìn -Z
    top = lambda a: 1.92 + 0.26 * math.sin(a * 2 + 0.7) + 0.13 * math.sin(a * 5 + 2.1) + 0.06 * math.sin(a * 11)
    def radius(a, y):
        flare = 0.55 * math.exp(-y / 0.26) * sum(g * math.exp(-(((a - q + math.pi) % (2 * math.pi) - math.pi) / w) ** 2) for q, w, g in roots)
        return (0.70 - 0.07 * y + 0.05 * math.exp(-y / 0.4)) * (1 + flare) * (1 + 0.035 * math.sin(a * 9 + y * 0.8) + 0.025 * math.sin(a * 4 + 1) + 0.012 * math.sin(a * 17 - y * 2))
    def grid(inner):
        P = np.zeros((M + 1, N + 1, 3))
        for i in range(M + 1):
            v = i / M
            for j in range(N + 1):
                u = j / N
                y = v * 1.92
                half = W * math.sqrt(max(0.0, 1 - (min(y, H) / H) ** 2.4)) if y < H else 0.0
                a = a0 + half + (2 * math.pi - 2 * half) * u
                y = -0.06 + (top(a) + 0.06) * v
                r = radius(a, max(y, 0.0)) * (1.0 if not inner else 0.84) - (0.0 if not inner else 0.03)
                P[i, j] = (math.cos(a) * r, y - (0.05 * v if inner else 0), math.sin(a) * r)
        return P
    out, inn = grid(False), grid(True)
    def shell(P, sign, mat):
        du, dv = np.gradient(P, axis=1), np.gradient(P, axis=0)
        n = norm(np.cross(dv, du)) * 1.0
        c = P * [1, 0, 1]
        n = np.where(((n * c).sum(-1) * sign)[..., None] < 0, -n, n)
        run = np.concatenate([np.zeros((M + 1, 1)), np.cumsum(np.linalg.norm(np.diff(P, axis=1), axis=-1), axis=1)], 1)
        L = np.stack([P[..., 1], run, np.zeros_like(run)], -1)
        F = [[i * (N + 1) + j, i * (N + 1) + j + 1, (i + 1) * (N + 1) + j + 1, (i + 1) * (N + 1) + j] for i in range(M) for j in range(N)]
        k.add(P.reshape(-1, 3), n.reshape(-1, 3), F, mat, L.reshape(-1, 3), None, 0.37 if sign > 0 else 0.61)
    shell(out, 1, 'trunk'); shell(inn, -1, 'inside')
    def strip(A, B, mat):                                 # nối vách ngoài với vách trong
        V, Nn, L, F = [], [], [], []
        for i in range(len(A)):
            t = A[min(i + 1, len(A) - 1)] - A[max(i - 1, 0)]
            n = norm(np.cross(t, B[i] - A[i]))
            V += [A[i], B[i]]; Nn += [n, n]; L += [(i * 0.06, 0.0, 0), (i * 0.06, 0.12, 0)]
            if i:
                F.append([2 * i - 2, 2 * i - 1, 2 * i + 1, 2 * i])
        Nn = np.array(Nn)
        return V, Nn, L, F
    hrow = [i for i in range(M + 1) if i / M * 1.92 <= H + 0.12]
    for j, sx in ((0, -1), (N, 1)):
        V, Nn, L, F = strip(out[hrow, j], inn[hrow, j], 'wood')
        c = np.array([0, 0.5, -0.75])
        if ((c - np.mean(V, 0)) * Nn.mean(0)).sum() < 0:
            Nn = -Nn
        k.add(V, Nn, F, 'wood', L)
    V, Nn, L, F = strip(out[M], inn[M], 'wood')
    if Nn[:, 1].mean() < 0:
        Nn = -Nn
    k.add(V, Nn, F, 'wood', L)
    a = np.linspace(0, 2 * math.pi, 21)[:-1]                # nền trong hốc: mùn + lá mục
    V = [(0, 0.03, 0)] + [(math.cos(q) * 0.62, 0.012, math.sin(q) * 0.62) for q in a] + [(math.cos(q) * 0.92, -0.03, math.sin(q) * 0.92) for q in a if True]
    F = [[0, 1 + i, 1 + (i + 1) % 20] for i in range(20)]
    k.add(V[:21], [(0, 1, 0)] * 21, F, 'soil', [(v[0], v[2], 0) for v in V[:21]])
    for q, w, g in roots:                                  # rễ
        x, z = math.cos(q), math.sin(q)
        b = k.rnd.uniform(-0.14, 0.14)
        k.tube([(x * 0.62, 0.30, z * 0.62), (x * 0.84, 0.15, z * 0.84), (x * 1.02 - z * b, 0.045, z * 1.02 + x * b), (x * 1.2 - z * b * 2, -0.07, z * 1.2 + x * b * 2)], [0.17 * g + 0.03, 0.13 * g + 0.02, 0.085 * g, 0.03], 9, 'bark')
    for q, y, r in ((0.35, 1.25, 0.13), (0.5, 1.02, 0.17), (0.2, 0.82, 0.12), (2.5, 1.45, 0.15), (2.72, 1.22, 0.11), (-0.75, 1.52, 0.1), (-2.3, 1.42, 0.12)):   # nấm quạt
        R0 = radius(q, y) - 0.03
        c = np.array([math.cos(q) * R0, y, math.sin(q) * R0])
        k.lathe([(0.0, -0.03), (r * 0.55, -0.03), (r * 0.96, 0.0), (r, 0.012), (r * 0.8, 0.034), (0.0, 0.05)], 14, 'fungus', T=c, R=rot('x', k.rnd.uniform(-6, 6)), cap=(False, False))
    for q, y0, y1, l in ((1.9, 1.55, 1.95, 0.34), (-0.3, 1.3, 1.62, 0.3)):   # 2 cành gãy còn sót
        x, z, r = math.cos(q), math.sin(q), 0.58
        k.tube([(x * r, y0, z * r), (x * (r + l * 0.6), (y0 + y1) / 2 - 0.02, z * (r + l * 0.6)), (x * (r + l), y1, z * (r + l))], [0.1, 0.07, 0.05], 8, 'bark', capmat='wood')
    def trunk(t):
        q = np.arctan2(t.P[:, 2], t.P[:, 0])
        t.L = np.stack([t.P[:, 1] * 0.55, np.cos(q) * 0.45, np.sin(q) * 0.45], 1)
        return mk.bark(t, '#372C23', '#665443', '#93806B', moss=0.52)
    k.finish_args = dict(reach=0.6, dirt=0.45)
    return k, dict(bark=lambda t: mk.bark(t, '#372C23', '#665443', '#93806B', moss=0.55), trunk=trunk, inside=lambda t: mk.wood(t, '#1D1510', '#3B2A1E', '#5B4431', rings=30, gray=0.1, vary=0.1) * np.clip(0.55 + 0.35 * t.P[:, 1], 0.5, 1.1)[:, None],
                   wood=lambda t: mk.wood(t, '#4A3626', '#80603F', '#B08C62', rings=60, gray=0.25), soil=lambda t: hexc('#3A2B1C') * (0.7 + 0.6 * fbm(t.P * 26, 3, 223))[:, None],
                   fungus=lambda t: mix(hexc('#8A5A33'), hexc('#E7CFA0'), step(0.4, 1.0, np.modf(np.hypot(t.L[:, 0], t.L[:, 1] * 0) * 18)[0] * 0.5 + step(0.2, -0.4, t.N[:, 1]) * 0.8)))


def pergola():
    """Giàn gỗ cho tử đằng leo: 4 cột vuông có đế đá, 2 đà dọc đầu vát, 7 thanh ngang, 8 thanh chống chéo. 2,9 x 2,52 x 3,5 m (lối đi dọc trục Z)."""
    k = Kit(239)
    X, Z, H = 1.12, 1.25, 2.2
    for sx in (-1, 1):
        for sz in (-1, 1):
            k.box((0.13, H, 0.13), 'post', (sx * X, H / 2 + 0.02, sz * Z), rot('y', k.rnd.uniform(-2, 2)), bevel=0.012, grain=1, jit=0.004)
            k.box((0.24, 0.16, 0.24), 'stone', (sx * X, 0.05, sz * Z), rot('y', k.rnd.uniform(-5, 5)), bevel=0.02, jit=0.008)
            for dz in (-1, 1):
                if dz == sz:
                    continue
                k.beam((sx * X, H - 0.42, sz * Z + dz * 0.03), (sx * X, H - 0.02, sz * Z + dz * 0.42), 0.07, 0.07, 'post', up=(1, 0, 0), bevel=0.008)
            k.beam((sx * (X - 0.03), H - 0.38, sz * Z), (sx * (X - 0.4), H + 0.03, sz * Z), 0.07, 0.07, 'post', up=(0, 0, 1), bevel=0.008)
        k.beam((sx * X, H + 0.075, -1.72), (sx * X, H + 0.075, 1.72), 0.09, 0.15, 'beam', bevel=0.01, jit=0.003)
        for sz in (-1, 1):                                    # đầu đà vát
            k.box((0.085, 0.06, 0.14), 'beam', (sx * X, H + 0.12, sz * 1.755), rot('x', sz * -28), bevel=0.008, grain=2)
    for i in range(7):
        z = -1.5 + i * 0.5 + k.rnd.uniform(-0.02, 0.02)
        k.beam((-1.45, H + 0.2, z), (1.45, H + 0.2, z), 0.065, 0.12, 'beam', bevel=0.009, jit=0.004)
        for s in (-1, 1):
            k.box((0.13, 0.05, 0.06), 'beam', (s * 1.475, H + 0.235, z), rot('z', s * 24), bevel=0.008, grain=0)
    for x in (-0.55, 0.0, 0.55):
        k.beam((x, H + 0.285, -1.62), (x, H + 0.285, 1.62), 0.045, 0.05, 'beam', bevel=0.006)
    # 2 gốc tử đằng già quấn lên cột sau
    for sx, sz, ph in ((-1, 1, 0.4), (1, -1, 2.2)):
        path = []
        for i in range(15):
            v = i / 14
            a = ph + v * 2 * math.pi * 1.7
            r = 0.13 + 0.06 * (1 - v)
            path.append((sx * X + math.cos(a) * r, -0.05 + v * (H + 0.32), sz * Z + math.sin(a) * r))
        path += [(sx * (X - 0.35), H + 0.33, sz * (Z - 0.25)), (sx * (X - 0.8), H + 0.34, sz * (Z - 0.7))]
        k.tube(path, [0.062 - 0.036 * i / (len(path) - 1) for i in range(len(path))], 7, 'bark')
    k.finish_args = dict(reach=0.4)
    wd = lambda dark, mid, light, gray: (lambda t: mk.wood(t, dark, mid, light, gray=gray, vary=0.2, moss=0.22))
    return k, dict(post=wd('#4A3A2B', '#7C6248', '#AA8C6A', 0.42), beam=wd('#4F3E2E', '#866A4E', '#B39674', 0.38), stone=lambda t: mk.stone(t, '#98948A', '#625F56', '#BFBBAE', moss=0.6), bark=lambda t: mk.bark(t, '#3D3228', '#75624F', '#9F8B75', moss=0.2))


MODELS = {'Decor_Lanterns': lantern_string, 'Decor_Windmill': windmill, 'Decor_FlowerArch': flower_arch, 'Garden_Bridge': bridge, 'Garden_StoneLantern': stone_lantern, 'Garden_NightLamp': night_lamp, 'Garden_HutLamp': hut_lamp,
          'Garden_Barrel': barrel, 'Garden_WoodPile': wood_pile, 'Garden_Pots': pots, 'Garden_BirdHouse': bird_house, 'Garden_SandCorner': sand_corner,
          'NotebookStump': notebook_stump, 'Toy_Ball': rubber_ball, 'Toy_BubbleMachine': bubble_machine, 'Prop_TreasureChest': treasure_chest, 'Prop_Porridge': porridge, 'Prop_Pate': pate,
          'Walk_CatShrine': cat_shrine, 'Walk_HollowTree': hollow_tree, 'Walk_Pergola': pergola}
import season_build
MODELS.update(season_build.MODELS)      # đồ cảnh theo mùa (G112)



def picture(obs, path):
    """Ảnh xem thử (Cycles, trời sáng + nắng chéo) nhìn từ góc camera vườn."""
    s = bpy.context.scene
    s.render.engine = 'CYCLES'; s.cycles.device = 'CPU'; s.cycles.samples = SPP; s.cycles.use_denoising = False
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
