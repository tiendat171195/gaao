"""Mí mắt cho model mèo Hunyuan (mắt vẽ sẵn trong texture) — để mèo chớp mắt trong game.

Chạy (đứng ở gốc repo), 1 model hoặc cả bộ mèo:
    blender -b --factory-startup --python Tools/Blender/eye_lids.py -- Cat_Baby [Cat_Teen ...] [--preview out/lids]
    blender -b --factory-startup --python Tools/Blender/eye_lids.py -- --all [--preview out/lids]

Cách làm:
  1. Nạp FBX của game (Assets/PawAI/Resources/Pets/Species/<tên>.fbx) + ảnh màu (Resources/ModelTextures/<tên>_Albedo.jpg).
  2. Dò 2 mắt trên texture: tam giác ở mặt trước đầu, đúng tầm mắt, có điểm ảnh tối (đồng tử, viền mắt) hoặc màu rực không phải hồng
     (mống mắt vàng hổ phách, xanh...). Gom tam giác liền nhau thành cụm, chọn cặp cụm 2 bên đối xứng, to nhất.
  3. Mỗi mắt: tâm, pháp tuyến, trục lên, bán trục ngang a / dọc b (elip bao mắt).
     Mắt ở phía đầu quay đi (dò hụt mép ngoài vì mặt cong) được nới ra cho bằng mắt kia.
  4. Dựng mí: lưới đều trong elip (toạ độ mí r, s: mắt nằm trong -1..1), chiếu từng điểm xuống mặt đầu (bắn tia theo pháp tuyến),
     nhô ra 1 chút. Màu mí trên lấy lông ngay trên mắt, mí dưới lấy lông ngay dưới mắt (theo từng cột), pha nhau chỗ 2 mí gặp.
  5. Ghi Resources/Pets/Lids/<tên>.txt (toạ độ Unity của model + 3 xương mốc, đọc bằng EyeLidData.Parse). Shader PawAI/ModelLid
     chỉ vẽ phần mí đã khép theo _Close (mí trên hạ xuống, mí dưới nhích lên, gặp nhau thành đường cong ◡ + viền mi tối);
     mở mắt thì game tắt hẳn mí. Công thức khép mí ở đây (ảnh --preview) và trong shader / EyeLidData.Cover phải giống nhau.
Dòng `LIDS_OK <tên>` là xong; `LIDS_WARN` là chỗ nên xem ảnh --preview.
"""
import bpy
import math
import os
import sys
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from mathutils.interpolate import poly_3d_calc

import numpy as np

SPECIES = "Assets/PawAI/Resources/Pets/Species/"
TEXTURES = "Assets/PawAI/Resources/ModelTextures/"
OUT = "Assets/PawAI/Resources/Pets/Lids/"
ALL = ["Cat_Baby", "Cat_Teen"] + ["Cat_%s_%s" % (s, f) for s in ("Adult", "Ultimate") for f in ("Fire", "Water", "Light", "Steel", "Shadow")]

GRID = 14          # số ô mỗi chiều của lưới mí
REACH = 1.32      # mí phủ tới bán kính này (mắt = 1)
LIFT = 0.07        # mí nhô khỏi mặt đầu bấy nhiêu × bán trục ngang của mắt
FORMAT = 1
MARGIN = 1.1      # elip mắt nới thêm (viền mắt mảnh ngoài vùng dò)
FADE = 1.1         # mí mờ dần từ bán kính này tới REACH (mép mềm, không thấy đường cắt)
DEBUG = False      # in mọi cụm màu mắt tìm được
PREVIEW_CLOSE = (0.0, 0.5, 1.0)   # ảnh --preview: các độ nhắm


def b2u(v):
    """Blender → toạ độ Unity của model (FBX xuất với axis_forward='-Z', axis_up='Y'; giống meshy_rig.py)."""
    return (-v[0], v[2], -v[1])


def warn(msg):
    print("LIDS_WARN", msg)


# ---------------------------------------------------------------- nạp

def load(name):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=SPECIES + name + ".fbx")
    meshes = [o for o in bpy.data.objects if o.type == 'MESH']
    arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
    mesh = max(meshes, key=lambda o: len(o.data.vertices))
    img = bpy.data.images.load(os.path.abspath(TEXTURES + name + "_Albedo.jpg"))
    w, h = img.size
    px = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)[:, :, :3]
    return mesh, arm, img, px


def bone_pos(arm, name):
    b = arm.data.bones.get(name)
    return arm.matrix_world @ b.head_local if b else None


