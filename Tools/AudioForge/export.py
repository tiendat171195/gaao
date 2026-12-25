"""Đưa tiếng đã dựng (WAV) vào game: nén OGG vào Assets/PawAI/Resources/Audio và ghi số bản thu vào SoundBank.cs.

    AUDIO_WORK=<thư mục làm việc> python export.py        # AUDIO_WORK/sfx/out/*.wav, AUDIO_WORK/mus/out/*.wav

File cũ không còn bản WAV tương ứng thì xoá, nên thư mục trong game luôn khớp bảng tiếng.
"""
import glob, os, re, subprocess
from concurrent.futures import ThreadPoolExecutor

W = os.environ['AUDIO_WORK']
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
AUDIO, BANK = ROOT + '/Assets/PawAI/Resources/Audio/', ROOT + '/Assets/PawAI/Scripts/Core/Audio/SoundBank.cs'


def ogg(job):
    src, dst, ch, q = job
    os.makedirs(os.path.dirname(dst), exist_ok=True)
    subprocess.run(['ffmpeg', '-v', 'error', '-y', '-i', src, '-map_metadata', '-1', '-fflags', '+bitexact', '-flags:a', '+bitexact',
                    '-ac', str(ch), '-ar', '44100', '-c:a', 'libvorbis', '-q:a', str(q), dst], check=True)
    return dst


def main():
    code = open(BANK, encoding='utf-8').read()
    table = dict(re.findall(r'\(SoundId\.(\w+), (\d+)\)', code))
    sting = set(re.findall(r'SoundId\.(\w+), \d+', re.search(r'Add\(SoundBus\.Stinger.*?;', code, re.S).group(0)))
    loops = [x.strip() for x in re.search(r'enum LoopId\s*\{(.*?)\}', re.sub(r'//.*', '', code), re.S).group(1).split(',') if x.strip()]
    music = [x.strip() for x in re.search(r'enum MusicId\s*\{(.*?)\}', re.sub(r'//.*', '', code), re.S).group(1).split(',') if x.strip() and 'None' not in x]
    jobs, missing = [], []
    for name in table:
        n = 0
        while os.path.exists(f'{W}/sfx/out/{name}_{n}.wav'):
            jobs.append((f'{W}/sfx/out/{name}_{n}.wav', AUDIO + ('Stinger/' if name in sting else 'Sfx/') + f'{name}_{n}.ogg', 2 if name in sting else 1, 5))
            n += 1
        if n == 0:
            missing.append(name)
        code = re.sub(rf'\(SoundId\.{name}, \d+\)', f'(SoundId.{name}, {max(1, n)})', code)
    for name in loops:
        p = f'{W}/sfx/out/L_{name}.wav'
        (jobs.append((p, AUDIO + f'Loop/{name}.ogg', 1, 5)) if os.path.exists(p) else missing.append('Loop/' + name))
    for name in music:
        p = f'{W}/mus/out/{name}.wav'
        (jobs.append((p, AUDIO + f'Music/{name}.ogg', 2, 3.5)) if os.path.exists(p) else missing.append('Music/' + name))
    with ThreadPoolExecutor(4) as ex:
        done = set(ex.map(ogg, jobs))
    for old in glob.glob(AUDIO + '*/*.ogg'):
        if old not in done:
            os.remove(old)
    open(BANK, 'w', encoding='utf-8').write(code)
    size = {d: sum(os.path.getsize(p) for p in glob.glob(AUDIO + d + '/*.ogg')) / 1e6 for d in ('Sfx', 'Stinger', 'Loop', 'Music')}
    print(len(done), 'file', {k: round(v, 2) for k, v in size.items()}, 'MB · thiếu:', missing or 'không')


if __name__ == '__main__':
    main()
