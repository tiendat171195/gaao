"""
Dựng 2 font của PawAI từ font tự do, chạy lại được (25/12: đổi sang Grandstander, nét tròn như viết tay, hợp giao diện giấy + gỗ):
  - PawAI-Body.ttf  = Grandstander (OFL) đậm 600 — chữ thường, nút nhỏ, danh sách.
  - PawAI-Title.ttf = Grandstander (OFL) đậm 800 — tiêu đề, nút to, con số.
Cả 2 chỉ giữ chữ Latin + đủ dấu tiếng Việt + dấu câu, rồi gộp thêm ký hiệu game hay dùng mà font gốc không có
(xem SYMBOLS) lấy từ DejaVu Sans Bold (giấy phép Bitstream Vera, cho phép sửa + phân phối khi đổi tên).

Cách chạy (cần mạng 1 lần để tải font gốc từ github.com/google/fonts):
    python3 -m venv /tmp/fv && /tmp/fv/bin/pip install fonttools
    /tmp/fv/bin/python Tools/Fonts/build_fonts.py <Grandstander[wght].ttf> <DejaVuSans-Bold.ttf> Assets/PawAI/Resources/Fonts
"""
import os
import sys

from fontTools.ttLib import TTFont
from fontTools.varLib import instancer
from fontTools import subset
from fontTools.pens.ttGlyphPen import TTGlyphPen
from fontTools.pens.transformPen import TransformPen
from fontTools.pens.boundsPen import BoundsPen

SYMBOLS = "▸★☆♥▲◯●←→↑↓✓♪−∞≈≥○△□▶◀"
RANGES = [(0x20, 0x24F), (0x300, 0x36F), (0x1E00, 0x1EFF), (0x2000, 0x206F), (0x20AB, 0x20AC), (0x2122, 0x2122)]


def unicodes():
    u = set()
    for a, b in RANGES:
        u.update(range(a, b + 1))
    return sorted(u)


def build(src, wght, dejavu, out, family):
    font = TTFont(src)
    font = instancer.instantiateVariableFont(font, {"wght": wght}, updateFontNames=False)
    opts = subset.Options()
    opts.layout_features = ["*"]
    opts.name_IDs = ["*"]
    opts.notdef_outline = True
    opts.glyph_names = False
    sub = subset.Subsetter(opts)
    sub.populate(unicodes=unicodes())
    sub.subset(font)
    add_symbols(font, TTFont(dejavu))
    line_box(font)
    rename(font, family)
    font.save(out)
    print("wrote", out, os.path.getsize(out), "bytes")


def line_box(font, up=1.0, down=0.34):
    """Grandstander gốc để dòng rất sát (cao 1.0 em): 2 dòng tiếng Việt chạm dấu nhau, chữ nằm cao hơn giữa nút. Nới bằng khung dòng của font cũ."""
    em = font["head"].unitsPerEm
    a, d = int(round(em * up)), int(round(em * down))
    font["hhea"].ascent, font["hhea"].descent, font["hhea"].lineGap = a, -d, 0
    os2 = font["OS/2"]
    os2.sTypoAscender, os2.sTypoDescender, os2.sTypoLineGap = a, -d, 0
    os2.usWinAscent, os2.usWinDescent = a, d


def add_symbols(font, donor):
    """Chép đường nét các ký hiệu từ font khác sang (đổi tỉ lệ theo unitsPerEm, canh đường chân chữ như cũ)."""
    scale = font["head"].unitsPerEm / donor["head"].unitsPerEm
    dcmap = donor.getBestCmap()
    dset = donor.getGlyphSet()
    order = font.getGlyphOrder()
    glyf = font["glyf"]
    hmtx = font["hmtx"]
    added = {}
    for ch in SYMBOLS:
        cp = ord(ch)
        if cp in font.getBestCmap():
            continue
        name = dcmap.get(cp)
        if name is None:
            print("  bỏ qua (font nguồn cũng không có):", ch)
            continue
        new = "pawai_%04X" % cp
        pen = TTGlyphPen(None)
        dset[name].draw(TransformPen(pen, (scale, 0, 0, scale, 0, 0)))
        g = pen.glyph()
        glyf[new] = g
        bp = BoundsPen(None)
        dset[name].draw(TransformPen(bp, (scale, 0, 0, scale, 0, 0)))
        lsb = int(round(bp.bounds[0])) if bp.bounds else 0
        hmtx[new] = (int(round(donor["hmtx"][name][0] * scale)), lsb)
        if new not in order:   # glyf[...] = có thể đã tự thêm tên vào thứ tự glyph
            order.append(new)
        added[cp] = new
    font.setGlyphOrder(order)
    glyf.glyphOrder = order
    for table in font["cmap"].tables:
        if table.isUnicode():
            for cp, name in added.items():
                if table.format == 4 and cp > 0xFFFF:
                    continue
                table.cmap[cp] = name
    font["maxp"].numGlyphs = len(order)
    if "post" in font:
        font["post"].formatType = 3.0   # không lưu tên glyph (khỏi phải đặt tên cho glyph mới)
    print("  thêm", len(added), "ký hiệu:", "".join(chr(c) for c in added))


def rename(font, family):
    """Đổi tên họ font (font đã sửa: không mang tên gốc, đúng tinh thần giấy phép)."""
    ps = family.replace(" ", "")
    for rec in font["name"].names:
        if rec.nameID in (1, 16):
            rec.string = family
        elif rec.nameID in (2, 17):
            rec.string = "Regular"
        elif rec.nameID == 4:
            rec.string = family
        elif rec.nameID == 6:
            rec.string = ps + "-Regular"
        elif rec.nameID == 3:
            rec.string = ps + ";PawAI"


if __name__ == "__main__":
    src, dejavu, out = sys.argv[1], sys.argv[2], sys.argv[3]
    os.makedirs(out, exist_ok=True)
    build(src, 600, dejavu, os.path.join(out, "PawAI-Body.ttf"), "PawAI Body")
    build(src, 800, dejavu, os.path.join(out, "PawAI-Title.ttf"), "PawAI Title")