def sample(px, uv):
    h, w = px.shape[:2]
    x = int(min(w - 1, max(0, (uv[0] % 1.0) * w)))
    y = int(min(h - 1, max(0, (uv[1] % 1.0) * h)))
    return px[y, x]


def hue_sat_lum(c):
    r, g, b = float(c[0]), float(c[1]), float(c[2])
    mx, mn = max(r, g, b), min(r, g, b)
    sat = (mx - mn) / max(mx, 1e-3)
    lum = 0.299 * r + 0.587 * g + 0.114 * b
    if mx - mn < 1e-4:
        hue = 0.0
    elif mx == r:
        hue = (60 * ((g - b) / (mx - mn))) % 360
    elif mx == g:
        hue = 60 * ((b - r) / (mx - mn)) + 120
    else:
        hue = 60 * ((r - g) / (mx - mn)) + 240
    return hue, sat, lum


def is_eye(c):
    hue, sat, lum = hue_sat_lum(c)
    if lum < 0.3:
        return True   # đồng tử, viền mắt
    pink = hue >= 300 or hue <= 22
    if sat > 0.38 and not pink:
        return True   # mống mắt vàng / xanh lá
    mx = float(max(c))
    cool = (float(c[2]) - float(c[0])) / max(mx, 1e-3)
    return cool > 0.02 and lum < 0.85   # mống mắt xám xanh (lông kem luôn ngả ấm)


def is_fur(c):
    """Giống furMask trong shader ModelSkin: ít bão hoà, sáng, hơi ấm (lông kem). Viền / lòng trắng mắt xám trung tính thì không."""
    hue, sat, lum = hue_sat_lum(c)
    mx = float(max(c))
    warm = (float(c[0]) - float(c[2])) / max(mx, 1e-3)
    return sat < 0.32 and lum > 0.42 and warm > 0.025


# ---------------------------------------------------------------- dò mắt

