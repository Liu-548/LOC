# [22/10] Model đồ cho 3 mini game sắp xếp LỘC (bpy). Blender: Z lên, mét. Mặt "người đọc" = −Y (chữ trên mặt trên đọc từ phía −Y).
# Gốc: đồ đặt = tâm đáy · đồ phơi (MG_*Phoi) = điểm treo trên dây.
# Mọi model dùng 1 vật liệu "MG_Atlas" (T_MG_Atlas.png, atlas.py) — UV trỏ vào ô màu hoặc vùng texture.
# Chạy: python3 build_mg.py <thư mục ra>  → MG_*.fbx + XemTruoc_MG.png
import bpy, bmesh, math, random, os, sys, json
from mathutils import Vector, Matrix
OUT = sys.argv[1] if len(sys.argv) > 1 else "out"
HERE = os.path.dirname(os.path.abspath(__file__))
AT = json.load(open(os.path.join(HERE, "atlas.json"))); VUNG, PALXY = AT["VUNG"], AT["PALXY"]
random.seed(7)
bpy.ops.wm.read_factory_settings(use_empty=True)
MAT = bpy.data.materials.new("MG_Atlas")

def uv_pal(k):
    x, y = PALXY[k]; return ((x + 8) / 512, 1 - (y + 8) / 512)
def uv_tex(k, a, b):   # a: 0 trái → 1 phải · b: 0 dưới → 1 trên của vùng ảnh
    x0, y0, x1, y1 = VUNG[k]; a = min(max(a, 0), 1); b = min(max(b, 0), 1)
    return ((x0 + 0.5 + a * (x1 - x0 - 1)) / 512, 1 - (y0 + 0.5 + (1 - b) * (y1 - y0 - 1)) / 512)

