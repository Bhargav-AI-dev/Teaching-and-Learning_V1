using UnityEditor;
using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion.EditorTools
{
    /// <summary>Creates the inspectable config asset. Hand edits are preserved unless an explicit rebuild is requested.</summary>
    public static class EomContentDataBuilder
    {
        public const string ConfigPath = EomEditorPaths.Config + "/EomGameConfig.asset";

        public static EomGameConfig Build(bool rebuild)
        {
            EomEditorPaths.EnsureFolder(EomEditorPaths.Config);
            var cfg = AssetDatabase.LoadAssetAtPath<EomGameConfig>(ConfigPath);
            if (cfg == null)
            {
                cfg = ScriptableObject.CreateInstance<EomGameConfig>();
                AssetDatabase.CreateAsset(cfg, ConfigPath);
                rebuild = true;
            }
            if (rebuild)
            {
                cfg.escapeProblems = EomDefaultContent.EscapeProblems();
                cfg.galleryProblems = EomDefaultContent.GalleryProblems();
                cfg.questions = EomDefaultContent.Questions();
            }
            else cfg.EnsureContent();
            cfg.creditsText = EomSourceAssetManifest.CreditsText();
            EditorUtility.SetDirty(cfg);
            AssetDatabase.SaveAssets();
            return cfg;
        }
    }
}