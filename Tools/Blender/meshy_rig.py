"""Phase 22 — gắn xương 4 chân cho model Meshy (GLB / FBX / OBJ) rồi xuất FBX cho Unity.

Chạy (đứng ở gốc repo):
    blender -b --factory-startup --python Tools/Blender/meshy_rig.py -- <vào.glb> <ra.fbx> [tuỳ chọn]

Tuỳ chọn:
    --stage Baby|Child|Teen|Adult|Ultimate   cỡ chuẩn theo giai đoạn (cao nhất kể cả tai = 0.90 m × hệ số giai đoạn)
    --height <m>        đặt thẳng chiều cao (bỏ qua --stage)
    --tris <n>          giảm còn khoảng n tam giác (mặc định 14000, 0 = giữ nguyên)
    --facing auto|+z|-z|+x|-x   hướng đầu trong toạ độ Unity của file vào (mặc định auto: đầu là phía nhiều lưới hơn ở trên cao)
    --preview <ảnh.png> ảnh kiểm tra: 3 góc nhìn, khớp xương là chấm màu, kèm 1 tư thế thử (chân bước, đầu ngoái, đuôi vẫy)
    --json <file.json>  ghi toạ độ khớp đã dò
    --tex <px>          cạnh lớn nhất texture màu khi xuất (mặc định 2048; game chỉ dùng texture màu, bỏ normal / metallic)
    --keep-underside    không sửa vùng tối dưới bụng (mặc định sửa: tool gen 3D hay tô tối chỗ ảnh không thấy, lộ ra khi chân bước)

Model ra: 1 mesh da liền + Armature, xương đúng TÊN CHUẨN như thân tự dựng (Docs/SPECIES_SPEC.md mục 9):
root, body, waist, chest, neck, head, jaw, ear_l/r(+_tip), leg_fl/fr(_lower, _foot), leg_bl/br(_lower, _hock, _foot),
tail_0..tail_5 và các socket_*. Trọng số da tự tính theo vùng (chân chỉ ăn xương chân bên đó, đầu chỉ ăn đầu / hàm / tai…).
Dò khớp bằng hình học: chân = các cụm đỉnh dưới bụng, đầu = khối lớn phía trước trên lưng, đuôi = đường đi trên lưới sau mông.
Dòng `RIG_OK` là xong; `RIG_WARN` là chỗ nên xem lại bằng ảnh --preview.
"""
import bpy
import bmesh
import heapq
import json
import math
import os
import sys
from mathutils import Vector, Matrix, kdtree

import numpy as np

STAGE = {"Baby": 0.72, "Child": 0.84, "Teen": 0.94, "Adult": 1.0, "Ultimate": 1.08}
ADULT_HEIGHT = 0.90

# Unity (x, y, z) <-> Blender khi xuất FBX với axis_forward='-Z', axis_up='Y' (giống species_kit.py)
M_U2B = Matrix(((-1, 0, 0, 0), (0, 0, -1, 0), (0, 1, 0, 0), (0, 0, 0, 1)))


def u2b(v):
    return Vector((-v[0], -v[2], v[1]))


def b2u_np(a):
    return np.stack([-a[:, 0], a[:, 2], -a[:, 1]], axis=1)


def warn(msg):
    print("RIG_WARN", msg)


def parse():
    a = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if len(a) < 2:
        raise SystemExit("cần: <vào> <ra.fbx> [tuỳ chọn]")
    o = {"in": a[0], "out": a[1], "stage": "Adult", "height": None, "tris": 14000, "facing": "auto", "preview": None, "json": None,
         "unity_ply": False, "tex": 2048, "underside": True, "voxel": 300}
    i = 2
    while i < len(a):
        k = a[i]
        if k in ("--unity-ply", "--keep-underside", "--no-rebuild"):
            if k == "--unity-ply":
                o["unity_ply"] = True
            elif k == "--keep-underside":
                o["underside"] = False
            else:
                o["voxel"] = 0
            i += 1
            continue
        if k == "--voxel":
            o["voxel"] = int(a[i + 1])
            i += 2
            continue
        v = a[i + 1]
        i += 2
        if k == "--stage":
            o["stage"] = v
        elif k == "--height":
            o["height"] = float(v)
        elif k == "--tris":
            o["tris"] = int(v)
        elif k == "--facing":
            o["facing"] = v
        elif k == "--preview":
            o["preview"] = v
        elif k == "--json":
            o["json"] = v
        elif k == "--tex":
            o["tex"] = int(v)
    if o["height"] is None:
        o["height"] = ADULT_HEIGHT * STAGE.get(o["stage"], 1.0)
    return o


# ---------------------------------------------------------------- nạp + chuẩn hoá

def load(o):
    for ob in list(bpy.data.objects):
        bpy.data.objects.remove(ob, do_unlink=True)
    p = o["in"].lower()
    if p.endswith(".glb") or p.endswith(".gltf"):
        bpy.ops.import_scene.gltf(filepath=o["in"])
    elif p.endswith(".fbx"):
        bpy.ops.import_scene.fbx(filepath=o["in"])
    elif p.endswith(".obj"):
        bpy.ops.wm.obj_import(filepath=o["in"])
    elif p.endswith(".ply"):
        bpy.ops.wm.ply_import(filepath=o["in"])
    else:
        raise SystemExit("định dạng không hỗ trợ: " + o["in"])
    meshes = [ob for ob in bpy.data.objects if ob.type == 'MESH']
    if not meshes:
        raise SystemExit("file không có mesh")
    for ob in list(bpy.data.objects):
        if ob.type != 'MESH':
            for c in ob.children:
                m = c.matrix_world.copy()
                c.parent = None
                c.matrix_world = m
    for ob in list(bpy.data.objects):
        if ob.type != 'MESH':
            bpy.data.objects.remove(ob, do_unlink=True)
    bpy.ops.object.select_all(action='DESELECT')
    for ob in meshes:
        ob.select_set(True)
        for mod in list(ob.modifiers):
            ob.modifiers.remove(mod)
        if ob.data.shape_keys:
            ob.shape_key_clear()
    bpy.context.view_layer.objects.active = meshes[0]
    if len(meshes) > 1:
        bpy.ops.object.join()
    ob = bpy.context.view_layer.objects.active
    ob.name = "Body"
    if ob.data.users > 1:
        ob.data = ob.data.copy()
    ob.data.name = "Body"
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    if o["unity_ply"]:
        ob.data.transform(M_U2B)
        ob.data.flip_normals()
    # gộp đỉnh trùng (glTF tách đỉnh theo đường cắt UV / pháp tuyến): lưới liền để đi trên cạnh và để da không nứt khi uốn
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    size = max(ob.dimensions) or 1.0
    before = len(bm.verts)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5 * size)
    bm.to_mesh(ob.data)
    bm.free()
    for p in ob.data.polygons:
        p.use_smooth = True
    print("WELD", before, "->", len(ob.data.vertices))
    clean_parts(ob)
    # vá lỗ nhỏ + quay pháp tuyến ra ngoài (lưới retopo hay có vài mặt lật, lên màn hình thành chấm đen / lỗ)
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    nb = sum(1 for e in bm.edges if e.is_boundary)
    if nb:
        bmesh.ops.holes_fill(bm, edges=[e for e in bm.edges if e.is_boundary], sides=0)
        bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    nb2 = sum(1 for e in bm.edges if e.is_boundary)
    bm.to_mesh(ob.data)
    bm.free()
    print("FIX cạnh hở", nb, "->", nb2)
    return ob


