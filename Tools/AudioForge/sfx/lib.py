"""Bàn trộn tiếng động: lấy lớp từ kho mẫu (AUDIO_WORK), cắt, lọc, chồng lớp, san độ to."""
import os,sys,glob,subprocess,hashlib,numpy as np,soundfile as sf
sys.path.insert(0,os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','music'))
import eng
from scipy import signal
R=44100; B=os.environ['AUDIO_WORK'].rstrip('/')+'/'
IDX={}
def _add(pat,pre=''):
    for p in glob.glob(B+pat,recursive=True):
        k=pre+os.path.splitext(os.path.basename(p))[0]; IDX.setdefault(k,p)
_add('npm/game-sound-effects/package/public/sounds/opengameart/*.mp3','oga:'); _add('npm/game-sound-effects/package/public/sounds/freesound/*.mp3','fs:')
for d in ('impact-sounds','rpg-audio','interface-sounds','ui-audio','casino-audio','digital-audio','sci-fi-sounds','music-jingles'): _add(f'npm/game-sound-effects/package/public/sounds/{d}/*.mp3','k:')
_add('npm/_fastmotion_sfx/package/sounds/**/*.flac','f:')
for d in ('organic','soft','zen','dreamy','glass','rubber'): _add(f'npm/_wubbleai_community-sfx/package/catalog/sounds/{d}/*.ogg',f'w:{d}/')
_C={}
USED={}
def load(k):
    if k not in _C:
        x,r=sf.read(IDX[k],dtype='float32',always_2d=True); x=x.mean(1).astype(np.float64)
        if r!=R: x=signal.resample_poly(x,R,r)
        _C[k]=x/max(1e-6,np.abs(x).max())
    return _C[k]
def pitch(x,p):
    if abs(p-1)<1e-3: return x
    n=int(len(x)/p); 
    if p>1: x=signal.sosfiltfilt(signal.butter(6,.45/p*R*.98,'lowpass',fs=R,output='sos'),x)
    return np.interp(np.arange(n)*p,np.arange(len(x)),x)
def env(x,fi=.002,fo=.02):
    a=int(fi*R); b=int(fo*R); x=x.copy()
    if a>0: a=min(a,len(x)); x[:a]*=np.sin(np.linspace(0,np.pi/2,a))**2
    if b>0: b=min(b,len(x)); x[-b:]*=np.cos(np.linspace(0,np.pi/2,b))**2
    return x
def filt(x,hp=0,lp=0,shelf=0):
    if hp: x=signal.sosfilt(signal.butter(2,hp,'highpass',fs=R,output='sos'),x)
    if lp: x=signal.sosfilt(signal.butter(2,lp,'lowpass',fs=R,output='sos'),x)
    if shelf: x=x+signal.sosfilt(signal.butter(1,3000,'highpass',fs=R,output='sos'),x)*(10**(shelf/20)-1)
    return x
def onset(x,thr=.05):
    i=np.argmax(np.abs(x)>thr*np.abs(x).max()); return max(0,i-int(.002*R))
def L(src,at=0,s=None,d=None,g=0,p=1.0,hp=0,lp=0,fi=.002,fo=.03,rev=False,shelf=0,cur=None):
    """1 lớp: cắt [s,s+d] của nguồn, đổi cao độ p, lọc, to nhỏ g dB; đỉnh lớp = 1 trước khi nhân g"""
    if isinstance(src,str): x=load(src); USED.setdefault(_now[0],set()).add(src)
    else: x=src
    i=onset(x) if s is None else int(s*R); x=x[i:] if d is None else x[i:i+int(d*R*p)]
    if rev: x=x[::-1]
    x=filt(pitch(x,p),hp,lp,shelf); x=x/max(1e-6,np.abs(x).max())
    if cur is not None:   # đường bao: [(t,mức)...]
        t=np.arange(len(x))/R; x=x*np.interp(t,[c[0] for c in cur],[c[1] for c in cur])
    x=env(x,fi,fo)*10**(g/20); return (at,x)
_now=['']
def inst(notes,prog,bank=0,drum=False,tail=1.6,bpm=60):
    """notes: [(giây, dài, nốt|chuỗi, lực)] -> mono"""
    s=eng.Song(60,1,num=1,tail=0); s.bars=1; s.num=1
    end=max(a+b for a,b,_,_ in notes)+tail; s.bars=1; s.num=1; s.length=lambda: end
    t=s.t('i',prog,bank=bank,drum=drum,hum=0,hv=0)
    for a,b,c,v in notes: t.add(a,b,eng.n(c) if isinstance(c,str) else c,v)
    d=B+'mus/cache'; os.makedirs(d,exist_ok=True); x=eng._render(s,t,d); USED.setdefault(_now[0],set()).add(f'sf:{"drum" if drum else bank}:{prog}')
    x=x.mean(1).astype(np.float64); return x/max(1e-6,np.abs(x).max())
def mixl(layers,room=0,rs=.5,rb=5000):
    n=max(int(a*R)+len(x) for a,x in layers); y=np.zeros(n+(int(rs*1.2*R) if room else 0))
    for a,x in layers: y[int(a*R):int(a*R)+len(x)]+=x
    if room:
        h=eng.ir(rs,rb,seed=9,pre=.008).mean(1); h/=np.sqrt((h**2).sum()); w=signal.fftconvolve(y,h)[:len(y)]; y=y+room*w
    return y
_kw=signal.butter(2,70,'highpass',fs=R,output='sos'); _ks=signal.butter(1,1700,'highpass',fs=R,output='sos')
def loud(x,win=.1):
    if x.ndim>1: x=np.sqrt((x**2).mean(1))
    b=signal.sosfilt(_kw,x); b=b+signal.sosfilt(_ks,b)*.58; e=np.concatenate([b**2,np.zeros(int(win*R))]); c=np.cumsum(np.insert(e,0,0)); w=int(win*R)
    return 10*np.log10(((c[w:]-c[:-w])/w).max()+1e-12)
def lim(x,ceil=.88):
    from scipy.ndimage import minimum_filter1d,uniform_filter1d
    a=np.abs(x) if x.ndim==1 else np.abs(x).max(1); g=np.minimum(1,ceil/np.maximum(a,1e-9)); w=int(.0025*R)|1
    g=uniform_filter1d(minimum_filter1d(g,w),w); return x*(g if x.ndim==1 else g[:,None])
def fin(x,target,trim=-58,maxd=None,hp=35,snap=False):
    x=filt(x,hp=hp) if x.ndim==1 else signal.sosfilt(signal.butter(2,hp,'highpass',fs=R,output='sos'),x,axis=0)
    a=np.abs(x) if x.ndim==1 else np.abs(x).max(1); m=a.max(); on=np.nonzero(a>m*10**(trim/20))[0]; x=x[max(0,on[0]-int(.001*R)):on[-1]+1]
    a=np.abs(x) if x.ndim==1 else np.abs(x).max(1); i=np.nonzero(a>.08*a.max())[0][0]   # tiếng phản hồi: kêu ngay
    if snap and i>int(.02*R): x=x[i-int(.008*R):].copy(); k=int(.006*R); x[:k]=(x[:k].T*np.linspace(0,1,k)).T
    if maxd and len(x)>maxd*R: x=x[:int(maxd*R)]
    b=min(len(x)//3,int(.03*R)); f=np.cos(np.linspace(0,np.pi/2,b))**2; x[-b:]=x[-b:]*(f if x.ndim==1 else f[:,None])
    for _ in range(3): x=x*10**((target-loud(x))/20); x=lim(x)
    return x
