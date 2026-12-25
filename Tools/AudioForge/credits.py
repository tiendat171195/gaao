"""credits.py — viết Docs/AUDIO_CREDITS.md: mỗi tiếng trong game lấy từ mẫu nào, của ai, giấy phép gì.

    AUDIO_WORK=<thư mục làm việc> python credits.py

Đọc AUDIO_WORK/sfx/used.json (build.py ghi) và wiki_sources.json (bản thu từ Wikimedia Commons).
"""
import json, os, re, sys, urllib.parse
W = os.environ['AUDIO_WORK'].rstrip('/')
HERE = os.path.dirname(os.path.abspath(__file__)); REPO = os.path.join(HERE, '..', '..')
used = json.load(open(W + '/sfx/used.json')); wiki = json.load(open(HERE + '/wiki_sources.json'))
FREE = ('CC0', 'Public domain')
ids = [re.sub(r'_\d+\.ogg$', '', f) for d in ('Sfx', 'Stinger') for f in os.listdir(f'{REPO}/Assets/PawAI/Resources/Audio/{d}') if f.endswith('.ogg')]
ids = sorted(set(ids)); loops = sorted(f[:-4] for f in os.listdir(f'{REPO}/Assets/PawAI/Resources/Audio/Loop') if f.endswith('.ogg'))
PACK = {'k': 'Kenney', 'oga': 'OpenGameArt', 'fs': 'Freesound', 'f': 'Fast Motion', 'w': 'Wubble', 'sf': 'MuseScore', 'wm': 'Commons'}
def names(keys):
    g = {}
    for k in keys: a, b = k.split(':', 1); g.setdefault(PACK[a], []).append(b.replace('drum:0', 'trống').replace('0:', 'nhạc cụ '))
    return '; '.join(f'{p}: {", ".join(sorted(v))}' for p, v in sorted(g.items())) or 'dựng bằng máy (không dùng mẫu)'
wm = sorted({k[3:] for v in used.values() for k in v if k.startswith('wm:')}); bad = []
o = ['# Nguồn âm thanh', '',
     'File này do `Tools/AudioForge/credits.py` viết ra, đừng sửa tay. Mọi mẫu đều được dùng trong game bán tiền và **không bắt buộc ghi công** trong game; ghi ở đây để biết nguồn.', '',
     '## Kho mẫu', '', '| Kho | Giấy phép | Dùng cho |', '|---|---|---|',
     '| Gói npm [`game-sound-effects`](https://www.npmjs.com/package/game-sound-effects) 0.2.5: 606 tiếng của [Kenney](https://kenney.nl), phần còn lại từ các tác giả trên OpenGameArt và Freesound | CC0 1.0 | bước chân, va chạm, nước, lửa, chim, thú |',
     '| Gói npm [`@fastmotion/sfx`](https://www.npmjs.com/package/@fastmotion/sfx) 0.7.0 | CC0 1.0 (tiếng), MIT (mã) | gió vút, lấp lánh, cú đập |',
     '| Gói npm [`@wubbleai/community-sfx`](https://www.npmjs.com/package/@wubbleai/community-sfx) 0.1.0 | CC0 1.0 | nút bấm |',
     '| Bộ nhạc cụ MuseScore_General (gói Debian `musescore-general-soundfont-lossless`) | MIT | mọi bản nhạc, nốt báo, đoạn thắng / thua |',
     '| [Wikimedia Commons](https://commons.wikimedia.org) (từng bản ở bảng dưới) | CC0 hoặc phạm vi công cộng | tiếng mèo, cu gáy, cú |', '',
     '**Nhạc nền** (Garden, GardenNight, Walk, Battle, Hunt, Boss) và các đoạn BossIn, Evolve, Fight, Lose, Win: tự soạn cho game trong `Tools/AudioForge/music/` và `sfx/r_stinger.py`, không lấy giai điệu của ai.', '',
     '## Bản thu từ Wikimedia Commons', '', '| Bản thu | Tác giả | Giấy phép | Dùng cho |', '|---|---|---|---|']
for f in wm:
    i = wiki.get(f); lic = [x for x in (i or {}).get('lic', []) if x in FREE]
    if not lic: bad.append(f); continue
    use = sorted(k.replace('L_', '') for k, v in used.items() if 'wm:' + f in v); url = 'https://commons.wikimedia.org/wiki/' + urllib.parse.quote(i['file'].replace(' ', '_'), safe=':_(),')
    o.append(f"| [{i['file'][5:].replace('_', ' ')}]({url}) | {i['aut']} | {lic[0].replace('Public domain', 'Phạm vi công cộng')} | {', '.join(use)} |")
miss = [i for i in ids if i not in used] + [i for i in loops if 'L_' + i not in used]
o += ['', '## Từng tiếng', '', '| Tiếng | Mẫu |', '|---|---|'] + [f'| {i} | {names(used.get(i, []))} |' for i in ids] + [f'| Loop/{i} | {names(used.get("L_" + i, []))} |' for i in loops]
open(REPO + '/Docs/AUDIO_CREDITS.md', 'w').write('\n'.join(o) + '\n'); print(len(ids), 'tiếng,', len(loops), 'vòng lặp,', len(wm), 'bản thu Commons')
if bad: print('CHƯA RÕ GIẤY PHÉP:', bad); sys.exit(1)
if miss: print('chưa ghi nguồn (coi là dựng bằng máy):', miss)