class M:   # một model = một bmesh, gom nhiều phần; mỗi mặt có luật màu
    def __init__(s): s.bm = bmesh.new(); s.uv = s.bm.loops.layers.uv.new("UVMap")
    def to(s, faces, rule, bounds=None):
        """rule(face) → ('pal', key) | ('tex', key, 'xy'|'xz')  — chiếu phẳng theo bounds (mặc định: bao các mặt này)"""
        faces = [f for f in faces if f.is_valid]
        vs = [v.co for f in faces for v in f.verts]
        if not vs: return
        bx = bounds or (min(v.x for v in vs), max(v.x for v in vs), min(v.y for v in vs), max(v.y for v in vs), min(v.z for v in vs), max(v.z for v in vs))
        for f in faces:
            r = rule(f)
            for l in f.loops:
                if r[0] == 'pal': l[s.uv].uv = uv_pal(r[1]); continue
                c = l.vert.co; ax = r[2]
                a = (c.x - bx[0]) / max(bx[1] - bx[0], 1e-6)
                b = ((c.y - bx[2]) / max(bx[3] - bx[2], 1e-6)) if ax == 'xy' else ((c.z - bx[4]) / max(bx[5] - bx[4], 1e-6))
                l[s.uv].uv = uv_tex(r[1], a, b)
    def new_faces(s, before): return [f for f in s.bm.faces if f.index == -2 or f not in before]

    def box(s, size, at=(0, 0, 0), rot=0.0, rule=lambda f: ('pal', 'trang'), bevel=0.0, tilt=0.0, bounds=None):
        old = set(s.bm.faces)
        r = bmesh.ops.create_cube(s.bm, size=1.0)["verts"]
        bmesh.ops.scale(s.bm, vec=size, verts=r)
        if bevel: bmesh.ops.bevel(s.bm, geom=list({e for v in r for e in v.link_edges}), offset=bevel, segments=1, affect='EDGES')
        nv = [v for f in s.bm.faces if f not in old for v in f.verts]; nv = list(set(nv))
        bmesh.ops.translate(s.bm, vec=(0, 0, size[2] / 2), verts=nv)   # đáy ở z = 0
        if tilt: bmesh.ops.rotate(s.bm, cent=(0, 0, 0), matrix=Matrix.Rotation(tilt, 3, 'X'), verts=nv)
        bmesh.ops.rotate(s.bm, cent=(0, 0, 0), matrix=Matrix.Rotation(rot, 3, 'Z'), verts=nv)
        bmesh.ops.translate(s.bm, vec=at, verts=nv)
        nf = [f for f in s.bm.faces if f not in old]; s.bm.normal_update()
        if bounds == 'local':   # chiếu texture theo khung của chính hộp (trước khi xoay) — dùng cho giấy, bìa xoay lệch
            s._map_local(nf, size, at, rot, tilt, rule)
        else: s.to(nf, rule, bounds)
        return nf
    def _map_local(s, nf, size, at, rot, tilt, rule):
        inv = Matrix.Rotation(-rot, 3, 'Z'); invt = Matrix.Rotation(-tilt, 3, 'X')
        for f in nf:
            r = rule(f)
            for l in f.loops:
                if r[0] == 'pal': l[s.uv].uv = uv_pal(r[1]); continue
                c = invt @ (inv @ (l.vert.co - Vector(at)))
                l[s.uv].uv = uv_tex(r[1], c.x / size[0] + 0.5, c.y / size[1] + 0.5)

    def lathe(s, prof, segs, col, at=(0, 0, 0), rep=4):
        """prof [(r, z)] · col(k) → ('pal', key) | ('tex', key) cho đoạn k; texture quấn quanh, lặp rep lần"""
        old = set(s.bm.faces)
        rings = [[s.bm.verts.new((at[0] + max(r, 1e-4) * math.cos(2 * math.pi * i / segs), at[1] + max(r, 1e-4) * math.sin(2 * math.pi * i / segs), at[2] + z)) for i in range(segs)] for r, z in prof]
        tz = [z for k, (r, z) in enumerate(prof[:-1]) if col(k)[0] == 'tex'] + [prof[k + 1][1] for k in range(len(prof) - 1) if col(k)[0] == 'tex']
        z0, z1 = (min(tz), max(tz)) if tz else (0, 1)
        for k in range(len(prof) - 1):
            c = col(k)
            for i in range(segs):
                j = (i + 1) % segs
                f = s.bm.faces.new((rings[k][i], rings[k][j], rings[k + 1][j], rings[k + 1][i]))
                if c[0] == 'pal':
                    for l in f.loops: l[s.uv].uv = uv_pal(c[1])
                else:
                    u0, u1 = (i % rep) / rep, (i % rep + 1) / rep
                    for l, (u, zz) in zip(f.loops, [(u0, prof[k][1]), (u1, prof[k][1]), (u1, prof[k + 1][1]), (u0, prof[k + 1][1])]):
                        l[s.uv].uv = uv_tex(c[1], u, (zz - z0) / max(z1 - z0, 1e-6))
        return [f for f in s.bm.faces if f not in old]

    def ong(s, pts, r0, r1, key, sides=6):
        old = set(s.bm.faces); prev = None; n = len(pts)
        for i, p in enumerate(pts):
            p = Vector(p); d = (Vector(pts[min(i + 1, n - 1)]) - Vector(pts[max(i - 1, 0)])).normalized()
            n1 = d.orthogonal().normalized(); n2 = d.cross(n1); r = r0 + (r1 - r0) * i / max(n - 1, 1)
            ring = [s.bm.verts.new(p + (n1 * math.cos(a) + n2 * math.sin(a)) * r) for a in [2 * math.pi * k / sides for k in range(sides)]]
            if prev:
                for m in range(sides): s.bm.faces.new((prev[m], ring[m], ring[(m + 1) % sides], prev[(m + 1) % sides]))
            prev = ring
        nf = [f for f in s.bm.faces if f not in old]; s.to(nf, lambda f: ('pal', key))

    def tam(s, outline, mat_tex, edge_key, plane='xz', thick=0.005, at=(0, 0, 0)):
        """tấm phẳng (vải, giấy) từ đường bao 2D (lõm được), dày thick. Tự chia tam giác + tự định hướng mặt:
        mặt trước nhìn về −Y (plane 'xz') hoặc +Z (plane 'xy'); mặt sau ngược lại; mép quay ra ngoài."""
        from mathutils.geometry import tessellate_polygon
        old = set(s.bm.faces)
        if plane == 'xz': P3 = lambda a, b, d: Vector((at[0] + a, at[1] + d, at[2] + b)); nTruoc = Vector((0, -1, 0)); dv = thick
        else: P3 = lambda a, b, d: Vector((at[0] + a, at[1] + b, at[2] + d)); nTruoc = Vector((0, 0, 1)); dv = -thick
        A = [s.bm.verts.new(P3(a, b, 0)) for a, b in outline]; B = [s.bm.verts.new(P3(a, b, dv)) for a, b in outline]
        def mat(vs, n):   # tạo mặt, lật nếu pháp tuyến ngược hướng mong muốn
            f = s.bm.faces.new(vs); f.normal_update()
            if f.normal.dot(n) < 0: f.normal_flip()
            return f
        for t in tessellate_polygon([[Vector((a, b, 0)) for a, b in outline]]):
            mat([A[i] for i in t], nTruoc); mat([B[i] for i in t], -nTruoc)
        c = sum((v.co for v in A), Vector()) / len(A)
        for i in range(len(A)):
            j = (i + 1) % len(A); m = (A[i].co + A[j].co) / 2
            mat([A[i], A[j], B[j], B[i]], (m - c))
        nf = [x for x in s.bm.faces if x not in old]
        ax = 1 if plane == 'xz' else 2
        def rule(fc):
            if abs(fc.normal[ax]) > 0.7: return mat_tex if mat_tex[0] == 'pal' else ('tex', mat_tex[1], plane)
            return ('pal', edge_key)
        s.to(nf, rule); return nf

    def done(s, name):
        me = bpy.data.meshes.new(name); s.bm.to_mesh(me); s.bm.free()
        me.materials.append(MAT); o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o)
        for p in me.polygons: p.use_smooth = False
        return o

