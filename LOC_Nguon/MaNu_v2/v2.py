# Ma nữ v2 (21/11): tóc ướt bết lọn rủ theo trọng lực, tay áo dài rách, ngón tay co như móc.
import bpy, bmesh, math, random, sys, numpy as np
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
SRC="/mnt/user-data/uploads/GameKinhDi/Assets/LOC_House/Models/Ma/"

def load(pose):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=SRC+f"Ma_{pose}.fbx")
    return {o.name:o for o in bpy.data.objects}

def wco(o): M=o.matrix_world; return np.array([tuple(M@v.co) for v in o.data.vertices])
def set_world(o, P):
    Mi=o.matrix_world.inverted()
    for v,p in zip(o.data.vertices,P): v.co=Mi@Vector(p)
    o.data.update()

def replace_mesh(o, verts_world, faces, uvs, rest=None):
    Mi=o.matrix_world.inverted()
    me=bpy.data.meshes.new(o.data.name+"_v2")
    me.from_pydata([tuple(Mi@Vector(v)) for v in verts_world],[],faces)
    uvl=me.uv_layers.new(name="UVMap")
    for poly in me.polygons:
        for li,vi in zip(poly.loop_indices,poly.vertices): uvl.data[li].uv=uvs[vi]
    rl=me.uv_layers.new(name="RestPos")   # shader LOC/MaNuHon: UV2 = (standing height, front/back)
    for poly in me.polygons:
        for li,vi in zip(poly.loop_indices,poly.vertices): rl.data[li].uv=rest[vi] if rest is not None else (1.0,0.0)
    me.validate(); me.update()
    for m in o.data.materials: me.materials.append(m)
    o.data=me

def body_bvh(O,names):
    V=[];F=[]
    for n in names:
        o=O[n]; base=len(V); V+= [tuple(o.matrix_world@v.co) for v in o.data.vertices]
        F+= [tuple(base+i for i in p.vertices) for p in o.data.polygons]
    return BVHTree.FromPolygons(V,F)

def head_frame(O):
    eL=O["Mat_L"].matrix_world.translation; eR=O["Mat_R"].matrix_world.translation
    mid=(eL+eR)/2; fwd=(O["MatHuong"].matrix_world.translation-mid).normalized()
    right=(eL-eR).normalized(); up=fwd.cross(right).normalized()  # viewer frame
    # head centre ≈ behind the eyes
    centre=mid-fwd*0.09+up*0.02
    return mid,fwd,right,up,centre

