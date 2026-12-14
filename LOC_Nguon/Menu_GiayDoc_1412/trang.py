# Bản vẽ duyệt trang đọc giấy tờ LỘC — bố cục giống hệt cách LocTui sẽ vẽ trong Unity
import re, numpy as np, cv2
from PIL import Image, ImageDraw, ImageFont, ImageFilter
F = '/mnt/user-data/uploads/GameKinhDi/Assets/LOC_House/Resources/LOC_Menu/'
FONT = {'noto': F + 'NotoSerif-Regular.ttf', 'noto_i': F + 'NotoSerif-Italic.ttf', 'noto_b': F + 'NotoSerif-SemiBold.ttf',
        'khoi': '/home/claude/Charmonman-Regular.ttf.ttf', 'me': '/home/claude/Charm-Regular.ttf',
        'bo': '/mnt/user-data/uploads/GameKinhDi/LOC_Nguon/Menu/fonts/PatrickHand-Regular.ttf', 'thay': '/home/claude/Sriracha-Regular.ttf', 'ds': '/home/claude/DancingScript.ttf'}
P = 40
SON = '#B0302A'
# kiểu giấy: texture, chiều cao hiện (1080p), font chính, cỡ, mực, lề (trái, trên, phải), kẻ dòng, nghiêng, italic = lời tả?
KIEU = {
 'vo':    dict(tex='Giay_Vo',  h=900, font='khoi', co=31, muc='#2C3E63', le=(86, 74, 50), ke=('#B9C4CF', '#C89A93', 64), lh=44, xoay=-1.2, tach=True),
 'vo_me': dict(tex='Giay_Vo',  h=900, font='me',   co=30, muc='#2B3A5C', le=(86, 74, 50), ke=('#B9C4CF', '#C89A93', 64), lh=44, xoay=.9, tach=True),
 'so_me': dict(tex='Giay_SoMe', h=900, font='me',  co=30, muc='#2B3A5C', le=(84, 70, 54), ke=('#BFC3BE', '#C08A84', 70), lh=42, xoay=0, tach=True),
 'bo':    dict(tex='Giay_SoBo', h=900, font='bo',  co=34, muc='#26304A', le=(92, 80, 64), ke=None, xoay=0, tach=False),
 'sach':  dict(tex='Giay_Sach', h=920, font='noto', co=21, muc='#2A231C', le=(92, 96, 64), ke=None, xoay=0, tach=False, sach=True),
 'dau':   dict(tex='Giay_Dau',  h=740, font='noto', co=23, muc='#F0E2C4', le=(80, 70, 80), ke=None, xoay=1.0, tach=True, son='#E0503C', son_font='thay', son_co=38),
 'do':    dict(tex='Giay_Do',   h=920, font='thay', co=27, muc=SON, le=(70, 70, 60), ke=None, xoay=-.6, tach=True),
 'do2':   dict(tex='Giay_Do',   h=920, font='ds', co=34, muc=SON, le=(70, 70, 60), ke=None, xoay=-.6, tach=True),
}

def tach_khoi(s, sep='\n\n'):
    """chia trang thành đoạn theo dòng trống (hoặc dòng), giữ thẻ mở/đóng đúng trong từng đoạn"""
    out, mo, cur = [], [], ''
    i = 0
    while i < len(s):
        if s.startswith(sep, i):
            j = i + len(sep)
            if sep == '\n\n':
                while j < len(s) and s[j] == '\n': j += 1
            out.append(cur + ''.join(f'</{t.split("=")[0]}>' for t in reversed(mo)))
            cur = ''.join(f'<{t}>' for t in mo); i = j; continue
        m = re.match(r'<(/?)(b|i|u|color|size)(=[^>]*)?>', s[i:])
        if m:
            if m.group(1): mo.pop() if mo else None
            else: mo.append(m.group(2) + (m.group(3) or ''))
            cur += m.group(0); i += len(m.group(0)); continue
        cur += s[i]; i += 1
    out.append(cur)
    return [o for o in out if re.sub(r'<[^>]+>', '', o).strip()] if sep == '\n\n' else out

def bo_vo(s, tag):
    m = re.fullmatch(rf'\s*<{tag}(=[^>]*)?>(.*)</{tag}>\s*', s, re.S)
    return (m.group(2), (m.group(1) or '')[1:]) if m and '<' + tag not in m.group(2) else (None, None)

def loai(kh, k):
    """('ta' | 'son' | 'chinh', nội dung)"""
    if k['tach']:
        t, _ = bo_vo(kh, 'i')
        if t is not None: return 'ta', t
    t, c = bo_vo(kh, 'color')
    if t is not None and c.upper() == SON and 'son' in k: return 'son', t
    return 'chinh', kh

# ── vẽ chữ giàu định dạng đơn giản: b, i, color, size, u
def runs(s, mac):
    st = [dict(mac)]; out = []
    for tok in re.split(r'(<[^>]+>)', s):
        m = re.fullmatch(r'<(/?)(b|i|u|color|size)(?:=([^>]*))?>', tok)
        if m:
            if m.group(1): st.pop() if len(st) > 1 else None
            else:
                d = dict(st[-1]); d[m.group(2)] = m.group(3) or True; st.append(d)
            continue
        if tok: out.append((tok, st[-1]))
    return out

