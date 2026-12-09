using TMPro;
using UnityEngine;
using MF = TeachingAndLearning.UniformMotionVR.EditorTools.UniformMotionMaterialFactory;
using MK = TeachingAndLearning.UniformMotionVR.EditorTools.UniformMotionMeshKit;
using UI = TeachingAndLearning.UniformMotionVR.EditorTools.UniformMotionUIKit;

namespace TeachingAndLearning.UniformMotionVR.EditorTools
{
    /// <summary>Builds every world-space board and popup at the screen positions of the reference composition and
    /// wires their components.</summary>
    public static class UniformMotionUIBuilder
    {
        public sealed class Result
        {
            public UniformMotionHUD hud;
            public UniformPhysicsPanel physics;
            public UniformBriefingPanel briefing, topic;
            public UniformPredictionPanel prediction;
            public UniformEvidencePanel evidence;
            public UniformPositionTimeGraph graph;
            public UniformFailurePanel failure;
            public UniformLevelCompletePanel complete;
            public UniformPausePanel pause;
            public UniformQuizController quiz;
            public UniformQuizQuestionView[] quizViews = new UniformQuizQuestionView[3];
            public UniformHudFollower follower;
        }

        const float Z = UI.FrontZ;
        static readonly Color White = Color.white;

        public static Result Build(Transform worldUI, UniformQuizQuestion[] questions)
        {
            var r = new Result();
            var p = MF.Materials();

            // ---------------- header: "2. BALL TARGET CHALLENGE" + corrected subtitle
            var header = UI.ScreenBoard(worldUI, "HeaderBoard", 0.012f, 0.02f, 0.49f, 0.168f, 6.5f, 0.09f, out Vector2 hs);
            var badge = UI.Badge(header, "NumberBadge", new Vector3(-hs.x * 0.5f + 0.62f, 0.12f, Z + 0.006f), new Vector2(0.86f, 0.74f), p.badgeBlue);
            UI.Text(badge.transform, "Number", "2.", new Vector3(0f, 0f, -0.03f), new Vector2(0.86f, 0.74f), 0.5f, White, TextAlignmentOptions.Center, FontStyles.Bold, true);
            UI.Text(header, "Title", "BALL <color=#FFC928>TARGET</color> CHALLENGE", new Vector3(0.45f, 0.17f, Z), new Vector2(hs.x - 1.3f, 0.6f), 0.36f, White, TextAlignmentOptions.Center, FontStyles.Bold, true);
            UI.Text(header, "Subtitle", "Observe constant motion and predict where the target will be.", new Vector3(0.45f, -0.3f, Z), new Vector2(hs.x - 1.2f, 0.4f), 0.165f, White, TextAlignmentOptions.Center);

            // ---------------- HOW TO PLAY
            var how = UI.ScreenBoard(worldUI, "HowToPlayBoard", 0.56f, 0.02f, 0.79f, 0.24f, 6.5f, 0.08f, out Vector2 ws);
            UI.Text(how, "Heading", "HOW TO PLAY", new Vector3(0f, ws.y * 0.5f - 0.24f, Z), new Vector2(ws.x - 0.3f, 0.3f), 0.24f, UI.Yellow, TextAlignmentOptions.Left, FontStyles.Bold, true);
            string[] steps =
            {
                "Grab the ball, put it in the launcher.",
                "Observe the distance, speed or motion.",
                "Predict the time, or place your marker.",
                "Launch to hit the target on time."
            };
            Material[] stepColors = { p.badgeBlue, p.badgeOrange, p.badgeGreen, p.badgeRed };
            for (int i = 0; i < 4; i++)
            {
                float y = ws.y * 0.5f - 0.58f - i * 0.29f;
                var dot = UI.Place("Step" + (i + 1) + "Dot", how, MK.Ring(0f, 0.11f, 20), stepColors[i], new Vector3(-ws.x * 0.5f + 0.28f, y, Z + 0.004f), Quaternion.identity, Vector3.one);
                dot.gameObject.layer = UI.UILayer;
                UI.Text(how, "Step" + (i + 1) + "Num", (i + 1).ToString(), new Vector3(-ws.x * 0.5f + 0.28f, y, Z - 0.004f), new Vector2(0.22f, 0.22f), 0.15f, White, TextAlignmentOptions.Center, FontStyles.Bold);
                UI.Text(how, "Step" + (i + 1), steps[i], new Vector3(0.22f, y, Z), new Vector2(ws.x - 0.75f, 0.28f), 0.118f, White, TextAlignmentOptions.Left);
            }

            // ---------------- PHYSICS (corrected: constant velocity, straight-line diagram)
            var phys = UI.ScreenBoard(worldUI, "PhysicsBoard", 0.805f, 0.02f, 0.988f, 0.24f, 6.5f, 0.08f, out Vector2 ps);
            UI.Text(phys, "Heading", "PHYSICS", new Vector3(0f, ps.y * 0.5f - 0.24f, Z), new Vector2(ps.x - 0.3f, 0.3f), 0.24f, UI.Yellow, TextAlignmentOptions.Left, FontStyles.Bold, true);
            var lines = UI.Text(phys, "Lines", "", new Vector3(0.05f, 0.08f, Z), new Vector2(ps.x - 0.35f, 0.8f), 0.118f, White, TextAlignmentOptions.TopLeft);
            r.physics = phys.gameObject.AddComponent<UniformPhysicsPanel>();
            r.physics.linesText = lines;
            r.physics.SetFocus(UniformMotionLevelId.Level1StationaryTargets);
            float dy = -ps.y * 0.5f + 0.27f;
            float x0 = -ps.x * 0.5f + 0.3f, step = (ps.x - 0.75f) / 3f;
            UI.Place("Track", phys, MK.Cube, p.graphAxis, new Vector3(0f, dy, Z), Quaternion.identity, new Vector3(ps.x - 0.4f, 0.015f, 0.01f)).gameObject.layer = UI.UILayer;
            for (int i = 0; i < 4; i++)
            {
                UI.Place("Dot" + i, phys, MK.Ring(0f, 0.045f, 14), p.yellow, new Vector3(x0 + i * step, dy, Z - 0.004f), Quaternion.identity, Vector3.one).gameObject.layer = UI.UILayer;
                UI.Text(phys, "T" + i, i + " s", new Vector3(x0 + i * step, dy - 0.12f, Z), new Vector2(0.4f, 0.14f), 0.08f, UI.Cyan, TextAlignmentOptions.Center);
            }
            UI.Place("Arrow", phys, MK.Arrow(0.12f, 0.4f), p.cyan, new Vector3(x0 + 3f * step + 0.05f, dy, Z - 0.004f), Quaternion.LookRotation(Vector3.right, Vector3.back), new Vector3(1f, 1f, 0.28f)).gameObject.layer = UI.UILayer;

            // ---------------- left: level badge + objective
            var badgeRoot = UI.ScreenRoot(worldUI, "LevelBadge", 0.08f, 0.28f, 5f);
            Vector2 bs = UniformMotionLayout.ScreenSize(0.14f, 0.066f, 5f);
            UI.Place("Shadow", badgeRoot, MK.RoundedPanel(bs.x + 0.06f, bs.y + 0.06f, 0.03f, 0.08f), p.frame, new Vector3(0f, 0f, 0.01f), Quaternion.identity, Vector3.one).gameObject.layer = UI.UILayer;
            var badgeFill = UI.Badge(badgeRoot, "Fill", Vector3.zero, bs, p.badgeBlue);
            var badgeText = UI.Text(badgeRoot, "Text", "LEVEL 1", new Vector3(0f, 0f, Z), bs, 0.25f, White, TextAlignmentOptions.Center, FontStyles.Bold, true);
            var objective = UI.ScreenBoard(worldUI, "ObjectiveBoard", 0.006f, 0.315f, 0.205f, 0.445f, 5f, 0.06f, out Vector2 os);
            var objText = UI.Text(objective, "Objective", "", new Vector3(0f, 0f, Z), new Vector2(os.x - 0.25f, os.y - 0.14f), 0.19f, White, TextAlignmentOptions.Left);

            // ---------------- right: TARGETS counter (wooden sign) and speed / future-position card
            var counter = UI.ScreenBoard(worldUI, "TargetCounterSign", 0.835f, 0.3f, 0.99f, 0.395f, 5f, 0.06f, out Vector2 cs, MF.UIColor(MF.Hex(0x9B5E2C)), p.frame);
            var counterText = UI.Text(counter, "Text", "TARGETS: 0/3", new Vector3(0f, 0f, Z), cs, 0.2f, UI.Yellow, TextAlignmentOptions.Center, FontStyles.Bold, true);
            var card = UI.ScreenBoard(worldUI, "TargetInfoCard", 0.835f, 0.255f, 0.99f, 0.43f, 5f, 0.05f, out Vector2 ks, p.navy, MF.UIColor(MF.Hex(0x2B5DA8)));
            var infoTitle = UI.Text(card, "Title", "TARGET SPEED", new Vector3(0f, ks.y * 0.5f - 0.2f, Z), new Vector2(ks.x - 0.15f, 0.25f), 0.13f, White, TextAlignmentOptions.Center, FontStyles.Bold);
            var infoValue = UI.Text(card, "Value", "2 m/s", new Vector3(0f, 0.02f, Z), new Vector2(ks.x - 0.15f, 0.4f), 0.3f, UI.Cyan, TextAlignmentOptions.Center, FontStyles.Bold, true);
            var infoSub = UI.Text(card, "Sub", "", new Vector3(0f, -ks.y * 0.5f + 0.22f, Z), new Vector2(ks.x - 0.12f, 0.36f), 0.1f, White, TextAlignmentOptions.Center);
            card.gameObject.SetActive(false);

            // ---------------- telemetry board (right, lower)
            var tele = UI.ScreenBoard(worldUI, "TelemetryBoard", 0.835f, 0.445f, 0.99f, 0.6f, 4.2f, 0.04f, out Vector2 ts);
            var teleText = UI.Text(tele, "Text", "", new Vector3(0f, 0f, Z), new Vector2(ts.x - 0.14f, ts.y - 0.08f), 0.085f, White, TextAlignmentOptions.Left);

            // ---------------- instruction strip (bottom centre) and toast
            var strip = UI.ScreenBoard(worldUI, "InstructionStrip", 0.45f, 0.875f, 0.985f, 0.945f, 1.3f, 0.012f, out Vector2 ss, p.navy, MF.UIColor(MF.Hex(0x2B5DA8)));
            var instr = UI.Text(strip, "Text", "", new Vector3(0f, 0f, Z), new Vector2(ss.x - 0.08f, ss.y), 0.021f, White, TextAlignmentOptions.Center, FontStyles.Bold);
            var toastRoot = UI.ScreenRoot(worldUI, "Toast", 0.5f, 0.33f, 4f);
            var toast = UI.Text(toastRoot, "Text", "", Vector3.zero, new Vector2(4f, 0.5f), 0.3f, UI.Yellow, TextAlignmentOptions.Center, FontStyles.Bold, true);
            toast.gameObject.SetActive(false);

            r.hud = worldUI.gameObject.AddComponent<UniformMotionHUD>();
            r.hud.levelBadgeText = badgeText;
            r.hud.levelBadgeFill = badgeFill;
            r.hud.objectiveText = objText;
            r.hud.counterRoot = counter.gameObject;
            r.hud.counterText = counterText;
            r.hud.infoCardRoot = card.gameObject;
            r.hud.infoTitle = infoTitle;
            r.hud.infoValue = infoValue;
            r.hud.infoSub = infoSub;
            r.hud.telemetryText = teleText;
            r.hud.instructionText = instr;
            r.hud.toastText = toast;

            r.prediction = BuildPrediction(worldUI);
            BuildEvidence(worldUI, r);
            r.briefing = Modal<UniformBriefingPanel>(worldUI, "BriefingPanel", "START", null, true, out _);
            r.topic = Modal<UniformBriefingPanel>(worldUI, "TopicCompletePanel", "NEXT TOPIC", null, true, out _);
            r.failure = Modal<UniformFailurePanel>(worldUI, "FailurePopup", "CONTINUE TO NEW CHALLENGE", "WATCH ATTEMPT", false, out Transform fr);
            r.failure.hintText = UI.Text(fr, "Hint", "", new Vector3(0f, -0.43f, Z), new Vector2(2.2f, 0.16f), 0.06f, UI.Cyan, TextAlignmentOptions.Center);
            r.complete = Modal<UniformLevelCompletePanel>(worldUI, "LevelCompletePopup", "NEXT LEVEL", "REPLAY SUCCESS", false, out _);
            r.pause = Modal<UniformPausePanel>(worldUI, "PausePanel", "RESUME", null, false, out Transform pr);
            r.pause.seatedButton = UI.Button(pr, "Seated", "HEIGHT: STANDING", new Vector3(-0.78f, -0.18f, Z), new Vector2(0.72f, 0.18f), UI.ButtonGrey, 0.055f);
            r.pause.generousButton = UI.Button(pr, "Generous", "TOLERANCE: NORMAL", new Vector3(0f, -0.18f, Z), new Vector2(0.72f, 0.18f), UI.ButtonGrey, 0.055f);
            r.pause.hapticsButton = UI.Button(pr, "Haptics", "HAPTICS: ON", new Vector3(0.78f, -0.18f, Z), new Vector2(0.72f, 0.18f), UI.ButtonGrey, 0.055f);
            r.pause.turnButton = UI.Button(pr, "Turn", "TURN: SNAP 45\u00B0", new Vector3(0f, -0.42f, Z), new Vector2(0.72f, 0.18f), UI.ButtonGrey, 0.055f);
            r.quiz = BuildQuiz(worldUI, questions, r);

            // everything except the three title boards follows the player lazily (walk / turn anywhere)
            var follow = new System.Collections.Generic.List<Transform>();
            foreach (Transform child in worldUI)
                if (child.name != "HeaderBoard" && child.name != "HowToPlayBoard" && child.name != "PhysicsBoard") follow.Add(child);
            EnlargePanels(worldUI);
            r.follower = worldUI.gameObject.AddComponent<UniformHudFollower>();
            r.follower.panels = follow.ToArray();
            return r;
        }

