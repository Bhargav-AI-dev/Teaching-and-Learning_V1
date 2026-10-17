using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace DistanceDisplacement.Editor
{
    public static partial class DDAssetPrep
    {
        // ---- neighbour house: extract ONLY USAHouseSF.fbx + USAHouseSF.fbm/* from the zip into the new folder
        static void BuildNeighbourHouse()
        {
            string folder = Root + "/Models/USAHouse";
            Directory.CreateDirectory(folder);
            string zip = Src + "/lowpoly-suburban-house/source/USAHouse.zip";
            using (var stream = File.OpenRead(zip))
            using (var archive = new ZipArchive(stream, ZipArchiveMode.Read))
                foreach (var entry in archive.Entries)
                {
                    string name = entry.FullName.Replace('\\', '/');
                    bool wanted = name == "USAHouseSF.fbx" || (name.StartsWith("USAHouseSF.fbm/") && entry.Length > 0);
                    if (!wanted) continue;
                    string dst = folder + "/" + name;
                    Directory.CreateDirectory(Path.GetDirectoryName(dst));
                    if (File.Exists(dst) && new FileInfo(dst).Length == entry.Length) continue;
                    using (var input = entry.Open()) using (var output = File.Create(dst)) input.CopyTo(output);
                }
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach (var file in Directory.GetFiles(folder + "/USAHouseSF.fbm")) if (!file.EndsWith(".meta")) ConfigureTexture(file.Replace('\\', '/'), false, 1024);
            string fbx = folder + "/USAHouseSF.fbx";
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            if (model == null) throw new FileNotFoundException("USAHouseSF.fbx did not import", fbx);
            var inst = UnityEngine.Object.Instantiate(model);
            var batch = new Dictionary<Material, List<CombineInstance>>();
            var remap = new Dictionary<Material, Material>();
            var fbmTextures = Directory.GetFiles(folder + "/USAHouseSF.fbm").Where(f => !f.EndsWith(".meta")).Select(f => AssetDatabase.LoadAssetAtPath<Texture2D>(f.Replace('\\', '/'))).Where(t => t != null).ToList();
            foreach (var mr in inst.GetComponentsInChildren<MeshRenderer>())
            {
                var mf = mr.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue;
                for (int i = 0; i < mf.sharedMesh.subMeshCount; i++)
                {
                    var src = mr.sharedMaterials[Mathf.Min(i, mr.sharedMaterials.Length - 1)];
                    if (src == null) continue;
                    if (!remap.TryGetValue(src, out var m))
                    {
                        Texture t = src.HasProperty("_BaseMap") ? src.GetTexture("_BaseMap") : null;
                        if (t == null && src.HasProperty("_MainTex")) t = src.GetTexture("_MainTex");
                        if (t == null) t = fbmTextures.FirstOrDefault(x => src.name.ToLowerInvariant().Contains(x.name.ToLowerInvariant()) || x.name.ToLowerInvariant().Contains(src.name.ToLowerInvariant()));
                        var c = src.HasProperty("_BaseColor") ? src.GetColor("_BaseColor") : src.HasProperty("_Color") ? src.GetColor("_Color") : Color.white;
                        m = DDSceneBuilder.Mat("Materials/Buildings/M_USAHouse_" + Safe(src.name), c, 0.12f, t, doubleSided: true);
                        remap[src] = m;
                        Note("USAHouse material " + src.name + " -> " + m.name + (t != null ? " (" + t.name + ")" : " (colour only)"));
                    }
                    if (!batch.TryGetValue(m, out var list)) batch[m] = list = new List<CombineInstance>();
                    list.Add(new CombineInstance { mesh = mf.sharedMesh, subMeshIndex = i, transform = mf.transform.localToWorldMatrix });
                }
            }
            var parts = batch.Select(kv => { var mm = new Mesh { indexFormat = IndexFormat.UInt32 }; mm.CombineMeshes(kv.Value.ToArray(), true, true); return mm; }).ToList();
            var full = new Mesh { name = "USAHouse", indexFormat = IndexFormat.UInt32 };
            full.CombineMeshes(parts.Select(p => new CombineInstance { mesh = p, transform = Matrix4x4.identity }).ToArray(), false, false);
            UnityEngine.Object.DestroyImmediate(inst);
            var bb = full.bounds;
            float scale = 8.5f / Mathf.Max(bb.size.x, bb.size.z);
            var verts = full.vertices;
            for (int i = 0; i < verts.Length; i++) verts[i] = new Vector3((verts[i].x - bb.center.x) * scale, (verts[i].y - bb.min.y) * scale, (verts[i].z - bb.center.z) * scale);
            full.vertices = verts; full.RecalculateBounds();
            Note("Neighbour house (USAHouseSF.fbx): " + DDMeshTools.TriangleCount(full) + " tris, " + batch.Count + " materials, size " + full.bounds.size.ToString("F1"));
            LodPrefab("NeighbourHouse", Root + "/Models/USAHouse", Root + "/Prefabs/Buildings/NeighbourHouse.prefab", full, 1f, batch.Keys.ToArray(), new[] { 0.15f, 0.05f, 0.008f });
            RenderSides(NeighbourHousePrefab(), "neighbour_sides", 14f);
        }

        static string Safe(string s) { foreach (char c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_'); return s.Replace(' ', '_'); }

        // ---- distance stone prefab: waist-high rounded stone with a number plate
        static void BuildMarkerPrefab()
        {
            var root = new GameObject("DistanceStone");
            var marker = root.AddComponent<DistanceMarker>();
            var body = new GameObject("Body").transform; body.SetParent(root.transform, false);
            var stoneMesh = DDSceneBuilder.SaveMesh(DDMeshTools.Boulder("MarkerStone", 11, 1f), DDSceneBuilder.Gen("Marker_Stone"));
            var stone = DDSceneBuilder.MeshObject("Stone", body, stoneMesh, DDSceneBuilder.Mat("Materials/Markers/M_MarkerStone", new Color(0.62f, 0.64f, 0.66f), 0.1f), false);
            stone.transform.localScale = new Vector3(0.36f, 0.5f, 0.3f);
            stone.transform.localPosition = new Vector3(0f, 0.45f, 0f);
            var mb = new DDMeshBuilder(); mb.Box(Vector3.zero, Vector3.one, Quaternion.identity, Color.white, true);
            var post = DDSceneBuilder.MeshObject("Footing", body, DDSceneBuilder.SaveMesh(DDMeshTools.Make("Box", mb.v, mb.t, null, null, true), DDSceneBuilder.Gen("Marker_Footing")), DDSceneBuilder.Mat("Materials/Markers/M_MarkerFooting", new Color(0.42f, 0.3f, 0.2f), 0.1f), false);
            post.transform.localPosition = new Vector3(0f, -0.45f, 0f); post.transform.localScale = new Vector3(0.14f, 1.0f, 0.14f);
            var plate = DDSceneBuilder.MeshObject("Number plate", body, DDSceneBuilder.SaveMesh(DDMeshTools.RoundedRect("Plate", 0.4f, 0.22f, 0.04f), DDSceneBuilder.Gen("Marker_Plate")),
                DDSceneBuilder.Mat("Materials/Markers/M_MarkerPlate", new Color(0.16f, 0.13f, 0.1f), 0.3f, emission: Color.black, doubleSided: true), false, false);
            plate.transform.localPosition = new Vector3(0f, 0.62f, -0.3f);
            plate.transform.localRotation = Quaternion.Euler(-12f, 0f, 0f);
            var labelGo = new GameObject("Label", typeof(TextMeshPro));
            labelGo.transform.SetParent(plate.transform, false);
            labelGo.transform.localPosition = new Vector3(0f, 0f, -0.012f);
            var label = labelGo.GetComponent<TextMeshPro>();
            label.font = Font(); label.text = "5 m"; label.fontSize = 1.25f; label.fontStyle = FontStyles.Bold; label.alignment = TextAlignmentOptions.Center;
            label.color = new Color(1f, 0.85f, 0.55f); label.rectTransform.sizeDelta = new Vector2(0.38f, 0.2f);
            label.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            marker.body = body; marker.plate = plate.GetComponent<MeshRenderer>(); marker.stone = stone.GetComponent<MeshRenderer>(); marker.label = label;
            Directory.CreateDirectory(Root + "/Prefabs/Markers");
            PrefabUtility.SaveAsPrefabAsset(root, Root + "/Prefabs/Markers/DistanceStone.prefab");
            UnityEngine.Object.DestroyImmediate(root);
            Note("Prefab DistanceStone (waist-high stone, glowing number plate)");
        }

        // ---- procedural audio (footsteps, chime, correct, wrong, select, wind)
        static void BuildAudio()
        {
            const int rate = 44100;
            var rng = new System.Random(3);
            float N() => (float)rng.NextDouble() * 2f - 1f;
            float[] Make(float seconds, Func<float, int, float> f) { int n = (int)(seconds * rate); var d = new float[n]; for (int i = 0; i < n; i++) d[i] = f(i / (float)rate, i); return d; }
            float lp = 0f;
            float Low(float x, float k) { lp += (x - lp) * k; return lp; }
            WriteWav("footstep_dirt", rate, Make(0.16f, (t, i) => Low(N(), 0.08f) * Mathf.Exp(-t * 28f) * 2.4f));
            lp = 0f;
            WriteWav("footstep_stone", rate, Make(0.11f, (t, i) => (N() * 0.5f * Mathf.Exp(-t * 70f) + Low(N(), 0.15f) * Mathf.Exp(-t * 35f)) * 1.5f));
            lp = 0f;
            WriteWav("footstep_wood", rate, Make(0.2f, (t, i) => (Low(N(), 0.1f) * 0.8f + Mathf.Sin(2f * Mathf.PI * 190f * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * 410f * t) * 0.2f) * Mathf.Exp(-t * 24f)));
            WriteWav("marker_chime", rate, Make(1.0f, (t, i) => (Mathf.Sin(2f * Mathf.PI * 880f * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * 1320f * t) * 0.3f + Mathf.Sin(2f * Mathf.PI * 1760f * t) * 0.12f) * Mathf.Exp(-t * 4.5f) * Mathf.Clamp01(t * 200f)));
            WriteWav("correct", rate, Make(0.6f, (t, i) =>
            {
                float f = t < 0.12f ? 523.25f : t < 0.24f ? 659.25f : 783.99f; float local = t < 0.12f ? t : t < 0.24f ? t - 0.12f : t - 0.24f;
                return Mathf.Sin(2f * Mathf.PI * f * t) * 0.55f * Mathf.Exp(-local * 6f) * Mathf.Clamp01(local * 300f);
            }));
            WriteWav("wrong", rate, Make(0.4f, (t, i) => (Mathf.Sin(2f * Mathf.PI * 160f * t) + 0.3f * Mathf.Sin(2f * Mathf.PI * 320f * t)) * 0.3f * Mathf.Exp(-t * 6f) * Mathf.Clamp01(t * 100f)));
            WriteWav("select", rate, Make(0.07f, (t, i) => Mathf.Sin(2f * Mathf.PI * 1250f * t) * 0.4f * Mathf.Exp(-t * 60f)));
            lp = 0f;
            var wind = Make(8f, (t, i) => Low(N(), 0.02f) * (0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * t / 4f)) * 3f);
            int fade = rate / 2;
            for (int i = 0; i < fade; i++) { float k = i / (float)fade; wind[i] = wind[i] * k + wind[wind.Length - fade + i] * (1f - k); }
            Array.Resize(ref wind, wind.Length - fade);
            WriteWav("wind", rate, wind);
            Note("Audio: footsteps (dirt, stone, wood), marker chime, correct, wrong, select, wind loop");
        }

        static void WriteWav(string name, int rate, float[] data)
        {
            string path = Root + "/Audio/" + name + ".wav";
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            float peak = Mathf.Max(0.001f, data.Max(Mathf.Abs));
            float gain = Mathf.Min(1f, 0.85f / peak);
            using (var w = new BinaryWriter(File.Create(path)))
            {
                int bytes = data.Length * 2;
                w.Write(new[] { 'R', 'I', 'F', 'F' }); w.Write(36 + bytes); w.Write(new[] { 'W', 'A', 'V', 'E' });
                w.Write(new[] { 'f', 'm', 't', ' ' }); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16);
                w.Write(new[] { 'd', 'a', 't', 'a' }); w.Write(bytes);
                foreach (var s in data) w.Write((short)Mathf.Clamp(s * gain * 32767f, -32768f, 32767f));
            }
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        }

        // ---- side renders, used to choose which way each model faces
        static void RenderSides(GameObject prefab, string name, float distance)
        {
            if (prefab == null) return;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            var light = new GameObject("temp light").AddComponent<Light>(); light.type = LightType.Directional; light.transform.rotation = Quaternion.Euler(40f, 30f, 0f);
            var cam = new GameObject("temp cam").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.75f, 0.85f, 0.95f); cam.fieldOfView = 45f;
            var rs = inst.GetComponentsInChildren<Renderer>();
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            string folder = DDSceneBuilder.WorkPath + "/reference/models";
            Directory.CreateDirectory(folder);
            string[] dirs = { "front_-Z", "right_+X", "back_+Z", "left_-X" };
            var views = new[] { Vector3.back, Vector3.right, Vector3.forward, Vector3.left };
            for (int i = 0; i < 4; i++)
            {
                cam.transform.position = b.center + views[i] * distance + Vector3.up * distance * 0.25f;
                cam.transform.LookAt(b.center);
                DDSceneBuilder.Render(cam, folder + "/" + name + "_" + i + "_" + dirs[i] + ".png", 640, 480);
            }
            UnityEngine.Object.DestroyImmediate(inst); UnityEngine.Object.DestroyImmediate(light.gameObject); UnityEngine.Object.DestroyImmediate(cam.gameObject);
        }
    }
}
