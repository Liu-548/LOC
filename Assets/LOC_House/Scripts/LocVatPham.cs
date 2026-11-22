using UnityEngine;

// [6/10] Món đồ trong nhà (kịch bản v3.1 mục 6.1, 8): nhặt vào túi (Tab), đọc tại chỗ, hoặc chỉ xem — một câu độc thoại.
public class LocVatPham : LocTuongTac
{
    public enum Kieu { Nhat, Doc, Xem }   // Nhat: vào túi · Doc: đọc tại chỗ, không lấy · Xem: chỉ độc thoại
    public string id, ten;
    public Kieu kieu = Kieu.Nhat;
    [TextArea] public string ghiChu;          // dòng mô tả trong túi
    [TextArea(3, 12)] public string[] trang;  // nội dung đọc được (rỗng = không đọc)
    public string[] khiNhat;                  // độc thoại khi nhặt / đọc / xem
    public int tuDem = 1;                     // trước đêm này chưa động vào được
    public string chuaToi = "";               // câu nói khi chưa tới đêm ("" = không hiện gợi ý)
    public int docTuDem;                      // mở đọc trong túi trước đêm này → chuaDoc
    public string chuaDoc = "Mai hẵng đọc.";
    public bool docKhiNhat;                   // [14/11] nhặt xong mở ra đọc ngay (mảnh giấy câu đố mã két)
    public string canCo, chuaCo;              // [v3.3] cần cờ này mới lấy được (vd thắp hương ông bà trước khi mở tủ thờ)
    bool ThieuCo => !string.IsNullOrEmpty(canCo) && !LocTui.Co(canCo);

    // [22/11] sổ thu chi 2002 (nướng sẵn trong scene): mã két quay về v3.3 — dòng cuối nét chữ bố "Ứng cho thằng Phong … 1.980.000".
    //  Sửa cả scene dựng trước 22/11: bỏ trang mảnh giấy "Số thứ nhất", đổi dòng "Để riêng cho thằng Phong … 2.000.000".
    void Awake()
    {
        if (id != "so_thu_chi_2002" || trang == null) return;
        var l = new System.Collections.Generic.List<string>();
        foreach (var t0 in trang)
        {
            if (t0 == null || t0.Contains("Số thứ nhất")) continue;
            var t = t0;
            if (t.Contains("Để riêng cho thằng Phong"))
                t = t.Replace("4/8      Để riêng cho thằng Phong ....... 2.000.000", "<size=23><i>4/8      Ứng cho thằng Phong ....... 1.980.000</i></size>");
            l.Add(t);
        }
        trang = l.ToArray();
    }

    public bool Toi => LocMa.dem >= tuDem;
    public bool DocDuoc => trang != null && trang.Length > 0 && LocMa.dem >= docTuDem;

    public override string GoiY =>
        !Toi ? (chuaToi.Length > 0 ? "[E] " + ten : "")
        : ThieuCo ? "[E] " + ten
        : kieu == Kieu.Nhat ? "[E] Lấy " + ten : kieu == Kieu.Doc ? "[E] Đọc " + ten : "[E] " + ten;

    public override void Bam()
    {
        if (!Toi) { LocTui.Noi(chuaToi); return; }
        if (ThieuCo) { LocTui.Noi(chuaCo); return; }
        if (kieu == Kieu.Nhat) { LocTui.Them(this); gameObject.SetActive(false); if (docKhiNhat && DocDuoc) LocTui.Doc(this); }
        else if (kieu == Kieu.Doc) LocTui.Doc(this);
        LocTui.Noi(khiNhat);
    }
}
