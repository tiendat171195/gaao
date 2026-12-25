"""
Viền giấy + bóng đổ quanh hình nền trong (như miếng dán), ra 256 × 256 cho Assets/PawAI/Resources/UI/Icons.
    python3 Tools/Icons/sticker.py <thư mục hình> <thư mục ra>
"""
import sys,glob,os
from PIL import Image,ImageFilter,ImageChops,ImageDraw
src,out=sys.argv[1:3]; os.makedirs(out,exist_ok=True)
for p in glob.glob(os.path.join(src,'*.png')):
    im=Image.open(p).convert('RGBA'); im=im.crop(im.getbbox()); N=512; k=430/max(im.size); im=im.resize((round(im.width*k),round(im.height*k)),Image.LANCZOS)
    c=Image.new('RGBA',(N,N)); c.paste(im,((N-im.width)//2,(N-im.height)//2),im); a=c.split()[3]
    def grow(a,r):
        q=a.point(lambda v:255 if v>90 else 0); d=Image.new('L',(N,N)); 
        b=q.filter(ImageFilter.GaussianBlur(r)); return b.point(lambda v:min(255,max(0,int((v-14)*22))))
    line=grow(a,9); rim=grow(a,12.5)
    o=Image.new('RGBA',(N,N)); 
    sh=ImageChops.offset(rim,0,10).filter(ImageFilter.GaussianBlur(6)).point(lambda v:int(v*.35)); o.paste(Image.new('RGBA',(N,N),(74,42,18,255)),(0,0),sh); 
    o=Image.new('RGBA',(N,N),(74,42,18,0)); o.putalpha(sh)
    lay=Image.new('RGBA',(N,N),(120,74,38,255)); lay.putalpha(rim); o=Image.alpha_composite(o,lay)
    lay=Image.new('RGBA',(N,N),(255,248,232,255)); lay.putalpha(line); o=Image.alpha_composite(o,lay)
    o=Image.alpha_composite(o,c); o.resize((256,256),Image.LANCZOS).save(os.path.join(out,os.path.basename(p)))
