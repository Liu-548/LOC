# Dựng tay cổng sắt / cửa sắt (19/11). Giữ bbox + bản lề tại x=0 như file gốc.
import math, random
from lib import *

XANH = "#4A6652"; GI = "#7A4630"; GI2 = "#5E3A28"

def _ri(seed): random.seed(seed); return random

def _gi_vet(x0, x1, z0, z1, y, n, seed, M, day=0.0008):
    """mảng gỉ sát chân: hộp mỏng nằm trên mặt tấm"""
    r = _ri(seed)
    for i in range(n):
        w = r.uniform(0.02, 0.09); h = r.uniform(0.01, 0.05) * (1.0 if i % 3 else 1.8)
        x = r.uniform(min(x0, x1) + w / 2, max(x0, x1) - w / 2); z = r.uniform(z0, z1)
        box((w, day, h), (x, y, z + h / 2), M, b=0)

def canh_cong(c, cao_ton=0.9, n_song=None):
    W = c.sz.x; H = c.sz.z; T = 0.03
    s = -1 if c.mx.x < 0.01 else 1          # cánh trải về −x hay +x
    X = lambda u: s * u                     # u: khoảng cách từ bản lề
    son = mat("son", XANH, r=0.5, m=0.25, ten="cong_son_xanh")
    gi = mat("sat", GI, r=0.85, m=0.4, ten="cong_gi")
    sat = mat("sat", "#3A3A36", r=0.6, m=0.7, ten="cong_banle")
    k = 0.04                                 # hộp 40×30
    # khung
    box((k, T, H), (X(k / 2), 0, H / 2), son)                       # đố bản lề
    box((k, T, H), (X(W - k / 2), 0, H / 2), son)                   # đố mép tự do
    for z in (k / 2, cao_ton, H - k / 2):
        box((W - 2 * k, T, k if z != cao_ton else 0.03), (X(W / 2), 0, z), son)
    # tôn dưới + 2 gân dập
    box((W - 2 * k, 0.0016, cao_ton - k - 0.015), (X(W / 2), 0, (k + cao_ton - 0.015) / 2), son, b=0)
    for zg in (0.30, 0.60):
        for y in (-0.0018, 0.0018):
            box((W - 2 * k - 0.04, 0.003, 0.022), (X(W / 2), y, zg), son, b=0.001)
    # song tròn trên
    n = n_song or max(5, round((W - 2 * k) / 0.12))
    bu = (W - 2 * k) / (n + 1)
    for i in range(n):
        cyl(0.007, H - k - cao_ton - 0.015, (X(k + bu * (i + 1)), 0, cao_ton + 0.015), son, n=12, b=0)
    # hoa văn giữa: hai thanh dẹt chéo + ô thoi
    zc = cao_ton + (H - cao_ton) * 0.5; uc = W / 2
    for du, ang in ((-0.09, 35), (0.09, 35)):
        box((0.16, 0.008, 0.012), (X(uc + du), 0, zc), son, b=0.001, rot=(0, -ang * s, 0))
    box((0.07, 0.008, 0.07), (X(uc), 0, zc), son, b=0.001, rot=(0, 45, 0))
    # bản lề cối + gỉ chân tôn + vệt gỉ quanh bản lề
    for z in (0.22, H - 0.22):
        cyl(0.013, 0.09, (X(0.013), 0.0, z - 0.045), sat, n=14, b=0.001)
    for y, sd in ((-0.0012, 7), (0.0012, 11)):
        _gi_vet(X(k), X(W - k), k + 0.005, 0.16, y, 16, sd + int(W * 100), gi)
    box((W - 0.02, T + 0.002, 0.012), (X(W / 2), 0, 0.006), gi, b=0.001)   # chân khung gỉ sẫm
    return None

