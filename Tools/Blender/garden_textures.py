"""Ảnh vân cho vườn (22/12): dựng cỏ, đất, sỏi, đá, lá, hoa bằng hình khối thật trong Blender rồi chụp thẳng từ trên xuống bằng Cycles.
Ảnh nền lặp liền (mỗi vật sát mép được chép sang mép đối diện), alpha = độ cao để shader trộn mép tự nhiên (sỏi nhô lên trước, cỏ trùm mép lối đi).
Không dùng ảnh ngoài nên không vướng bản quyền.

  blender -b --factory-startup -P Tools/Blender/garden_textures.py -- <thư mục ra> [grass] [dirt] [pebble] [rock] [surface] [caustics] [sand] [--size 1024] [--samples 48]
"""
import bpy, sys, math, os, time
import numpy as np

ARGV = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []


def opt(name, default):
    return type(default)(ARGV[ARGV.index(name) + 1]) if name in ARGV else default


SIZE = opt('--size', 1024)
SAMPLES = opt('--samples', 48)


def lin(hexs):
    """#RRGGBB (sRGB) -> tuyến tính."""
    h = hexs.lstrip('#')
    c = np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)])
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


def srgb(a):
    a = np.clip(a, 0, 1)
    return np.where(a <= 0.0031308, a * 12.92, 1.055 * np.power(a, 1 / 2.4) - 0.055)


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    s = bpy.context.scene
    s.render.engine = 'CYCLES'
    s.cycles.device = 'CPU'
    s.cycles.samples = SAMPLES
    s.cycles.use_denoising = False
    s.cycles.max_bounces = 3
    s.cycles.diffuse_bounces = 3
    s.cycles.transparent_max_bounces = 16
    s.render.threads_mode = 'AUTO'
    s.render.resolution_percentage = 100
    s.view_settings.view_transform = 'Raw'
    s.world = bpy.data.worlds.new('w')
    s.world.use_nodes = True
    s.world.node_tree.nodes['Background'].inputs[0].default_value = (1, 1, 1, 1)
    return s


def vcol_material(name, rough=0.9, translucent=0.0):
    """Vật liệu khuếch tán lấy màu từ thuộc tính đỉnh "Col"."""
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    out = nt.nodes.new('ShaderNodeOutputMaterial')
    a = nt.nodes.new('ShaderNodeAttribute')
    a.attribute_name = 'Col'
    d = nt.nodes.new('ShaderNodeBsdfDiffuse')
    d.inputs['Roughness'].default_value = rough
    nt.links.new(a.outputs['Color'], d.inputs['Color'])
    if translucent > 0:
        t = nt.nodes.new('ShaderNodeBsdfTranslucent')
        mix = nt.nodes.new('ShaderNodeMixShader')
        mix.inputs[0].default_value = translucent
        nt.links.new(a.outputs['Color'], t.inputs['Color'])
        nt.links.new(d.outputs[0], mix.inputs[1])
        nt.links.new(t.outputs[0], mix.inputs[2])
        nt.links.new(mix.outputs[0], out.inputs[0])
    else:
        nt.links.new(d.outputs[0], out.inputs[0])
    return m


def mesh_object(name, verts, faces, cols, mat, smooth=False):
    """verts (n,3), faces (m,3|4) , cols (n,3) tuyến tính."""
    me = bpy.data.meshes.new(name)
    n, k = len(faces), faces.shape[1]
    me.vertices.add(len(verts))
    me.vertices.foreach_set('co', np.asarray(verts, np.float32).ravel())
    me.loops.add(n * k)
    me.loops.foreach_set('vertex_index', np.asarray(faces, np.int32).ravel())
    me.polygons.add(n)
    me.polygons.foreach_set('loop_start', np.arange(0, n * k, k, dtype=np.int32))
    me.polygons.foreach_set('loop_total', np.full(n, k, np.int32))
    me.polygons.foreach_set('use_smooth', np.full(n, smooth))
    me.update(calc_edges=True)
    at = me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT')
    c4 = np.ones((len(verts), 4), np.float32)
    c4[:, :3] = cols
    at.data.foreach_set('color', c4.ravel())
    ob = bpy.data.objects.new(name, me)
    me.materials.append(mat)
    bpy.context.scene.collection.objects.link(ob)
    return ob


def tile_copies(objs, L):
    """8 bản chép dùng chung lưới quanh ô gốc -> ảnh lặp liền."""
    for ob in list(objs):
        for i in (-1, 0, 1):
            for j in (-1, 0, 1):
                if i == 0 and j == 0:
                    continue
                c = ob.copy()
                c.location = (ob.location.x + i * L, ob.location.y + j * L, ob.location.z)
                bpy.context.scene.collection.objects.link(c)


