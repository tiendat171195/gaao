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
sys.path.insert(0, here)
from coat_bake import bake_coat, lin, read_pet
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
        v, tri, m, props = read_pet(part)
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
            t.image = bake_coat(albedo, v[:, 10:12], v[:, 12:16], tri, props)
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
