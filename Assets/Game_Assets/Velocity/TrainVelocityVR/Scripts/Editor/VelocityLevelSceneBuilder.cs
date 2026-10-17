using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using P = TeachingAndLearning.VelocityVR.EditorTools.VelocityProceduralEnvironmentBuilder;

namespace TeachingAndLearning.VelocityVR.EditorTools
{
    /// <summary>Builds the three level roots: measured rails, imported track visuals, zones, stations, signals and scenery layouts.</summary>
    public static class VelocityLevelSceneBuilder
    {
        public sealed class Context
        {
            public P.Palette palette;
            public GameObject trackPrefab;
            public GameObject turnoutPrefab;
            public float trackPieceLength = 123.6f;
            public float railTop = 0.3f;
            public Vector3 eye;
            public VelocityBrakingDistanceVisualizer brakingA, brakingB;
        }

        public sealed class Level2Refs { public VelocityCrossingOccupancyController crossing; public Transform barrierA, barrierB; }

        static float K => VelocityLayout.K;

        static VelocityRailPath Rail(Transform parent, string name, Vector3 origin, Vector3 dir, float min, float max, List<VelocityRailAnchor> anchors)
        {
            var go = P.Node(name, parent, Vector3.zero);
            go.transform.position = origin;
            go.transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
            var rail = go.AddComponent<VelocityRailPath>();
            rail.Configure(name, min, max, K);
            rail.SetAnchors(anchors);
            return rail;
        }

        static void TrackRun(Context c, Transform parent, string name, Vector3 origin, Vector3 dir, float fromD, float toD, float yLift)
        {
            var group = P.Node(name, parent, Vector3.zero);
            float len = toD - fromD;
            int n = Mathf.Max(1, Mathf.CeilToInt(len / c.trackPieceLength - 0.15f));
            float stretch = len / (n * c.trackPieceLength);
            for (int i = 0; i < n; i++)
            {
                float centre = fromD + (i + 0.5f) * c.trackPieceLength * stretch;
                var piece = (GameObject)PrefabUtility.InstantiatePrefab(c.trackPrefab, group.transform);
                piece.name = "TrackPiece_" + i;
                piece.transform.position = new Vector3(origin.x, 0f, origin.z) + dir * (centre * K) + Vector3.up * yLift;
                piece.transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
                piece.transform.localScale = new Vector3(K, K, K * stretch);
                GameObjectUtility.SetStaticEditorFlags(piece, StaticEditorFlags.BatchingStatic);
            }
        }

        static TextMeshPro Sign(Transform parent, string name, string text, Vector3 pos, Vector3 eye, float width, float em, Color color, Color back)
        {
            var panel = VelocityUIFactory.Panel(parent, name, pos, new Vector3(eye.x, pos.y, eye.z), new Vector2(width, em * 2.4f), back, color, 0.04f, 0.04f);
            return VelocityUIFactory.Text(panel, "Text", text, new Vector3(0f, 0f, VelocityUIFactory.FrontZ(0.04f)), new Vector2(width * 0.94f, em * 2.2f), em, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
        }

        static GameObject[] Layouts(Context c, Transform parent, int seed)
        {
            var group = P.Node("SceneryLayouts", parent, Vector3.zero);
            var result = new GameObject[3];
            for (int i = 0; i < 3; i++)
            {
                var layout = P.Node("Layout" + i, group.transform, Vector3.zero);
                var rng = new System.Random(seed * 31 + i * 7);
                int trees = 7 + i * 2;
                for (int t = 0; t < trees; t++)
                {
                    float x = -24f + (float)rng.NextDouble() * 48f;
                    if ((x > -20f && x < -12f) || Mathf.Abs(x) < 15f || (x > 12f && x < 28f)) continue;
                    float z = 13.5f + (float)rng.NextDouble() * 4f;
                    bool pine = (t + i) % 3 != 0;
                    P.Place("LayoutTree_" + t, layout.transform, pine ? P.PineMesh() : P.RoundTreeMesh(), pine ? new[] { c.palette.foliage, c.palette.trunk } : new[] { c.palette.foliageLight, c.palette.trunk },
                        new Vector3(x, 0f, z), Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f), Vector3.one * (2.5f + (float)rng.NextDouble() * 2f), true, true);
                }
                for (int r = 0; r < 4 + i; r++)
                {
                    float x = -26f + (float)rng.NextDouble() * 52f;
                    if ((x > -20f && x < -12f) || Mathf.Abs(x) < 15f || (x > 12f && x < 28f)) continue;
                    P.Place("LayoutRock_" + r, layout.transform, P.RockMesh(r % 5), c.palette.rock, new Vector3(x, -0.05f, 14f + (float)rng.NextDouble() * 4f), Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f), Vector3.one * (0.6f + (float)rng.NextDouble()), true, true);
                }
                if (i == 1) for (int l = 0; l < 3; l++) P.LampPost(layout.transform, c.palette, new Vector3(-18f + l * 9f, 0f, 12.2f), "LayoutLamp_" + l);
                if (i == 2) P.Fence(layout.transform, c.palette, new Vector3(-26f, 0f, 12f), new Vector3(2f, 0f, 12f), "LayoutFence");
                layout.SetActive(i == 0);
                result[i] = layout;
            }
            return result;
        }

