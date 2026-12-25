"""Vườn: nước, đất, lá, ăn uống, đồ chơi, chim, đi dạo"""
from lib import *
from r_move import REC as _M, fur, noise, pad
import r_move
REC={}
def rec(name,target,maxd=None,room=0,rs=.5):
    def deco(f):
        REC[name]=(f,target,maxd,room,rs); return f
    return deco
@rec('SplashBig',-10,1.4)
def _(): return [[L('oga:splash-2',p=.85,g=0),L('oga:splash-3',s=.05,d=1.1,at=.02,p=.95+.06*i,hp=200,g=-5,fi=.02,fo=.8),L('k:impactSoft_heavy_000',g=-6,lp=900),L('oga:splash-1',at=.18+.05*i,p=1.0,g=-8)] for i in range(3)]
@rec('SplashSmall',-15,.7)
def _():
    s=[('oga:splash-1',None,1.0),('oga:splash-2',None,1.35),('oga:swim-1',.0,1.05),('oga:splash-5',None,1.2),('oga:swim-1',.45,1.15)]
    return [[L(k,s=a,p=p,g=0,hp=150,d=.5,fo=.2),L('oga:splash-4',at=.05,p=1.2+.1*i,g=-9)] for i,(k,a,p) in enumerate(s)]
@rec('WaterStir',-20,.7)
def _(): return [[L('oga:swim-1',s=[0,.35,.6,.2][i],d=.42,p=[.9,1.0,1.05,.85][i],hp=120,lp=6000,fi=.03,fo=.25),L('oga:bubbles-1',s=[.4,1.3,2.2,3][i],d=.3,at=.1,p=1.1,g=-10,fi=.03,fo=.15)] for i in range(4)]
@rec('WaterDrop',-17,.6,room=.10,rs=.7)
def _(): return [[L(['oga:splash-4','oga:bubbles-3','oga:drink-5','oga:pop-2'][i],p=[1.35,1.7,1.6,1.4][i],lp=6500,g=0,fo=.1,d=.2)] for i in range(4)]
@rec('Bubble',-20,.35)
def _(): return [[L(['oga:bubbles-3','oga:bubbles-5','oga:bubbles-2','f:pop-small-bubble','f:pop-medium-bubble'][i],p=[1.5,1.6,1.7,1.0,1.3][i],g=0,fo=.08,d=.25)] for i in range(5)]
@rec('WaterPour',-16,1.6)
def _(): return [[L('oga:pour-1',p=[1.0,1.08][i],g=0,fi=.04,fo=.3),L('oga:water_flow-2',s=2+i,d=1.3,hp=300,g=-7,fi=.15,fo=.5),L('oga:splash-4',at=.5,g=-9),L('oga:splash-4',at=.85,p=1.2,g=-10)] for i in range(2)]
@rec('Dig',-15,.6)
def _(): return [[L('oga:dig-1',s=[None,.12,None][i],p=[1,.92,1.12][i],hp=150,lp=9000,g=0,fi=.01,fo=.15),L(f'k:footstep_snow_00{i}',at=.02,p=.8,g=-5,hp=100),L('oga:sprinkle-1',s=.3+i*.5,d=.3,at=.2,hp=1500,lp=8000,g=-14,fi=.04,fo=.2)] for i in range(3)]
@rec('Rake',-17,.7)
def _(): return [[L('oga:leaves-5',s=.1+.2*i,d=.55,p=.95,hp=600,lp=8500,g=0,fi=.06,fo=.25),L('f:writing-chalk-draw',s=.1*i,d=.5,p=.8,hp=700,lp=6000,g=-9,fi=.05,fo=.2)] for i in range(3)]
@rec('BushRustle',-16,1.0)
def _():   # chui bụi: lá mềm quệt vào thân, dồn từng đợt
    o=[]
    for i in range(4):
        d=[.75,.85,.65,.8][i]; n=int(d*R); g=np.random.default_rng(700+i); t=np.arange(n)/R; x=np.zeros(n)
        for j in range(4): c=g.uniform(.08,d*.75); w=g.uniform(.07,.16); x+=np.exp(-((t-c)/w)**2)*g.uniform(.5,1)*noise(d,900+200*j,4200+900*j,710+i*9+j)
        k,s=(('oga:leaves-2',.05),('oga:leaves-5',.05),('oga:leaves-2',.5),('oga:leaves-5',.3))[i]
        o.append([L(x,s=0,g=0,lp=8000,fi=.03,fo=.2),L(np.tanh(2.5*filt(load(k)[int(s*R):int((s+d)*R)],hp=500,lp=7000)),s=0,g=-5,fi=.05,fo=.3),L('k:cloth1',p=.9,g=-10,hp=200,lp=2500,fi=.05,fo=.2)])
        USED.setdefault('BushRustle',set()).add(k)
    return o
