"""
Tô các cảnh UI (JSON do Tools/UiPreview ghi) thành PNG bằng Pillow, dùng khi máy không có Chromium cho shot.js (cùng cách đặt hình / chữ).
    python3 Tools/UiPreview/shot.py <thư mục> [tên cảnh...] [--scale 0.6667] [--title font.ttf[@độ đậm]] [--body font.ttf[@độ đậm]]
Ảnh nền: <thư mục>/<backdrop> nếu có, không thì nền xám xanh.
"""
import argparse
import json
import math
import os
import sys
from concurrent.futures import ProcessPoolExecutor

import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
FONTS = os.path.join(HERE, "../../Assets/PawAI/Resources/Fonts")


def lin(c):
    return np.where(c <= .04045, c / 12.92, np.power((np.maximum(c, 0) + .055) / 1.055, 2.4))


class Painter:
    def __init__(self, folder, scale, title, body):
        self.folder, self.scale = folder, scale
        self.files = {"Title": title, "Body": body}
        self.fonts, self.sprites, self.sheets = {}, {}, {}

    def font(self, name, px):
        key = (name, round(px * 4) / 4)
        if key not in self.fonts:
            path, _, w = self.files[name].partition("@")
            f = ImageFont.truetype(path, max(1, key[1]))
            if w:
                f.set_variation_by_axes([float(w)])
            self.fonts[key] = f
        return self.fonts[key]

    def sprite(self, path):
        if path not in self.sprites:
            self.sprites[path] = Image.open(os.path.join(self.folder, path)).convert("RGBA")
        return self.sprites[path]

    # ------------------------------------------------------------ hình

    @staticmethod
    def tint(img, c):
        r, g, b, a = img.split()
        k = [Image.eval(ch, lambda v, m=m: int(v * m + 0.5)) for ch, m in zip((r, g, b, a), c)]
        return Image.merge("RGBA", k)

    @staticmethod
    def sized(img, w, h):
        """Thu nhỏ có lọc (kênh trong suốt nhân trước để mép không viền tối)."""
        return img.convert("RGBa").resize((w, h), Image.LANCZOS if w < img.width or h < img.height else Image.BICUBIC).convert("RGBA")

    def bitmap(self, o, w, h, sx, sy):
        pw, ph = max(1, min(4096, round(w * sx))), max(1, min(4096, round(h * sy)))
        if not o.get("s"):
            return Image.new("RGBA", (pw, ph), tuple(int(v * 255 + 0.5) for v in o["c"]))
        src, b = self.sprite(o["s"]), o.get("b") or [0, 0, 0, 0]
        if o["type"] in (1, 3) and any(b):
            k = o["k"]
            le, bo, ri, to = b[0] / k * sx, b[1] / k * sy, b[2] / k * sx, b[3] / k * sy
            if le + ri > pw:
                z = pw / (le + ri); le *= z; ri *= z
            if to + bo > ph:
                z = ph / (to + bo); to *= z; bo *= z
            X, Y = [0, round(le), round(pw - ri), pw], [0, round(to), round(ph - bo), ph]
            U, V = [0, b[0], o["sw"] - b[2], o["sw"]], [0, b[3], o["sh"] - b[1], o["sh"]]
            out = Image.new("RGBA", (pw, ph))
            for r in range(3):
                for c in range(3):
                    if X[c + 1] <= X[c] or Y[r + 1] <= Y[r]:
                        continue
                    u0, u1, v0, v1 = U[c], U[c + 1], V[r], V[r + 1]
                    if u1 <= u0: u0, u1 = u0 - 1, u0
                    if v1 <= v0: v0, v1 = v0 - 1, v0
                    out.paste(self.sized(src.crop((int(u0), int(v0), int(u1), int(v1))), X[c + 1] - X[c], Y[r + 1] - Y[r]), (X[c], Y[r]))
        elif o["type"] == 2:
            tw, th = max(1, round(o["sw"] / o["k"] * sx)), max(1, round(o["sh"] / o["k"] * sy))
            t, out = self.sized(src, tw, th), Image.new("RGBA", (pw, ph))
            for y in range(ph, -th, -th):
                for x in range(0, pw, tw):
                    out.paste(t, (x, y - th))
        else:
            out = self.sized(src, pw, ph)
        return self.tint(out, o["c"])

    def image(self, dst, o, H):
        x, y, w, h = o["r"]
        if w < 0.01 or h < 0.01:
            return
        if o.get("aspect") and o.get("s") and o["type"] == 0:
            ar = o["sw"] / o["sh"]
            if w / h > ar: nw = h * ar; x += (w - nw) / 2; w = nw
            else: nh = w / ar; y += (h - nh) / 2; h = nh
        a, b, c, d, _, _ = o["m"]
        sx, sy = max(0.02, math.hypot(a, b) * self.scale), max(0.02, math.hypot(c, d) * self.scale)
        img = self.bitmap(o, w, h, sx, sy)
        if o["type"] == 3 and o.get("fill"):
            img = self.filled(img, o["fill"])
        self.put(dst, img, o, x, y, w, h, H)

    @staticmethod
    def filled(img, f):
        method, amt, origin, cw = f
        W, H = img.size
        m = Image.new("L", (W, H), 0)
        g = ImageDraw.Draw(m)
        if amt <= 0:
            return Image.new("RGBA", img.size)
        if method == 0:
            g.rectangle((W * (1 - amt), 0, W, H) if origin else (0, 0, W * amt - 1, H), fill=255)
        elif method == 1:
            g.rectangle((0, 0, W, H * amt - 1) if origin else (0, H * (1 - amt), W, H), fill=255)
        elif amt >= 1:
            return img
        else:
            st, R = [90, 0, -90, 180][origin], W + H
            box = (W / 2 - R, H / 2 - R, W / 2 + R, H / 2 + R)
            g.pieslice(box, st, st + 360 * amt, fill=255) if cw else g.pieslice(box, st - 360 * amt, st, fill=255)
        img.putalpha(ImageChops.multiply(img.getchannel("A"), m))
        return img

    def put(self, dst, img, o, x, y, w, h, H):
        """Dán ảnh của khung (x, y, w, h) (gốc dưới trái, đơn vị canvas) theo ma trận của hình."""
        S = self.scale
        a, b, c, d, e, f = o["m"]
        def at(u, v): return (a * u + c * v + e) * S, (H - (b * u + d * v + f)) * S
        clip = o.get("clip")
        box = (0, 0, dst.width, dst.height)
        if clip:
            box = (max(0, round(clip[0] * S)), max(0, round((H - clip[3]) * S)), min(dst.width, round(clip[2] * S)), min(dst.height, round((H - clip[1]) * S)))
            if box[2] <= box[0] or box[3] <= box[1]:
                return
        if abs(b) < 1e-4 and abs(c) < 1e-4 and a > 0 and d > 0:
            X, Y = at(x, y + h)
            X, Y = round(X), round(Y)
        else:
            P = [at(x, y), at(x + w, y), at(x, y + h), at(x + w, y + h)]
            x0, y0 = math.floor(min(p[0] for p in P)) - 1, math.floor(min(p[1] for p in P)) - 1
            x1, y1 = math.ceil(max(p[0] for p in P)) + 1, math.ceil(max(p[1] for p in P)) + 1
            x0, y0, x1, y1 = max(x0, -50), max(y0, -50), min(x1, dst.width + 50), min(y1, dst.height + 50)
            if x1 <= x0 or y1 <= y0:
                return
            # ảnh (px, py) -> màn: gốc = góc trên trái của khung
            ox, oy = at(x, y + h)
            ux, uy = (P[1][0] - P[0][0]) / img.width, (P[1][1] - P[0][1]) / img.width
            vx, vy = (P[0][0] - P[2][0]) / img.height, (P[0][1] - P[2][1]) / img.height
            det = ux * vy - vx * uy
            if abs(det) < 1e-9:
                return
            ia, ib, ic, id_ = vy / det, -vx / det, -uy / det, ux / det
            tx, ty = x0 - ox, y0 - oy
            img = img.convert("RGBa").transform((x1 - x0, y1 - y0), Image.AFFINE, (ia, ib, ia * tx + ib * ty, ic, id_, ic * tx + id_ * ty), Image.BICUBIC).convert("RGBA")
            X, Y = x0, y0
        l, t, r, bo = max(X, box[0]), max(Y, box[1]), min(X + img.width, box[2]), min(Y + img.height, box[3])
        if r <= l or bo <= t:
            return
        dst.alpha_composite(img.crop((l - X, t - Y, r - X, bo - Y)), (l, t))

    # ------------------------------------------------------------ lưới tam giác (nét sáng UI, hạt sáng GlowFx)

    def mesh(self, dst, o, H):
        """Tô lưới có texture + màu đỉnh, trộn trong không gian linear như Unity (project để Linear). glow = premultiplied, màu HDR, không có Bloom."""
        glow, S = o["t"] == "glow", self.scale
        if o["s"] not in self.sheets:
            self.sheets[o["s"]] = np.asarray(self.sprite(o["s"]), np.float32) / 255
        tex, tri = self.sheets[o["s"]], np.array(o["i"], np.int32).reshape(-1, 3)
        th, tw = tex.shape[:2]
        v = np.array(o["v"], np.float32).reshape(-1, 9 if glow else 8)
        v[:, 0] *= S
        v[:, 1] = (H - v[:, 1]) * S
        if not glow:
            v[:, 4:7] = lin(v[:, 4:7])
        buf = lin(np.asarray(dst.convert("RGB"), np.float32) / 255)
        W, Hp = dst.width, dst.height
        cl = o.get("clip")      # khung cắt (RectMask2D)
        L, T, W, Hp = (max(0, round(cl[0] * S)), max(0, round((H - cl[3]) * S)), min(W, round(cl[2] * S)), min(Hp, round((H - cl[1]) * S))) if cl else (0, 0, W, Hp)
        for t in tri:
            p = v[t]
            x0, y0 = max(L, int(math.floor(p[:, 0].min() - .5))), max(T, int(math.floor(p[:, 1].min() - .5)))
            x1, y1 = min(W, int(math.ceil(p[:, 0].max() + .5))), min(Hp, int(math.ceil(p[:, 1].max() + .5)))
            if x1 <= x0 or y1 <= y0:
                continue
            (ax, ay), (bx, by), (cx, cy) = p[0, :2], p[1, :2], p[2, :2]
            det = (bx - ax) * (cy - ay) - (cx - ax) * (by - ay)
            if abs(det) < 1e-6:
                continue
            X, Y = np.meshgrid(np.arange(x0, x1) + .5, np.arange(y0, y1) + .5)
            w1 = ((X - ax) * (cy - ay) - (cx - ax) * (Y - ay)) / det
            w2 = ((bx - ax) * (Y - ay) - (X - ax) * (by - ay)) / det
            w0 = 1 - w1 - w2
            # cạnh chung của 2 tam giác chỉ tô 1 lần: điểm nằm đúng cạnh thì tính theo chiều tam giác
            e = 1e-6
            M = (w0 >= -e) & (w1 >= -e) & (w2 > e)
            if not M.any():
                continue
            w = np.stack((w0[M], w1[M], w2[M]), 1)
            q = w @ p[:, 2:]
            u, vv = np.clip(q[:, 0] * tw - .5, 0, tw - 1.001), np.clip((1 - q[:, 1]) * th - .5, 0, th - 1.001)
            iu, iv = u.astype(int), vv.astype(int)
            fu, fv = (u - iu)[:, None], (vv - iv)[:, None]
            iu1, iv1 = np.minimum(iu + 1, tw - 1), np.minimum(iv + 1, th - 1)
            s = (tex[iv, iu] * (1 - fu) + tex[iv, iu1] * fu) * (1 - fv) + (tex[iv1, iu] * (1 - fu) + tex[iv1, iu1] * fu) * fv
            c, d = q[:, 2:5], buf[y0:y1, x0:x1]
            if glow:
                m = (s[:, 3] * np.clip(q[:, 5], 0, 1))[:, None]
                hot = s[:, :1]
                c = c + (c.max(1, keepdims=True) * 1.1 - c) * hot
                d[M] = c * m + d[M] * (1 - m * np.clip(q[:, 6:7], 0, 1))
            else:
                a = (s[:, 3] * q[:, 5])[:, None]
                d[M] = c * lin(s[:, :3]) * a + d[M] * (1 - a)
        out = np.clip(buf, 0, 1)
        out = np.where(out <= .0031308, out * 12.92, 1.055 * np.power(out, 1 / 2.4) - .055)
        dst.paste(Image.fromarray((out * 255 + .5).astype(np.uint8), "RGB"))

    # ------------------------------------------------------------ chữ

    def layout(self, o, size, w):
        f = self.font(o["font"], size * self.scale)
        asc, desc = f.getmetrics()
        lh, lines, W = (asc + desc) * (o.get("ls") or 1), [], w * self.scale + 0.5
        for para in o["text"].split("\n"):
            cur = ""
            for word in para.split(" ") if o["wrap"] else [para]:
                t = cur + " " + word if cur else word
                if cur and o["wrap"] and f.getlength(t) > W: lines.append(cur); cur = word
                else: cur = t
            lines.append(cur)
        return f, lines, lh, max(f.getlength(s) for s in lines), lh * len(lines)

    def text(self, dst, o, H):
        x, y, w, h = o["r"]
        a, b, c, d, _, _ = o["m"]
        size, S = o["size"], self.scale
        if o.get("fit"):
            size = o["fit"][1]
            while size > o["fit"][0]:
                _, _, _, tw, th = self.layout(o, size, w)
                if th <= h * S + 0.5 and tw <= w * S + 0.5: break
                size -= 1
        f, lines, lh, tw, th = self.layout(o, size, w)
        zoom = math.hypot(a, b)          # chữ phóng to / thu nhỏ theo nút: vẽ ở cỡ cuối cho nét
        pad = 14 + size * S * 0.25
        col, row, BW, BH = o["align"] % 3, o["align"] // 3, w * S, h * S
        left = [0, (BW - tw) / 2, BW - tw][col]
        top = [0, (BH - th) / 2, BH - th][row]
        img = Image.new("RGBA", (max(1, math.ceil(tw + pad * 2)), max(1, math.ceil(th + pad * 2))))
        def draw(dx, dy, c):
            layer = Image.new("RGBA", img.size, tuple(int(v * 255 + 0.5) for v in c[:3]) + (0,))
            g = ImageDraw.Draw(layer)
            for n, s in enumerate(lines):
                lw = f.getlength(s)
                lx = [0, (tw - lw) / 2, tw - lw][col]
                g.text((pad + lx + dx * S, pad + n * lh - dy * S), s, font=f, fill=tuple(int(v * 255 + 0.5) for v in c))
            img.alpha_composite(layer)
        for q in reversed(o.get("fx") or []):
            if q["o"]:
                for p, r in ((1, 1), (1, -1), (-1, 1), (-1, -1)): draw(q["x"] * p, q["y"] * r, q["c"])
            else: draw(q["x"], q["y"], q["c"])
        draw(0, 0, o["c"])
        ux, uy, uw, uh = x + (left - pad) / S, y + h - (top - pad + img.height) / S, img.width / S, img.height / S
        if abs(b) < 1e-4 and abs(c) < 1e-4 and abs(zoom - 1) > 0.01:
            img = self.sized(img, max(1, round(img.width * a)), max(1, round(img.height * d)))
        self.put(dst, img, o, ux, uy, uw, uh, H)

    def scene(self, name):
        s = json.load(open(os.path.join(self.folder, name + ".json"), encoding="utf8"))
        size = (round(s["w"] * self.scale), round(s["h"] * self.scale))
        back = os.path.join(self.folder, s.get("backdrop") or "")
        if s.get("backdrop") and os.path.exists(back):
            dst = Image.open(back).convert("RGBA").resize(size, Image.LANCZOS)
        else:
            dst = Image.new("RGBA", size, "#5b6a86")
        for o in s["items"]:
            {"img": self.image, "txt": self.text}.get(o["t"], self.mesh)(dst, o, s["h"])
        out = os.path.join(self.folder, name + ".png")
        dst.convert("RGB").save(out)
        return out


def one(job):
    folder, scale, title, body, name = job
    return Painter(folder, scale, title, body).scene(name)


if __name__ == "__main__":
    ap = argparse.ArgumentParser()
    ap.add_argument("folder")
    ap.add_argument("names", nargs="*")
    ap.add_argument("--scale", type=float, default=1.0)
    ap.add_argument("--title", default=os.path.join(FONTS, "PawAI-Title.ttf"))
    ap.add_argument("--body", default=os.path.join(FONTS, "PawAI-Body.ttf"))
    a = ap.parse_args()
    names = a.names or sorted(f[:-5] for f in os.listdir(a.folder) if f.endswith(".json"))
    with ProcessPoolExecutor(min(4, len(names) or 1)) as ex:
        for out in ex.map(one, [(a.folder, a.scale, a.title, a.body, n) for n in names]):
            print("ảnh", out)
    sys.exit(0)
