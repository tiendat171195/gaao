"""Di chuyển + chạm: bước chân theo mặt đất, nhảy, đáp, nằm, vuốt, vỗ"""
from lib import *
REC={}
def rec(name,target,maxd=None,room=0,rs=.5):
    def deco(f):
        REC[name]=(f,target,maxd,room,rs); return f
    return deco
rng=np.random.default_rng(4)
import lib as _lib
_nw=lambda: _lib._now[0]
def noise(d,lo,hi,seed): 
    g=np.random.default_rng(seed); return signal.sosfilt(signal.butter(2,(lo,hi),'bandpass',fs=R,output='sos'),g.standard_normal(int(d*R)))
def pad(i,p=1.5,g=0): # đệm chân mèo: tiếng bộp rất mềm, ngắn
    k=['k:footstep_carpet_000','k:footstep_carpet_001','k:footstep_carpet_003','k:impactSoft_medium_000','k:impactSoft_medium_002','k:impactSoft_medium_003','k:impactSoft_medium_001','k:impactSoft_medium_004'][i%8]
    return L(k,p=p,lp=1500,hp=110,g=g,fi=.004,fo=.04,d=.09)
@rec('StepGrass',-22,.22)
def _():
    o=[]
    for i in range(8):
        g=['oga:leaves-5','k:footstep_grass_000','k:footstep_grass_001','k:footstep_grass_002','k:footstep_grass_003','k:footstep_grass_004','oga:leaves-3','oga:leaves-1'][i]
        o.append([pad(i,1.35+.06*(i%4),0),L(g,at=.004,s=[.12,None,None,None,None,None,.15,.05][i],d=.13,p=1.25,hp=1200,lp=7500,g=-9,fi=.012,fo=.07)])
    return o
@rec('StepDirt',-22,.2)
def _(): return [[pad(i+2,1.3+.05*i),L(f'k:footstep_snow_00{i}',at=.002,d=.08,p=1.35,hp=700,lp=4500,g=-10,fi=.004,fo=.05)] for i in range(5)]
@rec('StepStone',-21,.16)
def _(): return [[pad(i,1.7,-2),L(f'k:footstep_concrete_00{i}',p=1.45+.05*i,hp=250,lp=3800,g=-3,fi=.002,fo=.04)] + ([L('f:click-tap-soft',at=.018,g=-19,p=1.3)] if i%2 else []) for i in range(5)]
@rec('StepWood',-20,.22)
def _(): return [[pad(i,1.5,-3),L(f'k:footstep_wood_00{i}',p=1.35+.05*i,hp=130,lp=3200,g=0,fi=.002,fo=.06,d=.16)] for i in range(5)]
@rec('StepSand',-21,.24)
def _(): return [[pad(i+3,1.25,-4),L(f'k:footstep_snow_00{i}',d=.17,p=1.15,hp=900,lp=8000,g=-2,fi=.01,fo=.09)] for i in range(5)]
@rec('StepLeaves',-20,.26)
def _():
    src=[('oga:leaves-4',.1),('oga:leaves-4',.62),('oga:leaves-2',.3),('oga:leaves-5',.4),('oga:twig_snap-2',.05),('oga:leaves-1',.2)]
    return [[pad(i,1.3,-3),L(k,s=s,d=.2,p=1.1,hp=900,lp=9500,g=-3,fi=.008,fo=.09)] for i,(k,s) in enumerate(src)]
@rec('StepWater',-19,.4)
def _():
    src=[('oga:splash-4',None,1.5),('oga:splash-1',.0,1.4),('oga:splash-1',.3,1.3),('oga:swim-1',.05,1.4),('oga:swim-1',.5,1.35),('oga:pour-1',.4,1.2)]
    return [[L(k,s=s,d=.24,p=p,hp=300,lp=9000,fi=.004,fo=.12)] for k,s,p in src]
@rec('JumpUp',-18,.35)
def _():
    return [[pad(i,1.15,-3),L(['f:whoosh-fast-soft','f:swish-soft','f:transform-stretch'][i],at=.01,p=[1.1,1.0,1.7][i],g=-4,hp=250,lp=5000,fi=.02,fo=.1),L(f'k:footstep_grass_00{i}',at=0,d=.12,p=1.3,hp=1500,g=-12,fo=.07)] for i in range(3)]
