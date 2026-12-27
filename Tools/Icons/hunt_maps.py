"""
Tranh nền của 10 map trên bản đồ Săn quái (Resources/UI/Maps/map1..map10.jpg): mỗi map một sa bàn 3D dựng bằng code + model của game, máy nhìn chéo từ trên xuống.
Đường mòn trong tranh đi đúng qua 10 nút màn (SPOTS phải khớp HuntMapView.Spots).

    blender -b --python Tools/Icons/hunt_maps.py -- <thư mục ra> <số map 1..10, 0 = lớp mây che map chưa mở> [tỉ lệ 0..1] [mẫu Cycles]
    python3 Tools/Icons/hunt_maps_ink.py <thư mục ra>      (viền mực, giấy, ghi JPG)
"""
import bpy, sys, os, math
import numpy as np
from mathutils import Vector
ARG = sys.argv[sys.argv.index('--') + 1:]
OUT, MAP = ARG[0], int(ARG[1])
SCALE = float(ARG[2]) if len(ARG) > 2 else 1.0
SPP = int(ARG[3]) if len(ARG) > 3 else 64
RES = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Assets/PawAI/Resources/')
PXW, PXH = 1024, 1320
PITCH = math.radians(50)
W = 10.0; H = W * PXH / PXW; D = H / math.sin(PITCH)          # bề ngang, bề cao khung hình, bề sâu mặt đất
SPOTS = np.array([(.15, .10), (.48, .13), (.83, .10), (.85, .36), (.52, .375), (.17, .35), (.14, .60), (.47, .635), (.80, .60), (.55, .86)])
rnd = np.random.RandomState(MAP * 101 + 7)
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene


def G(u, v, z=0.0):
    """(u, v) trên tranh 0..1 -> điểm trên mặt đất."""
    return np.array([u * W, v * D, z])


def rgb(h):
    h = h.lstrip('#'); c = np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)])
    return np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)


def mix(a, b, t):
    t = np.clip(np.asarray(t, float), 0, 1)[..., None]
    return np.asarray(a) * (1 - t) + np.asarray(b) * t


def sm(a, b, x):
    t = np.clip((np.asarray(x, float) - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)


_N = [(np.random.RandomState(k).normal(size=(7, 3)), np.random.RandomState(k + 50).uniform(0, 6.28, 7)) for k in range(12)]


def noise(p, f=1.0, k=0, oct=3):
    """Nhiễu trơn -1..1 (tổng sóng), p = (n, 3)."""
    p = np.asarray(p, float); s = 0; a = 1; t = 0
    for o in range(oct):
        d, ph = _N[(k + o) % 12]
        q = np.sin(p @ d.T * f + ph + 1.7 * np.sin(p[..., [1, 2, 0]] @ d.T * f * .6 + ph[::-1]))
        s = s + a * q.mean(-1) * 1.8; t += a; a *= .5; f *= 2.1
    return s / t


# ---------------------------------------------------------------- đường mòn (cùng công thức Catmull-Rom của HuntMapView.Trail)
def path_pts(n=40):
    out = []
    for i in range(len(SPOTS) - 1):
        a, b, c, d = SPOTS[max(0, i - 1)], SPOTS[i], SPOTS[i + 1], SPOTS[min(len(SPOTS) - 1, i + 2)]
        for k in range(n):
            t = k / n
            out.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t ** 2 + (3 * b - a - 3 * c + d) * t ** 3))
    out.append(SPOTS[-1]); return np.array(out)


PATH = path_pts() * [W, D]


def dpath(x, y):
    """Khoảng cách tới đường mòn, tính theo mắt nhìn (bề sâu nén lại)."""
    q = np.stack([np.ravel(x), np.ravel(y)], 1); best = np.full(len(q), 1e9)
    for i in range(0, len(PATH) - 1):
        a, b = PATH[i], PATH[i + 1]; ab = b - a
        t = np.clip(((q - a) @ ab) / (ab @ ab + 1e-9), 0, 1); best = np.minimum(best, np.hypot(*(q - a - t[:, None] * ab).T))
    return best.reshape(np.shape(x))


