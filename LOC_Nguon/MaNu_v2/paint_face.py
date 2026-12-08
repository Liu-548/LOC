import numpy as np
from PIL import Image, ImageFilter
import bake
D=bake.D; F=np.load("face_r.npz"); pos,nor,m=F['pos'],F['nor'],F['m']
EL=D['Mat_L'].mean(0); ER=D['Mat_R'].mean(0); M0=(EL+ER)/2
d=np.linalg.norm(EL-ER); r=(EL-ER)/d
tw=np.array([0,-1,0.]); tw=tw-r*(tw@r); tw/=np.linalg.norm(tw); up=np.cross(tw,r)
def fc(p): q=p-M0; return q@r/d, q@up/d
a,b=fc(pos.reshape(-1,3)); a=a.reshape(pos.shape[:2]); b=b.reshape(pos.shape[:2])
facing=(nor.reshape(-1,3)@tw).reshape(pos.shape[:2])
ma,mb=fc(D['Rang'].mean(0)); print("eyes at ±0.5, mouth centre",round(ma,2),round(mb,2), "face a range",a[m].min(),a[m].max(),"b",b[m].min(),b[m].max())
rng=np.random.default_rng(7)
def noise(sc,seed):
    g=np.random.default_rng(seed).random((sc,sc)); im=Image.fromarray((g*255).astype(np.uint8)).resize((1024,1024),Image.BICUBIC)
    return np.asarray(im)/255.0
# noise sampled in face space (so it is continuous across UV seams)
def fnoise(freq,seed):
    g=np.random.default_rng(seed).random((64,64))
    x=np.clip((a*freq+32),0,63); y=np.clip((b*freq+32),0,63)
    x0=np.floor(x).astype(int);y0=np.floor(y).astype(int);x1=np.minimum(x0+1,63);y1=np.minimum(y0+1,63);fx=x-x0;fy=y-y0
    fx=fx*fx*(3-2*fx); fy=fy*fy*(3-2*fy)
    return (g[y0,x0]*(1-fx)+g[y0,x1]*fx)*(1-fy)+(g[y1,x0]*(1-fx)+g[y1,x1]*fx)*fy
def ell(ca,cb,ra,rb): return np.sqrt(((a-ca)/ra)**2+((b-cb)/rb)**2)
def sstep(e0,e1,x): t=np.clip((x-e0)/(e1-e0),0,1); return t*t*(3-2*t)
c_hi=np.array([156,163,156])/255; c_mid=np.array([115,124,118])/255; c_lo=np.array([47,53,50])/255
rr=ell(0,-0.35,1.35,1.75)
col=c_hi[None,None]*(1-sstep(0,0.75,rr))[...,None]+c_mid[None,None]*(sstep(0,0.75,rr)*(1-sstep(0.75,1.25,rr)))[...,None]+c_lo[None,None]*sstep(0.75,1.25,rr)[...,None]
# back / sides of head: dark
col=col*np.clip(0.25+0.9*np.clip(facing,0,1),0,1)[...,None]
def darken(k,colr=(0.13,0.15,0.14)):
    global col; k=np.clip(k,0,1)[...,None]; col=col*(1-k)+np.array(colr)[None,None]*k
# mottling
darken(0.35*sstep(0.55,0.85,fnoise(3.0,1)))
darken(0.25*sstep(0.6,0.9,fnoise(6.5,2)))
# cheek hollows
darken(0.55*(1-sstep(0.2,1.0,ell(0.98,-0.75,0.32,0.7))))
darken(0.55*(1-sstep(0.2,1.0,ell(-0.98,-0.72,0.30,0.66))))
# eye sockets: viewer-right (char left, a=+0.5) bigger
darken(0.92*(1-sstep(0.35,1.0,ell(0.52,-0.04,0.46,0.36))),(0.07,0.08,0.075))
darken(0.88*(1-sstep(0.35,1.0,ell(-0.5,0.02,0.40,0.31))),(0.07,0.08,0.075))
# black streaks from eyes
def streak(a0,b0,L,w,wob,seed):
    rs=np.random.default_rng(seed); ph=rs.random()*6
    t=np.clip((b0-b)/L,0,1); inside=(b<=b0)&(b>=b0-L)
    xc=a0+wob*np.sin(t*5+ph)*t+0.03*t
    dist=np.abs(a-xc)/(w*(1-0.5*t))
    k=inside*(1-sstep(0.6,1.0,dist))
    drop=1-sstep(0.7,1.0,ell(xc if np.isscalar(xc) else 0,0,1,1)) # unused
    return k
for (a0,L,w,s) in [(0.42,1.75,0.045,1),(0.55,1.30,0.06,2),(0.64,2.05,0.035,3),(-0.44,1.45,0.05,4),(-0.56,1.90,0.035,5)]:
    darken(0.92*streak(a0,-0.2,L,w,0.06,s),(0.04,0.035,0.035))
    darken(0.9*(1-sstep(0.5,1.0,ell(a0+0.03,-0.2-L,w*1.5,w*1.9))),(0.04,0.035,0.035))
# nose
darken(0.35*(1-sstep(0.3,1.0,ell(0,-0.62,0.12,0.30))))
darken(0.85*(1-sstep(0.4,1.0,ell(-0.10,-0.86,0.06,0.035))),(0.05,0.06,0.055)); darken(0.85*(1-sstep(0.4,1.0,ell(0.12,-0.86,0.06,0.035))),(0.05,0.06,0.055))
# mouth: too-wide slit, char-left corner (a>0) pulled up; centred on the teeth mesh
mid_b=mb
half=1.05
x=(a-ma)/half
line=mid_b+0.04*np.sin(x*1.4)+np.where(x>0,0.22*x**3,0.0)
thick=np.where(np.abs(x)<1,0.16*np.clip(1-x**2,0,1)**0.6+0.02,0)
dd=np.abs(b-line)
darken(0.85*(np.abs(x)<1.05)*(1-sstep(0.6,1.0,dd/(thick*1.9+1e-4))),(0.24,0.16,0.16))
darken(0.98*(np.abs(x)<1.0)*(1-sstep(0.5,1.0,dd/(thick+1e-4))),(0.05,0.02,0.02))
# corner cracks
for sx in (-1,1):
    ca=ma+sx*half; cb=line[0,0]*0+mid_b+(0.22 if sx>0 else 0)
    for k,(da,db) in enumerate([(0.16,0.08),(0.12,-0.06)]):
        t=np.clip(((a-ca)*sx)/0.18,0,1); on=((a-ca)*sx>=0)&((a-ca)*sx<=0.18)
        yy=cb+db*t*(1 if k==0 else 1)
        darken(0.7*on*(1-sstep(0.5,1.0,np.abs(b-yy)/0.012)),(0.1,0.06,0.06))
# veins at temples
for (a0,b0,a1,b1) in [(-1.05,0.6,-0.85,-0.1),(1.05,0.7,0.9,0.0),(0.05,1.1,-0.05,0.55)]:
    t=np.clip((b0-b)/(b0-b1),0,1); on=(b<=b0)&(b>=b1); xc=a0+(a1-a0)*t+0.04*np.sin(t*9)
    darken(0.45*on*(1-sstep(0.5,1.0,np.abs(a-xc)/0.018)),(0.25,0.3,0.28))
col=bake.dilate(col,m,12)
img=Image.fromarray((np.clip(col,0,1)*255).astype(np.uint8))
img.save("MaNu_Dau_Mau_1024.png")
# quick front preview in face space
pa=np.linspace(-1.6,1.6,320); pb=np.linspace(1.6,-2.4,400)