@rec('LandSoft',-16,.4)
def _(): return [[L(f'k:impactSoft_medium_00{i}',p=1.05,g=0,lp=1800),pad(i+1,1.1,-4),L(f'k:footstep_grass_00{i}',at=.012,d=.25,p=1.1,hp=900,lp=7000,g=-10,fi=.01,fo=.15)] for i in range(4)]
@rec('LandHeavy',-13,.6)
def _(): return [[L(f'k:impactSoft_heavy_00{[0,1,4][i]}',p=.95,g=0,lp=2500),L(f'k:impactSoft_medium_00{i}',at=.03,p=.9,g=-4),L(f'k:footstep_grass_00{i+1}',at=.012,d=.4,hp=600,lp=7000,g=-5,fi=.008,fo=.25),L(f'k:impactPunch_medium_00{i}',p=1.3,hp=220,lp=2600,g=-3,d=.2,fo=.1)] for i in range(3)]
@rec('LieDown',-18,.8)
def _(): return [[L(f'k:impactSoft_medium_00{i}',at=.12,p=.85,g=-1,lp=1400,fi=.01),L(['k:cloth1','k:cloth3','k:dropLeather'][i],at=0,p=.8,hp=180,lp=3200,g=-6,fi=.06,fo=.2),L(f'k:footstep_grass_00{i+1}',at=.1,p=.95,hp=900,lp=6500,g=-10,fi=.05,fo=.3)] for i in range(3)]
@rec('Shuffle',-21,.4)
def _(): return [[L(f'k:footstep_grass_00{i}',p=1.2,hp=700,lp=7500,g=0,fi=.02,fo=.2,d=.32),pad(i,1.3,-7),(lambda a:( .11,a[1]))(pad(i+2,1.45,-9))] for i in range(4)]
# ---- chạm
def fur(i,d,seed,lo=500,hi=5200):
    """tay lướt trên lông: nhiễu mịn trong dải lông, phập phồng theo vân lông (không phải tiếng quạt)"""
    x=noise(d+.05,lo,hi,seed); t=np.arange(len(x))/R; g=np.random.default_rng(seed+50)
    grain=np.interp(t,np.arange(0,d+.2,.012),g.uniform(.55,1.0,len(np.arange(0,d+.2,.012)))); return x*grain
@rec('StrokeFur',-24,.75)
def _():
    o=[]
    for i in range(6):
        d=[.5,.42,.58,.46,.36,.54][i]
        o.append([L(fur(i,d,20+i,420+40*i,4300+300*i),s=0,g=0,fi=.09,fo=d*.55,cur=[(0,.3),(d*.35,1),(d,.25)]),L(['f:foley-card-slide','k:cloth1','f:foley-wood-slide','k:cloth3','f:foley-card-slide','k:cloth4'][i],at=.03,p=[.8,.85,.9,.8,.95,.75][i],hp=300,lp=3500,g=-8,fi=.08,fo=.2,d=d*.9)])
    return o
@rec('PatSoft',-19,.28)
def _(): return [[L(f'k:impactSoft_medium_00{i}',p=1.35+.05*i,g=0,lp=1100,fi=.006),L(fur(i,.14,40+i),s=0,at=.01,g=-10,fi=.02,fo=.1)] for i in range(5)]
@rec('Boop',-19,.45)
def _(): return [[L(inst([(0,.3,c,70)],108),g=0,lp=5000,fo=.2),L('w:organic/press',g=-8,p=1.3)] for c in ('D5','E5','G5','A5')]
def flick(d,f,seed,lo,hi,a=1.0,deep=.55):
    """lắc / gãi / vỗ: 1 dải nhiễu lông liền mạch, phồng xẹp f lần/giây, nhịp hơi lệch, mỗi nhịp khác nhau (không ghép từng cú nên không lạch cạch)"""
    n=int(d*R); g=np.random.default_rng(seed); t=np.arange(n)/R; w=np.interp(t,np.linspace(0,d,9),g.uniform(.86,1.14,9)); ph=2*np.pi*np.cumsum(f*w)/R
    k=np.interp(ph/(2*np.pi),np.arange(0,f*d*1.3+3),g.uniform(.55,1,len(np.arange(0,f*d*1.3+3)))); e=(1-deep)+deep*(.5-.5*np.cos(ph))**1.3
    x=noise(d,lo,hi,seed+1)+.5*noise(d,lo*.4,lo*1.5,seed+2); return x*e*k*a
