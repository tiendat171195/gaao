"""Phim lau khăn sau tắm (26/12): bé của Tools/PetPreview + khăn thật của game (Tools/TowelPreview), đặt trên cỏ. Cách chạy: Tools/TowelPreview/README.md.
  blender -b -P Tools/Blender/towel_film.py -- <khung bé> <khung khăn> <ra> <tên cảnh> <góc máy json> <khung,khung..> [--spp 24]
Góc máy: {"yaw":25,"pitch":35,"dist":3.2,"at":[0,0.3,0],"fov":24,"w":480,"h":600,"pet":"Cat_Teen"}. Vòng bông = các lớp vỏ như shader PawAI/Towel.
Màu lông nướng gần đúng (coat_bake.py). KHÔNG phải ảnh chụp Unity."""
import json, math, os, struct, sys
import bpy, mathutils
import numpy as np

here = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, here)
from coat_bake import bake_coat, read_pet

argv = sys.argv[sys.argv.index("--") + 1:]
pet_dir, cloth_dir, out, name, view, frames = argv[:6]
view = json.loads(view)
spp = int(argv[argv.index("--spp") + 1]) if "--spp" in argv else 24
os.makedirs(out, exist_ok=True)
tex = os.path.join(here, "../../Assets/PawAI/Resources")
SHELLS, TILE = 5, 0.05
first = np.fromfile(os.path.join(cloth_dir, name + "_0000.pose"), np.float32)
SIZE = float(first[5])   # khăn to thì vòng bông vẫn cỡ thật
W, L, PILE, DAMP = (float(x) for x in first[8:12]) if len(first) > 8 else (0.46, 0.29, 0.0042, 0.0)
u2b = lambda p: np.stack([p[:, 0], p[:, 2], p[:, 1]], 1)   # Unity (tay trái) → Blender: đổi trục, đảo chiều mặt

bpy.ops.wm.read_factory_settings(use_empty=True)
scn = bpy.context.scene
scn.render.engine = 'CYCLES'
scn.cycles.samples = spp
scn.cycles.max_bounces = 3
scn.cycles.transparent_max_bounces = 40
scn.cycles.use_denoising = False
scn.view_settings.view_transform = 'Standard'
scn.render.resolution_x, scn.render.resolution_y = view["w"], view["h"]
w = scn.world = bpy.data.worlds.new("w")
w.use_nodes = True
w.node_tree.nodes["Background"].inputs[0].default_value = (0.62, 0.76, 0.95, 1)
w.node_tree.nodes["Background"].inputs[1].default_value = 0.72
sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", 'SUN'))
sun.data.energy, sun.data.angle, sun.data.color = 3.0, math.radians(2), (1, 0.95, 0.84)
sun.rotation_euler = mathutils.Vector((-0.5, -0.4, -0.72)).to_track_quat('-Z', 'Y').to_euler()
scn.collection.objects.link(sun)


def image(path, nm, color):
    raw = open(path, "rb").read()
    iw, ih = struct.unpack("ii", raw[:8])
    a = np.frombuffer(raw, np.uint8, iw * ih * 4, 8).astype(np.float32) / 255
    im = bpy.data.images.new(nm, iw, ih, alpha=True)
    im.colorspace_settings.name = 'sRGB' if color else 'Non-Color'
    im.alpha_mode = 'CHANNEL_PACKED'
    im.pixels.foreach_set(a)
    im.pack()
    return im


design, terry = image(os.path.join(cloth_dir, open(os.path.join(cloth_dir, name + ".style")).read().strip() + ".bin"), "design", True), image(os.path.join(cloth_dir, "TowelTerry.bin"), "terry", False)


