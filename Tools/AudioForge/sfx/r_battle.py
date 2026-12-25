"""Trận: vút, cào, đòn trúng, đỡ, chiêu theo hệ, quái, combo"""
from lib import *
from r_move import noise,fur,pad
REC={}
def rec(name,target,maxd=None,room=.06,rs=.5):
    def deco(f):
        REC[name]=(f,target,maxd,room,rs); return f
    return deco
GLO,MAR,CEL=9,12,8
def claw(i,p=1.0,g=0,n=3):   # 3 móng xé gió
    return [L(['f:swish-hard','f:zip-out-hard','f:zip-in-hard'][(i+j)%3],at=.018*j,p=p*(1.05+.13*j),hp=500,g=g-2*j,d=.18,fo=.07) for j in range(n)]
@rec('WhooshQuick',-13,.35)
def _(): return [[L(['f:whoosh-fast-hard','f:whoosh-fast-medium','f:swish-hard','f:whoosh-fast-hard'][i],p=[1.1,1.15,1.0,.98][i],hp=220,g=0,fo=.06)] + claw(i,1.2,-9,2) for i in range(4)]
@rec('Claw',-11,.45)
def _(): return [claw(i,.95+.06*i,0)+[L(['k:knifeSlice','k:knifeSlice2','oga:slap-1'][i],at=.02,p=[1.2,1.25,1.1][i],hp=1200,lp=9000,g=-6,d=.22,fo=.12),L('f:impact-medium-hard',at=.03,p=1.1,g=-4)] for i in range(3)]
@rec('WhooshHeavy',-12,.75)
def _(): return [[L(['f:whoosh-medium-hard','f:whoosh-slow-hard','f:whoosh-medium-hard'][i],p=[.85,1.35,.75][i],hp=70,g=0,fo=.15),L('f:whoosh-fast-hard',at=.1,p=.6,lp=1800,g=-3,fo=.1)] for i in range(3)]
@rec('WhooshSpecial',-11,1.0,room=.15,rs=.8)
def _(): return [[L('f:whoosh-medium-hard',p=1.0+.08*i,hp=150,g=0,fo=.2),L('f:reverse-whoosh-short-strong',p=1.2,g=-6),L('f:shimmer-medium-bright',at=.12,g=-10,p=1.0+.06*i,fo=.4),L('oga:portal-3',at=.05,p=.9,hp=600,lp=7000,g=-12)] for i in range(2)]
@rec('Dash',-14,.4)
def _(): return [[L(['f:whoosh-fast-medium','f:zip-out-medium','f:whoosh-fast-medium'][i],p=[.95,.9,1.1][i],hp=180,g=0,fo=.08),L(f'k:footstep_grass_00{i}',at=.0,d=.18,p=1.3,hp=900,g=-9,fo=.1)] for i in range(3)]
@rec('Pounce',-13,.5)
def _(): return [[L('f:whoosh-fast-medium',p=.85+.07*i,hp=150,g=0,fo=.09),L(f'k:impactSoft_medium_00{i}',at=.0,p=1.0,g=-4),L(f'k:footstep_grass_00{i+1}',at=.0,d=.16,p=1.2,hp=900,g=-9,fo=.1)] for i in range(3)]
@rec('HitLight',-13,.3)
def _(): return [[L(f'k:impactPunch_medium_00{i}',p=1.25,g=0,d=.22,fo=.1),L(['oga:slap-1','f:impact-medium-hard','oga:hammer-1','oga:whip-1'][i],p=[1.2,1.2,1.5,1.3][i],hp=600,lp=8000,g=-6,d=.1,fo=.05)] for i in range(4)]
@rec('HitHeavy',-10,.6)
def _(): return [[L(f'k:impactPunch_heavy_00{i}',p=1.0,g=0,d=.45,fo=.2),L('f:impact-heavy-hard',p=.95+.05*i,g=-1),L(['oga:ground_slam-3','k:impactPlank_medium_001','oga:ground_slam-1','oga:wood_chop-4'][i],p=.95,lp=6000,g=-6,d=.25,fo=.12)] for i in range(4)]
@rec('HitCrit',-8,1.1,room=.12,rs=.8)
def _(): return [[L(f'k:impactPunch_heavy_00{i}',p=.88,g=0,fo=.2),L('f:impact-deep-hard',p=1.25,g=-2,d=.6,fo=.3),L(['oga:ground_slam-2','oga:ground_slam-5','k:impactGlass_heavy_003'][i],g=-4,p=.95,hp=500,fo=.15),L('f:shimmer-short-sparkle',at=.03,g=-9),L('oga:bell-2',at=.01,p=.75,g=-12,fo=.2)] for i in range(3)]
@rec('Block',-13,.6,room=.10,rs=.6)
def _(): return [[L(f'k:impactPlate_medium_00{i}',p=1.15,g=0,d=.4,fo=.2),L(f'k:impactMetal_medium_00{i}',p=.85,g=-4,fo=.12),L('f:impact-medium-firm',g=-5)] for i in range(3)]
@rec('Counter',-11,1.1,room=.16,rs=.9)
def _(): return [[L('k:impactMetal_light_00%d'%[0,3][i],p=.95,g=-2,fo=.2),L('k:drawKnife1',p=1.3,hp=1500,g=-8,d=.25,fo=.12),L(inst([(0,.8,'A5',90),(.05,.8,'E6',86)],GLO),g=0,fo=.5),L('f:shimmer-medium-sparkle',g=-10)] for i in range(2)]
@rec('Guard',-14,.6,room=.12,rs=.6)
def _(): return [[L('f:transform-grow',p=1.5,g=-3,hp=120),L(inst([(0,.4,'D4',80),(0,.4,'A4',74)],11),g=0,fo=.25),L('f:impact-medium-soft',g=-3)]]
@rec('Wrong',-17,.35)
def _(): return [[L(inst([(0,.1,'F3',84),(.09,.16,'D3',80)],MAR),g=0,lp=2200,fo=.1),L('f:notification-failure-thud',p=1.3,d=.25,g=-6,lp=1200,fo=.1)]]
def bells(notes,step=.05): return [[L(inst([(i*step,.7,c,84+3*i) for i,c in enumerate(notes)],GLO),g=0,fo=.45),L(inst([(i*step,.4,c,84) for i,c in enumerate(notes)],MAR),g=-3,fo=.3),L('f:shimmer-short-sparkle',at=.02,g=-14)]]
@rec('Combo2',-15,.8,room=.12,rs=.7)
def _(): return bells(['D5'])
@rec('Combo3',-14,.9,room=.12,rs=.7)
def _(): return bells(['E5','A5'])
@rec('Combo4',-13,.9,room=.12,rs=.7)
def _(): return bells(['G5','D6'])
@rec('Combo5',-12,1.2,room=.14,rs=.8)
def _(): return bells(['A5','D6','A6'],.045)
@rec('RageFull',-12,1.6,room=.2,rs=1.0)
def _(): return [[L('f:riser-1s-strong',s=.45,d=.7,g=-3,p=1.1,hp=120,fi=.1,fo=.15),L('f:impact-deep-firm',at=.55,p=1.2,g=-1,d=.6,fo=.35),L(inst([(0,.12,'D4',100),(.12,.12,'A4',100),(.24,.9,'D5',112)],61),at=.32,g=0,fo=.4),L('f:shimmer-medium-sparkle',at=.55,g=-10)]]
@rec('UltCharge',-11,1.5,room=.2,rs=1.0)
def _(): return [[L('f:riser-1s-strong',p=1.0,g=0,hp=90,fo=.1),L('f:reverse-whoosh-medium-strong',at=.3,g=-4,p=1.0),L('oga:portal-2',p=.8,hp=300,lp=6000,g=-14,fi=.2,fo=.2),L(inst([(i*.09,.12,c,60+i*5) for i,c in enumerate(('D4','A4','D5','E5','A5','D6','E6','A6','D7'))],46),at=.2,g=-6,fo=.3)]]
@rec('KO',-9,2.0,room=.22,rs=1.2)
def _(): return [[L('f:cinematic-slam-big',g=0,d=1.6,fo=.7),L('k:impactPunch_heavy_001',p=.8,g=-1),L('f:faller-1s-strong',at=.08,g=-6,fo=.4),L('oga:ground_slam-1',p=.8,g=-5)]]
# ---- theo hệ
@rec('FireRoar',-11,1.2,room=.10,rs=.7)
def _(): return [[L('oga:whoosh-3',s=[.3,1.4,2.6][i],d=.8,p=.8,hp=90,lp=5000,g=0,fi=.05,fo=.45),L('f:whoosh-medium-hard',p=.8,g=-1,hp=80,lp=4000,fo=.2),L('oga:campfire-2',s=[.4,1.2,2.2][i],d=.9,p=1.1,hp=400,at=.05,g=-5,fi=.03,fo=.4)] for i in range(3)]
@rec('WaterHit',-11,1.2,room=.08,rs=.6)
def _(): return [[L('oga:splash-3',s=.0+.2*i,d=.9,p=1.05,hp=120,g=-2,fi=.01,fo=.5),L('oga:splash-2',p=.8,g=0),L('f:whoosh-medium-hard',p=.9,lp=2500,g=-4,fo=.2),L('oga:ocean_wave-3',s=.4,d=.8,at=.05,p=1.2,g=-8,fi=.05,fo=.5)] for i in range(3)]
@rec('Zap',-11,.8,room=.12,rs=.7)
def _():
    o=[]
    for i in range(3): o.append([L('oga:electric-1',s=[.3,1.6,3.1][i],d=.32,p=1.1,hp=400,lp=10000,g=-1,fi=.002,fo=.18),L('oga:thunder-1',s=.15,d=.5,p=1.6,hp=80,g=-3,fi=.004,fo=.3),L('oga:whip-1',p=1.1,hp=900,g=-5,d=.25,fo=.1),L('oga:bell-2',p=1.4,g=-15,fo=.2)])
    return o
