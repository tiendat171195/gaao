"""Máy soạn nhạc: nốt viết tay -> MIDI từng bè -> fluidsynth (mẫu nhạc cụ thật) -> trộn, vang, vòng lặp khít."""
import os, re, subprocess, hashlib, random, tempfile
import numpy as np, soundfile as sf, mido
from concurrent.futures import ThreadPoolExecutor
from scipy import signal
R=44100
W=os.environ['AUDIO_WORK'].rstrip('/')
SF=os.environ.get('AUDIO_SF2',W+'/MuseScore_General_Full.sf2')
NN={'C':0,'D':2,'E':4,'F':5,'G':7,'A':9,'B':11}
def n(s):
    m=re.match(r'^([A-G])([#b]*)(-?\d)$',s); return NN[m[1]]+m[2].count('#')-m[2].count('b')+12*(int(m[3])+1)
QUAL={'':(0,4,7),'m':(0,3,7),'7':(0,4,7,10),'maj7':(0,4,7,11),'m7':(0,3,7,10),'6':(0,4,7,9),'m6':(0,3,7,9),'9':(0,4,7,10,14),'m9':(0,3,7,10,14),
 'maj9':(0,4,7,11,14),'13':(0,4,10,14,21),'7sus':(0,5,7,10),'sus':(0,5,7),'dim':(0,3,6),'dim7':(0,3,6,9),'7b9':(0,4,7,10,13),'5':(0,7),'add9':(0,4,7,14),'69':(0,4,7,9,14),'m7b5':(0,3,6,10)}
def chord(s):
    """-> (bass pc, root pc, [pc...])"""
    b=None
    if '/' in s: s,b=s.split('/')
    m=re.match(r'^([A-G][#b]?)(.*)$',s); r=(NN[m[1][0]]+(m[1].count('#')-m[1].count('b')))%12
    pcs=[(r+x)%12 for x in QUAL[m[2]]]
    bp=r if b is None else (NN[b[0]]+b.count('#')-b[1:].count('b'))%12
    return bp,r,pcs
def voice(pcs,lo,hi,k,prev=None,rootless=False):
    """k nốt trong [lo,hi], gần thế bấm trước nhất"""
    p=list(dict.fromkeys(pcs))
    if rootless and len(p)>k: p=p[1:]
    if len(p)>k: p=[p[0]] + p[1:] ; 
    while len(p)>k:
        p.remove(p[2] if len(p)>3 else p[-1])   # bỏ quãng 5 trước
    best=None; c=(lo+hi)/2 if not prev else sum(prev)/len(prev)
    import itertools
    opts=[[x for x in range(lo,hi+1) if x%12==q] for q in p]
    for comb in itertools.product(*opts):
        v=sorted(comb)
        if len(set(v))<len(v): continue
        while len(v)<k: 
            e=[x for x in range(lo,hi+1) if x%12 in p and x not in v]
            if not e: break
            v=sorted(v+[min(e,key=lambda x:abs(x-c))])
        if any(b-a>12 for a,b in zip(v,v[1:])): continue
        s=abs(sum(v)/len(v)-c)+0.25*(v[-1]-v[0])/len(v)+(0.0 if not prev else 0.35*sum(min(abs(x-y) for y in prev) for x in v))
        if any(b-a==1 for a,b in zip(v,v[1:])): s+=1.5
        if best is None or s<best[0]: best=(s,v)
    return best[1]
class Tr:
    def __init__(s,name,prog,bank=0,lvl=0.0,gain=None,pan=0.0,rev=.2,drum=False,hum=.008,hv=6,swing=None,hp=0,lp=0,shelf=0,width=1.0,expr=False,trans=0):
        s.__dict__.update(locals()); s.n=[]; s.cc=[]
    def add(s,beat,dur,p,v): s.n.append((beat,dur,p,v)); return s
class Song:
    def __init__(s,bpm,bars,num=4,swing=.5,seed=7,tail=6.0):
        s.bpm=bpm; s.bars=bars; s.num=num; s.swing=swing; s.tr={}; s.seed=seed; s.tail=tail
    def t(s,name,prog=None,**k):
        if name not in s.tr: s.tr[name]=Tr(name,prog,**k)
        return s.tr[name]
    def mel(s,tr,bar,txt,vel=80,legato=.95,trans=0,accent=6):
        """'C5/1.5 D5/.5 -/1' ; trường độ giữ nguyên nếu không ghi; '^' trước nốt = nhấn, '~' = nhẹ"""
        t=s.tr[tr]; b=bar*s.num; d=1.0
        for tok in txt.replace('|',' ').split():
            a=0
            if tok[0]=='^': a=12; tok=tok[1:]
            elif tok[0]=='~': a=-14; tok=tok[1:]
            q=tok.split('/')
            if len(q)>1: d=float(q[1])
            if q[0]!='-':
                on=(b%s.num); v=vel+a+(accent if on==0 else accent*.4 if on==s.num/2 else 0)
                for p in q[0].split('+'): t.add(b,d*legato,n(p)+trans,v)
            b+=d
        return b/s.num
    def beat_t(s,b):
        """nhịp -> giây, có swing nốt móc đơn"""
        f=b-np.floor(b); w=s.swing
        g=f/.5*w if f<.5 else w+(f-.5)/.5*(1-w)
        return (np.floor(b)+g)*60/s.bpm
    def length(s): return s.bars*s.num*60/s.bpm