def find_eyes(mesh, arm, px):
    me = mesh.data
    me.calc_loop_triangles()
    mw = mesh.matrix_world
    uvl = me.uv_layers.active.data
    head = bone_pos(arm, "head")
    mouth = bone_pos(arm, "socket_mouth")
    top = bone_pos(arm, "socket_head_top")
    face_dir = Vector((0, -1, 0))   # mặt mèo hướng -Y trong Blender (+Z của Unity)
    lo = mouth.z + 0.12 * (top.z - mouth.z)
    hi = mouth.z + 0.9 * (top.z - mouth.z)
    reach = (top - head).length * 1.6
    ahead = (mouth - head).dot(face_dir)
    co = [mw @ v.co for v in me.vertices]
    nm_mat = mw.to_3x3().inverted().transposed()

    marked = {}
    bary = [(1 / 3, 1 / 3, 1 / 3), (0.7, 0.15, 0.15), (0.15, 0.7, 0.15), (0.15, 0.15, 0.7), (0.45, 0.45, 0.1), (0.45, 0.1, 0.45), (0.1, 0.45, 0.45)]
    for t in me.loop_triangles:
        p = [co[i] for i in t.vertices]
        c = (p[0] + p[1] + p[2]) / 3
        if not (lo < c.z < hi) or (c - head).length > reach:
            continue
        # mắt nằm ở mặt trước đầu, gần sống mũi: vây tai, giáp má, mũ sắt ở hai bên / phía sau thì bỏ
        if (c - head).dot(face_dir) < 0.45 * ahead or abs(c.x - mouth.x) > 0.85 * ahead:
            continue
        n = (nm_mat @ t.normal).normalized()
        if n.dot(face_dir) < 0:
            n = -n   # vài model Hunyuan có pháp tuyến lật vào trong
        if n.dot(face_dir) < 0.05:
            continue
        uv = [uvl[l].uv for l in t.loops]
        cols = [sample(px, (uv[0] * w[0] + uv[1] * w[1] + uv[2] * w[2])) for w in bary]
        hits = sum(1 for col in cols if is_eye(col))
        if hits >= 2:
            area = (p[1] - p[0]).cross(p[2] - p[0]).length * 0.5
            dark = sum(1 for col in cols if hue_sat_lum(col)[2] < 0.16) / len(cols)
            marked[t.index] = (c, n, area, t.vertices, dark)

    # cụm tam giác liền nhau (chung đỉnh)
    parent = {k: k for k in marked}

    def find(k):
        while parent[k] != k:
            parent[k] = parent[parent[k]]
            k = parent[k]
        return k

    by_vert = {}
    for k, (_, _, _, vs, _) in marked.items():
        for v in vs:
            if v in by_vert:
                parent[find(k)] = find(by_vert[v])
            else:
                by_vert[v] = k
    comps = {}
    for k in marked:
        comps.setdefault(find(k), []).append(k)
    clusters = []
    for ks in comps.values():
        area = sum(marked[k][2] for k in ks)
        cen = sum((marked[k][0] * marked[k][2] for k in ks), Vector()) / max(area, 1e-9)
        # mắt thật có con ngươi tối; hình vẽ trán, vây, giáp màu thì không
        dark = sum(marked[k][4] * marked[k][2] for k in ks) / max(area, 1e-9)
        if DEBUG:
            print("  cụm?", round(area * 1e4, 2), "cm2", tuple(round(x, 3) for x in cen), "tối", round(dark, 3))
        if dark < 0.04:
            continue
        clusters.append((area, cen, ks))
    # cặp mắt: 2 cụm cùng tầm cao, cách nhau rõ theo chiều ngang (đầu model có khi hơi quay nên không bắt đối xứng qua x = 0)
    best, best_score = None, -1
    big = sorted(clusters, key=lambda c: -c[0])[:12]
    for i in range(len(big)):
        for j in range(i + 1, len(big)):
            L, R = (big[i], big[j]) if big[i][1].x > big[j][1].x else (big[j], big[i])
            sep = L[1].x - R[1].x
            size = math.sqrt(max(L[0], R[0]))
            if sep < 1.2 * size:
                continue
            off = abs(L[1].z - R[1].z) + abs(L[1].y - R[1].y) * 0.5
            if off > 0.5 * sep or min(L[0], R[0]) < 0.25 * max(L[0], R[0]):
                continue
            score = min(L[0], R[0]) / (1 + 4 * off / sep)
            if score > best_score:
                best, best_score = (L, R), score
    if best is None:
        for area, cen, ks in sorted(clusters, key=lambda c: -c[0])[:8]:
            print("  cụm", round(area * 1e4, 2), "cm2", tuple(round(x, 3) for x in cen), "tối", round(sum(marked[k][4] * marked[k][2] for k in ks) / area, 2))
        raise RuntimeError("không thấy cặp mắt")
    eyes = []
    for area, cen, ks in best:
        n = sum((marked[k][1] * marked[k][2] for k in ks), Vector()).normalized()
        up = Vector((0, 0, 1))
        up = (up - n * up.dot(n)).normalized()
        right_ax = up.cross(n)
        verts = set(v for k in ks for v in marked[k][3])
        rs = np.array([(co[v] - cen).dot(right_ax) for v in verts])
        us = np.array([(co[v] - cen).dot(up) for v in verts])
        r0, r1 = np.percentile(rs, 1), np.percentile(rs, 99)
        u0, u1 = np.percentile(us, 1), np.percentile(us, 99)
        cen = cen + right_ax * ((r0 + r1) / 2) + up * ((u0 + u1) / 2)
        a, b = (r1 - r0) / 2 * MARGIN, (u1 - u0) / 2 * MARGIN
        eyes.append({"c": cen, "n": n, "up": up, "right": right_ax, "a": float(a), "b": float(b), "verts": verts, "area": area})
    # hai mắt thật bằng nhau; mắt ở phía đầu quay đi bị dò hụt mép ngoài (mặt cong) → nới ra phía ngoài cho bằng mắt kia
    for e in eyes:
        e["a_raw"] = e["a"]
    a_max = max(e["a"] for e in eyes)
    b_max = max(e["b"] for e in eyes)
    for e in eyes:
        grow = a_max - e["a"]
        out = 1 if e["c"].x > mouth.x else -1
        side = e["right"] * (1 if e["right"].x * out > 0 else -1)
        e["c"] = e["c"] + side * grow
        e["a"], e["b"] = a_max, b_max
    return eyes


def dominant_bone(mesh, arm, verts):
    names = {g.index: g.name for g in mesh.vertex_groups}
    tot = {}
    for v in verts:
        for g in mesh.data.vertices[v].groups:
            n = names.get(g.group)
            if n:
                tot[n] = tot.get(n, 0) + g.weight
    return max(tot, key=tot.get) if tot else "head", tot


# ---------------------------------------------------------------- dựng mí

