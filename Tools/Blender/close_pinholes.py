"""
Bịt lỗ thủng li ti trên lưới 1 model thú (18/12: Cat_Ultimate_Steel nhìn có chấm đen trên lông).

Lúc giảm tam giác model gen, vỏ ngoài và vỏ trong của thân dính vào nhau ở vài trăm chỗ, để lại các "đường hầm" hình tam giác / tứ giác
cỡ 5–20 mm xuyên qua lớp lông: nhìn qua lỗ thấy mặt trong tối. Lưới vẫn kín về topo (không có viền hở) nên lệnh lấp lỗ thường không thấy.

  1. tìm vòng 3 / 4 cạnh không phải là mặt, mặt kề bên ngoài gần phẳng với nó, phía sau trống và nhìn thấy màu tối hơn hẳn xung quanh;
  2. thêm mặt bịt dùng đúng các đỉnh có sẵn (trọng số xương giữ nguyên), UV mượn của mặt kề nên cùng màu lông;
  3. ghi thẳng vào mảng số của FBX (parse → thêm mặt → ghi lại): xương, trọng số, ảnh nhúng, thiết lập khác không đổi.

Chạy (pip install bpy numpy pillow), đứng ở gốc repo:
  python Tools/Blender/close_pinholes.py Cat_Ultimate_Steel [--dry]
Lưới đổi số mặt nên Unity sẽ tự import lại model.
"""
import argparse
import os
import sys
import zlib  # noqa: F401  (io_scene_fbx cần)

import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from PIL import Image

sys.path.insert(0, os.path.join(bpy.utils.system_resource('SCRIPTS'), "addons_core"))
from io_scene_fbx import data_types as dt, encode_bin, parse_fbx  # noqa: E402

RES = "Assets/PawAI/Resources"
ADD = {dt.INT8: "add_int8", dt.INT16: "add_int16", dt.BOOL: "add_bool", dt.CHAR: "add_char", dt.INT32: "add_int32",
       dt.FLOAT32: "add_float32", dt.FLOAT64: "add_float64", dt.INT64: "add_int64", dt.BYTES: "add_bytes", dt.STRING: "add_string",
       dt.INT32_ARRAY: "add_int32_array", dt.INT64_ARRAY: "add_int64_array", dt.FLOAT32_ARRAY: "add_float32_array",
       dt.FLOAT64_ARRAY: "add_float64_array", dt.BOOL_ARRAY: "add_bool_array", dt.BYTE_ARRAY: "add_byte_array"}


def encode(e, new):
    """Cây parse_fbx → cây encode_bin; `new` = {id(phần tử): mảng thay}."""
    out = encode_bin.FBXElem(e.id)
    for i, (v, t) in enumerate(zip(e.props, e.props_type)):
        getattr(out, ADD[t])(new[id(e)] if i == 0 and id(e) in new else v)
    for c in e.elems:
        if c is not None:
            out.elems.append(encode(c, new))
    return out


def child(e, name):
    return next((c for c in e.elems if c is not None and c.id == name), None)


def same(a, b):
    if a.id != b.id or bytes(a.props_type) != bytes(b.props_type) or len(a.elems) != len(b.elems):
        return False
    for x, y in zip(a.props, b.props):
        if (np.asarray(x) != np.asarray(y)).any() if hasattr(x, "__len__") and not isinstance(x, (bytes, str)) else x != y:
            return False
    return all(same(x, y) for x, y in zip(a.elems, b.elems) if x is not None)