def clean_parts(ob):
    """Bỏ mảnh rời thừa: mảnh nằm TRONG thân (Hunyuan hay để khối rác bên trong: phí tam giác, làm hỏng dò đuôi, lòi ra khi uốn)
    và mảnh nhỏ lơ lửng cách xa thân. Giữ mảnh dính sát mặt thân (mắt, sừng rời)."""
    from mathutils.bvhtree import BVHTree
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    bm.verts.ensure_lookup_table()
    seen = np.zeros(len(bm.verts), dtype=bool)
    parts = []
    for v in bm.verts:
        if seen[v.index]:
            continue
        st, idx = [v], []
        seen[v.index] = True
        while st:
            x = st.pop()
            idx.append(x.index)
            for e in x.link_edges:
                y = e.other_vert(x)
                if not seen[y.index]:
                    seen[y.index] = True
                    st.append(y)
        parts.append(idx)
    if len(parts) < 2:
        bm.free()
        return
    parts.sort(key=len, reverse=True)
    main = set(parts[0])
    faces = [f for f in bm.faces if f.verts[0].index in main]
    vmap = {}
    co = []
    tris = []
    for f in faces:
        ids = []
        for v in f.verts:
            if v.index not in vmap:
                vmap[v.index] = len(co)
                co.append(v.co.copy())
            ids.append(vmap[v.index])
        tris.append(ids)
    tree = BVHTree.FromPolygons(co, tris)
    size = max(ob.dimensions) or 1.0
    dirs = [Vector((1, 0.013, 0.007)).normalized(), Vector((-0.011, 1, 0.017)).normalized(), Vector((0.009, -0.015, -1)).normalized()]

    def inside(p):
        votes = 0
        for d in dirs:
            hits, o = 0, p.copy()
            for _ in range(64):
                loc, _n, _i, _d = tree.ray_cast(o, d)
                if loc is None:
                    break
                hits += 1
                o = loc + d * 1e-5 * size
            votes += hits % 2
        return votes >= 2

    kill = []
    for idx in parts[1:]:
        pts = [bm.verts[i].co for i in idx]
        sample = pts[::max(1, len(pts) // 24)]
        n_in = sum(1 for q in sample if inside(q))
        dists = [tree.find_nearest(q)[3] for q in sample]
        dmin = min(dists, default=0.0)
        if n_in >= 0.7 * len(sample) and float(np.median(dists)) > 0.02 * size:   # sát mặt (miệng, lưỡi) thì giữ
            kill.append((idx, "trong thân"))
            continue
        if len(idx) < 0.03 * len(main) and dmin > 0.015 * size:
            kill.append((idx, "lơ lửng"))
    dead = [bm.verts[i] for idx, _ in kill for i in idx]
    if dead:
        bmesh.ops.delete(bm, geom=dead, context='VERTS')
        bm.to_mesh(ob.data)
        ob.data.update()
    bm.free()
    for idx, why in kill:
        print("CLEAN bỏ mảnh %d đỉnh (%s)" % (len(idx), why))
    print("CLEAN còn", len(parts) - len(kill), "mảnh /", len(parts))


def verts_u(ob):
    n = len(ob.data.vertices)
    a = np.empty(n * 3)
    ob.data.vertices.foreach_get("co", a)
    return b2u_np(a.reshape(n, 3))


def face_head(o, ob):
    """Xoay để đầu hướng +Z Unity. auto: đầu là phía có nhiều lưới ở trên cao (đầu to, đuôi mảnh)."""
    U = verts_u(ob)
    if o["facing"] != "auto":
        f = o["facing"]
    else:
        ex, ez = np.ptp(U[:, 0]), np.ptp(U[:, 2])
        ax = 2 if ez >= ex else 0
        c = U[:, ax]
        lo, hi = c.min(), c.max()
        top = U[:, 1] > U[:, 1].min() + 0.55 * np.ptp(U[:, 1])
        span = hi - lo
        front = np.count_nonzero(top & (c > hi - 0.35 * span))
        back = np.count_nonzero(top & (c < lo + 0.35 * span))
        sign = "+" if front >= back else "-"
        f = sign + ("z" if ax == 2 else "x")
        print("FACING", f, "trên-trước", front, "trên-sau", back)
    yaw = {"+z": 0.0, "-z": 180.0, "+x": -90.0, "-x": 90.0}[f]   # quay quanh trục đứng (Unity Y) để đầu về +Z
    if yaw:
        ob.data.transform(Matrix.Rotation(math.radians(-yaw), 4, 'Z'))
    return f


def normalize(o, ob):
    U = verts_u(ob)
    lo, hi = U.min(axis=0), U.max(axis=0)
    k = o["height"] / max(1e-6, hi[1] - lo[1])
    shift_u = np.array([-(lo[0] + hi[0]) / 2, -lo[1], -(lo[2] + hi[2]) / 2])
    ob.data.transform(Matrix.Translation(u2b(shift_u)))
    ob.data.transform(Matrix.Scale(k, 4))
    return k


def decimate(o, ob):
    tris = sum(len(p.vertices) - 2 for p in ob.data.polygons)
    if o["tris"] > 0 and tris > o["tris"] * 1.05:
        m = ob.modifiers.new("dec", 'DECIMATE')
        m.ratio = o["tris"] / tris
        m.use_collapse_triangulate = True
        bpy.context.view_layer.objects.active = ob
        bpy.ops.object.modifier_apply(modifier=m.name)
    after = sum(len(p.vertices) - 2 for p in ob.data.polygons)
    print("TRIS", tris, "->", after)
    return after


# ---------------------------------------------------------------- dựng lại bề mặt (lưới Hunyuan hở, gấp, rác) + chuyển texture

def _image_array(img):
    """Ảnh Blender → numpy (cao, rộng, 3), hàng 0 ở dưới như UV."""
    if not img.has_data:
        _ = img.pixels[0]
    w, h = img.size
    px = np.empty(w * h * 4, dtype=np.float32)
    img.pixels.foreach_get(px)
    return px.reshape(h, w, 4)[:, :, :3]


def _sample(tex, uv):
    h, w, _ = tex.shape
    x = (uv[:, 0] % 1.0) * w - 0.5
    y = (uv[:, 1] % 1.0) * h - 0.5
    x0 = np.floor(x).astype(np.int64)
    y0 = np.floor(y).astype(np.int64)
    fx = (x - x0)[:, None]
    fy = (y - y0)[:, None]
    x0m, x1m = x0 % w, (x0 + 1) % w
    y0m, y1m = y0 % h, (y0 + 1) % h
    return (tex[y0m, x0m] * (1 - fx) * (1 - fy) + tex[y0m, x1m] * fx * (1 - fy) +
            tex[y1m, x0m] * (1 - fx) * fy + tex[y1m, x1m] * fx * fy)


def _dilate(col, mask, steps):
    col = col.copy()
    mask = mask.copy()
    for _ in range(steps):
        acc = np.zeros_like(col)
        cnt = np.zeros(mask.shape, dtype=np.float32)
        for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1)):
            m = np.roll(np.roll(mask, dy, 0), dx, 1)
            c = np.roll(np.roll(col, dy, 0), dx, 1)
            acc += c * m[:, :, None]
            cnt += m
        grow = (~mask) & (cnt > 0)
        if not grow.any():
            break
        col[grow] = acc[grow] / cnt[grow][:, None]
        mask = mask | grow
    if (~mask).any():
        col[~mask] = col[mask].mean(axis=0)
    return col


