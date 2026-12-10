using System.Linq;
using System.Text;
using UnityEngine;

// [08/12] Chơi thử 3 đêm (BAO_CAO_CHOI_THU_08-12): các chỗ BẮT BUỘC phải tới ở Đêm 1 tối gần như đen (độ sáng vùng giữa ảnh 0,02–0,03):
//  két sắt (góc cửa sổ phòng bố mẹ, cách đèn ốp trần ~4 m), tủ hồ sơ (đèn phòng làm việc chỉ 0,4), cửa sắt giếng trời, công tắc đầu thang hầm.
//  Chỉ chỉnh đèn có thật trong cảnh (thấy được bóng/máng đèn) — [10/12] không đặt nguồn sáng vô hình ngay tại chỗ cần sáng.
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
        Tang("GiengTroi", 7f, 1.1f);     // cửa sắt xuống hầm + công tắc đầu thang hầm (đèn ở tường sau, cách cửa ~3 m)

        // [10/12] bỏ 3 đèn "ánh hắt" vô hình đặt sát két sắt, cửa sắt giếng trời, công tắc hầm: chỗ đó tự sáng lên mà không có nguồn sáng nào nhìn thấy.
        //  Giờ chỉ dùng đèn có thật: két sắt ← đèn ốp trần phòng bố mẹ (mạnh hơn, tầm xa hơn); cửa sắt + công tắc hầm ← đèn tuýp giếng trời
        //  dời sang tường sau, đối diện cửa (LocHouseBuilder.Tang1).
        Tang("BoMe_OpTran", 8f, 1.6f);   // két sắt góc cửa sổ, cách đèn ~4,6 m
        System.IO.File.WriteAllText("Assets/LOC_House/BaoCao_Sua0812.txt", log.ToString());
    }
}
