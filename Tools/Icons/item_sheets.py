"""
Ghép các góc chụp của 1 vật phẩm thành 1 tấm 880 × 880 (5 × 5 ô 176 px): 23 góc + ô bóng mềm + ô tia sáng, cho ItemSpin (GDD G89).
    SPIN=23,30,204 blender -b --python Tools/Icons/render_models.py -- <ảnh> 0 1 [tên ...]
    python3 Tools/Icons/item_sheets.py <ảnh> Assets/PawAI/Resources/UI/Items
Ảnh ra dùng bảng 256 màu cho nhẹ repo.
"""
import glob, os, sys
from concurrent.futures import ProcessPoolExecutor
import numpy as np
from PIL import Image, ImageEnhance

N, C, F = 5, 176, 23


def spot(kind):
    y, x = np.mgrid[0:C, 0:C]; x, y = (x + .5) / C * 2 - 1, (y + .5) / C * 2 - 1; r = np.hypot(x, y)
    if kind == 'glow': f = np.clip(1 - r, 0, 1); a = f * f * (3 - 2 * f)
    else:
        ax, ay = abs(x), abs(y)
        a = np.clip(1 - ax, 0, 1) * np.clip(1 - ay / (.085 * (1.02 - ax) + .004), 0, 1) + np.clip(1 - ay, 0, 1) * np.clip(1 - ax / (.085 * (1.02 - ay) + .004), 0, 1) + np.clip(1 - r * 4.2, 0, 1)
    return Image.fromarray(np.dstack([np.full((C, C, 3), 255), np.clip(a, 0, 1) * 255]).astype('uint8'), 'RGBA')


def bleed(im):
    """Màu tràn ra ngoài mép trong suốt: nén và phóng to không bị viền tối."""
    a = np.asarray(im, float); rgb, al = a[..., :3].copy(), a[..., 3]
    al = np.where(al < 8, 0, al)   # gợn quanh mép do thu nhỏ ảnh
    known = al > 8
    for _ in range(4):
        s = np.zeros_like(rgb); n = np.zeros(al.shape)
        for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)):
            k = np.roll(known, (dy, dx), (0, 1)); s += np.roll(rgb, (dy, dx), (0, 1)) * k[..., None]; n += k
        new = ~known & (n > 0); rgb[new] = (s[new] / n[new][:, None]); known |= new
    rgb[~known] = rgb[known].mean(0)
    return np.dstack([rgb, al])


def gather(p, k, steps=14):
    """k-means có trọng số: trả (bảng màu, số màu của từng điểm)."""
    q = np.round(p / 4).astype(np.int32); key = q[:, 0] << 18 | q[:, 1] << 12 | q[:, 2] << 6 | q[:, 3]
    _, inv, cnt = np.unique(key, return_inverse=True, return_counts=True)
    pts = np.stack([np.bincount(inv, p[:, i]) / cnt for i in range(4)], 1).astype(np.float32); w = np.sqrt(cnt)
    cen = pts[np.random.default_rng(1).choice(len(pts), min(k, len(pts)), replace=False, p=w / w.sum())]
    near = lambda: ((pts ** 2).sum(1)[:, None] - 2 * pts @ cen.T + (cen ** 2).sum(1)[None]).argmin(1)
    for _ in range(steps):
        b = near(); m = np.bincount(b, w, len(cen)); ok = m > 0
        for i in range(4): cen[ok, i] = (np.bincount(b, w * pts[:, i], len(cen)) / np.maximum(m, 1e-9))[ok]
    return np.clip(cen + .5, 0, 255).astype('uint8'), near()[inv]


def palette(a):
    """Gom về 256 màu RGBA, không rải hạt. Điểm trong suốt giữ bảng riêng 12 màu, không bao giờ bị gán nhầm sang màu đục."""
    p = a.reshape(-1, 4).astype(np.float32); clear = p[:, 3] == 0
    c0, i0 = gather(p[clear], 12); c1, i1 = gather(p[~clear], 244)
    c0[:, 3] = 0; c1[c1[:, 3] > 250, 3] = 255
    cen = np.vstack([c0, c1]); idx = np.zeros(len(p), 'uint8'); idx[clear] = i0; idx[~clear] = i1 + len(c0)
    im = Image.fromarray(idx.reshape(a.shape[:2]), 'P'); im.putpalette(cen[:, :3].tobytes()); im.info['transparency'] = bytes(cen[:, 3])
    return im


def sheet(src, name, out):
    im = Image.new('RGBA', (N * C, N * C))
    for i in range(F):
        f = Image.open(os.path.join(src, '%s_%02d.png' % (name, i))).convert('RGBa').resize((C - 6, C - 6), Image.HAMMING).convert('RGBA')   # chừa 3 px mép: ô này không lem sang ô kia
        im.paste(f, (i % N * C + 3, i // N * C + 3))
    a = bleed(im)
    al = a[..., 3:]; im = ImageEnhance.Brightness(ImageEnhance.Color(Image.fromarray(a[..., :3].astype('uint8'), 'RGB')).enhance(1.16)).enhance(1.07)
    a = np.dstack([np.asarray(im, float), al])
    im = Image.fromarray(a.astype('uint8'), 'RGBA')
    for k, kind in ((F, 'glow'), (F + 1, 'star')): im.paste(spot(kind), (k % N * C, k // N * C))
    f = os.path.join(out, name + '.png')
    palette(np.asarray(im)).save(f, optimize=True); print(name, os.path.getsize(f) // 1024, 'KB')


if __name__ == '__main__':
    src, out = sys.argv[1:3]; os.makedirs(out, exist_ok=True)
    names = [os.path.basename(f)[:-7] for f in sorted(glob.glob(os.path.join(src, '*_00.png')))]
    names = [n for n in names if os.path.exists(os.path.join(src, '%s_%02d.png' % (n, F - 1)))]
    with ProcessPoolExecutor(4) as pool: list(pool.map(sheet, [src] * len(names), names, [out] * len(names)))
