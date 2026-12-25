"""Tiếng mèo: cắt từ bản thu mèo thật (Wikimedia Commons: CC0 / phạm vi công cộng), khử ồn nền, chỉnh cao độ nhẹ."""
from lib import *; import lib
REC={}
def rec(n,t,maxd=None,room=.05,rs=.35):
    def d(f): REC[n]=(f,t,maxd,room,rs); return f
    return d
_W={}
def wm(k):   # bản gốc -> mono 44.1 kHz
    if k not in _W:
        p=sorted(glob.glob(B+'web/raw/'+k+'*'))[0]
        o=subprocess.run(['ffmpeg','-v','error','-i',p,'-ac','1','-ar',str(R),'-f','f32le','-'],capture_output=True).stdout; _W[k]=(np.frombuffer(o,np.float32).astype(np.float64),os.path.basename(p))
    x,n=_W[k]; USED.setdefault(lib._now[0],set()).add('wm:'+n); return x
def clean(x,q=15,over=2.2,floor=.03,nr=None):
    """khử ồn nền: so từng dải tần với mức nền của chính bản thu"""
    N=2048; f,t,Z=signal.stft(x,R,nperseg=N,noverlap=N*3//4); A=np.abs(Z)
    n=np.percentile(A if nr is None else A[:,(t>nr[0])&(t<nr[1])],q if nr is None else 60,axis=1)[:,None]; g=np.clip(1-(over*n/np.maximum(A,1e-12))**1.5,floor,1)
    from scipy.ndimage import uniform_filter; g=uniform_filter(g,(3,3)); return signal.istft(Z*g,R,nperseg=N,noverlap=N*3//4)[1][:len(x)]
_K={}
def cut(k,s,d,p=1.0,hp=260,fi=.012,fo=.06,air=0,lp=0,**c):
    key=(k,tuple(sorted(c.items())))
    x=wm(k)
    if key not in _K: _K[key]=clean(x,**c)
    x=_K[key][int(s*R):int((s+d)*R)]; x=signal.sosfiltfilt(signal.butter(3,hp,'highpass',fs=R,output='sos'),x)
    if air:   # bản thu chỉ tới 4 kHz: dựng thêm hoạ âm trên cho đỡ như nghe qua điện thoại
        b=signal.sosfiltfilt(signal.butter(4,[1500,3700],'bandpass',fs=R,output='sos'),x); h=signal.sosfiltfilt(signal.butter(4,[3700,7400],'bandpass',fs=R,output='sos'),np.abs(b)*np.sign(b)*np.abs(b)/max(1e-9,np.abs(b).max())+np.abs(b)); x=x+air*h
    x=pitch(x,p); x=x/max(1e-9,np.abs(x).max())
    if lp: x=filt(x,lp=lp)
    return env(x,fi,fo)
def bend(x,f0=((0,1),(1,1)),t=1.0,form=1.0,breath=0.0):
    """uốn cao độ theo đường (0..1 của tiếng), kéo dài t lần, giữ nguyên vòm miệng (form), thêm hơi thở"""
    import pyworld as pw
    x=np.ascontiguousarray(x); f,tt=pw.harvest(x,R,f0_floor=170,f0_ceil=1300,frame_period=4); f=pw.stonemask(x,f,tt,R); sp=pw.cheaptrick(x,f,tt,R,f0_floor=170); ap=pw.d4c(x,f,tt,R,fft_size=(sp.shape[1]-1)*2)
    n=len(f); m=int(n*t); i=np.linspace(0,n-1,m); u=np.linspace(0,1,m); near=np.round(i).astype(int); lo=np.floor(i).astype(int); hi=np.minimum(lo+1,n-1); w=(i-lo)[:,None]
    f=f[near]*np.interp(u,[a for a,_ in f0],[b for _,b in f0]); sp=np.exp((1-w)*np.log(sp[lo]+1e-16)+w*np.log(sp[hi]+1e-16)); ap=(1-w)*ap[lo]+w*ap[hi]
    if form!=1: k=np.minimum(np.arange(sp.shape[1])/form,sp.shape[1]-1); a=np.floor(k).astype(int); b=np.minimum(a+1,sp.shape[1]-1); z=k-a; sp=sp[:,a]*(1-z)+sp[:,b]*z
    if breath: ap=np.clip(ap+breath*np.linspace(.3,1,ap.shape[1])[None],0,1)
    y=pw.synthesize(f,np.ascontiguousarray(sp),np.ascontiguousarray(ap),R,4); return y/max(1e-9,np.abs(y).max())
def at(x,t=0,g=0): return (t,x*10**(g/20))
N='NoTrip'; G='GettingOut'; P='Meow_of_a_p'; T='Tomcat_calling'; U='Gurren'; K='2015'; S='Meow_of_a_S'; H='Cat_hiss'; W='Whiskers'
def roll(x,hz=23,deep=.5,seed=1):   # rung "prrr" của tiếng gù
    g=np.random.default_rng(seed); n=len(x); ph=np.cumsum(hz*(1+.08*np.interp(np.arange(n),np.linspace(0,n,8),g.normal(size=8))))/R; return x*(1-deep+deep*(.5+.5*np.cos(2*np.pi*ph)))
def hush(x,spans,lo=3000,hi=7000,db=-26):   # bỏ tiếng động lạ lẫn vào: hạ riêng dải đó ở đúng lúc đó
    b=signal.sosfiltfilt(signal.butter(4,[lo,hi],'bandpass',fs=R,output='sos'),x); t=np.arange(len(x))/R; m=np.zeros(len(x))
    for a,c in spans: m=np.maximum(m,np.clip(np.minimum((t-a)/.02+1,(c-t)/.02+1),0,1))
    return x-b*m*(1-10**(db/20))
def purr(s,d,p=1.0): return cut(W,s,d,p,hp=60,fi=.08,fo=.15,q=5,over=1.0,floor=.4)

@rec('CatMeow',-17,1.05)
def _(): return [[at(cut(N,2.66,.86))],[at(cut(N,3.86,.92,1.04))],[at(cut(N,.5,.84,1.08))],[at(cut(P,6.68,.9,1.02,air=.5))],[at(cut(P,.28,1.25,1.1,air=.5,fo=.15))]]
@rec('CatMew',-17,.7)
def _(): return [[at(cut(N,3.9,.84,1.36,fo=.09))],[at(cut(N,.5,.84,1.27,fo=.1))],[at(cut(N,2.66,.84,1.25,fo=.1))],[at(cut(G,7.92,.95,1.34,air=.5,fo=.15))]]
@rec('CatTrill',-18,.85)
def _():
    u=lambda s,d,p=1.0,hz=23,k=1,deep=.18: roll(cut(U,s,d,p,hp=380,air=.8),hz,deep,k)
    return [[at(u(19.56,.36))],[at(u(22.42,.55,1.0,22,2))],[at(u(19.56,.3,1.04,25,3),0,-2),at(cut(N,3.92,.7,1.22,fi=.05,fo=.1),.2,-1)],[at(u(22.42,.3,1.05,24,4),0,-2),at(cut(N,.54,.6,1.14,fi=.05,fo=.12),.21,-1)]]
@rec('CatChirp',-19,.4)
def _():
    u=lambda s,d,p,k: roll(cut(U,s,d,p,hp=380,air=.8),26,.18,k)
    return [[at(u(9.93,.16,1.05,1))],[at(u(19.58,.24,1.18,2))],[at(u(22.72,.24,1.14,3))],[at(u(9.93,.15,1.12,4),0,-2),at(u(9.93,.15,1.24,5),.15)]]
@rec('CatMeowAsk',-18,1.0)
def _():
    up=((0,.97),(.45,1),(1,1.16))
    return [[at(bend(cut(N,3.88,.84,.98),((0,.96),(.5,1),(1,1.3)),.95))],[at(bend(cut(N,7.5,.6),up,1.1))],[at(bend(cut(N,.5,.84,1.05),((0,.96),(.55,1),(1,1.24)),.92))]]
@rec('CatMewSad',-20,1.5)
def _(): return [[at(cut(P,.28,1.25,1.05,air=.4))],[at(cut(G,7.92,1.25,1.08,air=.4))],[at(cut(P,6.68,.92,.9,air=.4,fo=.2))]]
@rec('CatYawn',-22,1.7,.08)
def _():
    c=((0,.8),(.25,1.12),(.6,1.0),(1,.55)); out=[]
    for x,t in ((cut(P,3.62,1.05,air=.3),1.35),(cut(N,2.68,.82),1.7)):
        y=bend(x,c,t,.92,.45); u=np.linspace(0,1,len(y)); y=y*np.interp(u,[0,.2,.55,1],[.25,1,.8,.12]); g=np.random.default_rng(len(y)).normal(size=len(y)); g=filt(filt(g,hp=900),lp=3200); g/=np.abs(g).max(); y=y+g*.13*np.interp(u,[0,.15,.4,.75,1],[0,.7,.5,1,0]); out.append([at(filt(y,lp=6500))])
    return out
@rec('CatMrr',-21,1.2)
def _(): return [[at(cut(U,22.42,.55,.86,hp=300,air=.3),.1,-1),at(purr(5.75,.95),0,-6)],[at(cut(U,19.56,.36,.84,hp=300,air=.3),.12,-1),at(purr(7.55,.95),0,-6)],[at(cut(U,9.93,.16,.84,hp=300,air=.3),.05,-3),at(cut(U,19.58,.3,.9,hp=300,air=.3),.24,-1),at(purr(3.95,1.05),0,-6)]]
def og(k,s,d,p=1.0,hp=110,fi=.03,fo=.18):   # tiếng gầm gừ thật trong kho CC0
    USED.setdefault(lib._now[0],set()).add(k); x=clean(load(k),q=8,over=1.8,floor=.03)[int(s*R):int((s+d)*R)]; x=signal.sosfiltfilt(signal.butter(3,hp,'highpass',fs=R,output='sos'),x); x=pitch(x,p); return env(x/np.abs(x).max(),fi,fo)
@rec('CatGrumble',-20,1.5)
def _(): return [[at(og('oga:cat-3',.1,1.45,1.12))],[at(og('oga:cat-2',0,.95,.96))],[at(og('oga:cat-3',.45,.95,1.28))]]
@rec('CatRefuse',-19,.8)
def _():
    dn=((0,1.08),(.25,1.0),(1,.68)); return [[at(cut(S,.24,.82,1.05,hp=220,lp=6500,fo=.2))],[at(bend(cut(N,.5,.8),dn,.8,.95))],[at(bend(cut(N,3.9,.8),dn,.75,.95))]]
def hiss(s,d,p=1,**k): return cut(H,s,d,p,hp=500,nr=(.1,.6),over=1.2,floor=.05,**k)
@rec('CatAttack',-16,.6)
def _():   # "meo!" gắt, lẫn tiếng phì
    up=((0,1.1),(.3,1.25),(1,.95)); m=lambda s,p=1,t=.6: env(bend(cut(N,s,.7,p),up,t),.004,.08)
    return [[at(m(3.94)),at(hiss(1.36,.3,1.1,fo=.2),.1,-10)],[at(cut(N,3.94,.6,1.25,fo=.1)),at(hiss(1.4,.3,1.2,fo=.2),.12,-13)],[at(m(.56,1.02,.62)),at(hiss(1.36,.3,1.15,fo=.2),.08,-11)],[at(hiss(1.34,.5,1.08,fo=.28))]]
@rec('CatHurt',-17,.55)
def _(): return [[at(env(cut(N,3.96,.66,1.4),.004,.12))],[at(env(cut(N,.56,.66,1.4),.004,.12))],[at(env(cut(N,3.96,.62,1.25),.004,.12))]]
@rec('CatYowl',-16,1.9,.14,.9)
def _(): return [[at(hush(cut(T,4.02,1.8,over=2.6,floor=.01,fo=.3,air=.3),[(1.68,1.85)]))],[at(hush(cut(T,8.12,1.95,1.05,over=2.6,floor=.01,fo=.3,air=.3),[(.22,.31),(1.3,1.38)]))]]

def loop_purr():
    """các nhịp hít + thở ra của bản thu, san cho nhịp nào cũng nghe rõ, nối vòng"""
    from r_amb import loop,flat
    x=clean(wm(W),q=5,over=1.0,floor=.4); a=x[int(3.42*R):int(9.35*R)]; a=flat(filt(a,hp=95,shelf=3),.6,.35); return loop(a,5.35,.45)
if __name__=='__main__':
    lib._now[0]='L_Purr'; x=loop_purr()
    for _ in range(3): x=x*10**((-23-eng.lufs(np.tile(x,3)[:,None]))/20); x=lim(x)
    sf.write(B+'sfx/out/L_Purr.wav',x,R,subtype='PCM_16'); print(f'{len(x)/R:.2f}s',20*np.log10(np.abs(x).max()))
    import json; J=B+'sfx/used.json'; u=json.load(open(J)); u.update({k:sorted(v) for k,v in USED.items()}); json.dump(u,open(J,'w'),indent=0)
