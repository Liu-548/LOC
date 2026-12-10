using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

// [09/12] KẾT QUẢ KIỂM THỬ GHI SẴN — Dựng nhà không phải chạy lại các bước kiểm/tự sửa mỗi lần (không xoá các bước đó).
//  Bước kiểm trong Dựng nhà: ① rà soát vật thể (LocSceneAudit: kéo khỏi tường, thả chạm mặt đỡ, gỡ chồng lấn) + hầm sạch (HamSach),
//  ② rà lan can (chỉ báo cáo), ③ sửa nháy mặt đồng phẳng (LocNhayCua.Sua, ~100 s). ① và ③ trước đây cho kết quả hơi khác nhau mỗi lần dựng
//  (thứ tự duyệt vật không cố định) → vài món đổi chỗ, lệch vài mm.
//  Giờ: lần chạy kiểm thử ghi lại MỌI thay đổi của ①/③ (toạ độ/góc/tỉ lệ cục bộ từng vật, đỉnh lưới dời, tam giác trùng bị xoá)
//  vào KetQuaKiemThu/*.txt; các lần dựng sau áp thẳng kết quả đó → cả 3 đêm y hệt bản đã kiểm, không lệch giữa các lần dựng.
//  Tự chạy lại kiểm thử (và ghi kết quả mới) khi: chưa có file, dấu vân tay cả cảnh trước bước kiểm khác lúc ghi (thêm/bớt/dời bất kỳ vật nào,
//  kể cả vật mới — [10/12]), hoặc một vật/lưới trong file không còn khớp — không bao giờ áp kết quả cũ lên nhà đã đổi.
//  Bắt chạy lại: menu LOC → Dựng nhà LỘC + chạy lại kiểm thử (ghi kết quả mới).
public static partial class LocHouseBuilder
{
    const string KQ_THU_MUC = "Assets/LOC_House/Editor/KetQuaKiemThu";
    static string KqFile(string ten) => $"{KQ_THU_MUC}/{ten}.txt";
    static bool batChayKiemThu;
    static readonly CultureInfo IC = CultureInfo.InvariantCulture;

    [MenuItem("LOC/Dựng nhà LỘC + chạy lại kiểm thử (ghi kết quả mới)")]
    static void BuildChayKiemThu() { batChayKiemThu = true; try { Build(0); } finally { batChayKiemThu = false; } }

    // ───── chụp trạng thái cục bộ mọi vật trong scene (đường dẫn kèm #thứ tự khi trùng tên — cùng cách đặt tên với LocKeCanh)
    struct Trs { public Vector3 p; public Quaternion r; public Vector3 s; }
    static Trs LayTrs(Transform t) => new Trs { p = t.localPosition, r = t.localRotation, s = t.localScale };
    static bool Giong(Trs a, Trs b) =>
        a.p.x == b.p.x && a.p.y == b.p.y && a.p.z == b.p.z && a.r.x == b.r.x && a.r.y == b.r.y && a.r.z == b.r.z && a.r.w == b.r.w &&
        a.s.x == b.s.x && a.s.y == b.s.y && a.s.z == b.s.z;
    static bool GanGiong(Trs a, Trs b, float e = 2e-6f)
    {
        bool G(float x, float y) => Mathf.Abs(x - y) <= e * Mathf.Max(1f, Mathf.Abs(x));
        return G(a.p.x, b.p.x) && G(a.p.y, b.p.y) && G(a.p.z, b.p.z) && G(a.r.x, b.r.x) && G(a.r.y, b.r.y) && G(a.r.z, b.r.z) && G(a.r.w, b.r.w)
            && G(a.s.x, b.s.x) && G(a.s.y, b.s.y) && G(a.s.z, b.s.z);
    }