@rec('Anvil',-10,1.2,room=.16,rs=.9)
def _(): return [[L(['oga:clang-4','k:impactMetal_heavy_001','k:impactMetal_light_000'][i],p=[.8,.75,.6][i],g=-2,fo=.2),L('oga:clang-1',p=1.4,g=-3,d=.9,fo=.5),L('f:impact-heavy-hard',g=0),L('k:impactMining_002',p=.9,g=-6)] for i in range(3)]
@rec('DarkWhoosh',-12,1.2,room=.24,rs=1.2)
def _(): return [[L('f:reverse-whoosh-medium-strong',p=.72+.05*i,lp=2600,hp=60,g=0,fo=.12),L('f:bass-rumble-short',p=1.2,g=-3,d=.9,fi=.05,fo=.4),L('oga:portal-4',p=.62,g=-10,at=.1,lp=2500,fo=.3),L('f:whoosh-slow-hard',at=.15,p=.8,lp=2200,g=-4,fo=.3)] for i in range(2)]
@rec('LightHit',-13,1.2,room=.25,rs=1.2)
def _(): return [[L(inst([(0,.8,a,84),(.03,.8,b,80),(.06,.8,c,78)],GLO),g=-1,fo=.6),L('f:shimmer-medium-bright',g=-5,fo=.5),L('f:whoosh-fast-medium',p=.9,hp=300,g=-4),L('oga:chime-2',p=1.5,g=-10,d=.7,fo=.4)] for a,b,c in (('A5','D6','A6'),('G5','D6','G6'),('E5','A5','E6'))]
@rec('Boom',-8,1.5,room=.12,rs=.9)
def _(): return [[L('f:impact-deep-hard',p=1.0+.07*i,g=0,d=1.0,fo=.5),L(['oga:ground_slam-1','oga:ground_slam-3','oga:drum-3'][i],p=.75,g=-2,fo=.2),L('oga:thunder-1',s=.1+.3*i,d=.9,p=1.2,g=-7,fi=.005,fo=.6),L('oga:campfire-3',s=.3*i,d=.7,at=.08,hp=600,g=-14,fi=.02,fo=.4)] for i in range(3)]
@rec('Drum',-10,1.1,room=.2,rs=1.0)
def _(): return [[L(inst([(0,.9,45,118)],116),g=0,fo=.5),L(inst([(0,.9,'D2',110)],47),g=-5,fo=.5),L('oga:drum-2',g=-6,p=.9)]]
# ---- quái, nét vẽ
def poof(i,d=.26):   # xì khói mềm
    t=np.linspace(0,1,int(d*R)); x=noise(d,260,1900+250*i,800+i)*np.minimum(1,t/.05)*(1-t)**1.8; return x
