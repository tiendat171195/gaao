from eng import *
import sys
def base(bpm,bars,seed):
    s=Song(bpm,bars,seed=seed,tail=5)
    s.t('spi',48,lvl=-5,pan=-.25,rev=.22,hum=.004,hp=170); s.t('low',43,lvl=-8,pan=.15,rev=.18,hum=.004,hp=45)
    s.t('bass',33,lvl=-3.5,rev=.03,hum=.004,lp=2600); s.t('brs',61,lvl=-3,pan=.15,rev=.32,hum=.006); s.t('hrn',60,lvl=0,pan=-.12,rev=.36,hum=.006)
    s.t('tpt',56,lvl=0,pan=.08,rev=.32,hum=.006,lp=8000); s.t('vln',48,bank=20,lvl=-2,pan=-.2,rev=.34,hum=.006,hp=200)
    s.t('piz',45,lvl=-6,pan=.35,rev=.3,hum=.005); s.t('mar',12,lvl=-5,pan=.42,rev=.25,hum=.004); s.t('xyl',13,lvl=-10,pan=-.4,rev=.3,hum=.004)
    s.t('flu',72,lvl=-6,pan=.25,rev=.35); s.t('cho',52,lvl=-6,rev=.45,hp=180); s.t('tim',47,lvl=-5,rev=.3,hum=.004)
    s.t('kot',107,lvl=-3,pan=-.35,rev=.28,hum=.004); s.t('sha',77,lvl=0,pan=.1,rev=.38,lp=8000); s.t('gtr',28,lvl=-9,pan=-.45,rev=.12,hum=.004)
    s.t('tai',116,lvl=-3,rev=.25,hum=.004); s.t('dr',16,drum=True,lvl=-3.5,rev=.10,hum=.003,hv=5); s.t('per',0,drum=True,lvl=-12,pan=.3,rev=.18,hum=.004); s.t('cym',0,drum=True,lvl=-10,rev=.3)
    return s
def drums(s,bt,kind,i,n,fill):
    d=s.tr['dr']
    if kind=='rock':
        for q in ((0,1.5,2.5) if i%2==0 else (0,.75,2.5,3.5)): d.add(bt+q,.2,36,100 if q==0 else 84)
        for q in (1,3): d.add(bt+q,.2,38,98)
        for k in range(8): d.add(bt+k*.5,.2,42 if k!=7 or i%2==0 else 46,62 if k%2==0 else 46)
        for q in (1.75,3.25): d.add(bt+q,.1,38,34)
    elif kind=='half':
        for q in (0,2.5): d.add(bt+q,.2,36,92)
        d.add(bt+2,.2,37,70)
        for k in range(8): d.add(bt+k*.5,.2,42,44 if k%2 else 54)
    elif kind=='drive':
        for q in range(4): d.add(bt+q,.2,36,96)
        for q in (1,3): d.add(bt+q,.2,38,94)
        for k in range(8): d.add(bt+k*.5,.2,42 if k%2==0 else 46,46 if k%2==0 else 58)
    elif kind=='tribal':
        t=s.tr['tai']
        for q,v,p in ((0,104,40),(.75,70,47),(1.5,84,43),(2,92,40),(2.75,70,47),(3.25,66,47),(3.5,84,43)): t.add(bt+q,.6,p,v)
        for q in (1,3): d.add(bt+q,.2,38,76)
        for k in range(16): s.tr['per'].add(bt+k*.25,.1,82,54 if k%4==0 else 38 if k%2==0 else 26)
    if fill:
        for k in range(8): d.add(bt+2+k*.25,.1,(38,38,48,48,45,45,41,41)[k],70+k*5)
    if n=='crash': s.tr['cym'].add(bt,2,49,92)