def rebuild(o, hi):
    """Lưới AI (Hunyuan) hay có cạnh gấp 3 mặt, lỗ nhỏ, mảnh rời: lên game thành lỗ đen, uốn bị rách. Dựng lại bề mặt kín bằng
    voxel (1/300 cạnh dài nhất), giảm còn --tris tam giác đều (uốn mượt hơn lưới quad thưa), mở UV mới, rồi mỗi điểm ảnh mới lấy màu
    ảnh gốc tại điểm gần nhất trên lưới gốc (numpy + BVH, Cycles bake ở máy không GPU ra ảnh đen)."""
    from mathutils.bvhtree import BVHTree
    img0 = base_image(hi)
    if img0 is None:
        warn("không có ảnh màu, bỏ qua dựng lại")
        return hi
    tex = _image_array(img0)
    bm_hi = bmesh.new()
    bm_hi.from_mesh(hi.data)
    bmesh.ops.triangulate(bm_hi, faces=bm_hi.faces[:])
    bm_hi.faces.ensure_lookup_table()
    uvl = bm_hi.loops.layers.uv.active
    tri_pos = np.array([[l.vert.co[:] for l in f.loops] for f in bm_hi.faces], dtype=np.float64)
    tri_uv = np.array([[l[uvl].uv[:] for l in f.loops] for f in bm_hi.faces], dtype=np.float64)
    bvh = BVHTree.FromBMesh(bm_hi)
    lo = hi.copy()
    lo.data = hi.data.copy()
    bpy.context.scene.collection.objects.link(lo)
    me = lo.data
    while me.uv_layers:
        me.uv_layers.remove(me.uv_layers[0])
    size = max(hi.dimensions)
    bpy.ops.object.select_all(action='DESELECT')
    lo.select_set(True)
    bpy.context.view_layer.objects.active = lo
    vs = size / o["voxel"]
    # lưới Hunyuan có chỗ chỉ là vỏ hở / hai lớp chồng: remesh thẳng ra hàng nghìn mảnh vụn. Dày vỏ ra ngoài 1,5 voxel cho kín khối,
    # remesh, rồi bỏ mặt hốc bên trong (thể tích âm) và mảnh vụn
    sd = lo.modifiers.new("Solidify", 'SOLIDIFY')
    sd.thickness = 1.5 * vs
    sd.offset = 1.0
    bpy.ops.object.modifier_apply(modifier=sd.name)
    rm = lo.modifiers.new("Remesh", 'REMESH')
    rm.mode = 'VOXEL'
    rm.voxel_size = vs
    rm.adaptivity = 0.0
    bpy.ops.object.modifier_apply(modifier=rm.name)
    me = lo.data
    bm = bmesh.new()
    bm.from_mesh(me)
    bm.faces.ensure_lookup_table()
    seen = set()
    isl = []
    for f in bm.faces:
        if f.index in seen:
            continue
        st = [f]
        seen.add(f.index)
        fs = []
        while st:
            x = st.pop()
            fs.append(x)
            for e in x.edges:
                for y in e.link_faces:
                    if y.index not in seen:
                        seen.add(y.index)
                        st.append(y)
        vol = 0.0
        for x in fs:
            c = [v.co for v in x.verts]
            for i in range(1, len(c) - 1):
                vol += c[0].dot(c[i].cross(c[i + 1])) / 6.0
        isl.append((fs, vol))
    nf = len(bm.faces)
    drop = [f for fs, vol in isl if vol <= 0 or len(fs) < 0.01 * nf for f in fs]
    bmesh.ops.delete(bm, geom=drop, context='FACES')
    bm.to_mesh(me)
    bm.free()
    print("REMESH mảnh %d, bỏ %d (hốc trong / vụn)" % (len(isl), sum(1 for fs, vol in isl if vol <= 0 or len(fs) < 0.01 * nf)))
    tris = sum(len(p.vertices) - 2 for p in me.polygons)
    dm = lo.modifiers.new("Decimate", 'DECIMATE')
    dm.ratio = min(1.0, o["tris"] / max(tris, 1))
    dm.use_collapse_triangulate = True
    bpy.ops.object.modifier_apply(modifier=dm.name)
    me.uv_layers.new(name="UVMap")
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(66.0), island_margin=0.002, area_weight=0.0, scale_to_bounds=False)
    bpy.ops.uv.select_all(action='SELECT')
    try:
        bpy.ops.uv.pack_islands(margin=0.002, rotate=True, shape_method='CONCAVE')
    except TypeError:
        bpy.ops.uv.pack_islands(margin=0.002, rotate=True)
    bpy.ops.object.mode_set(mode='OBJECT')
    R = o["tex"]
    bm_lo = bmesh.new()
    bm_lo.from_mesh(me)
    bmesh.ops.triangulate(bm_lo, faces=bm_lo.faces[:])
    luv = bm_lo.loops.layers.uv.active
    pts, idx = [], []
    for f in bm_lo.faces:
        uv = np.array([l[luv].uv[:] for l in f.loops]) * R - 0.5
        p = np.array([l.vert.co[:] for l in f.loops])
        x0, y0 = np.floor(uv.min(axis=0) - 1).astype(int)
        x1, y1 = np.ceil(uv.max(axis=0) + 1).astype(int)
        xs, ys = np.meshgrid(np.arange(max(x0, 0), min(x1, R - 1) + 1), np.arange(max(y0, 0), min(y1, R - 1) + 1))
        q = np.stack([xs.ravel(), ys.ravel()], axis=1).astype(np.float64)
        a, b, c = uv
        v0, v1 = b - a, c - a
        d = v0[0] * v1[1] - v1[0] * v0[1]
        if abs(d) < 1e-12:
            continue
        w1 = ((q[:, 0] - a[0]) * v1[1] - v1[0] * (q[:, 1] - a[1])) / d
        w2 = (v0[0] * (q[:, 1] - a[1]) - (q[:, 0] - a[0]) * v0[1]) / d
        w0 = 1 - w1 - w2
        e = -0.6 / max(1.0, math.sqrt(abs(d)))
        ok = (w0 >= e) & (w1 >= e) & (w2 >= e)
        if not ok.any():
            continue
        W = np.clip(np.stack([w0[ok], w1[ok], w2[ok]], axis=1), 0, None)
        W /= W.sum(axis=1, keepdims=True)
        pts.append(W @ p)
        idx.append(q[ok].astype(np.int64))
    pts = np.concatenate(pts)
    idx = np.concatenate(idx)
    out_uv = np.zeros((len(pts), 2))
    good = np.zeros(len(pts), dtype=bool)
    for i, pt in enumerate(pts):
        loc, _n, fi, _d = bvh.find_nearest(Vector(pt))
        if fi is None:
            continue
        t = tri_pos[fi]
        v0, v1, v2 = t[1] - t[0], t[2] - t[0], np.array(loc) - t[0]
        d00, d01, d11 = v0 @ v0, v0 @ v1, v1 @ v1
        d20, d21 = v2 @ v0, v2 @ v1
        den = d00 * d11 - d01 * d01
        if den <= 1e-20:
            out_uv[i] = tri_uv[fi][0]
        else:
            bv = (d11 * d20 - d01 * d21) / den
            bw = (d00 * d21 - d01 * d20) / den
            out_uv[i] = tri_uv[fi][0] * (1 - bv - bw) + tri_uv[fi][1] * bv + tri_uv[fi][2] * bw
        good[i] = True
    col = np.zeros((R, R, 3), dtype=np.float32)
    mask = np.zeros((R, R), dtype=bool)
    ii = idx[good]
    col[ii[:, 1], ii[:, 0]] = _sample(tex, out_uv[good])
    mask[ii[:, 1], ii[:, 0]] = True
    cover = mask.mean()
    col = _dilate(col, mask, 8)
    bm_hi.free()
    bm_lo.free()
    img = bpy.data.images.new("Body_Albedo", R, R, alpha=False)
    img.pixels.foreach_set(np.concatenate([col, np.ones((R, R, 1), dtype=np.float32)], axis=2).ravel())
    img.pack()
    mat = bpy.data.materials.new("Body_Mat")
    mat.use_nodes = True
    nt = mat.node_tree
    bsdf = nt.nodes.get("Principled BSDF")
    bsdf.inputs["Roughness"].default_value = 0.8
    tn = nt.nodes.new("ShaderNodeTexImage")
    tn.image = img
    nt.links.new(tn.outputs["Color"], bsdf.inputs["Base Color"])
    me.materials.clear()
    me.materials.append(mat)
    for p in me.polygons:
        p.use_smooth = True
    bpy.data.objects.remove(hi, do_unlink=True)
    lo.name = "Body"
    after = sum(len(p.vertices) - 2 for p in me.polygons)
    print("REBUILD voxel %d -> %d tam giác, ảnh %d phủ %.0f%%" % (tris, after, R, cover * 100))
    return lo


