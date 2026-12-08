using UnityEngine;

// ĐÊM 1 — đường tới mã két (kịch bản v3.3, chốt 22/11):
//  · Thăm em xong → tiếng đập cửa sắt vọng từ hầm (2 lần) dụ người chơi tới giếng trời; Khôi coi là nghe nhầm.
//  · Mã két = dòng cuối sổ thu chi 2002, nét chữ bố: "4/8 Ứng cho thằng Phong … 1.980.000" → đọc xong Khôi ngẫm, người chơi tự ghép 1980.
//  (Câu đố 4 mảnh giấy 14/11 đã bỏ 22/11, code xoá 08/12 — xem git 3800f21 nếu cần lại.)
public partial class LocCotTruyen
{
    // gọi từ Dem1() mỗi khung hình
    void Dem1ManhMa()
    {
        if (!fp || !cuaHamT) return;
        var p = fp.transform.position;
        // tiếng đập cửa sắt vọng lên từ hầm — dụ người chơi tới giếng trời
        //  lần 1: ~6 s sau cảnh Khôi vỡ (đang ở tầng 2) → nghe vọng xuống, Khôi: "Tiếng gì dưới nhà?" → nhiệm vụ xuống tầng 1 tìm
        //  lần 2: xuống tầng 1, trong ~10 m quanh giếng trời mà chưa thấy cửa → đập lại, rõ hướng hơn
        if (LocTui.Co("khoi_vo") && !ThayCuaHam && !LocFirstPerson.khoa && !dangCanh && !LocTui.Mo)
        {
            if (!LocTui.Co("go_ham"))
            {
                tChoGo += Time.deltaTime;
                if (tChoGo > 6f && !LocTui.DangNoi)
                {
                    LocTui.Dat("go_ham");
                    Dap(0.75f, 0.55f);
                    StartCoroutine(NoiSau(2.6f, "...Tiếng gì dưới nhà?", "Như ai đập cửa sắt.", "...Chắc nhà bên."));
                }
            }
            else if (!LocTui.Co("go_ham_2"))
            {
                var v = cuaHamT.position - p; float doc = Mathf.Abs(v.y); v.y = 0;
                if (doc < 2.2f && v.magnitude < 10f)
                {
                    LocTui.Dat("go_ham_2");
                    Dap(0.6f, 1f);
                    StartCoroutine(NoiSau(2.4f, "Lại nữa.", "Phía sau bếp.", "...Hay mình nghe nhầm."));
                }
            }
        }
        if (LocTui.Co("ket_mo") || LocTui.Mo) return;
        // [22/11] đọc xong sổ thu chi (gấp sổ lại) → Khôi ngẫm dòng cuối của bố
        if (LocTui.Co("doc:so_thu_chi_2002") && !LocTui.Co("thay_dong_bo") && !LocTui.DangNoi)
        {
            LocTui.Dat("thay_dong_bo");
            LocTui.Noi("Dòng cuối không phải chữ mẹ. Chữ bố.", "Ứng cho anh Phong?", "Anh mất sáu năm rồi.", "...Còn sống thì năm nay anh hai mươi hai.");
        }
    }
    float tChoGo;
    // tiếng đập trầm, như vọng từ dưới đất lên; khong = 0..1 (1 = hẳn 3D tại cửa, thấp = nghe được từ xa / tầng trên)
    void Dap(float vol, float khong)
    {
        var c = LocAm.Lay("GM_DapCua"); if (!c || !cuaHamT) return;
        var g = new GameObject("_Am_GoHam"); g.transform.position = cuaHamT.position + Vector3.down * 0.8f;
        var a = g.AddComponent<AudioSource>(); a.clip = c; a.volume = vol; a.pitch = 0.82f; a.spatialBlend = khong;
        a.minDistance = 2f; a.maxDistance = 30f; a.rolloffMode = AudioRolloffMode.Logarithmic;
        var lp = g.AddComponent<AudioLowPassFilter>(); lp.cutoffFrequency = khong < 1f ? 900f : 1800f;   // nghe đục, như cách một lớp sàn
        a.Play(); Destroy(g, c.length / 0.82f + 0.2f);
    }
    System.Collections.IEnumerator NoiSau(float giay, params string[] dong) { yield return new WaitForSeconds(giay); LocTui.Noi(dong); }
}