# ═════════ [19/11] BẢN NÂNG CẤP: mịn hơn (tiện 32 cạnh, mặt cong bóng mịn), đồ phơi rủ mềm có bề dày + kẹp gỗ,
# đồ gấp phồng mềm, sổ có bìa nhô khỏi ruột, gói hạt dưa ép răng cưa hai đầu. Giữ atlas, tên, gốc toạ độ và cỡ như bản 22/10.
from mathutils.geometry import tessellate_polygon
_lathe0, _ong0, _box0 = M.lathe, M.ong, M.box
def _init(s): s.bm = bmesh.new(); s.uv = s.bm.loops.layers.uv.new("UVMap"); s.sm = set()
M.__init__ = _init
def _lathe(s, prof, segs, col, at=(0, 0, 0), rep=4):
    nf = _lathe0(s, prof, max(segs, 32) if segs >= 10 else 24, col, at, rep * (2 if segs >= 10 else 1)); s.sm.update(nf); return nf
def _ong(s, pts, r0, r1, key, sides=6):
    old = set(s.bm.faces); _ong0(s, pts, r0, r1, key, max(sides, 10)); s.sm.update(f for f in s.bm.faces if f not in old)
M.lathe, M.ong = _lathe, _ong
def _done(s, name):
    for f in s.bm.faces: f.smooth = f in s.sm
    me = bpy.data.meshes.new(name); s.bm.to_mesh(me); s.bm.free()
    me.materials.append(MAT); o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o)
    return o
M.done = _done

def _mem(s, nf, phong):
    """làm phồng mềm một hộp (đồ gấp): chia nhỏ, đẩy mặt trên/dưới phồng giữa, bo cạnh"""
    vs = list({v for f in nf for v in f.verts})
    xs = [v.co.x for v in vs]; ys = [v.co.y for v in vs]; zs = [v.co.z for v in vs]
    cx, cy, zm = (min(xs) + max(xs)) / 2, (min(ys) + max(ys)) / 2, (min(zs) + max(zs)) / 2
    hx, hy, hz = (max(xs) - min(xs)) / 2, (max(ys) - min(ys)) / 2, (max(zs) - min(zs)) / 2
    r = bmesh.ops.subdivide_edges(s.bm, edges=list({e for v in vs for e in v.link_edges}), cuts=4, use_grid_fill=True)
    vs = list({v for f in nf if f.is_valid for v in f.verts} | {v for v in r["geom_inner"] if isinstance(v, bmesh.types.BMVert)})
    vs = list({v for v in s.bm.verts if min(xs) - 1e-5 <= v.co.x <= max(xs) + 1e-5 and min(ys) - 1e-5 <= v.co.y <= max(ys) + 1e-5 and min(zs) - 1e-5 <= v.co.z <= max(zs) + 1e-5})
    for v in vs:
        u = (v.co.x - cx) / hx; w = (v.co.y - cy) / hy; t = (v.co.z - zm) / max(hz, 1e-6)
        k = max(0.0, 1 - u * u) * max(0.0, 1 - w * w)
        v.co.z += phong * k * (1 if t > 0 else -0.4)
        e = max(abs(u), abs(w))   # mép tròn: co vào ở nửa trên/dưới gần cạnh
        if e > 0.85: v.co.z = zm + (v.co.z - zm) * (1 - 0.35 * (e - 0.85) / 0.15)
    s.bm.normal_update()
    nf2 = [f for f in s.bm.faces if all(v in set(vs) for v in f.verts)]
    s.sm.update(nf2); return nf2

def vai(s, outline, tex, edge_key, thick=0.003, at=(0, 0, 0), song=None, mat_tex=None):
    """tấm vải treo (mặt phẳng xz, mặt trước −Y), chia mịn + gợn sóng song(x, z) theo y, có bề dày và viền mép"""
    t = bmesh.new()
    vs = [t.verts.new((a, 0, b)) for a, b in outline]
    for tri in tessellate_polygon([[Vector((a, b, 0)) for a, b in outline]]):
        f = t.faces.new([vs[i] for i in tri]); f.normal_update()
        if f.normal.y > 0: f.normal_flip()
    bmesh.ops.remove_doubles(t, verts=t.verts, dist=1e-6)
    for _ in range(3):
        bmesh.ops.subdivide_edges(t, edges=[e for e in t.edges if e.calc_length() > 0.022], cuts=1, use_grid_fill=True)
        bmesh.ops.triangulate(t, faces=t.faces)
    bmesh.ops.beautify_fill(t, faces=t.faces, edges=t.edges)
    for v in t.verts:
        if song: v.co.y += song(v.co.x, v.co.z)
    old = set(s.bm.faces); off = Vector(at)
    A = {v: s.bm.verts.new(v.co + off) for v in t.verts}
    B = {v: s.bm.verts.new(v.co + off + Vector((0, thick, 0))) for v in t.verts}
    for f in t.faces:
        s.bm.faces.new([A[v] for v in f.verts])
        s.bm.faces.new([B[v] for v in reversed(f.verts)])
    for e in t.edges:
        if e.is_boundary:
            f0 = e.link_faces[0]; v0, v1 = e.verts
            # đi đúng chiều của mặt trước để mép quay ra ngoài
            lv = [l.vert for l in f0.loops]; i = lv.index(v0)
            if lv[(i + 1) % len(lv)] != v1: v0, v1 = v1, v0
            s.bm.faces.new((A[v1], A[v0], B[v0], B[v1]))
    t.free()
    nf = [f for f in s.bm.faces if f not in old]; s.bm.normal_update()
    def rule(fc):
        if abs(fc.normal.y) > 0.5: return mat_tex or ('tex', tex, 'xz')
        return ('pal', edge_key)
    s.to(nf, rule); s.sm.update(nf); return nf