def build_lid(mesh, bvh, eye, px):
    me = mesh.data
    mw = mesh.matrix_world
    uvl = me.uv_layers.active.data
    co = [mw @ v.co for v in me.vertices]
    nm_mat = mw.to_3x3().inverted().transposed()
    c, n, up, rt, a, b = eye["c"], eye["n"], eye["up"], eye["right"], eye["a"], eye["b"]
    tri_of_poly = {}
    me.calc_loop_triangles()

    def surface(r, s):
        """Điểm trên mặt đầu ở toạ độ mí (r, s): vị trí, pháp tuyến mượt (hướng ra ngoài), màu texture."""
        o = c + rt * (r * a) + up * (s * b) + n * (max(a, b) * 2.5)
        hit, hn, idx, _ = bvh.ray_cast(o, -n, max(a, b) * 6)
        if hit is None:
            hit, hn, idx, _ = bvh.find_nearest(c + rt * (r * a) + up * (s * b))
        poly = me.polygons[idx]
        pv = [co[i] for i in poly.vertices]
        w = poly_3d_calc(pv, hit)
        nn = sum((nm_mat @ me.vertices[i].normal * wi for i, wi in zip(poly.vertices, w)), Vector()).normalized()
        if nn.dot(n) < 0:   # pháp tuyến của model có khi lật vào trong: quay ra phía mắt nhìn
            nn = -nn
        uv = sum((Vector(uvl[l].uv) * wi for l, wi in zip(poly.loop_indices, w)), Vector((0, 0)))
        return hit, nn, sample(px, uv)

    def fur_avg(r, s, spread):
        """Màu lông trung bình quanh (r, s) (bỏ điểm không phải lông); None = không có lông."""
        got = []
        for dr in (-spread, 0.0, spread):
            for ds in (-spread, 0.0, spread):
                col = surface(r + dr, s + ds)[2]
                if is_fur(col):
                    got.append(col)
        return np.mean(got, axis=0) if len(got) >= 3 else None

    # màu lông mặc định: má dưới mắt (cả hàng), rồi trán
    pool = [x for x in (fur_avg(rr, -2.3, 0.25) for rr in (-0.7, 0.0, 0.7)) if x is not None]
    if not pool:
        pool = [x for x in (fur_avg(rr, 2.4, 0.25) for rr in (-0.7, 0.0, 0.7)) if x is not None]
    if not pool:
        warn("không thấy lông quanh mắt, mí dùng màu kem")
        pool = [np.array([0.86, 0.82, 0.76])]
    base = np.mean(pool, axis=0)

    # màu từng cột mí: mí trên lấy lông ngay trên mắt, mí dưới lấy lông ngay dưới (không phải lông thì dùng màu mặc định)
    cols_up, cols_dn = {}, {}
    lift = LIFT * a
    step = 2 * REACH / GRID
    for i in range(GRID + 1):
        r = -REACH + i * step
        ru = min(abs(r), 0.95) * (1 if r >= 0 else -1)
        hi = fur_avg(ru * 0.85, 1.9, 0.2)
        lo_ = fur_avg(ru * 0.85, -1.9, 0.2)
        cols_up[i] = hi if hi is not None else base
        cols_dn[i] = lo_ if lo_ is not None else base
    idx = {}
    verts, norms, cols, lid = [], [], [], []
    for j in range(GRID + 1):
        for i in range(GRID + 1):
            r = -REACH + i * step
            s = -REACH + j * step
            if r * r + s * s > (REACH + step * 0.75) ** 2:
                continue
            p, nn, _ = surface(r, s)
            k = min(1.0, max(0.0, (s + 0.6) / 1.2))   # pha màu trên / dưới quanh chỗ 2 mí gặp nhau
            idx[(i, j)] = len(verts)
            verts.append(p + nn * lift)
            norms.append(nn)
            cols.append(cols_dn[i] * (1 - k) + cols_up[i] * k)
            lid.append((r, s))
    tris = []
    for j in range(GRID):
        for i in range(GRID):
            q = [(i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)]
            if all(k in idx for k in q):
                a0, a1, a2, a3 = (idx[k] for k in q)
                tris += [(a0, a1, a2), (a0, a2, a3)]   # ngược chiều kim đồng hồ nhìn từ +n (r × s = n)
            else:
                have = [k for k in q if k in idx]
                if len(have) == 3:
                    tris.append(tuple(idx[k] for k in have))
    return {"v": verts, "n": norms, "col": cols, "lid": lid, "t": tris}


# ---------------------------------------------------------------- ghi file