def bed(s,form,ost,kinds,low=33):
    b0=0; pv=ps=None; sec={}
    for name,pr in form:
        bs=bars_of(pr); sec[name]=b0; k=kinds[name]
        for i,bar in enumerate(bs):
            bt=(b0+i)*4
            drums(s,bt,k.get('dr'),i,'crash' if i==0 and k.get('crash') else 0,k.get('fill') and i==len(bs)-1)
            for off,ln,c in bar:
                bp,r,pcs=chord(c); lo=[x for x in range(low,low+12) if x%12==bp][0]; v=voice(pcs,55,72,3,ps); ps=v; rr=[x for x in range(55,67) if x%12==r][0]
                if k.get('bass'):
                    for q in range(8):
                        qq=q*.5
                        if off*4<=qq<(off+ln)*4: s.tr['bass'].add(bt+qq,.42,lo+(12 if (q in(3,6) and k['bass']>1) else 0),88 if q%4==0 else 72)
                if k.get('ost'):
                    third=pcs[1]; fifth=pcs[2]
                    def near(pc,b): return min((x for x in range(b-7,b+15) if x%12==pc),key=lambda x:abs(x-b-4))
                    m={'r':rr,'3':rr+(third-r)%12,'5':rr+(fifth-r)%12,'8':rr+12,'2':rr+2 if (third-r)%12==4 else rr+2,'4':rr+5,'7':rr+(11 if False else 10)}
                    o=ost[k['ost']]; st=4/len(o)
                    for q,ch in enumerate(o):
                        if ch=='.': continue
                        if off*4<=q*st<(off+ln)*4: s.tr[k.get('on','spi')].add(bt+q*st,st*.8,m[ch]+k.get('oct',0),(88 if q*st%2==0 else 78 if q*st%1==0 else 66))
                if k.get('stab'):
                    for q in k['stab']:
                        if off*4<=q<(off+ln)*4:
                            for x in v: s.tr['brs'].add(bt+q,.35,x,88)
                if k.get('pad'):
                    for x in v: s.tr[k['pad']].add(bt+off*4,ln*4*1.01,x,72)
                if k.get('low'):
                    for q in range(0,4): 
                        if off*4<=q<(off+ln)*4: s.tr['low'].add(bt+q,.8,lo+12 if lo<36 else lo,84 if q==0 else 70)
                if k.get('gtr'):
                    for q in (0,.5,.75,1.5,2,2.5,2.75,3.5):
                        if off*4<=q<(off+ln)*4:
                            for x in (lo+12,lo+19): s.tr['gtr'].add(bt+q,.2,x,80 if q in(0,2) else 64)
        b0+=len(bs)
    return sec
