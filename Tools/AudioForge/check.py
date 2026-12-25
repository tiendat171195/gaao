"""Đo mọi file âm thanh đang nằm trong game (máy không có tai, nên đo trên sóng âm): python check.py
 * không câm, không vỡ tiếng; đầu tiếng kêu ngay (phản hồi chạm không trễ), cuối tiếng tắt êm;
 * các bản thu của cùng 1 tiếng to ngang nhau;
 * tiếng lặp và nhạc nền nối vòng không 'bụp', không hụt tiếng ở chỗ nối;
 * loa điện thoại gần như câm dưới 150 Hz: tiếng nào cũng phải còn nghe được khi bỏ phần trầm đó.
"""
import collections, glob, os, re, subprocess, sys
from concurrent.futures import ProcessPoolExecutor
import numpy as np
from scipy import signal

A = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..')) + '/Assets/PawAI/Resources/Audio/'
R = 44100
HP = signal.butter(2, 150, 'highpass', fs=R, output='sos')


def load(p):
    ch = int(subprocess.run(['ffprobe', '-v', 'error', '-show_entries', 'stream=channels', '-of', 'csv=p=0', p], capture_output=True, text=True).stdout)
    x = np.frombuffer(subprocess.run(['ffmpeg', '-v', 'error', '-i', p, '-f', 'f32le', '-'], capture_output=True).stdout, np.float32)
    return x.reshape(-1, ch).astype(np.float64)


def db(v):
    return 20 * np.log10(max(1e-9, v))


def rms(x):
    return np.sqrt((x ** 2).mean()) if len(x) else 0


def loudest(x, w=.1):   # chỗ to nhất, cửa sổ 0,1 giây
    e = np.concatenate([(x ** 2).mean(1), np.zeros(int(w * R))])
    c = np.cumsum(np.insert(e, 0, 0)); n = int(w * R)
    return np.sqrt(((c[n:] - c[:-n]) / n).max())


def one(p):
    x = load(p); kind, name = p[len(A):].split('/'); name = name[:-4]; bad = []
    peak = np.abs(x).max(); loud = loudest(x)
    if peak < .02: bad.append('gần như câm')
    if (np.abs(x) > .999).sum() > 3: bad.append('vỡ tiếng')
    if abs(x.mean()) > .01: bad.append('lệch trục')
    kept = rms(signal.sosfilt(HP, x, axis=0)) / max(1e-9, rms(x))
    if kept < .35: bad.append(f'loa điện thoại chỉ còn {kept:.2f}')
    if kind in ('Sfx', 'Stinger'):
        on = np.nonzero(np.abs(x).max(1) > peak * .08)[0][0] / R
        slow = re.match(r'(Breeze|Sigh|Sniff|StrokeFur|LieDown|Shuffle|WaterStir|WaterPour|Cat|UltCharge|Rake|Rumble|Owl|Dove|Bird|Shake|Evolve|DarkWhoosh|MonsterRoar|Throw|Creak|Wh|RageFull|Pecker|Bush|Lamp|JumpUp)', name)
        if on > (.25 if slow else .045): bad.append(f'kêu trễ {on * 1000:.0f} ms')
        if db(np.abs(x[-int(.004 * R):]).max() / peak) > -30: bad.append('cuối tiếng bị cụt')
    else:
        n = int(.03 * R); y = np.concatenate([x[-n:], x[:n]]); step = np.abs(np.diff(x, axis=0)).max()
        if np.abs(x[0] - x[-1]).max() > step * 1.05 + 1e-4: bad.append('nối vòng gãy')
        w = int(.25 * R); a, b, mid = rms(x[-w:]), rms(x[:w]), rms(x)
        if kind == 'Loop' and name not in ('Sleep', 'Purr') and min(a, b) < mid * .3: bad.append('hụt tiếng ở chỗ nối')
    return kind, name, db(peak), db(loud), len(x) / R, bad


if __name__ == '__main__':
    files = sorted(glob.glob(A + '*/*.ogg')); fail = 0; takes = collections.defaultdict(list)
    with ProcessPoolExecutor(4) as ex:
        for kind, name, peak, loud, sec, bad in ex.map(one, files, chunksize=8):
            if kind == 'Sfx': takes[name.rsplit('_', 1)[0]].append(loud)
            if '-v' in sys.argv or bad: print(f'{kind}/{name:16s} {sec:6.2f}s đỉnh {peak:6.1f} to {loud:6.1f}', '· '.join(bad))
            fail += bool(bad)
    for n, l in takes.items():
        if max(l) - min(l) > 6: print(f'{n}: các bản to nhỏ lệch {max(l) - min(l):.1f} dB'); fail += 1
    print(len(files), 'file —', 'ĐẠT' if not fail else f'{fail} chỗ cần xem'); sys.exit(1 if fail else 0)