def write(name, bone, eyes, lids, refs):
    os.makedirs(OUT, exist_ok=True)
    path = OUT + name + ".txt"
    f3 = lambda v: "%.5f %.5f %.5f" % b2u(v)
    with open(path, "w") as f:
        f.write("# Mí mắt của %s — Tools/Blender/eye_lids.py sinh ra, đừng sửa tay. Toạ độ Unity của model (m), sRGB.\n" % name)
        f.write("lids %d\n" % FORMAT)
        f.write("bone %s\n" % bone)
        for rn, rp in refs:   # 3 xương mốc: game ghép toạ độ file vào model đã nhập (bất kể Unity xoay / đổi đơn vị lúc nhập FBX)
            f.write("ref %s %s\n" % (rn, f3(rp)))
        for e, L in zip(eyes, lids):
            f.write("eye %s %s %s %.5f %.5f\n" % (f3(e["c"]), f3(e["n"]), f3(e["up"]), e["a"], e["b"]))
            for p, nn, col, (r, s) in zip(L["v"], L["n"], L["col"], L["lid"]):
                f.write("v %s %s %.3f %.3f %.3f %.4f %.4f\n" % (f3(p), f3(nn), col[0], col[1], col[2], r, s))
            for t in L["t"]:
                f.write("t %d %d %d\n" % t)
    return path


# ---------------------------------------------------------------- ảnh xem trước

def lid_object(name, L, img, close):
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(v) for v in L["v"]], [], [tuple(t) for t in L["t"]])
    colattr = me.color_attributes.new(name="Fur", type='FLOAT_COLOR', domain='POINT')
    for vi, col in enumerate(L["col"]):
        colattr.data[vi].color = tuple(float(x) ** 2.2 for x in col[:3]) + (1.0,)   # file ghi sRGB, Blender cần linear
    lid = me.uv_layers.new(name="Lid")
    for poly in me.polygons:
        for li, vi in zip(poly.loop_indices, poly.vertices):
            lid.data[li].uv = L["lid"][vi]
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    m.blend_method = 'BLEND'
    nt = m.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    tex = nt.nodes.new("ShaderNodeVertexColor")
    tex.layer_name = "Fur"
    luv = nt.nodes.new("ShaderNodeUVMap")
    luv.uv_map = "Lid"
    sep = nt.nodes.new("ShaderNodeSeparateXYZ")
    nt.links.new(luv.outputs[0], sep.inputs[0])
    # cùng công thức với shader PawAI/ModelLid (LidCover)
    def math(op, a, b=None):
        nd = nt.nodes.new("ShaderNodeMath")
        nd.operation = op
        for k, x in enumerate((a, b)):
            if x is None:
                continue
            if isinstance(x, (int, float)):
                nd.inputs[k].default_value = x
            else:
                nt.links.new(x, nd.inputs[k])
        return nd.outputs[0]

    r, s = sep.outputs[0], sep.outputs[1]
    bow = math('MULTIPLY', math('SUBTRACT', 1.0, math('MULTIPLY', r, r)), 0.24 * close)   # mí cong ◡
    meet = -0.12
    topE = math('SUBTRACT', REACH * (1 - close) + meet * close, bow)
    botE = math('SUBTRACT', -REACH * (1 - close) + meet * close, bow)
    dTop = math('SUBTRACT', s, topE)          # > 0 = phủ mí trên
    dBot = math('SUBTRACT', botE, s)          # > 0 = phủ mí dưới
    cover = math('MAXIMUM', dTop, dBot)
    rad = math('SQRT', math('ADD', math('MULTIPLY', r, r), math('MULTIPLY', s, s)))
    edge = math('SUBTRACT', 1.0, math('MULTIPLY', math('SUBTRACT', rad, FADE), 1 / (REACH - FADE)))
    alpha = math('MULTIPLY', math('GREATER_THAN', cover, 0.0), math('MINIMUM', 1.0, math('MAXIMUM', edge, 0.0)))
    lash = math('LESS_THAN', cover, 0.1)   # viền mi tối sát mép mí
    dark = math('SUBTRACT', 1.0, math('MULTIPLY', lash, 0.8))
    mix = nt.nodes.new("ShaderNodeMixRGB")
    mix.blend_type = 'MULTIPLY'
    mix.inputs[0].default_value = 1.0
    nt.links.new(tex.outputs[0], mix.inputs[1])
    comb = nt.nodes.new("ShaderNodeCombineXYZ")
    for k in range(3):
        nt.links.new(dark, comb.inputs[k])
    nt.links.new(comb.outputs[0], mix.inputs[2])
    emis = nt.nodes.new("ShaderNodeEmission")
    nt.links.new(mix.outputs[0], emis.inputs[0])
    tr = nt.nodes.new("ShaderNodeBsdfTransparent")
    mx = nt.nodes.new("ShaderNodeMixShader")
    nt.links.new(alpha, mx.inputs[0])
    nt.links.new(tr.outputs[0], mx.inputs[1])
    nt.links.new(emis.outputs[0], mx.inputs[2])
    nt.links.new(mx.outputs[0], out.inputs[0])
    ob.data.materials.append(m)
    return ob


