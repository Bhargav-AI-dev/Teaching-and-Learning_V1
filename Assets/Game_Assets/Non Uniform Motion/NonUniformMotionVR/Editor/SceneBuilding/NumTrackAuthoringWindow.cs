using System.Text;
using UnityEditor;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR.EditorTools
{
    /// <summary>Authoring aid: lists the ride knots and sections, frames them in the Scene view and simulates any
    /// variant with the shared ride loop (results printed to the Console).</summary>
    public sealed class NumTrackAuthoringWindow : EditorWindow
    {
        Vector2 scroll;
        NumLevelVariant variant;

        [MenuItem("Tools/Teaching & Learning/Non-Uniform Motion/Track Authoring Window", false, 20)]
        public static void Open() { GetWindow<NumTrackAuthoringWindow>("NUM Track"); }

        void OnGUI()
        {
            var path = Object.FindAnyObjectByType<NumTrackPath>();
            if (path == null) { EditorGUILayout.HelpBox("Open Non_Unifrom_Motion.unity (no NumTrackPath found).", MessageType.Info); return; }
            EditorGUILayout.LabelField($"Course length: {path.Length:0.0} m, knots: {path.knots.Count}, sections: {path.sections.Count}");
            variant = (NumLevelVariant)EditorGUILayout.ObjectField("Variant", variant, typeof(NumLevelVariant), false);
            if (variant != null && GUILayout.Button("Simulate variant"))
            {
                var physics = AssetDatabase.LoadAssetAtPath<NumPhysicsSettings>(NumConfigAssetBuilder.PhysicsPath);
                var run = new NumRideSimulation(path, physics, variant).RunToEnd();
                var sb = new StringBuilder($"[NUM] {variant.variantId}: finished {run.finished}, stalled {run.stalled}, duration {run.finalSample.time:0.0} s\n");
                foreach (var c in run.checkpoints) sb.AppendLine($"  {c.title}: {c.Speed:0.00} m/s at t={c.Time:0.00}s d={c.sample.distance:0.0}m");
                Debug.Log(sb.ToString());
            }
            scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.LabelField("Knots", EditorStyles.boldLabel);
            for (int i = 0; i < path.knots.Count; i++)
            {
                var k = path.knots[i];
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField($"{i,2} {k.name}", GUILayout.Width(120));
                EditorGUILayout.LabelField($"{k.position}  d={path.KnotDistance(k.name):0.0} m");
                if (GUILayout.Button("Frame", GUILayout.Width(60)) && SceneView.lastActiveSceneView != null)
                    SceneView.lastActiveSceneView.Frame(new Bounds(path.transform.TransformPoint(k.position), Vector3.one * 8f), false);
                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.LabelField("Sections", EditorStyles.boldLabel);
            foreach (var s in path.sections) EditorGUILayout.LabelField($"{s.id}: {s.startDistance:0.0} - {s.endDistance:0.0} m  {s.kind}  {(s.assessed ? "assessed" : "not assessed")}");
            EditorGUILayout.EndScrollView();
        }
    }
}