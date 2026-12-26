"""
Icon đá chọn hệ (26/12): viên đá mài nhiều mặt, 5 màu của 5 hệ chia quanh thân, dựng bằng khối cơ bản nên không cần model.
    blender -b --python Tools/Icons/render_stone.py -- <thư mục ra>      rồi   python3 Tools/Icons/sticker.py <thư mục ra> Assets/PawAI/Resources/UI/Icons
"""
import bpy, math, os, sys
from mathutils import Vector, Matrix

OUT = sys.argv[sys.argv.index('--') + 1]
bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene


def mat(c, rough, glow):
    m = bpy.data.materials.new('m')
    m.use_nodes = True
    b = m.node_tree.nodes['Principled BSDF']
    col = (*[(int(c[i:i + 2], 16) / 255) ** 2.2 for i in (1, 3, 5)], 1)
    b.inputs['Base Color'].default_value = col
    b.inputs['Roughness'].default_value = rough
    b.inputs['Emission Color' if 'Emission Color' in b.inputs else 'Emission'].default_value = col
    b.inputs['Emission Strength'].default_value = glow
    return m


# Lửa, Nước, Ánh sáng, Thép, Bóng tối: đủ 5 màu ở nửa trước, lặp lại ở nửa sau
mats = [mat(c, .22, .1) for c in ('#F2511F', '#1B86E8', '#FFB81C', '#8DA4BC', '#7437CC')] + [mat('#FFE3A3', .2, .1)]
N, v, f, mi = 10, [], [], []


def ring(r, z, off=0.0):
    s = len(v)
    for i in range(N):
        a = (i + off) / N * math.tau
        v.append((r * math.cos(a), r * math.sin(a), z))
    return s


a, b = ring(.52, .86), ring(1.0, .34)
v.append((0, 0, -1.1))
tip = len(v) - 1
f.append(tuple(a + i for i in range(N)))
mi.append(5)
for i in range(N):
    j = (i + 1) % N
    f += [(a + i, b + i, b + j, a + j), (b + i, tip, b + j)]
    mi += [i % 5, i % 5]
me = bpy.data.meshes.new('gem')
me.from_pydata(v, [], f)
me.update()
o = bpy.data.objects.new('gem', me)
sc.collection.objects.link(o)
for m in mats:
    me.materials.append(m)
for p, k in zip(me.polygons, mi):
    p.material_index = k
bv = o.modifiers.new('b', 'BEVEL')
bv.width, bv.segments = .03, 3
o.rotation_euler = (0, math.radians(8), 0)

pitch = math.radians(22)
d = Vector((0, -math.cos(pitch), math.sin(pitch)))
R = d.to_track_quat('Z', 'Y').to_matrix()
cam = bpy.data.cameras.new('c')
cam.type, cam.ortho_scale = 'ORTHO', 2.5
co = bpy.data.objects.new('c', cam)
sc.collection.objects.link(co)
co.matrix_world = Matrix.Translation(d * 8) @ R.to_4x4()
sc.camera = co
for vec, e, col in (((-.6, .9, .8), 2.4, (1, .97, .9)), ((.9, .1, .5), .7, (1, .92, .85))):
    l = bpy.data.lights.new('l', 'SUN')
    l.energy, l.angle, l.color = e, .4, col
    q = bpy.data.objects.new('l', l)
    sc.collection.objects.link(q)
    q.rotation_euler = (R @ Vector(vec)).to_track_quat('Z', 'Y').to_euler()
w = bpy.data.worlds.new('w')
w.use_nodes = True
bg = w.node_tree.nodes['Background'].inputs
bg[0].default_value, bg[1].default_value = (1, .97, .92, 1), .6
sc.world = w
sc.render.engine = 'CYCLES'
sc.cycles.samples, sc.cycles.use_denoising = 48, False
sc.render.film_transparent = True
sc.view_settings.view_transform = 'Standard'
sc.render.resolution_x = sc.render.resolution_y = 480
sc.render.image_settings.color_mode = 'RGBA'
sc.render.filepath = os.path.join(OUT, 'stone.png')
bpy.ops.render.render(write_still=True)