def towel_mat(h, design, across, along, damp):
    """1 lớp khăn: h = 0 mặt vải, 0..1 = vỏ vòng bông (như shader)."""
    m = bpy.data.materials.new("towel%.2f" % h)
    m.use_nodes = True
    nt = m.node_tree
    b = nt.nodes["Principled BSDF"]
    b.inputs["Roughness"].default_value = 1
    b.inputs["Specular IOR Level"].default_value = 0.05
    b.inputs["Sheen Weight"].default_value = 0.35
    b.inputs["Sheen Roughness"].default_value = 0.6

    def node(kind, **kw):
        n = nt.nodes.new(kind)
        for k, v in kw.items():
            setattr(n, k, v)
        return n

    def math_(op, a, c, clamp=False):
        n = node("ShaderNodeMath", operation=op, use_clamp=clamp)
        for i, x in enumerate((a, c)):
            if isinstance(x, (int, float)):
                n.inputs[i].default_value = x
            else:
                nt.links.new(x, n.inputs[i])
        return n.outputs[0]
    uv = node("ShaderNodeUVMap", uv_map="uv")
    d = node("ShaderNodeTexImage", image=design, extension='EXTEND')
    nt.links.new(uv.outputs[0], d.inputs[0])

    def tiled(k):
        mp = node("ShaderNodeMapping")
        mp.inputs["Scale"].default_value = (across / TILE * k, along / TILE * k, 1)
        nt.links.new(uv.outputs[0], mp.inputs[0])
        t = node("ShaderNodeTexImage", image=terry)
        nt.links.new(mp.outputs[0], t.inputs[0])
        s = node("ShaderNodeSeparateColor")
        nt.links.new(t.outputs[0], s.inputs[0])
        return s, t
    s, t = tiled(1)
    s2, _ = tiled(0.31)
    ao = node("ShaderNodeVertexColor", layer_name="shade")
    aos = node("ShaderNodeSeparateColor")
    nt.links.new(ao.outputs[0], aos.inputs[0])
    lay = math_('ADD', math_('MULTIPLY', s.outputs[2], 0.5), math_('MULTIPLY', s2.outputs[2], 0.5))
    k = math_('ADD', 0.88 + 0.16 * h, math_('MULTIPLY', math_('SUBTRACT', lay, 0.5), 0.34))
    k = math_('ADD', k, math_('MULTIPLY', s.outputs[1], 0.08 * h))
    k = math_('MULTIPLY', k, 1 - 0.16 * damp)
    b.inputs["Roughness"].default_value = 1 - 0.35 * damp
    b.inputs["Specular IOR Level"].default_value = 0.05 + 0.25 * damp
    k = math_('MULTIPLY', k, math_('SUBTRACT', 1, math_('MULTIPLY', aos.outputs[0], 0.62)))
    mix = node("ShaderNodeVectorMath", operation='SCALE')
    nt.links.new(d.outputs[0], mix.inputs[0])
    nt.links.new(k, mix.inputs["Scale"])
    nt.links.new(mix.outputs[0], b.inputs["Base Color"])
    if h > 0:
        a = math_('MULTIPLY', math_('SUBTRACT', math_('ADD', s.outputs[0], math_('MULTIPLY', math_('SUBTRACT', lay, 0.5), 0.3)), h * 0.86), 3.5, True)
        nt.links.new(math_('MULTIPLY', a, d.outputs[1], True), b.inputs["Alpha"])
    return m


mats = [towel_mat(i / SHELLS, design, W * SIZE, L * SIZE, DAMP) for i in range(SHELLS + 1)]
QUILT = float(first[12]) if len(first) > 12 else 0.0   # chăn to gấp mấy lần chăn chuẩn (TowelGen.Blanket), 0 = không có chăn
quilt = image(os.path.join(cloth_dir, "SickBlanket.bin"), "quilt", True) if QUILT > 0 else None
quilt_mats = [towel_mat(i / SHELLS, quilt, 0.82 * QUILT, 0.64 * QUILT, 0) for i in range(SHELLS + 1)] if QUILT > 0 else None


def read_towel(path):
    raw = open(path, "rb").read()
    n, t = struct.unpack("ii", raw[:8])
    v = np.frombuffer(raw, np.float32, n * 10, 8).reshape(n, 10)
    return v, np.frombuffer(raw, np.int32, t, 8 + n * 40).reshape(-1, 3)


def place(v, at, yaw, k):
    a = math.radians(yaw)
    c, s = math.cos(a), math.sin(a)
    r = np.array([[c, 0, s], [0, 1, 0], [-s, 0, c]], np.float32)
    q = v.copy()
    q[:, :3] = (v[:, :3] * k) @ r.T + np.array(at, np.float32)
    q[:, 3:6] = v[:, 3:6] @ r.T
    return q