def font_cua(fam, d):
    co = int(d.get('size', d['co']) if d.get('size') else d['co'])
    if fam == 'noto': f = FONT['noto_b'] if d.get('b') else FONT['noto_i'] if d.get('i') else FONT['noto']
    elif fam == 'noto_i': f = FONT['noto_i']
    else: f = FONT[fam]
    return ImageFont.truetype(f, co), (1 if d.get('b') and not fam.startswith('noto') else 0)

def ve_doan(dr, x, y, rong, s, fam, co, muc, lh=None, dem=False):
    """word-wrap theo từ; trả về y sau đoạn. lh = chiều cao dòng cố định (khớp kẻ dòng)"""
    rs = runs(s, dict(co=co, color=muc)); dong = [[]]; wcur = 0
    toks = []
    for t, d in rs:
        for p in re.split(r'(\n| )', t):
            if p: toks.append((p, d))
    fz = ImageFont.truetype(FONT[fam] if fam in FONT else FONT['noto'], co)
    LH = lh or int(fz.getbbox('Ấy')[3] * 1.32 + 6)
    for p, d in toks:
        if p == '\n': dong.append([]); wcur = 0; continue
        f, _ = font_cua(fam, d); wp = dr.textlength(p, font=f)
        if p != ' ' and wcur + wp > rong and dong[-1]: dong.append([]); wcur = 0
        if p == ' ' and not dong[-1]: continue
        dong[-1].append((p, d, wp)); wcur += wp
    for ln in dong:
        xx = x
        for p, d, wp in ln:
            f, sw = font_cua(fam, d); c = d.get('color', muc)
            dy = LH - f.getbbox('a')[3] - 9 if lh else 0
            dr.text((xx, y + dy), p, font=f, fill=c, stroke_width=sw, stroke_fill=c)
            if d.get('u'): dr.line((xx, y + LH - 6, xx + wp, y + LH - 7), fill='#8A3A2E', width=2)
            xx += wp
        y += LH
    return y

def trang(kieu, noi_dung, ten, so=None, tong=None, thu='out'):
    k = KIEU[kieu]
    tex = Image.open(f'{thu}/{k["tex"]}.png')
    s = k['h'] / (tex.height - 2 * P)
    tex = tex.resize((int(tex.width * s), int(tex.height * s)), Image.LANCZOS)
    pp = int(P * s); W, H = tex.width - 2 * pp, tex.height - 2 * pp
    lop = tex.copy(); dr = ImageDraw.Draw(lop)
    x0, y0 = pp + k['le'][0], pp + k['le'][1]; rong = W - k['le'][0] - k['le'][2]
    fz = ImageFont.truetype(FONT[k['font']], k['co'])
    lh = k.get('lh') if k['ke'] else None
    if k['ke']:   # kẻ dòng in sẵn + lề đỏ
        mke, mle, xle = k['ke']; yy = y0 + lh
        while yy < pp + H - 30: dr.line((pp + 6, yy, pp + W - 6, yy), fill=mke, width=1); yy += lh
        if mle: dr.line((pp + xle, pp, pp + xle, pp + H), fill=mle, width=2)
    if k.get('sach'):
        fh = ImageFont.truetype(FONT['noto'], 14)
        dr.text((pp + W / 2, pp + 46), 'G I A   L Ễ   P H Ổ   T H Ô N G', font=fh, fill='#6A5E50', anchor='mm')
        dr.line((pp + k['le'][0], pp + 62, pp + W - k['le'][2], pp + 62), fill='#9A8E7C', width=1)
        if so: dr.text((pp + W / 2, pp + H - 44), f'— {so + 40} —', font=fh, fill='#6A5E50', anchor='mm')
    y = y0; ta_tren, ta_duoi = [], []
    khoi = tach_khoi(noi_dung)
    # đoạn tả (nghiêng, toàn đoạn) ở đầu/cuối trang → chú thích ngoài tờ giấy; ở giữa → trên giấy, nét in nghiêng mờ
    while khoi and k['tach'] and loai(khoi[0], k)[0] == 'ta': ta_tren.append(loai(khoi.pop(0), k)[1])
    while khoi and k['tach'] and loai(khoi[-1], k)[0] == 'ta': ta_duoi.insert(0, loai(khoi.pop(), k)[1])
    for kh0 in khoi:
      for kh in tach_khoi(kh0, '\n'):
        if not re.sub(r'<[^>]+>', '', kh).strip(): y += lh or int(k['co'] * 1.2); continue
        l, t = loai(kh, k)
        if 'son' in k: t = t.replace(SON, k['son'])
        if '<u>' in kh:   # mẹ gạch chì: vạch đỏ ở lề
            y1 = ve_doan(dr, x0, y, rong, t, k['font'], k['co'], k['muc'], lh)
            dr.line((x0 - 26, y + 6, x0 - 24, y1 - 8), fill='#9A3A30', width=3); y = y1
        elif l == 'ta':
            y = ve_doan(dr, x0, y, rong, t, 'noto_i', max(18, k['co'] - 8), '#6E6456' if kieu != 'dau' else '#D9C7A4', lh)
        elif l == 'son':
            y = ve_doan(dr, x0, y, rong, t, k['son_font'], k['son_co'], k['son'], lh)
        else:
            y = ve_doan(dr, x0, y, rong, t, k['font'], k['co'], k['muc'], lh)
      y += lh or int(k['co'] * .7)
    lop = lop.rotate(k['xoay'], resample=Image.BICUBIC, expand=True)
    return lop, ta_tren, ta_duoi

