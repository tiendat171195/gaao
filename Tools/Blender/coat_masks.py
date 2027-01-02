"""Ảnh vùng lông cho model mèo Hunyuan — để DNA hiện ra trên model (hoa văn, bụng sáng, chân / tai sẫm, mặt nạ, sợi lông).

Chạy (đứng ở gốc repo), 1 hay nhiều model, hoặc cả bộ:
    blender -b --factory-startup --python Tools/Blender/coat_masks.py -- Cat_Baby [Cat_Teen ...]
    blender -b --factory-startup --python Tools/Blender/coat_masks.py -- --all

Adult / Ultimate: chạy trước `PET_FIXED=<thư mục> dotnet PetPreview.dll ...` để có khớp + trọng số như trong game rồi đặt cùng biến PET_FIXED khi
chạy file này. Trọng số gốc trong FBX coi ngực, giáp vai là đầu và sừng là tai, nên bụng sáng, vằn, sừng sẽ nướng sai chỗ.

Model gen chỉ có 1 ảnh màu kem trơn, nên shader không biết đâu là bụng, đâu là chóp tai. Ở đây nướng 2 ảnh cùng UV với model
(Resources/ModelTextures/<tên>_Coat.png, <tên>_Mark.png). Đây là SỐ LIỆU, không phải màu: Unity nhập tắt sRGB (Editor/CoatTexturePostprocessor).

    _Coat  R  phần lông được đổi màu theo DNA (0 = giữ màu gốc: sừng, giáp, vây, lòng tai; mũi + mắt do shader vẽ)
           G  sáng tối của lông: khối gốc + sợi lông chải theo chiều mọc (0,5 = trung bình)
           B  vùng sáng (cằm, ngực, bụng, mặt trong chân): càng gần 1 càng là chỗ sáng trước  -> gene BellyTone
           A  vùng chóp (bàn chân, chóp tai, chóp đuôi): 1 ở đầu mút, giảm dần vào thân        -> gene PawsDark, EarTipDark, biến thể Xiêm
    _Mark  R  vằn (sống lưng, sườn, khoanh chân / đuôi, chữ M trên trán, kẻ má); 0,5 = mép vằn  -> gene Pattern = Stripes
           G  đốm; 0,5 = mép đốm                                                              -> gene Pattern = Spots
           B  mặt nạ quanh mõm + mắt; 1 ở sống mũi, giảm dần ra má                            -> gene Face = 1, biến thể Xiêm
           A  vệt trắng giữa mặt (trán xuống mũi) + cằm                                       -> gene Face = 2

Hoa văn tính trong không gian 3D theo xương (không theo UV) nên không đứt ở đường nối UV. Mắt lấy khung từ Resources/Pets/Lids/<tên>.txt.
Dòng `COAT_OK <tên>` là xong.
"""
import json
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bmesh
import bpy
import numpy as np
from mathutils import kdtree
from PIL import Image

from mesh_sky import SEEN, sky

SPECIES = "Assets/PawAI/Resources/Pets/Species/"
TEXTURES = "Assets/PawAI/Resources/ModelTextures/"
LIDS = "Assets/PawAI/Resources/Pets/Lids/"
FORMS = ("Fire", "Water", "Light", "Steel", "Shadow")
ALL = ["Cat_Baby", "Cat_Teen"] + ["Cat_%s_%s" % (s, f) for s in ("Adult", "Ultimate") for f in FORMS]
SIZE = 1024
PAD = 8            # nới mép mảnh UV bấy nhiêu điểm ảnh (mip không lem nền)


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


def unit(v):
    return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-9)


# ---------------------------------------------------------------- nhiễu 3D (không phụ thuộc UV)

def hash3(i, seed):
    i = i.astype(np.int64)
    h = (i[..., 0] * 374761393 + i[..., 1] * 668265263 + i[..., 2] * 2147483647 + seed * 1274126177) & 0xFFFFFFFF
    h = ((h ^ (h >> 13)) * 1274126177) & 0xFFFFFFFF
    return ((h ^ (h >> 16)) & 0xFFFFFF) / float(0xFFFFFF)


def noise(p, seed=0):
    i = np.floor(p)
    f = p - i
    u = f * f * (3 - 2 * f)
    out = 0.0
    for dx in (0, 1):
        for dy in (0, 1):
            for dz in (0, 1):
                w = (u[..., 0] if dx else 1 - u[..., 0]) * (u[..., 1] if dy else 1 - u[..., 1]) * (u[..., 2] if dz else 1 - u[..., 2])
                out = out + w * hash3(i + np.array([dx, dy, dz]), seed)
    return out


def fbm(p, seed=0):
    return noise(p, seed) * 0.55 + noise(p * 2.13 + 7.1, seed + 1) * 0.3 + noise(p * 4.7 + 3.3, seed + 2) * 0.15


# ---------------------------------------------------------------- nạp model

def b2u(v):
    """Blender -> toạ độ Unity của model (+Z trước mặt, +Y lên), như eye_lids.py."""
    v = np.asarray(v, dtype=np.float64)
    return np.stack([-v[..., 0], v[..., 2], -v[..., 1]], axis=-1)


