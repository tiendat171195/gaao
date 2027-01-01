"""
Nặn icon nét 1 màu của game thành khối phồng có bóng sáng như đất nặn (cùng ánh sáng với icon chụp từ model), nền trong.
    dotnet run --project Tools/UiPreview -c Release -- <thư mục sdf> glyphs
    python3 Tools/Icons/puff.py <thư mục sdf> <thư mục ra> [Tên icon ...]
Sau đó chạy Tools/Icons/sticker.py để viền giấy.
"""
import os
import sys

import numpy as np
from PIL import Image

N = 384
COLORS = {
    "Gear": "#C98F52", "Sound": "#6FB9D6", "Music": "#E98A5B", "Bell": "#F4B63C", "Phone": "#7FB645", "Tag": "#E9A15A",
    "Heart": "#EE6A66", "Star": "#F9BE45", "Home": "#D9824F", "Pin": "#E9655A", "Eye": "#7FB9C9", "Bolt": "#F6B93A", "Clock": "#B98552",
    "Lock": "#C4A27C", "Check": "#7FB645", "Leaf": "#7DB648", "Drop": "#63B7DF", "Moon": "#F0CF7A", "Sun": "#F8B73E", "Play": "#7FB645",
    "Pause": "#E9A15A", "Sparkle": "#F7BC45", "Trophy": "#F0B23B", "Sword": "#9DB4C4", "Shield": "#6FAFD0", "Flame": "#F0803C",
    "Plus": "#7FB645", "Info": "#6FB9D6", "Map": "#D9B27A", "Up": "#7FB645", "Down": "#6FB9D6", "Camera": "#8A6A52", "Skull": "#E4D6BE",
    "Crown": "#F4B63C", "Tower": "#B4A491", "Pass": "#EE8A5C", "Calendar": "#6FB9D6",
    "Hand": "#F2B48A", "Heartbreak": "#8E9BB8", "Rain": "#8FB3CE", "Snooze": "#8F8BD6", "Comb": "#D9924F",
}


def blur(a, r):
    k = np.exp(-0.5 * (np.arange(-3 * r, 3 * r + 1) / r) ** 2)
    k /= k.sum()
    pad = np.pad(a, 3 * r, mode="edge")
    pad = np.apply_along_axis(lambda v: np.convolve(v, k, "valid"), 0, pad)
    return np.apply_along_axis(lambda v: np.convolve(v, k, "valid"), 1, pad)


def puff(path, color):
    d = -np.fromfile(path, "<f4").reshape(N, N)          # > 0 bên trong
    r = 0.2                                                # bo tròn mép dày bao nhiêu
    k = np.clip(d / r, 0, 1)
    h = np.sqrt(np.clip(1 - (1 - k) ** 2, 0, 1)) * r
    h = blur(h, 7)
    gy, gx = np.gradient(h, 2.0 / N)
    n = np.dstack([-gx, gy, np.full_like(h, 0.75)])
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    light = np.array([-0.45, 0.72, 0.62])
    light /= np.linalg.norm(light)
    lam = np.clip((n * light).sum(2), 0, 1)
    half = light + np.array([0, 0, 1.0])
    half /= np.linalg.norm(half)
    spec = np.clip((n * half).sum(2), 0, 1) ** 38
    base = np.array([int(color[i:i + 2], 16) / 255 for i in (1, 3, 5)])
    shade = 0.5 + 0.68 * lam
    rgb = base * shade[..., None]
    dark = np.clip(1 - shade, 0, 1)[..., None]
    rgb = rgb * (1 - 0.35 * dark) + np.array([0.45, 0.2, 0.08]) * 0.35 * dark + spec[..., None] * 0.18
    a = np.clip(d * N * 0.5 + 0.5, 0, 1)
    return Image.fromarray((np.dstack([np.clip(rgb, 0, 1), a]) * 255).astype("uint8"), "RGBA")


if __name__ == "__main__":
    src, out = sys.argv[1], sys.argv[2]
    os.makedirs(out, exist_ok=True)
    for name in sys.argv[3:] or COLORS:
        puff(os.path.join(src, name + ".sdf"), COLORS[name]).save(os.path.join(out, name.lower() + ".png"))
