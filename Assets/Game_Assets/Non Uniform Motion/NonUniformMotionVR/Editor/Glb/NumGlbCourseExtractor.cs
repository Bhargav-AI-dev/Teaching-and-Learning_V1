using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR.EditorTools
{
    /// <summary>
    /// Derives visual prefabs from the full pack catalogue by top-level-node centroid (in the GLB's own source-world
    /// coordinates, i.e. Unity X mirrored back) with expected-count and expected-index assertions. On any mismatch it
    /// stops, logs a precise error and keeps only the full-catalogue prefab.
    /// </summary>
    public static class NumGlbCourseExtractor
    {
        public sealed class Selection
        {
            public string name;
            public Vector2 xRange, zRange;
            public int expectedCount;
            public int[] expectedIndices;
            public int[] excluded;
            public string prefabPath;
        }

        public static int[] OddRange(int from, int to) { var l = new List<int>(); for (int i = from; i <= to; i += 2) l.Add(i); return l.ToArray(); }

        public static readonly Selection Hill = new Selection
        {
            name = "NUM_Pack_HillCourse", xRange = new Vector2(247f, 286f), zRange = new Vector2(8f, 45f), expectedCount = 23,
            expectedIndices = new[] { 731, 733, 735, 737, 739, 741, 743, 745, 747, 749, 751, 753, 755, 757, 759, 761, 765, 767, 769, 771, 773, 775, 777 },
            excluded = new[] { 763 }, prefabPath = NumEditorPaths.HillPrefab
        };

        public static readonly Selection Helix = new Selection
        {
            name = "NUM_Pack_Helix", xRange = new Vector2(212f, 250f), zRange = new Vector2(48f, 95f), expectedCount = 132,
            expectedIndices = OddRange(201, 463), excluded = new int[0], prefabPath = NumEditorPaths.HelixPrefab
        };

        public static readonly Selection Loop = new Selection
        {
            name = "NUM_Pack_LoopGroup", xRange = new Vector2(212f, 247f), zRange = new Vector2(8f, 45f), expectedCount = 18,
            expectedIndices = new[] { 693, 695, 697, 699, 701, 703, 705, 707, 711, 713, 715, 717, 719, 721, 723, 725, 727, 729 },
            excluded = new[] { 709 }, prefabPath = NumEditorPaths.LoopPrefab
        };

        /// <summary>Mean of all world-space vertices under a node, in source (glTF) coordinates.</summary>
        public static Vector3 SourceCentroid(Transform node)
        {
            Vector3 sum = Vector3.zero;
            long n = 0;
            foreach (var mf in node.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                var m = mf.transform.localToWorldMatrix;
                foreach (var v in mf.sharedMesh.vertices) { sum += m.MultiplyPoint3x4(v); n++; }
            }
            if (n == 0) return new Vector3(float.NaN, 0f, 0f);
            var c = sum / n;
            return new Vector3(-c.x, c.y, c.z);
        }

        /// <summary>The node whose children are the catalogue items (first node with more than one child).</summary>
        public static Transform CatalogueParent(Transform prefabRoot)
        {
            var t = prefabRoot;
            while (t.childCount == 1) t = t.GetChild(0);
            return t;
        }

        public static bool Extract(GameObject fullPackPrefab, StringBuilder report)
        {
            var temp = (GameObject)PrefabUtility.InstantiatePrefab(fullPackPrefab);
            temp.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            bool ok = true;
            try
            {
                var parent = CatalogueParent(temp.transform);
                var centroids = new Dictionary<int, Vector3>();
                var nodes = new Dictionary<int, Transform>();
                foreach (Transform c in parent)
                {
                    int idx = NumGlbPrefabBuilder.NodeIndexOf(c.name);
                    nodes[idx] = c;
                    centroids[idx] = SourceCentroid(c);
                }
                report.AppendLine($"catalogue items under '{parent.name}': {nodes.Count}");
                foreach (var sel in new[] { Hill, Helix, Loop })
                {
                    var picked = new List<int>();
                    foreach (var kv in centroids)
                    {
                        var c = kv.Value;
                        if (float.IsNaN(c.x)) continue;
                        if (c.x >= sel.xRange.x && c.x < sel.xRange.y && c.z >= sel.zRange.x && c.z < sel.zRange.y && System.Array.IndexOf(sel.excluded, kv.Key) < 0) picked.Add(kv.Key);
                    }
                    picked.Sort();
                    bool countOk = picked.Count == sel.expectedCount;
                    var expected = new HashSet<int>(sel.expectedIndices);
                    bool setOk = countOk && expected.SetEquals(picked);
                    report.AppendLine($"{sel.name}: x[{sel.xRange.x},{sel.xRange.y}) z[{sel.zRange.x},{sel.zRange.y}) -> {picked.Count} nodes (expected {sel.expectedCount}) {(setOk ? "OK" : "MISMATCH")}");
                    if (!setOk)
                    {
                        Debug.LogError($"[NUM GLB] course extraction failed for {sel.name}: got {picked.Count} [{string.Join(",", picked)}], expected {sel.expectedCount}. Derived prefabs not generated; the full catalogue prefab is kept.");
                        ok = false;
                        break;
                    }
                }
                if (!ok) return false;
                foreach (var sel in new[] { Hill, Helix, Loop })
                {
                    var root = new GameObject(sel.name);
                    var b = new Bounds();
                    bool first = true;
                    var clones = new List<Transform>();
                    foreach (int idx in sel.expectedIndices)
                    {
                        var clone = Object.Instantiate(nodes[idx].gameObject);
                        clone.name = nodes[idx].name;
                        clone.transform.SetPositionAndRotation(nodes[idx].position, nodes[idx].rotation);
                        clone.transform.localScale = nodes[idx].lossyScale;
                        clones.Add(clone.transform);
                        foreach (var r in clone.GetComponentsInChildren<Renderer>(true)) { if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); }
                    }
                    var pivot = new Vector3(b.center.x, b.min.y, b.center.z);
                    root.transform.position = pivot;
                    foreach (var c in clones) c.SetParent(root.transform, true);
                    root.transform.position = Vector3.zero;
                    PrefabUtility.SaveAsPrefabAsset(root, sel.prefabPath);
                    report.AppendLine($"  saved {sel.prefabPath}: {clones.Count} nodes, size {b.size.x:0.0} x {b.size.y:0.0} x {b.size.z:0.0} m");
                    Object.DestroyImmediate(root);
                }
            }
            finally { Object.DestroyImmediate(temp); }
            return ok;
        }
    }
}