"""
Xóa chấm đen nướng lẫn vào lông của 1 model thú (18/12: Cat_Ultimate_Steel).

Ảnh màu của model gen bị cắt thành hàng nghìn mảnh UV nhỏ nên không tô tay trên ảnh được. Bộ này làm trên BỀ MẶT 3D:
  1. vẽ mọi tam giác lên ảnh → mỗi điểm ảnh biết vị trí + hướng mặt của nó trên thân;
  2. điểm tối hơn hẳn lông quanh đó gom thành cụm (gần nhau trên thân, dù khác mảnh UV); cụm nhỏ + xung quanh là lông = chấm đen
     (viền giáp, dây da, vuốt là cụm lớn hoặc dính giáp nên giữ; mặt mèo + bàn chân bỏ qua);
  3. tô lại bằng màu lông quanh chấm, lan màu ra khe giữa các mảnh UV (mip map nhìn xa không kéo màu lạ vào);
  4. ghi đè Resources/ModelTextures/<Tên>_Albedo.jpg — ảnh duy nhất game dùng cho thú (ModelDress.Paint). FBX không đổi: ảnh PNG
     nhúng bên trong vẫn là bản cũ còn chấm, đừng chép nó ra đè lên ảnh JPG.

Chạy (cần bpy + scipy + pillow: pip install bpy scipy pillow), đứng ở gốc repo:
  python Tools/Blender/clean_fur_spots.py Cat_Ultimate_Steel [--dry <ảnh mask.png>]
"""
import argparse
import os

import bpy
import numpy as np
from PIL import Image
from scipy.spatial import cKDTree
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
from scipy.ndimage import distance_transform_edt

RES = "Assets/PawAI/Resources"


def barycentric(g, t):
    a, b, c = t
    d = (b[1] - c[1]) * (a[0] - c[0]) + (c[0] - b[0]) * (a[1] - c[1])
    if abs(d) < 1e-6:                       # tam giác suy biến trên UV: coi như 1 điểm
        return np.full(g.shape[:-1] + (3,), 1 / 3)
    u = ((b[1] - c[1]) * (g[..., 0] - c[0]) + (c[0] - b[0]) * (g[..., 1] - c[1])) / d
    v = ((c[1] - a[1]) * (g[..., 0] - c[0]) + (a[0] - c[0]) * (g[..., 1] - c[1])) / d
    return np.stack([u, v, 1 - u - v], -1)


