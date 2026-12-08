using System.Linq;
using System.Text;
using UnityEngine;

// [08/12] Chơi thử 3 đêm (BAO_CAO_CHOI_THU_08-12): các chỗ BẮT BUỘC phải tới ở Đêm 1 tối gần như đen (độ sáng vùng giữa ảnh 0,02–0,03):
//  két sắt (góc cửa sổ phòng bố mẹ, cách đèn ốp trần ~4 m), tủ hồ sơ (đèn phòng làm việc chỉ 0,4), cửa sắt giếng trời, công tắc đầu thang hầm.
//  Thêm ánh hắt nhỏ có lý do trong cảnh (đèn đường qua cửa sổ, ánh từ giếng trời) — không bóng đổ, tầm ngắn, vẫn tắt theo mất điện (LocMa gom mọi đèn điểm).
//  Gọi trong Build() ngay sau Sua0211. Ghi kết quả: Assets/LOC_House/BaoCao_Sua0812.txt
public static partial class LocHouseBuilder
{
    static void Sua0812()
    {
        var log = new StringBuilder("SỬA 08/12 — ánh hắt chỗ bắt buộc Đêm 1\n");
        Light Den(string ten) => root.GetComponentsInChildren<Light>(true).FirstOrDefault(l => l.name == "Den_" + ten);
        void Tang(string ten, float range, float intensity)
        {
            var l = Den(ten); if (!l) { log.AppendLine("  KHÔNG THẤY đèn " + ten); return; }
            log.AppendLine($"  {l.name}: tầm {l.range:0.0} → {range:0.0}, cường độ {l.intensity:0.00} → {intensity:0.00}");
            l.range = range; l.intensity = intensity;
        }
        Tang("LamViec", 5f, 0.8f);       // tủ hồ sơ sổ thu chi
        Tang("GiengTroi", 6f, 0.85f);    // cửa sắt xuống hầm

        var old = cur; cur = G("DenHat_0812");
        // két sắt đứng (x 0,05–0,55 · z 0,02–0,47, sàn T2): ánh đèn đường hắt qua cửa sổ mặt tiền, lạnh
        L("Hat_KetSat_DenDuong", 0.95f, Y2 + 1.75f, 0.85f, "#C6D4F0", 2.2f, 0.6f, false);
        // công tắc hầm (-1,5 · 18,1, quay +X): ánh từ giếng trời lọt vào đầu hộp thang (tên không chứa "Ham": để đèn này tắt theo mất điện như đèn nhà)
        L("Hat_DauThangXuong", -0.9f, 1.9f, 18.1f, "#FFD9A8", 1.3f, 0.12f, false);   // lần 1 (0,35 m · 0,5) rọi loá cả mảng tường → lùi xa, rất nhẹ
        // cửa sắt (khung -0,1 · 18,5, mặt quay +X, sơn xanh tối): đèn giếng trời gắn tường xa nên cánh cửa vẫn đen → ánh hắt ngang ngực từ giữa giếng trời
        L("Hat_CuaSat_GiengTroi", 1.0f, 1.6f, 18.4f, "#FFE3B8", 2.4f, 0.55f, false);
        cur = old;
        log.AppendLine("  thêm Den_Hat_KetSat_DenDuong, Den_Hat_DauThangXuong, Den_Hat_CuaSat_GiengTroi");
        System.IO.File.WriteAllText("Assets/LOC_House/BaoCao_Sua0812.txt", log.ToString());
    }
}
