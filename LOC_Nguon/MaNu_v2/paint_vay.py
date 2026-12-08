import numpy as np, math
from PIL import Image
import bake
D=bake.D
tint=np.array([0.93,0.89,0.78])
rng=np.random.default_rng(11)
streaks=[(rng.uniform(-math.pi,math.pi),rng.uniform(0.85,1.5),rng.uniform(0.25,0.7),rng.uniform(0.008,0.02)) for _ in range(26)]
def paint(name,src,S):
    pos,nor,m=bake.raster(D[name+"_P"],D[name+"_U"],D[name+"_N"],S)
    base=np.asarray(Image.open(src).convert("RGB").resize((S,S)))/255.0
    col=base*tint[None,None]
    th=np.arctan2(pos[...,1],pos[...,0]); z=pos[...,2]; rad=np.hypot(pos[...,0],pos[...,1])
    k=np.zeros(m.shape)
    for (t0,ztop,L,w) in streaks:
        t=np.clip((ztop-z)/L,0,1); on=(z<=ztop)&(z>=ztop-L)
        arc=(((th-t0+math.pi)%(2*math.pi))-math.pi)*np.maximum(rad,0.05)
        wob=0.006*np.sin(t*7+t0*3)
        dist=np.abs(arc-wob)/(w*(1-0.6*t)+1e-4)
        k=np.maximum(k,on*np.clip(1-dist,0,1)*(0.55+0.45*(1-t)))
    stain=np.array([0.36,0.32,0.25])
    col=col*(1-0.6*k[...,None])+stain*0.6*k[...,None]
    # grime toward the hem
    g=np.clip((0.6-z)/0.5,0,1)[...,None]*0.35
    col=col*(1-g)+np.array([0.2,0.18,0.15])*g
    # áo bà ba — soft seams that read as cloth, not drawn lines
    def ss(e0,e1,v): t=np.clip((v-e0)/(e1-e0),0,1); return t*t*(3-2*t)
    x,y=pos[...,0],pos[...,1]; front=(y<-0.02).astype(float)
    ang=np.arctan2(y,x)
    # blouse hem: wavy, frayed, dipping lower at the front; shadow underneath, slight lift above
    hz=0.98+0.012*np.sin(ang*5+1.3)+0.006*np.sin(ang*13)-0.03*front*np.clip(1-np.abs(x)/0.18,0,1)
    below=hz-z
    shade=np.where(below>0, 0.22*(1-ss(0.0,0.045,below)), 0.0)
    lift=np.where((below<=0)&(below>-0.02), 0.06*(1-ss(-0.02,0,below)) ,0)
    # side slits: soft wedge of shadow at both sides above the hem
    side=np.clip(1-np.abs(np.abs(ang)-np.pi/2)/0.10,0,1)*0+np.clip(1-np.minimum(np.abs(ang),np.pi-np.abs(ang))/0.12,0,1)
    slit=side*(z>hz)*(z<hz+0.11)*(1-ss(hz,hz+0.11,z))*0.25
    # front placket: overlapping flap, shadow only on its left edge, gently following the drape
    px=0.018+0.004*np.sin(z*9)
    edge=np.abs(x-px)
    plk=front*(z>hz)*(z<1.6)*(1-ss(0.0,0.012,edge))*(x<px+0.002)*0.16
    # neckline: soft shadow under the collar band
    neck=(1-ss(0.0,0.03,np.abs(z-1.58)))*0.12
    dark=np.clip(shade+slit+plk+neck,0,0.4)
    col=col*(1-dark[...,None])*(1+lift[...,None])
    # cloth-knot buttons (nút vải): small, soft, same cloth a shade darker
    for zb in (1.53,1.41,1.29,1.17):
        dd=np.hypot(x-(px if np.isscalar(px) else 0)-0.004,z-zb)
        dd=np.hypot(x-0.022-0.004*np.sin(zb*9),z-zb)
        k=front*(1-ss(0.004,0.008,dd))
        col=col*(1-0.35*k[...,None])
    col=np.where(m[...,None],col,base*tint)
    Image.fromarray((np.clip(col,0,1)*255).astype(np.uint8)).save(name.join(["MaNu_","_Mau.png"]) if name=="Vay" else f"MaNu_{name}_Mau.png")
U="/mnt/user-data/uploads/GameKinhDi/Assets/LOC_House/Models/Ma/MaNu/"
paint("Vay",U+"MaNu_Vay_Mau.png",512)
print("ok")
