using System.Collections.Generic;
using TMPro;
using UnityEngine;
using K = TeachingAndLearning.NonUniformMotionVR.EditorTools.NumUIKit;
using MK = TeachingAndLearning.NonUniformMotionVR.EditorTools.NumMeshKit;
using ML = TeachingAndLearning.NonUniformMotionVR.EditorTools.NumMaterialLibraryBuilder;

namespace TeachingAndLearning.NonUniformMotionVR.EditorTools
{
    /// <summary>Builds the world boards (title, instructions, live speed-time graph) at the reference's screen positions,
    /// the checkpoint cards, and the cockpit panels that travel with the seat.</summary>
    public static class NumUIBuilder
    {
        public sealed class Refs
        {
            public NumSpeedTimeGraph worldGraph, evidenceGraph;
            public GameObject evidencePanel, completionPanel;
            public NumInstructionPresenter instruction;
            public NumPredictionConsolePresenter console;
            public NumLevelResultPopup popup;
            public NumFinalQuizPresenter quiz;
            public NumCreditsPresenter credits;
            public NumPausePresenter pause;
            public NumFeedbackPresenter toast;
            public NumCheckpointLabelPresenter labels;
            public Transform cockpitPanels;
        }

        const float BoardDepth = 48f;

        public static Refs Build(Transform worldUI, NumMotionRecorder recorder, Transform eyeAnchor)
        {
            var r = new Refs();
            BuildTitle(worldUI);
            BuildInstructions(worldUI);
            r.worldGraph = BuildGraphBoard(worldUI, recorder);
            r.labels = BuildCards(worldUI, recorder);
            BuildCockpitPanels(worldUI, recorder, eyeAnchor, r);
            return r;
        }

        static Transform ScreenBoard(Transform parent, string name, float u0, float v0, float u1, float v1, out Vector2 size)
        {
            size = K.ScreenSize(u1 - u0, v1 - v0, BoardDepth);
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.SetPositionAndRotation(K.ScreenPoint((u0 + u1) * 0.5f, (v0 + v1) * 0.5f, BoardDepth), K.DesignRotation);
            var body = K.Board(root, "Body", size, Mathf.Min(size.x, size.y) * 0.055f, 0.45f);
            body.localPosition = Vector3.zero;
            // hanging chains up to the top of the frame
            var pal = ML.Materials();
            foreach (float x in new[] { -0.3f, 0.3f })
            {
                K.Place("Hanger", root, MK.Cube(), pal.black, new Vector3(x * size.x, size.y * 0.5f + 2.2f, 0.1f), Quaternion.identity, new Vector3(0.18f, 4.4f, 0.18f));
                K.Place("Clamp", root, MK.Cube(), pal.black, new Vector3(x * size.x, size.y * 0.5f + 0.1f, 0.1f), Quaternion.identity, new Vector3(0.9f, 0.7f, 0.7f));
            }
            K.SetLayer(root.gameObject, K.UILayer);
            return root;
        }

        static void BuildTitle(Transform parent)
        {
            var b = ScreenBoard(parent, "TitleBoard", 0.012f, 0.02f, 0.42f, 0.235f, out var s);
            float z = -0.35f;
            float badge = s.y * 0.3f;
            K.Badge(b, "Badge6", new Vector3(-s.x / 2f + s.x * 0.075f + badge * 0.4f, s.y * 0.24f, z), new Vector2(badge, badge), ML.UIColor(ML.Hex(0x2A7BE8)));
            K.Text(b, "Badge6Text", "6.", new Vector3(-s.x / 2f + s.x * 0.075f + badge * 0.4f, s.y * 0.24f, z - 0.05f), new Vector2(badge, badge), badge * 0.62f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold, true, false);
            K.Text(b, "Title", "NON-UNIFORM MOTION", new Vector3(s.x * 0.08f, s.y * 0.24f, z - 0.05f), new Vector2(s.x * 0.8f, s.y * 0.3f), s.y * 0.2f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold, true, false);
            K.Text(b, "Subtitle", "ROLLER COASTER RIDE", new Vector3(0f, s.y * 0.0f, z - 0.05f), new Vector2(s.x * 0.85f, s.y * 0.22f), s.y * 0.15f, K.Yellow, TextAlignmentOptions.Center, FontStyles.Bold, true, false);
            K.Text(b, "Line", "Experience changing speed along hills\nand changing velocity through turns.", new Vector3(0f, -s.y * 0.27f, z - 0.05f), new Vector2(s.x * 0.86f, s.y * 0.32f), s.y * 0.098f, Color.white, TextAlignmentOptions.Center, FontStyles.Normal, false, true);
        }

