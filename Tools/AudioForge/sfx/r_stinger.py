"""Nhạc ngắn thắng / thua / cồng mở trận / tiến hoá: trộn stereo bằng máy soạn nhạc"""
from lib import *
import eng
REC={}
def rec(name,target,maxd=None):
    def deco(f): REC[name]=(f,target,maxd,0,0); return f
    return deco
def band(bpm,bars,tail,parts,room=(1.6,6500),target=-15):
    s=eng.Song(bpm,bars,tail=tail,seed=3)
    for nm,prog,kw in parts: s.t(nm,prog,**kw)
    return s,lambda: eng.mix(s,loop=False,room=room,target=target,thr=-16,ratio=1.8,verbose=False,air=1)
@rec('Win',-14.5,5.2)
def _():
    s,go=band(132,2,3.4,[('tpt',56,dict(lvl=0,rev=.3)),('hrn',60,dict(lvl=-4,pan=-.2,rev=.35)),('str',48,dict(lvl=-5,pan=.2,rev=.35)),('glo',9,dict(lvl=-9,pan=.35,rev=.4)),('mar',12,dict(lvl=-6,pan=-.35,rev=.25)),('bass',32,dict(lvl=-6,rev=.1)),('tim',47,dict(lvl=-6,rev=.3)),('harp',46,dict(lvl=-8,rev=.4)),('cym',0,dict(drum=True,lvl=-10,rev=.3)),('dr',16,dict(drum=True,lvl=-8,rev=.15))])
    s.mel('tpt',0,'A4/.33 A4/.33 A4/.34 D5/1 A4/.5 D5 F#5/1 | E5/.5 F#5 A5/3',100,.9); s.mel('hrn',0,'F#4/1 A4 F#4 D5|C#5/1 D5/3',92); s.mel('mar',0,'A4/.33 A4 A4/.34 D5/1 A4/.5 D5 F#5/1|E5/.5 F#5 A5/1 -/2',90,.6)
    s.mel('str',0,'D4+F#4+A4/2 D4+G4+B4/2|C#4+E4+A4/1 D4+F#4+A4+D5/3.2',92); s.mel('bass',0,'D2/2 G2|A2/1 D2/3',92); s.mel('glo',0,'-/4|-/1 D6/.25 F#6 A6 D7/1.5',70); s.mel('harp',0,'-/4|D4/.12 F#4 A4 D5 F#5 A5 D6 F#6 A6/2',70)
    for q in (0,.33,.66,1,4,5): s.tr['tim'].add(q,.4,38 if q!=4 else 45,96)
    s.tr['cym'].add(5,3,49,100); s.tr['dr'].add(5,.4,36,110); [s.tr['dr'].add(4+k*.125,.1,38,50+k*7) for k in range(8)]
    return [go()]
@rec('Lose',-17.5,4.6)
def _():
    s,go=band(84,2,2.6,[('cla',71,dict(lvl=0,rev=.4)),('pno',0,dict(bank=8,lvl=-5,rev=.35)),('str',49,dict(lvl=-8,rev=.45)),('piz',45,dict(lvl=-8,rev=.3)),('vib',11,dict(lvl=-9,rev=.4))],room=(1.9,5000),target=-18)
    s.mel('cla',0,'A4/.5 G4 E4/1 F4/.5 E4 D4/1|C4/.5 D4 F4/2.6',78); s.mel('pno',0,'F3+A3+C4/2 D3+F3+A3/2|Bb2+F3+D4/1 F3+A3+C4/3',58); s.mel('str',0,'F3+C4/2 D3+A3/2|Bb2+F3/1 F3+C4/3',50); s.mel('piz',0,'F3/1 -/1 D3/1 -/1|Bb2/1 F3/1 -/2',70); s.mel('vib',0,'-/4|-/1.5 A5/.5 C6/2',56)
    return [go()]
@rec('Fight',-13.5,2.6)
def _():   # cồng + trống hội mở trận
    s,go=band(120,1,2.2,[('tai',116,dict(lvl=0,rev=.3)),('cym',0,dict(drum=True,lvl=-3,rev=.35)),('brs',61,dict(lvl=-5,rev=.35)),('tim',47,dict(lvl=-4,rev=.3)),('gong',14,dict(lvl=-9,rev=.4))],target=-14)
    for q,p,v in ((0,40,120),(.0,43,104),(.02,36,116)): s.tr['tai'].add(q,1.2,p,v)
    s.tr['cym'].add(0,3,49,112); s.tr['cym'].add(0,3,52,104); s.mel('brs',0,'D4+A4+D5/1.6',110); s.tr['tim'].add(0,1.5,38,118); s.tr['gong'].add(0,2,50,90)
    return [go()]
@rec('BossIn',-13.5,3.4)
def _():
    s,go=band(100,1,3.0,[('low',43,dict(lvl=-2,rev=.3)),('brs',58,dict(lvl=0,rev=.4)),('cho',52,dict(lvl=-3,rev=.5)),('tai',116,dict(lvl=0,rev=.3)),('cym',0,dict(drum=True,lvl=-8,rev=.4))],room=(2.2,5000),target=-14)
    s.mel('brs',0,'C2+C3+G3/2.4',116,trans=2); s.mel('low',0,'C2+C3/2.6',116,trans=2); s.mel('cho',0,'C4+Eb4+F#4/2.4',104,trans=2); s.tr['tai'].add(0,2,36,122); s.tr['tai'].add(1,2,36,100); s.tr['tai'].add(1.5,2,40,108); s.tr['cym'].add(0,3,52,100)
    return [go()]
@rec('Evolve',-15,7.0)
def _():   # mở kén: hạc cầm + dàn dây dâng lên rồi vỡ oà
    s,go=band(120,2,4.2,[('harp',46,dict(lvl=-3,rev=.45)),('str',48,dict(lvl=-2,rev=.45)),('glo',9,dict(lvl=-7,pan=.3,rev=.5)),('hrn',60,dict(lvl=-3,rev=.4)),('cho',53,dict(lvl=-5,rev=.5)),('cym',0,dict(drum=True,lvl=-9,rev=.4)),('tim',47,dict(lvl=-5,rev=.35)),('cel',8,dict(lvl=-6,pan=-.3,rev=.45))],room=(2.4,6500),target=-15)
    s.mel('harp',0,'D4/.125 G4 A4 D5 G5 A5 D6 G6 D7/1',88); s.mel('str',0,'G4+B4+D5+G5/3 A4+D5+F#5+A5/3.2',96); s.mel('hrn',0,'D5/1.5 G5/.5 B5/1 A5/3.2',96); s.mel('glo',0,'-/1 B6/.25 A6 G6 D6 G6/.5 A6 D7/2.5',72); s.mel('cho',0,'G4+B4+D5/3 A4+D5+F#5/3.2',84); s.mel('cel',0,'-/3 D6/.25 F#6 A6 D7 A6 D7/2',74)
    s.tr['cym'].add(0,3,49,104); s.tr['cym'].add(3,3,57,92); s.tr['tim'].add(0,1,43,104); s.tr['tim'].add(3,1.5,38,108)
    return [go()]
