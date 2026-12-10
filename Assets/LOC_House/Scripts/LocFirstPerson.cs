using UnityEngine;
using UnityEngine.InputSystem;

// Đi bộ góc nhìn thứ nhất để kiểm tra nhà LỘC. WASD + chuột, Shift chạy, C/Ctrl ngồi, Esc nhả chuột, click để khoá lại.
[RequireComponent(typeof(CharacterController))]
public class LocFirstPerson : MonoBehaviour
{
    public Transform cam;
    public float speed = 2.2f, look = 0.12f;
    CharacterController cc;
    float pitch, vy;
    // [21/10] ngồi xổm (C hoặc Ctrl, bấm bật/tắt): mắt 1,52 → 0,95 m, đi chậm một nửa — để nhìn/bấm đồ dưới thấp (gầm bàn thờ, ngăn tủ dưới)
    public static bool ngoi;
    public float matNgoi = 0.95f;
    float matDung, camY, ccCao, camX; Vector3 ccTam;
    // [22/10] lắc camera theo bước chân (kịch bản D1: "lắc rất nhẹ"). 0 = tắt · 1 = nhẹ · 1,8 = vừa — đặt từ Cài đặt
    public static float lac = 1f;
    float pha, lacW, tRoiDat;
    // [19/11] chuyển động tự nhiên hơn: tăng/giảm tốc khi đi, ngồi/đứng mượt, nhún khi tiếp đất, thở nhẹ khi đứng yên, nghiêng đầu rất nhẹ theo bước
    Vector3 vNgang; float camYV, dip, dipV, roll; bool chamDatTruoc = true;
    string goiY = "";   // dòng gợi ý "[E] ..." khi đang nhìn cửa/công tắc
    // [27/10 chơi thử] nhảy (Space) · tự cúi đầu khi phía trước vướng đầu mà thân lọt (gầm thang hầm, mép sàn lên gác) · chấm giữa màn hình
    public float cuiCao = 1.2f;   // [22/11] bỏ nhảy (Space) — game không cần nhảy
    // [22/11] chạy bắt buộc (đoạn hoảng loạn Đêm 2: Khôi chạy lên phòng em): tốc độ chạy, lắc đầu mạnh và nhanh hơn, người đổ về trước, góc nhìn rộng ra
    public static bool chay;
    // [22/11] cảnh cổng sáng mùng một: chỉ cho tương tác các vật được phép (cửa, công tắc vẫn dùng được); null = như thường
    public static System.Func<LocTuongTac, bool> chiChoVat;
    public static float phaBuoc;   // pha bước chân (LocTay đánh tay khi chạy)
    float fovGoc = -1f, chayW; bool fovDoi;
    public static bool chamGiua = true;
    bool tuCui; float hetCui;
    public string GoiYDangHien => goiY;   // tự kiểm đọc
    // [21/10] tia từ mắt, bỏ qua va chạm của chính người chơi (mắt 1,52 nằm trong đầu khối CharacterController nên tia nhìn xuống trúng chính mình)
    static readonly RaycastHit[] tiaHB = new RaycastHit[16];
    public bool Tia(Vector3 huong, float xa, out RaycastHit hit)
    {
        hit = default; float gan = float.MaxValue; bool co = false;
        int n = Physics.RaycastNonAlloc(cam.position, huong, tiaHB, xa, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
            if (tiaHB[i].collider != cc && tiaHB[i].distance < gan) { gan = tiaHB[i].distance; hit = tiaHB[i]; co = true; }
        return co;
    }

    // [3/10] cảnh khoá + phụ đề + màn đen (LocMa dùng)
    public static bool khoa;            // true: không nhìn/đi/tương tác
    public static float den;            // 0..1: phủ đen toàn màn hình
    public static string chuGiua;       // chữ trắng giữa màn hình (Death Ending)
    static string phuDe; static bool phuDeNghieng; static float phuDeHet;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void Reset0() { chiChoVat = null; chay = false; khoa = false; den = 0; chuGiua = null; phuDe = null; ngoi = false; boQua = false; thoaiDen = 0; }
    // nghieng = độc thoại nội tâm (chữ nghiêng, xám nhạt, không tên) — kịch bản 6.2
    public static void PhuDe(string s, float giay, bool nghieng = true) { phuDe = s; phuDeNghieng = nghieng; phuDeHet = Time.time + giay * nhanChu; }
    // [1/11] click chuột trái = sang câu thoại tiếp (giữ Enter = bỏ qua cả đoạn — LocCotTruyen/LocXeBuyt)
    public static bool BamTiep() { var m = Mouse.current; return m != null && m.leftButton.wasPressedThisFrame && !LocMenu.DangChe && !LocTui.Mo; }
    public static System.Collections.IEnumerator Cho(float giay)
    {
        for (float t = 0; t < giay; t += Time.deltaTime) { yield return null; if (BamTiep()) { phuDeHet = Time.time; yield break; } }
    }
    public static bool GiuBoQua(Keyboard k) => k != null && (k.enterKey.isPressed || k.numpadEnterKey.isPressed) && !LocMenu.DangChe;
    public const string CHU_BO_QUA = "Click: câu tiếp   ·   Giữ Enter: bỏ qua";
    // [3/11] hội thoại: mọi chỗ chờ thoại (ChoThoai, LocNhim.Noi/Cho) gọi DangNoi() mỗi khung → còn hội thoại thì đứng yên (vẫn nhìn, vẫn E).
    //  Giữ Enter 0,8 s → boQua: mọi chỗ chờ thoại trả về ngay = tua tới hết đoạn (cờ cốt truyện ở cuối đoạn vẫn được đặt). Hết thoại 0,6 s thì tự nhả.
    //  Độc thoại nội tâm (LocTui.Noi) không tính là hội thoại. Xe buýt mở đầu có cách bỏ qua riêng (LocXeBuyt).
    static float thoaiDen, giuEnter; public static bool boQua;
    public static bool tuTua;   // [19/11] tự kiểm theo đêm: tự tua mọi hội thoại (như giữ Enter)
    public static void DangNoi() => thoaiDen = Time.time + 0.6f;
    public static bool DangHoiThoai => Time.time < thoaiDen || (LocCotTruyen.I && LocCotTruyen.I.DangDoanBoQua);
    public static System.Collections.IEnumerator ChoThoai(float giay)
    {
        for (float t = 0; t < giay && !boQua; t += Time.deltaTime) { DangNoi(); yield return null; if (BamTiep()) { phuDeHet = Time.time; yield break; } }
        if (boQua) phuDeHet = Time.time;
    }
    // [22/10] cài đặt (LocMenu): đảo trục dọc · cỡ chữ phụ đề (ở 1080p) · độ đậm nền sau chữ · hệ số thời gian hiện chữ
    public static bool daoTruc; public static int coChu = 24; public static float nenChu = 0.45f, nhanChu = 1f;

    // dịch chuyển tức thời + quay nhìn về điểm nhin
    public void DatTuThe(Vector3 pos, Vector3 nhin)
    {
        if (!cc) cc = GetComponent<CharacterController>();
        cc.enabled = false; transform.position = pos; cc.enabled = true;
        var d = nhin - (pos + Vector3.up * (cam ? cam.localPosition.y : 1.52f));
        var dp = new Vector3(d.x, 0, d.z);
        if (dp.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(dp, Vector3.up);
        pitch = Mathf.Clamp(-Mathf.Atan2(d.y, dp.magnitude) * Mathf.Rad2Deg, -85, 85);
        if (cam) cam.localEulerAngles = new Vector3(pitch, 0, 0);
        vy = 0; vNgang = Vector3.zero; dip = dipV = 0;
    }

    // [22/11] dừng chạy ngay (cảnh khoá tiếp quản camera): trả góc nhìn, bỏ đổ người
    public void HetChay()
    {
        chay = false; chayW = 0;
        var cm = cam ? cam.GetComponent<Camera>() : null;
        if (cm && fovDoi && fovGoc > 0) cm.fieldOfView = fovGoc;
        fovDoi = false;
    }

    int buocTruoc;
    void Start()
    {
        cc = GetComponent<CharacterController>();
        if (cam && cam.GetComponent<Camera>() is Camera c0) c0.farClipPlane = 250f;   // [1/11] mặc định 1000 → vật nhỏ ở xa nháy (độ chính xác chiều sâu)
        Cursor.lockState = CursorLockMode.Locked;
        matDung = camY = cam ? cam.localPosition.y : 1.52f; ccCao = cc.height; ccTam = cc.center; camX = cam ? cam.localPosition.x : 0;
        // [27/10 chơi thử] "chân không chạm đất": skin 0,08 làm khối người chơi lơ lửng 8 cm và dễ mắc mép bậc → 0,03 (≈ 10% bán kính như Unity khuyên)
        if (cc.skinWidth > 0.035f) cc.skinWidth = 0.03f;
    }

    void Update()
    {
        var k = Keyboard.current; var m = Mouse.current;
        if (k == null || m == null) return;
        if (k.escapeKey.wasPressedThisFrame && !LocTui.Mo) Cursor.lockState = CursorLockMode.None;
        if (m.leftButton.wasPressedThisFrame && !khoa) Cursor.lockState = CursorLockMode.Locked;   // mini game cần chuột tự do
        // [1/11] ngoài menu / mini game không bao giờ hiện con trỏ hệ thống (đọc sổ thu chi từng hiện con trỏ)
        if (!LocMenu.DangChe && LocMiniGame.hienTai == null) { Cursor.visible = false; if (LocTui.Mo && Application.isFocused) Cursor.lockState = CursorLockMode.Locked; }
        goiY = "";
        if (DangHoiThoai && !LocMenu.DangChe) { giuEnter = GiuBoQua(k) ? giuEnter + Time.deltaTime : 0; if (giuEnter >= 0.8f || tuTua) { boQua = true; phuDeHet = Time.time; } }
        else { boQua = false; giuEnter = 0; }
        if (khoa || LocTui.Mo || LocXeBuyt.dangChay) return;   // [25/10] trên xe buýt mở đầu: LocXeBuyt tự lo nhìn

        if (k.cKey.wasPressedThisFrame || k.leftCtrlKey.wasPressedThisFrame)
        {
            if (!ngoi) ngoi = true;
            else if (!Tia(Vector3.up, matDung - camY + 0.12f, out _)) ngoi = false;   // trên đầu vướng thì chưa đứng được
        }
        float f0 = (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0), r0 = (k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0);
        TuCui((transform.forward * f0 + transform.right * r0).normalized);
        float cao = ngoi ? matNgoi + 0.1f : tuCui ? cuiCao : ccCao;
        cc.height = cao; cc.center = new Vector3(ccTam.x, ccTam.y - (ccCao - cao) / 2f, ccTam.z);   // giữ nguyên đáy
        camY = Mathf.SmoothDamp(camY, ngoi ? matNgoi : tuCui ? cuiCao - 0.12f : matDung, ref camYV, tuCui ? 0.12f : 0.2f);
        cam.localPosition = new Vector3(cam.localPosition.x, camY, cam.localPosition.z);

        if (Cursor.lockState == CursorLockMode.Locked)
        {
            var d = m.delta.ReadValue() * look;
            transform.Rotate(0, d.x, 0);
            pitch = Mathf.Clamp(pitch - (daoTruc ? -d.y : d.y), -85, 85);
            cam.localEulerAngles = new Vector3(pitch, 0, 0);
        }

        // [23/10] radio phòng khách (trên nóc tủ tivi): nhìn vào radio rồi nhấn E → bật/tắt (hộp va chạm của tủ chắn tia nên dò riêng)
        var rd = LocRadio.I;
        bool radio = cam && rd && !rd.khoa && rd.NhinTrung(cam, TamVoiRadio);
        if (radio) { goiY = rd.GoiY; if (k.eKey.wasPressedThisFrame) rd.Toggle(); }

        // tương tác: nhìn vào cánh cửa / công tắc / hũ rồi nhấn E
        if (!radio && cam && Tia(cam.forward, 2.6f, out var hit))
        {
            var d = hit.collider.GetComponentInParent<LocDoor>();
            var tt = hit.collider.GetComponentInParent<LocTuongTac>();   // [6/10] món đồ, két sắt…
            if (tt && (tt.GoiY.Length == 0 || !tt.NhanTai(hit.point))) tt = null;   // [27/10] vật to: chỉ vùng bấm thật
            if (tt && chiChoVat != null && !chiChoVat(tt)) tt = null;
            if (chay) tt = null;   // [08/12] đang chạy lên phòng em (Đêm 2 hoảng loạn / Đêm 3 sau hé hũ): chỉ cửa, công tắc
            if (d && tt) { if (tt.transform.IsChildOf(d.transform)) d = null; else tt = null; }   // món nằm trong ngăn kéo/cánh tủ → món; cánh két nằm trong két → cánh
            var c = d || tt ? null : hit.collider.GetComponentInParent<LocCongTac>();
            var h = d || tt || c || chiChoVat != null || chay ? null : hit.collider.GetComponentInParent<LocHuCot>();
            var nc = d || tt || c || h || chiChoVat != null || chay ? null : hit.collider.GetComponentInParent<LocNhimChau>();   // [5/10] chậu nước: [E] Thay khăn
            if (tt) goiY = tt.GoiY;
            if (h) goiY = h.GoiY;
            if (nc) goiY = nc.GoiY;
            if (d) goiY = d.khoa && d.khiKhoa ? d.khiKhoa.GoiY : "[E] " + (d.DangMo ? "Đóng " : "Mở ") + d.ten;
            else if (c) goiY = "[E] " + (c.bat ? "Tắt" : "Bật") + " " + c.ten;
            if (h && k.fKey.wasPressedThisFrame) h.BamF();   // [27/10] chỗ rẽ cuối: [F] Xé giấy niêm
            if (k.eKey.wasPressedThisFrame)
            {
                bool lam = d || c || h || tt || (nc && nc.GoiY.Length > 0);
                if (d) d.Bam(); else if (c) c.Toggle(); else if (h) h.Bam(); else if (nc && nc.GoiY.Length > 0) nc.Bam(); else if (tt) tt.Bam();
                if (lam && !d && !c && !khoa && !LocTui.Mo) LocTay.Cham(hit.point);   // [29/10] tay Khôi với tới chỗ vừa bấm · [1/11] bớt tay: không đưa tay khi mở cửa/cổng (trông như đấm cửa)
            }
        }

        bool dungYen = DangHoiThoai;   // [3/11] đang hội thoại: không đi, không nhảy
        float f = dungYen ? 0 : (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0);
        float r = dungYen ? 0 : (k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0);
        if (chay) { ngoi = false; if (f < 0) f = 0; }   // [22/11] đang chạy lên phòng em: không ngồi, không lùi
        var mv = (transform.forward * f + transform.right * r).normalized * speed * (chay ? 2.1f : ngoi ? 0.5f : k.leftShiftKey.isPressed ? 1.8f : 1f);
        // [19/11] không đổi vận tốc tức thì: ~0,2 s để đạt tốc độ, dừng hơi trễ hơn một chút (quán tính thân người)
        vNgang = Vector3.Lerp(vNgang, mv, 1f - Mathf.Exp(-(mv.sqrMagnitude > vNgang.sqrMagnitude ? 11f : 9f) * Time.deltaTime));
        mv = vNgang;
        if (cc.isGrounded) vy = -1f;   // [22/11] bỏ nhảy
        else { if (vy > 0 && (cc.collisionFlags & CollisionFlags.Above) != 0) vy = 0; vy += Physics.gravity.y * Time.deltaTime; }   // đụng trần thì rơi xuống ngay
        float vyTruoc = vy;
        cc.Move((mv + Vector3.up * vy) * Time.deltaTime);
        bool chamDat = cc.isGrounded;
        if (chamDat && !chamDatTruoc && vyTruoc < -2f) dipV -= Mathf.Clamp(-vyTruoc * 0.09f, 0f, 0.5f);   // tiếp đất: đầu nhún xuống rồi bật lại
        chamDatTruoc = chamDat;
        // [10/12 chơi thử] "thêm âm thanh khi bước xuống cầu thang": đi xuống bậc thì mỗi bậc rời đất một chút (vy chỉ −1) → isGrounded tắt/bật,
        //  lắc đầu + tiếng bước tắt hẳn. Rời đất dưới 0,3 s vẫn tính là đang bước (rơi thật lâu hơn thế thì vẫn im như cũ).
        tRoiDat = chamDat ? 0f : tRoiDat + Time.deltaTime;
        // lò xo tắt dần. [09/12] chia bước nhỏ ≤ 1/120 s: một khung dài (nạp scene, khựng GC — Time.deltaTime tới 0,33 s) làm
        //  phép tính cũ phân kỳ → mắt bay đi hàng nghìn mét (Tự kiểm gameplay: "ngồi: mắt hạ xuống 14237 m"). Kẹp thêm cho chắc.
        for (float con = Mathf.Min(Time.deltaTime, 0.1f); con > 1e-6f; )
        {
            float h = Mathf.Min(con, 1f / 120f); con -= h;
            dipV += (-dip * 160f - dipV * 18f) * h; dip += dipV * h;
        }
        if (float.IsNaN(dip) || float.IsNaN(dipV)) dip = dipV = 0;
        dip = Mathf.Clamp(dip, -0.25f, 0.1f); dipV = Mathf.Clamp(dipV, -5f, 5f);

        // lắc: pha chạy theo quãng đường thật đi được (đâm tường thì không lắc), ~1,9 bước/giây khi đi thường
        float v = new Vector2(cc.velocity.x, cc.velocity.z).magnitude;
        lacW = Mathf.MoveTowards(lacW, tRoiDat < 0.3f && v > 0.3f ? 1 : 0, Time.deltaTime * 4f);
        chayW = Mathf.MoveTowards(chayW, chay ? 1f : 0f, Time.deltaTime * 2.5f);
        pha += v * Time.deltaTime * (2.7f + 0.6f * chayW); phaBuoc = pha;
        int buoc = Mathf.FloorToInt(pha / Mathf.PI);   // [1/11] tiếng bước chân: mỗi nửa chu kỳ lắc đầu là một bước
        if (buoc != buocTruoc) { buocTruoc = buoc; if (lacW > 0.5f) LocAm.BuocChan(transform.position, ngoi ? 0.12f : chay ? 0.6f : k.leftShiftKey.isPressed ? 0.45f : 0.3f); }
        float a = Mathf.Max(lac, 0.6f * chayW) * lacW * (ngoi ? 0.5f : 1f) * (1f + 1.3f * chayW);   // chạy: lắc mạnh hơn (tắt lắc trong cài đặt vẫn lắc nhẹ khi chạy để thấy là đang chạy)
        // [19/11] lên xuống theo sin² (mượt, thấp nhất đúng lúc chân chạm đất) thay vì |sin| có góc nhọn · nghiêng đầu ±0,35° theo bước · đứng yên thì thở
        float sp = Mathf.Sin(pha), tho = (1f - lacW) * Mathf.Sin(Time.time * 1.55f) * 0.0022f;
        roll = Mathf.Lerp(roll, sp * 0.35f * a, 1f - Mathf.Exp(-12f * Time.deltaTime));
        cam.localPosition = new Vector3(camX + sp * 0.006f * a, camY + sp * sp * 0.014f * a - 0.007f * a + tho + dip, cam.localPosition.z);
        cam.localEulerAngles = new Vector3(pitch + 4f * chayW * lacW, 0, roll * (1f + chayW));   // chạy: người đổ về trước
        var cm = cam.GetComponent<Camera>();
        if (cm && (chayW > 0f || fovDoi))   // chỉ đụng tới FOV khi đang/vừa chạy (giấc mơ, cảnh cận mặt tự đặt FOV riêng)
        {
            if (!fovDoi) fovGoc = cm.fieldOfView;
            fovDoi = chayW > 0f; cm.fieldOfView = fovGoc + 7f * chayW;
        }
    }

    // [27/10 chơi thử] "kẹt đầu khi xuống hầm / lên gác": khối người chơi cao 1,65 vướng mép sàn trên đầu ở cầu thang → tự cúi xuống cuiCao
    //  khi phía trước (theo hướng đang đi) vướng ở tầm đầu mà tầm thân vẫn lọt; hết vướng trên đầu thì tự đứng lên. Không đụng tới ngồi (C/Ctrl).
    static readonly Collider[] dungHB = new Collider[16];
    // khoảng [tu, den] (m, tính từ điểm day) có vướng gì không — bỏ qua chính người chơi
    bool Vuong(Vector3 day, float tu, float den, float r)
    {
        var a = day + Vector3.up * (tu + r); var b = day + Vector3.up * Mathf.Max(tu + r + 0.01f, den - r);
        int n = Physics.OverlapCapsuleNonAlloc(a, b, r, dungHB, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++) if (dungHB[i] != cc && !dungHB[i].transform.IsChildOf(transform)) return true;
        return false;
    }
    void TuCui(Vector3 huong)
    {
        if (ngoi) { tuCui = false; return; }
        var day = transform.position + Vector3.up * (ccTam.y - ccCao / 2f);   // đáy khối người chơi
        float r = cc.radius * 0.9f;
        if (huong.sqrMagnitude > 0.01f)
        {
            var truoc = day + huong * (cc.radius + 0.22f);
            // tầm đầu (cuiCao → cao đứng) phía trước vướng, tầm thân trên (0,75 → cuiCao) vẫn lọt → cúi. Tường/tủ chắn cả thân thì không cúi.
            if (Vuong(truoc, cuiCao, ccCao, r) && !Vuong(truoc, 0.75f, cuiCao - 0.02f, r)) { tuCui = true; hetCui = Time.time + 0.5f; return; }
        }
        if (tuCui && Time.time > hetCui && !Vuong(day, 0.45f, ccCao + 0.02f, r)) tuCui = false;   // trên đầu thoáng mới đứng lên (bỏ qua tầm bậc thang dưới chân)
    }

    // [3/10] lớp VHS: vạch quét ngang mờ + một dải sáng trôi chậm (đi cùng hậu kỳ LOC_HinhCu: hạt phim, rút màu, nhoè xa, méo rìa)
    // [6/10 · máy bạn] BỎ dải sáng trắng trôi từ trên xuống (gây khó chịu); vạch quét tắt mặc định (vhs = 0) — đặt lại 0.3f nếu muốn thử.
    public const float TamVoiRadio = 1.7f;   // tầm với của radio (m)
    static Texture2D cham;
    static Texture2D ChamTex()   // hình tròn mềm 32×32 (vẽ một lần)
    {
        if (cham) return cham;
        const int n = 32; cham = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
        {
            float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f, d = Mathf.Sqrt(dx * dx + dy * dy);
            px[y * n + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01((1f - d) * 6f) * 255));
        }
        cham.SetPixels32(px); cham.Apply(); return cham;
    }
    public static float vhs = 0f;
    static Texture2D scan;
    static void VHS()
    {
        if (vhs <= 0) return;
        if (!scan)
        {
            scan = new Texture2D(1, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
            scan.SetPixels(new[] { new Color(0, 0, 0, 0.16f), new Color(0, 0, 0, 0.05f), Color.clear, Color.clear }); scan.Apply();
        }
        float W = Screen.width, H = Screen.height;
        GUI.color = new Color(1, 1, 1, vhs);
        GUI.DrawTextureWithTexCoords(new Rect(0, 0, W, H), scan, new Rect(0, 0, 1, H / 4f));
        GUI.color = Color.white;
    }

    void OnGUI()
    {
        LocKieuChu.Skin();   // [09/12] một phông cho cả game
        if (Event.current.type == EventType.Repaint) VHS();
        if (den > 0) { GUI.color = new Color(0, 0, 0, den); GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture); GUI.color = Color.white; }
        float k = Screen.height / 1080f;   // [22/10] chữ co theo màn hình, font Noto Serif của menu
        // [02/11] kiểu chữ dựng một lần (LocKieuChu) thay vì `new GUIStyle` mỗi lần OnGUI — mỗi khung OnGUI gọi 2–4 lần, đang nhìn công tắc/có phụ đề là rác bộ nhớ liên tục → GC làm khựng thỉnh thoảng
        if (!string.IsNullOrEmpty(chuGiua))
        {
            var fd = LocMenu.FontChu(2);
            var sg = LocKieuChu.Lay("fp.chuGiua", fd, Mathf.RoundToInt(44 * k), fd ? FontStyle.Normal : FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);
            GUI.Label(new Rect(0, 0, Screen.width, Screen.height), chuGiua, sg);
        }
        if (phuDe != null && Time.time < phuDeHet)
        {
            var fc = LocMenu.FontChu(phuDeNghieng ? 1 : 0);
            var sp = LocKieuChu.Lay("fp.phuDe", fc, Mathf.RoundToInt(coChu * k), phuDeNghieng && !fc ? FontStyle.Italic : FontStyle.Normal, TextAnchor.MiddleCenter, phuDeNghieng ? new Color(0.78f, 0.78f, 0.78f) : Color.white);
            // đo chữ (CalcSize) tốn nhất → chỉ đo lại khi câu / cỡ / font đổi
            if (pdChu != phuDe || pdCo != sp.fontSize || pdFont != sp.font || pdKieu != sp.fontStyle)
            { pdChu = phuDe; pdCo = sp.fontSize; pdFont = sp.font; pdKieu = sp.fontStyle; pdNd = new GUIContent(phuDe); pdSz = sp.CalcSize(pdNd); }
            var nd = pdNd; var sz = pdSz; float cy = Screen.height * 0.86f + 22 * k;
            if (nenChu > 0 && phuDe.Length > 0) { GUI.color = new Color(0, 0, 0, nenChu); GUI.DrawTexture(new Rect((Screen.width - sz.x) / 2 - 14 * k, cy - sz.y / 2 - 4 * k, sz.x + 28 * k, sz.y + 8 * k), Texture2D.whiteTexture); GUI.color = Color.white; }
            GUI.Label(new Rect(0, cy - sz.y / 2, Screen.width, sz.y), nd, sp);
        }
        if (DangHoiThoai && !LocMenu.DangChe)   // [3/11] dòng nhắc bỏ qua (chuyển từ LocCotTruyen sang, dùng cho mọi hội thoại)
        {
            var sb = new GUIStyle(GUI.skin.label) { font = LocMenu.FontChu(1), fontSize = Mathf.RoundToInt(19 * k), alignment = TextAnchor.LowerRight };
            sb.normal.textColor = new Color(0.75f, 0.72f, 0.66f, 0.38f + 0.5f * Mathf.Clamp01(giuEnter / 0.8f));
            GUI.Label(new Rect(0, 0, Screen.width - 36 * k, Screen.height - 30 * k), CHU_BO_QUA, sb);
            if (giuEnter > 0) { float w = 170 * k * Mathf.Clamp01(giuEnter / 0.8f); GUI.color = new Color(0.75f, 0.72f, 0.66f, 0.7f); GUI.DrawTexture(new Rect(Screen.width - 36 * k - w, Screen.height - 26 * k, w, 2 * k), Texture2D.whiteTexture); GUI.color = Color.white; }
        }
        // [27/10 chơi thử] chấm tròn giữa màn hình để biết đang nhắm vào đâu — to và sáng hơn khi nhìn trúng vật bấm E được
        if (chamGiua && !khoa && !LocTui.Mo && !LocXeBuyt.dangChay && !LocMenu.DangChe && den < 0.5f && string.IsNullOrEmpty(chuGiua) && Cursor.lockState == CursorLockMode.Locked && Event.current.type == EventType.Repaint)
        {
            bool trung = !string.IsNullOrEmpty(goiY);
            float d = (trung ? 9f : 5f) * Mathf.Max(1f, k), cx = Screen.width / 2f, cy = Screen.height / 2f;
            GUI.color = new Color(0, 0, 0, 0.55f); GUI.DrawTexture(new Rect(cx - d / 2 - 1, cy - d / 2 - 1, d + 2, d + 2), ChamTex(), ScaleMode.StretchToFill, true);
            GUI.color = trung ? new Color(1f, 0.92f, 0.7f, 0.95f) : new Color(1f, 1f, 1f, 0.6f); GUI.DrawTexture(new Rect(cx - d / 2, cy - d / 2, d, d), ChamTex(), ScaleMode.StretchToFill, true);
            GUI.color = Color.white;
        }
        if (string.IsNullOrEmpty(goiY)) return;
        var st = LocKieuChu.Lay("fp.goiY", GUI.skin.label.font, 22, GUI.skin.label.fontStyle, TextAnchor.MiddleCenter, Color.white);
        GUI.Label(new Rect(0, Screen.height * 0.58f, Screen.width, 40), goiY, st);
    }
    static string pdChu; static int pdCo; static Font pdFont; static FontStyle pdKieu; static GUIContent pdNd; static Vector2 pdSz;   // bộ nhớ đệm đo chữ phụ đề
}
