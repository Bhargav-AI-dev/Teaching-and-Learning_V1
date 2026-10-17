using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using UnityEditor;
using Debug = UnityEngine.Debug;

namespace TeachingAndLearning.UniformMotionVR.EditorTools
{
    /// <summary>
    /// The supplied archery target is a RAR archive, which Unity cannot import. This guide extracts it once (with the
    /// Windows tar/libarchive tool) into the feature folder, never into the source folder, and validates the contents.
    /// The archive itself is only read. If extraction is impossible it stops with one actionable message.
    /// </summary>
    public static class UniformMotionTargetArchiveGuide
    {
        public static string Destination => UniformMotionSourceAssetCatalog.Generated + "/Imported/ArcheryTargetSource";
        public static string Fbx => Destination + "/Archery Target.fbx";
        public static string BaseColor => Destination + "/textures/Archery Target_Target_BaseColor.png";
        public static string Normal => Destination + "/textures/Archery Target_Target_Normal.png";
        public static string ReportPath => UniformMotionSourceAssetCatalog.Generated + "/ImportReports/target_archive_report.txt";

        static readonly string[] Expected =
        {
            "Archery Target.fbx", "Archery Target.obj", "Archery Target.mtl",
            "textures/Archery Target_Target_BaseColor.png", "textures/Archery Target_Target_Height.png", "textures/Archery Target_Target_Metallic.png",
            "textures/Archery Target_Target_Normal.png", "textures/Archery Target_Target_Roughness.png"
        };

        public static bool EnsureExtracted(out string report)
        {
            var sb = new StringBuilder();
            string archive = UniformMotionSourceAssetCatalog.TargetArchive;
            sb.AppendLine("Uniform Motion VR - archery target archive report");
            sb.AppendLine("archive: " + archive + " (read only)");
            if (!File.Exists(archive)) { report = sb.AppendLine("ERROR: archive missing").ToString(); Debug.LogError("[Uniform Motion VR] Missing archive " + archive); return false; }
            sb.AppendLine("sha256: " + UniformMotionSourceAssetCatalog.Sha256(archive));
            sb.AppendLine("destination: " + Destination);
            if (!File.Exists(Fbx))
            {
                string tar = Path.Combine(System.Environment.SystemDirectory, "tar.exe");
                if (!File.Exists(tar))
                {
                    Debug.LogError("[Uniform Motion VR] Please extract '" + Path.GetFullPath(archive) + "' into '" + Path.GetFullPath(Destination) + "' (the RAR cannot be imported by Unity), then run the builder again.");
                    report = sb.AppendLine("ERROR: no extraction tool; manual extraction required").ToString();
                    return false;
                }
                UniformMotionMaterialFactory.EnsureFolder(Destination);
                var psi = new ProcessStartInfo(tar, "-xf \"" + Path.GetFullPath(archive) + "\" -C \"" + Path.GetFullPath(Destination) + "\"")
                {
                    UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true, RedirectStandardOutput = true
                };
                using (var p = Process.Start(psi))
                {
                    string err = p.StandardError.ReadToEnd();
                    p.WaitForExit(120000);
                    sb.AppendLine("extracted with " + tar + " (exit " + p.ExitCode + ")" + (string.IsNullOrEmpty(err) ? "" : ": " + err.Trim()));
                }
                AssetDatabase.Refresh();
            }
            else sb.AppendLine("already extracted (reused)");
            var missing = new List<string>();
            foreach (var e in Expected)
            {
                string f = Destination + "/" + e;
                if (File.Exists(f)) sb.AppendLine("  ok  " + e + "  " + new FileInfo(f).Length + " B");
                else { missing.Add(e); sb.AppendLine("  MISSING  " + e); }
            }
            ConfigureImporters(sb);
            report = sb.ToString();
            UniformMotionMaterialFactory.EnsureFolder(Path.GetDirectoryName(ReportPath).Replace('\\', '/'));
            File.WriteAllText(ReportPath, report);
            if (missing.Count > 0) Debug.LogError("[Uniform Motion VR] Extracted target archive is incomplete: " + string.Join(", ", missing));
            return missing.Count == 0;
        }

        static void ConfigureImporters(StringBuilder sb)
        {
            if (AssetImporter.GetAtPath(Fbx) is ModelImporter mi)
            {
                bool dirty = false;
                if (mi.materialImportMode != ModelImporterMaterialImportMode.None) { mi.materialImportMode = ModelImporterMaterialImportMode.None; dirty = true; }
                if (mi.importAnimation) { mi.importAnimation = false; dirty = true; }
                if (mi.importCameras || mi.importLights) { mi.importCameras = false; mi.importLights = false; dirty = true; }
                if (dirty) mi.SaveAndReimport();
                sb.AppendLine("FBX importer: materials none (new URP material assigned by the prefab factory), no animation/cameras/lights");
            }
            string obj = Destination + "/Archery Target.obj";
            if (AssetImporter.GetAtPath(obj) is ModelImporter oi && oi.materialImportMode != ModelImporterMaterialImportMode.None)
            {
                oi.materialImportMode = ModelImporterMaterialImportMode.None;
                oi.SaveAndReimport();
            }
            if (AssetImporter.GetAtPath(Normal) is TextureImporter ti && ti.textureType != TextureImporterType.NormalMap)
            {
                ti.textureType = TextureImporterType.NormalMap;
                ti.SaveAndReimport();
            }
            foreach (var t in new[] { BaseColor, Normal })
                if (AssetImporter.GetAtPath(t) is TextureImporter tx)
                {
                    var android = tx.GetPlatformTextureSettings("Android");
                    if (!android.overridden || android.maxTextureSize != 1024)
                    {
                        android.overridden = true;
                        android.maxTextureSize = 1024;
                        tx.SetPlatformTextureSettings(android);
                        tx.SaveAndReimport();
                    }
                }
        }
    }
}