def render_top(L, size, zmax=2.0):
    """Chụp thẳng đứng ô L × L mét; trả (rgb tuyến tính, độ cao m), hàng 0 = dưới (y nhỏ)."""
    s = bpy.context.scene
    cam = bpy.data.objects.new('Cam', bpy.data.cameras.new('Cam'))
    s.collection.objects.link(cam)
    cam.data.type = 'ORTHO'
    cam.data.ortho_scale = L
    cam.location = (0, 0, zmax)
    cam.data.clip_end = zmax + 5
    s.camera = cam
    s.render.resolution_x = s.render.resolution_y = size
    vl = s.view_layers[0]
    vl.use_pass_z = True
    s.use_nodes = True
    nt = s.node_tree
    nt.nodes.clear()
    rl = nt.nodes.new('CompositorNodeRLayers')
    out = nt.nodes.new('CompositorNodeOutputFile')
    tmp = os.path.join(bpy.app.tempdir, 'gt')
    out.base_path = tmp
    out.format.file_format = 'OPEN_EXR'
    out.format.color_depth = '32'
    out.file_slots[0].path = 'rgb'
    out.file_slots.new('z')
    nt.links.new(rl.outputs['Image'], out.inputs[0])
    nt.links.new(rl.outputs['Depth'], out.inputs[1])
    bpy.ops.render.render(write_still=False)

    def load(n):
        im = bpy.data.images.load(os.path.join(tmp, n + '0001.exr'))
        im.colorspace_settings.name = 'Non-Color'
        a = np.empty(size * size * 4, np.float32)
        im.pixels.foreach_get(a)
        return a.reshape(size, size, 4)
    return load('rgb')[..., :3], zmax - load('z')[..., 0]


def save(path, rgb, alpha=None):
    h, w = rgb.shape[:2]
    a = np.ones((h, w, 4), np.float32)
    a[..., :3] = srgb(rgb)
    if alpha is not None:
        a[..., 3] = np.clip(alpha, 0, 1)
    im = bpy.data.images.new('o', w, h, alpha=True, float_buffer=False)
    im.alpha_mode = 'CHANNEL_PACKED'
    im.colorspace_settings.name = 'Non-Color'
    im.pixels.foreach_set(a.ravel())
    im.filepath_raw = path
    im.file_format = 'PNG'
    im.save()
    print('GHI', path, w, h, 'trung bình', [round(float(x), 4) for x in rgb.mean((0, 1))], flush=True)


# ---------------------------------------------------------------------------------- khối nhỏ

def blades(rng, n, L, len0, len1, wid, tilt0, tilt1, cols, dry=0.05, droop=0.8, seg=4):
    """n lá cỏ cong ngả nhiều hướng; trả verts, faces, cols."""
    root = np.c_[rng.uniform(-L / 2, L / 2, (n, 2)), np.zeros(n)]
    ang = rng.uniform(0, 2 * np.pi, n)
    ln = rng.uniform(len0, len1, n)
    tilt = np.radians(rng.uniform(tilt0, tilt1, n))
    w = wid * rng.uniform(0.7, 1.3, n)
    d = np.c_[np.cos(ang), np.sin(ang)]
    s = np.c_[-np.sin(ang), np.cos(ang)]
    bend = rng.uniform(-0.35, 0.35, n)
    V, C = [], []
    base = cols[rng.integers(0, len(cols), n)] * rng.uniform(0.75, 1.25, (n, 1))
    isdry = rng.random(n) < dry
    base[isdry] = lin('#A79C55') * rng.uniform(0.7, 1.2, (isdry.sum(), 1))
    x = np.zeros(n)
    z = np.zeros(n)
    lat = np.zeros(n)
    for k in range(seg + 1):
        t = k / seg
        half = w * 0.5 * (1 - t ** 1.6) * (0.55 + 0.9 * t * (1 - t) * 2 if k else 0.6)
        if k == seg:
            half = w * 0.02
        c = root + np.c_[d * x[:, None] + s * lat[:, None], z]
        for sg in (-1, 1):
            V.append(c + np.c_[s * (half * sg)[:, None], np.full(n, 0.0)])
            C.append(base * (0.45 + 0.6 * t))
        a = tilt + droop * t
        step = ln / seg
        x = x + np.sin(a) * step
        z = np.maximum(z + np.cos(a) * step, 0.004)
        lat = lat + bend * step * t
    V = np.stack(V, 1).reshape(-1, 3)
    C = np.stack(C, 1).reshape(-1, 3)
    m = 2 * (seg + 1)
    off = np.arange(n)[:, None] * m
    F = np.concatenate([off + np.array([[2 * k, 2 * k + 1, 2 * k + 3, 2 * k + 2]]) for k in range(seg)], 0)
    return V, F, C


def ground_plane(L, col, z=0.0, n=2, noise=None):
    g = np.linspace(-L / 2, L / 2, n)
    X, Y = np.meshgrid(g, g)
    Z = np.full_like(X, z) if noise is None else noise(X, Y) + z
    V = np.c_[X.ravel(), Y.ravel(), Z.ravel()]
    i = np.arange(n * n).reshape(n, n)
    F = np.c_[i[:-1, :-1].ravel(), i[:-1, 1:].ravel(), i[1:, 1:].ravel(), i[1:, :-1].ravel()]
    C = np.broadcast_to(np.asarray(col), (len(V), 3)) if np.ndim(col) == 1 else col
    return V, F, C


