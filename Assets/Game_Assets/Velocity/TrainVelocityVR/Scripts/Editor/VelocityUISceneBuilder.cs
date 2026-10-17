using TMPro;
using UnityEngine;
using P = TeachingAndLearning.VelocityVR.EditorTools.VelocityProceduralEnvironmentBuilder;
using U = TeachingAndLearning.VelocityVR.EditorTools.VelocityUIFactory;

namespace TeachingAndLearning.VelocityVR.EditorTools
{
    /// <summary>Builds every world-space board, card, popup and the console in the reference composition and wires them.</summary>
    public static class VelocityUISceneBuilder
    {
        public sealed class Refs
        {
            public VelocityHUDController hud;
            public VelocityBriefingPanel briefing;
            public VelocityObjectivePanel objective;
            public VelocityFailurePopup failure;
            public VelocityLevelCompletePopup complete;
            public VelocityLevelBoard board;
            public VelocityPausePanel pause;
            public VelocityLevelQuestionPopup question;
            public VelocityQuizController quiz;
            public VelocityVectorVisualizer cardA, cardB;
            public VelocityBrakingDistanceVisualizer brakingA, brakingB;
            public Transform replayOverlay;
            public TMP_Text replayTitle, replayInfo, replaySeparation, replayFormula;
            public VelocityUIButton replaySkip;
            public TMP_Text controlsHint;
        }

        static readonly Color Blue = VelocityAssetFactory.Hex(0x2E7DF0), Red = VelocityAssetFactory.Hex(0xE8502E), Green = VelocityAssetFactory.Hex(0x37B34A);
        static readonly Color Orange = VelocityAssetFactory.Hex(0xF08A1C), Cyan = VelocityAssetFactory.Hex(0x2CCBEA), Wood = VelocityAssetFactory.Hex(0x6B4A2A);
        static readonly Color Grey = new Color(0.62f, 0.66f, 0.72f);

        static TextMeshPro T(Transform parent, string name, string text, float x, float y, float w, float h, float em, Color color, TextAlignmentOptions align = TextAlignmentOptions.Center, FontStyles style = FontStyles.Normal, float depth = 0.02f)
        {
            return U.Text(parent, name, text, new Vector3(x, y, U.FrontZ(depth)), new Vector2(w, h), em, color, align, style);
        }

        static Vector3 Flat(Vector3 eye, Vector3 pos) { return new Vector3(eye.x, pos.y, eye.z); }

        // ------------------------------------------------------------------ boards

        /// <summary>Title gantry over the tracks, facing the player's start (plan units; scaled to real size later).</summary>
        public static void TitleBoard(Transform ui, Transform scenery, P.Palette p, Vector3 eye)
        {
            var root = new GameObject("TitleBoard").transform;
            root.SetParent(ui, false);
            var pos = new Vector3(-12f, 9f, 1.5f);
            var faceFrom = new Vector3(VelocityLayout.StartPosition.x / VelocityLayout.WorldScale, pos.y - 2f, VelocityLayout.StartPosition.z / VelocityLayout.WorldScale);
            var panel = U.Panel(root, "Sign", pos, faceFrom, new Vector2(7.6f, 2.8f), VelocityAssetFactory.Hex(0x2E2118), VelocityAssetFactory.Hex(0x7A4E2A), 0.22f, 0.3f);
            T(panel, "Train", "TRAIN", 0f, 0.55f, 7f, 1.2f, 1.0f, VelocityAssetFactory.Hex(0xFFC21A), TextAlignmentOptions.Center, FontStyles.Bold, 0.3f);
            T(panel, "VelocityVR", "VELOCITY <color=#2CCBEA>VR</color>", 0f, -0.42f, 7f, 1f, 0.78f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold, 0.3f);
            var icon = new GameObject("TrainIcon").transform;
            icon.SetParent(panel, false);
            icon.localPosition = new Vector3(0f, -1.05f, U.FrontZ(0.3f));
            P.Place("Car1", icon, P.Cube, p.blue, new Vector3(-0.22f, 0f, 0f), Quaternion.identity, new Vector3(0.42f, 0.2f, 0.02f), false, false);
            P.Place("Car2", icon, P.Cube, p.blue, new Vector3(0.24f, 0f, 0f), Quaternion.identity, new Vector3(0.42f, 0.2f, 0.02f), false, false);
            P.Place("Windows", icon, P.Cube, p.white, new Vector3(0f, 0.04f, -0.012f), Quaternion.identity, new Vector3(0.8f, 0.05f, 0.005f), false, false);
            Vector3 right = panel.right;
            foreach (int s in new[] { -1, 1 })
            {
                Vector3 post = pos + right * (s * 4.3f);
                P.Place("Post_" + s, scenery, P.Cylinder, p.woodDark, new Vector3(post.x, (pos.y + 1.6f) * 0.5f, post.z), Quaternion.identity, new Vector3(0.28f, (pos.y + 1.6f) * 0.5f, 0.28f));
            }
            P.Place("Beam", scenery, P.Cube, p.woodDark, pos + Vector3.up * 1.6f, panel.rotation, new Vector3(9f, 0.22f, 0.26f));
            U.SetLayer(root.gameObject, U.UILayer);
        }
        public static TextMeshPro InstructionBoard(Transform ui, P.Palette p, Vector3 eye)
        {
            var root = new GameObject("InstructionBoard").transform;
            root.SetParent(ui, false);
            // Floating in the air, upper left (layout A: monitor in the centre, boards at the sides).
            var pos = new Vector3(-2.9f, 6.38f, -10.4f);
            var panel = U.Panel(root, "Board", pos, eye, new Vector2(3.5f, 2.8f), U.Charcoal, Cyan, 0.13f, 0.08f);
            panel.localScale = panel.localScale * 0.6f;
            T(panel, "Title", "CONTROLS", 0f, 1.08f, 3.2f, 0.4f, 0.3f, U.Amber, TextAlignmentOptions.Center, FontStyles.Bold, 0.08f);
            T(panel, "Plus", "<color=#5CFF7A>+</color> increase     <color=#FF7A6A>-</color> decrease", 0f, 0.66f, 3.2f, 0.35f, 0.2f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold, 0.08f);
            T(panel, "Choose", "Each train has its own buttons on the table", 0f, 0.36f, 3.2f, 0.3f, 0.12f, VelocityAssetFactory.Hex(0xBFC6D0), TextAlignmentOptions.Center, FontStyles.Normal, 0.08f);
            T(panel, "Rev", "<color=#FFD54A>REV</color>  reverse (when stopped)", 0f, 0.06f, 3.2f, 0.3f, 0.16f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold, 0.08f);
            T(panel, "Go", "<color=#5CB8FF>START</color> begin     <color=#FF5A4A>BRAKE</color> stop both", 0f, -0.26f, 3.2f, 0.3f, 0.15f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold, 0.08f);
            T(panel, "Press", "VR: point + trigger     PC: click", 0f, -0.58f, 3.2f, 0.3f, 0.13f, Cyan, TextAlignmentOptions.Center, FontStyles.Bold, 0.08f);
            T(panel, "Walk", "Left stick / WASD: move", 0f, -0.86f, 3.2f, 0.25f, 0.11f, Grey, TextAlignmentOptions.Center, FontStyles.Normal, 0.08f);
            var hint = T(panel, "ControlsHint", "", 0f, -1.2f, 3.2f, 0.3f, 0.1f, Grey, TextAlignmentOptions.Center, FontStyles.Normal, 0.08f);
            U.SetLayer(root.gameObject, U.UILayer);
            return hint;
        }

