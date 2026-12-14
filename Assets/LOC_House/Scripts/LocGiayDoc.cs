using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

// [14/12] Trang đọc giấy tờ — mỗi loại giấy một kiểu (bản vẽ duyệt: LOC_Nguon/Menu_GiayDoc_1412, Project claude/thiet-ke-menu-va-giay-doc-14-12.md).
//  · Texture giấy sinh bằng LOC_Nguon/Menu_GiayDoc_1412/tex.py + bua.py → Resources/LOC_Giay (mỗi ảnh có lề bóng đổ P = 40 px quanh tờ giấy).
//  · Nét chữ: Khôi = Charmonman · mẹ = Charm · bố = Patrick Hand · thầy = Dancing Script · sách in = Noto Serif.
//  · Trang chia đoạn theo dòng trống; đoạn toàn nghiêng ở đầu/cuối trang (lời tả, ý nghĩ của Khôi) đưa ra ngoài giấy làm chú thích.
//    Dòng toàn mực son (#B0302A) trên giấy dầu viết bằng nét thầy. <u> (mẹ gạch chân) → vạch son ở lề.
//  · Tự ngắt dòng (giữ thẻ màu/đậm/cỡ đúng ở mỗi dòng) để chữ ngồi đúng trên dòng kẻ in sẵn.
public static class LocGiayDoc
{
    const float P = 40f;
    const string SON = "#B0302A";

