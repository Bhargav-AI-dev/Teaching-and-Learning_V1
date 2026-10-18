using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;

namespace TeachingAndLearning.AccelerationRetardation.EditorTools
{
    /// <summary>Content validator: scene contract, counts, missing references, performance figures, mission data and source integrity.</summary>
    public static class ArAccelerationRetardationValidator
    {
        public sealed class Report
        {
            public readonly List<string> Passed = new List<string>();
            public readonly List<string> Failed = new List<string>();
            public readonly List<string> Info = new List<string>();
            public int ActiveRenderers, MaterialCount, ActiveLights, MaxParticles, Canvases, Cameras, AudioListeners, EventSystems, MissingScripts, MissingReferences;
            public long EstimatedTriangles;
            public int SceneObjects;
            public List<ArMissionDataFactory.VariantCheck> Variants = new List<ArMissionDataFactory.VariantCheck>();
            public string SourceHashBefore, SourceHashAfter, SourceMetaHash;
            public bool Ok { get { return Failed.Count == 0; } }
            public void Check(bool condition, string name, string detail = "")
            {
                (condition ? Passed : Failed).Add(name + (string.IsNullOrEmpty(detail) ? string.Empty : " - " + detail));
            }
        }

        public static readonly string[] RequiredNodes =
        {
            "Environment", "Environment/ImportedLaunchComplex_Optimized", "Environment/ProceduralBackdrop", "Environment/LaunchZone", "Environment/LaunchZone/LaunchPadAnchor",
            "Environment/LaunchZone/LaunchRocket", "Environment/LaunchZone/LaunchFX", "Environment/LandingZone", "Environment/LandingZone/LandingPadAnchor",
            "Environment/LandingZone/LandingRocket", "Environment/LandingZone/LandingFX",
            "PlayerStation", "PlayerStation/XR Origin", "PlayerStation/XR Origin/Camera Offset", "PlayerStation/XR Origin/Camera Offset/Look Pivot (desktop)/Main Camera",
            "PlayerStation/XR Origin/Left Controller", "PlayerStation/XR Origin/Right Controller", "PlayerStation/Desktop Fallback Rig", "PlayerStation/ComfortReferenceFrame",
            "ControlConsole", "ControlConsole/ConsoleBody", "ControlConsole/VelocityDial", "ControlConsole/BrakeLever", "ControlConsole/AlignmentStick",
            "ControlConsole/ButtonRow/StartButton", "ControlConsole/ButtonRow/PauseButton", "ControlConsole/LeftProceduralHand", "ControlConsole/RightProceduralHand",
            "WorldUI", "WorldUI/TitleBoard", "WorldUI/InstructionBoard", "WorldUI/MissionHUD", "WorldUI/SpeedTimeGraph", "WorldUI/TargetBand",
            "WorldUI/ComfortPanel", "FreePlayUI/MissionCardPanel", "FreePlayUI/RescuePanel", "FreePlayUI/MessagePanel",
            "Environment/LaunchZone/TargetMarker", "Environment/LaunchZone/HoverMarker", "Systems/ExplosionFX", "Systems/PlayerLocomotion", "PlayerStation/TeleportPoints",
            "Systems", "Systems/GameBootstrap", "Systems/GameStateMachine", "Systems/LevelDirector", "Systems/SimulationClock", "Systems/RocketSimulation",
            "Systems/TelemetryRecorder", "Systems/InputRouter", "Systems/ProceduralAudio",
            "Lighting", "Lighting/DirectionalLight", "Lighting/LaunchLighting", "Lighting/LandingLighting"
        };

