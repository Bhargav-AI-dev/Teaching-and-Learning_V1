using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace DistanceDisplacement.NumberSmash.Editor
{
    public static partial class NSSceneBuilder
    {
        static readonly Color PanelNavy = new Color(0.067f, 0.118f, 0.212f, 0.95f);
        static readonly Color PanelNavySoft = new Color(0.094f, 0.165f, 0.278f, 0.96f);
        static readonly Color FieldDark = new Color(0.047f, 0.086f, 0.16f, 1f);
        static readonly Color ButtonNormal = new Color(0.137f, 0.243f, 0.380f, 1f);
        static readonly Color ButtonHover = new Color(0.20f, 0.42f, 0.58f, 1f);
        static readonly Color ButtonPressed = new Color(0.30f, 0.75f, 0.90f, 1f);
        static readonly Color SubmitGreen = new Color(0.17f, 0.47f, 0.35f, 1f);

        static Camera uiCamera;
        /// <summary>World size of one canvas pixel: 1 mm for head-near panels, bigger on the kiosk (read from ~2 m).</summary>
        static float canvasScale = 0.001f;
        const float KioskScale = 0.0016f;
        /// <summary>Centre height of every kiosk card (mission card, question panel): comfortable standing eye line.</summary>
        public const float KioskCentreY = 1.4f;

        static void BuildUi(SceneRefs r)
        {
            uiCamera = r.eye;
            var group = Child(r.ui, "UI group (lazy follow)");
            r.uiFollow = group.gameObject.AddComponent<NSLazyFollow>();
            r.uiFollow.head = r.eye.transform;
            r.uiFollow.heightOffset = -0.05f;

            // head-following group: only the HUD and the pause menu
            BuildHud(r, group);
            BuildPause(r, group);

            // the world-fixed question kiosk: stand + board carrying the mission card and the question panel
            var kioskGo = new GameObject("NS Question Kiosk");
            kioskGo.transform.SetParent(r.ui, false);
            var kiosk = kioskGo.AddComponent<NSKiosk>();
            var kroot = Child(kioskGo.transform, "Kiosk (stand + board)");
            kiosk.root = kroot;
            MeshObject("Base", kroot, art.kioskBase, art.rail, true, false);
            var post = MeshObject("Post", kroot, art.kioskPost, art.stand, true, false);
            post.transform.localPosition = new Vector3(0f, 0.45f, 0.08f);
            post.transform.localScale = new Vector3(1f, 0.9f, 1f);
            canvasScale = KioskScale;
            BuildMission(r, kroot);
            BuildDialog(r, kroot);
            kiosk.missionCanvas = r.mission.GetComponent<Canvas>();
            kiosk.dialog = r.dialog;
            canvasScale = 0.001f;
            BuildInstructionPopup(r);
            kiosk.popup = r.instructions;
            r.kiosk = kiosk;
            kroot.position = NSKiosk.PositionFor(0.0, 1, kiosk.ahead, kiosk.inward, 0f);
            var face = kroot.position; face.y = 0f;
            kroot.rotation = Quaternion.LookRotation(face.normalized, Vector3.up);

            // big orange odometer above the left fist
            var leftController = r.leftSensor != null ? r.leftSensor.transform.parent : null;
            if (leftController != null)
            {
                var wristGo = new GameObject("NS Wrist Odometer");
                wristGo.transform.SetParent(leftController, false);
                wristGo.transform.localPosition = new Vector3(0f, 0.12f, -0.04f);
                var wrist = wristGo.AddComponent<NSWristDisplay>();
                wrist.odometerText = Text3D(wristGo.transform, "Odometer", "ODOMETER", Vector3.zero, new Vector2(0.4f, 0.15f), 0.45f, NSPalette.DistanceOrange);
                wrist.hintText = Text3D(wristGo.transform, "Hint", "", new Vector3(0f, 0.1f, 0f), new Vector2(0.5f, 0.1f), 0.22f, Color.white, false);
                wrist.hintText.textWrappingMode = TextWrappingModes.Normal;
                wrist.hintText.gameObject.SetActive(false);
                wrist.viewer = r.eye.transform;
                r.wrist = wrist;
            }

            // confetti for level complete
            var confGo = new GameObject("NS Confetti");
            confGo.transform.SetParent(r.systems, false);
            var ps = confGo.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 4.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.1f);
            main.gravityModifier = 0.35f;
            main.maxParticles = 400;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.45f, 0.75f), 0f), new GradientColorKey(new Color(1f, 0.9f, 0.4f), 0.33f),
                                 new GradientColorKey(new Color(0.35f, 1f, 0.9f), 0.66f), new GradientColorKey(new Color(0.7f, 0.55f, 1f), 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            main.startColor = new ParticleSystem.MinMaxGradient(grad) { mode = ParticleSystemGradientMode.RandomColor };
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.4f;
            var colLife = ps.colorOverLifetime;
            colLife.enabled = true;
            var fadeOut = new Gradient();
            fadeOut.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            colLife.color = new ParticleSystem.MinMaxGradient(fadeOut);
            var psr = confGo.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = art.confetti;
            psr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var conf = confGo.AddComponent<NSConfetti>();
            conf.system = ps;
            r.confetti = conf;

            // permanent How-to-play / current-task board (its canvas is generated at runtime)
            var boardGo = new GameObject("NS How To Play Board");
            boardGo.transform.SetParent(r.ui, false);
            r.infoBoard = boardGo.AddComponent<NSInfoBoard>();
            r.infoBoard.PlaceDefault();
            r.infoBoard.eventCamera = r.eye;
            r.uiFollow.minEyeHeight = 1.2f;
            r.uiFollow.floorY = 0f;
            BuildMascot(r, boardGo.transform);
        }

        // ------------------------------------------------------------------ uGUI helpers
        static RectTransform WorldCanvas(string name, Transform parent, Vector2 size, Vector3 localPos, Vector3 euler)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(TrackedDeviceGraphicRaycaster));
            go.layer = UiLayer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.sizeDelta = size;
            rt.localPosition = localPos;
            rt.localRotation = Quaternion.Euler(euler);
            rt.localScale = Vector3.one * canvasScale;
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = uiCamera;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.dynamicPixelsPerUnit = 3f;
            scaler.referencePixelsPerUnit = 100f;
            return rt;
        }

        static RectTransform UiRect(Transform parent, string name, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = UiLayer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        static Image Panel(Transform parent, string name, Vector2 pos, Vector2 size, Color color, bool raycast = false)
        {
            var rt = UiRect(parent, name, pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = art.rounded;
            img.type = Image.Type.Sliced;
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        static TextMeshProUGUI Label(Transform parent, string name, string text, Vector2 pos, Vector2 size, float fontSize, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.Center, bool bold = false, bool autoSize = false)
        {
            var rt = UiRect(parent, name, pos, size);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = font;
            t.text = text;
            t.fontSize = fontSize;
            t.color = color;
            t.alignment = align;
            t.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.overflowMode = TextOverflowModes.Truncate;
            t.raycastTarget = false;
            t.richText = true;
            if (autoSize) { t.enableAutoSizing = true; t.fontSizeMin = fontSize * 0.55f; t.fontSizeMax = fontSize; }
            return t;
        }

        static Button MakeButton(Transform parent, string name, string caption, Vector2 pos, Vector2 size, float fontSize, Color? normal = null)
        {
            var img = Panel(parent, name, pos, size, Color.white, true);
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var c = b.colors;
            c.normalColor = normal ?? ButtonNormal;
            c.highlightedColor = ButtonHover;
            c.pressedColor = ButtonPressed;
            c.selectedColor = normal ?? ButtonNormal;
            c.disabledColor = new Color(0.25f, 0.28f, 0.33f, 0.6f);
            c.colorMultiplier = 1f;
            c.fadeDuration = 0.06f;
            b.colors = c;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            Label(img.transform, "Label", caption, Vector2.zero, size - new Vector2(16f, 6f), fontSize, Color.white, TextAlignmentOptions.Center, true, true);
            return b;
        }

        // ------------------------------------------------------------------ HUD
        /// <summary>World size of one HUD pixel: the 760 px HUD is 46 cm wide, about 35 degrees below the gaze line.</summary>
        public const float HudScale = 0.0006f;

        static void BuildHud(SceneRefs r, Transform group)
        {
            // three self-explanatory lines, visible while walking: odometer, blue arrow, task. A hint strip appears
            // under it only while a hint is showing.
            var canvas = WorldCanvas("HUD (small, lower edge)", group, new Vector2(760f, 170f), new Vector3(0f, -0.52f, 0.85f), new Vector3(42f, 0f, 0f));
            canvas.localScale = Vector3.one * HudScale;
            var hud = canvas.gameObject.AddComponent<NSHUD>();
            var bg = Panel(canvas, "Panel", Vector2.zero, new Vector2(760f, 170f), PanelNavy);
            hud.root = bg.gameObject;
            var t = bg.transform;
            hud.distanceText = Label(t, "Distance", "Odometer (distance): 0 m", new Vector2(0f, 50f), new Vector2(720f, 46f), 34f, NSPalette.DistanceOrange, TextAlignmentOptions.Left, true, true);
            hud.displacementText = Label(t, "Displacement", "Blue arrow (displacement): 0 m", new Vector2(0f, 2f), new Vector2(720f, 46f), 34f, NSPalette.DisplacementBlue, TextAlignmentOptions.Left, true, true);
            hud.taskText = Label(t, "Task", "", new Vector2(0f, -50f), new Vector2(720f, 44f), 32f, NSPalette.NextGold, TextAlignmentOptions.Left, true, true);
            var hintBack = Panel(canvas, "Hint strip", new Vector2(0f, -125f), new Vector2(760f, 70f), PanelNavy);
            hud.hintText = Label(hintBack.transform, "Hint", "", Vector2.zero, new Vector2(740f, 66f), 28f, NSPalette.NextGold, TextAlignmentOptions.Center, true, true);
            hud.hintRoot = hintBack.gameObject;
            hintBack.gameObject.SetActive(false);
            r.hud = hud;
        }

        // ------------------------------------------------------------------ mission banner
        static void BuildMission(SceneRefs r, Transform group)
        {
            var canvas = WorldCanvas("Mission card (current task)", group, new Vector2(900f, 250f), new Vector3(0f, KioskCentreY, 0.01f), Vector3.zero);
            var mission = canvas.gameObject.AddComponent<NSMissionPanel>();
            var bg = Panel(canvas, "Panel", Vector2.zero, new Vector2(900f, 250f), PanelNavy);
            mission.root = bg.gameObject;
            var t = bg.transform;
            Panel(t, "Accent", new Vector2(0f, 115f), new Vector2(880f, 6f), NSPalette.Purple);
            mission.titleText = Label(t, "Title", "NUMBER SMASH VR", new Vector2(0f, 82f), new Vector2(860f, 52f), 42f, NSPalette.NextGold, TextAlignmentOptions.Center, true, true);
            mission.missionText = Label(t, "Mission", "", new Vector2(0f, 20f), new Vector2(860f, 80f), 36f, Color.white, TextAlignmentOptions.Center, false, true);
            mission.checklistText = Label(t, "Checklist", "", new Vector2(0f, -50f), new Vector2(860f, 40f), 30f, NSPalette.TextSoft, TextAlignmentOptions.Center, true, true);
            mission.hintText = Label(t, "Hint", "", new Vector2(0f, -78f), new Vector2(860f, 62f), 26f, NSPalette.NextGold, TextAlignmentOptions.Center, true, true);
            mission.hintText.gameObject.SetActive(false);
            r.mission = mission;
        }

        // ------------------------------------------------------------------ question panel
        /// <summary>The multiple-choice question panel on the kiosk: big prompt, up to four big ray/poke buttons.</summary>
        static void BuildDialog(SceneRefs r, Transform group)
        {
            var canvas = WorldCanvas("Question panel", group, new Vector2(940f, 780f), new Vector3(0f, KioskCentreY, -0.01f), Vector3.zero);
            var dialog = canvas.gameObject.AddComponent<NSDialog>();
            var bg = Panel(canvas, "Panel", Vector2.zero, new Vector2(940f, 780f), PanelNavySoft, true);
            dialog.root = bg.gameObject;
            var t = bg.transform;
            dialog.accentBar = Panel(t, "Accent", new Vector2(0f, 375f), new Vector2(900f, 8f), NSPalette.Cyan);
            dialog.titleText = Label(t, "Title", "", new Vector2(0f, 332f), new Vector2(880f, 60f), 40f, NSPalette.NextGold, TextAlignmentOptions.Center, true, true);
            dialog.bodyText = Label(t, "Body", "", new Vector2(0f, 160f), new Vector2(880f, 260f), 54f, Color.white, TextAlignmentOptions.Center, true, true);
            dialog.buttons = new Button[4];
            dialog.buttonLabels = new TMP_Text[4];
            for (int i = 0; i < 4; i++)
            {
                var b = MakeButton(t, "Option " + (i + 1), "Option", new Vector2(0f, -30f - i * 86f), new Vector2(780f, 76f), 46f);
                dialog.buttons[i] = b;
                dialog.buttonLabels[i] = b.GetComponentInChildren<TMP_Text>(true);
            }
            bg.gameObject.SetActive(false);
            r.dialog = dialog;
        }

        // ------------------------------------------------------------------ pause
        static void BuildPause(SceneRefs r, Transform group)
        {
            var canvas = WorldCanvas("Pause menu", group, new Vector2(760f, 790f), new Vector3(0f, 0f, 1.0f), Vector3.zero);
            var pause = canvas.gameObject.AddComponent<NSPauseMenu>();
            var bg = Panel(canvas, "Panel", Vector2.zero, new Vector2(760f, 790f), new Color(0.05f, 0.09f, 0.17f, 0.98f), true);
            pause.root = bg.gameObject;
            var t = bg.transform;
            Panel(t, "Accent", new Vector2(0f, 380f), new Vector2(720f, 8f), NSPalette.NextGold);
            Label(t, "Title", "PAUSED", new Vector2(0f, 335f), new Vector2(700f, 56f), 42f, Color.white, TextAlignmentOptions.Center, true);
            pause.resumeButton = MakeButton(t, "Resume", "Resume", new Vector2(0f, 258f), new Vector2(680f, 64f), 30f, SubmitGreen);
            pause.repeatButton = MakeButton(t, "Repeat instructions", "Repeat instructions", new Vector2(0f, 186f), new Vector2(680f, 58f), 26f);
            pause.restartButton = MakeButton(t, "Restart", "Restart level", new Vector2(-175f, 116f), new Vector2(330f, 58f), 24f);
            pause.restartLabel = pause.restartButton.GetComponentInChildren<TMP_Text>(true);
            pause.menuButton = MakeButton(t, "Start over", "Start over", new Vector2(175f, 116f), new Vector2(330f, 58f), 24f);
            Label(t, "Comfort heading", "Comfort and accessibility (this session only)", new Vector2(0f, 58f), new Vector2(680f, 34f), 22f, NSPalette.Cyan, TextAlignmentOptions.Center, true);
            pause.vignetteButton = MakeButton(t, "Vignette", "Vignette", new Vector2(-175f, 3f), new Vector2(330f, 56f), 22f);
            pause.snapButton = MakeButton(t, "Snap", "Snap turn", new Vector2(175f, 3f), new Vector2(330f, 56f), 22f);
            pause.speedButton = MakeButton(t, "Speed", "Speed", new Vector2(-175f, -67f), new Vector2(330f, 56f), 22f);
            pause.handButton = MakeButton(t, "Hand", "Smash hand", new Vector2(175f, -67f), new Vector2(330f, 56f), 22f);
            pause.hapticsButton = MakeButton(t, "Haptics", "Haptics", new Vector2(-175f, -137f), new Vector2(330f, 56f), 22f);
            pause.soundButton = MakeButton(t, "Sound", "Sound", new Vector2(175f, -137f), new Vector2(330f, 56f), 22f);
            pause.heightButton = MakeButton(t, "Height", "Windows", new Vector2(-175f, -207f), new Vector2(330f, 56f), 22f);
            pause.punchButton = MakeButton(t, "Punch", "Punch strength", new Vector2(175f, -207f), new Vector2(330f, 56f), 22f);
            Label(t, "Footer", "Menu button: pause / resume. Real-world head and hand motion never counts as distance.", new Vector2(0f, -300f), new Vector2(680f, 70f), 20f, NSPalette.TextSoft);
            pause.options = r.comfort;
            bg.gameObject.SetActive(false);
            r.pause = pause;
        }

        // ------------------------------------------------------------------ pop-up
        /// <summary>World size of one pop-up pixel: the 1000 px window is 1.2 m wide, read from ~1.8 m.</summary>
        public const float PopupScale = 0.0012f;

        /// <summary>
        /// The pop-up for every message (level intro, next task, reveal, level complete, summary): a world-fixed window
        /// (placed in front of the learner at runtime, never head-locked) with a title, a body, an optional YOUR TASK block
        /// and a big OK button. No timer: it stays until OK. The component sits on an always-active holder; its canvas child
        /// is what pops in and out.
        /// </summary>
        static void BuildInstructionPopup(SceneRefs r)
        {
            var holder = new GameObject("NS Popup");
            holder.transform.SetParent(r.ui, false);
            var popup = holder.AddComponent<NSInstructionPopup>();
            float prev = canvasScale;
            canvasScale = PopupScale;
            var canvas = WorldCanvas("Popup window", holder.transform, new Vector2(1100f, 780f), Vector3.zero, Vector3.zero);
            canvasScale = prev;
            // START, looking along the first side (moved in front of the learner at runtime)
            canvas.SetPositionAndRotation(new Vector3(1.8f, 1.55f, 0f), Quaternion.LookRotation(Vector3.right, Vector3.up));
            var cg = canvas.gameObject.AddComponent<CanvasGroup>();
            var bg = Panel(canvas, "Panel", Vector2.zero, new Vector2(1100f, 780f), new Color(0.055f, 0.10f, 0.19f, 0.97f), true);
            var t = bg.transform;
            popup.accentBar = Panel(t, "Accent", new Vector2(0f, 374f), new Vector2(1060f, 12f), NSPalette.DistanceOrange);
            popup.titleText = Label(t, "Title", "Level 1: Distance", new Vector2(0f, 322f), new Vector2(1040f, 72f), 60f, Color.white, TextAlignmentOptions.Center, true, true);
            popup.bodyText = Label(t, "Body", "", popup.bodyWithTask, new Vector2(1030f, popup.bodyHeightWithTask), 44f, new Color(0.88f, 0.92f, 0.98f, 1f), TextAlignmentOptions.Center, false, true);
            var task = UiRect(t, "Task block", new Vector2(0f, -125f), new Vector2(1040f, 130f));
            Panel(task, "Divider", new Vector2(0f, 62f), new Vector2(980f, 3f), new Color(1f, 1f, 1f, 0.18f));
            Label(task, "Task heading", "YOUR TASK", new Vector2(0f, 36f), new Vector2(1040f, 36f), 30f, NSPalette.NextGold, TextAlignmentOptions.Center, true);
            popup.taskText = Label(task, "Task", "", new Vector2(0f, -22f), new Vector2(1040f, 84f), 42f, Color.white, TextAlignmentOptions.Center, true, true);
            popup.taskGroup = task.gameObject;
            popup.okButton = MakeButton(t, "OK", "OK", new Vector2(0f, -305f), new Vector2(380f, 92f), 46f, SubmitGreen);
            popup.okLabel = popup.okButton.GetComponentInChildren<TMP_Text>(true);
            popup.root = canvas;
            popup.group = cg;
            popup.head = r.eye.transform;
            popup.audioBank = r.audio;
            canvas.gameObject.SetActive(false);
            r.instructions = popup;
        }

        /// <summary>Small floating robot guide beside the How-to-play board (procedural primitives; decorative only).</summary>
        static void BuildMascot(SceneRefs r, Transform board)
        {
            var b = board.position;
            var right = board.rotation * Vector3.right;
            var go = new GameObject("NS Mascot (robot guide)");
            go.transform.SetParent(r.ui, false);
            go.transform.position = new Vector3(b.x, 1.6f, b.z) + right * 2.3f;
            var mascot = go.AddComponent<NSMascot>();
            mascot.viewer = r.eye.transform;
            var body = Child(go.transform, "Body");
            var shell = MeshObject("Shell", body, art.orbMesh, art.mascotBody, true);
            shell.transform.localScale = new Vector3(0.5f, 0.46f, 0.46f);
            var visor = MeshObject("Visor", body, art.orbMesh, art.mascotVisor);
            visor.transform.localPosition = new Vector3(0f, 0.04f, 0.14f);
            visor.transform.localScale = new Vector3(0.38f, 0.2f, 0.2f);
            var eyes = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                var e = MeshObject("Eye " + i, body, art.orbMesh, art.mascotEye);
                e.transform.localPosition = new Vector3(i == 0 ? -0.07f : 0.07f, 0.05f, 0.235f);
                e.transform.localScale = new Vector3(0.06f, 0.08f, 0.03f);
                eyes[i] = e.transform;
            }
            for (int i = 0; i < 2; i++)
            {
                var fin = MeshObject("Fin " + i, body, art.gemMesh, art.mascotAccent);
                fin.transform.localPosition = new Vector3(i == 0 ? -0.27f : 0.27f, 0f, 0f);
                fin.transform.localRotation = Quaternion.Euler(0f, 0f, i == 0 ? 90f : -90f);
                fin.transform.localScale = new Vector3(1.6f, 1.6f, 1.6f);
            }
            var stalk = MeshObject("Antenna", body, art.trunkMesh, art.mascotBody);
            stalk.transform.localPosition = new Vector3(0f, 0.2f, 0f);
            stalk.transform.localScale = new Vector3(0.15f, 0.2f, 0.15f);
            var tip = MeshObject("Antenna tip", body, art.orbMesh, art.orbs[0]);
            tip.transform.localPosition = new Vector3(0f, 0.38f, 0f);
            tip.transform.localScale = Vector3.one * 0.07f;
            mascot.body = body;
            mascot.eyes = eyes;
            mascot.antennaTip = tip.transform;
        }
    }
}