# ---------------------------------------------------------------- dò khớp (toạ độ Unity: x phải, y lên, z trước)

def kmeans2(v, iters=20):
    c = np.array([v.min(), v.max()], dtype=float)
    lab = np.zeros(len(v), dtype=int)
    for _ in range(iters):
        lab = (np.abs(v - c[1]) < np.abs(v - c[0])).astype(int)
        for j in (0, 1):
            if np.any(lab == j):
                c[j] = v[lab == j].mean()
    return lab, c


def band(U, sel, axis, val, half):
    return sel & (np.abs(U[:, axis] - val) <= half)


def centroid(U, m, fallback):
    return U[m].mean(axis=0) if np.count_nonzero(m) >= 3 else np.array(fallback, dtype=float)


def geodesic(ob, mask, seeds):
    """Khoảng cách đi trên cạnh lưới, chỉ trong các đỉnh `mask`, từ tập đỉnh `seeds`."""
    me = ob.data
    n = len(me.vertices)
    co = np.empty(n * 3)
    me.vertices.foreach_get("co", co)
    co = co.reshape(n, 3)
    ed = np.empty(len(me.edges) * 2, dtype=np.int64)
    me.edges.foreach_get("vertices", ed)
    ed = ed.reshape(-1, 2)
    adj = [[] for _ in range(n)]
    for a, b in ed:
        if mask[a] and mask[b]:
            w = float(np.linalg.norm(co[a] - co[b]))
            adj[a].append((b, w))
            adj[b].append((a, w))
    d = np.full(n, np.inf)
    h = []
    for s in seeds:
        d[s] = 0.0
        h.append((0.0, int(s)))
    heapq.heapify(h)
    while h:
        dist, v = heapq.heappop(h)
        if dist > d[v]:
            continue
        for w2, wt in adj[v]:
            nd = dist + wt
            if nd < d[w2]:
                d[w2] = nd
                heapq.heappush(h, (nd, w2))
    return d