M.vai = vai
M._mem = _mem

def kep(s, x, y=0.0, z=0.0):
    """kẹp phơi gỗ: hai thanh kẹp + lò xo đen, kẹp trên dây (gốc z = 0)"""
    for dy in (-0.0045, 0.0045):
        s.box((0.009, 0.0035, 0.07), at=(x, y + dy, z - 0.05), rule=P('keolac'), bevel=0.0012)
    s.box((0.011, 0.014, 0.004), at=(x, y, z - 0.024), rule=P('den'))

TOP = lambda key, side: (lambda f: ('tex', key, 'xy') if f.normal.z > 0.7 else ('pal', side))
P = lambda key: (lambda f: ('pal', key))
objs = []

# ═══ BÀN NƯỚC ═══
m = M()   # chén hạt mít men lam: chân đế, thân cong, miệng loe, đáy còn nước chè
CHEN = [(0, 0), (0.014, 0), (0.0155, 0.002), (0.016, 0.006), (0.0175, 0.0075), (0.021, 0.011), (0.025, 0.018), (0.028, 0.026), (0.030, 0.034), (0.0315, 0.040), (0.0305, 0.0418),
        (0.0285, 0.0405), (0.027, 0.032), (0.024, 0.022), (0.019, 0.0145), (0.012, 0.0112), (0, 0.0105)]
m.lathe(CHEN, 32, lambda k: ('pal', 'kem') if k <= 3 else ('tex', 'hoalam') if k <= 8 else ('pal', 'lam') if k in (9, 10) else ('pal', 'trang'))
m.lathe([(0, 0.0165), (0.0205, 0.0165)], 32, lambda k: ('pal', 'nuocche'))
objs.append(m.done("MG_ChenTra"))

m = M()   # ấm tích men lam
m.lathe([(0, 0), (0.042, 0), (0.046, 0.002), (0.048, 0.006), (0.054, 0.016), (0.061, 0.03), (0.066, 0.046), (0.065, 0.058), (0.06, 0.074), (0.051, 0.085), (0.042, 0.091), (0.037, 0.093),
         (0.0365, 0.0975), (0.033, 0.098), (0, 0.098)], 32,
        lambda k: ('pal', 'kem') if k <= 1 else ('tex', 'hoalam') if k <= 8 else ('pal', 'lam') if k in (9, 10) else ('pal', 'trang'))
m.lathe([(0, 0.097), (0.032, 0.097), (0.034, 0.099), (0.03, 0.103), (0.02, 0.1065), (0.009, 0.1075), (0.0085, 0.11), (0.012, 0.114), (0.009, 0.119), (0, 0.12)], 32,
        lambda k: ('pal', 'lam') if k >= 5 else ('pal', 'trang') if k != 1 else ('pal', 'lam'))
m.ong([(0.052, 0, 0.03), (0.066, 0, 0.04), (0.078, 0, 0.052), (0.087, 0, 0.066), (0.094, 0, 0.08), (0.101, 0, 0.09)], 0.011, 0.0045, 'trang', 14)
m.ong([(-0.052, 0, 0.078), (-0.072, 0, 0.08), (-0.086, 0, 0.068), (-0.089, 0, 0.052), (-0.082, 0, 0.038), (-0.068, 0, 0.03), (-0.055, 0, 0.03)], 0.0065, 0.0055, 'trang', 12)
objs.append(m.done("MG_AmTra"))

m = M()   # đĩa sứ viền lam + vỏ hạt dưa (vỏ cong hai mảnh)
m.lathe([(0, 0), (0.045, 0), (0.048, 0.0015), (0.05, 0.004), (0.06, 0.007), (0.075, 0.011), (0.083, 0.0135), (0.0855, 0.0155), (0.084, 0.0165), (0.08, 0.0145), (0.07, 0.0105), (0.055, 0.0072), (0, 0.006)], 40,
        lambda k: ('pal', 'lam') if k in (6, 7, 8) else ('pal', 'trang'))
