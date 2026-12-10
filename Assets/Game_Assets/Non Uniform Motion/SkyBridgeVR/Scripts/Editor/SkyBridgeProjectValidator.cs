using System.Collections.Generic;
using System.Linq;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.XR.Interaction.Toolkit;

namespace TeachingAndLearning.NonUniformMotionVR.EditorTools
{
    /// <summary>
    /// Tools/Sky Bridge/Validate Scene: checks the open target scene for one camera, AudioListener, XR Origin,
    /// interaction manager and EventSystem; no missing scripts; complete bindings; valid data (12 variants, exact
    /// totals and repair counts); straight horizontal span layout; and whether the next-topic scene is in Build Settings.
    /// </summary>
    public static class SkyBridgeProjectValidator
    {
        [MenuItem("Tools/Sky Bridge/Validate Scene")]
        public static void Menu()
        {
            var r = Validate(out var info);
            foreach (var i in info) Debug.Log("[Sky Bridge] " + i);
            foreach (var p in r) Debug.LogError("[Sky Bridge] validation: " + p);
            if (r.Count == 0) Debug.Log("[Sky Bridge] scene validation passed");
        }

        public static List<string> Validate(out List<string> info)
        {
            var problems = new List<string>();
            info = new List<string>();
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != SkyBridgeEditorPaths.Scene) { problems.Add("open " + SkyBridgeEditorPaths.Scene + " first"); return problems; }
            var roots = scene.GetRootGameObjects();
            if (roots.Count(r => r.name == SkyBridgeEditorPaths.RootObject) != 1) problems.Add("expected exactly one " + SkyBridgeEditorPaths.RootObject);
            T[] All<T>() where T : Component => roots.SelectMany(r => r.GetComponentsInChildren<T>(true)).ToArray();
            Count(problems, All<Camera>().Length, "Camera");
            Count(problems, All<AudioListener>().Length, "AudioListener");
            Count(problems, All<XROrigin>().Length, "XROrigin");
            Count(problems, All<XRInteractionManager>().Length, "XRInteractionManager");
            Count(problems, All<EventSystem>().Length, "EventSystem");
            int missing = 0;
            foreach (var r in roots) foreach (var t in r.GetComponentsInChildren<Transform>(true)) missing += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
            if (missing > 0) problems.Add(missing + " missing scripts");
            var bindings = All<SkyBridgeSceneBindings>();
            if (bindings.Length != 1) problems.Add("expected one SkyBridgeSceneBindings");
            else
            {
                var b = bindings[0];
                problems.AddRange(b.Validate());
                int variants = b.levels.Where(l => l != null).Sum(l => l.variants.Length);
                if (variants != 12) problems.Add(variants + " variants, expected 12");
                int[] fixes = { 2, 4, 6 }; float[] dist = { 20, 40, 60 };
                for (int i = 0; i < 3 && b.levels[i] != null; i++)
                    foreach (var v in b.levels[i].variants)
                    {
                        var segs = v.BuildSegments();
                        if (segs.Count(s => s.Missing) != fixes[i]) problems.Add(v.variantId + ": missing links " + segs.Count(s => s.Missing));
                        if (!SkyBridgeMath.NearlyEqual(segs[segs.Length - 1].xEnd, dist[i]) || !SkyBridgeMath.NearlyEqual(segs[segs.Length - 1].tEnd, b.levels[i].targetTime)) problems.Add(v.variantId + ": totals");
                        info.Add(v.variantId + ": " + string.Join(", ", segs.Select(s => SkyBridgeMath.Format(s.length) + (s.existing ? "(intact)" : ""))) + " m; ends " + SkyBridgeMath.Format(segs[segs.Length - 1].xEnd) + " m / " + SkyBridgeMath.Format(segs[segs.Length - 1].tEnd) + " s");
                    }
                foreach (var s in b.routeBuilder.pool.spans)
                    if (s != null && (Mathf.Abs(s.deck.localPosition.x) > 1e-4f || Mathf.Abs(s.deck.localRotation.eulerAngles.magnitude) > 1e-3f)) problems.Add(s.name + " is off the straight lane");
                if (b.formula != null && b.formula.choices != null && (b.formula.choices.options.Any(o => o == null) || b.formula.choices.build == null)) problems.Add("choice button missing");
                string next = b.settings.nextSceneName;
                bool inBuild = EditorBuildSettings.scenes.Any(s => s.enabled && System.IO.Path.GetFileNameWithoutExtension(s.path) == next);
                info.Add("next topic scene '" + next + "' " + (inBuild ? "is in Build Settings" : "is NOT in Build Settings (completion panel will stay up)"));
                bool selfInBuild = EditorBuildSettings.scenes.Any(s => s.enabled && s.path == SkyBridgeEditorPaths.Scene);
                info.Add(SkyBridgeEditorPaths.Scene + (selfInBuild ? " is in Build Settings" : " is NOT in Build Settings (add it to include the lesson in a player build)"));
            }
            var xrSettings = UnityEditor.XR.Management.XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Standalone);
            var loaders = xrSettings != null && xrSettings.Manager != null ? xrSettings.Manager.activeLoaders.Select(l => l.name).ToArray() : new string[0];
            info.Add("Standalone XR loaders: " + (loaders.Length > 0 ? string.Join(", ", loaders) : "none"));
            var android = UnityEditor.XR.Management.XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Android);
            var aLoaders = android != null && android.Manager != null ? android.Manager.activeLoaders.Select(l => l.name).ToArray() : new string[0];
            info.Add("Android XR loaders: " + (aLoaders.Length > 0 ? string.Join(", ", aLoaders) : "none"));
            return problems;
        }

        static void Count(List<string> problems, int n, string what)
        {
            if (n != 1) problems.Add(n + " " + what + " components, expected exactly 1");
        }
    }
}