        // ------------------------------------------------------------------ Level 1

        public static VelocityLevelRoot Level1(Context c, Transform parent, VelocityLevelDefinition definition)
        {
            var p = c.palette;
            var root = P.Node("Level01_CatchUp", parent, Vector3.zero);
            var rails = P.Node("Rails", root.transform, Vector3.zero).transform;
            float y = c.railTop * K;
            var far = Rail(rails, "Rail_Far", new Vector3(VelocityLayout.L1OriginX, y, VelocityLayout.L1FarZ), Vector3.right, VelocityLayout.L1Min, VelocityLayout.L1Max, null);
            var near = Rail(rails, "Rail_Near", new Vector3(VelocityLayout.L1OriginX, y, VelocityLayout.L1NearZ), Vector3.right, VelocityLayout.L1Min, VelocityLayout.L1Max, null);
            var visuals = P.Node("TrackVisuals", root.transform, Vector3.zero).transform;
            TrackRun(c, visuals, "Track_Far", far.transform.position, Vector3.right, -84f, 314f, 0f);
            TrackRun(c, visuals, "Track_Near", near.transform.position, Vector3.right, -84f, 314f, 0.004f);
            P.Box("Ballast", visuals, p.ballast, new Vector3(VelocityLayout.L1OriginX + 115f * K, 0.004f, 1.5f), new Vector3(400f * K, 0.01f, 4.6f));
            float startX = VelocityLayout.L1OriginX + (VelocityLayout.L1Start + VelocityLayout.TrainLengthMetres * 0.5f + 0.5f) * K;
            P.Place("StartLine", visuals, P.Cube, p.white, new Vector3(startX, 0.07f, 1.5f), Quaternion.identity, new Vector3(0.12f, 0.04f, 5.2f), false, false);
            Sign(visuals, "StartBanner", "START", new Vector3(startX, 2.2f, 5.2f), c.eye, 2.2f, 0.36f, VelocityAssetFactory.Hex(0x37B34A), VelocityUIFactory.Charcoal);
            foreach (var r in new[] { far, near })
            {
                P.BufferStop(visuals, p, r.EvaluatePosition(r.MinimumDistance) - Vector3.up * y, Vector3.right, r.name + "_BufferWest");
                P.BufferStop(visuals, p, r.EvaluatePosition(r.MaximumDistance) - Vector3.up * y, Vector3.left, r.name + "_BufferEast");
            }

            var zone = P.Place("CheckpointZone", root.transform, P.Cube, p.zoneCyan, new Vector3(6.25f, 0.06f, 1.5f), Quaternion.identity, new Vector3(4f, 0.05f, 5.6f), false, false);
            var line = P.Node("CheckpointLine", root.transform, new Vector3(6.25f, 0f, 1.5f));
            P.Place("Bar", line.transform, P.Cube, p.cyan, new Vector3(0f, 0.08f, 0f), Quaternion.identity, new Vector3(0.08f, 0.05f, 5.8f), false, false);
            P.Place("PostSouth", line.transform, P.Cylinder, p.cyan, new Vector3(0f, 0.9f, -3.1f), Quaternion.identity, new Vector3(0.09f, 0.9f, 0.09f), false);
            P.Place("PostNorth", line.transform, P.Cylinder, p.cyan, new Vector3(0f, 0.9f, 4.2f), Quaternion.identity, new Vector3(0.09f, 0.9f, 0.09f), false);
            Sign(line.transform, "CheckpointBanner", "FINISH", line.transform.position + new Vector3(0f, 2.1f, 4.2f), c.eye, 3.2f, 0.4f, VelocityAssetFactory.Hex(0x2CCBEA), VelocityUIFactory.Charcoal);

            var objectiveGo = P.Node("Objective", root.transform, Vector3.zero);
            var objective = objectiveGo.AddComponent<VelocityLevel1CatchUpObjective>();
            VelocityWiring.Set(objective, "referenceRail", far);
            VelocityWiring.Set(objective, "checkpointZoneVisual", zone.transform);
            VelocityWiring.Set(objective, "checkpointLine", line.transform);

            Sign(root.transform, "EastSign", "EAST  >", new Vector3(-10f, 2.4f, 5.6f), c.eye, 2.6f, 0.4f, VelocityAssetFactory.Hex(0x2E7DF0), VelocityUIFactory.Charcoal);
            var layouts = Layouts(c, root.transform, 1);
            var levelRoot = root.AddComponent<VelocityLevelRoot>();
            levelRoot.Configure(definition, new[] { far, near }, objective, layouts);
            return levelRoot;
        }

