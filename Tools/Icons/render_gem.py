"""
Icon Ngọc Mắt Mèo (26/12), tiền tệ mua bằng tiền thật: viên ngọc bầu dục xanh có vệt sáng dọc như con ngươi mèo, viền vàng. Dựng bằng khối cơ bản.
    blender -b --python Tools/Icons/render_gem.py -- <thư mục ra>      rồi   python3 Tools/Icons/sticker.py <thư mục ra> Assets/PawAI/Resources/UI/Icons
"""
import bpy, math, os, sys
from mathutils import Vector

OUT = sys.argv[sys.argv.index('--') + 1]
bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene


def mat(c, rough, glow, metal=0.0):
    m = bpy.data.materials.new('m')
    m.use_nodes = True
    b = m.node_tree.nodes['Principled BSDF']
    col = (*[(int(c[i:i + 2], 16) / 255) ** 2.2 for i in (1, 3, 5)], 1)
    b.inputs['Base Color'].default_value = col
    b.inputs['Roughness'].default_value = rough
    b.inputs['Metallic'].default_value = metal
    b.inputs['Emission Color' if 'Emission Color' in b.inputs else 'Emission'].default_value = col
    b.inputs['Emission Strength'].default_value = glow
    return m


def ball(scale, loc, m):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=64, ring_count=32, radius=1, location=loc)
    o = bpy.context.object
    o.scale = scale
    bpy.ops.object.shade_smooth()
    o.data.materials.append(m)


# nhìn từ -Y: x ngang, z đứng
ball((.86, .42, 1.0), (0, 0, 0), mat('#17B58C', .12, .18))
ball((.60, .30, .74), (0, -.17, 0), mat('#7BE8A8', .2, .25))
ball((.13, .16, .70), (0, -.36, 0), mat('#17402F', .3, 0))
ball((.045, .1, .50), (-.03, -.46, .06), mat('#FFF6C8', .2, .9))
ball((.10, .05, .13), (-.40, -.40, .46), mat('#FFFFFF', .2, 1.0))
bpy.ops.mesh.primitive_torus_add(major_radius=1, minor_radius=.10, major_segments=96, minor_segments=24, rotation=(math.pi / 2, 0, 0))
t = bpy.context.object
t.scale = (.90, 1.04, 1.3)
bpy.ops.object.shade_smooth()
t.data.materials.append(mat('#F2B233', .28, .12, .35))

cam = bpy.data.cameras.new('c')
cam.type, cam.ortho_scale = 'ORTHO', 2.6
co = bpy.data.objects.new('c', cam)
sc.collection.objects.link(co)
co.location, co.rotation_euler = (0, -8, 0), (math.pi / 2, math.radians(-10), 0)
sc.camera = co
for vec, e in (((-.6, -.9, .9), 2.6), ((.9, -.5, .1), .8)):
    l = bpy.data.lights.new('l', 'SUN')
    l.energy, l.angle = e, .4
    q = bpy.data.objects.new('l', l)
    sc.collection.objects.link(q)
    q.rotation_euler = Vector(vec).to_track_quat('Z', 'Y').to_euler()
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
sc.render.filepath = os.path.join(OUT, 'gem.png')
bpy.ops.render.render(write_still=True)