        /// <summary>
        /// Makes the panels bigger for reading in the headset. Boards that sit together grow as a group about one of the
        /// group's edges, so nothing slides over a neighbour: the corner boards grow upward (the left pair also rises into
        /// the gap under the header), the evidence board grows a little upward (its graph must stay above the ball rack),
        /// the prediction board grows downward (its top edge stays under the telemetry board), and popups and the quiz grow
        /// upward. The instruction strip keeps its size and moves down, clear of the prediction buttons. Each board is
        /// enlarged once only.
        /// </summary>
        public static void EnlargePanels(Transform worldUI)
        {
            foreach (var (names, k, anchor, lift) in EnlargeGroups)
            {
                var members = new System.Collections.Generic.List<Transform>();
                foreach (var n in names) { var t = worldUI.Find(n); if (t != null && t.Find(EnlargedMark) == null) members.Add(t); }
                if (members.Count == 0) continue;
                Vector3 c = Vector3.zero;
                float edge = anchor > 0 ? float.NegativeInfinity : float.PositiveInfinity;
                foreach (var t in members)
                {
                    c += t.position;
                    float half = HalfHeight(t);
                    edge = anchor > 0 ? Mathf.Max(edge, t.position.y + half) : Mathf.Min(edge, t.position.y - half);
                }
                c /= members.Count;
                c.y = edge;
                foreach (var t in members)
                {
                    t.position = c + (t.position - c) * k + Vector3.up * lift;
                    t.localScale *= k;
                    new GameObject(EnlargedMark).transform.SetParent(t, false);
                }
            }
        }

