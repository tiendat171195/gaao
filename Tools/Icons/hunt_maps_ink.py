"""
Hoàn thiện tranh của hunt_maps.py: nét mực nâu quanh vật (lấy từ bề sâu), khử hạt, chút giấy, rồi ghi JPG vào Resources/UI/Maps.

    python3 Tools/Icons/hunt_maps_ink.py <thư mục raw/depth> <thư mục ra> [số map...]
"""
import sys, os
import numpy as np
from PIL import Image, ImageFilter, ImageEnhance
src, dst = sys.argv[1], sys.argv[2]; maps = [int(a) for a in sys.argv[3:]] or range(0, 11); os.makedirs(dst, exist_ok=True)
for m in maps:
    if m == 0:     # mây: giữ nền trong suốt, nhỏ lại là đủ (hình mềm)
        im = Image.open(f'{src}/raw0.png').convert('RGBA').filter(ImageFilter.MedianFilter(3)); im.resize((512, 660), Image.LANCZOS).save(f'{dst}/mist.png', optimize=True); continue
    im = Image.open(f'{src}/raw{m}.png').convert('RGB'); w, h = im.size
    z = np.asarray(Image.open(f'{src}/depth{m}_0001.png'), float); z = (z if z.ndim == 2 else z[..., 0]) / 65535 * 20     # mét
    if m == 8:     # bông tuyết bay nhỏ xíu: không viền mực (đóng rồi mở theo cửa sổ 13 điểm ảnh)
        def win(q, f): return f([np.roll(q, (i, j), (0, 1)) for i in range(-6, 7, 3) for j in range(-6, 7, 3)], 0)
        z = win(win(z, np.max), np.min)
    # bỏ độ dốc chung của mặt đất rồi tìm chỗ gãy
    b = np.zeros_like(z); s = max(1, round(w / 700))
    for dy, dx in ((s, 0), (0, s), (s, s), (s, -s)):
        a = np.roll(z, (dy, dx), (0, 1)); c = np.roll(z, (-dy, -dx), (0, 1)); b = np.maximum(b, np.abs(a + c - 2 * z))
    k = np.clip((b - .16) / .4, 0, 1); k[:3] = k[-3:] = 0; k[:, :3] = k[:, -3:] = 0
    k = np.asarray(Image.fromarray((k * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(.6)), float) / 255
    a = np.asarray(im.filter(ImageFilter.MedianFilter(3)), float) / 255; a = a * .75 + np.asarray(im, float) / 255 * .25
    ink = a * np.array([.42, .33, .36]); a = a + (ink - a) * (k * .62)[..., None]
    # tông giấy: vùng tối nâng nhẹ về nâu ấm, hạt giấy mịn, viền tranh ngả giấy
    a = a * .965 + np.array([.98, .9, .76]) * .035
    g = np.random.RandomState(m).normal(size=(h // 2 + 1, w // 2 + 1)); g = np.asarray(Image.fromarray((np.clip(g * 40 + 128, 0, 255)).astype(np.uint8)).filter(ImageFilter.GaussianBlur(.8)).resize((w, h), 3), float) / 255 - .5
    a = np.clip(a * (1 + .10 * g[..., None]), 0, 1); im = Image.fromarray((a * 255).astype(np.uint8)); im = ImageEnhance.Color(im).enhance(1.06)
    im.save(f'{dst}/map{m}.jpg', quality=86, subsampling=0, optimize=True)
