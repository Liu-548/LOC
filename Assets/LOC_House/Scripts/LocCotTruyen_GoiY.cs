using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// [14/11] Gợi ý theo bảng dữ liệu — KHÔNG CÒN PHÍM H: Khôi tự nói ra khi người chơi mắc lâu (xem GoiYChuDong).
//  · Mỗi mục: id, đêm, thứ tự trong đêm (số nhỏ = việc chặn sớm hơn), bắt buộc hay tuỳ chọn, mo() = đã mở khoá, xong() = đã làm,
//    bac[] = 3 câu Khôi tự nhủ: mơ hồ → thu hẹp → gần như chỉ chỗ. Không câu nào nói mã số, tên phím hay "bấm E".
//  · Chọn mục bắt buộc đang mở có thứ tự nhỏ nhất (tuỳ chọn chỉ khi hết bắt buộc).
//  · Chỗ rẽ cuối chỉ đặt câu hỏi, không nghiêng về Niêm hay Xé. Quyển sách của mẹ không có trong gợi ý (đọc hay không đổi kết Niêm).
//  · Nội dung bản nháp: tài liệu "Nâng cấp gợi ý phím H — LỘC" (14/11) — câu mới / sửa đều chờ nhóm duyệt.
public partial class LocCotTruyen
{
    [Header("Gợi ý tự động (lời Khôi)")]
    public bool goiYChuDong = true;                          // tắt = không gợi ý gì cả
    // [14/11 chơi thử: "Đêm 1 không biết làm gì"] việc mới mở là Khôi nói ngay bậc 1 (mục tiêu), rồi rõ dần nhanh hơn
    public float[] giayMac = { 5f, 45f, 100f };              // giây (chỉ tính lúc tự do đi lại) kể từ khi việc mở → nói bậc 1 / 2 / 3
    public float giayNhacLai = 90f;                          // sau bậc 3: bao lâu nhắc lại một lần
    public int soNhacLai = 3;

    class MucGoiY
    {
        public string id; public int dem, thuTu; public bool batBuoc = true;
        public System.Func<bool> mo, xong;
        public string[] bac;
    }
    List<MucGoiY> bangGoiY;
    string mucDau; bool daNhacGio11;

    LocDoor cuaHamD;
    bool DenHamBat => ctHam && ctHam.bat;
    // [14/11] người chơi tự thấy cửa sắt giếng trời: đứng gần ~2,5 m và nhìn về phía nó (hoặc đã có cờ cũ)
    bool ThayCuaHam => LocTui.Co("thay_cua_ham") || LocTui.Co("d1_cay_ham") || CuaHamMo;
    void KiemKhamPha()
    {
        if (LocMa.dem != 1 || !cuaHamT || LocTui.Co("thay_cua_ham")) return;
        var c = Camera.main; if (!c) return;
        var v = cuaHamT.position - c.transform.position; v.y = 0;
        if (v.magnitude > 2.6f) return;
        var f = c.transform.forward; f.y = 0;
        if (Vector3.Dot(f.normalized, v.normalized) < 0.55f) return;
        LocTui.Dat("thay_cua_ham");
        if (CoChia()) return;
        if (LocTui.Co("go_ham"))   // [22/11] tiếng đập: tới nơi thì khoá ngoài, im re → Khôi cho là mình nghe nhầm (anh chưa tin mấy chuyện này)
            LocTui.Noi("Cửa sắt... khóa treo bên ngoài.", "Im re.", "Khóa ngoài thế này thì ai ở trong mà đập.", "...Mấy hôm không ngủ. Nghe nhầm thôi.", "Dưới này là chỗ nào mà bố phải khóa kỹ thế.", "Chìa gì quan trọng bố cũng khóa vào két.");
        else LocTui.Noi("Cửa sắt... khóa treo bên ngoài.", "Dưới này là chỗ nào mà bố phải khóa kỹ thế.", "...Chìa gì quan trọng bố cũng khóa vào két.");
    }
    bool CuaHamMo => LocTui.Co("d1_xuong_ham") || (cuaHamD && (!cuaHamD.khoa || cuaHamD.DangMo));
    bool DuDoMam => canMam.Count == 0 || !canMam.Exists(x => !LocTui.CoMon(x));


