from eng import *
s=Song(108,72,seed=21)
s.t('stl',25,lvl=-7,pan=-.35,rev=.16,hum=.006,hp=110)
s.t('nyl',24,lvl=-9,pan=.38,rev=.2,hum=.007)
s.t('bass',32,lvl=-4.5,rev=.05,lp=2400)
s.t('whi',74,lvl=0,pan=.05,rev=.35,hum=.012,lp=7000)
s.t('flu',73,lvl=-1,pan=.2,rev=.36,hum=.012)
s.t('acc',21,bank=8,lvl=-8,pan=-.25,rev=.3,lp=6500)
s.t('str',48,lvl=-8,pan=-.1,rev=.42,hp=170)
s.t('vln',40,lvl=-2.5,pan=-.12,rev=.4,lp=7500)
s.t('mar',12,lvl=-7,pan=.45,rev=.3)
s.t('glo',9,lvl=-14,pan=.4,rev=.45)
s.t('pno',0,bank=8,lvl=-4,pan=.1,rev=.28)
s.t('dr',40,drum=True,lvl=-11,rev=.14,hum=.006)
s.t('per',0,drum=True,lvl=-16,pan=.3,rev=.18)
A='G|D/F#|Em7|Cadd9|G/B|C|Am7|D7sus D7'; A2='G|D/F#|Em7|Cadd9|G/B|C|Am7 D7|G'
Bp='Em7|Bm7|Cmaj7|G|Em7|Bm7|Am7|D7sus D7'; C='Cmaj7|D|Bm7|Em7|Cmaj7|D|G|G'; V='G|Cadd9|G|D7sus'
form=[('I',V),('A',A),('A1',A2),('B',Bp),('A2',A2),('C',C),('B1',Bp),('A3',A),('A4',A2),('O',V)]
mA='D5/1 G5 B5/1.5 A5/.5|A5/1.5 G5/.5 F#5/1 D5|E5/1 G5 B5 A5/.5 G5|E5/3 D5/1|D5/1 G5 B5/1.5 C6/.5|C6/1 B5/.5 A5 G5/1 E5|C5/1 E5 A5 G5/.5 E5|G5/1.5 F#5/.5 D5/2'
mA2='D5/1 G5 B5/1.5 A5/.5|A5/1.5 G5/.5 F#5/1 D5|E5/1 G5 B5 A5/.5 G5|E5/3 D5/1|D5/1 G5 B5/1.5 C6/.5|C6/1 B5/.5 A5 G5/1 E5|C5/.5 E5 A5/1 F#5/.5 A5 G5 F#5|G5/3 -/1'
mB='B5/1.5 A5/.5 G5/1 E5|F#5/1.5 E5/.5 D5/2|E5/1 G5/.5 E5 C5/1 E5|D5/3 -/1|B5/1.5 A5/.5 G5 A5 B5/1|D6/1.5 B5/.5 A5/1 F#5|G5/1 E5 C5 E5|G5/1.5 F#5/.5 F#5/2'
b0=0; pv=pg=ps=None; sec={}
for name,pr in form:
    bs=bars_of(pr); sec[name]=b0
    for i,bar in enumerate(bs):
        bt=(b0+i)*4
        for off,ln,c in bar:
            bp,r,pcs=chord(c); v=voice(pcs,50,69,4,pv); pv=v; p3=voice(pcs,55,72,3,ps,rootless=True); ps=p3
            lo=[x for x in range(33,45) if x%12==bp][0]; fi=lo+7 if lo<=38 else lo-5
            gb=[x for x in range(40,52) if x%12==bp][0]
            # Travis picking
            pick=[(0,gb),(.5,v[2]),(1,gb+12 if gb<46 else gb+7),(1.5,v[3]),(2,gb+7 if gb<46 else gb-5),(2.5,v[2]),(3,gb+12 if gb<46 else gb+7),(3.5,v[1])]
            for q,x in pick:
                if off*4<=q<(off+ln)*4: s.tr['stl'].add(bt+q,.95,x,(66 if q%2==0 else 54 if q%1==0 else 60))
            if name in('A1','B','A2','B1','A3','A4'):
                for q,d,vl in ((1,1,46),(1.5,-1,32),(3,1,48),(3.5,-1,34)):
                    if off*4<=q<(off+ln)*4:
                        for k,x in enumerate(v if d>0 else v[::-1][:3]): s.tr['nyl'].add(bt+q+k*.018,.45,x+(12 if x<57 else 0),vl)
            if name!='I':
                s.tr['bass'].add(bt+off*4,1.6 if ln==1 else 1.0,lo,74)
                if ln==1: s.tr['bass'].add(bt+2,1.0,fi,62); 
                if name in('B','A2','B1','A4') and ln==1: s.tr['bass'].add(bt+3.5,.45,lo+2 if i%2 else fi,54)
            if name in('B','B1','C','A4'):
                for x in p3: s.tr['str'].add(bt+off*4,ln*4*1.02,x,54)
            if name in('A2','A3','A4'):
                for x in p3[1:]: s.tr['acc'].add(bt+off*4,ln*4*.96,x,52)
            if name in('C','O','I'):
                a=[p3[0],p3[1],p3[2],p3[1]+12,p3[2],p3[1]]; 
                for k,q in enumerate((0,.75,1.5,2,2.75,3.5)):
                    if off*4<=q<(off+ln)*4: s.tr['mar'].add(bt+q,.6,a[k]+12,58-(k%2)*8)
        if name not in('I','C','O'):
            for q in range(4):
                if q in(0,2): s.tr['dr'].add(bt+q,.2,36,50)
                else: s.tr['dr'].add(bt+q,.2,37 if name in('A','A1') else 38,44)
            for k in range(8): s.tr['per'].add(bt+k*.5,.1,82,(50 if k%4==2 else 34 if k%2==0 else 28))
            if name in('A2','A4','B1'):
                for q in(1,3): s.tr['per'].add(bt+q,.1,54,40)
            if i==len(bs)-1:
                for k,q in enumerate((3,3.33,3.66)): s.tr['dr'].add(bt+q,.1,38,36+k*8)
        elif name=='C':
            for q in(0,2.5): s.tr['dr'].add(bt+q,.2,36,40)
    b0+=len(bs)
