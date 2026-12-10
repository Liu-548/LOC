using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// [19/11] VẬT KHÓ THẤY → ÁNH SÁNG NHẸ KHI LẠI GẦN (theo bài Tự kiểm Đêm 1/2/3 · trang "Vật tương tác cần duyệt" 19/11).
//  [10/12] CHỈ KHI BẬT CHẾ ĐỘ HƯỚNG DẪN (Cài đặt → Điều khiển, mặc định tắt): chơi thường thì vật tự sáng lên mà không có đèn nào là vô lý.
//  Mỗi vật trong danh sách có một đèn điểm nhỏ, ấm, không đổ bóng, chỉ sáng dần lên khi:
//   · người chơi trong tầm (mặc định 3,5 m), không đang mất điện, không đang bị khoá điều khiển (cảnh phim / hội thoại),
//   · vật đang làm được (gợi ý E không rỗng, đã tới đêm của nó),
//   · nhìn thấy được vật (tia từ mắt không bị cánh tủ / ngăn kéo / két đóng chắn) — nên không lộ đồ trong chỗ còn đóng.
//  Đèn đặt hơi lệch về phía người chơi và nhỉnh lên trên để mặt vật hướng về người chơi được rọi; nhịp sáng rất chậm, rất nhẹ.
//  Tự gắn khi vào cảnh nhà (không cần dựng lại scene); quét lại vài lần vì nhiều vật do cốt truyện tạo lúc chạy (mảnh giấy, lọ keo…).
public class LocNoiBat : MonoBehaviour
{
    public float tam = 3.5f, range = 0.9f, doSang = 1.2f;
    public Color mau = new Color(1f, 0.86f, 0.66f);
    bool quan;   // đối tượng quản lý (quét và gắn), không phải vật

    LocTuongTac tt; LocVatPham vp; LocCongTac ct;
    Renderer[] rs; Collider[] cs;
    Light den; float hien, tick; bool muon;
    static Transform cam, nguoi;

    // id LocVatPham cần làm nổi (bát gạo, bát muối, lọ keo, chén số ba, mảnh giấy số hai, sổ đỏ, sổ thu chi, tờ giấy của mẹ)
    static readonly HashSet<string> ID = new HashSet<string> { "bat_gao", "bat_muoi", "mam_dong", "lo_keo", "chen_3", "manh_ma_2", "so_do", "so_thu_chi_2002", "giay_ket" };
    // điểm mini game (TD_<tên>): dán chén (hầm), rút quần áo (giá phơi)
    static readonly string[] MG = { "DanChen", "RutQuanAo" };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset0() { cam = nguoi = null; SceneManager.sceneLoaded -= Nap; }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Moc() { SceneManager.sceneLoaded -= Nap; SceneManager.sceneLoaded += Nap; Nap(SceneManager.GetActiveScene(), LoadSceneMode.Single); }
    static void Nap(Scene s, LoadSceneMode m)
    {
        if (!s.IsValid() || !s.name.StartsWith("LOC_NhaLoc")) return;
        foreach (var r in s.GetRootGameObjects()) if (r.name == "_LocNoiBat") return;   // cảnh đầu: Moc và sceneLoaded có thể cùng gọi
        var g = new GameObject("_LocNoiBat"); SceneManager.MoveGameObjectToScene(g, s);
        g.AddComponent<LocNoiBat>().quan = true;
    }

    IEnumerator Start()
    {
        if (!quan) yield break;
        foreach (var t in new[] { 1.5f, 2.5f, 6f }) { yield return new WaitForSeconds(t); Quet(); }
        while (true) { yield return new WaitForSeconds(10f); Quet(); }
    }

