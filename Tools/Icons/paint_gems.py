"""
Icon Ngọc Mắt Mèo và 5 viên đá chọn hệ (26/12), vẽ thẳng bằng code: đá mài nhiều mặt sáng theo hướng ánh đèn, ngọc bầu bóng.
    python3 Tools/Icons/paint_gems.py <thư mục ra> [--all]      rồi   python3 Tools/Icons/sticker.py <thư mục ra> Assets/PawAI/Resources/UI/Icons
--all vẽ thêm các kiểu Ngọc đã thử (gem_a, gem_c) để so.
"""
import math, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageChops

S = 1024
LIGHT = np.array([-.5, .72, .55]); LIGHT /= np.linalg.norm(LIGHT)
hexc = lambda h: np.array([int(h[i:i + 2], 16) for i in (1, 3, 5)], float)
px = lambda p: (S / 2 + p[0] * S * .44, S / 2 - p[1] * S * .44)
YY, XX = np.mgrid[0:S, 0:S]
X, Y = (XX + .5 - S / 2) / (S * .44), (S / 2 - YY - .5) / (S * .44)


def ramp(cols, t):
    """t 0..1 trên dải màu tối → sáng"""
    t = np.clip(t, 0, 1) * (len(cols) - 1)
    i = np.minimum(t.astype(int) if hasattr(t, 'astype') else int(t), len(cols) - 2)
    c = np.array(cols)
    f = np.asarray(t - i)[..., None]
    return c[i] * (1 - f) + c[np.asarray(i) + 1] * f


def poly(img, pts, col):
    ImageDraw.Draw(img).polygon([px(p) for p in pts], fill=tuple(int(v) for v in col) + (255,))


def smooth(img, r=10):
    """bo tròn mép nhọn của cả hình"""
    a = img.split()[3].filter(ImageFilter.GaussianBlur(r)).point(lambda v: min(255, max(0, (v - 118) * 14)))
    solid = img.copy()
    for _ in range(3):   # tràn màu ra ngoài để mép bo không bị hở
        b = solid.filter(ImageFilter.GaussianBlur(5)); b.paste(solid, (0, 0), solid); solid = b.copy(); solid.putalpha(b.split()[3].point(lambda v: 255 if v > 8 else 0))
    solid.putalpha(a)
    return solid


def glint(img, x, y, r, a=255):
    """tia lấp lánh 4 cánh"""
    lay = Image.new('L', (S, S))
    pts = []
    for i in range(8):
        k = r if i % 2 == 0 else r * .2
        t = math.pi / 4 * i + math.pi / 2
        pts.append(px((x + k * math.cos(t), y + k * math.sin(t))))
    ImageDraw.Draw(lay).polygon(pts, fill=a)
    lay = lay.filter(ImageFilter.GaussianBlur(3))
    w = Image.new('RGBA', (S, S), (255, 255, 255, 255)); w.putalpha(lay)
    return Image.alpha_composite(img, w)


