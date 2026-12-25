"""Chuẩn bị ảnh cho Raster.cs (cần Pillow):
    python3 Tools/GardenShot/raster_tex.py <thư mục .raw>                      ảnh màu của vườn + bé, thu còn 512
    python3 Tools/GardenShot/raster_tex.py <thư mục .raw> <ra>/lines.txt       viết các dòng chữ 3D (điều ước) bằng phông thật của game
"""
import hashlib
import os
import struct
import sys

from PIL import Image, ImageDraw, ImageFont

RES = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../Assets/PawAI/Resources")


def save(im, path):
    im = im.convert("RGBA").transpose(Image.FLIP_TOP_BOTTOM)
    with open(path, "wb") as f:
        f.write(struct.pack("<ii", *im.size) + im.tobytes())


out = sys.argv[1]
os.makedirs(out, exist_ok=True)
if len(sys.argv) > 2:
    font = ImageFont.truetype(os.path.join(RES, "Fonts/PawAI-Title.ttf"), 96)
    up, down = font.getmetrics()
    for line in open(sys.argv[2], encoding="utf-8").read().splitlines():
        im = Image.new("RGBA", (int(font.getlength(line)) + 8, up + down), (0, 0, 0, 0))
        ImageDraw.Draw(im).text((4, 0), line, font=font, fill=(255, 255, 255, 255))
        save(im, os.path.join(out, "text__" + hashlib.md5(line.encode("utf-8")).hexdigest().upper() + ".raw"))
else:
    for root, _, files in os.walk(RES):
        for f in files:
            p = os.path.relpath(os.path.join(root, f), RES).replace("\\", "/")
            if not f.endswith((".jpg", ".png")) or not p.startswith(("ModelTextures/", "Garden/Textures/")) or any(s in p for s in ("Cat_Adult", "Cat_Ultimate", "Mon_")):
                continue
            im = Image.open(os.path.join(root, f))
            im.thumbnail((512, 512))
            save(im, os.path.join(out, p.replace("/", "__") + ".raw"))