        public const string EnlargedMark = "UM_Enlarged";

        /// <summary>Board groups, growth factor, anchored edge (-1 bottom, +1 top) and an extra rise in metres.</summary>
        public static readonly (string[] names, float k, int anchor, float lift)[] EnlargeGroups =
        {
            (new[] { "LevelBadge", "ObjectiveBoard" }, 1.3f, -1, 0.15f),
            (new[] { "TargetCounterSign", "TargetInfoCard" }, 1.3f, -1, 0f),
            (new[] { "TelemetryBoard" }, 1.3f, -1, 0f),
            (new[] { "EvidencePanel" }, 1.12f, -1, 0f),
            (new[] { "PredictionPanel" }, 1.3f, 1, 0f),
            (new[] { "InstructionStrip" }, 1f, -1, -0.13f),
            (new[] { "Toast" }, 1.3f, -1, 0f),
            (new[] { "BriefingPanel" }, 1.4f, -1, 0f), (new[] { "TopicCompletePanel" }, 1.4f, -1, 0f), (new[] { "FailurePopup" }, 1.4f, -1, 0f),
            (new[] { "LevelCompletePopup" }, 1.4f, -1, 0f), (new[] { "PausePanel" }, 1.4f, -1, 0f),
            (new[] { "QuizPanel" }, 1.3f, -1, 0f),
        };

