"""
Hình ô vuông "Leo tháp" (Resources/UI/Tiles/tower.png): đúng lưới tháp game dựng, nhìn từ chân lên.
  1. dotnet run --project Tools/TowerPreview -c Release -- <thư mục> map14_14
  2. blender -b --python Tools/Icons/render_tower_tile.py -- <thư mục>/map14_14 <file ra .png>
"""
import bpy, sys, json, math, os
import numpy as np
from mathutils import Vector
SRC, OUT = sys.argv[sys.argv.index('--') + 1:][:2]
info, raw = json.load(open(SRC + '.json')), open(SRC + '.bin', 'rb').read()
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene

def material(kind):
    m = bpy.data.materials.new(kind); m.use_nodes = True; n = m.node_tree; a = n.nodes.new('ShaderNodeAttribute'); a.attribute_name = 'Col'
    if kind == 'glow':
        n.nodes.remove(n.nodes['Principled BSDF']); e = n.nodes.new('ShaderNodeEmission'); t = n.nodes.new('ShaderNodeBsdfTransparent'); add = n.nodes.new('ShaderNodeAddShader')
        mul = n.nodes.new('ShaderNodeMath'); mul.operation = 'MULTIPLY'; mul.inputs[1].default_value = .5
        n.links.new(a.outputs['Color'], e.inputs[0]); n.links.new(a.outputs['Alpha'], mul.inputs[0]); n.links.new(mul.outputs[0], e.inputs[1])
        n.links.new(t.outputs[0], add.inputs[0]); n.links.new(e.outputs[0], add.inputs[1]); n.links.new(add.outputs[0], n.nodes['Material Output'].inputs[0])
        return m
    b = n.nodes['Principled BSDF']; b.inputs['Roughness'].default_value = .85; n.links.new(a.outputs['Color'], b.inputs['Base Color'])
    return m
stone, glow = material('stone'), material('glow')
for mesh in info['meshes']:
    kinds = {s['mat'] for s in mesh['subs']}
    if not kinds & {'Arena', 'ArenaCloth'}: continue
    v = np.frombuffer(raw, np.float32, mesh['verts'] * 16, mesh['at']).reshape(-1, 16)
    tri = np.concatenate([np.frombuffer(raw, np.int32, s['count'], s['at']) for s in mesh['subs']]).reshape(-1, 3)
    m = np.array(mesh['model'], np.float32).reshape(4, 4, order='F') if len(mesh['model']) == 16 else np.eye(4)
    p = (np.c_[v[:, :3], np.ones(len(v))] @ m.T)[:, :3]
    me = bpy.data.meshes.new(mesh['name']); me.from_pydata(np.stack([-p[:, 0], -p[:, 2], p[:, 1]], 1).tolist(), [], tri.tolist())
    c = me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT'); c.data.foreach_set('color', np.c_[np.clip(v[:, 6:9], 0, 1), np.ones(len(v))].astype(np.float32).ravel())
    o = bpy.data.objects.new(mesh['name'], me); me.materials.append(stone); sc.collection.objects.link(o)
print('##', [(round(min(v), 1), round(max(v), 1)) for v in zip(*[(o.matrix_world @ Vector(q)) for o in sc.objects if not o.name.endswith('Far') for q in o.bound_box])])
w = bpy.data.worlds.new('w'); w.use_nodes = True; sc.world = w; n = w.node_tree
tc = n.nodes.new('ShaderNodeTexCoord'); sep = n.nodes.new('ShaderNodeSeparateXYZ'); r = n.nodes.new('ShaderNodeValToRGB')
r.color_ramp.elements[0].color = (.98, .78, .5, 1); r.color_ramp.elements[1].color = (.2, .46, .85, 1); r.color_ramp.elements[0].position = .0; r.color_ramp.elements[1].position = .55
n.links.new(tc.outputs['Generated'], sep.inputs[0]); n.links.new(sep.outputs[2], r.inputs[0]); n.links.new(r.outputs[0], n.nodes['Background'].inputs[0]); n.nodes['Background'].inputs[1].default_value = .95
eye, at, fov = json.loads(os.environ.get('CAM', '[[10.8,12,10.8],[-0.4,20,0],64]'))
b = lambda q: Vector((-q[0], -q[2], q[1]))
def sun(d, e, col): l = bpy.data.lights.new('l', 'SUN'); l.energy = e; l.angle = .08; l.color = col; o = bpy.data.objects.new('l', l); o.rotation_euler = b(d).to_track_quat('Z', 'Y').to_euler(); sc.collection.objects.link(o)
sun((.95, .62, .1), 4.2, (1, .9, .72)); sun((-.3, .4, .9), .7, (.65, .8, 1))
cam = bpy.data.cameras.new('c'); cam.sensor_fit = 'VERTICAL'; cam.angle_y = math.radians(fov); cam.clip_end = 900; co = bpy.data.objects.new('c', cam); sc.collection.objects.link(co)
co.location = b(eye); co.rotation_euler = (b(at) - b(eye)).to_track_quat('-Z', 'Y').to_euler(); sc.camera = co
sc.render.engine = 'CYCLES'; sc.cycles.samples = int(os.environ.get('SPP', '48')); sc.cycles.use_denoising = False; sc.view_settings.view_transform = 'Standard'
sc.view_layers[0].use_pass_mist = True; w.mist_settings.start = 26; w.mist_settings.depth = 110
sc.use_nodes = True; t = sc.node_tree; rl = [x for x in t.nodes if x.type == 'R_LAYERS'][0]; cp = [x for x in t.nodes if x.type == 'COMPOSITE'][0]
mx = t.nodes.new('CompositorNodeMixRGB'); mx.inputs[2].default_value = (.82, .72, .62, 1); ml = t.nodes.new('CompositorNodeMath'); ml.operation = 'MULTIPLY'; ml.inputs[1].default_value = .75
# trời (mist = 1) giữ nguyên màu: chỉ phủ sương lên vật
al = t.nodes.new('CompositorNodeMath'); al.operation = 'MULTIPLY'; sc.render.film_transparent = False
t.links.new(rl.outputs['Mist'], ml.inputs[0]); lt = t.nodes.new('CompositorNodeMath'); lt.operation = 'LESS_THAN'; lt.inputs[1].default_value = .999
t.links.new(rl.outputs['Mist'], lt.inputs[0]); t.links.new(ml.outputs[0], al.inputs[0]); t.links.new(lt.outputs[0], al.inputs[1])
t.links.new(al.outputs[0], mx.inputs[0]); t.links.new(rl.outputs['Image'], mx.inputs[1]); t.links.new(mx.outputs[0], cp.inputs[0])
sc.render.resolution_x, sc.render.resolution_y = 768, 680; sc.render.filepath = OUT; bpy.ops.render.render(write_still=True)