def surface_maps(fbx, size):
    """Mỗi điểm ảnh → vị trí + pháp tuyến trên thân (hệ Blender: +Z lên, mặt nhìn -Y), mask điểm có tam giác phủ."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=fbx)
    pos = np.zeros((size, size, 3), np.float32)
    nrm = np.zeros((size, size, 3), np.float32)
    cov = np.zeros((size, size), bool)
    for ob in [o for o in bpy.data.objects if o.type == 'MESH']:
        me = ob.data
        me.calc_loop_triangles()
        mw = np.array(ob.matrix_world)
        co = np.empty(len(me.vertices) * 3, np.float32)
        me.vertices.foreach_get("co", co)
        co = co.reshape(-1, 3) @ mw[:3, :3].T + mw[:3, 3]
        uv = np.empty(len(me.loops) * 2, np.float32)
        me.uv_layers[0].data.foreach_get("uv", uv)
        uv = uv.reshape(-1, 2)
        nt = len(me.loop_triangles)
        tl = np.empty(nt * 3, np.int32)
        tv = np.empty(nt * 3, np.int32)
        me.loop_triangles.foreach_get("loops", tl)
        me.loop_triangles.foreach_get("vertices", tv)
        P = co[tv.reshape(-1, 3)]
        T = uv[tl.reshape(-1, 3)] * size
        T[..., 1] = size - T[..., 1]
        N = np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0])
        N /= np.maximum(np.linalg.norm(N, axis=1, keepdims=True), 1e-12)
        # lượt 1: điểm ảnh nằm trong tam giác; lượt 2: viền ~1 điểm ảnh quanh tam giác + tam giác bé hơn 1 điểm ảnh (chỉ chỗ còn trống)
        for grow in (0.0, 1.0):
            for p, t, n in zip(P, T, N):
                x0, y0 = np.floor(t.min(0) - grow).astype(int)
                x1, y1 = np.ceil(t.max(0) + grow).astype(int) + 1
                x0, y0, x1, y1 = max(x0, 0), max(y0, 0), min(x1, size), min(y1, size)
                if x1 <= x0 or y1 <= y0:
                    continue
                free = ~cov[y0:y1, x0:x1]
                if grow and not free.any():
                    continue
                g = np.stack(np.meshgrid(np.arange(x0, x1) + 0.5, np.arange(y0, y1) + 0.5), -1)
                w = barycentric(g, t)
                if grow:
                    c = np.clip(w, 0, 1)
                    c /= c.sum(-1, keepdims=True)
                    m = free & (np.linalg.norm(c @ t - g, axis=-1) <= grow)
                    w = c
                else:
                    m = (w >= -0.02).all(-1)
                if not m.any():
                    continue
                q = w @ p
                ys, xs = np.nonzero(m)
                pos[ys + y0, xs + x0] = q[ys, xs]
                nrm[ys + y0, xs + x0] = n
                cov[ys + y0, xs + x0] = True
    return pos, nrm, cov


def is_fur(rgb):
    """Lông kem, kể cả lông trong bóng: hơi ấm, ngả vàng chứ không ngả hồng, không quá tối (cùng ý với furMask của PawAI/ModelSkin)."""
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    mx, mn = rgb.max(-1), rgb.min(-1)
    lum = rgb @ np.array([0.299, 0.587, 0.114], np.float32)
    warm = (r - b) / np.maximum(mx, 1e-3)
    sat = (mx - mn) / np.maximum(mx, 1e-3)
    return (lum > 0.27) & (warm > 0.05) & (sat < 0.5) & ((g - b) - (r - g) * 0.5 > -0.01), lum


def find_spots(rgb, pos, nrm, cov, a):
    ys, xs = np.nonzero(cov)
    P, N, C = pos[ys, xs], nrm[ys, xs], rgb[ys, xs]
    fur, lum = is_fur(C)
    lo, hi = P.min(0), P.max(0)
    h = hi[2] - lo[2]
    paws = P[:, 2] < lo[2] + a.paws * h                       # vuốt, kẽ ngón: để nguyên
    face = (P[:, 1] < lo[1] + a.face * (hi[1] - lo[1])) & (P[:, 2] > lo[2] + a.chin * h)   # mắt, mũi, miệng, râu
    skip = paws | face
    # xung quanh mỗi điểm (bán kính ring, cùng phía bề mặt): bao nhiêu phần là lông, lông đó sáng chừng nào
    rng = np.random.default_rng(1)
    s = np.sort(rng.choice(len(P), min(len(P), 250000), replace=False))
    cand = np.nonzero(~skip & (~fur | (lum < 0.62)))[0]
    d, j = cKDTree(P[s]).query(P[cand], k=96, distance_upper_bound=a.ring, workers=-1)
    ok = np.isfinite(d)
    jj = s[np.where(ok, j, 0)]
    ok &= np.einsum('ijk,ik->ij', N[jj], N[cand]) > 0.1
    furN = ok & fur[jj]
    frac = furN.sum(1) / np.maximum(ok.sum(1), 1)
    L = np.where(furN, lum[jj], np.nan)
    med = np.full(len(cand), np.nan)
    has = furN.sum(1) >= 8
    med[has] = np.nanmedian(L[has], axis=1)
    # mọi điểm không phải lông (hoặc tối hẳn so với lông quanh đó) gom cụm trên thân, dù nằm ở mảnh UV khác nhau
    pts_all = np.nonzero(~fur)[0]
    dim = cand[has & (lum[cand] < med * a.dark)]
    pts = np.union1d(pts_all, dim)
    pairs = cKDTree(P[pts]).query_pairs(a.link, output_type='ndarray')
    n = len(pts)
    g = coo_matrix((np.ones(len(pairs), np.int8), (pairs[:, 0], pairs[:, 1])), shape=(n, n))
    k, lab = connected_components(g, directed=False)
    mn = np.full((k, 3), np.inf)
    mxx = np.full((k, 3), -np.inf)
    np.minimum.at(mn, lab, P[pts])
    np.maximum.at(mxx, lab, P[pts])
    size = np.linalg.norm(mxx - mn, axis=1)
    big = P[pts[size[lab] >= a.max_size]]          # giáp, dây da, mặt, vuốt
    gap = np.full(len(pts), np.inf)
    if len(big):
        gap = cKDTree(big).query(P[pts], workers=-1)[0]
    near = np.full(k, np.inf)
    np.minimum.at(near, lab, gap)                  # cụm cách phần lớn bao xa
    fr = np.zeros(len(P), np.float32)
    fr[cand] = np.where(np.isfinite(med), frac, 0)
    around = np.bincount(lab, fr[pts], k) / np.maximum(np.bincount(lab, minlength=k), 1)
    dark = np.bincount(lab, lum[pts], k) / np.maximum(np.bincount(lab, minlength=k), 1) < 0.62
    small = (size < a.max_size) & (near > a.apart) & (around > a.fur_around) & dark
    pts = pts[small[lab]]
    pts = pts[~skip[pts]]
    # nới ra quầng mờ quanh chấm (theo khoảng cách trên thân)
    d3, _ = cKDTree(P[pts]).query(P, distance_upper_bound=a.grow, workers=-1)
    m = np.isfinite(d3) & ~skip
    if len(big):
        m &= cKDTree(big).query(P, distance_upper_bound=0.002, workers=-1)[0] > 0.002
    mask = np.zeros(cov.shape, bool)
    mask[ys[m], xs[m]] = True
    print("cụm tối:", k, "· chấm:", int(small.sum()), "· điểm ảnh sửa:", int(mask.sum()), "/", int(cov.sum()))
    return mask


def fill(rgb, pos, nrm, cov, mask, a):
    out = rgb.copy()
    fur, _ = is_fur(rgb)
    good = cov & fur & ~mask
    gy, gx = np.nonzero(good)
    t = cKDTree(pos[gy, gx])
    ys, xs = np.nonzero(mask)
    d, j = t.query(pos[ys, xs], k=48, workers=-1)
    same = np.einsum('ijk,ik->ij', nrm[gy, gx][j], nrm[ys, xs]) > 0.2
    w = np.exp(-(d / (np.median(d, axis=1, keepdims=True) + 1e-6)) ** 2) * np.where(same, 1.0, 0.02)
    out[ys, xs] = (rgb[gy, gx][j] * w[..., None]).sum(1) / w.sum(1, keepdims=True)
    # khe giữa các mảnh UV: lấy màu mảnh gần nhất
    _, (iy, ix) = distance_transform_edt(~cov, return_indices=True)
    return np.where(cov[..., None], out, out[iy, ix])


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("name")
    ap.add_argument("--dry", help="chỉ ghi ảnh mask, không sửa file")
    ap.add_argument("--max-size", type=float, default=0.07, help="cụm rộng hơn (m) thì không coi là chấm")
    ap.add_argument("--ring", type=float, default=0.03, help="bán kính xem xung quanh (m)")
    ap.add_argument("--link", type=float, default=0.0036, help="2 điểm gần hơn (m) là cùng cụm")
    ap.add_argument("--apart", type=float, default=0.005, help="chấm phải cách giáp / dây da ít nhất (m)")
    ap.add_argument("--grow", type=float, default=0.004, help="nới quầng chấm (m)")
    ap.add_argument("--dark", type=float, default=0.86, help="tối hơn lông quanh × chừng này = vết tối")
    ap.add_argument("--fur-around", type=float, default=0.5, help="phần xung quanh phải là lông")
    ap.add_argument("--paws", type=float, default=0.09, help="phần chiều cao dưới cùng bỏ qua (vuốt)")
    ap.add_argument("--face", type=float, default=0.14, help="phần chiều dài phía trước bỏ qua (mặt)...")
    ap.add_argument("--chin", type=float, default=0.6, help="... từ độ cao này (phần chiều cao) trở lên")
    a = ap.parse_args()
    fbx = os.path.join(RES, "Pets/Species", a.name + ".fbx")
    tex = os.path.join(RES, "ModelTextures", a.name + "_Albedo.jpg")
    img = Image.open(tex).convert("RGB")
    rgb = np.asarray(img, np.float32) / 255
    pos, nrm, cov = surface_maps(os.path.abspath(fbx), img.width)
    mask = find_spots(rgb, pos, nrm, cov, a)
    if a.dry:
        v = rgb * 0.5
        v[mask] = (1, 0, 1)
        Image.fromarray((v * 255).astype(np.uint8)).save(a.dry)
        return
    out = fill(rgb, pos, nrm, cov, mask, a)
    Image.fromarray((np.clip(out, 0, 1) * 255 + 0.5).astype(np.uint8)).save(tex, "JPEG", quality=93, optimize=True)


main()