def fnoise(rng, n, f0, f1, beta=1.0):
    """Nhiễu lặp liền n × n: phổ ngẫu nhiên trong dải [f0, f1] chu kỳ mỗi ô, biên độ 1/f^beta; trả về chuẩn hóa (trung bình 0, lệch 1)."""
    k = np.fft.fftfreq(n) * n
    kx, ky = np.meshgrid(k, k)
    f = np.sqrt(kx * kx + ky * ky)
    amp = np.where((f >= f0) & (f <= f1), 1 / np.maximum(f, 1e-6) ** beta, 0)
    z = np.fft.ifft2(np.fft.fft2(rng.normal(0, 1, (n, n))) * amp).real
    return ((z - z.mean()) / z.std()).astype(np.float32)


def anoise(rng, n, f0, f1, beta=1.0, sx=1.0, sy=1.0):
    """Như fnoise nhưng kéo dài: sx > 1 = thớ dài theo y (rãnh dọc), sy > 1 = thớ dài theo x."""
    k = np.fft.fftfreq(n) * n
    kx, ky = np.meshgrid(k, k)
    f = np.sqrt((kx * sy) ** 2 + (ky * sx) ** 2)
    amp = np.where((f >= f0) & (f <= f1), 1 / np.maximum(f, 1e-6) ** beta, 0)
    z = np.fft.ifft2(np.fft.fft2(rng.normal(0, 1, (n, n))) * amp).real
    return ((z - z.mean()) / z.std()).astype(np.float32)


def at(field, L, x, y):
    """Đọc trường lặp liền tại điểm (m)."""
    n = field.shape[0]
    return field[np.floor((np.asarray(y) / L + 0.5) * n).astype(int) % n, np.floor((np.asarray(x) / L + 0.5) * n).astype(int) % n]


def cells(rng, n, k, warp=None, stretch=1.0):
    """Voronoi lặp liền k × k ô trên lưới n × n: (số ô, F1, F2, dx, dy) theo đơn vị ô."""
    px, py = rng.uniform(0.08, 0.92, (k, k)), rng.uniform(0.08, 0.92, (k, k))
    g = (np.arange(n) + 0.5) / n * k
    X, Y = np.meshgrid(g, g)
    if warp is not None:
        X, Y = X + warp[0], Y + warp[1]
    ix, iy = np.floor(X).astype(int), np.floor(Y).astype(int)
    f1, f2 = np.full((n, n), 9.0, np.float32), np.full((n, n), 9.0, np.float32)
    idx, dx, dy = np.zeros((n, n), int), np.zeros((n, n), np.float32), np.zeros((n, n), np.float32)
    for j in range(-2, 3):
        for i in range(-2, 3):
            cx, cy = (ix + i) % k, (iy + j) % k
            ex, ey = X - (ix + i + px[cy, cx]), Y - (iy + j + py[cy, cx])
            d = np.sqrt(ex * ex + (ey * stretch) ** 2)
            near = d < f1
            f2 = np.where(near, f1, np.minimum(f2, d))
            f1 = np.where(near, d, f1)
            idx, dx, dy = np.where(near, cy * k + cx, idx), np.where(near, ex, dx), np.where(near, ey, dy)
    return idx, f1, f2, dx, dy


def joined(parts):
    V, F, C, o = [], [], [], 0
    for v, f, c in parts:
        V.append(v)
        F.append(f + o)
        C.append(c)
        o += len(v)
    return np.concatenate(V), np.concatenate(F), np.concatenate(C)


# ---------------------------------------------------------------------------------- cỏ

def grass(out):
    L = 2.4
    reset()
    rng = np.random.default_rng(11)
    mat = vcol_material('g', translucent=0.25)
    greens = np.array([lin(h) for h in ('#4C7A2A', '#5E8E33', '#6F9F3C', '#82AE48', '#56862F', '#3F6C26')])
    objs = []
    v, f, c = ground_plane(L, lin('#3B3A1E'))
    objs.append(mesh_object('base', v, f, c, mat))
    # 3 lớp: thảm dày sát đất, lớp giữa, ít lá dài phía trên
    parts = [blades(rng, 52000, L, 0.035, 0.07, 0.0065, 30, 75, greens * 0.8, dry=0.07),
             blades(rng, 26000, L, 0.055, 0.10, 0.0075, 15, 60, greens, dry=0.04),
             blades(rng, 7000, L, 0.08, 0.13, 0.008, 10, 50, greens * 1.1, dry=0.05)]
    v, f, c = joined(parts)
    objs.append(mesh_object('blades', v, f, c, mat))
    # cỏ ba lá: khóm nhỏ rải đều, màu sát màu cỏ (đậm quá thì nhìn ra ô lặp)
    objs.append(clover(rng, L, mat, 60, lin('#547E30')))
    tile_copies(objs, L)
    rgb, z = render_top(L, SIZE)
    pack(out, 'Ground_Grass', rgb, z / 0.10, 0.17)


