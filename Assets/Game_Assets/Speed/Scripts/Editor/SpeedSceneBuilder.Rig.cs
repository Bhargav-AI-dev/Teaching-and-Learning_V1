// SpeedSceneBuilder.Rig: the XR Origin (XR Rig) prefab instance from the XRI 3.5.1 Starter Assets with overrides on the
// instance only (locomotion and teleport off, controller models hidden, procedural gloves attached), the DesktopRig
// (reference-pose camera + mouse hand + gloves), the disabled ReferenceCamera, EventSystem/XRUIInputModule, the
// PlatformModeSwitcher, and finally the GameManager wiring.
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace SpeedParcelSort.Editor
{
    public static partial class SpeedSceneBuilder
    {
        static ScreenFader AddFader(Camera cam)
        {
            var q = MeshGO("Fader", cam.transform, Quad, new[] { M("Fader") }, new Vector3(0f, 0f, cam.nearClipPlane + 0.02f), Quaternion.identity, new Vector3(0.4f, 0.4f, 1f), false);
            q.receiveShadows = false;
            q.enabled = false;
            var f = q.gameObject.AddComponent<ScreenFader>();
            f.quad = q;
            return f;
        }

        public const string HandDir = "Assets/Game_Assets/Speed/Models/Hands/";

        static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name) return t;
            for (int i = 0; i < t.childCount; i++) { var r = FindDeep(t.GetChild(i), name); if (r) return r; }
            return null;
        }

        /// <summary>
        /// VR hand from the Unity XR Hands sample meshes (skinned, OpenXR joint names). The model is aligned so its
        /// fingers point along the root's +Z with the back of the hand up (+Y) and the palm at the root origin, and
        /// each finger bone gets a curl axis that bends it toward the palm.
        /// </summary>
        const string Quest2Dir = "Assets/Game_Assets/VRLaunch/Quest2/";

        /// <summary>Puts the Quest 2 controller model on an XR controller (on its grip pose) and switches off the rig's
        /// generic controller and hand models.</summary>
        public static void AddQuestController(Transform controller, bool left)
        {
            if (controller == null) return;
            foreach (var t in controller.GetComponentsInChildren<Transform>(true))
            {
                if (t == null || t == controller) continue;   // (children of a model removed above are gone too)
                string n = t.name;
                if (n == "Hand_L" || n == "Hand_R" || n == "Quest 2 Controller") { Object.DestroyImmediate(t.gameObject); continue; }
                if (n.EndsWith("Controller Visual") || n == "LeftHand" || n == "RightHand") t.gameObject.SetActive(false);
            }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Quest2Dir + (left ? "Quest 2 Controller Left.prefab" : "Quest 2 Controller Right.prefab"));
            if (prefab == null) { Note("Quest 2 controller prefab NOT FOUND in " + Quest2Dir); return; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, controller);
            go.name = "Quest 2 Controller";
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.AddComponent<GripPoseVisual>().left = left;
        }

        static GloveHandPose BuildGlove(string name, Transform parent, bool left, float s)
        {
            var root = GO(name, parent, Vector3.zero).transform;
            var shake = GO("Shake", root, Vector3.zero).transform;
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(HandDir + (left ? "LeftHand.fbx" : "RightHand.fbx"));
            var model = (GameObject)PrefabUtility.InstantiatePrefab(asset, shake);
            model.name = left ? "LeftHand" : "RightHand";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one;
            string p = left ? "L_" : "R_";
            System.Func<string, Transform> bone = n => FindDeep(model.transform, p + n);
            Transform wrist = bone("Wrist"), idx = bone("IndexProximal"), lit = bone("LittleProximal"), mid = bone("MiddleProximal"), palm = bone("Palm") ?? bone("Wrist");
            var pose = root.gameObject.AddComponent<GloveHandPose>();
            pose.shakeRoot = shake;
            if (wrist == null || idx == null || lit == null || mid == null) { Note("hand model bones not found for " + name); return pose; }

            Vector3 fwd = (mid.position - wrist.position).normalized;
            Vector3 back = Vector3.Cross(idx.position - wrist.position, lit.position - wrist.position).normalized;
            if (left) back = -back;
            Quaternion frameLocal = Quaternion.Inverse(shake.rotation) * Quaternion.LookRotation(fwd, back);
            model.transform.localRotation = Quaternion.Inverse(frameLocal);
            model.transform.localPosition -= shake.InverseTransformPoint(palm.position);

            Vector3 palmN = shake.TransformDirection(Vector3.down);
            string[] fingers = { "Thumb", "Index", "Middle", "Ring", "Little" };
            pose.bones = new Transform[15];
            pose.axes = new Vector3[15];
            for (int f = 0; f < 5; f++)
            {
                string[] seg = f == 0 ? new[] { "Metacarpal", "Proximal", "Distal" } : new[] { "Proximal", "Intermediate", "Distal" };
                for (int j = 0; j < 3; j++)
                {
                    var b = bone(fingers[f] + seg[j]);
                    var c = j < 2 ? bone(fingers[f] + seg[j + 1]) : bone(fingers[f] + "Tip");
                    if (b == null || c == null) continue;
                    Vector3 dir = (c.position - b.position).normalized;
                    Vector3 axis = Vector3.Cross(dir, palmN);
                    if (axis.sqrMagnitude < 1e-6f) axis = shake.right;
                    axis.Normalize();
                    if (Vector3.Dot(Quaternion.AngleAxis(30f, axis) * dir, palmN) < Vector3.Dot(dir, palmN)) axis = -axis;
                    pose.bones[f * 3 + j] = b;
                    pose.axes[f * 3 + j] = b.InverseTransformDirection(axis);
                }
            }
            foreach (var smr in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                smr.sharedMaterial = M("Hand");
                smr.updateWhenOffscreen = true;
                smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            root.localScale = Vector3.one * s;
            return pose;
        }
        static void BuildRigs(SceneRefs r)
        {
            var rigs = GO("Rigs", null, Vector3.zero).transform;
            GO("XR Interaction Manager", rigs, Vector3.zero).AddComponent<XRInteractionManager>();
            var es = GO("EventSystem", rigs, Vector3.zero);
            es.AddComponent<EventSystem>();
            var ui = es.AddComponent<XRUIInputModule>();
            ui.enableXRInput = true;
            ui.enableMouseInput = false;      // desktop clicks go through the mouse hand only (no double press)
            ui.enableTouchInput = false;
            ui.enableGamepadInput = false;
            ui.enableJoystickInput = false;

            // ---- XR Origin prefab instance (overrides on the instance only) ----
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RigPath);
            var xr = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            xr.transform.SetParent(rigs, false);
            xr.transform.position = new Vector3(0f, 0f, -0.15f);
            xr.transform.rotation = Quaternion.identity;
            int off = 0;
            foreach (var t in xr.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name;
                if (n == "Climb" || n == "Climb Teleport" || n == "Grab Move" || n == "Jump" || n == "XR Controller Left" || n == "XR Controller Right")
                {
                    if (t.gameObject.activeSelf) { t.gameObject.SetActive(false); off++; }
                }
            }
            Note("XR rig: locomotion (move, turn, teleport, gravity) kept so the player can travel the room; " + off + " objects disabled on the instance (climb, grab move, jump, controller models)");
            r.xrCamera = xr.GetComponentInChildren<Camera>(true);
            r.xrCamera.nearClipPlane = 0.03f;
            r.xrCamera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            var faderXR = AddFader(r.xrCamera);

            Transform leftC = null, rightC = null;
            foreach (var t in xr.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Left Controller") leftC = t;
                if (t.name == "Right Controller") rightC = t;
            }
            var xrHand = GO("XRHandInput", rigs, Vector3.zero).AddComponent<XRHandInput>();
            if (leftC) xrHand.left = leftC.GetComponentInChildren<NearFarInteractor>(true);
            if (rightC) xrHand.right = rightC.GetComponentInChildren<NearFarInteractor>(true);
            // VR shows Meta Quest 2 controllers only: no hands or gloves on the XR controllers
            AddQuestController(leftC, true);
            AddQuestController(rightC, false);
            Note("XR controllers found: left " + (leftC != null) + " right " + (rightC != null) + ", NearFar " + (xrHand.left != null) + "/" + (xrHand.right != null));
            r.xrHand = xrHand;
            r.xrOrigin = xr;
            // VR first: the PlatformModeSwitcher chooses headset / simulator / desktop at runtime.

            // ---- desktop rig ----
            var dr = GO("DesktopRig", rigs, new Vector3(Eye.x, 0f, Eye.z));
            var cc = dr.AddComponent<CharacterController>();
            cc.height = 1.7f; cc.radius = 0.12f; cc.center = new Vector3(0f, 0.86f, 0f); cc.stepOffset = 0.25f; cc.skinWidth = 0.02f;
            var camGo = GO("DesktopCamera", dr.transform, new Vector3(0f, Eye.y, 0f), Quaternion.Euler(EyePitch, 0f, 0f));
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = EyeFov;
            cam.nearClipPlane = 0.03f;
            cam.farClipPlane = 80f;
            cam.clearFlags = RenderSettings.skybox != null ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
            cam.backgroundColor = SpeedTheme.Hex(0xDCE8F7);
            var cd = cam.GetUniversalAdditionalCameraData();
            cd.renderPostProcessing = true;
            cd.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            camGo.AddComponent<AudioListener>();
            var faderDesk = AddFader(cam);
            r.desktopCamera = cam;
            var rig = dr.AddComponent<DesktopRig>();
            rig.cam = cam;
            rig.eye = Eye;
            rig.fieldOfView = EyeFov;
            rig.defaultLookDown = EyePitch;
            var mh = dr.AddComponent<MouseHandInput>();
            mh.cam = cam;
            mh.pool = r.pool;
            mh.reachZ = new Vector2(0.2f, 3.2f);
            var gR = BuildGlove("Hand_R", dr.transform, false, 1.4f);
            var gL = BuildGlove("Hand_L", dr.transform, true, 1.4f);
            gR.transform.position = new Vector3(0.25f, 1.15f, 0.7f);
            mh.rightGlove = gR.transform; mh.rightPose = gR;
            mh.leftGlove = gL.transform; mh.leftPose = gL;
            rig.hand = mh;
            r.mouseHand = mh;
            r.desktopRig = dr;
            r.faders = new[] { faderDesk, faderXR };

            // ---- reference camera (validator only) ----
            var rc = GO("ReferenceCamera", rigs, Eye, Quaternion.Euler(EyePitch, 0f, 0f)).AddComponent<Camera>();
            rc.fieldOfView = EyeFov;
            rc.nearClipPlane = 0.03f;
            rc.farClipPlane = 80f;
            rc.clearFlags = RenderSettings.skybox != null ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
            rc.backgroundColor = SpeedTheme.Hex(0xDCE8F7);
            rc.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            rc.enabled = false;
            r.referenceCamera = rc;

            var sw = GO("PlatformModeSwitcher", rigs, Vector3.zero).AddComponent<PlatformModeSwitcher>();
            var simAsset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Samples/XR Interaction Toolkit/3.5.1/XR Device Simulator/XR Device Simulator.prefab");
            if (simAsset != null)
            {
                var sim = (GameObject)PrefabUtility.InstantiatePrefab(simAsset);
                sim.transform.SetParent(rigs, false);
                sim.SetActive(false);
                sw.simulator = sim;
            }
            Note("XR Device Simulator: " + (simAsset != null ? "added (used when no headset is connected)" : "NOT FOUND"));
            sw.mode = PlatformModeSwitcher.Mode.Auto;   // headset when one is connected, otherwise simulator / mouse
            sw.xrOrigin = xr; sw.desktopRig = dr; sw.xrCamera = r.xrCamera; sw.desktopCamera = cam; sw.xrInput = xrHand; sw.mouseInput = mh;
            Note("rigs built");
        }

        static void WireGame(SceneRefs r)
        {
            var game = GO("Game", null, Vector3.zero);
            var gm = game.AddComponent<GameManager>();
            var dir = game.AddComponent<LevelDirector>();
            var sr = game.AddComponent<SortingRound>();
            var fq = game.AddComponent<FinalQuiz>();
            var tut = game.AddComponent<TutorialController>();
            var sp = game.AddComponent<ParcelSpawner>();
            var au = game.AddComponent<AudioService>();
            var bot = game.AddComponent<AutoPlayer>();

            gm.theme = theme; gm.levels = r.levels;
            gm.director = dir; gm.sorting = sr; gm.quiz = fq; fq.gm = gm; gm.tutorial = tut; gm.spawner = sp; gm.pool = r.pool;
            gm.beltCenter = r.beltCenter; gm.beltLeft = r.beltLeft; gm.beltRight = r.beltRight;
            gm.stationRoot = r.station;
            gm.startButton = r.startButton; gm.restartButton = r.restartButton;
            gm.speedPanel = r.speedPanel; gm.beltSelector = r.beltSelector; gm.header = r.header; gm.timer = r.timer; gm.score = r.score;
            gm.questions = r.questions; gm.results = r.results; gm.guide = r.guide; gm.welcome = r.welcome; gm.countdownText = r.countdown;
            gm.desktopCamera = r.desktopCamera; gm.xrCamera = r.xrCamera; gm.mouseHand = r.mouseHand;
            gm.modeSwitcher = Object.FindAnyObjectByType<PlatformModeSwitcher>(FindObjectsInactive.Include);

            dir.beltCenter = r.beltCenterRoot; dir.beltLeft = r.beltLeftRoot; dir.beltRight = r.beltRightRoot; dir.divider = r.divider;
            dir.markers = r.markers; dir.binsLevel1 = r.binsL1; dir.binsLevel2 = r.binsL2; dir.binsLevel3 = r.binsL3; dir.practice = r.practice; dir.pedestalSpeedKeys = r.pedestalKeys;
            dir.speedBar = r.speedBarRoot; dir.beltSelector = r.selectorRoot; dir.header = r.headerRoot; dir.timer = r.timerRoot; dir.score = r.scoreRoot;
            dir.question = r.questionRoot; dir.results = r.resultsRoot; dir.welcome = r.welcomeRoot; dir.guide = r.guideRoot; dir.help = r.help; dir.countdown = r.countdownRoot;
            dir.faders = r.faders;

            sr.gm = gm;
            tut.gm = gm; tut.practiceSpot = r.practiceSpot; tut.practiceBin = r.practiceBin;
            bot.gm = gm; bot.hand = r.mouseHand; bot.playOnStart = false;

            au.click = SpeedAudioGen.Load("click"); au.chime = SpeedAudioGen.Load("chime"); au.buzz = SpeedAudioGen.Load("buzz");
            au.whoosh = SpeedAudioGen.Load("whoosh"); au.countdown = SpeedAudioGen.Load("countdown"); au.go = SpeedAudioGen.Load("go");
            au.fanfare = SpeedAudioGen.Load("fanfare"); au.missed = SpeedAudioGen.Load("missed"); au.deny = SpeedAudioGen.Load("deny"); au.blip = SpeedAudioGen.Load("blip");
            au.ui = game.AddComponent<AudioSource>();
            au.ui.playOnAwake = false; au.ui.spatialBlend = 0f;
            au.spatial = new AudioSource[4];
            for (int i = 0; i < 4; i++)
            {
                var s = GO("Spatial_" + i, game.transform, Vector3.zero).AddComponent<AudioSource>();
                s.playOnAwake = false; s.spatialBlend = 1f; s.minDistance = 0.8f; s.maxDistance = 12f;
                au.spatial[i] = s;
            }

            UnityEventTools.AddPersistentListener(r.controlButtons[0].onPress, gm.PressStart);
            UnityEventTools.AddPersistentListener(r.controlButtons[1].onPress, gm.RestartLevel);
            UnityEventTools.AddPersistentListener(r.controlButtons[2].onPress, gm.GoMenu);

            // edit-mode default: the Level 1 composition
            dir.Station(1, false, false);
            dir.Panels(true, false, true, true, true, false, false, false);
            r.header.Show("LEVEL 1", r.levels[0].themeColor, r.levels[0].themeDark, r.levels[0].title, r.levels[0].body, HeaderIcon.Magnifier);
            r.speedPanel.Configure(LevelRules.SpeedLabels(1), LevelRules.SpeedsMps(1));
            r.speedPanel.Show(0.4f, false, false);
            Note("game wired");
        }
    }
}