def cut(outline, cols, table=.56, shift=(0, .04), split=True):
    """đá mài: vành mặt xiên quanh 1 mặt bàn, mỗi mặt 1 độ sáng theo hướng đèn"""
    c = [hexc(h) for h in cols]
    img = Image.new('RGBA', (S, S))
    n = len(outline)
    o = [np.array(p, float) for p in outline]
    cen = np.array(shift)
    t = [cen + (p - cen) * table for p in o]
    m = [cen + ((o[i] + o[(i + 1) % n]) / 2 - cen) * (.5 + table / 2) for i in range(n)]

    def lit(a, b, steep):
        d = b - a; nor = np.array([d[1], -d[0]]); nor /= max(1e-6, np.linalg.norm(nor))
        mid = (a + b) / 2 - cen
        if nor @ mid < 0: nor = -nor
        v = np.array([nor[0] * steep, nor[1] * steep, 1.0]); v /= np.linalg.norm(v)
        return float(v @ LIGHT)
    for i in range(n):
        j = (i + 1) % n
        base = lit(o[i], o[j], 1.5)
        f = lambda k: ramp(c, np.array(.12 + .82 * max(0, k)))
        if not split:
            poly(img, [o[i], o[j], t[j], t[i]], f(base)); continue
        poly(img, [o[i], o[j], m[i]], f(base - .14))
        poly(img, [t[i], t[j], m[i]], f(base + .20))
        poly(img, [o[i], m[i], t[i]], f(lit(o[i], m[i] + (m[i] - t[i]) * .3, 1.1) + .02))
        poly(img, [o[j], t[j], m[i]], f(lit(m[i] + (m[i] - t[j]) * .3, o[j], 1.1) - .06))
    # mặt bàn: chuyển sáng chéo + vệt phản chiếu
    mask = Image.new('L', (S, S)); ImageDraw.Draw(mask).polygon([px(p) for p in t], fill=255)
    g = ramp(c, np.clip(.62 + .22 * (-X * .5 + Y * .8) / table, 0, 1))
    band = np.clip(1 - np.abs((X + Y * .55 + .10) / .13), 0, 1) ** .35 * (np.abs((X + Y * .55 + .10)) < .13)
    band = np.maximum(band, .8 * (np.abs(X + Y * .55 - .10) < .035))
    g = g + (255 - g) * (.42 * band)[..., None]
    img.paste(Image.fromarray(np.dstack([g, np.full((S, S), 255)]).astype('uint8'), 'RGBA'), (0, 0), mask)
    # cạnh mài sáng
    e = Image.new('L', (S, S)); d = ImageDraw.Draw(e)
    d.line([px(p) for p in t + t[:1]], fill=150, width=7, joint='curve')
    for i in range(n): d.line([px(o[i]), px(t[i])], fill=95, width=5)
    w = Image.new('RGBA', (S, S), (255, 255, 255, 255)); w.putalpha(ImageChops.multiply(e.filter(ImageFilter.GaussianBlur(1.2)), img.split()[3]))
    return smooth(Image.alpha_composite(img, w))


def ngon(n, r=1.0, off=0.0, sx=1.0, sy=1.0):
    return [(sx * r * math.sin(math.tau * (i + off) / n), sy * r * math.cos(math.tau * (i + off) / n)) for i in range(n)]


STONES = {
    # Lửa: ngọn lửa mài; Nước: giọt nước; Ánh sáng: sao 8 cánh; Thép: khiên lục giác; Bóng tối: trăng khuyết
    'stonefire': lambda: cut([(.05, 1.05), (.36, .58), (.52, .30), (.74, .52), (.84, -.10), (.70, -.62), (.30, -.98), (-.30, -.98), (-.70, -.62), (-.84, -.10), (-.66, .42), (-.40, .22), (-.24, .66)],
                             ['#7A1206', '#C92A0C', '#F4561B', '#FF9A3D', '#FFE08A'], .50, (0, -.28)),
    'stonewater': lambda: cut([(0, 1.06), (.30, .52), (.60, .06), (.72, -.36), (.52, -.78), (0, -.98), (-.52, -.78), (-.72, -.36), (-.60, .06), (-.30, .52)],
                              ['#0A2E7A', '#1259C4', '#2489F0', '#6CC4FF', '#D6F3FF'], .54, (0, -.22)),
    'stonelight': lambda: cut([p for i in range(8) for p in (ngon(8, 1.03 if i % 2 == 0 else .92)[i], ngon(8, .70, .5)[i])],
                              ['#B0660A', '#E89A12', '#FFC42E', '#FFE27A', '#FFFBE0'], .52, (0, 0)),
    'stonesteel': lambda: cut([(-.52, .92), (.52, .92), (.88, .56), (.88, -.20), (.50, -.72), (0, -1.02), (-.50, -.72), (-.88, -.20), (-.88, .56)],
                              ['#35465A', '#5E7690', '#8EA6BE', '#C6D6E4', '#FFFFFF'], .60, (0, .06)),
}