def game_rig(path, pos):
    """Khớp + trọng số đúng như trong game (Unity chỉnh lại lúc nhập: LegRig, HeadRig, SkinSmooth), do Tools/PetPreview ghi ra."""
    d = json.load(open(path))
    at = np.array(d["pos"]).reshape(-1, 3)
    tree = kdtree.KDTree(len(at))
    for i, p in enumerate(at):
        tree.insert(p, i)
    tree.balance()
    near = [tree.find(p)[1] for p in pos]
    bone, weight = (np.array(d[k]).reshape(-1, 4)[near] for k in ("bone", "weight"))
    host = [d["parents"][b] if b.startswith("soft_") else b for b in d["order"]]
    w = {b: np.zeros(len(pos)) for b in d["bones"]}
    for i, b in enumerate(host):
        w[b] += (weight * (bone == i)).sum(axis=1)
    return {b: np.array(p) for b, p in d["bones"].items()}, w


def load(name):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=SPECIES + name + ".fbx")
    ob = max((o for o in bpy.data.objects if o.type == 'MESH'), key=lambda o: len(o.data.vertices))
    arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
    me = ob.data
    bm = bmesh.new()          # Cat_Ultimate_Water có nhiều mảng quay mặt vào trong: thống nhất chiều trước khi lấy pháp tuyến
    bm.from_mesh(me)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me)
    bm.free()
    me.calc_loop_triangles()
    n = len(me.vertices)
    co = np.empty(n * 3)
    me.vertices.foreach_get("co", co)
    mw = np.array(ob.matrix_world)
    pos = b2u(co.reshape(-1, 3) @ mw[:3, :3].T + mw[:3, 3])
    nt = len(me.loop_triangles)
    tv = np.empty(nt * 3, dtype=np.int64)
    me.loop_triangles.foreach_get("vertices", tv)
    tl = np.empty(nt * 3, dtype=np.int64)
    me.loop_triangles.foreach_get("loops", tl)
    uv = np.empty(len(me.loops) * 2)
    me.uv_layers[0].data.foreach_get("uv", uv)
    tv = tv.reshape(-1, 3)
    uvt = uv.reshape(-1, 2)[tl.reshape(-1, 3)]
    # pháp tuyến mượt theo đỉnh
    fn = np.cross(pos[tv[:, 1]] - pos[tv[:, 0]], pos[tv[:, 2]] - pos[tv[:, 0]])
    nrm = np.zeros_like(pos)
    for k in range(3):
        np.add.at(nrm, tv[:, k], fn)
    nrm = unit(nrm)
    center = pos.mean(axis=0)
    if np.mean(np.sum(nrm * (pos - center), axis=1)) < 0:
        nrm = -nrm
    aw = np.array(arm.matrix_world)
    bones = {b.name: b2u(aw[:3, :3] @ np.array(b.head_local) + aw[:3, 3]) for b in arm.data.bones}
    groups = {g.index: g.name for g in ob.vertex_groups}
    w = {b: np.zeros(n) for b in bones}
    for v in me.vertices:
        for g in v.groups:
            b = groups.get(g.group)
            if b in w:
                w[b][v.index] += g.weight
    total = np.maximum(sum(w.values()), 1e-6)
    for b in w:
        w[b] /= total
    rig = os.path.join(os.environ.get("PET_FIXED", ""), name + ".json")
    if os.environ.get("PET_FIXED") and os.path.exists(rig):
        pos, bones, w = pos, *game_rig(rig, pos)
    elif "_Ultimate_" in name or name.endswith("_Light") or name.endswith("_Adult_Fire"):
        print("  CẢNH BÁO %s: thiếu PET_FIXED, đang dùng xương gốc của FBX (đầu lẫn ngực, sừng lẫn tai)" % name)
    return pos, nrm, tv, uvt, bones, w


def load_eyes(name):
    eyes = []
    for line in open(LIDS + name + ".txt", encoding="utf-8"):
        if line.startswith("eye "):
            f = [float(x) for x in line.split()[1:]]
            c, nn, up = np.array(f[0:3]), unit(np.array(f[3:6])), unit(np.array(f[6:9]))
            eyes.append(dict(c=c, n=nn, u=up, r=unit(np.cross(up, nn)), a=f[9], b=f[10]))
    eyes.sort(key=lambda e: e["c"][0])
    return eyes


def load_albedo(name):
    img = bpy.data.images.load(os.path.abspath(TEXTURES + name + "_Albedo.jpg"))
    w, h = img.size
    px = np.empty(w * h * 4, dtype=np.float32)
    img.pixels.foreach_get(px)
    px = px.reshape(h, w, 4)[..., :3]       # hàng 0 = đáy ảnh = v 0
    k = w // SIZE
    return px[:SIZE * k, :SIZE * k].reshape(SIZE, k, SIZE, k, 3).mean(axis=(1, 3)) if k > 1 else px


# ---------------------------------------------------------------- trải lưới ra ảnh