        /// <summary>Half the world height of a board (from its frame, or the badge's fill), 0 for an empty root.</summary>
        static float HalfHeight(Transform board)
        {
            var frame = board.Find("Frame") ?? board.Find("Fill");
            var mf = frame != null ? frame.GetComponent<MeshFilter>() : null;
            return mf != null && mf.sharedMesh != null ? mf.sharedMesh.bounds.extents.y * frame.lossyScale.y : 0f;
        }

        static UniformPredictionPanel BuildPrediction(Transform worldUI)
        {
            var board = UI.ScreenBoard(worldUI, "PredictionPanel", 0.62f, 0.565f, 0.885f, 0.86f, 1.5f, 0.025f, out Vector2 s);
            var panel = board.gameObject.AddComponent<UniformPredictionPanel>();
            panel.root = board.gameObject;
            float h = s.y;
            panel.promptText = UI.Text(board, "Prompt", "", new Vector3(0f, h * 0.5f - 0.065f, Z), new Vector2(s.x - 0.06f, 0.1f), 0.028f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            var bw = new Vector2(s.x * 0.44f, h * 0.15f);
            for (int i = 0; i < 4; i++)
            {
                float x = (i % 2 == 0 ? -1f : 1f) * s.x * 0.235f;
                float y = h * 0.1f - (i / 2) * h * 0.19f;
                panel.optionButtons[i] = UI.Button(board, "Option" + (i + 1), (i + 1) + ")", new Vector3(x, y, Z), bw, UI.ButtonBlue, 0.03f);
            }
            var row = UI.Node("MarkerRow", board, new Vector3(0f, h * 0.02f, 0f));
            panel.markerRow = row;
            panel.nudgeLeft = UI.Button(row.transform, "NudgeLeft", "\u2190", new Vector3(-s.x * 0.36f, 0f, Z), new Vector2(h * 0.18f, h * 0.18f), UI.ButtonBlue, 0.04f);
            panel.nudgeRight = UI.Button(row.transform, "NudgeRight", "\u2192", new Vector3(s.x * 0.36f, 0f, Z), new Vector2(h * 0.18f, h * 0.18f), UI.ButtonBlue, 0.04f);
            panel.markerReadout = UI.Text(row.transform, "Readout", "Marker: \u2014", new Vector3(0f, 0f, Z), new Vector2(s.x * 0.55f, h * 0.18f), 0.036f, UI.Yellow, TextAlignmentOptions.Center, FontStyles.Bold);
            panel.hintText = UI.Text(board, "Hint", "", new Vector3(0f, -h * 0.25f, Z), new Vector2(s.x - 0.06f, h * 0.14f), 0.022f, UI.Cyan, TextAlignmentOptions.Center);
            panel.confirmButton = UI.Button(board, "Confirm", "CONFIRM", new Vector3(s.x * 0.17f, -h * 0.5f + h * 0.11f, Z), new Vector2(s.x * 0.5f, h * 0.14f), UI.ButtonGreen, 0.032f);
            panel.hintButton = UI.Button(board, "Hint", "HINT (H)", new Vector3(-s.x * 0.29f, -h * 0.5f + h * 0.11f, Z), new Vector2(s.x * 0.3f, h * 0.14f), UI.ButtonOrange, 0.026f);
            board.gameObject.SetActive(false);
            return panel;
        }

        static void BuildEvidence(Transform worldUI, Result r)
        {
            var p = MF.Materials();
            var board = UI.ScreenBoard(worldUI, "EvidencePanel", 0.012f, 0.455f, 0.27f, 0.77f, 2.4f, 0.04f, out Vector2 s);
            var ev = board.gameObject.AddComponent<UniformEvidencePanel>();
            ev.root = board.gameObject;
            ev.titleText = UI.Text(board, "Title", "EVIDENCE", new Vector3(0f, s.y * 0.5f - 0.08f, Z), new Vector2(s.x - 0.1f, 0.12f), 0.065f, UI.Yellow, TextAlignmentOptions.Center, FontStyles.Bold, true);
            ev.bodyText = UI.Text(board, "Body", "", new Vector3(0f, s.y * 0.5f - 0.3f, Z), new Vector2(s.x - 0.12f, 0.32f), 0.04f, Color.white, TextAlignmentOptions.TopLeft);

            // position-time graph (secondary evidence) in the lower part of the same board
            var graphGo = UI.Node("PositionTimeGraph", board, new Vector3(0.06f, -s.y * 0.5f + 0.27f, Z));
            var g = graphGo.AddComponent<UniformPositionTimeGraph>();
            g.root = graphGo;
            g.plotSize = new Vector2(s.x - 0.42f, 0.36f);
            var area = g.plotSize;
            UI.Place("PlotBack", graphGo.transform, MK.RoundedPanel(area.x + 0.04f, area.y + 0.04f, 0.004f, 0.01f), p.navyLight, new Vector3(0f, 0f, 0.002f), Quaternion.identity, Vector3.one).gameObject.layer = UI.UILayer;
            Line(graphGo.transform, "AxisT", p.graphAxis, new Vector3(-area.x * 0.5f, -area.y * 0.5f, -0.006f), new Vector3(area.x * 0.5f, -area.y * 0.5f, -0.006f), 0.006f);
            Line(graphGo.transform, "AxisX", p.graphAxis, new Vector3(-area.x * 0.5f, -area.y * 0.5f, -0.006f), new Vector3(-area.x * 0.5f, area.y * 0.5f, -0.006f), 0.006f);
            g.targetLine = Line(graphGo.transform, "TargetLine", p.graphTarget, Vector3.zero, Vector3.zero, 0.012f);
            g.ballLine = Line(graphGo.transform, "BallLine", p.graphBall, Vector3.zero, Vector3.zero, 0.01f);
            g.markerPoint = UI.Place("MarkerPoint", graphGo.transform, MK.Ring(0f, 0.022f, 12), p.graphMarker, Vector3.zero, Quaternion.identity, Vector3.one).transform;
            g.correctPoint = UI.Place("CorrectPoint", graphGo.transform, MK.Ring(0.012f, 0.03f, 16), p.graphCorrect, Vector3.zero, Quaternion.identity, Vector3.one).transform;
            g.timeTicks = new TextMeshPro[5];
            for (int i = 0; i < 5; i++) g.timeTicks[i] = UI.Text(graphGo.transform, "TTick" + i, i.ToString(), new Vector3(-area.x * 0.5f + area.x * i / 4f, -area.y * 0.5f - 0.035f, -0.006f), new Vector2(0.12f, 0.05f), 0.03f, Color.white);
            g.positionTicks = new TextMeshPro[4];
            for (int i = 0; i < 4; i++) g.positionTicks[i] = UI.Text(graphGo.transform, "XTick" + i, (i * 4).ToString(), new Vector3(-area.x * 0.5f - 0.05f, -area.y * 0.5f + area.y * i / 3f, -0.006f), new Vector2(0.1f, 0.05f), 0.03f, Color.white, TextAlignmentOptions.Right);
            UI.Text(graphGo.transform, "TAxisLabel", "Time (s)", new Vector3(0f, -area.y * 0.5f - 0.075f, -0.006f), new Vector2(0.5f, 0.05f), 0.032f, Color.white);
            g.yAxisLabel = UI.Text(graphGo.transform, "YAxisLabel", "Position (m)", new Vector3(-area.x * 0.5f - 0.13f, 0f, -0.006f), new Vector2(0.5f, 0.05f), 0.032f, Color.white);
            g.yAxisLabel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            g.caption = UI.Text(graphGo.transform, "Caption", "Position-time graph", new Vector3(0f, area.y * 0.5f + 0.035f, -0.006f), new Vector2(area.x, 0.05f), 0.032f, UI.Cyan);
            ev.graph = g;
            UI.MoveToDepth(board, 2.4f, 1.45f);
            r.evidence = ev;
            r.graph = g;
            board.gameObject.SetActive(false);
        }

        static LineRenderer Line(Transform parent, string name, Material m, Vector3 a, Vector3 b, float width)
        {
            var go = UI.Node(name, parent, Vector3.zero);
            go.layer = UI.UILayer;
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.positionCount = 2;
            lr.SetPosition(0, a);
            lr.SetPosition(1, b);
            lr.widthMultiplier = width;
            lr.sharedMaterial = m;
            lr.alignment = LineAlignment.TransformZ;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.numCapVertices = 2;
            return lr;
        }

        static T Modal<T>(Transform worldUI, string name, string primary, string secondary, bool accent, out Transform board) where T : UniformModalPanel
        {
            board = UI.ScreenBoard(worldUI, name, 0.265f, 0.155f, 0.735f, 0.7f, 2.7f, 0.06f, out Vector2 s);
            var panel = board.gameObject.AddComponent<T>();
            panel.root = board.gameObject;
            panel.titleText = UI.Text(board, "Title", name, new Vector3(0f, s.y * 0.5f - 0.2f, Z), new Vector2(s.x - 0.25f, 0.26f), 0.13f, UI.Yellow, TextAlignmentOptions.Center, FontStyles.Bold, true);
            panel.bodyText = UI.Text(board, "Body", "", new Vector3(0f, -0.02f, Z), new Vector2(s.x - 0.32f, s.y - 0.9f), 0.068f, Color.white, TextAlignmentOptions.Center);
            float by = -s.y * 0.5f + 0.17f;
            if (secondary == null) panel.primaryButton = UI.Button(board, "Primary", primary, new Vector3(0f, by, Z), new Vector2(1.1f, 0.18f), UI.ButtonGreen, 0.07f);
            else
            {
                panel.primaryButton = UI.Button(board, "Primary", primary, new Vector3(0.52f, by, Z), new Vector2(1.2f, 0.18f), UI.ButtonGreen, 0.06f);
                panel.secondaryButton = UI.Button(board, "Secondary", secondary, new Vector3(-0.66f, by, Z), new Vector2(0.9f, 0.18f), UI.ButtonBlue, 0.06f);
            }
            UI.MoveToDepth(board, 2.7f, 1.3f);
            if (accent && panel is UniformBriefingPanel bp)
            {
                bp.accentBar = UI.Place("AccentBar", board, MK.RoundedPanel(s.x - 0.3f, 0.035f, 0.01f, 0.012f), MF.UIColor(Color.white), new Vector3(0f, s.y * 0.5f - 0.36f, Z + 0.008f), Quaternion.identity, Vector3.one);
                bp.accentBar.gameObject.layer = UI.UILayer;
            }
            board.gameObject.SetActive(false);
            return panel;
        }

        static UniformQuizController BuildQuiz(Transform worldUI, UniformQuizQuestion[] questions, Result r)
        {
            var board = UI.ScreenBoard(worldUI, "QuizPanel", 0.165f, 0.04f, 0.835f, 0.86f, 2.9f, 0.06f, out Vector2 s);
            var quiz = board.gameObject.AddComponent<UniformQuizController>();
            quiz.root = board.gameObject;
            UI.Text(board, "Title", "FINAL CHECK \u2014 UNIFORM MOTION", new Vector3(0f, s.y * 0.5f - 0.17f, Z), new Vector2(s.x - 0.3f, 0.22f), 0.12f, UI.Yellow, TextAlignmentOptions.Center, FontStyles.Bold, true);
            float top = s.y * 0.5f - 0.42f;
            float bw = (s.x - 0.5f) / 3f;
            for (int q = 0; q < 3; q++)
            {
                float y = top - q * 0.68f;
                var block = UI.Node("Question" + (q + 1), board, new Vector3(0f, y, 0f));
                var view = block.AddComponent<UniformQuizQuestionView>();
                view.promptText = UI.Text(block.transform, "Prompt", "", new Vector3(0f, 0f, Z), new Vector2(s.x - 0.4f, 0.2f), 0.068f, Color.white, TextAlignmentOptions.Left);
                view.focusMarker = UI.Text(block.transform, "Focus", "\u2192", new Vector3(-s.x * 0.5f + 0.12f, 0f, Z), new Vector2(0.12f, 0.12f), 0.07f, UI.Yellow);
                for (int k = 0; k < 3; k++)
                    view.optionButtons[k] = UI.Button(block.transform, "Option" + (k + 1), "", new Vector3(-s.x * 0.5f + 0.25f + bw * 0.5f + k * (bw + 0.05f), -0.24f, Z), new Vector2(bw, 0.2f), UI.ButtonBlue, 0.05f);
                quiz.views[q] = view;
                r.quizViews[q] = view;
            }
            quiz.questions = questions;
            quiz.submitButton = UI.Button(board, "Submit", "SUBMIT ANSWERS", new Vector3(0.6f, -s.y * 0.5f + 0.18f, Z), new Vector2(1.2f, 0.2f), UI.ButtonGreen, 0.07f);
            quiz.continueButton = UI.Button(board, "Continue", "CONTINUE", new Vector3(0.6f, -s.y * 0.5f + 0.18f, Z), new Vector2(1.2f, 0.2f), UI.ButtonOrange, 0.065f);
            quiz.resultText = UI.Text(board, "Result", "", new Vector3(0f, -s.y * 0.5f + 0.42f, Z), new Vector2(s.x - 0.4f, 0.2f), 0.06f, UI.Cyan, TextAlignmentOptions.Center);
            UI.MoveToDepth(board, 2.9f, 1.4f);
            board.gameObject.SetActive(false);
            return quiz;
        }
    }
}