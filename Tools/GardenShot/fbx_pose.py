# -*- coding: utf-8 -*-
"""Dáng mẫu của bé cho ảnh xem thử (Raster không chạy khung xương): bẻ xương Cat_Teen bằng Blender rồi ghi như fbx_blender.py, tên Posed/<dáng>.
    blender -b -P Tools/GardenShot/fbx_pose.py -- <thư mục model>
Chỉ để ảnh xem thử dễ hiểu; trong game dáng do ProceduralCat tính."""
import bpy, math, os, sys
from mathutils import Matrix, Vector

out = sys.argv[sys.argv.index("--") + 1:][0]
here = os.path.dirname(os.path.abspath(__file__))
res = os.path.join(here, "../../Assets/PawAI/Resources")

# mỗi dáng: (hạ thân, [(xương, độ quanh trục ngang: dương = chúi tới, [trục khác, độ])...]); xương cha trước
FRONT, HIND = ("leg_fl", "leg_fr"), ("leg_bl", "leg_br")


def legs(names, up, low, foot=0):
    return [(n, up) for n in names] + [(n + "_lower", low) for n in names] + ([(n + ("_foot" if n in FRONT else "_hock"), foot) for n in names] if foot else [])


POSES = {
    "sit": (0.165, [("body", -25)] + legs(FRONT, 24, 0) + legs(HIND, -62, 84) + [("neck", 22), ("tail_0", -48), ("tail_1", -30), ("tail_2", -30), ("tail_3", -10)]),
    "belly": (0.235, legs(FRONT, -80, 76) + legs(HIND, -72, 70) + [("neck", -6), ("tail_0", -42), ("tail_1", -35), ("tail_2", -25)]),
    "sleep": (0.235, legs(FRONT, -80, 76) + legs(HIND, -72, 70) + [("neck", 34), ("head", 14), ("tail_0", -42), ("tail_1", -35), ("tail_2", -25)]),
    "walk": (0.01, [("leg_fl", -24), ("leg_fr", 20), ("leg_bl", 22), ("leg_br", -22), ("leg_fl_lower", 22), ("leg_br_lower", 26), ("neck", 3)]),
    "run": (0.0, [("body", -6), ("leg_fl", -52), ("leg_fr", -38), ("leg_bl", 44), ("leg_br", 32), ("leg_fl_lower", 20), ("leg_bl_lower", 10), ("neck", 8), ("tail_0", -25), ("tail_1", -20)]),
    "lick": (0.0, [("waist", 6), ("neck", 20), ("head", 16), ("leg_fl", -8)]),
    "sing": (0.165, [("body", -25)] + legs(FRONT, 24, 0) + legs(HIND, -62, 84) + [("neck", -8), ("head", -24), ("jaw", 22), ("tail_0", -48), ("tail_1", -30), ("tail_2", -30)]),
    "bow": (0.0, [("body", 15), ("leg_bl", -15), ("leg_br", -15), ("leg_fl", -58), ("leg_fr", -58), ("leg_fl_lower", 34), ("leg_fr_lower", 34), ("neck", -24)]),
    "paw": (0.0, [("waist", 4), ("neck", 14), ("leg_fl", -48), ("leg_fl_lower", 30)]),
}

src = open(os.path.join(here, "fbx_blender.py"), encoding="utf-8").read()
body = src[src.index("    blob, nodes = bytearray(), []"):]   # phần ghi lưới dùng chung
body = "\n".join(l[4:] if l.startswith("    ") else l for l in body.splitlines())
import json
import numpy as np


def conv(a):
    return np.stack([-a[:, 0], a[:, 2], -a[:, 1]], 1)


for pose, (drop, turns) in POSES.items():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=os.path.join(res, "Pets/Species/Cat_Teen.fbx"), use_anim=False)
    arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
    W = arm.matrix_world.copy()

    def world(bone, m):
        pb = arm.pose.bones[bone]
        pb.matrix = W.inverted() @ m @ W @ pb.matrix
        bpy.context.view_layer.update()

    if drop:
        world("body", Matrix.Translation((0, 0, -drop)))
    for name, deg in turns:
        at = W @ arm.pose.bones[name].head
        world(name, Matrix.Translation(at) @ Matrix.Rotation(math.radians(deg), 4, "X") @ Matrix.Translation(-at))
    dst, name = os.path.join(out, "Posed__" + pose), "Posed/" + pose
    exec(body)