        static void BuildInstructions(Transform parent)
        {
            var b = ScreenBoard(parent, "InstructionsBoard", 0.452f, 0.02f, 0.72f, 0.29f, out var s);
            float z = -0.35f;
            K.Text(b, "Heading", "INSTRUCTIONS", new Vector3(0f, s.y * 0.37f, z - 0.05f), new Vector2(s.x * 0.8f, s.y * 0.16f), s.y * 0.105f, K.Yellow, TextAlignmentOptions.Center, FontStyles.Bold, true, false);
            string[] lines = { "Predict how speed will change.", "Watch the live speed and graph.", "Use the evidence to explain non-uniform motion." };
            Color[] cols = { ML.Hex(0x2386F0), ML.Hex(0xF5A311), ML.Hex(0x3FB83A) };
            for (int i = 0; i < 3; i++)
            {
                float y = s.y * (0.15f - i * 0.25f);
                float d = s.y * 0.18f;
                K.NumberCircle(b, (i + 1).ToString(), new Vector3(-s.x * 0.38f, y, z - 0.03f), d, cols[i]);
                K.Text(b, "Step" + (i + 1), lines[i], new Vector3(s.x * 0.08f, y, z - 0.05f), new Vector2(s.x * 0.74f, s.y * 0.22f), s.y * 0.075f, Color.white, TextAlignmentOptions.Left, FontStyles.Normal, false, true);
            }
        }

        static NumSpeedTimeGraph BuildGraphBoard(Transform parent, NumMotionRecorder recorder)
        {
            var b = ScreenBoard(parent, "SpeedTimeGraphBoard", 0.733f, 0.012f, 0.985f, 0.335f, out var s);
            K.Text(b, "Heading", "SPEED vs TIME GRAPH", new Vector3(0f, s.y * 0.38f, -0.4f), new Vector2(s.x * 0.9f, s.y * 0.14f), s.y * 0.088f, K.Yellow, TextAlignmentOptions.Center, FontStyles.Bold, true, false);
            return BuildGraph(b, recorder, new Vector3(s.x * 0.06f, -s.y * 0.06f, -0.38f), new Vector2(s.x * 0.68f, s.y * 0.56f), s.y * 0.062f);
        }