    static Dictionary<string, Transform> DuongDanCanh()
    {
        var d = new Dictionary<string, Transform>();
        void Di(Transform t, string dd)
        {
            d[dd] = t;
            var dem = new Dictionary<string, int>(); var tong = new Dictionary<string, int>();
            for (int i = 0; i < t.childCount; i++) { var n = t.GetChild(i).name; tong[n] = tong.TryGetValue(n, out var k) ? k + 1 : 1; }
            for (int i = 0; i < t.childCount; i++)
            {
                var c = t.GetChild(i); dem.TryGetValue(c.name, out var thu); dem[c.name] = thu + 1;
                Di(c, dd + "/" + (tong[c.name] > 1 ? $"{c.name}#{thu}" : c.name));
            }
        }
        var goc = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();
        var tongGoc = goc.GroupBy(g => g.name).ToDictionary(g => g.Key, g => g.Count()); var demGoc = new Dictionary<string, int>();
        foreach (var g in goc)
        {
            if ((g.hideFlags & HideFlags.DontSave) != 0) continue;
            demGoc.TryGetValue(g.name, out var thu); demGoc[g.name] = thu + 1;
            Di(g.transform, tongGoc[g.name] > 1 ? $"{g.name}#{thu}" : g.name);
        }
        return d;
    }
    static Dictionary<string, Trs> ChupTrs(Dictionary<string, Transform> d) => d.ToDictionary(kv => kv.Key, kv => LayTrs(kv.Value));

    // [10/12] dấu vân tay cả cảnh trước bước kiểm: mọi đường dẫn + toạ độ/góc/tỉ lệ cục bộ + lưới (tên, số đỉnh) + bật/tắt.
    //  Kết quả ghi sẵn chỉ áp khi dấu khớp — thêm/bớt/dời bất kỳ vật nào (kể cả vật mới chưa từng được kiểm) là chạy lại kiểm thử.
    static string DauCanh(Dictionary<string, Transform> d)
    {
        ulong h = 1469598103934665603UL;
        void Them(string s) { foreach (var ch in s) { h ^= ch; h *= 1099511628211UL; } h ^= 0xFF; h *= 1099511628211UL; }
        foreach (var kv in d)
        {
            var t = kv.Value; var mf = t.GetComponent<MeshFilter>(); var m = mf ? mf.sharedMesh : null;
            Them(kv.Key); Them(STrs(LayTrs(t))); Them(t.gameObject.activeSelf ? "1" : "0");
            if (m) Them(m.name + ":" + m.vertexCount);
        }
        return h.ToString("x16");
    }

    static string S(float f) => f.ToString("R", IC);
    static string STrs(Trs t) => string.Join(" ", new[] { t.p.x, t.p.y, t.p.z, t.r.x, t.r.y, t.r.z, t.r.w, t.s.x, t.s.y, t.s.z }.Select(S));
    static Trs DocTrs(string s)
    {
        var f = s.Split(' ').Select(x => float.Parse(x, IC)).ToArray();
        return new Trs { p = new Vector3(f[0], f[1], f[2]), r = new Quaternion(f[3], f[4], f[5], f[6]), s = new Vector3(f[7], f[8], f[9]) };
    }

    // ───── lưới (chỉ bước sửa nháy đổi lưới)
    static Dictionary<string, Mesh> ChupLuoi(Dictionary<string, Transform> d)
    {
        var m = new Dictionary<string, Mesh>();
        foreach (var kv in d) { var mf = kv.Value.GetComponent<MeshFilter>(); if (mf) m[kv.Key] = mf.sharedMesh; }
        return m;
    }
    static string DauLuoi(Mesh m)
    {
        int ti = 0; for (int s = 0; s < m.subMeshCount; s++) ti += (int)m.GetIndexCount(s);
        return $"{m.name.Replace('|', '_')}|{m.vertexCount}|{m.subMeshCount}|{ti}";
    }

