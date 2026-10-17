using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR.EditorTools
{
    /// <summary>Developer probe: lists pack catalogue items by shape so a straight track piece and a support column can be chosen.</summary>
    public static class NumPieceProbe
    {
        public static void BatchRenderPiece()
        {
            EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(NumEditorPaths.PackPrefab));
            var parent = NumGlbCourseExtractor.CatalogueParent(inst.transform);
            Transform piece = null;
            foreach (Transform t in parent) if (NumGlbPrefabBuilder.NodeIndexOf(t.name) == 777) piece = t;
            var sb = new StringBuilder();
            foreach (var mf in piece.GetComponentsInChildren<MeshFilter>(true))
            {
                var m = mf.sharedMesh; var M = mf.transform.localToWorldMatrix;
                var b = new Bounds(M.MultiplyPoint3x4(m.vertices[0]), Vector3.zero);
                foreach (var v in m.vertices) b.Encapsulate(M.MultiplyPoint3x4(v));
                sb.AppendLine(mf.name + " bounds " + b.center + " " + b.size + " verts " + m.vertexCount + " tris " + m.triangles.Length / 3);
                // vertex height histogram
                var ys = m.vertices.Select(v => M.MultiplyPoint3x4(v).y).OrderBy(y => y).ToArray();
                sb.AppendLine("y min " + ys[0] + " q25 " + ys[ys.Length / 4] + " median " + ys[ys.Length / 2] + " q75 " + ys[3 * ys.Length / 4] + " max " + ys[ys.Length - 1]);
                var zs = m.vertices.Select(v => M.MultiplyPoint3x4(v)).Where(p => p.y > ys[ys.Length - 1] - 0.15f).Select(p => p.z).OrderBy(z => z).ToArray();
                sb.AppendLine("top-vertex z min " + zs[0] + " max " + zs[zs.Length - 1]);
            }
            System.IO.File.WriteAllText(NumEditorPaths.ReportFolder + "/piece777.txt", sb.ToString());
            var b2 = new Bounds(); bool f2 = true;
            foreach (var r in piece.GetComponentsInChildren<Renderer>()) { if (f2) { b2 = r.bounds; f2 = false; } else b2.Encapsulate(r.bounds); }
            var cam = Camera.main; cam.transform.position = b2.center + new Vector3(-3f, 2.5f, -4f); cam.transform.LookAt(b2.center); cam.fieldOfView = 50f;
            NumPreviewRenderer.Render(cam, "probe_piece777");
            cam.transform.position = b2.center + new Vector3(-6f, 0.3f, 0f); cam.transform.LookAt(b2.center);
            NumPreviewRenderer.Render(cam, "probe_piece777_end");
            EditorApplication.Exit(0);
        }

        public static void BatchProbe()
        {
            EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(NumEditorPaths.PackPrefab));
            var parent = NumGlbCourseExtractor.CatalogueParent(inst.transform);
            var rows = new List<(int idx, Vector3 size, Vector3 c, int verts, int children)>();
            foreach (Transform t in parent)
            {
                var rs = t.GetComponentsInChildren<MeshFilter>(true);
                if (rs.Length == 0) continue;
                var b = new Bounds(); bool f = true; int v = 0;
                foreach (var mf in rs) { var r = mf.GetComponent<Renderer>(); if (f) { b = r.bounds; f = false; } else b.Encapsulate(r.bounds); v += mf.sharedMesh.vertexCount; }
                rows.Add((NumGlbPrefabBuilder.NodeIndexOf(t.name), b.size, NumGlbCourseExtractor.SourceCentroid(t), v, t.childCount));
            }
            var sb = new StringBuilder();
            sb.AppendLine("idx | size x y z | centroid(src) | verts | children");
            foreach (var r in rows.OrderBy(r => r.c.z).ThenBy(r => r.c.x))
                sb.AppendLine($"{r.idx} | {r.size.x:0.00} {r.size.y:0.00} {r.size.z:0.00} | {r.c.x:0.0} {r.c.y:0.0} {r.c.z:0.0} | {r.verts} | {r.children}");
            System.IO.File.WriteAllText(NumEditorPaths.ReportFolder + "/pieces.txt", sb.ToString());
            EditorApplication.Exit(0);
        }
    }
}