        /// <summary>Graph with axes, grid, tick labels, trace mesh, checkpoint dots, highlight and evidence callouts.</summary>
        public static NumSpeedTimeGraph BuildGraph(Transform parent, NumMotionRecorder recorder, Vector3 center, Vector2 plot, float em)
        {
            var pal = ML.Materials();
            var root = K.Node("Plot", parent, center);
            root.layer = K.UILayer;
            var t = root.transform;
            Vector2 o = new Vector2(-plot.x / 2f, -plot.y / 2f);
            float line = plot.y * 0.012f;
            for (int i = 1; i <= 4; i++)
            {
                K.Place("GridV" + i, t, MK.Quad(), pal.graphGrid, new Vector3(o.x + plot.x * i / 4f, 0f, 0.004f), Quaternion.identity, new Vector3(line * 0.6f, plot.y, 1f));
                K.Place("GridH" + i, t, MK.Quad(), pal.graphGrid, new Vector3(0f, o.y + plot.y * i / 4f, 0.004f), Quaternion.identity, new Vector3(plot.x, line * 0.6f, 1f));
            }
            K.Place("AxisX", t, MK.Quad(), pal.graphAxis, new Vector3(0.03f * plot.x, o.y, 0f), Quaternion.identity, new Vector3(plot.x * 1.06f, line * 1.6f, 1f));
            K.Place("AxisY", t, MK.Quad(), pal.graphAxis, new Vector3(o.x, 0.03f * plot.y, 0f), Quaternion.identity, new Vector3(line * 1.6f, plot.y * 1.06f, 1f));
            K.Place("ArrowX", t, MK.Pointer(), pal.graphAxis, new Vector3(o.x + plot.x * 1.07f, o.y, 0f), Quaternion.Euler(0, 0, 90), Vector3.one * line * 6f);
            K.Place("ArrowY", t, MK.Pointer(), pal.graphAxis, new Vector3(o.x, o.y + plot.y * 1.07f, 0f), Quaternion.Euler(0, 0, 180), Vector3.one * line * 6f);
            var timeTicks = new TMP_Text[5];
            var speedTicks = new TMP_Text[5];
            for (int i = 0; i < 5; i++)
            {
                timeTicks[i] = K.Text(t, "TickT" + i, (i * 5).ToString(), new Vector3(o.x + plot.x * i / 4f, o.y - em * 0.9f, -0.01f), new Vector2(em * 3f, em * 1.2f), em, Color.white, TextAlignmentOptions.Center, FontStyles.Normal, false, false);
                speedTicks[i] = K.Text(t, "TickV" + i, (i * 5).ToString(), new Vector3(o.x - em * 1.1f, o.y + plot.y * i / 4f, -0.01f), new Vector2(em * 2f, em * 1.2f), em, Color.white, TextAlignmentOptions.Right, FontStyles.Normal, false, false);
            }
            K.Text(t, "AxisTitleX", "Time (s)", new Vector3(0f, o.y - em * 2.1f, -0.01f), new Vector2(plot.x, em * 1.4f), em * 1.05f, Color.white, TextAlignmentOptions.Center, FontStyles.Normal, false, false);
            K.Text(t, "AxisTitleY", "Speed\n(m/s)", new Vector3(o.x - em * 3.6f, o.y + plot.y * 0.8f, -0.01f), new Vector2(em * 4f, em * 3f), em * 1.05f, Color.white, TextAlignmentOptions.Center, FontStyles.Normal, false, false);
            var trace = K.Node("Trace", t, Vector3.zero);
            trace.AddComponent<MeshFilter>();
            var tr = trace.AddComponent<MeshRenderer>();
            tr.sharedMaterial = pal.graphTrace;
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var dots = new Transform[8];
            for (int i = 0; i < dots.Length; i++)
            {
                var d = K.Place("Dot" + i, t, MK.Disc(16), pal.graphDot, Vector3.zero, Quaternion.identity, Vector3.one * line * 4.5f);
                d.gameObject.SetActive(false);
                dots[i] = d.transform;
            }
            var hl = K.Place("Highlight", t, MK.Quad(), pal.graphHighlight, Vector3.zero, Quaternion.identity, Vector3.one);
            hl.gameObject.SetActive(false);
            Transform Callout(string n, out TMP_Text text)
            {
                var c = K.Node(n, t, Vector3.zero).transform;
                K.Place("Box", c, MK.RoundedPanel(em * 6.4f, em * 2.4f, em * 0.1f, em * 0.4f), pal.callout, new Vector3(0, 0, 0f), Quaternion.identity, Vector3.one);
                K.Place("Tail", c, MK.Pointer(), pal.callout, new Vector3(-em * 1.4f, -em * 1.45f, 0f), Quaternion.identity, Vector3.one * em * 0.9f);
                text = K.Text(c, "Text", "Speed increases", new Vector3(0, 0, -em * 0.12f), new Vector2(em * 6.2f, em * 2.3f), em * 0.82f, ML.Hex(0x10224A), TextAlignmentOptions.Center, FontStyles.Normal, false, true);
                c.gameObject.SetActive(false);
                return c;
            }
            var up = Callout("CalloutRising", out var upText);
            var down = Callout("CalloutFalling", out var downText);
            var g = root.AddComponent<NumSpeedTimeGraph>();
            g.recorder = recorder;
            g.plotSize = plot;
            g.plotOrigin = o;
            g.trace = trace.GetComponent<MeshFilter>();
            g.traceWidth = plot.y * 0.03f;
            g.dots = dots;
            g.highlight = hl.transform;
            g.timeTicks = timeTicks;
            g.speedTicks = speedTicks;
            g.risingCallout = up; g.risingText = upText;
            g.fallingCallout = down; g.fallingText = downText;
            g.localZ = -Mathf.Max(0.004f, plot.y * 0.01f);
            K.SetLayer(root, K.UILayer);
            return g;
        }