def raster(tv, uvt, seen):
    """Mỗi điểm ảnh thuộc tam giác nào + toạ độ trọng tâm (chỉ điểm ảnh có lưới)."""
    owner = np.full((SIZE, SIZE), -1, dtype=np.int64)
    bary = np.zeros((SIZE, SIZE, 3), dtype=np.float64)
    P = uvt * SIZE - 0.5
    lo = np.clip(np.floor(P.min(axis=1)).astype(int) - 1, 0, SIZE - 1)
    hi = np.clip(np.ceil(P.max(axis=1)).astype(int) + 1, 0, SIZE - 1)
    area = np.abs((P[:, 1, 0] - P[:, 0, 0]) * (P[:, 2, 1] - P[:, 0, 1]) - (P[:, 2, 0] - P[:, 0, 0]) * (P[:, 1, 1] - P[:, 0, 1]))
    for t in np.lexsort((area, seen)):      # UV của Hunyuan có chỗ chồng nhau: ghi sau thì thắng = mặt nhìn thấy được, rồi tới mặt to
        a, b, c = P[t]
        det = (b[0] - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (b[1] - a[1])
        if abs(det) < 1e-9:
            continue
        x0, y0 = lo[t]
        x1, y1 = hi[t]
        xs = np.arange(x0, x1 + 1)[None, :]
        ys = np.arange(y0, y1 + 1)[:, None]
        w1 = ((xs - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (ys - a[1])) / det
        w2 = ((b[0] - a[0]) * (ys - a[1]) - (xs - a[0]) * (b[1] - a[1])) / det
        w0 = 1 - w1 - w2
        ins = (w0 >= -0.02) & (w1 >= -0.02) & (w2 >= -0.02)
        if not ins.any():
            continue
        yy, xx = np.nonzero(ins)
        owner[y0 + yy, x0 + xx] = t
        bary[y0 + yy, x0 + xx, 0] = w0[yy, xx]
        bary[y0 + yy, x0 + xx, 1] = w1[yy, xx]
        bary[y0 + yy, x0 + xx, 2] = w2[yy, xx]
    return owner, bary


def pad(img, have):
    """Loang màu ra ngoài mép mảnh UV."""
    img = img.copy()
    have = have.copy()
    for _ in range(PAD):
        acc = np.zeros_like(img)
        cnt = np.zeros(have.shape)
        for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)):
            h = np.roll(have, (dy, dx), (0, 1))
            acc += np.roll(img, (dy, dx), (0, 1)) * h[..., None]
            cnt += h
        new = (~have) & (cnt > 0)
        img[new] = acc[new] / cnt[new][:, None]
        have |= new
    return img


def blur(img, have, r):
    """Mờ hộp trong từng mảnh UV (bỏ qua nền), 2 lượt."""
    h = have.astype(np.float64)
    v = img * h
    for _ in range(2):
        for ax in (0, 1):
            def box(a):
                c = np.cumsum(np.concatenate([np.repeat(a.take([0], ax), r + 1, ax), a, np.repeat(a.take([-1], ax), r, ax)], ax), ax)
                n = a.shape[ax]
                return (c.take(range(2 * r + 1, 2 * r + 1 + n), ax) - c.take(range(0, n), ax)) / (2 * r + 1)
            v, h = box(v), box(h)
    return np.where(have, v / np.maximum(h, 1e-6), 0.0)


# ---------------------------------------------------------------- các vùng

def along_chain(P, pts):
    """Vị trí 0..1 dọc chuỗi xương (0 = gốc) + khoảng cách tới trục."""
    seg = [np.linalg.norm(pts[i + 1] - pts[i]) for i in range(len(pts) - 1)]
    total = sum(seg)
    best = np.full(len(P), 1e9)
    at = np.zeros(len(P))
    axis = np.zeros_like(P)
    run = 0.0
    for i in range(len(pts) - 1):
        d = pts[i + 1] - pts[i]
        L2 = max(float(d @ d), 1e-9)
        t = np.clip(((P - pts[i]) @ d) / L2, 0, 1.25 if i == len(pts) - 2 else 1)
        dist = np.linalg.norm(P - (pts[i] + t[:, None] * d), axis=1)
        m = dist < best
        best[m] = dist[m]
        at[m] = (run + t[m] * seg[i]) / total
        axis[m] = d / np.sqrt(L2)
        run += seg[i]
    return at, best, axis