    void Muc(string id, int dem, int thuTu, System.Func<bool> mo, System.Func<bool> xong, params string[] bac)
        => bangGoiY.Add(new MucGoiY { id = id, dem = dem, thuTu = thuTu, mo = mo, xong = xong, bac = bac });
    // [19/11] việc tuỳ chọn (mini game dọn dẹp…): chỉ gợi ý khi hết việc bắt buộc đang mở
    void MucTuy(string id, int dem, int thuTu, System.Func<bool> mo, System.Func<bool> xong, params string[] bac)
        => bangGoiY.Add(new MucGoiY { id = id, dem = dem, thuTu = thuTu, mo = mo, xong = xong, bac = bac, batBuoc = false });
    public IEnumerable<(string id, int dem, int thuTu, bool batBuoc)> DanhSachViec()   // tự kiểm / walkthrough đọc
    { if (bangGoiY == null) DungBangGoiY(); foreach (var m in bangGoiY) yield return (m.id, m.dem, m.thuTu, m.batBuoc); }
    public string MucGoiYDangMo() { var m = MucDangMo(); return m != null ? m.id : null; }
    public bool ViecXong(string id) { if (bangGoiY == null) DungBangGoiY(); var m = bangGoiY.Find(x => x.id == id); try { return m != null && m.xong(); } catch { return false; } }
    static string TenPhong(Transform t)
    {
        for (; t; t = t.parent)
            switch (t.name)
            {
                case "PhongKhach": return "phòng khách"; case "Bep": return "bếp"; case "PhongBoMe": return "phòng bố mẹ";
                case "PhongKhoi": return "phòng mình"; case "PhongNhim": return "phòng con bé"; case "GocLamViec": return "phòng làm việc của bố";
                case "PhongTho": return "phòng thờ"; case "SanPhoi": return "sân phơi"; case "Tiem": case "CuaHang": return "cửa hàng";
                case "Tang_1": return "tầng một"; case "Tang_2": return "tầng hai"; case "Tang_3": return "tầng ba";
            }
        return "trong nhà";
    }