    static void Quet()
    {
        foreach (var v in FindObjectsByType<LocVatPham>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (v && v.id != null && ID.Contains(v.id)) Gan(v.gameObject, 3.5f, 0.9f, 1.2f);
        foreach (var h in FindObjectsByType<LocHuCot>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Gan(h.gameObject, 3.5f, 1.0f, 1.3f);
        foreach (var k in FindObjectsByType<LocKetSat>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Gan(k.gameObject, 3f, 0.7f, 0.9f);
        foreach (var t in FindObjectsByType<LocTuongTac>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t && t.name.StartsWith("TD_")) foreach (var n in MG) if (t.name.Contains(n)) { Gan(t.gameObject, 3.5f, 1.0f, 1.2f); break; }
        foreach (var v in FindObjectsByType<LocVatTam>(FindObjectsInactive.Include, FindObjectsSortMode.None))   // gói hàng Đêm 3 treo trên cổng
            if (v && v.name == "VT_GoiHang") Gan(v.gameObject, 4f, 1.0f, 1.3f);
        // [10/12 chơi thử] bỏ ánh sáng nổi bật ở công tắc ("công tắc tự động sáng lên khi lại gần") — công tắc vẫn có gợi ý [E] khi nhìn vào
    }
    static void Gan(GameObject g, float tam, float range, float doSang)
    {
        if (!g || g.GetComponent<LocNoiBat>()) return;
        var n = g.AddComponent<LocNoiBat>(); n.tam = tam; n.range = range; n.doSang = doSang;
    }

    void Awake()
    {
        tt = GetComponent<LocTuongTac>(); vp = tt as LocVatPham; ct = GetComponent<LocCongTac>();
        rs = GetComponentsInChildren<Renderer>(true); cs = GetComponentsInChildren<Collider>(true);
    }

    void Update()
    {
        if (quan) return;
        if ((tick -= Time.deltaTime) <= 0f) { tick = 0.15f; muon = Muon(); }
        hien = Mathf.MoveTowards(hien, muon ? 1f : 0f, Time.deltaTime * (muon ? 1.6f : 3f));
        if (hien <= 0.001f) { if (den && den.enabled) den.enabled = false; return; }
        if (!den) TaoDen();
        var b = Bao(); var c = b.center;
        var huong = cam ? cam.position - c : Vector3.up; float d = huong.magnitude; huong = d > 0.001f ? huong / d : Vector3.up;
        float lech = Mathf.Min(0.35f, d * 0.4f);
        den.transform.position = c + huong * lech + Vector3.up * 0.15f;
        den.range = Mathf.Max(range, lech + b.extents.magnitude + 0.25f);
        den.intensity = doSang * hien * (0.88f + 0.12f * Mathf.Sin(Time.time * 1.7f + GetInstanceID()));
        den.enabled = true;
    }

    void TaoDen()
    {
        var g = new GameObject("_NoiBat"); g.transform.SetParent(transform, true);
        den = g.AddComponent<Light>(); den.type = LightType.Point; den.shadows = LightShadows.None;
        den.renderMode = LightRenderMode.ForcePixel; den.color = mau; den.intensity = 0f; den.range = range;
    }

    bool Muon()
    {
        if (!LocMenu.HuongDan) return false;   // [10/12] chơi thường: không có vật nào tự sáng lên (không thấy nguồn sáng) — chỉ là trợ giúp khi bật Chế độ hướng dẫn
        if (LocMa.MatDien || LocFirstPerson.khoa) return false;
        if (!cam)
        {
            var fp = FindAnyObjectByType<LocFirstPerson>();
            if (fp) { nguoi = fp.transform; cam = fp.cam ? fp.cam : (Camera.main ? Camera.main.transform : null); }
            if (!cam) return false;
        }
        if (vp && !vp.Toi) return false;
        if (tt && (!tt.enabled || tt.GoiY.Length == 0)) return false;
        var b = Bao();
        if ((b.center - cam.position).sqrMagnitude > tam * tam) return false;
        return ThayDuoc(b);
    }

    Bounds Bao()
    {
        bool co = false; var b = new Bounds(transform.position, Vector3.zero);
        foreach (var r in rs) if (r && r.enabled && r.gameObject.activeInHierarchy && !(r is ParticleSystemRenderer)) { if (!co) { b = r.bounds; co = true; } else b.Encapsulate(r.bounds); }
        if (!co) foreach (var k in cs) if (k && k.enabled && k.gameObject.activeInHierarchy) { if (!co) { b = k.bounds; co = true; } else b.Encapsulate(k.bounds); }
        return b;
    }

    // nhìn thấy được: một trong ba điểm của vật không bị chắn, hoặc vật chắn nằm sát ngay vật (mặt đỡ, đáy ngăn…)
    bool ThayDuoc(Bounds b)
    {
        var mat = cam.position; var c = b.center; var e = b.extents;
        var ve = (mat - c).normalized;
        Vector3[] ds = { c, c + Vector3.up * e.y * 0.8f, c + ve * Mathf.Min(e.magnitude * 0.6f, 0.15f) };
        float sat = 0.12f + e.magnitude * 0.5f;
        foreach (var p in ds)
        {
            if (!Physics.Linecast(mat, p, out var hit, ~0, QueryTriggerInteraction.Ignore)) return true;
            var h = hit.transform;
            if (h.IsChildOf(transform) || (nguoi && h.IsChildOf(nguoi))) return true;
            if ((hit.point - p).magnitude < sat) return true;
        }
        return false;
    }
}
