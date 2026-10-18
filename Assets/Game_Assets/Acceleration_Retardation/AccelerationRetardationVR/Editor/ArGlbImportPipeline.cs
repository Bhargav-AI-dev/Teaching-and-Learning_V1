using System.IO;
using UnityEditor;
using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation.EditorTools
{
    /// <summary>Command 01: reads model.glb with the narrow converter and builds the generated source prefab, meshes, materials and manifest.</summary>
    public static class ArGlbImportPipeline
    {
        public const string MeshesAssetName = "ArSourceMeshes.asset";

        public sealed class ImportReport
        {
            public ArGlbPrefabBuilder.BuildStats Stats;
            public ArSourceAssetManifestData Manifest;
            public string HashBefore, HashAfter, MetaHashBefore, MetaHashAfter;
            public bool SourceUnchanged;
        }

        public static ImportReport Import()
        {
            string glbPath = ArEditorPaths.Absolute(ArEditorPaths.SourceGlb);
            string metaPath = ArEditorPaths.Absolute(ArEditorPaths.SourceGlbMeta);
            if (!File.Exists(glbPath)) throw new ArGlbException("source model is missing: " + ArEditorPaths.SourceGlb);

            var report = new ImportReport();
            byte[] bytes = File.ReadAllBytes(glbPath);
            report.HashBefore = ArSourceAssetManifest.Sha256Hex(bytes);
            report.MetaHashBefore = ArSourceAssetManifest.Sha256OfFile(metaPath);
            if (report.HashBefore != ArEditorPaths.SourceGlbSha256)
                throw new ArGlbException("source model hash " + report.HashBefore + " does not match the expected " + ArEditorPaths.SourceGlbSha256);

            var container = ArGlbBinaryReader.Read(bytes);
            var doc = ArGlbJsonParser.Parse(container);

            GameObject prefab;
            report.Stats = ArGlbPrefabBuilder.BuildSourcePrefab(doc, ArEditorPaths.SourceCatalogPrefab,
                ArEditorPaths.Meshes + "/" + MeshesAssetName, ArEditorPaths.Materials, out prefab);
            report.Manifest = ArSourceAssetManifest.CreateOrUpdate(bytes, doc, report.Stats);
            ArSourceAssetManifest.AddEntry(report.Manifest, 0, doc.Scenes[doc.EffectiveSceneIndex].Name, ArEditorPaths.SourceCatalogPrefab,
                "untouched generated source catalog; scene index " + doc.EffectiveSceneIndex + (doc.SceneIndexWasMissing ? " (fallback, property missing)" : string.Empty));
            EditorUtility.SetDirty(report.Manifest);
            AssetDatabase.SaveAssets();

            report.HashAfter = ArSourceAssetManifest.Sha256OfFile(glbPath);
            report.MetaHashAfter = ArSourceAssetManifest.Sha256OfFile(metaPath);
            report.SourceUnchanged = report.HashAfter == report.HashBefore && report.MetaHashAfter == report.MetaHashBefore;
            if (!report.SourceUnchanged) throw new ArGlbException("the source model or its meta file changed during the import");
            return report;
        }
    }
}