# ───────────────────────── hair ─────────────────────────
def build_hair(O, seed=3, g=Vector((0,0,-1)), floor=None):
    rng=random.Random(seed)
    mid,fwd,right,up,C=head_frame(O)
    bvh=body_bvh(O,["Than","Vay","MatMa","DaDau","TayAo_L","TayAo_R"])
    scalp=O["DaDau"]; Ms=scalp.matrix_world
    roots=[]
    # roots on a shell around the skull: sample directions, keep those not on the face
    for k in range(900):
        d=Vector((rng.gauss(0,1),rng.gauss(0,1),rng.gauss(0,1))).normalized()
        f=d.dot(fwd); u=d.dot(up)
        if u< -0.15: continue          # below ears
        if f>-0.05 and u<0.6: continue   # leave the face open
        hit=bvh.ray_cast(C+d*0.4,-d,0.5)
        if hit[0] is None: continue
        if f>-0.05: d=(d+right*(1 if d.dot(right)>0 else -1)*1.2).normalized()   # front of the crown: parted to the sides
        roots.append((hit[0],d,f,u))
    rng.shuffle(roots)
    # front strands from the hairline at the temples (fall over the face edges)
    front=[]
    for side in (-1,1):
        for j in range(4):
            d=(fwd*0.55+right*side*rng.uniform(0.55,0.8)+up*rng.uniform(0.35,0.6)).normalized()
            hit=bvh.ray_cast(C+d*0.4,-d,0.5)
            if hit[0] is not None: front.append((hit[0],d,0.6,0.5))
    d=(fwd*0.6+right*0.25+up*0.7).normalized(); hit=bvh.ray_cast(C+d*0.4,-d,0.5)
    if hit[0] is not None: front.append((hit[0],d,0.6,9))   # u=9 marks the single strand across the face
    clumps=[(r,1) for r in roots[:78]]+[(r,0) for r in front]
    V=[];F=[];UV=[];RS=[]
    g=Vector(g).normalized()
    for (p0,dn,f,u),back in clumps:
        cross=(u==9)
        L=rng.uniform(0.80,1.0) if back else rng.uniform(0.42,0.62)
        n=26; seg=L/n
        tg=(g-dn*g.dot(dn)); tg=tg.normalized() if tg.length>1e-3 else g
        pts=[p0+dn*0.008]; dirv=(tg*0.9+dn*0.1).normalized()
        for i in range(n):
            t=i/n
            dirv=(dirv*0.70+g*0.30).normalized()      # wet & heavy: turns down quickly
            q=pts[-1]+dirv*seg
            # keep out of the body / face
            for _ in range(3):
                loc,nor,idx,dist=bvh.find_nearest(q)
                if loc is None: break
                inside=(q-loc).dot(nor)<0
                if inside or dist<0.014: q=loc+nor*0.016
                else: break
            if floor is not None and q.z<floor+0.01: q.z=floor+0.01    # hair lies on the floor instead of going through it
            # keep a window open in front of the face (hair parts around it), except the one strand across it
            if not cross:
                r_=q-mid; aa=r_.dot(right); ff=r_.dot(fwd); bb=r_.dot(up)
                if ff>-0.06 and -0.30<bb<0.12 and abs(aa)<0.085:
                    q=q+right*((1 if aa>=0 else -1)*0.085-aa)
            pts.append(q)
        # gentle wet wave across the strand
        ph=rng.uniform(0,6.3); amp=rng.uniform(0.004,0.010)
        side_v=(pts[-1]-C); side_v.z=0
        side_v=side_v.normalized() if side_v.length>1e-4 else right
        lat=g.cross(side_v).normalized()
        pts=[p+lat*amp*math.sin(ph+i*0.8)*(i/n) for i,p in enumerate(pts)]
        w0=rng.uniform(0.045,0.07) if back else rng.uniform(0.022,0.035)
        for plane in (0,1):
            base=len(V)
            for i,p in enumerate(pts):
                t=i/(len(pts)-1)
                tang=(pts[min(i+1,len(pts)-1)]-pts[max(i-1,0)]).normalized()
                out=(p-C); out=out-tang*out.dot(tang)
                out=out.normalized() if out.length>1e-5 else side_v
                wv=tang.cross(out).normalized() if plane==0 else out
                w=w0*(1-t)**0.75*(1.1 if t<0.08 else 1)+0.002
                V+=[tuple(p-wv*w/2),tuple(p+wv*w/2)]
                UV+=[(0,1-t),(1,1-t)]
                RS+=[(1.92-L*t,0.0)]*2
            for i in range(len(pts)-1):
                a=base+2*i; F.append((a,a+1,a+3,a+2))
    replace_mesh(O["Toc"],V,F,UV,RS)
    return len(V)

# ───────────────────────── sleeves ─────────────────────────
HEM_Z={"L":1.053,"R":1.033}      # sleeve ends mid-forearm (standing pose height)
def sleeve_rings(O):
    """Standing pose: vertex sets at the shoulder, elbow and wrist (the arm mesh has few loops). Same indices work in every pose."""
    PT=wco(O["Than"]); out={}
    for side,sg in (("L",1),("R",-1)):
        arm=np.where((PT[:,0]*sg>0.15)&(PT[:,2]>0.86))[0]
        J=[]
        for z0,h in ((1.58,0.05),(1.27,0.035),(0.885,0.03)):
            r_=arm[np.abs(PT[arm,2]-z0)<h]; J.append((r_,float(PT[r_,2].mean())))
        out[side]=J
    return out

