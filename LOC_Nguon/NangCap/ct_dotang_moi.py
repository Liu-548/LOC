import sys, math, random, os, json
sys.path.insert(0, '/home/claude/nc'); import lib
from lib import *
import bpy
from mathutils import Vector
from PIL import Image
OUT = '/home/claude/nc/tang/out/'; os.makedirs(OUT, exist_ok=True)
T = '/home/claude/nc/tang/'
R = random.Random(7)

def ban_go(w, d, h, go, goT, gac=None, day_mat=0.022):
    """bàn con gỗ: 4 chân vuông vát, diềm, gác dưới"""
    k = 0.032
    for sx in (-1, 1):
        for sy in (-1, 1):
            box((k, k, h - day_mat), (sx * (w / 2 - k / 2 - 0.01), sy * (d / 2 - k / 2 - 0.01), (h - day_mat) / 2), goT, b=0.004)
    for sy in (-1, 1): box((w - 0.06, 0.016, 0.07), (0, sy * (d / 2 - 0.026), h - day_mat - 0.035), goT, b=0.002)
    for sx in (-1, 1): box((0.016, d - 0.06, 0.07), (sx * (w / 2 - 0.026), 0, h - day_mat - 0.035), goT, b=0.002)
    box((w, d, day_mat), (0, 0, h - day_mat / 2), go, b=0.004)
    if gac: box((w - 0.05, d - 0.05, 0.015), (0, 0, gac), go, b=0.002)

def thung_phung_dieu():
    go = mat("go", "#6A4A2E", r=0.5); goT = mat("go", "#3E2A19", r=0.55, ten="go_toi")
    giay = mat("giay", "#ECE8DA", r=0.85); den = mat("giay", "#1C1B1A", r=0.8, ten="bang_den"); nap = mat("giay", "#DCD6C4", r=0.85, ten="nap")
    nhan = mat("anh", "#FFFFFF", img=T + "phungdieu.png", ten="nhan_phungdieu")
    ban_go(0.41, 0.31, 0.60, go, goT, gac=0.20)
    box((0.37, 0.27, 0.24), (0, 0, 0.60 + 0.12), giay, b=0.003)
    for z in (0.645, 0.795): box((0.374, 0.274, 0.028), (0, 0, z), den, b=0.001)
    box((0.39, 0.29, 0.03), (0, 0, 0.84 + 0.015), nap, b=0.004)          # nắp chụp
    box((0.394, 0.294, 0.012), (0, 0, 0.846), den, b=0.001)              # viền đen nắp
    box((0.15, 0.016, 0.004), (0, 0.02, 0.871), den, b=0)                # khe
    box((0.10, 0.004, 0.06), (0.01, 0.02, 0.86), giay, b=0, rot=(0, 0, 4))   # phong bì thò khe
    plane(0.27, 0.068, (0, -0.1365, 0.72), nhan)
    # dải băng tang chéo góc trước
    box((0.012, 0.003, 0.20), (-0.165, -0.137, 0.72), den, b=0, rot=(0, 30, 0))

def khay_nhang():
    go = mat("go", "#6A4A2E", r=0.5); goT = mat("go", "#3E2A19", r=0.55, ten="go_toi")
    son = mat("goson", "#5A1A12", r=0.3, ten="son_khay"); nhang = mat("thuc", "#A63A25", r=0.8, ten="than_nhang")
    chan = mat("dan", "#C9A06A", r=0.8, ten="chan_nhang"); day = mat("vai", "#9E1B1B", r=0.7, ten="day_do")
    giay = mat("giay", "#EFEBDD", r=0.85); mep = mat("giay", "#D9D3C0", r=0.85, ten="giay_cu")
    ban_go(0.42, 0.30, 0.605, go, goT)
    z0 = 0.605
    box((0.38, 0.26, 0.008), (0, 0, z0 + 0.004), son, b=0.002)
    for s in (-1, 1):
        box((0.38, 0.01, 0.022), (0, s * 0.125, z0 + 0.011), son, b=0.003)
        box((0.01, 0.26, 0.022), (s * 0.185, 0, z0 + 0.011), son, b=0.003)
    # bó nhang nằm dọc X: ~24 que, phần thân đỏ + chân tre vàng, buộc dây đỏ
    bx, by, cz = -0.075, -0.03, z0 + 0.008 + 0.018
    for i in range(24):
        a = R.uniform(0, 6.283); rr = 0.016 * math.sqrt(R.random())
        y = by + rr * math.cos(a); z = cz + rr * math.sin(a); dx = R.uniform(-0.006, 0.006)
        cyl(0.0018, 0.20, (bx - 0.10 + dx, y, z), nhang, n=5, b=0, rot=(0, 90, 0))
        cyl(0.0012, 0.07, (bx + 0.10 + dx, y, z), chan, n=4, b=0, rot=(0, 90, 0))
    cyl(0.019, 0.012, (bx + 0.03, by, cz), day, n=16, b=0, rot=(0, 90, 0))
    # xấp phong bì
    for i, ry in enumerate((0, 9, -6, 4, -3, 7)):
        box((0.11, 0.07, 0.003), (0.085, 0.03, z0 + 0.0095 + i * 0.0032), giay if i % 2 == 0 else mep, b=0, rot=(0, 0, ry))
    box((0.10, 0.03, 0.0008), (0.085, 0.045, z0 + 0.0095 + 6 * 0.0032), mep, b=0, rot=(0, 0, 7))
    # bao diêm
    box((0.05, 0.035, 0.015), (0.13, -0.08, z0 + 0.016), mat("giay", "#C23B22", ten="bao_diem"), b=0.001, rot=(0, 0, -12))

