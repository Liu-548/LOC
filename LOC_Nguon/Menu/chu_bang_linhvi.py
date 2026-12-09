# [09/12] Vẽ lại chữ băng vòng hoa + chữ linh vị cho NẰM GỌN TRONG KHUNG (bản cũ: chữ băng chạy sát hai mép ảnh → mất chữ ở
#  chỗ băng gấp / hai đầu; chữ "LINH" tràn ra ngoài đường viền trong của tờ linh vị). Cùng phông Noto Serif với giao diện.
# Chạy từ gốc repo: python3 LOC_Nguon/Menu/chu_bang_linhvi.py
from PIL import Image, ImageDraw, ImageFont
import numpy as np
F = 'Assets/LOC_House/Resources/LOC_Menu/'
def font_vua(path, chu, rong_max, cao_max, co0=400):
    co = co0
    while co > 8:
        f = ImageFont.truetype(path, co); x0, y0, x1, y1 = f.getbbox(chu)
        if x1 - x0 <= rong_max and y1 - y0 <= cao_max: return f
        co -= 2
    return ImageFont.truetype(path, 8)
def ve_giua(d, cx, cy, chu, f, mau):
    x0, y0, x1, y1 = f.getbbox(chu); d.text((cx - (x0 + x1) / 2, cy - (y0 + y1) / 2), chu, font=f, fill=mau)

# ── băng vòng hoa 1024 × 256 (gấp đôi bản cũ, cùng dải màu): chữ chiếm tối đa 72 % chiều dài, chừa hai đầu cho chỗ gấp
W, H, k = 1024, 256, 2
im = Image.new('RGB', (W, H), (184, 72, 50)); d = ImageDraw.Draw(im)
for (y0, y1, c) in ((0, 10, (140, 44, 32)), (118, 128, (140, 44, 32)), (11, 17, (200, 152, 40)), (111, 117, (200, 152, 40))):
    d.rectangle([0, y0 * k, W, y1 * k - 1], fill=c)
chu = 'THÀNH KÍNH PHÂN ƯU'
f = font_vua(F + 'NotoSerif-SemiBold.ttf', chu, int(W * 0.72), int(H * 0.30))
ve_giua(d, W / 2, H / 2, chu, f, (240, 232, 214))
im.save('Assets/LOC_House/Resources/LOC_V33/T_BangChuVongHoa.png')

# ── linh vị 256 × 512: giữ nguyên giấy + hai đường viền của ảnh cũ, xoá chữ cũ, viết lại trong viền trong (x 26–229, y 26–485)
goc = Image.open('LOC_Nguon/NangCap/anh_linhvi.png').convert('RGB')
a = np.asarray(goc).copy(); giay = np.array([236, 231, 214])
X0, X1, Y0, Y1 = 30, 226, 30, 482
r = np.random.default_rng(9)
a[Y0:Y1, X0:X1] = np.clip(giay + r.normal(0, 1.4, (Y1 - Y0, X1 - X0, 1)), 0, 255).astype(np.uint8)
# chữ cũ tràn đè lên hai đường viền hai bên → chép lại viền từ một hàng sạch (giữa tờ) cho mọi hàng trong khoảng chữ
sach = a[256].copy()
a[Y0:Y1, :X0] = sach[None, :X0]; a[Y0:Y1, X1:] = sach[None, X1:]
im = Image.fromarray(a); d = ImageDraw.Draw(im)
rong = (X1 - X0) * 0.80
f1 = font_vua(F + 'NotoSerif-Regular.ttf', 'Hương hồn', rong * 0.70, 40)
ve_giua(d, 128, 82, 'Hương hồn', f1, (70, 60, 52))
fL = font_vua(F + 'NotoSerif-SemiBold.ttf', 'LINH', rong, 140)
ve_giua(d, 128, 215, 'LINH', fL, (24, 21, 19))
ve_giua(d, 128, 375, 'VỊ', fL, (24, 21, 19))
im.save('/tmp/linhvi_moi.png'); im.save('LOC_Nguon/NangCap/anh_linhvi.png')
print('xong', f.size, f1.size, fL.size)
