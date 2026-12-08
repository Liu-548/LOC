import numpy as np
from PIL import Image, ImageFilter
D=np.load("mesh.npz")
def raster(P,U,N,S):
    """returns per-texel world pos, normal, mask (S x S)"""
    pos=np.zeros((S,S,3),np.float32); nor=np.zeros((S,S,3),np.float32); m=np.zeros((S,S),bool)
    T=len(P)//3
    for t in range(T):
        p=P[3*t:3*t+3]; u=U[3*t:3*t+3]*S; n=N[3*t:3*t+3]
        u=u.copy(); u[:,1]=S-u[:,1]          # image row 0 = top (v=1)
        x0,y0=np.floor(u.min(0)).astype(int); x1,y1=np.ceil(u.max(0)).astype(int)
        x0=max(x0-1,0);y0=max(y0-1,0);x1=min(x1+1,S-1);y1=min(y1+1,S-1)
        if x1<x0 or y1<y0: continue
        xs,ys=np.meshgrid(np.arange(x0,x1+1)+.5,np.arange(y0,y1+1)+.5)
        a,b,c=u
        den=(b[1]-c[1])*(a[0]-c[0])+(c[0]-b[0])*(a[1]-c[1])
        if abs(den)<1e-12: continue
        w0=((b[1]-c[1])*(xs-c[0])+(c[0]-b[0])*(ys-c[1]))/den
        w1=((c[1]-a[1])*(xs-c[0])+(a[0]-c[0])*(ys-c[1]))/den
        w2=1-w0-w1
        e=-0.02
        ins=(w0>=e)&(w1>=e)&(w2>=e)
        if not ins.any(): continue
        W=np.stack([w0,w1,w2],-1)[ins]
        yy=(ys[ins]-.5).astype(int); xx=(xs[ins]-.5).astype(int)
        pos[yy,xx]=W@p; nor[yy,xx]=W@n; m[yy,xx]=True
    return pos,nor,m
def dilate(img,m,it=8):
    img=img.copy(); m=m.copy()
    for _ in range(it):
        acc=np.zeros_like(img); cnt=np.zeros(m.shape)
        for dy,dx in((1,0),(-1,0),(0,1),(0,-1)):
            mm=np.roll(m,(dy,dx),(0,1)); acc+=np.roll(img,(dy,dx),(0,1))*mm[...,None]; cnt+=mm
        new=(~m)&(cnt>0); img[new]=acc[new]/cnt[new][:,None]; m|=new
    return img
