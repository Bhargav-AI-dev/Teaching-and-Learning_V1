using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using P = TeachingAndLearning.NonUniformMotionVR.EditorTools.SkyBridgePrefabFactory;

namespace TeachingAndLearning.NonUniformMotionVR.EditorTools
{
    /// <summary>
    /// Tools/Sky Bridge/Build Scene: assembles the Sky Bridge lesson in Assets/Scenes/Non_Unifrom_Motion.unity.
    /// Idempotent: it removes the previous SkyBridge_Root (and the retired roller-coaster root) and builds one fresh
    /// root with Systems, Player, Environment, MeasuredRoute and WorldUI, wired explicitly through SceneBindings.
    /// Only this scene and files under the feature folder are written.
    /// </summary>
    public static class SkyBridgeSceneBuilder
    {
        /// <summary>Roots this lesson owns in the target scene (the retired roller-coaster lesson included).</summary>
        static readonly string[] OwnedRoots = { SkyBridgeEditorPaths.RootObject, "NonUniformMotionVR_Root" };

        public static readonly List<string> Report = new List<string>();

        [MenuItem("Tools/Sky Bridge/Build Scene")]
        public static void BuildMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build();
        }

        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new System.InvalidOperationException("Leave Play mode before building the scene.");
            Report.Clear();
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != SkyBridgeEditorPaths.Scene)
            {
                if (scene.isDirty) throw new System.InvalidOperationException("Save or discard changes in " + scene.path + " first.");
                scene = EditorSceneManager.OpenScene(SkyBridgeEditorPaths.Scene, OpenSceneMode.Single);
            }
            foreach (var root in scene.GetRootGameObjects())
                if (System.Array.IndexOf(OwnedRoots, root.name) >= 0) { Note("removed old root " + root.name); Object.DestroyImmediate(root); }

            var data = SkyBridgeDataFactory.Build();
            SkyBridgeMaterialFactory.Clear();
            SkyBridgeMeshFactory.Begin();

            var root0 = new GameObject(SkyBridgeEditorPaths.RootObject);
            var systems = Child("Systems", root0.transform);
            var player = Child("Player", root0.transform);
            var env = Child("Environment", root0.transform);
            var route = Child("MeasuredRoute", root0.transform);
            var worldUI = Child("WorldUI", root0.transform);

            // ---- environment
            var envRes = SkyBridgeEnvironmentBuilder.Build(env);
            Note("environment: imported models used " + envRes.importedModelsUsed);

            // ---- XR rig
            var xr = SkyBridgeXRBuilder.Build(player, systems, data.settings);

            // ---- measured route
            var cube = SkyBridgeMeshFactory.Cube();
            var lane = Child("LaneOrigin", route);
            var startAnchor = Child("StartAnchor", lane);
            var endAnchor = Child("EndAnchor", lane);
            // planks carry a black emission so each one can glow in the accent colour as it lands
            var wood = new P.WoodKit
            {
                planks = new[]
                {
                    SkyBridgeMaterialFactory.Lit("SB_PlankA", new Color(0.62f, 0.42f, 0.24f), 0.18f, Color.black),
                    SkyBridgeMaterialFactory.Lit("SB_PlankB", new Color(0.53f, 0.34f, 0.19f), 0.18f, Color.black),
                    SkyBridgeMaterialFactory.Lit("SB_PlankC", new Color(0.7f, 0.5f, 0.3f), 0.18f, Color.black),
                },
                beam = SkyBridgeMaterialFactory.Lit("SB_Beam", new Color(0.33f, 0.21f, 0.12f), 0.15f),
                rope = SkyBridgeMaterialFactory.Lit("SB_Rope", new Color(0.8f, 0.68f, 0.46f), 0.1f),
                post = SkyBridgeMaterialFactory.Lit("SB_Post", new Color(0.42f, 0.27f, 0.15f), 0.15f),
                cap = SkyBridgeMaterialFactory.Lit("SB_PostCap", new Color(0.25f, 0.85f, 1f), 0.5f, new Color(0.25f, 0.85f, 1f) * 2.6f),
                ghost = SkyBridgeMaterialFactory.Transparent("SB_GhostDeck", new Color(0.25f, 0.85f, 1f, 0.2f), new Color(0.25f, 0.85f, 1f)),
                lantern = SkyBridgeMeshFactory.Sphere(),
            };
            var accentMat = SkyBridgeMaterialFactory.Lit("SB_GapOutline", new Color(0.25f, 0.85f, 1f), 0.5f, new Color(0.25f, 0.85f, 1f) * 2.2f);
            var seamMat = SkyBridgeMaterialFactory.Lit("SB_Seam", new Color(0.95f, 0.8f, 0.4f), 0.4f, new Color(0.6f, 0.45f, 0.15f));
            var pool = P.Spans(lane, cube, wood, accentMat, seamMat);
            var fragments = P.Fragments(route, cube, SkyBridgeMaterialFactory.Lit("SB_Splinter", new Color(0.66f, 0.46f, 0.27f), 0.15f), 32);
            var sparks = P.BuildSparks(route, SkyBridgeMaterialFactory.Particle("SB_Spark", Color.white));
            var ghostMat = SkyBridgeMaterialFactory.Lit("SB_Ghost", new Color(1f, 0.85f, 0.4f), 0.6f, new Color(1f, 0.75f, 0.25f) * 2.5f);
            var tickMat = SkyBridgeMaterialFactory.Lit("SB_Tick", new Color(1f, 0.92f, 0.6f), 0.4f, new Color(1f, 0.8f, 0.3f) * 1.5f);
            var replay = P.Replay(route, lane, SkyBridgeMeshFactory.Sphere(), cube, ghostMat, tickMat);
            var marker = P.MeshObject("ComfortRouteMarker", route, SkyBridgeMeshFactory.Sphere(), ghostMat, Vector3.zero, Vector3.one * 0.35f, false);
            marker.SetActive(false);

            var routeBuilder = route.gameObject.AddComponent<SkyBridgeRouteBuilder>();
            routeBuilder.laneOrigin = lane;
            routeBuilder.pool = pool;
            routeBuilder.startAnchor = startAnchor;
            routeBuilder.endAnchor = endAnchor;
            routeBuilder.goalIsland = envRes.goalIsland;
            routeBuilder.accentRenderers = envRes.accentRenderers.ToArray();
            var collapse = route.gameObject.AddComponent<SkyBridgeCollapseController>();
            collapse.pool = pool;
            collapse.fragments = fragments;
            collapse.laneOrigin = lane;

            // ---- world UI
            SkyBridgeUIFactory.Init(xr.camera, SkyBridgeMaterialFactory.RoundedSprite(), SkyBridgeMaterialFactory.HeartSprite());
            var hud = SkyBridgeUIFactory.HUD(worldUI);
            var message = SkyBridgeUIFactory.Message(worldUI);
            var briefing = SkyBridgeUIFactory.Briefing(worldUI);
            var formula = SkyBridgeUIFactory.Formula(worldUI);
            var complete = SkyBridgeUIFactory.LevelComplete(worldUI);
            var failure = SkyBridgeUIFactory.Failure(worldUI);
            var question = SkyBridgeUIFactory.Question(worldUI);
            var quiz = SkyBridgeUIFactory.Quiz(worldUI);
            var pause = SkyBridgeUIFactory.Pause(worldUI);

            // ---- systems
            var traversal = Add<SkyBridgeGuidedTraversal>(systems, "GuidedTraversal");
            traversal.laneOrigin = lane;
            traversal.body = xr.origin.transform;
            traversal.followers = new[] { worldUI };
            traversal.marker = marker.transform;
            var comfort = Add<SkyBridgeComfortController>(systems, "Comfort");
            comfort.head = xr.camera.transform;
            comfort.body = xr.origin.transform;
            comfort.fade = xr.fade;
            comfort.vignette = xr.vignette;
            var haptics = Add<SkyBridgeHaptics>(systems, "Haptics");
            var audioGo = Child("Audio", systems).gameObject;
            var source = audioGo.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            var audioFx = audioGo.AddComponent<SkyBridgeAudio>();
            audioFx.source = source;
            audioFx.key = SkyBridgeAssetCatalog.Clip("click_001.ogg");
            audioFx.confirm = SkyBridgeAssetCatalog.Clip("confirmation_001.ogg");
            audioFx.success = SkyBridgeAssetCatalog.Clip("confirmation_002.ogg");
            audioFx.error = SkyBridgeAssetCatalog.Clip("error_004.ogg");
            audioFx.lifeEarned = SkyBridgeAssetCatalog.Clip("maximize_006.ogg");
            var fallGo = Child("FallEffects", systems).gameObject;
            var wind = fallGo.AddComponent<AudioSource>();
            wind.playOnAwake = false;
            wind.loop = true;
            wind.spatialBlend = 0f;
            var fallFx = fallGo.AddComponent<SkyBridgeFallEffects>();
            fallFx.wind = wind;
            fallFx.streaks = P.FallStreaks(xr.camera.transform, SkyBridgeMaterialFactory.Particle("SB_Streak", new Color(1f, 1f, 1f, 0.7f)));
            var input = Add<SkyBridgeInputRouter>(systems, "InputRouter");
            input.sources = new MonoBehaviour[] { xr.xrInput, xr.desktopInput };
            var next = Add<SkyBridgeNextTopicRouter>(systems, "NextTopicRouter");
            var director = Add<SkyBridgeLevelDirector>(systems, "LevelDirector");
            director.routeBuilder = routeBuilder;
            director.collapse = collapse;

            var bindings = Add<SkyBridgeSceneBindings>(systems, "SceneBindings");
            bindings.settings = data.settings;
            bindings.levels = data.levels;
            bindings.recoveryQuestions = data.recovery.ToArray();
            bindings.finalQuestions = data.final;
            bindings.director = director;
            bindings.routeBuilder = routeBuilder;
            bindings.collapse = collapse;
            bindings.traversal = traversal;
            bindings.comfort = comfort;
            bindings.haptics = haptics;
            bindings.audioFx = audioFx;
            bindings.replay = replay;
            bindings.input = input;
            bindings.nextTopic = next;
            bindings.portalGlow = envRes.portalGlow;
            bindings.fallFx = fallFx;
            bindings.buildSparks = sparks;
            bindings.hud = hud;
            bindings.message = message;
            bindings.briefing = briefing;
            bindings.formula = formula;
            bindings.levelComplete = complete;
            bindings.failure = failure;
            bindings.question = question;
            bindings.quiz = quiz;
            bindings.pause = pause;

            var flow = Add<SkyBridgeGameFlow>(systems, "GameFlow");
            flow.bindings = bindings;
            var boot = Add<SkyBridgeBootstrap>(systems, "Bootstrap");
            boot.bindings = bindings;
            boot.flow = flow;

            // a first, valid layout so the scene view shows the Level 1 canonical bridge
            routeBuilder.Apply(data.levels[0].variants[0].BuildSegments(), data.levels[0].fixCount, data.levels[0].variants[0].accent);

            SkyBridgeMeshFactory.End();
            var problems = bindings.Validate();
            foreach (var p in problems) Note("BINDING PROBLEM: " + p);
            foreach (var line in SkyBridgeAssetCatalog.Report()) Note("third-party " + line);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            WriteReport();
            Debug.Log("[Sky Bridge] scene built: " + SkyBridgeEditorPaths.Scene + (problems.Count == 0 ? " (bindings valid)" : " (" + problems.Count + " binding problems)"));
        }

        static Transform Child(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        static T Add<T>(Transform parent, string name) where T : Component
        {
            return Child(name, parent).gameObject.AddComponent<T>();
        }

        static void Note(string s) => Report.Add(s);

        static void WriteReport()
        {
            SkyBridgeEditorPaths.Ensure(SkyBridgeEditorPaths.Reports);
            var sb = new StringBuilder("# Sky Bridge scene build\n\n");
            sb.Append("- Unity ").Append(Application.unityVersion).Append('\n');
            foreach (var r in Report) sb.Append("- ").Append(r).Append('\n');
            File.WriteAllText(SkyBridgeEditorPaths.Reports + "/SB_BuildReport.md", sb.ToString());
            AssetDatabase.ImportAsset(SkyBridgeEditorPaths.Reports + "/SB_BuildReport.md");
        }
    }
}
