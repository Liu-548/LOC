# Lá bùa của thầy — nét bút lông hư cấu (không chữ Hán/Nôm thật), giấy vàng, viền son, dấu triện
import numpy as np, cv2, math
from tex import nen, mep_rach, toi_mep, dong_goi, fbm
S = 2                       # vẽ gấp đôi rồi thu nhỏ cho mượt
W, H = 340 * S, 900 * S
r = np.random.default_rng(7)

def catmull(pts, n=24):
    pts = [pts[0]] + list(pts) + [pts[-1]]; out = []
    for i in range(1, len(pts) - 2):
        p0, p1, p2, p3 = map(np.array, pts[i - 1:i + 3])
        n = max(8, int(np.linalg.norm(p2 - p1) / 1.5))
        for t in np.linspace(0, 1, n, endpoint=False):
            out.append(.5 * ((2 * p1) + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (-p0 + 3 * p1 - 3 * p2 + p3) * t ** 3))
    out.append(np.array(pts[-2])); return np.array(out)

def net(m, pts, w0, w1=None, kho=.0, seed=0):
    """nét bút lông: đầu ấn đậm, thon dần; kho = độ khô (xơ trắng ở cuối nét)"""
    w1 = w0 * .25 if w1 is None else w1
    p = catmull([(x * S, y * S) for x, y in pts]); n = len(p)
    L = np.zeros_like(m)
    for i, q in enumerate(p):
        t = i / max(1, n - 1)
        w = (w0 + (w1 - w0) * t ** .8) * (1 + .5 * math.exp(-t * 14)) * S   # đầu nét bè ra
        cv2.circle(L, (int(q[0]), int(q[1])), max(1, int(w / 2)), 1.0, -1, cv2.LINE_AA)
    if kho:
        g = np.random.default_rng(seed).random((H // 3, W // 3)).astype(np.float32)
        g = cv2.resize(cv2.GaussianBlur(g, (0, 0), 1), (W, H)); 
        dist = np.zeros_like(m); 
        for i, q in enumerate(p[int(n * .55):]): cv2.circle(dist, (int(q[0]), int(q[1])), int(w0 * S), (i + 1) / (n * .45), -1)
        L *= 1 - (g > .55 - .35 * dist) * np.clip(dist, 0, 1) * kho
    np.maximum(m, L, out=m)

def cham(m, x, y, rr): cv2.circle(m, (int(x * S), int(y * S)), int(rr * S), 1.0, -1, cv2.LINE_AA)

m = np.zeros((H, W), np.float32); cx = 170
# ── đầu bùa: ba chấm nối nhau (tam thai) + nét mũ cong
for x, y in [(130, 92), (170, 78), (210, 92)]: cham(m, x, y, 9)
net(m, [(130, 92), (170, 78), (210, 92)], 4, 3)
net(m, [(92, 150), (130, 120), (170, 112), (212, 120), (250, 152)], 13, 5, .6, 1)
net(m, [(170, 112), (168, 140), (172, 168)], 11, 6)
# ── thân: sống dọc dài, hai bên móc cuộn mây xen kẽ
net(m, [(172, 168), (166, 260), (176, 380), (164, 500), (174, 620), (168, 700)], 22, 9, .55, 2)
# vòng nhật nguyệt giữa thân
cv2.circle(m, (171 * S, 400 * S), 30 * S, 1.0, 7 * S, cv2.LINE_AA); cv2.circle(m, (171 * S, 400 * S), 30 * S + 1, 0, 0)
net(m, [(146, 400), (196, 400)], 6, 4)
for y in (590, 612): net(m, [(150, y), (171, y - 3), (194, y)], 7, 3, .3, y)
for k, (y, s) in enumerate([(222, -1), (300, 1), (470, 1), (530, -1)]):
    x0 = 170 + s * 6
    pts = [(x0, y), (x0 + s * 48, y - 12), (x0 + s * 78, y + 10), (x0 + s * 66, y + 38), (x0 + s * 42, y + 30), (x0 + s * 52, y + 16)]
    net(m, pts, 12 - k * .8, 3.5, .45, 10 + k)
# ── bảy chấm Bắc Đẩu bên trái thân
dau = [(70, 240), (58, 276), (76, 310), (96, 336), (88, 380), (110, 410), (132, 432)]
for i in range(6): net(m, [dau[i], dau[i + 1]], 2.2, 2.2)
for x, y in dau: cham(m, x, y, 6.5)
# ── chân bùa: nét quét ngang + xoắn ốc
net(m, [(96, 640), (140, 628), (200, 634), (252, 622)], 12, 5, .7, 20)
sp = [(170 + math.cos(a) * (34 - a * 2.6), 735 + math.sin(a) * (30 - a * 2.4)) for a in np.linspace(0, 10.5, 22)]
net(m, [(168, 700)] + sp, 11, 3, .4, 21)

# loang mực: viền nhoè nhẹ quanh nét
bleed = cv2.GaussianBlur(m, (0, 0), 2.2 * S)
ink = np.clip(np.maximum(m, bleed * .35), 0, 1)

# ── giấy vàng + xơ, tối mép, hơi nhàu
paper = nen(H, W, (206, 164, 62), 71, hat=.14, soi=900)
paper = toi_mep(H, W, paper, 60 * S, .35)
crease = fbm(H, W, 77, ((300, .6), (80, .4))) - .5
paper *= (1 + crease[..., None] * .10)
# viền son kép, nét tay không đều
vien = np.zeros((H, W), np.float32)
for d, w in ((18, 6), (32, 2.2)):
    pts = [(d, d), (340 - d, d), (340 - d, 900 - d), (d, 900 - d), (d, d)]
    for a, b in zip(pts, pts[1:]):
        mid = ((a[0] + b[0]) / 2 + r.normal(0, 1.2), (a[1] + b[1]) / 2 + r.normal(0, 1.2))
        net(vien, [a, mid, b], w, w * .8)
son = np.array([.70, .16, .12], np.float32)
den = np.array([.42, .08, .07], np.float32)   # chỗ mực đọng đậm hơn
tot = np.clip(np.maximum(ink, vien), 0, 1)
mau = son[None, None] * (1 - m[..., None] * .35) + den[None, None] * (m[..., None] * .35)
img = paper * (1 - tot[..., None] * .92) + mau * tot[..., None] * .92

# ── dấu triện vuông đóng lệch ở chân: hoa văn mê cung hư cấu, mực ăn không đều
tr = np.zeros((90 * S, 90 * S), np.float32)
cv2.rectangle(tr, (4 * S, 4 * S), (86 * S, 86 * S), 1, 5 * S)
for seg in [((20, 20), (70, 20)), ((70, 20), (70, 70)), ((70, 70), (30, 70)), ((30, 70), (30, 32)), ((30, 32), (58, 32)), ((58, 32), (58, 58)), ((58, 58), (42, 58)), ((42, 58), (42, 44))]:
    cv2.line(tr, tuple(v * S for v in seg[0]), tuple(v * S for v in seg[1]), 1, 6 * S)
g = np.random.default_rng(5).random(tr.shape).astype(np.float32); g = cv2.GaussianBlur(g, (0, 0), 2)
tr *= (g > .42).astype(np.float32) * .85 + .1
M = cv2.getRotationMatrix2D((45 * S, 45 * S), 7, 1); tr = cv2.warpAffine(tr, M, tr.shape[::-1])
x0, y0 = (170 - 45) * S, 790 * S
img[y0:y0 + 90 * S, x0:x0 + 90 * S] = img[y0:y0 + 90 * S, x0:x0 + 90 * S] * (1 - tr[..., None] * .8) + np.array([.76, .2, .16]) * tr[..., None] * .8

img = cv2.resize(img, (340, 900), interpolation=cv2.INTER_AREA)
dong_goi(img, mep_rach(900, 340, 73, deckle=1.5), __import__('sys').argv[1] + '/Giay_Bua.png' if len(__import__('sys').argv) > 1 else 'out/Giay_Bua.png')