def battle():
    A='Dm|Dm|Bb|C|Dm|Dm|Gm|A'; B='Bb|C|Am|Dm|Bb|C|F|A'; Br='Dm|Bb|Gm|A|Dm|Bb|C|A'; I='Dm|Dm|Dm|A'
    form=[('I',I),('A',A),('A1',A),('B',B),('Br',Br),('A2',A),('B1',B),('O','Gm|A|Bb|A')]
    s=base(152,56,31); ost={'x':'rr3r5r43','y':'r.35.853r.35.858'}
    K=dict(I=dict(dr='half',ost='x',low=1,fill=1,crash=1),A=dict(dr='rock',ost='x',bass=1,crash=1,gtr=1),A1=dict(dr='rock',ost='x',bass=2,crash=1,gtr=1,stab=(0,1.5,3),fill=1),
      B=dict(dr='drive',ost='x',bass=2,crash=1,pad='hrn',fill=1),Br=dict(dr='half',ost='y',on='mar',low=1,fill=1),A2=dict(dr='rock',ost='x',bass=2,crash=1,gtr=1,stab=(0,1.5,3)),
      B1=dict(dr='drive',ost='x',bass=2,crash=1,pad='hrn',gtr=1,fill=1),O=dict(dr='rock',ost='x',bass=1,stab=(0,.75,1.5,3),fill=1,crash=1))
    sec=bed(s,form,ost,K); s.tr['hrn'].lvl=-7
    mA='D5/1.5 A4/.5 D5 E5 F5/1|E5/.75 D5 C5/.5 D5/2|F5/1.5 D5/.5 F5 G5 A5/1|G5/.75 F5 E5/.5 G5/2|A5/1.5 F5/.5 D5 F5 A5/1|D6/1.5 C6/.5 A5/2|Bb5/1 A5/.5 G5 F5/1 G5|A5/2 C#5/1 E5'
    mB='D5/1.5 F5/.5 Bb5/2|C6/1 Bb5/.5 G5 E5/2|C5/1.5 E5/.5 A5/2|A5/1 F5 D5/2|D5/.5 F5 Bb5/1 D6/2|C6/1.5 Bb5/.5 G5/1 E5|F5/1 A5 C6/2|C#6/1 A5 E5 C#5'
    s.mel('tpt',sec['A'],mA,92,.86); s.mel('vln',sec['A1'],mA,96,.9,trans=0); s.mel('tpt',sec['A1'],mA,84,.86); s.mel('xyl',sec['A1'],mA,80,.5,trans=12)
    s.mel('vln',sec['B'],mB,98); s.mel('flu',sec['B'],mB,78,trans=12)
    s.mel('piz',sec['Br'],'D5/.5 -/.5 F5/.5 A5 -/.5 D6 A5/1|Bb5/.5 -/.5 F5/.5 D5 -/.5 F5 Bb4/1|G5/.5 -/.5 Bb5/.5 D6 -/.5 Bb5 G5/1|A5/.5 G5 F5 E5 C#5/1 -/1|D5/.5 -/.5 F5/.5 A5 -/.5 D6 F6/1|D6/.5 -/.5 Bb5/.5 F5 -/.5 Bb5 D6/1|E5/.5 G5 C6/1 E6/.5 D6 C6 G5|A5/.5 C#6 E6/1 A6/1 -/1',92,.6)
    s.mel('flu',sec['Br'],'-/4|-/2 D6/.5 F6 Bb6/1|-/4|-/2 E6/.5 C#6 A5/1|-/4|-/2 D6/.5 F6 Bb6/1|-/4|-/4',80)
    s.mel('tpt',sec['A2'],mA,98,.86); s.mel('vln',sec['A2'],mA,86,trans=12); s.mel('hrn',sec['A2'],'D4/2 F4|D4/2 A4|F4/2 D4|E4/2 G4|D4/2 F4|A4/2 F4|G4/2 Bb4|A4/2 E4',86)
    s.mel('tpt',sec['B1'],mB,96); s.mel('vln',sec['B1'],mB,90,trans=12); s.mel('xyl',sec['B1'],mB,76,.5,trans=12)
    s.mel('brs',sec['O'],'G4+Bb4+D5/1.5 G4+Bb4+D5/.5 Bb4+D5+G5/2|A4+C#5+E5/1.5 A4+C#5+E5/.5 C#5+E5+A5/2|Bb4+D5+F5/1.5 Bb4+D5+F5/.5 D5+F5+Bb5/2|A4+C#5+E5/1 A4+C#5+E5 -/2',98,.8)
    for q in range(16): s.tr['tim'].add((55*4)+q*.25,.3,45 if q<12 else 38,56+q*3)
    s.tr['tim'].add(0,1,38,110); 
    return mix(s,room=(1.4,7000),target=-16,thr=-17,ratio=2.2,air=1.5)
