# Bản vẽ duyệt menu chính LỘC — 2 hướng: A "Nén nhang", B "Khoanh mực son"
import numpy as np, cv2, math
from PIL import Image, ImageDraw, ImageFont, ImageFilter
from trang import FONT, SON
U = '/mnt/user-data/uploads/GameKinhDi/'
bg0 = cv2.imread(U + 'LOC_KiemTra/GamePlay/05_dau_dem1_ngoai_cong.png')
for (x, y, w, h) in [(1210, 835, 150, 45), (1268, 708, 26, 26), (1160, 1230, 240, 80), (1540, 1305, 1000, 110)]:
    m = np.zeros(bg0.shape[:2], np.uint8); m[y:y + h, x:x + w] = 255; bg0 = cv2.inpaint(bg0, m, 7, cv2.INPAINT_TELEA)
bg0 = cv2.resize(bg0[0:1200, 213:213 + 2133], (1920, 1080), interpolation=cv2.INTER_AREA)
TIEU = Image.open(U + 'Assets/LOC_House/Resources/LOC_Menu/TieuDe_Loc.png').convert('RGBA')
MUC = ['Tiếp tục', 'Bắt đầu', 'Chọn đêm', 'Ending', 'Cài đặt', 'Thoát']

def nen(toi=.42, do=0.0):
    b = bg0.astype(np.float32) * toi
    yy, xx = np.mgrid[0:1080, 0:1920]
    v = 1 - .85 * np.clip(((xx - 960) / 1150) ** 2 + ((yy - 560) / 720) ** 2, 0, 1) ** 1.3
    b *= v[..., None]
    g = np.random.default_rng(3).normal(0, 6, b.shape[:2])   # hạt phim
    b += g[..., None]
    return Image.fromarray(cv2.cvtColor(np.clip(b, 0, 255).astype(np.uint8), cv2.COLOR_BGR2RGB)).convert('RGBA')

def glow(im, x, y, r, mau, a):
    L = Image.new('RGBA', im.size, (0, 0, 0, 0)); d = ImageDraw.Draw(L)
    d.ellipse((x - r, y - r * .55, x + r, y + r * .55), fill=mau + (int(255 * a),))
    im.alpha_composite(L.filter(ImageFilter.GaussianBlur(r * .45)))

def khoi(im, x, y, cao, seed, a=.5):
    L = np.zeros((1080, 1920), np.float32); r = np.random.default_rng(seed)
    for k in range(3):
        pts = []; ph = r.uniform(0, 6)
        for t in np.linspace(0, 1, 60):
            pts.append((x + math.sin(t * 7 + ph + k) * 22 * t ** 1.2 + k * 3, y - t * cao))
        cv2.polylines(L, [np.int32(pts)], False, 1.0 - k * .25, 2 + k, cv2.LINE_AA)
    L = cv2.GaussianBlur(L, (0, 0), 3.5) * a
    yy = np.arange(1080)[:, None]; L *= np.clip(1 - (y - yy) / cao, 0, 1) ** .7
    A = Image.fromarray((np.clip(L, 0, 1) * 255).astype(np.uint8))
    lop = Image.new('RGBA', im.size, (205, 200, 190, 0)); lop.putalpha(A); im.alpha_composite(lop)

def chu(d, xy, s, f, fill, anchor='la', bong=True):
    if bong: d.text((xy[0] + 2, xy[1] + 2), s, font=f, fill=(0, 0, 0, 200), anchor=anchor)
    d.text(xy, s, font=f, fill=fill, anchor=anchor)

