using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

// [1/10] nháy (z-fighting) = hai mặt đồng phẳng, cùng hướng, chồng lên nhau → GPU không biết vẽ mặt nào.
// Sua(): quét CẢ NHÀ (và mỗi cửa ở tư thế còn lại), đẩy bên nhỏ hơn ra trước 0,8 mm — vật nhỏ (chi tiết, cánh, bậu, nẹp) thắng mặt lớn.
//   khác renderer → dời transform của renderer nhỏ hơn; cùng 1 mesh → dời đỉnh tam giác nhỏ hơn (mesh sao riêng), trùng đỉnh hẳn → xoá tam giác trùng.
// Run() (menu): báo cáo quanh từng cửa + cầu thang và chụp mỗi cửa 12 góc (6 góc × đóng/mở) ghép 1 ảnh trong LOC_KiemTra/Cua.
public static class LocNhayCua
{
    const string Out = "LOC_KiemTra/Cua";
    const int TW = 480, TH = 300, COLS = 4, ROWS = 3;
    const float LechMax = 0.0004f, ChongMin = 0.002f, Day = 0.0008f;

    struct Tri { public Vector3 a, b, c, n; public float d, area; public int r, sub, ti; }
    struct Cap { public Tri A, B; }

    // ───── quét
    // [19/11] bộ đệm tam giác (toạ độ thế giới) theo renderer: chỉ đọc lại lưới khi renderer đổi (dời transform / thay lưới).
    //  Trước đây mỗi lượt (8 lượt cả nhà + 2 lượt mỗi cửa) đọc lại vertices của MỌI lưới trong nhà.
    class TriDem { public Matrix4x4 M; public Mesh mesh; public Tri[] tris; public bool moi, nho; public string dem; }
    static readonly Dictionary<MeshRenderer, TriDem> boDem = new();
    static TriDem LayTri(MeshRenderer r)
    {
        var mf = r.GetComponent<MeshFilter>(); var m = mf ? mf.sharedMesh : null; if (!m) return null;
        var M = r.transform.localToWorldMatrix;
        if (boDem.TryGetValue(r, out var c) && c.mesh == m && c.M.Equals(M)) return c;
        Vector3[] v; try { v = m.vertices; } catch { return null; }
        if (v.Length == 0) return null;
        c = new TriDem { M = M, mesh = m, dem = Dem(r.transform) };
        c.moi = r.sharedMaterials.Any(x => x && x.name.Contains("__"));   // [29/10] asset nâng cấp: dựng sạch, bỏ qua cặp trong cùng một lưới (lưới dày → O(n²))
        { var bs = r.bounds.size; c.nho = c.moi && Mathf.Max(bs.x, Mathf.Max(bs.y, bs.z)) < 1.0f; }   // [1/11] đồ nhỏ nâng cấp (chậu cây, lọ…) vẫn nháy trong chính lưới của nó → quét cả nó
        var w = new Vector3[v.Length]; for (int i = 0; i < v.Length; i++) w[i] = M.MultiplyPoint3x4(v[i]);
        var l = new List<Tri>();
        for (int s = 0; s < m.subMeshCount; s++)
        {
            if (m.GetTopology(s) != MeshTopology.Triangles) continue;
            var ix = m.GetTriangles(s);
            for (int i = 0; i + 2 < ix.Length; i += 3)
            {
                Vector3 a = w[ix[i]], b = w[ix[i + 1]], cc = w[ix[i + 2]];
                var cr = Vector3.Cross(b - a, cc - a); float ar = cr.magnitude / 2;
                if (ar < 2e-6f) continue;
                var n = cr / (2 * ar);
                if (c.nho && n.y < -0.9f) continue;   // [1/11] mặt đáy đồ nhỏ: không ai nhìn thấy, mà ghép cặp thì nặng (mọi đáy cùng nằm trên sàn)
                l.Add(new Tri { a = a, b = b, c = cc, n = n, d = Vector3.Dot(n, a), area = ar, r = -1, sub = s, ti = i });
            }
        }
        c.tris = l.ToArray(); boDem[r] = c; return c;
    }

