"""
Cắt râu gen hỏng khỏi model mèo rồi vá lại da mõm (02/01/2027, Dat: "model mèo đang lỗi phần râu").

Hunyuan nặn râu thành que lưới dày 6–10 mm, cụt, dính chùm vào mõm: nhìn như ngón tay, tô theo màu lông. Mỗi que là 1 mảnh UV bé xíu nằm sát mảnh
lửa / vây nên nhìn xa (mip) còn bị lem màu hệ. Râu thật giờ do code vẽ (Scripts/Pet/Look/Whiskers.cs), nên ở đây:

  1. tìm que râu: mặt lưới mỏng (bắn tia vào trong gặp mặt kia ngay) quanh mõm, lan ra hết chùm, nới thêm 1 vòng cho hết gốc râu;
  2. cắt đi, mỗi lỗ vá bằng 1 miếng da cong mượt nối liền da xung quanh (tấm mỏng ít cong nhất); dùng lại đỉnh của râu cũ nên trọng số xương, cụm
     xương trong FBX giữ nguyên;
  3. miếng vá có mảnh UV riêng đặt ở chỗ trống của ảnh, màu pha mượt từ viền lỗ;
  4. ghi thẳng vào FBX + ảnh _Albedo.jpg. Chạy tiếp coat_masks.py cho model đó để nướng lại _Coat / _Mark.

Chạy, đứng ở gốc repo:
  blender -b --factory-startup -P Tools/Blender/trim_whiskers.py -- Cat_Adult_Fire [...] [--dry]
"""
import os
import sys

import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from mathutils.geometry import delaunay_2d_cdt
from PIL import Image

sys.path.insert(0, os.path.join(bpy.utils.system_resource('SCRIPTS'), "addons"))
sys.path.insert(0, os.path.join(bpy.utils.system_resource('SCRIPTS'), "addons_core"))
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from io_scene_fbx import encode_bin, parse_fbx  # noqa: E402
from fbx_arrays import child, encode, same  # noqa: E402

RES = "Assets/PawAI/Resources"
DENSE = 1100       # điểm ảnh trên mét của miếng vá (bằng cỡ da mặt trong ảnh 2048)
MARGIN = 14        # chừa quanh mảnh UV (điểm ảnh, ảnh 2048)
unit = lambda v: v / max(1e-12, np.linalg.norm(v))


def face_frame(name, P):
    """Mũi + trục phải / trên / trước của mặt + khoảng cách 2 mắt (cùng cách với MorphAnchors.FindNose)."""
    rows = [list(map(float, l.split()[1:])) for l in open(os.path.join(RES, "Pets/Lids", name + ".txt"), encoding="utf-8") if l.startswith("eye ")]
    rows.sort(key=lambda r: r[0])
    c, n = np.array([r[:3] for r in rows]), np.array([r[3:6] for r in rows])
    mid, right = c.mean(0), c[1] - c[0]
    d = np.linalg.norm(right)
    right[1] = 0
    right, up = unit(right), np.array([0.0, 1.0, 0.0])
    fwd = np.cross(right, up)
    if fwd @ n.sum(0) < 0:
        fwd = -fwd
    q = (P - mid) / d
    k = np.where((q[:, 1] < -0.12) & (q[:, 1] > -1.1) & (abs(q @ right) < 0.22) & (q @ fwd < 1.6))[0]
    return P[k[np.argmax((q @ fwd)[k])]], right, up, fwd, d


def groups(F, pick, edges=False):
    """Chia các mặt trong `pick` thành cụm dính nhau (chung đỉnh, hay chung cạnh)."""
    at = {}
    for i in pick:
        keys = F[i] if not edges else [tuple(sorted((F[i][a], F[i][a - 1]))) for a in range(3)]
        for k in keys:
            at.setdefault(k if edges else int(k), []).append(i)
    par = {i: i for i in pick}

    def root(a):
        while par[a] != a:
            par[a] = par[par[a]]
            a = par[a]
        return a
    for l in at.values():
        for i in l[1:]:
            par[root(i)] = root(l[0])
    out = {}
    for i in pick:
        out.setdefault(root(i), []).append(i)
    return sorted(out.values(), key=len, reverse=True)


