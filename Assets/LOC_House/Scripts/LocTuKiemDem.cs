#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

// [19/11] TỰ KIỂM THEO ĐÊM (menu LOC → Tự kiểm Đêm 1/2/3 (Play)): công cụ kiểm thử, KHÔNG phải gameplay.
//  Mỗi bài vào thẳng một đêm (Đêm 1 từ đầu game, Đêm 2/3 như "Chọn đêm"), tự tua mọi hội thoại, rồi:
//   1. RÀ VẬT — mọi vật bấm E được trong đêm: tìm chỗ người chơi đứng được (đứng/ngồi) với tới ≤ 2,6 m và tâm ngắm trúng nó,
//      chụp đúng tầm mắt, đo độ sáng / cỡ trên màn hình / bị che → LOC_KiemTra/DemN/RaVat/ (ảnh + RaVat.tsv).
//      Lúc rà: tắt cốt truyện, Nhím, ma để không kích sự kiện theo vị trí; xong trả người chơi về chỗ cũ.
//   2. CHƠI ĐÊM — lặp: lấy việc đang mở ưu tiên cao nhất trong bảng gợi ý (đúng như nút [H]) → đi tới, nhìn, nhấn E như người chơi
//      (tia ngắm thật, mở ngăn/cánh chứa nó trước) → chờ việc xong. Báo LỖI khi: một việc làm 3 lần không xong, không còn việc nào mở
//      mà đêm chưa hết, bị khoá điều khiển quá lâu, không tìm được chỗ đứng để bấm vật (vật không lấy được).
//  Kết quả: LOC_KiemTra/DemN/log.txt. Đêm 3 chọn [F] Xé giấy niêm (Good) ở chỗ rẽ cuối.
public class LocTuKiemDem : MonoBehaviour
{
    const string KEY = "LOC_TuKiemDem", KEY_NOI = "LOC_TuKiemNoiMach";
    public int dem;
    // [08/12] chơi thử nối mạch: Đêm 1 → giấc mơ → Đêm 2 → Đêm 3 → kết trong MỘT lần Play, bỏ rà vật, chụp ảnh ngay trước mỗi lần bấm E
    public bool noiMach; int buoc; bool dangMoTruoc; float tMo, tAnhMo; int nAnhMo;
    string Ten(string s) => $"{dem}_{++buoc:000}_{Safe(s)}";
    string dir;
    readonly System.Text.StringBuilder sb = new();
    float t0; int loi, canh;
    static readonly BindingFlags F = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance;
    static object Lay(object o, string ten) => o?.GetType().GetField(ten, F)?.GetValue(o);
    static void Dat(object o, string ten, object v) => o?.GetType().GetField(ten, F)?.SetValue(o, v);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bat()
    {
        int d = UnityEditor.EditorPrefs.GetInt(KEY, 0); if (d <= 0) return;
        UnityEditor.EditorPrefs.SetInt(KEY, 0);
        bool noi = UnityEditor.EditorPrefs.GetBool(KEY_NOI, false); UnityEditor.EditorPrefs.SetBool(KEY_NOI, false);
        var g = new GameObject("_TuKiemDem"); DontDestroyOnLoad(g); var k = g.AddComponent<LocTuKiemDem>(); k.dem = d; k.noiMach = noi;
    }
    [UnityEditor.MenuItem("LOC/Tự kiểm Đêm 1 (Play)")] static void M1() => Chay(1);
    [UnityEditor.MenuItem("LOC/Tự kiểm Đêm 2 (Play)")] static void M2() => Chay(2);
    [UnityEditor.MenuItem("LOC/Tự kiểm Đêm 3 (Play)")] static void M3() => Chay(3);
    [UnityEditor.MenuItem("LOC/Chơi thử 3 đêm + giấc mơ, chụp từng việc (Play)")] static void M4() { if (UnityEditor.EditorApplication.isPlaying) return; UnityEditor.EditorPrefs.SetBool(KEY_NOI, true); Chay(1); }
    [UnityEditor.MenuItem("LOC/Chơi thử từ Đêm 3, chụp từng việc (Play)")] static void M5() { if (UnityEditor.EditorApplication.isPlaying) return; UnityEditor.EditorPrefs.SetBool(KEY_NOI, true); Chay(3); }
    static void Chay(int d) { if (UnityEditor.EditorApplication.isPlaying) return; UnityEditor.EditorPrefs.SetInt(KEY, d); UnityEditor.EditorApplication.isPlaying = true; }

    // ───── ghi log
    void G(string s) { sb.AppendLine($"{Time.time - t0,7:F1}s  {s}"); try { System.IO.File.WriteAllText(dir + "log.txt", sb.ToString()); } catch { } }
    void Loi(string s) { loi++; G("  LỖI  " + s); }
    void Canh(string s) { canh++; G("  CẢNH BÁO  " + s); }
    IEnumerator Cho(float s) { for (float t = 0; t < s; t += Time.deltaTime) { LocMiniGame.BoQua(); yield return null; } }