        // ------------------------------------------------------------------ Level 2

        static Transform StationGroup(Context c, Transform parent, string name, string title, Vector3 trackCentre, Vector3 along, Vector3 side, Material roof, out Transform barrier)
        {
            var p = c.palette;
            var g = P.Node(name, parent, Vector3.zero);
            g.transform.position = trackCentre;
            g.transform.rotation = Quaternion.LookRotation(along, Vector3.up);
            float sideSign = Vector3.Dot(side, g.transform.right) >= 0f ? 1f : -1f;
            float L = VelocityLayout.TrainLengthMetres * K;
            P.Place("Platform", g.transform, P.Cube, p.platform, new Vector3(sideSign * 0.62f, 0.11f, 0f), Quaternion.identity, new Vector3(0.62f, 0.22f, L + 1.2f), false);
            P.Place("Edge", g.transform, P.Cube, p.yellow, new Vector3(sideSign * 0.33f, 0.225f, 0f), Quaternion.identity, new Vector3(0.05f, 0.01f, L + 1.2f), false, false);
            P.Place("StopMark", g.transform, P.Cube, p.white, new Vector3(sideSign * 0.62f, 0.232f, 0f), Quaternion.identity, new Vector3(0.6f, 0.012f, 0.12f), false, false);
            P.Place("StopPost", g.transform, P.Cylinder, p.yellow, new Vector3(sideSign * 0.4f, 0.55f, 0f), Quaternion.identity, new Vector3(0.05f, 0.35f, 0.05f), false);
            var hut = P.StationHut(g.transform, p, Vector3.zero, 0f, roof, "StationHut");
            hut.localPosition = new Vector3(sideSign * 1.6f, 0f, 0f);
            hut.localRotation = Quaternion.Euler(0f, sideSign > 0 ? 90f : -90f, 0f);
            var pivot = P.Node("GateBarrierPivot", g.transform, new Vector3(sideSign * 0.95f, 0.5f, -0.3f));
            pivot.transform.localRotation = Quaternion.Euler(0f, sideSign > 0 ? 180f : 0f, 0f);
            var arm = P.Node("Barrier", pivot.transform, Vector3.zero);
            P.Place("Arm", arm.transform, P.Cube, p.warningRed, new Vector3(0.35f, 0f, 0f), Quaternion.identity, new Vector3(0.7f, 0.05f, 0.05f), false);
            P.Place("ArmStripe", arm.transform, P.Cube, p.white, new Vector3(0.35f, 0f, 0f), Quaternion.identity, new Vector3(0.14f, 0.055f, 0.055f), false, false);
            P.Place("GatePost", pivot.transform, P.Cube, p.charcoal, new Vector3(0f, -0.2f, 0f), Quaternion.identity, new Vector3(0.1f, 0.5f, 0.1f), false);
            barrier = arm.transform;
            Sign(g.transform, "Sign", title, trackCentre + side * 2.4f + Vector3.up * 2.2f, c.eye, 3.2f, 0.36f, VelocityAssetFactory.Hex(0xF08A1C), VelocityUIFactory.Charcoal);
            return g.transform;
        }

