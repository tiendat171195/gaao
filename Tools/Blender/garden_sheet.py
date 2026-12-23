# -*- coding: utf-8 -*-
"""
garden_sheet.py — Ghép ảnh xem trước 34 ô model cảnh vật (garden_slots.py templates) thành 1 tấm tham chiếu có chú thích tiếng Việt:
tên món, tên file của ô, cỡ chuẩn R × C × S (m), ngân sách tam giác. Chạy bằng python3 thường (cần Pillow):

    python3 Tools/Blender/garden_sheet.py out/garden_slots out/garden_slots_png Docs/art/16_phase21_khuon_canh_vat.jpg
"""

import json
import os
import sys
from PIL import Image, ImageDraw, ImageFont

FONT = '/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf'
FONT_B = '/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'
FONT_M = '/usr/share/fonts/truetype/dejavu/DejaVuSansMono.ttf'
BG = (246, 244, 240)
CARD = (255, 255, 255)
INK = (40, 38, 44)
SUB = (110, 104, 112)
LINE = (226, 222, 216)
GROUP = {"Tree": "Cây trong vườn", "FarTree": "Rừng xa", "Bush": "Bụi", "Rock": "Đá", "SteppingStone": "Đá lát", "Lotus": "Mặt hồ", "Clump": "Khóm cây thấp",
         "Flower": "Hoa", "Reeds": "Bờ hồ", "LilyPad": "Mặt hồ", "Mushroom": "Nấm", "FencePost": "Rào",
         "FenceRails": "Rào", "GatePost": "Cổng", "House": "Nhà"}

COLS = 6
IMG = 300
PAD = 18
TEXT_H = 104


def num(v):
    return ("%.2f" % v).replace(".", ",")


def thousands(n):
    return "{:,}".format(n).replace(",", ".")


def fit_text(d, text, path, size, width, min_size=14):
    """Chữ vừa thẻ: nhỏ dần tới min_size, vẫn dài thì cắt "…"."""
    while size > min_size and d.textlength(text, font=ImageFont.truetype(path, size)) > width:
        size -= 1
    f = ImageFont.truetype(path, size)
    if d.textlength(text, font=f) <= width:
        return text, f
    while text and d.textlength(text + "…", font=f) > width:
        text = text[:-1]
    return text.rstrip() + "…", f


def make(slots_dir, png_dir, out):
    with open(os.path.join(slots_dir, "slots.json"), encoding="utf-8") as fh:
        slots = json.load(fh)["slots"]
    f_title = ImageFont.truetype(FONT_B, 40)
    f_sub = ImageFont.truetype(FONT, 21)
    f_mono = ImageFont.truetype(FONT_M, 17)
    f_small = ImageFont.truetype(FONT, 17)
    f_tag = ImageFont.truetype(FONT_B, 14)
    rows = (len(slots) + COLS - 1) // COLS
    cw, ch = IMG + PAD, IMG + TEXT_H + PAD
    head = 150
    W = PAD + COLS * cw
    H = head + rows * ch + PAD + 40
    sheet = Image.new('RGB', (W, H), BG)
    d = ImageDraw.Draw(sheet)
    d.text((PAD + 4, 22), "PawAI — %d ô model cảnh vật vườn (khuôn FBX)" % len(slots), font=f_title, fill=INK)
    d.text((PAD + 6, 80), "Mỗi ô = 1 file trong Assets/PawAI/Resources/Garden/Models/ (thêm biến thể _2.._4). Cỡ ở đây là cỡ chuẩn lúc "
                          "Scale = 1; game tự co giãn theo chỗ đặt.", font=f_sub, fill=SUB)
    d.text((PAD + 6, 110), "Mũi tên: đỏ = +X Unity (cửa nhà, thanh rào chạy theo) · xanh lá = lên · xanh dương = +Z Unity · "
                           "chấm trắng = gốc (chân món) · vàng = chỗ chim đậu · hồng = mốc nhà.", font=f_sub, fill=SUB)
    missing = 0
    for i, s in enumerate(slots):
        r, c = divmod(i, COLS)
        x = PAD + c * cw
        y = head + r * ch
        d.rounded_rectangle((x, y, x + IMG, y + IMG + TEXT_H), radius=14, fill=CARD, outline=LINE, width=2)
        p = os.path.join(png_dir, s["name"] + ".png")
        if os.path.exists(p):
            im = Image.open(p).convert('RGBA').resize((IMG - 8, IMG - 8), Image.LANCZOS)
            back = Image.new('RGBA', im.size, (236, 240, 245, 255))
            back.alpha_composite(im)
            sheet.paste(back.convert('RGB'), (x + 4, y + 4))
        else:
            missing += 1
            d.text((x + 20, y + IMG // 2), "(chưa có ảnh)", font=f_small, fill=SUB)
        tag = GROUP.get(s["kind"], s["kind"])
        tw = d.textlength(tag, font=f_tag)
        d.rounded_rectangle((x + 10, y + 10, x + 22 + tw, y + 32), radius=8, fill=(70, 96, 78))
        d.text((x + 16, y + 13), tag, font=f_tag, fill=(255, 255, 255))
        ty = y + IMG + 6
        title, ft = fit_text(d, s["title"], FONT_B, 21, IMG - 22)
        d.text((x + 12, ty), title, font=ft, fill=INK)
        d.text((x + 12, ty + 28), s["name"], font=f_mono, fill=(52, 92, 140))
        sz = s["size"]
        d.text((x + 12, ty + 52), "%s × %s × %s m" % (num(sz[0]), num(sz[1]), num(sz[2])), font=f_small, fill=SUB)
        d.text((x + 12, ty + 74), "≤ %s tam giác · trong vườn %d" % (thousands(s["budget"]), s["count"]), font=f_small, fill=SUB)
    d.text((PAD + 6, H - 34), "Dựng bằng Tools/GardenPreview --slots + Tools/Blender/garden_slots.py templates · chuẩn chi tiết: "
                              "Docs/GARDEN_SPEC.md", font=f_small, fill=SUB)
    os.makedirs(os.path.dirname(os.path.abspath(out)), exist_ok=True)
    sheet.save(out, quality=88)
    print("SHEET_OK %s (%d × %d, %d ô%s)" % (out, W, H, len(slots), ", thiếu %d ảnh" % missing if missing else ""))


if __name__ == "__main__":
    if len(sys.argv) < 4:
        print(__doc__)
        sys.exit(1)
    make(sys.argv[1], sys.argv[2], sys.argv[3])
