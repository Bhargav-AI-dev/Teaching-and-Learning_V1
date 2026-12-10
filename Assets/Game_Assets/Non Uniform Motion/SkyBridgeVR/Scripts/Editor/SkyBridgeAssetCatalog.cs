using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR.EditorTools
{
    /// <summary>
    /// Finds the curated third-party files that Tools/DownloadSkyBridgeAssets.ps1 placed under ThirdParty/ (models,
    /// sounds). Missing packs simply return nothing: the builders then use procedural art and synthesised sounds.
    /// </summary>
    public static class SkyBridgeAssetCatalog
    {
        public const string NatureKit = SkyBridgeEditorPaths.ThirdParty + "/Kenney/NatureKit";
        public const string FantasyTown = SkyBridgeEditorPaths.ThirdParty + "/Kenney/FantasyTownKit";
        public const string InterfaceSounds = SkyBridgeEditorPaths.ThirdParty + "/Kenney/InterfaceSounds";

        /// <summary>Curated copies from the project's HQP "Low Poly Trees and Vegetation" pack (URP Lit, real-world scale).</summary>
        public const string Hqp = SkyBridgeEditorPaths.ThirdParty + "/HQP/Models";

        public static GameObject HqpModel(string name) => Model(Hqp, name + ".fbx");

        public static GameObject Model(string folder, string fileName)
        {
            string path = folder + "/" + fileName;
            return File.Exists(path) ? AssetDatabase.LoadAssetAtPath<GameObject>(path) : null;
        }

        public static List<GameObject> Models(string folder, params string[] names)
        {
            var list = new List<GameObject>();
            foreach (var n in names) { var m = Model(folder, n); if (m != null) list.Add(m); }
            return list;
        }

        public static AudioClip Clip(string fileName)
        {
            string path = InterfaceSounds + "/" + fileName;
            return File.Exists(path) ? AssetDatabase.LoadAssetAtPath<AudioClip>(path) : null;
        }

        /// <summary>One line per pack for the build report: imported file count or "not imported".</summary>
        public static List<string> Report()
        {
            var lines = new List<string>();
            foreach (var dir in new[] { NatureKit, FantasyTown, InterfaceSounds })
            {
                int n = Directory.Exists(dir) ? Directory.GetFiles(dir, "*.*", SearchOption.AllDirectories).Length : 0;
                int real = 0;
                if (n > 0) foreach (var f in Directory.GetFiles(dir, "*.*", SearchOption.AllDirectories)) if (!f.EndsWith(".meta")) real++;
                lines.Add(Path.GetFileName(dir) + ": " + (real > 0 ? real + " files imported" : "not imported (procedural fallback)"));
            }
            return lines;
        }
    }
}
