using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// [08/12] Kê toàn bộ 3 scene LOC_NhaLoc_Dem1..3 ra văn bản để so trước/sau khi sửa code dựng nhà (kết quả dựng phải y nguyên).
//  Mỗi vật: đường dẫn (kèm số thứ tự khi trùng tên), bật/tắt, layer, tag, toạ độ/góc/tỉ lệ cục bộ; từng thành phần: lưới (tên, số đỉnh, hộp bao),
//  vật liệu, va chạm, đèn và mọi trường lưu được của script (tham chiếu vật trong cảnh ghi bằng đường dẫn, asset ghi bằng đường dẫn file).
//  Nhãn lấy từ LOC_KeCanh_Nhan.txt (mặc định "moi") → LOC_KiemTra/KeCanh/<nhãn>_Dem<N>.txt
public static class LocKeCanh
{
    [MenuItem("LOC/Kê 3 scene (so trước–sau dựng nhà)")]
    public static void Ke()
    {
        string nhan = System.IO.File.Exists("LOC_KeCanh_Nhan.txt") ? System.IO.File.ReadAllText("LOC_KeCanh_Nhan.txt").Trim() : "moi";
        if (nhan.Length == 0) nhan = "moi";
        System.IO.Directory.CreateDirectory("LOC_KiemTra/KeCanh");
        for (int d = 1; d <= 3; d++)
        {
            var duong = $"Assets/Scenes/LOC_NhaLoc_Dem{d}.unity";
            if (!System.IO.File.Exists(duong)) continue;
            var sc = EditorSceneManager.OpenScene(duong, OpenSceneMode.Single);
            var sb = new StringBuilder();
            foreach (var g in sc.GetRootGameObjects().OrderBy(g => g.name)) KeVat(g.transform, "", sb);
            System.IO.File.WriteAllText($"LOC_KiemTra/KeCanh/{nhan}_Dem{d}.txt", sb.ToString());
        }
    }

    static string F(float v) => (Mathf.Abs(v) < 5e-5f ? 0f : v).ToString("0.0000", System.Globalization.CultureInfo.InvariantCulture);
    static string V(Vector3 v) => $"({F(v.x)},{F(v.y)},{F(v.z)})";

    static string DuongDan(Transform t)
    {
        var s = Ten(t);
        for (var p = t.parent; p; p = p.parent) s = Ten(p) + "/" + s;
        return s;
    }
    static string Ten(Transform t)
    {
        if (!t.parent) return t.name;
        int thu = 0, tong = 0;
        for (int i = 0; i < t.parent.childCount; i++)
        {
            var c = t.parent.GetChild(i); if (c.name != t.name) continue;
            if (c == t) thu = tong; tong++;
        }
        return tong > 1 ? $"{t.name}#{thu}" : t.name;
    }