@rec('ShakeFur',-18,1.1)
def _():
    o=[]
    for i in range(3):
        d=[.85,.75,.95][i]; n=int(d*R); t=np.linspace(0,1,n); e=np.minimum(1,t/.18)*np.clip((1-t)/.45,0,1)**.8
        body=flick(d,[12,13.5,11][i],90+i*20,500,4600)*e; ear=flick(d,[24,27,22][i],95+i*20,1500,7500,deep=.8)*e
        o.append([L(body,s=0,g=0,lp=5200,fi=.05,fo=.2),L(ear,s=0,g=-9,fi=.05,fo=.2),L('k:cloth1',p=1.1,d=d*.7,hp=250,lp=3500,at=.04,g=-7,fi=.08,fo=.25),L('k:cloth3',p=.95,d=.35,hp=250,lp=3000,at=d*.45,g=-9,fi=.08,fo=.2)])
    return o
@rec('ShakeWater',-15,1.4)
def _():
    o=[]
    for i in range(3):
        d=[.9,1.0,.8][i]; n=int(d*R); t=np.linspace(0,1,n); e=np.minimum(1,t/.15)*np.clip((1-t)/.5,0,1)
        l=[L(flick(d,[11,12,10][i],190+i*20,450,3800)*e,s=0,g=-1,lp=4500,fi=.04,fo=.2)]
        r=load('oga:rain-3'); USED.setdefault(_nw(),set()).add('oga:rain-3'); a=int((.8+i*.6)*R); sp=filt(r[a:a+n],hp=1200)*e*flick(d,[11,12,10][i],190+i*20,900,9000,deep=.3).__abs__()**.25
        l+=[L(sp,s=0,at=.03,g=-3,fi=.05,fo=.3),L(['oga:splash-1','oga:pour-1','oga:splash-5'][i],at=.12,p=1.3,hp=900,g=-8,fi=.05,fo=.3)]
        l+=[L('oga:splash-4',at=.75+.13*j,p=1.3+.2*j,g=-13-2*j,hp=500) for j in range(3)]
        o.append(l)
    return o
@rec('Scratch',-21,1.0)
def _():   # chân sau gãi lông: sột sột mềm, dồn rồi thưa
    o=[]
    for i in range(3):
        d=[.8,.95,.7][i]; n=int(d*R); t=np.linspace(0,1,n); e=np.minimum(1,t/.12)*np.clip((1-t)/.25,0,1)
        o.append([L(flick(d,[8.5,9.2,7.8][i],240+i*20,900,5200,deep=.8)*e,s=0,g=0,lp=6000,fi=.03,fo=.12),L('oga:pencil-1',s=.1+.3*i,d=d,p=.8,hp=600,lp=4200,g=-12,fi=.06,fo=.2)])
    return o
def nose(d,seed,f1,f2,inh=True):
    """hơi qua mũi: nhiễu mềm có 2 cộng hưởng mũi, không cụt đầu cuối"""
    g=np.random.default_rng(seed); n=int(d*R); z=g.standard_normal(n); t=np.linspace(0,1,n); y=np.zeros(n)
    for f,q,a in ((f1,1.6,1),(f2,2.2,.55),(f1*3.6,2.0,.16)):
        b,c=signal.iirpeak(min(f,16000),q,fs=R); y+=a*signal.lfilter(b,c,z)
    e=np.sin(np.pi*t**(.75 if inh else .5))**1.4; return y*e
@rec('Sniff',-24,1.0)
def _():
    o=[]
    for i in range(3):
        l=[]; t=0
        for j in range([3,4,2][i]): l.append(L(nose(.15+.02*(j%2),300+i*9+j,1150+90*j,2700+120*j),s=0,at=t,g=-1.5*(j%2),lp=6500,fi=.03,fo=.05)); t+=.21+.03*(j%2)
        o.append(l)
    return o
@rec('Sigh',-23,1.5)
def _(): return [[L(nose([1.0,1.15][i],330+i,620,1750,False)*np.linspace(1,.6,int([1.0,1.15][i]*R)),s=0,g=0,lp=3200,fi=.07,fo=.5)] for i in range(2)]