    // chiXet != null: chỉ tìm cặp có ít nhất một bên thuộc chiXet (renderer đổi từ lượt quét cả nhà trước) — xem Sua()
    static List<Cap> Find(Bounds? region, IList<MeshRenderer> rends, out List<MeshRenderer> rs, HashSet<MeshRenderer> chiXet = null)
    {
        var tris = new List<Tri>(); rs = new List<MeshRenderer>(); var dem = new List<string>(); var moi = new List<bool>(); var nho = new List<bool>(); var doi = new List<bool>();
        foreach (var r in rends)
        {
            if (!r || (region.HasValue && !r.bounds.Intersects(region.Value))) continue;
            var c = LayTri(r); if (c == null) continue;
            int ri = rs.Count; rs.Add(r); dem.Add(c.dem); moi.Add(c.moi); nho.Add(c.nho); doi.Add(chiXet == null || chiXet.Contains(r));
            foreach (var t0 in c.tris)
            {
                if (region.HasValue) { var tb = new Bounds(t0.a, Vector3.zero); tb.Encapsulate(t0.b); tb.Encapsulate(t0.c); if (!tb.Intersects(region.Value)) continue; }
                var t = t0; t.r = ri; tris.Add(t);
            }
        }
        // [29/10] chỉ ghép cặp có ít nhất một tam giác "cũ" (kết cấu, đồ chưa nâng cấp): hai lưới nâng cấp nằm cùng mặt phẳng
        // (vd. mọi đáy đồ trên sàn z=0) không cần so với nhau — trước đây ghép N² làm bước này treo hàng chục phút.
        // [13/11] thêm ô không gian 2 m vào khoá: trước đây chỉ gom theo hướng + mặt phẳng nên cả mặt sàn (đáy mọi đồ đặt trên sàn) là một nhóm
        //  hàng chục nghìn tam giác → so N² cặp, mỗi lượt > 1 phút (cả bước 20 phút). Hai tam giác chồng nhau thì hộp bao giao nhau → chắc chắn
        //  chung ít nhất một ô; cặp gặp ở nhiều ô chỉ tính một lần (HashSet). Kết quả như cũ, thứ tự cặp sắp theo chỉ số cho ổn định.
        const float O = 2f;
        var grid = new Dictionary<(int, int, int, int, int, int, int), List<int>>(); var gridCu = new Dictionary<(int, int, int, int, int, int, int), List<int>>();
        var cx0 = new int[tris.Count]; var cy0 = new int[tris.Count]; var cz0 = new int[tris.Count];   // [19/11] ô đầu của mỗi tam giác (chống xét trùng không cần HashSet)
        for (int i = 0; i < tris.Count; i++)
        {
            var t = tris[i]; var n = t.n;
            int nx = Mathf.RoundToInt(n.x * 40), ny = Mathf.RoundToInt(n.y * 40), nz = Mathf.RoundToInt(n.z * 40), dq = Mathf.RoundToInt(t.d / 0.002f);
            var lo = Vector3.Min(t.a, Vector3.Min(t.b, t.c)); var hi = Vector3.Max(t.a, Vector3.Max(t.b, t.c));
            int x0 = Mathf.FloorToInt(lo.x / O), x1 = Mathf.FloorToInt(hi.x / O), y0 = Mathf.FloorToInt(lo.y / O), y1 = Mathf.FloorToInt(hi.y / O), z0 = Mathf.FloorToInt(lo.z / O), z1 = Mathf.FloorToInt(hi.z / O);
            bool cu = !moi[t.r] || nho[t.r];
            cx0[i] = x0; cy0[i] = y0; cz0[i] = z0;
            for (int x = x0; x <= x1; x++) for (int y = y0; y <= y1; y++) for (int z = z0; z <= z1; z++)
            {
                var k = (nx, ny, nz, dq, x, y, z);
                if (!grid.TryGetValue(k, out var l)) grid[k] = l = new List<int>(); l.Add(i);
                if (cu) { if (!gridCu.TryGetValue(k, out var lc)) gridCu[k] = lc = new List<int>(); lc.Add(i); }
            }
        }
        // [19/11] quét bớt: chỉ duyệt các ô có (hoặc kề theo mặt phẳng ±1) tam giác của renderer vừa đổi
        IEnumerable<(int, int, int, int, int, int, int)> oDuyet = gridCu.Keys;
        if (chiXet != null)
        {
            var can = new HashSet<(int, int, int, int, int, int, int)>();
            foreach (var kv in grid)
            {
                bool co = false; foreach (var i in kv.Value) if (doi[tris[i].r]) { co = true; break; }
                if (!co) continue;
                var k = kv.Key;
                for (int dd = -1; dd <= 1; dd++) { var k2 = (k.Item1, k.Item2, k.Item3, k.Item4 + dd, k.Item5, k.Item6, k.Item7); if (gridCu.ContainsKey(k2)) can.Add(k2); }
            }
            oDuyet = can;
        }
        var tim = new List<(int a, int b)>();
        foreach (var k in oDuyet)
            for (int dd = -1; dd <= 1; dd++)
            {
                if (!grid.TryGetValue((k.Item1, k.Item2, k.Item3, k.Item4 + dd, k.Item5, k.Item6, k.Item7), out var l2)) continue;
                var l1 = gridCu[k];
                for (int ii = 0; ii < l1.Count; ii++)
                for (int jj = 0; jj < l2.Count; jj++)
                {
                    int ia = l1[ii], ib = l2[jj];
                    if (ia == ib) continue;
                    if (chiXet != null && !doi[tris[ia].r] && !doi[tris[ib].r]) continue;   // cặp hai bên đều không đổi: đã không chồng ở lượt trước thì giờ vẫn không
                    bool cuB = !moi[tris[ib].r] || nho[tris[ib].r];
                    if (cuB && ib < ia) continue;   // cặp cũ–cũ: chỉ xét một chiều (ia < ib)
                    // [19/11] cặp chung nhiều ô: chỉ xét ở ô chung "đầu tiên" (chỉ số nhỏ nhất chung theo từng trục) — thay HashSet hàng chục triệu phần tử
                    if (k.Item5 != Mathf.Max(cx0[ia], cx0[ib]) || k.Item6 != Mathf.Max(cy0[ia], cy0[ib]) || k.Item7 != Mathf.Max(cz0[ia], cz0[ib])) continue;
                    Tri A = tris[ia], B = tris[ib];
                    if (A.r == B.r && moi[A.r] && !nho[A.r]) continue;
                    if (Vector3.Dot(A.n, B.n) < 0.9998f || Mathf.Abs(A.d - B.d) > LechMax) continue;
                    if (dem[A.r] != null && dem[B.r] != null && dem[A.r] != dem[B.r]) continue;   // bản Đêm 1/2/3 chồng chỗ nhau nhưng chỉ bật 1 bản
                    if (Mathf.Abs(Vector3.Dot(A.n, B.b) - A.d) > LechMax || Mathf.Abs(Vector3.Dot(A.n, B.c) - A.d) > LechMax) continue;
                    if (Overlap(A, B)) tim.Add((ia, ib));
                }
            }
        tim.Sort();
        var caps = new List<Cap>(tim.Count);
        foreach (var (ia, ib) in tim) caps.Add(new Cap { A = tris[ia], B = tris[ib] });
        return caps;
    }

