"""Chim, cú, gõ kiến + các tiếng lặp (gió, nước, mưa, dế...). Tiếng lặp: trộn mờ đuôi vào đầu nên nối khít."""
from lib import *
from r_move import noise,fur
REC={}
def rec(name,target,maxd=None,room=0,rs=.5):
    def deco(f):
        REC[name]=(f,target,maxd,room,rs); return f
    return deco
def cut(k,s,d,p=1.0,g=0,**kw): return [L(k,s=s,d=d,p=p,g=g,fi=.03,fo=.12,**kw)]
@rec('BirdA',-15,2.2,room=.25,rs=1.4)
def _(): return [cut('oga:forest-1',s,d,p,hp=1600) for s,d,p in ((.25,1.1,1),(1.35,1.3,.97),(4.35,1.7,1),(6.1,1.2,1.03),(9.4,1.6,.98))]
@rec('BirdB',-15,2.2,room=.25,rs=1.4)
def _(): return [cut('oga:bird-5',.42,1.0,1.0,hp=1700),cut('oga:bird-5',1.7,1.0,.94,hp=1700),cut('oga:forest-1',10.9,1.6,1.0,hp=1700),cut('oga:forest-1',12.3,1.7,1.0,hp=1700)]
def chirp(notes,h=(1,.12,.05)):   # chim nhỏ: huýt trong, trượt cao độ nhanh. (giây, dài, [Hz...], lực, rung Hz, rung sâu)
    n=int((max(a+b for a,b,*_ in notes)+.1)*R); y=np.zeros(n)
    for a,b,fs,v,vr,vd in notes:
        m=int(b*R); t=np.linspace(0,1,m); f=np.interp(t,np.linspace(0,1,len(fs)),fs)*(1+vd*np.sin(2*np.pi*vr*t*b)); ph=2*np.pi*np.cumsum(f)/R; e=np.sin(np.pi*t**.7)**.8
        o=int(a*R); y[o:o+m]+=v*e*sum(k*np.sin((i+1)*ph) for i,k in enumerate(h) if (i+1)*max(fs)<18000)
    return y
@rec('BirdC',-17,2.2,room=.4,rs=1.6)
def _():
    a=cut('oga:bird-2',.12,1.75,1.25,hp=1500)
    b=[L(chirp([(0,.07,[5200,4300],.7,0,0),(.11,.07,[5300,4400],.8,0,0),(.24,.3,[3600,4700,4500],1,28,.05),(.62,.09,[5600,4600],.8,0,0),(.76,.09,[5600,4500],.7,0,0),(.92,.24,[4300,3700],.8,0,0)]),s=0,g=0,fi=.002)]
    c=[L(chirp([(0,.13,[4100,4900,4000],.8,0,0),(.2,.13,[4100,4900,4000],.9,0,0),(.4,.13,[4100,5000,4000],1,0,0),(.6,.13,[4100,5000,4000],1,0,0),(.8,.12,[4100,4900,4000],.8,0,0)]),s=0,g=0,fi=.002)]
    return [a,b,c]
def loop(x,sec,fade=1.0):
    n=int(sec*R); f=int(fade*R); assert len(x)>=n+f,(len(x)/R,sec,fade)
    y=x[:n].copy(); a=np.linspace(0,np.pi/2,f); y[:f]=y[:f]*np.sin(a)+x[n:n+f]*np.cos(a); return y
def src(k,s=0,d=None,p=1.0,**kw):
    USED.setdefault(__import__('lib')._now[0],set()).add(k); x=load(k); x=x[int(s*R):]; x=x if d is None else x[:int(d*R*p)]; x=filt(pitch(x,p),**kw); return x/np.sqrt((x**2).mean())
def flat(x,k=.6,win=.4):   # san bằng chỗ to nhỏ thất thường để lặp không lộ
    e=np.sqrt(signal.fftconvolve(x**2,np.ones(int(win*R))/int(win*R),'same')+1e-9); return x*(e/e.mean())**(-k)
def tile(x,sec,fade=.8):   # nối 1 đoạn ngắn nhiều lần, trộn mờ, lật ngược xen kẽ
    n=int(sec*R); f=int(fade*R); y=np.zeros(n+len(x)); i=0; a=np.linspace(0,np.pi/2,f)
    while i<n:
        z=x.copy(); z[:f]*=np.sin(a); z[-f:]*=np.cos(a); y[i:i+len(z)]+=z; i+=len(z)-f
    return y[:n]
LOOP={}
def lp(name,target):
    def deco(f): LOOP[name]=(f,target); return f
    return deco
@lp('Wind',-24)
def _():
    a=flat(src('oga:wind-4',s=.5,d=13.8,hp=60,lp=2500),.5,1.5); return loop(a,12.4,1.3)