def build_sleeve(O, side, seed, rings):
    rng=random.Random(seed); PT=wco(O["Than"]); J=rings[side] if isinstance(rings,dict) else rings
    C=[PT[r_].mean(0) for r_,z in J]; Z=[z for r_,z in J]
    Rr=[min(float(np.sqrt(((PT[r_]-c)**2).sum(1)).max()),0.045) for (r_,z),c in zip(J,C)]
    S,E,W=C; hem=E+(W-E)*0.55
    t0=S-E; t0/=np.linalg.norm(t0)
    pts=[];rad=[];zs=[]
    for f_ in np.linspace(0,1,9):  pts.append(S+t0*0.03*(1-f_)+(E-S)*f_ if f_>0 else S+t0*0.03); rad.append(Rr[0]+(Rr[1]-Rr[0])*f_); zs.append(Z[0]+(Z[1]-Z[0])*f_)
    for f_ in np.linspace(0,1,8)[1:]: pts.append(E+(hem-E)*f_); rad.append(Rr[1]+(Rr[2]-Rr[1])*f_*0.55); zs.append(Z[1]+(Z[2]-Z[1])*f_*0.55)
    path=pts
    path=[Vector(p) for p in path]
    ring=14; V=[];F=[];UV=[];RS=[]
    cuts=[rng.uniform(0,0.09)*(1 if rng.random()<0.75 else 1.8) for _ in range(ring)]
    b1=None
    for i,p in enumerate(path):
        t=i/(len(path)-1)
        tang=(path[min(i+1,len(path)-1)]-path[max(i-1,0)]).normalized()
        if b1 is None:
            ref_=Vector((0,1,0)) if abs(tang.y)<0.9 else Vector((1,0,0))
            b1=tang.cross(ref_).normalized()
        else:                                  # parallel transport: no twisting where the arm bends
            b1=(b1-tang*b1.dot(tang)).normalized()
        b2=tang.cross(b1).normalized()
        r=rad[i]+0.018-0.006*t
        for k in range(ring):
            ang=2*math.pi*k/ring
            rr=r*(1+0.10*math.sin(3*ang+i*0.7)+0.05*rng.random())
            q=p+(b1*math.cos(ang)+b2*math.sin(ang))*rr
            if i==len(path)-1: q=q+tang*cuts[k]
            if i==len(path)-2: q=q+tang*cuts[k]*0.35
            V.append(tuple(q)); UV.append((k/ring,1-t)); RS.append((zs[i],0.0))
    for i in range(len(path)-1):
        for k in range(ring):
            a0=i*ring+k; a1=i*ring+(k+1)%ring
            F.append((a0,a1,a1+ring,a0+ring))
    replace_mesh(O["TayAo_"+side],V,F,UV,RS)

# ───────────────────────── fingers ─────────────────────────
def subdivide_hands(T, hand_set):
    """More edge loops along the fingers so the curl bends smoothly instead of kinking at the few original loops."""
    bm=bmesh.new(); bm.from_mesh(T.data); bm.verts.ensure_lookup_table()
    hs=set(int(i) for i in hand_set)
    edges=[e for e in bm.edges if e.verts[0].index in hs and e.verts[1].index in hs]
    n0=len(bm.verts)
    bmesh.ops.subdivide_edges(bm,edges=edges,cuts=2,use_grid_fill=True)
    for f in bm.faces: f.smooth=True
    bm.to_mesh(T.data); T.data.update(); n1=len(T.data.vertices); bm.free()
    if T.data.has_custom_normals:    # FBX split normals no longer match the new loops → speckled shading
        with bpy.context.temp_override(object=T,active_object=T,selected_objects=[T]):
            bpy.ops.mesh.customdata_custom_splitnormals_clear()
    return np.array(sorted(hs|set(range(n0,n1))))

def rodrigues(v,k,th):
    return v*math.cos(th)+np.cross(k,v)*math.sin(th)+k*(k@v)*(1-math.cos(th))