    static string Dem(Transform t)
    {
        for (var x = t; x; x = x.parent) if (x.name is "Dem1" or "Dem2" or "Dem3") return x.name;
        return null;
    }

    // [19/11] không cấp phát mảng (trước: 3 mảng mới mỗi lần gọi × hàng triệu lần) — cùng phép thử SAT như cũ
    static bool Overlap(in Tri A, in Tri B)
    {
        var t1 = Vector3.Cross(A.n, Mathf.Abs(A.n.y) < 0.9f ? Vector3.up : Vector3.right).normalized; var t2 = Vector3.Cross(A.n, t1);
        var o = A.a;
        Vector2 a0 = new(Vector3.Dot(A.a - o, t1), Vector3.Dot(A.a - o, t2)), a1 = new(Vector3.Dot(A.b - o, t1), Vector3.Dot(A.b - o, t2)), a2 = new(Vector3.Dot(A.c - o, t1), Vector3.Dot(A.c - o, t2));
        Vector2 b0 = new(Vector3.Dot(B.a - o, t1), Vector3.Dot(B.a - o, t2)), b1 = new(Vector3.Dot(B.b - o, t1), Vector3.Dot(B.b - o, t2)), b2 = new(Vector3.Dot(B.c - o, t1), Vector3.Dot(B.c - o, t2));
        return !Tach(a1 - a0, a0, a1, a2, b0, b1, b2) && !Tach(a2 - a1, a0, a1, a2, b0, b1, b2) && !Tach(a0 - a2, a0, a1, a2, b0, b1, b2)
            && !Tach(b1 - b0, a0, a1, a2, b0, b1, b2) && !Tach(b2 - b1, a0, a1, a2, b0, b1, b2) && !Tach(b0 - b2, a0, a1, a2, b0, b1, b2);
    }
    static bool Tach(Vector2 e, Vector2 a0, Vector2 a1, Vector2 a2, Vector2 b0, Vector2 b1, Vector2 b2)
    {
        if (e.sqrMagnitude < 1e-10f) return false;
        var ax = new Vector2(-e.y, e.x).normalized;
        float p0 = Vector2.Dot(a0, ax), p1 = Vector2.Dot(a1, ax), p2 = Vector2.Dot(a2, ax), q0 = Vector2.Dot(b0, ax), q1 = Vector2.Dot(b1, ax), q2 = Vector2.Dot(b2, ax);
        float amin = Mathf.Min(p0, Mathf.Min(p1, p2)), amax = Mathf.Max(p0, Mathf.Max(p1, p2)), bmin = Mathf.Min(q0, Mathf.Min(q1, q2)), bmax = Mathf.Max(q0, Mathf.Max(q1, q2));
        return Mathf.Min(amax, bmax) - Mathf.Max(amin, bmin) < ChongMin;
    }