        public static VelocityLevelBoard LevelsBoard(Transform ui, P.Palette p, Vector3 eye, VelocityLevelDefinition[] levels)
        {
            var root = new GameObject("ThreeLevelsBoard").transform;
            root.SetParent(ui, false);
            // Floating in the air, upper right.
            var pos = new Vector3(2.9f, 6.3f, -10.4f);
            var panel = U.Panel(root, "Board", pos, eye, new Vector2(3.5f, 2.8f), U.Charcoal, Cyan, 0.13f, 0.08f);
            panel.localScale = panel.localScale * 0.6f;
            T(panel, "Title", "3 LEVELS", 0f, 1.05f, 3.2f, 0.5f, 0.32f, U.Amber, TextAlignmentOptions.Center, FontStyles.Bold, 0.08f);
            P.Place("Rule", panel, P.Cube, U.UIColor(Grey), new Vector3(0f, 0.76f, U.FrontZ(0.08f)), Quaternion.identity, new Vector3(3f, 0.02f, 0.004f), false, false);
            T(panel, "Footer", "Followed by the <color=#FFD54A>FINAL ASSESSMENT</color> (3 questions)", 0f, -1.12f, 3.2f, 0.3f, 0.15f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold, 0.08f);
            var board = root.gameObject.AddComponent<VelocityLevelBoard>();
            VelocityWiring.SetArraySize(board, "rows", 3);
            Color[] accents = { Blue, Orange, Green };
            for (int i = 0; i < 3; i++)
            {
                float y = 0.5f - i * 0.55f;
                var badge = P.Place("Badge" + (i + 1), panel, P.Cylinder, VelocityAssetFactory.Lit("Velocity_BoardBadge", Color.white, 0.4f, 0f, true, Color.black),
                    new Vector3(-1.25f, y, U.FrontZ(0.08f) - 0.02f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.46f, 0.02f, 0.46f), false, false);
                T(panel, "Number" + (i + 1), (i + 1).ToString(), -1.25f, y, 0.4f, 0.4f, 0.3f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold, 0.18f);
                T(panel, "Name" + (i + 1), levels[i] != null ? levels[i].shortName : "Level " + (i + 1), 0.15f, y + 0.08f, 2.3f, 0.5f, 0.16f, Color.white, TextAlignmentOptions.Left, FontStyles.Bold, 0.08f);
                var state = T(panel, "State" + (i + 1), "LOCKED", 0.15f, y - 0.2f, 2.3f, 0.25f, 0.12f, Grey, TextAlignmentOptions.Left, FontStyles.Bold, 0.08f);
                VelocityWiring.Set(board, "rows.Array.data[" + i + "].badge", badge);
                VelocityWiring.Set(board, "rows.Array.data[" + i + "].stateText", state);
                VelocityWiring.SetColor(board, "rows.Array.data[" + i + "].accent", accents[i]);
            }
            U.SetLayer(root.gameObject, U.UILayer);
            return board;
        }

        // ------------------------------------------------------------------ console

