using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TeachingAndLearning.AccelerationRetardation.EditorTools
{
    /// <summary>
    /// Builds the WorldUI prefab (rig space): console telemetry modules, target-band meters, the compact trace and vertical-motion
    /// panel, the far title / HOW TO PLAY / speed-time boards and the near popups (briefing, results, review, final check, comfort, pause).
    /// Panels use dark navy faces, thick bevelled frames, large white text, yellow headings and cyan numbers.
    /// </summary>
    public static class ArWorldUiPrefabBuilder
    {
        public const string PrefabName = "ArWorldUI.prefab";
        const float GraphMarginTop = 0.16f;
        const float GraphMarginBottom = 0.25f;
        const float GraphMarginLeft = 0.17f;
        static Material M(string key) { return ArMaterialLibraryBuilder.M(key); }
        static TextAlignmentOptions C { get { return TextAlignmentOptions.Center; } }
        static Color Navy { get { return ArEditorKit.Navy; } }

        public static GameObject Build()
        {
            var root = new GameObject("WorldUI");
            try
            {
                var hud = BuildConsoleHud(root.transform);
                var consoleGraph = hud.consoleGraph;
                var farGraph = BuildFarGraphBoard(root.transform);
                var board = BuildInstructionBoard(root.transform, farGraph.transform.parent);
                BuildTitleBoard(root.transform);

                // ---- popups
                var comfort = BuildComfort(root.transform);
                var pause = BuildPause(root.transform);

                var ui = root.AddComponent<ArWorldUiRefs>();
                ui.hud = hud.presenter; ui.consoleGraph = consoleGraph; ui.boardGraph = farGraph; ui.board = board;
                ui.comfort = comfort; ui.pause = pause;
                return ArEditorKit.SavePrefab(root, ArEditorPaths.PrefabsUI + "/" + PrefabName);
            }
            finally { Object.DestroyImmediate(root); }
        }

        // ================================================================== console HUD
        sealed class HudBuild { public ArMissionHudPresenter presenter; public ArSpeedTimeGraphPresenter consoleGraph; }

        /// <summary>Dashboard-plate space (x across, v up the slope, normalOffset toward the learner) to rig space.</summary>
        static Vector3 OnUpper(float x, float v, float normalOffset)
        {
            return ArConsolePrefabBuilder.DashboardCentre + ArConsolePrefabBuilder.Lean(ArConsolePrefabBuilder.DashboardPitch) * new Vector3(x, v, -0.035f - normalOffset);
        }

        static Sprite knobSprite;

        static Sprite Knob()
        {
            if (knobSprite == null) knobSprite = UnityEditor.AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            return knobSprite;
        }

        static Image Disc(Transform parent, string name, float diameter, Color col)
        {
            var img = ArEditorKit.Rect(parent, name, Vector2.zero, new Vector2(diameter, diameter), col);
            img.sprite = Knob();
            return img;
        }

        static Image Bar(Transform parent, string name, Vector2 centre, Vector2 size, float angle, Color col)
        {
            var img = ArEditorKit.Rect(parent, name, centre, size, col);
            img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
            return img;
        }

        static Transform IconRoot(Transform canvas, string name, Vector2 centre)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(canvas, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(60f, 60f);
            rt.anchoredPosition3D = new Vector3(centre.x, centre.y, 0f);
            return rt;
        }

        static void IconRocket(Transform t, Color c)
        {
            Bar(t, "Body", new Vector2(0f, 2f), new Vector2(14f, 32f), 0f, c);
            Bar(t, "Nose", new Vector2(0f, 20f), new Vector2(11f, 11f), 45f, c);
            Bar(t, "FinL", new Vector2(-10f, -8f), new Vector2(7f, 16f), 12f, c);
            Bar(t, "FinR", new Vector2(10f, -8f), new Vector2(7f, 16f), -12f, c);
            Bar(t, "Flame", new Vector2(0f, -21f), new Vector2(6f, 10f), 0f, ArEditorKit.Yellow);
        }

        static void IconTarget(Transform t, Color c)
        {
            Disc(t, "Ring", 54f, c);
            Disc(t, "Hole", 42f, Navy);
            Disc(t, "Ring2", 30f, c);
            Disc(t, "Hole2", 18f, Navy);
            Disc(t, "Dot", 8f, c);
        }

        static void IconArrow(Transform t, Color c)
        {
            Bar(t, "Shaft", new Vector2(0f, -4f), new Vector2(8f, 34f), 0f, c);
            Bar(t, "HeadL", new Vector2(-8f, 14f), new Vector2(8f, 26f), -45f, c);
            Bar(t, "HeadR", new Vector2(8f, 14f), new Vector2(8f, 26f), 45f, c);
        }

        static void IconClock(Transform t, Color c)
        {
            Disc(t, "Rim", 54f, c);
            Disc(t, "Face", 44f, Navy);
            Bar(t, "HandH", new Vector2(0f, 7f), new Vector2(4f, 16f), 0f, c);
            Bar(t, "HandM", new Vector2(7f, 0f), new Vector2(14f, 4f), 0f, c);
            Disc(t, "Hub", 7f, c);
        }

        static HudBuild BuildConsoleHud(Transform root)
        {
            var hudRoot = ArEditorKit.Node("MissionHUD", root, Vector3.zero).transform;
            var upper = ArConsolePrefabBuilder.Lean(ArConsolePrefabBuilder.DashboardPitch);
            var p = hudRoot.gameObject.AddComponent<ArMissionHudPresenter>();

            // ---- four telemetry modules (heading, icon, value, unit; note line under the acceleration)
            Vector2 modSize = new Vector2(0.36f, 0.16f);
            string[] names = { "Speed", "Target", "Accel", "Time" };
            var titles = new TMP_Text[4]; var values = new TMP_Text[4]; var units = new TMP_Text[4];
            Transform accelIcon = null; TMP_Text accelNote = null;
            for (int i = 0; i < 4; i++)
            {
                float x = -0.57f + i * 0.38f;
                var module = ArEditorKit.Node("Module_" + names[i], hudRoot, OnUpper(x, 0.24f, 0f), upper).transform;
                ArEditorKit.Place("Bezel", module, ArEditorKit.SaveMesh(ArProceduralPrimitiveFactory.BeveledBox("ArHud_ModuleBezel", new Vector3(modSize.x + 0.02f, modSize.y + 0.02f, 0.03f), 0.008f)), M("conBlack"), new Vector3(0f, 0f, 0.016f));
                var canvas = ArEditorKit.Panel("Canvas", module, modSize, 1000f, new Vector3(0f, 0f, 0f), Quaternion.identity);
                ArEditorKit.Rect(canvas.transform, "Face", Vector2.zero, new Vector2(360f, 160f), Navy);
                ArEditorKit.Outline(canvas.transform, "Edge", Vector2.zero, new Vector2(346f, 146f), 3f, ArEditorKit.Cyan);
                titles[i] = ArEditorKit.Text(canvas.transform, "Title", "", 28f, ArEditorKit.White, new Vector2(0f, 56f), new Vector2(350f, 30f), C, FontStyles.Bold);
                var icon = IconRoot(canvas.transform, "Icon", new Vector2(-122f, -4f));
                if (i == 0) IconRocket(icon, ArEditorKit.Cyan);
                else if (i == 1) IconTarget(icon, ArEditorKit.Cyan);
                else if (i == 2) { IconArrow(icon, ArEditorKit.Cyan); accelIcon = icon; }
                else IconClock(icon, ArEditorKit.Cyan);
                values[i] = ArEditorKit.Text(canvas.transform, "Value", "0.0", 64f, i == 1 ? ArEditorKit.Cyan : ArEditorKit.Yellow, new Vector2(36f, 5f), new Vector2(236f, 72f), C, FontStyles.Bold);
                units[i] = ArEditorKit.Text(canvas.transform, "Unit", "m/s", 26f, ArEditorKit.White, new Vector2(36f, -37f), new Vector2(236f, 30f), C, FontStyles.Normal);
                if (i == 2) accelNote = ArEditorKit.Text(canvas.transform, "Note", "", 21f, ArMaterialLibraryBuilder.Hex(0xFF6FD8), new Vector2(0f, -64f), new Vector2(344f, 24f), C, FontStyles.Bold);
            }
            p.speedTitle = titles[0]; p.speedValue = values[0]; p.speedUnit = units[0];
            p.targetTitle = titles[1]; p.targetValue = values[1]; p.targetUnit = units[1];
            p.accelTitle = titles[2]; p.accelValue = values[2]; p.accelUnit = units[2];
            p.timeTitle = titles[3]; p.timeValue = values[3]; p.timeUnit = units[3];
            p.accelNote = accelNote; p.accelIcon = accelIcon;

            // ---- target-band meters (speed + acceleration)
            var bandRoot = ArEditorKit.Node("TargetBand", root, OnUpper(0f, 0.095f, 0f), upper).transform;
            ArEditorKit.Place("Bezel", bandRoot, ArEditorKit.SaveMesh(ArProceduralPrimitiveFactory.BeveledBox("ArHud_BandBezel", new Vector3(1.52f, 0.14f, 0.03f), 0.008f)), M("conBlack"), new Vector3(0f, 0f, 0.016f));
            var bandCanvas = ArEditorKit.Panel("Canvas", bandRoot, new Vector2(1.50f, 0.12f), 1000f, Vector3.zero, Quaternion.identity);
            ArEditorKit.Rect(bandCanvas.transform, "Face", Vector2.zero, new Vector2(1500f, 120f), Navy);
            ArEditorKit.Outline(bandCanvas.transform, "Edge", Vector2.zero, new Vector2(1486f, 106f), 3f, ArEditorKit.Cyan);
            p.speedMeter = AddBand(bandCanvas.transform, "SpeedMeter", new Vector2(0f, 33f), new Vector2(1340f, 26f), 40);
            var labels = new List<TMP_Text>();
            for (int i = 0; i < 7; i++)
                labels.Add(ArEditorKit.Text(bandCanvas.transform, "SpeedLabel_" + i, "0", 22f, ArEditorKit.White, new Vector2(-670f + i * (1340f / 6f), 9f), new Vector2(90f, 24f), C));
            p.speedMeterLabels = labels.ToArray();
            p.meterCaption = ArEditorKit.Text(bandCanvas.transform, "SpeedCaption", "SPEED (m/s)", 20f, ArEditorKit.White, new Vector2(0f, -14f), new Vector2(500f, 24f), C, FontStyles.Bold);
            p.accelMeter = AddBand(bandCanvas.transform, "AccelMeter", new Vector2(0f, -37f), new Vector2(1340f, 13f), 40);
            p.accelMeterCaption = ArEditorKit.Text(bandCanvas.transform, "AccelCaption", "ACCELERATION", 17f, ArEditorKit.Cyan, new Vector2(0f, -53f), new Vector2(1300f, 20f), C);

            // ---- compact speed-time trace (console)
            var consoleGraph = BuildGraphPanel(hudRoot, "ConsoleGraph", new Vector2(0.86f, 0.31f), 1000f, OnUpper(-0.30f, -0.145f, 0f), upper, true);

            // ---- vertical-motion panel
            var motionRoot = ArEditorKit.Node("VerticalMotion", hudRoot, OnUpper(0.44f, -0.145f, 0f), upper).transform;
            ArEditorKit.Place("Bezel", motionRoot, ArEditorKit.SaveMesh(ArProceduralPrimitiveFactory.BeveledBox("ArHud_MotionBezel", new Vector3(0.43f, 0.33f, 0.03f), 0.008f)), M("conBlack"), new Vector3(0f, 0f, 0.016f));
            var mc = ArEditorKit.Panel("Canvas", motionRoot, new Vector2(0.41f, 0.31f), 1000f, Vector3.zero, Quaternion.identity);
            ArEditorKit.Rect(mc.transform, "Face", Vector2.zero, new Vector2(410f, 310f), Navy);
            ArEditorKit.Outline(mc.transform, "Edge", Vector2.zero, new Vector2(396f, 296f), 3f, ArEditorKit.Cyan);
            ArEditorKit.Text(mc.transform, "Title", "VERTICAL MOTION", 24f, ArEditorKit.White, new Vector2(0f, 134f), new Vector2(390f, 30f), C, FontStyles.Bold);
            p.axisText = ArEditorKit.Text(mc.transform, "Axis", "+s UP", 21f, ArEditorKit.Cyan, new Vector2(0f, 108f), new Vector2(390f, 26f), C, FontStyles.Bold);
            p.motionCaption = ArEditorKit.Text(mc.transform, "Caption", "Ascending", 25f, ArEditorKit.White, new Vector2(0f, -36f), new Vector2(390f, 30f), C);
            p.stageText = ArEditorKit.Text(mc.transform, "Stage", "READY", 22f, ArEditorKit.Yellow, new Vector2(0f, -62f), new Vector2(390f, 26f), C, FontStyles.Bold);
            p.stateText = ArEditorKit.Text(mc.transform, "State", "READY", 20f, ArEditorKit.Green, new Vector2(0f, -85f), new Vector2(390f, 24f), C, FontStyles.Bold);
            p.streakText = ArEditorKit.Text(mc.transform, "Streak", "", 18f, ArEditorKit.White, new Vector2(0f, -108f), new Vector2(396f, 22f), C);
            p.distanceText = ArEditorKit.Text(mc.transform, "Distance", "", 18f, ArEditorKit.White, new Vector2(0f, -108f), new Vector2(396f, 22f), C);
            p.offsetText = ArEditorKit.Text(mc.transform, "Offset", "", 17f, ArEditorKit.Cyan, new Vector2(-98f, -128f), new Vector2(200f, 20f), C);
            p.tiltText = ArEditorKit.Text(mc.transform, "Tilt", "", 17f, ArEditorKit.Cyan, new Vector2(100f, -128f), new Vector2(200f, 20f), C);
            // 3D arrow + mini rocket in front of the panel (one scaled group between the axis line and the caption)
            var icon3d = ArEditorKit.Node("MotionIcon", motionRoot, new Vector3(0f, -0.015f, -0.02f)).transform;
            icon3d.localScale = Vector3.one * 0.5f;
            var arrowPivot = ArEditorKit.Node("ArrowPivot", icon3d, new Vector3(0f, 0.13f, 0f)).transform;
            var arrowMesh = ArEditorKit.SaveMesh(ArProceduralPrimitiveFactory.Arrow("ArHud_Arrow", 0.03f, 0.07f, 0.075f, 0.05f, 0.02f));
            var arrowGo = ArEditorKit.Place("DirectionArrow", arrowPivot, arrowMesh, M("uiGreen"), new Vector3(0f, -0.0725f, 0f), Quaternion.identity, Vector3.one);
            p.arrow = arrowPivot; p.arrowRenderer = arrowGo;
            var rocketMesh = ArEditorKit.SaveMesh(ArProceduralPrimitiveFactory.Ogive("ArHud_MiniRocketNose", 0.018f, 0.04f, 10, 4));
            ArEditorKit.Place("MiniRocketNose", icon3d, rocketMesh, M("rktNoseRed"), new Vector3(0f, 0.052f, -0.01f));
            ArEditorKit.Place("MiniRocketBody", icon3d, ArEditorKit.SaveMesh(ArProceduralPrimitiveFactory.Cylinder("ArHud_MiniRocketBody", 0.018f, 0.06f, 10)), M("rktWhite"), new Vector3(0f, -0.008f, -0.01f));
            p.captionText = ArEditorKit.Text(mc.transform, "CaptionLine", "", 17f, ArEditorKit.Yellow, new Vector2(0f, -146f), new Vector2(400f, 20f), C);

            var res = new HudBuild { presenter = p, consoleGraph = consoleGraph };
            return res;
        }

        static ArTargetBandGraphic AddBand(Transform parent, string name, Vector2 center, Vector2 size, int cells)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(ArTargetBandGraphic));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size; rt.anchoredPosition3D = new Vector3(center.x, center.y, 0f);
            var g = go.GetComponent<ArTargetBandGraphic>();
            g.cells = cells; g.raycastTarget = false;
            return g;
        }

        // ================================================================== graph panels
        /// <summary>A navy graph panel with axes labels, built from one custom Graphic. Returns its presenter.</summary>
        static ArSpeedTimeGraphPresenter BuildGraphPanel(Transform parent, string name, Vector2 sizeMetres, float ppm, Vector3 pos, Quaternion rot, bool compact)
        {
            var node = ArEditorKit.Node(name, parent, pos, rot).transform;
            if (compact)
                ArEditorKit.Place("Bezel", node, ArEditorKit.SaveMesh(ArProceduralPrimitiveFactory.BeveledBox("ArHud_GraphBezel", new Vector3(sizeMetres.x + 0.03f, sizeMetres.y + 0.03f, 0.03f), 0.008f)), M("conBlack"), new Vector3(0f, 0f, 0.016f));
            var canvas = ArEditorKit.Panel("Canvas", node, sizeMetres, ppm, Vector3.zero, Quaternion.identity);
            canvas.overrideSorting = true; canvas.sortingOrder = 10;
            float w = sizeMetres.x * ppm, h = sizeMetres.y * ppm;
            ArEditorKit.Rect(canvas.transform, "Face", Vector2.zero, new Vector2(w, h), Navy);
            ArEditorKit.Outline(canvas.transform, "Edge", Vector2.zero, new Vector2(w - 14f, h - 14f), compact ? 3f : 5f, ArEditorKit.Cyan);
            var gGo = new GameObject("Graph", typeof(RectTransform), typeof(CanvasRenderer), typeof(ArSpeedTimeGraphGraphic));
            gGo.transform.SetParent(canvas.transform, false);
            var rt = (RectTransform)gGo.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var g = gGo.GetComponent<ArSpeedTimeGraphGraphic>();
            g.raycastTarget = false;
            g.marginTop = GraphMarginTop; g.marginBottom = GraphMarginBottom; g.marginLeft = GraphMarginLeft;
            g.lineWidth = h * (compact ? 0.014f : 0.012f); g.gridWidth = Mathf.Max(1.2f, h * 0.003f); g.axisWidth = h * 0.006f; g.markerRadius = h * (compact ? 0.018f : 0.016f);
            float tick = h * (compact ? 0.078f : 0.056f);
            var pres = node.gameObject.AddComponent<ArSpeedTimeGraphPresenter>();
            pres.graph = g;
            var yl = new List<TMP_Text>(); var xl = new List<TMP_Text>();
            for (int i = 0; i < 7; i++)
            {
                var t = ArEditorKit.Text(canvas.transform, "Y" + i, "0", tick, ArEditorKit.White, Vector2.zero, new Vector2(w * 0.1f, tick * 1.3f), TextAlignmentOptions.MidlineRight);
                t.rectTransform.pivot = new Vector2(1f, 0.5f);
                yl.Add(t);
            }
            for (int i = 0; i < 9; i++)
            {
                var t = ArEditorKit.Text(canvas.transform, "X" + i, "0", tick, ArEditorKit.White, Vector2.zero, new Vector2(w * 0.08f, tick * 1.3f), C);
                t.rectTransform.pivot = new Vector2(0.5f, 1f);
                xl.Add(t);
            }
            pres.yLabels = yl.ToArray(); pres.xLabels = xl.ToArray();
            pres.titleText = ArEditorKit.Text(canvas.transform, "Title", "SPEED vs TIME", h * (compact ? 0.075f : 0.07f), ArEditorKit.Orange, new Vector2(0f, h * 0.5f - h * 0.085f), new Vector2(w * 0.94f, h * 0.12f), C, FontStyles.Bold);
            pres.xAxisTitle = ArEditorKit.Text(canvas.transform, "XTitle", "Time (s)", tick * 1.05f, ArEditorKit.White, new Vector2(w * 0.08f, -h * 0.5f + tick * 0.75f), new Vector2(w * 0.4f, tick * 1.4f), C);
            pres.yAxisTitle = ArEditorKit.Text(canvas.transform, "YTitle", "Speed\n(m/s)", tick * 1.0f, ArEditorKit.White, new Vector2(-w * 0.455f, h * 0.02f), new Vector2(w * 0.12f, tick * 3f), C);
            pres.targetLabel = ArEditorKit.Text(canvas.transform, "Target", "Target", tick * 1.1f, ArEditorKit.Cyan, Vector2.zero, new Vector2(w * 0.2f, tick * 3f), C, FontStyles.Bold);
            pres.phaseLabelA = ArEditorKit.Text(canvas.transform, "PhaseA", "", tick, ArEditorKit.Yellow, Vector2.zero, new Vector2(w * 0.25f, tick * 1.3f), C, FontStyles.Bold);
            pres.phaseLabelB = ArEditorKit.Text(canvas.transform, "PhaseB", "", tick, ArEditorKit.Yellow, Vector2.zero, new Vector2(w * 0.25f, tick * 1.3f), C, FontStyles.Bold);
            return pres;
        }

        // ================================================================== world boards (HOW TO PLAY, big graph, title)
        public const float BoardWidth = 2.62f;
        const float BoardPpm = 900f / BoardWidth;          // 900 canvas pixels across every near board
        const float InstructionHeight = 1.37f;
        const float GraphBoardHeight = 1.43f;
        /// <summary>Near boards (about 4.3 m from the eye, rig space). Launch on the left, landing on the right.</summary>
        static readonly Vector3 InstructionLeft = new Vector3(-2.2f, 3.63f, 4.0f);
        static readonly Vector3 InstructionRight = new Vector3(2.2f, 3.63f, 4.0f);
        static readonly Vector3 GraphLeft = new Vector3(-2.2f, 2.14f, 4.0f);
        // Level 3 graph: further right than the instruction board so the big centre screen does not hide it
        static readonly Vector3 GraphRight = new Vector3(3.0f, 2.14f, 4.0f);
        /// <summary>Title strip: top-centre, above the whole flight path (about 39 degrees above the eye line).</summary>
        static readonly Vector3 TitlePosition = new Vector3(0f, 49.8f, 60f);

        static ArSpeedTimeGraphPresenter BuildFarGraphBoard(Transform root)
        {
            var node = ArEditorKit.Node("SpeedTimeGraph", root, GraphLeft).transform;
            Renderer[] frame;
            var c = ArEditorKit.FramedPanel("Board", node, new Vector2(BoardWidth, GraphBoardHeight), BoardPpm, "uiFrameRed", Vector3.zero, Quaternion.identity, 0.06f, out frame);
            // the graph panel lives inside the framed board canvas
            var pres = BuildGraphPanelInto(c.transform, new Vector2(BoardWidth * BoardPpm, GraphBoardHeight * BoardPpm));
            { var nb = node.gameObject.AddComponent<ArWorldSpaceBillboard>(); nb.facePitch = true; nb.faceBlend = 0.6f; }
            graphBoardFrames = frame;
            return pres;
        }

        static Renderer[] graphBoardFrames;

        static ArSpeedTimeGraphPresenter BuildGraphPanelInto(Transform canvas, Vector2 sizePx)
        {
            // reuse the same construction as the compact panel, drawn directly on an existing canvas
            float w = sizePx.x, h = sizePx.y;
            ArEditorKit.Rect(canvas, "Face", Vector2.zero, new Vector2(w, h), Navy);
            var gGo = new GameObject("Graph", typeof(RectTransform), typeof(CanvasRenderer), typeof(ArSpeedTimeGraphGraphic));
            gGo.transform.SetParent(canvas, false);
            var rt = (RectTransform)gGo.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var g = gGo.GetComponent<ArSpeedTimeGraphGraphic>();
            g.raycastTarget = false;
            g.marginTop = GraphMarginTop; g.marginBottom = GraphMarginBottom; g.marginLeft = GraphMarginLeft;
            g.lineWidth = h * 0.012f; g.gridWidth = Mathf.Max(1.5f, h * 0.003f); g.axisWidth = h * 0.006f; g.markerRadius = h * 0.016f;
            float tick = h * 0.058f;
            var pres = canvas.parent.gameObject.AddComponent<ArSpeedTimeGraphPresenter>();
            pres.graph = g;
            var yl = new List<TMP_Text>(); var xl = new List<TMP_Text>();
            for (int i = 0; i < 7; i++)
            {
                var t = ArEditorKit.Text(canvas, "Y" + i, "0", tick, ArEditorKit.White, Vector2.zero, new Vector2(w * 0.1f, tick * 1.3f), TextAlignmentOptions.MidlineRight);
                t.rectTransform.pivot = new Vector2(1f, 0.5f);
                yl.Add(t);
            }
            for (int i = 0; i < 9; i++)
            {
                var t = ArEditorKit.Text(canvas, "X" + i, "0", tick, ArEditorKit.White, Vector2.zero, new Vector2(w * 0.08f, tick * 1.3f), C);
                t.rectTransform.pivot = new Vector2(0.5f, 1f);
                xl.Add(t);
            }
            pres.yLabels = yl.ToArray(); pres.xLabels = xl.ToArray();
            pres.titleText = ArEditorKit.Text(canvas, "Title", "SPEED vs TIME", h * 0.07f, ArEditorKit.Orange, new Vector2(0f, h * 0.5f - h * 0.085f), new Vector2(w * 0.92f, h * 0.12f), C, FontStyles.Bold);
            pres.xAxisTitle = ArEditorKit.Text(canvas, "XTitle", "Time (s)", tick * 1.05f, ArEditorKit.White, new Vector2(w * 0.08f, -h * 0.5f + tick * 0.75f), new Vector2(w * 0.4f, tick * 1.4f), C);
            pres.yAxisTitle = ArEditorKit.Text(canvas, "YTitle", "Speed\n(m/s)", tick * 1.0f, ArEditorKit.White, new Vector2(-w * 0.455f, h * 0.02f), new Vector2(w * 0.12f, tick * 3f), C);
            pres.targetLabel = ArEditorKit.Text(canvas, "Target", "Target", tick * 1.1f, ArEditorKit.Cyan, Vector2.zero, new Vector2(w * 0.2f, tick * 3f), C, FontStyles.Bold);
            pres.phaseLabelA = ArEditorKit.Text(canvas, "PhaseA", "", tick, ArEditorKit.Yellow, Vector2.zero, new Vector2(w * 0.25f, tick * 1.3f), C, FontStyles.Bold);
            pres.phaseLabelB = ArEditorKit.Text(canvas, "PhaseB", "", tick, ArEditorKit.Yellow, Vector2.zero, new Vector2(w * 0.25f, tick * 1.3f), C, FontStyles.Bold);
            return pres;
        }

        internal static TMP_Text FitText(TMP_Text t, float min, float max)
        {
            t.enableAutoSizing = true; t.fontSizeMin = min; t.fontSizeMax = max;
            return t;
        }

        // ---- far boards
        static void BuildTitleBoard(Transform root)
        {
            var node = ArEditorKit.Node("TitleBoard", root, TitlePosition).transform;
            Renderer[] frame;
            var c = ArEditorKit.FramedPanel("Board", node, new Vector2(46f, 7.6f), 30f, "uiFrame", Vector3.zero, Quaternion.identity, 0.35f, out frame);
            float w = 46f * 30f, h = 7.6f * 30f;
            ArEditorKit.Rect(c.transform, "Face", Vector2.zero, new Vector2(w, h), Navy);
            ArEditorKit.Rect(c.transform, "Badge", new Vector2(-w * 0.44f, 0f), new Vector2(150f, 150f), ArMaterialLibraryBuilder.Hex(0x2F86F0));
            ArEditorKit.Text(c.transform, "Seven", "7", 120f, Color.white, new Vector2(-w * 0.44f, 0f), new Vector2(150f, 150f), C, FontStyles.Bold);
            var title = ArEditorKit.Text(c.transform, "Title", "<color=#FFB52E>ACCELERATION</color> <color=#FFFFFF>&</color> <color=#4DB8FF>RETARDATION</color>", 100f, Color.white, new Vector2(60f, 40f), new Vector2(w * 0.8f, 120f), C, FontStyles.Bold);
            FitText(title, 56f, 100f);
            var sub = ArEditorKit.Text(c.transform, "Subtitle", "Observe how speed changes during launch and landing.", 46f, ArEditorKit.White, new Vector2(60f, -62f), new Vector2(w * 0.8f, 70f), C, FontStyles.Normal, true);
            FitText(sub, 28f, 46f);
            node.gameObject.AddComponent<ArWorldSpaceBillboard>();
        }

        static ArInstructionBoardPresenter BuildInstructionBoard(Transform root, Transform graphBoard)
        {
            var node = ArEditorKit.Node("InstructionBoard", root, InstructionLeft).transform;
            Renderer[] frame;
            var c = ArEditorKit.FramedPanel("Board", node, new Vector2(BoardWidth, InstructionHeight), BoardPpm, "uiFrameRed", Vector3.zero, Quaternion.identity, 0.06f, out frame);
            float w = BoardWidth * BoardPpm, h = InstructionHeight * BoardPpm;
            ArEditorKit.Rect(c.transform, "Face", Vector2.zero, new Vector2(w, h), Navy);
            var pres = node.gameObject.AddComponent<ArInstructionBoardPresenter>();
            pres.boardRoot = node;
            pres.heading = ArEditorKit.Text(c.transform, "Heading", "HOW TO PLAY (LAUNCH)", 60f, ArEditorKit.Yellow, new Vector2(0f, 192f), new Vector2(w * 0.92f, 72f), TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            FitText(pres.heading, 36f, 60f);
            var steps = new TMP_Text[3];
            Color[] badge = { ArMaterialLibraryBuilder.Hex(0x2D7BF0), ArMaterialLibraryBuilder.Hex(0xF0A020), ArMaterialLibraryBuilder.Hex(0x2CC25A) };
            for (int i = 0; i < 3; i++)
            {
                float y = 106f - i * 82f;
                ArEditorKit.Rect(c.transform, "Badge" + i, new Vector2(-w * 0.41f, y), new Vector2(70f, 70f), badge[i]);
                ArEditorKit.Text(c.transform, "Num" + i, (i + 1).ToString(), 52f, Color.white, new Vector2(-w * 0.41f, y), new Vector2(70f, 70f), C, FontStyles.Bold);
                steps[i] = ArEditorKit.Text(c.transform, "Step" + i, "", 40f, ArEditorKit.White, new Vector2(w * 0.05f, y), new Vector2(w * 0.74f, 78f), TextAlignmentOptions.MidlineLeft, FontStyles.Normal, true);
                FitText(steps[i], 26f, 40f);
            }
            pres.steps = steps;
            pres.targetLine = ArEditorKit.Text(c.transform, "Target", "", 38f, ArEditorKit.Cyan, new Vector2(0f, -132f), new Vector2(w * 0.92f, 74f), TextAlignmentOptions.MidlineLeft, FontStyles.Bold, true);
            FitText(pres.targetLine, 24f, 38f);
            pres.modeBanner = ArEditorKit.Text(c.transform, "Axis", "", 38f, ArEditorKit.Orange, new Vector2(0f, -203f), new Vector2(w * 0.92f, 46f), TextAlignmentOptions.MidlineLeft, FontStyles.Bold, true);
            FitText(pres.modeBanner, 24f, 38f);
            var all = new System.Collections.Generic.List<Renderer>(frame);
            if (graphBoardFrames != null) all.AddRange(graphBoardFrames);
            pres.frameRenderers = all.ToArray();
            pres.launchFrame = M("uiFrameRed"); pres.landingFrame = M("uiFrameBlue");
            pres.graphBoard = graphBoard;
            pres.leftPosition = InstructionLeft; pres.rightPosition = InstructionRight;
            pres.graphLeft = GraphLeft; pres.graphRight = GraphRight;
            { var nb = node.gameObject.AddComponent<ArWorldSpaceBillboard>(); nb.facePitch = true; nb.faceBlend = 0.6f; }
            return pres;
        }

        // ================================================================== near popups
        const float PopupDistance = 3.3f;

        internal static float PopupY(float height) { return 1.45f + height * 0.5f; }

        internal sealed class Popup { public Transform root; public Canvas canvas; public float w, h; }

        internal static Popup MakePopup(Transform parent, string name, float wM, float hM, string frame, float distance = PopupDistance)
        {
            Renderer[] fr;
            var c = ArEditorKit.FramedPanel(name, parent, new Vector2(wM, hM), ArEditorKit.PanelPixelsPerMetre, frame, new Vector3(0f, PopupY(hM), distance), Quaternion.identity, 0.07f, out fr);
            var pop = new Popup { root = c.transform.parent, canvas = c, w = wM * ArEditorKit.PanelPixelsPerMetre, h = hM * ArEditorKit.PanelPixelsPerMetre };
            ArEditorKit.Rect(c.transform, "Face", Vector2.zero, new Vector2(pop.w, pop.h), Navy);
            ArEditorKit.Outline(c.transform, "Edge", Vector2.zero, new Vector2(pop.w - 16f, pop.h - 16f), 4f, ArEditorKit.Cyan);
            return pop;
        }

        internal static ArPushButtonInteractable Btn(Popup p, string name, string label, Vector2 sizeM, Color cap, Vector2 posM)
        {
            var b = ArEditorKit.Button(name, p.root, label, sizeM, cap, new Vector3(posM.x, posM.y, -0.06f), Quaternion.identity, 78f, 600f);
            return b;
        }

        internal static TMP_Text Body(Popup p, string name, string text, float size, Color c, Vector2 centerPx, Vector2 boxPx, TextAlignmentOptions a = TextAlignmentOptions.TopLeft, FontStyles s = FontStyles.Normal)
        {
            return ArEditorKit.Text(p.canvas.transform, name, text, size, c, centerPx, boxPx, a, s, true);
        }

        static ArComfortSettingsPresenter BuildComfort(Transform root)
        {
            var p = MakePopup(root, "ComfortPanel", 4.4f, 3.2f, "uiFrame", 3.0f);
            p.root.localScale = Vector3.one * 0.92f;
            var pres = p.root.gameObject.AddComponent<ArComfortSettingsPresenter>();
            pres.panelRoot = p.root.gameObject;
            pres.title = ArEditorKit.Text(p.canvas.transform, "Title", "COMFORT AND ACCESSIBILITY", 50f, ArEditorKit.Yellow, new Vector2(0f, p.h * 0.5f - 56f), new Vector2(p.w - 50f, 70f), C, FontStyles.Bold);
            var toggles = new ArPushButtonInteractable[10];
            for (int i = 0; i < 10; i++)
            {
                int col = i % 2, row = i / 2;
                toggles[i] = Btn(p, "Toggle" + i, "", new Vector2(2.0f, 0.28f), Color.white, new Vector2(col == 0 ? -1.07f : 1.07f, 1.0f - row * 0.40f));
            }
            pres.toggleButtons = toggles;
            pres.valuesText = ArEditorKit.Text(p.canvas.transform, "Values", "", 28f, ArEditorKit.Cyan, new Vector2(0f, -p.h * 0.5f + 190f), new Vector2(p.w - 100f, 44f), C, FontStyles.Bold);
            pres.sensitivityDown = Btn(p, "SensDown", "- SENS", new Vector2(0.9f, 0.26f), Color.white, new Vector2(-1.65f, -1.15f));
            pres.sensitivityUp = Btn(p, "SensUp", "+ SENS", new Vector2(0.9f, 0.26f), Color.white, new Vector2(-0.65f, -1.15f));
            pres.volumeDown = Btn(p, "VolDown", "- VOL", new Vector2(0.9f, 0.26f), Color.white, new Vector2(0.65f, -1.15f));
            pres.volumeUp = Btn(p, "VolUp", "+ VOL", new Vector2(0.9f, 0.26f), Color.white, new Vector2(1.65f, -1.15f));
            pres.closeButton = Btn(p, "CloseButton", "CLOSE", new Vector2(1.2f, 0.28f), ArMaterialLibraryBuilder.Hex(0x41D96A), new Vector2(0f, -1.45f));
            return pres;
        }

        static ArPausePresenter BuildPause(Transform root)
        {
            var p = MakePopup(root, "PausePanel", 3.2f, 2.0f, "uiFrame", 3.0f);
            var pres = p.root.gameObject.AddComponent<ArPausePresenter>();
            pres.panelRoot = p.root.gameObject;
            pres.title = ArEditorKit.Text(p.canvas.transform, "Title", "PAUSED", 60f, ArEditorKit.Yellow, new Vector2(0f, p.h * 0.5f - 62f), new Vector2(p.w - 50f, 80f), C, FontStyles.Bold);
            pres.body = ArEditorKit.Text(p.canvas.transform, "Body", "", 30f, ArEditorKit.White, new Vector2(0f, p.h * 0.5f - 130f), new Vector2(p.w - 80f, 40f), C);
            pres.resumeButton = Btn(p, "ResumeButton", "RESUME", new Vector2(1.3f, 0.26f), ArMaterialLibraryBuilder.Hex(0x41D96A), new Vector2(-0.72f, 0.1f));
            pres.restartButton = Btn(p, "RestartButton", "RESTART ATTEMPT", new Vector2(1.3f, 0.26f), ArMaterialLibraryBuilder.Hex(0xFFC13A), new Vector2(0.72f, 0.1f));
            pres.settingsButton = Btn(p, "SettingsButton", "SETTINGS", new Vector2(1.3f, 0.26f), Color.white, new Vector2(-0.72f, -0.32f));
            pres.exitButton = Btn(p, "ExitButton", "EXIT", new Vector2(1.3f, 0.26f), ArMaterialLibraryBuilder.Hex(0xFF6A5A), new Vector2(0.72f, -0.32f));
            return pres;
        }
    }
}