        // ------------------------------------------------------------------ checkpoint cards

        static NumCheckpointLabelPresenter BuildCards(Transform parent, NumMotionRecorder recorder)
        {
            var pal = ML.Materials();
            var root = K.Node("CheckpointCards", parent, Vector3.zero);
            var cards = new NumCheckpointCard[6];
            var anchors = new NumTrackCheckpoint[6];
            for (int i = 0; i < cards.Length; i++)
            {
                var c = K.Node("Card" + i, root.transform, Vector3.zero);
                c.AddComponent<NumWorldBillboard>();
                var face = K.Node("Face", c.transform, Vector3.zero).transform;
                face.localScale = Vector3.one * 1.3f;
                var glow = K.Place("Glow", face, MK.RoundedPanel(3.6f, 2.5f, 0.02f, 0.3f), pal.glow, new Vector3(0, -0.05f, 0.06f), Quaternion.identity, Vector3.one);
                glow.gameObject.SetActive(false);
                var body = K.Place("Body", face, MK.RoundedPanel(3.2f, 1.0f, 0.04f, 0.12f), pal.cardBody, new Vector3(0, 0.45f, 0f), Quaternion.identity, Vector3.one);
                var title = K.Text(face, "Title", "Checkpoint", new Vector3(0, 0.45f, -0.04f), new Vector2(3.1f, 0.95f), 0.34f, Color.white, TextAlignmentOptions.Center, FontStyles.Normal, false, true);
                var border = K.Place("ValueBorder", face, MK.RoundedPanel(2.15f, 0.92f, 0.03f, 0.14f), pal.cardBorder, new Vector3(0, -0.45f, 0.005f), Quaternion.identity, Vector3.one);
                var box = K.Place("ValueBox", face, MK.RoundedPanel(2.0f, 0.78f, 0.04f, 0.12f), pal.cardBox, new Vector3(0, -0.45f, -0.01f), Quaternion.identity, Vector3.one);
                var value = K.Text(face, "Value", "? m/s", new Vector3(0, -0.45f, -0.05f), new Vector2(1.95f, 0.75f), 0.52f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold, true, false);
                K.Place("Pointer", face, MK.Pointer(), pal.cardBorder, new Vector3(0, -1.02f, 0f), Quaternion.identity, new Vector3(0.45f, 0.28f, 1f));
                var stem = K.Place("Stem", face, MK.Quad(), pal.cardBorder, new Vector3(0, -2.55f, 0.01f), Quaternion.identity, new Vector3(0.05f, 2.8f, 1f));
                var card = c.AddComponent<NumCheckpointCard>();
                card.title = title; card.value = value; card.valueBox = box; card.valueBorder = border; card.stem = stem;
                card.bodyRenderers = new Renderer[] { body };
                card.highlightGlow = glow.gameObject;
                K.SetLayer(c, 0);
                cards[i] = card;
                var a = K.Node("Anchor" + i, root.transform, Vector3.zero);
                var dot = K.Place("Dot", a.transform, MK.Sphere(), pal.cardDot, Vector3.zero, Quaternion.identity, Vector3.one * 0.38f);
                K.Place("Ring", a.transform, MK.Ring(0.7f), pal.cardBorder, Vector3.zero, Quaternion.Euler(90f, 0f, 0f), Vector3.one * 0.75f);
                var tc = a.AddComponent<NumTrackCheckpoint>();
                tc.anchorDot = dot;
                card.anchorDot = dot;
                anchors[i] = tc;
            }
            var p = root.AddComponent<NumCheckpointLabelPresenter>();
            p.recorder = recorder;
            p.cards = cards;
            p.anchors = anchors;
            return p;
        }