        public static VelocityLevelRoot Level2(Context c, Transform parent, VelocityLevelDefinition definition, out Level2Refs refs)
        {
            refs = new Level2Refs();
            var p = c.palette;
            var root = P.Node("Level02_DirectionDelivery", parent, Vector3.zero);
            var railsNode = P.Node("Rails", root.transform, Vector3.zero).transform;
            float y = c.railTop * K;
            var east = Rail(railsNode, "Rail_East", new Vector3(VelocityLayout.L2EastOriginX, y, VelocityLayout.L2EastZ), Vector3.right, VelocityLayout.L2EastMin, VelocityLayout.L2EastMax,
                new List<VelocityRailAnchor> { new VelocityRailAnchor("Crossing", VelocityRailAnchorKind.Crossing, VelocityLayout.L2CrossingDistanceA, 4f) });
            var north = Rail(railsNode, "Rail_North", new Vector3(VelocityLayout.L2NorthX, y + 0.004f, VelocityLayout.L2NorthOriginZ), Vector3.forward, VelocityLayout.L2NorthMin, VelocityLayout.L2NorthMax,
                new List<VelocityRailAnchor> { new VelocityRailAnchor("Crossing", VelocityRailAnchorKind.Crossing, VelocityLayout.L2CrossingDistanceB, 4f) });
            var visuals = P.Node("TrackVisuals", root.transform, Vector3.zero).transform;
            TrackRun(c, visuals, "Track_East", east.transform.position, Vector3.right, -12f, 212f, 0f);
            TrackRun(c, visuals, "Track_North", north.transform.position, Vector3.forward, -14f, 132f, 0.006f);
            P.Box("BallastEast", visuals, p.ballast, new Vector3(VelocityLayout.L2EastOriginX + 25f, 0.004f, VelocityLayout.L2EastZ), new Vector3(54f, 0.01f, 1.6f));
            P.Box("BallastNorth", visuals, p.ballast, new Vector3(VelocityLayout.L2NorthX, 0.005f, VelocityLayout.L2NorthOriginZ + 15f), new Vector3(1.6f, 0.01f, 34f));
            P.BufferStop(visuals, p, east.EvaluatePosition(east.MinimumDistance) - Vector3.up * y, Vector3.right, "Buffer_EastLine_West");
            P.BufferStop(visuals, p, east.EvaluatePosition(east.MaximumDistance) - Vector3.up * y, Vector3.left, "Buffer_EastLine_East");
            P.BufferStop(visuals, p, north.EvaluatePosition(north.MinimumDistance) - Vector3.up * y, Vector3.forward, "Buffer_NorthLine_South");
            P.BufferStop(visuals, p, north.EvaluatePosition(north.MaximumDistance) - Vector3.up * y, Vector3.back, "Buffer_NorthLine_North");
            if (c.turnoutPrefab != null)
            {
                var t = (GameObject)PrefabUtility.InstantiatePrefab(c.turnoutPrefab, visuals);
                t.name = "Turnout_StationSiding";
                t.transform.position = new Vector3(2f, 0.002f, VelocityLayout.L2EastZ - 2.2f);
                t.transform.rotation = Quaternion.LookRotation(Vector3.right, Vector3.up);
                t.transform.localScale = Vector3.one * K;
            }

            var crossingGo = P.Node("Crossing", root.transform, new Vector3(VelocityLayout.L2NorthX, 0f, VelocityLayout.L2EastZ));
            var pad = P.Place("CrossingPad", crossingGo.transform, P.Cube, p.zoneAmber, new Vector3(0f, 0.05f, 0f), Quaternion.identity, new Vector3(2f, 0.04f, 2f), false, false);
            var lampA = P.Signal(crossingGo.transform, p, new Vector3(-1.6f, 0f, 0.9f), 90f, "SignalForA", 1.3f);
            var lampB = P.Signal(crossingGo.transform, p, new Vector3(0.9f, 0f, -1.6f), 0f, "SignalForB", 1.3f);
            Sign(crossingGo.transform, "PlateA", "A", crossingGo.transform.position + new Vector3(-1.6f, 2.0f, 0.9f), c.eye, 0.5f, 0.3f, VelocityAssetFactory.Hex(0x2E7DF0), VelocityUIFactory.Charcoal);
            Sign(crossingGo.transform, "PlateB", "B", crossingGo.transform.position + new Vector3(0.9f, 2.0f, -1.6f), c.eye, 0.5f, 0.3f, VelocityAssetFactory.Hex(0xE8502E), VelocityUIFactory.Charcoal);
            var label = Sign(crossingGo.transform, "CrossingLabel", "CROSSING", crossingGo.transform.position + new Vector3(0f, 3.0f, 1.2f), c.eye, 4.4f, 0.34f, VelocityAssetFactory.Hex(0xF08A1C), VelocityUIFactory.Charcoal);
            var crossing = crossingGo.AddComponent<VelocityCrossingOccupancyController>();
            VelocityWiring.Set(crossing, "lampA", lampA);
            VelocityWiring.Set(crossing, "lampB", lampB);
            VelocityWiring.Set(crossing, "crossingPad", pad);
            VelocityWiring.Set(crossing, "signalLabel", label);
            refs.crossing = crossing;

            var eastStation = StationGroup(c, root.transform, "EastStation", "EAST STATION", east.EvaluatePosition(180f) - Vector3.up * y, Vector3.right, Vector3.back, p.roofRed, out refs.barrierA);
            var northStation = StationGroup(c, root.transform, "NorthStation", "NORTH STATION", north.EvaluatePosition(100f) - Vector3.up * y, Vector3.forward, Vector3.left, p.roofBlue, out refs.barrierB);

            var objectiveGo = P.Node("Objective", root.transform, Vector3.zero);
            var objective = objectiveGo.AddComponent<VelocityLevel2DirectionDeliveryObjective>();
            VelocityWiring.Set(objective, "crossing", crossing);
            VelocityWiring.Set(objective, "railA", east);
            VelocityWiring.Set(objective, "railB", north);
            VelocityWiring.Set(objective, "platformA", eastStation);
            VelocityWiring.Set(objective, "platformB", northStation);

            Sign(root.transform, "NorthArrowSign", "NORTH  ^", new Vector3(VelocityLayout.L2NorthX - 2.6f, 2.4f, 19f), c.eye, 2.6f, 0.4f, VelocityAssetFactory.Hex(0xE8502E), VelocityUIFactory.Charcoal);
            var layouts = Layouts(c, root.transform, 2);
            var levelRoot = root.AddComponent<VelocityLevelRoot>();
            levelRoot.Configure(definition, new[] { east, north }, objective, layouts);
            return levelRoot;
        }

