using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TeachingAndLearning.VRLaunch.EditorTools
{
    /// <summary>
    /// Re-imports every shader and shader graph (project and render pipeline packages). Shaders imported while the URP
    /// package failed to compile are cached with no subshaders and render pink until re-imported. Runs once per machine
    /// automatically, and from Tools > Rendering > Reimport All Shaders.
    /// </summary>
    [InitializeOnLoad]
    public static class ShaderReimport
    {
        const string AppliedKey = "TeachingAndLearning.ShaderReimport.v1";
        static readonly string[] Roots = { "Assets", "Packages/com.unity.render-pipelines.universal", "Packages/com.unity.render-pipelines.core", "Packages/com.unity.shadergraph" };

        static ShaderReimport()
        {
            if (Application.isBatchMode || EditorPrefs.GetBool(AppliedKey, false)) return;
            EditorApplication.delayCall += () => { EditorPrefs.SetBool(AppliedKey, true); Run(); };
        }

        [MenuItem("Tools/Rendering/Reimport All Shaders (fix pink materials)")]
        public static void Run()
        {
            var paths = AssetDatabase.FindAssets("t:Shader", Roots)
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => p.EndsWith(".shader") || p.EndsWith(".shadergraph"))
                .Distinct().ToList();
            AssetDatabase.StartAssetEditing();
            try
            {
                for (int i = 0; i < paths.Count; i++)
                {
                    if (EditorUtility.DisplayCancelableProgressBar("Reimporting shaders", paths[i], (float)i / paths.Count)) break;
                    AssetDatabase.ImportAsset(paths[i], ImportAssetOptions.ForceUpdate);
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
                EditorUtility.ClearProgressBar();
            }
            Debug.Log("[VR Launch] Reimported " + paths.Count + " shaders. If something is still pink, check its material's shader.");
        }
    }
}