    static void KeVat(Transform t, string cha, StringBuilder sb)
    {
        var dd = cha.Length == 0 ? Ten(t) : cha + "/" + Ten(t);
        var g = t.gameObject;
        sb.Append(dd).Append(" | ").Append(g.activeSelf ? "on" : "OFF").Append(" L").Append(g.layer).Append(' ').Append(g.tag)
          .Append(" p").Append(V(t.localPosition)).Append(" r").Append(V(t.localEulerAngles)).Append(" s").Append(V(t.localScale)).Append('\n');
        foreach (var c in g.GetComponents<Component>())
        {
            if (!c) { sb.Append("  + (script mất)\n"); continue; }
            if (c is Transform) continue;
            sb.Append("  + ").Append(c.GetType().Name);
            switch (c)
            {
                case MeshFilter mf:
                    var m = mf.sharedMesh;
                    sb.Append(m ? $" {m.name} v{m.vertexCount} t{m.triangles.Length / 3} b{V(m.bounds.center)}{V(m.bounds.size)}" : " (không lưới)");
                    break;
                case Renderer r:
                    sb.Append(r.enabled ? " on" : " OFF").Append(" sh").Append((int)r.shadowCastingMode).Append(" [")
                      .Append(string.Join(",", r.sharedMaterials.Select(x => x ? x.name : "-"))).Append(']');
                    if (r is SkinnedMeshRenderer sk) sb.Append(sk.sharedMesh ? $" {sk.sharedMesh.name} v{sk.sharedMesh.vertexCount}" : " (không lưới)");
                    break;
                case BoxCollider bc: sb.Append(bc.enabled ? " on" : " OFF").Append(bc.isTrigger ? " trig" : "").Append(" c").Append(V(bc.center)).Append(" s").Append(V(bc.size)); break;
                case SphereCollider sc2: sb.Append(sc2.enabled ? " on" : " OFF").Append(sc2.isTrigger ? " trig" : "").Append(" c").Append(V(sc2.center)).Append(" r").Append(F(sc2.radius)); break;
                case CapsuleCollider cc: sb.Append(cc.enabled ? " on" : " OFF").Append(" c").Append(V(cc.center)).Append(" r").Append(F(cc.radius)).Append(" h").Append(F(cc.height)); break;
                case MeshCollider mc: sb.Append(mc.enabled ? " on" : " OFF").Append(mc.convex ? " convex" : "").Append(' ').Append(mc.sharedMesh ? mc.sharedMesh.name + " v" + mc.sharedMesh.vertexCount : "-"); break;
                default: KeTruong(c, sb); break;
            }
            sb.Append('\n');
        }
        for (int i = 0; i < t.childCount; i++) KeVat(t.GetChild(i), dd, sb);
    }

    // mọi trường lưu được (script của dự án, đèn, nguồn âm, camera…)
    static void KeTruong(Component c, StringBuilder sb)
    {
        var so = new SerializedObject(c);
        var it = so.GetIterator();
        bool vao = true;
        while (it.NextVisible(vao))
        {
            vao = it.propertyType == SerializedPropertyType.Generic || it.isArray && it.propertyType != SerializedPropertyType.String;
            if (it.propertyPath == "m_Script" || it.propertyPath.StartsWith("m_ObjectHideFlags")) continue;
            string v;
            switch (it.propertyType)
            {
                case SerializedPropertyType.Integer: v = it.longValue.ToString(); break;
                case SerializedPropertyType.Boolean: v = it.boolValue ? "1" : "0"; break;
                case SerializedPropertyType.Float: v = F(it.floatValue); break;
                case SerializedPropertyType.String: v = "\"" + it.stringValue.Replace("\n", "\\n") + "\""; break;
                case SerializedPropertyType.Enum: v = it.enumValueIndex.ToString(); break;
                case SerializedPropertyType.Color: v = it.colorValue.ToString("F3"); break;
                case SerializedPropertyType.Vector2: v = it.vector2Value.ToString("F4"); break;
                case SerializedPropertyType.Vector3: v = V(it.vector3Value); break;
                case SerializedPropertyType.Vector4: v = it.vector4Value.ToString("F4"); break;
                case SerializedPropertyType.Quaternion: v = V(it.quaternionValue.eulerAngles); break;
                case SerializedPropertyType.Bounds: v = V(it.boundsValue.center) + V(it.boundsValue.size); break;
                case SerializedPropertyType.ArraySize: v = it.intValue.ToString(); break;
                case SerializedPropertyType.LayerMask: v = it.intValue.ToString(); break;
                case SerializedPropertyType.AnimationCurve: v = "curve" + it.animationCurveValue.length; break;
                case SerializedPropertyType.ObjectReference: v = ThamChieu(it.objectReferenceValue); break;
                default: continue;
            }
            sb.Append(' ').Append(it.propertyPath).Append('=').Append(v);
        }
    }

    static string ThamChieu(Object o)
    {
        if (!o) return "null";
        var ap = AssetDatabase.GetAssetPath(o);
        if (!string.IsNullOrEmpty(ap)) return ap + ":" + o.name;
        if (o is GameObject go) return "@" + DuongDan(go.transform);
        if (o is Component cp) return "@" + DuongDan(cp.transform) + ":" + o.GetType().Name;
        return o.GetType().Name + ":" + o.name;
    }
}
