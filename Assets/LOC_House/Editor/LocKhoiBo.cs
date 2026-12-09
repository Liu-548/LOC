using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// [19/11] KHỐI BO CẠNH: thay lưới Cube / Cylinder mặc định (cạnh sắc, trông như hộp giấy) của các món dựng bằng khối
// (đồ trong tủ, kho cửa hàng, công tắc, lan can, thang hầm, quạt/mắc áo bản khối…) bằng lưới bo tròn cạnh.
// Lưới dựng theo đúng cỡ thật của vật (lossyScale) rồi chia ngược về toạ độ đơn vị → transform giữ nguyên scale như cũ,
// bounds/collider/rà soát không đổi. Bán kính bo = 25% cạnh ngắn nhất, tối đa 6 mm; bỏ qua vật mỏng < 2 mm và vật to > 1,2 m (tường, sàn).
// Lưới lưu ở Assets/LOC_House/Meshes_Bo (dùng chung 3 scene, giữ lại giữa các lần dựng để scene không phình).
public static class LocKhoiBo
{
    const string Dir = "Assets/LOC_House/Meshes_Bo";
    static readonly Dictionary<string, Mesh> cache = new();
    public static int dem;
    public static bool Tat;   // đặt true để dựng lại bằng khối sắc như cũ

    public static GameObject Bo(GameObject g)
    {
        if (Tat || !g) return g;
        var mf = g.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) return g;
        string ten = mf.sharedMesh.name; bool hop = ten == "Cube", tru = ten == "Cylinder";
        if (!hop && !tru) return g;
        var ls = g.transform.lossyScale; var s = new Vector3(Mathf.Abs(ls.x), Mathf.Abs(ls.y), Mathf.Abs(ls.z));
        // cỡ thật: Cube đơn vị 1 · Cylinder đơn vị: đường kính 1, cao 2
        var that = tru ? new Vector3(s.x, s.y * 2f, s.z) : s;
        float ngan = Mathf.Min(that.x, Mathf.Min(that.y, that.z)), dai = Mathf.Max(that.x, Mathf.Max(that.y, that.z));
        if (ngan < 0.002f || dai > 1.2f) return g;
        var q = new Vector3(Q(s.x), Q(s.y), Q(s.z));
        string key = (hop ? "B_" : "T_") + $"{q.x * 1e4:0}_{q.y * 1e4:0}_{q.z * 1e4:0}";
        if (!cache.TryGetValue(key, out var m) || !m)
        {
            string p = $"{Dir}/{key}.asset";
            m = AssetDatabase.LoadAssetAtPath<Mesh>(p);
            if (!m)
            {
                if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets/LOC_House", "Meshes_Bo");
                m = hop ? HopBo(q) : TruBo(q);
                m.name = key; AssetDatabase.CreateAsset(m, p);
            }
            cache[key] = m;
        }
        mf.sharedMesh = m; dem++;
        return g;
    }
    // bo mềm (đồ vải gấp, giày): bán kính tới 45% cạnh ngắn, tối đa `toiDa`; áp lên mọi khối hộp bất kể lưới hiện tại
    public static GameObject Mem(this GameObject g, float tiLe = 0.45f, float toiDa = 0.02f)
    {
        if (Tat || !g) return g;
        var mf = g.GetComponent<MeshFilter>(); if (!mf) return g;
        var ls = g.transform.lossyScale; var s = new Vector3(Q(Mathf.Abs(ls.x)), Q(Mathf.Abs(ls.y)), Q(Mathf.Abs(ls.z)));
        if (Mathf.Min(s.x, Mathf.Min(s.y, s.z)) < 0.002f) return g;
        string key = $"M{tiLe * 100:0}_{toiDa * 1000:0}_{s.x * 1e4:0}_{s.y * 1e4:0}_{s.z * 1e4:0}";
        if (!cache.TryGetValue(key, out var m) || !m)
        {
            string p = $"{Dir}/{key}.asset";
            m = AssetDatabase.LoadAssetAtPath<Mesh>(p);
            if (!m)
            {
                if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets/LOC_House", "Meshes_Bo");
                m = HopBo(s, Mathf.Min(toiDa, Mathf.Min(s.x, Mathf.Min(s.y, s.z)) * tiLe)); m.name = key; AssetDatabase.CreateAsset(m, p);
            }
            cache[key] = m;
        }
        mf.sharedMesh = m; dem++;
        return g;
    }
    static float Q(float v) => Mathf.Max(0.0005f, Mathf.Round(v * 2000f) / 2000f);   // lượng tử 0,5 mm

    // ── hộp bo: lưới 6 mặt, mỗi trục 6 mốc (mép, 2 mốc trong dải bo, …), đỉnh chiếu lên mặt bo quanh hộp lõi
    static Mesh HopBo(Vector3 s, float r = -1f)
    {
        var h = s * 0.5f; if (r < 0) r = Mathf.Min(0.006f, Mathf.Min(s.x, Mathf.Min(s.y, s.z)) * 0.25f);
        r = Mathf.Min(r, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.999f);
        var inner = new Vector3(h.x - r, h.y - r, h.z - r);
        float[] Moc(float hh) => new[] { -hh, -hh + r * 0.3f, -hh + r, hh - r, hh - r * 0.3f, hh };
        var V = new List<Vector3>(); var N = new List<Vector3>(); var U = new List<Vector2>(); var T = new List<int>();
        for (int ax = 0; ax < 3; ax++)
            for (int sg = -1; sg <= 1; sg += 2)
            {
                int a1 = (ax + 1) % 3, a2 = (ax + 2) % 3;
                var c1 = Moc(h[a1]); var c2 = Moc(h[a2]); int b0 = V.Count;
                for (int i = 0; i < 6; i++)
                    for (int j = 0; j < 6; j++)
                    {
                        var p = Vector3.zero; p[ax] = sg * h[ax]; p[a1] = c1[i]; p[a2] = c2[j];
                        var ic = new Vector3(Mathf.Clamp(p.x, -inner.x, inner.x), Mathf.Clamp(p.y, -inner.y, inner.y), Mathf.Clamp(p.z, -inner.z, inner.z));
                        var d = p - ic; Vector3 n; Vector3 v;
                        if (d.sqrMagnitude < 1e-12f) { n = Vector3.zero; n[ax] = sg; v = p; }
                        else { n = d.normalized; v = ic + n * r; }
                        V.Add(new Vector3(v.x / s.x, v.y / s.y, v.z / s.z));
                        N.Add(Vector3.Scale(n, s).normalized);
                        U.Add(new Vector2(v[a1], v[a2]));
                    }
                for (int i = 0; i < 5; i++)
                    for (int j = 0; j < 5; j++)
                    {
                        int a = b0 + i * 6 + j, b = a + 6, c = b + 1, d = a + 1;
                        // chiều quấn: pháp tuyến ra ngoài theo trục ax
                        bool lat = (sg > 0) == true;
                        if (lat) { T.Add(a); T.Add(b); T.Add(c); T.Add(a); T.Add(c); T.Add(d); }
                        else { T.Add(a); T.Add(c); T.Add(b); T.Add(a); T.Add(d); T.Add(c); }
                    }
            }
        var m = new Mesh(); m.SetVertices(V); m.SetNormals(N); m.SetUVs(0, U); m.SetTriangles(T, 0);
        SuaChieu(m); m.RecalculateBounds(); m.RecalculateTangents(); return m;
    }

    // ── trụ bo: 24 cạnh, mép trên/dưới bo 3 nấc; đơn vị như Cylinder Unity (y −1..1, bán kính 0,5)
    static Mesh TruBo(Vector3 s)
    {
        float R = Mathf.Min(s.x, s.z) * 0.5f, H = s.y; float r = Mathf.Min(0.004f, Mathf.Min(R, H) * 0.25f);
        var prof = new List<(float x, float y, float nx, float ny)> { (0, -H, 0, -1), (R - r, -H, 0, -1) };
        for (int k = 1; k <= 3; k++) { float a = -Mathf.PI / 2 + k * Mathf.PI / 6; prof.Add((R - r + r * Mathf.Cos(a), -H + r + r * Mathf.Sin(a), Mathf.Cos(a), Mathf.Sin(a))); }
        prof.Add((R, H - r, 1, 0));
        for (int k = 1; k <= 3; k++) { float a = k * Mathf.PI / 6; prof.Add((R - r + r * Mathf.Cos(a), H - r + r * Mathf.Sin(a), Mathf.Cos(a), Mathf.Sin(a))); }
        prof.Add((0, H, 0, 1));
        const int seg = 24;
        var V = new List<Vector3>(); var N = new List<Vector3>(); var U = new List<Vector2>(); var T = new List<int>();
        var sz = new Vector3(s.x, s.y, s.z); float kx = s.x / (2 * R), kz = s.z / (2 * R);
        for (int i = 0; i <= seg; i++)
        {
            float t = i * 2 * Mathf.PI / seg, c = Mathf.Cos(t), sn = Mathf.Sin(t);
            foreach (var p in prof)
            {
                var v = new Vector3(p.x * c * kx, p.y, p.x * sn * kz);
                V.Add(new Vector3(v.x / sz.x, v.y / sz.y, v.z / sz.z));
                N.Add(Vector3.Scale(new Vector3(p.nx * c, p.ny, p.nx * sn), sz).normalized);
                U.Add(new Vector2(t * R, v.y));
            }
        }
        int np = prof.Count;
        for (int i = 0; i < seg; i++)
            for (int k = 0; k < np - 1; k++)
            {
                int a = i * np + k, b = (i + 1) * np + k;
                T.Add(a); T.Add(a + 1); T.Add(b); T.Add(b); T.Add(a + 1); T.Add(b + 1);
            }
        var m = new Mesh(); m.SetVertices(V); m.SetNormals(N); m.SetUVs(0, U); m.SetTriangles(T, 0);
        SuaChieu(m); m.RecalculateBounds(); m.RecalculateTangents(); return m;
    }

    // đảm bảo mọi tam giác quay mặt theo pháp tuyến đỉnh (tránh mặt bị lật → nhìn xuyên)
    static void SuaChieu(Mesh m)
    {
        var v = m.vertices; var n = m.normals; var t = m.triangles;
        for (int i = 0; i < t.Length; i += 3)
        {
            var fn = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]);
            var avg = n[t[i]] + n[t[i + 1]] + n[t[i + 2]];
            if (Vector3.Dot(fn, avg) < 0) { (t[i + 1], t[i + 2]) = (t[i + 2], t[i + 1]); }
        }
        m.triangles = t;
    }
}
