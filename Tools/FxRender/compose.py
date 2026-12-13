"""Ghép các khung PNG của FxRender thành tấm xem trước có chữ. python3 compose.py <thư mục khung> <thư mục ra>"""
import os, sys
from PIL import Image, ImageDraw, ImageFont

src, dst = sys.argv[1], sys.argv[2]
os.makedirs(dst, exist_ok=True)
F = ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf', 20)
FB = ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf', 24)
NOTE = 'Ảnh dựng từ đúng code hiệu ứng (GlowFx + MoveFx) bằng tool FxRender, KHÔNG phải ảnh chụp Unity. Mèo, quái là khối giả.'


def sheet(rows, cols_titles, out, title):
    tiles = [[Image.open(os.path.join(src, f + '.png')) for f in r[1]] for r in rows]
    tw, th = tiles[0][0].size
    lw, top = 200, 96
    im = Image.new('RGB', (lw + tw * len(cols_titles), top + th * len(rows)), (18, 18, 22))
    d = ImageDraw.Draw(im)
    d.text((12, 10), title, font=FB, fill=(255, 255, 255))
    d.text((12, 44), NOTE, font=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf', 15), fill=(200, 200, 160))
    for c, t in enumerate(cols_titles):
        d.text((lw + c * tw + 8, top - 28), t, font=F, fill=(220, 220, 220))
    for r, (label, _) in enumerate(rows):
        y = top + r * th
        for i, line in enumerate(label.split('\n')):
            d.text((10, y + 12 + i * 26), line, font=F, fill=(255, 230, 180))
        for c, t in enumerate(tiles[r]):
            im.paste(t, (lw + c * tw, y))
    im.save(os.path.join(dst, out))
    print(out, im.size)


els = [('fire', 'Lửa'), ('water', 'Nước'), ('light', 'Ánh sáng'), ('steel', 'Thép'), ('shadow', 'Bóng tối')]
# 1. vết cào
sheet([(n if k == 'fur' else 'Hệ ' + n, [f'claw_{k}_{i}' for i in range(5)]) for k, n in [('fur', 'Chưa có hệ')] + els],
      ['0,04 s', '0,10 s', '0,18 s', '0,30 s', '0,48 s'], 'vet_cao.png', 'Đánh thường cận chiến: vết cào 3 móng + hạt theo hệ')
dashn = {'fur': 'Chưa có hệ\nchạy tới', 'fire': 'Lửa\nlửa cháy theo bước', 'water': 'Nước\nlướt nước', 'light': 'Ánh sáng\nvệt sáng (xa hơn)', 'steel': 'Thép\nhúc tóe lửa', 'shadow': 'Bóng tối\nnhập bóng ra sau'}
sheet([(dashn[k], [f'dash_{k}_{i}' for i in range(4)]) for k in ['fur', 'fire', 'water', 'light', 'steel', 'shadow']],
      ['bật đi', 'đang lao', 'tới nơi', 'cào'], 'ap_sat.png', 'Đánh thường: cách áp sát theo hệ rồi cào')
# 2. khiên
sp = [('cat', 'Mèo · lông'), ('tiger', 'Hổ · bờm'), ('sparrow', 'Chim sẻ · cánh'), ('snake', 'Rắn · vảy'), ('dragon', 'Rồng · cánh rồng')]
sheet([(n, [f'guard_{k}_{e}' for e, _ in els]) for k, n in sp], [n for _, n in els], 'khien.png', 'Khiên đỡ theo loài (hàng) × hệ (cột)')
# 3. chiêu mèo
labels = {}
for line in open(os.path.join(src, 'labels.txt'), encoding='utf-8'):
    k, name, fr = line.rstrip('\n').split('\t')
    labels[k] = (name, fr.split(','))
for e, n in els:
    rows = []
    for tag, t in [('small', 'Kỹ năng 1'), ('big', 'Kỹ năng 2'), ('ult', 'Tuyệt kỹ')]:
        k = f'skill_{e}_{tag}'
        name, fr = labels[k]
        words, lines, cur = name.split(), [], ''
        for w in words:
            if len(cur + ' ' + w) > 16: lines.append(cur); cur = w
            else: cur = (cur + ' ' + w).strip()
        lines.append(cur)
        rows.append((t + '\n' + '\n'.join(lines), [f'{k}_{i}' for i in range(5)]))
    sheet(rows, ['tung chiêu', 'đang tụ', 'sắp nổ', 'nổ', 'dư âm'], f'meo_{e}.png', f'Mèo hệ {n}: 2 kỹ năng + 1 tuyệt kỹ')