def clover(rng, L, mat, clumps, col0, zmin=0.035, zmax=0.06, spread=0.05):
    V, F, C, o = [], [], [], 0
    for _ in range(clumps):
        ctr = rng.uniform(-L / 2, L / 2, 2)
        for _ in range(rng.integers(3, 9)):
            p = ctr + rng.normal(0, spread, 2)
            r, z, rot = rng.uniform(0.008, 0.013), rng.uniform(zmin, zmax), rng.uniform(0, 6.28)
            col = col0 * rng.uniform(0.75, 1.2)
            for l in range(3):
                a = rot + l * 2.0944
                cx, cy = p + np.array([math.cos(a), math.sin(a)]) * r * 0.95
                V += [[cx, cy, z + 0.002]] + [[cx + math.cos(t) * r * 0.95, cy + math.sin(t) * r * 0.95, z - 0.003 + 0.003 * math.cos(t - a)] for t in np.linspace(0, 2 * math.pi, 9)[:-1]]
                C += [col * 1.3] + [col] * 8
                F += [[o, o + 1 + k, o + 1 + (k + 1) % 8] for k in range(8)]
                o += 9
    return mesh_object('clover', np.array(V), np.array(F), np.array(C), mat)


def pack(out, name, rgb, height, green):
    """Ghi ảnh màu thật, kéo độ sáng cho kênh lục trung bình = `green` (tuyến tính). Alpha = độ cao 0..1.
    In ra màu trung bình: chép vào GroundTex.Mean* (C#) để màu đỉnh nhuộm đúng mã màu."""
    save(os.path.join(out, name + '.png'), rgb * (green / rgb[..., 1].mean()), height)


# ---------------------------------------------------------------------------------- sỏi, đất, đá

def ico(sub):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=sub, radius=1)
    ob = bpy.context.object
    me = ob.data
    v = np.empty(len(me.vertices) * 3, np.float32)
    me.vertices.foreach_get('co', v)
    f = np.empty(len(me.polygons) * 3, np.int32)
    me.polygons.foreach_get('vertices', f)
    bpy.data.objects.remove(ob)
    return v.reshape(-1, 3), f.reshape(-1, 3)


def pack_circles(rng, L, radii, tries=60, gap=0.92, taken=None):
    """Ném vòng tròn không đè nhau trên ô lặp liền (to trước, nhỏ sau); trả danh sách (x, y, r)."""
    P = np.empty((0, 3)) if taken is None else taken
    for r in radii:
        q = rng.uniform(-L / 2, L / 2, (tries, 2))
        if len(P):
            d = np.abs(q[:, None, :] - P[None, :, :2])
            d = np.minimum(d, L - d)
            ok = (np.sqrt((d ** 2).sum(-1)) > (P[None, :, 2] + r) * gap).all(1)
            q = q[ok]
        if len(q):
            P = np.vstack([P, [q[0, 0], q[0, 1], r]])
    return P


def stones(rng, P, cols, z0=0.0, flat=(0.45, 0.75), sink=0.3, sub=2, rough=0.1, facet=0.0):
    """Viên sỏi: cầu dẹt méo nhẹ, xoay ngẫu nhiên, vùi `sink` phần chiều cao."""
    bv, bf = ico(sub)
    V, F, C = [], [], []
    for i, (x, y, r) in enumerate(P):
        k = rng.uniform(-2.2, 2.2, (4, 3))
        ph = rng.uniform(0, 6.28, 4)
        d = 1 + rough * sum(np.sin(bv @ k[j] * 1.6 + ph[j]) for j in range(4)) / 1.6
        el = rng.uniform(1.0, 1.35)
        h = r * rng.uniform(*flat)
        v = bv * d[:, None] * np.array([r * el, r / el, h])
        if facet > 0:
            q = rng.normal(0, 1, (5, 3))
            q /= np.linalg.norm(q, axis=1)[:, None]
            for n in q:
                lim = r * (1 - facet * rng.uniform(0.3, 1))
                e = v @ n
                v = v - np.outer(np.maximum(0, e - lim) * 0.9, n)
        a, t = rng.uniform(0, 6.28), rng.normal(0, 0.14, 2)
        ca, sa = math.cos(a), math.sin(a)
        v = v @ np.array([[ca, sa, t[0]], [-sa, ca, t[1]], [-t[0], -t[1], 1]])
        c = cols[rng.integers(0, len(cols))] * rng.uniform(0.75, 1.2)
        vein = 0.88 + 0.24 * (np.sin(v @ rng.normal(0, 2.2 / r, 3) + ph[0]) * 0.5 + 0.5)
        V.append(v + [x, y, z0 + h * (1 - 2 * sink) if np.ndim(z0) == 0 else z0[i] + h * (1 - 2 * sink)])
        F.append(bf + i * len(bv))
        C.append(c * vein[:, None])
    return np.concatenate(V), np.concatenate(F), np.concatenate(C)