def bai_vi():
    den = mat("goson", "#161412", r=0.35, ten="khung_den"); giay = mat("anh", "#FFFFFF", img=T + "linhvi.png", ten="giay_linhvi")
    W, H, k = 0.15, 0.30, 0.012
    parts = []
    parts.append(box((W, k, k), (0, 0, H - k / 2), den, b=0.002)); parts.append(box((W, k, k), (0, 0, k / 2), den, b=0.002))
    for s in (-1, 1): parts.append(box((k, k, H - 2 * k), (s * (W / 2 - k / 2), 0, H / 2), den, b=0.002))
    parts.append(box((W - 0.012, 0.004, H - 0.012), (0, 0.004, H / 2), den, b=0))    # tấm lưng
    parts.append(plane(W - 0.024, H - 0.024, (0, -0.0025, H / 2), giay))
    for p in parts:   # ngả ra sau 8°, chân khung ở y = 0
        p.data.transform(Matrix.Rotation(math.radians(-8), 4, 'X') @ Matrix.Translation(p.location)); p.location = (0, 0, 0)
    # chân chống sau
    box((0.012, 0.006, 0.20), (0, 0.075, 0.095), den, b=0.001, rot=(-16, 0, 0))
    # đế nêm
    box((W + 0.01, 0.03, 0.008), (0, 0.006, 0.004), den, b=0.002)

def den_dau():
    dong = mat("dong", "#9A6A2E", r=0.35, m=0.9); kinh = mat("kinh", "#E8EEE8", r=0.05, a=0.28, ten="kinh_den", hai_mat=True)
    dau = mat("kinh", "#B8862B", r=0.1, a=0.55, ten="dau_hoa"); lua = mat("den", "#FFB040", emis="#FFB040", ten="lua")
    bac = mat("vai", "#3A3028", ten="bac"); muoi = mat("kl", "#5A5048", r=0.5, m=0.8, ten="am_khoi")
    lathe([(0, 0), (0.06, 0), (0.06, 0.004), (0.05, 0.012), (0.022, 0.03), (0.02, 0.045), (0, 0.045)], M=dong, name="de")
    lathe([(0, 0.045), (0.03, 0.046), (0.05, 0.06), (0.054, 0.08), (0.048, 0.10), (0.022, 0.11), (0, 0.11)], M=kinh, name="binh")   # bình thuỷ tinh
    lathe([(0, 0.047), (0.028, 0.048), (0.046, 0.06), (0.05, 0.075), (0, 0.075)], M=dau, name="dau")
    lathe([(0, 0.108), (0.024, 0.108), (0.026, 0.118), (0.034, 0.12), (0.034, 0.128), (0, 0.128)], M=dong, name="co")   # cổ đồng + mâm đỡ
    for a in range(4):   # 4 vấu kẹp ống khói
        t = a * math.pi / 2; box((0.004, 0.006, 0.016), (0.031 * math.cos(t), 0.031 * math.sin(t), 0.134), dong, b=0, rot=(0, 0, math.degrees(t)))
    cyl(0.004, 0.022, (0.04, 0, 0.117), dong, n=10, b=0, rot=(0, 90, 0)); cyl(0.008, 0.004, (0.062, 0, 0.117), dong, n=14, b=0, rot=(0, 90, 0))   # núm vặn bấc
    box((0.012, 0.002, 0.012), (0, 0, 0.134), bac, b=0)
    lathe([(0.03, 0.128), (0.031, 0.14), (0.042, 0.16), (0.044, 0.18), (0.034, 0.205), (0.019, 0.225), (0.018, 0.27), (0.0165, 0.27), (0.0165, 0.226), (0.032, 0.205), (0.042, 0.18), (0.04, 0.16), (0.0285, 0.14), (0.0285, 0.128)], M=kinh, name="ong_khoi")
    lathe([(0.0175, 0.24), (0.0186, 0.255), (0.0186, 0.27), (0.0175, 0.27)], M=muoi, name="muoi")   # muội đầu ống
    sphere(0.008, (0, 0, 0.152), lua, scale=(1, 1, 2.6), n=12)

