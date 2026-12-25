"""Phim sân sau (26/12): cổng thi đấu + bé chơi với hình nộm, làm nền cho Tools/FxRender (mode yard).
  1. dotnet run --project Tools/GardenPreview -c Release -- <vườn> --models Assets/PawAI/Resources/Garden/Models
  2. Tools/PetPreview với 1 cảnh có `film` + `fps` (pos / yaw tính so với chân hình nộm) → <khung>/<tên>_0000.json + .bin
  3. blender -b -P Tools/Blender/yard_film.py -- <vườn> <ra> <tên> <góc máy json> [--pet <khung> <ảnh màu> <số khung>] [--hits giây,giây.. --dir x,z --power p,p..] [--spp 32]
Góc máy: {"eye":[x,y,z],"at":[x,y,z],"fov":40,"w":480,"h":600} (toạ độ Unity). Mỗi khung ghi <ra>/<tên>_0000.bin (float32 RGB tuyến tính + độ sâu).
KHÔNG phải ảnh chụp Unity."""
import array, json, math, os, sys
import bpy
import numpy as np

here = os.path.dirname(os.path.abspath(__file__))
code = open(os.path.join(here, "garden_render.py"), encoding="utf-8").read()
exec(compile(code[:code.rindex("\nmain()")], "garden_render", "exec"))

argv = sys.argv[sys.argv.index("--") + 1:]
folder, out, name, cam_json = argv[:4]
opt = {}
i = 4
while i < len(argv):
    n = 3 if argv[i] == "--pet" else 1
    opt[argv[i]] = argv[i + 1:i + 1 + n]
    i += 1 + n
os.makedirs(out, exist_ok=True)
info = json.load(open(os.path.join(folder, "scene.json"), encoding="utf-8"))
view = json.loads(cam_json)
clear()
scn = bpy.context.scene
scn.render.engine = 'CYCLES'
scn.cycles.samples = int(opt.get("--spp", ["32"])[0])
scn.cycles.use_denoising = False
scn.cycles.max_bounces = 4
scn.cycles.transparent_max_bounces = 12
scn.view_settings.view_transform = 'Standard'
scn.view_settings.look = 'Medium Contrast'
scn.view_settings.exposure = -0.2
setup_world(scn, info["fog"], info["sun"])
setup_sun(scn, info["sun"])
mats = {"terrain": mat_terrain(folder), "solid": mat_solid(folder), "foliage": mat_foliage(folder), "grass": mat_grass(), "water": mat_water(), "glow": mat_glow()}
for k, mat in mats.items():
    import_ply(folder, k, mat, smooth=True)
lawn = import_ply(folder, "lawn", mats["foliage"])
if lawn is not None:
    lawn.visible_shadow = False
add_models(info["models"])
setup_compositor(scn, info["fog"])
nt = scn.node_tree
scn.view_layers[0].use_pass_z = True
zf = nt.nodes.new("CompositorNodeOutputFile")
zf.base_path = out
zf.format.file_format = 'OPEN_EXR'
zf.format.color_depth = '32'
zf.file_slots[0].path = "z_"
rl = next(n for n in nt.nodes if n.type == 'R_LAYERS')
nt.links.new(rl.outputs["Depth"], zf.inputs[0])
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
scn.collection.objects.link(cam)
scn.camera = cam
cam.data.clip_end = 600
cam.data.sensor_fit = 'VERTICAL'
cam.data.angle_y = math.radians(view["fov"])
eye, at = mathutils.Vector(u2b(view["eye"])), mathutils.Vector(u2b(view["at"]))
cam.location = eye
cam.rotation_euler = (at - eye).to_track_quat('-Z', 'Y').to_euler()
W, H = view["w"], view["h"]
scn.render.resolution_x, scn.render.resolution_y = W, H

dummy = next(m for m in info["models"] if m["slot"] == "Dummy_0")
holder = next(o for o in bpy.data.objects if o.name.startswith("Dummy_0_"))
bpy.context.view_layer.update()
base = holder.matrix_world.copy()
scarf = import_ply(folder, "scarf", mats["solid"])
frames, pet = 1, None
if "--pet" in opt:
    pet_dir, albedo, frames = opt["--pet"][0], opt["--pet"][1], int(opt["--pet"][2])
    mat = bpy.data.materials.new("cat")
    mat.use_nodes = True
    b = mat.node_tree.nodes["Principled BSDF"]
    b.inputs["Roughness"].default_value = 0.75
    t = mat.node_tree.nodes.new("ShaderNodeTexImage")
    mat.node_tree.links.new(t.outputs[0], b.inputs["Base Color"])

hits = [float(x) for x in opt["--hits"][0].split(",")] if "--hits" in opt else []
power = [float(x) for x in opt["--power"][0].split(",")] if "--power" in opt else []
hx, hz = (float(x) for x in opt["--dir"][0].split(",")) if "--dir" in opt else (0.0, 1.0)
fps = float(opt.get("--fps", ["12.5"])[0])
lean, speed, clock, done = 0.0, 0.0, 0.0, 0


