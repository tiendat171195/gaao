"""
Hình ô vuông "1vs1" (Resources/UI/Tiles/duel.png): bé hệ Lửa và bé hệ Nước lao vào nhau trước cổng thi đấu trong vườn.
  1. Tools/GardenPreview → <vườn>;  2. Tools/PetPreview (cảnh có film) → <khung>/<tên>_0000.json + .bin của 2 bé
  3. blender -b --python Tools/Icons/render_duel_tile.py -- <vườn> <khung bé trái> <ảnh màu> <khung bé phải> <ảnh màu> <file ra .png>
"""
import json, math, os, sys
import bpy
import numpy as np
here = os.path.dirname(os.path.abspath(__file__)); kit = os.path.join(here, '../Blender'); sys.path.insert(0, kit)
from coat_bake import bake_coat, read_pet
code = open(os.path.join(kit, 'garden_render.py'), encoding='utf-8').read(); exec(compile(code[:code.rindex('\nmain()')], 'garden_render', 'exec'))
folder, A, TA, B, TB, OUT = sys.argv[sys.argv.index('--') + 1:][:6]
info = json.load(open(os.path.join(folder, 'scene.json'), encoding='utf-8')); clear(); scn = bpy.context.scene
scn.render.engine = 'CYCLES'; scn.cycles.samples = int(os.environ.get('SPP', '48')); scn.cycles.use_denoising = False
scn.view_settings.view_transform = 'Standard'; scn.view_settings.look = 'Medium Contrast'; scn.view_settings.exposure = .55
setup_world(scn, info['fog'], info['sun']); setup_sun(scn, info['sun'])
mats = {'terrain': mat_terrain(folder), 'solid': mat_solid(folder), 'foliage': mat_foliage(folder), 'grass': mat_grass(), 'water': mat_water(), 'glow': mat_glow()}
for k, mat in mats.items(): import_ply(folder, k, mat, smooth=True)
add_models([m for m in info['models'] if m['slot'] != 'Dummy_0']); setup_compositor(scn, info['fog'])
gate = next(m for m in info['models'] if m['slot'] == 'ArenaGate')['pos']

def cat(part, albedo, off, yaw):
    v, tri, m, props = read_pet(part); p = v[:, :3] @ m[:, :3].T + m[:, 3]
    c = (p.min(0) + p.max(0)) / 2; p = p - [c[0], 0, c[2]]; a = math.radians(yaw); s, k = math.sin(a), math.cos(a)
    p = np.stack([p[:, 0] * k + p[:, 2] * s, p[:, 1], -p[:, 0] * s + p[:, 2] * k], 1) * 1.15 + np.array(gate) + off
    me = bpy.data.meshes.new('cat'); me.from_pydata(np.stack([-p[:, 0], -p[:, 2], p[:, 1]], 1).tolist(), [], tri.tolist())
    uv = me.uv_layers.new(); idx = np.empty(len(me.loops), np.int32); me.loops.foreach_get('vertex_index', idx); uv.data.foreach_set('uv', v[idx][:, 10:12].ravel())
    me.polygons.foreach_set('use_smooth', [True] * len(me.polygons)); mt = bpy.data.materials.new('cat'); mt.use_nodes = True; n = mt.node_tree
    i = n.nodes.new('ShaderNodeTexImage'); i.image = bake_coat(albedo, v[:, 10:12], v[:, 12:16], tri, props); b = n.nodes['Principled BSDF']; b.inputs['Roughness'].default_value = .75
    n.links.new(i.outputs[0], b.inputs['Base Color']); me.materials.append(mt); o = bpy.data.objects.new('cat', me); scn.collection.objects.link(o)
pose = json.loads(os.environ.get('POSE', '[[-0.68,0.1,-2.7,172],[0.6,0.1,-2.7,-108]]'))
cat(A, TA, pose[0][:3], pose[0][3]); cat(B, TB, pose[1][:3], pose[1][3])
eye, at, fov = json.loads(os.environ.get('CAM', '[[0,0.98,-6.4],[0,1.0,-2.7],33]'))
c = bpy.data.objects.new('c', bpy.data.cameras.new('c')); scn.collection.objects.link(c); scn.camera = c; c.data.clip_end = 600; c.data.sensor_fit = 'VERTICAL'; c.data.angle_y = math.radians(fov)
e, t = (mathutils.Vector(u2b([q[k] + gate[k] for k in range(3)])) for q in (eye, at)); c.location = e; c.rotation_euler = (t - e).to_track_quat('-Z', 'Y').to_euler()
scn.render.resolution_x, scn.render.resolution_y = 768, 680; scn.render.filepath = OUT; bpy.ops.render.render(write_still=True)
