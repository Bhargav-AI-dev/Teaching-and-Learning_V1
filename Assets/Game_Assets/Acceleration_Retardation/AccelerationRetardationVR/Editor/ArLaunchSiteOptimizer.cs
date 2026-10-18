using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TeachingAndLearning.AccelerationRetardation.EditorTools
{
    /// <summary>
    /// Builds the optimised static launch yard: selected source modules are merged per material into a handful of meshes.
    /// Rocket modules, moving clamps, swing arms, the strongback and the catalogue landing parts are excluded; the pad
    /// mount with its clamps becomes a separate small prefab.
    /// </summary>
    public static class ArLaunchSiteOptimizer
    {
        public const string EnvironmentPrefabName = "ArLaunchComplex_Optimized.prefab";
        public const string MountPrefabName = "ArLaunchMount.prefab";

        static readonly HashSet<int> Excluded = new HashSet<int> { 121, 122, 123, 124, 125, 128, 150, 151, 152, 153, 154, 201, 202, 203 };

        public sealed class Stats
        {
            public int SourceRenderers, SourceMaterials, MergedRenderers, MergedMaterials, ExcludedModules, IncludedModules;
            public long SourceTriangles, MergedTriangles;
        }

        public static int ModuleNumber(string nodeName)
        {
            int dash = nodeName.IndexOf('-');
            int n;
            return dash > 0 && int.TryParse(nodeName.Substring(0, dash), out n) ? n : -1;
        }

        static Transform YardRoot(GameObject sourceInstance)
        {
            var t = sourceInstance.transform;
            return t.childCount == 1 ? t.GetChild(0) : t;
        }

        public static Stats Build(ArSourceAssetManifestData manifest)
        {
            ArEditorPaths.EnsureFolder(ArEditorPaths.PrefabsEnvironment);
            ArEditorPaths.EnsureFolder(ArEditorPaths.Meshes);
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(ArEditorPaths.SourceCatalogPrefab);
            if (src == null) throw new System.InvalidOperationException("source catalog prefab is missing; run '01 Import Source GLB' first");
            var inst = Object.Instantiate(src);
            var stats = new Stats();
            GameObject env = new GameObject("ImportedLaunchComplex_Optimized");
            try
            {
                var yard = YardRoot(inst);
                var all = inst.GetComponentsInChildren<MeshRenderer>(true);
                stats.SourceRenderers = all.Length;
                var srcMats = new HashSet<Material>();
                foreach (var r in all)
                {
                    srcMats.Add(r.sharedMaterial);
                    stats.SourceTriangles += r.GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3;
                }
                stats.SourceMaterials = srcMats.Count;

                var groups = new Dictionary<Material, List<CombineInstance>>();
                GameObject mountSource = null;
                for (int i = 0; i < yard.childCount; i++)
                {
                    var module = yard.GetChild(i);
                    int num = ModuleNumber(module.name);
                    if (num == 121) mountSource = module.gameObject;
                    if (Excluded.Contains(num)) { stats.ExcludedModules++; continue; }
                    stats.IncludedModules++;
                    foreach (var r in module.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        var mf = r.GetComponent<MeshFilter>();
                        List<CombineInstance> list;
                        if (!groups.TryGetValue(r.sharedMaterial, out list)) { list = new List<CombineInstance>(); groups[r.sharedMaterial] = list; }
                        list.Add(new CombineInstance { mesh = mf.sharedMesh, transform = r.transform.localToWorldMatrix });
                    }
                }

                foreach (var kv in groups)
                {
                    var mesh = new Mesh { name = "ArEnv_" + kv.Key.name.Replace(ArGlbMaterialBuilder.SourcePrefix, string.Empty), indexFormat = IndexFormat.UInt32 };
                    mesh.CombineMeshes(kv.Value.ToArray(), true, true);
                    mesh.RecalculateBounds();
                    string path = ArEditorPaths.Meshes + "/" + mesh.name + ".asset";
                    if (File.Exists(ArEditorPaths.Absolute(path))) AssetDatabase.DeleteAsset(path);
                    AssetDatabase.CreateAsset(mesh, path);
                    var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                    var go = new GameObject("Combined_" + kv.Key.name.Replace(ArGlbMaterialBuilder.SourcePrefix, string.Empty));
                    go.transform.SetParent(env.transform, false);
                    go.isStatic = true;
                    go.AddComponent<MeshFilter>().sharedMesh = saved;
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = kv.Key;
                    stats.MergedRenderers++;
                    stats.MergedTriangles += saved.triangles.Length / 3;
                }
                stats.MergedMaterials = groups.Count;

                var ground = new GameObject("YardGroundCollider");
                ground.transform.SetParent(env.transform, false);
                var bc = ground.AddComponent<BoxCollider>();
                bc.center = new Vector3(-4f, -0.25f, 4f);
                bc.size = new Vector3(100f, 0.5f, 84f);

                string envPath = ArEditorPaths.PrefabsEnvironment + "/" + EnvironmentPrefabName;
                PrefabUtility.SaveAsPrefabAsset(env, envPath);
                if (manifest != null)
                {
                    manifest.nodes.RemoveAll(n => n.generatedPath == envPath);
                    ArSourceAssetManifest.AddEntry(manifest, -1, "yard modules (000-262 except excluded)", envPath,
                        "derived: static yard merged per material; excluded modules " + string.Join(",", new List<int>(Excluded).ConvertAll(x => x.ToString()).ToArray()));
                }

                if (mountSource != null) BuildMountPrefab(mountSource, manifest);
            }
            finally
            {
                Object.DestroyImmediate(env);
                Object.DestroyImmediate(inst);
            }
            return stats;
        }

        static void BuildMountPrefab(GameObject mountSource, ArSourceAssetManifestData manifest)
        {
            var clone = Object.Instantiate(mountSource);
            clone.name = "LaunchMount";
            clone.transform.position = Vector3.zero;
            clone.transform.rotation = Quaternion.identity;
            clone.transform.localScale = Vector3.one;
            foreach (var r in clone.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.sharedMaterial != null && r.sharedMaterial.name == "ArSrc_glass") r.sharedMaterial = ArMaterialLibraryBuilder.M("rktGlass");
            }
            // group each clamp's parts under a pivot so the clamps can swing open as units
            foreach (var letter in new[] { "a", "b", "c", "d" })
            {
                var parts = new List<Transform>();
                for (int i = 0; i < clone.transform.childCount; i++)
                    if (clone.transform.GetChild(i).name.StartsWith("121-launch-mount-with-clamps/clamp-" + letter + "/")) parts.Add(clone.transform.GetChild(i));
                if (parts.Count == 0) continue;
                var pivot = new GameObject("ClampPivot_" + letter).transform;
                pivot.SetParent(clone.transform, false);
                Vector3 p = parts[0].localPosition;
                pivot.localPosition = new Vector3(p.x, p.y, p.z);
                foreach (var part in parts) part.SetParent(pivot, true);
            }
            string path = ArEditorPaths.PrefabsEnvironment + "/" + MountPrefabName;
            PrefabUtility.SaveAsPrefabAsset(clone, path);
            Object.DestroyImmediate(clone);
            if (manifest != null)
            {
                manifest.nodes.RemoveAll(n => n.generatedPath == path);
                ArSourceAssetManifest.AddEntry(manifest, 446, "121-launch-mount-with-clamps", path, "derived: separate launch mount with clamps");
            }
        }
    }
}