def hunt():
    A='Em|Em|C|D|Em|Em|Am|B7'; B='C|D|G/B|Em|C|D|B|B7'; Br='Em|Em|Am|Am|C|D|Bsus|B7'
    form=[('I','Em|Em|Em|Em'),('A',A),('A1',A),('B',B),('Br',Br),('A2',A),('B1',B),('O','Em|Em|C|B7')]
    s=base(138,56,41); s.tr['kot'].lvl=-2; ost={'m':'r5858532r5858532','k':'r.58.5r.58.5r.5.'}
    K=dict(I=dict(dr='tribal',ost='m',on='mar',crash=1),A=dict(dr='tribal',ost='m',on='mar',bass=1,crash=1,low=1),A1=dict(dr='tribal',ost='m',on='mar',bass=2,crash=1,low=1,stab=(0,2.5),fill=1),
      B=dict(dr='drive',ost='m',on='spi',bass=2,crash=1,pad='hrn',fill=1),Br=dict(dr='tribal',ost='k',on='kot',low=1,pad='cho',fill=1),A2=dict(dr='rock',ost='m',on='spi',bass=2,crash=1,stab=(0,2.5),gtr=1),
      B1=dict(dr='drive',ost='m',on='spi',bass=2,crash=1,pad='hrn',gtr=1,fill=1),O=dict(dr='tribal',ost='m',on='mar',bass=1,crash=1,fill=1))
    sec=bed(s,form,ost,K); s.tr['hrn'].lvl=-7; s.tr['spi'].lvl=-7; s.tr['cho'].lvl=-9
    mA='E5/.5 G5 A5/1 B5/1.5 A5/.5|G5/.5 A5 E5/3|E5/.5 G5 C6/1 B5/1.5 G5/.5|A5/.5 F#5 D5/1 A5/2|B5/.5 D6 E6/1 D6/1.5 B5/.5|A5/.5 B5 G5/1 E5/2|C6/1 B5/.5 A5 E5/1 A5|B5/1 A5/.5 F#5 D#5/1 F#5'
    mB='E5/1 G5 C6/2|D6/1 C6/.5 B5 A5/2|B5/1.5 G5/.5 D5/1 G5|E5/1 F#5 G5/2|E5/.5 G5 C6/1 E6/2|D6/1.5 C6/.5 A5/1 F#5|B5/4|D#5/2 F#5/1 A5'
    s.mel('sha',sec['A'],mA,94); s.mel('kot',sec['A'],'-/3 E5/.5 G5|-/2 B5/.5 A5 G5 E5|-/3 C5/.5 E5|-/2 F#5/.5 A5 D6/1|-/3 E5/.5 B5|-/2 E6/.5 D6 B5 G5|-/3 A5/.5 C6|-/4',88,.8)
    s.mel('vln',sec['A1'],mA,96); s.mel('kot',sec['A1'],mA,86,.8)
    s.mel('tpt',sec['B'],mB,92); s.mel('vln',sec['B'],mB,84)
    s.mel('sha',sec['Br'],'B5/3 A5/.5 G5|E5/4|C6/3 B5/.5 A5|E5/4|G5/2 E5/1 G5|A5/2 F#5/1 A5|B5/4|A5/1 F#5 D#5/2',88)
    s.mel('tpt',sec['A2'],mA,96,.9); s.mel('vln',sec['A2'],mA,92); s.mel('xyl',sec['A2'],mA,76,.5,trans=12)
    s.mel('vln',sec['B1'],mB,98); s.mel('tpt',sec['B1'],mB,92); s.mel('kot',sec['B1'],mB,84,.8,trans=0)
    s.mel('kot',sec['O'],'E5/.5 G5 A5 B5 E6 D6 B5 A5|G5/.5 A5 G5 E5 B4/2|C5/.5 E5 G5 C6 E6 C6 G5 E5|D#5/.5 F#5 A5 B5 D#6/2',90,.8)
    return mix(s,room=(1.5,7000),target=-16,thr=-17,ratio=2.2,air=1.5)