    LocFirstPerson fpC;
    LocFirstPerson Fp { get { if (!fpC) fpC = FindAnyObjectByType<LocFirstPerson>(); return fpC; } }
    static T Tim<T>(System.Func<T, bool> dk) where T : Object { foreach (var x in FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (dk(x)) return x; return null; }
    static LocVatPham V(string id) => Tim<LocVatPham>(v => v.id == id);
    static LocViec Viec(string id) => Tim<LocViec>(v => v.id == id);
    static LocTuongTacMG MG(string id) => Tim<LocTuongTacMG>(v => v.id == id);
    static bool DangKet => LocCotTruyen.I && LocCotTruyen.I.DangKet;
    static bool CtDangCanh => LocCotTruyen.I && Lay(LocCotTruyen.I, "dangCanh") is bool b && b;
    bool TuDo => Fp && !CtDangCanh && !LocFirstPerson.khoa && !LocTui.Mo && !LocNhim.dangCanh && !LocMenu.DangChe && LocFirstPerson.den < 0.5f && !LocGiacMo.dangMo && LocMiniGame.hienTai == null;

    // ═════════════════════════ chạy
    IEnumerator Start()
    {
        dir = noiMach ? "LOC_KiemTra/ChoiThu3Dem/" : $"LOC_KiemTra/Dem{dem}/";
        System.IO.Directory.CreateDirectory(dir + "RaVat");
        foreach (var f in System.IO.Directory.GetFiles(dir + "RaVat")) try { System.IO.File.Delete(f); } catch { }
        foreach (var f in System.IO.Directory.GetFiles(dir, "*.png")) try { System.IO.File.Delete(f); } catch { }
        UnityEditor.PlayerSettings.runInBackground = true;
        yield return new WaitForSeconds(1f);
        t0 = Time.time; G($"TỰ KIỂM ĐÊM {dem} — {System.DateTime.Now:dd/MM HH:mm}");
        LocFirstPerson.tuTua = true;
        LocGiacMo.bot = LocGiacMo.Bot.Ne;   // Đêm 2: giấc mơ máy tự né
        typeof(LocMenu).GetMethod("Vao", F).Invoke(null, new object[] { dem, null, null });
        yield return new WaitForSeconds(2f);
        float a = Time.time;
        while (Time.time - a < 40f && !(LocCotTruyen.I && LocMa.dem == dem && Fp)) yield return null;
        if (!LocCotTruyen.I || LocMa.dem != dem) { Loi("không vào được Đêm " + dem); yield return Ket(); yield break; }
        if (dem == 1)
        {
            a = Time.time; while (Time.time - a < 150f && (LocXeBuyt.dangChay || !LocTui.Co("d1_mo_dau"))) yield return null;
            G(LocTui.Co("d1_mo_dau") ? "ok: xong xe buýt mở đầu, đứng trước cổng" : "  LỖI  chưa xong đoạn xe buýt sau 150 s");
        }
        a = Time.time; while (Time.time - a < 60f && !TuDo) { DongTuiNeuKhongDoc(); yield return null; }
        if (!TuDo) Loi("đầu đêm: chưa trả điều khiển sau 60 s");
        else G($"ok: đầu Đêm {dem} trả điều khiển ({Time.time - a:0.0} s)");

        if (noiMach) yield return Chup(Ten("dau_dem_1")); else yield return RaVat();
        yield return ChoiDem();
        yield return Ket();
    }

    IEnumerator Ket()
    {
        G($"════ XONG Đêm {dem} — {(loi == 0 ? "KHÔNG LỖI" : loi + " LỖI")}, {canh} cảnh báo");
        LocFirstPerson.tuTua = false; LocGiacMo.bot = LocGiacMo.Bot.Khong;
        Debug.Log($"[LOC] Tự kiểm Đêm {dem}: {loi} lỗi, {canh} cảnh báo → {dir}log.txt");
        yield return new WaitForSeconds(1f);
        UnityEditor.EditorApplication.isPlaying = false;
    }

    void DongTuiNeuKhongDoc() { if (LocTui.Mo && LocTui.I) LocTui.I.DatChe(0); }

    // ═════════════════════════ CHƠI ĐÊM theo bảng gợi ý
    IEnumerator ChoiDem()
    {
        G("════ CHƠI ĐÊM " + dem + " (theo thứ tự bảng gợi ý — như nút [H])");
        var ct = LocCotTruyen.I;
        G("bảng việc Đêm " + dem + ": " + string.Join(" · ", ct.DanhSachViec().Where(x => x.dem == dem).OrderBy(x => (x.batBuoc ? 0 : 1, x.thuTu)).Select(x => x.id + (x.batBuoc ? "" : "(tuỳ chọn)"))));
        string truoc = null; int lap = 0; float tNull = 0f, tKhoa = 0f, tBat = Time.time;
        var daLam = new List<string>();
        while (Time.time - tBat < 1500f)
        {
            if (LocMa.dem != dem)
            {
                G($"ok: HẾT Đêm {dem} → sang Đêm {LocMa.dem} sau {Time.time - tBat:0} s · đã làm: {string.Join(", ", daLam)}");
                if (!noiMach || LocMa.dem < dem || LocMa.dem > 3) yield break;
                dem = LocMa.dem; truoc = null; lap = 0; tNull = 0f; tKhoa = 0f; daLam.Clear();
                float a = Time.time; while (Time.time - a < 120f && !TuDo) { DongTuiNeuKhongDoc(); yield return null; }
                if (!TuDo) Loi($"đầu Đêm {dem}: chưa trả điều khiển sau 120 s");
                tBat = Time.time;
                G($"════ CHƠI ĐÊM {dem} · bảng việc: " + string.Join(" · ", LocCotTruyen.I.DanhSachViec().Where(x => x.dem == dem).OrderBy(x => (x.batBuoc ? 0 : 1, x.thuTu)).Select(x => x.id + (x.batBuoc ? "" : "(tuỳ chọn)"))));
                yield return Chup(Ten("dau_dem_" + dem));
                continue;
            }
            if (DangKet)
            {
                G("vào phần kết: " + LocTui.ChuoiCo.Split('|').Where(x => x.StartsWith("ket") || x == "da_chon_hu").Aggregate("", (s, x) => s + x + " "));
                float a = Time.time, tk = -99f; int nk = 0;
                while (Time.time - a < 150f && DangKet) { if (noiMach && Time.time - tk > 8f) { tk = Time.time; yield return Chup(Ten("phan_ket_" + ++nk)); } yield return null; }
                G(DangKet ? "  LỖI  phần kết chưa xong sau 150 s" : $"ok: chạy xong phần kết ({Time.time - a:0} s)"); if (DangKet) loi++;
                yield break;
            }
            LocMiniGame.BoQua();
            if (LocMa.dem == 3 && LocMa.MatDien) { yield return null; continue; }   // mất điện: đứng yên chờ đèn
            if (LocFirstPerson.chay && LocNhim.I) { yield return ChayLenPhongNhim(); continue; }
            if (LocGiacMo.dangMo)
            {
                if (noiMach)
                {
                    if (!dangMoTruoc) { dangMoTruoc = true; tMo = Time.time; tAnhMo = Time.time - 7f; nAnhMo = 0; G("── GIẤC MƠ bắt đầu (máy tự né)"); }
                    if (Time.time - tAnhMo > 10f) { tAnhMo = Time.time; yield return Chup(Ten("giac_mo_" + ++nAnhMo)); }
                }
                yield return null; continue;
            }
            if (dangMoTruoc)
            {
                dangMoTruoc = false;
                G($"── giấc mơ xong sau {Time.time - tMo:0} s · {(LocTui.Co("mo2_thoat") ? "THOÁT" : "BỊ BẮT")}" + (LocGiacMo.loiCuoi != null ? " · lỗi: " + LocGiacMo.loiCuoi : ""));
                yield return Cho(2f); yield return Chup(Ten("sau_giac_mo"));
            }
            if (!TuDo)
            {
                if (LocTui.Mo) yield return DocHet();
                tKhoa += Time.deltaTime;
                if (tKhoa > 120f) { Loi($"bị khoá điều khiển quá 120 s (việc trước: {truoc}) · khoa={LocFirstPerson.khoa} túi={LocTui.Mo} cảnh Nhím={LocNhim.dangCanh} đen={LocFirstPerson.den:0.0}"); yield return Chup("khoa_lau"); yield break; }
                yield return null; continue;
            }
            tKhoa = 0f;
            ct = LocCotTruyen.I;
            var id = ct ? ct.MucGoiYDangMo() : null;
            if (id == null)
            {
                tNull += Time.deltaTime;
                if (tNull > 45f) { Loi($"KẸT: không còn việc nào mở trong bảng gợi ý mà Đêm {dem} chưa hết (45 s) · cờ: {LocTui.ChuoiCo}"); yield return Chup("ket_khong_con_viec"); yield break; }
                yield return null; continue;
            }
            tNull = 0f;
            if (id == truoc) lap++; else { lap = 0; truoc = id; G("── việc: " + id); }
            if (lap >= 3) { Loi($"KẸT ở việc '{id}': làm 3 lần vẫn chưa xong"); yield return Chup("ket_" + id); yield break; }
            float b0 = Time.time;
            yield return LamViec(id);
            float c0 = Time.time;
            while (Time.time - c0 < 12f && ct && !ct.ViecXong(id) && LocMa.dem == dem && !DangKet && LocCotTruyen.I == ct) { LocMiniGame.BoQua(); if (LocTui.Mo) yield return DocHet(); yield return null; }
            if (ct && LocCotTruyen.I == ct && ct.ViecXong(id)) { G($"   ok {id} ({Time.time - b0:0.0} s)"); daLam.Add(id); }
            yield return Cho(0.5f);
        }
        Loi($"Đêm {dem} chưa hết sau 25 phút");
    }

    IEnumerator LamViec(string id)
    {
        var ct = LocCotTruyen.I;
        switch (id)
        {
            case "d1_thap_huong": case "d1_giu_huong": case "d2_giu_huong":
                yield return BamThat(Viec("thap_huong"), "bàn thờ vong (thắp hương)"); yield return Cho(3); break;
            case "d1_tham_nhim": case "d2_tham_nhim": yield return ThamNhim(); break;
            case "d1_kham_pha": case "d1_tim_cua": yield return NhinCuaHam(); break;
            case "d1_cua_ham": { var k0 = FindAnyObjectByType<LocKetSat>(); yield return BamThat(k0, "két sắt"); yield return Cho(1.5f); if (k0) k0.DongBanPhim(); yield return Cho(3); break; }
            case "tim_ma": yield return BamThat(V("so_thu_chi_2002"), "sổ thu chi 2002"); break;   // [22/11] mã két = dòng cuối sổ thu chi
            case "tim_giay_me": yield return BamThat(LocCotTruyen.GiayKet, "tờ giấy của mẹ"); break;
            case "so_1": yield return BamThat(V("so_thu_chi_2002"), "sổ thu chi 2002"); break;
            case "so_2": yield return BamThat(V("manh_ma_2"), "mảnh số 2 (hộc bàn học Khôi)"); break;
            case "so_3": yield return BamThat(V("manh_ma_3"), "mảnh số 3 (khay trà)"); break;
            case "so_4": yield return BamThat(V("manh_ma_4"), "mảnh số 4 (đầu giường Nhím)"); break;
            case "ghep_ma": case "nhap_ma":
            {
                var ks = FindAnyObjectByType<LocKetSat>();
                yield return BamThat(ks, "két sắt (nhập mã)"); yield return Cho(0.6f);
                if (ks) ks.GoMa("1980"); yield return Cho(1.5f); break;
            }
            case "d1_lay_chia": yield return BamThat(V("chia_ham"), "chùm chìa hầm"); yield return Cho(4); yield return BamThat(V("so_cua_bo"), "sổ của bố"); yield return Cho(3); break;
            case "d1_mo_cua_ham":
            {
                var d = (Lay(ct, "cuaHamT") as Transform)?.GetComponentInChildren<LocDoor>(true);
                yield return BamThat(d, "cửa sắt xuống hầm"); yield return Cho(5);
                if (d && !d.khoa && !d.DangMo) { yield return BamThat(d, "cửa sắt xuống hầm (mở)"); yield return Cho(1.5f); }
                break;
            }
            case "d1_bat_den": case "d3_bat_den": yield return BamThat(Lay(ct, "ctHam") as Component, "công tắc đèn hầm"); yield return Cho(1); break;
            case "d1_xuong_ham": yield return XuongHam(); yield return Cho(6); break;
            case "d1_di_ngu": case "di_ngu": yield return BamThat(ct.ChoNgu, "giường Khôi (đi ngủ)"); yield return Cho(3); break;
            case "d2_goi_khong_loi":
            {
                var dt = Lay(ct, "dienThoai") as Transform;
                if (dt) { var p = SanDuoi(dt.position + (dt.position - Fp.transform.position).normalized * -2.5f) ?? dt.position; Fp.DatTuThe(p, dt.position); }
                float a = Time.time; while (Time.time - a < 6f && !LocTui.Co("goi_2")) yield return null;
                yield return Cho(1.5f);
                yield return BamThat(Viec("dien_thoai"), "điện thoại (nhấc máy)"); yield return Cho(8); break;
            }
            case "d2_doc_so":
            {
                var so = V("so_cua_bo");
                if (!LocTui.CoMon("so_cua_bo")) { yield return BamThat(so, "sổ của bố"); yield return Cho(1); }
                if (so) { LocTui.Doc(so); yield return null; yield return DocHet(); }
                float a = Time.time; while (Time.time - a < 10f && !LocNhim.dangCanh && !LocNhim.daHoangLoan) yield return null;
                a = Time.time; while (Time.time - a < 90f && LocNhim.dangCanh) { if (LocFirstPerson.chay) yield return ChayLenPhongNhim(); yield return null; }
                break;
            }
            case "goi_thay": yield return BamThat(Viec("dien_thoai"), "điện thoại (gọi thầy)"); yield return Cho(12); break;
            case "lay_keo": yield return BamThat(V("lo_keo"), "lọ keo"); break;
            case "lay_chen_3": yield return BamThat(V("chen_3"), "chén số ba"); break;
            case "dan_chen": yield return BamThat(MG("dan_chen"), "dán chén (mini game)"); yield return Cho(2); break;
            case "lay_chao": yield return BamThat(V("bat_chao"), "bát cháo"); break;
            case "cung_chao": yield return BamThat(Lay(ct, "choDatChao") as Component, "chỗ đặt bát cháo (hầm)"); yield return Cho(2); break;
            case "mo_kien": yield return BamThat(Lay(ct, "kienHang") as Component, "kiện hàng"); yield return Cho(3); break;
            case "loi_nhan": yield return BamThat(V("loi_nhan_me"), "lời nhắn của mẹ"); break;
            case "he_hu":
            {
                var hu = FindAnyObjectByType<LocHuCot>();
                yield return BamThat(hu, "cái hũ (hé miệng)"); yield return Cho(1.5f);
                if (noiMach) { yield return new WaitForSeconds(2f); yield return Chup(Ten("canh_he_hu")); }
                float a0 = Time.time; while (Time.time - a0 < 60f && !LocMa.huDaHe && LocFirstPerson.khoa) yield return null;   // cảnh hé hũ đang chạy
                if (hu && !LocMa.huDaHe && !LocFirstPerson.khoa) { yield return BamThat(hu, "cái hũ (hé miệng, lần 2)"); }
                // [2/12] hé hũ xong người chơi tự chạy lên phòng em; cờ he_hu chỉ có khi cảnh ở phòng em xong
                float a = Time.time, tk = Time.time; int nk = 0;
                while (Time.time - a < 120f && !LocTui.Co("he_hu"))
                {
                    if (LocFirstPerson.chay) yield return ChayLenPhongNhim();
                    if (noiMach && LocFirstPerson.khoa && nk < 6 && Time.time - tk > 2.5f) { tk = Time.time; yield return Chup(Ten("canh_ma_phong_nhim_" + ++nk)); }
                    yield return null;
                }
                if (!LocTui.Co("he_hu")) Loi("hé hũ: sau 120 s chưa có cờ he_hu (cảnh phòng Nhím chưa xong)");
                break;
            }
            case "lay_bat_gao": case "lay_bat_muoi": case "lay_bo_mia": yield return BamThat(V(id.Substring(4)), id.Substring(4)); break;
            case "do_mam":
                foreach (var m in new[] { "bat_gao", "bat_muoi", "bo_mia" }) if (!LocTui.CoMon(m)) yield return BamThat(V(m), m);
                break;
            case "bay_mam": yield return BamThat(MG("nl_bay_mam"), "bày mâm (mini game)"); yield return Cho(2); break;
            case "nl_doc_van":
            {
                yield return XuongHam();
                var vk = V("van_khan");
                if (vk) { LocTui.Doc(vk); yield return null; yield return DocHet(); } else Loi("không có bài khấn (van_khan)");
                break;
            }
            case "giu_nhang": yield return BamThat(MG("nl_giu_nhang"), "giữ nhang (mini game)"); yield return Cho(2); break;
            case "chon_hu":
            {
                var hu = FindAnyObjectByType<LocHuCot>();
                if (TimChoDung(hu, out var ch, out _)) { LocFirstPerson.ngoi = ch.ngoi; Fp.DatTuThe(ch.chan, ch.nhin); yield return Cho(0.5f); }
                G("   chỗ rẽ cuối: chọn [F] Xé giấy niêm (Good)");
                if (noiMach) yield return Chup(Ten("cho_re_cuoi_xe_giay_niem"));
                if (hu) hu.BamF();
                yield return Cho(2); break;
            }
            default:
            {
                Component c = Viec(id); if (!c) c = V(id); if (!c) c = MG(id);
                if (!c && id.Contains("_d") && id.StartsWith("mg_")) c = MG(id.Substring(0, id.LastIndexOf("_d")));
                if (c) yield return BamThat(c, id);
                else Loi($"bài test chưa biết cách làm việc '{id}' (thêm vào LocTuKiemDem.LamViec)");
                break;
            }
        }
        if (LocTui.Mo) yield return DocHet();
    }

    IEnumerator ThamNhim()
    {
        var n = LocNhim.I; if (!n) { Loi("không có Nhím"); yield break; }
        if (n.cua && !n.cua.DangMo) { yield return BamThat(n.cua, "cửa phòng Nhím"); yield return Cho(1f); }
        Fp.DatTuThe(n.choCuaTrong, n.head ? n.head.position : n.transform.position); yield return Cho(1.2f);
        if (LocFirstPerson.DangHoiThoai && !n.CoTheNoi()) Canh("vừa bước vào phòng Nhím đã có hội thoại (phải chờ người chơi bấm E)");
        var cho = GameObject.Find("CHO_NoiChuyenNhim")?.GetComponent<LocVatTam>();
        yield return BamThat(cho, "Nhím ([E] Nói chuyện)");
        float a = Time.time; while (Time.time - a < 60f && !n.ChoThay && !LocTui.Co("tham_" + Mathf.Clamp(LocMa.dem, 1, 3))) yield return null;
        if (n.ChoThay) { var chau = FindAnyObjectByType<LocNhimChau>(); yield return BamThat(chau, "chậu nước (thay khăn)"); }
        a = Time.time; while (Time.time - a < 40f && !LocTui.Co("tham_" + Mathf.Clamp(LocMa.dem, 1, 3))) yield return null;
        // ra khỏi phòng (để không vướng câu "anh chưa ngủ à" khi làm việc khác)
        Fp.DatTuThe(n.choCuaNgoai, n.choCuaNgoai + Vector3.forward); yield return Cho(0.5f);
    }

    // [08/12] đoạn chạy (Đêm 2 hoảng loạn, Đêm 3 sau hé hũ): người chơi tự chạy tới cửa phòng em → test đặt tới cửa rồi vào trong
    IEnumerator ChayLenPhongNhim()
    {
        var n = LocNhim.I; if (!n || !LocFirstPerson.chay) yield break;
        G("   đoạn chạy lên phòng Nhím: chạy tới cửa phòng em");
        if (noiMach) yield return Chup(Ten("bat_dau_chay_len_phong_nhim"));
        var dau = n.head ? n.head.position : n.transform.position;
        Fp.DatTuThe(n.choCuaNgoai, dau); yield return new WaitForSeconds(0.7f);
        if (noiMach) yield return Chup(Ten("toi_cua_phong_nhim"));
        Fp.DatTuThe(n.choCuaTrong, dau);
        float a = Time.time; while (Time.time - a < 5f && LocFirstPerson.chay) yield return null;
        if (LocFirstPerson.chay) Canh("đoạn chạy: đã vào phòng em mà chưa kết thúc sau 5 s");
    }

    IEnumerator NhinCuaHam()
    {
        var t = Lay(LocCotTruyen.I, "cuaHamT") as Transform; if (!t) { Loi("không có cửa hầm (cuaHamT)"); yield break; }
        var d = t.GetComponentInChildren<LocDoor>(true);
        if (TimChoDung(d ? (Component)d : t, out var ch, out _)) { Fp.DatTuThe(ch.chan, ch.nhin); }
        else Loi("không có chỗ đứng nhìn thấy cửa sắt giếng trời");
        if (noiMach) { yield return new WaitForSeconds(0.4f); yield return Chup(Ten("nhin_cua_sat_gieng_troi")); }
        yield return Cho(2.5f);
    }

    IEnumerator XuongHam()
    {
        var ct = LocCotTruyen.I;
        var b = ct.hamPhong;
        var p = SanDuoi(new Vector3(b.center.x, b.max.y - 0.2f, b.center.z));
        if (p == null) { Loi("không tìm thấy sàn hầm"); yield break; }
        var bt = GameObject.Find("BanThoHam") ?? GameObject.Find("BanThoHam_001");
        Fp.DatTuThe(p.Value, bt ? bt.transform.position + Vector3.up : b.center + Vector3.forward);
        yield return Cho(1f);
        if (noiMach) yield return Chup(Ten("xuong_ham"));
    }

    IEnumerator DocHet()
    {
        var tui = LocTui.I; if (!tui || !LocTui.Mo) yield break;
        var v = Lay(tui, "dangDoc") as LocVatPham;
        if (v && v.trang != null)
            for (int i = 0; i < v.trang.Length; i++)
            {
                Dat(tui, "trangI", i); yield return new WaitForSeconds(0.3f);
                if (noiMach && (i == 0 || i == v.trang.Length - 1)) yield return Chup(Ten($"doc_{v.id}_trang{i + 1}"));
            }
        yield return new WaitForSeconds(0.3f);
        if (LocTui.Mo) tui.DatChe(0);
        yield return new WaitForSeconds(0.3f);
    }

    // ═════════════════════════ đi tới + nhìn + nhấn E như người chơi
    struct ChoDung { public Vector3 chan, nhin; public bool ngoi; public float xa; }
    static readonly int SoCho = 6;

    static Bounds BaoVat(Component c)
    {
        Bounds b = default; bool co = false;
        foreach (var col in c.GetComponentsInChildren<Collider>(true)) { if (!col.enabled && !(c is LocVatTam)) continue; if (!co) { b = col.bounds; co = true; } else b.Encapsulate(col.bounds); }
        if (!co) foreach (var r in c.GetComponentsInChildren<Renderer>()) { if (!co) { b = r.bounds; co = true; } else b.Encapsulate(r.bounds); }
        if (!co) b = new Bounds(c.transform.position, Vector3.one * 0.2f);
        return b;
    }
    static Vector3? SanDuoi(Vector3 p)
    {
        var hits = Physics.RaycastAll(p + Vector3.up * 0.3f, Vector3.down, 4f, ~0, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (var h in hits) { if (h.collider.GetComponentInParent<CharacterController>()) continue; if (h.normal.y > 0.7f) return h.point + Vector3.up * 0.02f; }
        return null;
    }

    // vật c có phải là thứ mà tia ngắm trúng 'col' sẽ chọn không (cùng thứ tự ưu tiên như LocFirstPerson)
    static Component ChonTuTia(RaycastHit hit)
    {
        var d = hit.collider.GetComponentInParent<LocDoor>();
        var tt = hit.collider.GetComponentInParent<LocTuongTac>();
        if (tt && (tt.GoiY.Length == 0 || !tt.NhanTai(hit.point))) tt = null;
        if (d && tt) { if (tt.transform.IsChildOf(d.transform)) d = null; else tt = null; }
        var c = d || tt ? null : hit.collider.GetComponentInParent<LocCongTac>();
        var h = d || tt || c ? null : hit.collider.GetComponentInParent<LocHuCot>();
        var nc = d || tt || c || h ? null : hit.collider.GetComponentInParent<LocNhimChau>();
        if (d) return d; if (tt) return tt; if (c) return c; if (h) return h; if (nc && nc.GoiY.Length > 0) return nc;
        return null;
    }
    static bool Khop(Component chon, Component muc)
    {
        if (!chon || !muc) return false;
        if (chon == muc) return true;
        if (chon is LocDoor d && d.khiKhoa && d.khiKhoa == muc) return true;   // cánh két → két
        if (muc.name == "CHO_DiNgu" && chon is LocViec v && v.id == "di_ngu") return true;   // tấm nilon / giường cũng có [E] Đi ngủ
        return false;
    }
    static bool TiaTrung(Vector3 mat, Vector3 diem, Component muc, out RaycastHit hit, out Component chon)
    {
        chon = null; hit = default;
        var dir = diem - mat; float xa = dir.magnitude; if (xa > 2.6f) return false;
        var hits = Physics.RaycastAll(mat, dir / xa, 2.6f, ~0, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (var h in hits)
        {
            if (h.collider.GetComponentInParent<CharacterController>()) continue;
            hit = h; chon = ChonTuTia(h); return Khop(chon, muc);
        }
        return false;
    }

    // tìm chỗ đứng: quanh vật, trên sàn, người đứng lọt (ống 0,28 m), mắt (đứng 1,52 / ngồi 0,95) nhìn trúng vật trong 2,6 m
    readonly Dictionary<Component, int> vuong = new();   // lần quét chỗ đứng gần nhất: vật chắn tia ngắm (đếm số lần)
    ChoDung? choGanNhat;                                  // chỗ đứng gần nhất (dù không nhìn trúng) — để chụp ảnh vật không tới được
    List<ChoDung> CacChoDung(Component muc, out string lyDo)
    {
        lyDo = ""; var kq = new List<ChoDung>(); vuong.Clear(); choGanNhat = null; float ganNhat = float.MaxValue;
        if (!muc) { lyDo = "không có vật"; return kq; }
        var b = BaoVat(muc);
        var cc = Fp ? Fp.GetComponent<CharacterController>() : null; bool ccBat = cc && cc.enabled; if (cc) cc.enabled = false;
        float matDung = Fp && Fp.cam ? Fp.cam.localPosition.y : 1.52f; if (LocFirstPerson.ngoi) matDung = 1.52f;
        int sanOk = 0, ongOk = 0;
        var diemNham = new List<Vector3> { b.center };
        foreach (var o in new[] { new Vector3(0.3f, 0.3f, 0.3f), new Vector3(-0.3f, 0.3f, -0.3f), new Vector3(0.3f, 0.3f, -0.3f), new Vector3(-0.3f, 0.3f, 0.3f), new Vector3(0, 0.45f, 0) })
            diemNham.Add(b.center + Vector3.Scale(o, b.size));
        foreach (float r in new[] { 0.55f, 0.85f, 1.2f, 1.6f, 2.0f })
            for (int i = 0; i < 16; i++)
            {
                float g = i * Mathf.PI * 2f / 16f; var huong = new Vector3(Mathf.Cos(g), 0, Mathf.Sin(g));
                float re = r + Mathf.Abs(huong.x) * b.extents.x + Mathf.Abs(huong.z) * b.extents.z;
                var p0 = b.center + huong * re;
                foreach (float cao in new[] { 1.2f, 0.4f, -0.6f, -1.6f })   // sàn có thể thấp hơn vật (đồ trên kệ) hoặc ngang
                {
                    var san = SanDuoi(new Vector3(p0.x, b.center.y + cao, p0.z));
                    if (san == null) continue;
                    var s = san.Value; if (s.y > b.max.y + 0.3f || s.y < b.min.y - 2.2f) continue;
                    sanOk++;
                    if (Physics.CheckCapsule(s + Vector3.up * 0.4f, s + Vector3.up * 1.55f, 0.26f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    ongOk++;
                    foreach (bool ngoi in new[] { false, true })
                    {
                        var mat = s + Vector3.up * (ngoi ? 0.95f : matDung);
                        foreach (var dn in diemNham)
                        {
                            if (TiaTrung(mat, dn, muc, out var h, out _))
                            { kq.Add(new ChoDung { chan = s, nhin = dn, ngoi = ngoi, xa = Vector3.Distance(mat, dn) + (ngoi ? 0.6f : 0f) }); goto xong; }
                            if (h.collider && !h.collider.transform.IsChildOf(muc.transform))
                            {
                                Component ch = (Component)h.collider.GetComponentInParent<LocDoor>() ?? h.collider;
                                vuong.TryGetValue(ch, out int n); vuong[ch] = n + 1;
                            }
                            float xa0 = Vector3.Distance(mat, dn);
                            if (!ngoi && xa0 < ganNhat) { ganNhat = xa0; choGanNhat = new ChoDung { chan = s, nhin = dn, xa = xa0 }; }
                        }
                    }
                    xong:;
                    break;   // một sàn mỗi điểm quanh vật
                }
            }
        if (cc) cc.enabled = ccBat;
        if (kq.Count == 0)
        {
            lyDo = sanOk == 0 ? "không có sàn quanh vật" : ongOk == 0 ? "quanh vật chật, người không đứng lọt" : "đứng được nhưng tầm mắt không nhìn trúng vật trong 2,6 m";
            if (vuong.Count > 0) lyDo += " · bị chắn bởi: " + string.Join(", ", vuong.OrderByDescending(x => x.Value).Take(3).Select(x => (x.Key is LocDoor d ? "cánh '" + d.ten + "'" : x.Key.name) + " ×" + x.Value));
        }
        return kq.OrderBy(x => x.xa).ToList();
    }
    // cánh tủ/cửa (không khoá) đang đóng chắn tầm ngắm nhiều nhất → người chơi sẽ mở nó trước
    LocDoor CanhKhoaChan() => vuong.Where(x => x.Key is LocDoor d && !d.DangMo && d.khoa).OrderByDescending(x => x.Value).Select(x => (LocDoor)x.Key).FirstOrDefault();
    LocDoor CanhChan() => vuong.Where(x => x.Key is LocDoor d && !d.DangMo && !d.khoa).OrderByDescending(x => x.Value).Select(x => (LocDoor)x.Key).FirstOrDefault();
    bool TimChoDung(Component muc, out ChoDung ch, out string lyDo)
    {
        var ds = CacChoDung(muc, out lyDo); ch = ds.Count > 0 ? ds[0] : default; return ds.Count > 0;
    }

    string DauVet(Component muc = null) => LocTui.ChuoiCo + "#" + LocTui.ChuoiIds + "#" + LocFirstPerson.khoa + LocTui.Mo + (LocMiniGame.hienTai != null) + LocFirstPerson.DangHoiThoai + LocNhim.dangCanh + LocMa.huDaHe
        + (muc is LocCongTac k ? "#ct" + k.bat : "") + (muc is LocDoor d ? "#cua" + d.DangMo + d.khoa : "");
    static void BamThang(Component c)
    {
        switch (c)
        {
            case LocDoor d: d.Bam(); break;
            case LocCongTac k: k.Toggle(); break;
            case LocHuCot h: h.Bam(); break;
            case LocNhimChau n: n.Bam(); break;
            case LocTuongTac t: t.Bam(); break;
        }
    }

    IEnumerator BamThat(Component muc, string ten)
    {
        if (!muc) { Loi($"'{ten}': không có trong cảnh"); yield break; }
        // nằm trong ngăn / cánh đang đóng → mở ra trước (như người chơi)
        var cua = muc.GetComponentInParent<LocDoor>();
        if (cua && cua != (Component)muc && !cua.DangMo && !(muc is LocDoor)) { yield return BamThat(cua, "cánh/ngăn chứa " + ten); yield return Cho(0.8f); }
        var ds = CacChoDung(muc, out string lyDo);
        if (ds.Count == 0 && CanhChan() is LocDoor chan)
        {
            G($"   '{ten}': phải mở '{chan.ten}' trước (đang chắn)"); yield return BamThat(chan, chan.ten); yield return Cho(0.8f);
            ds = CacChoDung(muc, out lyDo);
        }
        if (ds.Count == 0)
        {
            Loi($"'{ten}': KHÔNG LẤY/BẤM ĐƯỢC như người chơi — {lyDo} → test bấm thẳng để chạy tiếp");
            yield return noiMach ? Chup(Ten(ten + "_KHONG_TOI")) : ChupVat(muc, ten);
            BamThang(muc); yield return Cho(0.8f); yield break;
        }
        string dv = DauVet(muc); string trungCuoi = ""; string anh = noiMach ? Ten(ten) : null;
        for (int i = 0; i < Mathf.Min(SoCho, ds.Count); i++)
        {
            var ch = ds[i];
            LocFirstPerson.ngoi = ch.ngoi; Fp.DatTuThe(ch.chan, ch.nhin);
            yield return new WaitForSeconds(ch.ngoi ? 0.6f : 0.25f);
            Fp.DatTuThe(ch.chan, ch.nhin); yield return null;   // ngắm lại sau khi mắt đã hạ (ngồi) — DatTuThe tính góc theo độ cao mắt lúc gọi
            if (!Fp.Tia(Fp.cam.forward, 2.6f, out var hit)) { trungCuoi = "không trúng gì"; continue; }
            var chon = ChonTuTia(hit);
            if (!Khop(chon, muc)) { trungCuoi = hit.collider.name + (chon ? " → " + chon.name : ""); continue; }
            if (anh != null) { yield return null; yield return Chup(anh); }
            BamThang(chon);
            float a = Time.time; while (Time.time - a < 1.2f && DauVet(muc) == dv) yield return null;
            if (DauVet(muc) != dv) { LocFirstPerson.ngoi = false; yield break; }
            trungCuoi = "bấm rồi mà không có gì xảy ra";
        }
        Canh($"'{ten}': {Mathf.Min(SoCho, ds.Count)} chỗ đứng đều không bấm được ({trungCuoi}) → bấm thẳng");
        if (anh != null) yield return Chup(anh + "_BAM_THANG");
        BamThang(muc); LocFirstPerson.ngoi = false;
        yield return Cho(0.8f);
    }

    IEnumerator Chup(string ten) { ScreenCapture.CaptureScreenshot($"{dir}{ten}.png"); G("ảnh " + ten); yield return null; yield return null; }

    // ═════════════════════════ RÀ VẬT: chụp + đo từng vật bấm được
    class KetQua { public string ten, loai, phong, co, anh; public float xa, sang, sangMax, dienTich, thay; public bool toi, ngoi, trongNgan; }
    readonly List<KetQua> kqRa = new();

    IEnumerator RaVat()
    {
        G("════ RÀ VẬT TƯƠNG TÁC (chụp + đo sáng / cỡ / che)");
        var ct = LocCotTruyen.I; var nhim = LocNhim.I; var ma = LocMa.I;
        bool ctB = ct && ct.enabled, nB = nhim && nhim.enabled, mB = ma && ma.enabled;
        if (ct) ct.enabled = false; if (nhim) nhim.enabled = false; if (ma) ma.enabled = false;
        LocMa.tamDung = true;
        var p0 = Fp.transform.position; var r0 = Fp.transform.rotation; var cam0 = Fp.cam.localRotation;
        LocFirstPerson.khoa = true;

        var ds = new List<(Component c, string ten, string loai)>(); var boQuaKhoa = new List<string>();
        foreach (var t in FindObjectsByType<LocTuongTac>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (!t || t.name.StartsWith("_")) continue;
            string g = ""; try { g = t.GoiY; } catch { }
            if (g.Length == 0) continue;   // chưa dùng được trong đêm này (va chạm còn tắt) → rà ở đêm nó mở
            if (t is LocVatPham vp && vp.id != null && LocTui.CoMon(vp.id)) continue;   // đã trong túi
            if (t is LocViec lv && lv.id == "di_ngu") continue;   // giường: bấm qua hộp CHO_DiNgu phủ ngoài
            var cuaKhoa = t.GetComponentInParent<LocDoor>();
            if (cuaKhoa && cuaKhoa.khoa && !(t is LocDoor) && !(cuaKhoa.khiKhoa == t)) { boQuaKhoa.Add(g.Replace("[E] ", "") + " (trong " + cuaKhoa.ten + " đang khoá)"); continue; }
            ds.Add((t, g.Replace("[E] ", ""), t.GetType().Name));
        }
        foreach (var k in FindObjectsByType<LocCongTac>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) ds.Add((k, "công tắc " + k.name.Replace("CongTac_", ""), "LocCongTac"));
        foreach (var h in FindObjectsByType<LocHuCot>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) ds.Add((h, "cái hũ", "LocHuCot"));
        G($"{ds.Count} vật" + (boQuaKhoa.Count > 0 ? " · bỏ qua (nằm trong chỗ đang khoá, rà khi mở): " + string.Join("; ", boQuaKhoa) : ""));

        int i = 0;
        foreach (var (c, ten, loai) in ds)
        {
            i++;
            if (!c) continue;
            var cua = c.GetComponentInParent<LocDoor>(); bool moTam = false;
            if (cua && !(c is LocDoor) && !cua.DangMo) { cua.Mo(); moTam = true; yield return new WaitForSeconds(0.7f); }
            var kq = new KetQua { ten = ten, loai = loai, phong = TenPhong(c.transform), trongNgan = moTam };
            bool ok = TimChoDung(c, out var ch, out string lyDo);
            LocDoor moChan = null;
            if (!ok && CanhChan() is LocDoor chan) { moChan = chan; chan.Mo(); yield return new WaitForSeconds(0.7f); ok = TimChoDung(c, out ch, out lyDo); if (ok) kq.trongNgan = true; }
            if (!ok && choGanNhat.HasValue) { ch = choGanNhat.Value; }   // vẫn chụp từ chỗ gần nhất để người duyệt thấy vì sao
            if (ok || choGanNhat.HasValue)
            {
                LocFirstPerson.ngoi = ch.ngoi; Fp.DatTuThe(ch.chan, ch.nhin);
                var mat = ch.chan + Vector3.up * (ch.ngoi ? 0.95f : 1.52f);
                Fp.cam.localPosition = new Vector3(Fp.cam.localPosition.x, ch.ngoi ? 0.95f : 1.52f, Fp.cam.localPosition.z);
                yield return null; yield return new WaitForEndOfFrame();
                kq.xa = Vector3.Distance(mat, ch.nhin); kq.ngoi = ch.ngoi;
                var tex = ScreenCapture.CaptureScreenshotAsTexture();
                var b = BaoVat(c);
                var cam = Fp.cam.GetComponent<Camera>();
                var hcn = ManHinh(cam, b, tex.width, tex.height);
                DoSang(tex, hcn, out kq.sang, out kq.sangMax);
                kq.dienTich = hcn.width * hcn.height / (tex.width * (float)tex.height);
                kq.thay = PhanThay(mat, b, c);
                VeKhung(tex, hcn, new Color(1f, 0.85f, 0.1f));
                kq.anh = $"{i:000}_{Safe(ten)}.jpg";
                System.IO.File.WriteAllBytes(dir + "RaVat/" + kq.anh, ThuNho(tex, 960).EncodeToJPG(78));
                Destroy(tex);
            }
            var khoaChan = ok ? null : CanhKhoaChan();
            if (!ok && khoaChan) { kq.co = "trong '" + khoaChan.ten + "' đang khoá (mở khoá mới lấy được — đúng thiết kế)"; kq.xa = -1; }
            else if (!ok) { kq.co = "KHÔNG TỚI ĐƯỢC (" + lyDo + ")"; kq.xa = -1; }
            if (moChan) { moChan.Toggle(); yield return new WaitForSeconds(0.3f); }
            if (moTam && cua) { cua.Toggle(); yield return new WaitForSeconds(0.3f); }
            // cờ
            var co = new List<string>();
            if (kq.co != null) co.Add(kq.co);
            else
            {
                if (kq.sang < 0.09f) co.Add("QUÁ TỐI"); else if (kq.sang < 0.14f) co.Add("tối");
                if (kq.dienTich < 0.0012f) co.Add("QUÁ NHỎ"); else if (kq.dienTich < 0.003f) co.Add("nhỏ");
                if (kq.thay < 0.45f) co.Add("BỊ CHE");
                if (kq.ngoi) co.Add("phải ngồi");
                if (kq.trongNgan) co.Add(moChan ? "phải mở '" + moChan.ten + "'" : "trong ngăn/tủ");
                if (kq.sang < 0.14f) { var k = CongTacTatGan(c.transform.position); if (k) co.Add("đèn phòng đang tắt (" + k.ten + ")"); }
            }
            kq.co = string.Join(" · ", co);
            kq.toi = co.Any(x => x.StartsWith("QUÁ") || x.StartsWith("KHÔNG") || x == "BỊ CHE");
            kqRa.Add(kq);
        }
        LocFirstPerson.ngoi = false;
        Fp.DatTuThe(p0, p0 + r0 * Vector3.forward * 2f + Vector3.up * 1.5f); Fp.cam.localRotation = cam0;
        LocFirstPerson.khoa = false; LocMa.tamDung = false;
        if (ct) ct.enabled = ctB; if (nhim) nhim.enabled = nB; if (ma) ma.enabled = mB;

        var tsv = new System.Text.StringBuilder("anh\tten\tloai\tphong\txa_m\tsang\tsang_max\tdien_tich_pct\tthay_pct\tco\n");
        foreach (var k in kqRa) tsv.AppendLine($"{k.anh}\t{k.ten}\t{k.loai}\t{k.phong}\t{k.xa:0.00}\t{k.sang:0.000}\t{k.sangMax:0.000}\t{k.dienTich * 100:0.00}\t{k.thay * 100:0}\t{k.co}");
        System.IO.File.WriteAllText(dir + "RaVat/RaVat.tsv", tsv.ToString());
        int xau = kqRa.Count(x => x.toi);
        G($"rà xong {kqRa.Count} vật · {xau} vật đáng ngờ (quá tối / quá nhỏ / bị che / không tới được) → {dir}RaVat/RaVat.tsv");
        foreach (var k in kqRa.Where(x => x.toi)) G($"   · {k.ten} [{k.phong}] — {k.co}");
        foreach (var k in kqRa.Where(x => x.co.StartsWith("KHÔNG TỚI"))) Loi($"vật '{k.ten}' [{k.phong}] không tới được như người chơi");
        yield return new WaitForSeconds(0.5f);
    }

    static string TenPhong(Transform t)
    {
        for (; t; t = t.parent)
            if (t.parent && (t.parent.name.StartsWith("Tang_") || t.parent.name == "Ham" || t.parent.name == "NhaLoc")) return t.name;
        return "?";
    }
    static string Safe(string s) { var c = s.ToCharArray(); for (int i = 0; i < c.Length; i++) if (!char.IsLetterOrDigit(c[i])) c[i] = '_'; var r = new string(c); return r.Length > 40 ? r.Substring(0, 40) : r; }
    static LocCongTac CongTacTatGan(Vector3 p)
    {
        LocCongTac tot = null; float gan = 7f;
        foreach (var k in FindObjectsByType<LocCongTac>(FindObjectsSortMode.None)) { float d = Vector3.Distance(k.transform.position, p); if (!k.bat && d < gan) { gan = d; tot = k; } }
        return tot;
    }
    static Rect ManHinh(Camera cam, Bounds b, int w, int h)
    {
        float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
        for (int i = 0; i < 8; i++)
        {
            var c = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
            var s = cam.WorldToScreenPoint(c); if (s.z < 0.01f) continue;
            float sx = s.x * w / cam.pixelWidth, sy = s.y * h / cam.pixelHeight;
            x0 = Mathf.Min(x0, sx); y0 = Mathf.Min(y0, sy); x1 = Mathf.Max(x1, sx); y1 = Mathf.Max(y1, sy);
        }
        if (x0 > x1) return new Rect(w / 2f - 2, h / 2f - 2, 4, 4);
        x0 = Mathf.Clamp(x0, 0, w - 1); x1 = Mathf.Clamp(x1, 0, w - 1); y0 = Mathf.Clamp(y0, 0, h - 1); y1 = Mathf.Clamp(y1, 0, h - 1);
        return Rect.MinMaxRect(x0, y0, Mathf.Max(x1, x0 + 2), Mathf.Max(y1, y0 + 2));
    }
    static void DoSang(Texture2D t, Rect r, out float tb, out float max)
    {
        double s = 0; int n = 0; max = 0;
        int st = Mathf.Max(1, Mathf.RoundToInt(Mathf.Max(r.width, r.height) / 48f));
        for (int y = (int)r.yMin; y < (int)r.yMax; y += st)
            for (int x = (int)r.xMin; x < (int)r.xMax; x += st)
            {
                var c = t.GetPixel(x, y); float l = Mathf.LinearToGammaSpace(0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b);   // ảnh chụp là giá trị tuyến tính → đổi về độ sáng mắt thấy
                s += l; n++; if (l > max) max = l;
            }
        tb = n > 0 ? (float)(s / n) : 0f;
    }
    static float PhanThay(Vector3 mat, Bounds b, Component c)
    {
        int thay = 0, tong = 0;
        for (int i = 0; i < 9; i++)
        {
            var o = i == 8 ? Vector3.zero : new Vector3((i & 1) == 0 ? -0.35f : 0.35f, (i & 2) == 0 ? -0.35f : 0.35f, (i & 4) == 0 ? -0.35f : 0.35f);
            var p = b.center + Vector3.Scale(o, b.size); var d = p - mat; float xa = d.magnitude; tong++;
            var hits = Physics.RaycastAll(mat, d / xa, xa + 0.05f, ~0, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (x, y) => x.distance.CompareTo(y.distance));
            bool ok = true;
            foreach (var h in hits)
            {
                if (h.collider.GetComponentInParent<CharacterController>()) continue;
                ok = h.collider.transform.IsChildOf(c.transform) || h.distance >= xa - 0.06f; break;
            }
            if (ok) thay++;
        }
        return thay / (float)tong;
    }
    static void VeKhung(Texture2D t, Rect r, Color m)
    {
        for (int k = 0; k < 3; k++)
        {
            int x0 = Mathf.Clamp((int)r.xMin - k, 0, t.width - 1), x1 = Mathf.Clamp((int)r.xMax + k, 0, t.width - 1), y0 = Mathf.Clamp((int)r.yMin - k, 0, t.height - 1), y1 = Mathf.Clamp((int)r.yMax + k, 0, t.height - 1);
            for (int x = x0; x <= x1; x++) { t.SetPixel(x, y0, m); t.SetPixel(x, y1, m); }
            for (int y = y0; y <= y1; y++) { t.SetPixel(x0, y, m); t.SetPixel(x1, y, m); }
        }
        t.Apply();
    }
    static Texture2D ThuNho(Texture2D t, int w)
    {
        int h = Mathf.RoundToInt(t.height * (w / (float)t.width));
        var rt = RenderTexture.GetTemporary(w, h); Graphics.Blit(t, rt);
        var cu = RenderTexture.active; RenderTexture.active = rt;
        var o = new Texture2D(w, h, TextureFormat.RGB24, false); o.ReadPixels(new Rect(0, 0, w, h), 0, 0); o.Apply();
        RenderTexture.active = cu; RenderTexture.ReleaseTemporary(rt);
        return o;
    }
    IEnumerator ChupVat(Component c, string ten) { yield return Chup("khong_toi_" + Safe(ten)); }
}
#endif
