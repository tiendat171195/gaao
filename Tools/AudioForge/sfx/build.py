"""build.py <mô-đun,...> [Tên...]: dựng tiếng động ra AUDIO_WORK/sfx/out/*.wav; ghi nguồn từng tiếng vào AUDIO_WORK/sfx/used.json."""
import sys,importlib,os
from lib import *; import lib
from concurrent.futures import ProcessPoolExecutor
SNAP={'Gulp','LapOne','SplashSmall','StepWater','Swallow'}
OUT=B+'sfx/out'; os.makedirs(OUT,exist_ok=True)
def one(a):
    mod,name=a; m=importlib.import_module(mod); f,t,maxd,room,rs=m.REC[name]; lib._now[0]=name; r=[]
    for i,v in enumerate(f()):
        x=v if isinstance(v,np.ndarray) else mixl(v,room,rs)
        x=fin(x,t,maxd=maxd,snap=name in SNAP); p=f'{OUT}/{name}_{i}.wav'; sf.write(p,x,R,subtype='PCM_16'); r.append((len(x)/R,loud(x),20*np.log10(np.abs(x).max())))
    return name,r,sorted(lib.USED.get(name,[]))
if __name__=='__main__':
    mods=sys.argv[1].split(','); only=set(sys.argv[2:]); jobs=[(m,n) for m in mods for n in importlib.import_module(m).REC if not only or n in only]
    import json; J=OUT+'/../used.json'; used=json.load(open(J)) if os.path.exists(J) else {}
    for m,n in jobs:
        for p in glob.glob(f'{OUT}/{n}_*.wav'): os.remove(p)
    with ProcessPoolExecutor(4) as ex:
        for n,r,u in ex.map(one,jobs): used[n]=u; print(n,' '.join(f'{d:.2f}s/{l:.0f}/{p:.0f}' for d,l,p in r))
    json.dump(used,open(J,'w'),indent=0)
