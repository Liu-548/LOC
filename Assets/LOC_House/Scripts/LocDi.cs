using System.Collections;
using UnityEngine;

// [21/10] NGƯỜI DÌ — người họ hàng trông nhà, chỉ có ở Đêm 1 (kịch bản v3.2 C1 "Người họ hàng").
//  Đứng chờ ở phòng khách, người chơi lại gần (≤ 3,5 m) hoặc đang nói thì quay người về phía người chơi.
//  LocCotTruyen gọi Noi(true/false) theo từng câu thoại, rồi Ve(): đi ra cổng, qua cổng thì khép cổng lại, khuất tầm nhìn thì biến mất.
public class LocDi : MonoBehaviour
{
    public static LocDi I;
    public Animator anim;
    public Vector3 huong0 = Vector3.forward;   // hướng mặt model khi rotation = identity (đo lúc dựng)
    public Vector3[] duongVe;
    public int diemCong = 2;
    public float tocDoDi = 1.1f;
    public bool daVe;
    static readonly string[] tenCong = { "CanhCong_Trai (mở)", "CanhCong_Phai (mở)" };
    bool dangDi, dangNoi; string clip = "";
    Transform nguoiChoi;

    void Awake() { I = this; }

    // [27/10 chơi thử] "chân không chạm đất": đường đi dựng sẵn nội suy thẳng giữa các điểm (qua bậc hiên, ngưỡng cửa thì lơ lửng/lún),
    //  và tư thế clip có thể nhấc gốc. Mỗi khung sau hoạt cảnh: đo bàn chân thấp nhất so với sàn ngay dưới, kéo cả người xuống/lên cho chạm.
    Transform[] banChan; Collider[] cuaToi;
    void LateUpdate()
    {
        if (banChan == null)
        {
            var l = new System.Collections.Generic.List<Transform>();
            foreach (var t in GetComponentsInChildren<Transform>(true)) if (t.name == "Toes_L" || t.name == "Toes_R" || t.name == "Foot_L" || t.name == "Foot_R") l.Add(t);
            banChan = l.ToArray(); cuaToi = GetComponentsInChildren<Collider>(true);
        }
        NamTayIK();
        NhinNguoiChoi();
        if (banChan.Length == 0) return;
        float thap = float.MaxValue; foreach (var b in banChan) if (b) thap = Mathf.Min(thap, b.position.y);
        var goc = transform.position + Vector3.up * 0.6f;
        var hits = Physics.RaycastAll(goc, Vector3.down, 1.6f, ~0, QueryTriggerInteraction.Ignore);
        float san = float.MinValue;
        foreach (var h in hits) { bool cua = false; foreach (var c in cuaToi) if (h.collider == c) { cua = true; break; } if (!cua && h.point.y > san) san = h.point.y; }
        if (san == float.MinValue) return;
        float lech = san + 0.02f - thap;   // mũi/gót chân cách sàn 2 cm
        if (Mathf.Abs(lech) > 0.004f && Mathf.Abs(lech) < 0.35f) transform.position += Vector3.up * Mathf.Clamp(lech, -0.6f * Time.deltaTime - 0.01f, 0.6f * Time.deltaTime + 0.01f);
    }
    void Start()
    {
        nguoiChoi = FindAnyObjectByType<LocFirstPerson>()?.transform;
        if (LocTui.Co("ho_hang_ve")) { daVe = true; gameObject.SetActive(false); return; }   // chơi lại đầu đêm sau đoạn này
        Clip("Dung_Cho", 0f);
    }

    void Clip(string ten, float fade = 0.3f) { if (anim && clip != ten) { clip = ten; anim.CrossFadeInFixedTime(ten, fade); } }

    // [19/11] quay người có tăng/giảm tốc (SmoothDampAngle) thay vì xoay đều như kim đồng hồ
    float quayV;
    void Quay(Vector3 toi, float doMoiGiay)
    {
        var d = toi - transform.position; d.y = 0; if (d.sqrMagnitude < 1e-4f) return;
        float muon = Vector3.SignedAngle(huong0, d, Vector3.up);
        float y = Mathf.SmoothDampAngle(transform.eulerAngles.y, muon, ref quayV, 0.28f, doMoiGiay);
        transform.rotation = Quaternion.Euler(0, y, 0);
    }