def cua_sat_kinh(c):
    W = c.sz.x; H = c.sz.z; T = c.sz.y
    son = mat("son", "#5D6B66", r=0.5, m=0.3, ten="cua_sau_son")
    gi = mat("sat", GI, r=0.85, m=0.4, ten="cua_sau_gi")
    kinh = mat("kinh", "#A7B8B4", r=0.08, a=0.35, ten="cua_sau_kinh")
    inox = mat("inox", "#B9BBB6", r=0.25, m=0.9, ten="cua_sau_taynam")
    k = 0.045
    box((k, T, H), (k / 2, 0, H / 2), son); box((k, T, H), (W - k / 2, 0, H / 2), son)
    box((W - 2 * k, T, k), (W / 2, 0, H - k / 2), son); box((W - 2 * k, T, 0.08), (W / 2, 0, 0.04), son)
    zr = 1.10; box((W - 2 * k, T * 0.8, 0.05), (W / 2, 0, zr), son)
    # 2 đố kính → 3 ô
    wi = (W - 2 * k) / 3
    for i in (1, 2): box((0.025, T * 0.6, H - k - zr - 0.025), (k + wi * i, 0, (zr + 0.025 + H - k) / 2), son)
    for i in range(3):
        box((wi - 0.03, 0.005, H - k - zr - 0.04), (k + wi * (i + 0.5), 0, (zr + 0.025 + H - k) / 2), kinh, b=0)
        for y in (-0.008, 0.008):                                    # nẹp kính
            box((wi - 0.025, 0.006, 0.012), (k + wi * (i + 0.5), y, zr + 0.031), son, b=0.001)
    # tôn dưới 2 gân
    box((W - 2 * k, 0.0016, zr - 0.105), (W / 2, 0, (0.08 + zr - 0.025) / 2), son, b=0)
    for zg in (0.42, 0.78):
        for y in (-0.002, 0.002): box((W - 2 * k - 0.05, 0.003, 0.025), (W / 2, y, zg), son, b=0.001)
    # tay nắm gạt + hộp khoá ở mép tự do
    for y, sg in ((-T / 2, -1), (T / 2, 1)):
        box((0.04, 0.012, 0.17), (W - 0.075, y + sg * 0.006, 1.0), inox, b=0.002)
        box((0.12, 0.012, 0.018), (W - 0.11, y + sg * 0.022, 1.04), inox, b=0.004)
        cyl(0.007, 0.02, (W - 0.075, y + sg * 0.006, 0.93), inox, n=12, b=0, rot=(90, 0, 0))
    for z in (0.25, 1.1, 1.95): cyl(0.012, 0.09, (0.012, 0, z - 0.045), son, n=14, b=0.001)
    for y, sd in ((-T / 2 - 0.0004, 3), (T / 2 + 0.0004, 5)): _gi_vet(k, W - k, 0.08, 0.2, y, 14, sd, gi)
    return None

def cua_sat_ham(c):
    W = -c.mn.x; H = c.sz.z                 # trải về −x, bản lề nhô +y
    son = mat("son", "#5F6E6A", r=0.6, m=0.3, ten="cua_ham_son")
    gi = mat("sat", GI, r=0.9, m=0.35, ten="cua_ham_gi"); gi2 = mat("sat", GI2, r=0.9, m=0.3, ten="cua_ham_gi_sam")
    sat = mat("sat", "#3E3A35", r=0.7, m=0.6, ten="cua_ham_banle")
    box((W, 0.04, H), (-W / 2, 0, H / 2), son, b=0.003)               # tấm dày, mặt đúng ±0,02 (khoá đặt ở 0,021)
    # đường hàn khung (gờ 1 mm, tránh vùng khoá sát mép tự do)
    for y in (-0.0205, 0.0205):
        for z in (0.06, H - 0.06, H * 0.5): box((W - 0.42, 0.001, 0.008), (-W / 2 + 0.17, y, z), son, b=0)
        box((0.008, 0.001, H - 0.12), (-0.06, y, H / 2), son, b=0)
    # 3 bản lề lá nhô mặt +y
    for z in (0.18, H / 2, H - 0.18):
        box((0.09, 0.004, 0.11), (-0.045, 0.022, z), sat, b=0.001)
        cyl(0.011, 0.11, (0.004, 0.025, z - 0.055), sat, n=14, b=0.001)
        for dz in (-0.035, 0.035): cyl(0.006, 0.004, (-0.06, 0.024, z + dz), sat, n=10, b=0, rot=(-90, 0, 0))
    for y, sd in ((-0.0206, 21), (0.0206, 23)):
        _gi_vet(-W + 0.01, -0.01, 0.0, 0.22, y, 22, sd, gi); _gi_vet(-W + 0.4, -0.02, 0.4, H - 0.2, y, 6, sd + 3, gi2)
    box((W, 0.042, 0.02), (-W / 2, 0, 0.01), gi2, b=0.001)
    return None

def tu_dong(c):
    return nang_tu_goc(c, giu_node=[n for n in c.goc if n != c.ten], ten_vl_giu=())

CT = {"CongSat_CanhPhai": canh_cong, "CongSat_CanhTrai": canh_cong, "CongSat_CuaNgach": canh_cong,
      "CuaSatKinh_Sau": cua_sat_kinh, "CuaSatHam_Canh": cua_sat_ham,
      "KhoaCua_Hasp": tu_dong, "MocKhoaCuaHam": tu_dong}