def components(T, idx):
    """Connected pieces of the mesh restricted to the vertex set idx (each finger is one piece)."""
    sel=set(int(i) for i in idx); adj={i:[] for i in sel}
    for e in T.data.edges:
        a_,b_=e.vertices
        if a_ in sel and b_ in sel: adj[a_].append(b_); adj[b_].append(a_)
    seen=set(); comps=[]
    for i in sel:
        if i in seen: continue
        st=[i]; c=[]; seen.add(i)
        while st:
            u=st.pop(); c.append(u)
            for w in adj[u]:
                if w not in seen: seen.add(w); st.append(w)
        comps.append(np.array(sorted(c)))
    return comps

def curl_fingers(O, ref=None, curl_scale=1.0, floor=None):
    """Hook each finger like a claw around its own centreline; nails ride on their finger. ref: index sets from the standing pose."""
    T=O["Than"]; N=O["Mong"]; PT=wco(T)
    hands_all=np.where((PT[:,2]<0.87)&(np.abs(PT[:,0])>0.17))[0] if ref is None else ref["hands_all"]
    newset=subdivide_hands(T,hands_all)
    PT=wco(T); PN=wco(N); P0=PT.copy(); N0=PN.copy()
    out={} if ref is None else ref
    for side,sgn in (("L",1),("R",-1)):
        if ref is None:
            hand=np.array([i for i in newset if PT[i,0]*sgn>0.17])
            nails=np.where(PN[:,0]*sgn>0)[0]
            wrist=np.where((PT[:,2]<0.95)&(PT[:,2]>=0.86)&(PT[:,0]*sgn>0.17))[0]
        else: hand,nails,wrist=ref[side][:3]
        Wc=P0[wrist].mean(0); tip=N0[nails].mean(0); ax=tip-Wc; L=np.linalg.norm(ax); ax/=L
        # hand frame from two fixed nail vertices, so "toward the palm" means the same thing in every pose
        if ref is None:
            Q=N0[nails]-N0[nails].mean(0); Q-=np.outer(Q@ax,ax); l0=np.linalg.svd(Q,full_matrices=False)[2][0]
            nb_,nc_=int(nails[np.argmin(Q@l0)]),int(nails[np.argmax(Q@l0)])
        else: nb_,nc_=out[side+"_frame"][:2]
        lat=N0[nc_]-N0[nb_]; lat-=ax*(lat@ax); lat/=np.linalg.norm(lat)
        pal=np.cross(ax,lat)
        if ref is None: sg=float(np.sign(pal@np.array([-sgn,0,0])) or 1); out[side+"_frame"]=(nb_,nc_,sg)
        else: sg=out[side+"_frame"][2]
        pal*=sg
        if ref is None:
            # fingers = pieces of the hand beyond the palm
            for f_ in np.arange(0.10,0.6,0.02):     # the palm ends where the hand splits into separate fingers
                beyond=hand[((P0[hand]-Wc)@ax)>L*f_]
                comps=[c for c in components(T,beyond) if len(c)>=8]
                if len(comps)>=5: break
            print(side,"palm ends at",round(f_,2),"pieces",[len(c) for c in comps])
            # thumb: the piece whose base sits farthest off the palm plane
            ext=[np.ptp(P0[c]@ax) for c in comps]
            thumb=int(np.argmin(ext)) if len(comps)>=5 else -1   # the thumb is the shortest piece
            # nail vertex -> nearest finger vertex
            fv=np.concatenate(comps)
            near=np.array([fv[np.argmin(((P0[fv]-N0[n])**2).sum(1))] for n in nails])
            out[side]=(hand,nails,wrist,sg,comps,thumb,near)
        comps,thumb,near=out[side][4],out[side][5],out[side][6]
        # each nail belongs to the finger whose vertex is nearest to it in the rest pose
        owner=np.full(len(nails),-1)
        for ci,c in enumerate(comps):
            cs=set(int(i) for i in c)
            for j,f_ in enumerate(near):
                if int(f_) in cs: owner[j]=ci
        for ci,c in enumerate(comps):
            X=P0[c]
            a_f=np.linalg.svd(X-X.mean(0),full_matrices=False)[2][0]
            if a_f@ax<0: a_f=-a_f
            s_=X@a_f; s0=s_.min(); Lf=max(s_.max()-s0,1e-3)
            # centreline of the finger as it really is (keeps its own shape, no straightening)
            nb=26; edges=np.linspace(s0,s0+Lf,nb+1); cl=[]; cs_=[]
            for j in range(nb):
                m_=(s_>=edges[j])&(s_<=edges[j+1]+1e-9)
                if m_.sum()>=3: cl.append(X[m_].mean(0)); cs_.append((edges[j]+edges[j+1])/2)
            cl=np.array(cl); cs_=np.array(cs_)
            for _ in range(1): cl[1:-1]=(cl[:-2]+2*cl[1:-1]+cl[2:])/4   # follow the real tube so its kink is straightened out
            # designed finger: straight from its base (the mesh's own kink removed), fanned slightly, then hooked toward the palm
            base=cl[0]
            fan=((base-Wc)@lat)/max(L*0.25,1e-3)
            d_own=cl[-1]-cl[0]; d_own/=np.linalg.norm(d_own)
            d0=d_own if ci==thumb else ax+lat*0.12*fan
            d0=d0/np.linalg.norm(d0)
            palp=pal-d0*(pal@d0); palp/=np.linalg.norm(palp)
            k=np.cross(d0,palp); k/=np.linalg.norm(k)
            rng=random.Random(ci*7+(1 if side=="L" else 2))
            tot=math.radians(16 if ci==thumb else rng.uniform(55,72))*curl_scale
            def th(u): return tot*min(max(u,0.0),1.0)**1.5
            seg=np.r_[0,np.cumsum(np.linalg.norm(np.diff(cl,axis=0),axis=1))]; Larc=max(seg[-1],1e-4)
            newcl=[base.copy()]; newt=[]
            for j in range(1,len(cl)):
                um=(seg[j-1]+seg[j])/2/Larc
                newt.append(rodrigues(d0,k,th(um))); newcl.append(newcl[-1]+newt[-1]*(seg[j]-seg[j-1]))
            newcl=np.array(newcl); newt=np.array(newt)
            oldt=np.diff(cl,axis=0); oldt/=np.linalg.norm(oldt,axis=1)[:,None]
            def rot_between(a_,b_):
                v=np.cross(a_,b_); s2=np.linalg.norm(v); c2=a_@b_
                if s2<1e-8: return lambda x:x
                kk=v/s2; ang=math.atan2(s2,c2); return lambda x:rodrigues(x,kk,ang)
            def deform(v):
                # nearest point on the centreline polyline
                A=cl[:-1]; Bv=cl[1:]; D=Bv-A; dd=(D*D).sum(1)
                tt=np.clip(((v-A)*D).sum(1)/dd,0,1); P=A+D*tt[:,None]
                j=int(np.argmin(((P-v)**2).sum(1))); w=float(tt[j])
                c0=cl[j]*(1-w)+cl[j+1]*w; c1=newcl[j]*(1-w)+newcl[j+1]*w
                off=v-c0; t0=oldt[j]; t1=newt[j]
                along=off@t0; across=off-along*t0
                uu=min(max((seg[j]+w*(seg[j+1]-seg[j]))/Larc,0),1)
                taper=1-0.30*uu
                knob=1+0.14*math.exp(-((uu-0.36)/0.06)**2)+0.10*math.exp(-((uu-0.66)/0.06)**2)
                R=rot_between(t0,t1)
                return c1+R(along*t0+across*taper*knob)
            for vi in c:
                PT[vi]=deform(P0[vi])
                if floor is not None and PT[vi][2]<floor+0.006: PT[vi][2]=floor+0.006   # fingers rest on the surface, never through it
            out.setdefault("_nail_src",[]).append(dict(cl=newcl,t=newt,seg=seg,k=k,palp=palp,tot=tot,Pc=PT[c].copy(),thumb=(ci==thumb)))
            for j,n_ in enumerate(nails):
                if owner[j]==ci: PN[n_]=deform(N0[n_])
    set_world(T,PT); set_world(N,PN)
    out["hands_all"]=hands_all
    build_nails(O,out.pop("_nail_src"),floor)
    return out