def debris(rng, n, L, cols, len0, len1, w, z=0.008):
    """Cọng khô, que nhỏ nằm sát đất."""
    V, F, C = [], [], []
    for i in range(n):
        x, y = rng.uniform(-L / 2, L / 2, 2)
        a, ln, wd = rng.uniform(0, 6.28), rng.uniform(len0, len1), w * rng.uniform(0.6, 1.3)
        d, s = np.array([math.cos(a), math.sin(a)]), np.array([-math.sin(a), math.cos(a)])
        c = cols[rng.integers(0, len(cols))] * rng.uniform(0.7, 1.3)
        bend = rng.uniform(-0.25, 0.25)
        for k in range(4):
            t = k / 3
            p = np.array([x, y]) + d * ln * (t - 0.5) + s * bend * ln * t * (1 - t)
            for sg in (-1, 1):
                q = p + s * sg * wd
                V.append([q[0], q[1], z + 0.004 * math.sin(t * 3.1)])
                C.append(c)
        o = i * 8
        F += [[o + 2 * k, o + 2 * k + 1, o + 2 * k + 3, o + 2 * k + 2] for k in range(3)]
    return np.array(V), np.array(F), np.array(C)


def soil_plane(rng, L, cols, amp, n=640):
    """Mặt đất gồ ghề lặp liền, màu loang theo nhiễu (ít mảng lớn: mảng lớn lộ ô lặp)."""
    big, fine = fnoise(rng, n, 4, 24, 1.2), fnoise(rng, n, 24, 200, 0.7)
    tone = fnoise(rng, n, 4, 120, 0.9)
    Z = amp * (big * 0.55 + fine * 0.35)
    t = np.clip(tone * 0.28 + 0.5, 0, 1).ravel()[:, None]
    c = np.where(t < 0.5, cols[0] + (cols[1] - cols[0]) * t * 2, cols[1] + (cols[2] - cols[1]) * (t - 0.5) * 2)
    c = c * (1 + 0.10 * np.clip(fine, -2, 2).ravel()[:, None])
    V, F, _ = ground_plane(L, cols[0], n=n + 1)
    full = np.pad(Z, ((0, 1), (0, 1)), mode='wrap')
    V[:, 2] = full.ravel()
    C = np.stack([np.pad(c[:, k].reshape(n, n), ((0, 1), (0, 1)), mode='wrap').ravel() for k in range(3)], 1)
    return V, F, C, (lambda x, y: at(Z, L, x, y))


def dirt(out):
    L = 2.4
    reset()
    rng = np.random.default_rng(23)
    mat = vcol_material('d')
    objs = []
    v, f, c, hz = soil_plane(rng, L, [lin('#73573B'), lin('#8C6E4C'), lin('#A3855F')], 0.0065)
    objs.append(mesh_object('soil', v, f, c, mat, smooth=True))
    # sỏi vụn nhiều cỡ (vùi nửa), hạt đất vón, cọng khô, vài mầm cỏ
    radii = np.sort(0.0035 * rng.pareto(1.7, 5200) + 0.0032)[::-1].clip(0, 0.021)
    P = pack_circles(rng, L, radii, tries=6, gap=1.0)
    greys = np.array([lin(h) for h in ('#9A8D7A', '#857A6B', '#ADA18C', '#7B6750', '#A08A6C', '#78716A', '#93805F')])
    v, f, c = stones(rng, P, greys, z0=hz(P[:, 0], P[:, 1]), sink=0.42, sub=2, rough=0.14)
    objs.append(mesh_object('peb', v, f, c, mat, smooth=True))
    crumbs = np.array([lin(h) for h in ('#7D5F40', '#977650', '#654A31', '#A98A62')])
    Q = np.c_[rng.uniform(-L / 2, L / 2, (15000, 2)), rng.uniform(0.0018, 0.0055, 15000)]
    v, f, c = stones(rng, Q, crumbs, z0=hz(Q[:, 0], Q[:, 1]), sink=0.3, sub=1, rough=0.3)
    objs.append(mesh_object('crumb', v, f, c, mat, smooth=True))
    v, f, c = debris(rng, 420, L, np.array([lin(h) for h in ('#B29A63', '#8C7446', '#7A7A40', '#5D4830')]), 0.02, 0.06, 0.0014)
    objs.append(mesh_object('straw', v, f, c, mat))
    v, f, c = blades(rng, 900, L, 0.02, 0.045, 0.005, 30, 70, np.array([lin(h) for h in ('#5E8E33', '#6F9F3C')]))
    objs.append(mesh_object('sprout', v, f, c, mat))
    tile_copies(objs, L)
    rgb, z = render_top(L, SIZE)
    pack(out, 'Ground_Dirt', rgb, 0.35 + z / 0.05, 0.165)


