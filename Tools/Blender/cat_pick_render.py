"""Hình 4 bé cho màn chọn mèo (26/12), quay như CatPickBooth: bục cỏ, phông xanh, máy FOV 24 độ. Thay cho RenderTexture khi xem màn này ngoài Unity.
  1. blender -b -P Tools/PetPreview/dump.py -- <lưới> Cat_Baby Cat_Teen
  2. dotnet run --project Tools/UiPreview -c Release -- <cảnh> catscenes [mầm..]      → <cảnh>/<mầm>_<bé>_<baby|teen>.json
  3. dotnet run --project Tools/PetPreview -c Release -- <lưới> <khung> <cảnh>/*.json
  4. blender -b -P Tools/Blender/cat_pick_render.py -- <khung> <ra> <cỡ> [tên..]
Màu lông + mắt nướng gần đúng (coat_bake.py), không có lớp lông bay. KHÔNG phải ảnh chụp Unity."""
import glob, math, os, sys
import bpy, mathutils
import numpy as np

here = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, here)
from coat_bake import bake_coat, read_pet

folder, out, size = sys.argv[sys.argv.index("--") + 1:][:3]
only = sys.argv[sys.argv.index("--") + 4:]
os.makedirs(out, exist_ok=True)
tex = os.path.join(here, "../../Assets/PawAI/Resources/ModelTextures")


def srgb(h):
    c = np.array([int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)])
    return tuple(np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)) + (1.0,)


def flat(name, color, rough=0.9):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = color
    b.inputs["Roughness"].default_value = rough
    return m


bpy.ops.wm.read_factory_settings(use_empty=True)
scn = bpy.context.scene
scn.render.engine = 'CYCLES'
scn.cycles.samples = 40
scn.cycles.max_bounces = 3
scn.cycles.use_denoising = False
scn.view_settings.view_transform = 'Standard'
scn.render.resolution_x = scn.render.resolution_y = int(size)
w = scn.world = bpy.data.worlds.new("w")
w.use_nodes = True
nt = w.node_tree   # máy thấy phông trơn, bé nhận ánh trời dịu
bg = nt.nodes["Background"]
bg.inputs[0].default_value = (0.62, 0.74, 0.9, 1)
bg.inputs[1].default_value = 0.75
back = nt.nodes.new("ShaderNodeBackground")
back.inputs[0].default_value = srgb("#A9C9B0")
path, mixer = nt.nodes.new("ShaderNodeLightPath"), nt.nodes.new("ShaderNodeMixShader")
nt.links.new(path.outputs["Is Camera Ray"], mixer.inputs[0])
nt.links.new(bg.outputs[0], mixer.inputs[1])
nt.links.new(back.outputs[0], mixer.inputs[2])
nt.links.new(mixer.outputs[0], nt.nodes["World Output"].inputs[0])
sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", 'SUN'))
sun.data.energy, sun.data.angle, sun.data.color = 3.1, math.radians(3), (1, 0.95, 0.86)
sun.rotation_euler = mathutils.Vector((-0.5, 0.62, -0.85)).to_track_quat('-Z', 'Y').to_euler()
scn.collection.objects.link(sun)
for r, z, h, c in ((0.71, -0.09, 0.15, "#C79A64"), (0.67, -0.03, 0.06, "#8DB56C")):
    bpy.ops.mesh.primitive_cylinder_add(radius=r, depth=h, location=(0, 0, z), vertices=96)
    bpy.context.object.data.materials.append(flat(c, srgb(c)))
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
scn.collection.objects.link(cam)
scn.camera = cam
cam.data.angle = math.radians(24)

for part in sorted(glob.glob(os.path.join(folder, "*.json"))):
    name = os.path.splitext(os.path.basename(part))[0]
    if only and name not in only:
        continue
    teen = name.endswith("teen")
    v, tri, m, props = read_pet(os.path.join(folder, name))
    p = v[:, :3] @ m[:, :3].T + m[:, 3]
    co = np.stack([p[:, 0], p[:, 2], p[:, 1]], 1)   # Unity (máy ở −Z) → Blender (máy ở −Y); đổi tay thì đảo chiều mặt
    me = bpy.data.meshes.new(name)
    me.from_pydata(co.tolist(), [], tri[:, ::-1].tolist())
    uv = me.uv_layers.new()
    idx = np.empty(len(me.loops), np.int32)
    me.loops.foreach_get("vertex_index", idx)
    uv.data.foreach_set("uv", v[idx][:, 10:12].ravel())
    me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
    mat = flat("cat", (1, 1, 1, 1), 0.72)
    b = mat.node_tree.nodes["Principled BSDF"]
    if "Sheen Weight" in b.inputs:
        b.inputs["Sheen Weight"].default_value = 0.25   # viền lông tơ
    t = mat.node_tree.nodes.new("ShaderNodeTexImage")
    t.image = bake_coat(os.path.join(tex, "Cat_%s_Albedo.jpg" % ("Teen" if teen else "Baby")), v[:, 10:12], v[:, 12:16], tri, props, 1536 if int(size) > 500 else 1024)
    mat.node_tree.links.new(t.outputs[0], b.inputs["Base Color"])
    me.materials.append(mat)
    pet = bpy.data.objects.new(name, me)
    scn.collection.objects.link(pet)
    radius, mid = (0.62, 0.37) if teen else (0.56, 0.32)   # Baby: như CatPickBooth.Radius, Middle; Teen chỉ để kiểm hình
    look = mathutils.Vector((0, 0, mid))
    for tail, k, px in (("", 1.0, int(size)), ("_o", 0.84, min(int(size), 288))):   # khung to, ô nhỏ
        cam.location = look + mathutils.Vector((0, -1, 0.2)).normalized() * (radius * k / math.tan(math.radians(12)))
        cam.rotation_euler = (look - cam.location).to_track_quat('-Z', 'Y').to_euler()
        scn.render.resolution_x = scn.render.resolution_y = px
        scn.render.filepath = os.path.join(out, name + tail + ".png")
        bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(pet)
    print("[cat]", name, flush=True)