def loops_of(F, keep):
    """Vòng biên của phần lưới giữ lại, mỗi vòng theo chiều mà miếng vá cần. None = có đỉnh bị 2 vòng đi qua."""
    half = {}
    for i in np.where(keep)[0]:
        for a in range(3):
            half[(F[i][a], F[i][(a + 1) % 3])] = i
    nxt = {}
    for (a, b) in half:
        if (b, a) not in half:
            if b in nxt:
                return None, b
            nxt[b] = a     # miếng vá đi ngược chiều cạnh của mặt giữ lại
    out = []
    while nxt:
        s = next(iter(nxt))
        loop = [s]
        v = nxt.pop(s)
        while v != s:
            loop.append(v)
            v = nxt.pop(v)
        out.append(loop)
    return out, None


def main(name, dry):
    path = os.path.join(RES, "Pets/Species", name + ".fbx")
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=path)
    ob = max((o for o in bpy.data.objects if o.type == 'MESH'), key=lambda o: len(o.data.vertices))
    mw = np.array(ob.matrix_world)
    root, ver = parse_fbx.parse(path)
    geo = next(c for c in child(root, b"Objects").elems if c is not None and c.id == b"Geometry" and c.props[2] == b"Mesh")
    vtx = np.array(child(geo, b"Vertices").props[0], np.float64).reshape(-1, 3)
    pvi = np.array(child(geo, b"PolygonVertexIndex").props[0], np.int32)
    assert (pvi[2::3] < 0).all() and len(pvi) % 3 == 0, "lưới phải toàn tam giác"
    F = np.where(pvi < 0, ~pvi, pvi).reshape(-1, 3)
    co = np.array([v.co for v in ob.data.vertices])
    assert len(co) == len(vtx)
    w = co @ mw[:3, :3].T + mw[:3, 3]
    P = np.stack([-w[:, 0], w[:, 2], -w[:, 1]], 1)                    # toạ độ Unity của model (m)
    A = np.linalg.lstsq(np.c_[P, np.ones(len(P))], vtx, rcond=None)[0]   # Unity → số ghi trong FBX
    assert abs(np.c_[P, np.ones(len(P))] @ A - vtx).max() < 1e-3 * np.ptp(vtx)
    lu, ln = child(geo, b"LayerElementUV"), child(geo, b"LayerElementNormal")
    uv = np.array(child(lu, b"UV").props[0], np.float64).reshape(-1, 2)
    uvi = np.array(child(lu, b"UVIndex").props[0], np.int32).reshape(-1, 3)
    nrm = np.array(child(ln, b"Normals").props[0], np.float64).reshape(-1, 3, 3)
    assert child(ln, b"MappingInformationType").props[0] == b"ByPolygonVertex" and len(nrm) == len(F)
    M = np.linalg.inv(A[:3].T)                                       # hướng: FBX → Unity (A là phép quay × cỡ)
    M = M * abs(np.linalg.det(M)) ** (-1 / 3)
    vn = nrm @ M.T
    C, N = P[F].mean(1), np.cross(P[F[:, 1]] - P[F[:, 0]], P[F[:, 2]] - P[F[:, 0]])
    N /= np.linalg.norm(N, axis=1, keepdims=True) + 1e-12
    turn = np.sign((N * vn.mean(1)).sum(1).sum())                     # +1: thứ tự đỉnh cho pháp tuyến hướng ra
    N *= turn

    # 1. que râu
    nose, right, up, fwd, d = face_frame(name, P)
    X, Y, Z = (C - nose) @ right / d, (C - nose) @ up / d, (C - nose) @ fwd / d
    zone = (abs(X) < 1.6) & (Y > -0.95) & (Y < 0.3) & (Z > -0.95) & (abs(X) > 0.16)
    bvh = BVHTree.FromPolygons([Vector(p) for p in P], [tuple(int(i) for i in f) for f in F])
    thick = np.full(len(F), 9.0)
    for i in np.where(zone)[0]:
        hit = bvh.ray_cast(Vector(C[i] - N[i] * 2e-4), Vector(-N[i]), 0.1)[3]
        if hit is not None:
            thick[i] = hit
    cut, loose = np.zeros(len(F), bool), np.zeros(len(F), bool)
    for g in groups(F, range(len(F)), edges=True)[1:]:                # râu là mảnh lưới rời (Ultimate Bóng Tối): bỏ cả mảnh, da dưới còn nguyên
        if len(g) <= 120 and zone[g].all() and Z[g].max() > -0.75 and np.ptp(P[F[g]].reshape(-1, 3), axis=0).max() > 0.02:
            loose[g] = True
            print("  mảnh rời", len(g), "mặt · tâm (d)", X[g].mean().round(2), Y[g].mean().round(2), Z[g].mean().round(2))
    thick[loose] = 9.0
    for g in groups(F, np.where(thick < 0.085 * d)[0]):
        root_x = np.sort(abs(X[g]))[: max(1, len(g) // 8)].mean()
        if len(g) >= 5 and "--loose" not in sys.argv and 0.15 < root_x < 0.8 and Z[g].max() > -0.62:
            cut[g] = True
    print(name, "· d =", round(d, 3), "· mặt mỏng quanh mõm:", int(cut.sum()), "· mặt của râu rời:", int(loose.sum()))
    if not cut.any() and not loose.any():
        return
    near = thick < 0.22 * d                                          # chỗ các que dính chùm: dày hơn 1 que nhưng vẫn mỏng hơn mõm
    while True:
        v = np.zeros(len(P), bool)
        v[F[cut]] = True
        more = near & ~cut & v[F].any(1)
        if not more.any():
            break
        cut |= more
    v[:] = False
    v[F[cut]] = True
    cut |= v[F].any(1) | loose
    loops = []
    for _ in range(12 if cut.sum() > loose.sum() else 0):
        keep = ~cut
        parts = groups(F, np.where(keep)[0], edges=True)
        for g in parts[1:]:                                          # mảnh vụn còn sót giữa chùm râu (mảnh rời ở chỗ khác thì kệ)
            if zone[g].all() and Z[g].max() > -0.62:
                cut[g] = True
        keep = ~cut
        edge = {}
        for i in np.where(keep)[0]:
            for a in range(3):
                k = tuple(sorted((int(F[i][a]), int(F[i][(a + 1) % 3]))))
                edge[k] = edge.get(k, 0) + 1
        ear = [i for i in np.where(keep & zone)[0] if sum(edge[tuple(sorted((int(F[i][a]), int(F[i][(a + 1) % 3]))))] == 1 for a in range(3)) >= 2]
        if ear:
            cut[ear] = True
            continue
        loops, bad = loops_of(F, keep)
        if loops is not None:
            break
        cut |= (F == bad).any(1)
    assert loops is not None, "biên lỗ rối"
    V0 = {int(i) for i in F[cut].ravel()}
    loops = [l for l in loops if set(l) <= V0]                         # lỗ có sẵn từ trước thì không đụng
    used = np.zeros(len(P), bool)
    used[F[~cut]] = True
    spare = [i for i in sorted(V0) if not used[i]]                   # đỉnh râu cũ: dùng lại cho miếng vá
    names = {g.index: g.name for g in ob.vertex_groups}
    tally, slack = {}, 0.0
    jaw, other = np.zeros(len(P)), np.zeros(len(P))
    for i in range(len(P)):
        for g in ob.data.vertices[i].groups:
            if names[g.group] == "jaw":
                jaw[i] = g.weight
            elif names[g.group] != "head":
                other[i] += g.weight
    for i in V0:
        for g in ob.data.vertices[i].groups:
            tally[names[g.group]] = tally.get(names[g.group], 0) + g.weight
    print("  cắt", int(cut.sum()), "mặt ·", len(loops), "lỗ · trọng số xương:", {k: round(x / len(V0), 3) for k, x in tally.items()})

    # 2. vá
    Q, newF, patches = P.copy(), [], []
    fixed_nb = [set() for _ in range(len(P))]
    for a, b, c in F[~cut]:
        fixed_nb[a] |= {b, c}
        fixed_nb[b] |= {a, c}
        fixed_nb[c] |= {a, b}
    for loop in loops:
        n = len(loop)
        ring1 = set().union(*(fixed_nb[i] for i in loop)) - set(loop)
        B = P[loop]
        axis = unit(sum(np.cross(B[i] - B.mean(0), B[(i + 1) % n] - B.mean(0)) for i in range(n))) * turn
        e1 = unit(np.cross(axis, [0.0, 1.0, 0.0]) if abs(axis[1]) < 0.9 else np.cross(axis, [1.0, 0, 0]))
        e2 = np.cross(axis, e1)
        p2 = np.stack([(B - B.mean(0)) @ e1, (B - B.mean(0)) @ e2], 1)
        h = float(np.clip(np.linalg.norm(B - np.roll(B, -1, 0), axis=1).mean(), 0.006, 0.014))
        lo, hi = p2.min(0), p2.max(0)
        pts = []
        for r, y in enumerate(np.arange(lo[1], hi[1], h * 0.87)):
            for x in np.arange(lo[0] + (r % 2) * h / 2, hi[0], h):
                a, b = p2, np.roll(p2, -1, 0)
                inside = np.sum(((a[:, 1] > y) != (b[:, 1] > y)) & (x < (b[:, 0] - a[:, 0]) * (y - a[:, 1]) / (b[:, 1] - a[:, 1] + 1e-15) + a[:, 0])) % 2
                t = np.clip((([x, y] - a) * (b - a)).sum(1) / (((b - a) ** 2).sum(1) + 1e-15), 0, 1)
                if inside and np.linalg.norm(a + (b - a) * t[:, None] - [x, y], axis=1).min() > 0.55 * h:
                    pts.append((x, y))
        allp = [Vector(p) for p in np.r_[p2, np.array(pts).reshape(-1, 2)]]
        vo, _, fo, ov, _, _ = delaunay_2d_cdt(allp, [], [list(range(n))], 1, 1e-7)
        assert len(vo) == len(allp) and all(len(f) == 3 for f in fo), "miếng vá phải tự tạo đỉnh: viền lỗ gấp nếp"
        back = [o[0] for o in ov]
        tri = [[back[k] for k in f] for f in fo]
        # mỗi đỉnh mới mượn 1 đỉnh râu cũ có trọng số hàm gần nhất với da quanh đó (há miệng thì miếng vá kéo theo đều)
        take = []
        for p in pts:
            k = 1 / (((p2 - p) ** 2).sum(1) + 1e-7)
            want = (k * jaw[loop]).sum() / k.sum()
            best = min(spare, key=lambda i: abs(jaw[i] - want) + 2 * other[i])
            spare.remove(best)
            take.append(best)
            slack = max(slack, abs(jaw[best] - want))
        ids = list(loop) + take
        nb = {i: set() for i in ids}
        for t in tri:
            a, b, c = (ids[k] for k in t)
            nb[a] |= {b, c}
            nb[b] |= {a, c}
            nb[c] |= {a, b}
        for i in loop:
            nb[i] |= fixed_nb[i]
        for i in ring1:
            nb[i] = set(fixed_nb[i])
        # tấm mỏng ít cong nhất: viền lỗ được xê dịch nhẹ (gốc râu hay gồ lên), 2 vòng da ngoài đứng yên
        free = {v_: k for k, v_ in enumerate(ids)}
        rows = []
        for i, ns in nb.items():
            row, rhs = np.zeros(len(ids)), np.zeros(3)
            for j, c in [(i, 1.0)] + [(j, -1.0 / len(ns)) for j in ns]:
                if j in free:
                    row[free[j]] += c
                else:
                    rhs -= c * P[j]
            rows.append((row, rhs))
        for k, i in enumerate(loop):
            row = np.zeros(len(ids))
            row[k] = 0.25
            rows.append((row, 0.25 * P[i]))
        sol = np.linalg.lstsq(np.array([r for r, _ in rows]), np.array([r for _, r in rows]), rcond=None)[0]
        Q[ids] = sol
        # chiều tam giác: pháp tuyến phải hướng ra
        for t in tri:
            a, b, c = (ids[k] for k in t)
            if np.cross(Q[b] - Q[a], Q[c] - Q[a]) @ axis * turn < 0:
                b, c = c, b
            newF.append((a, b, c))
            patches.append(None)
        newF_start = len(newF) - len(tri)
        size = np.ptp(p2, axis=0)
        print("  lỗ", n, "cạnh · cỡ", (size * 1000).round().astype(int), "mm · thêm", len(pts), "đỉnh,", len(tri), "mặt · viền dời nhiều nhất",
              round(np.linalg.norm(sol[:n] - B, axis=1).max() * 1000, 1), "mm")
        patch = dict(ids=ids, loop=loop, tri=range(newF_start, len(newF)), e1=e1, e2=e2, axis=axis, mid=B.mean(0))
        patches[newF_start:] = [patch] * len(tri)
    print("  trọng số hàm lệch nhiều nhất", round(slack, 3))
    if dry:
        return
    hole = []
    for p in patches:
        if not any(p is q for q in hole):
            hole.append(p)
    newF = np.array(newF, np.int32)
    newF = newF.reshape(-1, 3)
    Q[spare] = Q[newF[0][0]] if len(newF) else P[F[~cut][0][0]]                                          # đỉnh râu dư: gom vào 1 điểm trên da (không mặt nào dùng)

    # 3. mảnh UV + màu
    img_path = os.path.join(RES, "ModelTextures", name + "_Albedo.jpg")
    img = np.asarray(Image.open(img_path).convert("RGB"), np.float32)
    H, W = img.shape[:2]
    from PIL import ImageDraw, ImageFilter
    mask = Image.new("L", (W, H), 0)
    dr = ImageDraw.Draw(mask)
    for i in np.where(~cut)[0]:
        dr.polygon([((uv[k][0] % 1.0) * W, (1 - uv[k][1] % 1.0) * H) for k in uvi[i]], fill=255, outline=255)
    newuv, newuvi = [], np.zeros((len(newF), 3), np.int32)
    img2 = img.copy()
    corner = {}
    for i in np.where(~cut)[0]:
        for a in range(3):
            corner.setdefault(int(F[i][a]), []).append(uvi[i][a])

    def sample(k):
        x, y = (uv[k][0] % 1) * W, (1 - uv[k][1] % 1) * H
        x0, y0 = int(np.clip(x, 2, W - 3)), int(np.clip(y, 2, H - 3))
        box, m = img[y0 - 2:y0 + 3, x0 - 2:x0 + 3].reshape(-1, 3), np.asarray(mask)[y0 - 2:y0 + 3, x0 - 2:x0 + 3].ravel() > 0
        return np.median(box[m] if m.any() else box, axis=0)
    for p in hole:
        pos = Q[p["ids"]]
        q2 = np.stack([(pos - p["mid"]) @ p["e1"], (pos - p["mid"]) @ p["e2"]], 1)
        lo = q2.min(0)
        for dense, margin in ((DENSE, MARGIN), (DENSE * 0.85, 12), (DENSE * 0.7, 12), (DENSE * 0.55, 10), (DENSE * 0.4, 10)):   # ảnh chật: mảnh nhỏ dần
            w_, h_ = (np.ceil((q2.max(0) - lo) * dense).astype(int) + 2 * margin).tolist()
            busy = np.asarray(mask.filter(ImageFilter.MaxFilter(2 * (margin // 2) + 1)), np.int64) > 0
            I = np.pad(np.cumsum(np.cumsum(busy, 0), 1), ((1, 0), (1, 0)))
            s = I[h_:, w_:] - I[:-h_, w_:] - I[h_:, :-w_] + I[:-h_, :-w_]
            free = np.argwhere(s[4:-4, 4:-4] == 0)
            if len(free):
                break
        assert len(free), "ảnh hết chỗ trống cho mảnh vá %dx%d" % (w_, h_)
        y0, x0 = free[0] + 4
        px = (q2 - lo) * dense + margin + [x0, y0]
        base = len(uv) + len(newuv)
        slot = {v_: base + k for k, v_ in enumerate(p["ids"])}
        newuv += [(x / W, 1 - y / H) for x, y in px]
        for t in p["tri"]:
            newuvi[t] = [slot[int(k)] for k in newF[t]]
        dr.rectangle([x0, y0, x0 + w_ - 1, y0 + h_ - 1], fill=255)
        # màu: viền lỗ + 1 vòng da ngoài, gần viền thì đúng màu viền; bỏ chấm tối của gốc râu (lệch hẳn khỏi trung vị)
        src = list(p["loop"]) + sorted(set().union(*(fixed_nb[i] for i in p["loop"])) - set(p["loop"]))
        col = np.array([np.mean([sample(k) for k in corner[i]], axis=0) for i in src])
        at = np.array([[(Q[i] - p["mid"]) @ p["e1"], (Q[i] - p["mid"]) @ p["e2"]] for i in src])
        lum = col.mean(1)
        ok = abs(lum - np.median(lum)) < 26
        yy, xx = np.mgrid[y0:y0 + h_, x0:x0 + w_]
        g2 = np.stack([(xx - x0 - margin + 0.5) / dense + lo[0], (yy - y0 - margin + 0.5) / dense + lo[1]], -1).reshape(-1, 2)
        d2 = ((g2[:, None] - at[ok][None]) ** 2).sum(-1) + 1e-7
        k = 1 / d2 ** 1.5
        img2[y0:y0 + h_, x0:x0 + w_] = ((k @ col[ok]) / k.sum(1, keepdims=True)).reshape(h_, w_, 3)
        print("  mảnh UV %dx%d ở (%d, %d) · màu %s · bỏ %d/%d mẫu lệch" % (w_, h_, x0, y0, col[ok].mean(0).round().astype(int), (~ok).sum(), len(ok)))

    # 4. pháp tuyến: mượt trên miếng vá và viền
    keepF = F[~cut]
    allF = np.r_[keepF, newF]
    fn = np.cross(Q[allF[:, 1]] - Q[allF[:, 0]], Q[allF[:, 2]] - Q[allF[:, 0]]) * turn
    acc = np.zeros((len(P), 3))
    for a in range(3):
        np.add.at(acc, allF[:, a], fn)
    acc /= np.linalg.norm(acc, axis=1, keepdims=True) + 1e-15
    rim = np.zeros(len(P), bool)
    for p in hole:
        rim[p["ids"]] = True
    un = vn[~cut].copy()
    hit = rim[keepF]
    un[hit] = acc[keepF][hit]
    un = np.r_[un, acc[newF]]
    fbxn = un @ np.linalg.inv(M).T
    fbxn /= np.linalg.norm(fbxn, axis=-1, keepdims=True) + 1e-15

    new = {}
    put = lambda parent, nm, arr, ty: new.__setitem__(id(child(parent, nm)), np.asarray(arr, ty).ravel())
    put(geo, b"Vertices", np.c_[Q, np.ones(len(Q))] @ A, np.float64)
    pv = allF.copy()
    pv[:, 2] = ~pv[:, 2]
    put(geo, b"PolygonVertexIndex", pv, np.int32)
    put(lu, b"UV", np.r_[uv, np.array(newuv).reshape(-1, 2)], np.float64)
    put(lu, b"UVIndex", np.r_[uvi[~cut], newuvi], np.int32)
    put(ln, b"Normals", fbxn, np.float64)
    if child(ln, b"NormalsW") is not None:
        put(ln, b"NormalsW", np.ones(3 * len(allF)), np.float64)
    for e in geo.elems:
        if e is None or e in (lu, ln) or not e.id.startswith(b"LayerElement"):
            continue
        how = child(e, b"MappingInformationType").props[0]
        if how == b"ByPolygon":
            for nm in (b"Smoothing", b"Materials"):
                c = child(e, nm)
                if c is not None:
                    a = np.asarray(c.props[0])
                    put(e, nm, np.r_[a[~cut], np.full(len(newF), a[0])], np.int32)
        else:
            assert how == b"AllSame", "lớp " + e.id.decode() + " cần xử lý thêm: " + how.decode()
    if child(geo, b"Edges") is not None:
        put(geo, b"Edges", [], np.int32)
    tmp = path + ".tmp"
    encode_bin.write(tmp, encode(root, new), ver)
    again, _ = parse_fbx.parse(tmp)
    diff = [c.id for c, e in zip(child(root, b"Objects").elems, child(again, b"Objects").elems) if c is not None and c is not geo and not same(c, e)]
    assert not diff, "phần khác của FBX bị đổi: %s" % diff
    os.replace(tmp, path)
    if hole:
        Image.fromarray(np.clip(img2 + 0.5, 0, 255).astype(np.uint8)).save(img_path, quality=95, subsampling=0)
    print("  TRIM_OK", name, "· tam giác", len(F), "→", len(allF))


args = sys.argv[sys.argv.index("--") + 1:]
for a in args:
    if not a.startswith("--"):
        main(a, "--dry" in args)