class Cells:
    """Da chia thành ô khối 3 mm: nới vùng, tìm mảng liền nhau trong không gian thật (không theo UV)."""
    H = 0.003

    def __init__(self, P):
        i = np.floor((P - P.min(axis=0)) / self.H).astype(np.int64) + 8
        self.size = i.max(axis=0) + 9
        self.at = tuple(i.T)

    def mark(self, m):
        g = np.zeros(self.size, bool)
        g[tuple(a[m] for a in self.at)] = True
        return g

    def grow(self, g, r):
        n = int(round(r / self.H))
        out = g.copy()
        for k in range(1, n + 1):                    # bát diện + khối xen kẽ ~ hình cầu
            b = out.copy()
            for ax in range(3):
                src = out if k % 2 else b
                b |= np.roll(src, 1, ax) | np.roll(src, -1, ax)
            out = b
        return out

    def close(self, hard, r):
        """Chỗ da hẹp lọt giữa các mảng cứng (rộng < 2r)."""
        far = ~self.grow(self.mark(hard), r)[self.at]
        return ~hard & ~far & ~self.grow(self.mark(far & ~hard), r)[self.at]

    def islands(self, m, area):
        """Mảng rời nhỏ hơn `area` (m2) của vùng m."""
        g = self.mark(m)
        idx = np.argwhere(g)
        num = np.full(self.size, -1, np.int64)
        num[tuple(idx.T)] = np.arange(len(idx))
        root = np.arange(len(idx))

        def find(a):
            while root[a] != a:
                root[a] = root[root[a]]
                a = root[a]
            return a
        for d in [(x, y, z) for x in (-1, 0, 1) for y in (-1, 0, 1) for z in (-1, 0, 1) if (x, y, z) > (0, 0, 0)]:
            j = num[tuple((idx + np.array(d)).T)]
            for a in np.nonzero(j >= 0)[0]:
                root[find(a)] = find(j[a])
        top = np.array([find(a) for a in range(len(idx))])
        small = np.bincount(top, minlength=len(idx))[top] * self.H ** 2 * 0.7 < area      # mỗi ô ~0,7 ô vuông da
        out = np.zeros(self.size, bool)
        out[tuple(idx[small].T)] = True
        return m & out[self.at]

    def spread(self, T, src, want):
        """Màu của `want` lấy từ các ô `src` gần nhất."""
        acc, cnt = np.zeros(tuple(self.size) + (3,), np.float32), np.zeros(self.size, np.float32)
        np.add.at(acc, tuple(a[src] for a in self.at), T[src].astype(np.float32))
        np.add.at(cnt, tuple(a[src] for a in self.at), 1.0)
        need = tuple(a[want] for a in self.at)
        for _ in range(14):
            if (cnt[need] > 0).all():
                break
            a2, c2 = acc.copy(), cnt.copy()
            for ax in range(3):
                for s in (1, -1):
                    a2 += np.roll(acc, s, ax) * 0.5
                    c2 += np.roll(cnt, s, ax) * 0.5
            new = cnt == 0
            acc[new], cnt[new] = a2[new], c2[new]
        c = cnt[need]
        return np.where(c[:, None] > 0, acc[need] / np.maximum(c, 1e-6)[:, None], T[want])


def repaint(name, have, want, color):
    """Chỗ da là sừng / giáp / bờm nhưng ảnh gốc tô màu lông kem: tô lại theo màu quanh đó, giữ vân sáng tối của ảnh."""
    path = TEXTURES + name + "_Albedo.jpg"
    img = np.asarray(Image.open(path).convert("RGB"), np.float32) / 255.0
    k = img.shape[0] // SIZE
    m, c = np.zeros((SIZE, SIZE)), np.zeros((SIZE, SIZE, 3))
    a = np.zeros(int(have.sum()))
    a[want] = 1
    m[have] = a
    b = np.zeros((len(a), 3))
    b[want] = color
    c[have] = b
    c = pad(c, m > 0)
    m = blur(pad(m[..., None], have)[..., 0], np.ones((SIZE, SIZE), bool), 1)
    big = lambda x: np.flipud(np.repeat(np.repeat(x, k, 0), k, 1))
    m, c = big(np.clip(m * 1.5, 0, 1)), big(c)
    lum = img @ np.array([0.299, 0.587, 0.114], np.float32)
    base = np.repeat(np.repeat(lum[:SIZE * k, :SIZE * k].reshape(SIZE, k, SIZE, k).mean(axis=(1, 3)), k, 0), k, 1)
    out = img * (1 - m[..., None]) + np.clip(c * np.clip(lum / np.maximum(base, 0.05), 0.8, 1.2)[..., None], 0, 1) * m[..., None]
    Image.fromarray((np.clip(out, 0, 1) * 255 + 0.5).astype(np.uint8)).save(path, quality=95, subsampling=0)