for i in range(80):
    a = random.uniform(0, 6.283); r = 0.056 * math.sqrt(random.random()); h = 0.013 * (1 - (r / 0.056) ** 2)
    key = 'vohd_den' if i % 3 == 0 else 'vohd_do'
    nf = m.box((0.011, 0.0065, 0.0016), at=(r * math.cos(a), r * math.sin(a), 0.006 + h * random.uniform(0.3, 1)), rot=random.uniform(0, 3.14), tilt=random.uniform(-0.6, 0.6), rule=P(key))
    vs = list({v for f in nf for v in f.verts}); c = sum((v.co for v in vs), Vector()) / len(vs)
    for v in vs:   # cong lòng mo: đầu nhọn
        d = (v.co - c); v.co.z += 0.0012 * (d.x ** 2 + d.y ** 2) / 0.00003
objs.append(m.done("MG_DiaVoHatDua"))

for mau in ['keo_do', 'keo_vang', 'keo_lam']:   # kẹo giấy bóng vặn hai đầu, đuôi xoè nếp gấp
    m = M()
    m.lathe([(0, -0.0001), (0.003, 0), (0.0048, 0.0012), (0.0056, 0.0028), (0.0056, 0.0042), (0.0048, 0.0058), (0.003, 0.007), (0, 0.0071)], 16, lambda k: ('pal', mau))
    nf = [f for f in m.bm.faces]
    vs = list({v for f in nf for v in f.verts})
    bmesh.ops.rotate(m.bm, cent=(0, 0, 0.0035), matrix=Matrix.Rotation(math.pi / 2, 3, 'Y'), verts=vs)
    for v in vs: v.co.x *= 2.5
    for s_ in (-1, 1):
        for k in range(5):   # nếp xoè quạt
            a0 = (k - 2) * 0.28
            m.tam([(0, -0.0012), (0.0105 * s_, -0.0042 + k * 0.0021 - 0.0011), (0.0105 * s_, -0.0042 + k * 0.0021 + 0.0011), (0, 0.0012)][::s_], ('pal', mau), mau, plane='xy', thick=0.0005,
                  at=(0.0092 * s_, 0, 0.0035 + 0.0012 * math.sin(k * 1.3)))
        m.ong([(0.0088 * s_, 0, 0.0035), (0.0098 * s_, 0, 0.0035)], 0.0016, 0.0013, mau, 10)   # chỗ vặn
    objs.append(m.done("MG_GiayKeo_" + mau.split('_')[1]))

m = M()   # bánh in + kẹo lạc thừa
for i, (x, y, rt) in enumerate([(-0.03, 0.01, 0.2), (0.0, -0.015, -0.4), (0.03, 0.012, 0.9), (-0.005, 0.025, 1.4)]):
    if i < 2:
        nf = m.box((0.055, 0.022, 0.012), at=(x, y, 0), rot=rt, bevel=0.0018, rule=lambda f: ('pal', 'keolac') if f.normal.z < 0.7 else ('pal', 'giaybong'))
        for v in {v for f in nf for v in f.verts}: v.co += Vector((random.uniform(-4e-4, 4e-4), random.uniform(-4e-4, 4e-4), random.uniform(-3e-4, 3e-4)))   # mặt lạc sần
    else:
        m.lathe([(0, 0), (0.0172, 0), (0.018, 0.001), (0.018, 0.011), (0.0172, 0.0125), (0.0145, 0.0148), (0.008, 0.0156), (0, 0.0155)], 24,
                lambda k: ('pal', 'banhin_hong') if k in (1, 2) else ('pal', 'banhin'), at=(x, y, 0))
        for j in range(6):   # hoa văn khuôn nổi trên mặt bánh
            a = j * math.pi / 3
            m.box((0.007, 0.0022, 0.0008), at=(x + 0.006 * math.cos(a), y + 0.006 * math.sin(a), 0.0153), rot=a, rule=P('banhin_hong'))
objs.append(m.done("MG_BanhKeoThua"))

m = M()   # túi hạt dưa nylon đỏ: gối căng giữa, hai đầu ép răng cưa
nf = m.box((0.12, 0.18, 0.03), rule=P('do'))
vs = list({v for f in nf for v in f.verts})
bmesh.ops.subdivide_edges(m.bm, edges=list({e for v in vs for e in v.link_edges}), cuts=8, use_grid_fill=True)
for v in m.bm.verts:
    t = min(1, abs(v.co.y) / 0.09); u = min(1, abs(v.co.x) / 0.06)
    v.co.z = 0.015 + (v.co.z - 0.015) * (1 - 0.92 * t ** 2.5) * (1 - 0.35 * u ** 4)
    v.co.x *= 1 - 0.06 * t ** 2
    if t > 0.93: v.co.y += math.copysign(0.0025 * (1 + math.sin(v.co.x * 520)) * 0.5, v.co.y)   # răng cưa mép hàn