        /// <summary>Validates the target scene (opens it) and the generated data.</summary>
        public static Report Run()
        {
            var r = new Report();
            var scene = EditorSceneManager.OpenScene(ArEditorPaths.ScenePath, OpenSceneMode.Single);
            var root = GameObject.Find(ArAccelerationRetardationSceneBuilder.RootName);
            r.Check(root != null, "scene root exists", ArAccelerationRetardationSceneBuilder.RootName);
            if (root == null) return r;

            foreach (var n in RequiredNodes) r.Check(root.transform.Find(n) != null, "hierarchy node", n);

            // counts
            var cams = new List<Camera>(UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include));
            r.Cameras = cams.FindAll(c => c.enabled && c.gameObject.activeInHierarchy).Count;
            r.AudioListeners = new List<AudioListener>(UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include)).FindAll(a => a.enabled && a.gameObject.activeInHierarchy).Count;
            r.EventSystems = UnityEngine.Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include).Length;
            r.Check(r.Cameras == 1, "exactly one enabled camera", r.Cameras.ToString());
            r.Check(r.AudioListeners == 1, "exactly one enabled AudioListener", r.AudioListeners.ToString());
            r.Check(r.EventSystems == 1, "exactly one EventSystem", r.EventSystems.ToString());
            int xrOrigins = UnityEngine.Object.FindObjectsByType<Unity.XR.CoreUtils.XROrigin>(FindObjectsInactive.Include).Length;
            r.Check(xrOrigins == 1, "exactly one XR Origin", xrOrigins.ToString());

            // missing scripts and references
            var all = root.GetComponentsInChildren<Transform>(true);
            r.SceneObjects = all.Length;
            foreach (var t in all) r.MissingScripts += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
            r.Check(r.MissingScripts == 0, "no missing scripts", r.MissingScripts.ToString());
            var missingRefs = FindMissingReferences(root);
            r.MissingReferences = missingRefs.Count;
            foreach (var m in missingRefs) r.Failed.Add("missing reference: " + m);

            // performance figures (active state)
            var mats = new HashSet<Material>();
            foreach (var rend in root.GetComponentsInChildren<Renderer>(false))
            {
                if (!rend.enabled && !(rend is ParticleSystemRenderer)) continue;
                r.ActiveRenderers++;
                foreach (var m in rend.sharedMaterials) if (m != null) mats.Add(m);
                var mf = rend.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null) for (int s = 0; s < mf.sharedMesh.subMeshCount; s++) r.EstimatedTriangles += (long)mf.sharedMesh.GetIndexCount(s) / 3;
            }
            r.MaterialCount = mats.Count;
            foreach (var l in root.GetComponentsInChildren<Light>(false)) if (l.enabled) r.ActiveLights++;
            foreach (var ps in root.GetComponentsInChildren<ParticleSystem>(true)) r.MaxParticles += ps.main.maxParticles;
            r.Canvases = root.GetComponentsInChildren<Canvas>(true).Length;
            r.Check(r.MaxParticles <= 1300, "bounded particle budget", r.MaxParticles + " maximum active particles");
            r.Check(r.ActiveLights <= 3, "inexpensive lighting", r.ActiveLights + " active lights in the launch state");
            r.Info.Add("active renderers " + r.ActiveRenderers + ", materials " + r.MaterialCount + ", estimated triangles " + r.EstimatedTriangles + ", canvases " + r.Canvases);

            // colliders: no MeshColliders
            int meshColliders = root.GetComponentsInChildren<MeshCollider>(true).Length;
            r.Check(meshColliders == 0, "no MeshColliders", meshColliders.ToString());

            // data
            var catalog = AssetDatabase.LoadAssetAtPath<ArRocketMissionCatalog>(ArEditorPaths.CatalogAsset);
            r.Check(catalog != null && catalog.LevelCount == 3, "mission catalog has 3 levels");
            if (catalog != null)
            {
                r.Variants.Clear();
                bool ok = ArMissionDataFactory.Validate(catalog, r.Variants);
                r.Check(ok, "every authored variant is reachable and only the documented answer succeeds", r.Variants.Count + " variants simulated");
                foreach (var d in catalog.levels) r.Check(d.variants.Count >= 4, "level " + d.level + " has at least four variants", d.variants.Count.ToString());
                var l1 = catalog.GetLevel(1);
                bool l1ok = l1 != null;
                if (l1ok) foreach (var v in l1.variants) l1ok &= ArFreePlayRules.IsMultipleOf(ArFreePlayRules.L1AnswerVelocity(v.targetHeight, v.durationSeconds), 10);
                r.Check(l1ok, "Level 1 answers v = 2 h / t are multiples of 10 m/s");
                var l2 = catalog.GetLevel(2);
                bool l2ok = l2 != null;
                if (l2ok) foreach (var v in l2.variants) l2ok &= ArFreePlayRules.IsMultipleOf(ArFreePlayRules.L2AnswerVelocity(v), 10);
                r.Check(l2ok, "Level 2 answers speed = distance / time are multiples of 10 m/s");
            }
            var rescueSeedsOk = true;
            for (int seed = 1; seed <= 200 && rescueSeedsOk; seed++) { var q = ArRescueQuestionBank.Create(seed); rescueSeedsOk &= q.Options.Length == 3 && q.CorrectIndex >= 0 && q.CorrectIndex < 3 && q.Options[0] != q.Options[1] && q.Options[1] != q.Options[2] && q.Options[0] != q.Options[2]; }
            r.Check(rescueSeedsOk, "rescue questions: three distinct options and a valid correct index (200 seeds)");

            // source integrity
            string glb = ArEditorPaths.Absolute(ArEditorPaths.SourceGlb);
            if (File.Exists(glb))
            {
                r.SourceHashAfter = ArSourceAssetManifest.Sha256OfFile(glb);
                r.SourceMetaHash = ArSourceAssetManifest.Sha256OfFile(ArEditorPaths.Absolute(ArEditorPaths.SourceGlbMeta));
                r.Check(r.SourceHashAfter == ArEditorPaths.SourceGlbSha256, "model.glb byte-identical", r.SourceHashAfter);
            }
            string metaText = File.Exists(ArEditorPaths.Absolute(ArEditorPaths.SourceGlbMeta)) ? File.ReadAllText(ArEditorPaths.Absolute(ArEditorPaths.SourceGlbMeta)) : string.Empty;
            r.Check(metaText.Contains(ArEditorPaths.SourceGlbGuid), "model.glb.meta keeps its GUID");
            r.Check(AssetDatabase.AssetPathToGUID(ArEditorPaths.ScenePath) == ArEditorPaths.SceneGuid, "target scene GUID preserved", ArEditorPaths.SceneGuid);

            // build settings
            bool inSettings = false; int idx = -1, i2 = 0;
            foreach (var s in EditorBuildSettings.scenes) { if (s.path == ArEditorPaths.ScenePath) { inSettings = true; idx = i2; } i2++; }
            r.Check(inSettings && idx == EditorBuildSettings.scenes.Length - 1, "scene appended last in Build Settings", "index " + idx + " of " + EditorBuildSettings.scenes.Length);

            // next topic gateway
            var gw = root.GetComponentInChildren<ArNextTopicGateway>(true);
            r.Check(gw != null, "next-topic gateway present");
            if (gw != null) r.Info.Add("next-topic gateway: nextTopicSceneName = '" + gw.nextTopicSceneName + "' (empty: the lesson shows TOPIC COMPLETE and raises onTopicComplete)");
            return r;
        }

        static readonly HashSet<string> OptionalNullFields = new HashSet<string>
        {
            // fields that are legitimately empty in the scene
            "ArLaunchSiteView.clampGroups", "ArRocketAssetAssembly.fins", "ArMissionHudPresenter.captionText", "ArControlInputRouter.throttleLever"
        };

        /// <summary>Lists null object-reference fields on the lesson's own components (reflection over public fields).</summary>
        public static List<string> FindMissingReferences(GameObject root)
        {
            var list = new List<string>();
            foreach (var mb in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb == null) continue;
                var type = mb.GetType();
                if (type.Namespace == null || !type.Namespace.StartsWith("TeachingAndLearning.AccelerationRetardation")) continue;
                if (type == typeof(ArNextTopicGateway)) continue;
                foreach (var f in type.GetFields(BindingFlags.Public | BindingFlags.Instance))
                {
                    if (OptionalNullFields.Contains(type.Name + "." + f.Name)) continue;
                    var ft = f.FieldType;
                    if (typeof(UnityEngine.Object).IsAssignableFrom(ft))
                    {
                        var v = f.GetValue(mb) as UnityEngine.Object;
                        if (v == null && !AllowedNull(type, f)) list.Add(type.Name + "." + f.Name + " on " + PathOf(mb.transform));
                    }
                    else if (ft.IsArray && typeof(UnityEngine.Object).IsAssignableFrom(ft.GetElementType()))
                    {
                        var arr = f.GetValue(mb) as Array;
                        if (arr == null) continue;
                        for (int i = 0; i < arr.Length; i++)
                            if ((arr.GetValue(i) as UnityEngine.Object) == null) list.Add(type.Name + "." + f.Name + "[" + i + "] on " + PathOf(mb.transform));
                    }
                }
            }
            return list;
        }

        static bool AllowedNull(Type type, FieldInfo f)
        {
            // optional hooks that the builder leaves empty on purpose
            if (type == typeof(ArPushButtonInteractable) && (f.Name == "label" || f.Name == "haptics")) return false;
            if (type == typeof(ArMissionHudPresenter) && f.Name == "arrowRenderer") return false;
            if (type == typeof(ArSpeedTimeGraphPresenter) && (f.Name == "recorder")) return false;
            if (type == typeof(ArWorldSpaceBillboard) && f.Name == "target") return false;
            if (type == typeof(ArFreePlayDirector) && (f.Name == "launchSite")) return false;
            if (type == typeof(ArLeverInteractable) && f.Name == "haptics") return false;
            if (type == typeof(ArAlignmentStickInteractable) && f.Name == "haptics") return false;
            // everything else must be assigned
            return false;
        }

        static string PathOf(Transform t)
        {
            var s = t.name;
            while (t.parent != null) { t = t.parent; s = t.name + "/" + s; }
            return s;
        }
    }
}
