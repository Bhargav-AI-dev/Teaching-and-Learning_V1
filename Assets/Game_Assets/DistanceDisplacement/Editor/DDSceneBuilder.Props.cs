using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace DistanceDisplacement.Editor
{
    public static partial class DDSceneBuilder
    {
        static readonly List<Bounds> blocked = new List<Bounds>();
        static readonly Vector3 HomeL1 = new Vector3(0f, 0f, -13.5f);
        static readonly Vector3 NeighbourPos = new Vector3(17f, 0f, 27f);
        static readonly Vector3 FlagL1 = new Vector3(4.7f, 0f, 16.6f);
        public static readonly Vector3 GoalFlagL2 = new Vector3(-26.9f, 0f, -0.5f);
        public static readonly Vector3 TurnFlagL3 = new Vector3(40f, 0f, 20.9f);
        static readonly List<AnswerButton> signArrows = new List<AnswerButton>();

        static void BuildProps(Transform props, PathBundle paths)
        {
            blocked.Clear();
            var buildings = Child(props, "Buildings");
            var cabin = Place(DDAssetPrep.CabinPrefab(), buildings, E1, 0f, "DestinationCabin (door at E1 = 0,0,15)");
            blocked.Add(Expand(WorldBounds(cabin), 1.5f));
            foreach (var (pos, name) in new[] { (HomeL1, "HomeHouse (behind the player, Level 1)"), (S2 + new Vector3(0f, 0f, -8.5f), "HomeHouse (Level 2 start S2)"), (S3 + new Vector3(0f, 0f, -8.5f), "HomeHouse (Level 3 start S3)") })
            {
                var home = Place(DDAssetPrep.HomeHousePrefab(), buildings, pos, 0f, name);
                blocked.Add(Expand(WorldBounds(home), 2f));
            }
            var neighbour = Place(DDAssetPrep.NeighbourHousePrefab(), buildings, NeighbourPos, -58f, "NeighbourHouse (background)");
            blocked.Add(Expand(WorldBounds(neighbour), 2f));

            BuildSignpost(props);
            BuildFencesAndFlags(props);
            BuildScatter(props, paths);
        }

        static GameObject Place(GameObject prefab, Transform parent, Vector3 pos, float yaw, string name)
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            inst.name = name;
            inst.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            return inst;
        }

        static Bounds WorldBounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        static Bounds Expand(Bounds b, float m) { b.Expand(new Vector3(m * 2f, 0f, m * 2f)); return b; }

        // ------------------------------------------------------------------ signpost
        static void BuildSignpost(Transform props)
        {
            signArrows.Clear();
            var root = Child(props, "Signpost (A red left, B blue forward, C green right)");
            root.position = new Vector3(0f, 0f, SignpostZ);
            var mb = new DDMeshBuilder();
            var wood = DDPalette.Hex("7A4A28");
            mb.Box(new Vector3(0f, 0.68f, 0.04f), new Vector3(0.13f, 1.36f, 0.13f), Quaternion.identity, wood);
            mb.Box(new Vector3(0f, 1.4f, 0.04f), new Vector3(0.17f, 0.06f, 0.17f), Quaternion.identity, DDPalette.Hex("6B4423"));
            mb.Box(new Vector3(0f, 1.12f, 0.0f), new Vector3(1.05f, 0.11f, 0.06f), Quaternion.identity, DDPalette.Hex("8A5A33"));
            mb.Box(new Vector3(0f, 0.02f, 0.04f), new Vector3(0.36f, 0.04f, 0.36f), Quaternion.identity, DDPalette.Hex("6B4423"));
            MeshObject("Post", root, SaveMesh(mb.Build("SignpostPost"), Gen("Signpost_Post")), PaletteMaterial);
            var outlines = new[]
            {
                new[] { new Vector2(-0.17f, -0.11f), new Vector2(-0.17f, 0.11f), new Vector2(-0.52f, 0.11f), new Vector2(-0.52f, 0.17f), new Vector2(-0.70f, 0f), new Vector2(-0.52f, -0.17f), new Vector2(-0.52f, -0.11f) },
                new[] { new Vector2(0.12f, -0.13f), new Vector2(0.12f, 0.10f), new Vector2(0.19f, 0.10f), new Vector2(0f, 0.30f), new Vector2(-0.19f, 0.10f), new Vector2(-0.12f, 0.10f), new Vector2(-0.12f, -0.13f) },
                new[] { new Vector2(0.17f, -0.11f), new Vector2(0.52f, -0.11f), new Vector2(0.52f, -0.17f), new Vector2(0.70f, 0f), new Vector2(0.52f, 0.17f), new Vector2(0.52f, 0.11f), new Vector2(0.17f, 0.11f) },
            };
            var colors = new[] { Red, Blue, Green };
            var letters = new[] { "A", "B", "C" };
            var letterPos = new[] { new Vector2(-0.37f, 0f), new Vector2(0f, 0.0f), new Vector2(0.37f, 0f) };
            for (int i = 0; i < 3; i++)
            {
                var arrow = Child(root, "Arrow " + letters[i]);
                arrow.localPosition = new Vector3(0f, 1.12f, -0.07f);
                var mesh = SaveMesh(DDMeshTools.Extrude("Arrow" + letters[i], outlines[i], 0.05f), Gen("Signpost_Arrow" + letters[i]));
                var mat = Mat("Materials/Markers/M_Sign" + letters[i], colors[i], 0.35f, emission: colors[i] * 0.25f, doubleSided: true);
                var body = MeshObject("Board", arrow, mesh, mat, false);
                Text(arrow, "Letter", letters[i], new Vector3(letterPos[i].x, letterPos[i].y, -0.03f), new Vector2(0.3f, 0.26f), 1.45f, Color.white);
                var col = arrow.gameObject.AddComponent<BoxCollider>();
                var bb = mesh.bounds; col.center = bb.center; col.size = bb.size + new Vector3(0.02f, 0.02f, 0.06f);
                var xr = arrow.gameObject.AddComponent<XRSimpleInteractable>();
                xr.colliders.Clear(); xr.colliders.Add(col);
                var button = arrow.gameObject.AddComponent<AnswerButton>();
                button.command = "route"; button.index = i; button.keepFaceColor = true; button.face = body.GetComponent<MeshRenderer>();
                button.outline = Outline(arrow, outlines[i].Select(p => new Vector3(p.x, p.y, -0.035f)).ToArray(), 0.01f);
                button.label = arrow.Find("Letter").GetComponent<TextMeshPro>();
                signArrows.Add(button);
            }
        }

        public static LineRenderer Outline(Transform parent, Vector3[] loop, float width)
        {
            var line = new GameObject("Outline", typeof(LineRenderer)).GetComponent<LineRenderer>();
            line.transform.SetParent(parent, false);
            line.useWorldSpace = false;
            line.loop = true;
            line.positionCount = loop.Length;
            line.SetPositions(loop);
            line.widthMultiplier = width;
            line.alignment = LineAlignment.TransformZ;
            line.sharedMaterial = Mat("Materials/UI/M_Outline", Color.white, unlit: true, doubleSided: true);
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.numCornerVertices = 2;
            return line;
        }

        static void WireSignpost(DDGameManager game)
        {
            foreach (var a in signArrows) { a.game = game; EditorUtility.SetDirty(a); }
            game.signpostArrows = signArrows.ToArray();
        }

        // ------------------------------------------------------------------ fences and flags
        static void BuildFencesAndFlags(Transform props)
        {
            var mb = new DDMeshBuilder();
            void Fence(Vector3 a, Vector3 b)
            {
                var d = b - a; int posts = Mathf.Max(2, Mathf.RoundToInt(d.magnitude / 1.2f) + 1);
                var rot = Quaternion.LookRotation(d.normalized);
                for (int i = 0; i < posts; i++) mb.Box(Vector3.Lerp(a, b, i / (float)(posts - 1)) + Vector3.up * 0.5f, new Vector3(0.11f, 1.0f, 0.11f), rot, DDPalette.Fence);
                foreach (float h in new[] { 0.42f, 0.78f }) mb.Box((a + b) * 0.5f + Vector3.up * h, new Vector3(0.06f, 0.09f, d.magnitude), rot, DDPalette.Rail);
            }
            Fence(new Vector3(-10.5f, 0f, 15.4f), new Vector3(-4.6f, 0f, 15.4f));
            Fence(new Vector3(4.2f, 0f, 15.4f), new Vector3(10.5f, 0f, 15.4f));
            foreach (var s in new[] { S2, S3 })
            {
                Fence(s + new Vector3(-6f, 0f, -1.2f), s + new Vector3(-1.3f, 0f, -1.2f));
                Fence(s + new Vector3(1.3f, 0f, -1.2f), s + new Vector3(6f, 0f, -1.2f));
                mb.Box(s + new Vector3(-1.3f, 1.1f, -1.2f), new Vector3(0.16f, 2.2f, 0.16f), Quaternion.identity, DDPalette.Fence);
                mb.Box(s + new Vector3(1.3f, 1.1f, -1.2f), new Vector3(0.16f, 2.2f, 0.16f), Quaternion.identity, DDPalette.Fence);
                mb.Box(s + new Vector3(0f, 2.2f, -1.2f), new Vector3(2.9f, 0.16f, 0.16f), Quaternion.identity, DDPalette.Fence);
            }
            foreach (var p in new[] { FlagL1, GoalFlagL2, TurnFlagL3 })
                mb.Box(p + Vector3.up * (p == FlagL1 ? 3f : 1.5f), new Vector3(0.08f, p == FlagL1 ? 6f : 3f, 0.08f), Quaternion.identity, DDPalette.Pole);
            MeshObject("Fences, gates and flag poles", props, SaveMesh(mb.Build("Fences"), Gen("Props_Fences")), PaletteMaterial);

            Flag(props, "Red flag (cabin)", FlagL1 + Vector3.up * 5.95f, DDPalette.Hex("E0352B"), 1.4f, 0.9f);
            Flag(props, "Blue goal flag (Level 2 end E2)", GoalFlagL2 + Vector3.up * 2.95f, Blue, 1.1f, 0.7f);
            Flag(props, "Red turnaround flag (Level 3 T3)", TurnFlagL3 + Vector3.up * 2.95f, DDPalette.Hex("E0352B"), 1.1f, 0.7f);
            Text(Child(props, "Goal label L2", GoalFlagL2 + new Vector3(0.6f, 3.35f, 0f)), "Text", "GOAL", Vector3.zero, new Vector2(1.4f, 0.4f), 2.2f, Color.white).transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            Text(Child(props, "Turn label L3", TurnFlagL3 + new Vector3(0.6f, 3.35f, 0f)), "Text", "TURN AROUND", Vector3.zero, new Vector2(2.6f, 0.4f), 2.0f, Color.white).transform.rotation = Quaternion.identity;
        }

        static void Flag(Transform parent, string name, Vector3 topOfPole, Color color, float w, float h)
        {
            var v = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>();
            int nx = 8, ny = 4;
            for (int j = 0; j <= ny; j++) for (int i = 0; i <= nx; i++) { v.Add(new Vector3(w * i / nx, -h * j / ny, 0f)); uv.Add(new Vector2(i / (float)nx, j / (float)ny)); }
            for (int j = 0; j < ny; j++) for (int i = 0; i < nx; i++) { int a = j * (nx + 1) + i; t.AddRange(new[] { a, a + 1, a + nx + 1, a + 1, a + nx + 2, a + nx + 1 }); }
            var mesh = SaveMesh(DDMeshTools.Make("Flag", v, t, uv, null, false), Gen("Props_Flag_" + name.Length + "_" + Mathf.RoundToInt(w * 10)));
            var go = MeshObject(name, parent, mesh, Mat("Materials/Markers/M_Flag_" + ColorUtility.ToHtmlStringRGB(color), color, 0.3f, doubleSided: true, emission: color * 0.15f), false);
            go.transform.position = topOfPole + new Vector3(0.04f, 0f, 0f);
            go.AddComponent<DDFlagWave>();
        }

        // ------------------------------------------------------------------ trees, rocks, bushes
        static bool Clear(Vector3 p, PathBundle paths, float margin, bool openL1View)
        {
            foreach (var path in paths.All) { if (DistanceToPolyline(p, path) < path.width * 0.5f + margin) return false; }
            if (InsidePolygon(p, paths.pond, new Vector3(5f, 0f, 7.6f), 1.25f)) return false;
            if ((p - L2PondCenter).magnitude < 3.2f || (p - L2BoulderCenter).magnitude < 3.4f) return false;
            foreach (var b in blocked) if (b.Contains(new Vector3(p.x, b.center.y, p.z))) return false;
            if (openL1View && p.x > -9.5f && p.x < 11.5f && p.z > -4.5f && p.z < 14f) return false;
            if (p.x > -12f && p.x < 14f && p.z > -6f && p.z < 1.5f) return false;              // around the start pose
            if (p.x > -43f && p.x < -25f && p.z > -3.5f && p.z < 7f) return false;             // Level 2 area
            if (p.x > 35.5f && p.x < 44.5f && p.z > -3.5f && p.z < 24f) return false;          // Level 3 corridor
            foreach (var f in new[] { FlagL1, GoalFlagL2, TurnFlagL3 }) if ((p - f).magnitude < 2f) return false;
            return true;
        }

        static bool InsidePolygon(Vector3 p, Vector3[] poly, Vector3 center, float grow)
        {
            var q = center + (p - center) / grow;
            bool inside = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
                if ((poly[i].z > q.z) != (poly[j].z > q.z) && q.x < (poly[j].x - poly[i].x) * (q.z - poly[i].z) / (poly[j].z - poly[i].z) + poly[i].x) inside = !inside;
            return inside;
        }

        static void BuildScatter(Transform props, PathBundle paths)
        {
            var rng = new System.Random(20261009);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            var snpTrees = Enumerable.Range(1, 5).Select(i => AssetDatabase.LoadAssetAtPath<GameObject>("Assets/SimpleNaturePack/Prefabs/Tree_0" + i + ".prefab")).Where(x => x != null).ToArray();
            var snpRocks = Enumerable.Range(1, 5).Select(i => AssetDatabase.LoadAssetAtPath<GameObject>("Assets/SimpleNaturePack/Prefabs/Rock_0" + i + ".prefab")).Where(x => x != null).ToArray();
            var snpBushes = new[] { "Bush_01", "Bush_02", "Bush_03", "Grass_01", "Grass_02", "Flowers_01", "Flowers_02" }.Select(n => AssetDatabase.LoadAssetAtPath<GameObject>("Assets/SimpleNaturePack/Prefabs/" + n + ".prefab")).Where(x => x != null).ToArray();
            foreach (var t in snpTrees) Log("SimpleNaturePack " + t.name + ": " + DescribePrefab(t));

            var pines = Enumerable.Range(0, 4).Select(i => DDMeshTools.Pine("Pine" + i, 100 + i)).ToArray();
            var boulders = Enumerable.Range(0, 5).Select(i => DDMeshTools.Boulder("Boulder" + i, 200 + i, R(0.55f, 0.8f))).ToArray();
            var regions = new Dictionary<string, (DDMeshBuilder palette, DDMeshTools.Batch batch)>();
            (DDMeshBuilder palette, DDMeshTools.Batch batch) Region(Vector3 p)
            {
                string key = p.z > 60f || Mathf.Abs(p.x) > 62f || p.z < -32f ? "Far ring" : p.x < -22f ? "Level 2 area" : p.x > 24f ? "Level 3 area" : p.z > 16f ? "Behind cabin" : "Level 1 area";
                if (!regions.TryGetValue(key, out var r)) regions[key] = r = (new DDMeshBuilder(), new DDMeshTools.Batch());
                return r;
            }
            int pineCount = 0, roundCount = 0, rockCount = 0, bushCount = 0;
            for (int attempt = 0; attempt < 9000 && pineCount + roundCount < 470; attempt++)
            {
                Vector3 p;
                if (attempt % 3 == 0) p = new Vector3(R(-34f, 34f), 0f, R(18f, 48f));                 // dense forest behind the cabin
                else if (attempt % 3 == 1) p = new Vector3(R(-60f, 60f), 0f, R(-28f, 58f));
                else p = new Vector3(R(-95f, 95f), 0f, R(-58f, 105f));
                if (!Clear(p, paths, 2.4f, true)) continue;
                bool crowded = false;
                foreach (var other in placedTrees) if ((other - p).sqrMagnitude < 5.5f) { crowded = true; break; }
                if (crowded) continue;
                placedTrees.Add(p);
                var region = Region(p);
                float s = R(0.85f, 1.35f) * (p.z > 60f || Mathf.Abs(p.x) > 62f ? 1.5f : 1f);
                if (rng.NextDouble() < 0.7 || snpTrees.Length == 0)
                {
                    region.palette.AddMesh(pines[rng.Next(pines.Length)], Matrix4x4.TRS(p, Quaternion.Euler(0f, R(0f, 360f), 0f), Vector3.one * s), DDPalette.Pine1);
                    pineCount++;
                }
                else
                {
                    var prefab = snpTrees[rng.Next(snpTrees.Length)];
                    region.batch.AddObject(prefab, Matrix4x4.TRS(p, Quaternion.Euler(0f, R(0f, 360f), 0f), Vector3.one * s * 1.1f));
                    roundCount++;
                }
            }
            // Big grey boulders like the reference: between and beside the three paths, and around the other levels.
            var boulderSpots = new List<(Vector3 p, float s)>
            {
                (new Vector3(-3.4f, 0f, 1.2f), 0.75f), (new Vector3(3.2f, 0f, 0.6f), 0.7f), (new Vector3(-7.8f, 0f, 1.6f), 1.3f), (new Vector3(10.6f, 0f, 3.2f), 1.25f),
                (new Vector3(-2.4f, 0f, 6.8f), 0.85f), (new Vector3(2.6f, 0f, 12.6f), 0.7f), (new Vector3(-8.6f, 0f, 9.5f), 1.1f), (new Vector3(10.4f, 0f, 10.5f), 1.0f),
                (new Vector3(-11.5f, 0f, -2.8f), 1.5f), (new Vector3(13.2f, 0f, -1.2f), 1.6f), (new Vector3(8.6f, 0f, 16.6f), 0.8f), (new Vector3(-6.6f, 0f, 13.6f), 0.7f),
            };
            for (int i = 0; i < 26; i++) boulderSpots.Add((new Vector3(R(-60f, 60f), 0f, R(-25f, 50f)), R(0.7f, 1.6f)));
            var rockBuilder = new DDMeshBuilder();
            foreach (var (p, s) in boulderSpots)
            {
                if (!Clear(p, paths, 0.9f + s * 0.8f, false)) continue;
                rockBuilder.AddMesh(boulders[rng.Next(boulders.Length)], Matrix4x4.TRS(p + Vector3.down * 0.15f * s, Quaternion.Euler(R(-8f, 8f), R(0f, 360f), R(-8f, 8f)), new Vector3(s * R(1.0f, 1.3f), s, s * R(0.9f, 1.2f))), rng.NextDouble() < 0.5 ? DDPalette.Rock1 : DDPalette.Rock2);
                rockCount++;
            }
            // The rock that blocks the straight line in Level 2.
            rockBuilder.AddMesh(DDMeshTools.Boulder("L2Rock", 7), Matrix4x4.TRS(L2BoulderCenter + Vector3.down * 0.3f, Quaternion.Euler(0f, 20f, 0f), new Vector3(2.5f, 2.3f, 1.25f)), DDPalette.Rock2);
            MeshObject("Boulders", props, SaveMesh(rockBuilder.Build("Boulders"), Gen("Props_Boulders")), PaletteMaterial);
            var small = new DDMeshTools.Batch();
            for (int attempt = 0; attempt < 3000 && bushCount < 170; attempt++)
            {
                var p = attempt % 2 == 0 ? new Vector3(R(-14f, 16f), 0f, R(-4f, 18f)) : new Vector3(R(-50f, 52f), 0f, R(-10f, 30f));
                if (!Clear(p, paths, 0.6f, false)) continue;
                if (snpBushes.Length > 0 && rng.NextDouble() < 0.82) small.AddObject(snpBushes[rng.Next(snpBushes.Length)], Matrix4x4.TRS(p, Quaternion.Euler(0f, R(0f, 360f), 0f), Vector3.one * R(0.7f, 1.2f)));
                else if (snpRocks.Length > 0) small.AddObject(snpRocks[rng.Next(snpRocks.Length)], Matrix4x4.TRS(p, Quaternion.Euler(0f, R(0f, 360f), 0f), Vector3.one * R(0.4f, 0.8f)));
                bushCount++;
            }
            small.Build("Bushes, grass and small rocks", props, Gen("Props_Small"), false);
            var forest = Child(props, "Forest (combined per area for few draw calls)");
            foreach (var kv in regions)
            {
                var go = kv.Value.batch.Build(kv.Key + " - round trees", forest, Gen("Forest_Round_" + kv.Key.Replace(" ", "")));
                if (kv.Value.palette.Triangles > 0)
                    MeshObject(kv.Key + " - pines", forest, SaveMesh(kv.Value.palette.Build("Pines"), Gen("Forest_Pines_" + kv.Key.Replace(" ", ""))), PaletteMaterial);
            }
            placedTrees.Clear();
            Log("Scatter: " + pineCount + " pines, " + roundCount + " round trees, " + rockCount + " boulders, " + bushCount + " bushes/rocks");
        }

        static readonly List<Vector3> placedTrees = new List<Vector3>();

        static string DescribePrefab(GameObject prefab)
        {
            var b = new Bounds(); bool first = true; int tris = 0;
            foreach (var mf in prefab.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null) continue;
                tris += DDMeshTools.TriangleCount(mf.sharedMesh);
                var wb = mf.sharedMesh.bounds; if (first) { b = wb; first = false; } else b.Encapsulate(wb);
            }
            return "size " + b.size.ToString("F1") + ", " + tris + " tris";
        }
    }
}