    static MeshRenderer[] AllRends() => Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
        .Where(r => r.enabled && r.GetComponent<MeshFilter>() && r.GetComponent<MeshFilter>().sharedMesh && !r.name.StartsWith("_")).ToArray();

    static readonly Dictionary<MeshRenderer, List<Vector3>> doi = new();   // hướng đã dời của từng renderer trong một lần Sua()
    static bool DaDoi(MeshRenderer r, Vector3 n, out Vector3 prev)
    {
        prev = Vector3.zero;
        if (!doi.TryGetValue(r, out var l)) return false;
        foreach (var v in l) if (Mathf.Abs(Vector3.Dot(v, n)) > 0.99f) { prev = v; return true; }
        return false;
    }

    static (int, int, int) Truc(Vector3 n)
    {
        if (n.x < -0.01f || (Mathf.Abs(n.x) <= 0.01f && (n.y < -0.01f || (Mathf.Abs(n.y) <= 0.01f && n.z < 0)))) n = -n;
        return (Mathf.RoundToInt(n.x * 20), Mathf.RoundToInt(n.y * 20), Mathf.RoundToInt(n.z * 20));
    }

    static float Vol(Renderer r) { var s = r.bounds.size; return Mathf.Max(s.x, 0.001f) * Mathf.Max(s.y, 0.001f) * Mathf.Max(s.z, 0.001f); }