def huong_A(sel=0, chay=1.0, ten='menu_A.png'):
    im = nen(.40)
    t = TIEU.resize((int(TIEU.width * 330 / TIEU.height), 330), Image.LANCZOS); im.alpha_composite(t, (960 - t.width // 2 - 20, 70))
    d = ImageDraw.Draw(im)
    fT = ImageFont.truetype(FONT['noto'], 34); fB = ImageFont.truetype(FONT['noto_b'], 36); fI = ImageFont.truetype(FONT['noto_i'], 19)
    y0 = 500
    for i, m in enumerate(MUC):
        y = y0 + i * 72 + (16 if i > 0 and sel == 0 else 0); on = i == sel; kh = m == 'Ending'
        if on:
            w = d.textlength(m, font=fB)
            glow(im, 960, y + 4, w * .75, (190, 90, 40), .22 * chay)
            # nén nhang cắm bên trái chữ: chân đỏ, que tre, đầu đỏ hồng
            xn = 960 - w / 2 - 46
            d.line((xn, y + 26, xn, y - 18), fill=(150, 40, 32), width=4); d.line((xn, y + 26, xn, y + 38), fill=(190, 160, 110), width=3)
            glow(im, xn, y - 20, 40, (255, 110, 30), 1.0 * chay); glow(im, xn, y - 20, 14, (255, 200, 120), 1.0 * chay); d = ImageDraw.Draw(im)
            d.ellipse((xn - 3, y - 24, xn + 3, y - 16), fill=(255, 190, 110))
            if chay > .3: khoi(im, xn, y - 24, 230 * chay, i, .85); d = ImageDraw.Draw(im)
            chu(d, (960, y), m, fB, (240, 228, 206), 'mm')
            if i == 0: d.text((960, y + 36), 'Đêm 2 · 7/8/2002', font=fI, fill=(170, 150, 124), anchor='mm')
        else:
            chu(d, (960, y), m, fT, (88, 82, 74) if kh else (150, 142, 128), 'mm', False)
    fq = ImageFont.truetype(FONT['noto_i'], 22)
    d.text((960, 960), 'Nhà tôi nuôi nó mười ba năm.  Người mang nó tới thì chưa bao giờ đi.', font=fq, fill=(120, 112, 100), anchor='mm')
    d.text((960, 1030), '↑↓ / chuột  chọn      Enter  vào', font=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf', 16), fill=(90, 86, 78), anchor='mm')
    im.convert('RGB').save(ten); return im

def khoanh(im, cx, cy, w, h, p=1.0, seed=1):
    """vòng mực son khoanh quanh chữ, vẽ dần theo p (0..1), đầu nét đè quá điểm đầu"""
    L = np.zeros((1080 // 2 * 2, 1920), np.float32); r = np.random.default_rng(seed)
    n = 90; tmax = 2 * math.pi * 1.12 * p; pts = []
    for k in range(n):
        t = -0.6 + tmax * k / (n - 1)
        rr = 1 + .04 * math.sin(t * 3 + 1) + .02 * t
        pts.append((cx + math.cos(t) * w / 2 * rr, cy + math.sin(t) * h / 2 * rr * (1 + .05 * math.cos(t))))
    for k in range(len(pts) - 1):
        dd = .6 + .8 * math.sin(math.pi * k / (len(pts) - 1)) ** .5
        cv2.line(L, np.int32(pts[k]), np.int32(pts[k + 1]), 1.0, max(1, int(5 * dd)), cv2.LINE_AA)
    L = cv2.GaussianBlur(L, (0, 0), .8)
    A = Image.fromarray((np.clip(L * .9, 0, 1) * 255).astype(np.uint8))
    lop = Image.new('RGBA', im.size, (176, 48, 42, 0)); lop.putalpha(A); im.alpha_composite(lop)

def huong_B(sel=0, p=1.0, ten='menu_B.png'):
    im = nen(.46)
    # tờ giấy dó dán lệch bên trái, hai mẩu băng dính
    g = Image.open('out/Giay_Do.png'); s = 760 / (g.height - 80); g = g.resize((int(g.width * s), int(g.height * s)), Image.LANCZOS)
    g = g.crop((0, 0, g.width, int(g.height * .86))); ga = np.asarray(g).astype(np.float32); ga[..., :3] *= .68; g = Image.fromarray(ga.astype(np.uint8)).rotate(-1.2, resample=Image.BICUBIC, expand=True)
    im.alpha_composite(g, (90, 150))
    d = ImageDraw.Draw(im)
    for (x, y, a) in [(200, 168, -8), (520, 158, 6)]:
        bd = Image.new('RGBA', (110, 34), (205, 196, 170, 150)).rotate(a, expand=True, resample=Image.BICUBIC); im.alpha_composite(bd, (x, y))
    d = ImageDraw.Draw(im)
    fT = ImageFont.truetype(FONT['noto'], 36); fI = ImageFont.truetype(FONT['noto_i'], 18)
    x0, y0 = 196, 300
    for i, m in enumerate(MUC):
        y = y0 + i * 74 - i * 2.6; on = i == sel; kh = m == 'Ending'
        col = (30, 22, 18) if on else (96, 84, 70) if kh else (62, 52, 42)
        d.text((x0, y), m, font=fT, fill=col)
        w = d.textlength(m, font=fT)
        if i == 0: d.text((x0 + w + 46, y + 14), 'Đêm 2 · 7/8', font=fI, fill=(120, 104, 88))
        if kh: d.text((x0 + w + 18, y + 14), 'chưa mở', font=fI, fill=(130, 116, 98))
        if on: khoanh(im, x0 + w / 2 - 2, y + 24, w + 56, 66, p, seed=i); d = ImageDraw.Draw(im)
    t = TIEU.resize((int(TIEU.width * 420 / TIEU.height), 420), Image.LANCZOS); im.alpha_composite(t, (1290, 120))
    fq = ImageFont.truetype(FONT['noto_i'], 24)
    d.text((1800, 900), 'Nhà tôi nuôi nó mười ba năm.', font=fq, fill=(150, 140, 126), anchor='ra')
    d.text((1800, 936), 'Người mang nó tới thì chưa bao giờ đi.', font=fq, fill=(150, 140, 126), anchor='ra')
    d.text((196, 1030), '↑↓ / chuột  chọn      Enter  vào', font=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf', 16), fill=(90, 86, 78))
    im.convert('RGB').save(ten); return im

A = huong_A(); B = huong_B()
# dải khung hình hiệu ứng khi rê chuột
fr = Image.new('RGB', (1920, 560), (14, 13, 12)); dd = ImageDraw.Draw(fr); f = ImageFont.truetype(FONT['noto_b'], 22); fs = ImageFont.truetype(FONT['noto_i'], 18)
dd.text((30, 14), 'A · Nén nhang — rê vào mục: đầu nhang đỏ dần, khói bốc lên, chữ ấm lên', font=f, fill=(220, 210, 190))
dd.text((30, 290), 'B · Khoanh mực son — rê vào mục: nét son khoanh dần quanh chữ (như mẹ khoanh ngày trên lịch)', font=f, fill=(220, 210, 190))
for j, p in enumerate([0.15, .5, 1.0]):
    a = huong_A(1, p, '/tmp/a.png').crop((560, 440, 1360, 720)).resize((600, 210)); fr.paste(a.convert('RGB'), (30 + j * 630, 52))
    b = huong_B(1, p, '/tmp/b.png').crop((120, 300, 920, 580)).resize((600, 210)); fr.paste(b.convert('RGB'), (30 + j * 630, 328))
    dd.text((40 + j * 630, 264), ['0,05 s', '0,15 s', '0,3 s'][j], font=fs, fill=(150, 140, 126))
    dd.text((40 + j * 630, 540 - 2), '', font=fs)
fr.save('menu_hieu_ung.png')