    void DungBangGoiY()
    {
        bangGoiY = new List<MucGoiY>();
        if (cuaHamT) { cuaHamD = cuaHamT.GetComponentInChildren<LocDoor>(true); if (!cuaHamD) cuaHamD = cuaHamT.GetComponentInParent<LocDoor>(); }

        // ── Đêm 1
        Muc("d1_thap_huong", 1, 100, () => true, () => LocTui.Co("thap_huong"),
            "Về tới nhà rồi mà chưa thắp cho bố mẹ nén nào.", "Bàn thờ dựng ngoài phòng khách, trước linh cữu.", "Đứng cho ngay ngắn trước bàn thờ. Đứng lệch thì thắp gì.");
        Muc("d1_tham_nhim", 1, 200, () => LocTui.Co("thap_huong"), () => DaTham(1),
            "Con bé ốm từ hôm qua. Chưa lên xem nó.", "Phòng nó trên tầng hai.", "Khăn trên trán chắc khô rồi. Chậu nước để cạnh giường.");
        // [14/11] KHÁM PHÁ TRƯỚC, NHIỆM VỤ SAU: thăm em xong chỉ có "đi một vòng nhà"; tự thấy cửa sắt (ThayCuaHam) / tự thử két mới mở nhiệm vụ
        Muc("d1_kham_pha", 1, 250, () => DaTham(1) && LocTui.Co("go_ham") && !ThayCuaHam && !LocTui.Co("thu_ket") && !CoChia(), () => ThayCuaHam || LocTui.Co("thu_ket") || CoChia(),
            "Tiếng sắt. Như ai đập cửa.", "Hình như từ phía sau bếp.", "Giếng trời sau bếp... Hồi bé bố cấm ra đấy chơi.");
        // (tiếng đập vọng từ hầm khi xuống tầng 1 gần giếng trời — LocCotTruyen_ManhMa.Dem1ManhMa)
        Muc("d1_cua_ham", 1, 300, () => ThayCuaHam && !LocTui.Co("thu_ket") && !CoChia(), () => CuaHamMo || LocTui.Co("thu_ket") || CoChia(),
            "Chìa gì quan trọng bố cũng khóa vào két.", "Cái két sắt trong phòng bố mẹ.", "Phòng bố mẹ trên tầng hai. Két đứng ở góc cửa sổ.");
        // [22/11] mã két = dòng cuối sổ thu chi 2002, nét chữ bố: "Ứng cho thằng Phong … 1.980.000" (bỏ câu đố 4 mảnh)
        Muc("tim_ma", 1, 305, () => LocTui.Co("thu_ket") && !LocTui.Co("doc:so_thu_chi_2002") && !LocTui.Co("ket_mo"), () => LocTui.Co("doc:so_thu_chi_2002") || LocTui.Co("ket_mo"),
            "Bố hay quên mã. Thế nào cũng ghi ở đâu đó.", "Giấy tờ nhà mình toàn để bên phòng làm việc của bố.", "Sổ thu chi của mẹ, trong tủ hồ sơ. Lật tới trang cuối.");
        Muc("nhap_ma", 1, 320, () => LocTui.Co("doc:so_thu_chi_2002") && !LocTui.Co("ket_mo"), () => LocTui.Co("ket_mo"),
            "Sao lại có dòng ứng tiền cho anh Phong.", "Một triệu chín trăm tám mươi...", "Anh Phong sinh năm tám mươi.");
        Muc("d1_lay_chia", 1, 330, () => LocTui.Co("ket_mo"), () => CoChia() || CuaHamMo,
            "Két mở rồi.", "Trong ấy có chùm chìa lạ.", "Chùm chìa với cái khóa treo to. Chắc là của cái cửa kia.");
        Muc("d1_tim_cua", 1, 340, () => CoChia() && !ThayCuaHam, () => ThayCuaHam || CuaHamMo,
            "Chùm chìa lạ với cái khóa treo to. Khóa cái gì đây.", "Trong nhà có chỗ nào khóa treo đâu nhỉ.", "Giếng trời sau bếp... hình như có cái cửa sắt.");
        Muc("d1_mo_cua_ham", 1, 350, () => CoChia() && ThayCuaHam, () => CuaHamMo,
            "Có chìa rồi. Thử cái cửa sắt xem.", "Cửa ở giếng trời, sau bếp.", "Bức tường bên trái giếng trời.");
        Muc("d1_bat_den", 1, 360, () => CuaHamMo && !LocTui.Co("d1_xuong_ham"), () => DenHamBat || LocTui.Co("d1_xuong_ham"),
            "Dưới đấy tối om.", "Đi mò thế này thì thấy gì. Phải có cái công tắc.", "Đầu cầu thang, chỗ có chữ viết trên tường.");
        Muc("d1_xuong_ham", 1, 370, () => CuaHamMo && DenHamBat, () => LocTui.Co("d1_xuong_ham"),
            "Đèn sáng rồi. Xuống xem có gì.", "Xuống hẳn dưới hầm.", "Xuống tận cuối thang.");
        Muc("d1_giu_huong", 1, 400, () => ChoGiuHuong(1), () => LocTui.Co("giu_huong_1"),
            "Hương trên linh cữu chắc tàn rồi.", "Bác dặn đêm nay đừng để tắt hương.", "Thắp nén mới ở bàn thờ dưới nhà. Đứng cho ngay.");
        Muc("d1_di_ngu", 1, 500, () => LocTui.Co("giu_huong_1"), () => false,
            "Muộn rồi. Đi nằm thôi.", "Về phòng mình.", "Phòng mình cạnh phòng con bé.");

        // ── Đêm 2
        Muc("d2_tham_nhim", 2, 10, () => true, () => DaTham(2),
            "Lên xem con bé thế nào.", "Nó vẫn nằm trên phòng.", "Thay cái khăn cho nó.");
        Muc("d2_goi_khong_loi", 2, 20, () => DaTham(2) && CoGoiThay && !LocNhim.daHoangLoan && !LocTui.Co("goi_thay"), () => LocTui.Co("goi_2") || LocNhim.daHoangLoan || LocTui.Co("goi_thay"),   // [19/11] gộp với 13/11: cuộc gọi không lời chỉ là sự kiện dọa — đọc sổ trước thì bỏ qua
            "Lúc nãy hình như có tiếng chuông.", "Dưới phòng khách.", "Cái điện thoại bàn.");
        Muc("d2_doc_so", 2, 30, () => true, () => LocNhim.daHoangLoan,   // [19/11] làm việc theo thứ tự nào cũng được (13/11): không chờ cuộc gọi không lời
            "Bố hay ghi chép. Chắc phải có cuốn sổ nào đấy.", "Cuốn sổ lấy trong két hôm qua.", "Đọc cho hết. Tới tận bìa sau.");
        Muc("goi_thay", 2, 40, () => CoGoiThay && LocNhim.daHoangLoan, () => LocTui.Co("goi_thay"),
            "Bố có ghi số ông thầy.", "Bìa sau cuốn sổ.", "Điện thoại dưới phòng khách.");
        Muc("lay_keo", 2, 48, () => LocTui.Co("goi_thay") && mgDanChen && vpKeo, () => LocTui.CoMon("lo_keo") || LocTui.Co("dan_chen"),
            "Dán chén thì phải có keo.", "Cửa hàng nhà mình có bán keo.", "Trong quầy cửa hàng, tầng một.");
        Muc("lay_chen_3", 2, 49, () => LocTui.Co("goi_thay") && mgDanChen && vpChen3, () => LocTui.CoMon("chen_3") || LocTui.Co("dan_chen"),
            "Ông ấy bảo còn cái chén thứ ba.", "Chén của anh Phong.", "Trên phòng thờ tầng ba.");
        Muc("dan_chen", 2, 50, () => LocTui.Co("goi_thay") && mgDanChen && vpKeo && vpChen3, () => LocTui.Co("dan_chen"),
            "Ông ấy bảo dán hai cái chén dưới hầm.", "Keo thì cửa hàng nhà mình có bán, trong quầy.", "Còn cái chén trên phòng thờ tầng ba.");
        Muc("lay_chao", 2, 51, () => LocTui.Co("goi_thay") && vpChao && choDatChao, () => LocTui.CoMon("bat_chao") || LocTui.Co("cung_chao"),
            "Còn bát cháo.", "Bác nấu cháo cho con bé từ chiều.", "Trên bàn ăn dưới bếp.");
        Muc("cung_chao", 2, 52, () => LocTui.Co("goi_thay") && vpChao && choDatChao, () => LocTui.Co("cung_chao"),
            "Còn bát cháo.", "Bác để cháo trên bàn ăn dưới bếp.", "Bưng xuống bàn thờ dưới hầm.");
        Muc("d2_giu_huong", 2, 60, () => ChoGiuHuong(2), () => LocTui.Co("giu_huong_2"),
            "Hương sắp tàn.", "Đêm nay vẫn phải giữ hương.", "Bàn thờ dưới nhà. Đứng cho ngay.");
        Muc("di_ngu", 2, 70, () => LocTui.Co("nua_tinh_2"), () => LocTui.Co("mo_2_xong"),
            "Muộn rồi. Về phòng mình ngủ.", "Phòng mình ngay cạnh phòng em.", "Nằm xuống giường đi.");

        // ── Đêm 3
        Muc("mo_kien", 3, 10, () => kienHang && LocTui.Co("kien_den"), () => LocTui.Co("mo_kien"),
            "Có cái gói ai treo ở cổng.", "Giấy dầu, buộc dây... trông quen mắt.", "Treo trên cánh cổng, phía trong sân.");
        Muc("loi_nhan", 3, 20, () => KhoaHeHu && (LocTui.Co("mo_kien") || !kienHang), () => !KhoaHeHu,
            "Chữ đỏ đấy... thấy ở đâu rồi.", "Hôm đầu mở két, dưới cuốn sổ có cái gì.", "Két sắt phòng bố mẹ, ngăn dưới.");   // [22/11] lời nhắn gấp trong giấy gói cũ
        Muc("d3_bat_den", 3, 29, () => !KhoaHeHu && !LocTui.Co("nl_giu_nhang") && ctHam && (!LocTui.Co("he_hu") || DuDoMam || LocTui.Co("nl_bay_mam")), () => DenHamBat,   // [08/12] he_hu = cảnh phòng em đã xong (huDaHe có ngay lúc hé, trong lúc còn đang chạy lên phòng em). Đèn hầm tự tắt khi lên nhà: chỉ nhắc bật khi việc kế tiếp ở dưới hầm (hé hũ / bày mâm / khấn, giữ nhang), không chen trước việc gom đồ cúng
            "Dưới hầm tối lắm.", "Bật đèn lên rồi hẵng xuống.", "Công tắc ở đầu cầu thang.");
        Muc("he_hu", 3, 30, () => !KhoaHeHu, () => LocMa.huDaHe,
            "Lễ giữ mạng. Lấy ít tóc.", "Tóc ấy để đâu.", "...Xuống xem. Hé một góc thôi. Ngồi xuống trước gầm bàn thờ.");
        // [19/11] từng món mâm cúng (thứ tự nào cũng được; gợi ý gạo → muối → mía)
        // [19/11] mâm đồng trong thùng đồ cúng cuối kho tiệm (sổ bố trang 21: năm nào mùng một cũng cúng to)
        Muc("lay_mam_dong", 3, 36, () => mgBayMam && LocTui.Co("he_hu") && canMam.Contains("mam_dong"), () => LocTui.CoMon("mam_dong") || LocTui.Co("nl_bay_mam"),
            "Mâm cúng to thế này thì bày lên cái gì.", "Năm nào mùng một bố cũng cúng to. Đồ lễ cất đâu.", "Kho hàng. Bố hay cất đồ cuối kho.");
        Muc("lay_bat_gao", 3, 37, () => mgBayMam && LocTui.Co("he_hu") && canMam.Contains("bat_gao"), () => LocTui.CoMon("bat_gao") || LocTui.Co("nl_bay_mam"),
            "Mâm còn thiếu gạo.", "Gạo để chỗ linh cữu.", "Bát gạo cạnh chỗ đặt linh cữu, phòng khách.");
        Muc("lay_bat_muoi", 3, 38, () => mgBayMam && LocTui.Co("he_hu") && canMam.Contains("bat_muoi"), () => LocTui.CoMon("bat_muoi") || LocTui.Co("nl_bay_mam"),
            "Mâm còn thiếu muối.", "Muối để chỗ linh cữu.", "Bát muối cạnh bát gạo, phòng khách.");
        Muc("lay_bo_mia", 3, 39, () => mgBayMam && LocTui.Co("he_hu") && canMam.Contains("bo_mia"), () => LocTui.CoMon("bo_mia") || LocTui.Co("nl_bay_mam"),
            "Mâm còn thiếu mía.", "Mía người ta mua cho đám.", "Bó mía để dưới bếp.");
        Muc("do_mam", 3, 40, () => mgBayMam && LocTui.Co("he_hu"), () => DuDoMam || LocTui.Co("nl_bay_mam"),
            "Mâm cúng còn thiếu đồ.", "Gạo với muối để chỗ linh cữu. Mía để dưới bếp.", "Cái mâm đồng bố cất cuối kho hàng.");
        Muc("bay_mam", 3, 41, () => mgBayMam && LocTui.Co("he_hu") && DuDoMam, () => LocTui.Co("nl_bay_mam"),
            "Đồ cúng đủ rồi.", "Ông ấy dặn bày mâm dưới hầm.", "Bày theo lời thầy. Tờ giấy chép vẫn còn trong túi.");
        Muc("nl_doc_van", 3, 50, () => LocTui.Co("nl_bay_mam") && vpVanKhan, () => LocTui.Co("nl_doc_van"),
            "Còn văn khấn.", "Đứng trước bàn thờ dưới hầm mà đọc.", "Mở trong túi, lật tới trang cuối.");
        Muc("giu_nhang", 3, 60, () => LocTui.Co("nl_doc_van") && mgGiuNhang, () => LocTui.Co("nl_giu_nhang"),
            "Còn nén nhang.", "Thắp lên rồi giữ cho nó cháy hết.", "Gió lùa thì che lại. Đừng buông tay.");
        Muc("chon_hu", 3, 70, () => LocHuCot.ChoChon, () => LocTui.Co("da_chon_hu"),
            "Còn cái hũ.", "Tiễn người ta đi mà lại khóa người ta lại à?");   // [22/11] v3.3: một câu hỏi, không nhắc sách

        // [19/11] mini game tuỳ chọn (dọn bàn nước, xếp hồ sơ, rút quần áo…): mỗi đêm nó mở một mục tuỳ chọn, xếp sau mọi việc bắt buộc
        int iMG = 0;
        foreach (var t in FindObjectsByType<LocTuongTacMG>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!t || t.loai != LocTuongTacMG.Loai.MoMiniGame || string.IsNullOrEmpty(t.id) || !t.id.StartsWith("mg_")) continue;
            var tt = t; string ten = t.ten ?? "việc vặt", cho = TenPhong(t.transform); iMG++;
            for (int d = Mathf.Max(1, t.demTu); d <= Mathf.Min(3, t.demDen); d++)
            {
                int dd = d;
                MucTuy(t.id + "_d" + d, d, 900 + iMG, () => tt && tt.HienDuoc && LocMa.dem == dd, () => !tt || tt.xong,
                    "Nhà cửa bừa quá. Làm chút việc cho khuây.", "Còn " + ten + ".", ten + " — " + cho + ".");
            }
        }
    }
    bool CoChia() => LocTui.Co("chia_ham") || LocTui.CoMon("chia_ham");

    // mục bắt buộc đang mở, thứ tự nhỏ nhất trước (bỏ qua 'tru')
    MucGoiY MucDangMo(string tru = null)
    {
        if (bangGoiY == null) DungBangGoiY();
        MucGoiY tot = null; int d = LocMa.dem;
        foreach (var m in bangGoiY)
        {
            if (m.dem != d || m.id == tru) continue;
            bool mo, xong;
            try { mo = m.mo(); xong = m.xong(); } catch { continue; }   // vật chưa dựng ở scene này → bỏ mục
            if (!mo || xong) { if (xong) bacGoiY.Remove(m.id); continue; }
            if (tot == null || (m.batBuoc && !tot.batBuoc) || (m.batBuoc == tot.batBuoc && m.thuTu < tot.thuTu)) tot = m;
        }
        return tot;
    }

    // [14/11] BỎ PHÍM H — gợi ý tự động bằng lời Khôi tự nhủ (phụ đề nghiêng như mọi câu độc thoại).
    //  · Đồng hồ "mắc" chỉ chạy khi người chơi đang tự do đi lại (không menu, không túi, không cảnh, không bị khoá) và
    //    đặt lại mỗi khi việc đứng đầu đổi → làm xong một việc là khỏi bị nhắc việc cũ.
    //  · giayMac[0] sau khi việc mở → bậc 1 (nêu việc) · giayMac[1] → bậc 2 (thu hẹp) · giayMac[2] → bậc 3 (gần như chỉ chỗ).
    //    Sau bậc 3: cứ giayNhacLai nhắc lại bậc 3 (hoặc việc song song cùng chặng), tối đa soNhacLai lần.
    //  · Không chen ngang khi Khôi đang nói câu khác; chờ câu kia xong.
    float tMac; int lapLai;
    bool daNhacMatDien;

    void NoiGoiY(MucGoiY m, int i)
    {
        i = Mathf.Clamp(i, 0, m.bac.Length - 1);
        LocTui.Noi(m.bac[i]);
        bacGoiY[m.id] = Mathf.Max(bacGoiY.TryGetValue(m.id, out int c) ? c : 0, i + 1);
    }

    // gọi mỗi khung hình từ Update (sau khi đã loại cảnh)
    void GoiYChuDong()
    {
        if (LocFirstPerson.khoa || LocTui.Mo || LocMenu.DangChe || LocNhim.dangCanh || dangKet) return;
        if (LocMa.dem == 3 && gio >= 11 && gio < gioHet && !daNhacGio11 && !LocTui.DangNoi) { daNhacGio11 = true; LocTui.Noi("Mười một giờ rồi. Qua nửa đêm là sang mùng một."); }

        // Đêm 3 mất điện: nhắc một lần mỗi đợt, rồi im để người chơi tự xoay xở
        if (LocMa.dem == 3 && LocMa.MatDien)
        {
            if (!daNhacMatDien && !LocTui.DangNoi && LocMenu.HuongDan) { daNhacMatDien = true; LocTui.Noi("Đứng yên. Đừng đi về phía nó."); }   // [22/11] chỉ khi bật hướng dẫn
            return;
        }
        daNhacMatDien = false;
        KiemKhamPha();
        CapNhatNutH();
        if (!goiYChuDong || !LocMenu.HuongDan) return;   // [22/11] Chế độ hướng dẫn tắt (mặc định): không tự nói gợi ý

        tMac += Time.deltaTime;
        if (Time.frameCount % 15 != 0) return;
        var m = MucDangMo(); var id = m != null ? m.id : null;
        if (id != mucDau) { mucDau = id; tMac = 0f; lapLai = 0; return; }
        if (m == null || LocTui.DangNoi) return;

        bacGoiY.TryGetValue(id, out int daNoi);   // số bậc đã nói cho việc này
        if (daNoi < m.bac.Length)
        {
            if (tMac < giayMac[Mathf.Min(daNoi, giayMac.Length - 1)]) return;
            NoiGoiY(m, daNoi);
            return;
        }
        // đã nói hết các bậc
        if (lapLai >= soNhacLai || tMac < giayMac[giayMac.Length - 1] + giayNhacLai * (lapLai + 1)) return;
        lapLai++;
        var khac = MucDangMo(id);
        if (khac != null && khac.batBuoc && khac.thuTu / 10 == m.thuTu / 10 && (lapLai % 2 == 1))
        {
            bacGoiY.TryGetValue(khac.id, out int k2);
            NoiGoiY(khac, k2 < khac.bac.Length ? k2 : khac.bac.Length - 1);
        }
        else NoiGoiY(m, m.bac.Length - 1);
    }

    // [19/11] bỏ bảng nhiệm vụ góc trên trái — chỉ còn lời Khôi tự nói + nút [H] Gợi ý
    void OnGUI() { LocKieuChu.Skin(); VeNutH(); }

    // ═════ [19/11] NÚT [H] GỢI Ý — hiện khi 60 s (chỉ tính lúc tự do đi lại) không xong được việc nào trong bảng / mini game nào.
    //  Bấm H → Khôi nói câu gợi ý bậc tiếp theo của việc đang mở có ưu tiên cao nhất (việc làm tự do vẫn có thứ tự ưu tiên trong bảng).
    //  Bấm xong thì nút ẩn, đếm lại 60 s. Lời Khôi tự nói (GoiYChuDong) vẫn giữ như cũ.
    [Header("Nút [H] gợi ý")]
    public float giayHienNutH = 60f;
    float tKhongTienTrien; int diemTruoc = -1; bool hienNutH; float tNutHien;
    static readonly GUIContent gcNutH = new("[H]  Gợi ý");
    public bool NutHDangHien => hienNutH;
    int DiemTienTrien()
    {
        int n = LocTuongTacMG.soLanXong;
        foreach (var m in bangGoiY) { try { if (m.xong()) n++; } catch { } }
        return n;
    }
    void CapNhatNutH()
    {
        if (bangGoiY == null) DungBangGoiY();
        if (!LocMenu.HuongDan) { hienNutH = false; tKhongTienTrien = 0f; return; }   // [22/11] Chế độ hướng dẫn tắt: không có nút [H]
        tKhongTienTrien += Time.deltaTime;
        if (Time.frameCount % 15 == 0)
        {
            int d = DiemTienTrien();
            if (d != diemTruoc) { diemTruoc = d; tKhongTienTrien = 0f; hienNutH = false; }
        }
        if (!hienNutH && tKhongTienTrien >= giayHienNutH && MucDangMo() != null) { hienNutH = true; tNutHien = Time.unscaledTime; }
        var k = Keyboard.current;
        if (hienNutH && k != null && k.hKey.wasPressedThisFrame) BamNutH();
    }
    public void BamNutH()   // tự kiểm gọi thẳng
    {
        var m = MucDangMo();
        if (m != null)
        {
            bacGoiY.TryGetValue(m.id, out int c);
            NoiGoiY(m, c);
            mucDau = m.id; tMac = 0f;
        }
        hienNutH = false; tKhongTienTrien = 0f;
    }
    void VeNutH()
    {
        if (!hienNutH || LocFirstPerson.khoa || LocTui.Mo || LocMenu.DangChe || dangCanh || dangKet || LocNhim.dangCanh) return;
        if (Event.current.type != EventType.Repaint) return;
        float k = Screen.height / 1080f, a = Mathf.Clamp01((Time.unscaledTime - tNutHien) / 0.6f);
        float nhay = 0.75f + 0.25f * Mathf.Sin((Time.unscaledTime - tNutHien) * 3f);
        var st = LocKieuChu.Lay("nut.h", LocMenu.FontChu(0), Mathf.RoundToInt(24 * k), FontStyle.Normal, TextAnchor.MiddleCenter, new Color(0.95f, 0.93f, 0.88f));
        var gc = gcNutH;
        float w = st.CalcSize(gc).x + 36 * k, h = 46 * k;
        var r = new Rect(Screen.width - w - 34 * k, Screen.height - h - 150 * k, w, h);   // trên thanh túi đồ góc dưới
        GUI.color = new Color(0, 0, 0, 0.6f * a); GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = new Color(0.86f, 0.70f, 0.42f, a * nhay); GUI.DrawTexture(new Rect(r.x, r.y, 3 * k, r.height), Texture2D.whiteTexture);
        GUI.color = new Color(1, 1, 1, a); GUI.Label(r, gc, st);
        GUI.color = Color.white;
    }
}