def shadow_stone():
    """trăng khuyết: 2 cung, mỗi đoạn 1 cặp mặt mài gặp nhau ở sống giữa"""
    c = [hexc(h) for h in ('#24104E', '#4A1F96', '#7437CC', '#A974F2', '#E9D6FF')]
    img = Image.new('RGBA', (S, S)); n = 7
    out = [np.array([.10 - .98 * math.sin(a), .98 * math.cos(a)]) for a in np.linspace(-.62, math.pi + .62, n + 1)]
    inn = [np.array([.50 - .60 * math.sin(a), .10 + .62 * math.cos(a)]) for a in np.linspace(-.10, math.pi + .16, n + 1)]
    inn[0], inn[-1] = out[0], out[-1]
    mid = [(a * .5 + b * .5) for a, b in zip(out, inn)]
    for i in range(n):
        for a, b, s in ((out, mid, 1), (mid, inn, -1)):
            d = out[i + 1] - out[i]; nor = np.array([-d[1], d[0]]); nor /= np.linalg.norm(nor)
            if nor @ (out[i] - mid[i] if i else out[1] - mid[1]) < 0: nor = -nor
            v = np.array([nor[0] * 1.2 * s, nor[1] * 1.2 * s, 1]); v /= np.linalg.norm(v)
            k = float(v @ LIGHT)
            poly(img, [a[i], a[i + 1], b[i + 1]], ramp(c, np.array(.10 + .85 * max(0, k + .06))))
            poly(img, [a[i], b[i + 1], b[i]], ramp(c, np.array(.10 + .85 * max(0, k - .10))))
    e = Image.new('L', (S, S)); d = ImageDraw.Draw(e)
    d.line([px(p) for p in mid], fill=170, width=8, joint='curve')
    for i in range(1, n): d.line([px(out[i]), px(mid[i]), px(inn[i])], fill=90, width=5)
    w = Image.new('RGBA', (S, S), (255, 255, 255, 255)); w.putalpha(ImageChops.multiply(e.filter(ImageFilter.GaussianBlur(1.2)), img.split()[3]))
    return smooth(Image.alpha_composite(img, w), 8)


# ---------------------------------------------------------------- Ngọc Mắt Mèo

def eye(cx, cy, rx, ry, slit=.30):
    """ngọc bầu bóng có con ngươi mèo; trả ảnh RGBA"""
    x, y = (X - cx) / rx, (Y - cy) / ry
    r = np.sqrt(x * x + y * y)
    z = np.sqrt(np.clip(1 - r * r, 0, 1))
    ang = np.arctan2(y, x)
    c = [hexc(h) for h in ('#064A3C', '#0B8A66', '#19BF86', '#6FE8A0', '#E4FFB0')]
    t = .50 - .42 * y * .9 + .10 * z - .55 * np.clip(r - .72, 0, 1) * 2     # sáng dồn xuống đáy viên ngọc
    t += .07 * np.sin(ang * 22) * np.clip((r - .25) * 2, 0, 1) * np.clip((.92 - r) * 5, 0, 1)
    g = ramp(c, t)
    # con ngươi: hình hạt thon, viền sáng quanh
    h = .80
    w = slit * np.clip(1 - (np.abs(y) / h) ** 1.7, 0, 1)
    edge = np.abs(x) - w
    halo = np.clip(1 - np.clip(edge, 0, 9) / .16, 0, 1) * (np.abs(y) < h + .06)
    g = g + (hexc('#F2FFB8') - g) * (.75 * halo ** 1.3)[..., None]
    pup = np.clip(-edge * rx * S * .44 / 3 + .5, 0, 1) * (np.abs(y) < h)
    g = g + (hexc('#0B2A26') - g) * pup[..., None]
    # bóng loáng: ô sáng lớn phía trên trái + chấm nhỏ dưới phải
    hx, hy = (x + .36) / .30, (y - .50) / .19
    q = hx * .86 + hy * .3, hy * .95 - hx * .35
    hi = np.clip((1 - np.sqrt(q[0] ** 2 + q[1] ** 2)) * 7, 0, 1)
    g = g + (255 - g) * (.93 * hi)[..., None]
    lo = np.clip((1 - np.sqrt(((x - .46) / .11) ** 2 + ((y + .50) / .085) ** 2)) * 5, 0, 1)
    g = g + (255 - g) * (.8 * lo)[..., None]
    a = np.clip((1 - r) * min(rx, ry) * S * .44 + .5, 0, 1) * 255
    return Image.fromarray(np.dstack([np.clip(g, 0, 255), a]).astype('uint8'), 'RGBA')


