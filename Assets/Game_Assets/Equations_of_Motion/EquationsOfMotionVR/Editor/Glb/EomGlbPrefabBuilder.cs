using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion.EditorTools
{
    /// <summary>Converts one permitted GLB into local mesh/texture/material assets and an untouched source prefab.</summary>
    public static class EomGlbPrefabBuilder
    {
        public sealed class Result
        {
            public string GlbPath;
            public string PrefabPath;
            public GameObject Prefab;
            public EomGlbDocument Document;
            public EomGlbTextureBuilder Textures;
            public List<EomGlbMeshData> MeshData = new List<EomGlbMeshData>();
            public List<Material> Materials = new List<Material>();
            public int Nodes, Primitives, Triangles, Vertices;
        }

        public static Mesh SaveMesh(Mesh mesh, string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null) { EditorUtility.CopySerialized(mesh, existing); Object.DestroyImmediate(mesh); return existing; }
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        public static bool IsPermitted(string path)
        {
            return path == EomEditorPaths.BlasterGlb || path == EomEditorPaths.CubesGlb || path == EomEditorPaths.RoomGlb;
        }

        public static Result Build(string glbPath, string prefix)
        {
            if (!IsPermitted(glbPath)) throw new EomGlbFormatException("refusing to convert a file outside the permitted inventory: " + glbPath);
            var doc = EomGlbReader.Load(System.IO.File.ReadAllBytes(glbPath));
            var r = new Result { GlbPath = glbPath, Document = doc, Nodes = doc.Nodes.Count };
            EomEditorPaths.EnsureFolder(EomEditorPaths.Meshes);
            EomEditorPaths.EnsureFolder(EomEditorPaths.Materials);
            EomEditorPaths.EnsureFolder(EomEditorPaths.SourcePrefabs);
            r.Textures = new EomGlbTextureBuilder(doc, EomEditorPaths.Textures + "/" + prefix, prefix);
            for (int i = 0; i < doc.Materials.Count; i++)
            {
                string safe = doc.Materials[i].Name.Replace(' ', '_').Replace('.', '_');
                r.Materials.Add(EomGlbMaterialBuilder.Build(doc, i, r.Textures, EomEditorPaths.Materials + "/" + prefix + "_" + i + "_" + safe + ".mat"));
            }
            var root = new GameObject(prefix + "_Source");
            int k = 0;
            foreach (var inst in EomGlbMeshBuilder.Flatten(doc))
            {
                var node = doc.Nodes[inst.Node];
                var gm = doc.Meshes[node.Mesh];
                for (int p = 0; p < gm.Primitives.Count; p++)
                {
                    string name = prefix + "_" + k.ToString("00") + "_" + (node.Name.Length > 0 ? node.Name.Replace(' ', '_') : "Node" + inst.Node);
                    var data = EomGlbMeshBuilder.Build(doc, gm.Primitives[p], inst.World, name);
                    r.MeshData.Add(data);
                    var mesh = SaveMesh(EomGlbMeshBuilder.ToMesh(data, name), EomEditorPaths.Meshes + "/" + name + ".asset");
                    var go = new GameObject(name);
                    go.transform.SetParent(root.transform, false);
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    go.AddComponent<MeshRenderer>().sharedMaterial = data.Material >= 0 ? r.Materials[data.Material] : null;
                    r.Primitives++; r.Triangles += data.TriangleCount; r.Vertices += data.Positions.Length;
                    k++;
                }
            }
            r.PrefabPath = EomEditorPaths.SourcePrefabs + "/" + prefix + "_Source.prefab";
            r.Prefab = PrefabUtility.SaveAsPrefabAsset(root, r.PrefabPath);
            Object.DestroyImmediate(root);
            return r;
        }
    }
}