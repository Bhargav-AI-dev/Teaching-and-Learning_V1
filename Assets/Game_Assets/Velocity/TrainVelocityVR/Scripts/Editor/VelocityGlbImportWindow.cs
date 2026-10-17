using System.Text;
using UnityEditor;
using UnityEngine;

namespace TeachingAndLearning.VelocityVR.EditorTools
{
    /// <summary>Editor command to import/reimport the three supplied GLBs into Generated/ and show the reports.</summary>
    public sealed class VelocityGlbImportWindow : EditorWindow
    {
        string lastReport = "Press Import to (re)generate meshes, textures, materials and prefabs from the supplied GLB files.";
        Vector2 scroll;

        [MenuItem("Tools/Velocity VR/GLB Import Window")]
        public static void Open() { GetWindow<VelocityGlbImportWindow>("Velocity GLB Import"); }

        void OnGUI()
        {
            EditorGUILayout.LabelField("Supplied sources (read only):", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("  " + VelocityLayout.SourceRoot + "/tangara_sydney_trains_t_set.glb");
            EditorGUILayout.LabelField("  " + VelocityLayout.SourceRoot + "/Track_1.glb");
            EditorGUILayout.LabelField("  " + VelocityLayout.SourceRoot + "/Track.glb");
            if (GUILayout.Button("Import / Reimport all three", GUILayout.Height(32))) lastReport = ImportAll();
            scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.TextArea(lastReport, GUILayout.ExpandHeight(true));
            EditorGUILayout.EndScrollView();
        }

        /// <summary>Imports every profile and returns the combined report text.</summary>
        public static string ImportAll()
        {
            VelocityAssetFactory.EnsureAllFolders();
            var sb = new StringBuilder();
            foreach (var profile in VelocityLevelDataFactory.ImportProfiles())
            {
                var result = VelocityGlbImporter.Import(profile);
                sb.AppendLine(result.report);
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return sb.ToString();
        }
    }
}