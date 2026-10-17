using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace DistanceDisplacement.Editor
{
    public static partial class DDSceneBuilder
    {
        public sealed class PathBundle
        {
            public DDPathSet set;
            public DDPath a, b, c, l2, l3Out, l3Back;
            public readonly List<PathMarkerSpawner> spawners = new List<PathMarkerSpawner>();
            public Vector3[] pond;
            public DDPath[] All => new[] { a, b, c, l2, l3Out, l3Back };
        }

        // Base shapes (x, z). Path A's sideways offsets are scaled until it is exactly 20 m; Path C gets a gentle wiggle until it is exactly 25 m.
        static readonly Vector2[] BaseA = { new Vector2(0, 0), new Vector2(-1.6f, 1.6f), new Vector2(-4.2f, 3.6f), new Vector2(-5.5f, 6.5f), new Vector2(-4.6f, 9.6f), new Vector2(-2.2f, 12.4f), new Vector2(-0.6f, 14.2f), new Vector2(0, 15) };
        static readonly Vector2[] BaseC = { new Vector2(0, 0), new Vector2(1.6f, 0.9f), new Vector2(4.2f, 2.4f), new Vector2(6.6f, 4.9f), new Vector2(7.5f, 8.2f), new Vector2(6.3f, 11.4f), new Vector2(3.6f, 13.6f), new Vector2(1.1f, 14.7f), new Vector2(0, 15) };
        public const float DeckStart = 3f, DeckEndFromEnd = 3f;

        static PathBundle BuildPaths(Transform parent)
        {
            var bundle = new PathBundle();
            bundle.set = parent.gameObject.AddComponent<DDPathSet>();

            var aPts = SolveScaled(BaseA, 20f, out float k);
            Log("Path A: sideways scale " + k.ToString("0.0000") + ", length " + DDPath.PolylineLength(aPts).ToString("0.0000") + " m");
            var cPts = SolveWiggle(BaseC, 25f, out float amp);
            Log("Path C: wiggle " + amp.ToString("0.000") + " m, length " + DDPath.PolylineLength(cPts).ToString("0.0000") + " m");
            var bPts = DDPath.SampleLines(new[] { S1, E1 });

            bundle.a = MakePath(parent, "L1_A", "Path A (Left)", "A", Red, 1.7f, "dirt", aPts, BaseA.Select(p => new Vector3(p.x * k, 0, p.y)).ToArray());
            bundle.b = MakePath(parent, "L1_B", "Path B (Middle)", "B", Blue, 1.9f, "stone", bPts, new[] { S1, E1 });
            bundle.c = MakePath(parent, "L1_C", "Path C (Right)", "C", Green, 1.7f, "wood", cPts, BaseC.Select(p => new Vector3(p.x, 0, p.y)).ToArray());
            var l2Corners = new[] { S2, S2 + new Vector3(0, 0, 4), S2 + new Vector3(12, 0, 4), S2 + new Vector3(12, 0, 0) };
            bundle.l2 = MakePath(parent, "L2_Detour", "Around the rock", "", Orange, 1.6f, "dirt", DDPath.SampleLines(l2Corners), l2Corners);
            var t3 = S3 + new Vector3(0, 0, 20);
            bundle.l3Out = MakePath(parent, "L3_Out", "Out to the flag", "", Orange, 2.2f, "dirt", DDPath.SampleLines(new[] { S3, t3 }), new[] { S3, t3 });
            bundle.l3Back = MakePath(parent, "L3_Return", "Back home", "", Orange, 2.2f, "dirt", DDPath.SampleLines(new[] { t3, S3 }), new[] { t3, S3 });
            bundle.l3Back.arcOffset = 20f;
            bundle.set.paths = bundle.All;

            bundle.pond = Enumerable.Range(0, 48).Select(i =>
            {
                float t = i * Mathf.PI * 2f / 48f;
                return new Vector3(5.0f + 3.1f * Mathf.Cos(t) + 0.4f * Mathf.Sin(3 * t), 0f, 7.6f + 4.9f * Mathf.Sin(t));
            }).ToArray();

            var dirt = DirtMaterial();
            Mat("Materials/Paths/M_StonePath", new Color(1f, 0.98f, 0.95f), 0.18f, AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Models/Path/Textures/StonePath_basecolor.png"), tiling: new Vector2(7.47f, 7.47f)).SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Models/Path/Textures/StonePath_normal.png"));
            var dirtEdge = Mat("Materials/Paths/M_PathDirtEdge", DDPalette.Hex("9DB45A"), 0.05f, DDAssetPrep.DirtTexture(), tiling: new Vector2(1f, 1f));
            BuildDirtRibbon(parent, bundle.a, dirt, dirtEdge, 0f, bundle.a.Length);
            BuildStonePath(parent, bundle.b);
            BuildDirtRibbon(parent, bundle.c, dirt, dirtEdge, 0f, DeckStart + 0.6f);
            BuildDirtRibbon(parent, bundle.c, dirt, dirtEdge, bundle.c.Length - DeckEndFromEnd - 0.6f, bundle.c.Length);
            BuildBoardwalk(parent, bundle.c);
            BuildDirtRibbon(parent, bundle.l2, dirt, dirtEdge, 0f, bundle.l2.Length);
            BuildDirtRibbon(parent, bundle.l3Out, dirt, dirtEdge, 0f, bundle.l3Out.Length);

            var glow = Mat("Materials/Paths/M_PathGlow", new Color(1f, 1f, 1f, 0.6f), unlit: true, transparent: true, doubleSided: true, queue: 3010);
            foreach (var p in bundle.All) BuildGlow(parent, p, glow);

            var spawnRoot = Child(parent, "Distance stones");
            bundle.spawners.Add(Spawn(spawnRoot, bundle.a, 1.3f));
            bundle.spawners.Add(Spawn(spawnRoot, bundle.b, 1.35f));
            bundle.spawners.Add(Spawn(spawnRoot, bundle.c, -1.3f));
            bundle.spawners.Add(Spawn(spawnRoot, bundle.l2, 1.3f));
            bundle.spawners.Add(Spawn(spawnRoot, bundle.l3Out, 1.45f));
            bundle.spawners.Add(Spawn(spawnRoot, bundle.l3Back, 1.45f));
            BuildMiniTags(parent, bundle);
            return bundle;
        }

        static DDPath MakePath(Transform parent, string id, string display, string letter, Color color, float width, string surface, List<Vector3> pts, Vector3[] cps)
        {
            var go = new GameObject("Path " + id);
            go.transform.SetParent(parent, false);
            var p = go.AddComponent<DDPath>();
            p.pathId = id; p.displayName = display; p.letter = letter; p.color = color; p.width = width; p.surface = surface;
            p.controlPoints = cps;
            p.SetPoints(pts);
            Log("DDPath " + id + ": " + p.Length.ToString("0.000") + " m, start " + p.Start + ", end " + p.End);
            return p;
        }

        static List<Vector3> SolveScaled(Vector2[] baseShape, float target, out float k)
        {
            float lo = 0.5f, hi = 2.5f; List<Vector3> pts = null;
            for (int it = 0; it < 60; it++)
            {
                k = (lo + hi) * 0.5f;
                float kk = k;
                pts = DDPath.SampleCatmullRom(baseShape.Select(p => new Vector3(p.x * kk, 0f, p.y)).ToList());
                if (DDPath.PolylineLength(pts) < target) lo = k; else hi = k;
            }
            k = (lo + hi) * 0.5f;
            float kf = k;
            return DDPath.SampleCatmullRom(baseShape.Select(p => new Vector3(p.x * kf, 0f, p.y)).ToList());
        }

        static List<Vector3> SolveWiggle(Vector2[] baseShape, float target, out float amplitude)
        {
            var dense = DDPath.SampleCatmullRom(baseShape.Select(p => new Vector3(p.x, 0f, p.y)).ToList(), 0.02f);
            var cum = new List<float> { 0f };
            for (int i = 1; i < dense.Count; i++) cum.Add(cum[i - 1] + (dense[i] - dense[i - 1]).magnitude);
            const int n = 14;
            var basePts = new Vector3[n]; var normals = new Vector3[n]; var weights = new float[n];
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)(n - 1);
                int j = Mathf.Clamp(cum.FindIndex(c => c >= u * cum[cum.Count - 1]), 0, dense.Count - 1);
                if (i == n - 1) j = dense.Count - 1;
                basePts[i] = dense[j];
                var tan = (dense[Mathf.Min(j + 1, dense.Count - 1)] - dense[Mathf.Max(j - 1, 0)]).normalized;
                normals[i] = new Vector3(-tan.z, 0f, tan.x);
                weights[i] = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * u)), 1.5f) * Mathf.Sin(2f * Mathf.PI * u * 2.5f);
            }
            float lo = 0f, hi = 3f; List<Vector3> pts = null;
            for (int it = 0; it < 60; it++)
            {
                float a = (lo + hi) * 0.5f;
                pts = DDPath.SampleCatmullRom(Enumerable.Range(0, n).Select(i => basePts[i] + normals[i] * a * weights[i]).ToList());
                if (DDPath.PolylineLength(pts) < target) lo = a; else hi = a;
            }
            amplitude = (lo + hi) * 0.5f;
            float amp = amplitude;
            var cp = Enumerable.Range(0, n).Select(i => basePts[i] + normals[i] * amp * weights[i]).ToList();
            cp[0] = new Vector3(baseShape[0].x, 0f, baseShape[0].y);
            cp[n - 1] = new Vector3(baseShape[baseShape.Length - 1].x, 0f, baseShape[baseShape.Length - 1].y);
            // Re-solve with the pinned end points so start/end are exactly S1/E1 and the length is exact.
            lo = amplitude * 0.8f; hi = amplitude * 1.25f;
            for (int it = 0; it < 60; it++)
            {
                float a = (lo + hi) * 0.5f;
                var c2 = Enumerable.Range(0, n).Select(i => i == 0 || i == n - 1 ? cp[i] : basePts[i] + normals[i] * a * weights[i]).ToList();
                pts = DDPath.SampleCatmullRom(c2);
                if (DDPath.PolylineLength(pts) < target) lo = a; else hi = a;
            }
            amplitude = (lo + hi) * 0.5f;
            return pts;
        }

        static Material DirtMaterial() => Mat("Materials/Paths/M_PathDirt", DDPalette.Dirt, 0.08f, DDAssetPrep.DirtTexture(), tiling: new Vector2(1f, 1f));

        static List<Vector3> Slice(DDPath path, float from, float to, float step = 0.25f)
        {
            var list = new List<Vector3>();
            for (float s = from; s < to; s += step) list.Add(path.PointAt(s));
            list.Add(path.PointAt(to));
            return list;
        }

        static void BuildDirtRibbon(Transform parent, DDPath path, Material dirt, Material edge, float from, float to)
        {
            var pts = Slice(path, from, to);
            string id = path.pathId + "_" + Mathf.RoundToInt(from);
            MeshObject("Dirt " + id, parent, SaveMesh(DDMeshTools.Ribbon("Dirt", pts, path.width, 0.014f, 2f), Gen("Path_Dirt_" + id)), dirt, true, false)
                .GetComponent<MeshRenderer>().receiveShadows = true;
            MeshObject("Dirt edge " + id, parent, SaveMesh(DDMeshTools.Ribbon("DirtEdge", pts, path.width + 0.7f, 0.007f, 2f), Gen("Path_DirtEdge_" + id)), edge, true, false);
        }

        static void BuildStonePath(Transform parent, DDPath path)
        {
            var root = Child(parent, "Path B - stone (StonePathSegment x3)");
            var segment = DDAssetPrep.StoneSegmentPrefab();
            float tile = DDAssetPrep.StoneTileLength;
            int count = Mathf.RoundToInt(path.Length / tile);
            for (int i = 0; i < count; i++)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(segment, root);
                inst.transform.position = path.PointAt((i + 0.5f) * tile);
                inst.transform.rotation = Quaternion.LookRotation(path.TangentAt((i + 0.5f) * tile), Vector3.up);
            }
            // Dark bed under the cobbles so no grass shows through gaps, and the white dashed centre line.
            MeshObject("Stone bed", root, SaveMesh(DDMeshTools.Ribbon("StoneBed", Slice(path, 0f, path.Length), path.width + 0.12f, 0.004f, 2f), Gen("Path_StoneBed")),
                Mat("Materials/Paths/M_StoneBed", DDPalette.Hex("6E6A66"), 0.05f), true, false);
            var dash = Mat("Materials/Paths/M_PathCentreDash", new Color(0.97f, 0.97f, 0.95f), 0.2f, emission: new Color(0.25f, 0.25f, 0.25f));
            var mb = new DDMeshBuilder();
            for (float s = 0.6f; s + 0.5f <= path.Length - 0.3f; s += 1.0f)
            {
                var c = path.PointAt(s + 0.25f);
                mb.Box(c + Vector3.up * (DDAssetPrep.StoneTopY + 0.004f), new Vector3(0.12f, 0.012f, 0.5f), Quaternion.LookRotation(path.TangentAt(s)), Color.white);
            }
            var dashMesh = SaveMesh(DDMeshTools.Make("Dashes", mb.v, mb.t, null, null, true), Gen("Path_B_Dashes"));
            MeshObject("Centre dashes", root, dashMesh, dash, true, false);
        }

        public static float DeckHeight(float s, float length)
        {
            float a = Mathf.Clamp01(Mathf.Min(s - DeckStart, length - DeckEndFromEnd - s) / 1.5f);
            return 0.05f + 0.3f * a;
        }

        static void BuildBoardwalk(Transform parent, DDPath path)
        {
            var mb = new DDMeshBuilder();
            float L = path.Length, end = L - DeckEndFromEnd;
            int n = 0;
            for (float s = DeckStart; s + 0.27f <= end + 0.01f; s += 0.3f, n++)
            {
                var c = path.PointAt(s + 0.135f); float h = DeckHeight(s + 0.135f, L);
                var rot = Quaternion.LookRotation(path.TangentAt(s + 0.135f));
                mb.Box(c + Vector3.up * (h - 0.025f), new Vector3(path.width, 0.05f, 0.27f), rot, n % 2 == 0 ? DDPalette.Plank1 : DDPalette.Plank2, true);
            }
            var rail = new List<Vector3>[2] { new List<Vector3>(), new List<Vector3>() };
            for (float s = DeckStart + 0.4f; s <= end - 0.3f; s += 1.8f)
            {
                var p = path.PointAt(s); float h = DeckHeight(s, L); var left = path.LeftAt(s);
                for (int side = 0; side < 2; side++)
                {
                    var q = p + left * (side == 0 ? 1 : -1) * (path.width * 0.5f + 0.02f);
                    mb.Box(q + Vector3.up * ((h + 0.62f - 0.45f) * 0.5f), new Vector3(0.09f, h + 0.62f + 0.45f, 0.09f), Quaternion.LookRotation(path.TangentAt(s)), DDPalette.Post, true);
                    rail[side].Add(q + Vector3.up * (h + 0.58f));
                }
            }
            for (int side = 0; side < 2; side++)
                for (int i = 1; i < rail[side].Count; i++)
                {
                    var a = rail[side][i - 1]; var b = rail[side][i];
                    mb.Box((a + b) * 0.5f, new Vector3(0.07f, 0.07f, (b - a).magnitude + 0.06f), Quaternion.LookRotation(b - a), DDPalette.Rail, true);
                }
            var mesh = SaveMesh(mb.Build("Boardwalk"), Gen("Path_C_Boardwalk"));
            var go = MeshObject("Path C - wooden boardwalk", parent, mesh, PaletteMaterial);
            Log("Boardwalk: " + n + " planks, " + DDMeshTools.TriangleCount(mesh) + " triangles");
        }

        static void BuildGlow(Transform parent, DDPath path, Material glow)
        {
            float L = path.Length;
            var pts = Slice(path, 0f, L, 0.2f);
            Func<int, float> height = i =>
            {
                float s = Mathf.Min(i * 0.2f, L);
                if (path.pathId == "L1_C" && s > DeckStart && s < L - DeckEndFromEnd) return DeckHeight(s, L) + 0.03f;
                return path.pathId == "L1_B" ? DDAssetPrep.StoneTopY + 0.03f : 0.05f;
            };
            var mesh = SaveMesh(DDMeshTools.Ribbon("Glow", pts, path.width + 0.25f, 0.05f, 1f, 0f, height), Gen("Path_Glow_" + path.pathId));
            var go = MeshObject("Glow " + path.pathId, path.transform, mesh, glow, false, false);
            var r = go.GetComponent<MeshRenderer>();
            r.receiveShadows = false;
            r.enabled = false;
            path.glow = r;
        }

        static PathMarkerSpawner Spawn(Transform parent, DDPath path, float side)
        {
            var root = Child(parent, "Stones " + path.pathId);
            var spawner = root.gameObject.AddComponent<PathMarkerSpawner>();
            spawner.path = path; spawner.spacing = 5f; spawner.sideOffset = side;
            var prefab = DDAssetPrep.MarkerPrefab();
            foreach (var slot in PathMarkerSpawner.Layout(path, 5f, side))
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root);
                float shown = slot.arc + path.arcOffset;
                inst.name = "Stone " + shown + " m";
                var pos = slot.position;
                if (path.pathId == "L1_C" && slot.arc > DeckStart && slot.arc < path.Length - DeckEndFromEnd) pos.y = DeckHeight(slot.arc, path.Length) - 0.05f;
                inst.transform.SetPositionAndRotation(pos, slot.rotation);
                var m = inst.GetComponent<DistanceMarker>();
                m.arcValue = shown;
                m.returnLeg = path.arcOffset > 0f;
                m.label.text = shown.ToString("0") + " m";
                spawner.markers.Add(m);
                inst.SetActive(false);   // stones appear when their level starts (DDGameManager), as at runtime
                EditorUtility.SetDirty(m);
            }
            Log("Stones on " + path.pathId + ": " + string.Join(", ", spawner.markers.Select(x => x.arcValue.ToString("0"))));
            return spawner;
        }

        /// <summary>Floating A/B/C tags above each path, visible only to the step-card mini cameras (like the reference's card 1).</summary>
        static void BuildMiniTags(Transform parent, PathBundle bundle)
        {
            var root = Child(parent, "Mini-view tags (TransparentFX layer)");
            var from = new Vector3(0f, 9f, -9f);
            var paths = new[] { bundle.a, bundle.b, bundle.c };
            var colors = new[] { Red, Blue, Green };
            var tagMesh = SaveMesh(DDMeshTools.RoundedRect("Tag", 1.3f, 1.1f, 0.18f), Gen("UI_Tag"));
            for (int i = 0; i < 3; i++)
            {
                var p = paths[i].PointAt(paths[i].Length * (i == 1 ? 0.45f : 0.42f)) + Vector3.up * 2.4f;
                var tag = Child(root, "Tag " + paths[i].letter);
                tag.position = p;
                tag.rotation = Quaternion.LookRotation(p - from, Vector3.up);
                var bg = MeshObject("Tag background", tag, tagMesh, Mat("Materials/UI/M_Tag" + paths[i].letter, colors[i], unlit: true, doubleSided: true), false, false);
                var txt = Text(tag, "Letter", paths[i].letter, new Vector3(0f, 0f, -0.02f), new Vector2(1.2f, 1f), 9f, Color.white);
                SetLayerRecursive(tag.gameObject, MiniOnlyLayer);
            }
        }
    }
}