@lp('Leaves',-24)
def _():   # tán lá xào xạc: nền nhiễu mềm phập phồng theo gió + vài chùm lá thật
    n=int(13.2*R); g=np.random.default_rng(6); t=np.arange(n)/R; y=np.zeros(n+3*R)
    for lo,hi,a,s in ((900,3200,1,1),(2200,7000,.55,2)):
        z=noise(13.2,lo,hi,60+s); z/=z.std(); m=np.interp(t,np.arange(0,14.5,.9),g.uniform(.25,1,len(np.arange(0,14.5,.9)))); q=np.interp(t,np.arange(0,13.5,.045),g.uniform(.6,1,len(np.arange(0,13.5,.045)))); y[:n]+=a*z*m**1.3*q
    for i in range(16):
        k=['oga:leaves-2','oga:leaves-5'][i%2]; x=src(k,d=1.2,p=g.uniform(.65,.85),hp=900,lp=5500); m=len(x); w=np.sin(np.linspace(0,np.pi,m))**1.6; o=int(g.uniform(0,12.8)*R); y[o:o+m]+=np.tanh(x*.6)*w*g.uniform(.3,.7)
    return loop(filt(y[:n],lp=6500),12,1.0)
@lp('Pond',-24)
def _():
    a=tile(src('oga:ocean_wave-1',s=.2,d=3.0,p=.8,lp=2200,hp=90),13.5,1.2)*.8; b=tile(src('oga:water_flow-2',s=.5,d=7.5,hp=250,lp=3500),13.5,1.5)*.55; d=np.zeros(len(a)); g=np.random.default_rng(8)
    for i in range(9): x=src('oga:splash-4',p=g.uniform(.9,1.5)); o=int(g.uniform(0,12.8)*R); d[o:o+len(x)]+=x[:len(d)-o]*g.uniform(.25,.7)
    return loop(flat(a+b,.6,.8)+d,12,1.2)
@lp('Stream',-22)
def _(): return loop(flat(tile(src('oga:water_flow-2',s=.3,d=8.2,hp=200),13.5,1.6),.6,.7)+.35*tile(src('oga:water_flow-1',s=.4,d=2.6,hp=400,p=.85),13.5,1.0),12,1.2)
@lp('Rain',-19)
def _(): return loop(flat(tile(src('oga:rain-2',s=.3,d=10.3,hp=200),13.5,2.0),.6,.8)*.8+.55*tile(src('oga:rain-3',s=.2,d=3.6,hp=700),13.5,1.0)+.35*src('oga:rain-1',s=.5,d=13.5,hp=500)[:int(13.5*R)],12,1.2)
@lp('Crickets',-22)
def _(): 
    a=src('oga:crickets-1',s=.35,d=11.8,hp=1500); b=src('oga:crickets-2',s=.5,d=14.0,hp=1700); n=int(13.4*R); a=np.pad(a,(0,max(0,n-len(a))))[:n]; return loop(.35*a+1.0*b[:n],12,1.2)
@lp('Bath',-19)
def _():
    n=int(9*R); y=.45*tile(src('oga:water_flow-2',s=1,d=7,hp=250,p=.95),9,1.2); g=np.random.default_rng(12)
    for i in range(15): x=src('oga:swim-1',s=g.uniform(0,.35),d=.55,p=g.uniform(.85,1.15),hp=150); m=len(x); o=int((i*.56+g.uniform(0,.2))*R); w=np.sin(np.linspace(0,np.pi,m))**.8; y[o:o+m]+=(x*w)[:n-o]*.9
    for i in range(12): x=src('oga:bubbles-3',p=g.uniform(1,1.6)); o=int(g.uniform(0,8.6)*R); y[o:o+len(x)]+=x[:n-o]*.4
    return loop(y,8,.9)
@lp('Sleep',-26)
def _():   # thở ngủ: hít nhẹ qua mũi, thở ra dài hơn và trầm hơn
    from r_move import nose
    n=int(9.9*R); y=np.zeros(n); g=np.random.default_rng(15)
    for i in range(3):
        o=int(i*3.3*R); a=nose(1.05+.05*i,150+i,900,2300); b=nose(1.45-.05*i,160+i,520,1500,False)
        for z,at,v,l in ((a,.12,.55,3800),(b,1.38,1.0,2600)):
            z=filt(z/np.abs(z).max(),lp=l); q=o+int(at*R); y[q:q+len(z)]+=z*v*g.uniform(.9,1)
    return y
if __name__=='__main__':
    import lib
    for n,(f,t) in LOOP.items():
        lib._now[0]='L_'+n; x=f(); x=signal.sosfiltfilt(signal.butter(1,45,'highpass',fs=R,output='sos'),np.tile(x,3))[len(x):2*len(x)]
        for _ in range(3): x=x*10**((t-eng.lufs(np.tile(x,2)[:,None]))/20); x=lim(x)
        sf.write(B+f'sfx/out/L_{n}.wav',x,R,subtype='PCM_16'); print(n,f'{len(x)/R:.1f}s',f'{20*np.log10(np.abs(x).max()):.0f}')
    import json; J=B+'sfx/used.json'; u=json.load(open(J)); u.update({k:sorted(v) for k,v in lib.USED.items()}); json.dump(u,open(J,'w'),indent=0)