def man(kieu, noi_dung, ten, so=None, tong=None, nen='/mnt/user-data/uploads/GameKinhDi/LOC_KiemTra/15_PhongKhach_TuHanhLang.png', thu='out'):
    bg = Image.open(nen).convert('RGB').resize((1920, 1080), Image.LANCZOS).filter(ImageFilter.GaussianBlur(6))
    a = np.asarray(bg).astype(np.float32) * .28
    yy, xx = np.mgrid[0:1080, 0:1920]; v = 1 - .6 * np.clip(((xx - 960) / 1100) ** 2 + ((yy - 540) / 700) ** 2, 0, 1)
    bg = Image.fromarray((a * v[..., None]).astype(np.uint8)).convert('RGBA')
    lop, tt, td = trang(kieu, noi_dung, ten, so, tong, thu)
    cx, cy = 960, 520
    bg.alpha_composite(lop, (int(cx - lop.width / 2), int(cy - lop.height / 2)))
    dr = ImageDraw.Draw(bg)
    ftt = ImageFont.truetype(FONT['noto_b'], 17); fti = ImageFont.truetype(FONT['noto_i'], 22); fn = ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf', 17)
    top = cy - KIEU[kieu]['h'] / 2
    dr.text((960, top - 34), ten.upper(), font=ftt, fill='#A89F90', anchor='mm', spacing=4)
    yb = cy + KIEU[kieu]['h'] / 2 + 34
    for t in tt + td:
        dr.text((960, yb), t, font=fti, fill='#C9C1B2', anchor='mm'); yb += 32
    if tong and tong > 1:
        dr.text((960, 1040), f'‹   {so} / {tong}   ›', font=fn, fill='#B8AFA0', anchor='mm')
    dr.text((1880, 1040), '[←→] lật trang    [Esc] đóng', font=fn, fill='#7A7468', anchor='rm')
    return bg.convert('RGB')

def man_khac(loai_, ten, ghi, thu='out', nen='/mnt/user-data/uploads/GameKinhDi/LOC_KiemTra/15_PhongKhach_TuHanhLang.png'):
    """lá bùa (không có trang) và thẻ đồ vật thường"""
    bg = Image.open(nen).convert('RGB').resize((1920, 1080), Image.LANCZOS).filter(ImageFilter.GaussianBlur(6))
    a = np.asarray(bg).astype(np.float32) * .28
    yy, xx = np.mgrid[0:1080, 0:1920]; v = 1 - .6 * np.clip(((xx - 960) / 1100) ** 2 + ((yy - 540) / 700) ** 2, 0, 1)
    bg = Image.fromarray((a * v[..., None]).astype(np.uint8)).convert('RGBA'); dr = ImageDraw.Draw(bg)
    fb = ImageFont.truetype(FONT['noto_b'], 34); fi = ImageFont.truetype(FONT['noto_i'], 24); fn = ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf', 17)
    if loai_ == 'bua':
        t = Image.open(f'{thu}/Giay_Bua.png'); s = 760 / (t.height - 2 * P); t = t.resize((int(t.width * s), int(t.height * s)), Image.LANCZOS).rotate(-2, resample=Image.BICUBIC, expand=True)
        bg.alpha_composite(t, (700 - t.width // 2, 530 - t.height // 2))
        x = 900; dr.text((x, 440), ten.capitalize(), font=fb, fill='#E6DCC8'); dr.line((x, 494, x + 60, 494), fill=SON, width=3)
        ve_doan(dr, x, 520, 560, ghi, 'noto_i', 24, '#B8AE9C')
    else:
        x0, y0, w, h = 960 - 330, 400, 660, 250
        dr.rectangle((x0, y0, x0 + w, y0 + h), fill=(20, 18, 16, 235), outline='#5E574C', width=1)
        dr.rectangle((x0, y0, x0 + 6, y0 + h), fill=SON)
        dr.text((x0 + 44, y0 + 40), ten.capitalize(), font=fb, fill='#E6DCC8')
        ve_doan(dr, x0 + 44, y0 + 104, w - 88, ghi, 'noto_i', 24, '#B8AE9C')
    dr.text((1880, 1040), '[Esc] đóng', font=fn, fill='#7A7468', anchor='rm')
    return bg.convert('RGB')