    // ───── sửa
    static int FixCaps(List<Cap> caps, List<MeshRenderer> rs, StringBuilder log)
    {
        var moved = new HashSet<(int, int, int, int)>();   // renderer + trục đã dời trong lượt này
        var triMove = new Dictionary<int, Dictionary<int, Vector3>>();   // renderer → đỉnh → dịch (world)
        var triDel = new Dictionary<int, HashSet<(int, int)>>();          // renderer → (sub, ti) xoá
        var triCache = new Dictionary<(int, int), int[]>();   // [13/11] GetTriangles chép cả mảng chỉ số mỗi lần gọi → lấy một lần cho mỗi (renderer, submesh)
        int[] Tris(int ri, int sub) { if (!triCache.TryGetValue((ri, sub), out var a)) triCache[(ri, sub)] = a = rs[ri].GetComponent<MeshFilter>().sharedMesh.GetTriangles(sub); return a; }
        int n = 0;
        foreach (var c in caps)
        {
            var nk = (Mathf.RoundToInt(c.A.n.x * 20), Mathf.RoundToInt(c.A.n.y * 20), Mathf.RoundToInt(c.A.n.z * 20));
            if (c.A.r != c.B.r)
            {
                var ra = rs[c.A.r]; var rb = rs[c.B.r];
                var ax = Truc(c.A.n);
                bool ma = moved.Contains((c.A.r, ax.Item1, ax.Item2, ax.Item3)), mb = moved.Contains((c.B.r, ax.Item1, ax.Item2, ax.Item3));
                if (ma || mb) continue;   // một bên đã dời theo trục này trong lượt này (đã tách, hoặc cả hai cùng dời → để lượt sau)
                // bên nhỏ dời trước; renderer đã dời theo trục này (cùng hoặc ngược hướng) thì nhường bên kia — dời ngược lại sẽ triệt tiêu
                var cands = Vol(ra) <= Vol(rb) ? new[] { c.A.r, c.B.r } : new[] { c.B.r, c.A.r };
                int lose = -1; var dir = c.A.n;
                foreach (var ci in cands) if (!DaDoi(rs[ci], c.A.n, out _)) { lose = ci; break; }
                if (lose < 0) { lose = cands[0]; DaDoi(rs[lose], c.A.n, out var prev); dir = Vector3.Dot(prev, c.A.n) >= 0 ? c.A.n : -c.A.n; }   // cả hai đã dời: dời tiếp theo hướng cũ
                moved.Add((lose, ax.Item1, ax.Item2, ax.Item3));
                if (!doi.TryGetValue(rs[lose], out var ld)) doi[rs[lose]] = ld = new List<Vector3>();
                ld.Add(dir);
                rs[lose].transform.position += dir * Day;
                log.AppendLine($"  dời {Path(rs[lose].transform)}  {Day * 1000:0.0} mm ({dir.x:0.00},{dir.y:0.00},{dir.z:0.00})  ↔ {Path(rs[lose == c.A.r ? c.B.r : c.A.r].transform)}");
                n++;
            }
            else
            {
                var lose = c.A.area <= c.B.area ? c.A : c.B; var win = lose.ti == c.A.ti && lose.sub == c.A.sub ? c.B : c.A;
                var li = Tris(lose.r, lose.sub); var wi = Tris(win.r, win.sub);
                var lv = new[] { li[lose.ti], li[lose.ti + 1], li[lose.ti + 2] }; var wv = new[] { wi[win.ti], wi[win.ti + 1], wi[win.ti + 2] };
                if (lv.Intersect(wv).Count() == 3)
                {
                    if (!triDel.TryGetValue(lose.r, out var del)) triDel[lose.r] = del = new HashSet<(int, int)>();
                    del.Add((lose.sub, lose.ti));
                }
                else
                {
                    if (!triMove.TryGetValue(lose.r, out var mv)) triMove[lose.r] = mv = new Dictionary<int, Vector3>();
                    foreach (var vi in lv) if (!wv.Contains(vi)) mv[vi] = c.A.n * Day;
                }
            }
        }
        foreach (var ri in triMove.Keys.Union(triDel.Keys).Distinct())
        {
            var r = rs[ri]; var mf = r.GetComponent<MeshFilter>();
            var m = Object.Instantiate(mf.sharedMesh); m.name = mf.sharedMesh.name.Replace("(Clone)", "") + "_nhay";
            if (triMove.TryGetValue(ri, out var mv))
            {
                var v = m.vertices;
                foreach (var kv in mv) v[kv.Key] += r.transform.InverseTransformVector(kv.Value);
                m.vertices = v;
            }
            if (triDel.TryGetValue(ri, out var del))
                for (int s = 0; s < m.subMeshCount; s++)
                {
                    var ix = m.GetTriangles(s); var keep = new List<int>(ix.Length);
                    for (int i = 0; i + 2 < ix.Length; i += 3) if (!del.Contains((s, i))) { keep.Add(ix[i]); keep.Add(ix[i + 1]); keep.Add(ix[i + 2]); }
                    m.SetTriangles(keep, s);
                }
            m.RecalculateBounds();
            mf.sharedMesh = m;
            log.AppendLine($"  sửa mesh {Path(r.transform)}: dời {(mv?.Count ?? 0)} đỉnh, xoá {(triDel.TryGetValue(ri, out var dd) ? dd.Count : 0)} tam giác trùng");
            n++;
        }
        return n;
    }

    // trạng thái (ma trận, lưới) của mọi renderer tại một lần quét cả nhà
    static Dictionary<MeshRenderer, (Matrix4x4, Mesh)> ChupTrangThai(IList<MeshRenderer> rends)
    {
        var d = new Dictionary<MeshRenderer, (Matrix4x4, Mesh)>(rends.Count);
        foreach (var r in rends) if (r) d[r] = (r.transform.localToWorldMatrix, r.GetComponent<MeshFilter>().sharedMesh);
        return d;
    }
    static HashSet<MeshRenderer> DoiTu(Dictionary<MeshRenderer, (Matrix4x4, Mesh)> moc, IList<MeshRenderer> rends)
    {
        var h = new HashSet<MeshRenderer>();
        foreach (var r in rends)
        {
            if (!r) continue;
            if (!moc.TryGetValue(r, out var s) || s.Item2 != r.GetComponent<MeshFilter>().sharedMesh || !s.Item1.Equals(r.transform.localToWorldMatrix)) h.Add(r);
        }
        return h;
    }