m.bm.normal_update(); allf = list(m.bm.faces); m.to(allf, TOP('hatdua', 'do')); m.sm.update(allf)
objs.append(m.done("MG_GoiHatDua"))

m = M()   # hộp mứt thiếc: thân đỏ, gân nổi, nắp chụp có vành và vòng dập nổi
m.lathe([(0, 0), (0.116, 0), (0.119, 0.002), (0.12, 0.006), (0.12, 0.012), (0.1215, 0.0135), (0.12, 0.015), (0.12, 0.048), (0.1235, 0.0485), (0.124, 0.052), (0.124, 0.066), (0.122, 0.069),
         (0.117, 0.0705), (0.095, 0.071), (0.09, 0.0725), (0.075, 0.0725), (0.07, 0.071), (0, 0.071)], 48,
        lambda k: ('pal', 'vang') if k in (4, 5, 8, 9, 10, 11, 13, 14, 15) else ('pal', 'do'))
objs.append(m.done("MG_HopBanhKeo"))

m = M()   # cốc men nâu loang của bố, úp trên đĩa lót
m.lathe([(0, 0), (0.034, 0), (0.038, 0.0015), (0.042, 0.004), (0.052, 0.008), (0.057, 0.0105), (0.0575, 0.012), (0.055, 0.0118), (0.045, 0.0075), (0.036, 0.0055), (0, 0.005)], 40, lambda k: ('pal', 'kem'))
m.lathe([(0.029, 0.005), (0.0375, 0.005), (0.0385, 0.007), (0.0385, 0.012), (0.0372, 0.05), (0.0362, 0.078), (0.035, 0.086), (0.032, 0.092), (0.027, 0.0955), (0.022, 0.0955), (0.021, 0.094), (0, 0.093)], 40,
        lambda k: ('pal', 'menau_sang') if k <= 2 else ('tex', 'menau') if k in (3, 4) else ('pal', 'menau') if k in (5, 6) else ('pal', 'datnung'))
m.ong([(0.036, 0, 0.02), (0.05, 0, 0.024), (0.059, 0, 0.036), (0.06, 0, 0.052), (0.054, 0, 0.065), (0.043, 0, 0.071), (0.035, 0, 0.072)], 0.0062, 0.0058, 'menau', 12)
objs.append(m.done("MG_CocUp"))

# ═══ SÂN PHƠI (gốc = điểm treo trên dây, z ≤ 0) ═══
song_vai = lambda bien: (lambda x, z: bien * math.sin(x * 38 + z * 9) * min(1, -z / 0.06) + 0.004 * math.sin(z * 30))
m = M()   # áo cộc hoa của Nhím, tay trái xẻ dọc tới nách
AO = [(-0.06, 0), (-0.13, -0.02), (-0.2, -0.085), (-0.165, -0.125), (-0.125, -0.095), (-0.125, -0.32), (0.125, -0.32), (0.125, -0.1), (0.13, -0.02), (0.06, 0), (0.03, -0.028), (-0.03, -0.028)]
m.vai(AO, 'aohoa', 'hong', song=song_vai(0.006))
m.vai([(0.13, -0.02), (0.235, -0.075), (0.215, -0.11), (0.14, -0.065)], 'aohoa', 'hong', at=(0, -0.004, 0), song=song_vai(0.004))
m.vai([(0.125, -0.1), (0.175, -0.115), (0.17, -0.215), (0.13, -0.17)], 'aohoa', 'hong', at=(0, 0.004, 0), song=song_vai(0.004))
m.ong([(0.14, -0.006, -0.065), (0.215, -0.006, -0.11)], 0.0018, 0.0018, 'chitrang', 6)
m.ong([(0.175, -0.002, -0.115), (0.17, -0.002, -0.215)], 0.0018, 0.0018, 'chitrang', 6)
m.ong([(-0.03, -0.0012, -0.028), (0, -0.0012, -0.034), (0.03, -0.0012, -0.028)], 0.0022, 0.0022, 'hong', 6)   # viền cổ
for x in (-0.095, 0.095): kep(m, x)
objs.append(m.done("MG_AoHoaPhoi"))

m = M()   # quần đùi kẻ ô: cạp chun, hai ống
m.vai([(-0.11, -0.012), (0.11, -0.012), (0.125, -0.2), (0.02, -0.2), (0, -0.11), (-0.02, -0.2), (-0.125, -0.2)], 'keo_o', 'quanlam', song=song_vai(0.005))
nf = m.box((0.224, 0.009, 0.022), at=(0, 0.0015, -0.022), rule=P('quanlam'), bevel=0.002)
for i in range(22): m.box((0.0015, 0.0095, 0.02), at=(-0.105 + i * 0.01, 0.0015, -0.021), rule=P('quanlam'))   # nếp chun
for x in (-0.085, 0.085): kep(m, x)
objs.append(m.done("MG_QuanDuiPhoi"))