        static void TrainCard(Transform console, P.Palette p, Vector3 eye, VelocityTrainId id, Vector3 pos, Color accent, VelocityHUDController hud, string field, VelocityGameFlowController flow, VelocityControlDeck deck)
        {
            var panel = U.Panel(console, id == VelocityTrainId.A ? "TrainCard_A" : "TrainCard_B", pos, eye, new Vector2(0.5f, 0.4f), U.Charcoal, accent, 0.014f, 0.02f);
            var frame = P.Place("SelectedFrame", panel, P.RoundedPanelMesh(0.54f, 0.44f, 0.006f, 0.03f), U.UIColor(U.Amber), new Vector3(0f, 0f, 0.016f), Quaternion.identity, Vector3.one, false, false);
            U.Text(frame.transform, "SelectedTag", "SELECTED", new Vector3(0f, 0.235f, -0.004f), new Vector2(0.3f, 0.04f), 0.024f, U.Amber, TextAlignmentOptions.Center, FontStyles.Bold);
            frame.gameObject.SetActive(false);
            float bz = U.FrontZ();
            var minus = U.Button(panel, "Minus", "-", new Vector3(-0.155f, -0.145f, bz), new Vector2(0.135f, 0.075f), VelocityAssetFactory.Hex(0xB83A2E), 0.055f);
            var plus = U.Button(panel, "Plus", "+", new Vector3(0f, -0.145f, bz), new Vector2(0.135f, 0.075f), VelocityAssetFactory.Hex(0x2E9E48), 0.055f);
            var rev = U.Button(panel, "Reverse", "REV", new Vector3(0.155f, -0.145f, bz), new Vector2(0.135f, 0.075f), VelocityAssetFactory.Hex(0xB07A12), 0.026f);
            string L = id == VelocityTrainId.A ? "A" : "B";
            VelocityWiring.Set(deck, "minus" + L, minus);
            VelocityWiring.Set(deck, "plus" + L, plus);
            VelocityWiring.Set(deck, "reverse" + L, rev);
            T(panel, "Header", id == VelocityTrainId.A ? "TRAIN A" : "TRAIN B", -0.08f, 0.155f, 0.3f, 0.06f, 0.042f, accent, TextAlignmentOptions.Left, FontStyles.Bold);
            var icon = new GameObject("Icon").transform;
            icon.SetParent(panel, false);
            icon.localPosition = new Vector3(0.16f, 0.155f, U.FrontZ());
            P.Place("Body", icon, P.Cube, id == VelocityTrainId.A ? p.blue : p.red, Vector3.zero, Quaternion.identity, new Vector3(0.12f, 0.04f, 0.005f), false, false);
            P.Place("Mark", icon, id == VelocityTrainId.A ? P.Cylinder : P.Cube, p.white, new Vector3(0f, 0f, -0.004f), id == VelocityTrainId.A ? Quaternion.Euler(90f, 0f, 0f) : Quaternion.Euler(0f, 0f, 45f),
                id == VelocityTrainId.A ? new Vector3(0.025f, 0.002f, 0.025f) : new Vector3(0.018f, 0.018f, 0.002f), false, false);
            var value = T(panel, "Value", "v = +0.0 m/s", 0f, 0.085f, 0.46f, 0.07f, 0.052f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            var dir = T(panel, "Direction", "EAST >", -0.12f, 0.012f, 0.22f, 0.05f, 0.034f, U.Amber, TextAlignmentOptions.Left, FontStyles.Bold);
            var target = T(panel, "Target", "target 0.0 m/s", 0.1f, 0.012f, 0.26f, 0.05f, 0.026f, Grey, TextAlignmentOptions.Right);
            P.Place("BarBack", panel, P.Cube, U.UIColor(new Color(0.06f, 0.07f, 0.09f)), new Vector3(0f, -0.055f, U.FrontZ() + 0.002f), Quaternion.identity, new Vector3(0.42f, 0.04f, 0.003f), false, false);
            var fill = P.Place("BarFill", panel, P.Cube, U.UIColor(accent), new Vector3(-0.2f, -0.055f, U.FrontZ() - 0.001f), Quaternion.identity, new Vector3(0.001f, 0.03f, 0.003f), false, false);
            var marker = P.Place("TargetMarker", panel, P.Cube, U.UIColor(Color.white), new Vector3(-0.2f, -0.055f, U.FrontZ() - 0.002f), Quaternion.identity, new Vector3(0.006f, 0.05f, 0.003f), false, false);
            var col = panel.gameObject.AddComponent<BoxCollider>();
            col.size = new Vector3(0.5f, 0.4f, 0.02f);
            col.isTrigger = true;
            var select = panel.gameObject.AddComponent<VelocityTrainSelectionInteractor>();
            select.Configure(id, flow);
            select.SetPointerColliders(new Collider[] { col }, frame.gameObject);
            VelocityWiring.SetInt(hud, field + ".trainId", (int)id);
            VelocityWiring.Set(hud, field + ".valueText", value);
            VelocityWiring.Set(hud, field + ".directionText", dir);
            VelocityWiring.Set(hud, field + ".targetText", target);
            VelocityWiring.Set(hud, field + ".currentBar", fill.transform);
            VelocityWiring.Set(hud, field + ".targetMarker", marker.transform);
            VelocityWiring.SetFloat(hud, field + ".barWidth", 0.4f);
            VelocityWiring.Set(hud, field + ".selectedFrame", frame.gameObject);
        }

        public static void Console(Transform ui, Transform scenery, P.Palette p, Vector3 eye, VelocityTrainRegistry registry, VelocityGameFlowController flow, VelocityInputRouter router, TMP_Text controlsHint, Refs refs)
        {

            var console = new GameObject("VelocityConsole").transform;
            console.SetParent(ui, false);
            var hud = console.gameObject.AddComponent<VelocityHUDController>();
            var deck = console.gameObject.AddComponent<VelocityControlDeck>();
            VelocityWiring.Set(deck, "flow", flow);
            TrainCard(console, p, eye, VelocityTrainId.A, new Vector3(-0.58f, 5.05f, -14.27f), Blue, hud, "cardA", flow, deck);
            TrainCard(console, p, eye, VelocityTrainId.B, new Vector3(0.58f, 5.05f, -14.27f), Red, hud, "cardB", flow, deck);
            VelocityWiring.Set(hud, "inputRouter", router);
            VelocityWiring.Set(hud, "controlsHintText", controlsHint);
            refs.hud = hud;

            var objRoot = new GameObject("ActiveObjectivePanel").transform;
            objRoot.SetParent(ui, false);
            // NEXT STEP pops up in the centre, below the Overview monitor, and vanishes after a few seconds.
            var panel = U.Panel(objRoot, "Panel", new Vector3(0f, 4.86f, -12.05f), eye, new Vector2(0.64f, 0.3f), U.Charcoal, Cyan, 0.012f, 0.02f);
            panel.localScale = panel.localScale * 2.6f;
            panel.gameObject.AddComponent<VelocityPopupAnimator>();
            // Pop-up NEXT STEP: one large instruction, the live distance line and messages. No small checklist.
            var title = T(panel, "Title", "LEVEL", -0.08f, 0.122f, 0.44f, 0.03f, 0.016f, U.Amber, TextAlignmentOptions.Left, FontStyles.Bold);
            var timer = T(panel, "Timer", "TIME 0 s", 0.22f, 0.122f, 0.14f, 0.03f, 0.016f, Color.white, TextAlignmentOptions.Right, FontStyles.Bold);
            var stepLabel = T(panel, "Step", "STEP 1 OF 4", 0.22f, 0.095f, 0.14f, 0.025f, 0.013f, Cyan, TextAlignmentOptions.Right, FontStyles.Bold);
            var objective = T(panel, "NextStep", "", 0f, 0.035f, 0.6f, 0.1f, 0.03f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            var checklist = T(panel, "Checklist", "", 0f, -0.2f, 0.6f, 0.05f, 0.012f, Color.white, TextAlignmentOptions.TopLeft);
            checklist.gameObject.SetActive(false);
            var live = T(panel, "Live", "", 0f, -0.05f, 0.6f, 0.03f, 0.018f, Cyan, TextAlignmentOptions.Center, FontStyles.Bold);
            var state = T(panel, "State", "", 0.22f, -0.122f, 0.14f, 0.025f, 0.012f, Grey, TextAlignmentOptions.Right);
            var toast = T(panel, "Toast", "", -0.06f, -0.095f, 0.48f, 0.05f, 0.017f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            var objectivePanel = objRoot.gameObject.AddComponent<VelocityObjectivePanel>();
            VelocityWiring.Set(objectivePanel, "panelRoot", panel.gameObject);
            VelocityWiring.Set(objectivePanel, "titleText", title);
            VelocityWiring.Set(objectivePanel, "objectiveText", objective);
            VelocityWiring.Set(objectivePanel, "checklistText", checklist);
            VelocityWiring.Set(objectivePanel, "liveText", live);
            VelocityWiring.Set(objectivePanel, "timerText", timer);
            VelocityWiring.Set(objectivePanel, "stepText", stepLabel);
            VelocityWiring.Set(objectivePanel, "registry", registry);
            VelocityWiring.Set(hud, "toastText", toast);
            VelocityWiring.Set(objectivePanel, "toastObject", toast.gameObject);
            VelocityWiring.Set(hud, "stateText", state);
            panel.gameObject.SetActive(false);
            refs.objective = objectivePanel;
            BuildDeck(console, p);
            // START floats above the left side of the table, BRAKE above the right side.
            VelocityWiring.Set(deck, "startButton", FloatingButton(console, eye, "StartPad", "START", "begin the run", new Vector3(-1.0f, 5.25f, -13.6f), Blue));
            VelocityWiring.Set(deck, "brakeButton", FloatingButton(console, eye, "BrakePad", "BRAKE", "stop both trains", new Vector3(1.0f, 5.25f, -13.6f), VelocityAssetFactory.Hex(0xC0281E)));
            U.SetLayer(console.gameObject, U.UILayer);
            U.SetLayer(objRoot.gameObject, U.UILayer);
        }

        static VelocityUIButton FloatingButton(Transform console, Vector3 eye, string name, string label, string caption, Vector3 pos, Color color)
        {
            var root = new GameObject(name).transform;
            root.SetParent(console, false);
            var pad = U.Panel(root, "Pad", pos, eye, new Vector2(0.34f, 0.2f), U.Charcoal, color, 0.012f, 0.02f);
            var button = U.Button(pad, "Button", label, new Vector3(0f, 0.022f, U.FrontZ()), new Vector2(0.28f, 0.1f), color, 0.042f);
            T(pad, "Caption", caption, 0f, -0.068f, 0.3f, 0.03f, 0.017f, Grey, TextAlignmentOptions.Center, FontStyles.Normal);
            return button;
        }

        static void ButtonStrip(Transform console, Vector3 eye, Vector3 pos, VelocityTrainId id, VelocityControlDeck deck)
        {
            bool isA = id == VelocityTrainId.A;
            var strip = U.Panel(console, isA ? "ButtonsA" : "ButtonsB", pos, eye, new Vector2(0.5f, 0.085f), U.Charcoal, isA ? Blue : Red, 0.008f, 0.012f);
            float z = U.FrontZ(0.012f);
            var minus = U.Button(strip, "Minus", "-", new Vector3(-0.155f, 0f, z), new Vector2(0.14f, 0.065f), VelocityAssetFactory.Hex(0xB83A2E), 0.05f);
            var plus = U.Button(strip, "Plus", "+", new Vector3(0f, 0f, z), new Vector2(0.14f, 0.065f), VelocityAssetFactory.Hex(0x2E9E48), 0.05f);
            var rev = U.Button(strip, "Reverse", "REV", new Vector3(0.155f, 0f, z), new Vector2(0.14f, 0.065f), VelocityAssetFactory.Hex(0xB07A12), 0.024f);
            string L = isA ? "A" : "B";
            VelocityWiring.Set(deck, "minus" + L, minus);
            VelocityWiring.Set(deck, "plus" + L, plus);
            VelocityWiring.Set(deck, "reverse" + L, rev);
        }

        /// <summary>The operator table and the raised tower platform (design coordinates; the whole group is moved to the tower).</summary>
        static void BuildDeck(Transform console, P.Palette p)
        {
            var g = new GameObject("OperatorTable").transform;
            g.SetParent(console, false);
            float ground = VelocityLayout.DesignEye.y - VelocityLayout.EyeHeight - VelocityLayout.PlatformHeight;
            P.Box("DeskBody", g, p.charcoal, new Vector3(0f, 4.425f, -14.45f), new Vector3(2.0f, 0.85f, 0.62f), null, false);
            P.Box("DeskTop", g, p.metal, new Vector3(0f, 4.86f, -14.45f), new Vector3(2.06f, 0.025f, 0.68f), null, false);
            P.Box("DeskTrim", g, p.yellow, new Vector3(0f, 4.86f, -14.795f), new Vector3(2.06f, 0.03f, 0.012f), null, false);
            P.Box("Deck", g, p.wood, new Vector3(0f, 3.9f, -15.2f), new Vector3(4.6f, 0.2f, 3.6f), null, false);
            foreach (var x in new[] { -2.2f, 2.2f })
                foreach (var zz in new[] { -16.9f, -13.6f })
                {
                    float h = 3.8f - ground;
                    P.Place("Leg", g, P.Cylinder, p.woodDark, new Vector3(x, ground + h * 0.5f, zz), Quaternion.identity, new Vector3(0.35f, h * 0.5f, 0.35f), false);
                }
            for (int i = 0; i < 4; i++)
            {
                float y = ground + (3.8f - ground) * (i + 0.5f) / 4f;
                P.Box("BraceSide_" + i, g, p.woodDark, new Vector3(-2.2f, y, -15.25f), new Vector3(0.12f, 0.12f, 3.3f), null, false);
                P.Box("BraceSideR_" + i, g, p.woodDark, new Vector3(2.2f, y, -15.25f), new Vector3(0.12f, 0.12f, 3.3f), null, false);
                P.Box("BraceBack_" + i, g, p.woodDark, new Vector3(0f, y, -16.9f), new Vector3(4.4f, 0.12f, 0.12f), null, false);
            }
            foreach (var x in new[] { -2.25f, 2.25f })
            {
                P.Box("RailSide", g, p.woodDark, new Vector3(x, 4.95f, -15.2f), new Vector3(0.06f, 0.06f, 3.5f), null, false);
                for (int i = 0; i < 4; i++) P.Box("RailPost", g, p.woodDark, new Vector3(x, 4.48f, -16.9f + i * 1.1f), new Vector3(0.06f, 0.95f, 0.06f), null, false);
            }
            P.Box("RailBack", g, p.woodDark, new Vector3(0f, 4.95f, -16.95f), new Vector3(4.5f, 0.06f, 0.06f), null, false);
            P.Box("RailFrontL", g, p.woodDark, new Vector3(-1.65f, 4.95f, -13.45f), new Vector3(1.2f, 0.06f, 0.06f), null, false);
            P.Box("RailFrontR", g, p.woodDark, new Vector3(1.65f, 4.95f, -13.45f), new Vector3(1.2f, 0.06f, 0.06f), null, false);
        }

        // ------------------------------------------------------------------ floating velocity cards and braking strips

        public static VelocityVectorVisualizer VelocityCard(Transform labels, P.Palette p, VelocityTrainController train, Transform viewer, Color accent)
        {
            bool isA = train.Id == VelocityTrainId.A;
            var holder = new GameObject(isA ? "VelocityCard_A" : "VelocityCard_B").transform;
            holder.SetParent(labels, false);
            var card = new GameObject("Card").transform;
            card.SetParent(holder, false);
            U.AddPanelBody(card, new Vector2(3.1f, 1.35f), U.Charcoal, accent, 0.1f, 0.06f);
            T(card, "Name", isA ? "TRAIN A" : "TRAIN B", -0.6f, 0.42f, 1.6f, 0.3f, 0.24f, accent, TextAlignmentOptions.Left, FontStyles.Bold, 0.06f);
            if (isA) P.Place("Badge", card, P.Cylinder, p.blue, new Vector3(1.22f, 0.42f, U.FrontZ(0.06f)), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.34f, 0.01f, 0.34f), false, false);
            else
            {
                P.Place("Badge", card, P.Cube, p.red, new Vector3(1.22f, 0.42f, U.FrontZ(0.06f)), Quaternion.Euler(0f, 0f, 45f), new Vector3(0.25f, 0.25f, 0.01f), false, false);
                for (int i = 0; i < 6; i++)
                    P.Place("Stripe_" + i, card, P.Cube, p.yellow, new Vector3(0.55f + i * 0.13f, 0.42f, U.FrontZ(0.06f)), Quaternion.Euler(0f, 0f, 40f), new Vector3(0.035f, 0.13f, 0.004f), false, false);
            }
            T(card, "BadgeLetter", isA ? "A" : "B", 1.22f, 0.42f, 0.3f, 0.3f, 0.2f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold, 0.1f);
            var value = T(card, "Value", "v = +0.0 m/s", 0f, 0.05f, 2.9f, 0.45f, 0.4f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold, 0.06f);
            value.textWrappingMode = TextWrappingModes.NoWrap;
            var direction = T(card, "Direction", "EAST", -0.95f, -0.42f, 0.9f, 0.3f, 0.22f, U.Amber, TextAlignmentOptions.Left, FontStyles.Bold, 0.06f);
            direction.textWrappingMode = TextWrappingModes.NoWrap;
            P.Place("BarBack", card, P.Cube, U.UIColor(new Color(0.06f, 0.07f, 0.09f)), new Vector3(0.4f, -0.42f, U.FrontZ(0.06f) + 0.004f), Quaternion.identity, new Vector3(1.7f, 0.16f, 0.006f), false, false);
            var fill = P.Place("BarFill", card, P.Cube, U.UIColor(accent), new Vector3(-0.4f, -0.42f, U.FrontZ(0.06f) - 0.002f), Quaternion.identity, new Vector3(0.001f, 0.11f, 0.006f), false, false);
            var arrow = P.Place(isA ? "Arrow_A" : "Arrow_B", holder, P.ArrowMesh(), isA ? p.blue : p.red, Vector3.zero, Quaternion.identity, new Vector3(1.0f, 1.0f, 1.2f), false, false);
            holder.localScale = Vector3.one * 3f;
            var vis = holder.gameObject.AddComponent<VelocityVectorVisualizer>();
            vis.Configure(train, viewer);
            VelocityWiring.Set(vis, "card", card);
            VelocityWiring.Set(vis, "valueText", value);
            VelocityWiring.Set(vis, "directionText", direction);
            VelocityWiring.Set(vis, "arrow", arrow.transform);
            VelocityWiring.Set(vis, "barFill", fill.transform);
            VelocityWiring.SetFloat(vis, "barFullWidth", 1.6f);
            VelocityWiring.SetFloat(vis, "barLeft", -0.4f);
            VelocityWiring.SetFloat(vis, "heightAboveTrain", 6.4f);
            VelocityWiring.SetFloat(vis, "arrowHeightAboveCard", 3.4f);
            VelocityWiring.SetFloat(vis, "arrowMinLength", 0.6f);
            VelocityWiring.SetFloat(vis, "arrowMaxLength", 2.6f);
            U.SetLayer(holder.gameObject, U.UILayer);
            return vis;
        }

        public static VelocityBrakingDistanceVisualizer Braking(Transform labels, P.Palette p, VelocityTrainController train, VelocityTuningProfile tuning, Transform viewer)
        {
            bool isA = train.Id == VelocityTrainId.A;
            var holder = new GameObject(isA ? "Braking_A" : "Braking_B").transform;
            holder.SetParent(labels, false);
            var strip = P.Place("Strip", holder, P.Cube, VelocityAssetFactory.Unlit("Velocity_BrakingStrip_" + (isA ? "A" : "B"), new Color(0.3f, 0.9f, 0.35f, 0.75f), true), Vector3.zero, Quaternion.identity, new Vector3(1.6f, 0.06f, 1f), false, false);
            var labelRoot = new GameObject("Label").transform;
            labelRoot.SetParent(holder, false);
            labelRoot.localScale = Vector3.one * 2.5f;
            U.AddPanelBody(labelRoot, new Vector2(2.3f, 0.36f), U.Charcoal, VelocityAssetFactory.Hex(0x37B34A), 0.04f, 0.03f);
            var text = U.Text(labelRoot, "Text", "braking distance 0.0 m", new Vector3(0f, 0f, U.FrontZ(0.03f)), new Vector2(2.2f, 0.32f), 0.2f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            var vis = holder.gameObject.AddComponent<VelocityBrakingDistanceVisualizer>();
            vis.Configure(train, tuning, viewer);
            VelocityWiring.Set(vis, "strip", strip.transform);
            VelocityWiring.Set(vis, "stripRenderer", strip);
            VelocityWiring.Set(vis, "label", text);
            VelocityWiring.Set(vis, "labelRoot", labelRoot);
            VelocityWiring.SetFloat(vis, "labelHeight", 4.4f);
            strip.gameObject.SetActive(false);
            labelRoot.gameObject.SetActive(false);
            U.SetLayer(holder.gameObject, U.UILayer);
            return vis;
        }

        // ------------------------------------------------------------------ popups

        static readonly Vector3 PopupPos = new Vector3(0f, 5.2f, -13.45f);
        // Popups sit further from the eye than the table panels (more comfortable to read in VR).
        // ~4 m away and about 35% larger on screen than before; the table hides while they show.
        const float PopupDistanceFactor = 2.6f, PopupApparentGrowth = 1.35f;

        static Transform Popup(Transform ui, string name, Vector3 eye, Vector2 size, Color border, out GameObject panelRoot, Vector3? at = null, float growth = PopupApparentGrowth)
        {
            var root = new GameObject(name).transform;
            root.SetParent(ui, false);
            var panel = U.Panel(root, "Panel", at ?? PopupPos, eye, size, U.Charcoal, border, 0.03f, 0.03f);
            panel.position = eye + (panel.position - eye) * PopupDistanceFactor;
            panel.localScale = panel.localScale * (PopupDistanceFactor * growth);
            panel.gameObject.AddComponent<VelocityPopupAnimator>();
            panelRoot = panel.gameObject;
            return panel;
        }

        public static void Popups(Transform ui, P.Palette p, Vector3 eye, VelocityGameFlowController flow, VelocityQuizQuestion[] questions, GameObject quizHost, Refs refs)
        {
            // briefing / introduction / transition
            var bp = Popup(ui, "BriefingPanel", eye, new Vector2(1.7f, 1.05f), Cyan, out var bRoot);
            var bTitle = T(bp, "Title", "TRAIN VELOCITY VR", 0f, 0.42f, 1.6f, 0.12f, 0.07f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold, 0.03f);
            var bSub = T(bp, "Subtitle", "", 0f, 0.32f, 1.6f, 0.08f, 0.042f, U.Amber, TextAlignmentOptions.Center, FontStyles.Bold, 0.03f);
            var bBody = T(bp, "Body", "", 0f, -0.03f, 1.52f, 0.6f, 0.032f, Color.white, TextAlignmentOptions.TopLeft, FontStyles.Normal, 0.03f);
            var bButton = U.Button(bp, "ContinueButton", "READY", new Vector3(0f, -0.42f, U.FrontZ(0.03f)), new Vector2(0.5f, 0.11f), Blue, 0.045f);
            var briefing = bp.parent.gameObject.AddComponent<VelocityBriefingPanel>();
            VelocityWiring.Set(briefing, "panelRoot", bRoot);
            VelocityWiring.Set(briefing, "titleText", bTitle);
            VelocityWiring.Set(briefing, "subtitleText", bSub);
            VelocityWiring.Set(briefing, "bodyText", bBody);
            VelocityWiring.Set(briefing, "continueButton", bButton);
            VelocityWiring.Set(briefing, "flow", flow);
            bRoot.SetActive(false);
            refs.briefing = briefing;

            // failure
            var fp = Popup(ui, "FailurePopup", eye, new Vector2(1.7f, 0.95f), VelocityAssetFactory.Hex(0xE0503A), out var fRoot);
            var fTitle = T(fp, "Title", "TRAINS STOPPED SAFELY", 0f, 0.36f, 1.6f, 0.12f, 0.068f, VelocityAssetFactory.Hex(0xFF7A6A), TextAlignmentOptions.Center, FontStyles.Bold, 0.03f);
            var fCause = T(fp, "Cause", "", 0f, 0.17f, 1.5f, 0.2f, 0.045f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold, 0.03f);
            var fHint = T(fp, "Hint", "", 0f, -0.06f, 1.5f, 0.24f, 0.036f, Color.white, TextAlignmentOptions.Center, FontStyles.Normal, 0.03f);
            var fWatch = U.Button(fp, "WatchButton", "WATCH ATTEMPT", new Vector3(-0.45f, -0.33f, U.FrontZ(0.03f)), new Vector2(0.55f, 0.11f), VelocityAssetFactory.Hex(0x5A6272), 0.038f);
            var fNext = U.Button(fp, "ContinueButton", "CONTINUE TO NEW CHALLENGE", new Vector3(0.33f, -0.33f, U.FrontZ(0.03f)), new Vector2(0.8f, 0.11f), Blue, 0.036f);
            var failure = fp.parent.gameObject.AddComponent<VelocityFailurePopup>();
            VelocityWiring.Set(failure, "panelRoot", fRoot);
            VelocityWiring.Set(failure, "titleText", fTitle);
            VelocityWiring.Set(failure, "causeText", fCause);
            VelocityWiring.Set(failure, "hintText", fHint);
            VelocityWiring.Set(failure, "watchButton", fWatch);
            VelocityWiring.Set(failure, "continueButton", fNext);
            VelocityWiring.Set(failure, "flow", flow);
            fRoot.SetActive(false);
            refs.failure = failure;

            // level complete
            var cp = Popup(ui, "LevelCompletePopup", eye, new Vector2(1.7f, 1.05f), Green, out var cRoot);
            var cTitle = T(cp, "Title", "LEVEL COMPLETE", 0f, 0.4f, 1.6f, 0.12f, 0.08f, VelocityAssetFactory.Hex(0x5CFF7A), TextAlignmentOptions.Center, FontStyles.Bold, 0.03f);
            var cBody = T(cp, "Body", "", 0f, 0.16f, 1.52f, 0.3f, 0.04f, Color.white, TextAlignmentOptions.Center, FontStyles.Normal, 0.03f);
            var cDebrief = T(cp, "Debrief", "", 0f, -0.12f, 1.52f, 0.26f, 0.03f, Cyan, TextAlignmentOptions.Center, FontStyles.Normal, 0.03f);
            var cReplay = U.Button(cp, "ReplayButton", "REPLAY SUCCESS", new Vector3(-0.42f, -0.4f, U.FrontZ(0.03f)), new Vector2(0.55f, 0.11f), VelocityAssetFactory.Hex(0x5A6272), 0.038f);
            var cNext = U.Button(cp, "NextButton", "NEXT LEVEL", new Vector3(0.42f, -0.4f, U.FrontZ(0.03f)), new Vector2(0.55f, 0.11f), Green, 0.04f);
            var complete = cp.parent.gameObject.AddComponent<VelocityLevelCompletePopup>();
            VelocityWiring.Set(complete, "panelRoot", cRoot);
            VelocityWiring.Set(complete, "titleText", cTitle);
            VelocityWiring.Set(complete, "bodyText", cBody);
            VelocityWiring.Set(complete, "debriefText", cDebrief);
            VelocityWiring.Set(complete, "nextButton", cNext);
            VelocityWiring.Set(complete, "replayButton", cReplay);
            VelocityWiring.Set(complete, "flow", flow);
            cRoot.SetActive(false);
            refs.complete = complete;

            // pause
            var pp = Popup(ui, "PausePanel", eye, new Vector2(0.9f, 0.45f), U.Amber, out var pRoot, new Vector3(0f, 5.4f, -13.6f), 1.2f);
            T(pp, "Title", "PAUSED", 0f, 0.08f, 0.8f, 0.12f, 0.08f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold, 0.03f);
            var resume = U.Button(pp, "ResumeButton", "RESUME", new Vector3(0f, -0.11f, U.FrontZ(0.03f)), new Vector2(0.4f, 0.1f), Blue, 0.04f);
            var pause = pp.parent.gameObject.AddComponent<VelocityPausePanel>();
            VelocityWiring.Set(pause, "panelRoot", pRoot);
            VelocityWiring.Set(pause, "resumeButton", resume);
            VelocityWiring.Set(pause, "flow", flow);
            pRoot.SetActive(false);
            refs.pause = pause;

            // level question (Level 1: which train is faster?)
            var lq = Popup(ui, "LevelQuestionPopup", eye, new Vector2(1.5f, 0.8f), U.Amber, out var lqRoot);
            var lqTitle = T(lq, "Title", "QUESTION", 0f, 0.28f, 1.4f, 0.12f, 0.075f, U.Amber, TextAlignmentOptions.Center, FontStyles.Bold, 0.03f);
            var lqPrompt = T(lq, "Prompt", "", 0f, 0.07f, 1.4f, 0.22f, 0.045f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold, 0.03f);
            var lqA = U.Button(lq, "AnswerA", "Train A (blue)", new Vector3(-0.33f, -0.22f, U.FrontZ(0.03f)), new Vector2(0.56f, 0.14f), Blue, 0.05f);
            var lqB = U.Button(lq, "AnswerB", "Train B (red)", new Vector3(0.33f, -0.22f, U.FrontZ(0.03f)), new Vector2(0.56f, 0.14f), Red, 0.05f);
            var question = lq.parent.gameObject.AddComponent<VelocityLevelQuestionPopup>();
            VelocityWiring.Set(question, "panelRoot", lqRoot);
            VelocityWiring.Set(question, "titleText", lqTitle);
            VelocityWiring.Set(question, "promptText", lqPrompt);
            VelocityWiring.Set(question, "answerA", lqA);
            VelocityWiring.Set(question, "answerB", lqB);
            VelocityWiring.Set(question, "flow", flow);
            lqRoot.SetActive(false);
            refs.question = question;

            // final quiz
            var qp = Popup(ui, "FinalQuizPanel", eye, new Vector2(1.7f, 0.95f), U.Amber, out var qRoot);
            var header = T(qp, "Header", "FINAL ASSESSMENT", 0f, 0.375f, 1.6f, 0.08f, 0.04f, U.Amber, TextAlignmentOptions.Center, FontStyles.Bold, 0.03f);
            var views = new VelocityQuizQuestionView[3];
            for (int i = 0; i < 3; i++)
            {
                // Every question uses the same place: they pop up one after another.
                var holder = new GameObject("Question" + (i + 1)).transform;
                holder.SetParent(qp, false);
                var prompt = T(holder, "Prompt", "", 0f, 0.17f, 1.55f, 0.22f, 0.044f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold, 0.03f);
                var buttons = new VelocityUIButton[3];
                for (int b = 0; b < 3; b++)
                    buttons[b] = U.Button(holder, "Choice" + (char)('A' + b), "", new Vector3(-0.52f + b * 0.52f, -0.08f, U.FrontZ(0.03f)), new Vector2(0.48f, 0.13f), VelocityAssetFactory.Hex(0x3B5BA8), 0.03f);
                var feedback = T(holder, "Feedback", "", 0f, -0.27f, 1.55f, 0.12f, 0.03f, Grey, TextAlignmentOptions.Center, FontStyles.Normal, 0.03f);
                var view = holder.gameObject.AddComponent<VelocityQuizQuestionView>();
                holder.gameObject.AddComponent<VelocityPopupAnimator>();
                VelocityWiring.Set(view, "promptText", prompt);
                VelocityWiring.SetArray(view, "choiceButtons", buttons);
                VelocityWiring.Set(view, "feedbackText", feedback);
                views[i] = view;
            }
            var result = T(qp, "Result", "", 0f, 0.08f, 1.55f, 0.3f, 0.045f, Color.white, TextAlignmentOptions.Center, FontStyles.Normal, 0.03f);
            var submit = U.Button(qp, "SubmitButton", "SUBMIT ANSWERS", new Vector3(0f, -0.3f, U.FrontZ(0.03f)), new Vector2(0.6f, 0.1f), Green, 0.04f);
            submit.gameObject.SetActive(false);
            var cont = U.Button(qp, "ContinueButton", "CONTINUE", new Vector3(0f, -0.3f, U.FrontZ(0.03f)), new Vector2(0.6f, 0.11f), Blue, 0.04f);            var quiz = (quizHost != null ? quizHost : qp.parent.gameObject).AddComponent<VelocityQuizController>();
            VelocityWiring.Set(quiz, "panelRoot", qRoot);
            VelocityWiring.Set(quiz, "headerText", header);
            VelocityWiring.SetArray(quiz, "questions", questions);
            VelocityWiring.SetArray(quiz, "views", views);
            VelocityWiring.Set(quiz, "submitButton", submit);
            VelocityWiring.Set(quiz, "resultText", result);
            VelocityWiring.Set(quiz, "continueButton", cont);
            VelocityWiring.Set(quiz, "flow", flow);
            qRoot.SetActive(false);
            refs.quiz = quiz;

            // replay overlay
            var rp = Popup(ui, "ReplayOverlay", eye, new Vector2(1.5f, 0.36f), Cyan, out var rRoot, new Vector3(0f, 5.95f, -13.2f), 1f);
            refs.replayTitle = T(rp, "Title", "REPLAY", -0.2f, 0.12f, 1.0f, 0.07f, 0.045f, U.Amber, TextAlignmentOptions.Left, FontStyles.Bold, 0.03f);
            refs.replayInfo = T(rp, "Info", "", -0.12f, 0.04f, 1.2f, 0.06f, 0.03f, Color.white, TextAlignmentOptions.Left, FontStyles.Bold, 0.03f);
            refs.replaySeparation = T(rp, "Separation", "", -0.12f, -0.03f, 1.2f, 0.05f, 0.026f, Cyan, TextAlignmentOptions.Left, FontStyles.Normal, 0.03f);
            refs.replayFormula = T(rp, "Formula", "", -0.12f, -0.11f, 1.2f, 0.07f, 0.026f, VelocityAssetFactory.Hex(0x5CFF7A), TextAlignmentOptions.Left, FontStyles.Bold, 0.03f);
            refs.replaySkip = U.Button(rp, "SkipButton", "SKIP", new Vector3(0.6f, 0f, U.FrontZ(0.03f)), new Vector2(0.22f, 0.1f), VelocityAssetFactory.Hex(0x5A6272), 0.036f);
            refs.replayOverlay = rRoot.transform;
            rRoot.SetActive(false);

            foreach (Transform t in ui) U.SetLayer(t.gameObject, U.UILayer);
        }

        /// <summary>Console monitor: frame, live RenderTexture screen, mode label and an overview/follow toggle.</summary>
        public static void Monitor(Transform camerasRoot, P.Palette p, Vector3 eye, Material screen, out TMP_Text label, out VelocityUIButton toggle)
        {
            var root = new GameObject("CameraMonitor").transform;
            root.SetParent(camerasRoot, false);
            // The Overview monitor is the one display in the centre: a big screen floating ~6 m ahead.
            // Floating on the left (mirrors the LEVELS board) so the centre view of the tracks stays clear.
            var panel = U.Panel(root, "Frame", new Vector3(-2.9f, 6.3f, -10.4f), eye, new Vector2(0.6f, 0.44f), U.Charcoal, Cyan, 0.02f, 0.03f);
            panel.localScale = panel.localScale * 3.7f;
            P.Place("Screen", panel, P.QuadMesh, screen, new Vector3(0f, 0.035f, U.FrontZ(0.03f) + 0.002f), Quaternion.identity, new Vector3(0.54f, 0.304f, 1f), false, false);
            label = T(panel, "Label", "MONITOR: BEHIND TRAIN A", -0.08f, -0.175f, 0.38f, 0.05f, 0.022f, Color.white, TextAlignmentOptions.Left, FontStyles.Bold, 0.03f);
            toggle = U.Button(panel, "ToggleButton", "OVERVIEW", new Vector3(0.19f, -0.175f, U.FrontZ(0.03f)), new Vector2(0.19f, 0.06f), VelocityAssetFactory.Hex(0x3B5BA8), 0.022f);
            U.SetLayer(root.gameObject, U.UILayer);
        }
    }
}