def mesh(nm, co, tri, uvs, mat, shade=None):
    me = bpy.data.meshes.new(nm)
    me.from_pydata(u2b(co).tolist(), [], tri[:, ::-1].tolist())
    idx = np.empty(len(me.loops), np.int32)
    me.loops.foreach_get("vertex_index", idx)
    layer = me.uv_layers.new(name="uv")
    layer.data.foreach_set("uv", uvs[idx].ravel())
    if shade is not None:
        c = me.color_attributes.new("shade", 'FLOAT_COLOR', 'POINT')
        c.data.foreach_set("color", np.repeat(shade, 4).astype(np.float32))
    me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
    me.materials.append(mat)
    ob = bpy.data.objects.new(nm, me)
    scn.collection.objects.link(ob)
    return ob


def towel(v, tri, k, mats=mats, pile=PILE):
    obs = []
    for i in range(SHELLS + 1):
        ob = mesh("towel%d" % i, v[:, :3] + v[:, 3:6] * (pile * k * i / SHELLS), tri, v[:, 6:8], mats[i], v[:, 9])
        if i > 0:
            ob.visible_shadow = False
        obs.append(ob)
    return obs


# cỏ: đất xanh lấm tấm + lá cỏ ngắn
def simple(nm, color, rough=0.9):
    m = bpy.data.materials.new(nm)
    m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = color
    b.inputs["Roughness"].default_value = rough
    b.inputs["Specular IOR Level"].default_value = 0.1
    return m


bpy.ops.mesh.primitive_plane_add(size=30)
bpy.context.object.data.materials.append(simple("lawn", (0.085, 0.16, 0.035, 1)))
rnd = np.random.default_rng(3)
n = 26000
c = rnd.uniform(-1.9, 1.9, (n, 2))
a = rnd.uniform(0, 6.28, n)
hgt, wid = rnd.uniform(0.02, 0.05, n), 0.0035
bx, by = np.cos(a) * wid, np.sin(a) * wid
lean = rnd.normal(0, 0.012, (n, 2))
p0 = np.stack([c[:, 0] - bx, c[:, 1] - by, np.zeros(n)], 1)
p1 = np.stack([c[:, 0] + bx, c[:, 1] + by, np.zeros(n)], 1)
p2 = np.stack([c[:, 0] + lean[:, 0], c[:, 1] + lean[:, 1], hgt], 1)
co = np.stack([p0, p1, p2], 1).reshape(-1, 3)
me = bpy.data.meshes.new("grass")
me.from_pydata(co.tolist(), [], np.arange(n * 3).reshape(-1, 3).tolist())
me.materials.append(simple("blade", (0.13, 0.25, 0.05, 1)))
scn.collection.objects.link(bpy.data.objects.new("grass", me))

cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
scn.collection.objects.link(cam)
scn.camera = cam
cam.data.sensor_fit = 'VERTICAL'
cam.data.angle_y = math.radians(view["fov"])
ya, pi = math.radians(view["yaw"]), math.radians(view["pitch"])
at = np.array(view["at"], float)
eye = at + view["dist"] * np.array([math.sin(ya) * math.cos(pi), math.sin(pi), math.cos(ya) * math.cos(pi)])   # yaw 0 = nhìn thẳng mặt bé
B = lambda p: mathutils.Vector((p[0], p[2], p[1]))
cam.location = B(eye)
cam.rotation_euler = (B(at) - B(eye)).to_track_quat('-Z', 'Y').to_euler()

fold_v, fold_t = read_towel(os.path.join(cloth_dir, "folded.towel"))
model = view.get("pet", "Cat_Teen")
cat = bpy.data.materials.new("cat")
cat.use_nodes = True
cb = cat.node_tree.nodes["Principled BSDF"]
cb.inputs["Roughness"].default_value = 0.75
cb.inputs["Sheen Weight"].default_value = 0.2
ti = cat.node_tree.nodes.new("ShaderNodeTexImage")
cat.node_tree.links.new(ti.outputs[0], cb.inputs["Base Color"])