def bevel(mask, cols, width=34):
    """khối vàng bo mép theo hình mask"""
    m = mask.filter(ImageFilter.GaussianBlur(width / 2)); h = np.asarray(m, float) / 255
    gy, gx = np.gradient(h * width * 1.1)
    k = (-gx * LIGHT[0] + gy * LIGHT[1] + LIGHT[2]) / np.sqrt(gx ** 2 + gy ** 2 + 1)
    g = ramp([hexc(c) for c in cols], .12 + .80 * np.clip(k, 0, 1.1))
    return Image.fromarray(np.dstack([g, np.asarray(mask)]).astype('uint8'), 'RGBA')


GOLD = ('#8A4B0C', '#D98A18', '#FFC233', '#FFE485', '#FFFBE0')


def blob(shapes, r=16):
    m = Image.new('L', (S, S)); d = ImageDraw.Draw(m)
    for s in shapes:
        if len(s) == 4 and not hasattr(s[0], '__len__'): d.ellipse([*px((s[0] - s[2], s[1] + s[3])), *px((s[0] + s[2], s[1] - s[3]))], fill=255)
        else: d.polygon([px(p) for p in s], fill=255)
    return m.filter(ImageFilter.GaussianBlur(r)).point(lambda v: min(255, max(0, (v - 118) * 14)))


def gem_a():
    """viên ngọc tròn trong khung vàng có 2 tai mèo"""
    ears = [[(-.90, .98), (-.92, .02), (-.10, .72)], [(.90, .98), (.92, .02), (.10, .72)]]
    img = bevel(blob([(0, -.12, .90, .88)] + ears), GOLD)
    inner = Image.new('L', (S, S)); ImageDraw.Draw(inner).polygon([px(p) for p in [(-.78, .76), (-.79, .36), (-.44, .64)]], fill=255); ImageDraw.Draw(inner).polygon([px(p) for p in [(.78, .76), (.79, .36), (.44, .64)]], fill=255)
    w = Image.new('RGBA', (S, S), (233, 120, 90, 255)); w.putalpha(inner.filter(ImageFilter.GaussianBlur(6))); img = Image.alpha_composite(img, w)
    sh = Image.new('RGBA', (S, S), (92, 48, 10, 255)); sh.putalpha(blob([(0, -.12, .755, .735)], 4)); img = Image.alpha_composite(img, sh)
    return glint(Image.alpha_composite(img, eye(0, -.13, .72, .70)), .60, .34, .20)


