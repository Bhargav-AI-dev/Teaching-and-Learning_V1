using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR.EditorTools
{
    /// <summary>
    /// Checks feature isolation: the lesson's assemblies reference only the allowed engine/package assemblies and the
    /// shared StudentData assembly, no script outside the feature folder references the lesson, and the target scene
    /// depends on no asset from another lesson's folder.
    /// </summary>
    public static class SkyBridgeDependencyAudit
    {
        static readonly HashSet<string> AllowedReferences = new HashSet<string>
        {
            "TeachingAndLearning.StudentData", "Unity.InputSystem", "Unity.TextMeshPro", "UnityEngine.UI",
            "Unity.XR.Interaction.Toolkit", "Unity.XR.CoreUtils", "Unity.XR.Management", "Unity.XR.Management.Editor",
            "Unity.RenderPipelines.Universal.Runtime", "Unity.RenderPipelines.Core.Runtime",
            "UnityEngine.TestRunner", "UnityEditor.TestRunner",
            "TeachingAndLearning.NonUniformMotionVR.SkyBridge.Runtime", "TeachingAndLearning.NonUniformMotionVR.SkyBridge.XR",
            "TeachingAndLearning.NonUniformMotionVR.SkyBridge.Editor",
        };

        [MenuItem("Tools/Sky Bridge/Dependency Audit")]
        public static void Menu()
        {
            var p = Run();
            if (p.Count == 0) Debug.Log("[Sky Bridge] dependency audit passed");
            foreach (var s in p) Debug.LogError("[Sky Bridge] audit: " + s);
        }

        public static List<string> Run()
        {
            var problems = new List<string>();
            foreach (var path in Directory.GetFiles(SkyBridgeEditorPaths.Root, "*.asmdef", SearchOption.AllDirectories))
            {
                var def = JsonUtility.FromJson<Asmdef>(File.ReadAllText(path));
                foreach (var r in def.references)
                    if (!AllowedReferences.Contains(r)) problems.Add(Path.GetFileName(path) + " references " + r);
                if (def.name.EndsWith(".Runtime") && def.references.Any(r => r.Contains("XR.Interaction"))) problems.Add("core runtime assembly depends on XR");
            }
            foreach (var cs in Directory.GetFiles("Assets", "*.cs", SearchOption.AllDirectories))
            {
                string p = cs.Replace('\\', '/');
                if (p.StartsWith(SkyBridgeEditorPaths.Root)) continue;
                string text = File.ReadAllText(cs);
                if (text.Contains("SkyBridge") && text.Contains("NonUniformMotionVR")) problems.Add("outside script references the lesson: " + p);
            }
            foreach (var dep in AssetDatabase.GetDependencies(SkyBridgeEditorPaths.Scene, true))
            {
                if (dep == SkyBridgeEditorPaths.Scene || dep.StartsWith(SkyBridgeEditorPaths.Root) || dep.StartsWith("Packages/")) continue;
                if (dep.StartsWith("Assets/TextMesh Pro/") || dep.StartsWith("Assets/Settings/") || dep.StartsWith("Assets/Game_Assets/StudentData/")) continue;
                problems.Add("scene depends on " + dep);
            }
            return problems;
        }

        [System.Serializable]
        class Asmdef
        {
            public string name = "";
            public string[] references = new string[0];
        }
    }
}