def dnode(x, y):
    s = SPOTS * [W, D]
    return np.min([np.hypot(x - a, (y - b) * .85) - (.35 if i == 9 else 0) for i, (a, b) in enumerate(s)], 0)


# ---------------------------------------------------------------- gom lưới
class Acc:
    def __init__(s): s.V, s.F, s.C, s.n = [], [], [], 0

    def add(s, V, F, C):
        V = np.asarray(V, float); C = np.broadcast_to(np.asarray(C, float), (len(V), 3))
        s.V.append(V); s.C.append(C); s.F += [tuple(int(i) + s.n for i in f) for f in F]; s.n += len(V)

    def flush(s, mat, smooth=False):
        if not s.V: return
        me = bpy.data.meshes.new('m'); V = np.concatenate(s.V); C = np.concatenate(s.C)
        me.from_pydata(V.tolist(), [], s.F); c = me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT')
        c.data.foreach_set('color', np.c_[np.clip(C, 0, 1), np.ones(len(C))].astype(np.float32).ravel())
        if smooth: me.polygons.foreach_set('use_smooth', np.ones(len(me.polygons), bool))
        o = bpy.data.objects.new('m', me); me.materials.append(mat); sc.collection.objects.link(o); return o


SOFT, FLAT, GLOW, GEM, WET = Acc(), Acc(), Acc(), Acc(), Acc()


def material(rough=.9, emit=0.0, spec=.2, alpha=1.0, trans=0.0):
    m = bpy.data.materials.new('v'); m.use_nodes = True; n = m.node_tree; b = n.nodes['Principled BSDF']
    a = n.nodes.new('ShaderNodeAttribute'); a.attribute_name = 'Col'; n.links.new(a.outputs[0], b.inputs['Base Color'])
    b.inputs['Roughness'].default_value = rough
    for k in ('Specular IOR Level', 'Specular'):
        if k in b.inputs: b.inputs[k].default_value = spec
    if emit:
        e = 'Emission Color' if 'Emission Color' in b.inputs else 'Emission'
        n.links.new(a.outputs[0], b.inputs[e]); b.inputs['Emission Strength'].default_value = emit
    b.inputs['Alpha'].default_value = alpha
    return m


_ico = {}


def ico(k):
    if k not in _ico:
        import bmesh
        bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=k, radius=1.0)
        bm.verts.ensure_lookup_table(); _ico[k] = (np.array([v.co[:] for v in bm.verts]), [tuple(v.index for v in f.verts) for f in bm.faces]); bm.free()
    return _ico[k]


def blob(acc, at, r, col, col2=None, k=3, amp=.12, f=2.2, seed=0, squash=1.0):
    """Khối tròn sần; col = màu dưới, col2 = màu trên."""
    V, F = ico(k); n = noise(V * 1.0 + seed * 3.1, f, seed % 9)
    P = V * (1 + amp * n)[:, None] * (np.asarray(r) if np.ndim(r) else np.array([r, r, r * squash]))
    c = col if col2 is None else mix(col, col2, sm(-.7, .9, V[:, 2] + .35 * n))
    acc.add(P + at, F, c)