def build_nails(O, fingers, floor=None):
    """Claw nails that wrap the back of each fingertip and run on past it to a point, following the finger's own curve."""
    V=[];F=[];UV=[]
    for fd in fingers:
        cl,tg,seg,k,palp,tot=fd["cl"],fd["t"],fd["seg"],fd["k"],fd["palp"],fd["tot"]
        Larc=seg[-1]; Pc=fd["Pc"]
        th=lambda u: tot*min(max(u,0.0),1.0)**1.5
        # arc position + distance to centreline for every finger vertex
        A=cl[:-1]; D=np.diff(cl,axis=0); dd=(D*D).sum(1)
        tt=np.clip(((Pc[:,None,:]-A[None])*D[None]).sum(2)/dd[None],0,1)
        Q=A[None]+D[None]*tt[...,None]; dist=np.linalg.norm(Pc[:,None,:]-Q,axis=2)
        j=dist.argmin(1); sv=seg[j]+tt[np.arange(len(Pc)),j]*np.sqrt(dd[j]); rv=dist[np.arange(len(Pc)),j]
        tend=tg[-1]
        beyond=sv>=Larc-1e-6
        sv=np.where(beyond,Larc+(Pc-cl[-1])@tend,sv)
        s_tip=sv.max()
        def rad(s_):
            m=np.abs(sv-s_)<0.006
            return float(np.median(rv[m])) if m.sum()>=3 else float(np.median(rv[sv>s_tip-0.02]))
        nail_len=0.028 if not fd["thumb"] else 0.022
        ext=0.016 if not fd["thumb"] else 0.012
        s_b=s_tip-nail_len; s_e=s_tip+ext
        hook=math.radians(40)
        ring=11; nring=16; base=len(V)
        # walk the path: on the finger use its centreline, past the tip keep going and hook toward the palm
        def at(s_):
            if s_<=Larc:
                i=min(int(np.searchsorted(seg,s_))-1,len(seg)-2); i=max(i,0)
                w=(s_-seg[i])/max(seg[i+1]-seg[i],1e-9); p=cl[i]*(1-w)+cl[i+1]*w; t=tg[i]; ang=th(s_/Larc)
            else:
                e=(s_-Larc); f_=e/max(s_e-Larc,1e-6); ang=th(1)+hook*f_**1.3
                # integrate the hooked extension
                n=12; p=cl[-1].copy()
                for q in range(n):
                    fm=(q+0.5)/n*f_; p=p+rodrigues(tend,k,hook*fm**1.3)*(e/n)
                t=rodrigues(tend,k,hook*f_**1.3)
            pd=rodrigues(palp,k,ang); dors=-(pd-t*(pd@t)); dors/=np.linalg.norm(dors); side=np.cross(t,dors)
            return p,t,dors,side
        r_tip=rad(s_tip-0.006)
        for i in range(nring):
            f_=i/(nring-1); s_=s_b+(s_e-s_b)*f_
            p,t,dors,side=at(s_)
            if s_<=s_tip-0.006: rr=rad(s_)*1.12+0.0008
            else: rr=(r_tip*1.12+0.0008)*max((s_e-s_)/(s_e-(s_tip-0.006)),0)**0.85
            lift=rr*0.08
            for q in range(ring):
                ph=math.radians(-118+236*q/(ring-1))
                pt=p+dors*lift+(dors*math.cos(ph)+side*math.sin(ph))*rr
                if floor is not None and pt[2]<floor+0.004: pt=pt.copy(); pt[2]=floor+0.004
                V.append(tuple(pt)); UV.append((q/(ring-1),f_))
        for i in range(nring-1):
            for q in range(ring-1):
                a0=base+i*ring+q; F.append((a0,a0+1,a0+1+ring,a0+ring))
    replace_mesh(O["Mong"],V,F,UV,[(0.6,0.0)]*len(V))

if __name__=="__main__":
    O=load("VanNguoi")
    RINGS=sleeve_rings(O)
    curl_fingers(O)
    build_sleeve(O,"L",5,RINGS); build_sleeve(O,"R",9,RINGS)
    nv=build_hair(O)
    print("hair verts",nv)
    bpy.ops.wm.save_as_mainfile(filepath="/tmp/bake/v2_VanNguoi.blend")