        // ------------------------------------------------------------------ Level 3

        public static VelocityLevelRoot Level3(Context c, Transform parent, VelocityLevelDefinition definition)
        {
            var p = c.palette;
            float H = VelocityLayout.L3Height;
            var root = P.Node("Level03_HeadOnRescue", parent, Vector3.zero);
            var railsNode = P.Node("Rails", root.transform, Vector3.zero).transform;
            float y = H + c.railTop * K;
            float z = VelocityLayout.L3Z;
            var shared = Rail(railsNode, "Rail_Shared", new Vector3(VelocityLayout.L3OriginX, y, z), Vector3.right, VelocityLayout.L3Min, VelocityLayout.L3Max,
                new List<VelocityRailAnchor> { new VelocityRailAnchor("DangerZone", VelocityRailAnchorKind.DangerZone, 100f, 10f) });

            var world = P.Node("BridgeWorld", root.transform, new Vector3(VelocityLayout.L3BridgeX, 0f, 0f)).transform;
            foreach (int side in new[] { -1, 1 })
            {
                float x0 = side * 7.6f, x1 = side * 28.5f;
                float cx = (x0 + x1) * 0.5f, w = Mathf.Abs(x1 - x0);
                P.Box("Embankment_" + (side < 0 ? "W" : "E"), world, p.dirt, new Vector3(cx, H * 0.5f - 0.02f, z), new Vector3(w, H, 3.4f));
                P.Box("EmbankmentTop_" + (side < 0 ? "W" : "E"), world, p.grassDark, new Vector3(cx, H - 0.01f, z), new Vector3(w, 0.03f, 3.5f));
                P.Box("Ballast_" + (side < 0 ? "W" : "E"), world, p.ballast, new Vector3(cx, H + 0.005f, z), new Vector3(w, 0.01f, 1.4f));
                P.Box("Abutment_" + (side < 0 ? "W" : "E"), world, p.stone, new Vector3(side * 7.75f, H * 0.5f, z), new Vector3(0.7f, H + 0.1f, 3.6f));
            }
            P.Box("BridgeDeck", world, p.metal, new Vector3(0f, H - 0.12f, z), new Vector3(15.8f, 0.26f, 1.9f));
            foreach (int s in new[] { -1, 1 })
            {
                float gz = z + s * 0.85f;
                P.Box("GirderTop_" + s, world, p.charcoal, new Vector3(0f, H + 0.95f, gz), new Vector3(15.2f, 0.1f, 0.1f));
                P.Box("GirderBottom_" + s, world, p.charcoal, new Vector3(0f, H + 0.02f, gz), new Vector3(15.6f, 0.12f, 0.12f));
                for (int i = 0; i < 8; i++)
                {
                    float x = -7f + i * 2f;
                    P.Box("Post_" + s + "_" + i, world, p.charcoal, new Vector3(x, H + 0.48f, gz), new Vector3(0.08f, 0.95f, 0.08f));
                    P.Box("Brace_" + s + "_" + i, world, p.charcoal, new Vector3(x + 1f, H + 0.48f, gz), new Vector3(0.06f, 1.35f, 0.06f), Quaternion.Euler(0f, 0f, (i % 2 == 0 ? 1 : -1) * 45f));
                }
            }
            foreach (int s in new[] { -1, 1 })
                P.Box("Pier_" + s, world, p.stoneDark, new Vector3(s * 2.8f, H * 0.5f - 0.1f, z), new Vector3(0.9f, H, 1.8f));
            P.Place("River", world, P.Cube, p.water, new Vector3(0f, 0.04f, 49f), Quaternion.identity, new Vector3(11f, 0.03f, 120f), true, false);
            P.Place("RiverBed", world, P.Cube, p.riverBed, new Vector3(0f, 0.015f, 49f), Quaternion.identity, new Vector3(12.4f, 0.02f, 120.5f), true, false);
            var rng = new System.Random(9);
            for (int i = 0; i < 18; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                P.Place("BankRock_" + i, world, P.RockMesh(i % 5), p.rock, new Vector3(side * (5.6f + (float)rng.NextDouble() * 1.2f), -0.05f, -9f + i * 6f + (float)rng.NextDouble() * 3f),
                    Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f), Vector3.one * (0.8f + (float)rng.NextDouble() * 1.2f), true, true);
            }

