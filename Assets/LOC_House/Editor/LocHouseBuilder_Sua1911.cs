using System.Linq;
using System.Text;
using UnityEngine;

// [19/11] Sửa theo bài Tự kiểm Đêm 1/2/3 (trang "Vật tương tác cần duyệt" 19/11): vật quá nhỏ trên màn hình → to lên vừa phải.
//  Gọi trong Build() trước GamePlay() để hộp va chạm của món nhặt được đo theo cỡ mới. Giữ nguyên đáy (vẫn nằm trên mặt đỡ) và tâm ngang.
//  Phần "tối / bị che" xử lý lúc chạy bằng LocNoiBat (đèn nhỏ sáng dần khi lại gần, chỉ khi nhìn thấy được vật).
//  Ghi kết quả: Assets/LOC_House/BaoCao_Sua1911.txt
public static partial class LocHouseBuilder
{
    static void Sua1911()
    {
        var log = new StringBuilder("SỬA 19/11 — " + System.DateTime.Now.ToString("dd/MM HH:mm") + "\n");
        void Buoc(string ten, System.Action a) { try { a(); } catch (System.Exception e) { log.AppendLine("LỖI " + ten + ": " + e.Message); Debug.LogException(e); } }
        // bát gạo, bát muối dưới đầu linh cữu: 0,19 % màn hình ở 1,6 m → ×1,4 (bát ăn cơm cỡ to, vẫn hợp với bát cúng)
        Buoc("bát gạo", () => To("LOC_BatGao", 1.4f, log));
        Buoc("bát muối", () => To("LOC_BatMuoi", 1.4f, log));
        // lọ keo trong ngăn quầy: 0,15 % ở 1,2 m → ×1,35 nhưng không cao quá lòng ngăn kéo
        Buoc("lọ keo", () => To("LoKeo", 1.35f, log, trongNgan: true));
        // chén số ba trên bàn thờ ông bà: 0,34 % ở 0,7 m → ×1,2 (vẫn là chén nước thờ)
        Buoc("chén số ba", () => To("VP_ChenSo3", 1.2f, log));
        System.IO.File.WriteAllText("Assets/LOC_House/BaoCao_Sua1911.txt", log.ToString());
    }

    static void To(string ten, float k, StringBuilder log, bool trongNgan = false)
    {
        var ds = TatCa(ten).ToList();
        if (ds.Count == 0) { log.AppendLine($"  không thấy {ten}"); return; }
        foreach (var t in ds)
        {
            if (ds.Any(o => o != t && t.IsChildOf(o))) continue;   // trùng tên lồng nhau: chỉ phóng cái ngoài cùng
            // nhóm Dem2/Dem3 đã ẩn ở bước này → bật tạm tổ tiên để đo hộp bao (Renderer.bounds của vật ẩn = rỗng)
            var an = t.GetComponentsInParent<Transform>(true).Where(p => !p.gameObject.activeSelf).ToList();
            foreach (var p in an) p.gameObject.SetActive(true);
            try { To1(t, k, log, trongNgan); } finally { foreach (var p in an) p.gameObject.SetActive(false); }
        }
    }

    static void To1(Transform t, float k, StringBuilder log, bool trongNgan)
    {
        {
            var b0 = BaoR(t); if (b0 == null) { log.AppendLine($"  {PathOf(t)}: không có lưới"); return; }
            float he = k;
            if (trongNgan)
            {
                // trần lòng ngăn ≈ đỉnh hộp bao của cánh ngăn kéo (LocDoor) chứa nó, chừa 1,5 cm
                var ngan = t.GetComponentsInParent<LocDoor>(true).FirstOrDefault();
                var bn = ngan ? BaoR(ngan.transform) : null;
                if (bn != null)
                {
                    float tran = bn.Value.max.y - 0.015f, cao = b0.Value.size.y;
                    if (cao > 0.001f) he = Mathf.Clamp(Mathf.Min(k, (tran - b0.Value.min.y) / cao), 1f, k);
                }
                else log.AppendLine($"  {PathOf(t)}: không thấy ngăn kéo chứa nó — phóng ×{k} không giới hạn");
            }
            if (he <= 1.001f) { log.AppendLine($"  {PathOf(t)}: không còn chỗ để to lên"); return; }
            var c = b0.Value.center; float y = b0.Value.min.y;
            t.localScale *= he;
            DatDay(t, y, c.x, c.z);
            var b1 = BaoR(t).Value;
            log.AppendLine($"  {PathOf(t)}: ×{he:0.00}  cỡ {b0.Value.size.x * 100:0.0}×{b0.Value.size.y * 100:0.0}×{b0.Value.size.z * 100:0.0} → {b1.size.x * 100:0.0}×{b1.size.y * 100:0.0}×{b1.size.z * 100:0.0} cm");
        }
    }
}