def detect(ob):
    U = verts_u(ob)
    n = len(U)
    H = U[:, 1].max()
    zmin, zmax = U[:, 2].min(), U[:, 2].max()
    L = zmax - zmin
    W = np.ptp(U[:, 0])
    allm = np.ones(n, dtype=bool)
    J = {}

    # bàn chân: đỉnh sát đất, chia trước / sau rồi trái / phải
    feet = U[:, 1] < U[:, 1].min() + 0.06 * H
    lab_f, cz = kmeans2(U[feet, 2])
    fz, bz = max(cz), min(cz)
    if fz - bz < 0.1 * L:
        warn("chân trước và chân sau quá gần nhau")
    # bụng: đáy thân giữa hai cặp chân, gần đường giữa
    mid = (np.abs(U[:, 0]) < 0.2 * W) & (U[:, 2] > bz + 0.3 * (fz - bz)) & (U[:, 2] < fz - 0.3 * (fz - bz))
    yb = U[mid, 1].min() if np.any(mid) else 0.35 * H
    if yb < 0.12 * H:
        warn("bụng quá thấp (%.3f), chân có thể dính nhau" % yb)
    legm = U[:, 1] < 0.8 * yb
    front_side = np.abs(U[:, 2] - fz) < np.abs(U[:, 2] - bz)
    legs = {}
    # chia trái / phải mỗi cặp chân bằng 2 cụm theo x (mèo đứng lệch thì chân không đối xứng quanh x = 0)
    xmid = {}
    for fb, is_front in (("f", True), ("b", False)):
        xs = U[legm & (front_side == is_front), 0]
        c = 0.0
        if len(xs) > 20:
            a, b = np.percentile(xs, [20, 80])
            for _ in range(20):
                c = 0.5 * (a + b)
                if not np.any(xs < c) or not np.any(xs >= c):
                    c = 0.0
                    break
                a, b = xs[xs < c].mean(), xs[xs >= c].mean()
        xmid[fb] = c
    for side, sx in (("l", -1), ("r", 1)):
        for fb, is_front in (("f", True), ("b", False)):
            m = legm & (front_side == is_front) & (np.sign(U[:, 0] - xmid[fb]) == sx)
            if np.count_nonzero(m) < 10:
                warn("không thấy chân %s%s" % (fb, side))
            legs[fb + side] = m
    # thân: độ dày ở giữa
    top_mid = U[mid, 1].max() if np.any(mid) else 0.7 * H
    thick = max(0.05 * H, top_mid - yb)

    def leg_slice(m, y, half):
        return centroid(U, band(U, m, 1, y, half), U[m].mean(axis=0) if np.any(m) else [0, y, 0])

    def body_center_at(z):
        s = band(U, (np.abs(U[:, 0]) < 0.25 * W) & (U[:, 1] > 0.9 * yb) & (U[:, 1] < yb + 1.3 * thick), 2, z, 0.04 * L)
        if np.count_nonzero(s) < 5:
            return yb + 0.5 * thick
        return 0.5 * (U[s, 1].min() + U[s, 1].max())

    for key, m in legs.items():
        front = key[0] == "f"
        nm = "leg_" + key
        upper = leg_slice(m, 0.7 * yb, 0.08 * yb)
        z_top = upper[2]
        y_top = min(body_center_at(z_top) - 0.15 * thick, yb + 0.45 * thick)   # chân ngắn: khớp vai / hông không cao quá bụng nhiều
        if yb < 0.2 * H:
            y_top = min(y_top, yb + 0.12 * H)   # chân rất ngắn: khớp giữa vùng mờ trọng số, vung chân không trượt ngang kéo da
        x_top = upper[0] * 0.95
        J[nm] = np.array([x_top, y_top, z_top])
        foot = leg_slice(m, 0.12 * yb, 0.08 * yb)
        J[nm + "_foot"] = np.array([foot[0], max(0.03 * H, 0.12 * yb), foot[2] + (0.02 * L if front else 0.0)])
        if front:
            mid_l = leg_slice(m, 0.4 * yb, 0.07 * yb)
            J[nm + "_lower"] = np.array([mid_l[0], 0.4 * yb, mid_l[2]])
        else:
            knee = leg_slice(m, 0.55 * yb, 0.07 * yb)
            hock = leg_slice(m, 0.25 * yb, 0.06 * yb)
            J[nm + "_lower"] = np.array([knee[0], 0.55 * yb, knee[2] + 0.03 * L])
            J[nm + "_hock"] = np.array([hock[0], 0.25 * yb, hock[2] - 0.02 * L])

    hip_z = 0.5 * (J["leg_bl"][2] + J["leg_br"][2])
    sh_z = 0.5 * (J["leg_fl"][2] + J["leg_fr"][2])
    if sh_z <= hip_z:
        warn("chân trước nằm sau chân sau: hướng đầu có thể sai (thử --facing)")
    J["body"] = np.array([0, body_center_at(hip_z), hip_z])
    wz = 0.5 * (hip_z + sh_z)
    J["waist"] = np.array([0, body_center_at(wz), wz])
    J["chest"] = np.array([0, body_center_at(sh_z), sh_z])

    # đầu: khối phía trước, cao hơn lưng
    back_top = top_mid
    front_half = U[:, 2] > wz
    head_top = U[front_half, 1].max()
    # cằm: điểm thấp nhất của phần nhô trước nhất (mặt). Mèo con đầu to, cằm thấp hơn lưng, nên ngưỡng không được cao hơn cằm
    zf = U[front_half, 2].max()
    nose = front_half & (U[:, 2] > zf - 0.35 * (zf - sh_z)) & (U[:, 1] > yb)
    chin_y = U[nose, 1].min() if np.count_nonzero(nose) > 10 else head_top
    thr = min(back_top + 0.15 * (head_top - back_top), chin_y)
    hm = front_half & (U[:, 1] > thr) & (U[:, 2] > sh_z - 0.1 * L)
    if np.count_nonzero(hm) < 30:
        warn("không tách được đầu, dùng phía trước ngực")
        hm = front_half & (U[:, 2] > sh_z)
    hy = np.percentile(U[hm, 1], [5, 80])   # bỏ tai khi tính tâm
    core = hm & (U[:, 1] <= hy[1])
    hx = np.percentile(np.abs(U[core, 0]), 95)
    hz = np.percentile(U[core, 2], [5, 98])
    r = max(0.5 * hx + 0.5 * 0.5 * (hz[1] - hz[0]), 0.05 * H)
    hc = np.array([0.0, 0.5 * (hy[0] + hy[1]), 0.5 * (hz[0] + hz[1])])
    J["head"] = hc - np.array([0, 0.4 * r, 0.55 * r])   # khớp đầu ở gáy (sau, dưới tâm sọ): ngoái đầu không quét má vào vai
    J["neck"] = J["chest"] + 0.45 * (J["head"] - J["chest"])
    J["jaw"] = hc + np.array([0, -0.35 * r, 0.25 * r])
    mouth_band = hm & (np.abs(U[:, 1] - (hc[1] - 0.3 * r)) < 0.15 * r) & (np.abs(U[:, 0]) < 0.3 * r)
    mz = U[mouth_band, 2].max() if np.any(mouth_band) else hc[2] + r
    J["socket_mouth"] = np.array([0, hc[1] - 0.3 * r, mz - 0.05 * r])
    top_core = core & (np.abs(U[:, 0]) < 0.3 * r)
    J["socket_head_top"] = np.array([0, U[top_core, 1].max() if np.any(top_core) else hc[1] + r, hc[2]])

    # tai: phần đầu cao hơn đỉnh sọ, chia trái / phải
    em = hm & (U[:, 1] > J["socket_head_top"][1] - 0.15 * r)
    for side, sx in (("l", -1), ("r", 1)):
        m = em & (np.sign(U[:, 0]) == sx) & (np.abs(U[:, 0]) > 0.2 * r)
        if np.count_nonzero(m) < 5:
            warn("không thấy tai %s" % side)
            base = hc + np.array([sx * 0.55 * r, 0.75 * r, 0])
            tip = base + np.array([sx * 0.2 * r, 0.5 * r, 0])
        else:
            tip = U[m][np.argmax(U[m, 1])]
            base_m = m & (U[:, 1] < np.percentile(U[m, 1], 35))
            base = centroid(U, base_m, tip)
        J["ear_" + side] = base
        J["ear_" + side + "_tip"] = tip

    # đuôi: tìm chóp đuôi (điểm xa nhất trên lưới tính từ thân, phía sau), rồi đi ngược từ chóp tới khi lưới phình ra (mông)
    rump = 0.6 * thick
    leg_any = np.zeros(n, dtype=bool)
    for m in legs.values():
        leg_any |= m
    bodym = ~leg_any & ~hm
    tail = None
    near_body = np.argsort(np.linalg.norm(U - J["body"], axis=1) + np.where(bodym, 0, 1e9))[:20]
    d0 = geodesic(ob, bodym, near_body)
    back = bodym & np.isfinite(d0) & (U[:, 2] < hip_z)
    if np.any(back):
        tip = int(np.nonzero(back)[0][np.argmax(d0[back])])
        if os.environ.get("RIG_DEBUG"):
            print("TAILDBG tip", U[tip], "d0", d0[tip])
        d1 = geodesic(ob, bodym, [tip])
        me = ob.data
        ed = np.empty(len(me.edges) * 2, dtype=np.int64)
        me.edges.foreach_get("vertices", ed)
        ed = ed.reshape(-1, 2)
        elen = float(np.median(np.linalg.norm(U[ed[:, 0]] - U[ed[:, 1]], axis=1)))
        step = max(0.02 * H, 1.6 * elen)   # lưới thưa (retopo) cần lát dày hơn cạnh
        cents, rads = [], []
        fin = np.sort(d1[bodym & np.isfinite(d1)])
        base = float(fin[min(3, len(fin) - 1)])
        k = 0
        while k < 200:
            lo = -1.0 if k == 0 else base + k * step   # lát đầu gom cả đỉnh chóp (chóp hay là 1 đỉnh nối cạnh dài)
            s_ = bodym & (d1 >= lo) & (d1 < base + (k + 1) * step)
            if os.environ.get("RIG_DEBUG") and k < 3:
                print("TAILDBG slice", k, np.count_nonzero(s_), "d1 sorted", np.sort(d1[np.isfinite(d1)])[:6])
            if np.count_nonzero(s_) < 3:
                break
            c = U[s_].mean(axis=0)
            rr = float(np.linalg.norm(U[s_] - c, axis=1).mean())
            # chóp đuôi hay thuôn / loe (lửa, vây) nên so với vài lát vừa đi, không so với chóp
            if k >= 3:
                ref = max(rads[-3:])
                if rr > 1.9 * ref or c[2] > hip_z - 0.3 * rump:
                    break
            cents.append(c)
            rads.append(rr)
            k += 1
        if os.environ.get("RIG_DEBUG"):
            print("TAILDBG step %.4f hip_z %.3f rump %.3f" % (step, hip_z, rump))
            for c_, r_ in zip(cents, rads):
                print("TAILDBG c %.3f %.3f %.3f r %.4f" % (c_[0], c_[1], c_[2], r_))
            print("TAILDBG stop k=%d" % k)
        if len(cents) >= 6:
            cents = cents[::-1]   # từ gốc tới chóp
            tail = [cents[int(round(i * (len(cents) - 1) / 6.0))] for i in range(7)]
        else:
            warn("đuôi quá ngắn hoặc dính thân (%d đoạn)" % len(cents))
    if tail is None:
        warn("không dò được đuôi, dùng đuôi thẳng sau mông")
        b0 = np.array([0, J["body"][1] + 0.3 * thick, hip_z - rump])
        tail = [b0 + np.array([0, 0.05 * H * i, -0.05 * L * i]) for i in range(7)]
    tail[0] = np.array([0, tail[0][1], tail[0][2]])
    for i in range(6):
        J["tail_%d" % i] = tail[i]
    J["socket_tail_tip"] = tail[6]
    J["socket_back"] = np.array([0, back_top, wz])
    J["socket_chest"] = np.array([0, J["chest"][1] - 0.2 * thick, sh_z + 0.5 * thick])
    J["socket_belly"] = np.array([0, yb, wz])
    J["root"] = np.zeros(3)
    info = {"H": float(H), "L": float(L), "belly": float(yb), "thick": float(thick), "head_r": float(r), "legs": legs, "head": hm}
    return J, info


# ---------------------------------------------------------------- dựng armature

