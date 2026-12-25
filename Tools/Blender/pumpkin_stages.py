"""Các dáng bí ngô còn thiếu (25/12, 7 giai đoạn lớn), làm từ model có sẵn, không gen thêm:
  Crop_Pumpkin_Young = Crop_Pumpkin bỏ bông hoa vàng (cây con / cây lớn);
  Crop_Pumpkin_Fruit = Crop_Pumpkin_Ripe với quả nhỏ lại, vỏ còn xanh (quả non).
Chạy: blender -b --factory-startup -P Tools/Blender/pumpkin_stages.py"""
import os
import shutil

import bpy
import bmesh
import numpy as np

RES = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'PawAI', 'Resources')
TEX = os.path.join(RES, 'ModelTextures')


def load(name):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=os.path.join(RES, 'Garden/Props', name + '.fbx'))
    image = bpy.data.images.load(os.path.join(TEX, name + '_Albedo.jpg'))
    w, h = image.size
    return next(o for o in bpy.data.objects if o.type == 'MESH'), image, np.array(image.pixels[:]).reshape(h, w, 4)


def face_colours(me, px):
    h, w = px.shape[:2]
    uv = me.uv_layers[0].data
    out = []
    for poly in me.polygons:
        u = np.array([uv[i].uv[:] for i in poly.loop_indices])
        u = np.vstack([u, u.mean(0), (u[:1] + u[1:2]) / 2, (u[1:2] + u[2:3]) / 2])
        out.append(px[np.clip((u[:, 1] * h).astype(int), 0, h - 1), np.clip((u[:, 0] * w).astype(int), 0, w - 1), :3].mean(0))
    return np.array(out)


def export(ob, name):
    ob.name = ob.data.name = name
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.fbx(filepath=os.path.join(RES, 'Garden/Props', name + '.fbx'), use_selection=True, object_types={'MESH'}, apply_unit_scale=True,
                             apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', bake_space_transform=False, path_mode='STRIP', add_leaf_bones=False, bake_anim=False)


def young():
    ob, _, px = load('Crop_Pumpkin')
    me = ob.data
    c = face_colours(me, px)
    at = np.array([p.center[:] for p in me.polygons])
    gone = (c[:, 0] > 0.6) & (c[:, 2] < 0.42) & (c[:, 0] > c[:, 1] * 1.08)
    mid = np.median(at[gone], 0)
    gone |= (np.linalg.norm(at - mid, axis=1) < 0.085) & (c[:, 1] < c[:, 0] * 1.02)   # viền tối / nhụy của hoa
    bm = bmesh.new()
    bm.from_mesh(me)
    bm.faces.ensure_lookup_table()
    bmesh.ops.delete(bm, geom=[bm.faces[i] for i in np.where(gone)[0]], context='FACES')
    bm.to_mesh(me)
    bm.free()
    print('Young: xóa', gone.sum(), 'mặt hoa, còn', len(me.polygons))
    shutil.copyfile(os.path.join(TEX, 'Crop_Pumpkin_Albedo.jpg'), os.path.join(TEX, 'Crop_Pumpkin_Young_Albedo.jpg'))
    export(ob, 'Crop_Pumpkin_Young')


def fruit(scale=0.62):
    ob, image, px = load('Crop_Pumpkin_Ripe')
    me = ob.data
    h, w = px.shape[:2]
    c = face_colours(me, px)
    at = np.array([p.center[:] for p in me.polygons])
    orange = (c[:, 0] > 0.45) & (c[:, 2] < 0.45) & (c[:, 0] > c[:, 1] * 1.2)
    mid = np.median(at[orange], 0)
    pump = orange & (np.linalg.norm(at - mid, axis=1) < 0.2)
    lo, hi = at[pump].min(0), at[pump].max(0)
    top = (np.abs(at[:, 0] - mid[0]) < 0.05) & (np.abs(at[:, 1] - mid[1]) < 0.06) & (at[:, 2] > hi[2] - 0.03)   # cuống quả đi theo quả
    ids = sorted({v for i in np.where(pump | top)[0] for v in me.polygons[i].vertices})
    base = np.array([(lo[0] + hi[0]) / 2, (lo[1] + hi[1]) / 2, lo[2]])
    for v in ids:
        q = me.vertices[v]
        q.co = base + (np.array(q.co[:]) - base) * scale
    mask = np.zeros((h, w), bool)   # chỉ đổi màu phần ảnh của quả (nụ hoa cam bên cạnh giữ nguyên)
    uv = me.uv_layers[0].data
    for i in np.where(pump)[0]:
        t = np.array([uv[k].uv[:] for k in me.polygons[i].loop_indices]) * [w, h]
        x0, y0 = np.floor(t.min(0)).astype(int) - 2
        x1, y1 = np.ceil(t.max(0)).astype(int) + 3
        mask[max(0, y0):y1, max(0, x0):x1] = True
    rgb = px[:, :, :3]
    lum = rgb @ np.array([0.3, 0.59, 0.11])
    amber = np.clip((rgb[:, :, 0] - rgb[:, :, 1] * 1.05) * 6, 0, 1) * mask
    k = np.clip(lum / 0.62, 0, 1.25)[:, :, None]
    green = np.array([0.45, 0.66, 0.24]) * k * (0.62 + 0.38 * k)
    px[:, :, :3] = rgb * (1 - amber[:, :, None]) + np.clip(green, 0, 1) * amber[:, :, None]
    image.pixels.foreach_set(px.astype(np.float32).ravel())
    image.filepath_raw = os.path.join(TEX, 'Crop_Pumpkin_Fruit_Albedo.jpg')
    image.file_format = 'JPEG'
    image.save(quality=88)
    print('Fruit: quả', pump.sum(), 'mặt, nhỏ lại', scale)
    export(ob, 'Crop_Pumpkin_Fruit')


young()
fruit()