def tidy_fur(name, have, P, N, T, fur, sat, lum, hx, hy, hz, my, wHead, wEar, wLeg, wTail):
    """Dọn vùng lông đoán nhầm theo màu (02/01/2027). Trả (lông, chỗ phải tô lại ảnh gốc)."""
    form = name.split("_")[-1]
    R, G, B = T[:, 0], T[:, 1], T[:, 2]
    # dưới cằm: bóng đổ nâu và nét miệng vẽ thừa của ảnh gốc vẫn là lông (trước đây hiện 1 mảng cam dưới cằm)
    under = smooth(my - 0.16, my - 0.30, hy) * smooth(my - 1.5, my - 1.2, hy) * smooth(1.25, 1.0, np.abs(hx)) * smooth(-1.3, -1.0, hz)
    brown = (1 - smooth(0.50, 0.62, sat)) * smooth(0.05, 0.12, lum) * smooth(0.0, 0.03, R - B)
    lip = smooth(0.08, 0.14, R - G) * smooth(0.10, 0.06, np.abs(G - B)) * smooth(0.0, 0.03, R - B)
    fur = np.maximum(fur, under * np.maximum(brown, lip))
    if form == "Fire":                                               # gốc sừng nâu sẫm: nhạt màu như lông nhưng tối hơn hẳn
        top = smooth(0.30, 0.45, hy) * wHead * (1 - smooth(0.3, 0.6, wEar))
        fur = fur * (1 - top * (1 - smooth(0.44, 0.58, lum)))
    body = (1 - wHead) * (1 - wTail)
    if form == "Light":                                              # huy hiệu phát sáng trên ngực: trắng vàng, sáng hơn lông
        chest = body * smooth(0.1, 0.5, N[:, 2]) * (1 - smooth(0.5, 0.9, wLeg))
        glow = np.maximum(smooth(0.91, 0.95, lum), smooth(0.80, 0.86, lum) * smooth(0.22, 0.27, sat))      # nét trắng rực + quầng vàng quanh nó
        fur = fur * (1 - chest * glow)
    cells = Cells(P)
    face = (np.abs(hx) < 0.8) & (hy < 0.35) & (hz > -0.9) & (wHead > 0.5)
    hard = fur < 0.5
    fill = np.zeros(len(P), bool)
    if form == "Steel":
        fill = cells.close(hard, 0.012) & ~face
    elif form == "Light":
        fill = cells.close(hard, 0.006) & (body > 0.5) & (N[:, 2] > 0)
    elif form == "Fire":
        scalp = np.percentile(hy[(np.abs(hx) < 0.15) & (fur > 0.8) & (wHead > 0.5)], 99.5)
        horn = (hy > 0.45) & (wHead > 0.5) & (wEar < 0.3)
        fill = horn & (cells.close(hard, 0.012) | ((hy > scalp + 0.1) & cells.grow(cells.mark(hard & horn), 0.018)[cells.at]))
    fur = np.where(fill, 0.0, fur)
    # mẩu vụn: chấm cứng bé xíu trên lông → lông; mảng lông nhỏ lọt giữa bờm / giáp / sừng → phần cứng
    hard = fur < 0.5
    speck = cells.islands(hard, 0.6e-4) & ~face
    fur = np.where(speck, 1.0, fur)
    lone = np.zeros(len(P), bool)
    if form in ("Steel", "Shadow", "Fire"):
        lone = cells.islands(~hard | speck, 5e-4) & ~face
        if form == "Fire":                                           # ngọn lửa chóp đuôi: mảng vàng nhạt lọt giữa lửa
            lone |= cells.islands(~hard | speck, 16e-4) & (wTail > 0.5)
        fur = np.where(lone, 0.0, fur)
    else:
        big = (body > 0.5) & (N[:, 2] > 0) & (form == "Light")       # mặt ngọc, cánh sáng trên yếm vàng (Ultimate Ánh Sáng)
        fur = np.where(cells.islands(~hard | speck, 18e-4) & big, 0.0, fur)
    img = np.zeros((SIZE, SIZE))
    img[have] = fur
    fur = smooth(0.3, 0.7, blur(img, have, 2)[have])
    fixed = lone | (fill if form != "Light" else False)
    fixed &= (sat < 0.34) & (lum > 0.45) if form != "Steel" else (R - B > 0.03)
    return fur, fixed


