using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TeachingAndLearning.AccelerationRetardation.EditorTools
{
    /// <summary>
    /// Procedural world prefabs: backdrop (ground, angular mountains, evergreens, clouds), the separate dusk landing field (pad with
    /// yellow/black hazard ring, fences, floodlight masts and warning boards cloned from GLB modules), control bunkers and particle FX.
    /// </summary>
    public static class ArProceduralPrefabBuilder
    {
        public const string BackdropPrefab = "ArBackdrop.prefab";
        public const string LandingFieldPrefab = "ArLandingField.prefab";
        public const string LaunchBunkerPrefab = "ArLaunchBunker.prefab";
        public const string LandingBunkerPrefab = "ArLandingBunker.prefab";
        public const string LaunchFxPrefab = "ArLaunchFX.prefab";
        public const string LandingFxPrefab = "ArLandingFX.prefab";

        // world layout (Unity metres)
        public static readonly Vector3 LaunchPadAnchor = new Vector3(0f, 4.0f, 8f);
        public static readonly Vector3 LaunchSeatFloor = new Vector3(0f, 10.0f, -77f);
        public static readonly Vector3 LandingPadAnchor = new Vector3(200f, 0.12f, 8f);
        public static readonly Vector3 LandingSeatFloor = new Vector3(200f, 0.8f, -26f);
        public static readonly Vector3 BackdropCentre = new Vector3(100f, 0f, 0f);

        static Material M(string key) { return ArMaterialLibraryBuilder.M(key); }

        // ================================================================== backdrop
        static bool InsideExclusion(float x, float z)
        {
            // launch yard + bunker corridor, landing field + bunker corridor
            if (x > -66f && x < 60f && z > -80f && z < 56f) return true;
            if (x > 138f && x < 262f && z > -62f && z < 70f) return true;
            return false;
        }

        public static GameObject BuildBackdrop()
        {
            var root = new GameObject("ProceduralBackdrop");
            try
            {
                ArEditorKit.Place("GroundDisc", root.transform, ArEditorKit.SaveMesh(ArProceduralPrimitiveFactory.Annulus("ArBackdrop_Ground", 0f, 1100f, 48)), M("ground"), BackdropCentre + new Vector3(0f, -0.08f, 0f));

                // faceted mountains in three tones (far, mid, near)
                var rng = new System.Random(2024);
                var far = new ArMeshBuilder(); var mid = new ArMeshBuilder(); var near = new ArMeshBuilder();
                int peaks = 34;
                for (int i = 0; i < peaks; i++)
                {
                    float ang = ((float)i / peaks + (float)(rng.NextDouble() - 0.5) * 0.02f) * Mathf.PI * 2f;
                    float ring = i % 3;
                    float r = 400f + ring * 55f + (float)rng.NextDouble() * 40f;
                    float h = 90f + (float)rng.NextDouble() * 110f + (i % 5 == 0 ? 40f : 0f);
                    float br = 110f + (float)rng.NextDouble() * 70f;
                    var peak = ArProceduralPrimitiveFactory.Peak("tmp", br, h, 100 + i, 9);
                    Vector3 pos = BackdropCentre + new Vector3(Mathf.Cos(ang) * r, 0f, Mathf.Sin(ang) * r);
                    var m = Matrix4x4.TRS(pos, Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f), Vector3.one);
                    (ring == 0 ? far : (ring == 1 ? mid : near)).Append(peak, m);
                    Object.DestroyImmediate(peak);
                }
                ArEditorKit.Place("MountainsFar", root.transform, ArEditorKit.SaveMesh(far.ToMesh("ArBackdrop_MountainsFar")), M("mountainFar"), Vector3.zero);
                ArEditorKit.Place("MountainsMid", root.transform, ArEditorKit.SaveMesh(mid.ToMesh("ArBackdrop_MountainsMid")), M("mountainMid"), Vector3.zero);
                ArEditorKit.Place("MountainsNear", root.transform, ArEditorKit.SaveMesh(near.ToMesh("ArBackdrop_MountainsNear")), M("mountainNear"), Vector3.zero);

                // evergreens merged into one mesh (trunk / light / dark foliage)
                var trees = new ArMeshBuilder();
                var pineA = ArProceduralPrimitiveFactory.Pine("tmpPine", 1f);
                int placed = 0, attempts = 0;
                while (placed < 520 && attempts < 8000)
                {
                    attempts++;
                    float ang = (float)rng.NextDouble() * Mathf.PI * 2f;
                    float r = 60f + Mathf.Sqrt((float)rng.NextDouble()) * 330f;
                    float x = BackdropCentre.x + Mathf.Cos(ang) * r, z = BackdropCentre.z + Mathf.Sin(ang) * r;
                    if (InsideExclusion(x, z)) continue;
                    // keep an open yard apron and a slight tree line in front of the mountains
                    float h = 9f + (float)rng.NextDouble() * 12f;
                    var m = Matrix4x4.TRS(new Vector3(x, 0f, z), Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f), Vector3.one * h);
                    trees.Append(pineA, m, 0, 0);
                    trees.Append(pineA, m, rng.NextDouble() < 0.5 ? 1 : 2, 1);
                    placed++;
                }
                Object.DestroyImmediate(pineA);
                var treeGo = ArEditorKit.Place("Evergreens", root.transform, ArEditorKit.SaveMesh(trees.ToMesh("ArBackdrop_Evergreens")), M("trunk"), Vector3.zero);
                treeGo.sharedMaterials = new[] { M("trunk"), M("pine"), M("pineDark") };

                // clouds
                var clouds = new ArMeshBuilder();
                for (int i = 0; i < 12; i++)
                {
                    float ang = (float)rng.NextDouble() * Mathf.PI * 2f;
                    float r = 120f + (float)rng.NextDouble() * 520f;
                    var cloud = ArProceduralPrimitiveFactory.Cloud("tmpCloud", 40 + i);
                    float s = 30f + (float)rng.NextDouble() * 50f;
                    clouds.Append(cloud, Matrix4x4.TRS(BackdropCentre + new Vector3(Mathf.Cos(ang) * r, 150f + (float)rng.NextDouble() * 110f, Mathf.Sin(ang) * r), Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f), new Vector3(s, s * 0.7f, s)));
                    Object.DestroyImmediate(cloud);
                }
                var cl = ArEditorKit.Place("Clouds", root.transform, ArEditorKit.SaveMesh(clouds.ToMesh("ArBackdrop_Clouds")), M("cloud"), Vector3.zero);
                cl.shadowCastingMode = ShadowCastingMode.Off;
                return ArEditorKit.SavePrefab(root, ArEditorPaths.PrefabsEnvironment + "/" + BackdropPrefab);
            }
            finally { Object.DestroyImmediate(root); }
        }

        // ================================================================== landing field
        static Transform FindDeep(Transform r, string name)
        {
            if (r.name == name) return r;
            for (int i = 0; i < r.childCount; i++) { var f = FindDeep(r.GetChild(i), name); if (f != null) return f; }
            return null;
        }

        public static GameObject BuildLandingField(ArSourceAssetManifestData manifest)
        {
            var root = new GameObject("LandingField");
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(ArEditorPaths.SourceCatalogPrefab);
            GameObject source = Object.Instantiate(src);
            try
            {
                var c = LandingPadAnchor;
                Vector3 pad = new Vector3(c.x, 0f, c.z);
                ArEditorKit.Place("FieldGround", root.transform, ArEditorKit.SaveMesh(ArProceduralPrimitiveFactory.Annulus("ArField_Ground", 0f, 125f, 48)), M("groundField"), pad + new Vector3(0f, 0.02f, 0f));
                ArEditorKit.Place("FieldDirtApron", root.transform, ArEditorKit.SaveMesh(ArProceduralPrimitiveFactory.Annulus("ArField_Apron", 0f, 38f, 40)), M("dirt"), pad + new Vector3(0f, 0.035f, 0f));

                // pad slab
                ArEditorKit.Place("PadSlab", root.transform, ArEditorKit.SaveMesh(ArProceduralPrimitiveFactory.Cylinder("ArField_Pad", 9.2f, 0.12f, 40, true, false, true)), M("concrete"), pad);
                ArEditorKit.Place("PadInner", root.transform, ArEditorKit.SaveMesh(ArProceduralPrimitiveFactory.Annulus("ArField_PadInner", 0f, 5.9f, 40)), M("concreteDark"), pad + new Vector3(0f, 0.125f, 0f));

                // yellow / black hazard ring, radius about 7 m
                var hz = new ArMeshBuilder();
                int segs = 40;
                for (int k = 0; k < segs; k++)
                {
                    float a0 = (float)k / segs * Mathf.PI * 2f, a1 = (float)(k + 1) / segs * Mathf.PI * 2f;
                    float r0 = 6.0f, r1 = 7.0f;
                    Vector3 p00 = new Vector3(Mathf.Cos(a0) * r0, 0f, Mathf.Sin(a0) * r0), p01 = new Vector3(Mathf.Cos(a1) * r0, 0f, Mathf.Sin(a1) * r0);
                    Vector3 p10 = new Vector3(Mathf.Cos(a0) * r1, 0f, Mathf.Sin(a0) * r1), p11 = new Vector3(Mathf.Cos(a1) * r1, 0f, Mathf.Sin(a1) * r1);
                    hz.Quad(p00, p01, p11, p10, Vector3.up, k % 2);
                }
                var ring = ArEditorKit.Place("HazardRing", root.transform, ArEditorKit.SaveMesh(hz.ToMesh("ArField_HazardRing")), M("hazardYellow"), pad + new Vector3(0f, 0.13f, 0f));
                ring.sharedMaterials = new[] { M("hazardYellow"), M("hazardBlack") };

                // target circle (1.5 m) and cross
                var targetRing = ArEditorKit.Place("TargetRing", root.transform, ArEditorKit.SaveMesh(ArProceduralPrimitiveFactory.Annulus("ArField_TargetRing", 1.25f, 1.5f, 36)), M("uiYellow"), pad + new Vector3(0f, 0.14f, 0f));
                var bar = ArEditorKit.SaveMesh(ArProceduralPrimitiveFactory.Box("ArField_CrossBar", new Vector3(3.0f, 0.01f, 0.14f)));
                ArEditorKit.Place("CrossA", root.transform, bar, M("padWhite"), pad + new Vector3(0f, 0.135f, 0f));
                ArEditorKit.Place("CrossB", root.transform, bar, M("padWhite"), pad + new Vector3(0f, 0.135f, 0f), Quaternion.Euler(0f, 90f, 0f), Vector3.one);
                ArEditorKit.Place("OuterRing", root.transform, ArEditorKit.SaveMesh(ArProceduralPrimitiveFactory.Annulus("ArField_OuterRing", 8.5f, 8.75f, 40)), M("padWhite"), pad + new Vector3(0f, 0.13f, 0f));

                var shadowMesh = ArEditorKit.SaveMesh(ArProceduralPrimitiveFactory.Annulus("ArField_ShadowBlob", 0f, 0.9f, 20));
                var shadow = ArEditorKit.Place("ShadowMarker", root.transform, shadowMesh, M("buttonShadow"), pad + new Vector3(0f, 0.16f, 0f));
                shadow.shadowCastingMode = ShadowCastingMode.Off;

                // props cloned from GLB modules, merged per material
                var props = new GameObject("PropsTemp").transform;
                props.SetParent(root.transform, false);
                var yard = source.transform.childCount == 1 ? source.transform.GetChild(0) : source.transform;
                Transform fence = FindDeep(yard, "224-perimeter-fence-panel");
                Quaternion fenceRot = fence.localRotation;
                float minX = c.x - 52f, maxX = c.x + 52f, minZ = c.z - 52f, maxZ = c.z + 52f;
                for (float z = minZ; z <= maxZ; z += 4f) { Prop(fence, props, new Vector3(minX, 0f, z), fenceRot); Prop(fence, props, new Vector3(maxX, 0f, z), fenceRot); }
                for (float x = minX + 4f; x < maxX; x += 4f) { Prop(fence, props, new Vector3(x, 0f, minZ), Quaternion.Euler(0f, 90f, 0f) * fenceRot); Prop(fence, props, new Vector3(x, 0f, maxZ), Quaternion.Euler(0f, 90f, 0f) * fenceRot); }
                // short fence runs either side of the pad, in front of it (as in the reference landing view)
                for (float fx = 12f; fx <= 34f; fx += 4f)
                {
                    Prop(fence, props, new Vector3(c.x - fx, 0f, c.z - 12f), Quaternion.Euler(0f, 90f, 0f) * fenceRot);
                    Prop(fence, props, new Vector3(c.x + fx, 0f, c.z - 12f), Quaternion.Euler(0f, 90f, 0f) * fenceRot);
                }
                Transform mast = FindDeep(yard, "186-floodlight-mast");
                var masts = new[] { new Vector3(c.x - 40f, 0f, c.z - 30f), new Vector3(c.x + 40f, 0f, c.z - 30f), new Vector3(c.x - 40f, 0f, c.z + 36f), new Vector3(c.x + 40f, 0f, c.z + 36f) };
                foreach (var m in masts) Prop(mast, props, m, Quaternion.identity);
                Transform sign = FindDeep(yard, "182-warning-sign-board");
                Prop(sign, props, new Vector3(c.x - 14f, 0f, c.z - 46f), Quaternion.identity); Prop(sign, props, new Vector3(c.x + 14f, 0f, c.z - 46f), Quaternion.identity); Prop(sign, props, new Vector3(c.x + 40f, 0f, c.z - 46f), Quaternion.identity);
                Transform sock = FindDeep(yard, "192-windsock");
                Prop(sock, props, new Vector3(c.x + 30f, 0f, c.z - 20f), Quaternion.identity);
                MergeByMaterial(props, root.transform, "FieldProps");
                Object.DestroyImmediate(props.gameObject);

                // mast lamp emitters (visual only)
                var lamp = ArEditorKit.SaveMesh(ArProceduralPrimitiveFactory.Box("ArField_Lamp", new Vector3(2.2f, 0.5f, 0.5f)));
                foreach (var m in masts) ArEditorKit.Place("MastLamp", root.transform, lamp, M("rktGlow"), m + new Vector3(0f, 12.6f, -0.7f));

                // anchors
                ArEditorKit.Node("PadCentre", root.transform, LandingPadAnchor);
                var tr = root.AddComponent<ArLandingPadView>();
                tr.shadowMarker = shadow.transform; tr.targetRing = targetRing; tr.padRadius = 7f;
                return ArEditorKit.SavePrefab(root, ArEditorPaths.PrefabsEnvironment + "/" + LandingFieldPrefab);
            }
            finally { Object.DestroyImmediate(root); Object.DestroyImmediate(source); }
        }

        static void Prop(Transform template, Transform parent, Vector3 pos, Quaternion rot)
        {
            var clone = Object.Instantiate(template.gameObject);
            clone.transform.SetParent(parent, false);
            clone.transform.localPosition = pos;
            clone.transform.localRotation = rot;
            clone.transform.localScale = Vector3.one;
        }

        /// <summary>Merges every renderer under <paramref name="from"/> into one mesh per material under <paramref name="to"/>.</summary>
        public static void MergeByMaterial(Transform from, Transform to, string namePrefix)
        {
            var groups = new Dictionary<Material, List<CombineInstance>>();
            foreach (var r in from.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mf = r.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                List<CombineInstance> l;
                if (!groups.TryGetValue(r.sharedMaterial, out l)) { l = new List<CombineInstance>(); groups[r.sharedMaterial] = l; }
                l.Add(new CombineInstance { mesh = mf.sharedMesh, transform = to.worldToLocalMatrix * r.transform.localToWorldMatrix });
            }
            foreach (var kv in groups)
            {
                var mesh = new Mesh { name = "Ar_" + namePrefix + "_" + kv.Key.name.Replace(ArGlbMaterialBuilder.SourcePrefix, string.Empty), indexFormat = IndexFormat.UInt32 };
                mesh.CombineMeshes(kv.Value.ToArray(), true, true);
                mesh.RecalculateBounds();
                var saved = ArEditorKit.SaveMesh(mesh);
                var go = ArEditorKit.Place(namePrefix + "_" + kv.Key.name.Replace(ArGlbMaterialBuilder.SourcePrefix, string.Empty), to, saved, kv.Key, Vector3.zero);
                go.gameObject.isStatic = true;
            }
        }

        // ================================================================== bunkers
        public static GameObject BuildBunker(string prefabFile, string name, float deckTopY, float width, float depth)
        {
            var root = new GameObject(name);
            try
            {
                float baseH = deckTopY - 0.35f;
                var baseMesh = ArEditorKit.SaveMesh(ArProceduralPrimitiveFactory.BeveledBox("ArBunker_Base_" + name, new Vector3(width, baseH, depth), 0.3f));
                ArEditorKit.Place("Base", root.transform, baseMesh, M("concrete"), new Vector3(0f, baseH * 0.5f, 0f));
                var deck = ArEditorKit.SaveMesh(ArProceduralPrimitiveFactory.BeveledBox("ArBunker_Deck_" + name, new Vector3(width + 1.2f, 0.35f, depth + 1.2f), 0.08f));
                ArEditorKit.Place("Deck", root.transform, deck, M("concreteDark"), new Vector3(0f, deckTopY - 0.175f, 0f));
                var post = ArEditorKit.SaveMesh(ArProceduralPrimitiveFactory.Box("ArBunker_Post", new Vector3(0.1f, 1.15f, 0.1f)));
                var railX = ArEditorKit.SaveMesh(ArProceduralPrimitiveFactory.Box("ArBunker_RailX_" + name, new Vector3(width + 1.2f, 0.08f, 0.08f)));
                var railZ = ArEditorKit.SaveMesh(ArProceduralPrimitiveFactory.Box("ArBunker_RailZ_" + name, new Vector3(0.08f, 0.08f, depth + 1.2f)));
                float hw = (width + 1.2f) * 0.5f - 0.05f, hd = (depth + 1.2f) * 0.5f - 0.05f;
                for (float z = -hd; z <= hd + 0.01f; z += (hd * 2f) / 4f)
                {
                    ArEditorKit.Place("PostL", root.transform, post, M("steelDark"), new Vector3(-hw, deckTopY + 0.575f, z));
                    ArEditorKit.Place("PostR", root.transform, post, M("steelDark"), new Vector3(hw, deckTopY + 0.575f, z));
                }
                ArEditorKit.Place("RailLeft", root.transform, railZ, M("hazardYellow"), new Vector3(-hw, deckTopY + 1.12f, 0f));
                ArEditorKit.Place("RailRight", root.transform, railZ, M("hazardYellow"), new Vector3(hw, deckTopY + 1.12f, 0f));
                // low blast wall behind the seat (back side) and a service stair block
                ArEditorKit.Place("BackWall", root.transform, ArEditorKit.SaveMesh(ArProceduralPrimitiveFactory.BeveledBox("ArBunker_Back_" + name, new Vector3(width + 1.2f, 1.6f, 0.5f), 0.08f)), M("concreteDark"), new Vector3(0f, deckTopY + 0.8f, -hd));
                return ArEditorKit.SavePrefab(root, ArEditorPaths.PrefabsEnvironment + "/" + prefabFile);
            }
            finally { Object.DestroyImmediate(root); }
        }

        // ================================================================== particle FX
        internal static ParticleSystem MakePs(string name, Transform parent, Vector3 pos, Quaternion rot, string materialKey, int max, float life, float speed, float size, Gradient colour, bool circleShape, float coneAngle, float radius, bool additive)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localRotation = rot;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true; main.playOnAwake = false;
            main.startLifetime = life; main.startSpeed = speed;
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.7f, size * 1.2f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = max;
            main.gravityModifier = 0f;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            var em = ps.emission; em.enabled = true; em.rateOverTime = 0f;
            var sh = ps.shape; sh.enabled = true;
            if (circleShape) { sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = radius; sh.radiusThickness = 0f; }
            else { sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = coneAngle; sh.radius = radius; }
            var col = ps.colorOverLifetime; col.enabled = true; col.color = colour;
            var sol = ps.sizeOverLifetime; sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, additive ? AnimationCurve.Linear(0f, 1f, 1f, 0.2f) : AnimationCurve.Linear(0f, 0.4f, 1f, 1.6f));
            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = M(materialKey);
            rend.shadowCastingMode = ShadowCastingMode.Off; rend.receiveShadows = false;
            return ps;
        }

        internal static Gradient Fade(Color a, Color b, float endAlpha = 0f)
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(a, 0f), new GradientColorKey(b, 0.55f), new GradientColorKey(b, 1f) },
                new[] { new GradientAlphaKey(0.0f, 0f), new GradientAlphaKey(0.9f, 0.08f), new GradientAlphaKey(endAlpha, 1f) });
            return g;
        }

        public static GameObject BuildLaunchFx()
        {
            var root = new GameObject("LaunchFX");
            try
            {
                var down = Quaternion.Euler(90f, 0f, 0f);
                var flame = Fade(new Color(1f, 0.95f, 0.8f), new Color(1f, 0.45f, 0.1f));
                MakePs("Flame", root.transform, Vector3.zero, down, "flame", 260, 0.55f, 26f, 3.4f, flame, false, 5f, 0.9f, true);
                MakePs("BoosterFlameL", root.transform, Vector3.zero, down, "flame", 70, 0.4f, 20f, 1.5f, flame, false, 4f, 0.4f, true);
                MakePs("BoosterFlameR", root.transform, Vector3.zero, down, "flame", 70, 0.4f, 20f, 1.5f, flame, false, 4f, 0.4f, true);
                var smoke = Fade(new Color(0.95f, 0.93f, 0.9f), new Color(0.82f, 0.8f, 0.78f));
                MakePs("Smoke", root.transform, Vector3.zero, Quaternion.Euler(90f, 0f, 0f), "smoke", 170, 4.5f, 9f, 6f, smoke, true, 0f, 3f, false);
                var dust = Fade(new Color(0.85f, 0.75f, 0.6f), new Color(0.75f, 0.68f, 0.55f), 0f);
                MakePs("PadDust", root.transform, Vector3.zero, Quaternion.Euler(90f, 0f, 0f), "dust", 90, 3.2f, 7f, 4f, dust, true, 0f, 4f, false);
                return ArEditorKit.SavePrefab(root, ArEditorPaths.PrefabsRocket + "/" + LaunchFxPrefab);
            }
            finally { Object.DestroyImmediate(root); }
        }

        public static GameObject BuildLandingFx()
        {
            var root = new GameObject("LandingFX");
            try
            {
                var flame = Fade(new Color(0.9f, 0.95f, 1f), new Color(1f, 0.55f, 0.2f));
                MakePs("LandingFlame", root.transform, Vector3.zero, Quaternion.Euler(90f, 0f, 0f), "flame", 160, 0.45f, 18f, 1.5f, flame, false, 4f, 0.45f, true);
                var dust = Fade(new Color(0.9f, 0.78f, 0.62f), new Color(0.78f, 0.7f, 0.58f), 0f);
                MakePs("LandingDust", root.transform, Vector3.zero, Quaternion.Euler(90f, 0f, 0f), "dust", 100, 3.0f, 6f, 3.5f, dust, true, 0f, 3f, false);
                return ArEditorKit.SavePrefab(root, ArEditorPaths.PrefabsRocket + "/" + LandingFxPrefab);
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
