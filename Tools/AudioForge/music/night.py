from eng import *
s=Song(76,56,num=3,seed=5,tail=8)
s.t('mbx',10,lvl=0,pan=.05,rev=.5,hum=.01)
s.t('harp',46,lvl=-7,pan=-.3,rev=.4,hum=.01)
s.t('pno',0,bank=8,lvl=-7,pan=.15,rev=.35,lp=5000)
s.t('str',49,bank=17,lvl=-10,rev=.5,hp=150,expr=True)
s.t('vln',49,bank=20,lvl=-7,pan=-.15,rev=.55,hp=200)
s.t('flu',73,bank=17,lvl=-1.5,pan=.2,rev=.5,hum=.015,lp=6000)
s.t('cel',8,lvl=-3,pan=.3,rev=.5)
s.t('vib',11,lvl=-9,pan=-.4,rev=.45)
s.t('bass',32,lvl=-8,rev=.1,lp=1500)
s.t('gtr',24,lvl=-9,pan=.35,rev=.3)
A='Dmaj7|Bm7|Gmaj7|A7sus|F#m7|Bm7|Em7|A7|Dmaj7|Bm7|Gmaj7|A7sus|F#m7|Bm7|A7|D'
Bp='Gmaj7|Gm6|D/F#|B7|Em7|A7|Dmaj7|D7|Gmaj7|Gm6|D/F#|Bm7|Em7|A7|D|D'
V='Dmaj7|Gmaj7|Dmaj7|A7sus'
form=[('I',V),('A',A),('B',Bp),('A2',A),('O',V)]
mA='F#5/2 A5/1|F#5/2 D5/1|B4/1 D5 F#5|E5/3|C#5/2 E5/1|D5/2 B4/1|G4/1 B4 D5|C#5/3|F#5/2 A5/1|B5/2 A5/1|G5/1 F#5 D5|E5/2 F#5/1|A5/2 F#5/1|D5/2 E5/1|G5/1 E5 C#5|D5/3'
mB='B5/2 A5/1|Bb5/2 G5/1|A5/2 F#5/1|D#5/2 F#5/1|G5/2 F#5/1|E5/1 G5 C#5|D5/1 F#5 A5|C5/3|B5/2 A5/1|Bb5/1 A5 G5|A5/2 F#5/1|D5/2 F#5/1|G5/1 F#5 E5|C#5/2 E5/1|D5/3|-/3'
b0=0; pv=ps=None; sec={}
for name,pr in form:
    bs=bars_of(pr); sec[name]=b0
    for i,bar in enumerate(bs):
        c=bar[0][2]; bt=(b0+i)*3; bp,r,pcs=chord(c); v=voice(pcs,50,69,4,pv); pv=v; p3=voice(pcs,57,74,3,ps,rootless=True); ps=p3
        lo=[x for x in range(35,47) if x%12==bp][0]
        # hạc cầm rải
        ar=[lo+12]+v[1:]+[v[1]+12,v[2]+12]; pat=[0,1,2,3,4,3] if i%2==0 else [0,2,1,3,2,4]
        for k in range(6): s.tr['harp'].add(bt+k*.5,2.0,ar[pat[k]%len(ar)],58-(k%2)*8+(6 if k==0 else 0))
        if name!='I': s.tr['bass'].add(bt,2.6,lo,60)
        if name in('A2','B'):
            for x in p3: s.tr['pno'].add(bt+1,1.7,x,40)
        if name in('B','A2','O') or (name=='A' and i>=8):
            for x in p3: s.tr['str'].add(bt,3.05,x,70)
            for k in range(7): s.tr['str'].cc.append((bt+k*.5,2,62+30*np.sin(np.pi*(k/6))*(1 if i%2 else .6)))
        if name in('A',) and i<8:
            for k,x in enumerate(p3): s.tr['gtr'].add(bt+1+k*.02,.9,x,44); s.tr['gtr'].add(bt+2+k*.02,.9,x,36)
        if name in('A2',) :
            s.tr['vib'].add(bt+(1.5 if i%2 else .5),2,p3[-1],44)
    b0+=len(bs)
s.mel('cel',0,'-/2 F#5/.5 A5|D6/1 B5 A5|-/2 A5/.5 D6|E6/3',50)
s.mel('mbx',sec['A'],mA,70)
s.mel('flu',sec['B'],mB,80); s.tr['flu'].cc+=[(sec['B']*3+k*.25,2,78+26*np.sin(np.pi*((k%24)/24))) for k in range(16*12)]
s.mel('mbx',sec['B'],'-/2 D6/1|-/3|-/2 A5/.5 D6|-/3|-/2 E6/1|-/3|-/1 A5/1 D6|F#6/3|-/2 D6/1|-/3|-/2 A5/.5 D6|-/3|-/2 B5/.5 E6|-/3|F#5/.5 A5 D6 E6 F#6 A6|-/3',46)
s.mel('cel',sec['A2'],mA,66); s.mel('mbx',sec['A2'],mA,46,trans=12)
s.mel('vln',sec['A2'],'A4/3|D5/2 F#4/1|G4/3|G4/2 A4/1|A4/3|F#4/2 G4/1|E4/3|G4/2 E4/1|A4/3|D5/3|B4/2 G4/1|G4/2 A4/1|C#5/3|B4/3|G4/2 A4/1|F#4/3',60)
s.mel('mbx',sec['O'],'F#5/1 A5 D6|B5/3|F#5/1 A5 D6|E6/3',54)
if __name__=='__main__': save(mix(s,room=(2.6,5200),target=-20,thr=-20),'GardenNight')