@rec('Flutter',-19,1.0)
def _():   # vỗ cánh bay lên: phành phạch mềm, thưa dần và xa dần
    from r_move import flick
    o=[]
    for i in range(3):
        d=.85; n=int(d*R); t=np.linspace(0,1,n); e=np.minimum(1,t/.06)*(1-t)**1.2
        o.append([L(flick(d,[13,14.5,12][i],500+i*20,350,2600,deep=.92)*e,s=0,g=0,lp=3800,fi=.02,fo=.25),L(flick(d,[13,14.5,12][i],505+i*20,1800,6500,deep=.95)*e,s=0,g=-11,fi=.02,fo=.2),L('oga:wing_flap-2',p=.95+.08*i,at=.01,g=-8,lp=2500,d=.2,fo=.1)])
    return o
@rec('Sprout',-18,.6)
def _(): return [[L('oga:pop-5',p=1.2+.15*i,g=-3,lp=4000),L(inst([(0,.2,c,60),(.09,.3,d,66)],108),at=.05,g=-2,lp=6000,fo=.2),L('oga:leaves-3',s=.1,d=.2,hp=1500,at=.03,g=-14,fo=.1)] for i,(c,d) in enumerate((('D5','A5'),('E5','G5'),('G4','D5')))]
@rec('PlantPop',-15,.4)
def _(): return [[L(['oga:pop-1','oga:pop-2','oga:pop-5'][i],p=[.9,1,1.3][i],g=0,lp=6000),L('oga:leaves-1',s=.05+.1*i,d=.2,hp=1200,g=-9,at=.015,fo=.1),L('oga:twig_snap-1',g=-14,p=1.2,d=.1)] for i in range(3)]
@rec('Place',-17,.35)
def _(): return [[L(['k:bookPlace1','k:bookPlace2','k:impactWood_light_002'][i],p=[.95,.9,.8][i],lp=4500,g=0),L('fs:porcelain-5',p=1.1+.1*i,g=-12,at=.01)] for i in range(3)]
# ---- ăn uống
def seg(k,s,d,p=1.0,**kw): return L(k,s=s,d=d,p=p,**kw)
@rec('ChewDry',-19,.22)
def _():
    s=[('oga:eat-3',.02),('oga:eat-3',.33),('oga:eat-3',.6),('oga:eat-4',.03),('oga:eat-4',.3),('oga:eat-5',.35),('oga:eat-2',.45),('oga:eat-1',.3)]
    return [[seg(k,a,.15,1.12,hp=220,lp=7000,fi=.006,fo=.07),pad(i,1.0,-9)] for i,(k,a) in enumerate(s)]
@rec('BiteDry',-16,.3)
def _(): return [[seg(k,a,.22,1.0,hp=160,lp=8500,fi=.003,fo=.1),L('oga:twig_snap-1',at=.005,p=1.1+.1*i,g=-13,d=.08),pad(i,.9,-7)] for i,(k,a) in enumerate((('oga:eat-1',0),('oga:eat-2',0),('oga:eat-4',0),('oga:eat-5',0)))]
@rec('BiteCrisp',-16,.32)
def _(): return [[seg(k,a,.24,1.15,hp=300,fi=.002,fo=.12),L('oga:twig_snap-2',s=.02+.1*i,at=.0,p=1.3,g=-9,d=.1)] for i,(k,a) in enumerate((('oga:eat-2',.02),('oga:eat-5',.02),('oga:eat-3',0)))]
@rec('ChewSoft',-20,.24)
def _():
    s=[('oga:squish-5',None,1.2),('oga:squish-4',None,1.25),('oga:squish-3',None,1.35),('oga:drink-1',.2,1.1),('oga:drink-1',.7,1.15),('oga:drink-1',1.2,1.1),('oga:drink-3',.05,1.2)]
    return [[L(k,s=a,d=.15,p=p,hp=180,lp=3800,fi=.01,fo=.08),pad(i,1.1,-8)] for i,(k,a,p) in enumerate(s)]
@rec('TearSoft',-20,.35)
def _(): return [[L(k,s=a,d=.22,p=.9,hp=300,lp=4200,g=0,fi=.02,fo=.1),L('oga:squish-4',at=.12,p=1.1,g=-6,lp=3000)] for k,a in (('oga:paper-3',.1),('k:cloth4',0),('k:handleSmallLeather',0))]
@rec('LapOne',-20,.2)
def _():
    s=[('oga:drink-1',.05,1.45),('oga:drink-1',.45,1.5),('oga:drink-1',.95,1.4),('oga:drink-1',1.45,1.5),('oga:drink-5',None,1.5),('oga:splash-4',None,1.7),('oga:drink-2',None,1.7)]
    return [[L(k,s=a,d=.12,p=p,hp=250,lp=6500,fi=.004,fo=.07)] for k,a,p in s]