            var visuals = P.Node("TrackVisuals", root.transform, Vector3.zero).transform;
            TrackRun(c, visuals, "Track_Shared", shared.transform.position, Vector3.right, -12f, 212f, H);
            P.BufferStop(visuals, p, shared.EvaluatePosition(shared.MinimumDistance) - Vector3.up * (c.railTop * K), Vector3.right, "Buffer_West");
            P.BufferStop(visuals, p, shared.EvaluatePosition(shared.MaximumDistance) - Vector3.up * (c.railTop * K), Vector3.left, "Buffer_East");

            var dangerGo = P.Node("DangerZone", root.transform, Vector3.zero);
            var zoneVisual = P.Place("ZoneVisual", dangerGo.transform, P.Cube, p.zoneRed, shared.EvaluatePosition(100f), Quaternion.LookRotation(Vector3.right), new Vector3(1.1f, 0.06f, 5f), false, false);
            Sign(dangerGo.transform, "DangerSign", "DANGER ZONE", new Vector3(VelocityLayout.L3BridgeX, H + 3.6f, z + 0.6f), c.eye, 3.6f, 0.36f, VelocityAssetFactory.Hex(0xE0261B), VelocityUIFactory.Charcoal);
            var gap = Sign(dangerGo.transform, "GapLabel", "GAP", new Vector3(VelocityLayout.L3BridgeX, H + 2.4f, z + 0.6f), c.eye, 3.0f, 0.36f, VelocityAssetFactory.Hex(0xFFC81E), VelocityUIFactory.Charcoal);
            var danger = dangerGo.AddComponent<VelocityDangerZoneController>();
            VelocityWiring.Set(danger, "zoneRenderer", zoneVisual);
            VelocityWiring.Set(danger, "zoneVisual", zoneVisual.transform);
            VelocityWiring.Set(danger, "rail", shared);
            VelocityWiring.Set(danger, "liveLabel", gap);