def lathe(acc, at, prof, col, seg=20, wob=0.0, lean=(0, 0), seed=0, star=0.0, spikes=0):
    """Khối tiện: prof = [(bán kính, cao)]; col = 1 màu hoặc danh sách màu từng vòng."""
    prof = np.asarray(prof, float); a = np.arange(seg) / seg * math.tau; V = []; C = []
    for i, (r, z) in enumerate(prof):
        k = 1 + wob * noise(np.stack([np.cos(a) * 2, np.sin(a) * 2, np.full(seg, z * 1.5 + seed)], 1), 1.4, seed % 9)
        if spikes: k = k * (1 + star * np.where(np.arange(seg) % max(1, seg // spikes) == 0, 1, -.5) * (1 if i % 2 == 0 else .3))
        V.append(np.stack([np.cos(a) * r * k + lean[0] * z, np.sin(a) * r * k + lean[1] * z, np.full(seg, z)], 1))
        c = col[i] if np.ndim(col) == 2 else col; C.append(np.tile(c, (seg, 1)))
    n = len(prof); F = []
    for i in range(n - 1):
        for j in range(seg): F.append((i * seg + j, i * seg + (j + 1) % seg, (i + 1) * seg + (j + 1) % seg, (i + 1) * seg + j))
    F.append(tuple(range((n - 1) * seg, n * seg))); acc.add(np.concatenate(V) + at, F, np.concatenate(C))


def leaves(acc, at, r, n, size, col, col2, squash=1.0):
    """Lá nhỏ mọc quanh khối tròn, sáng dần lên ngọn."""
    d = rnd.normal(size=(n, 3)); d /= np.linalg.norm(d, axis=1)[:, None]; d = d[d[:, 2] > -.45]; n = len(d)
    p = d * r * rnd.uniform(.9, 1.1, (n, 1)); p[:, 2] *= squash
    q = d + rnd.normal(size=(n, 3)) * .55; q /= np.linalg.norm(q, axis=1)[:, None]
    t = np.cross(q, rnd.normal(size=(n, 3))); t /= np.linalg.norm(t, axis=1)[:, None]; b = np.cross(q, t)
    s = size * rnd.uniform(.7, 1.35, (n, 1)); V = np.stack([p - t * s, p + b * s * .55, p + t * s, p - b * s * .55], 1).reshape(-1, 3)
    c = mix(col, col2, sm(-.6, .95, d[:, 2]) + rnd.uniform(-.18, .22, n)); c = np.repeat(c * rnd.uniform(.86, 1.14, (n, 1)), 4, 0)
    acc.add(V + at, [(i * 4, i * 4 + 1, i * 4 + 2, i * 4 + 3) for i in range(n)], c)


# ---------------------------------------------------------------- cây, đá, nấm...
WOOD, WOOD2 = rgb('#6B4527'), rgb('#A06A3A')


def tree(x, y, s=1.0, col='#2F6B22', col2='#9CCB45', trunk=1.0, n=7):
    z0 = 0; c, c2 = rgb(col), rgb(col2)
    lathe(SOFT, (x, y, z0), [(.17 * s, 0), (.1 * s, .18 * s), (.08 * s, .55 * s * trunk), (.05 * s, .9 * s * trunk)], [WOOD * .7, WOOD, WOOD2, WOOD2], 10, .2)
    top = .95 * s * trunk
    for i in range(n):
        a = i * 2.4 + rnd.rand(); r = .3 * s * (0 if i == 0 else 1); R = s * (.5 if i == 0 else rnd.uniform(.3, .42))
        p = np.array([x + math.cos(a) * r * 1.35, y + math.sin(a) * r, z0 + top + (.22 * s if i == 0 else rnd.uniform(-.14, .16) * s)])
        blob(SOFT, p, R * .95, c * .8, mix(c, c2, .5), 2, .1, 2, i, .85); leaves(FLAT, p, R, int(330 * R / .45), .085 * (.6 + .4 * s), c, c2, .85)


def bush(x, y, s=.5, col='#2F6B22', col2='#9CCB45'):
    c, c2 = rgb(col), rgb(col2)
    for i in range(3):
        p = np.array([x + (i - 1) * .55 * s, y + rnd.uniform(-.1, .1), .25 * s]); R = s * rnd.uniform(.42, .58)
        blob(SOFT, p, R * .95, c * .8, mix(c, c2, .5), 2, .1, 2, i, .85); leaves(FLAT, p, R, int(200 * R / .3), .07, c, c2, .85)


def pine(x, y, s=1.0, col='#1E4B2C', col2='#5E9A4B', snow=None, tiers=5):
    c, c2 = rgb(col), rgb(col2); lathe(SOFT, (x, y, 0), [(.12 * s, 0), (.08 * s, .5 * s)], [WOOD * .6, WOOD], 9)
    for i in range(tiers):
        k = i / (tiers - 1); r = s * (.62 - .48 * k); z = s * (.28 + 1.35 * k); h = s * (.62 - .16 * k); seg = 26; a = np.arange(seg) / seg * math.tau + rnd.rand() * 6
        rim = np.where(np.arange(seg) % 2 == 0, 1.0, .74) * rnd.uniform(.92, 1.08, seg)
        V = [np.stack([np.cos(a) * r * rim, np.sin(a) * r * rim, z - .1 * s * rim], 1), np.stack([np.cos(a) * r * .5, np.sin(a) * r * .5, np.full(seg, z + h * .42)], 1), np.array([[0, 0, z + h]]), np.array([[0, 0, z + .04]])]
        F = [(j, (j + 1) % seg, seg + (j + 1) % seg, seg + j) for j in range(seg)] + [(seg + j, seg + (j + 1) % seg, 2 * seg) for j in range(seg)] + [((j + 1) % seg, j, 2 * seg + 1) for j in range(seg)]
        lo, hi = mix(c, c2, .15 + .5 * k), mix(c, c2, .45 + .55 * k)
        if snow is not None: C = np.concatenate([np.where((np.arange(seg) % 2 == 0)[:, None], snow * .93, lo), np.tile(snow, (seg + 1, 1)), lo[None] * .5])
        else: C = np.concatenate([np.where((np.arange(seg) % 2 == 0)[:, None], hi, lo), np.tile(mix(lo, hi, .6), (seg, 1)), hi[None], lo[None] * .5])
        FLAT.add(np.concatenate(V) + (x, y, 0), F, C)


def rock(x, y, s=.4, col='#8E8A80', top=None, flat=.75, acc=None, seed=None):
    V, F = ico(2); seed = rnd.randint(99) if seed is None else seed
    P = V * (1 + .3 * noise(V + seed, 1.5, seed % 9))[:, None] * (s, s * rnd.uniform(.75, 1), s * flat)
    a = rnd.rand() * 6; c, q = math.cos(a), math.sin(a); P = P @ np.array([[c, q, 0], [-q, c, 0], [0, 0, 1]]); b = rgb(col) if isinstance(col, str) else col
    T = P[np.array(F)]; N = np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0]); N /= np.linalg.norm(N, axis=1)[:, None] + 1e-9
    C = b * (.82 + .25 * N[:, 2:3] + rnd.uniform(-.06, .06, (len(F), 1)))
    if top is not None: C = mix(C, top, sm(.35, .75, N[:, 2] + rnd.uniform(-.12, .12, len(F))))
    (acc or FLAT).add(T.reshape(-1, 3) + (x, y, s * flat * .45), [(i * 3, i * 3 + 1, i * 3 + 2) for i in range(len(F))], np.repeat(C, 3, 0))


def mushroom(x, y, s=.6, cap='#D8402F', cap2='#F27A4E', spot='#FFF3DE', stem='#F3E4C6', glow=False, lean=None):
    l = (rnd.uniform(-.12, .12), rnd.uniform(-.08, .08)) if lean is None else lean; acc = GLOW if glow else SOFT; st = rgb(stem); a, b = rgb(cap), rgb(cap2)
    lathe(SOFT, (x, y, 0), [(.2 * s, 0), (.15 * s, .15 * s), (.11 * s, .5 * s), (.13 * s, .8 * s)], [st * .75, st, st, st * .8], 14, .08, l)
    pr = [(.12, .78), (.52, .7), (.6, .74), (.58, .86), (.47, 1.04), (.28, 1.17), (.1, 1.22), (.01, 1.225)]
    lathe(acc, (x, y, 0), [(r * s, z * s) for r, z in pr], [st * .7, st * .65, a * .85, a, mix(a, b, .35), mix(a, b, .7), b, b], 26, .03, l)
    for i in range(9):
        t = i * 2.4; q = [.14, .33, .47][i % 3]; zz = np.interp(q, [0, .28, .47, .6], [1.225, 1.17, 1.04, .8]); r = s * rnd.uniform(.05, .085)
        blob(acc, (x + (math.cos(t) * q) * s + l[0] * zz * s, y + math.sin(t) * q * s + l[1] * zz * s, zz * s), (r, r, r * .45), rgb(spot), k=2, amp=0)


def crystal(x, y, s=.6, col='#8A5CF0', col2='#D9C2FF', n=6, acc=None):
    a, b = rgb(col), rgb(col2)
    for i in range(n):
        t = i * 2.39 + rnd.rand(); q = 0 if i == 0 else rnd.uniform(.16, .36) * s; h = s * (1.45 if i == 0 else rnd.uniform(.55, 1.05)); r = s * (.17 if i == 0 else rnd.uniform(.08, .14)); l = (math.cos(t) * .38 * (i > 0), math.sin(t) * .3 * (i > 0))
        g = np.arange(6) / 6 * math.tau + rnd.rand(); V = []; C = []
        for rr, z, m in ((r * .8, -.05, 0), (r, h * .3, .3), (r * .95, h * .78, .6)):
            V.append(np.stack([np.cos(g) * rr + l[0] * z, np.sin(g) * rr + l[1] * z, np.full(6, z)], 1)); C.append(np.tile(mix(a, b, m), (6, 1)))
        V.append([[l[0] * h, l[1] * h, h]]); C.append(b[None] * 1.0); V = np.concatenate(V) + (x + math.cos(t) * q, y + math.sin(t) * q, 0); C = np.concatenate(C)
        F = [(k * 6 + j, k * 6 + (j + 1) % 6, k * 6 + 6 + (j + 1) % 6, k * 6 + 6 + j) for k in range(2) for j in range(6)] + [(12 + j, 12 + (j + 1) % 6, 18) for j in range(6)]
        VV = []; CC = []; FF = []
        for f in F:
            k = rnd.uniform(.72, 1.2); FF.append(tuple(range(len(VV), len(VV) + len(f)))); VV += [V[j] for j in f]; CC += [C[j] * k for j in f]
        (acc or GEM).add(VV, FF, CC)


def cloud(x, y, z, s=.6, col='#DCE8F6', col2='#FFFFFF', n=7, acc=None, flat=.62):
    for i in range(n):
        t = (i / max(1, n - 1) - .5) * 2; r = s * (.55 - .28 * abs(t)) * rnd.uniform(.85, 1.15)
        blob(acc or SOFT, (x + t * s * 1.15, y + rnd.uniform(-.25, .25) * s, z + r * flat * .7), r, rgb(col), rgb(col2), 3, .07, 2.4, i + rnd.randint(50), flat + .15)


def tufts(n, col, col2, h=.2, clear=.42, where=None, wide=.03, blades=6):
    """Cỏ: từng khóm vài lá nhọn."""
    p = rnd.uniform([-.03 * W, -.05 * D], [1.03 * W, 1.05 * D], (n, 2)); keep = dpath(p[:, 0], p[:, 1]) > clear
    if where is not None: keep &= where(p[:, 0], p[:, 1])
    p = p[keep]; a, b = rgb(col), rgb(col2); V = []; C = []
    for x, y in p:
        hh = h * rnd.uniform(.6, 1.3); k = rnd.uniform(.85, 1.15); t = rnd.rand()
        for i in range(blades):
            g = rnd.uniform(0, 6.28); d = np.array([math.cos(g), math.sin(g)]); o = np.array([x, y]) + d * .03; w = np.array([-d[1], d[0]]) * wide
            V += [[*(o - w), 0], [*(o + w), 0], [*(o + d * hh * .45), hh * rnd.uniform(.7, 1.1)]]; q = mix(a, b, t); C += [a * .75 * k, a * .75 * k, q * k]
    if V: FLAT.add(V, [(i * 3, i * 3 + 1, i * 3 + 2) for i in range(len(V) // 3)], C)


def flowers(n, cols, clear=.5, r=.055, where=None, z=.12):
    p = rnd.uniform([0, 0], [W, D], (n, 2)); keep = dpath(p[:, 0], p[:, 1]) > clear
    if where is not None: keep &= where(p[:, 0], p[:, 1])
    for x, y in p[keep]:
        c = rgb(cols[rnd.randint(len(cols))]); m = rnd.randint(2, 5)
        for _ in range(m):
            q = np.array([x + rnd.uniform(-.16, .16), y + rnd.uniform(-.16, .16), z * rnd.uniform(.7, 1.3)])
            for k in range(5):
                a = k / 5 * math.tau; blob(SOFT, q + (math.cos(a) * r, math.sin(a) * r, 0), (r * .72, r * .72, r * .3), c, k=1, amp=0)
            blob(SOFT, q + (0, 0, r * .25), r * .5, rgb('#F7C531'), k=1, amp=0)


def disc(acc, x, y, r, col, z=.03, seg=22, cut=0, sq=1.0):
    a = np.linspace(cut, math.tau - cut, seg); V = np.concatenate([[[x, y, z]], np.stack([x + np.cos(a) * r, y + np.sin(a) * r * sq, np.full(seg, z)], 1)])
    c = rgb(col) if isinstance(col, str) else col
    acc.add(V, [(0, i + 1, i + 2) for i in range(seg - 1)] + ([(0, seg, 1)] if not cut else []), np.concatenate([[c * 1.1], np.tile(c * .92, (seg, 1))]))


def box(acc, at, size, col, yaw=0.0, tilt=0.0):
    x, y, z = np.array(size) / 2; V = np.array([[i * x, j * y, k * z] for i in (-1, 1) for j in (-1, 1) for k in (-1, 1)]); c, s = math.cos(tilt), math.sin(tilt); V = V @ np.array([[c, 0, s], [0, 1, 0], [-s, 0, c]]).T
    c, s = math.cos(yaw), math.sin(yaw); V = V @ np.array([[c, -s, 0], [s, c, 0], [0, 0, 1]]).T; F = [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]
    b = rgb(col) if isinstance(col, str) else col
    acc.add([V[j] for f in F for j in f] + np.asarray(at), [tuple(range(i * 4, i * 4 + 4)) for i in range(6)], np.repeat(b * rnd.uniform(.85, 1.12, (6, 1)), 4, 0))


def model(path, u, v, h, yaw=0, tint=None, z=0.0, sat=1.1, val=1.15, glow=0.0):
    """Model thật của game (FBX + ảnh màu)."""
    old = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=RES + path + '.fbx')
    for o in [o for o in bpy.data.objects if o not in old and (o.type in ('LIGHT', 'CAMERA') or ('LOD' in o.name and 'LOD0' not in o.name))]: bpy.data.objects.remove(o)
    new = [o for o in bpy.data.objects if o not in old]; ms = [o for o in new if o.type == 'MESH']; bpy.context.view_layer.update()
    t = os.path.join(RES, 'ModelTextures', os.path.basename(path) + '_Albedo.jpg')
    if os.path.exists(t):
        m = bpy.data.materials.new('x'); m.use_nodes = True; n = m.node_tree; b = n.nodes['Principled BSDF']; b.inputs['Roughness'].default_value = .75
        i = n.nodes.new('ShaderNodeTexImage'); i.image = bpy.data.images.load(t); s = n.nodes.new('ShaderNodeHueSaturation'); s.inputs['Saturation'].default_value = sat; s.inputs['Value'].default_value = val
        k = n.nodes.new('ShaderNodeMixRGB'); k.blend_type = 'MULTIPLY'; k.inputs[0].default_value = 1; k.inputs[2].default_value = (*(rgb(tint) if tint else (1, 1, 1)), 1)
        n.links.new(i.outputs[0], s.inputs['Color']); n.links.new(s.outputs[0], k.inputs[1]); n.links.new(k.outputs[0], b.inputs['Base Color'])
        if glow: n.links.new(k.outputs[0], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = glow
        for o in ms: o.data.materials.clear(); o.data.materials.append(m)
    for o in ms:
        for p in o.data.polygons: p.use_smooth = True
    c = [o.matrix_world @ Vector(q) for o in ms for q in o.bound_box]; lo = [min(q[k] for q in c) for k in range(3)]; hi = [max(q[k] for q in c) for k in range(3)]
    e = bpy.data.objects.new('e', None); sc.collection.objects.link(e); e.location = ((lo[0] + hi[0]) / 2, (lo[1] + hi[1]) / 2, lo[2]); bpy.context.view_layer.update()
    for o in new:
        if o.parent is None: o.parent = e; o.matrix_parent_inverse = e.matrix_world.inverted()
    k = h / (hi[2] - lo[2]); e.scale = (k, k, k); e.rotation_euler = (0, 0, math.radians(yaw)); e.location = G(u, v, z)
    return e


def scatter(n, clear, near, where=None, seed=0, node=.95, h=0.0, r=.0):
    """n chỗ đặt đồ: cách đường `clear`, cách nhau `near`. h, r = cao, rộng của vật: ngọn chiếu lên tranh cũng không được đè đường, nút màn, chỗ đã giữ."""
    q = np.random.RandomState(MAP * 31 + seed); out = []; up = [k * .84 * h for k in (.35, .7, 1.0)] if h else []
    for _ in range(n * 60):
        if len(out) >= n: break
        x, y = q.uniform(-.02 * W, 1.02 * W), q.uniform(-.06 * D, 1.04 * D)
        if any(dpath(np.array([x]), np.array([y + k]))[0] < .3 + r or dnode(x, y + k) < .72 + r or any(math.hypot(x - a, y + k - b) < c * .8 for a, b, c in KEEP) for k in up): continue
        if dpath(np.array([x]), np.array([y]))[0] < clear or dnode(x, y) < node or any(math.hypot(x - a, y - b) < near for a, b in out) or any(math.hypot(x - a, y - b) < c for a, b, c in KEEP): continue
        if where is not None and not where(x, y): continue
        out.append((x, y))
    return out


KEEP = []


def keep(u, v, r): KEEP.append((u * W, v * D, r))


# ---------------------------------------------------------------- mặt đất
def ground(paint, height=None, nx=420, ny=620, rough=.95, extra=None):
    """paint(x, y, d, p) -> màu; height(x, y, d, p) -> cao. d = cách đường mòn, p = điểm 3D để lấy nhiễu."""
    x = np.linspace(-.12 * W, 1.12 * W, nx); y = np.linspace(-.12 * D, 1.3 * D, ny); X, Y = np.meshgrid(x, y); X, Y = X.ravel(), Y.ravel()
    p = np.stack([X, Y, np.zeros_like(X)], 1); d = dpath(X, Y); C = paint(X, Y, d, p); Z = height(X, Y, d, p) if height else np.zeros_like(X)
    F = [(j * nx + i, j * nx + i + 1, (j + 1) * nx + i + 1, (j + 1) * nx + i) for j in range(ny - 1) for i in range(nx - 1)]
    a = Acc(); a.add(np.stack([X, Y, Z], 1), F, C); a.flush(material(rough), True)


def trail(C, d, p, col, edge, w=.3, rag=.09):
    """Tô đường mòn: lòng đường màu col, viền sậm màu edge."""
    q = d + rag * noise(p, 2.6, 3) + rag * .5 * noise(p, 7, 5)
    grain = 1 + .1 * noise(p, 5, 7)[:, None] + .07 * noise(p, 14, 2)[:, None]
    C = mix(C, rgb(edge), sm(w + .16, w + .02, q) * .85)
    return np.where((q < w + .05)[:, None], mix(C, rgb(col) * grain, sm(w + .05, w - .03, q)), C)


def meadow(a, b, c, f=.55):
    def paint(p, extra=0):
        n = noise(p, f, 1) + .5 * noise(p, f * 3.2, 4); C = mix(rgb(a), rgb(b), .5 + .55 * n); C = mix(C, rgb(c), sm(.35, .9, noise(p, f * 1.7, 6)) * .7)
        return C * (1 + .06 * noise(p, 9, 2)[:, None])
    return paint


def ell(x, y, u, v, a, b, p=None, rag=.12):
    """Khoảng cách có dấu gần đúng tới hồ bầu dục tâm (u, v), bán kính a, b (m): âm = bên trong."""
    k = np.hypot((x - u * W) / a, (y - v * D) / b); d = (k - 1) * min(a, b)
    return d if p is None else d + rag * noise(p, 1.6, 8)


LIGHT = dict(sun='#FFE9C4', power=3.6, az=-38, el=50, sky='#BFD9F2', amb=.75, soft=.12)
exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'hunt_maps_scenes.py'), encoding='utf8').read())
globals()['map%d' % MAP]()

SOFT.flush(material(.85), True); FLAT.flush(material(.85)); GLOW.flush(material(.6, GLOWK), True); GEM.flush(material(.12, GEMK, .6)); WET.flush(material(.12, 0, .55), True)

# ---------------------------------------------------------------- nắng, máy, ghi ảnh
def sun(az, el, e, col, soft):
    l = bpy.data.lights.new('l', 'SUN'); l.energy = e; l.angle = soft; l.color = rgb(col); o = bpy.data.objects.new('l', l); sc.collection.objects.link(o)
    a, b = math.radians(az), math.radians(el); o.rotation_euler = Vector((math.sin(a) * math.cos(b), math.cos(a) * math.cos(b), math.sin(b))).to_track_quat('Z', 'Y').to_euler()


sun(LIGHT['az'], LIGHT['el'], LIGHT['power'], LIGHT['sun'], LIGHT['soft'])
w = bpy.data.worlds.new('w'); w.use_nodes = True; sc.world = w; w.node_tree.nodes['Background'].inputs[0].default_value = (*rgb(LIGHT['sky']), 1); w.node_tree.nodes['Background'].inputs[1].default_value = LIGHT['amb']
cam = bpy.data.cameras.new('c'); cam.type = 'ORTHO'; cam.sensor_fit = 'HORIZONTAL'; cam.ortho_scale = W; cam.clip_end = 80; co = bpy.data.objects.new('c', cam); sc.collection.objects.link(co)
f = Vector((0, math.cos(PITCH), -math.sin(PITCH))); co.location = Vector(G(.5, .5)) - f * 30; co.rotation_euler = (-f).to_track_quat('Z', 'Y').to_euler(); sc.camera = co
sc.render.engine = 'CYCLES'; sc.cycles.samples = SPP; sc.cycles.use_denoising = False; sc.cycles.max_bounces = 4; sc.cycles.sample_clamp_indirect = 3; sc.view_settings.view_transform = 'Standard'
sc.view_layers[0].use_pass_mist = True; w.mist_settings.start = 20; w.mist_settings.depth = 20; w.mist_settings.falloff = 'LINEAR'
sc.render.resolution_x, sc.render.resolution_y = int(PXW * SCALE), int(PXH * SCALE); sc.render.threads_mode = 'FIXED'; sc.render.threads = int(os.environ.get('THREADS', '4'))
sc.use_nodes = True; t = sc.node_tree; rl = [q for q in t.nodes if q.type == 'R_LAYERS'][0]
fo = t.nodes.new('CompositorNodeOutputFile'); fo.base_path = OUT; fo.format.file_format = 'PNG'; fo.format.color_mode = 'BW'; fo.format.color_depth = '16'; fo.format.color_management = 'OVERRIDE'; fo.format.view_settings.view_transform = 'Raw'; fo.file_slots[0].path = 'depth%d_' % MAP
t.links.new(rl.outputs['Mist'], fo.inputs[0])
sc.render.filepath = os.path.join(OUT, 'raw%d.png' % MAP); bpy.ops.render.render(write_still=True)