def khan_tang():
    vai = mat("vai", "#EEEAE0", r=0.9); vai2 = mat("vai", "#DAD6CA", r=0.9, ten="vai_bong")
    for i, (ry, ox) in enumerate(zip((0, 3, -2, 4, -3), (0, 0.004, -0.003, 0.002, -0.002))):
        o = cushion((0.28, 0.13, 0.0105), (ox, 0, 0.0055 + i * 0.0095), vai if i % 2 == 0 else vai2, r=0.004, phong=0.003)
        o.rotation_euler.z = math.radians(ry)
    # đuôi khăn thõng mép trên xuống
    pts = [(-0.12, -0.02, 0.048), (-0.15, -0.02, 0.046), (-0.165, -0.02, 0.03), (-0.17, -0.02, 0.008), (-0.172, -0.02, 0.0)]
    tube(pts, 0.004, vai, n=8, name="duoi")
    box((0.05, 0.07, 0.002), (-0.12, -0.02, 0.0485), vai, b=0)

def quat_cay():
    xanh = mat("nhua", "#2E6B45", r=0.35, ten="de_xanh"); trang = mat("nhua", "#D8D6CC", r=0.4, ten="than_kem")
    xam = mat("kl", "#7C8288", r=0.35, m=0.85, ten="ong_inox"); long_ = mat("kl", "#8E9398", r=0.4, m=0.8, ten="long_quat")
    canh = mat("nhua", "#7FB0D0", r=0.25, ten="canh_xanh"); nut = mat("nhua", "#E6E2D2", r=0.4, ten="phim")
    den = mat("nhua", "#2A2A2A", r=0.5, ten="nhua_den")
    lathe([(0, 0), (0.19, 0), (0.19, 0.012), (0.17, 0.035), (0.06, 0.05), (0.035, 0.07), (0, 0.07)], M=xanh, name="de")
    for i in range(4): box((0.026, 0.02, 0.012), (-0.05 + i * 0.033, -0.12, 0.033), nut, b=0.002, rot=(-18, 0, 0))   # 4 phím số
    cyl(0.018, 0.55, (0, 0, 0.06), trang, n=20, b=0.002)          # ống dưới
    cyl(0.012, 0.42, (0, 0, 0.60), xam, n=16, b=0.001)            # ống lồng inox
    cyl(0.022, 0.03, (0, 0, 0.60), den, n=20, b=0.002)            # khoá ống
    Z = 1.07; tilt = math.radians(-8)
    head = []
    head.append(cyl(0.03, 0.06, (0, 0, Z - 0.03), trang, n=16, b=0.002))   # khớp gật
    head.append(lathe([(0, -0.02), (0.055, -0.02), (0.065, 0.03), (0.06, 0.12), (0.04, 0.15), (0, 0.155)], M=trang, name="dong_co"))
    head[-1].rotation_euler = (math.radians(90), 0, 0); head[-1].location = (0, 0.16, Z + 0.03)
    head.append(cyl(0.03, 0.04, (0, -0.02, Z + 0.03), canh, n=16, b=0.004, rot=(90, 0, 0)))   # chụp tâm cánh
    for i in range(3):
        a = math.radians(25 + i * 120)
        bl = cushion((0.08, 0.006, 0.16), (0, 0, 0), canh, r=0.03, phong=0.002)
        bl.data.transform(Matrix.Rotation(math.radians(18), 4, 'Z'))
        bl.data.transform(Matrix.Translation((0, 0, 0.095)))
        bl.data.transform(Matrix.Rotation(a, 4, 'Y'))
        bl.location = (0, -0.04, Z + 0.03); head.append(bl)
    # lồng: 2 vành + vành trong + 24 nan cong + 8 nan sau
    for yy, rr in ((-0.085, 0.19), (0.02, 0.19), (-0.09, 0.10)):
        pts = [(rr * math.cos(t * math.pi / 24), yy, Z + 0.03 + rr * math.sin(t * math.pi / 24)) for t in range(49)]
        head.append(tube(pts, 0.0035, long_, n=6))
    for i in range(24):
        t = i * math.pi / 12
        pts = [((0.02 + s * 0.17) * math.cos(t), -0.085 - 0.02 * math.sin(s * math.pi), Z + 0.03 + (0.02 + s * 0.17) * math.sin(t)) for s in (0, 0.25, 0.5, 0.75, 1.0)]
        head.append(tube(pts, 0.0018, long_, n=4))
        pts = [(0.19 * math.cos(t), -0.085, Z + 0.03 + 0.19 * math.sin(t)), (0.19 * math.cos(t), 0.02, Z + 0.03 + 0.19 * math.sin(t))]
        head.append(tube(pts, 0.0018, long_, n=4))
    head.append(cyl(0.025, 0.006, (0, -0.105, Z + 0.03), long_, n=16, b=0.001, rot=(90, 0, 0)))   # logo tâm lồng
    from mathutils import Matrix as Mx
    piv = Vector((0, 0, Z))
    for o in head:
        o.matrix_world = Mx.Translation(piv) @ Mx.Rotation(tilt, 4, 'X') @ Mx.Translation(-piv) @ o.matrix_world

