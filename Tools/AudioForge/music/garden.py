from eng import *
s=Song(96,64,swing=.57,seed=11)
s.t('uke',24,bank=8,lvl=-8,pan=-.32,rev=.16,hum=.006,hp=160)
s.t('gtr',24,lvl=-12,pan=.38,rev=.2,hp=110)
s.t('bass',32,lvl=-4.5,pan=0,rev=.05,lp=2600)
s.t('pno',0,bank=8,lvl=-7,pan=.12,rev=.25)
s.t('cla',71,lvl=0,pan=-.08,rev=.32,hum=.012)
s.t('flu',73,lvl=0,pan=.15,rev=.36,hum=.012)
s.t('glo',9,lvl=-13,pan=.42,rev=.45,lp=8000)
s.t('cel',8,lvl=-9,pan=-.45,rev=.45)
s.t('piz',45,lvl=-7,pan=.28,rev=.35)
s.t('str',49,lvl=-11,pan=-.1,rev=.45,hp=180)
s.t('mar',12,lvl=-8,pan=-.5,rev=.3)
s.t('dr',40,drum=True,lvl=-10,rev=.14,hum=.007,hv=7)
s.t('per',0,drum=True,lvl=-17,pan=.25,rev=.18,hum=.008,hv=8)
A='Fmaj7|Dm9|Gm9|C13|Am7|Dm9|Gm7 C7|F6'
A2='Fmaj7|Dm9|Gm9|C13|Am7|Dm9|Gm7 C7|F6 F7'
B1='Bbmaj7|Bbm6|Am7|D7|Gm7|C9|F6|F7'
B2='Bbmaj7|Bbm6|Am7|Dm7|Gm7|C9|F6|Gm7 C7'
C='Bbmaj7|Am7|Gm7|F6|Bbmaj7|Am7|Gm7|C7sus C7'
V='F6|Gm7 C7|F6|Gm7 C7'
form=[('I',V),('A',A),('A1',A2),('B1',B1),('B2',B2),('C',C),('A3',A),('A4',A),('O',V)]
mA='C5/1.5 D5/.5 C5 A4 F4/1 | A4/1.5 C5/.5 A4/1 F4 | Bb4/1.5 A4/.5 G4 A4 Bb4/1 | D5/1 C5/.5 Bb4 G4/2 | C5/1.5 D5/.5 E5 C5 A4/1 | F5/1.5 E5/.5 D5/1 A4 | Bb4/.5 D5 F5 D5 E5 D5 C5 Bb4 | A4/3 -/1'
mA2='C5/1.5 D5/.5 C5 A4 F4/1 | A4/1.5 C5/.5 A4/1 F4 | Bb4/1.5 A4/.5 G4 A4 Bb4/1 | D5/1 C5/.5 Bb4 G4/2 | C5/1.5 D5/.5 E5 C5 A4/1 | F5/1.5 E5/.5 D5/1 A4 | Bb4/.5 D5 G5/1 F5/.5 E5 D5 E5 | F5/2.5 -/.5 C5/.5 Eb5'
mB1='D5/2 F5/1 A5 | G5/2 F5/1 Db5 | C5/2 E5/1 G5 | F#5/2 E5/1 C5 | Bb4/1 D5 F5 A5 | G5/1.5 E5/.5 D5/1 C5 | A4/1 C5 F5/2 | Eb5/1.5 D5/.5 C5/2'
mB2='D5/2 F5/1 A5 | Bb5/1.5 A5/.5 G5/1 F5 | E5/1.5 F5/.5 G5/1 C5 | F5/1.5 E5/.5 D5/2 | G5/1 F5/.5 D5 Bb4/1 D5 | E5/1 D5/.5 C5 Bb4/1 G4 | A4/1.5 G4/.5 F4/2 | -/4'
b0=0; pv=None; pg=None; pp=None; import itertools
sec={}
for name,pr in form:
    bs=bars_of(pr); sec[name]=b0
    for i,bar in enumerate(bs):
        B=b0+i; bt=B*4; full=name in('A1','B1','B2','A3','A4')
        # ukulele: xuống - xuống lên - lên xuống lên
        for (off,ln,c) in bar:
            bp,r,pcs=chord(c); v=voice(pcs,60,76,4,pv); pv=v; g=voice(pcs,52,69,4,pg,rootless=True); pg=g; p3=voice(pcs,55,72,3,pp,rootless=True); pp=p3
            pat=[(0,1,58),(1,1,66),(1.5,-1,42),(2.5,-1,46),(3,1,64),(3.5,-1,44)] if name not in('C',) else [(0,1,46),(2,1,42)]
            for (q,dr,vel) in pat:
                if not(off*4<=q<(off+ln)*4): continue
                ns=v if dr>0 else v[::-1][:3]
                for k,x in enumerate(ns): s.tr['uke'].add(bt+q+k*.022,(.42 if q in(1,3) else .9) if name!='C' else 1.9,x,vel-k*3+(4 if i%4==0 and q==0 else 0))
            # đàn guitar rải nhẹ ở B, C
            if name in('B1','B2','C','A3'):
                ar=[g[0],g[2],g[1],g[3],g[2],g[1],g[3],g[2]]
                for k in range(8):
                    q=k*.5
                    if off*4<=q<(off+ln)*4: s.tr['gtr'].add(bt+q,.9,ar[k],50+(8 if k%4==0 else 0))
            # bass
            lo=[x for x in range(33,46) if x%12==bp][0]; fi=lo+7 if lo+7<=48 else lo-5
            nx=(bs[i+1][0][2] if i+1<len(bs) else pr.split('|')[0].split()[0]); 
            if name!='I' or i>=2:
                if ln==1:
                    s.tr['bass'].add(bt,1.4,lo,78)
                    if name!='C': s.tr['bass'].add(bt+2,1.0 if full else 1.5,fi,66)
                    if full:
                        nb=[x for x in range(33,46) if x%12==chord(nx)[0]][0]
                        s.tr['bass'].add(bt+3.5,.45,nb+(1 if nb<lo else -1),56)
                        if i%2: s.tr['bass'].add(bt+3,.45,lo+12 if lo<38 else lo,58)
                else:
                    s.tr['bass'].add(bt+off*4,1.2,lo,74); 
                    if full: s.tr['bass'].add(bt+off*4+1.5,.45,fi,56)
            # piano chêm phách lệch
            if name in('A1','B1','B2','A4','O'):
                for q in ((1.5,2.5) if i%2==0 else (1.5,3.5)):
                    if off*4<=q<(off+ln)*4:
                        for x in p3: s.tr['pno'].add(bt+q,.55,x,46)
            if name=='C':
                ar=voice(pcs,57,77,4); 
                for k,x in enumerate((ar+ar[::-1][1:3]+[ar[1],ar[2]])[:8]):
                    if off*4<=k*.5<(off+ln)*4: s.tr['pno'].add(bt+k*.5,1.2,x+(12 if k in(3,) else 0),56-(k%2)*8)
            # pizzicato
            if name in('I','A','A1','A4','O'):
                pz=voice(pcs,60,74,2,rootless=True)
                for q in ((1,3) if name!='A4' else (1,2.5,3)):
                    if off*4<=q<(off+ln)*4:
                        for x in pz: s.tr['piz'].add(bt+q,.4,x,62)
            # dây kéo
            if name in('B1','B2','A4','C'):
                for x in voice(pcs,55,74,3,rootless=True): s.tr['str'].add(bt+off*4,ln*4*1.02,x,48 if name!='B2' else 58)
        # trống chổi
        if name not in('I','C') or (name=='I' and i>=2):
            soft=name in('A','I')
            for q in range(4):
                if q in(0,2): s.tr['dr'].add(bt+q,.2,36,52 if q==0 else 42)
                if q in(1,3): s.tr['dr'].add(bt+q,.2,38 if not soft else 37,44 if soft else 50)
                s.tr['dr'].add(bt+q,.2,42,34 if q%2==0 else 44); 
                if not soft: s.tr['dr'].add(bt+q+.5,.2,42,28)
            if i==7 and full:
                for k,q in enumerate((3,3.25,3.5,3.75)): s.tr['dr'].add(bt+q,.1,38,34+k*6)
        if name in('B1','B2','A4'):
            for k in range(8): s.tr['per'].add(bt+k*.5,.1,82,46 if k%2 else 32)
        if name in('C',):
            s.tr['per'].add(bt+3 if i%2 else bt+2.5,.1,75,34); 
            if i==0: s.tr['per'].add(bt,.1,81,34)
    b0+=len(bs)