        // ------------------------------------------------------------------ cockpit panels

        static Transform Panel(Transform parent, string name, Vector3 local, Vector2 size)
        {
            var b = K.Board(parent, name, size, 0.045f, 0.03f);
            b.localPosition = local;
            b.localRotation = Quaternion.LookRotation(local.normalized, Vector3.up);
            return b;
        }

        /// <summary>Places a cockpit panel far from the seat (VR comfort): direction from yaw/pitch, distance in metres,
        /// uniform scale so text stays readable; the face turns toward the eye.</summary>
        static void Far(Transform p, float dist, float yaw, float pitch, float scale)
        {
            Vector3 pos = Quaternion.Euler(-pitch, yaw, 0f) * Vector3.forward * dist;
            p.localPosition = pos;
            p.localRotation = Quaternion.LookRotation(pos.normalized, Vector3.up);
            p.localScale = Vector3.one * scale;
        }

        static void BuildCockpitPanels(Transform worldUI, NumMotionRecorder recorder, Transform eye, Refs r)
        {
            var root = K.Node("CockpitPanels", worldUI, Vector3.zero);
            var follow = root.AddComponent<NumFollowAnchor>();
            follow.target = eye;
            follow.followPitch = true;
            r.cockpitPanels = root.transform;
            var t = root.transform;
            const float z = -0.022f;

            // introduction + objective
            var intro = Panel(t, "IntroPanel", new Vector3(0f, -0.12f, 1.7f), new Vector2(1.5f, 1.0f));
            var ip = intro.gameObject.AddComponent<NumInstructionPresenter>();
            ip.introPanel = intro.gameObject;
            ip.introTitle = K.Text(intro, "Title", "LEVEL 1", new Vector3(0, 0.36f, z), new Vector2(1.38f, 0.2f), 0.058f, K.Yellow, TextAlignmentOptions.Center, FontStyles.Bold, true, true);
            ip.introObjective = K.Text(intro, "Objective", "", new Vector3(0, 0.13f, z), new Vector2(1.36f, 0.22f), 0.04f, Color.white);
            ip.introControls = K.Text(intro, "Controls", "", new Vector3(0, -0.07f, z), new Vector2(1.36f, 0.14f), 0.026f, K.Cyan);
            ip.introSetup = K.Text(intro, "Setup", "", new Vector3(0, -0.2f, z), new Vector2(1.36f, 0.1f), 0.034f, Color.white);
            ip.startButton = K.Button(intro, "StartButton", "START  \u25B6", new Vector3(0, -0.33f, z), new Vector2(0.5f, 0.13f), K.Green, 0.055f);
            ip.recenterButton = K.Button(intro, "RecenterButton", "RECENTER", new Vector3(-0.5f, -0.33f, z), new Vector2(0.34f, 0.1f), K.Grey, 0.034f);
            ip.comfortButton = K.Button(intro, "ComfortButton", "COMFORT", new Vector3(0.43f, -0.33f, z), new Vector2(0.28f, 0.1f), K.Grey, 0.034f);
            ip.creditsButton = K.Button(intro, "CreditsButton", "CREDITS", new Vector3(0.62f, -0.43f, z), new Vector2(0.22f, 0.07f), K.Grey, 0.026f);
            var obj = Panel(t, "ObjectiveBoard", new Vector3(-1.0f, -0.62f, 1.3f), new Vector2(0.62f, 0.34f));
            ip.objectiveBoard = obj.gameObject;
            ip.objectiveTitle = K.Text(obj, "Title", "", new Vector3(0, 0.1f, z), new Vector2(0.56f, 0.1f), 0.026f, K.Yellow, TextAlignmentOptions.Center, FontStyles.Bold);
            ip.objectiveBody = K.Text(obj, "Body", "", new Vector3(0, -0.05f, z), new Vector2(0.56f, 0.2f), 0.024f, Color.white);
            Far(intro, 4.2f, 0f, 3f, 1.8f);
            Far(obj, 3.6f, -40f, -4f, 1.8f);
            r.instruction = ip;

            // question console (prediction / checkpoint challenge)
            var con = Panel(t, "PredictionConsole", new Vector3(0f, -0.1f, 1.65f), new Vector2(1.55f, 1.08f));
            var cp = con.gameObject.AddComponent<NumPredictionConsolePresenter>();
            cp.panel = con.gameObject;
            cp.header = K.Text(con, "Header", "PREDICT", new Vector3(0, 0.44f, z), new Vector2(1.4f, 0.1f), 0.064f, K.Yellow, TextAlignmentOptions.Center, FontStyles.Bold, true);
            cp.progress = K.Text(con, "Progress", "", new Vector3(0, 0.36f, z), new Vector2(1.4f, 0.06f), 0.03f, K.Cyan);
            cp.prompt = K.Text(con, "Prompt", "", new Vector3(0, 0.22f, z), new Vector2(1.42f, 0.22f), 0.045f, Color.white);
            cp.choices = new NumWorldButton[4];
            for (int i = 0; i < 4; i++) cp.choices[i] = K.Button(con, "Choice" + (i + 1), "", new Vector3(0, 0.04f - i * 0.125f, z), new Vector2(1.36f, 0.105f), K.Blue, 0.036f);
            cp.feedback = K.Text(con, "Feedback", "", new Vector3(-0.17f, -0.46f, z), new Vector2(1.1f, 0.13f), 0.03f, Color.white, TextAlignmentOptions.Left);
            K.Text(con, "Hint", "Point and pull the trigger \u2022 or click \u2022 or press 1-4", new Vector3(0f, -0.36f, z), new Vector2(1.4f, 0.05f), 0.024f, K.Cyan);
            cp.continueButton = K.Button(con, "Continue", "CONTINUE", new Vector3(0.56f, -0.46f, z), new Vector2(0.32f, 0.1f), K.Green, 0.04f);
            Far(con, 4.2f, 0f, 3f, 1.7f);
            r.console = cp;

            // result popup
            var pop = Panel(t, "LevelResultPopup", new Vector3(0f, 0.04f, 2.1f), new Vector2(1.9f, 1.04f));
            var pp = pop.gameObject.AddComponent<NumLevelResultPopup>();
            pp.panel = pop.gameObject;
            pp.title = K.Text(pop, "Title", "LEVEL COMPLETE!", new Vector3(0, 0.41f, z), new Vector2(1.75f, 0.14f), 0.095f, K.Yellow, TextAlignmentOptions.Center, FontStyles.Bold, true, false);
            pp.body = K.Text(pop, "Body", "", new Vector3(-0.36f, 0.0f, z), new Vector2(1.05f, 0.62f), 0.032f, Color.white, TextAlignmentOptions.TopLeft);
            pp.values = K.Text(pop, "Values", "", new Vector3(0.53f, 0.0f, z), new Vector2(0.72f, 0.62f), 0.031f, Color.white, TextAlignmentOptions.TopLeft);
            pp.primary = K.Button(pop, "Primary", "NEXT LEVEL", new Vector3(0.38f, -0.4f, z), new Vector2(0.62f, 0.12f), K.Green, 0.046f);
            pp.secondary = K.Button(pop, "Secondary", "REPLAY WITH NEW SETUP", new Vector3(-0.38f, -0.4f, z), new Vector2(0.72f, 0.12f), K.Blue, 0.038f);
            Far(pop, 4.6f, 0f, 4f, 1.8f);
            r.popup = pp;

            // final quiz
            var qz = Panel(t, "FinalQuizPanel", new Vector3(0f, -0.06f, 1.7f), new Vector2(1.55f, 1.05f));
            var qp = qz.gameObject.AddComponent<NumFinalQuizPresenter>();
            qp.panel = qz.gameObject;
            qp.header = K.Text(qz, "Header", "FINAL CHECK", new Vector3(0, 0.43f, z), new Vector2(1.4f, 0.1f), 0.07f, K.Yellow, TextAlignmentOptions.Center, FontStyles.Bold, true);
            qp.progress = K.Text(qz, "Progress", "Question 1 of 3", new Vector3(0, 0.34f, z), new Vector2(1.4f, 0.06f), 0.034f, K.Cyan);
            qp.prompt = K.Text(qz, "Prompt", "", new Vector3(0, 0.21f, z), new Vector2(1.42f, 0.2f), 0.047f, Color.white);
            qp.choices = new NumWorldButton[4];
            for (int i = 0; i < 4; i++) qp.choices[i] = K.Button(qz, "Choice" + (i + 1), "", new Vector3(0, 0.03f - i * 0.12f, z), new Vector2(1.3f, 0.1f), K.Blue, 0.038f);
            qp.feedback = K.Text(qz, "Feedback", "", new Vector3(-0.17f, -0.44f, z), new Vector2(1.1f, 0.13f), 0.03f, Color.white, TextAlignmentOptions.Left);
            K.Text(qz, "Hint", "Point and pull the trigger \u2022 or click \u2022 or press 1-4", new Vector3(0f, -0.35f, z), new Vector2(1.4f, 0.05f), 0.024f, K.Cyan);
            qp.nextButton = K.Button(qz, "Next", "NEXT", new Vector3(0.56f, -0.44f, z), new Vector2(0.32f, 0.1f), K.Green, 0.04f);
            Far(qz, 4.2f, 0f, 3f, 1.7f);
            r.quiz = qp;

            // credits
            var cr = Panel(t, "CreditsPanel", new Vector3(0f, 0.05f, 1.6f), new Vector2(1.3f, 0.85f));
            var crp = cr.gameObject.AddComponent<NumCreditsPresenter>();
            crp.panel = cr.gameObject;
            crp.body = K.Text(cr, "Body", "", new Vector3(0, 0.05f, z), new Vector2(1.18f, 0.66f), 0.034f, Color.white);
            crp.closeButton = K.Button(cr, "Close", "CLOSE", new Vector3(0, -0.34f, z), new Vector2(0.3f, 0.09f), K.Grey, 0.036f);
            crp.attribution = NumGlbImportMenu.InGameCredits();
            Far(cr, 4.0f, 0f, 2f, 1.9f);
            r.credits = crp;

            // pause & comfort
            var pa = Panel(t, "PausePanel", new Vector3(0f, -0.04f, 1.5f), new Vector2(1.3f, 1.05f));
            var pz = pa.gameObject.AddComponent<NumPausePresenter>();
            pz.panel = pa.gameObject;
            K.Text(pa, "Title", "PAUSED \u2022 COMFORT", new Vector3(0, 0.43f, z), new Vector2(1.2f, 0.1f), 0.06f, K.Yellow, TextAlignmentOptions.Center, FontStyles.Bold, true);
            pz.resume = K.Button(pa, "Resume", "RESUME", new Vector3(-0.3f, 0.28f, z), new Vector2(0.55f, 0.1f), K.Green, 0.04f);
            pz.recenter = K.Button(pa, "Recenter", "RECENTER", new Vector3(0.3f, 0.28f, z), new Vector2(0.55f, 0.1f), K.Blue, 0.04f);
            pz.vignette = K.Button(pa, "Vignette", "VIGNETTE", new Vector3(-0.3f, 0.15f, z), new Vector2(0.55f, 0.1f), K.Grey, 0.034f);
            pz.horizon = K.Button(pa, "Horizon", "HORIZON", new Vector3(0.3f, 0.15f, z), new Vector2(0.55f, 0.1f), K.Grey, 0.034f);
            pz.reducedSpeed = K.Button(pa, "SlowRide", "SLOW RIDE", new Vector3(-0.3f, 0.02f, z), new Vector2(0.55f, 0.1f), K.Grey, 0.034f);
            pz.audioButton = K.Button(pa, "Sound", "SOUND", new Vector3(0.3f, 0.02f, z), new Vector2(0.55f, 0.1f), K.Grey, 0.034f);
            pz.haptics = K.Button(pa, "Haptics", "HAPTICS", new Vector3(-0.3f, -0.11f, z), new Vector2(0.55f, 0.1f), K.Grey, 0.034f);
            pz.credits = K.Button(pa, "Credits", "CREDITS", new Vector3(0.3f, -0.11f, z), new Vector2(0.55f, 0.1f), K.Grey, 0.034f);
            pz.emergency = K.Button(pa, "Emergency", "EMERGENCY STOP", new Vector3(0f, -0.26f, z), new Vector2(0.8f, 0.11f), K.Red, 0.042f);
            pz.status = K.Text(pa, "Status", "", new Vector3(0, -0.41f, z), new Vector2(1.18f, 0.12f), 0.026f, K.Cyan);
            Far(pa, 3.8f, 0f, 3f, 1.6f);
            r.pause = pz;

            // live evidence graph (G)
            var ev = Panel(t, "EvidenceGraphPanel", new Vector3(1.3f, 0.12f, 1.85f), new Vector2(1.35f, 0.92f));
            K.Text(ev, "Heading", "SPEED vs TIME  (live)", new Vector3(0, 0.37f, z), new Vector2(1.2f, 0.1f), 0.05f, K.Yellow, TextAlignmentOptions.Center, FontStyles.Bold, true);
            r.evidenceGraph = BuildGraph(ev, recorder, new Vector3(0.07f, -0.04f, z * 0.6f), new Vector2(0.95f, 0.5f), 0.036f);
            Far(ev, 4.8f, 40f, 3f, 2.0f);
            r.evidencePanel = ev.gameObject;

            // toast
            var toastRoot = K.Node("Toast", t, new Vector3(0f, -0.52f, 1.3f));
            toastRoot.transform.localRotation = Quaternion.LookRotation(toastRoot.transform.localPosition.normalized, Vector3.up);
            K.Badge(toastRoot.transform, "Back", Vector3.zero, new Vector2(1.25f, 0.11f), ML.Materials().navyLight, 0.4f);
            var tf = toastRoot.AddComponent<NumFeedbackPresenter>();
            tf.root = toastRoot;
            tf.text = K.Text(toastRoot.transform, "Text", "", new Vector3(0, 0, -0.02f), new Vector2(1.2f, 0.1f), 0.032f, Color.white);
            K.SetLayer(toastRoot, K.UILayer);
            Far(toastRoot.transform, 3.4f, 0f, -11f, 2.0f);
            r.toast = tf;

            // completion (3/3 with no next-topic scene configured)
            var done = Panel(t, "CompletionPanel", new Vector3(0f, 0.62f, 2.3f), new Vector2(1.4f, 0.36f));
            K.Text(done, "Text", "LESSON COMPLETE \u2714\nNon-uniform motion mastered", new Vector3(0, 0, z), new Vector2(1.3f, 0.3f), 0.06f, K.Yellow, TextAlignmentOptions.Center, FontStyles.Bold, true);
            Far(done, 5f, 0f, 13f, 2.0f);
            r.completionPanel = done.gameObject;
            K.SetLayer(root, K.UILayer);
        }
    }
}