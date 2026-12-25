"""Chim: cu gáy + cú từ bản thu chim câu rừng (Wikimedia Commons, phạm vi công cộng), gõ kiến từ mẫu gõ gỗ."""
from lib import *; import lib
from r_cat import wm,clean
REC={}
def rec(n,t,maxd=None,room=.3,rs=1.6):
    def d(f): REC[n]=(f,t,maxd,room,rs); return f
    return d
def bird(k,s,d,lo,hi,p=1.0,fi=.04,fo=.12,**c):
    x=clean(wm(k),**c)[int(s*R):int((s+d)*R)]; x=signal.sosfiltfilt(signal.butter(3,[lo,hi],'bandpass',fs=R,output='sos'),x); x=pitch(x,p); return [(0,env(x/np.abs(x).max(),fi,fo))]
@rec('Dove',-19,2.7)
def _(): return [bird('Columba_palumbus',a,d,400,1000,p,over=2.3,floor=.01) for a,d,p in ((2.2,1.65,1),(4.24,2.45,1),(7.74,1.7,1.03))]
@rec('Pecker',-19,1.7,room=.3,rs=1.0)
def _():   # gõ kiến: chuỗi gõ nhanh lên thân cây, dồn rồi yếu dần
    o=[]
    for i,(n,f,p) in enumerate(((15,19,2.1),(19,22,2.3),(12,17,1.9))):
        g=np.random.default_rng(40+i); t=0; l=[]
        for j in range(n): l.append(L(f'k:impactWood_{"light" if i!=2 else "medium"}_00{(j*2+i)%5}',d=.07,at=t,p=p*g.uniform(.985,1.015),hp=800,lp=6500,fi=.0005,fo=.035,g=20*np.log10(max(.25,min(1,(j+2)/4)*(1-.5*j/n))*g.uniform(.88,1)))); t+=1/(f*(1+.25*j/n))
        o.append(l)
    return o
@rec('Owl',-19,3.0,room=.18,rs=1.2)
def _():   # hu... hu huuu: tiếng gù thật của chim câu rừng, hạ thấp một quãng
    h=lambda s,d,p,t,g=0: (t,bird('Columba_palumbus',s,d,400,1000,p,fi=.06,fo=.14,over=2.3,floor=.01)[0][1]*10**(g/20))
    return [[h(4.6,.66,.63,0),h(2.6,.3,.64,1.35,-4),h(3.2,.6,.63,1.85)],[h(3.2,.6,.67,0,-1),h(2.6,.3,.67,1.3,-5),h(4.6,.66,.65,1.8)]]