s.mel('glo',0,'-/2 D6/.5 G6 B6/1|-/4|-/2 D6/.5 G6 A6/1|-/4',44)
s.mel('whi',sec['A'],mA,84); s.mel('whi',sec['A1'],mA2,88)
s.mel('flu',sec['A1'],'-/4|-/2 A5/.5 B5 D6/1|-/4|G5/.5 A5 B5 D6 E6/1 D6|-/4|-/2 E6/1 C6|A5/2 C6|B5/3 -/1',56)
s.mel('vln',sec['B'],mB,82); s.mel('glo',sec['B'],'-/4|-/2 D6/.5 F#6 A6/1|-/4|-/1 B5/.5 D6 G6/1 -/1|-/4|-/2 D6/.5 F#6 A6/1|-/4|-/4',46)
s.mel('whi',sec['A2'],mA2,90); s.mel('acc',sec['A2'],'B4/2 D5|D5/2 A4|G4/2 B4|G4/3 -/1|G4/2 D5|E5/2 C5|E4/2 C5|B4/3 -/1',66)
s.mel('flu',sec['C'],'E5/1.5 G5/.5 B5/2|A5/1.5 F#5/.5 D5/2|D5/1.5 F#5/.5 A5/2|G5/1.5 E5/.5 B4/2|C5/1 E5 G5 B5|A5/1 F#5 D5 A5|G5/4|-/2 D5/.5 E5 F#5 A5',74)
s.mel('vln',sec['B1'],mB,86); s.mel('flu',sec['B1'],'G5/2 E5|D5/2 B4|C5/2 G5|B4/1 D5 G5 -|G5/2 E5|F#5/2 D5|E5/2 A5|C5/2 A4',62)
s.mel('pno',sec['A3'],mA,80); s.mel('pno',sec['A3'],mA,58,trans=-12)
s.mel('whi',sec['A4'],mA2,92); s.mel('vln',sec['A4'],mA2,66,trans=-12); s.mel('glo',sec['A4'],mA2,44,trans=12)
s.mel('glo',sec['O'],'-/2 D6/.5 G6 B6/1|-/4|-/2 D6/.5 G6 A6/1|-/4',44)
if __name__=='__main__': save(mix(s,room=(1.6,7000),target=-18,air=1),'Walk')
