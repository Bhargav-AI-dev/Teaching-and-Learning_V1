using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TeachingAndLearning.NonUniformMotionVR.EditorTools
{
    /// <summary>
    /// Builds the ride track from the coaster pack's own straight track piece (catalogue node #777: two round rails,
    /// curved ties and a centre spine, 6.39 m long). The piece is scaled uniformly so its gauge fits the cart, then
    /// repeated and bent along the authored path (each vertex follows the path frame at its own distance), keeping the
    /// pack's mesh, UVs and palette material exactly.
    /// </summary>
    public static class NumPackTrackBuilder
    {
        public const int PieceNode = 777;
        public const float Scale = 0.55f;

        sealed class Piece
        {
            public Vector3[] v; public Vector3[] n; public Vector2[] uv; public int[] tri;
            public float length; public Material material; public float bottom;
        }

        static Piece piece;

        public static void ResetCache() { piece = null; }

        static Piece Load()
        {
            if (piece != null) return piece;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(NumEditorPaths.PackPrefab);
            if (prefab == null) throw new System.InvalidOperationException("pack prefab missing - run 1 Import Allowed GLBs");
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            try
            {
                var parent = NumGlbCourseExtractor.CatalogueParent(inst.transform);
                Transform node = null;
                foreach (Transform t in parent) if (NumGlbPrefabBuilder.NodeIndexOf(t.name) == PieceNode) node = t;
                if (node == null) throw new System.InvalidOperationException("pack straight piece #" + PieceNode + " not found");
                var verts = new List<Vector3>(); var norms = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
                Material mat = null;
                foreach (var mf in node.GetComponentsInChildren<MeshFilter>(true))
                {
                    var m = mf.sharedMesh; var M = mf.transform.localToWorldMatrix;
                    int o = verts.Count;
                    var mv = m.vertices; var mn = m.normals; var mu = m.uv;
                    for (int i = 0; i < mv.Length; i++)
                    {
                        verts.Add(M.MultiplyPoint3x4(mv[i]));
                        norms.Add(mn.Length == mv.Length ? M.MultiplyVector(mn[i]).normalized : Vector3.up);
                        uvs.Add(mu.Length == mv.Length ? mu[i] : Vector2.zero);
                    }
                    foreach (var ix in m.triangles) tris.Add(o + ix);
                    if (mat == null) mat = mf.GetComponent<MeshRenderer>().sharedMaterial;
                }
                var b = new Bounds(verts[0], Vector3.zero);
                foreach (var p in verts) b.Encapsulate(p);
                // piece frame: x = along the track (0..length), y = down from the rail top, z = across the track
                var pc = new Piece { material = mat, length = b.size.x, v = new Vector3[verts.Count], n = new Vector3[verts.Count], uv = uvs.ToArray(), tri = tris.ToArray() };
                for (int i = 0; i < verts.Count; i++)
                {
                    var p = verts[i];
                    pc.v[i] = new Vector3(p.x - b.min.x, p.y - b.max.y, p.z - b.center.z);
                    pc.n[i] = norms[i];
                }
                pc.bottom = (b.min.y - b.max.y) * Scale;
                piece = pc;
                return pc;
            }
            finally { Object.DestroyImmediate(inst); }
        }

        /// <summary>Depth of the spine below the rail top after scaling (supports attach here).</summary>
        public static float SpineDepth => -Load().bottom;
        public static Material PackMaterial => Load().material;

        /// <summary>Lays pack track pieces along [from, to] of the path, in chunks parented under <paramref name="parent"/>.</summary>
        public static void Build(NumTrackPath path, Transform parent, string name, float from, float to)
        {
            var pc = Load();
            float total = Mathf.Max(0.5f, to - from);
            float raw = pc.length * Scale;
            int tiles = Mathf.Max(1, Mathf.RoundToInt(total / raw));
            float tileLen = total / tiles;
            int perChunk = Mathf.Max(1, 60000 / pc.v.Length);
            int chunk = 0;
            for (int t0 = 0; t0 < tiles; t0 += perChunk, chunk++)
            {
                int t1 = Mathf.Min(tiles, t0 + perChunk);
                var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
                for (int k = t0; k < t1; k++)
                {
                    float s0 = from + k * tileLen;
                    int o = v.Count;
                    for (int i = 0; i < pc.v.Length; i++)
                    {
                        var p = pc.v[i];
                        float s = s0 + p.x / pc.length * tileLen;
                        var f = path.Evaluate(s);
                        // piece x -> tangent, piece y -> up, piece z -> -right (keeps the winding; a pure rotation)
                        v.Add(f.position + f.up * (p.y * Scale) - f.right * (p.z * Scale));
                        var nn = pc.n[i];
                        n.Add((f.tangent * nn.x + f.up * nn.y - f.right * nn.z).normalized);
                        uv.Add(pc.uv[i]);
                    }
                    foreach (var ix in pc.tri) tri.Add(o + ix);
                }
                var mesh = new Mesh { name = $"NUM_PackTrack_{name}_{chunk}" };
                if (v.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
                mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0);
                mesh.RecalculateBounds();
                mesh = NumMeshKit.Store(mesh, mesh.name);
                var go = new GameObject($"PackTrack_{name}_{chunk}");
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = pc.material;
                go.isStatic = true;
            }
        }
    }
}