    // gọi từ LocHouseBuilder sau rà soát, trước khi lưu scene
    // [19/11] tăng tốc (kết quả y như cũ): mọi cặp tìm thấy ở một lượt đều được FixCaps xử lý bằng cách dời/sửa ít nhất một bên.
    //  → cặp mà CẢ HAI renderer không đổi từ lượt quét trước thì lượt trước đã không chồng, giờ cũng không chồng.
    //  Nên từ lượt 2 chỉ cần tìm cặp có ít nhất một renderer vừa đổi (DoiTu). Lượt 1 vẫn quét đủ.
    public static void Sua()
    {
        var log = new StringBuilder("SỬA NHÁY (đẩy bên nhỏ ra trước 0,8 mm)\n"); doi.Clear(); boDem.Clear();
        int tong = 0;
        int truoc = int.MaxValue;
        var dh = System.Diagnostics.Stopwatch.StartNew();   // [13/11] ghi thời gian từng lượt
        var rends = AllRends();   // [19/11] sửa nháy không thêm/bớt renderer → lấy một lần
        Dictionary<MeshRenderer, (Matrix4x4, Mesh)> moc = null;
        List<Cap> chuaSua = null; List<MeshRenderer> rsChuaSua = null;   // lượt dừng giữa chừng (số cặp không giảm): các cặp này để nguyên
        for (int lan = 1; lan <= 8; lan++)
        {
            double t0 = dh.Elapsed.TotalSeconds;
            var chi = moc == null ? null : DoiTu(moc, rends);
            var caps = Find(null, rends, out var rs, chi);
            moc = ChupTrangThai(rends);
            double t1 = dh.Elapsed.TotalSeconds;
            log.AppendLine($"── Lượt {lan} cả nhà: {caps.Count} cặp tam giác   (quét {t1 - t0:0.0} s{(chi != null ? $", chỉ xét {chi.Count} renderer vừa đổi" : "")})");
            if (caps.Count == 0 || caps.Count >= truoc) { chuaSua = caps; rsChuaSua = rs; break; }
            truoc = caps.Count;
            tong += FixCaps(caps, rs, log);
            log.AppendLine($"   (sửa {dh.Elapsed.TotalSeconds - t1:0.0} s)");
        }
        log.AppendLine($"   [cả nhà xong: {dh.Elapsed.TotalSeconds:0.0} s]");
        // mỗi cửa ở tư thế còn lại (đang đóng → mở thử, đang mở → đóng thử)
        foreach (var d in Object.FindObjectsByType<LocDoor>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            var t = d.transform; var p0 = t.position; var r0 = t.rotation; var s0 = t.localScale; var hinge = t.TransformPoint(d.banLe);
            if (!TryBounds(t, out var b)) continue;
            PoseB(d, p0, r0, s0, hinge); TryBounds(t, out var b2); b.Encapsulate(b2); b.Expand(0.3f);
            for (int lan = 0; lan < 2; lan++)
            {
                var caps = Find(b, rends, out var rs);
                if (caps.Count == 0) break;
                log.AppendLine($"── {t.name} (tư thế còn lại) lượt {lan + 1}: {caps.Count} cặp");
                tong += FixCaps(caps, rs, log);
            }
            t.SetPositionAndRotation(p0, r0); t.localScale = s0;
        }
        log.AppendLine($"   [các cửa xong: {dh.Elapsed.TotalSeconds:0.0} s]");
        // còn lại = cặp có renderer đổi từ lượt quét cả nhà cuối + cặp của lượt dừng mà cả hai bên vẫn y nguyên
        var doiCuoi = DoiTu(moc, rends);
        int conLai = Find(null, rends, out _, doiCuoi).Count;
        if (chuaSua != null) foreach (var c in chuaSua) if (!doiCuoi.Contains(rsChuaSua[c.A.r]) && !doiCuoi.Contains(rsChuaSua[c.B.r])) conLai++;
        log.AppendLine($"\nCÒN LẠI cả nhà: {conLai} cặp tam giác   [tổng {dh.Elapsed.TotalSeconds:0.0} s]");
        boDem.Clear();
        System.IO.File.WriteAllText("Assets/LOC_House/BaoCao_SuaNhay.txt", log.ToString());
        Debug.Log($"[LOC] Sửa nháy: {tong} chỗ, còn {conLai} cặp — Assets/LOC_House/BaoCao_SuaNhay.txt");
    }