def blip(f0,f1,d=.09):   # bụp tròn: sin trượt nhanh lên
    n=int(d*R); t=np.linspace(0,1,n); f=f0*(f1/f0)**t; return np.sin(2*np.pi*np.cumsum(f)/R)*np.exp(-t*4.2)
@rec('MonsterPop',-15,.4)
def _(): return [[L(blip([300,260,340,280,320][i],[780,640,900,720,840][i]),s=0,g=0,fi=.002,fo=.03),L(poof(i),s=0,at=.004,g=-5,fi=.004,fo=.12),L(['k:impactSoft_medium_000','k:impactSoft_medium_002','k:impactSoft_medium_001','k:impactSoft_medium_004','k:impactSoft_medium_003'][i],p=1.4,g=-6,lp=1500,d=.12,fo=.06)] for i in range(5)]
@rec('MonsterRoar',-11,1.6,room=.14,rs=.8)
def _(): return [[L(['oga:roar-4','oga:roar-5','oga:roar-2'][i],p=[.8,.75,1.0][i],s=[None,None,.3][i],d=1.2,hp=60,g=0,fo=.4),L('f:bass-rumble-short',g=-6,p=1.1,d=.9,fo=.4)] for i in range(3)]
@rec('MonsterHurt',-15,.4)
def _(): return [[L(['oga:squish-3','oga:squish-4','oga:frog-4'][i],p=[.9,.95,1.2][i],g=0,lp=5000),L('k:impactPunch_medium_00%d'%i,p=1.3,g=-3,d=.18,fo=.08)] for i in range(3)]
@rec('Boing',-15,.7,room=.05)
def _():   # bật lò xo: cao độ rung lên rồi tắt
    o=[]
    for i in range(2):
        t=np.arange(int(.55*R))/R; f=[190,230][i]*(1+.55*np.exp(-t/.18)*np.sin(2*np.pi*(13+9*t)*t)+.5*t); ph=2*np.pi*np.cumsum(f)/R; x=(np.sin(ph)+.35*np.sin(2*ph)+.15*np.sin(3*ph))*np.exp(-t/.17)
        o.append([L(x,s=0,g=0,lp=4500,fi=.003,fo=.15),L('oga:pop-5',p=1.0,g=-9)])
    return o