TREE = [
    ("root", None), ("body", "root"), ("waist", "body"), ("chest", "waist"), ("neck", "chest"), ("head", "neck"),
    ("jaw", "head"), ("socket_mouth", "jaw"), ("socket_head_top", "head"), ("socket_back", "chest"), ("socket_chest", "chest"),
    ("socket_belly", "waist"), ("ear_l", "head"), ("ear_l_tip", "ear_l"), ("ear_r", "head"), ("ear_r_tip", "ear_r"),
    ("leg_fl", "chest"), ("leg_fl_lower", "leg_fl"), ("leg_fl_foot", "leg_fl_lower"),
    ("leg_bl", "body"), ("leg_bl_lower", "leg_bl"), ("leg_bl_hock", "leg_bl_lower"), ("leg_bl_foot", "leg_bl_hock"),
    ("leg_fr", "chest"), ("leg_fr_lower", "leg_fr"), ("leg_fr_foot", "leg_fr_lower"),
    ("leg_br", "body"), ("leg_br_lower", "leg_br"), ("leg_br_hock", "leg_br_lower"), ("leg_br_foot", "leg_br_hock"),
    ("tail_0", "body"), ("tail_1", "tail_0"), ("tail_2", "tail_1"), ("tail_3", "tail_2"), ("tail_4", "tail_3"), ("tail_5", "tail_4"),
    ("socket_tail_tip", "tail_5"),
]
CHAIN = {"body": "waist", "waist": "chest", "chest": "neck", "neck": "head", "head": "socket_head_top", "jaw": "socket_mouth",
         "ear_l": "ear_l_tip", "ear_r": "ear_r_tip", "tail_5": "socket_tail_tip"}
for _p in ("fl", "fr"):
    CHAIN["leg_" + _p] = "leg_" + _p + "_lower"
    CHAIN["leg_" + _p + "_lower"] = "leg_" + _p + "_foot"
for _p in ("bl", "br"):
    CHAIN["leg_" + _p] = "leg_" + _p + "_lower"
    CHAIN["leg_" + _p + "_lower"] = "leg_" + _p + "_hock"
    CHAIN["leg_" + _p + "_hock"] = "leg_" + _p + "_foot"
for _i in range(5):
    CHAIN["tail_%d" % _i] = "tail_%d" % (_i + 1)
DEFORM = {n for n, _ in TREE if not n.startswith("socket_") and n not in ("root", "ear_l_tip", "ear_r_tip")}


def build_armature(J, H):
    arm = bpy.data.armatures.new("Armature")
    rig = bpy.data.objects.new("Armature", arm)
    bpy.context.scene.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode='EDIT')
    eb = {}
    for name, parent in TREE:
        b = arm.edit_bones.new(name)
        head = u2b(J[name])
        if name in CHAIN:
            tail = u2b(J[CHAIN[name]])
        elif parent is not None and parent in J:
            d = u2b(J[name]) - u2b(J[parent])
            tail = head + (d.normalized() * 0.03 * H if d.length > 1e-5 else Vector((0, 0, 0.03 * H)))
        else:
            tail = head + Vector((0, 0, 0.05 * H))
        if (tail - head).length < 1e-4:
            tail = head + Vector((0, 0, 0.02 * H))
        b.head, b.tail = head, tail
        b.use_deform = name in DEFORM
        if parent:
            b.parent = eb[parent]
            b.use_connect = False
        eb[name] = b
    bpy.ops.object.mode_set(mode='OBJECT')
    return rig


# ---------------------------------------------------------------- trọng số da

def seg_dist(P, a, b):
    ab = b - a
    t = np.clip(((P - a) @ ab) / max(1e-9, ab @ ab), 0, 1)
    return np.linalg.norm(P - (a + t[:, None] * ab), axis=1)


def dist_to(U, sel, other):
    """Khoảng cách từ mỗi đỉnh trong sel tới đỉnh gần nhất thuộc other (ngoài sel: 0)."""
    out = np.zeros(len(U))
    pts = np.nonzero(other)[0]
    if len(pts) == 0:
        out[sel] = np.inf
        return out
    kd = kdtree.KDTree(len(pts))
    for i, v in enumerate(pts):
        kd.insert(Vector(U[v]), i)
    kd.balance()
    for v in np.nonzero(sel)[0]:
        out[v] = kd.find(Vector(U[v]))[2]
    return out


def head_region(U, J, info, leg_any):
    """Vùng đầu cho trọng số: khối đầu đã dò + cả cằm, má quanh tâm đầu (mèo con đầu to, cằm thấp hơn lưng)."""
    r = info["head_r"]
    hc = J["head"] + np.array([0, 0.4 * r, 0.55 * r])
    # cả khối đầu: mặt, má, cằm nằm ở bề mặt cách tâm ~r, nên bán kính phải rộng hơn r; chặn dưới ở đáy cằm, chặn sau ở gáy
    ball = (np.linalg.norm(U - hc, axis=1) < 1.45 * r) & (U[:, 2] > hc[2] - 0.95 * r) & (U[:, 1] > hc[1] - 0.9 * r) & ~leg_any
    if os.environ.get("RIG_DEBUG"):
        print("HEADDBG hc", np.round(hc, 3), "r", round(r, 3), "neck", np.round(J["neck"], 3), "chest", np.round(J["chest"], 3),
              "head", np.round(J["head"], 3), "min", np.round(U.min(0), 3), "max", np.round(U.max(0), 3),
              "n_info", int(info["head"].sum()), "n_ball", int(ball.sum()))
    return info["head"] | ball