def pebble(out):
    L = 2.0
    reset()
    rng = np.random.default_rng(37)
    mat = vcol_material('p')
    objs = []
    v, f, c, hz = soil_plane(rng, L, [lin('#8F7F62'), lin('#A8987A'), lin('#BBAD8F')], 0.004)
    objs.append(mesh_object('sand', v, f, c, mat, smooth=True))
    cols = np.array([lin(h) for h in ('#A39C90', '#8D8984', '#B9B1A2', '#7D7B78', '#9C8B76', '#C8C1B3', '#73777A', '#AE9A7E', '#8F8574', '#A89F8C', '#94897A')])
    P = pack_circles(rng, L, np.sort(np.r_[rng.uniform(0.016, 0.030, 900), rng.uniform(0.030, 0.046, 60)])[::-1], tries=40, gap=0.84)
    v, f, c = stones(rng, P, cols, z0=0.004, sink=0.3, sub=3, rough=0.07)
    objs.append(mesh_object('big', v, f, c, mat, smooth=True))
    n0 = len(P)
    P = pack_circles(rng, L, np.sort(rng.uniform(0.006, 0.016, 6500))[::-1], tries=14, gap=0.84, taken=P)[n0:]
    v, f, c = stones(rng, P, cols, z0=0.001, sink=0.3, sub=2, rough=0.08)
    objs.append(mesh_object('small', v, f, c, mat, smooth=True))
    Q = np.c_[rng.uniform(-L / 2, L / 2, (12000, 2)), rng.uniform(0.0015, 0.004, 12000)]
    v, f, c = stones(rng, Q, cols, z0=0.002, sink=0.3, sub=1, rough=0.2)
    objs.append(mesh_object('grit', v, f, c, mat, smooth=True))
    tile_copies(objs, L)
    rgb, z = render_top(L, SIZE)
    print('sỏi', n0, len(P))
    pack(out, 'Ground_Pebble', rgb, 0.15 + z / 0.05, 0.26)


def rock(out):
    """Vách đá tự nhiên: 3 cỡ khối vỡ chồng nhau, khe nứt, rêu bám khe, địa y."""
    L, n = 3.0, 1024
    reset()
    rng = np.random.default_rng(51)
    mat = vcol_material('r')
    H, crack, tone = (np.zeros((n, n), np.float32) for _ in range(3))
    for k, amp, ct, seed in ((4, 0.12, 1.0, 1), (9, 0.045, 0.7, 2), (22, 0.014, 0.3, 3)):
        r2 = np.random.default_rng(900 + seed)
        w = (fnoise(r2, n, 1, k * 2, 1.6) * 0.07, fnoise(r2, n, 1, k * 2, 1.6) * 0.07)   # méo nhẹ: méo mạnh thì khe nứt cong như mảnh ghép hình
        idx, f1, f2, dx, dy = cells(r2, n, k, w, 1.5)
        tilt, lift, tn = r2.normal(0, 1, (k * k, 2)), r2.uniform(-0.5, 0.5, k * k), r2.uniform(-1, 1, k * k)
        H += amp * (lift[idx] + (dx * tilt[idx, 0] + dy * tilt[idx, 1]) * 0.5)
        e = np.clip((f2 - f1) / 0.13, 0, 1)
        H -= amp * 0.5 * (1 - e) ** 2
        crack = np.maximum(crack, (1 - e) * ct)
        tone += tn[idx] * (0.10 if k < 20 else 0.06)
    fine, big = fnoise(rng, n, 24, 300, 0.8), fnoise(rng, n, 2, 20, 1.1)
    H += fine * 0.004
    lum = (1 + tone + 0.09 * np.clip(fine, -2, 2) - 0.25 * crack).ravel()[:, None]
    warm = np.clip(big * 0.3 + 0.25, 0, 0.6).ravel()[:, None]
    col = (lin('#8E8A80') * (1 - warm) + lin('#A08E72') * warm) * lum
    moss = (np.clip(crack * 0.75 + big * 0.33 - 0.62 + fine * 0.10, 0, 0.6) / 0.6).ravel()[:, None]
    col = col * (1 - moss) + lin('#5E7636') * (0.85 + 0.2 * np.clip(fine, -1.5, 1.5).ravel()[:, None]) * moss
    lich = (np.clip(fnoise(rng, n, 12, 60, 0.6) - 1.5, 0, 0.6) / 0.6).ravel()[:, None] * (1 - moss)
    col = np.clip(col * (1 - lich * 0.5) + lin('#C2C0AC') * lich * 0.5, 0.004, 1)
    V, F, _ = ground_plane(L, col[0], n=n + 1)
    V[:, 2] = np.pad(H, ((0, 1), (0, 1)), mode='wrap').ravel()
    C = np.stack([np.pad(col[:, k].reshape(n, n), ((0, 1), (0, 1)), mode='wrap').ravel() for k in range(3)], 1)
    tile_copies([mesh_object('rock', V, F, C, mat, smooth=True)], L)
    rgb, z = render_top(L, SIZE)
    pack(out, 'Ground_Rock', rgb, 0.5 + z / 0.26, 0.22)