    static void PoseB(LocDoor d, Vector3 p0, Quaternion r0, Vector3 s0, Vector3 hinge)
    {
        var t = d.transform;
        if (d.truot != Vector3.zero) { t.position = p0 + (t.parent ? t.parent.TransformVector(d.truot) : d.truot); return; }
        if (d.gapX > 0) { t.localScale = new Vector3(s0.x * d.gapX, s0.y, s0.z); return; }
        var q = Quaternion.AngleAxis(d.goc, Vector3.up); t.SetPositionAndRotation(hinge + q * (p0 - hinge), q * r0);
    }

    // ───── menu: báo cáo + ảnh từng cửa
    [MenuItem("LOC/Rà nháy + chụp từng cửa")]
    public static void Run()
    {
        System.IO.Directory.CreateDirectory(Out);
        foreach (var f in System.IO.Directory.GetFiles(Out, "*.png")) System.IO.File.Delete(f);
        var rends = AllRends();
        var doors = Object.FindObjectsByType<LocDoor>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).OrderBy(d => Path(d.transform)).ToArray();
        var sb = new StringBuilder($"RÀ NHÁY — mặt đồng phẳng cùng hướng (lệch ≤ {LechMax * 1000:0.0} mm) chồng nhau ≥ {ChongMin * 1000:0} mm\n{doors.Length} cửa\n\n");

