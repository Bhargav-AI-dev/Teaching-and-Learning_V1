using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation.EditorTools
{
    /// <summary>
    /// Builds the two derived rocket prefabs from clones of named source modules. The source GLB and the generated source
    /// catalog are never changed. Derived materials give the reference look (red nose and bands), and two procedural
    /// side boosters with red nose cones are attached to the launch rocket.
    /// </summary>
    public static class ArRocketPrefabAssembler
    {
        public const string LaunchPrefabName = "ArLaunchRocket.prefab";
        public const string LandingPrefabName = "ArLandingRocket.prefab";
        const float CoreBaseWorldY = 4.0f;
        const float LegTiltDegrees = 24f;

        static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                var r = FindDeep(root.GetChild(i), name);
                if (r != null) return r;
            }
            return null;
        }

        static GameObject InstantiateSource()
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(ArEditorPaths.SourceCatalogPrefab);
            if (src == null) throw new System.InvalidOperationException("source catalog prefab is missing; run '01 Import Source GLB' first");
            return Object.Instantiate(src);
        }

        static GameObject CloneModule(Transform sourceRoot, string nodeName, Transform parent, string newName, Vector3 localPosition)
        {
            var node = FindDeep(sourceRoot, nodeName);
            if (node == null) throw new System.InvalidOperationException("source node not found: " + nodeName);
            var clone = Object.Instantiate(node.gameObject);
            clone.name = newName;
            clone.transform.SetParent(parent, false);
            clone.transform.localPosition = localPosition;
            clone.transform.localRotation = Quaternion.identity;
            clone.transform.localScale = Vector3.one;
            return clone;
        }

        static Material Remap(Material src)
        {
            if (src == null) return null;
            switch (src.name)
            {
                case "ArSrc_white": return ArMaterialLibraryBuilder.M("rktWhite");
                case "ArSrc_cryo": return ArMaterialLibraryBuilder.M("rktCryo");
                case "ArSrc_charcoal": return ArMaterialLibraryBuilder.M("rktCharcoal");
                case "ArSrc_steel": return ArMaterialLibraryBuilder.M("rktSteel");
                case "ArSrc_red": return ArMaterialLibraryBuilder.M("rktRed");
                case "ArSrc_yellow": return ArMaterialLibraryBuilder.M("rktYellow");
                case "ArSrc_glass": return ArMaterialLibraryBuilder.M("rktGlass");
                default: return src;
            }
        }

        static void RemapMaterials(GameObject go)
        {
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = Remap(mats[i]);
                r.sharedMaterials = mats;
            }
        }

        static Mesh SaveMesh(Mesh mesh)
        {
            ArEditorPaths.EnsureFolder(ArEditorPaths.Meshes);
            string path = ArEditorPaths.Meshes + "/" + mesh.name + ".asset";
            if (File.Exists(ArEditorPaths.Absolute(path))) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            return AssetDatabase.LoadAssetAtPath<Mesh>(path);
        }

        static GameObject Part(Transform parent, string name, Mesh mesh, Material mat, Vector3 pos, Quaternion rot, Vector3 scale)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        /// <summary>Splits a mesh into two sub-meshes at a ring of vertices: triangles above the cut get sub-mesh 1 (red nose).</summary>
        public static Mesh SplitAtHeight(Mesh src, string name, float cutFraction)
        {
            var v = src.vertices;
            var n = src.normals;
            var t = src.triangles;
            float minY = float.MaxValue, maxY = float.MinValue;
            for (int i = 0; i < v.Length; i++) { minY = Mathf.Min(minY, v[i].y); maxY = Mathf.Max(maxY, v[i].y); }
            float target = minY + (maxY - minY) * cutFraction;
            float cut = target, best = float.MaxValue;
            for (int i = 0; i < v.Length; i++)
            {
                float d = Mathf.Abs(v[i].y - target);
                if (d < best) { best = d; cut = v[i].y; }
            }
            var low = new List<int>(); var high = new List<int>();
            for (int i = 0; i + 2 < t.Length; i += 3)
            {
                bool above = v[t[i]].y >= cut - 1e-4f && v[t[i + 1]].y >= cut - 1e-4f && v[t[i + 2]].y >= cut - 1e-4f;
                var l = above ? high : low;
                l.Add(t[i]); l.Add(t[i + 1]); l.Add(t[i + 2]);
            }
            var m = new Mesh { name = name };
            m.vertices = v; m.normals = n;
            m.subMeshCount = 2;
            m.SetTriangles(low, 0);
            m.SetTriangles(high, 1);
            m.RecalculateBounds();
            return m;
        }

        static void FinishAssembly(GameObject root, ArRocketAssetAssembly asm, float height)
        {
            asm.renderers = root.GetComponentsInChildren<Renderer>(true);
            asm.stackHeight = height;
        }

        // ------------------------------------------------------------------ launch rocket
        public static GameObject BuildLaunchRocket(ArSourceAssetManifestData manifest)
        {
            ArEditorPaths.EnsureFolder(ArEditorPaths.PrefabsRocket);
            var source = InstantiateSource();
            GameObject root = new GameObject("LaunchRocket");
            try
            {
                var stack = new GameObject("Stack").transform;
                stack.SetParent(root.transform, false);
                var core = CloneModule(source.transform, "122-first-stage-core", stack, "122-first-stage-core", Vector3.zero);
                var inter = CloneModule(source.transform, "123-interstage", stack, "123-interstage", new Vector3(0f, 28f - CoreBaseWorldY, 0f));
                var second = CloneModule(source.transform, "124-second-stage", stack, "124-second-stage", new Vector3(0f, 29.6f - CoreBaseWorldY, 0f));
                var fairing = CloneModule(source.transform, "125-payload-fairing-halves", stack, "125-payload-fairing-halves", new Vector3(0f, 41.9f - CoreBaseWorldY, 0f));
                RemapMaterials(core); RemapMaterials(inter); RemapMaterials(second); RemapMaterials(fairing);

                foreach (var half in new[] { "125-payload-fairing-halves/fairing-a/white", "125-payload-fairing-halves/fairing-b/white" })
                {
                    var t = FindDeep(fairing.transform, half);
                    var mf = t.GetComponent<MeshFilter>();
                    var split = SaveMesh(SplitAtHeight(mf.sharedMesh, "ArRocket_" + half.Split('/')[1].Replace("-", "_") + "_Nose", 0.5f));
                    mf.sharedMesh = split;
                    t.GetComponent<MeshRenderer>().sharedMaterials = new[] { ArMaterialLibraryBuilder.M("rktWhite"), ArMaterialLibraryBuilder.M("rktNoseRed") };
                }
                var bandMesh = SaveMesh(ArProceduralPrimitiveFactory.Cylinder("ArRocket_RedBand", 1.93f, 0.9f, 20, true, false, false));
                Part(stack, "RedBand_Fairing", bandMesh, ArMaterialLibraryBuilder.M("rktNoseRed"), new Vector3(0f, 41.9f - CoreBaseWorldY + 0.1f, 0f), Quaternion.identity, Vector3.one);
                Part(stack, "RedBand_SecondStage", bandMesh, ArMaterialLibraryBuilder.M("rktNoseRed"), new Vector3(0f, 31.7f - CoreBaseWorldY, 0f), Quaternion.identity, new Vector3(0.96f, 1f, 0.96f));

                var bodyMesh = SaveMesh(ArProceduralPrimitiveFactory.Cylinder("ArRocket_BoosterBody", 0.85f, 14.2f, 14, true, false, false));
                var boosterBand = SaveMesh(ArProceduralPrimitiveFactory.Cylinder("ArRocket_BoosterBand", 0.88f, 1.1f, 14, true, false, false));
                var noseMesh = SaveMesh(ArProceduralPrimitiveFactory.Ogive("ArRocket_BoosterNose", 0.86f, 3.8f, 14, 6));
                var bellMesh = SaveMesh(ArProceduralPrimitiveFactory.Lathe("ArRocket_BoosterBell", new[] { new Vector2(0.35f, 0.9f), new Vector2(0.62f, 0f) }, 12, true));
                var strutMesh = SaveMesh(ArProceduralPrimitiveFactory.Box("ArRocket_BoosterStrut", new Vector3(1.5f, 0.35f, 0.35f)));
                var boosterAnchors = new List<Transform>();
                for (int side = -1; side <= 1; side += 2)
                {
                    string suffix = side < 0 ? "Left" : "Right";
                    var b = new GameObject("Booster_" + suffix).transform;
                    b.SetParent(root.transform, false);
                    b.localPosition = new Vector3(side * 3.15f, 0.9f, -0.2f);
                    Part(b, "Body", bodyMesh, ArMaterialLibraryBuilder.M("rktWhite"), Vector3.zero, Quaternion.identity, Vector3.one);
                    Part(b, "BandLow", boosterBand, ArMaterialLibraryBuilder.M("rktNoseRed"), new Vector3(0f, 3.4f, 0f), Quaternion.identity, Vector3.one);
                    Part(b, "BandHigh", boosterBand, ArMaterialLibraryBuilder.M("rktNoseRed"), new Vector3(0f, 9.4f, 0f), Quaternion.identity, Vector3.one);
                    Part(b, "NoseCone", noseMesh, ArMaterialLibraryBuilder.M("rktNoseRed"), new Vector3(0f, 14.2f, 0f), Quaternion.identity, Vector3.one);
                    Part(b, "Bell", bellMesh, ArMaterialLibraryBuilder.M("rktSteel"), new Vector3(0f, -0.9f, 0f), Quaternion.identity, Vector3.one);
                    Part(b, "StrutLow", strutMesh, ArMaterialLibraryBuilder.M("rktCharcoal"), new Vector3(-side * 1.25f, 3.0f, 0f), Quaternion.identity, Vector3.one);
                    Part(b, "StrutHigh", strutMesh, ArMaterialLibraryBuilder.M("rktCharcoal"), new Vector3(-side * 1.25f, 12.0f, 0f), Quaternion.identity, Vector3.one);
                    var a = new GameObject("BoosterExhaust_" + suffix).transform;
                    a.SetParent(b, false);
                    a.localPosition = new Vector3(0f, -0.9f, 0f);
                    boosterAnchors.Add(a);
                }

                var asm = root.AddComponent<ArRocketAssetAssembly>();
                var main = new GameObject("ExhaustAnchor").transform; main.SetParent(root.transform, false); main.localPosition = new Vector3(0f, 0.2f, 0f);
                var nose = new GameObject("NoseTip").transform; nose.SetParent(root.transform, false); nose.localPosition = new Vector3(0f, 49.3f - CoreBaseWorldY, 0f);
                var baseA = new GameObject("BaseAnchor").transform; baseA.SetParent(root.transform, false);
                asm.exhaustAnchor = main; asm.noseTip = nose; asm.baseAnchor = baseA;
                asm.boosterExhaustAnchors = boosterAnchors.ToArray();
                FinishAssembly(root, asm, 49.3f - CoreBaseWorldY);

                string path = ArEditorPaths.PrefabsRocket + "/" + LaunchPrefabName;
                var saved = PrefabUtility.SaveAsPrefabAsset(root, path);
                RecordManifest(manifest, "122-first-stage-core / 123-interstage / 124-second-stage / 125-payload-fairing-halves", path, "derived launch rocket; fairing split into a red nose; 2 procedural boosters");
                return saved;
            }
            finally { Object.DestroyImmediate(root); Object.DestroyImmediate(source); }
        }

        // ------------------------------------------------------------------ landing first stage
        public static GameObject BuildLandingRocket(ArSourceAssetManifestData manifest)
        {
            ArEditorPaths.EnsureFolder(ArEditorPaths.PrefabsRocket);
            var source = InstantiateSource();
            GameObject root = new GameObject("LandingRocket");
            try
            {
                var stack = new GameObject("Stack").transform;
                stack.SetParent(root.transform, false);
                var engines = CloneModule(source.transform, "203-engine-cluster", stack, "203-engine-cluster", new Vector3(0f, -0.1f, 0f));
                var legs = CloneModule(source.transform, "202-landing-leg-set", stack, "202-landing-leg-set", Vector3.zero);
                var core = CloneModule(source.transform, "122-first-stage-core", stack, "122-first-stage-core", new Vector3(0f, 4.2f, 0f));
                var fins = CloneModule(source.transform, "201-grid-fin-set", stack, "201-grid-fin-set", new Vector3(0f, 4.2f + 24f - 0.2f, 0f));
                RemapMaterials(engines); RemapMaterials(legs); RemapMaterials(core); RemapMaterials(fins);

                var feet = new List<Transform>();
                foreach (var leg in new[] { "leg-z-a", "leg-z-b", "leg-x-a", "leg-x-b" })
                {
                    var group = new List<Transform>();
                    for (int i = 0; i < legs.transform.childCount; i++)
                        if (legs.transform.GetChild(i).name.StartsWith("202-landing-leg-set/" + leg + "/")) group.Add(legs.transform.GetChild(i));
                    if (group.Count == 0) continue;
                    Vector3 p = group[0].localPosition;
                    Vector3 outward = new Vector3(p.x, 0f, p.z).normalized;
                    if (outward.sqrMagnitude < 0.01f) outward = Vector3.right;
                    var pivot = new GameObject("LegPivot_" + leg).transform;
                    pivot.SetParent(legs.transform, false);
                    pivot.localPosition = new Vector3(p.x, 3.7f, p.z);
                    foreach (var g in group) g.SetParent(pivot, true);
                    float s = Mathf.Sin(LegTiltDegrees * Mathf.Deg2Rad), c = Mathf.Cos(LegTiltDegrees * Mathf.Deg2Rad);
                    pivot.localRotation = Quaternion.FromToRotation(Vector3.down, new Vector3(outward.x * s, -c, outward.z * s));
                    var foot = new GameObject("Foot_" + leg).transform;
                    foot.SetParent(pivot, false);
                    foot.localPosition = new Vector3(0f, -3.4f, 0f);
                    feet.Add(foot);
                }

                float topY = 4.2f + 24f - 0.2f + 3f;
                var capMesh = SaveMesh(ArProceduralPrimitiveFactory.Ogive("ArRocket_LandingNose", 1.86f, 6.5f, 20, 7));
                Part(stack, "NoseCap", capMesh, ArMaterialLibraryBuilder.M("rktNoseRed"), new Vector3(0f, topY - 0.1f, 0f), Quaternion.identity, Vector3.one);
                var bandMesh = SaveMesh(ArProceduralPrimitiveFactory.Cylinder("ArRocket_LandingBand", 1.9f, 0.8f, 20, true, false, false));
                Part(stack, "RedBand", bandMesh, ArMaterialLibraryBuilder.M("rktNoseRed"), new Vector3(0f, topY - 0.9f, 0f), Quaternion.identity, Vector3.one);

                var rs = stack.GetComponentsInChildren<Renderer>(true);
                var bb = rs[0].bounds;
                for (int i = 1; i < rs.Length; i++) bb.Encapsulate(rs[i].bounds);
                float shift = -bb.min.y;
                stack.localPosition = new Vector3(0f, shift, 0f);
                topY += shift;

                var asm = root.AddComponent<ArRocketAssetAssembly>();
                asm.isLanding = true;
                var exhaust = new GameObject("ExhaustAnchor").transform; exhaust.SetParent(root.transform, false); exhaust.localPosition = new Vector3(0f, shift + 0.1f, 0f);
                var nose = new GameObject("NoseTip").transform; nose.SetParent(root.transform, false); nose.localPosition = new Vector3(0f, topY + 6.4f, 0f);
                var baseA = new GameObject("BaseAnchor").transform; baseA.SetParent(root.transform, false);
                asm.exhaustAnchor = exhaust; asm.noseTip = nose; asm.baseAnchor = baseA;
                asm.feetAnchors = feet.ToArray();
                asm.fins = new[] { FindDeep(fins.transform, "201-grid-fin-set/fin-z-a/charcoal"), FindDeep(fins.transform, "201-grid-fin-set/fin-z-b/charcoal"),
                                   FindDeep(fins.transform, "201-grid-fin-set/fin-x-a/charcoal"), FindDeep(fins.transform, "201-grid-fin-set/fin-x-b/charcoal") };
                FinishAssembly(root, asm, topY + 6.4f);

                var col = root.AddComponent<BoxCollider>();
                col.isTrigger = true; col.center = new Vector3(0f, (topY + 6.4f) * 0.5f, 0f); col.size = new Vector3(4.6f, topY + 6.4f, 4.6f);

                string path = ArEditorPaths.PrefabsRocket + "/" + LandingPrefabName;
                var saved = PrefabUtility.SaveAsPrefabAsset(root, path);
                RecordManifest(manifest, "122-first-stage-core / 201-grid-fin-set / 202-landing-leg-set / 203-engine-cluster", path, "derived landing first stage; legs deployed; cap added");
                return saved;
            }
            finally { Object.DestroyImmediate(root); Object.DestroyImmediate(source); }
        }

        static void RecordManifest(ArSourceAssetManifestData manifest, string sources, string generated, string note)
        {
            if (manifest == null) return;
            manifest.nodes.RemoveAll(n => n.generatedPath == generated);
            ArSourceAssetManifest.AddEntry(manifest, -1, sources, generated, "derived: " + note);
        }
    }
}