def cycles(F, V):
    nb, ef = {}, {}
    for i, f in enumerate(F):
        for a, b in zip(f, np.roll(f, -1)):
            nb.setdefault(a, set()).add(b)
            nb.setdefault(b, set()).add(a)
            ef.setdefault((min(a, b), max(a, b)), []).append(i)
    faces = {tuple(sorted(f)) for f in F}
    out = []
    for a in nb:
        for b in nb[a]:
            if b > a:
                out += [(a, b, c) for c in nb[a] & nb[b] if c > b and (a, b, c) not in faces]
    for a in nb:   # tứ giác a-b-c-d: a, c không nối nhau, b, d không nối nhau, bé hơn 3 cm
        far = {}
        for b in nb[a]:
            for c in nb[b]:
                if c > a and c not in nb[a] and (V[a] - V[c]).length < 0.03:
                    far.setdefault(c, []).append(b)
        for c, bs in far.items():
            for i, b in enumerate(bs):
                out += [(a, b, c, d) for d in bs[i + 1:] if d not in nb[b] and min(b, d) > a and (V[b] - V[d]).length < 0.03]
    return out, ef


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("name")
    ap.add_argument("--dry", action="store_true")
    ap.add_argument("--dark", type=float, default=0.88, help="màu nhìn qua lỗ tối hơn mặt kề × chừng này thì bịt")
    ap.add_argument("--deep", type=float, default=0.012, help="hoặc lỗ sâu hơn chừng này (m)")
    a = ap.parse_args()
    path = os.path.join(RES, "Pets/Species", a.name + ".fbx")
    img = np.asarray(Image.open(os.path.join(RES, "ModelTextures", a.name + "_Albedo.jpg")).convert("L"), np.float32) / 255
    root, ver = parse_fbx.parse(path)
    geo = next(c for c in child(root, b"Objects").elems if c is not None and c.id == b"Geometry" and c.props[2] == b"Mesh")
    vtx = np.array(child(geo, b"Vertices").props[0], np.float64).reshape(-1, 3)
    pvi = np.array(child(geo, b"PolygonVertexIndex").props[0], np.int32)
    assert (pvi[2::3] < 0).all() and len(pvi) % 3 == 0, "lưới phải toàn tam giác"
    F = np.where(pvi < 0, ~pvi, pvi).reshape(-1, 3)
    unit = 1.24 / np.ptp(vtx, axis=0).max()   # về mét (mèo dài ~1,24 m) để dùng ngưỡng theo mét
    V = [Vector(v * unit) for v in vtx]
    lu = child(geo, b"LayerElementUV")
    uv = np.array(child(lu, b"UV").props[0], np.float64).reshape(-1, 2)
    uvi = np.array(child(lu, b"UVIndex").props[0], np.int32).reshape(-1, 3)
    ln = child(geo, b"LayerElementNormal")
    nrm = np.array(child(ln, b"Normals").props[0], np.float64).reshape(-1, 3)
    assert child(ln, b"MappingInformationType").props[0] == b"ByPolygonVertex" and len(nrm) == len(pvi)
    flist = [tuple(int(x) for x in f) for f in F]
    bvh = BVHTree.FromPolygons(V, flist)
    N = [(V[f[1]] - V[f[0]]).cross(V[f[2]] - V[f[0]]).normalized() for f in flist]
    size = img.shape[0]

    def lum(i, w=(1 / 3, 1 / 3, 1 / 3)):
        t = np.asarray(w) @ uv[uvi[i]]
        return img[int(np.clip((1 - t[1]) * size, 0, size - 1)), int(np.clip(t[0] * size, 0, size - 1))]

    def seen(p, n):
        """Nhìn từ ngoài vào qua điểm p: (độ sâu tới mặt đầu tiên, độ sáng chỗ đó)."""
        loc, _, i, d = bvh.ray_cast(p + n * 0.002, -n)
        if i is None:
            return 9.0, 0.0
        A, B, C = (V[k] for k in flist[i])
        v0, v1, v2 = B - A, C - A, loc - A
        d00, d01, d11, d20, d21 = v0.dot(v0), v0.dot(v1), v1.dot(v1), v2.dot(v0), v2.dot(v1)
        den = d00 * d11 - d01 * d01 or 1e-12
        s, t = (d11 * d20 - d01 * d21) / den, (d00 * d21 - d01 * d20) / den
        return d - 0.002, lum(i, (1 - s - t, s, t))

    cyc, ef = cycles(flist, V)
    caps = []   # (3 đỉnh, 3 chỉ số UV)
    used = set()
    holes = 0
    for c in sorted(cyc, key=len):
        if any(frozenset(x) in used for x in ([c] if len(c) == 3 else [(c[0], c[1], c[2]), (c[0], c[2], c[3])])):
            continue
        for o in (c, c[::-1]):
            P = [V[i] for i in o]
            n = Vector((0, 0, 0))
            for p, q in zip(P, P[1:] + P[:1]):
                n += p.cross(q)
            if n.length < 1e-8:
                continue
            n.normalize()
            m = sum(P, Vector((0, 0, 0))) / len(P)
            if max(abs((p - m).dot(n)) for p in P) > 0.004:
                continue
            # mặt kề phía ngoài của từng cạnh: gần phẳng với miếng bịt và nằm NGOÀI vòng
            side = []
            for x, y in zip(o, o[1:] + o[:1]):
                best = None
                for i in ef[(min(x, y), max(x, y))]:
                    z = next(k for k in flist[i] if k not in (x, y))
                    out = (V[y] - V[x]).cross(n)
                    if N[i].dot(n) > 0.45 and (V[z] - V[x]).dot(out) > 0 and (best is None or N[i].dot(n) > N[best[0]].dot(n)):
                        best = (i, x, y, z)
                side.append(best)
            if sum(s is not None for s in side) < len(o) - (1 if len(o) == 3 else 0):
                continue
            up = bvh.ray_cast(m + n * 0.002, n)[3]
            if up is not None and up < 0.012:
                continue   # bị che ngay phía trên: không ai thấy
            pts = [m] + [m * 0.45 + p * 0.55 for p in P]
            look = [seen(p, n) for p in pts]
            if min(d for d, _ in look) < 0.0015:
                continue   # đã có mặt sát đó (lõm nông)
            ring = np.median([lum(s[0]) for s in side if s])
            if not (look[0][1] < ring * a.dark or look[0][0] > a.deep):
                continue
            tris = [o] if len(o) == 3 else [(o[0], o[1], o[2]), (o[0], o[2], o[3])]
            # UV: mượn nguyên tam giác UV của mặt kề có độ sáng gần giữa nhất (đỉnh thứ 3 lấy của đỉnh đối)
            pick = min((s for s in side if s), key=lambda s: abs(lum(s[0]) - ring))
            fi, x, y, z = pick
            at = {k: int(uvi[fi][flist[fi].index(k)]) for k in (x, y, z)}
            for t in tris:
                caps.append((t, [at.get(k, at[z]) if k in (x, y) else at[z] for k in t], n))
                used.add(frozenset(t))
            holes += 1
            break
    area = sum((V[t[1]] - V[t[0]]).cross(V[t[2]] - V[t[0]]).length / 2 for t, _, _ in caps)
    print("vòng xét:", len(cyc), "· lỗ bịt:", holes, "· mặt thêm:", len(caps), "· diện tích (cm²):", round(area * 1e4, 1))
    if a.dry or not caps:
        return
    vn = np.zeros((len(vtx), 3))
    np.add.at(vn, F.ravel(), nrm)
    new = {}

    def put(parent, name, extra, dtype):
        e = child(parent, name)
        new[id(e)] = np.concatenate([np.asarray(e.props[0], dtype), np.asarray(extra, dtype).ravel()])

    put(geo, b"PolygonVertexIndex", [[t[0], t[1], ~t[2]] for t, _, _ in caps], np.int32)
    put(lu, b"UVIndex", [u for _, u, _ in caps], np.int32)
    cn = np.repeat(np.array([list(n) for _, _, n in caps]), 3, axis=0)
    put(ln, b"Normals", cn, np.float64)
    w = child(ln, b"NormalsW")
    if w is not None:
        put(ln, b"NormalsW", np.ones(len(cn)), np.float64)
    for lay in [c for c in geo.elems if c is not None and c.id.startswith(b"LayerElement") and c not in (lu, ln)]:
        how = child(lay, b"MappingInformationType").props[0]
        print("  lớp", lay.id.decode(), how.decode())
        if how == b"ByPolygon":
            for nm, ty in ((b"Smoothing", np.int32), (b"Materials", np.int32)):
                e = child(lay, nm)
                if e is not None:
                    put(lay, nm, np.full(len(caps), np.asarray(e.props[0])[0]), ty)
        else:
            assert how == b"AllSame", "lớp " + lay.id.decode() + " cần xử lý thêm: " + how.decode()
    top = encode(root, new)
    tmp = path + ".tmp"
    encode_bin.write(tmp, top, ver)
    back, _ = parse_fbx.parse(tmp)
    diff = [c.id for c, d in zip(child(root, b"Objects").elems, child(back, b"Objects").elems) if c is not None and c is not geo and not same(c, d)]
    assert not diff, "phần khác của FBX bị đổi: %s" % diff
    os.replace(tmp, path)
    print("ghi", path, "· tam giác", len(F), "→", len(F) + len(caps))


main()
