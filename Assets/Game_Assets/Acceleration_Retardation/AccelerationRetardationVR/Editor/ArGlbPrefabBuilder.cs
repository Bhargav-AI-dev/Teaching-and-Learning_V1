using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TeachingAndLearning.AccelerationRetardation.EditorTools
{
    /// <summary>Converts the glTF document into Unity meshes and one untouched generated source prefab (full node hierarchy preserved).</summary>
    public static class ArGlbPrefabBuilder
    {
        public sealed class BuildStats
        {
            public int Nodes;
            public int Meshes;
            public int Materials;
            public int Renderers;
            public long Triangles;
            public int SceneIndex;
            public bool SceneIndexWasMissing;
        }

        /// <summary>Converts one glTF mesh (single triangle primitive) into a Unity mesh with reflected Z and corrected winding.</summary>
        public static Mesh BuildMesh(ArGlbDocument doc, ArGlbDocument.Mesh src, string name)
        {
            if (src.Primitives.Count != 1) throw new ArGlbException("mesh '" + src.Name + "' must hold exactly one primitive (the source does)");
            var p = src.Primitives[0];
            if (p.Mode != 4) throw new ArGlbException("mesh '" + src.Name + "': only triangle lists (mode 4) are supported");
            if (p.Position < 0) throw new ArGlbException("mesh '" + src.Name + "' has no POSITION");

            int comps;
            float[] pos = ArGlbAccessorDecoder.ReadFloats(doc, p.Position, out comps);
            if (comps != 3) throw new ArGlbException("POSITION must be VEC3");
            int vertexCount = pos.Length / 3;
            var vertices = new Vector3[vertexCount];
            for (int i = 0; i < vertexCount; i++) vertices[i] = ArGlbCoordinateConverter.Position(new Vector3(pos[i * 3], pos[i * 3 + 1], pos[i * 3 + 2]));

            Vector3[] normals = null;
            if (p.Normal >= 0)
            {
                float[] nrm = ArGlbAccessorDecoder.ReadFloats(doc, p.Normal, out comps);
                if (comps != 3 || nrm.Length / 3 != vertexCount) throw new ArGlbException("NORMAL must be VEC3 and match POSITION");
                normals = new Vector3[vertexCount];
                for (int i = 0; i < vertexCount; i++) normals[i] = ArGlbCoordinateConverter.Normal(new Vector3(nrm[i * 3], nrm[i * 3 + 1], nrm[i * 3 + 2])).normalized;
            }

            int[] idx;
            if (p.Indices >= 0) idx = ArGlbAccessorDecoder.ReadIndices(doc, p.Indices);
            else { idx = new int[vertexCount]; for (int i = 0; i < idx.Length; i++) idx[i] = i; }
            if (idx.Length % 3 != 0) throw new ArGlbException("index count is not a multiple of 3");
            for (int i = 0; i < idx.Length; i++) if (idx[i] < 0 || idx[i] >= vertexCount) throw new ArGlbException("index out of range in '" + src.Name + "'");
            ArGlbCoordinateConverter.FlipWinding(idx);

            var mesh = new Mesh { name = name };
            if (vertexCount > 65535) mesh.indexFormat = IndexFormat.UInt32;
            mesh.vertices = vertices;
            if (normals != null) mesh.normals = normals;
            mesh.triangles = idx;
            if (normals == null) mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Builds meshes, materials and the source prefab. Existing generated assets at the same paths are replaced.</summary>
        public static BuildStats BuildSourcePrefab(ArGlbDocument doc, string prefabPath, string meshesAssetPath, string materialsFolder, out GameObject prefabAsset)
        {
            var stats = new BuildStats { SceneIndex = doc.EffectiveSceneIndex, SceneIndexWasMissing = doc.SceneIndexWasMissing };
            ArEditorPaths.EnsureFolder(Path.GetDirectoryName(prefabPath).Replace('\\', '/'));
            ArEditorPaths.EnsureFolder(Path.GetDirectoryName(meshesAssetPath).Replace('\\', '/'));

            var materials = ArGlbMaterialBuilder.BuildAll(doc, materialsFolder);
            stats.Materials = materials.Length;

            var meshes = new Mesh[doc.Meshes.Count];
            for (int i = 0; i < doc.Meshes.Count; i++)
            {
                meshes[i] = BuildMesh(doc, doc.Meshes[i], doc.Meshes[i].Name);
                stats.Triangles += meshes[i].triangles.Length / 3;
            }
            stats.Meshes = meshes.Length;

            if (File.Exists(ArEditorPaths.Absolute(meshesAssetPath))) AssetDatabase.DeleteAsset(meshesAssetPath);
            AssetDatabase.CreateAsset(meshes[0], meshesAssetPath);
            for (int i = 1; i < meshes.Length; i++) AssetDatabase.AddObjectToAsset(meshes[i], meshesAssetPath);

            var scene = doc.Scenes[doc.EffectiveSceneIndex];
            var root = new GameObject(string.IsNullOrEmpty(scene.Name) ? "Scene" : scene.Name);
            try
            {
                var objects = new GameObject[doc.Nodes.Count];
                foreach (int n in scene.Nodes) Instantiate(doc, n, root.transform, objects, meshes, materials, stats);

                if (File.Exists(ArEditorPaths.Absolute(prefabPath))) AssetDatabase.DeleteAsset(prefabPath);
                prefabAsset = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally { Object.DestroyImmediate(root); }
            AssetDatabase.SaveAssets();
            return stats;
        }

        static void Instantiate(ArGlbDocument doc, int nodeIndex, Transform parent, GameObject[] objects, Mesh[] meshes, Material[] materials, BuildStats stats)
        {
            if (nodeIndex < 0 || nodeIndex >= doc.Nodes.Count) throw new ArGlbException("node index out of range: " + nodeIndex);
            var node = doc.Nodes[nodeIndex];
            var go = new GameObject(node.Name);
            go.transform.SetParent(parent, false);
            Vector3 pos; Quaternion rot; Vector3 scale;
            ArGlbCoordinateConverter.ConvertNodeTransform(node, out pos, out rot, out scale);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            go.transform.localScale = scale;
            objects[nodeIndex] = go;
            stats.Nodes++;
            if (node.Mesh >= 0)
            {
                if (node.Mesh >= meshes.Length) throw new ArGlbException("mesh index out of range: " + node.Mesh);
                go.AddComponent<MeshFilter>().sharedMesh = meshes[node.Mesh];
                var r = go.AddComponent<MeshRenderer>();
                int mi = doc.Meshes[node.Mesh].Primitives[0].Material;
                r.sharedMaterial = mi >= 0 && mi < materials.Length ? materials[mi] : materials[0];
                stats.Renderers++;
            }
            foreach (int c in node.Children) Instantiate(doc, c, go.transform, objects, meshes, materials, stats);
        }
    }
}
