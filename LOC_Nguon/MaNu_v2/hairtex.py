import numpy as np, math, random
from PIL import Image, ImageDraw, ImageFilter
W,H=256,1024; S=2
im=Image.new("RGBA",(W*S,H*S),(0,0,0,0)); d=ImageDraw.Draw(im)
rng=random.Random(4)
for k in range(260):
    x0=rng.uniform(0.02,0.98); end=rng.uniform(0.80,1.0)      # wet strands converge to the clump tip
    xt=0.5+(x0-0.5)*rng.uniform(0.05,0.25)
    ph=rng.uniform(0,6.28); amp=rng.uniform(0.0,0.03)
    pts=[]
    for i in range(60):
        t=i/59*end
        x=x0+(xt-x0)*(t**1.6)+amp*math.sin(ph+t*9)*(1-t)
        pts.append((x*W*S,t*H*S))
    c=rng.randint(4,22); a=rng.randint(170,255)
    d.line(pts,fill=(c,c,c+2,a),width=rng.choice([2,2,3,4]))
# dense core so the clump reads as one wet lock
for k in range(70):
    x0=rng.uniform(0.3,0.7); end=rng.uniform(0.85,1.0); pts=[]
    for i in range(40):
        t=i/39*end; x=x0+(0.5-x0)*(t**1.3); pts.append((x*W*S,t*H*S))
    d.line(pts,fill=(6,6,8,255),width=5)
im=im.resize((W,H),Image.LANCZOS)
# wet sheen: faint lighter streaks along the clump
arr=np.asarray(im).astype(np.float32)
y=np.linspace(0,1,H)[:,None]; x=np.linspace(0,1,W)[None,:]
sheen=np.clip(1-np.abs(x-0.42)/0.05,0,1)*(0.5+0.5*np.sin(y*40))*0.10*(arr[...,3]>0)
arr[...,:3]=np.clip(arr[...,:3]+sheen[...,None]*255,0,255)
Image.fromarray(arr.astype(np.uint8)).save("MaNu_Toc_Soi.png")
bg=Image.new("RGBA",(W,H),(200,200,200,255)); bg.alpha_composite(Image.open("MaNu_Toc_Soi.png")); bg.convert("RGB").resize((128,512)).save("toc_new_prev.png")
