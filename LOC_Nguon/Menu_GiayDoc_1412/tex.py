# Sinh texture giấy cho trang đọc LỘC (dùng chung cho bản vẽ duyệt và xuất vào Unity)
import numpy as np, cv2
P = 40  # lề bóng đổ quanh tờ giấy (px), Unity vẽ rect to hơn đúng P

def noise(h, w, scale, seed):
    r = np.random.default_rng(seed)
    n = r.random((max(2, h // scale), max(2, w // scale))).astype(np.float32)
    return cv2.resize(n, (w, h), interpolation=cv2.INTER_CUBIC)

def fbm(h, w, seed, octaves=((64, .5), (16, .3), (4, .2))):
    return sum(noise(h, w, s, seed + i) * a for i, (s, a) in enumerate(octaves))

def mep_rach(h, w, seed, tren=0, trai=0, phai=0, duoi=0, deckle=0):
    """mặt nạ alpha: mép rách/xơ theo cạnh (biên độ px)."""
    r = np.random.default_rng(seed); m = np.ones((h, w), np.float32)
    def bien(n, amp):
        if amp <= 0: return np.zeros(n)
        b = cv2.resize(r.random((1, max(2, n // 9))).astype(np.float32), (n, 1), interpolation=cv2.INTER_LINEAR)[0]
        b2 = cv2.resize(r.random((1, max(2, n // 60))).astype(np.float32), (n, 1), interpolation=cv2.INTER_CUBIC)[0]
        return (b * .45 + b2 * .55) * amp
    yy, xx = np.mgrid[0:h, 0:w]
    for amp, d in ((tren + deckle, yy - bien(w, tren + deckle)[None, :]),
                   (duoi + deckle, (h - 1 - yy) - bien(w, duoi + deckle)[None, :]),
                   (trai + deckle, xx - bien(h, trai + deckle)[:, None]),
                   (phai + deckle, (w - 1 - xx) - bien(h, phai + deckle)[:, None])):
        m = np.minimum(m, np.clip(d + .5, 0, 1))
    return m

def nep_gap(h, w, img, doc=True, ngang=True, k=.06):
    """nếp gấp tư: dải sáng-tối mảnh."""
    if doc:
        x = w // 2; img[:, x - 2:x] *= 1 - k; img[:, x:x + 3] *= 1 + k * .5
    if ngang:
        y = h // 2; img[y - 2:y, :] *= 1 - k; img[y:y + 3, :] *= 1 + k * .5
    return img

def vet_o(h, w, img, seed, n, mau, size=(60, 220), a=(.08, .22)):
    r = np.random.default_rng(seed)
    for _ in range(n):
        cx, cy = r.integers(0, w), r.integers(0, h); rad = r.integers(*size)
        m = np.zeros((h, w), np.float32)
        cv2.ellipse(m, (int(cx), int(cy)), (int(rad), int(rad * r.uniform(.5, 1))), float(r.uniform(0, 180)), 0, 360, 1, -1)
        m = cv2.GaussianBlur(m, (0, 0), rad * .35) * r.uniform(*a)
        ring = cv2.GaussianBlur(m, (0, 0), 3) - cv2.GaussianBlur(m, (0, 0), 12)   # viền loang đậm hơn
        m = np.clip(m + np.clip(ring, 0, 1) * 2.5, 0, .5)
        img = img * (1 - m[..., None]) + np.array(mau, np.float32)[None, None] / 255 * m[..., None]
    return img

def toi_mep(h, w, img, rong, k):
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    d = np.minimum(np.minimum(xx, w - 1 - xx), np.minimum(yy, h - 1 - yy))
    f = 1 - k * np.clip(1 - d / rong, 0, 1) ** 2
    return img * f[..., None]

def gay_sach(h, w, img, ben='trai', rong=90, k=.35):
    xx = np.arange(w, dtype=np.float32)
    d = xx if ben == 'trai' else w - 1 - xx
    f = 1 - k * np.clip(1 - d / rong, 0, 1) ** 1.6
    return img * f[None, :, None]

def dong_goi(img, alpha, ten, bong=.55, lech=(6, 10)):
    h, w = alpha.shape; H, W = h + 2 * P, w + 2 * P
    out = np.zeros((H, W, 4), np.float32)
    sh = np.zeros((H, W), np.float32); sh[P + lech[1]:P + lech[1] + h, P + lech[0]:P + lech[0] + w] = alpha
    sh = cv2.GaussianBlur(sh, (0, 0), 14) * bong
    out[..., 3] = sh
    a = np.zeros((H, W), np.float32); a[P:P + h, P:P + w] = alpha
    rgb = np.zeros((H, W, 3), np.float32); rgb[P:P + h, P:P + w] = np.clip(img, 0, 1)
    out[..., :3] = rgb * a[..., None]
    out[..., 3] = a + sh * (1 - a)
    # tách màu khỏi alpha (straight alpha)
    out[..., :3] = np.where(out[..., 3:] > 1e-4, out[..., :3] / np.maximum(out[..., 3:], 1e-4), 0)
    o8 = (np.clip(out, 0, 1) * 255).astype(np.uint8)
    cv2.imwrite(ten, cv2.cvtColor(o8, cv2.COLOR_RGBA2BGRA))
    return o8

def nen(h, w, mau, seed, hat=.06, soi=0):
    base = np.array(mau, np.float32)[None, None] / 255
    n = fbm(h, w, seed) - .5
    img = base * (1 + n[..., None] * hat * 2)
    g = np.random.default_rng(seed + 9).normal(0, .012, (h, w)).astype(np.float32)   # hạt mịn
    img = img * (1 + g[..., None])
    if soi:   # xơ giấy dó
        r = np.random.default_rng(seed + 5); m = np.zeros((h, w), np.float32)
        for _ in range(soi):
            x, y = r.integers(0, w), r.integers(0, h); L = r.integers(20, 90); a = r.uniform(0, np.pi)
            cv2.line(m, (int(x), int(y)), (int(x + L * np.cos(a)), int(y + L * np.sin(a))), float(r.uniform(.3, 1)), 1, cv2.LINE_AA)
        m = cv2.GaussianBlur(m, (0, 0), .6)
        img = img * (1 - m[..., None] * .10)
    return img

def lam_tat_ca(thu):
    import os; os.makedirs(thu, exist_ok=True)
    # 1. giấy vở học trò (Khôi chép lời thầy / lời nhắn mẹ): xé từ vở, mép trái rách, gấp tư
    h, w = 1000, 760
    i = nen(h, w, (239, 234, 217), 11); i = nep_gap(h, w, i); i = toi_mep(h, w, i, 30, .06)
    dong_goi(i, mep_rach(h, w, 12, trai=10, deckle=1.2), f'{thu}/Giay_Vo.png')
    # 2. sổ thu chi của mẹ: trang sổ hơi vàng, gáy trái
    h, w = 1000, 780
    i = nen(h, w, (232, 222, 196), 21, hat=.07); i = vet_o(h, w, i, 22, 2, (200, 175, 120), (80, 200), (.05, .1)); i = gay_sach(h, w, i, rong=80, k=.28); i = toi_mep(h, w, i, 40, .12)
    dong_goi(i, mep_rach(h, w, 23, deckle=1), f'{thu}/Giay_SoMe.png')
    # 3. sổ của bố: giấy cũ 13 năm, ố vàng, đốm nâu, gáy trái
    h, w = 1000, 780
    i = nen(h, w, (222, 205, 163), 31, hat=.10); i = vet_o(h, w, i, 32, 5, (170, 130, 70), (40, 220), (.08, .2)); i = gay_sach(h, w, i, rong=100, k=.4); i = toi_mep(h, w, i, 70, .25)
    r = np.random.default_rng(33)
    for _ in range(40):   # đốm mốc (foxing)
        cv2.circle(i, (int(r.integers(0, w)), int(r.integers(0, h))), int(r.integers(1, 4)), (0.62, .5, .33), -1, cv2.LINE_AA)
    dong_goi(i, mep_rach(h, w, 34, phai=2, duoi=2, tren=2, deckle=1), f'{thu}/Giay_SoBo.png')
    # 4. sách in Gia lễ 1998: giấy in rẻ, gáy trái, mép phải phẳng
    h, w = 1000, 720
    i = nen(h, w, (229, 219, 192), 41, hat=.06); i = vet_o(h, w, i, 42, 2, (190, 165, 115), (120, 260), (.04, .08)); i = gay_sach(h, w, i, rong=110, k=.42); i = toi_mep(h, w, i, 35, .15)
    dong_goi(i, mep_rach(h, w, 43, deckle=.6), f'{thu}/Giay_Sach.png')
    # 5. giấy dầu nâu gói hàng: nhàu, nếp gãy, mép xơ, vệt dầu
    h, w = 860, 920
    i = nen(h, w, (138, 104, 66), 51, hat=.12)
    r = np.random.default_rng(52); m = np.zeros((h, w), np.float32)
    for _ in range(26):   # nếp nhàu
        x0, y0 = r.integers(0, w), r.integers(0, h); a = r.uniform(0, np.pi); L = r.integers(150, 600)
        cv2.line(m, (int(x0), int(y0)), (int(x0 + L * np.cos(a)), int(y0 + L * np.sin(a))), float(r.uniform(.4, 1)), 2, cv2.LINE_AA)
    sang = cv2.GaussianBlur(m, (0, 0), 1.2); toi = cv2.GaussianBlur(np.roll(m, 3, axis=1), (0, 0), 4)
    i = i * (1 + (sang * .25 - toi * .18)[..., None])
    i = nep_gap(h, w, i, k=.12)
    i = vet_o(h, w, i, 53, 3, (100, 70, 40), (100, 260), (.10, .2)); i = toi_mep(h, w, i, 60, .3)
    dong_goi(i, mep_rach(h, w, 54, tren=6, duoi=8, trai=6, phai=7, deckle=1.5), f'{thu}/Giay_Dau.png')
    # 6. giấy dó (văn khấn, tờ dặn của thầy): mỏng, xơ, mép deckle
    h, w = 1000, 700
    i = nen(h, w, (233, 221, 186), 61, hat=.09, soi=900); i = toi_mep(h, w, i, 30, .08)
    dong_goi(i, mep_rach(h, w, 62, tren=4, duoi=4, trai=4, phai=4, deckle=2), f'{thu}/Giay_Do.png', bong=.45)
    # 7. lá bùa giấy vàng, viền son
    h, w = 900, 340
    i = nen(h, w, (214, 172, 58), 71, hat=.10, soi=300)
    cv2.rectangle(i, (18, 18), (w - 19, h - 19), (0.69, .19, .16), 5, cv2.LINE_AA); cv2.rectangle(i, (30, 30), (w - 31, h - 31), (0.69, .19, .16), 2, cv2.LINE_AA)
    r = np.random.default_rng(72)   # nét bùa vẽ bằng bút lông — hoa văn xoắn hư cấu, không phải chữ thật
    for k in range(7):
        cy = 120 + k * 100; pts = []
        for t in np.linspace(0, 1, 40):
            pts.append((w / 2 + np.sin(t * 9 + k) * 70 * (1 - t * .5) + r.normal(0, 2), cy - 40 + t * 80 + np.cos(t * 7 + k * 2) * 12))
        cv2.polylines(i, [np.int32(pts)], False, (0.66, .17, .14), int(r.integers(5, 9)), cv2.LINE_AA)
    i = toi_mep(h, w, i, 30, .1)
    dong_goi(i, mep_rach(h, w, 73, deckle=1.5), f'{thu}/Giay_Bua.png')

if __name__ == '__main__':
    import sys; lam_tat_ca(sys.argv[1] if len(sys.argv) > 1 else 'out')