m = M()   # đôi tất trẻ con, mũi chúc xuống, cổ chun
for sx in (-0.04, 0.04):
    m.vai([(-0.022, -0.012), (0.022, -0.012), (0.022, -0.1), (0.03, -0.115), (0.05, -0.122), (0.053, -0.134), (0.045, -0.145), (0.0, -0.145), (-0.016, -0.135), (-0.022, -0.12)], 'x', 'tat',
          thick=0.006, at=(sx, -0.002, 0), song=lambda x, z: 0.002 * math.sin(z * 50), mat_tex=('pal', 'tat'))
    m.box((0.047, 0.011, 0.016), at=(sx, 0.001, -0.016), rule=P('tat'), bevel=0.002)
    kep(m, sx)
objs.append(m.done("MG_TatPhoi"))

def khan_vat(name, key, w, h1, h2):   # khăn vắt qua dây: nếp tròn ôm dây ở trên, hai vạt rủ
    m = M()
    sg = lambda x, z: 0.004 * math.sin(x * 30 + z * 6) * min(1, -z / 0.05)
    m.vai([(-w / 2, -0.004), (w / 2, -0.004), (w / 2, -h1), (-w / 2, -h1)], key, key, thick=0.003, at=(0, -0.007, 0), song=sg)
    m.vai([(-w / 2, -0.004), (w / 2, -0.004), (w / 2, -h2), (-w / 2, -h2)], key, key, thick=0.003, at=(0, 0.004, 0), song=sg)
    prof = [(0.0085 * math.cos(a), 0.0085 * math.sin(a)) for a in [math.pi * k / 10 for k in range(11)]]
    old = set(m.bm.faces)   # nếp vắt: nửa ống nằm ngang trên dây
    rings = [[m.bm.verts.new((x, -py - 0.0015, px * 0 + 0.0 + py * 0)) for px, py in prof] for x in (-w / 2, w / 2)]
    for r_, x in zip(rings, (-w / 2, w / 2)):
        for v, (px, py) in zip(r_, prof): v.co = Vector((x, -px - 0.0015, py - 0.004))
    for i in range(len(prof) - 1):
        m.bm.faces.new((rings[0][i], rings[1][i], rings[1][i + 1], rings[0][i + 1]))
    nf = [f for f in m.bm.faces if f not in old]; m.to(nf, P(key)); m.sm.update(nf)
    kep(m, -w / 2 + 0.03); kep(m, w / 2 - 0.03)
    objs.append(m.done(name))
khan_vat("MG_KhanMatPhoi", 'khanmat', 0.25, 0.25, 0.19)
khan_vat("MG_KhanLauPhoi", 'khanlau', 0.22, 0.24, 0.2)

# ═══ ĐỒ ĐÃ GẤP (gốc = tâm đáy) ═══
m = M(); z = 0   # đồ tang gấp: 4 lớp vải mềm phồng
for i in range(4):
    nf = m.box((0.30, 0.24, 0.026), at=(random.uniform(-0.008, 0.008), random.uniform(-0.006, 0.006), z), rot=random.uniform(-0.05, 0.05), bevel=0.006, rule=TOP('so', 'so'), bounds='local')
    m._mem(nf, 0.004); z += 0.026
objs.append(m.done("MG_DoTangGap"))
M._mem = _mem

m = M()   # áo hoa gấp; vạt tay xẻ gập lên trên, mép viền chỉ trắng
nf = m.box((0.2, 0.17, 0.022), bevel=0.005, rule=lambda f: ('tex', 'aohoa', 'xy') if f.normal.z > 0.7 else ('pal', 'hong'), bounds='local'); m._mem(nf, 0.003)
nf = m.box((0.085, 0.06, 0.004), at=(0.055, -0.045, 0.024), rot=0.35, bevel=0.0015, rule=lambda f: ('tex', 'aohoa', 'xy') if f.normal.z > 0.7 else ('pal', 'hong'), bounds='local')
m.ong([(0.02, -0.062, 0.029), (0.098, -0.034, 0.029)], 0.0016, 0.0016, 'chitrang', 6)
objs.append(m.done("MG_AoHoaGap"))

m = M(); nf = m.box((0.18, 0.15, 0.02), bevel=0.005, rule=lambda f: ('tex', 'keo_o', 'xy') if f.normal.z > 0.7 else ('pal', 'quanlam'), bounds='local'); m._mem(nf, 0.003)
m.box((0.18, 0.02, 0.004), at=(0, 0.062, 0.021), bevel=0.0015, rule=P('quanlam'))   # cạp chun gập trên
objs.append(m.done("MG_QuanDuiGap"))
m = M()
nf = m.box((0.16, 0.12, 0.016), bevel=0.004, rule=TOP('khanmat', 'khanmat'), bounds='local'); m._mem(nf, 0.0025)
nf = m.box((0.15, 0.11, 0.014), at=(0.005, 0.003, 0.017), rot=0.08, bevel=0.004, rule=TOP('khanlau', 'khanlau'), bounds='local'); m._mem(nf, 0.0025)
objs.append(m.done("MG_KhanGap"))

