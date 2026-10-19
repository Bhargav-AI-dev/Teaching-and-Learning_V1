using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TeachingAndLearning.EquationsOfMotion.EditorTools
{
    /// <summary>
    /// One connected platform high above a canyon (the reference look): supplied sci-fi floor tiles on a steel slab, yellow
    /// railings, truss legs, supplied crates / lab pod / lab furniture, and generated background silhouettes (mesas, pines,
    /// rig towers). Nothing intersects the calibrated station areas (|x| &lt; 3, z -1..30 along the centre line).
    /// </summary>
    public static class EomEnvironmentBuilder
    {
        public const float DeckMinZ = -5f, DeckMaxZ = 40f, DeckHalfWidth = 5.6f, ValleyY = -26f;

        static Material M(string k) { return EomEditorKit.M(k); }

        public static GameObject Inst(string prefabPath, Transform parent, Vector3 pos, float yaw = 0f, Vector3? scale = null)
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (p == null) throw new System.InvalidOperationException("missing prefab " + prefabPath + " (run 1 Import Allowed Models first)");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(p);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            if (scale.HasValue) go.transform.localScale = scale.Value;
            return go;
        }

        static string Env(string n) { return EomPrefabBuilder.PrefabsEnv + "/" + n + ".prefab"; }

        public static void Build(Transform environment)
        {
            var supplied = EomEditorKit.Node("SuppliedLaboratory", environment, Vector3.zero).transform;
            var derived = EomEditorKit.Node("DerivedInterior", environment, Vector3.zero).transform;
            var props = EomEditorKit.Node("AllowedProps", environment, Vector3.zero).transform;
            var backdrop = EomEditorKit.Node("GeneratedBackdrop", environment, Vector3.zero).transform;
            Deck(derived);
            Railings(derived);
            Truss(derived);
            Props(supplied, props);
            Backdrop(backdrop);
        }

        static void Deck(Transform t)
        {
            var tiles = EomEditorKit.Node("DeckTiles", t, Vector3.zero).transform;
            float len = 11.25f;
            for (int i = 0; i < 4; i++)
                Inst(Env("Eom_DeckTiles"), tiles, new Vector3(0f, 0.004f, DeckMinZ + len * (i + 0.5f)));
            float total = DeckMaxZ - DeckMinZ;
            var slab = EomEditorKit.Box("DeckSlab", t, new Vector3(DeckHalfWidth * 2f + 0.4f, 0.5f, total + 0.4f), M("steelDark"), new Vector3(0f, -0.25f, (DeckMinZ + DeckMaxZ) / 2f));
            var col = slab.gameObject.AddComponent<BoxCollider>();
            col.size = new Vector3(DeckHalfWidth * 2f + 0.4f, 0.5f, total + 0.4f);
            // yellow edge trims and walkway bands (as in the reference deck)
            foreach (float x in new[] { -DeckHalfWidth + 0.12f, DeckHalfWidth - 0.12f })
                EomEditorKit.Box("SideTrim", t, new Vector3(0.24f, 0.04f, total), M("deckTrim"), new Vector3(x, 0.02f, (DeckMinZ + DeckMaxZ) / 2f));
            foreach (float z in new[] { DeckMinZ + 0.12f, 8.4f, 17.2f, DeckMaxZ - 0.12f })
                EomEditorKit.Box("CrossTrim", t, new Vector3(DeckHalfWidth * 2f, 0.04f, 0.24f), M("deckTrim"), new Vector3(0f, 0.02f, z));
            foreach (float x in new[] { -1.6f, 1.6f })
                EomEditorKit.Box("WalkwayBand", t, new Vector3(0.1f, 0.012f, 30f), M("deckTrim"), new Vector3(x, 0.008f, 22.5f));
        }

        static void Railings(Transform t)
        {
            var r = EomEditorKit.Node("Railings", t, Vector3.zero).transform;
            float total = DeckMaxZ - DeckMinZ;
            foreach (float x in new[] { -DeckHalfWidth - 0.05f, DeckHalfWidth + 0.05f })
            {
                for (float z = DeckMinZ; z <= DeckMaxZ + 0.01f; z += 2.25f)
                    EomEditorKit.Box("Post", r, new Vector3(0.09f, 1.12f, 0.09f), M("rail"), new Vector3(x, 0.56f, z));
                EomEditorKit.Box("TopRail", r, new Vector3(0.08f, 0.08f, total), M("rail"), new Vector3(x, 1.1f, (DeckMinZ + DeckMaxZ) / 2f));
                EomEditorKit.Box("MidRail", r, new Vector3(0.06f, 0.06f, total), M("rail"), new Vector3(x, 0.6f, (DeckMinZ + DeckMaxZ) / 2f));
                EomEditorKit.Box("KickPlate", r, new Vector3(0.05f, 0.14f, total), M("railDark"), new Vector3(x, 0.07f, (DeckMinZ + DeckMaxZ) / 2f));
            }
            for (float x = -DeckHalfWidth; x <= DeckHalfWidth + 0.01f; x += 2.24f)
                EomEditorKit.Box("BackPost", r, new Vector3(0.09f, 1.12f, 0.09f), M("rail"), new Vector3(x, 0.56f, DeckMinZ - 0.05f));
            EomEditorKit.Box("BackTopRail", r, new Vector3(DeckHalfWidth * 2f, 0.08f, 0.08f), M("rail"), new Vector3(0f, 1.1f, DeckMinZ - 0.05f));
            EomEditorKit.Box("BackMidRail", r, new Vector3(DeckHalfWidth * 2f, 0.06f, 0.06f), M("rail"), new Vector3(0f, 0.6f, DeckMinZ - 0.05f));
        }

        static void Truss(Transform t)
        {
            var tr = EomEditorKit.Node("SupportTruss", t, Vector3.zero).transform;
            float h = -ValleyY;
            foreach (float x in new[] { -5f, 5f })
                for (float z = DeckMinZ + 1f; z <= DeckMaxZ; z += 9f)
                {
                    EomEditorKit.Box("Leg", tr, new Vector3(0.6f, h, 0.6f), M("towerRust"), new Vector3(x, -h / 2f - 0.5f, z));
                    EomEditorKit.Box("Brace", tr, new Vector3(0.25f, 0.25f, 12.5f), M("steelDark"), new Vector3(x, -6f, z + 4.5f), Quaternion.Euler(40f, 0f, 0f));
                }
            for (float y = -4f; y > ValleyY; y -= 7f)
                EomEditorKit.Box("CrossBeam", tr, new Vector3(10.6f, 0.3f, 0.3f), M("steelDark"), new Vector3(0f, y, DeckMinZ + 1f));
        }

        static void Props(Transform supplied, Transform props)
        {
            Inst(EomPrefabBuilder.RoomPrefab, supplied, new Vector3(-4.1f, 0f, 4.6f), 90f, Vector3.one * 1.15f).name = "LabPod_SuppliedRoom";
            Inst(Env("Eom_Crates"), props, new Vector3(4.2f, 0f, 6.6f), 0f, Vector3.one * 0.55f);
            Inst(Env("Eom_Crates"), props, new Vector3(-4.3f, 0f, 21.5f), 30f, Vector3.one * 0.5f);
            Inst(Env("Eom_Crates"), props, new Vector3(4.4f, 0f, 31f), -15f, Vector3.one * 0.6f);
            var desk = Inst(Env("Eom_LabDesk"), props, new Vector3(4.3f, 0f, 1.2f), -90f, new Vector3(1f, 1.15f, 1f));
            desk.name = "SideLabDesk";
            Inst(Env("Eom_LabComputer"), props, new Vector3(4.35f, 0.79f, 1.4f), -90f, Vector3.one * 0.55f);
            Inst(Env("Eom_LabGlassware"), props, new Vector3(4.2f, 0.79f, 0.6f), -90f, Vector3.one * 0.9f);
            Inst(Env("Eom_LabStool"), props, new Vector3(3.5f, 0f, 1.6f));
            Inst(Env("Eom_LabFridge"), props, new Vector3(-4.6f, 0f, 10.2f), 90f, Vector3.one * 1.6f);
            Inst(Env("Eom_LabBin"), props, new Vector3(-3.2f, 0f, 12.6f));
            Inst(Env("Eom_LabStool"), props, new Vector3(3.8f, 0f, 20.2f));
        }

        static Mesh Combined(string name, List<CombineInstance> parts)
        {
            var m = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            m.CombineMeshes(parts.ToArray(), true, true);
            m.RecalculateBounds();
            return EomEditorKit.SaveMesh(m);
        }

        static void Backdrop(Transform t)
        {
            var rng = new System.Random(20261019);
            System.Func<float, float, float> Rand = (a, b) => a + (float)rng.NextDouble() * (b - a);
            var valley = EomEditorKit.Box("Valley", t, new Vector3(1600f, 1f, 1600f), M("valley"), new Vector3(0f, ValleyY - 0.5f, 0f));
            valley.shadowCastingMode = ShadowCastingMode.Off;

            // mesas: near ring + far wall, grouped by colour into combined meshes
            var groups = new[] { new List<CombineInstance>(), new List<CombineInstance>(), new List<CombineInstance>() };
            var temp = new List<Mesh>();
            for (int k = 0; k < 46; k++)
            {
                bool far = k >= 26;
                float ang = Rand(0f, Mathf.PI * 2f);
                float rad = far ? Rand(300f, 420f) : Rand(85f, 230f);
                var pos = new Vector3(Mathf.Cos(ang) * rad, ValleyY, Mathf.Sin(ang) * rad + 18f);
                float hgt = far ? Rand(90f, 150f) : Rand(45f, 105f);
                var mesh = EomMeshFactory.Mesa("tmpMesa" + k, 1000 + k, far ? Rand(40f, 70f) : Rand(16f, 34f), hgt, far ? 3 : 2 + rng.Next(3));
                temp.Add(mesh);
                groups[k % 3].Add(new CombineInstance { mesh = mesh, transform = Matrix4x4.TRS(pos, Quaternion.Euler(0f, Rand(0f, 360f), 0f), Vector3.one) });
            }
            string[] mats = { "mesaA", "mesaB", "mesaC" };
            for (int g = 0; g < 3; g++)
            {
                var r = EomEditorKit.Place("Mesas_" + g, t, Combined("EomMesas_" + g, groups[g]), M(mats[g]), Vector3.zero);
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
            foreach (var m in temp) Object.DestroyImmediate(m);

            // pines on the valley floor (cone + trunk), combined in chunks
            var cone = EomMeshFactory.Cone("tmpCone", 1f, 1f, 7);
            var trunk = EomMeshFactory.Cylinder("tmpTrunk", 0.12f, 0.6f, 5);
            var pines = new List<CombineInstance>();
            var trunks = new List<CombineInstance>();
            int chunk = 0;
            for (int i = 0; i < 900; i++)
            {
                float ang = Rand(0f, Mathf.PI * 2f);
                float rad = Rand(28f, 260f);
                var pos = new Vector3(Mathf.Cos(ang) * rad, ValleyY, Mathf.Sin(ang) * rad + 18f);
                float s = Rand(3.5f, 8f);
                pines.Add(new CombineInstance { mesh = cone, transform = Matrix4x4.TRS(pos + Vector3.up * s * 0.35f, Quaternion.identity, new Vector3(s * 0.38f, s * 1.1f, s * 0.38f)) });
                trunks.Add(new CombineInstance { mesh = trunk, transform = Matrix4x4.TRS(pos + Vector3.up * s * 0.2f, Quaternion.identity, new Vector3(s, s * 0.7f, s)) });
                if (pines.Count == 300 || i == 899)
                {
                    EomEditorKit.Place("Pines_" + chunk, t, Combined("EomPines_" + chunk, pines), M("pine"), Vector3.zero).shadowCastingMode = ShadowCastingMode.Off;
                    EomEditorKit.Place("Trunks_" + chunk, t, Combined("EomTrunks_" + chunk, trunks), M("trunk"), Vector3.zero).shadowCastingMode = ShadowCastingMode.Off;
                    pines.Clear(); trunks.Clear(); chunk++;
                }
            }
            Object.DestroyImmediate(cone); Object.DestroyImmediate(trunk);

            // rig towers (industrial silhouettes from the reference)
            int ti = 0;
            foreach (var p in new[] { new Vector3(-34f, ValleyY, 44f), new Vector3(46f, ValleyY, 70f), new Vector3(-60f, ValleyY, -12f), new Vector3(30f, ValleyY, -30f) })
            {
                var tw = EomEditorKit.Node("RigTower_" + ti++, t, p).transform;
                float h = Rand(60f, 82f);
                for (int lx = -1; lx <= 1; lx += 2)
                    for (int lz = -1; lz <= 1; lz += 2)
                        EomEditorKit.Box("Leg", tw, new Vector3(0.8f, h, 0.8f), M("towerRust"), new Vector3(lx * 4f, h / 2f, lz * 4f));
                for (float y = 10f; y < h; y += 12f)
                {
                    EomEditorKit.Box("Deck", tw, new Vector3(10f, 0.6f, 10f), M("towerRust"), new Vector3(0f, y, 0f));
                    EomEditorKit.Box("Rail", tw, new Vector3(10.2f, 1f, 0.2f), M("towerYellow"), new Vector3(0f, y + 0.8f, -5f));
                }
                EomEditorKit.Box("Cabin", tw, new Vector3(7f, 6f, 7f), M("towerYellow"), new Vector3(0f, h + 3f, 0f));
                EomEditorKit.Box("Roof", tw, new Vector3(8f, 0.8f, 8f), M("towerRust"), new Vector3(0f, h + 6.4f, 0f));
            }
        }

        public static void Lighting(Light sun)
        {
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.95f, 0.86f);
            sun.intensity = 1.35f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.7f;
            sun.transform.rotation = Quaternion.Euler(42f, -28f, 0f);
            RenderSettings.skybox = EomEditorKit.Skybox();
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.68f, 0.76f, 0.92f);
            RenderSettings.ambientEquatorColor = new Color(0.62f, 0.56f, 0.52f);
            RenderSettings.ambientGroundColor = new Color(0.38f, 0.32f, 0.28f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.72f, 0.8f, 0.92f);
            RenderSettings.fogStartDistance = 140f;
            RenderSettings.fogEndDistance = 700f;
        }
    }
}