            Transform HomeGroup(string name, string title, float d, Material roof)
            {
                var g = P.Node(name, root.transform, Vector3.zero);
                g.transform.position = shared.EvaluatePosition(d) - Vector3.up * (c.railTop * K);
                float L = VelocityLayout.TrainLengthMetres * K;
                P.Place("Platform", g.transform, P.Cube, p.platform, new Vector3(0f, 0.11f, -0.95f), Quaternion.identity, new Vector3(L + 1.2f, 0.22f, 0.62f), false);
                P.Place("Edge", g.transform, P.Cube, p.yellow, new Vector3(0f, 0.225f, -0.66f), Quaternion.identity, new Vector3(L + 1.2f, 0.01f, 0.05f), false, false);
                P.Place("StopMark", g.transform, P.Cube, p.white, new Vector3(0f, 0.232f, -0.95f), Quaternion.identity, new Vector3(0.12f, 0.012f, 0.6f), false, false);
                P.Place("StopPost", g.transform, P.Cylinder, p.yellow, new Vector3(0f, 0.55f, -0.72f), Quaternion.identity, new Vector3(0.05f, 0.35f, 0.05f), false);
                var hut = P.StationHut(g.transform, p, Vector3.zero, 0f, roof, "StationHut");
                hut.localPosition = new Vector3(0f, 0f, -1.75f);
                Sign(g.transform, "Sign", title, g.transform.position + new Vector3(0f, 2.3f, -2.6f), c.eye, 4.2f, 0.32f, VelocityAssetFactory.Hex(0x37B34A), VelocityUIFactory.Charcoal);
                return g.transform;
            }
            var homeA = HomeGroup("WestStation_HomeA", "WEST STATION - TRAIN A HOME", 30f, p.roofBlue);
            var homeB = HomeGroup("EastStation_HomeB", "EAST STATION - TRAIN B HOME", 170f, p.roofRed);

            var objectiveGo = P.Node("Objective", root.transform, Vector3.zero);
            var objective = objectiveGo.AddComponent<VelocityLevel3HeadOnRescueObjective>();
            VelocityWiring.Set(objective, "dangerZone", danger);
            VelocityWiring.Set(objective, "rail", shared);
            VelocityWiring.Set(objective, "homePlatformA", homeA);
            VelocityWiring.Set(objective, "homePlatformB", homeB);
            VelocityWiring.Set(objective, "brakingA", c.brakingA);
            VelocityWiring.Set(objective, "brakingB", c.brakingB);

            var layouts = Layouts(c, root.transform, 3);
            var levelRoot = root.AddComponent<VelocityLevelRoot>();
            levelRoot.Configure(definition, new[] { shared }, objective, layouts);
            return levelRoot;
        }
    }
}