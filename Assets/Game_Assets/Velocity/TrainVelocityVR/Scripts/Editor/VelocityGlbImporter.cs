using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TeachingAndLearning.VelocityVR.EditorTools
{
    /// <summary>
    /// Self-contained static GLB 2.0 reader for the supplied Velocity files only: header + JSON + BIN chunks,
    /// scenes/nodes/meshes/primitives, indexed and non-indexed triangles, POSITION/NORMAL/TANGENT/TEXCOORD_0/COLOR_0,
    /// embedded PNG/JPEG images and metallic-roughness materials. Converts glTF right-handed space to Unity (mirror X,
    /// reverse winding, flip V) and writes meshes, texture copies, URP materials and a prefab into Generated/.
    /// The source GLB is only read, never written.
    /// </summary>
    public static class VelocityGlbImporter
    {
        public const string GeneratedRoot = "Assets/Game_Assets/Velocity/TrainVelocityVR/Generated";

        sealed class Group
        {
            public int material;
            public readonly List<Vector3> positions = new List<Vector3>();
            public readonly List<Vector3> normals = new List<Vector3>();
            public readonly List<Vector4> tangents = new List<Vector4>();
            public readonly List<Vector2> uv0 = new List<Vector2>();
            public readonly List<Color> colors = new List<Color>();
            public readonly List<int> indices = new List<int>();
            public bool hasNormals = true, hasTangents = true, hasUv = true, hasColors = true;
        }

        public sealed class Result
        {
            public GameObject prefab;
            public string prefabPath;
            public Bounds bounds;
            public int triangles;
            public readonly List<string> includedNodes = new List<string>();
            public readonly List<string> excludedNodes = new List<string>();
            public readonly List<string> textureLines = new List<string>();
            public readonly List<string> notes = new List<string>();
            public readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
            public string report;
        }

        public static Result Import(VelocityGlbImportProfile profile)
        {
            var result = new Result();
            string fullPath = Path.GetFullPath(profile.sourceAssetPath);
            byte[] data = File.ReadAllBytes(fullPath);
            if (data.Length < 20 || BitConverter.ToUInt32(data, 0) != 0x46546C67u)
                throw new InvalidDataException(profile.sourceAssetPath + " is not a binary glTF (missing 'glTF' magic).");
            uint version = BitConverter.ToUInt32(data, 4);
            if (version != 2) throw new InvalidDataException(profile.sourceAssetPath + ": glTF version " + version + " is not supported.");

            string json = null;
            int binStart = -1, offset = 12;
            while (offset + 8 <= data.Length)
            {
                int chunkLength = BitConverter.ToInt32(data, offset);
                uint chunkType = BitConverter.ToUInt32(data, offset + 4);
                if (chunkType == 0x4E4F534Au) json = Encoding.UTF8.GetString(data, offset + 8, chunkLength);
                else if (chunkType == 0x004E4942u) binStart = offset + 8;
                offset += 8 + chunkLength;
            }
            if (json == null || binStart < 0) throw new InvalidDataException(profile.sourceAssetPath + ": missing JSON or BIN chunk.");
            var doc = VelocityGlbJson.Parse(json);

            var required = VelocityGlbJson.Arr(doc, "extensionsRequired");
            if (required != null && required.Count > 0) throw new NotSupportedException(profile.sourceAssetPath + " requires extensions " + string.Join(",", required));
            var used = VelocityGlbJson.Arr(doc, "extensionsUsed");
            if (used != null) foreach (var e in used) result.notes.Add("extension '" + e + "' ignored (optional, not needed for the static meshes)");
            var anims = VelocityGlbJson.Arr(doc, "animations");
            if (anims != null && anims.Count > 0) result.notes.Add(anims.Count + " animation entries ignored (static import)");
            var skins = VelocityGlbJson.Arr(doc, "skins");
            if (skins != null && skins.Count > 0) result.notes.Add(skins.Count + " skin entries ignored (static import)");

            var nodes = VelocityGlbJson.Arr(doc, "nodes");
            var meshes = VelocityGlbJson.Arr(doc, "meshes");
            var groups = new Dictionary<int, Group>();
            var scenes = VelocityGlbJson.Arr(doc, "scenes");
            int sceneIndex = Mathf.Max(0, VelocityGlbJson.Int(doc, "scene", 0));
            var roots = VelocityGlbJson.Arr(scenes[sceneIndex], "nodes");
            float scale = profile.uniformScale;
            foreach (var r in roots)
                Walk(profile, doc, data, binStart, nodes, meshes, (int)(double)r, Matrix4x4.identity, Vector3.zero, groups, result);

            bool any = false;
            var bounds = new Bounds();
            foreach (var g in groups.Values)
                foreach (var p in g.positions)
                {
                    if (!any) { bounds = new Bounds(p, Vector3.zero); any = true; }
                    else bounds.Encapsulate(p);
                }
            Vector3 shift = profile.recentreBottom ? new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z) : Vector3.zero;
            foreach (var g in groups.Values)
                for (int i = 0; i < g.positions.Count; i++) g.positions[i] = (g.positions[i] + shift) * scale;
            result.bounds = new Bounds((bounds.center + shift) * scale, bounds.size * scale);

            EnsureFolders();
            var usedMaterials = new HashSet<int>(groups.Keys);
            var textures = BuildTextures(profile, doc, data, binStart, result, usedMaterials);
            var materialAssets = BuildMaterials(profile, doc, textures, result, usedMaterials);

            var root = new GameObject(profile.outputName);
            var keys = new List<int>(groups.Keys);
            keys.Sort();
            if (!profile.childPerMaterial)
            {
                var singleMesh = LoadOrCreateMesh(GeneratedRoot + "/Meshes/" + profile.outputName + ".asset");
                FillCombined(singleMesh, keys, groups);
                var subMaterials = new List<Material>();
                foreach (var k in keys) subMaterials.Add(MaterialFor(k, materialAssets));
                root.AddComponent<MeshFilter>().sharedMesh = singleMesh;
                root.AddComponent<MeshRenderer>().sharedMaterials = subMaterials.ToArray();
            }
            foreach (var k in keys)
            {
                var g = groups[k];
                result.triangles += g.indices.Count / 3;
                if (!profile.childPerMaterial) continue;
                string matName = MaterialName(doc, k);
                var mesh = LoadOrCreateMesh(GeneratedRoot + "/Meshes/" + profile.outputName + "_" + Safe(matName) + ".asset");
                Fill(mesh, g);
                var child = new GameObject(Safe(matName));
                child.transform.SetParent(root.transform, false);
                child.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = child.AddComponent<MeshRenderer>();
                mr.sharedMaterial = MaterialFor(k, materialAssets);
                mr.shadowCastingMode = ShadowCastingMode.On;
            }
            AssetDatabase.SaveAssets();
            string prefabPath = GeneratedRoot + "/Prefabs/" + profile.outputName + ".prefab";
            result.prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            result.prefabPath = prefabPath;
            UnityEngine.Object.DestroyImmediate(root);

            result.report = BuildReport(profile, data, result, groups, doc);
            string reportPath = GeneratedRoot + "/ImportReports/" + profile.outputName + "_ImportReport.txt";
            WriteIfChanged(reportPath, Encoding.UTF8.GetBytes(result.report));
            AssetDatabase.ImportAsset(reportPath);
            return result;
        }

        static void EnsureFolders()
        {
            foreach (var sub in new[] { "Meshes", "Materials", "Textures", "Prefabs", "RenderTextures", "ImportReports", "Fonts" })
            {
                string path = GeneratedRoot + "/" + sub;
                if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder(GeneratedRoot, sub);
            }
        }

        static Material MaterialFor(int index, Dictionary<int, Material> mats)
        {
            if (mats.TryGetValue(index, out var m)) return m;
            return mats.TryGetValue(-1, out var fallback) ? fallback : null;
        }

        static string MaterialName(object doc, int index)
        {
            var mats = VelocityGlbJson.Arr(doc, "materials");
            if (index < 0 || mats == null || index >= mats.Count) return "Default";
            return VelocityGlbJson.Str(mats[index], "name", "Material" + index);
        }

        public static string Safe(string s)
        {
            var sb = new StringBuilder();
            foreach (char c in s) sb.Append(char.IsLetterOrDigit(c) ? c : '_');
            return sb.ToString();
        }

        static Matrix4x4 Local(object node)
        {
            var m = VelocityGlbJson.Floats(node, "matrix");
            if (m != null && m.Length == 16)
            {
                var r = new Matrix4x4();
                for (int c = 0; c < 4; c++) for (int row = 0; row < 4; row++) r[row, c] = m[c * 4 + row];
                return r;
            }
            var t = VelocityGlbJson.Floats(node, "translation") ?? new float[] { 0, 0, 0 };
            var q = VelocityGlbJson.Floats(node, "rotation") ?? new float[] { 0, 0, 0, 1 };
            var s = VelocityGlbJson.Floats(node, "scale") ?? new float[] { 1, 1, 1 };
            return Matrix4x4.TRS(new Vector3(t[0], t[1], t[2]), new Quaternion(q[0], q[1], q[2], q[3]), new Vector3(s[0], s[1], s[2]));
        }

        static void CollectNames(List<object> nodes, int index, List<string> into, string prefix)
        {
            var n = nodes[index];
            into.Add(prefix + VelocityGlbJson.Str(n, "name", "node" + index));
            var children = VelocityGlbJson.Arr(n, "children");
            if (children != null) foreach (var c in children) CollectNames(nodes, (int)(double)c, into, prefix + "  ");
        }

        static void Walk(VelocityGlbImportProfile profile, object doc, byte[] data, int binStart, List<object> nodes, List<object> meshes,
            int index, Matrix4x4 parent, Vector3 offset, Dictionary<int, Group> groups, Result result)
        {
            var node = nodes[index];
            string name = VelocityGlbJson.Str(node, "name", "node" + index);
            if (profile.excludedNodes.Contains(name))
            {
                CollectNames(nodes, index, result.excludedNodes, "");
                return;
            }
            foreach (var o in profile.nodeOffsets) if (o.nodeName == name) offset += o.offset;
            var world = parent * Local(node);
            int meshIndex = VelocityGlbJson.Int(node, "mesh", -1);
            if (meshIndex >= 0)
            {
                if (profile.includeOnlyMeshNodes.Count > 0 && !profile.includeOnlyMeshNodes.Contains(name)) result.excludedNodes.Add(name + " (not in include list)");
                else
                {
                    result.includedNodes.Add(name + " -> mesh " + meshIndex + " '" + VelocityGlbJson.Str(meshes[meshIndex], "name", "") + "'" + (offset != Vector3.zero ? " offset " + offset.ToString("F2") : ""));
                    AddMesh(doc, data, binStart, meshes[meshIndex], world, offset, groups, result, profile, name);
                }
            }
            var children = VelocityGlbJson.Arr(node, "children");
            if (children != null)
                foreach (var c in children) Walk(profile, doc, data, binStart, nodes, meshes, (int)(double)c, world, offset, groups, result);
        }

        static void AddMesh(object doc, byte[] data, int binStart, object mesh, Matrix4x4 world, Vector3 offset, Dictionary<int, Group> groups, Result result, VelocityGlbImportProfile profile, string nodeName)
        {
            var prims = VelocityGlbJson.Arr(mesh, "primitives");
            Matrix4x4 normalMatrix = world.inverse.transpose;
            bool mirrored = world.determinant < 0f;
            foreach (var prim in prims)
            {
                int mode = VelocityGlbJson.Int(prim, "mode", 4);
                if (mode != 4)
                {
                    Debug.LogWarning("[Velocity GLB] " + profile.sourceAssetPath + " node '" + nodeName + "': primitive mode " + mode + " is not supported and was skipped.");
                    result.notes.Add("node '" + nodeName + "' primitive mode " + mode + " skipped");
                    continue;
                }
                var attrs = VelocityGlbJson.Obj(prim, "attributes");
                int posAcc = VelocityGlbJson.Int(attrs, "POSITION", -1);
                if (posAcc < 0) continue;
                var pos = ReadFloats(doc, data, binStart, posAcc, out _);
                int count = pos.Length / 3;
                int nAcc = VelocityGlbJson.Int(attrs, "NORMAL", -1);
                int tAcc = VelocityGlbJson.Int(attrs, "TANGENT", -1);
                int uvAcc = VelocityGlbJson.Int(attrs, "TEXCOORD_0", -1);
                int colAcc = VelocityGlbJson.Int(attrs, "COLOR_0", -1);
                var nrm = nAcc >= 0 ? ReadFloats(doc, data, binStart, nAcc, out _) : null;
                var tan = tAcc >= 0 ? ReadFloats(doc, data, binStart, tAcc, out _) : null;
                var uv = uvAcc >= 0 ? ReadFloats(doc, data, binStart, uvAcc, out _) : null;
                int colComponents = 4;
                var col = colAcc >= 0 ? ReadFloats(doc, data, binStart, colAcc, out colComponents) : null;

                int material = VelocityGlbJson.Int(prim, "material", -1);
                if (!groups.TryGetValue(material, out var g)) { g = new Group { material = material }; groups[material] = g; }
                if (g.positions.Count > 0) { g.hasNormals &= nrm != null; g.hasTangents &= tan != null; g.hasUv &= uv != null; g.hasColors &= col != null; }
                else { g.hasNormals = nrm != null; g.hasTangents = tan != null; g.hasUv = uv != null; g.hasColors = col != null; }

                int baseIndex = g.positions.Count;
                for (int i = 0; i < count; i++)
                {
                    Vector3 p = world.MultiplyPoint3x4(new Vector3(pos[i * 3], pos[i * 3 + 1], pos[i * 3 + 2])) + offset;
                    g.positions.Add(new Vector3(-p.x, p.y, p.z));
                    if (nrm != null)
                    {
                        Vector3 n = normalMatrix.MultiplyVector(new Vector3(nrm[i * 3], nrm[i * 3 + 1], nrm[i * 3 + 2])).normalized;
                        g.normals.Add(new Vector3(-n.x, n.y, n.z));
                    }
                    else g.normals.Add(Vector3.up);
                    if (tan != null)
                    {
                        Vector3 t = world.MultiplyVector(new Vector3(tan[i * 4], tan[i * 4 + 1], tan[i * 4 + 2])).normalized;
                        float w = tan[i * 4 + 3] * (mirrored ? 1f : -1f);
                        g.tangents.Add(new Vector4(-t.x, t.y, t.z, w));
                    }
                    else g.tangents.Add(new Vector4(1, 0, 0, 1));
                    g.uv0.Add(uv != null ? new Vector2(uv[i * 2], 1f - uv[i * 2 + 1]) : Vector2.zero);
                    if (col != null)
                        g.colors.Add(colComponents == 4 ? new Color(col[i * 4], col[i * 4 + 1], col[i * 4 + 2], col[i * 4 + 3]) : new Color(col[i * 3], col[i * 3 + 1], col[i * 3 + 2], 1f));
                    else g.colors.Add(Color.white);
                }
                int idxAcc = VelocityGlbJson.Int(prim, "indices", -1);
                int[] idx;
                if (idxAcc >= 0) idx = ReadIndices(doc, data, binStart, idxAcc);
                else { idx = new int[count]; for (int i = 0; i < count; i++) idx[i] = i; }
                for (int i = 0; i + 2 < idx.Length; i += 3)
                {
                    // mirroring X reverses winding; a mirrored node matrix reverses it back
                    if (mirrored) { g.indices.Add(baseIndex + idx[i]); g.indices.Add(baseIndex + idx[i + 1]); g.indices.Add(baseIndex + idx[i + 2]); }
                    else { g.indices.Add(baseIndex + idx[i]); g.indices.Add(baseIndex + idx[i + 2]); g.indices.Add(baseIndex + idx[i + 1]); }
                }
            }
        }

        static int Components(string type)
        {
            switch (type)
            {
                case "SCALAR": return 1;
                case "VEC2": return 2;
                case "VEC3": return 3;
                case "VEC4": return 4;
                case "MAT4": return 16;
                default: throw new NotSupportedException("accessor type " + type);
            }
        }

        static float[] ReadFloats(object doc, byte[] data, int binStart, int accessorIndex, out int components)
        {
            var acc = VelocityGlbJson.Arr(doc, "accessors")[accessorIndex];
            int count = VelocityGlbJson.Int(acc, "count", 0);
            components = Components(VelocityGlbJson.Str(acc, "type", "SCALAR"));
            int ct = VelocityGlbJson.Int(acc, "componentType", 5126);
            bool normalized = acc is Dictionary<string, object> d && d.TryGetValue("normalized", out var nv) && nv is bool b && b;
            var result = new float[count * components];
            int viewIndex = VelocityGlbJson.Int(acc, "bufferView", -1);
            if (viewIndex < 0) return result;
            if (VelocityGlbJson.Has(acc, "sparse")) throw new NotSupportedException("sparse accessors are not supported");
            var view = VelocityGlbJson.Arr(doc, "bufferViews")[viewIndex];
            int size = ct == 5126 || ct == 5125 ? 4 : ct == 5123 || ct == 5122 ? 2 : 1;
            int stride = VelocityGlbJson.Int(view, "byteStride", 0);
            if (stride <= 0) stride = size * components;
            int start = binStart + VelocityGlbJson.Int(view, "byteOffset", 0) + VelocityGlbJson.Int(acc, "byteOffset", 0);
            for (int i = 0; i < count; i++)
                for (int c = 0; c < components; c++)
                {
                    int o = start + i * stride + c * size;
                    float v;
                    switch (ct)
                    {
                        case 5126: v = BitConverter.ToSingle(data, o); break;
                        case 5125: v = BitConverter.ToUInt32(data, o); break;
                        case 5123: v = BitConverter.ToUInt16(data, o); if (normalized) v /= 65535f; break;
                        case 5122: v = BitConverter.ToInt16(data, o); if (normalized) v = Mathf.Max(v / 32767f, -1f); break;
                        case 5121: v = data[o]; if (normalized) v /= 255f; break;
                        case 5120: v = (sbyte)data[o]; if (normalized) v = Mathf.Max(v / 127f, -1f); break;
                        default: throw new NotSupportedException("componentType " + ct);
                    }
                    result[i * components + c] = v;
                }
            return result;
        }

        static int[] ReadIndices(object doc, byte[] data, int binStart, int accessorIndex)
        {
            var f = ReadFloats(doc, data, binStart, accessorIndex, out _);
            var r = new int[f.Length];
            for (int i = 0; i < f.Length; i++) r[i] = (int)f[i];
            return r;
        }

        static Mesh LoadOrCreateMesh(string path)
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null) { mesh.Clear(); return mesh; }
            mesh = new Mesh { name = Path.GetFileNameWithoutExtension(path) };
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        static void Fill(Mesh mesh, Group g)
        {
            mesh.indexFormat = g.positions.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(g.positions);
            mesh.SetNormals(g.normals);
            if (g.hasUv) mesh.SetUVs(0, g.uv0);
            if (g.hasColors) mesh.SetColors(g.colors);
            mesh.SetTriangles(g.indices, 0, true);
            if (!g.hasNormals) mesh.RecalculateNormals();
            if (g.hasTangents) mesh.SetTangents(g.tangents);
            else if (g.hasUv) mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
        }

        static void FillCombined(Mesh mesh, List<int> keys, Dictionary<int, Group> groups)
        {
            var pos = new List<Vector3>(); var nrm = new List<Vector3>(); var tan = new List<Vector4>(); var uv = new List<Vector2>();
            var subs = new List<int[]>();
            foreach (var k in keys)
            {
                var g = groups[k];
                int b = pos.Count;
                pos.AddRange(g.positions); nrm.AddRange(g.normals); tan.AddRange(g.tangents); uv.AddRange(g.uv0);
                var tri = new int[g.indices.Count];
                for (int i = 0; i < tri.Length; i++) tri[i] = g.indices[i] + b;
                subs.Add(tri);
            }
            mesh.indexFormat = pos.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(pos); mesh.SetNormals(nrm); mesh.SetTangents(tan); mesh.SetUVs(0, uv);
            mesh.subMeshCount = subs.Count;
            for (int i = 0; i < subs.Count; i++) mesh.SetTriangles(subs[i], i, true);
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
        }

        enum TexUse { Color, Normal, Linear }

        static Dictionary<int, Texture2D> BuildTextures(VelocityGlbImportProfile profile, object doc, byte[] data, int binStart, Result result, HashSet<int> usedMaterials)
        {
            var map = new Dictionary<int, Texture2D>();
            var images = VelocityGlbJson.Arr(doc, "images");
            var textures = VelocityGlbJson.Arr(doc, "textures");
            var materials = VelocityGlbJson.Arr(doc, "materials");
            if (images == null || textures == null || materials == null) return map;
            var usage = new Dictionary<int, TexUse>();
            for (int mi = 0; mi < materials.Count; mi++)
            {
                if (!usedMaterials.Contains(mi)) continue;
                var m = materials[mi];
                var pbr = VelocityGlbJson.Obj(m, "pbrMetallicRoughness");
                Use(usage, textures, VelocityGlbJson.Obj(pbr, "baseColorTexture"), TexUse.Color);
                Use(usage, textures, VelocityGlbJson.Obj(m, "normalTexture"), TexUse.Normal);
                Use(usage, textures, VelocityGlbJson.Obj(m, "occlusionTexture"), TexUse.Linear);
            }
            var keys = new List<int>(usage.Keys);
            keys.Sort();
            foreach (int imageIndex in keys)
            {
                var use = usage[imageIndex];
                var image = images[imageIndex];
                var view = VelocityGlbJson.Arr(doc, "bufferViews")[VelocityGlbJson.Int(image, "bufferView", 0)];
                int start = binStart + VelocityGlbJson.Int(view, "byteOffset", 0);
                int length = VelocityGlbJson.Int(view, "byteLength", 0);
                var bytes = new byte[length];
                Buffer.BlockCopy(data, start, bytes, 0, length);
                bool jpeg = VelocityGlbJson.Str(image, "mimeType", "image/png") == "image/jpeg";
                var probe = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
                probe.LoadImage(bytes, false);
                int w = probe.width, h = probe.height;
                int max = profile.maxTextureSize;
                byte[] output = bytes;
                int ow = w, oh = h;
                bool resized = false;
                if (profile.resizeTextureCopies && (w > max || h > max))
                {
                    float f = (float)max / Mathf.Max(w, h);
                    ow = Mathf.Max(4, Mathf.RoundToInt(w * f));
                    oh = Mathf.Max(4, Mathf.RoundToInt(h * f));
                    var rt = RenderTexture.GetTemporary(ow, oh, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
                    Graphics.Blit(probe, rt);
                    var previous = RenderTexture.active;
                    RenderTexture.active = rt;
                    var small = new Texture2D(ow, oh, TextureFormat.RGBA32, false, true);
                    small.ReadPixels(new Rect(0, 0, ow, oh), 0, 0);
                    small.Apply();
                    RenderTexture.active = previous;
                    RenderTexture.ReleaseTemporary(rt);
                    output = jpeg && use == TexUse.Color ? small.EncodeToJPG(92) : small.EncodeToPNG();
                    UnityEngine.Object.DestroyImmediate(small);
                    resized = true;
                }
                UnityEngine.Object.DestroyImmediate(probe);
                string ext = !resized ? (jpeg ? ".jpg" : ".png") : (jpeg && use == TexUse.Color ? ".jpg" : ".png");
                string path = GeneratedRoot + "/Textures/" + profile.outputName + "_img" + imageIndex + "_" + use + ext;
                WriteIfChanged(path, output);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                ConfigureTexture(path, use, profile);
                map[imageIndex] = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                result.textureLines.Add(Path.GetFileName(path) + ": source " + w + "x" + h + " -> copy " + ow + "x" + oh
                    + ", import max " + Mathf.Min(max, 2048) + ", Android max " + profile.androidMaxTextureSize + " ASTC 6x6, mipmaps on");
            }
            return map;
        }

        static void Use(Dictionary<int, TexUse> usage, List<object> textures, Dictionary<string, object> info, TexUse use)
        {
            if (info == null) return;
            int t = VelocityGlbJson.Int(info, "index", -1);
            if (t < 0 || t >= textures.Count) return;
            int src = VelocityGlbJson.Int(textures[t], "source", -1);
            if (src >= 0 && !usage.ContainsKey(src)) usage[src] = use;
        }

        static void ConfigureTexture(string path, TexUse use, VelocityGlbImportProfile profile)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;
            importer.textureType = use == TexUse.Normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = use == TexUse.Color;
            importer.mipmapEnabled = true;
            importer.maxTextureSize = Mathf.Min(profile.maxTextureSize, 2048);
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.anisoLevel = 2;
            var android = importer.GetPlatformTextureSettings("Android");
            android.overridden = true;
            android.maxTextureSize = profile.androidMaxTextureSize;
            android.format = TextureImporterFormat.ASTC_6x6;
            importer.SetPlatformTextureSettings(android);
            importer.SaveAndReimport();
        }

        static Dictionary<int, Material> BuildMaterials(VelocityGlbImportProfile profile, object doc, Dictionary<int, Texture2D> images, Result result, HashSet<int> usedMaterials)
        {
            var map = new Dictionary<int, Material>();
            var materials = VelocityGlbJson.Arr(doc, "materials");
            var textures = VelocityGlbJson.Arr(doc, "textures");
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            int n = materials != null ? materials.Count : 0;
            for (int i = -1; i < n; i++)
            {
                if (!usedMaterials.Contains(i)) continue;
                object m = i >= 0 ? materials[i] : null;
                string name = i >= 0 ? VelocityGlbJson.Str(m, "name", "Material" + i) : "Default";
                string path = GeneratedRoot + "/Materials/" + profile.outputName + "_" + Safe(name) + ".mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
                else mat.shader = shader;
                var pbr = VelocityGlbJson.Obj(m, "pbrMetallicRoughness");
                var factor = VelocityGlbJson.Floats(pbr, "baseColorFactor") ?? new float[] { 1, 1, 1, 1 };
                mat.SetColor("_BaseColor", new Color(factor[0], factor[1], factor[2], factor[3]).gamma);
                mat.SetFloat("_Metallic", Mathf.Min(profile.metallicCap, VelocityGlbJson.Float(pbr, "metallicFactor", 1f)));
                mat.SetFloat("_Smoothness", 1f - VelocityGlbJson.Float(pbr, "roughnessFactor", 1f));
                var baseTex = Tex(VelocityGlbJson.Obj(pbr, "baseColorTexture"), textures, images);
                mat.SetTexture("_BaseMap", baseTex);
                mat.SetTexture("_MainTex", baseTex);
                var normalInfo = VelocityGlbJson.Obj(m, "normalTexture");
                var normalTex = Tex(normalInfo, textures, images);
                mat.SetTexture("_BumpMap", normalTex);
                if (normalTex != null) { mat.EnableKeyword("_NORMALMAP"); mat.SetFloat("_BumpScale", VelocityGlbJson.Float(normalInfo, "scale", 1f)); }
                else mat.DisableKeyword("_NORMALMAP");
                var occTex = Tex(VelocityGlbJson.Obj(m, "occlusionTexture"), textures, images);
                mat.SetTexture("_OcclusionMap", occTex);
                if (occTex != null) mat.EnableKeyword("_OCCLUSIONMAP"); else mat.DisableKeyword("_OCCLUSIONMAP");
                if (VelocityGlbJson.Obj(pbr, "metallicRoughnessTexture") != null)
                    result.notes.Add("material '" + name + "': metallicRoughness texture not mapped (URP channel layout differs); factors used");
                bool doubleSided = m is Dictionary<string, object> dm && dm.TryGetValue("doubleSided", out var ds) && ds is bool dsb && dsb;
                mat.SetFloat("_Cull", doubleSided ? 0f : 2f);
                mat.doubleSidedGI = doubleSided;
                string alphaMode = VelocityGlbJson.Str(m, "alphaMode", "OPAQUE");
                if (alphaMode == "MASK")
                {
                    mat.SetFloat("_AlphaClip", 1f);
                    mat.SetFloat("_Cutoff", VelocityGlbJson.Float(m, "alphaCutoff", 0.5f));
                    mat.EnableKeyword("_ALPHATEST_ON");
                }
                else if (alphaMode == "BLEND") result.notes.Add("material '" + name + "': BLEND treated as opaque");
                bool tint = profile.enableEmissionOnTintable && profile.tintableMaterials.Contains(name);
                if (tint)
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", Color.black);
                    mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                }
                else mat.DisableKeyword("_EMISSION");
                mat.enableInstancing = true;
                EditorUtility.SetDirty(mat);
                map[i] = mat;
                result.materials[name] = mat;
            }
            return map;
        }

        static Texture2D Tex(Dictionary<string, object> info, List<object> textures, Dictionary<int, Texture2D> images)
        {
            if (info == null || textures == null) return null;
            int t = VelocityGlbJson.Int(info, "index", -1);
            if (t < 0 || t >= textures.Count) return null;
            int src = VelocityGlbJson.Int(textures[t], "source", -1);
            return src >= 0 && images.TryGetValue(src, out var tex) ? tex : null;
        }

        public static void WriteIfChanged(string assetPath, byte[] bytes)
        {
            string full = Path.GetFullPath(assetPath);
            if (File.Exists(full))
            {
                var old = File.ReadAllBytes(full);
                if (old.Length == bytes.Length)
                {
                    bool same = true;
                    for (int i = 0; i < old.Length; i++) if (old[i] != bytes[i]) { same = false; break; }
                    if (same) return;
                }
            }
            Directory.CreateDirectory(Path.GetDirectoryName(full));
            File.WriteAllBytes(full, bytes);
        }

        static string BuildReport(VelocityGlbImportProfile profile, byte[] data, Result result, Dictionary<int, Group> groups, object doc)
        {
            var sb = new StringBuilder();
            string hash;
            using (var sha = SHA256.Create()) hash = BitConverter.ToString(sha.ComputeHash(data)).Replace("-", "");
            sb.AppendLine("Velocity GLB import report: " + profile.outputName);
            sb.AppendLine("Source: " + profile.sourceAssetPath + " (" + data.Length + " bytes, SHA-256 " + hash + ", read only)");
            sb.AppendLine("Uniform scale: " + profile.uniformScale + "   recentre bottom: " + profile.recentreBottom);
            sb.AppendLine("Included mesh nodes:");
            foreach (var s in result.includedNodes) sb.AppendLine("  + " + s);
            sb.AppendLine("Excluded nodes:");
            if (result.excludedNodes.Count == 0) sb.AppendLine("  (none)");
            foreach (var s in result.excludedNodes) sb.AppendLine("  - " + s);
            sb.AppendLine("Material groups:");
            var keys = new List<int>(groups.Keys);
            keys.Sort();
            foreach (var k in keys) sb.AppendLine("  " + MaterialName(doc, k) + ": " + groups[k].positions.Count + " vertices, " + groups[k].indices.Count / 3 + " triangles");
            sb.AppendLine("Total triangles: " + result.triangles);
            sb.AppendLine("Final bounds (m): centre " + result.bounds.center.ToString("F3") + " size " + result.bounds.size.ToString("F3"));
            sb.AppendLine("Textures:");
            foreach (var s in result.textureLines) sb.AppendLine("  " + s);
            sb.AppendLine("Notes:");
            foreach (var s in result.notes) sb.AppendLine("  " + s);
            sb.AppendLine("Prefab: " + result.prefabPath);
            return sb.ToString();
        }
    }
}