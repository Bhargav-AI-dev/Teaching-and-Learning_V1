using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation.EditorTools
{
    /// <summary>Creates the local SourceAssetManifest: path, size, generator, SHA-256 and the rights note. Nothing is invented.</summary>
    public static class ArSourceAssetManifest
    {
        public static string Sha256Hex(byte[] bytes)
        {
            using (var sha = SHA256.Create())
            {
                var h = sha.ComputeHash(bytes);
                var sb = new StringBuilder(h.Length * 2);
                foreach (byte b in h) sb.Append(b.ToString("X2"));
                return sb.ToString();
            }
        }

        public static string Sha256OfFile(string absolutePath)
        {
            return Sha256Hex(File.ReadAllBytes(absolutePath));
        }

        public static ArSourceAssetManifestData CreateOrUpdate(byte[] glbBytes, ArGlbDocument doc, ArGlbPrefabBuilder.BuildStats stats)
        {
            ArEditorPaths.EnsureFolder(ArEditorPaths.Data);
            var m = AssetDatabase.LoadAssetAtPath<ArSourceAssetManifestData>(ArEditorPaths.ManifestAsset);
            if (m == null)
            {
                m = ScriptableObject.CreateInstance<ArSourceAssetManifestData>();
                AssetDatabase.CreateAsset(m, ArEditorPaths.ManifestAsset);
            }
            m.sourcePath = ArEditorPaths.SourceGlb;
            m.byteLength = glbBytes.LongLength;
            m.sha256 = Sha256Hex(glbBytes);
            m.generator = doc.Generator;
            m.gltfVersion = doc.Version;
            m.sceneIndexUsed = doc.EffectiveSceneIndex;
            m.sceneIndexWasMissing = doc.SceneIndexWasMissing;
            m.nodeCount = doc.Nodes.Count;
            m.meshCount = doc.Meshes.Count;
            m.materialCount = doc.Materials.Count;
            m.sourceRendererCount = stats.Renderers;
            m.sourceTriangleCount = (int)stats.Triangles;
            m.nodes.Clear();
            EditorUtility.SetDirty(m);
            AssetDatabase.SaveAssets();
            return m;
        }

        public static void AddEntry(ArSourceAssetManifestData m, int sourceNodeIndex, string sourceName, string generatedPath, string note)
        {
            m.nodes.Add(new ArSourceAssetManifestData.NodeEntry { sourceNodeIndex = sourceNodeIndex, sourceName = sourceName, generatedPath = generatedPath, note = note });
            EditorUtility.SetDirty(m);
        }
    }
}