@rec('Swallow',-20,.3)
def _(): return [[L(['oga:drink-4','oga:drink-2','oga:drink-4'][i],p=[1.15,1.2,1.3][i],lp=2200,g=0,fo=.08,d=.22)] for i in range(3)]
@rec('Gulp',-18,.7)
def _(): return [[L('oga:drink-4',at=0,p=1.2+.05*i,lp=2600,d=.2,fo=.06),L('oga:drink-2',at=.24,p=1.25,lp=2600,g=-2,d=.2,fo=.06),L('oga:drink-4',at=.46,p=1.35,lp=2600,g=-4,d=.2,fo=.06)] for i in range(2)]
@rec('Rumble',-17,1.2)
def _():   # bụng réo
    return [[L('oga:bubbles-1',s=[.2,1.6,2.9][i],d=.9,p=[.55,.5,.6][i],lp=700,hp=60,g=0,fi=.08,fo=.35),L('oga:bubbles-4',s=1+i,d=.8,p=.5,lp=500,hp=60,g=-6,fi=.1,fo=.3)] for i in range(3)]
# ---- đồ chơi
@rec('BallBounce',-13,.3)
def _(): return [[L(['k:impactSoft_medium_000','k:impactSoft_medium_002','k:impactSoft_medium_004'][i],p=1.25,g=0),L(['oga:drum-1','oga:drum-1','oga:pop-5'][i],p=[1.5,1.7,.9][i],lp=2500,g=-4,d=.16,fo=.09)] for i in range(3)]
@rec('Throw',-15,.45)
def _(): return [[L(['f:whoosh-medium-medium','f:whoosh-fast-medium','f:whoosh-medium-soft'][i],p=[1.2,.85,1.25][i],hp=180,lp=8000,fo=.12)] for i in range(3)]
@rec('Swish',-16,.35)
def _(): return [[L(['f:whoosh-fast-soft','f:swish-medium','f:swipe-fast-firm','f:whoosh-fast-medium'][i],p=[1.05,1.0,.95,1.15][i],hp=200,lp=9000,fo=.09)] for i in range(4)]
@rec('Firework',-12,2.2,room=.25,rs=1.2)
def _(): return [[L('f:celebration-fireworks',s=a,d=1.3,p=p,g=0,fi=.004,fo=.6),L('oga:campfire-2',s=.5+i,d=1.2,at=.12,p=1.5,hp=1500,g=-13,fi=.05,fo=.7)] for i,(a,p) in enumerate(((None,1.0),(1.1,1.05),(1.9,.92)))]
@rec('Fuse',-20,.9)
def _(): return [[L('oga:spray-1',p=.9,hp=1800,g=-3,fi=.01,fo=.2),L('oga:campfire-3',s=.4,d=.7,p=1.6,hp=900,g=-4,fi=.03,fo=.25)]]
@rec('Shutter',-17,.4)
def _(): return [[L('oga:camera-2',g=0)],[L('oga:camera-3',g=0)]]
@rec('Creak',-20,.8)
def _(): return [[L(['k:creak3','k:doorOpen_2','k:creak1'][i],p=[.7,.9,.55][i],s=[None,.3,None][i],d=.6,lp=3500,hp=180,g=0,fi=.05,fo=.2)] for i in range(3)]
@rec('StoneSet',-16,.45)
def _(): return [[L(['k:impactMining_000','k:impactMining_002','k:impactPlate_light_000'][i],p=[1.15,1.05,1.2][i],lp=4500,g=-1,d=.3,fo=.15),L(f'k:footstep_concrete_00{i}',p=.9,g=0)] for i in range(3)]
# ---- chuông, đồ gỗ, nốt nhạc của chốn nhỏ (cao độ gốc giữ như cũ vì NookTunes nhân cao độ)
@rec('LampLight',-17,1.0,room=.15,rs=.9)
def _(): return [[L('oga:spray-1',p=.7,d=.25,hp=400,lp=5000,g=-8,fi=.03,fo=.15),L(inst([(0,.6,'A4',52),(.05,.6,'E5',56)],8),at=.08,g=0,lp=7000,fo=.4)]]
@rec('Breeze',-19,2.2)
def _(): return [[L('oga:wind-4',s=[2,6.5,10][i],d=1.8,p=1.0,hp=150,lp=4500,g=0,fi=.6,fo=.9),L('oga:leaves-2',s=.2,d=1.0,p=.8,at=.3,hp=1500,g=-11,fi=.4,fo=.5)] for i in range(3)]
# ---- con vật quanh vườn
@rec('Frog',-18,.6)
def _(): return [[L('oga:frog-3',p=[1,.92,1.08][i],lp=7000)] for i in range(3)]