    // [19/11] đầu bác quay về phía Khôi trước rồi người mới xoay theo (cổ 40% · đầu 60%), có trễ; chớp nháy nhìn đi chỗ khác một lúc khi đứng chờ lâu
    Transform dauB, coB; float nhinYaw, nhinYawV, nhinPitch, nhinPitchV, nhinW, liecDen, liecSau = 4f, liecGoc;
    void NhinNguoiChoi()
    {
        if (!dauB) foreach (var t in GetComponentsInChildren<Transform>(true)) { if (t.name == "Head") dauB = t; if (t.name == "Neck") coB = t; }
        if (!dauB) return;
        var cam = Camera.main;
        bool muon = cam && !dangDi && (dangNoi || (cam.transform.position - transform.position).sqrMagnitude < 4.5f * 4.5f);
        nhinW = Mathf.MoveTowards(nhinW, muon ? 1f : 0f, Time.deltaTime * 1.8f);
        if (nhinW <= 0.001f) return;
        var mat = transform.rotation * huong0; mat.y = 0;
        var toi = cam.transform.position - dauB.position;
        float yaw = Mathf.Clamp(Vector3.SignedAngle(mat, new Vector3(toi.x, 0, toi.z), Vector3.up), -60f, 60f);
        float pitch = Mathf.Clamp(-Mathf.Atan2(toi.y, new Vector2(toi.x, toi.z).magnitude) * Mathf.Rad2Deg, -20f, 25f);
        if (!dangNoi && Time.time > liecSau) { liecDen = Time.time + Random.Range(1.2f, 2.5f); liecSau = liecDen + Random.Range(4f, 9f); liecGoc = Random.Range(-35f, 35f); }
        if (!dangNoi && Time.time < liecDen) { yaw = Mathf.Clamp(yaw + liecGoc, -60f, 60f); pitch += 8f; }   // nhìn xuống / đi chỗ khác một lúc (nhà có tang)
        nhinYaw = Mathf.SmoothDampAngle(nhinYaw, yaw, ref nhinYawV, 0.3f);
        nhinPitch = Mathf.SmoothDamp(nhinPitch, pitch, ref nhinPitchV, 0.3f);
        float w = Mathf.SmoothStep(0, 1, nhinW);
        var phai = Vector3.Cross(Vector3.up, mat).normalized;
        if (coB) coB.rotation = Quaternion.AngleAxis(nhinPitch * 0.4f * w, phai) * Quaternion.AngleAxis(nhinYaw * 0.4f * w, Vector3.up) * coB.rotation;
        dauB.rotation = Quaternion.AngleAxis(nhinPitch * 0.6f * w, phai) * Quaternion.AngleAxis(nhinYaw * 0.6f * w, Vector3.up) * dauB.rotation;
    }

    // [19/11] đi: tăng tốc từ đứng yên, chậm lại trước khi dừng, cắt góc ở khúc quanh; nhịp bước khớp tốc độ (đỡ trượt chân)
    float tocHt;
    void Buoc(Vector3 dich, float tocMax, bool chamLai)
    {
        var p0 = transform.position;
        float con = new Vector2(dich.x - p0.x, dich.z - p0.z).magnitude;
        float muon = chamLai ? Mathf.Min(tocMax, 0.25f + con * 1.4f) : tocMax;
        tocHt = Mathf.MoveTowards(tocHt, muon, Time.deltaTime * (muon > tocHt ? 1.6f : 2.4f));
        transform.position = Vector3.MoveTowards(p0, new Vector3(dich.x, p0.y, dich.z), tocHt * Time.deltaTime);   // độ cao do LateUpdate bám sàn
        if (anim) anim.speed = Mathf.Clamp(tocHt / Mathf.Max(0.1f, tocDoDi), 0.35f, 1.15f);
    }
    void DungBuoc() { tocHt = 0; if (anim) anim.speed = 1f; }

    void Update()
    {
        if (dangDi || !nguoiChoi) return;
        if (dangNoi || (nguoiChoi.position - transform.position).sqrMagnitude < 3.5f * 3.5f) Quay(nguoiChoi.position, 120f);
    }

    public void Noi(bool noi) { dangNoi = noi; if (!dangDi) Clip(noi ? "Dung_Noi" : "Dung_Cho"); }