def skin(ob, rig, J, info):
    U = verts_u(ob)
    n = len(U)
    H = info["H"]
    names = [nm for nm, _ in TREE if nm in DEFORM]
    seg = {}
    for nm in names:
        a = J[nm]
        b = J[CHAIN[nm]] if nm in CHAIN else a + (a - J[dict(TREE)[nm]]) * 0.3
        seg[nm] = (a, b)
    D = np.stack([seg_dist(U, *seg[nm]) for nm in names], axis=1)
    allow = np.ones((n, len(names)), dtype=bool)
    idx = {nm: i for i, nm in enumerate(names)}
    leg_any = np.zeros(n, dtype=bool)
    for k, m in info["legs"].items():
        leg_any |= m
    for k, m in info["legs"].items():
        own = {nm for nm in names if nm.startswith("leg_" + k)}
        for nm in names:
            if nm.startswith("leg_") and nm not in own:
                allow[m, idx[nm]] = False
        for nm in names:
            if nm.startswith("tail_") or nm in ("head", "jaw", "ear_l", "ear_r", "neck"):
                allow[m, idx[nm]] = False
    # chân không ăn đỉnh ngoài chân bên kia / đầu
    # đường chia trái / phải của từng cặp chân lấy giữa hai cột chân, không lấy x = 0 (mèo đứng lệch thì chân trái lấn sang x > 0)
    mids = {}
    for fb in ("f", "b"):
        ml, mr = info["legs"].get(fb + "l"), info["legs"].get(fb + "r")
        mids[fb] = 0.5 * (U[ml, 0].mean() + U[mr, 0].mean()) if ml is not None and mr is not None and ml.any() and mr.any() else 0.0
    for nm in names:
        if nm.startswith("leg_"):
            k = nm[4:6]
            sx = -1 if k[1] == "l" else 1
            allow[np.sign(U[:, 0] - mids[k[0]]) == -sx, idx[nm]] = False
            allow[info["head"], idx[nm]] = False
    hm = head_region(U, J, info, leg_any)
    for nm in names:
        if nm.startswith("tail_") or nm.startswith("leg_") or nm in ("body", "waist"):
            allow[hm, idx[nm]] = False
    for nm in ("head", "jaw", "ear_l", "ear_r"):
        allow[~hm & (U[:, 2] < J["chest"][2]), idx[nm]] = False
    # tai chỉ ăn phần nhô trên đỉnh sọ, không ăn mắt / má
    ear_ok = hm & (U[:, 1] > J["socket_head_top"][1] - 0.2 * info["head_r"])
    for side, sx in (("l", -1), ("r", 1)):
        allow[np.sign(U[:, 0]) == -sx, idx["ear_" + side]] = False
        allow[~ear_ok, idx["ear_" + side]] = False
    # hàm: chỉ quanh miệng / cằm, không ăn cả má (đầu to há hàm kéo xệ má)
    r = info["head_r"]
    jaw_ok = hm & (np.linalg.norm(U - J["socket_mouth"], axis=1) < 0.55 * r) & (U[:, 1] < J["socket_mouth"][1] + 0.1 * r)
    allow[~jaw_ok, idx["jaw"]] = False
    # đầu cứng: phần đầu xa gốc cổ chỉ theo đầu / hàm / tai, không dính cổ, ngực
    rigid = hm & (dist_to(U, hm, ~hm) > 0.3 * r)
    for nm in ("neck", "chest", "waist", "body"):
        if nm in idx:
            allow[rigid, idx[nm]] = False
    D = np.where(allow, D, np.inf)
    # đầu to: khoảng cách tới xương đầu tính theo bán kính đầu để má không rơi về cổ
    if "head" in idx:
        D[hm, idx["head"]] *= min(1.0, 0.06 * H / max(1e-6, 0.6 * r))
    sig = 0.06 * H
    Wt = np.exp(-(D / sig) ** 2)
    # giữ 3 xương gần nhất
    if Wt.shape[1] > 3:
        cut = np.sort(Wt, axis=1)[:, -3][:, None]
        Wt = np.where(Wt >= cut, Wt, 0)
    s = Wt.sum(axis=1)
    bad = s < 1e-8
    if np.any(bad):
        nearest = np.argmin(np.where(np.isfinite(D[bad]), D[bad], 1e9), axis=1)
        Wt[bad] = 0
        Wt[np.nonzero(bad)[0], nearest] = 1
        s = Wt.sum(axis=1)
    Wt /= s[:, None]
    # chuyển đầu ↔ cổ mượt: trọng số cả khối đầu (đầu + hàm + tai) đi từ 0 ở ngoài viền 0,3 r tới 1 ở trong viền 0,5 r.
    # Đầu to cổ ngắn (mèo con): chuyển gắt thì ngoái đầu má gập, xệ xuống ngực
    r = info["head_r"]
    sd = dist_to(U, hm, ~hm) - dist_to(U, ~hm, hm)
    t = np.clip((sd + 0.3 * r) / (0.8 * r), 0, 1)
    hw = t * t * (3 - 2 * t)
    hw[leg_any] = np.minimum(hw[leg_any], 0)
    hi_ = [idx[nm] for nm in ("head", "jaw", "ear_l", "ear_r") if nm in idx]
    lo_ = [j for j in range(len(names)) if j not in hi_]
    zone = (sd > -0.3 * r) & ~leg_any
    hs = Wt[:, hi_].sum(axis=1)
    ls = Wt[:, lo_].sum(axis=1)
    for v in np.nonzero(zone)[0]:
        if hs[v] > 1e-6:
            Wt[v, hi_] *= hw[v] / hs[v]
        else:
            Wt[v, hi_] = 0
            Wt[v, idx["head"]] = hw[v]
        if ls[v] > 1e-6:
            Wt[v, lo_] *= (1 - hw[v]) / ls[v]
        else:
            Wt[v, lo_] = 0
            Wt[v, idx["neck"]] = 1 - hw[v]
    # chân chỉ ăn phần dưới bụng, mờ dần lên thân: chân ngắn (mèo con) mà chân ăn cả sườn thì vung chân kéo gập ngực / hông
    yb = info["belly"]
    t = np.clip((U[:, 1] - (yb + 0.03 * H)) / (0.17 * H), 0, 1)
    keep = 1 - t * t * (3 - 2 * t)
    # ... và trên bụng chỉ ăn quanh cột chân, không ăn sườn giữa hai chân (hai chân vung ngược chiều kéo căng sườn)
    keeps = {}
    for key, m in info["legs"].items():
        if not np.any(m):
            continue
        c = U[m][:, [0, 2]].mean(axis=0)
        R = max(np.percentile(np.linalg.norm(U[m][:, [0, 2]] - c, axis=1), 90), 0.02 * H)
        h = np.linalg.norm(U[:, [0, 2]] - c, axis=1)
        th = np.clip((h - R) / (0.8 * R), 0, 1)
        kh = 1 - th * th * (3 - 2 * th)
        if os.environ.get("RIG_DEBUG"):
            print("LEGDBG", key, np.round(c, 3), "R", round(float(R), 3), "n", int(m.sum()))
        keeps[key] = keep * kh
    tz = [(nm, J[nm][2]) for nm in ("chest", "waist", "body") if nm in idx]
    near = np.array([idx[min(tz, key=lambda q: abs(z - q[1]))[0]] for z in U[:, 2]])
    for nm in names:
        if not nm.startswith("leg_"):
            continue
        j = idx[nm]
        kk = keeps.get(nm[4:6], keep)
        cut = Wt[:, j] * (1 - kk)
        Wt[:, j] -= cut
        np.add.at(Wt, (np.arange(n), near), cut)
    groups = {nm: ob.vertex_groups.new(name=nm) for nm in names}
    for j, nm in enumerate(names):
        col = Wt[:, j]
        nz = np.nonzero(col > 1e-3)[0]
        g = groups[nm]
        for v in nz:
            g.add([int(v)], float(col[v]), 'REPLACE')
    bpy.context.view_layer.objects.active = ob
    ob.select_set(True)
    bpy.ops.object.mode_set(mode='WEIGHT_PAINT')
    for nm in names:
        ob.vertex_groups.active_index = groups[nm].index
        bpy.ops.object.vertex_group_smooth(group_select_mode='ACTIVE', factor=0.5, repeat=2)
    bpy.ops.object.vertex_group_normalize_all(lock_active=False)
    bpy.ops.object.mode_set(mode='OBJECT')
    ob.parent = rig
    m = ob.modifiers.new("Armature", 'ARMATURE')
    m.object = rig


# ---------------------------------------------------------------- xuất + ảnh kiểm tra

def base_image(ob):
    """Ảnh màu gốc (nối vào Base Color); bỏ các ảnh khác (normal, metallic / roughness): game chỉ dùng texture màu."""
    img = None
    for mat in ob.data.materials:
        if not mat or not mat.node_tree:
            continue
        nt = mat.node_tree
        for n in list(nt.nodes):
            if n.type != 'TEX_IMAGE' or not n.image:
                continue
            to = [l.to_socket.name for l in n.outputs[0].links]
            if "Base Color" in to and img is None:
                img = n.image
            elif "Base Color" not in to:
                nt.nodes.remove(n)
        for n in nt.nodes:
            if n.type == 'BSDF_PRINCIPLED':
                n.inputs["Metallic"].default_value = 0.0
                n.inputs["Roughness"].default_value = 0.8
    return img


def raster_mask(uvs, w, h):
    """uvs: (k, 3, 2) tam giác UV → mặt nạ điểm ảnh (h, w) phủ bởi các tam giác."""
    mask = np.zeros((h, w), dtype=bool)
    P = uvs * np.array([w, h]) - 0.5
    for t in P:
        x0, y0 = np.floor(t.min(axis=0)).astype(int)
        x1, y1 = np.ceil(t.max(axis=0)).astype(int)
        x0, y0 = max(x0, 0), max(y0, 0)
        x1, y1 = min(x1, w - 1), min(y1, h - 1)
        if x1 < x0 or y1 < y0:
            continue
        xs, ys = np.meshgrid(np.arange(x0, x1 + 1), np.arange(y0, y1 + 1))
        (ax, ay), (bx, by), (cx, cy) = t
        den = (by - cy) * (ax - cx) + (cx - bx) * (ay - cy)
        if abs(den) < 1e-12:
            continue
        l1 = ((by - cy) * (xs - cx) + (cx - bx) * (ys - cy)) / den
        l2 = ((cy - ay) * (xs - cx) + (ax - cx) * (ys - cy)) / den
        e = 1.5 / max(1.0, np.abs(den) ** 0.5)
        ins = (l1 >= -e) & (l2 >= -e) & (1 - l1 - l2 >= -e)
        mask[ys[ins], xs[ins]] = True
    return mask