def _render(song,t,outdir):
    rnd=random.Random(hashlib.md5((t.name+str(song.seed)).encode()).hexdigest())
    ch=9 if t.drum else 0
    ev=[]
    for (b,d,p,v) in t.n:
        t0=max(0,song.beat_t(b)+rnd.gauss(0,t.hum)); t1=song.beat_t(b+d)
        if t1<t0+.03: t1=t0+.03
        vv=int(max(1,min(127,v+rnd.gauss(0,t.hv))))
        ev.append((t0,1,p+t.trans,vv)); ev.append((t1,0,p+t.trans,0))
    ev+=[(song.beat_t(b),2,c,int(max(0,min(127,v)))) for b,c,v in t.cc]
    ev.sort(key=lambda e:(e[0],{0:0,2:1,1:2}[e[1]]))
    mf=mido.MidiFile(ticks_per_beat=1000); tr=mido.MidiTrack(); mf.tracks.append(tr); tr.append(mido.MetaMessage('set_tempo',tempo=500000))
    tr.append(mido.Message('control_change',channel=ch,control=0,value=0 if t.drum else t.bank)); tr.append(mido.Message('program_change',channel=ch,program=t.prog))
    for c,v in ((7,110),(11,127),(91,0),(93,0)): tr.append(mido.Message('control_change',channel=ch,control=c,value=v))
    last=0
    for e in ev:
        k=int(round(e[0]*2000)); dt=max(0,k-last); last=max(k,last)
        if e[1]==1: tr.append(mido.Message('note_on',channel=ch,note=int(e[2]),velocity=e[3],time=dt))
        elif e[1]==0: tr.append(mido.Message('note_off',channel=ch,note=int(e[2]),velocity=0,time=dt))
        else: tr.append(mido.Message('control_change',channel=ch,control=e[2],value=e[3],time=dt))
    end=int((song.length()+song.tail)*2000); tr.append(mido.MetaMessage('end_of_track',time=max(0,end-last)))
    key=hashlib.md5((repr([(m.dict() if not m.is_meta else str(m)) for m in tr])+str(t.bank)+SF).encode()).hexdigest()[:16]
    w=f'{outdir}/{key}.wav'
    if not os.path.exists(w):
        m=f'{outdir}/{key}.mid'; mf.save(m)
        subprocess.run(['fluidsynth','-ni','-q','-g','0.6','-r',str(R),'-O','float','-T','wav','-F',w+'.tmp','-o','synth.dynamic-sample-loading=1','-o','synth.reverb.active=0','-o','synth.chorus.active=0','-o','synth.polyphony=512',SF,m],check=True,stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL)
        os.replace(w+'.tmp',w)
    x,_=sf.read(w,dtype='float32',always_2d=True)
    return x if x.shape[1]==2 else np.repeat(x,2,1)
def ir(sec=1.8,bright=6500,seed=3,pre=.018,dens=1.0):
    """phản hồi phòng nhân tạo: phản xạ sớm + đuôi nhiễu tắt dần, âm cao tắt trước"""
    g=np.random.default_rng(seed); L=int(sec*1.25*R); t=np.arange(L)/R; out=np.zeros((L,2))
    for c in range(2):
        x=g.standard_normal(L); acc=np.zeros(L)
        for f0,f1,k in ((120,500,1.05),(500,2000,1.0),(2000,5000,.72),(5000,11000,.42)):
            sos=signal.butter(2,(f0,f1),'bandpass',fs=R,output='sos'); acc+=signal.sosfilt(sos,x)*10**(-3*t/(sec*k))*(1 if f1<=bright else .6)
        acc*=np.clip(t/.03,0,1)**.7; out[:,c]=acc
        for _ in range(9):
            i=int(g.uniform(.006,.06)*R); out[i,c]+=g.choice((-1,1))*g.uniform(1.0,2.2)*np.exp(-i/R*25)*6
    p=int(pre*R); out=np.vstack([np.zeros((p,2)),out]); return out/np.sqrt((out**2).sum(0).mean())
def eq(x,hp=0,lp=0,shelf=0):
    if hp: x=signal.sosfilt(signal.butter(2,hp,'highpass',fs=R,output='sos'),x,axis=0)
    if lp: x=signal.sosfilt(signal.butter(1,lp,'lowpass',fs=R,output='sos'),x,axis=0)
    if shelf:
        h=signal.sosfilt(signal.butter(1,3500,'highpass',fs=R,output='sos'),x,axis=0); x=x+h*(10**(shelf/20)-1)
    return x