def lin(c):
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


def step(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def bake_coat(albedo, uv, rest, tri, pr, size=1024):
    """Màu lông + mắt + mũi theo DNA, nướng ra ảnh: chép gọn PawAIModelCoat.hlsl (màu nền, bụng sáng, vằn, chóp chân / tai / đuôi) và mắt của ModelSkin.
    Không có lớp lông bay, bóng giác mạc."""
    def load(path):
        im = bpy.data.images.load(os.path.abspath(path))
        im.colorspace_settings.name = 'Non-Color'
        w, h = im.size
        a = np.array(im.pixels[:], np.float32).reshape(h, w, 4)
        g = (np.arange(size) + 0.5) / size
        return a[(g * h).astype(int)][:, (g * w).astype(int)]
    tex = lin(load(albedo)[:, :, :3])
    coat, mark = load(albedo.replace("_Albedo.jpg", "_Coat.png")), load(albedo.replace("_Albedo.jpg", "_Mark.png"))
    R = np.zeros((size, size, 4), np.float32)
    for t in tri:
        a, b, c = uv[t] * size
        x0, x1 = int(max(0, min(a[0], b[0], c[0]) - 1)), int(min(size - 1, max(a[0], b[0], c[0]) + 1))
        y0, y1 = int(max(0, min(a[1], b[1], c[1]) - 1)), int(min(size - 1, max(a[1], b[1], c[1]) + 1))
        den = (b[1] - c[1]) * (a[0] - c[0]) + (c[0] - b[0]) * (a[1] - c[1])
        if abs(den) < 1e-9 or x1 < x0 or y1 < y0:
            continue
        gx, gy = np.meshgrid(np.arange(x0, x1 + 1) + 0.5, np.arange(y0, y1 + 1) + 0.5)
        w0 = ((b[1] - c[1]) * (gx - c[0]) + (c[0] - b[0]) * (gy - c[1])) / den
        w1 = ((c[1] - a[1]) * (gx - c[0]) + (a[0] - c[0]) * (gy - c[1])) / den
        w2 = 1 - w0 - w1
        ok = (w0 > -0.2) & (w1 > -0.2) & (w2 > -0.2)
        val = w0[..., None] * rest[t[0]] + w1[..., None] * rest[t[1]] + w2[..., None] * rest[t[2]]
        R[y0:y1 + 1, x0:x1 + 1][ok] = val[ok]
    ca, pa = pr["_CoatAmt"], pr["_PointAmt"]
    col = lambda k: np.array(pr[k][:3], np.float32)
    cut = lambda v, t, s: step(t - s, t + s, v)
    mix = lambda a, b, k: a + (b - a) * k[..., None]
    h = R[..., 3]
    light = cut(coat[..., 2], 1.02 - ca[0], 0.13) * min(1, ca[0] * 8) * step(0.03, 0.2, coat[..., 2])
    c = col("_FurColor") * (1 + (coat[..., 2:3] - 0.35) * 0.16)
    marks = np.maximum(cut(mark[..., 0], 0.62 - ca[1] * 0.2, 0.075) * min(1, ca[1] * 1.6), cut(mark[..., 1], 0.66 - ca[2] * 0.16, 0.06) * min(1, ca[2] * 1.6))
    c = mix(c, col("_MarkColor"), marks * (1 - 0.8 * light))
    c = mix(c, col("_LightColor"), light)
    paw = 1 - step(0.3, 0.42, h)
    rear = (1 - step(-0.32, -0.2, R[..., 2])) * (1 - paw)
    amt = paw * pa[0] + rear * pa[2] + np.clip(1 - paw - rear, 0, 1) * pa[1]
    c = mix(c, col("_PointColor"), step(0, 0.45, coat[..., 3] - 1 + amt) * np.clip(amt * 4, 0, 1) * 0.94)
    shade = np.maximum(1 + (coat[..., 1:2] * 2 - 1) * pr["_Depth"][0], 0.05)
    c = mix(tex, c * shade + np.clip(shade - 1, 0, 1) * 0.035, coat[..., 0])
    for e in "01":   # mắt: khe hạnh nhân, mống, con ngươi dọc, đốm sáng
        pos, up, nrm = (np.array(pr["_Eye%s%s" % (k, e)], np.float32) for k in ("Pos", "Up", "Nrm"))
        d = R[..., :3] - pos[:3]
        x = d @ np.cross(up[:3], nrm[:3]) * pos[3] * up[3]
        s, z = d @ up[:3] * pos[3], d @ nrm[:3] * pos[3]
        near = (np.abs(z) < 1.9) & (h > 0)
        u = np.clip(x, -1, 1)
        b1 = 1 - u * u
        top, bot = 0.03 * u - 0.05 + nrm[3] * b1 ** 0.58, 0.03 * u - 0.05 - nrm[3] * 0.88 * b1 ** 0.64
        inside = np.minimum(top - s, s - bot) - np.maximum(np.abs(x) - 1, 0)
        rim = step(-0.17, -0.08, inside) * near
        c = mix(c, np.array([0.02, 0.013, 0.012]), rim)
        rad = np.hypot(x, s) / 0.92
        iris = col("_Iris" + e) * (1.15 - 0.75 * step(0.55, 1, rad))[..., None]
        iris = mix(iris, np.array([0.006, 0.005, 0.006]), 1 - step(0.26, 0.34, np.hypot(x / 0.8, s / 1.7)))
        iris = mix(iris, np.array([1.0, 1.0, 1.0]), 1 - step(0.13, 0.2, np.hypot(x + 0.25, s - 0.34)))
        c = mix(c, iris, step(-0.02, 0.05, inside) * near)
    np_ = pr["_NosePos"]
    nose = 1 - step(0.8, 1.05, np.linalg.norm((R[..., :3] - np.array(np_[:3])) * np_[3] * np.array([1.0, 1.35, 0.7]), axis=2))
    c = mix(c, col("_NoseColor") * 3, nose * (h > 0))
    im = bpy.data.images.new("coat", size, size, float_buffer=True)
    im.colorspace_settings.name = 'Linear Rec.709' if 'Linear Rec.709' in [i.name for i in bpy.types.Image.bl_rna.properties['colorspace_settings'].fixed_type.properties['name'].enum_items] else 'Linear'
    im.pixels.foreach_set(np.concatenate([np.clip(c, 0, 1), np.ones((size, size, 1))], 2).astype(np.float32).ravel())
    im.update()
    return im


only = [int(x) for x in opt["--only"][0].split(",")] if "--only" in opt else None
for f in range(frames):
    if only is not None and f not in only:
        continue
    while clock < f / fps - 1e-6:   # cùng lò xo với TrainingDummyView.Step
        while done < len(hits) and clock >= hits[done]:
            speed += 190.0 * power[done % len(power)]
            done += 1
        speed += (-lean * 95.0 - speed * 5.5) / 60.0
        lean += speed / 60.0
        clock += 1 / 60.0
    ax = mathutils.Vector((-hx, -hz, 0)).cross(mathutils.Vector((0, 0, 1)))   # u2b: x, z Unity → -x, -y; ngả theo hướng đòn
    turn = mathutils.Matrix.Rotation(-math.radians(lean), 4, ax)
    loc = mathutils.Matrix.Translation(base.translation)
    holder.matrix_world = loc @ turn @ loc.inverted() @ base
    scarf.matrix_world = loc @ turn @ loc.inverted()
    if "--pet" in opt:
        part = os.path.join(pet_dir, "%s_%04d" % (name, f))
        mesh = json.load(open(part + ".json"))["meshes"][0]
        raw = open(part + ".bin", "rb").read()
        v = np.frombuffer(raw, np.float32, mesh["verts"] * 16, mesh["at"]).reshape(-1, 16)
        tri = np.frombuffer(raw, np.int32, mesh["subs"][0]["count"], mesh["subs"][0]["at"]).reshape(-1, 3)
        m = np.array(mesh["model"], np.float32).reshape(3, 4) if len(mesh["model"]) == 12 else np.array(mesh["model"], np.float32).reshape(4, 4)[:3]
        p = v[:, :3] @ m[:, :3].T + m[:, 3]
        p = p + np.array(dummy["pos"], np.float32)
        co = np.stack([-p[:, 0], -p[:, 2], p[:, 1]], 1)   # u2b
        if pet is None:
            me = bpy.data.meshes.new("cat")
            me.from_pydata(co.tolist(), [], tri.tolist())
            uv = me.uv_layers.new()
            idx = np.empty(len(me.loops), np.int32)
            me.loops.foreach_get("vertex_index", idx)
            uv.data.foreach_set("uv", v[idx][:, 10:12].ravel())
            me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
            me.materials.append(mat)
            t.image = bake_coat(albedo, v[:, 10:12], v[:, 12:16], tri, mesh["props"])
            pet = bpy.data.objects.new("cat", me)
            scn.collection.objects.link(pet)
        else:
            pet.data.vertices.foreach_set("co", co.astype(np.float32).ravel())
            pet.data.update()
    scn.frame_set(f)
    scn.cycles.seed = f
    png = os.path.join(out, "%s_%04d.png" % (name, f))
    scn.render.filepath = png
    bpy.ops.render.render(write_still=True)
    im = bpy.data.images.load(png)
    c = np.array(im.pixels[:], np.float32).reshape(H, W, 4)[::-1]
    zi = bpy.data.images.load(os.path.join(out, "z_%04d.exr" % f))
    z = np.array(zi.pixels[:], np.float32).reshape(H, W, -1)[::-1, :, 0]
    bpy.data.images.remove(im)
    bpy.data.images.remove(zi)
    np.concatenate([lin(c[:, :, :3]), z[:, :, None]], 2).astype(np.float32).tofile(os.path.join(out, "%s_%04d.bin" % (name, f)))
    print("[yard]", name, f, flush=True)