def gem_b():
    """đầu mèo mài mặt, không khung"""
    o = [(-.80, 1.0), (-.30, .66), (.30, .66), (.80, 1.0), (.94, .10), (.76, -.46), (.34, -.86), (-.34, -.86), (-.76, -.46), (-.94, .10)]
    img = cut(o, ['#065242', '#0C9A70', '#1FCF90', '#8CF7B4', '#F4FFD8'], .62, (0, -.08))
    x, y = X, Y + .10
    w = .17 * np.clip(1 - (np.abs(y) / .56) ** 1.7, 0, 1); e = np.abs(x) - w
    g = np.zeros((S, S, 4)); halo = np.clip(1 - np.clip(e, 0, 9) / .13, 0, 1) ** 1.2 * np.clip((.66 - np.abs(y)) / .14, 0, 1)
    g[..., :3] = hexc('#F4FFC0'); g[..., 3] = 230 * halo
    img = Image.alpha_composite(img, Image.fromarray(g.astype('uint8'), 'RGBA'))
    g[..., :3] = hexc('#0B2A26'); g[..., 3] = 255 * np.clip(-e * S * .15 + .5, 0, 1) * (np.abs(y) < .56)
    img = Image.alpha_composite(img, Image.fromarray(g.astype('uint8'), 'RGBA'))
    d = np.sqrt(((X + .02) / .80) ** 2 + ((Y + .16) / .74) ** 2)   # vệt bóng cong ôm góc trên trái
    a = np.clip((d - .74) * 30, 0, 1) * np.clip((.88 - d) * 30, 0, 1); th = np.degrees(np.arctan2(Y + .16, X + .02))
    a = a * np.clip((th - 128) / 5, 0, 1) * np.clip((196 - th % 360) / 5, 0, 1) * (th > 0) + a * 0
    g[..., :3] = 255; g[..., 3] = 215 * a
    img = Image.alpha_composite(img, Image.fromarray(g.astype('uint8'), 'RGBA'))
    return glint(img, .52, .44, .24)


def gem_c():
    """mắt mèo hình hạnh nhân trong khung vàng"""
    a = [(-1.02 + 2.04 * i / 24, .72 * math.sin(math.pi * i / 24) ** .8) for i in range(25)]
    s = [a + [(x, -y) for x, y in a[::-1]]]
    img = bevel(blob(s), GOLD)
    k = blob([[(x * .82, y * .80) for x, y in s[0]]], 4)
    e = eye(0, 0, .86, .60, .20); e.putalpha(k)
    return glint(Image.alpha_composite(img, e), .52, .40, .2)


def cluster(st):
    """cả 5 viên chụm lại: hình chung của tính năng (ô quầy hàng, đầu thẻ)"""
    img = Image.new('RGBA', (S, S))
    for n, x, y, k, rot in (('stonewater', -.52, .40, .50, 14), ('stoneshadow', .56, .40, .50, -10), ('stonefire', 0, .56, .56, 0), ('stonesteel', -.40, -.46, .52, 8), ('stonelight', .42, -.44, .54, -8)):
        a = st[n].rotate(rot, Image.BICUBIC).resize((int(S * k),) * 2, Image.LANCZOS)
        full = Image.new('RGBA', (S, S)); c = px((x, y)); full.paste(a, (int(c[0] - S * k / 2), int(c[1] - S * k / 2)), a)
        rim = full.split()[3].filter(ImageFilter.GaussianBlur(9)).point(lambda v: min(255, max(0, (v - 12) * 20)))
        w = Image.new('RGBA', (S, S), (255, 248, 232, 255)); w.putalpha(rim)
        img = Image.alpha_composite(Image.alpha_composite(img, w), full)
    return img


if __name__ == '__main__':
    out = sys.argv[1]; os.makedirs(out, exist_ok=True)
    jobs = dict(STONES, stoneshadow=shadow_stone, gem=gem_b)
    if '--all' in sys.argv: jobs.update(gem_a=gem_a, gem_c=gem_c)
    st = {}
    for n, f in jobs.items():
        im = f()
        if n.startswith('stone'):
            im = glint(im, *{'stonefire': (-.42, .02, .2), 'stonewater': (-.34, .02, .2), 'stonelight': (-.40, .42, .2), 'stonesteel': (-.52, .52, .2), 'stoneshadow': (-.52, .44, .2)}[n])
            st[n] = im
        im.save(os.path.join(out, n + '.png'))
    cluster(st).save(os.path.join(out, 'stone.png'))