def comp(x,thr=-16,ratio=2.0,att=.012,rel=.18,wrap=True):
    e=np.abs(x).max(1); 
    k=int(.003*R); e=np.maximum.reduceat(e,np.arange(0,len(e),k)); 
    seq=np.concatenate([e,e]) if wrap else e
    a=np.exp(-.003/att); r=np.exp(-.003/rel); y=np.zeros(len(seq)); s=0
    for i,v in enumerate(seq): s=(a if v>s else r)*s+(1-(a if v>s else r))*v; y[i]=s
    y=y[-len(e):]; db=20*np.log10(y+1e-6); g=np.where(db>thr,(thr-db)*(1-1/ratio),0)
    g=np.interp(np.arange(len(x)),np.arange(len(e))*k,g); return x*10**(g/20)[:,None]
def limit(x,ceil=.89,wrap=True):
    from scipy.ndimage import minimum_filter1d,uniform_filter1d
    g=np.minimum(1,ceil/np.maximum(np.abs(x).max(1),1e-9)); m='wrap' if wrap else 'nearest'; w=int(.006*R)|1
    g=uniform_filter1d(minimum_filter1d(g,w,mode=m),w,mode=m); return x*g[:,None]
def lufs(x):
    import pyloudnorm; return pyloudnorm.Meter(R).integrated_loudness(x)
def active(x):
    """độ to lúc bè đó đang chơi (K-weight, khối 400 ms, bách phân vị 85 của các khối có tiếng)"""
    b=signal.sosfilt(signal.butter(2,60,'highpass',fs=R,output='sos'),x,axis=0); b=b+(signal.sosfilt(signal.butter(1,1700,'highpass',fs=R,output='sos'),b,axis=0))*.58
    e=(b**2).sum(1); h=int(.1*R); e=np.add.reduceat(e,np.arange(0,len(e),h))/h; e=np.convolve(e,np.ones(4)/4,'same'); m=e.max()
    e=e[e>m*1e-3]; return 10*np.log10(np.percentile(e,85)+1e-12)
def mix(song,loop=True,room=(1.8,6500),target=-18,thr=-18,ratio=1.8,stems=False,verbose=True,air=0):
    d=W+'/mus/cache'; os.makedirs(d,exist_ok=True)
    L=int(round(song.length()*R)); names=[k for k in song.tr if song.tr[k].n]
    with ThreadPoolExecutor(4) as ex: xs=list(ex.map(lambda k:_render(song,song.tr[k],d),names))
    N=L if loop else L+int(song.tail*R)
    dry=np.zeros((N,2)); wet=np.zeros((N,2)); info=[]
    for k,x in zip(names,xs):
        t=song.tr[k]; x=eq(x.astype(np.float64),t.hp,t.lp,t.shelf)
        y=np.zeros((N,2)); 
        if loop:
            for o in range(0,len(x),L): s=x[o:o+L]; y[:len(s)]+=s
        else: s=x[:N]; y[:len(s)]=s
        m=y.mean(1,keepdims=True); y=m+(y-m)*t.width
        t.gain=10**((t.lvl-active(y))/20)*.1
        a=(t.pan+1)*np.pi/4; y=y*np.array([np.cos(a),np.sin(a)])*np.sqrt(2)*t.gain
        dry+=y; wet+=y*t.rev; info.append((k,t.lvl,len(t.n)))
    h=ir(*room); 
    M=N if loop else N+len(h)
    H=np.zeros((max(M,len(h)),2)); 
    if loop:
        for o in range(0,len(h),N): q=h[o:o+N]; H[:len(q)]+=q
        H=H[:N]
    else: H[:len(h)]=h; H=H[:M]
    w=np.fft.irfft(np.fft.rfft(wet,n=M,axis=0)*np.fft.rfft(H,n=M,axis=0),n=M,axis=0)[:N]
    x=dry+w; x=eq(x,hp=32,shelf=air)
    x/=np.sqrt((x**2).mean())/10**(-20/20)
    x=comp(x,thr,ratio,wrap=loop)
    for _ in range(2): x*=10**((target-lufs(x))/20); x=limit(x,.84,loop)
    if verbose: print(' '.join(f'{k}:{v:.0f}dB({c})' for k,v,c in info)); print(f'dài {N/R:.1f}s LUFS {lufs(x):.1f} đỉnh {20*np.log10(np.abs(x).max()):.1f}')
    return x
def save(x,name,q=4):
    os.makedirs(W+'/mus/out',exist_ok=True); p=W+'/mus/out/'+name
    sf.write(p+'.wav',x,R,subtype='PCM_16'); return p+'.wav'
# ---------- khuôn đệm ----------
def bars_of(prog):
    """'F | Gm7 C7 |' -> danh sách ô; mỗi ô = [(phách bắt đầu, độ dài theo phần ô, hợp âm)]"""
    r=[]
    for b in [x.strip() for x in prog.strip().strip('|').split('|')]:
        c=b.split(); r.append([(i/len(c),1/len(c),h) for i,h in enumerate(c)])
    return r