s.mel('piz',0,'F4/.5 -/.5 A4/.5 C5 -/.5 D5/.5 C5/1 | Bb4/.5 -/.5 D5/.5 G4 -/.5 E5/.5 C5/1 | F4/.5 -/.5 A4/.5 C5 -/.5 D5/.5 F5/1 | D5/.5 Bb4 G4 Bb4 C5/1 -/1',74,.6)
s.mel('cla',sec['A'],mA,78); s.mel('cla',sec['A1'],mA2,82); s.mel('glo',sec['A1'],mA2,52,trans=12)
s.mel('flu',sec['B1'],mB1,84); s.mel('flu',sec['B2'],mB2,90); s.mel('cla',sec['B2'],'-/4|G4/2 F4/1 Db5|C5/2 B4/1 C5|A4/2 F4|Bb4/2 D5|G4/2 E4|F4/4|-/4',56)
s.mel('cel',sec['B1']+7,'-/2 F5/.5 A5 C6 Eb6',58)
s.mel('mar',sec['C'],'-/2 F5/.5 D5 A4/1|-/2 G5/.5 E5 C5/1|-/2 F5/.5 D5 Bb4/1|-/1 C5/.5 D5 F5 A5 G5 F5|-/2 F5/.5 A5 D6/1|-/2 E5/.5 G5 C6/1|-/2 D5/.5 F5 Bb5/1|-/4',70)
s.mel('cel',sec['C'],'D6/.5 C6 A5/1 -/2|C6/.5 G5 E5/1 -/2|Bb5/.5 A5 F5/1 -/2|A5/.5 -/3.5|D6/.5 C6 A5/1 -/2|C6/.5 G5 E5/1 -/2|Bb5/.5 A5 F5/1 -/2|G5/.5 A5 Bb5 C6 D6 E6 F6 G6',56)
s.mel('pno',sec['A3'],mA,80); s.mel('flu',sec['A3'],'-/4|-/3 C6/.5 D6|D6/2 Bb5|-/2 E6/.5 D6 C6/1|-/4|-/3 A5/.5 C6|D6/1.5 F6/.5 E6/1 G5|A5/3 -/1',58)
s.mel('cla',sec['A4'],mA2.replace('F5/2.5 -/.5 C5/.5 Eb5','F5/3 -/1'),82); s.mel('flu',sec['A4'],mA2.replace('F5/2.5 -/.5 C5/.5 Eb5','F5/3 -/1'),66,trans=12); s.mel('glo',sec['A4'],mA2.replace('F5/2.5 -/.5 C5/.5 Eb5','F5/3 -/1'),44,trans=12)
s.mel('mar',sec['A4'],'-/2 C5/.5 D5 E5/1|-/2 F5/.5 E5 D5/1|-/2 G4/.5 A4 Bb4/1|-/2 C5/.5 D5 E5/1|-/2 E5/.5 G5 A5/1|-/2 F5/.5 E5 D5/1|-/4|F5/.5 C5 A4 C5 F5/1 -/1',56)
s.mel('piz',sec['O'],'F4/.5 -/.5 A4/.5 C5 -/.5 D5/.5 C5/1 | Bb4/.5 -/.5 D5/.5 G4 -/.5 E5/.5 C5/1 | F4/.5 -/.5 A4/.5 C5 -/.5 D5/.5 F5/1 | D5/.5 Bb4 G4 Bb4 C5/1 -/1',74,.6)
s.mel('cel',sec['O'],'-/4|-/2 G5/.5 Bb5 D6 E6|F6/1 -/3|-/4',50)
if __name__=='__main__': save(mix(s,room=(1.5,7000),target=-18,air=1.0),'Garden')