def mac_ao():
    go = mat("go", "#5A3B22", r=0.45); dong = mat("dong", "#B8862B", r=0.3, m=0.9)
    for i in range(4):   # 4 chân cong
        a = i * math.pi / 2 + math.pi / 4
        pts = [(0.03 * math.cos(a), 0.03 * math.sin(a), 0.12), (0.12 * math.cos(a), 0.12 * math.sin(a), 0.05), (0.2 * math.cos(a), 0.2 * math.sin(a), 0.012)]
        tube(pts, 0.016, go, n=10)
        sphere(0.018, (0.2 * math.cos(a), 0.2 * math.sin(a), 0.012), go, scale=(1, 1, 0.6), n=12)
    lathe([(0, 0.0), (0.045, 0.0), (0.05, 0.03), (0.04, 0.12), (0.03, 0.15), (0.022, 0.17), (0.02, 0.6), (0.026, 0.62), (0.026, 0.64), (0.019, 0.66), (0.018, 1.48), (0.024, 1.5), (0.024, 1.53), (0.018, 1.55), (0, 1.55)], M=go, name="cot", n=24)
    lathe([(0, 1.55), (0.022, 1.56), (0.034, 1.6), (0.026, 1.64), (0, 1.66)], M=go, name="nut")
    for tier, zz in enumerate((1.50, 1.36)):
        for i in range(4):
            a = i * math.pi / 2 + tier * math.pi / 4
            c, s = math.cos(a), math.sin(a)
            pts = [(0.02 * c, 0.02 * s, zz), (0.07 * c, 0.07 * s, zz + 0.03), (0.1 * c, 0.1 * s, zz + 0.085), (0.105 * c, 0.105 * s, zz + 0.11)]
            tube(pts, 0.006, dong if tier == 0 else go, n=8)
            sphere(0.01, (0.105 * c, 0.105 * s, zz + 0.115), dong, n=10)
    # mũ cối treo một móc
    lathe([(0, 1.42), (0.13, 1.42), (0.13, 1.43), (0.1, 1.44), (0.1, 1.5), (0.06, 1.56), (0, 1.57)], M=mat("vai", "#6B6B4A", r=0.9, ten="mu_coi"), name="mu").location = (0.11, 0, 0.0)

CT = {"ThungPhungDieu": thung_phung_dieu, "KhayNhang_PhongBi": khay_nhang, "BaiVi_Vong": bai_vi, "DenDau_GamQuanTai": den_dau,
      "KhanTang_Chong": khan_tang, "QuatCayDung_Moi": quat_cay, "MacAoDung_Go": mac_ao}
from mathutils import Matrix
log = {}
for n in (sys.argv[sys.argv.index('--') + 1:] or CT):
    lib.reset(); CT[n]()
    o = lib.gop(n)
    mn, mx = bbox([o])
    # gốc: tâm XY, đáy z = 0
    o.data.transform(Matrix.Translation((-(mn.x + mx.x) / 2, -(mn.y + mx.y) / 2, -mn.z)))
    lib.xuat(OUT + n + '.glb', [o])
    mn, mx = bbox([o]); log[n] = dict(tris=lib.tris([o]), kt=[round(v, 3) for v in (mx - mn)])
    f = lib.render(OUT + 'v_' + n, [o], size=400, views=((-90, 10), (-50, 25), (40, 20)))
    ims = [Image.open(x) for x in f]; w = Image.new('RGB', (1200, 400)); [w.paste(im, (i * 400, 0)) for i, im in enumerate(ims)]; w.save(OUT + 'v_' + n + '.png')
print(json.dumps(log))