def preview(name, mesh, arm, img, eyes, lids, out_dir):
    sc = bpy.context.scene
    m = bpy.data.materials.new("body")
    m.use_nodes = True
    nt = m.node_tree
    t = nt.nodes.new("ShaderNodeTexImage")
    t.image = img
    e = nt.nodes.new("ShaderNodeEmission")
    nt.links.new(t.outputs[0], e.inputs[0])
    nt.links.new(e.outputs[0], nt.nodes["Material Output"].inputs[0])
    mesh.data.materials.clear()
    mesh.data.materials.append(m)
    sc.render.engine = 'CYCLES'
    sc.cycles.samples = 6
    sc.cycles.use_denoising = False
    sc.cycles.device = 'CPU'
    w = bpy.data.worlds.new("w")
    sc.world = w
    sc.render.resolution_x = sc.render.resolution_y = 360
    sc.render.film_transparent = False
    cam = bpy.data.cameras.new("cam")
    cam.type = 'ORTHO'
    c = (eyes[0]["c"] + eyes[1]["c"]) / 2
    sep = (eyes[0]["c"] - eyes[1]["c"]).length
    cam.ortho_scale = sep * 2.0
    co = bpy.data.objects.new("cam", cam)
    sc.collection.objects.link(co)
    sc.camera = co
    co.location = c + Vector((0, -2, 0))
    co.rotation_euler = Vector((0, 1, 0)).to_track_quat('-Z', 'Z').to_euler()
    files = []
    for k, close in enumerate(PREVIEW_CLOSE):
        objs = [lid_object("lid%d_%d" % (k, i), L, img, close) for i, L in enumerate(lids)]
        path = os.path.abspath(os.path.join(out_dir, "%s_%d.png" % (name, k)))
        sc.render.filepath = path
        bpy.ops.render.render(write_still=True)
        files.append(path)
        for o in objs:
            bpy.data.objects.remove(o, do_unlink=True)
    return files


# ---------------------------------------------------------------- chạy

def run(name, out_dir):
    mesh, arm, img, px = load(name)
    eyes = find_eyes(mesh, arm, px)
    eyes.sort(key=lambda e: -e["c"].x)
    bone, weights = dominant_bone(mesh, arm, set().union(*(e["verts"] for e in eyes)))
    if bone != "head":
        warn("%s: vùng mắt ăn xương %s (%s)" % (name, bone, weights))
    me = mesh.data
    mw = mesh.matrix_world
    bvh = BVHTree.FromPolygons([mw @ v.co for v in me.vertices], [tuple(p.vertices) for p in me.polygons])
    lids = [build_lid(mesh, bvh, e, px) for e in eyes]
    ratio = eyes[0]["a_raw"] / max(eyes[1]["a_raw"], 1e-6)
    if not 0.6 < ratio < 1.67:
        warn("%s: 2 mắt dò ra lệch cỡ (%.2f), đã nới mắt nhỏ cho bằng" % (name, ratio))
    refs = [(n, bone_pos(arm, n)) for n in ("head", "socket_head_top", "socket_mouth")]
    path = write(name, bone, eyes, lids, refs)
    for e, L in zip(eyes, lids):
        print("EYE %s c=%s a=%.4f b=%.4f verts=%d tris=%d" % (name, tuple(round(x, 3) for x in b2u(e["c"])), e["a"], e["b"],
                                                                         len(L["v"]), len(L["t"])))
    if out_dir:
        os.makedirs(out_dir, exist_ok=True)
        preview(name, mesh, arm, img, eyes, lids, out_dir)
    print("LIDS_OK", name, path)


def main():
    a = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    out_dir = None
    names = []
    i = 0
    while i < len(a):
        if a[i] == "--preview":
            out_dir = a[i + 1]
            i += 2
            continue
        if a[i] == "--all":
            names += ALL
        else:
            names.append(a[i])
        i += 1
    for n in names:
        run(n, out_dir)


if __name__ == "__main__":
    main()