    // ───── ghi: mọi vật đổi toạ độ/góc/tỉ lệ cục bộ + mọi lưới bị thay trong bước
    static void GhiKetQua(string ten, string moTa, Dictionary<string, Trs> truoc, Dictionary<string, Mesh> luoiTruoc, string dau)
    {
        var dd = DuongDanCanh();
        var sb = new StringBuilder($"# {moTa}\n# ghi lúc {System.DateTime.Now:dd/MM/yyyy HH:mm:ss} — tự sinh bởi Dựng nhà LỘC (LocHouseBuilder_KetQuaKiemThu.cs), đừng sửa tay\nDAU|{dau}\n");
        int nT = 0, nM = 0, nLech = 0;
        foreach (var kv in dd)
        {
            if (!truoc.TryGetValue(kv.Key, out var a)) { nLech++; continue; }
            var b = LayTrs(kv.Value);
            if (!Giong(a, b)) { sb.Append("T|").Append(kv.Key).Append('|').Append(STrs(a)).Append('|').Append(STrs(b)).Append('\n'); nT++; }
        }
        nLech += truoc.Keys.Count(k => !dd.ContainsKey(k));
        if (luoiTruoc != null)
            foreach (var kv in dd)
            {
                var mf = kv.Value.GetComponent<MeshFilter>(); if (!mf || !luoiTruoc.TryGetValue(kv.Key, out var goc) || mf.sharedMesh == goc || !goc || !mf.sharedMesh) continue;
                var moi = mf.sharedMesh;
                if (moi.vertexCount != goc.vertexCount || moi.subMeshCount != goc.subMeshCount) { nLech++; continue; }
                var lb = new StringBuilder(); var v0 = goc.vertices; var v1 = moi.vertices; bool ok = true;
                for (int i = 0; i < v0.Length; i++)
                    if (v0[i].x != v1[i].x || v0[i].y != v1[i].y || v0[i].z != v1[i].z)
                        lb.Append($"V|{i}|{S(v0[i].x)} {S(v0[i].y)} {S(v0[i].z)}|{S(v1[i].x)} {S(v1[i].y)} {S(v1[i].z)}\n");
                for (int s = 0; s < goc.subMeshCount && ok; s++)
                {
                    var o = goc.GetTriangles(s); var f = moi.GetTriangles(s); int j = 0;
                    for (int i = 0; i + 2 < o.Length; i += 3)
                    {
                        if (j + 2 < f.Length && o[i] == f[j] && o[i + 1] == f[j + 1] && o[i + 2] == f[j + 2]) { j += 3; continue; }
                        lb.Append($"D|{s}|{i}\n");
                    }
                    if (j != f.Length) ok = false;   // không phải chỉ xoá tam giác → không ghi được
                }
                if (!ok) { nLech++; continue; }
                sb.Append("M|").Append(kv.Key).Append('|').Append(DauLuoi(goc)).Append('|').Append(moi.name.Replace('|', '_')).Append('\n').Append(lb);
                nM++;
            }
        System.IO.Directory.CreateDirectory(KQ_THU_MUC);
        System.IO.File.WriteAllText(KqFile(ten), sb.ToString());
        System.IO.File.AppendAllText("Assets/LOC_House/BaoCao_KetQuaKiemThu.txt",
            $"{System.DateTime.Now:HH:mm:ss}  {ten}: CHẠY KIỂM THỬ, ghi {nT} vật đổi toạ độ, {nM} lưới sửa{(nLech > 0 ? $", {nLech} mục không ghi được (vật thêm/bớt trong bước, lưới đổi số đỉnh)" : "")}\n");
        if (nLech > 0) Debug.LogWarning($"[LOC] {ten}: {nLech} thay đổi không ghi được → lần dựng sau sẽ tự chạy lại kiểm thử bước này");
    }

