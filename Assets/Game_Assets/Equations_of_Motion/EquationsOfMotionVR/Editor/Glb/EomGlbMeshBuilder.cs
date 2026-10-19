using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TeachingAndLearning.EquationsOfMotion.EditorTools
{
    /// <summary>Converts glTF primitives to Unity mesh data, baking each node's world matrix (glTF space) before the handedness change.</summary>
    public static class EomGlbMeshBuilder
    {
        public struct NodeInstance { public int Node; public Matrix4x4 World; }

        public static List<NodeInstance> Flatten(EomGlbDocument doc)
        {
            var list = new List<NodeInstance>();
            var visiting = new HashSet<int>();
            foreach (int r in doc.Scenes[doc.SceneIndex]) Walk(doc, r, Matrix4x4.identity, list, visiting);
            return list;
        }

        static void Walk(EomGlbDocument doc, int n, Matrix4x4 parent, List<NodeInstance> list, HashSet<int> visiting)
        {
            if (n < 0 || n >= doc.Nodes.Count) throw new EomGlbFormatException("node index " + n + " out of range");
            if (!visiting.Add(n)) throw new EomGlbFormatException("node hierarchy has a cycle at " + n);
            var node = doc.Nodes[n];
            var world = parent * node.Local;
            if (node.Mesh >= 0) list.Add(new NodeInstance { Node = n, World = world });
            foreach (int c in node.Children) Walk(doc, c, world, list, visiting);
            visiting.Remove(n);
        }

        public static EomGlbMeshData Build(EomGlbDocument doc, EomGlbDocument.Primitive p, Matrix4x4 world, string name)
        {
            if (p.Mode != 4) throw new EomGlbFormatException("primitive mode " + p.Mode + " is not triangles");
            int posIdx = p.Attribute("POSITION");
            if (posIdx < 0) throw new EomGlbFormatException("primitive has no POSITION");
            var pos = EomGlbAccessorReader.ReadVec3(doc, posIdx);
            int nIdx = p.Attribute("NORMAL"), tIdx = p.Attribute("TANGENT"), uvIdx = p.Attribute("TEXCOORD_0");
            var nor = nIdx >= 0 ? EomGlbAccessorReader.ReadVec3(doc, nIdx) : null;
            var tan = tIdx >= 0 ? EomGlbAccessorReader.ReadVec4(doc, tIdx) : null;
            var uv = uvIdx >= 0 ? EomGlbAccessorReader.ReadVec2(doc, uvIdx) : null;
            int[] idx;
            if (p.Indices >= 0) idx = EomGlbAccessorReader.ReadIndices(doc, p.Indices);
            else { idx = new int[pos.Length]; for (int i = 0; i < idx.Length; i++) idx[i] = i; }
            if (idx.Length % 3 != 0) throw new EomGlbFormatException("index count is not a multiple of 3");
            foreach (int i in idx) if (i < 0 || i >= pos.Length) throw new EomGlbFormatException("index " + i + " out of range");

            var normalMatrix = world.inverse.transpose;
            bool mirrored = world.determinant < 0f;
            var d = new EomGlbMeshData { Name = name, Material = p.Material };
            d.Positions = new Vector3[pos.Length];
            for (int i = 0; i < pos.Length; i++) d.Positions[i] = EomGlbCoordinateConverter.Position(world.MultiplyPoint3x4(pos[i]));
            if (nor != null)
            {
                d.Normals = new Vector3[nor.Length];
                for (int i = 0; i < nor.Length; i++) d.Normals[i] = EomGlbCoordinateConverter.Direction(normalMatrix.MultiplyVector(nor[i]).normalized);
            }
            if (tan != null)
            {
                d.Tangents = new Vector4[tan.Length];
                for (int i = 0; i < tan.Length; i++)
                {
                    var t3 = world.MultiplyVector(new Vector3(tan[i].x, tan[i].y, tan[i].z)).normalized;
                    float w = mirrored ? -tan[i].w : tan[i].w;
                    d.Tangents[i] = EomGlbCoordinateConverter.Tangent(new Vector4(t3.x, t3.y, t3.z, w));
                }
            }
            if (uv != null)
            {
                d.Uv = new Vector2[uv.Length];
                for (int i = 0; i < uv.Length; i++) d.Uv[i] = EomGlbCoordinateConverter.Uv(uv[i]);
            }
            d.Indices = (int[])idx.Clone();
            EomGlbCoordinateConverter.FlipWinding(d.Indices);
            if (mirrored) EomGlbCoordinateConverter.FlipWinding(d.Indices);
            return d;
        }

        public static Mesh ToMesh(EomGlbMeshData d, string name)
        {
            var m = new Mesh { name = name };
            m.indexFormat = d.Positions.Length > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            m.vertices = d.Positions;
            if (d.Normals != null) m.normals = d.Normals;
            if (d.Uv != null) m.uv = d.Uv;
            if (d.Tangents != null) m.tangents = d.Tangents;
            m.SetTriangles(d.Indices, 0, true);
            if (d.Normals == null) m.RecalculateNormals();
            if (d.Tangents == null && d.Uv != null) m.RecalculateTangents();
            m.RecalculateBounds();
            return m;
        }
    }
}