        var go = new GameObject("_CamCua"); var cam = go.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.05f, 0.06f, 0.09f);
        cam.fieldOfView = 60; cam.nearClipPlane = 0.02f; cam.farClipPlane = 40;
        var den = go.AddComponent<Light>(); den.type = LightType.Point; den.range = 3; den.intensity = 0.45f; den.color = new Color(1f, 0.95f, 0.85f);
        var rt = new RenderTexture(TW * COLS, TH * ROWS, 24);
        int loi = 0, idx = 0;
        try
        {
            foreach (var d in doors)
            {
                idx++;
                var t = d.transform; var p0 = t.position; var r0 = t.rotation; var s0 = t.localScale;
                var hinge = t.TransformPoint(d.banLe);
                void PA() { t.SetPositionAndRotation(p0, r0); t.localScale = s0; }
                void PB() => PoseB(d, p0, r0, s0, hinge);
                if (!TryBounds(t, out var ba)) continue;
                PB(); TryBounds(t, out var bb); PA();
                var bc = d.dungSanLaMo ? bb : ba;   // tư thế đóng

                string ten = $"{idx:00}_{Safe(t.name)}";
                sb.AppendLine($"── {ten}  ({d.ten})  [{Path(t.parent)}]");
                var region = ba; region.Encapsulate(bb); region.Expand(0.25f);
                int n = Report(region, rends, sb, d.dungSanLaMo ? "mở" : "đóng");
                PB(); n += Report(region, rends, sb, d.dungSanLaMo ? "đóng" : "mở"); PA();
                if (n == 0) sb.AppendLine("   OK"); else loi++;

                var u = bc.center - hinge; u.y = 0; float half = u.magnitude; var un = half > 0.01f ? u / half : t.right;
                var nrm = Vector3.Cross(un, Vector3.up).normalized;
                float y0 = bc.min.y, y1 = bc.max.y, ym = (y0 + y1) / 2;
                Vector3 H(float y) => new Vector3(hinge.x, y, hinge.z);
                Vector3 Lk(float y) { var l = hinge + un * half * 2; return new Vector3(l.x, y, l.z); }
                var c = new Vector3(bc.center.x, ym, bc.center.z);
                var views = new (Vector3 eye, Vector3 at)[]
                {
                    (c + nrm * 1.5f + Vector3.up * 0.2f, c),
                    (c - nrm * 1.5f + Vector3.up * 0.2f, c),
                    (H(ym) + nrm * 0.5f + un * 0.3f, H(ym)),
                    (H(ym) - nrm * 0.5f + un * 0.3f, H(ym)),
                    (H(y1 - 0.2f) + nrm * 0.45f + un * 0.25f, H(y1)),
                    (Lk(ym) + nrm * 0.5f - un * 0.3f, Lk(ym)),
                };
                RenderTexture.active = rt; GL.Clear(true, true, Color.black); RenderTexture.active = null;
                cam.targetTexture = rt;
                for (int pose = 0; pose < 2; pose++)
                {
                    if ((pose == 0) == d.dungSanLaMo) PB(); else PA();   // hàng trên: đóng, hàng dưới: mở
                    for (int v = 0; v < 6; v++)
                    {
                        int k = pose * 6 + v, col = k % COLS, row = k / COLS;
                        cam.rect = new Rect((float)col / COLS, 1f - (row + 1f) / ROWS, 1f / COLS, 1f / ROWS);
                        cam.transform.position = views[v].eye; cam.transform.LookAt(views[v].at);
                        cam.Render();
                    }
                }
                PA();
                cam.targetTexture = null; cam.rect = new Rect(0, 0, 1, 1);
                Save(rt, $"{Out}/{ten}.png");
            }
            foreach (var (nm, b) in new[] {
                ("CauThang_T1_T3", new Bounds(new Vector3(0.95f, 3.3f, 9.2f), new Vector3(2.2f, 7.2f, 3.9f))),
                ("CauThang_Ham", new Bounds(new Vector3(-0.85f, -1.1f, 17.0f), new Vector3(1.4f, 2.8f, 4.4f))) })
            {
                sb.AppendLine($"── {nm}");
                int n = Report(b, rends, sb, "");
                if (n == 0) sb.AppendLine("   OK"); else loi++;
            }
            var all = Find(null, rends, out var rsAll);
            sb.AppendLine($"\n── CẢ NHÀ: {all.Count} cặp tam giác");
            foreach (var g in all.GroupBy(c => (c.A.r, c.B.r)).OrderByDescending(g => g.Sum(c => Mathf.Min(c.A.area, c.B.area))).Take(80))
                sb.AppendLine($"   {Path(rsAll[g.Key.Item1].transform)}  ↔  {(g.Key.Item1 == g.Key.Item2 ? "(trong cùng model)" : Path(rsAll[g.Key.Item2].transform))}   {g.Count()} cặp");
        }
        finally { Object.DestroyImmediate(go); Object.DestroyImmediate(rt); }
        System.IO.File.WriteAllText("Assets/LOC_House/BaoCao_NhayCua.txt", sb.ToString());
        AssetDatabase.Refresh();
        Debug.Log($"[LOC] Rà nháy: {loi} chỗ có mặt chồng · ảnh {Out} · Assets/LOC_House/BaoCao_NhayCua.txt");
    }

    static int Report(Bounds region, IList<MeshRenderer> rends, StringBuilder sb, string tag)
    {
        var caps = Find(region, rends, out var rs);
        var groups = caps.GroupBy(c => c.A.r <= c.B.r ? (c.A.r, c.B.r) : (c.B.r, c.A.r)).ToList();
        foreach (var g in groups.OrderByDescending(g => g.Sum(c => Mathf.Min(c.A.area, c.B.area))))
            sb.AppendLine($"   [{tag}] {Path(rs[g.Key.Item1].transform)}  ↔  {(g.Key.Item1 == g.Key.Item2 ? "(trong cùng model)" : Path(rs[g.Key.Item2].transform))}   {g.Count()} cặp tam giác");
        return groups.Count;
    }

    static bool TryBounds(Transform t, out Bounds b)
    {
        b = default; bool any = false;
        foreach (var r in t.GetComponentsInChildren<Renderer>()) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
        return any;
    }

    static void Save(RenderTexture rt, string path)
    {
        RenderTexture.active = rt;
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
        System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
        RenderTexture.active = null; Object.DestroyImmediate(tex);
    }

    static string Safe(string s) => new string(s.Select(ch => char.IsLetterOrDigit(ch) || ch == '_' ? ch : '_').ToArray());

    static string Path(Transform t)
    {
        if (!t) return "";
        var parts = new List<string>();
        for (var x = t; x && parts.Count < 4; x = x.parent) parts.Insert(0, x.name);
        return string.Join("/", parts);
    }
}