    // ───── áp: đọc hết file → kiểm khớp TOÀN BỘ (vị trí trước kiểm, lưới gốc, từng đỉnh gốc) → mới áp. Lệch một mục là không áp gì, trả false.
    class BanLuoi { public MeshFilter mf; public string ten; public List<(int i, Vector3 truoc, Vector3 sau)> v = new(); public List<(int s, int i)> del = new(); }
    static bool ApKetQua(string ten)
    {
        const string log = "Assets/LOC_House/BaoCao_KetQuaKiemThu.txt";
        void Ghi(string s) => System.IO.File.AppendAllText(log, $"{System.DateTime.Now:HH:mm:ss}  {ten}: {s}\n");
        if (batChayKiemThu) { Ghi("bấm chạy lại kiểm thử"); return false; }
        if (!System.IO.File.Exists(KqFile(ten))) { Ghi("chưa có kết quả ghi sẵn → chạy kiểm thử"); return false; }
        var dd = DuongDanCanh();
        var trs = new List<(Transform t, Trs sau)>(); var luoi = new List<BanLuoi>();
        string loi = null, dauCan = DauCanh(dd); bool coDau = false;
        Vector3 V3(string x) { var a = x.Split(' '); return new Vector3(float.Parse(a[0], IC), float.Parse(a[1], IC), float.Parse(a[2], IC)); }
        foreach (var l in System.IO.File.ReadLines(KqFile(ten)))
        {
            if (loi != null) break;
            if (l.Length == 0 || l[0] == '#') continue;
            var p = l.Split('|');
            switch (p[0])
            {
                case "DAU": coDau = true; if (p[1] != dauCan) loi = "nhà đã khác lúc kiểm (code dựng đổi: thêm/bớt/dời vật)"; break;
                case "T":
                    if (!dd.TryGetValue(p[1], out var t)) { loi = "không thấy vật " + p[1]; break; }
                    if (!GanGiong(LayTrs(t), DocTrs(p[2]))) { loi = "vật đã khác lúc kiểm: " + p[1]; break; }
                    trs.Add((t, DocTrs(p[3]))); break;
                case "M":
                    var mf = dd.TryGetValue(p[1], out var tm) ? tm.GetComponent<MeshFilter>() : null;
                    if (!mf || !mf.sharedMesh) { loi = "không thấy lưới " + p[1]; break; }
                    if (DauLuoi(mf.sharedMesh) != string.Join("|", p[2], p[3], p[4], p[5])) { loi = "lưới đã khác lúc kiểm: " + p[1]; break; }
                    luoi.Add(new BanLuoi { mf = mf, ten = p[6] }); break;
                case "V": luoi[^1].v.Add((int.Parse(p[1], IC), V3(p[2]), V3(p[3]))); break;
                case "D": luoi[^1].del.Add((int.Parse(p[1], IC), int.Parse(p[2], IC))); break;
            }
        }
        if (loi == null && !coDau) loi = "file kết quả cũ chưa có dấu vân tay";
        if (loi == null)
            foreach (var b in luoi)
            {
                if (b.v.Count == 0) continue;
                var v = b.mf.sharedMesh.vertices;
                foreach (var (i, truoc, _) in b.v) if (i >= v.Length || (v[i] - truoc).sqrMagnitude > 1e-12f) { loi = "đỉnh lưới đã khác lúc kiểm: " + b.mf.name; break; }
                if (loi != null) break;
            }
        if (loi != null) { Ghi("KHÔNG KHỚP (" + loi + ") → chạy lại kiểm thử"); Debug.LogWarning($"[LOC] {ten}: kết quả ghi sẵn không khớp ({loi}) → chạy lại kiểm thử"); return false; }

        foreach (var (t, sau) in trs) { t.localPosition = sau.p; t.localRotation = sau.r; t.localScale = sau.s; }
        foreach (var b in luoi)
        {
            var m = Object.Instantiate(b.mf.sharedMesh); m.name = b.ten;
            if (b.v.Count > 0) { var v = m.vertices; foreach (var (i, _, sau) in b.v) v[i] = sau; m.vertices = v; }
            foreach (var s in b.del.Select(x => x.s).Distinct().ToList())
            {
                var bo = new HashSet<int>(b.del.Where(x => x.s == s).Select(x => x.i));
                var ix = m.GetTriangles(s); var giu = new List<int>(ix.Length);
                for (int i = 0; i + 2 < ix.Length; i += 3) if (!bo.Contains(i)) { giu.Add(ix[i]); giu.Add(ix[i + 1]); giu.Add(ix[i + 2]); }
                m.SetTriangles(giu, s);
            }
            m.RecalculateBounds();
            b.mf.sharedMesh = m;
        }
        Ghi($"áp kết quả ghi sẵn: {trs.Count} vật, {luoi.Count} lưới");
        return true;
    }

    // chạy một bước kiểm: có kết quả khớp thì áp, không thì chạy thật rồi ghi lại
    static void BuocKiemThu(string ten, string moTa, bool coLuoi, System.Action chay)
    {
        if (ApKetQua(ten)) return;
        var dd = DuongDanCanh();
        var truoc = ChupTrs(dd); var luoiTruoc = coLuoi ? ChupLuoi(dd) : null; var dau = DauCanh(dd);
        chay();
        GhiKetQua(ten, moTa, truoc, luoiTruoc, dau);
    }
}
