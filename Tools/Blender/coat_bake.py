"""Nướng gần đúng màu lông theo DNA + mắt + mũi của bé ra 1 ảnh, để xem khung hình của Tools/PetPreview trong Blender (yard_film.py, Tools/Icons/render_duel_tile.py)."""
import json, os
import bpy
import numpy as np


def read_pet(part):
    """1 khung của PetPreview (<tên>_0000): đỉnh (n x 16), tam giác, ma trận 3x4, số của vật liệu."""
    mesh = json.load(open(part + ".json"))["meshes"][0]
    raw = open(part + ".bin", "rb").read()
    v = np.frombuffer(raw, np.float32, mesh["verts"] * 16, mesh["at"]).reshape(-1, 16)
    tri = np.frombuffer(raw, np.int32, mesh["subs"][0]["count"], mesh["subs"][0]["at"]).reshape(-1, 3)
    m = np.array(mesh["model"], np.float32)
    return v, tri, m.reshape(3, 4) if len(m) == 12 else m.reshape(4, 4)[:3], mesh["props"]


def lin(c):
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


def step(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def noise3(p):
    """PawNoise3 của shader (float32 như GPU): mảng tam thể đúng chỗ như trong game."""
    def hash13(q):
        q = np.mod(q.astype(np.float32) * np.float32(0.1031), 1)
        q = q + (q * (q[..., [2, 1, 0]] + np.float32(31.32))).sum(-1, keepdims=True)
        return np.mod((q[..., 0] + q[..., 1]) * q[..., 2], 1)
    i = np.floor(p)
    f = p - i
    u = f * f * (3 - 2 * f)
    at = lambda x, y, z: hash13(i + np.array([x, y, z], np.float32))
    lx = lambda y, z: at(0, y, z) * (1 - u[..., 0]) + at(1, y, z) * u[..., 0]
    ly = lambda z: lx(0, z) * (1 - u[..., 1]) + lx(1, z) * u[..., 1]
    return ly(0) * (1 - u[..., 2]) + ly(1) * u[..., 2]


def fbm(p):
    return noise3(p) * 0.55 + noise3(p * 2.13 + 7.1) * 0.3 + noise3(p * 4.7 + 3.3) * 0.15


def bake_coat(albedo, uv, rest, tri, pr, size=1024):
    """Màu lông + mắt + mũi theo DNA, nướng ra ảnh: chép gọn PawAIModelCoat.hlsl (màu nền, bụng sáng, vằn, mảng tam thể, mặt nạ, vệt trắng, chóp chân / tai / đuôi) và mắt của ModelSkin.
    Không có lớp lông bay, bóng giác mạc."""
    def load(path):
        im = bpy.data.images.load(os.path.abspath(path))
        im.colorspace_settings.name = 'Non-Color'
        w, h = im.size
        a = np.array(im.pixels[:], np.float32).reshape(h, w, 4)
        g = (np.arange(size) + 0.5) / size
        return a[(g * h).astype(int)][:, (g * w).astype(int)]
    tex = lin(load(albedo)[:, :, :3])
    coat, mark = load(albedo.replace("_Albedo.jpg", "_Coat.png")), load(albedo.replace("_Albedo.jpg", "_Mark.png"))
    R = np.zeros((size, size, 4), np.float32)
    for t in tri:
        a, b, c = uv[t] * size
        x0, x1 = int(max(0, min(a[0], b[0], c[0]) - 1)), int(min(size - 1, max(a[0], b[0], c[0]) + 1))
        y0, y1 = int(max(0, min(a[1], b[1], c[1]) - 1)), int(min(size - 1, max(a[1], b[1], c[1]) + 1))
        den = (b[1] - c[1]) * (a[0] - c[0]) + (c[0] - b[0]) * (a[1] - c[1])
        if abs(den) < 1e-9 or x1 < x0 or y1 < y0:
            continue
        gx, gy = np.meshgrid(np.arange(x0, x1 + 1) + 0.5, np.arange(y0, y1 + 1) + 0.5)
        w0 = ((b[1] - c[1]) * (gx - c[0]) + (c[0] - b[0]) * (gy - c[1])) / den
        w1 = ((c[1] - a[1]) * (gx - c[0]) + (a[0] - c[0]) * (gy - c[1])) / den
        w2 = 1 - w0 - w1
        ok = (w0 > -0.2) & (w1 > -0.2) & (w2 > -0.2)
        val = w0[..., None] * rest[t[0]] + w1[..., None] * rest[t[1]] + w2[..., None] * rest[t[2]]
        R[y0:y1 + 1, x0:x1 + 1][ok] = val[ok]
    ca, pa = pr["_CoatAmt"], pr["_PointAmt"]
    col = lambda k: np.array(pr[k][:3], np.float32)
    cut = lambda v, t, s: step(t - s, t + s, v)
    mix = lambda a, b, k: a + (b - a) * k[..., None]
    h = R[..., 3]
    light = cut(coat[..., 2], 1.02 - ca[0], 0.13) * min(1, ca[0] * 8) * step(0.03, 0.2, coat[..., 2])
    c = col("_FurColor") * (1 + (coat[..., 2:3] - 0.35) * 0.16)
    marks = np.maximum(cut(mark[..., 0], 0.62 - ca[1] * 0.2, 0.075) * min(1, ca[1] * 1.6), cut(mark[..., 1], 0.66 - ca[2] * 0.16, 0.06) * min(1, ca[2] * 1.6))
    c = mix(c, col("_MarkColor"), marks * (1 - 0.8 * light))
    pt = pr.get("_PatchAmt", [0, 0, 0, 2])
    if pt[0] + pt[1] > 0:   # tam thể
        q = (R[..., :3] * pt[3] + np.array([pt[2], pt[2] * 1.7, pt[2] * 0.6], np.float32)).astype(np.float32)
        c = mix(c, col("_PatchA"), cut(fbm(q), 0.72 - 0.34 * pt[0], 0.018))
        c = mix(c, col("_PatchB"), cut(fbm(q[..., [2, 0, 1]] + np.float32(9.3)), 0.72 - 0.34 * pt[1], 0.018))
    c = mix(c, col("_LightColor"), light)
    paw = 1 - step(0.3, 0.42, h)
    rear = (1 - step(-0.32, -0.2, R[..., 2])) * (1 - paw)
    amt = paw * pa[0] + rear * pa[2] + np.clip(1 - paw - rear, 0, 1) * pa[1]
    mask = step(1 - ca[3], 1.5 - ca[3], mark[..., 2]) * min(1, ca[3] * 4)   # mặt nạ
    c = mix(c, col("_PointColor"), np.maximum(step(0, 0.45, coat[..., 3] - 1 + amt) * np.clip(amt * 4, 0, 1), mask) * 0.94)
    c = mix(c, col("_LightColor"), cut(mark[..., 3], 0.62 - 0.2 * pa[3], 0.1) * min(1, pa[3] * 3))   # vệt trắng giữa mặt
    shade = np.maximum(1 + (coat[..., 1:2] * 2 - 1) * pr["_Depth"][0], 0.05)
    c = mix(tex, c * shade + np.clip(shade - 1, 0, 1) * 0.035, coat[..., 0])
    for e in "01":   # mắt: khe hạnh nhân, mống, con ngươi dọc, đốm sáng
        pos, up, nrm = (np.array(pr["_Eye%s%s" % (k, e)], np.float32) for k in ("Pos", "Up", "Nrm"))
        d = R[..., :3] - pos[:3]
        x = d @ np.cross(up[:3], nrm[:3]) * pos[3] * up[3]
        s, z = d @ up[:3] * pos[3], d @ nrm[:3] * pos[3]
        near = (np.abs(z) < 1.9) & (h > 0)
        u = np.clip(x, -1, 1)
        b1 = 1 - u * u
        top, bot = 0.03 * u - 0.05 + nrm[3] * b1 ** 0.58, 0.03 * u - 0.05 - nrm[3] * 0.88 * b1 ** 0.64
        inside = np.minimum(top - s, s - bot) - np.maximum(np.abs(x) - 1, 0)
        rim = step(-0.17, -0.08, inside) * near
        c = mix(c, np.array([0.02, 0.013, 0.012]), rim)
        rad = np.hypot(x, s) / 0.92
        iris = col("_Iris" + e) * (1.15 - 0.75 * step(0.55, 1, rad))[..., None]
        iris = mix(iris, np.array([0.006, 0.005, 0.006]), 1 - step(0.26, 0.34, np.hypot(x / 0.8, s / 1.7)))
        iris = mix(iris, np.array([1.0, 1.0, 1.0]), 1 - step(0.13, 0.2, np.hypot(x + 0.25, s - 0.34)))
        c = mix(c, iris, step(-0.02, 0.05, inside) * near)
    np_ = pr["_NosePos"]
    nose = 1 - step(0.8, 1.05, np.linalg.norm((R[..., :3] - np.array(np_[:3])) * np_[3] * np.array([1.0, 1.35, 0.7]), axis=2))
    c = mix(c, col("_NoseColor") * 3, nose * (h > 0))
    im = bpy.data.images.new("coat", size, size, float_buffer=True)
    im.colorspace_settings.name = 'Linear Rec.709' if 'Linear Rec.709' in [i.name for i in bpy.types.Image.bl_rna.properties['colorspace_settings'].fixed_type.properties['name'].enum_items] else 'Linear'
    im.pixels.foreach_set(np.concatenate([np.clip(c, 0, 1), np.ones((size, size, 1))], 2).astype(np.float32).ravel())
    im.update()
    return im