@rec('Thunder',-10,2.4,room=.25,rs=1.6)
def _(): return [[L('oga:thunder-1',s=[.1,.4][i],d=2.0,p=[.85,.7][i],hp=40,g=0,fi=.004,fo=1.1),L('f:bass-rumble-short',p=.8,at=.1,g=-5,fo=.6),L('oga:electric-1',s=[.3,3.1][i],d=.2,hp=900,g=-9,fo=.12)] for i in range(2)]
@rec('SealBreak',-13,.8,room=.12,rs=.7)
def _(): return [[L(['k:impactGlass_medium_000','k:impactGlass_medium_003','oga:dishes-2'][i],p=1.15,hp=600,g=-4,fo=.15,d=.35),L(inst([(0,.3,'D6',88),(.03,.4,'A6',84)],9),g=0,fo=.25),L('f:shimmer-short-bright',at=.02,g=-7),L('f:impact-medium-hard',g=-3)] for i in range(3)]
@rec('DrawOk',-15,.7,room=.12,rs=.7)
def _(): return [[L(inst([(0,.3,'D5',84),(.045,.5,'A5',88)],CEL),g=0,fo=.3),L(inst([(0,.3,'D5',84),(.045,.3,'A5',88)],MAR),g=-3,fo=.2),L('f:swish-soft',p=1.3,g=-8)]]
@rec('WaveIn',-13,1.6,room=.18,rs=1.0)
def _(): return [[L(inst([(0,.7,43,108),(.18,.7,43,84),(.36,.9,38,116)],116),g=0,fo=.4),L(inst([(.36,.8,'D4',98),(.36,.8,'A4',94)],60),g=-5,fo=.4),L('f:whoosh-medium-medium',at=.05,g=-8,p=.9)]]
@rec('Heal',-15,1.2,room=.2,rs=1.0)
def _(): return [[L(inst([(i*.07,.6,c,58+4*i) for i,c in enumerate(('G4','D5','G5','A5','D6'))],46),g=0,fo=.5),L('f:shimmer-medium-soft',at=.1,g=-9)]]