    class Kieu
    {
        public string tex; public float h; public string font; public int co; public Color muc;
        public float leT, leTr, leP; public float ke; public Color mauKe; public float xLe = -1; public float xoay;
        public bool tach = true, boNghieng, sach; public Color son; public bool coSon;
    }
    static Color C(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
    static readonly Dictionary<string, Kieu> K = new()
    {
        ["vo"] = new Kieu { tex = "Giay_Vo", h = 860, font = "khoi", co = 30, muc = C("#2C3E63"), leT = 84, leTr = 70, leP = 48, ke = 42, mauKe = C("#B9C4CF"), xLe = 62, xoay = -1.2f },
        ["vo_me"] = new Kieu { tex = "Giay_Vo", h = 860, font = "me", co = 28, muc = C("#2B3A5C"), leT = 84, leTr = 70, leP = 48, ke = 42, mauKe = C("#B9C4CF"), xLe = 62, xoay = 0.9f },
        ["so_me"] = new Kieu { tex = "Giay_SoMe", h = 860, font = "me", co = 28, muc = C("#2B3A5C"), leT = 82, leTr = 66, leP = 52, ke = 40, mauKe = C("#BFC3BE"), xLe = 66 },
        ["bo"] = new Kieu { tex = "Giay_SoBo", h = 860, font = "bo", co = 32, muc = C("#26304A"), leT = 88, leTr = 78, leP = 60, tach = false, boNghieng = true },
        ["sach"] = new Kieu { tex = "Giay_Sach", h = 880, font = "noto", co = 20, muc = C("#2A231C"), leT = 88, leTr = 92, leP = 60, tach = false, sach = true },
        ["dau"] = new Kieu { tex = "Giay_Dau", h = 700, font = "noto", co = 22, muc = C("#F0E2C4"), leT = 76, leTr = 66, leP = 76, xoay = 1f, coSon = true, son = C("#FF6E52") },
        ["do"] = new Kieu { tex = "Giay_Do", h = 880, font = "thay", co = 32, muc = C("#A0261F"), leT = 66, leTr = 66, leP = 56, xoay = -0.6f },
    };
    static readonly Color MAU_LE = C("#C89A93"), MAU_TA = C("#6E6456"), MAU_TA_DAU = C("#D9C7A4"), MAU_VACH = C("#9A3A30");

    // kiểu giấy theo món, theo trang (hết mảng thì lấy phần tử cuối)
    static readonly Dictionary<string, string[]> MON = new()
    {
        ["giay_loi_thay"] = new[] { "vo" },
        ["so_thu_chi_2002"] = new[] { "so_me" },
        ["so_cua_bo"] = new[] { "bo" },
        ["sach_gia_le"] = new[] { "sach" },
        ["giay_goi"] = new[] { "dau" },
        ["to_dan"] = new[] { "do" },
        ["giay_goi_cu"] = new[] { "dau" },
        ["loi_nhan_me"] = new[] { "vo_me" },
        ["van_khan"] = new[] { "do" },
    };

    // ───── tài nguyên
    static readonly Dictionary<string, Texture2D> tex = new();
    static Texture2D Tex(string n) { if (!tex.TryGetValue(n, out var t) || !t) tex[n] = t = Resources.Load<Texture2D>("LOC_Giay/" + n); return t; }
    static readonly Dictionary<string, Font> fonts = new();
    static Font F(string k)
    {
        if (k == "noto") return LocMenu.FontChu(0);
        if (k == "noto_i") return LocMenu.FontChu(1);
        if (k == "noto_b") return LocMenu.FontChu(2);
        if (fonts.TryGetValue(k, out var f) && f) return f;
        string ten = k switch { "khoi" => "Charmonman-Regular", "me" => "Charm-Regular", "thay" => "DancingScript-Regular", _ => "PatrickHand-Regular" };
        f = Resources.Load<Font>("LOC_Menu/" + ten);
        return fonts[k] = f ? f : LocMenu.FontChu(0);
    }
    static GUIStyle st;
    static GUIStyle S(string font, int co, Color mau, FontStyle fs = FontStyle.Normal)
    {
        st ??= new GUIStyle { richText = true, wordWrap = false, clipping = TextClipping.Overflow, padding = new RectOffset(), alignment = TextAnchor.UpperLeft };
        st.font = F(font); st.fontSize = co; st.normal.textColor = mau; st.fontStyle = fs;
        return st;
    }

    // ───── tách đoạn / dòng, giữ thẻ mở-đóng đúng trong từng phần
    static readonly Regex THE = new(@"^<(/?)(b|i|u|color|size)(=[^>]*)?>");
    static string Dong(List<string> mo) { var sb = new StringBuilder(); for (int i = mo.Count - 1; i >= 0; i--) sb.Append("</").Append(mo[i].Split('=')[0]).Append('>'); return sb.ToString(); }
    static string Mo(List<string> mo) { var sb = new StringBuilder(); foreach (var t in mo) sb.Append('<').Append(t).Append('>'); return sb.ToString(); }
    public static List<string> Tach(string s, string sep)
    {
        var ra = new List<string>(); var mo = new List<string>(); var cur = new StringBuilder();
        for (int i = 0; i < s.Length;)
        {
            if (string.CompareOrdinal(s, i, sep, 0, sep.Length) == 0)
            {
                int j = i + sep.Length; if (sep == "\n\n") while (j < s.Length && s[j] == '\n') j++;
                ra.Add(cur + Dong(mo)); cur.Clear().Append(Mo(mo)); i = j; continue;
            }
            var m = THE.Match(s.Substring(i, Mathf.Min(40, s.Length - i)));
            if (m.Success)
            {
                if (m.Groups[1].Length > 0) { if (mo.Count > 0) mo.RemoveAt(mo.Count - 1); }
                else mo.Add(m.Groups[2].Value + m.Groups[3].Value);
                cur.Append(m.Value); i += m.Length; continue;
            }
            cur.Append(s[i]); i++;
        }
        ra.Add(cur.ToString());
        if (sep == "\n\n") ra.RemoveAll(x => Tron(x).Trim().Length == 0);
        return ra;
    }
    static string Tron(string s) => Regex.Replace(s, "<[^>]+>", "");
    // cả đoạn nằm trong một thẻ <tag>…</tag> → trả nội dung + giá trị thẻ
    static bool BoVo(string s, string tag, out string trong, out string gt)
    {
        var m = Regex.Match(s.Trim(), $"^<{tag}(=[^>]*)?>(.*)</{tag}>$", RegexOptions.Singleline);
        trong = m.Success ? m.Groups[2].Value : null; gt = m.Success ? m.Groups[1].Value.TrimStart('=') : null;
        return m.Success && !trong.Contains("<" + tag);
    }

    // ngắt dòng theo bề rộng; thẻ đang mở được đóng cuối dòng và mở lại đầu dòng sau
    static List<string> Ngat(string s, GUIStyle g, float rong)
    {
        var ra = new List<string>(); var mo = new List<string>(); var dong = new StringBuilder();
        foreach (var tk in Regex.Split(s, @"(<[^>]+>| )"))
        {
            if (tk.Length == 0) continue;
            var m = THE.Match(tk);
            if (m.Success && m.Length == tk.Length)
            {
                if (m.Groups[2].Value == "u") continue;   // IMGUI không có gạch chân — vạch ở lề thay
                if (m.Groups[1].Length > 0) { if (mo.Count > 0) mo.RemoveAt(mo.Count - 1); } else mo.Add(m.Groups[2].Value + m.Groups[3].Value);
                dong.Append(tk); continue;
            }
            if (tk == " ") { dong.Append(' '); continue; }
            var thu = dong + tk + Dong(mo);
            if (Tron(dong.ToString()).Trim().Length > 0 && g.CalcSize(new GUIContent(thu)).x > rong)
            {
                // thẻ vừa mở ngay trước từ này đã nằm trong `dong` → đóng ở dòng trên, mở lại ở dòng dưới
                ra.Add(dong.ToString().TrimEnd() + Dong(mo)); dong.Clear().Append(Mo(mo));
            }
            dong.Append(tk);
        }
        ra.Add(dong.ToString());
        return ra;
    }

    struct Ve { public float y; public string chu; public string font; public int co; public Color mau; public float x; public bool vach, bong; public float cao; }

    // dàn trang: trả về các dòng cần vẽ (toạ độ trong khung giấy), y cuối; tỉ lệ chữ f co lại khi tràn
    static List<Ve> Dan(Kieu k, List<string> khoi, float rong, float f, out float yCuoi)
    {
        var ra = new List<Ve>(); float y = k.sach ? k.leT + 18 : k.leT;
        int co = Mathf.RoundToInt(k.co * f); float lh = k.ke > 0 ? k.ke * f : 0;
        foreach (var kh in khoi)
        {
            foreach (var dongGoc in Tach(kh, "\n"))
            {
                if (Tron(dongGoc).Trim().Length == 0) { y += lh > 0 ? lh : co * 1.1f; continue; }
                string t = dongGoc, font = k.font; int c = co; Color mau = k.muc;
                if (k.tach && BoVo(t, "i", out var ta, out _)) { t = ta; font = "noto_i"; c = Mathf.Max(16, co - 7); mau = k.tex == "Giay_Dau" ? MAU_TA_DAU : MAU_TA; }
                else if (k.coSon && BoVo(t, "color", out var son, out var gt) && gt.ToUpper() == SON) { t = son.Replace("<b>", "").Replace("</b>", ""); font = "thay"; c = Mathf.RoundToInt(co * 1.9f); mau = k.son; }
                if (k.boNghieng) t = t.Replace("<i>", "").Replace("</i>", "");
                if (k.coSon) t = t.Replace(SON, "#" + ColorUtility.ToHtmlStringRGB(k.son));
                bool vach = t.Contains("<u>");
                var g = S(font, c, mau);
                float lhF = g.font ? g.font.lineHeight * c / Mathf.Max(1, g.font.fontSize) : c * 1.3f;
                float buoc = lh > 0 ? Mathf.Max(1, Mathf.Ceil(c * 1.05f / lh)) * lh : lhF;   // dòng kẻ: chữ thường chiếm đúng một dòng
                float y0 = y;
                foreach (var d in Ngat(t, g, rong))
                {
                    ra.Add(new Ve { y = y, chu = d, font = font, co = c, mau = mau, cao = buoc, bong = font == "thay" && k.coSon });
                    y += buoc;
                }
                if (vach) ra.Add(new Ve { y = y0, vach = true, cao = y - y0 });
            }
            y += lh > 0 ? lh : co * 0.7f;
        }
        yCuoi = y;
        return ra;
    }

    // ───── vẽ một trang (gọi trong OnGUI, GUI.matrix đã co theo 1080p). cx, cy = tâm tờ giấy. Trả về đáy vùng đã vẽ (để đặt chú thích/phím).
    public static float VeTrang(LocVatPham v, int trangI, float cx, float cy)
    {
        if (!v.DocDuoc) return VeThe(v.ten, v.trang != null && v.trang.Length > 0 ? v.chuaDoc : v.ghiChu, cx, cy);
        if (v.id == "giay_niem") return VeBua(v, cx, cy);
        var ds = MON.TryGetValue(v.id, out var a) ? a : new[] { "vo" };
        var k = K[ds[Mathf.Min(trangI, ds.Length - 1)]];
        var t = Tex(k.tex); if (!t) return VeThe(v.ten, Tron(v.trang[trangI]), cx, cy);

        // tách lời tả ở đầu / cuối trang → chú thích ngay dưới tên món, PHÍA TRÊN tờ giấy (phụ đề độc thoại nằm ở đáy màn hình, tránh đè nhau)
        var khoi = Tach(v.trang[trangI], "\n\n"); var chuThich = new List<string>();
        if (k.tach)
        {
            while (khoi.Count > 1 && BoVo(khoi[0], "i", out var x, out _)) { chuThich.Add(x); khoi.RemoveAt(0); }
            var duoi = new List<string>();
            while (khoi.Count > 1 && BoVo(khoi[^1], "i", out var x, out _)) { duoi.Insert(0, x); khoi.RemoveAt(khoi.Count - 1); }
            chuThich.AddRange(duoi);
        }
        var gt = S("noto_i", 20, C("#C9C1B2")); gt.alignment = TextAnchor.UpperCenter; gt.wordWrap = true;
        float yc0 = 66, yt = yc0;
        foreach (var x in chuThich) { GUI.Label(new Rect(cx - 420, yt, 840, 60), x, gt); yt += gt.CalcHeight(new GUIContent(x), 840) + 2; }
        gt.alignment = TextAnchor.UpperLeft; gt.wordWrap = false;
        float top = chuThich.Count > 0 ? yt + 12 : cy - k.h / 2;
        float ph = Mathf.Min(k.h, 925 - top);   // có chú thích thì tờ giấy thấp xuống và ngắn lại, đáy không quá 925
        cy = top + ph / 2;
        float s = ph / (t.height - 2 * P), tw = t.width * s, th = t.height * s, pw = tw - 2 * P * s;
        var giay = new Rect(cx - pw / 2, cy - ph / 2, pw, ph);
        float rong = pw - k.leTr - k.leP, day = ph - (k.sach ? 80 : 50);
        List<Ve> ve = null; float yc = 0;
        for (float f = 1f; f >= 0.7f; f -= 0.06f) { ve = Dan(k, khoi, rong, f, out yc); if (yc <= day) break; }   // tràn → co chữ

        var m0 = GUI.matrix;
        if (k.xoay != 0) GUIUtility.RotateAroundPivot(k.xoay, new Vector2(cx, cy) * m0.m00);
        GUI.DrawTexture(new Rect(cx - tw / 2, cy - th / 2, tw, th), t);
        if (k.ke > 0)   // dòng kẻ in sẵn + lề đỏ
        {
            GUI.color = k.mauKe;
            for (float y = k.leT + k.ke; y < ph - 24; y += k.ke) GUI.DrawTexture(new Rect(giay.x + 4, giay.y + y, pw - 8, 1), Texture2D.whiteTexture);
            if (k.xLe > 0) { GUI.color = MAU_LE; GUI.DrawTexture(new Rect(giay.x + k.xLe, giay.y, 2, ph), Texture2D.whiteTexture); }
            GUI.color = Color.white;
        }
        if (k.sach)
        {
            var gh = S("noto", 13, C("#6A5E50")); gh.alignment = TextAnchor.MiddleCenter;
            GUI.Label(new Rect(giay.x, giay.y + 34, pw, 24), "G I A    L Ễ    P H Ổ    T H Ô N G", gh);
            GUI.color = C("#9A8E7C"); GUI.DrawTexture(new Rect(giay.x + k.leTr, giay.y + 60, rong, 1), Texture2D.whiteTexture); GUI.color = Color.white;
            GUI.Label(new Rect(giay.x, giay.yMax - 58, pw, 24), $"— {41 + trangI} —", gh);
            gh.alignment = TextAnchor.UpperLeft;
        }
        foreach (var d in ve)
        {
            if (d.vach) { GUI.color = MAU_VACH; GUI.DrawTexture(new Rect(giay.x + k.leTr - 24, giay.y + d.y + 6, 3, d.cao - 10), Texture2D.whiteTexture); GUI.color = Color.white; continue; }
            var g = S(d.font, d.co, d.mau);
            // chân chữ ngồi trên dòng kẻ: đáy ô dòng − (lineHeight − ascent) − 6
            float asc = g.font ? g.font.ascent * d.co / Mathf.Max(1, g.font.fontSize) : d.co;
            float lhF = g.font ? g.font.lineHeight * d.co / Mathf.Max(1, g.font.fontSize) : d.co * 1.3f;
            float y = k.ke > 0 ? giay.y + d.y + d.cao - 7 - asc : giay.y + d.y + (d.cao - lhF) / 2;
            if (d.bong)   // chữ son nét mảnh trên giấy dầu nâu: viền tối cho đọc được
            {
                var g2 = S(d.font, d.co, new Color(0.12f, 0.06f, 0.03f, 0.75f));
                GUI.Label(new Rect(giay.x + k.leTr + 1.5f, y + 1.5f, rong + 40, lhF + 4), d.chu, g2);
                g = S(d.font, d.co, d.mau);
            }
            GUI.Label(new Rect(giay.x + k.leTr, y, rong + 40, lhF + 4), d.chu, g);
        }
        GUI.matrix = m0;

        return giay.yMax;
    }

    // tên món, chữ hoa nhỏ phía trên tờ giấy
    public static void VeTen(string ten, float cx, float y)
    {
        var g = S("noto_b", 21, C("#D8CFBF")); g.alignment = TextAnchor.MiddleCenter;   // đầu mục rõ (vd GIẤY GÓI NĂM 1996 / 2002)
        GUI.Label(new Rect(cx - 400, y - 16, 800, 32), ten.ToUpper(), g); g.alignment = TextAnchor.UpperLeft;
    }

    // lá bùa: không có trang — giấy bùa + tên + mô tả bên cạnh
    static float VeBua(LocVatPham v, float cx, float cy)
    {
        var t = Tex("Giay_Bua"); float h = 760, s = h / (t ? t.height - 2 * P : 1), tw = t ? t.width * s : 0, th = t ? t.height * s : 0;
        var m0 = GUI.matrix; GUIUtility.RotateAroundPivot(-2f, new Vector2(cx - 260, cy) * m0.m00);
        if (t) GUI.DrawTexture(new Rect(cx - 260 - tw / 2, cy - th / 2, tw, th), t);
        GUI.matrix = m0;
        float x = cx - 60;
        var g = S("noto_b", 34, C("#E6DCC8")); GUI.Label(new Rect(x, cy - 100, 600, 50), Hoa(v.ten), g);
        GUI.color = C(SON); GUI.DrawTexture(new Rect(x, cy - 44, 60, 3), Texture2D.whiteTexture); GUI.color = Color.white;
        g = S("noto_i", 24, C("#B8AE9C")); g.wordWrap = true; GUI.Label(new Rect(x, cy - 20, 540, 200), v.ghiChu, g); g.wordWrap = false;
        return cy + h / 2 + 20;
    }

    // đồ vật thường / chưa đọc được: thẻ tối, vạch son bên trái
    public static float VeThe(string ten, string ghi, float cx, float cy)
    {
        float w = 660, h = 250, x0 = cx - w / 2, y0 = cy - h / 2;
        GUI.color = C("#5E574C"); GUI.DrawTexture(new Rect(x0 - 1, y0 - 1, w + 2, h + 2), Texture2D.whiteTexture);
        GUI.color = new Color(0.08f, 0.07f, 0.06f, 0.95f); GUI.DrawTexture(new Rect(x0, y0, w, h), Texture2D.whiteTexture);
        GUI.color = C(SON); GUI.DrawTexture(new Rect(x0, y0, 6, h), Texture2D.whiteTexture); GUI.color = Color.white;
        var g = S("noto_b", 34, C("#E6DCC8")); GUI.Label(new Rect(x0 + 44, y0 + 36, w - 80, 50), Hoa(ten), g);
        g = S("noto_i", 24, C("#B8AE9C")); g.wordWrap = true; GUI.Label(new Rect(x0 + 44, y0 + 100, w - 88, h - 110), ghi, g); g.wordWrap = false;
        return y0 + h + 20;
    }
    static string Hoa(string s) => string.IsNullOrEmpty(s) ? "" : char.ToUpper(s[0]) + s.Substring(1);
}
