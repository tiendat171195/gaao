"""
Vá lưới gen bị rối (02/01/2027): mặt quay vào trong, mép hở, pháp tuyến sai → trong game nhìn xuyên vào ruột bé, hoặc loang lổ sáng tối.

Chiều của từng mặt được quyết định bằng cách NHÌN: bắn tia ra 2 phía của mặt, phía nào thấy trời thì là mặt ngoài. (Lan theo cạnh chung như
Scripts/Pet/Look/MeshWinding không đủ cho 3 model này vì có cạnh dính 3-4 mặt và mép hở.)
  1. mặt thấy từ phía sau → lật; mặt khuất thì phía sau phải là thịt, không rõ nữa thì theo mặt kề;
  2. tấm mỏng thấy được cả 2 phía (mép hở) → thêm mặt sau;
  3. pháp tuyến ở chỗ vừa sửa + chỗ đang sai → tính lại theo các mặt cùng phía quanh đỉnh; chỗ đang đúng giữ nguyên;
  4. hai chỗ da cùng nhìn thấy mà dùng chung 1 mảnh ảnh → tách ra, mỗi chỗ 1 mảnh (hoa văn DNA hết loang lổ).
Chạy xong mọi mặt khớp pháp tuyến của nó, và MeshWinding.Repair (lúc Unity nhập model) để yên lưới đó.

  blender -b --factory-startup -P Tools/Blender/mend_mesh.py -- [--dry] Cat_Ultimate_Water Cat_Ultimate_Steel Cat_Ultimate_Shadow
"""
import os, sys
import bpy
import numpy as np
from PIL import Image
from mathutils import Vector
from mathutils.bvhtree import BVHTree

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from io_scene_fbx import encode_bin, parse_fbx
from fbx_arrays import child, encode, same
from mesh_sky import DIRS, SEEN, sky

RES = "Assets/PawAI/Resources/Pets/Species"
Z = 1024                                                             # cỡ ảnh vùng lông (coat_masks.py)
unit = lambda v: v / (np.linalg.norm(v, axis=-1, keepdims=True) + 1e-15)


def flesh(P, F, N, pick):
    """Mặt khuất: +1 nếu phía sau nó là thịt (tia đi từ đó cắt lưới số lẻ lần), -1 nếu ngược lại, 0 = không rõ. Đúng cả khi lưới có vỏ trong lẫn vỏ ngoài."""
    bvh = BVHTree.FromPolygons([Vector(p) for p in P], [tuple(int(i) for i in f) for f in F])
    out = np.zeros(len(F), int)
    for i in np.where(pick)[0]:
        odd = [0, 0]
        for side, s in enumerate((1, -1)):
            for d in DIRS[:15]:
                at, n = Vector(P[F[i]].mean(0) + N[i] * s * 3e-4), 0
                while n < 60:
                    hit = bvh.ray_cast(at, Vector(d), 4.0)
                    if hit[0] is None:
                        break
                    n, at = n + 1, hit[0] + Vector(d) * 1e-5
                odd[side] += n & 1
        if abs(odd[0] - odd[1]) >= 4:
            out[i] = 1 if odd[0] < odd[1] else -1
    return out


