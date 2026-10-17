using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR.EditorTools
{
    /// <summary>
    /// Minimal static GLB reader for the supplied juggling ball only: GLB header, JSON and BIN chunks, one node/mesh,
    /// float VEC3 positions, float VEC2 UVs, unsigned-short (or int) indices, triangle primitives and base-colour factors.
    /// glTF is right-handed, so X is mirrored and the winding reversed. The result is one flat-shaded, normalised mesh
    /// with one submesh per original primitive (the four ball panels). The GLB itself is only read.
    /// </summary>
    public static class UniformMotionGlbBallImporter
    {
        public static string MeshPath => UniformMotionSourceAssetCatalog.Generated + "/Imported/Ball/UM_JugglingBall.asset";
        public static string ReportPath => UniformMotionSourceAssetCatalog.Generated + "/ImportReports/ball_import_report.txt";

        [Serializable] class Root { public Node[] nodes; public MeshDef[] meshes; public Accessor[] accessors; public BufferView[] bufferViews; public MaterialDef[] materials; }
        [Serializable] class Node { public string name; public int mesh = -1; public float[] translation; public float[] rotation; public float[] scale; public float[] matrix; }
        [Serializable] class MeshDef { public string name; public Primitive[] primitives; }
        [Serializable] class Primitive { public Attributes attributes; public int indices = -1; public int material = -1; public int mode = 4; }
        [Serializable] class Attributes { public int POSITION = -1; public int TEXCOORD_0 = -1; public int NORMAL = -1; }
        [Serializable] class Accessor { public int bufferView = -1; public int byteOffset; public int componentType; public int count; public string type; }
        [Serializable] class BufferView { public int buffer; public int byteOffset; public int byteLength; public int byteStride; }
        [Serializable] class MaterialDef { public string name; public Pbr pbrMetallicRoughness; }
        [Serializable] class Pbr { public float[] baseColorFactor; }

        public static Mesh Import(float radius, out string report)
        {
            string path = UniformMotionSourceAssetCatalog.BallGlb;
            byte[] data = File.ReadAllBytes(path);
            if (data.Length < 20 || BitConverter.ToUInt32(data, 0) != 0x46546C67) throw new InvalidDataException("Not a GLB file: " + path);
            uint version = BitConverter.ToUInt32(data, 4);
            int jsonLength = (int)BitConverter.ToUInt32(data, 12);
            if (BitConverter.ToUInt32(data, 16) != 0x4E4F534A) throw new InvalidDataException("GLB first chunk is not JSON");
            string json = Encoding.UTF8.GetString(data, 20, jsonLength);
            int binHeader = 20 + jsonLength;
            int binLength = (int)BitConverter.ToUInt32(data, binHeader);
            if (BitConverter.ToUInt32(data, binHeader + 4) != 0x004E4942) throw new InvalidDataException("GLB second chunk is not BIN");
            int binStart = binHeader + 8;
            var root = JsonUtility.FromJson<Root>(json);

            Node node = null;
            foreach (var n in root.nodes) if (n.mesh >= 0) { node = n; break; }
            if (node == null) throw new InvalidDataException("GLB has no mesh node");
            Matrix4x4 nodeMatrix = NodeMatrix(node);
            var meshDef = root.meshes[node.mesh];

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var normals = new List<Vector3>();
            var subs = new List<List<int>>();
            var colors = new List<Color>();
            foreach (var prim in meshDef.primitives)
            {
                if (prim.mode != 4) continue;
                var pos = ReadVec3(root, data, binStart, prim.attributes.POSITION);
                var uv = prim.attributes.TEXCOORD_0 >= 0 ? ReadVec2(root, data, binStart, prim.attributes.TEXCOORD_0) : null;
                var idx = ReadIndices(root, data, binStart, prim.indices, pos.Length);
                var tris = new List<int>();
                for (int i = 0; i + 2 < idx.Length; i += 3)
                {
                    // glTF -> Unity: mirror X and reverse winding (a, c, b). Flat shading: unique vertices per face.
                    int[] order = { idx[i], idx[i + 2], idx[i + 1] };
                    Vector3[] p = new Vector3[3];
                    for (int k = 0; k < 3; k++) { Vector3 q = nodeMatrix.MultiplyPoint3x4(pos[order[k]]); p[k] = new Vector3(-q.x, q.y, q.z); }
                    Vector3 fn = Vector3.Cross(p[1] - p[0], p[2] - p[0]).normalized;
                    for (int k = 0; k < 3; k++)
                    {
                        tris.Add(verts.Count);
                        verts.Add(p[k]);
                        normals.Add(fn);
                        uvs.Add(uv != null ? new Vector2(uv[order[k]].x, 1f - uv[order[k]].y) : Vector2.zero);
                    }
                }
                subs.Add(tris);
                var mat = prim.material >= 0 && root.materials != null ? root.materials[prim.material] : null;
                var f = mat != null && mat.pbrMetallicRoughness != null ? mat.pbrMetallicRoughness.baseColorFactor : null;
                colors.Add(f != null && f.Length >= 3 ? new Color(f[0], f[1], f[2]) : Color.white);
            }

            var bounds = new Bounds(verts[0], Vector3.zero);
            foreach (var v in verts) bounds.Encapsulate(v);
            float scale = radius / (Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z) * 0.5f);
            for (int i = 0; i < verts.Count; i++) verts[i] = (verts[i] - bounds.center) * scale;

            var mesh = new Mesh { name = "UM_JugglingBall" };
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = subs.Count;
            for (int s = 0; s < subs.Count; s++) mesh.SetTriangles(subs[s], s);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();

            UniformMotionMaterialFactory.EnsureFolder(Path.GetDirectoryName(MeshPath).Replace('\\', '/'));
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
            if (existing != null) AssetDatabase.DeleteAsset(MeshPath);
            AssetDatabase.CreateAsset(mesh, MeshPath);

            var sb = new StringBuilder();
            sb.AppendLine("Uniform Motion VR - ball GLB import report");
            sb.AppendLine("source: " + path + " (read only)");
            sb.AppendLine("sha256: " + UniformMotionSourceAssetCatalog.Sha256(path));
            sb.AppendLine("bytes: " + data.Length + ", glTF container version " + version + ", JSON " + jsonLength + " B, BIN " + binLength + " B");
            sb.AppendLine("node: " + node.name + ", mesh: " + meshDef.name + ", primitives: " + subs.Count);
            for (int i = 0; i < subs.Count; i++) sb.AppendLine("  primitive " + i + ": " + subs[i].Count / 3 + " triangles, base colour #" + ColorUtility.ToHtmlStringRGB(colors[i]));
            sb.AppendLine("source bounds: " + bounds.size.ToString("F4") + " -> normalised radius " + radius + " m (scale " + scale.ToString("F4") + ")");
            sb.AppendLine("conversion: X mirrored (right- to left-handed), winding reversed, flat-shaded face normals, tangents recalculated");
            sb.AppendLine("output: " + MeshPath + " (" + verts.Count + " vertices, " + subs.Count + " submeshes); level tints: red (L1), blue (L2), yellow (L3)");
            report = sb.ToString();
            UniformMotionMaterialFactory.EnsureFolder(Path.GetDirectoryName(ReportPath).Replace('\\', '/'));
            File.WriteAllText(ReportPath, report);
            return mesh;
        }

        static Matrix4x4 NodeMatrix(Node n)
        {
            if (n.matrix != null && n.matrix.Length == 16)
            {
                var m = new Matrix4x4();
                for (int i = 0; i < 16; i++) m[i % 4, i / 4] = n.matrix[i];
                return m;
            }
            Vector3 t = n.translation != null && n.translation.Length == 3 ? new Vector3(n.translation[0], n.translation[1], n.translation[2]) : Vector3.zero;
            Quaternion r = n.rotation != null && n.rotation.Length == 4 ? new Quaternion(n.rotation[0], n.rotation[1], n.rotation[2], n.rotation[3]) : Quaternion.identity;
            Vector3 s = n.scale != null && n.scale.Length == 3 ? new Vector3(n.scale[0], n.scale[1], n.scale[2]) : Vector3.one;
            return Matrix4x4.TRS(t, r, s);
        }

        static int Offset(Root root, Accessor a, int binStart, out int stride, int defaultStride)
        {
            var bv = root.bufferViews[a.bufferView];
            stride = bv.byteStride > 0 ? bv.byteStride : defaultStride;
            return binStart + bv.byteOffset + a.byteOffset;
        }

        static Vector3[] ReadVec3(Root root, byte[] d, int bin, int index)
        {
            var a = root.accessors[index];
            if (a.componentType != 5126 || a.type != "VEC3") throw new InvalidDataException("POSITION must be float VEC3");
            int o = Offset(root, a, bin, out int stride, 12);
            var r = new Vector3[a.count];
            for (int i = 0; i < a.count; i++) { int p = o + i * stride; r[i] = new Vector3(BitConverter.ToSingle(d, p), BitConverter.ToSingle(d, p + 4), BitConverter.ToSingle(d, p + 8)); }
            return r;
        }

        static Vector2[] ReadVec2(Root root, byte[] d, int bin, int index)
        {
            var a = root.accessors[index];
            if (a.componentType != 5126 || a.type != "VEC2") return null;
            int o = Offset(root, a, bin, out int stride, 8);
            var r = new Vector2[a.count];
            for (int i = 0; i < a.count; i++) { int p = o + i * stride; r[i] = new Vector2(BitConverter.ToSingle(d, p), BitConverter.ToSingle(d, p + 4)); }
            return r;
        }

        static int[] ReadIndices(Root root, byte[] d, int bin, int index, int vertexCount)
        {
            if (index < 0) { var seq = new int[vertexCount]; for (int i = 0; i < vertexCount; i++) seq[i] = i; return seq; }
            var a = root.accessors[index];
            int size = a.componentType == 5123 ? 2 : a.componentType == 5125 ? 4 : a.componentType == 5121 ? 1 : 0;
            if (size == 0) throw new InvalidDataException("Unsupported index type " + a.componentType);
            int o = Offset(root, a, bin, out int stride, size);
            var r = new int[a.count];
            for (int i = 0; i < a.count; i++)
            {
                int p = o + i * stride;
                r[i] = size == 2 ? BitConverter.ToUInt16(d, p) : size == 4 ? (int)BitConverter.ToUInt32(d, p) : d[p];
            }
            return r;
        }
    }
}