def prep_texture(o, ob, info):
    img = base_image(ob)
    if img is None:
        print("TEX không có ảnh màu")
        return
    w0, h0 = img.size
    if max(w0, h0) > o["tex"] > 0:
        k = o["tex"] / max(w0, h0)
        img.scale(max(1, int(w0 * k)), max(1, int(h0 * k)))
    w, h = img.size
    fixed = 0
    if o["underside"] and ob.data.uv_layers:
        me = ob.data
        me.calc_loop_triangles()
        nt = len(me.loop_triangles)
        lv = np.empty(nt * 3, dtype=np.int64)
        me.loop_triangles.foreach_get("loops", lv)
        vv = np.empty(nt * 3, dtype=np.int64)
        me.loop_triangles.foreach_get("vertices", vv)
        nrm = np.empty(nt * 3)
        me.loop_triangles.foreach_get("normal", nrm)
        nrm = nrm.reshape(nt, 3)
        uv = np.empty(len(me.loops) * 2)
        me.uv_layers.active.data.foreach_get("uv", uv)
        uv = uv.reshape(-1, 2)
        co = np.empty(len(me.vertices) * 3)
        me.vertices.foreach_get("co", co)
        co = co.reshape(-1, 3)
        cz = co[vv.reshape(nt, 3), 2].mean(axis=1)            # độ cao (Blender Z = Unity Y)
        head = info["head"][vv.reshape(nt, 3)].any(axis=1)
        uvt = uv[lv.reshape(nt, 3)]
        px = np.empty(w * h * 4, dtype=np.float32)
        img.pixels.foreach_get(px)
        px = px.reshape(h, w, 4)
        lum = px[..., :3] @ np.array([0.299, 0.587, 0.114], dtype=np.float32)
        # thân: mặt quay xuống / ngang ở nửa dưới; đầu: chỉ mặt quay hẳn xuống (cằm), ngưỡng tối hơn để không đụng mắt, miệng
        for sel, k in (((nrm[:, 2] < 0.25) & (cz < 0.5 * info["H"]) & ~head, 0.55), (head & (nrm[:, 2] < -0.3), 0.2)):
            mask = raster_mask(uvt[sel], w, h)
            if np.count_nonzero(mask) < 100:
                continue
            med = float(np.median(lum[mask]))
            good = mask & (lum > 0.6 * med)
            if np.count_nonzero(good) < 50:
                continue
            fill = np.median(px[good][:, :3], axis=0)
            wgt = np.clip((k * med - lum) / (0.2 * med + 1e-6), 0, 1) * mask
            fixed += int(np.count_nonzero(wgt > 0.5))
            px[..., :3] = px[..., :3] * (1 - wgt[..., None]) + fill[None, None, :] * wgt[..., None]
            lum = px[..., :3] @ np.array([0.299, 0.587, 0.114], dtype=np.float32)
        if fixed:
            img.pixels.foreach_set(px.ravel())
            img.update()
    img.pack()
    print("TEX %dx%d -> %dx%d, sửa %d điểm ảnh tối dưới bụng" % (w0, h0, w, h, fixed))


def export(o, ob, rig):
    os.makedirs(os.path.dirname(os.path.abspath(o["out"])), exist_ok=True)
    bpy.ops.object.select_all(action='DESELECT')
    ob.select_set(True)
    rig.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.export_scene.fbx(filepath=o["out"], use_selection=True, object_types={'ARMATURE', 'MESH'}, use_mesh_modifiers=False,
                             add_leaf_bones=False, bake_anim=False, mesh_smooth_type='FACE', apply_scale_options='FBX_SCALE_ALL',
                             axis_forward='-Z', axis_up='Y', apply_unit_scale=True, use_armature_deform_only=False,
                             path_mode='COPY', embed_textures=True, primary_bone_axis='Y', secondary_bone_axis='X')


def test_pose(rig):
    pb = rig.pose.bones
    for nm, ang, ax in (("leg_fl", 30, 'X'), ("leg_fr", -25, 'X'), ("leg_bl", -25, 'X'), ("leg_br", 30, 'X'),
                        ("leg_fl_lower", -30, 'X'), ("head", 25, 'Y'), ("neck", 10, 'Y'), ("jaw", 15, 'X'),
                        ("tail_1", 25, 'Z'), ("tail_2", 25, 'Z'), ("tail_3", 25, 'Z'), ("ear_l", 25, 'Z')):
        if nm in pb:
            pb[nm].rotation_mode = 'XYZ'
            setattr(pb[nm].rotation_euler, ax.lower(), math.radians(ang))


def preview(o, ob, rig, J, H):
    sc = bpy.context.scene
    sc.render.engine = 'BLENDER_WORKBENCH'
    sc.display.shading.light = 'STUDIO'
    sc.display.shading.color_type = 'TEXTURE' if any(m and m.node_tree for m in ob.data.materials) else 'MATERIAL'
    sc.display.shading.show_xray = True
    sc.display.shading.xray_alpha = 0.6
    sc.render.resolution_x, sc.render.resolution_y = 640, 640
    sc.render.film_transparent = False
    world = bpy.data.worlds.new("w")
    sc.world = world
    dots = []
    mat = bpy.data.materials.new("dot")
    mat.diffuse_color = (1, 0.1, 0.1, 1)
    for name, p in J.items():
        bpy.ops.mesh.primitive_uv_sphere_add(radius=0.012 * H, location=u2b(p), segments=8, ring_count=6)
        d = bpy.context.active_object
        d.data.materials.append(mat)
        if name.startswith("socket"):
            d.scale = (0.6, 0.6, 0.6)
        dots.append(d)
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    sc.collection.objects.link(cam)
    sc.camera = cam
    cam.data.type = 'ORTHO'
    cam.data.ortho_scale = 1.35 * max(H, info_len(ob))
    tgt = Vector((0, 0, 0.45 * H))
    shots = []
    base = os.path.splitext(o["preview"])[0]
    views = [("side", Vector((1, 0, 0))), ("front", Vector((0, -1, 0.15))), ("top", Vector((0.0001, 0, 1))), ("pose", Vector((0.8, -0.8, 0.4)))]
    for tag, dvec in views:
        if tag == "pose":
            for d in dots:
                d.hide_render = True
            sc.display.shading.show_xray = False
            test_pose(rig)
            bpy.context.view_layer.update()
        cam.location = tgt + dvec.normalized() * 3.0
        cam.rotation_euler = (tgt - cam.location).to_track_quat('-Z', 'Y').to_euler()
        f = "%s_%s.png" % (base, tag)
        sc.render.filepath = f
        bpy.ops.render.render(write_still=True)
        shots.append(f)
    print("PREVIEW", " ".join(shots))


def info_len(ob):
    U = verts_u(ob)
    return float(np.ptp(U[:, 2]))


def main():
    o = parse()
    ob = load(o)
    f = face_head(o, ob)
    normalize(o, ob)
    if o["voxel"] > 0:
        ob = rebuild(o, ob)
    tris = decimate(o, ob)
    J, info = detect(ob)
    rig = build_armature(J, info["H"])
    skin(ob, rig, J, info)
    prep_texture(o, ob, info)
    export(o, ob, rig)
    if o["json"]:
        with open(o["json"], "w", encoding="utf-8") as fh:
            json.dump({"facing": f, "tris": tris, "height": info["H"], "length": info["L"], "belly": info["belly"],
                       "joints": {k: [round(float(x), 4) for x in v] for k, v in J.items()}}, fh, ensure_ascii=False, indent=1)
    if o["preview"]:
        preview(o, ob, rig, J, info["H"])
    print("RIG_OK", o["out"], "tam giác", tris, "cao %.3f dài %.3f bụng %.3f" % (info["H"], info["L"], info["belly"]))


main()
