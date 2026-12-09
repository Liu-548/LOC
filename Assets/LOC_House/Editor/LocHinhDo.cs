using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// [19/11] HÌNH RIÊNG cho đồ trong tủ (LocDoTrongTu): thay khối trụ/hộp bằng lưới đúng dáng — bát có lòng + chân đế, đĩa có lòng,
// chai có vai + cổ, hũ phình, nồi có vành, nắp vung, sách có bìa + ruột giấy, thân/tay áo cắt theo dáng, móc áo uốn.
// Lưới tiện (Tien) dựng theo cỡ thật rồi chia về toạ độ của Cylinder Unity → giữ nguyên scale/bounds như khối cũ.
// Lưu chung ở Assets/LOC_House/Meshes_Bo.
public static class LocHinhDo
{
    const string Dir = "Assets/LOC_House/Meshes_Bo";
    static readonly Dictionary<string, Mesh> cache = new();
    public static Material Ruot;   // vật liệu ruột giấy sách (LocDoTrongTu gán)

    static Mesh Luu(string key, System.Func<Mesh> tao)
    {
        if (cache.TryGetValue(key, out var m) && m) return m;
        string p = $"{Dir}/{key}.asset";
        m = AssetDatabase.LoadAssetAtPath<Mesh>(p);
        if (!m)
        {
            if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets/LOC_House", "Meshes_Bo");
            m = tao(); m.name = key; AssetDatabase.CreateAsset(m, p);
        }
        return cache[key] = m;
    }
    static float Q(float v) => Mathf.Max(0.0005f, Mathf.Round(v * 2000f) / 2000f);
    static string K(Vector3 s) => $"{Q(s.x) * 1e4:0}_{Q(s.y) * 1e4:0}_{Q(s.z) * 1e4:0}";
    static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));

    // ── dáng tiện: (r = tỉ lệ bán kính 0..1, t = tỉ lệ chiều cao 0..1 từ đáy), đi từ trục ra rồi về trục
    static readonly Dictionary<string, Vector2[]> Dang = new()
    {
        ["bat"] = new Vector2[] { new(0, .10f), new(.36f, .10f), new(.37f, 0), new(.45f, 0), new(.46f, .10f), new(.62f, .28f), new(.80f, .55f), new(.94f, .84f), new(1f, 1f), new(.96f, 1f), new(.90f, .86f), new(.76f, .60f), new(.56f, .36f), new(.32f, .22f), new(0, .20f) },
        ["bat_up"] = new Vector2[] { new(0, .80f), new(.36f, .80f), new(.38f, .78f), new(.32f, .78f), new(.32f, .90f), new(.37f, 1f), new(.45f, 1f), new(.46f, .90f), new(.62f, .72f), new(.80f, .45f), new(.94f, .16f), new(1f, 0f), new(.96f, 0f), new(0, .02f) },
        ["dia"] = new Vector2[] { new(0, .15f), new(.48f, .15f), new(.50f, 0), new(.58f, 0), new(.62f, .30f), new(.88f, .70f), new(1f, 1f), new(.97f, 1f), new(.86f, .80f), new(.60f, .58f), new(0, .55f) },
        ["chai"] = new Vector2[] { new(0, 0), new(.92f, 0), new(1f, .03f), new(1f, .62f), new(.94f, .70f), new(.70f, .78f), new(.46f, .83f), new(.42f, .86f), new(.42f, .97f), new(.46f, .975f), new(.46f, 1f), new(0, 1f) },
        ["hu"] = new Vector2[] { new(0, 0), new(.78f, 0), new(.84f, .03f), new(.96f, .25f), new(1f, .50f), new(.95f, .76f), new(.80f, .92f), new(.76f, .95f), new(.80f, 1f), new(0, 1f) },
        ["noi"] = new Vector2[] { new(0, 0), new(.90f, 0), new(.96f, .04f), new(.97f, .88f), new(1f, .92f), new(1f, 1f), new(0, 1f) },
        ["vung"] = new Vector2[] { new(0, 0), new(1f, 0), new(1f, .18f), new(.94f, .40f), new(.72f, .74f), new(.36f, .94f), new(0, 1f) },
        ["nap"] = new Vector2[] { new(0, 0), new(.96f, 0), new(1f, .15f), new(1f, .80f), new(.94f, 1f), new(0, 1f) },
    };

    // g: GameObject Cylinder (scale như cũ). Đổi lưới sang dáng tiện `dang`.
    public static GameObject Tien(GameObject g, string dang)
    {
        if (!g || !Dang.ContainsKey(dang)) return g;
        var mf = g.GetComponent<MeshFilter>(); if (!mf) return g;
        var s = Abs(g.transform.lossyScale);
        mf.sharedMesh = Luu($"Tien_{dang}_{K(s)}", () => TaoTien(Dang[dang], s));
        return g;
    }
    static Mesh TaoTien(Vector2[] pr, Vector3 s)
    {
        float R = Mathf.Min(s.x, s.z) * 0.5f, H = s.y * 2f, kx = s.x / (2 * R), kz = s.z / (2 * R);
        const int seg = 28;
        // pháp tuyến 2D của từng đoạn, trung bình ở đỉnh khi góc gãy < 40°
        var V = new List<Vector3>(); var N = new List<Vector3>(); var U = new List<Vector2>(); var T = new List<int>();
        float dt = 0; for (int k = 0; k < pr.Length; k++) { var p0 = pr[k]; var p1 = pr[(k + 1) % pr.Length]; dt += p0.x * p1.y - p1.x * p0.y; }
        float chieu = dt >= 0 ? 1f : -1f;   // đi ngược kim: pháp tuyến bên phải hướng ra ngoài; thuận kim thì lật
        for (int k = 0; k < pr.Length - 1; k++)
        {
            var a = new Vector2(pr[k].x * R, pr[k].y * H - H / 2); var b = new Vector2(pr[k + 1].x * R, pr[k + 1].y * H - H / 2);
            var d = (b - a); if (d.sqrMagnitude < 1e-12f) continue;
            var n = new Vector2(d.y, -d.x).normalized * chieu;
            int b0 = V.Count;
            for (int i = 0; i <= seg; i++)
            {
                float t = i * 2 * Mathf.PI / seg, c = Mathf.Cos(t), sn = Mathf.Sin(t);
                foreach (var (p, uv) in new[] { (a, (float)k), (b, k + 1f) })
                {
                    var v = new Vector3(p.x * c * kx, p.y, p.x * sn * kz);
                    V.Add(new Vector3(v.x / s.x, v.y / s.y, v.z / s.z));
                    N.Add(Vector3.Scale(new Vector3(n.x * c, n.y, n.x * sn), s).normalized);
                    U.Add(new Vector2(t * R, p.y));
                }
            }
            for (int i = 0; i < seg; i++)
            {
                int q0 = b0 + i * 2, q1 = q0 + 2;
                T.Add(q0); T.Add(q0 + 1); T.Add(q1); T.Add(q1); T.Add(q0 + 1); T.Add(q1 + 1);
            }
        }
        var m = new Mesh(); m.SetVertices(V); m.SetNormals(N); m.SetUVs(0, U); m.SetTriangles(T, 0);
        LamMin(m); SuaChieu(m); m.RecalculateBounds(); m.RecalculateTangents(); return m;
    }
    // làm mịn pháp tuyến giữa các đoạn gần thẳng hàng (giữ cạnh gãy ở vành, đáy)
    static void LamMin(Mesh m)
    {
        var v = m.vertices; var n = m.normals; var map = new Dictionary<Vector3Int, List<int>>();
        for (int i = 0; i < v.Length; i++) { var k = Vector3Int.RoundToInt(v[i] * 100000f); if (!map.TryGetValue(k, out var l)) map[k] = l = new List<int>(); l.Add(i); }
        var n2 = (Vector3[])n.Clone();
        foreach (var l in map.Values)
            foreach (int i in l)
            {
                var sum = Vector3.zero;
                foreach (int j in l) if (Vector3.Dot(n[i], n[j]) > 0.77f) sum += n[j];
                n2[i] = sum.normalized;
            }
        m.normals = n2;
    }
    static void SuaChieu(Mesh m)
    {
        var v = m.vertices; var n = m.normals;
        for (int s = 0; s < m.subMeshCount; s++)
        {
            var t = m.GetTriangles(s);
            for (int i = 0; i < t.Length; i += 3)
            {
                var fn = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]);
                if (Vector3.Dot(fn, n[t[i]] + n[t[i + 1]] + n[t[i + 2]]) < 0) (t[i + 1], t[i + 2]) = (t[i + 2], t[i + 1]);
            }
            m.SetTriangles(t, s);
        }
    }

    // ── sách: g là Cube (scale = w, h, d). Bìa cứng 2 bên + gáy phía +z, ruột giấy lùi vào 3 mm. Submesh 0 = bìa, 1 = ruột.
    public static GameObject Sach(GameObject g)
    {
        var mf = g.GetComponent<MeshFilter>(); var mr = g.GetComponent<MeshRenderer>(); if (!mf || !mr) return g;
        var s = Abs(g.transform.lossyScale);
        if (Mathf.Min(s.x, Mathf.Min(s.y, s.z)) < 0.006f) return g;
        mf.sharedMesh = Luu($"Sach_{K(s)}", () => TaoSach(s));
        if (Ruot) mr.sharedMaterials = new[] { mr.sharedMaterial, Ruot };
        return g;
    }
    static Mesh TaoSach(Vector3 s)
    {
        var h = s * 0.5f; float c = Mathf.Min(0.0025f, s.x * 0.15f), lui = Mathf.Min(0.003f, s.y * 0.04f);
        var bia = new List<(Vector3 a, Vector3 b)> {
            (new Vector3(-h.x, -h.y, -h.z), new Vector3(-h.x + c, h.y, h.z)),
            (new Vector3(h.x - c, -h.y, -h.z), new Vector3(h.x, h.y, h.z)),
            (new Vector3(-h.x, -h.y, h.z - c), new Vector3(h.x, h.y, h.z)) };
        var ruot = (new Vector3(-h.x + c, -h.y + lui, -h.z + 0.001f), new Vector3(h.x - c, h.y - lui, h.z - c));
        var V = new List<Vector3>(); var N = new List<Vector3>(); var U = new List<Vector2>(); var T0 = new List<int>(); var T1 = new List<int>();
        foreach (var b in bia) Hop(b.a, b.b, s, V, N, U, T0);
        Hop(ruot.Item1, ruot.Item2, s, V, N, U, T1);
        // vạch trang trên mép ruột (rãnh mờ): 3 tấm mỏng sẫm hơn không cần — để ruột phẳng, texture giấy lo
        var m = new Mesh { subMeshCount = 2 }; m.SetVertices(V); m.SetNormals(N); m.SetUVs(0, U); m.SetTriangles(T0, 0); m.SetTriangles(T1, 1);
        SuaChieu(m); m.RecalculateBounds(); m.RecalculateTangents(); return m;
    }
    static void Hop(Vector3 a, Vector3 b, Vector3 s, List<Vector3> V, List<Vector3> N, List<Vector2> U, List<int> T)
    {
        for (int ax = 0; ax < 3; ax++)
            for (int sg = -1; sg <= 1; sg += 2)
            {
                int a1 = (ax + 1) % 3, a2 = (ax + 2) % 3, b0 = V.Count;
                var n = Vector3.zero; n[ax] = sg;
                for (int i = 0; i < 4; i++)
                {
                    var p = Vector3.zero; p[ax] = sg < 0 ? a[ax] : b[ax];
                    p[a1] = (i == 1 || i == 2) ? b[a1] : a[a1]; p[a2] = (i >= 2) ? b[a2] : a[a2];
                    V.Add(new Vector3(p.x / s.x, p.y / s.y, p.z / s.z)); N.Add(n); U.Add(new Vector2(p[a1], p[a2]) * 10f);
                }
                T.Add(b0); T.Add(b0 + 1); T.Add(b0 + 2); T.Add(b0); T.Add(b0 + 2); T.Add(b0 + 3);
            }
    }

    // ── tấm cắt theo đường bao (z, y) dày `day` theo x, tâm x = 0; dùng cho thân áo, tay áo, ống quần
    public static Mesh Tam(string key, Vector2[] bao, float day)
    {
        return Luu("Tam_" + key, () =>
        {
            var V = new List<Vector3>(); var N = new List<Vector3>(); var U = new List<Vector2>(); var T = new List<int>();
            var tri = EarClip(bao); float hx = day / 2;
            foreach (float sx in new[] { -1f, 1f })
            {
                int b0 = V.Count;
                foreach (var p in bao) { V.Add(new Vector3(sx * hx, p.y, p.x)); N.Add(new Vector3(sx, 0, 0)); U.Add(p * 4f); }
                for (int i = 0; i < tri.Count; i += 3) { T.Add(b0 + tri[i]); T.Add(b0 + tri[i + 1]); T.Add(b0 + tri[i + 2]); }
            }
            for (int i = 0; i < bao.Length; i++)   // mép: pháp tuyến ngang, bo nhẹ bằng cách chia đôi bề dày
            {
                var p = bao[i]; var q = bao[(i + 1) % bao.Length]; var d = (q - p).normalized; var n2 = new Vector3(0, -d.x, d.y);
                if (Signed(bao) < 0) n2 = -n2;
                int b0 = V.Count;
                foreach (var (x, nx) in new[] { (-hx, -0.6f), (0f, 0f), (hx, 0.6f) })
                {
                    var nn = (n2 + new Vector3(nx, 0, 0)).normalized;
                    float co = Mathf.Abs(nx) > 0 ? 0.0f : day * 0.25f;   // giữa mép phồng ra
                    V.Add(new Vector3(x, p.y, p.x) + n2 * co); N.Add(nn); U.Add(new Vector2(i, x));
                    V.Add(new Vector3(x, q.y, q.x) + n2 * co); N.Add(nn); U.Add(new Vector2(i + 1, x));
                }
                for (int k = 0; k < 2; k++) { int a = b0 + k * 2; T.Add(a); T.Add(a + 1); T.Add(a + 3); T.Add(a); T.Add(a + 3); T.Add(a + 2); }
            }
            var m = new Mesh(); m.SetVertices(V); m.SetNormals(N); m.SetUVs(0, U); m.SetTriangles(T, 0);
            SuaChieu(m); m.RecalculateBounds(); m.RecalculateTangents(); return m;
        });
    }
    static float Signed(Vector2[] p) { float a = 0; for (int i = 0; i < p.Length; i++) { var q = p[(i + 1) % p.Length]; a += p[i].x * q.y - q.x * p[i].y; } return a; }
    static List<int> EarClip(Vector2[] p)
    {
        var idx = new List<int>(); for (int i = 0; i < p.Length; i++) idx.Add(i);
        if (Signed(p) < 0) idx.Reverse();
        var T = new List<int>(); int guard = 0;
        while (idx.Count > 3 && guard++ < 1000)
        {
            bool cut = false;
            for (int i = 0; i < idx.Count; i++)
            {
                int a = idx[(i + idx.Count - 1) % idx.Count], b = idx[i], c = idx[(i + 1) % idx.Count];
                var A = p[a]; var B = p[b]; var C = p[c];
                if ((B.x - A.x) * (C.y - A.y) - (B.y - A.y) * (C.x - A.x) <= 0) continue;
                bool trong = false;
                foreach (int j in idx) { if (j == a || j == b || j == c) continue; if (TrongTG(p[j], A, B, C)) { trong = true; break; } }
                if (trong) continue;
                T.Add(a); T.Add(b); T.Add(c); idx.RemoveAt(i); cut = true; break;
            }
            if (!cut) break;
        }
        if (idx.Count == 3) { T.Add(idx[0]); T.Add(idx[1]); T.Add(idx[2]); }
        return T;
    }
    static bool TrongTG(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        float d1 = (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y), d2 = (p.x - c.x) * (b.y - c.y) - (b.x - c.x) * (p.y - c.y), d3 = (p.x - a.x) * (c.y - a.y) - (c.x - a.x) * (p.y - a.y);
        return !(((d1 < 0) || (d2 < 0) || (d3 < 0)) && ((d1 > 0) || (d2 > 0) || (d3 > 0)));
    }

    // ── ống tròn chạy theo đường gấp khúc (móc sắt)
    public static Mesh Ong(string key, Vector3[] pts, float r, int canh = 8)
    {
        return Luu("Ong_" + key, () =>
        {
            var V = new List<Vector3>(); var N = new List<Vector3>(); var U = new List<Vector2>(); var T = new List<int>();
            for (int i = 0; i < pts.Length; i++)
            {
                var d = (pts[Mathf.Min(i + 1, pts.Length - 1)] - pts[Mathf.Max(i - 1, 0)]).normalized;
                var n1 = Vector3.Cross(d, Mathf.Abs(d.x) < 0.9f ? Vector3.right : Vector3.up).normalized; var n2 = Vector3.Cross(d, n1);
                for (int k = 0; k <= canh; k++)
                {
                    float a = k * 2 * Mathf.PI / canh; var n = n1 * Mathf.Cos(a) + n2 * Mathf.Sin(a);
                    V.Add(pts[i] + n * r); N.Add(n); U.Add(new Vector2(k / (float)canh, i));
                }
            }
            for (int i = 0; i < pts.Length - 1; i++)
                for (int k = 0; k < canh; k++)
                {
                    int a = i * (canh + 1) + k, b = a + canh + 1;
                    T.Add(a); T.Add(b); T.Add(a + 1); T.Add(a + 1); T.Add(b); T.Add(b + 1);
                }
            var m = new Mesh(); m.SetVertices(V); m.SetNormals(N); m.SetUVs(0, U); m.SetTriangles(T, 0);
            SuaChieu(m); m.RecalculateBounds(); return m;
        });
    }
}
