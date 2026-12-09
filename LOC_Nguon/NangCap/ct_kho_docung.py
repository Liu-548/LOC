import sys, math, random, os, json
sys.path.insert(0, '/home/claude/nc'); import lib
from lib import *
import bpy
from mathutils import Vector, Matrix
from PIL import Image
OUT = '/home/claude/kho/out/'; os.makedirs(OUT, exist_ok=True); T = '/home/claude/kho/'
R = random.Random(11)

def thung():
    go = mat("go", "#5E4128", r=0.7, ten="go_thung"); goT = mat("go", "#3F2B1B", r=0.75, ten="go_thung_toi")
    phan = mat("anh", "#FFFFFF", img=T + "phan_docung.png", ten="mat_phan_docung")
    bao = mat("anh", "#FFFFFF", img=T + "giay_bao.png", ten="giay_bao")
    vm = mat("anh", "#FFFFFF", img=T + "vang_ma.png", ten="vang_ma")
    su = mat("gom", "#E9E4D6", r=0.25, ten="chen_su"); lam = mat("gom", "#2C4A8A", r=0.25, ten="vien_lam")
    nh = mat("thuc", "#9C3424", r=0.8, ten="nhang"); tre = mat("dan", "#C9A06A", r=0.8, ten="chan_nhang")
    day = mat("vai", "#A62B22", r=0.7, ten="day_do")
    Wd, D, H, t = 0.80, 0.50, 0.50, 0.022
    # đáy + 4 vách ván (mỗi vách 3 tấm ván có khe), nẹp góc
    box((Wd, D, t), (0, 0, t / 2), goT, b=0.003)
    for k in range(3):
        z = t + k * (H - t) / 3 + (H - t) / 6
        hz = (H - t) / 3 - 0.006
        for y in (-D / 2 + t / 2, D / 2 - t / 2):
            if y < 0: continue   # mặt trước dùng tấm có chữ phấn
            box((Wd, t, hz), (0, y, z), go, b=0.002)
        for x in (-Wd / 2 + t / 2, Wd / 2 - t / 2): box((t, D - 2 * t, hz), (x, 0, z), go, b=0.002)
    box((Wd, t, H - t), (0, -D / 2 + t / 2, t + (H - t) / 2), go, b=0.002)
    plane(Wd - 0.01, H - t - 0.01, (0, -D / 2 - 0.0012, t + (H - t) / 2), phan)
    for x in (-Wd / 2 + 0.02, Wd / 2 - 0.02):
        for y in (-D / 2 + 0.02, D / 2 - 0.02): box((0.04, 0.04, H), (x, y, H / 2), goT, b=0.004)
    # quai dây thừng hai đầu
    for s in (-1, 1):
        tube([(s * (Wd / 2 + 0.004), -0.07, H - 0.06), (s * (Wd / 2 + 0.03), 0, H - 0.1), (s * (Wd / 2 + 0.004), 0.07, H - 0.06)], 0.007, mat("dan", "#8E7A55", ten="thung_quai"), n=8)
    # nắp dựng nghiêng sau lưng (dựa tường)
    nap = box((Wd, 0.022, D), (0, D / 2 + 0.05, H * 0.5 + 0.18), go, b=0.003, rot=(-70, 0, 0))
    # ── đồ bên trong: lớp giấy vàng mã, bó chén bọc báo, bó nhang
    z0 = t
    for i in range(6): box((0.30, 0.22, 0.012), (-0.18 + R.uniform(-0.01, 0.01), 0.08, z0 + 0.006 + i * 0.012), vm, b=0, rot=(0, 0, R.uniform(-6, 6)))
    for i in range(5):   # năm chén bọc báo, xếp hàng
        x = -0.27 + i * 0.12
        o = sphere(0.055, (x, -0.11, z0 + 0.05), bao, scale=(1, 1, 0.85), n=14)
        bmesh_n = o.data
        for v in bmesh_n.vertices: v.co += Vector((R.uniform(-.006, .006), R.uniform(-.006, .006), R.uniform(-.006, .006))) / max(o.scale)
    # một cái đã bóc ra một nửa: thấy chén mới, men trắng viền lam
    lathe([(0, 0), (0.015, 0), (0.016, 0.006), (0.021, 0.011), (0.027, 0.022), (0.031, 0.036), (0.032, 0.042), (0.029, 0.042), (0.026, 0.031), (0.019, 0.016), (0, 0.012)], M=su, name="chen_moi").location = (0.30, -0.11, z0 + 0.10)
    lathe([(0.0315, 0.040), (0.0322, 0.042), (0.0322, 0.043), (0.0312, 0.043)], M=lam, name="vien").location = (0.30, -0.11, z0 + 0.10)
    for i in range(30):   # bó nhang dài nằm chéo
        a = R.uniform(0, 6.28); rr = 0.018 * math.sqrt(R.random())
        cyl(0.002, 0.40, (-0.21 + rr * math.cos(a), 0.12 + rr * math.sin(a), z0 + 0.10 + rr * math.sin(a) * 0.5), nh, n=5, b=0, rot=(0, 90, 12))
    cyl(0.022, 0.015, (-0.10, 0.155, z0 + 0.10), day, n=16, b=0, rot=(0, 90, 12))

def mam():
    dong = mat("dong", "#9C7434", r=0.38, m=0.85, ten="dong_xin"); muoi = mat("kl", "#5B4A30", r=0.6, m=0.6, ten="dong_xin_toi")
    lathe([(0, 0.004), (0.15, 0.004), (0.152, 0), (0.17, 0), (0.172, 0.006), (0.20, 0.012), (0.215, 0.028), (0.222, 0.036), (0.218, 0.038), (0.208, 0.03), (0.19, 0.016), (0, 0.012)], M=dong, name="mam", n=48)
    lathe([(0.10, 0.0125), (0.12, 0.0128), (0.12, 0.0132), (0.10, 0.0132)], M=muoi, name="vong_cham", n=48)   # vòng chạm hoa văn đã xỉn

CT = {"ThungDoCung_Bo": thung, "MamDong": mam}
log = {}
for n, f in CT.items():
    lib.reset(); f(); o = lib.gop(n)
    mn, mx = bbox([o]); o.data.transform(Matrix.Translation((-(mn.x + mx.x) / 2, -(mn.y + mx.y) / 2, -mn.z)))
    lib.xuat(OUT + n + '.glb', [o]); mn, mx = bbox([o]); log[n] = dict(tris=lib.tris([o]), kt=[round(v, 3) for v in (mx - mn)])
    fs = lib.render(OUT + 'v_' + n, [o], size=420, views=((-90, 30), (-50, 40), (30, 55)))
    ims = [Image.open(x) for x in fs]; w = Image.new('RGB', (1260, 420)); [w.paste(im, (i * 420, 0)) for i, im in enumerate(ims)]; w.save(OUT + 'v_' + n + '.png')
print(json.dumps(log))