def boss():
    A='Cm|Ab|Fm|G|Cm|Eb|Fm|G'; B='Ab|Bb|Gm|Cm|Ab|Bb|G|G7'; Br='Cm|Cm|Ab|Ab|Fm|Fm|G|G7'
    form=[('I','Cm|Cm|Ab|G'),('A',A),('A1',A),('B',B),('Br',Br),('A2',A),('B1',B),('O','Cm|Ab|Fm|G')]
    s=base(160,56,51); ost={'x':'rr3r5r3r','y':'rr3r5r3rrr3r8r5r'}; s.tr['spi'].lvl=-4.5; s.tr['low'].lvl=-5
    K=dict(I=dict(dr='half',ost='x',oct=-12,on='spi',low=1,crash=1,fill=1,pad='cho'),A=dict(dr='rock',ost='x',bass=1,crash=1,low=1,gtr=1),A1=dict(dr='rock',ost='y',bass=2,crash=1,low=1,gtr=1,stab=(0,1.5,3),fill=1,pad='cho'),
      B=dict(dr='drive',ost='x',bass=2,crash=1,pad='cho',fill=1),Br=dict(dr='half',ost='x',oct=-12,low=1,pad='cho',fill=1),A2=dict(dr='rock',ost='y',bass=2,crash=1,low=1,gtr=1,stab=(0,1.5,3),pad='cho'),
      B1=dict(dr='drive',ost='y',bass=2,crash=1,pad='cho',gtr=1,fill=1),O=dict(dr='rock',ost='x',bass=1,low=1,stab=(0,.75,1.5,3),crash=1,fill=1))
    sec=bed(s,form,ost,K); s.tr['cho'].lvl=-4.5
    mA='C5/2 G4/1 C5|Eb5/2 D5/1 C5|Ab4/2 C5/1 F5|D5/3 B4/1|C5/2 G4/1 C5|Eb5/1 F5 G5/2|Ab5/1.5 G5/.5 F5/1 D5|G5/4'
    mB='C5/1 Eb5 Ab5/2|G5/1 F5 D5/2|Bb4/1 D5 G5/2|Eb5/1.5 D5/.5 C5/2|C5/1 Eb5 Ab5/2|Bb5/1 Ab5 F5/2|G5/2 D5/1 F5|B4/2 D5/1 G5'
    s.mel('hrn',sec['A'],mA,102); s.mel('hrn',sec['A'],mA,90,trans=-12); s.mel('hrn',sec['A1'],mA,104); s.mel('vln',sec['A1'],mA,92,trans=12); s.mel('tpt',sec['A1'],mA,84)
    s.mel('vln',sec['B'],mB,100); s.mel('hrn',sec['B'],mB,88,trans=-12)
    s.mel('sha',sec['Br'],'G5/3 F5/.5 Eb5|D5/4|Eb5/3 D5/.5 C5|G4/4|Ab4/2 C5|F5/3 Eb5/1|D5/4|B4/2 D5',84)
    for i in range(8):
        for q,v,p in ((0,110,36),(1.5,80,43),(2,96,36),(3,76,43),(3.5,84,43)): s.tr['tai'].add((sec['Br']+i)*4+q,.7,p,v)
    s.mel('tpt',sec['A2'],mA,98); s.mel('hrn',sec['A2'],mA,98); s.mel('vln',sec['A2'],mA,90,trans=12)
    s.mel('tpt',sec['B1'],mB,98); s.mel('vln',sec['B1'],mB,96,trans=12); s.mel('hrn',sec['B1'],mB,92,trans=-12)
    s.mel('brs',sec['O'],'C4+G4+C5/1.5 C4+G4+C5/.5 Eb4+G4+C5/2|Ab3+Eb4+C5/1.5 Ab3+Eb4+C5/.5 Ab4+C5+Eb5/2|F4+Ab4+C5/1.5 F4+Ab4+C5/.5 Ab4+C5+F5/2|G4+B4+D5/1 G4+B4+D5 -/2',104,.8)
    for i in (0,1,2,3): 
        for q in (0,2.5,3,3.5): s.tr['tim'].add(i*4+q,.6,[36,36,44,43][i],104 if q==0 else 74)
    for t in s.tr.values():   # soạn ở Đô thứ, phát ở Rê thứ: có đủ Rê - Mi - Sol - La nên nốt thưởng, liên chiêu rơi vào vẫn thuận tai
        if not t.drum: t.n=[(b,d,p+2,v) for b,d,p,v in t.n]
    return mix(s,room=(1.9,6000),target=-16,thr=-17,ratio=2.2,air=1.5)
if __name__=='__main__':
    f=sys.argv[1]; save({'battle':battle,'hunt':hunt,'boss':boss}[f](),{'battle':'Battle','hunt':'Hunt','boss':'Boss'}[f])