def steam(t):
    """Hơi ấm như TowelView.Steam: cụm trắng mềm bay lên từ chỗ khăn, phai dần."""
    obs = []
    for i in range(int(t / 0.11) + 1):
        born = i * 0.11
        age = (t - born) / 1.1
        part = os.path.join(cloth_dir, "%s_%04d.pose" % (name, int(born * 15)))
        if not 0 < age < 1 or not os.path.exists(part):
            continue
        q = np.fromfile(part, np.float32)
        if q[6] <= 0:
            continue
        r = np.random.default_rng(i)
        p = q[13:16] + np.array([r.uniform(-0.11, 0.11), 0.03 + 0.26 * age * 1.1, r.uniform(-0.09, 0.09)])
        bpy.ops.mesh.primitive_plane_add(size=0.12 + 0.2 * age, location=(p[0], p[2], p[1]))
        ob = bpy.context.object
        ob.rotation_euler = cam.rotation_euler
        m = bpy.data.materials.new("steam")
        m.use_nodes = True
        nt = m.node_tree
        tc, g, ramp = nt.nodes.new("ShaderNodeTexCoord"), nt.nodes.new("ShaderNodeTexGradient"), nt.nodes.new("ShaderNodeMath")
        mp = nt.nodes.new("ShaderNodeMapping")
        g.gradient_type = 'QUADRATIC_SPHERE'
        mp.inputs["Location"].default_value = (-1, -1, 0)
        mp.inputs["Scale"].default_value = (2, 2, 0)
        nt.links.new(tc.outputs["UV"], mp.inputs[0])
        nt.links.new(mp.outputs[0], g.inputs[0])
        ramp.operation = 'MULTIPLY'
        ramp.inputs[1].default_value = 0.3 * min(1, age * 4) * (1 - age)
        nt.links.new(g.outputs["Fac"], ramp.inputs[0])
        tr, em, mx = nt.nodes.new("ShaderNodeBsdfTransparent"), nt.nodes.new("ShaderNodeEmission"), nt.nodes.new("ShaderNodeMixShader")
        nt.links.new(ramp.outputs[0], mx.inputs[0])
        nt.links.new(tr.outputs[0], mx.inputs[1])
        nt.links.new(em.outputs[0], mx.inputs[2])
        nt.links.new(mx.outputs[0], nt.nodes["Material Output"].inputs[0])
        ob.data.materials.append(m)
        ob.visible_shadow = False
        obs.append(ob)
    return obs


old = []
for f in (int(x) for x in frames.split(",")):
    for ob in old:
        me = ob.data
        bpy.data.objects.remove(ob)
        bpy.data.meshes.remove(me)
    old = []
    v, tri, m, props = read_pet(os.path.join(pet_dir, "%s_%04d" % (name, f * 4)))
    if ti.image is None:
        ti.image = bake_coat(os.path.join(tex, "ModelTextures", model + "_Albedo.jpg"), v[:, 10:12], v[:, 12:16], tri, props, 1024)
    old.append(mesh("cat", v[:, :3], tri, v[:, 10:12], cat))
    pose = np.fromfile(os.path.join(cloth_dir, "%s_%04d.pose" % (name, f)), np.float32)
    if pose[0] > 0.02:
        old += towel(place(fold_v, pose[1:4], pose[4], pose[5] * pose[0]), fold_t, pose[5])
    if pose[6] > 0:
        tv, tt = read_towel(os.path.join(cloth_dir, "%s_%04d.towel" % (name, f)))
        old += towel(tv, tt, pose[5])
    lay = os.path.join(cloth_dir, "%s_%04d.blanket" % (name, f))
    if os.path.exists(lay):
        qv, qt = read_towel(lay)
        old += towel(qv, qt, QUILT, quilt_mats, 0.0032)
    if DAMP > 0 and pose[6] > 0:
        old += steam(f / 15)
    scn.cycles.seed = f
    scn.render.filepath = os.path.join(out, "%s_%04d.png" % (name, f))
    bpy.ops.render.render(write_still=True)
    print("[towel]", name, f, flush=True)