def step(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def surface(out):
    """Vân bề mặt dựng bằng số (không chụp): mỗi kênh là 1 độ nổi 0..1, trung bình ~0,6 (tối = khe sâu). Shader PawAI/Scenery vừa nhân màu vừa lấy làm độ gồ ghề.
    R = vữa / đất mịn, G = vỏ cây (rãnh dọc theo V), B = đá (nứt, rỗ, địa y), A = thớ gỗ dọc theo U. 1 ô ~1 m."""
    n = 1024
    rng = np.random.default_rng(77)
    fine, big = fnoise(rng, n, 60, 420, 0.5), fnoise(rng, n, 3, 14, 1.0)
    r = 0.6 + 0.045 * big + 0.075 * np.clip(fine, -2, 2) + 0.05 * fnoise(rng, n, 16, 60, 0.8)
    # vỏ cây: đường mức 0 của nhiễu kéo dọc = khe nứt chẻ nhánh giữa các gờ vỏ; gờ lớn lại nứt nhỏ, trên gờ có thớ
    a1, a2 = anoise(rng, n, 10, 24, 1.3, sx=5.5), anoise(rng, n, 24, 60, 1.2, sx=5.0)
    a3 = anoise(rng, n, 60, 400, 0.6, sx=3.5)
    ridge = step(0.02, 0.95, np.abs(a1)) ** 0.8
    g = 0.2 + 0.42 * ridge + 0.17 * ridge * step(0.0, 0.7, np.abs(a2)) + 0.05 * np.clip(a3, -2, 2) + 0.035 * big
    # đá: mảng sáng tối, hạt, rỗ, khe nứt chỉ hiện từng chỗ, đốm địa y sáng
    w = (fnoise(rng, n, 1, 12, 1.5) * 0.12, fnoise(rng, n, 1, 12, 1.5) * 0.12)
    _, f1, f2, _, _ = cells(rng, n, 5, w, 1.3)
    crack = (1 - step(0.0, 0.07, f2 - f1)) * step(-0.3, 0.6, fnoise(rng, n, 1, 5, 1.0))
    grain, mid = fnoise(rng, n, 90, 480, 0.3), fnoise(rng, n, 10, 40, 1.0)
    pit, lich = step(1.35, 2.1, fnoise(rng, n, 40, 150, 0.5)), step(1.25, 1.7, fnoise(rng, n, 14, 60, 0.7))
    b = 0.6 + 0.07 * big + 0.06 * mid + 0.05 * np.clip(grain, -2, 2) - 0.34 * crack - 0.17 * pit + 0.13 * lich
    # gỗ: vòng năm chạy dọc U, thớ mảnh, vài mắt gỗ
    y = (np.arange(n) + 0.5)[:, None] / n
    warp = anoise(rng, n, 1, 10, 1.4, sy=3.0)
    ring = 0.5 + 0.5 * np.sin((y * 26 + warp * 0.9) * 2 * np.pi)
    a = 0.68 - 0.17 * ring ** 2 + 0.05 * np.clip(anoise(rng, n, 60, 400, 0.4, sy=10.0), -2, 2) + 0.03 * big
    img = np.stack([np.clip(c - c.mean() + 0.6, 0, 1) for c in (r, g, b, a)], -1).astype(np.float32)
    im = bpy.data.images.new('o', n, n, alpha=True, float_buffer=False)
    im.alpha_mode = 'CHANNEL_PACKED'
    im.colorspace_settings.name = 'Non-Color'
    im.pixels.foreach_set(img.ravel())
    im.filepath_raw = os.path.join(out, 'SurfaceDetail.png')
    im.file_format = 'PNG'
    im.save()
    print('GHI', im.filepath_raw, 'lệch chuẩn', [round(float(img[..., k].std()), 3) for k in range(4)], flush=True)


def caustics(out):
    """Vân nắng dưới đáy nước: tính đúng cách nắng khúc xạ qua mặt nước gợn rồi dồn lại thành mạng sợi sáng (bắn tia, đếm số tia rơi vào từng điểm).
    Mặt nước = tổng sóng có chu kỳ tròn ô nên ảnh lặp liền. R = độ sáng; shader chồng 2 lớp trôi ngược nhau."""
    n, rays = 512, 3072
    rng = np.random.default_rng(41)
    u = (np.arange(rays) + 0.5) / rays
    X, Y = np.meshgrid(u, u)
    gx, gy = np.zeros_like(X), np.zeros_like(X)
    for _ in range(26):
        k = rng.integers(-7, 8, 2)
        q = math.hypot(*k)
        if q < 1.5 or q > 7.5:
            continue
        ph, amp = rng.uniform(0, 2 * np.pi), q ** -1.25
        c = -np.sin(2 * np.pi * (k[0] * X + k[1] * Y) + ph) * amp * 2 * np.pi
        gx += c * k[0]
        gy += c * k[1]
    d = 0.026 / max(gx.std(), gy.std())
    fx, fy = ((X - gx * d) % 1) * n, ((Y - gy * d) % 1) * n
    ix, iy = np.floor(fx).astype(int), np.floor(fy).astype(int)
    ax, ay = fx - ix, fy - iy
    acc = np.zeros((n, n))
    for ox, oy, w in ((0, 0, (1 - ax) * (1 - ay)), (1, 0, ax * (1 - ay)), (0, 1, (1 - ax) * ay), (1, 1, ax * ay)):
        np.add.at(acc, ((iy + oy) % n, (ix + ox) % n), w)
    acc /= acc.mean()
    f = np.fft.fft2(acc)
    fq = np.fft.fftfreq(n)
    f *= np.exp(-(fq[:, None] ** 2 + fq[None, :] ** 2) * 2 * (np.pi * 0.9) ** 2)   # mờ 1 điểm ảnh cho sợi sáng không răng cưa
    acc = np.real(np.fft.ifft2(f))
    v = np.clip((acc - 0.45) / 3.6, 0, 1) ** 0.8
    im = bpy.data.images.new('o', n, n, alpha=False, float_buffer=False)
    im.colorspace_settings.name = 'Non-Color'
    im.pixels.foreach_set(np.repeat(v[..., None], 4, -1).astype(np.float32).ravel())
    im.filepath_raw = os.path.join(out, 'Caustics.png')
    im.file_format = 'PNG'
    im.save()
    print('GHI', im.filepath_raw, 'trung bình', round(float(v.mean()), 3), flush=True)


def sand(out):
    """Cát góc vệ sinh (24/12), ô 0,65 m: từng hạt 1–2 mm (thạch anh trong, vàng, nâu, vài hạt đen), đám ẩm đậm nhạt cỡ vài cm, sạn + vụn vỏ sò thưa. Alpha = độ cao."""
    rng, n = np.random.default_rng(240), SIZE
    idx, f1, _, dx, dy = cells(rng, n, n // 4, warp=(fnoise(rng, n, n // 16, n // 5, 0.5) * 0.12, fnoise(rng, n, n // 16, n // 5, 0.5) * 0.12))
    k = (n // 4) ** 2
    pal = np.stack([lin(c) for c in ('#E2CB9C', '#D2B27C', '#F3E6C6', '#BE9A66', '#A87F52', '#FBF5E6', '#6E5A47')])
    kind = rng.choice(len(pal), k, p=[0.33, 0.26, 0.17, 0.12, 0.06, 0.035, 0.025])
    col = pal[kind] * rng.uniform(0.86, 1.12, (k, 1))
    top = rng.uniform(0.35, 1.0, k)                          # hạt nằm cao / thấp khác nhau
    dome = np.clip(1 - (f1 / 0.72) ** 2, 0, 1)
    h = dome * 0.5 + top[idx] * 0.5
    rgb = col[idx] * (0.62 + 0.5 * h)[..., None]
    rgb *= (1 + 0.14 * np.clip(-dx * 0.7 + dy * 0.7, -1, 1))[..., None]                   # mỗi hạt sáng 1 phía
    big, mid = fnoise(rng, n, 1, 6, 1.0), fnoise(rng, n, 7, 40, 0.8)
    rgb *= (1 + 0.055 * big + 0.05 * mid)[..., None] * np.stack([1 + 0.008 * big, np.ones_like(big), 1 - 0.018 * big], -1)
    height = 0.42 + 0.16 * h + 0.045 * big + 0.075 * mid
    idx, f1, _, dx, dy = cells(rng, n, 26, stretch=1.25)     # sạn + vụn vỏ sò
    k = 26 * 26
    r, on = rng.uniform(0.05, 0.13, k), rng.random(k) < 0.42
    m = np.clip((r[idx] - f1) * 22, 0, 1) * on[idx]
    bit = np.stack([lin(c) for c in ('#F6EEDC', '#8F806C', '#C99B78', '#5F564C')])[rng.integers(0, 4, k)]
    lit = np.clip(1 - (f1 / r[idx]) ** 2, 0, 1)
    rgb = rgb * (1 - m[..., None]) + bit[idx] * ((0.72 + 0.4 * lit) * (1 + 1.5 * (dy - dx)))[..., None] * m[..., None]
    rgb *= (1 - 0.3 * np.clip((r[idx] * 1.7 - f1) * 14, 0, 1) * on[idx] * (1 - m))[..., None]     # viền tối quanh sạn
    height += m * (0.14 + 0.2 * lit)
    pack(out, 'Ground_Sand', rgb, height, 0.43)


JOBS = {'sand': sand, 'grass': grass, 'dirt': dirt, 'pebble': pebble, 'rock': rock, 'surface': surface, 'caustics': caustics}

if __name__ == '__main__':
    out = ARGV[0]
    os.makedirs(out, exist_ok=True)
    for j in [a for a in ARGV[1:] if a in JOBS] or JOBS:
        t0 = time.time()
        JOBS[j](out)
        print('XONG', j, round(time.time() - t0, 1), 's', flush=True)