    // [29/10 v3.3] "Thấy Khôi, bác bước tới, nắm lấy cánh tay anh": đi tới cách người chơi ~0,6 m rồi đưa tay phải ra nắm.
    //  Không có clip riêng — tay phải bác vươn bằng IK hai khớp (vai → khuỷu → cổ tay) đè lên hoạt cảnh đứng nói, mượt vào/ra 0,6 s.
    public IEnumerator BuocToi(Transform nc)
    {
        dangDi = true; Clip("Di_Bo", 0.25f);
        for (float t = 0; t < 4f; t += Time.deltaTime)
        {
            var d = nc.position - transform.position; d.y = 0;
            if (d.magnitude < 0.62f) break;
            Quay(nc.position, 200f);
            var dich = nc.position - d.normalized * 0.6f;
            Buoc(dich, tocDoDi * 0.8f, true);
            yield return null;
        }
        DungBuoc(); dangDi = false; Clip("Dung_Noi", 0.35f);
    }
    public void DungLai() { DungBuoc(); dangDi = false; dangNoi = false; Clip("Dung_Cho", 0.3f); }   // bị bỏ qua giữa lúc bước tới
    System.Func<Vector3> namToi; float namW; Transform vaiR, khuyuR, coTayR;
    public void NamTay(System.Func<Vector3> toi) { if (toi != null) namToi = toi; namBat = toi != null; }
    bool namBat;
#if UNITY_EDITOR
    // thử trong Editor (LocThuTay "bac"): vươn tay ngay tới p, rồi ThuTha() trả xương về như cũ
    Quaternion qVai, qKhuyu;
    public void ThuNam(Vector3 p)
    {
        if (!vaiR) foreach (var t in GetComponentsInChildren<Transform>(true)) { if (t.name == "UpperArm_R") vaiR = t; if (t.name == "LowerArm_R") khuyuR = t; if (t.name == "Hand_R") coTayR = t; }
        if (vaiR) { qVai = vaiR.localRotation; qKhuyu = khuyuR.localRotation; }
        namToi = () => p; namBat = true; namW = 1f; NamTayIK();
    }
    public string ThuBao() => vaiR ? $"vai {vaiR.position} khuỷu {khuyuR.position} cổ tay {coTayR.position}" : "không thấy xương tay phải";
    public void ThuTha() { if (vaiR) { vaiR.localRotation = qVai; khuyuR.localRotation = qKhuyu; } namBat = false; namW = 0f; }
#endif
    void NamTayIK()
    {
        namW = Mathf.MoveTowards(namW, namBat ? 1f : 0f, Time.deltaTime / 0.6f);
        if (namW <= 0f || namToi == null) return;
        if (!vaiR) foreach (var t in GetComponentsInChildren<Transform>(true)) { if (t.name == "UpperArm_R") vaiR = t; if (t.name == "LowerArm_R") khuyuR = t; if (t.name == "Hand_R") coTayR = t; }
        if (!vaiR || !khuyuR || !coTayR) return;
        var dich = namToi();
        var a = vaiR.position; float la = (khuyuR.position - a).magnitude, lb = (coTayR.position - khuyuR.position).magnitude;
        var ve = dich - a; var huong = ve.normalized; float d = Mathf.Clamp(ve.magnitude, 0.05f, la + lb - 0.002f);
        float cosA = Mathf.Clamp((la * la + d * d - lb * lb) / (2f * la * d), -1f, 1f);
        var cuc = Vector3.down + transform.right * 0.6f;   // khuỷu chĩa xuống, hơi ra ngoài (bên phải của bác)
        var vuong = Vector3.ProjectOnPlane(cuc, huong).normalized;
        var khuyu = a + huong * (la * cosA) + vuong * (la * Mathf.Sqrt(1f - cosA * cosA));
        vaiR.rotation = Quaternion.Slerp(vaiR.rotation, Quaternion.FromToRotation(khuyuR.position - a, khuyu - a) * vaiR.rotation, namW);
        khuyuR.rotation = Quaternion.Slerp(khuyuR.rotation, Quaternion.FromToRotation(coTayR.position - khuyuR.position, dich - khuyuR.position) * khuyuR.rotation, namW);
    }

    public void Ve() { if (!dangDi && gameObject.activeInHierarchy) StartCoroutine(DiVe()); }

    IEnumerator DiVe()
    {
        dangDi = true; dangNoi = false;
        var col = GetComponent<Collider>(); if (col) col.enabled = false;
        // quay về phía cửa trước rồi mới bước
        for (float t = 0; t < 0.8f; t += Time.deltaTime) { Quay(duongVe[0], 200f); yield return null; }
        Clip("Di_Bo", 0.35f); tocHt = 0.2f;
        for (int i = 0; i < duongVe.Length; i++)
        {
            if (i == diemCong) foreach (var n in tenCong) GameObject.Find(n)?.GetComponent<LocDoor>()?.DatNgay(true);
            var dich = duongVe[i];
            bool cuoi = i == duongVe.Length - 1;
            float catGoc = cuoi || i == diemCong || i == diemCong + 1 ? 0.2f : 0.45f;   // qua cổng thì đi sát điểm, chỗ khác cắt góc cho mềm
            while (new Vector2(dich.x - transform.position.x, dich.z - transform.position.z).sqrMagnitude > catGoc * catGoc)
            {
                Quay(dich, 220f);
                Buoc(dich, tocDoDi, cuoi);
                if (i > diemCong + 0 && Khuat()) { XongVe(); yield break; }
                yield return null;
            }
            if (i == diemCong + 1) foreach (var n in tenCong) GameObject.Find(n)?.GetComponent<LocDoor>()?.DatNgay(false);   // ra khỏi cổng thì khép lại
        }
        XongVe();
    }

    // đã ra khỏi cổng: người chơi không nhìn thấy, hoặc đã xa
    bool Khuat()
    {
        var cam = Camera.main; if (!cam) return true;
        if ((cam.transform.position - transform.position).sqrMagnitude > 14f * 14f) return true;
        var v = cam.WorldToViewportPoint(transform.position + Vector3.up * 0.9f);
        return v.z < 0 || v.x < -0.1f || v.x > 1.1f || v.y < -0.1f || v.y > 1.1f;
    }

    void XongVe()
    {
        foreach (var n in tenCong) GameObject.Find(n)?.GetComponent<LocDoor>()?.DatNgay(false);
        daVe = true; gameObject.SetActive(false);
    }
}
