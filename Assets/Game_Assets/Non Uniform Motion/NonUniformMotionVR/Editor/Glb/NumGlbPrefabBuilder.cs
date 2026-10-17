using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR.EditorTools
{
    /// <summary>
    /// Builds the full node hierarchy of a GLB as a prefab (meshes as sub-assets of one .asset file, materials and
    /// textures as separate assets). Re-running updates the same assets in place, so GUIDs and references survive.
    /// Node names carry the glTF index: "name [#123]". No colliders are added.
    /// </summary>
    public static class NumGlbPrefabBuilder
    {
        public sealed class Result
        {
            public string prefabPath;
            public int nodes, meshes, materials, textures, missingMeshes, missingMaterials;
            public NumGlbMeshFactory.Stats stats = new NumGlbMeshFactory.Stats();
        }

        static readonly Regex IndexPattern = new Regex(@"\[#(\d+)\]$");

        public static int NodeIndexOf(string goName)
        {
            var m = IndexPattern.Match(goName);
            return m.Success ? int.Parse(m.Groups[1].Value) : -1;
        }

        public static string NodeName(NumGlbDocument doc, int index)
        {
            string n = NumGlbJson.Str(doc.Node(index), "name", "node");
            return $"{n} [#{index}]";
        }

        public static Result Build(NumGlbDocument doc, string prefix, string prefabPath)
        {
            var r = new Result { prefabPath = prefabPath };
            NumEditorPaths.EnsureFolder(NumEditorPaths.GeneratedPrefabs);
            NumEditorPaths.EnsureFolder(NumEditorPaths.GeneratedMeshes);
            var images = NumGlbTextureFactory.Extract(doc, prefix, NumEditorPaths.GeneratedTextures, NumGlbMaterialFactory.LinearImages(doc));
            var mats = NumGlbMaterialFactory.Build(doc, prefix, NumEditorPaths.GeneratedMaterials, images);
            r.textures = images.Length;
            r.materials = mats.Length;

            // meshes: one Unity mesh per glTF primitive, stored in one container asset updated in place
            string meshPath = $"{NumEditorPaths.GeneratedMeshes}/{prefix}_Meshes.asset";
            var existing = new Dictionary<string, Mesh>();
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(meshPath)) if (o is Mesh em) existing[em.name] = em;
            var meshes = new List<Mesh[]>();
            var meshMats = new List<int[]>();
            Object container = AssetDatabase.LoadMainAssetAtPath(meshPath);
            var used = new HashSet<string>();
            for (int mi = 0; mi < doc.Meshes.Count; mi++)
            {
                var prims = NumGlbJson.A(NumGlbJson.Get(NumGlbJson.O(doc.Meshes[mi]), "primitives"));
                var arr = new Mesh[prims.Count];
                var matIdx = new int[prims.Count];
                for (int pi = 0; pi < prims.Count; pi++)
                {
                    var prim = NumGlbJson.O(prims[pi]);
                    string name = $"{prefix}_m{mi}_p{pi}";
                    var built = NumGlbMeshFactory.BuildPrimitive(doc, prim, name, r.stats);
                    matIdx[pi] = NumGlbJson.Int(prim, "material", 0);
                    if (built == null) continue;
                    used.Add(name);
                    if (existing.TryGetValue(name, out var old))
                    {
                        EditorUtility.CopySerialized(built, old);
                        old.name = name;
                        Object.DestroyImmediate(built);
                        arr[pi] = old;
                    }
                    else
                    {
                        if (container == null) { AssetDatabase.CreateAsset(built, meshPath); container = built; }
                        else AssetDatabase.AddObjectToAsset(built, meshPath);
                        arr[pi] = built;
                    }
                    r.meshes++;
                }
                meshes.Add(arr);
                meshMats.Add(matIdx);
            }
            foreach (var kv in existing) if (!used.Contains(kv.Key) && kv.Value != container) Object.DestroyImmediate(kv.Value, true);
            AssetDatabase.SaveAssets();

            // hierarchy
            var root = new GameObject(prefix);
            foreach (int n in doc.SceneRoots()) BuildNode(doc, n, root.transform, meshes, meshMats, mats, r);
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh == null) r.missingMeshes++;
            foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(true)) foreach (var m in mr.sharedMaterials) if (m == null) r.missingMaterials++;
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return r;
        }

        static void BuildNode(NumGlbDocument doc, int index, Transform parent, List<Mesh[]> meshes, List<int[]> meshMats, Material[] mats, Result r)
        {
            var node = doc.Node(index);
            var go = new GameObject(NodeName(doc, index));
            go.transform.SetParent(parent, false);
            r.nodes++;
            var matrix = NumGlbJson.Floats(node, "matrix");
            if (matrix != null && matrix.Length == 16)
            {
                NumGlbMeshFactory.Decompose(NumGlbMeshFactory.ConvertMatrix(matrix), out var t, out var q, out var s);
                go.transform.localPosition = t; go.transform.localRotation = q; go.transform.localScale = s;
            }
            else
            {
                var t = NumGlbJson.Floats(node, "translation");
                var q = NumGlbJson.Floats(node, "rotation");
                var s = NumGlbJson.Floats(node, "scale");
                if (t != null) go.transform.localPosition = NumGlbMeshFactory.ConvertVector(t[0], t[1], t[2]);
                if (q != null) go.transform.localRotation = NumGlbMeshFactory.ConvertRotation(q[0], q[1], q[2], q[3]);
                if (s != null) go.transform.localScale = new Vector3(s[0], s[1], s[2]);
            }
            int mesh = NumGlbJson.Int(node, "mesh", -1);
            if (mesh >= 0 && mesh < meshes.Count)
            {
                var prims = meshes[mesh];
                for (int p = 0; p < prims.Length; p++)
                {
                    var target = prims.Length == 1 ? go : new GameObject($"primitive {p}");
                    if (target != go) target.transform.SetParent(go.transform, false);
                    target.AddComponent<MeshFilter>().sharedMesh = prims[p];
                    var mr = target.AddComponent<MeshRenderer>();
                    int mi = meshMats[mesh][p];
                    mr.sharedMaterial = mi >= 0 && mi < mats.Length ? mats[mi] : mats[0];
                }
            }
            foreach (var c in NumGlbJson.A(NumGlbJson.Get(node, "children"))) BuildNode(doc, (int)(double)c, go.transform, meshes, meshMats, mats, r);
        }
    }
}