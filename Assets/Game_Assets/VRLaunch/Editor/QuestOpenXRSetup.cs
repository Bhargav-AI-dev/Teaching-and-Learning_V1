using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.OpenXR;

namespace TeachingAndLearning.VRLaunch.EditorTools
{
    /// <summary>
    /// Makes OpenXR use Meta Quest controllers only: the Touch / Touch Plus / Touch Pro interaction profiles (and Meta
    /// Quest Support on Android) are switched on; hand tracking, eye gaze and other vendors' controller profiles are
    /// switched off. Applied once per machine automatically, and from Tools > XR > Meta Quest Controllers.
    /// </summary>
    [InitializeOnLoad]
    public static class QuestOpenXRSetup
    {
        const string AppliedKey = "TeachingAndLearning.QuestOpenXRSetup.v1";

        static readonly string[] ControllerProfiles = { "OculusTouchControllerProfile", "MetaQuestTouchPlusControllerProfile", "MetaQuestTouchProControllerProfile" };
        static readonly string[] AndroidOnly = { "MetaQuestFeature" };
        static readonly string[] Disabled =
        {
            "HandTracking", "HandInteractionProfile", "MetaHandTrackingAim", "MicrosoftHandInteraction", "HandCommonPosesInteraction",
            "EyeGazeInteraction", "KHRSimpleControllerProfile", "HTCViveControllerProfile", "ValveIndexControllerProfile",
            "MicrosoftMotionControllerProfile", "HPReverbG2ControllerProfile",
        };

        static QuestOpenXRSetup()
        {
            if (Application.isBatchMode) return;
            // Also re-applied whenever the controller profiles are found switched off: Unity once re-saved the OpenXR settings with
            // every feature disabled, which left OpenXR with no controller devices (no controllers, no rays, no input in the headset).
            EditorApplication.delayCall += () =>
            {
                if (EditorPrefs.GetBool(AppliedKey, false) && ControllersEnabled()) return;
                Debug.Log(Apply());
                EditorPrefs.SetBool(AppliedKey, true);
            };
        }

        /// <summary>True when a Touch controller profile is on for both Standalone (Link) and Android (Quest builds).</summary>
        static bool ControllersEnabled()
        {
            foreach (var group in new[] { BuildTargetGroup.Standalone, BuildTargetGroup.Android })
            {
                var settings = OpenXRSettings.GetSettingsForBuildTargetGroup(group);
                if (settings == null) continue;
                bool any = false;
                foreach (var f in settings.GetFeatures())
                    if (f != null && f.enabled && System.Array.IndexOf(ControllerProfiles, f.GetType().Name) >= 0) { any = true; break; }
                if (!any) return false;
            }
            return true;
        }

        [MenuItem("Tools/XR/Meta Quest Controllers/Configure OpenXR (Quest controllers only)")]
        static void ApplyFromMenu() { Debug.Log(Apply()); }

        /// <summary>Applies the profile set to Android and Standalone. Returns a summary of what changed.</summary>
        public static string Apply()
        {
            var log = new StringBuilder("[VR Launch] OpenXR set to Meta Quest controllers only.");
            Configure(BuildTargetGroup.Android, true, log);
            Configure(BuildTargetGroup.Standalone, false, log);
            AssetDatabase.SaveAssets();
            return log.ToString();
        }

        static void Configure(BuildTargetGroup group, bool android, StringBuilder log)
        {
            var settings = OpenXRSettings.GetSettingsForBuildTargetGroup(group);
            if (settings == null) { log.Append("\n  ").Append(group).Append(": no OpenXR settings (enable OpenXR in Project Settings > XR Plug-in Management)."); return; }

            var on = new HashSet<string>(ControllerProfiles);
            if (android) on.UnionWith(AndroidOnly);
            var off = new HashSet<string>(Disabled);
            var changed = new List<string>();
            foreach (var feature in settings.GetFeatures())
            {
                if (feature == null) continue;
                string name = feature.GetType().Name;
                bool want;
                if (on.Contains(name)) want = true;
                else if (off.Contains(name)) want = false;
                else continue;
                if (feature.enabled == want) continue;
                feature.enabled = want;
                EditorUtility.SetDirty(feature);
                changed.Add((want ? "+" : "-") + name);
            }
            EditorUtility.SetDirty(settings);
            log.Append("\n  ").Append(group).Append(": ").Append(changed.Count == 0 ? "already set" : string.Join(", ", changed));
        }
    }
}
