import sys,bpy,os,json
sys.path.insert(0,'/home/claude/nc'); import lib
from PIL import Image
D='/mnt/user-data/uploads/GameKinhDi/Assets/LOC_House/Models/NoiThat/BoSung/mesh/'
O='/home/claude/nc/out/'; os.makedirs(O,exist_ok=True)
MAP={
 'BongDenSan_DayDien':{'Material_0':('sat',0.55,0.6),'Material_1':('son',0.45,0.2),'Material_2':('sat',0.55,0.6),'Material_4':('caosu',0.7,0),'Material_5':('nhua',0.5,0)},
 'DenCong_ChaoTon':{'Material_0':('sat',0.55,0.6),'Material_1':('son',0.45,0.2),'Material_2':('son',0.5,0.2)},
 'DongHoTreo_Vuong':{'Material_0':('nhua',0.45,0),'Material_1':('nhua',0.4,0),'Material_2':('son',0.35,0),'Material_3':('son',0.4,0),'Material_4':('kl',0.35,0.8),'Material_5':('son',0.4,0)},
 'KhungAnh_CuoiNho':{'Material_0':('go',0.45,0),'Material_1':('giay',0.8,0),'Material_4':('giay',0.7,0),'Material_5':('giay',0.7,0)},
 'KinhLao_HopKinh':{'Material_0':('da',0.55,0),'Material_1':('nhua',0.3,0)},
}
log={}
for n,mp in MAP.items():
    lib.reset()
    g=lib.nap_goc(D+n+'.glb'); objs=list(g.values()); ms=[o for o in objs if o.type=='MESH']
    t0=lib.tris(ms)
    for o in ms:
        for sl in o.material_slots:
            m=sl.material
            if m.name in mp:
                lop,r,mt=mp[m.name]
                rgb=lib._rgb_mat(m)[0]; srgb=tuple(min(1,max(0,lib._srgb(x))) for x in rgb)
                hx="#%02X%02X%02X"%tuple(int(x*255) for x in srgb)
                sl.material=lib.mat(lop,hx,r=r,m=mt,ten=f"{n}_{m.name}_{hx[1:]}")
        lib.uv_met(o)
    lib.xuat(O+n+'.glb',objs)
    f=lib.render(O+'v_'+n,ms,size=360)
    ims=[Image.open(x) for x in f]; w=Image.new('RGB',(360*len(ims),360));[w.paste(im,(i*360,0)) for i,im in enumerate(ims)]; w.save(O+'v_'+n+'.png')
    log[n]=(t0,lib.tris(ms),[o.name for o in objs])
print(json.dumps(log))