# ═══ GIẤY TỜ ═══
m = M()   # tờ hoá đơn quăn hai đầu, gợn nhẹ
nf = m.box((0.15, 0.21, 0.0008), rule=lambda f: ('tex', 'hoadon', 'xy') if f.normal.z > 0.7 else ('pal', 'giay_canh'))
bmesh.ops.subdivide_edges(m.bm, edges=list({e for f in nf for e in f.edges if e.calc_length() > 0.05}), cuts=8, use_grid_fill=True)
for v in m.bm.verts: v.co.z += 0.006 * (abs(v.co.y) / 0.105) ** 2 + 0.0008 * math.sin(v.co.x * 60) * (abs(v.co.y) / 0.105)
m.bm.normal_update(); m.sm.update(m.bm.faces); objs.append(m.done("MG_HoaDon"))

def so(name, rule_top, mau):   # sổ bìa cứng: bìa nhô 2 mm khỏi ruột, gáy tròn, ruột giấy có vạch trang
    m = M()
    m.box((0.21, 0.30, 0.0022), bevel=0.0006, rule=lambda f: ('pal', mau))
    m.box((0.21, 0.30, 0.0022), at=(0, 0, 0.0198), bevel=0.0006, rule=lambda f: rule_top(f) if f.normal.z > 0.7 else ('pal', mau), bounds='local')
    m.box((0.204, 0.292, 0.0176), at=(0.003, 0, 0.0022), rule=lambda f: ('pal', 'trangsach'))
    for k in range(6):   # vạch xấp trang ở mép ruột
        m.box((0.2045, 0.2925, 0.0004), at=(0.003, 0, 0.0045 + k * 0.0026), rule=P('giay_canh'))
    m.ong([(-0.104, -0.15, 0.011), (-0.104, 0.15, 0.011)], 0.0112, 0.0112, mau, 12)   # gáy tròn
    objs.append(m.done(name))
so("MG_SoHang", lambda f: ('tex', 'biaso', 'xy'), 'so_nau')
so("MG_SoThuChi", lambda f: ('pal', 'so_vang'), 'so_vang')

def bia(name, top_rule):   # bìa hồ sơ gập: lá dưới, xấp giấy so le, lá trên hơi lệch, dây buộc
    m = M()
    m.box((0.25, 0.33, 0.002), bevel=0.0005, rule=P('biacung'))
    for k in range(4):
        m.box((0.23, 0.31, 0.0017), at=(0.003 + random.uniform(-0.003, 0.003), 0.002 + random.uniform(-0.003, 0.003), 0.002 + k * 0.00175), rot=random.uniform(-0.02, 0.02),
              rule=lambda f: ('pal', 'giay') if f.normal.z > 0.7 else ('pal', 'giay_canh'))
    m.box((0.25, 0.33, 0.002), at=(-0.002, -0.003, 0.009), rot=0.025, bevel=0.0005, rule=lambda f: top_rule(f) if f.normal.z > 0.7 else ('pal', 'biacung_trong'), bounds='local')
    m.ong([(0.123, -0.01, 0.011), (0.132, -0.018, 0.006), (0.138, -0.008, 0.001)], 0.0012, 0.0012, 'giay', 6)   # dây buộc thõng
    m.ong([(0.124, 0.01, 0.0105), (0.133, 0.022, 0.004), (0.139, 0.035, 0.001)], 0.0012, 0.0012, 'giay', 6)
    objs.append(m.done(name))
bia("MG_BiaHoSo", lambda f: ('pal', 'biacung'))
bia("MG_BiaKhoi", lambda f: ('tex', 'bia', 'xy'))

m = M(); z = 0   # xấp cuống phiếu xoè, ghim góc
for i in range(7):
    nf = m.box((0.21, 0.15, 0.0008), at=(0.004 * (6 - i), -0.003 * (6 - i), z), rot=(-0.22 + 0.035 * i) if i < 6 else 0.0,
               rule=lambda f: ('tex', 'cuong', 'xy') if f.normal.z > 0.7 else ('pal', 'giay_canh'), bounds='local'); z += 0.0011
m.box((0.012, 0.002, 0.0012), at=(-0.095, 0.065, z), rot=0.6, rule=P('menau_sang'))   # ghim gỉ
objs.append(m.done("MG_CuongPhieuXap"))

os.makedirs(OUT, exist_ok=True)
for o in objs:
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o
    bpy.ops.export_scene.fbx(filepath=f"{OUT}/{o.name}.fbx", use_selection=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
                             mesh_smooth_type="FACE", bake_space_transform=True, add_leaf_bones=False, object_types={'MESH'})
    print(f"{o.name:18s} {len(o.data.polygons):5d} mặt  {tuple(round(d, 3) for d in o.dimensions)}")
bpy.ops.wm.save_as_mainfile(filepath=f"{OUT}/MG_SapXep.blend")