def bake(name):
    pos, nrm, tv, uvt, bones, w = load(name)
    eyes = load_eyes(name)
    alb = load_albedo(name)
    cross = np.cross(pos[tv[:, 1]] - pos[tv[:, 0]], pos[tv[:, 2]] - pos[tv[:, 0]])
    owner, bary = raster(tv, uvt, sky(pos, tv, unit(cross)).max(axis=1) >= SEEN)
    have = owner >= 0
    tri = tv[owner[have]]
    bc = bary[have]

    def lerp(attr):
        return sum(attr[tri[:, k]] * (bc[:, k][:, None] if attr.ndim > 1 else bc[:, k]) for k in range(3))

    P, N = lerp(pos), unit(lerp(nrm))

    def group(*names):
        return lerp(sum(w[b] for b in w if any(b.startswith(x) for x in names)))

    H = float(pos[:, 1].max() - pos[:, 1].min())
    base = float(pos[:, 1].min())
    wEar = group("ear_")
    wHead = group("head", "jaw", "ear_", "socket_head", "socket_mouth")
    wTail = group("tail_")
    wLeg = group("leg_")
    y = (P[:, 1] - base) / H

    # khung đầu: giữa 2 mắt, hướng mặt = trung bình pháp tuyến 2 mắt (model Teen+ gen sẵn đầu ngoái trái)
    mid = (eyes[0]["c"] + eyes[1]["c"]) / 2
    D = float(np.linalg.norm(eyes[1]["c"] - eyes[0]["c"]))
    right = eyes[1]["c"] - eyes[0]["c"]
    right[1] = 0
    right = unit(right)
    fwd = np.cross(right, np.array([0.0, 1.0, 0.0]))
    if fwd @ (eyes[0]["n"] + eyes[1]["n"]) < 0:
        fwd = -fwd
    q = P - mid
    hx, hy, hz = q @ right / D, q[:, 1] / D, q @ fwd / D
    # mũi = điểm nhô ra trước nhất dưới 2 mắt (xương socket_mouth nằm giữa thân nên lệch khỏi mặt ở model ngoái đầu); miệng ngay dưới mũi
    vq = pos - mid
    vx, vy, vz = vq @ right / D, vq[:, 1] / D, vq @ fwd / D
    face = (np.abs(vx) < 0.22) & (vy < -0.12) & (vy > -1.1) & (sum(w[b] for b in w if b.startswith(("head", "jaw"))) > 0.5)
    nose = pos[np.where(face)[0][np.argmax(vz[face])]]
    mouth = nose - np.array([0.0, 0.22 * D, 0.0])
    mq = mouth - mid
    mx, my = 0.0, float(mq[1] / D)

    # --- mắt vẽ sẵn của ảnh gốc: tô phẳng thành lông, shader vẽ mắt mới đè lên
    eye_cover = np.zeros(len(P))
    for e in eyes:
        d = P - e["c"]
        r, s, z = d @ e["r"] / e["a"], d @ e["u"] / e["a"], d @ e["n"] / e["a"]
        full = np.sqrt(r * r + s * s)
        full[(np.abs(z) > 1.8) | (N @ e["n"] < -0.1)] = 9.0
        eye_cover = np.maximum(eye_cover, smooth(1.62, 1.3, full))

    # --- lông: như ModelSkin cũ nhưng tính đúng trên giá trị ảnh (sRGB), rồi dọn đốm lẻ
    T = alb[have].astype(np.float64)
    mxc, mnc = T.max(axis=1), T.min(axis=1)
    sat = (mxc - mnc) / np.maximum(mxc, 1e-3)
    lum = T @ np.array([0.299, 0.587, 0.114])
    warm = smooth(0.03, 0.07, (T[:, 0] - T[:, 2]) / np.maximum(mxc, 1e-3))
    yel = smooth(-0.05, 0.01, (T[:, 1] - T[:, 2]) - (T[:, 0] - T[:, 1]) * 0.5)
    plain = "_Adult_" not in name and "_Ultimate_" not in name
    lim = 0.34 if plain else 0.24
    fur = (1 - smooth(lim, lim + 0.14, sat)) * smooth(0.10, 0.26, lum) * warm * yel
    if plain:   # chưa có hệ: trừ lòng tai thì mọi chỗ đều là lông
        pink = smooth(0.0, 0.05, (T[:, 0] - T[:, 1]) - (T[:, 1] - T[:, 2]) * 1.15) * smooth(0.12, 0.2, sat)
        fur = 1 - pink * smooth(0.3, 0.6, wEar)
    img = np.zeros((SIZE, SIZE))
    img[have] = fur
    soft = np.where(wEar > 0.4, blur(img, have, 6)[have], blur(img, have, 2)[have])      # lòng tai chuyển mềm vào lông, không lốm đốm
    fur = np.where(wEar > 0.4, smooth(0.15, 0.85, soft), smooth(0.3, 0.7, soft))
    if not plain:
        fur, fixed = tidy_fur(name, have, P, N, T, fur, sat, lum, hx, hy, hz, my, wHead, wEar, wLeg, wTail)
        if fixed.any():
            hard = (fur < 0.2) & ~fixed
            cells = Cells(P)
            repaint(name, have, fixed, cells.spread(T, hard, fixed))
        print("  %s: tô lại %.1f%% da" % (name, 100 * fixed.mean()))
    fur = np.maximum(fur, eye_cover)

    # --- chiều lông mọc: mũi toả ra sau, dọc thân về đuôi, xuống theo chân, dọc đuôi
    chain = [bones["tail_%d" % i] for i in range(6)] + [bones["socket_tail_tip"]]
    tail_t, _, tail_axis = along_chain(P, chain)
    F = np.zeros_like(P) + np.array([0.0, -0.35, -1.0])
    F = F * (1 - wHead[:, None]) + unit(P - (mouth + fwd * D * 0.25)) * wHead[:, None]
    F = F * (1 - wLeg[:, None]) + np.array([0.0, -1.0, -0.15]) * wLeg[:, None]
    F = F * (1 - wTail[:, None]) + tail_axis * wTail[:, None]
    F = unit(F - N * np.sum(F * N, axis=1)[:, None] + 1e-6)

    # sợi lông: nhiễu hạt mịn kéo dài theo chiều mọc (LIC trong 3D), 2 cỡ sợi
    def strands(cell, length, seed, steps=9):
        acc = 0.0
        wob = (fbm(P * 9.0, seed + 40) - 0.5)[:, None] * 0.5
        side = np.cross(N, F)
        dirn = unit(F + side * wob)
        for t in np.linspace(-0.5, 0.5, steps):
            acc = acc + noise((P + dirn * (t * length)) / cell, seed)
        acc = acc / steps
        return (acc - acc.mean()) / max(acc.std(), 1e-6)
    s1 = strands(0.0042, 0.045, 3)
    s2 = strands(0.0095, 0.085, 9)
    strand = np.clip(s1 * 0.6 + s2 * 0.5, -2.2, 2.2)

    # sáng tối gốc của ảnh (khối, nếp) so với quanh đó, bỏ mắt vẽ sẵn
    lin = np.where(T <= 0.04045, T / 12.92, ((T + 0.055) / 1.055) ** 2.4) @ np.array([0.299, 0.587, 0.114])
    ref = float(np.median(lin[fur > 0.8]))
    shade = np.clip(lin / ref, 0.35, 1.35)
    shade = shade + (1.0 - shade) * eye_cover
    img[...] = 0
    img[have] = shade
    shade = blur(img, have, 2)[have] * 0.65 + blur(img, have, 9)[have] * 0.35
    calm = 1 - 0.65 * smooth(0.45, 0.2, np.linalg.norm(P - mouth, axis=1) / D)      # mõm lông ngắn, mịn
    detail = np.clip(0.5 * shade * (1 + 0.105 * strand * calm), 0, 1)

    # --- vùng sáng
    n1 = fbm(P / H * 7.0, 11) - 0.5
    spine = bones["body"][1] * 0.5 + bones["chest"][1] * 0.5
    under = smooth(0.15, 0.95, -N[:, 1]) * (1 - wHead) * (1 - wTail)
    front = smooth(0.1, 0.8, N[:, 2]) * smooth(bones["chest"][2] - 0.02, bones["chest"][2] + 0.1, P[:, 2]) * (1 - wHead) * smooth(0.95, 0.6, wLeg)
    low = smooth(spine + 0.02 * H, spine - 0.18 * H, P[:, 1]) * (1 - wHead) * (1 - wTail) * (1 - wLeg)
    body_light = np.maximum(np.maximum(under * 0.95, front), low * 0.75)
    inner = smooth(0.1, 0.8, -np.sign(P[:, 0]) * N[:, 0]) * wLeg * 0.6
    muzzle_d = np.sqrt(((hx - mx) / 0.78) ** 2 + ((hy - my + 0.12) / 0.62) ** 2)
    muzzle = smooth(1.15, 0.25, muzzle_d) * smooth(-0.5, 0.1, hz) * wHead
    chin = smooth(-0.1, -0.9, N[:, 1]) * smooth(my + 0.25, my - 0.25, hy) * wHead * 0.95
    sock = smooth(0.13, 0.03, y) * wLeg * 0.55
    light = np.maximum.reduce([body_light, inner, muzzle, chin, sock, wTail * smooth(0.72, 0.95, tail_t) * 0.35])
    light = np.clip(light + n1 * 0.22 * smooth(0.05, 0.5, light), 0, 1)

    # --- chóp: bàn chân, tai, đuôi
    tip_ear = np.zeros(len(P))
    for s in ("l", "r"):
        a, b = bones["ear_" + s], bones["ear_%s_tip" % s]
        ax = b - a
        t = (P - a) @ ax / max(float(ax @ ax), 1e-9)
        tip_ear = np.maximum(tip_ear, smooth(-0.25, 1.0, t) * group("ear_" + s))
    paw = smooth(0.30, 0.02, y) * smooth(0.25, 0.7, wLeg)
    point = np.maximum.reduce([tip_ear, paw, smooth(0.25, 1.0, tail_t) * smooth(0.3, 0.8, wTail)])
    point = np.clip(point + n1 * 0.16 * smooth(0.05, 0.4, point), 0, 1)

    # --- vằn mướp: khoanh dọc sườn, sọc sống lưng, khoanh chân / đuôi, chữ M + kẻ má
    k = H / 0.85
    wob = fbm(P / H * 4.0, 21) - 0.5
    wob2 = fbm(P / H * 9.0, 31) - 0.5
    z = P[:, 2] / k + 0.3 * (spine - P[:, 1]) / k * 0.6 + wob * 0.11
    ribs = np.cos(2 * np.pi * z / 0.098)
    taper = np.clip((P[:, 1] - (spine - 0.2 * H)) / (0.34 * H), 0, 1)
    body = 0.42 + 0.34 * ribs + 0.2 * (taper - 0.6) + wob2 * 0.32
    line = smooth(0.055, 0.0, np.abs(P[:, 0]) / k) * smooth(0.35, 0.8, N[:, 1])
    body = np.maximum(body, 0.35 + 0.42 * line)
    body = body * smooth(-0.95, -0.35, N[:, 1])
    leg = (0.40 + 0.33 * np.cos(2 * np.pi * (P[:, 1] / k + wob * 0.05) / 0.072) + wob2 * 0.25) * smooth(0.02, 0.10, y)
    leg = leg * (0.55 + 0.45 * smooth(-0.4, 0.4, np.sign(P[:, 0]) * N[:, 0]))
    ring = 0.46 + 0.40 * np.cos(2 * np.pi * (tail_t * 5.5 + wob * 0.12)) + smooth(0.86, 0.96, tail_t) * 0.5
    ax = np.abs(hx)
    top = smooth(0.42, 0.72, hy) * smooth(-2.6, -1.0, hz)
    m1 = smooth(0.085, 0.03, np.abs(ax - (0.13 + 0.05 * np.clip(hy - 0.4, 0, 2)) + wob2 * 0.05))
    m2 = smooth(0.10, 0.035, np.abs(ax - (0.42 + 0.14 * np.clip(hy - 0.4, 0, 2)) + wob2 * 0.06))
    brow = smooth(0.075, 0.02, np.abs(hy - (0.44 + 0.55 * np.abs(ax - 0.28)) + wob2 * 0.05)) * smooth(0.55, 0.4, ax) * smooth(-0.6, 0.0, hz)
    cheek = 0.0
    for off, rise in ((-0.06, 0.02), (-0.42, -0.12)):
        cheek = np.maximum(cheek, smooth(0.085, 0.025, np.abs(hy - off - rise * (ax - 0.9) - 0.16 * np.sin((ax - 0.8) * 2.2) + wob2 * 0.08)))
    cheek = cheek * smooth(0.78, 0.95, ax) * smooth(-1.9, -1.3, hz)
    back = smooth(-0.95, -1.4, hz) * (0.42 + 0.33 * np.cos(2 * np.pi * (hx + wob * 0.3) / 0.42))
    head = np.maximum.reduce([np.maximum(m1, m2) * top * 0.85, brow * 0.8, cheek * 0.8, back])
    stripes = body * (1 - np.clip(wHead + wTail + wLeg, 0, 1)) + leg * wLeg + ring * wTail + head * wHead
    stripes = np.where(wEar > 0.5, stripes * 0.4, stripes)
    stripes = np.clip(stripes, 0, 1)

    # --- đốm: tâm rải đều trên mặt da, méo nhẹ, chân / đuôi / đầu nhỏ hơn
    rng = np.random.RandomState(7)
    cand = rng.permutation(len(pos))
    picked = []
    near = np.zeros((0, 3))
    small = np.clip(sum(w[b] for b in w if b.startswith(("leg_", "tail_", "head", "jaw", "ear_"))), 0, 1)
    for i in cand:
        gap = 0.078 * k * (1 - 0.35 * small[i])
        if len(near) == 0 or np.min(np.sum((near - pos[i]) ** 2, axis=1)) > gap * gap:
            picked.append((pos[i], gap * rng.uniform(0.32, 0.5)))
            near = np.array([p[0] for p in picked])
    Pw = P + (np.stack([noise(P * 26, 51), noise(P * 26, 52), noise(P * 26, 53)], 1) - 0.5) * 0.03 * k
    spots = np.zeros(len(P))
    for c, r in picked:
        d = Pw - c
        d2 = np.sum(d * d, axis=1)
        m = d2 < (2.2 * r) ** 2
        if m.any():
            dm = d[m]
            fl = F[m]
            al = np.sum(dm * fl, axis=1)
            dist = np.sqrt(np.maximum(np.sum(dm * dm, axis=1) - al * al, 0) + (al * 0.72) ** 2) / r
            spots[m] = np.maximum(spots[m], np.clip(1.0 - 0.5 * dist, 0, 1))
    spots = spots * smooth(-0.95, -0.5, N[:, 1]) * np.where(wHead > 0.5, smooth(0.25, 0.7, np.maximum(hy, ax - 0.75)), 1.0)
    spots = np.maximum(spots, np.clip(0.35 + 0.42 * line, 0, 1) * (1 - np.clip(wHead + wTail + wLeg, 0, 1)) * smooth(0.45, 0.6, noise(P / k * 17, 61)))

    # --- mặt nạ + vệt trắng
    fm = np.sqrt((hx / 1.05) ** 2 + ((hy - my * 0.35) / 0.95) ** 2)
    mask = smooth(1.25, 0.15, fm + wob2 * 0.25) * smooth(-0.75, 0.0, hz) * wHead
    width = 0.10 + 0.30 * smooth(-0.05, my - 0.05, hy) + 0.05 * smooth(0.5, 1.0, hy)
    blaze = smooth(width + 0.16, width - 0.10, np.abs(hx - mx * smooth(0.2, my, hy)) + wob2 * 0.08) * smooth(1.25, 0.75, hy) * smooth(-0.9, -0.2, hz) * wHead
    blaze = np.maximum(blaze, np.maximum(chin, smooth(0.8, 0.45, muzzle_d) * smooth(-0.3, 0.1, hz) * wHead) * 0.9)

    def save(chans, suffix):
        out = np.zeros((SIZE, SIZE, 4))
        for i, c in enumerate(chans):
            out[..., i][have] = np.clip(c, 0, 1)
        out = pad(out, have)
        out[..., 3] = np.where(out[..., 3] < 1 / 255.0, 1 / 255.0, out[..., 3])    # alpha 0 làm vài bộ nén bỏ luôn RGB
        path = os.path.abspath(TEXTURES + name + suffix + ".png")
        Image.fromarray((np.flipud(out) * 255 + 0.5).astype(np.uint8), "RGBA").save(path, optimize=True)   # Pillow: Blender nhân alpha vào màu
        return os.path.getsize(path) // 1024

    a = save((fur, detail, light, point), "_Coat")
    b = save((stripes, spots, mask, blaze), "_Mark")
    print("COAT_OK %s: lông %.0f%% bề mặt · sáng gốc %.3f · %d đốm · %d + %d KB" % (name, 100 * float(np.mean(fur > 0.5)), ref, len(picked), a, b))


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    for name in (ALL if "--all" in args else [a for a in args if not a.startswith("--")]):
        bake(name)


main()
