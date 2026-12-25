"""Giao diện + thưởng: gỗ, kalimba, chuông nhỏ. Nốt chỉ dùng D E G A (hợp cả 3 bài vườn / đêm / dạo)"""
from lib import *
from r_move import noise
REC={}
def rec(name,target,maxd=None,room=0,rs=.5):
    def deco(f):
        REC[name]=(f,target,maxd,room,rs); return f
    return deco
KAL,MAR,GLO,CEL,HARP,PIZ,VIB,MBX=108,12,9,8,46,45,11,10
@rec('UiTap',-22,.16)
def _(): return [[L(inst([(0,.12,c,64)],MAR),g=0,lp=4200,d=.13,fo=.09),L('f:click-tap-soft',g=-7,p=1.0)] for c in ('D5','E5','D5')]
@rec('UiOpen',-19,.5,room=.12,rs=.5)
def _(): return [[L(inst([(0,.2,'D5',58),(.07,.35,'A5',64)],KAL),g=0,lp=6500,fo=.25),L('f:whoosh-fast-soft',at=0,p=.8,g=-11,hp=400,lp=6000)]]
@rec('UiClose',-20,.45,room=.10,rs=.5)
def _(): return [[L(inst([(0,.2,'A5',54),(.07,.3,'D5',56)],KAL),g=0,lp=5500,fo=.2),L('f:swipe-fast-soft',p=.8,g=-12,hp=400,lp=6000)]]
@rec('PageTurn',-19,.6)
def _(): return [[L(['oga:page_turn-3','f:props-page-turn'][i],p=[1.05,1.0][i],hp=250,lp=9000,d=.5,fo=.15)] for i in range(2)]
@rec('UiDeny',-18,.4)
def _(): return [[L(inst([(0,.12,'G3',74),(.11,.2,'E3',70)],MAR),g=0,lp=2600,fo=.12),L('f:notification-failure-knock',g=-10,lp=2500)]]
@rec('CoinGain',-15,.9,room=.06,rs=.5)
def _():
    o=[]
    for i in range(3):
        o.append([L('k:handleCoins2',p=1.0+.06*i,hp=500,g=-3,d=.3),L('f:shimmer-short-sparkle',at=.05,g=-13),L(inst([(0,.12,'A5',72),(.075,.5,['D6','E6','D6'][i],80)],GLO),at=.02,g=-1,lp=9000,fo=.35)])
    return o
@rec('CoinSpend',-16,.7)
def _(): return [[L('k:handleCoins',p=1.0+.05*i,s=[None,.35][i],d=.4,hp=400,g=0,fo=.15),L(inst([(0,.12,'E5',60),(.08,.25,'A4',58)],MAR),at=.04,g=-5,lp=5000,fo=.15)] for i in range(2)]
@rec('Success',-16,1.1,room=.14,rs=.8)
def _(): return [[L(inst([(0,.2,'D5',66),(.09,.2,'G5',70),(.18,.7,'A5',78)],KAL),g=0,fo=.4),L(inst([(.18,.7,'D6',60)],GLO),g=-8,fo=.4)]]
@rec('Sparkle',-18,1.0,room=.18,rs=.9)
def _(): return [[L(inst([(0,.15,a,54),(.06,.15,b,58),(.12,.5,c,64)],CEL),g=0,fo=.35),L('f:shimmer-short-bright',g=-13,at=.05)] for a,b,c in (('A5','D6','E6'),('G5','A5','D6'),('E5','A5','E6'))]
@rec('Star',-16,.9,room=.12,rs=.7)
def _(): return [[L(inst([(0,.6,'D5',84)],GLO),g=0,fo=.4),L(inst([(0,.4,'D5',80)],MAR),g=-3,fo=.3),L('f:shimmer-short-sparkle',at=.01,g=-12)]]
@rec('Note',-17,.8,room=.10,rs=.6)
def _(): return [[L(inst([(0,.5,'D5',76)],MAR),g=0,fo=.3),L(inst([(0,.4,'D5',64)],CEL),g=-6,fo=.3)]]
@rec('Treasure',-14,1.9,room=.22,rs=1.2)
def _():
    a=['D5','G5','A5','D6','E6','A6']; return [[L(inst([(i*.055,.6 if i==5 else .3,c,66+i*3) for i,c in enumerate(a)],HARP),g=0,fo=.6),L(inst([(.33,.9,'D6',70),(.33,.9,'A6',62)],GLO),g=-6,fo=.6),L('f:shimmer-medium-sparkle',at=.25,g=-14)]]
@rec('LevelUp',-13,2.4,room=.2,rs=1.2)
def _(): return [[L(inst([(0,.14,'D5',84),(.13,.14,'G5',84),(.26,.14,'A5',86),(.39,1.0,'D6',96)],MAR),g=-2,fo=.6),L(inst([(.39,1.1,'D5',88),(.39,1.1,'G5',84),(.39,1.1,'B5',84)],48),at=0,g=-6,fo=.5),L(inst([(.39+.05*i,.9,c,60) for i,c in enumerate(('D6','G6','A6','D7'))],GLO),g=-7,fo=.7),L('f:shimmer-long-sparkle',at=.36,g=-15)]]
@rec('Tick',-19,.14)
def _(): return [[L('f:mechanical-switch-light',g=0),L('oga:clock_tick-4',g=-3,d=.08)]]
@rec('CountBeat',-14,.5,room=.12,rs=.6)
def _(): return [[L(inst([(0,.3,60,100)],0,drum=True),g=-6,fo=.15),L(inst([(0,.4,'D5',88)],MAR),g=0,fo=.25),L(inst([(0,.4,'D4',90)],PIZ),g=-3,fo=.25)]]
@rec('Discover',-15,2.6,room=.25,rs=1.6)
def _(): return [[L(inst([(0,1.8,'G4',56),(.1,1.8,'D5',58),(.2,1.8,'A5',62),(.42,1.5,'E6',66)],HARP),g=0,fo=.9),L(inst([(.0,1.9,'G4',60),(.0,1.9,'D5',56)],49),g=-10,fi=.3,fo=.8),L(inst([(.42,1.4,'E6',50)],CEL),g=-7,fo=.8)]]
# ---- nốt của chốn nhỏ: cao độ gốc = nốt cũ (NookTunes nhân cao độ)
@rec('GlowNote',-15,1.6,room=.2,rs=1.4)
def _(): return [[L(inst([(0,1.0,'C5',70)],VIB),g=0,lp=6000,fo=.7),L(inst([(0,1.0,'C5',60)],CEL),g=-6,fo=.6)]]
@rec('ChimeTube',-14,2.8,room=.15,rs=1.4)
def _(): return [[L(inst([(0,2.2,'C6',74)],14),g=0,fo=1.4,hp=250),L(inst([(0,1.5,'C6',60)],GLO),g=-9,fo=1.0)]]
@rec('Bowl',-14,3.4,room=.12,rs=1.5)
def _(): 
    t=np.arange(int(3.3*R))/R; f=261.63; x=sum(a*np.sin(2*np.pi*f*m*t+p)*np.exp(-t/d)*(1+.12*np.sin(2*np.pi*w*t)) for m,a,d,w,p in ((1,1,1.7,1.1,0),(1.003,.5,1.6,.7,1),(2.72,.42,1.0,1.7,.4),(5.1,.16,.5,2.3,.9),(8.1,.05,.25,3,.2)))
    return [[L(x,s=0,g=0,fi=.006,fo=1.2),L('k:impactWood_light_002',lp=1500,g=-14)]]
