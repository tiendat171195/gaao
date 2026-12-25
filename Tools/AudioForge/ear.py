"""ear.py <file...>: máy nghe hộ — nhãn YAMNet, dài, đỉnh, độ to, cao độ. ear.py -p ra.png <file...>: vẽ phổ."""
import sys, os, subprocess, numpy as np
from concurrent.futures import ProcessPoolExecutor
os.environ['GLOG_minloglevel']='3'
S=os.environ['AUDIO_WORK'].rstrip('/'); L=open(S+'/py/yamnet_label_list.txt').read().split('\n')
def load(p,sr,ch=1):
    r=subprocess.run(['ffmpeg','-v','error','-i',p,'-ac',str(ch),'-ar',str(sr),'-f','f32le','-'],capture_output=True).stdout
    x=np.frombuffer(r,np.float32); return x if ch==1 else x.reshape(-1,ch)
_i=None
def yam(x):
    global _i
    if _i is None:
        from ai_edge_litert.interpreter import Interpreter
        _i=Interpreter(S+'/py/yamnet.tflite',num_threads=1); _i.allocate_tensors()
    d=_i.get_input_details()[0]; o=_i.get_output_details()[0]; n=15600
    x=x/max(1e-6,np.abs(x).max())*.7
    if len(x)<n: x=np.pad(x,(0,n-len(x)))
    out=[]
    for a in range(0,max(1,min(len(x)-n+1,n*20)),n//2):
        w=x[a:a+n]
        if len(w)<n: break
        _i.resize_tensor_input(d['index'],[n]) if False else None
        _i.set_tensor(d['index'],w.reshape(d['shape']).astype(np.float32)); _i.invoke(); out.append(_i.get_tensor(o['index'])[0])
    return np.max(out,0)
def one(p):
    try:
        import pyloudnorm as ln
        x=load(p,16000); y=load(p,44100)
        if len(x)<100: return p+' RỖNG'
        s=yam(x); t=np.argsort(-s)[:4]
        lu=ln.Meter(44100,block_size=min(.4,len(y)/44100*.9)).integrated_loudness(y) if len(y)>4410 else -99
        X=np.abs(np.fft.rfft(y*np.hanning(len(y))))**2; f=np.fft.rfftfreq(len(y),1/44100); cen=(X*f).sum()/X.sum()
        return f"{os.path.relpath(p,S)[-58:]:58s} {len(x)/16000:5.2f}s đỉnh {20*np.log10(np.abs(y).max()+1e-9):5.1f} LUFS {lu:6.1f} tâm {cen:5.0f}Hz | "+', '.join(f"{L[i]} {s[i]:.2f}" for i in t)
    except Exception as e: return p+' LỖI '+repr(e)[:120]
def plot(out,ps):
    import matplotlib; matplotlib.use('Agg'); import matplotlib.pyplot as plt
    from scipy.signal import spectrogram
    c=4 if len(ps)>6 else 2; r=(len(ps)+c-1)//c; fig,ax=plt.subplots(r,c,figsize=(5*c,2.4*r),squeeze=False)
    for a in ax.flat: a.axis('off')
    for a,p in zip(ax.flat,ps):
        y=load(p,22050); f,t,z=spectrogram(y,22050,nperseg=512,noverlap=400); a.axis('on')
        z=10*np.log10(z+1e-12); m=z.max(); a.pcolormesh(t,f,z,vmin=m-65,vmax=m,cmap='magma',shading='auto'); a.set_ylim(0,9000); a.set_title(os.path.basename(p)[:40],fontsize=8); a.tick_params(labelsize=6)
    plt.tight_layout(); plt.savefig(out,dpi=70)
if __name__=='__main__':
    a=sys.argv[1:]
    if a[0]=='-p': plot(a[1],a[2:])
    else:
        with ProcessPoolExecutor(4) as e:
            for l in e.map(one,a): print(l)
