# -*- coding: utf-8 -*-
"""
sculpt_sheet.py — Ghép ảnh dựng từng con (sculpt_render.py) thành 1 bảng có tên tiếng Việt (python3 + Pillow).

    python3 Tools/Blender/sculpt_sheet.py <thư mục lưới> <thư mục ảnh> <ảnh bảng.jpg> <tiêu đề> [cột] [tên1,tên2,...]
"""

import json
import os
import sys
from PIL import Image, ImageDraw, ImageFont

FONT = '/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf'
FONT_B = '/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'


def main():
    folder, imgs, out, title = sys.argv[1], sys.argv[2], sys.argv[3], sys.argv[4]
    cols = int(sys.argv[5]) if len(sys.argv) > 5 else 5
    index = json.load(open(os.path.join(folder, 'index.json'), encoding='utf-8'))
    names = {x['file']: x['name'] for x in index}
    files = sys.argv[6].split(',') if len(sys.argv) > 6 else [x['file'] for x in index]
    files = [f for f in files if os.path.exists(os.path.join(imgs, f + '.png'))]
    tiles = [Image.open(os.path.join(imgs, f + '.png')).convert('RGB') for f in files]
    w, h = tiles[0].size
    rows = (len(tiles) + cols - 1) // cols
    top, label = 70, 34
    sheet = Image.new('RGB', (cols * w, top + rows * (h + label)), (246, 244, 240))
    d = ImageDraw.Draw(sheet)
    d.text((20, 18), title, font=ImageFont.truetype(FONT_B, 30), fill=(40, 38, 44))
    f = ImageFont.truetype(FONT, 20)
    for i, (fn, t) in enumerate(zip(files, tiles)):
        r, c = divmod(i, cols)
        x, y = c * w, top + r * (h + label)
        sheet.paste(t, (x, y))
        text = names.get(fn, fn)
        tw = d.textlength(text, font=f)
        d.text((x + (w - tw) / 2, y + h + 4), text, font=f, fill=(60, 56, 64))
    sheet.save(out, quality=90)
    print('Đã ghép', len(tiles), 'ảnh vào', out)


main()