def texels(t):
    """Điểm ảnh nằm hẳn trong 1 tam giác UV (toạ độ điểm ảnh 1024)."""
    a, b, c = t
    det = (b[0] - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (b[1] - a[1])
    if abs(det) < 1e-6:
        return np.zeros((0, 2), int)
    x = np.arange(int(np.floor(t[:, 0].min())), int(np.ceil(t[:, 0].max())) + 1)
    y = np.arange(int(np.floor(t[:, 1].min())), int(np.ceil(t[:, 1].max())) + 1)[:, None]
    w1 = ((x - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (y - a[1])) / det
    w2 = ((b[0] - a[0]) * (y - a[1]) - (x - a[0]) * (b[1] - a[1])) / det
    i, j = np.nonzero((w1 >= 0.02) & (w2 >= 0.02) & (w1 + w2 <= 0.98))
    return np.stack([y[i, 0], x[j]], 1)


def grow(m, k):
    for _ in range(k):
        m = m | np.roll(m, 1, 0) | np.roll(m, -1, 0) | np.roll(m, 1, 1) | np.roll(m, -1, 1)
    return m


def unstack(uv, uvi, seen, img):
    """Hai chỗ da nhìn thấy được mà dùng chung 1 mảnh ảnh (Ultimate Bóng Tối: 9%) thì hoa văn DNA của chỗ này hiện lên chỗ kia. Dời mảnh nhỏ hơn
    sang chỗ trống của ảnh, chép màu theo. Trả uv, uvi, ảnh mới, số mảnh đã dời."""
    U = uv[uvi] * Z - 0.5
    cell = [texels(t) for t in U]
    root = np.arange(len(uv))

    def find(a):
        while root[a] != a:
            root[a] = root[root[a]]
            a = root[a]
        return a
    for a, b, c in uvi:
        root[find(b)] = find(a)
        root[find(c)] = find(a)
    charts = {}
    for i, t in enumerate(uvi):
        charts.setdefault(find(t[0]), []).append(i)
    # mảnh tự chồng lên chính nó: tách thành vài mảnh
    pieces, mark = [], np.full((Z, Z), -1)
    for g in charts.values():
        g = sorted(g, key=lambda i: -len(cell[i]))
        while g:
            k, take, left = len(pieces), [], []
            for i in g:
                c = cell[i] % Z
                if len(c) and (mark[c[:, 0], c[:, 1]] == k).mean() > 0.2:
                    left.append(i)
                else:
                    mark[c[:, 0], c[:, 1]] = k
                    take.append(i)
            pieces.append(take)
            g = left
    weight = lambda g: sum(len(cell[i]) for i in g if seen[i])
    pieces.sort(key=weight, reverse=True)
    busy, used = np.zeros((Z, Z), bool), np.zeros((Z, Z), bool)
    used[tuple((np.concatenate([c for c in cell]) % Z).T)] = True
    uv, uvi, out, moved, lost = [uv], uvi.copy(), img.copy(), 0, 0
    top, k = len(uv[0]), img.shape[0] // Z
    for g in pieces:
        c = np.concatenate([cell[i] for i in g]) % Z
        if not len(c):
            continue
        hit = busy[c[:, 0], c[:, 1]].mean()
        if hit * len(c) < 3 or hit < 0.02 or not weight(g):          # mảnh khuất thì để nguyên, không tranh chỗ
            if weight(g):
                busy[c[:, 0], c[:, 1]] = True
            continue
        lo, hi = c.min(0) - 4, c.max(0) + 5
        m = np.zeros(hi - lo, bool)
        m[c[:, 0] - lo[0], c[:, 1] - lo[1]] = True
        wide = grow(m, 3)
        full = np.zeros((Z, Z))
        full[:m.shape[0], :m.shape[1]] = wide
        for taken in (busy | used, busy):                            # chỗ trống hẳn; không còn thì đè lên mảnh khuất
            clash = np.fft.irfft2(np.fft.rfft2(taken) * np.conj(np.fft.rfft2(full)), (Z, Z))[:Z - m.shape[0], :Z - m.shape[1]]
            y, x = np.unravel_index(np.argmin(clash), clash.shape)
            if clash[y, x] < 0.5:
                break
        if clash[y, x] > 0.5:
            lost += 1
            continue
        src = np.argwhere(wide)
        sy, sx, dy, dx = (src[:, 0] + lo[0]) % Z, (src[:, 1] + lo[1]) % Z, src[:, 0] + y, src[:, 1] + x
        for a in range(k):
            for b in range(k):                                       # hàng 0 của ảnh = đỉnh, v = 0 ở đáy
                out[Z * k - 1 - (dy * k + a), dx * k + b] = img[Z * k - 1 - (sy * k + a), sx * k + b]
        busy[dy[m[src[:, 0], src[:, 1]]], dx[m[src[:, 0], src[:, 1]]]] = True
        ids = np.unique(uvi[g])
        slot = dict(zip(ids.tolist(), range(top, top + len(ids))))
        uv.append(uv[0][ids] + np.array([x - lo[1], y - lo[0]]) / Z)
        top += len(ids)
        for i in g:
            uvi[i] = [slot[int(j)] for j in uvi[i]]
        moved += 1
    print("  mảnh ảnh", len(pieces), "· dời", moved, "· hết chỗ", lost)
    return np.concatenate(uv), uvi, out, moved


def main(name, dry):
    path = os.path.join(RES, name + ".fbx")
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
    w = co @ mw[:3, :3].T + mw[:3, 3]
    P = np.stack([-w[:, 0], w[:, 2], -w[:, 1]], 1)                    # toạ độ Unity (m)
    A = np.linalg.lstsq(np.c_[P, np.ones(len(P))], vtx, rcond=None)[0]
    assert abs(np.c_[P, np.ones(len(P))] @ A - vtx).max() < 1e-3 * np.ptp(vtx)
    M = np.linalg.inv(A[:3].T)
    turn = np.sign(np.linalg.det(M))                                 # Unity tay trái: thứ tự đỉnh đảo lại
    M = M * abs(np.linalg.det(M)) ** (-1 / 3)
    lu, ln = child(geo, b"LayerElementUV"), child(geo, b"LayerElementNormal")
    uvi = np.array(child(lu, b"UVIndex").props[0], np.int32).reshape(-1, 3)
    vn = unit(np.array(child(ln, b"Normals").props[0], np.float64).reshape(-1, 3, 3) @ M.T)
    _, weld = np.unique(np.round(P, 5), axis=0, return_inverse=True)
    weld = weld.ravel()
    W = weld[F]
    cross = np.cross(P[F[:, 1]] - P[F[:, 0]], P[F[:, 2]] - P[F[:, 0]]) * turn
    area = np.linalg.norm(cross, axis=1) / 2
    keep = (area > 1e-9) & (W[:, 0] != W[:, 1]) & (W[:, 1] != W[:, 2]) & (W[:, 0] != W[:, 2])
    F, W, uvi, vn, cross, area = F[keep], W[keep], uvi[keep], vn[keep], cross[keep], area[keep]
    N = unit(cross)

    see = sky(P, F, N)

    # 1. chiều mặt
    sign = np.where(see.max(1) < SEEN, 0, np.where(see[:, 0] >= see[:, 1], 1, -1))
    known, most = int((sign != 0).sum()), 1 if sign.sum() >= 0 else -1
    sign = np.where(sign == 0, flesh(P, F, N, sign == 0), sign)
    edge = {}
    for i, f in enumerate(W):
        for a in range(3):
            p, q = int(f[a]), int(f[(a + 1) % 3])
            edge.setdefault((min(p, q), max(p, q)), []).append((i, 1 if p < q else -1))
    near = [[] for _ in F]
    for l in edge.values():
        if len(l) != 2:
            continue                                                 # cạnh dính nhiều mặt: không suy được chiều (Ultimate Thép có vỏ trong sát vỏ ngoài)
        for i, a in l:
            for j, b in l:
                if i != j:
                    near[i].append((j, -a * b, float(N[i] @ N[j]) * -a * b))   # mặt kề, cùng chiều hay ngược, độ phẳng
    front = list(np.where(sign != 0)[0])
    while front:
        vote = {}
        for i in front:
            for j, rel, flat in near[i]:
                if sign[j] == 0:
                    vote[j] = vote.get(j, 0) + sign[i] * rel * (1.1 + flat)
        front = []
        for j, v in vote.items():
            sign[j] = 1 if v >= 0 else -1
            front.append(j)
    sign[sign == 0] = most
    flip = sign < 0
    _, same_as, copies = np.unique(np.sort(W, axis=1), axis=0, return_inverse=True, return_counts=True)
    two = (see.min(1) >= SEEN) & (copies[same_as.ravel()] == 1)      # đã có mặt sau rồi thì thôi
    print(name, "· mặt", len(F), "(đã bỏ", int((~keep).sum()), ") · nhìn thấy", known, "· lật", int(flip.sum()), "· thấy 2 phía", int(two.sum()),
          "· lộn nhìn thấy", round(area[flip & (see.max(1) >= SEEN)].sum() * 1e4, 1), "cm²")
    F2, uv2, n2, N2 = F.copy(), uvi.copy(), vn.copy(), N * sign[:, None]
    for arr in (F2, uv2, n2):
        arr[flip] = arr[flip][:, [0, 2, 1]]
    agree = np.einsum('fck,fk->fc', n2, N2)
    whole = np.sign(np.median(agree))                                # cả model ghi pháp tuyến ngược (Ultimate Thuỷ)
    n2 *= np.where(agree < 0, -1, 1)[..., None] if whole < 0 else 1
    F2, uv2, N2 = np.r_[F2, F2[two][:, [0, 2, 1]]], np.r_[uv2, uv2[two][:, [0, 2, 1]]], np.r_[N2, -N2[two]]
    n2 = np.r_[n2, -n2[two][:, [0, 2, 1]]]
    src = np.r_[np.arange(len(F)), np.where(two)[0]]

    # 3. pháp tuyến
    W2, ar2 = weld[F2], area[src]
    at = [[] for _ in range(weld.max() + 1)]
    for i, f in enumerate(W2):
        for v in f:
            at[v].append(i)
    messy = np.zeros(len(at), bool)                                  # đỉnh có cạnh hở / dính nhiều mặt / vừa lật khác hàng xóm
    for (p, q), l in edge.items():
        if len(l) != 2 or l[0][1] * sign[l[0][0]] == l[1][1] * sign[l[1][0]]:
            messy[[p, q]] = True
    agree = np.einsum('fck,fk->fc', n2, N2)
    messy[W2[agree < 0.3]] = True                                    # tính lại thì tính cả đỉnh, không để 1 góc mới cạnh 3 góc cũ
    redo = messy[W2]
    for i, c in zip(*np.where(redo)):
        fs = np.array(at[W2[i, c]])
        fs = fs[N2[fs] @ N2[i] > 0.15]
        s = (N2[fs] * ar2[fs, None]).sum(0)
        n2[i, c] = unit(s) if unit(s) @ N2[i] > 0.15 else N2[i]
    agree = np.einsum('fck,fk->fc', n2, N2)
    print("  pháp tuyến tính lại", int(redo.sum()), "/", 3 * len(F2), "góc · góc thấp nhất", round(float(agree.min()), 2), "· tam giác", len(pvi) // 3, "→", len(F2))
    assert agree.min() > 0
    # 4. mảnh ảnh chồng nhau
    pic = os.path.join("Assets/PawAI/Resources/ModelTextures", name + "_Albedo.jpg")
    img = np.asarray(Image.open(pic).convert("RGB"))
    uv = np.array(child(lu, b"UV").props[0], np.float64).reshape(-1, 2)
    # mặt nối 2 mảnh ảnh ở 2 đầu tờ ảnh: ảnh bị kéo căng qua nó thành vệt (và đè lên mọi mảnh nằm giữa) → cả mặt lấy 1 màu ở góc của nó
    long3, long2 = (np.linalg.norm(x - np.roll(x, 1, 1), axis=2).max(1) for x in (P[F2], uv[uv2] * Z))
    taut = long2 / (long3 + 1e-6)
    taut = (taut > 4 * np.median(taut)) & (long2 > 12)
    uv2[taut] = uv2[taut][:, :1]
    print("  mặt kéo căng ảnh", int(taut.sum()))
    uv, uv2, img, moved = unstack(uv, uv2, see.max(1)[src] >= SEEN, img)
    if dry:
        return
    fbxn = unit(n2 @ np.linalg.inv(M).T)
    new = {}
    put = lambda parent, nm, arr, ty: new.__setitem__(id(child(parent, nm)), np.asarray(arr, ty).ravel())
    pv = F2.copy()
    pv[:, 2] = ~pv[:, 2]
    put(geo, b"PolygonVertexIndex", pv, np.int32)
    put(lu, b"UV", uv, np.float64)
    put(lu, b"UVIndex", uv2, np.int32)
    put(ln, b"Normals", fbxn, np.float64)
    if child(ln, b"NormalsW") is not None:
        put(ln, b"NormalsW", np.ones(3 * len(F2)), np.float64)
    for e in geo.elems:
        if e is None or e in (lu, ln) or not e.id.startswith(b"LayerElement"):
            continue
        how = child(e, b"MappingInformationType").props[0]
        if how == b"ByPolygon":
            for nm in (b"Smoothing", b"Materials"):
                c = child(e, nm)
                if c is not None:
                    put(e, nm, np.asarray(c.props[0])[keep][src], np.int32)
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
    if moved:
        Image.fromarray(img).save(pic, quality=95, subsampling=0)
    print("  MEND_OK", name)


args = sys.argv[sys.argv.index("--") + 1:]
for a in args:
    if not a.startswith("--"):
        main(a, "--dry" in args)
