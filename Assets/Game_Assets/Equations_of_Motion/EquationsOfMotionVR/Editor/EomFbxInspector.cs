using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion.EditorTools
{
    /// <summary>Writes the imported FBX hierarchies (names, local transforms, world bounds, materials) to a text report. Read-only.</summary>
    public static class EomFbxInspector
    {
        public static string Inspect()
        {
            var sb = new StringBuilder();
            foreach (var path in new[] { EomEditorPaths.LabFbx, EomEditorPaths.InteriorFbx })
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                sb.AppendLine("=== " + path + (go == null ? " (NOT LOADED)" : string.Empty));
                if (go == null) continue;
                var inst = Object.Instantiate(go);
                inst.transform.position = Vector3.zero;
                Dump(inst.transform, 0, sb);
                Object.DestroyImmediate(inst);
            }
            Directory.CreateDirectory("Logs/Eom");
            File.WriteAllText("Logs/Eom/fbx_hierarchy.txt", sb.ToString());
            return sb.ToString();
        }

        static void Dump(Transform t, int depth, StringBuilder sb)
        {
            var b = new Bounds(t.position, Vector3.zero);
            bool has = false;
            foreach (var r in t.GetComponentsInChildren<Renderer>(true)) { if (!has) { b = r.bounds; has = true; } else b.Encapsulate(r.bounds); }
            var mr = t.GetComponent<MeshRenderer>();
            var mf = t.GetComponent<MeshFilter>();
            string mats = string.Empty;
            if (mr != null) foreach (var m in mr.sharedMaterials) mats += (m != null ? m.name : "null") + ",";
            sb.Append(new string(' ', depth * 2)).Append(t.name)
              .Append(" lp=").Append(t.localPosition.ToString("F2")).Append(" le=").Append(t.localEulerAngles.ToString("F0")).Append(" ls=").Append(t.localScale.ToString("F2"))
              .Append(has ? " wb.c=" + b.center.ToString("F2") + " wb.s=" + b.size.ToString("F2") : string.Empty)
              .Append(mf != null && mf.sharedMesh != null ? " v=" + mf.sharedMesh.vertexCount : string.Empty)
              .Append(mats.Length > 0 ? " mats=" + mats : string.Empty).AppendLine();
            if (depth < 3) foreach (Transform c in t) Dump(c, depth + 1, sb);
        }

        public static void BatchInspect()
        {
            bool ok = true;
            try { Inspect(); }
            catch (System.Exception e) { Debug.LogError("[Eom] inspect failed: " + e); ok = false; }
            EditorApplication.Exit(ok ? 0 : 2);
        }
    }
}