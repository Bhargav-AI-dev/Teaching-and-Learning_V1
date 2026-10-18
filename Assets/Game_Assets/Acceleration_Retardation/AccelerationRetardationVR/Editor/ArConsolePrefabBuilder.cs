using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation.EditorTools
{
    /// <summary>
    /// Builds the orange industrial console (rig-space: origin on the floor under the seat, +Z ahead, eye at y = 1.6) from primitives
    /// and generated materials: sloped dashboard plates, left red throttle lever, right black/red brake lever, alignment stick, five
    /// 3D push buttons, side monitors, lever plates and white procedural gloves.
    /// </summary>
    public static class ArConsolePrefabBuilder
    {
        public const string PrefabName = "ArControlConsole.prefab";
        public const float DeckY = 1.08f;
        /// <summary>One sloped dashboard plate (modules, band, compact graph, vertical motion), lean 45 degrees, bottom edge on the deck.</summary>
        public const float DashboardPitch = 45f;
        public static readonly Vector3 DashboardCentre = new Vector3(0f, 1.306f, 1.196f);
        public const float LeverX = 0.78f;
        public const float LeverZ = 0.70f;
        public const float StickX = 0.55f;

        static Material M(string key) { return ArMaterialLibraryBuilder.M(key); }
        static Mesh Cyl(string n, float r, float h, int seg) { return ArEditorKit.SaveMesh(ArProceduralPrimitiveFactory.Cylinder(n, r, h, seg, true, true, true)); }
        static Mesh BB(string n, Vector3 size, float bevel) { return ArEditorKit.SaveMesh(ArProceduralPrimitiveFactory.BeveledBox(n, size, bevel)); }
        static Mesh Bx(string n, Vector3 size) { return ArEditorKit.SaveMesh(ArProceduralPrimitiveFactory.Box(n, size)); }

        /// <summary>Plane rotation that makes a -Z facing element lean back by pitch degrees (top away from the learner, face toward the eye).</summary>
        public static Quaternion Lean(float pitch) { return Quaternion.Euler(pitch, 0f, 0f); }

        public static GameObject Build()
        {
            var root = new GameObject("ControlConsole");
            try
            {
                BuildBody(ArEditorKit.Node("ConsoleBody", root.transform, Vector3.zero).transform);
                var left = BuildDial(root.transform);
                var right = BuildLever(root.transform, "BrakeLever", new Vector3(LeverX, DeckY, LeverZ), false);
                var stick = BuildStick(root.transform, new Vector3(StickX, DeckY, 0.62f));
                var buttons = BuildButtons(root.transform);
                var handL = BuildGlove(root.transform, "LeftProceduralHand", true);
                var handR = BuildGlove(root.transform, "RightProceduralHand", false);

                var view = root.AddComponent<ArConsoleView>();
                view.dialGroup = left.transform; view.brakeGroup = right.transform; view.stickGroup = stick.transform;
                view.leverX = LeverX; view.stickX = StickX;
                view.dialGrip = left.transform.Find("GripRest"); view.brakeGrip = right.transform.Find("Pivot/Handle/GripRest");
                view.startButton = buttons[0]; view.pauseButton = buttons[1]; view.recenterButton = buttons[2]; view.graphButton = buttons[3]; view.comfortButton = buttons[4];
                view.startLamp = root.transform.Find("StartLamp").GetComponent<Renderer>();
                var plateT = root.transform.Find("PlateDial").GetComponentsInChildren<TMP_Text>(true);
                view.dialPlate = plateT[0]; view.dialPlateSub = plateT.Length > 1 ? plateT[1] : null;
                var dial = left.GetComponent<ArVelocityDial>();
                dial.valueText = view.dialPlateSub; view.dial = dial;
                view.brakePlate = root.transform.Find("PlateBrake").GetComponentInChildren<TMP_Text>(true);
                var hands = root.AddComponent<ArProceduralHandView>();
                hands.leftGlove = handL.transform; hands.rightGlove = handR.transform;
                hands.leftRest = view.dialGrip; hands.rightRest = view.brakeGrip;
                view.hands = hands;
                view.brakeTicks = CollectTicks(right.transform);
                return ArEditorKit.SavePrefab(root, ArEditorPaths.PrefabsInteraction + "/" + PrefabName);
            }
            finally { Object.DestroyImmediate(root); }
        }

        static Transform[] CollectTicks(Transform lever)
        {
            var l = new List<Transform>();
            for (int i = 0; i < 5; i++) l.Add(lever.Find("Ticks/Tick_" + i));
            return l.ToArray();
        }

        // ------------------------------------------------------------------ body
        static void BuildBody(Transform body)
        {
            ArEditorKit.Place("DeckSlab", body, BB("ArCon_Deck", new Vector3(2.7f, 0.08f, 0.84f), 0.02f), M("conOrange"), new Vector3(0f, DeckY - 0.04f, 0.56f));
            ArEditorKit.Place("BaseBlock", body, Bx("ArCon_Base", new Vector3(2.6f, DeckY - 0.08f, 1.0f)), M("conDark"), new Vector3(0f, (DeckY - 0.08f) * 0.5f, 0.8f));
            ArEditorKit.Place("DashboardPlate", body, BB("ArCon_PlateUpper", new Vector3(1.86f, 0.74f, 0.06f), 0.015f), M("conOrangeDark"), DashboardCentre, Lean(DashboardPitch), Vector3.one);
            // thin visor lip along the top edge of the plate (kept behind the telemetry modules so it never hides them)
            ArEditorKit.Place("TopLip", body, BB("ArCon_Lip", new Vector3(1.92f, 0.05f, 0.09f), 0.015f), M("conOrange"), DashboardCentre + Lean(DashboardPitch) * new Vector3(0f, 0.375f, 0.02f), Lean(DashboardPitch), Vector3.one);
            var wing = BB("ArCon_Wing", new Vector3(0.12f, 0.95f, 0.95f), 0.03f);
            ArEditorKit.Place("WingLeft", body, wing, M("conOrange"), new Vector3(-1.32f, 0.95f, 0.9f), Quaternion.Euler(0f, 18f, 0f), Vector3.one);
            ArEditorKit.Place("WingRight", body, wing, M("conOrange"), new Vector3(1.32f, 0.95f, 0.9f), Quaternion.Euler(0f, -18f, 0f), Vector3.one);
            // side monitors (blue radar screens, like the reference)
            for (int s = -1; s <= 1; s += 2)
            {
                var screenRoot = ArEditorKit.Node(s < 0 ? "SideMonitorLeft" : "SideMonitorRight", body, new Vector3(s * 1.1f, 1.3f, 1.12f), Quaternion.Euler(40f, s * 26f, 0f));
                ArEditorKit.Place("Bezel", screenRoot.transform, BB("ArCon_SideBezel", new Vector3(0.5f, 0.38f, 0.04f), 0.01f), M("conBlack"), Vector3.zero);
                var canvas = ArEditorKit.Panel("Screen", screenRoot.transform, new Vector2(0.46f, 0.34f), 1000f, new Vector3(0f, 0f, -0.024f), Quaternion.identity);
                ArEditorKit.Rect(canvas.transform, "Face", Vector2.zero, new Vector2(460f, 340f), new Color(0.05f, 0.14f, 0.3f));
                for (int g = 1; g < 6; g++) ArEditorKit.Rect(canvas.transform, "GridV" + g, new Vector2(-230f + g * 76.6f, 0f), new Vector2(2f, 340f), new Color(0.2f, 0.5f, 0.9f, 0.45f));
                for (int g = 1; g < 4; g++) ArEditorKit.Rect(canvas.transform, "GridH" + g, new Vector2(0f, -170f + g * 85f), new Vector2(460f, 2f), new Color(0.2f, 0.5f, 0.9f, 0.45f));
                ArEditorKit.Rect(canvas.transform, "Trace1", new Vector2(-60f, 20f), new Vector2(150f, 4f), new Color(0.3f, 0.9f, 1f, 0.9f));
                ArEditorKit.Rect(canvas.transform, "Trace2", new Vector2(40f, -40f), new Vector2(4f, 110f), new Color(0.3f, 0.9f, 1f, 0.9f));
            }
        }

        // ------------------------------------------------------------------ levers
        static GameObject BuildLever(Transform parent, string name, Vector3 basePos, bool throttle)
        {
            var g = ArEditorKit.Node(name, parent, basePos);
            var t = g.transform;
            ArEditorKit.Place("BasePlate", t, BB("ArCon_LeverBase", new Vector3(0.22f, 0.03f, 0.34f), 0.008f), M("conSteel"), new Vector3(0f, 0.012f, 0f));
            ArEditorKit.Place("Slot", t, Bx("ArCon_LeverSlot", new Vector3(0.05f, 0.012f, 0.28f)), M("conBlack"), new Vector3(0f, 0.03f, 0f));
            var pivot = ArEditorKit.Node("Pivot", t, new Vector3(0f, 0.03f, 0f)).transform;
            ArEditorKit.Place("Collar", pivot, Cyl("ArCon_LeverCollar", 0.04f, 0.03f, 14), M("conSteel"), Vector3.zero);
            ArEditorKit.Place("Shaft", pivot, Cyl("ArCon_LeverShaft", 0.016f, 0.30f, 10), M("conDark"), new Vector3(0f, 0.02f, 0f));
            var grip = ArEditorKit.Place("Grip", pivot, Cyl("ArCon_LeverGrip", 0.036f, 0.13f, 14), M(throttle ? "conRed" : "conBlack"), new Vector3(0f, 0.30f, 0f));
            if (throttle)
                ArEditorKit.Place("GripTop", pivot, ArEditorKit.SaveMesh(ArProceduralPrimitiveFactory.Dome("ArCon_LeverDome", 0.036f, 0.025f, 14, 3)), M("conRed"), new Vector3(0f, 0.43f, 0f));
            else
                ArEditorKit.Place("GripTop", pivot, Cyl("ArCon_LeverRedCap", 0.04f, 0.025f, 14), M("conRed"), new Vector3(0f, 0.43f, 0f));
            var handle = ArEditorKit.Node("Handle", pivot, new Vector3(0f, 0.36f, 0f));
            var sc = handle.AddComponent<SphereCollider>();
            sc.isTrigger = true; sc.radius = 0.09f;
            ArEditorKit.Node("GripRest", handle.transform, new Vector3(0f, -0.01f, -0.045f));

            var ticks = ArEditorKit.Node("Ticks", t, new Vector3(0f, DeckY * 0f + 0.03f, 0f)).transform;
            var tickMesh = Bx("ArCon_Tick", new Vector3(0.09f, 0.006f, 0.014f));
            string[] tickMats = throttle ? new[] { "padWhite", "padGreen", "padGreen", "padGreen", "conRed" } : new[] { "padWhite", "conYellow", "conYellow", "padGreen", "conRed" };
            for (int i = 0; i < 5; i++)
                ArEditorKit.Place("Tick_" + i, ticks, tickMesh, M(tickMats[i]), new Vector3(0f, 0.002f, 0.0f));

            // lever behaviour
            var lever = g.AddComponent<ArLeverInteractable>();
            lever.pivot = pivot; lever.handle = handle.transform; lever.highlightRenderers = new Renderer[] { grip };
            lever.leverName = name;
            lever.mode = ArLeverMode.Unidirectional;
            lever.detents = throttle ? new[] { 0f, 0.5f, 4f / 6f, 5f / 6f, 1f } : new[] { 0f, 1f / 7f, 2f / 7f, 6f / 7f, 1f };

            // printed plate on the deck, readable from the seat
            var plate = ArEditorKit.Node(throttle ? "PlateThrottle" : "PlateBrake", parent, new Vector3((throttle ? -1f : 1f) * 0.74f, DeckY + 0.12f, 0.94f), Quaternion.Euler(35f, 0f, 0f));
            plate.transform.localScale = Vector3.one * 0.78f;
            ArEditorKit.Place("PlateMesh", plate.transform, BB("ArCon_Plate", new Vector3(0.40f, 0.17f, 0.02f), 0.006f), M("conBlack"), Vector3.zero);
            var stripe = ArEditorKit.Place("Stripe", plate.transform, Bx("ArCon_PlateStripe", new Vector3(0.33f, 0.022f, 0.004f)), M("conYellow"), new Vector3(0f, -0.014f, -0.011f));
            var canvas = ArEditorKit.Panel("Canvas", plate.transform, new Vector2(0.38f, 0.16f), 1000f, new Vector3(0f, 0f, -0.0125f), Quaternion.identity);
            var label = ArEditorKit.Text(canvas.transform, "Label", throttle ? "PULL TO LAUNCH" : "BRAKE / RETRO", 34f, ArEditorKit.White, new Vector2(0f, 38f), new Vector2(370f, 50f), TextAlignmentOptions.Center, (FontStyles.Bold | FontStyles.Italic));
            label.name = "Label";
            if (throttle) ArEditorKit.Text(canvas.transform, "Sub", "LAUNCH", 34f, ArEditorKit.Yellow, new Vector2(0f, -52f), new Vector2(370f, 50f), TextAlignmentOptions.Center, (FontStyles.Bold | FontStyles.Italic));
            return g;
        }

        // ------------------------------------------------------------------ velocity dial
        /// <summary>The detented VELOCITY DIAL with one tick per 10 m/s step, - and + buttons either side, and a printed plate that shows the value.</summary>
        static GameObject BuildDial(Transform parent)
        {
            var g = ArEditorKit.Node("VelocityDial", parent, new Vector3(-LeverX, DeckY, LeverZ));
            var t = g.transform;
            ArEditorKit.Place("BasePlate", t, BB("ArCon_DialBase", new Vector3(0.46f, 0.03f, 0.30f), 0.008f), M("conSteel"), new Vector3(0f, 0.012f, 0f));
            ArEditorKit.Place("Bezel", t, Cyl("ArCon_DialBezel", 0.125f, 0.02f, 24), M("conBlack"), new Vector3(0f, 0.03f, 0f));
            var tickMesh = Bx("ArCon_DialTick", new Vector3(0.008f, 0.006f, 0.022f));
            for (int i = 0; i < 13; i++)
            {
                float a = Mathf.Lerp(-135f, 135f, i / 12f);
                var pos = Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0.043f, 0.108f);
                ArEditorKit.Place("Tick_" + i, t, tickMesh, M(i == 0 || i == 12 ? "conRed" : "padWhite"), pos, Quaternion.Euler(0f, a, 0f), Vector3.one);
            }
            var knob = ArEditorKit.Node("Knob", t, new Vector3(0f, 0.04f, 0f)).transform;
            ArEditorKit.Place("KnobBody", knob, Cyl("ArCon_DialKnob", 0.07f, 0.07f, 20), M("conRed"), new Vector3(0f, 0.035f, 0f));
            ArEditorKit.Place("KnobCap", knob, Cyl("ArCon_DialCap", 0.052f, 0.018f, 20), M("conDark"), new Vector3(0f, 0.078f, 0f));
            var pointer = ArEditorKit.Place("Pointer", knob, Bx("ArCon_DialPointer", new Vector3(0.014f, 0.012f, 0.075f)), M("conYellow"), new Vector3(0f, 0.092f, 0.032f));
            var sc = ArEditorKit.Node("Handle", knob, new Vector3(0f, 0.05f, 0f)).AddComponent<SphereCollider>();
            sc.isTrigger = true; sc.radius = 0.09f;
            ArEditorKit.Node("GripRest", t, new Vector3(0f, 0.2f, -0.06f));
            var rot = Quaternion.Euler(50f, 0f, 0f);
            var minus = ArEditorKit.Button("DialMinus", t, "-", new Vector2(0.085f, 0.07f), ArMaterialLibraryBuilder.Hex(0xF2F2F2), new Vector3(-0.17f, 0.052f, -0.12f), rot, 70f, 1000f);
            var plus = ArEditorKit.Button("DialPlus", t, "+", new Vector2(0.085f, 0.07f), ArMaterialLibraryBuilder.Hex(0xF2F2F2), new Vector3(0.17f, 0.052f, -0.12f), rot, 70f, 1000f);
            minus.rimColor = plus.rimColor = ArMaterialLibraryBuilder.Hex(0x9AA8C8);
            var dial = g.AddComponent<ArVelocityDial>();
            dial.knob = knob; dial.plusButton = plus; dial.minusButton = minus;

            var plate = ArEditorKit.Node("PlateDial", parent, new Vector3(-0.74f, DeckY + 0.12f, 0.94f), Quaternion.Euler(35f, 0f, 0f));
            plate.transform.localScale = Vector3.one * 0.78f;
            ArEditorKit.Place("PlateMesh", plate.transform, BB("ArCon_Plate", new Vector3(0.40f, 0.17f, 0.02f), 0.006f), M("conBlack"), Vector3.zero);
            ArEditorKit.Place("Stripe", plate.transform, Bx("ArCon_PlateStripe", new Vector3(0.33f, 0.022f, 0.004f)), M("conYellow"), new Vector3(0f, -0.014f, -0.011f));
            var canvas = ArEditorKit.Panel("Canvas", plate.transform, new Vector2(0.38f, 0.16f), 1000f, new Vector3(0f, 0f, -0.0125f), Quaternion.identity);
            var label = ArEditorKit.Text(canvas.transform, "Label", "VELOCITY DIAL", 32f, ArEditorKit.White, new Vector2(0f, 40f), new Vector2(370f, 50f), TextAlignmentOptions.Center, (FontStyles.Bold | FontStyles.Italic));
            label.name = "Label";
            ArEditorKit.Text(canvas.transform, "Sub", "10 m/s", 44f, ArEditorKit.Yellow, new Vector2(0f, -50f), new Vector2(370f, 60f), TextAlignmentOptions.Center, (FontStyles.Bold | FontStyles.Italic));
            return g;
        }

        // ------------------------------------------------------------------ alignment stick
        static GameObject BuildStick(Transform parent, Vector3 basePos)
        {
            var g = ArEditorKit.Node("AlignmentStick", parent, basePos);
            var t = g.transform;
            ArEditorKit.Place("BaseRing", t, Cyl("ArCon_StickBase", 0.07f, 0.03f, 16), M("conSteel"), new Vector3(0f, 0.0f, 0f));
            var pivot = ArEditorKit.Node("Pivot", t, new Vector3(0f, 0.03f, 0f)).transform;
            ArEditorKit.Place("Shaft", pivot, Cyl("ArCon_StickShaft", 0.011f, 0.15f, 8), M("conDark"), Vector3.zero);
            var ball = ArEditorKit.Place("Ball", pivot, ArEditorKit.SaveMesh(ArProceduralPrimitiveFactory.Dome("ArCon_StickBall", 0.032f, 0.032f, 12, 4)), M("conRed"), new Vector3(0f, 0.15f, 0f));
            var handle = ArEditorKit.Node("Handle", pivot, new Vector3(0f, 0.17f, 0f));
            var sc = handle.AddComponent<SphereCollider>(); sc.isTrigger = true; sc.radius = 0.06f;
            var stick = g.AddComponent<ArAlignmentStickInteractable>();
            stick.pivot = pivot; stick.handle = handle.transform; stick.highlightRenderers = new Renderer[] { ball };
            var label = ArEditorKit.Node("AlignLabel", parent, basePos + new Vector3(0f, 0.012f, -0.15f), Quaternion.Euler(48f, 0f, 0f));
            var canvas = ArEditorKit.Panel("Canvas", label.transform, new Vector2(0.2f, 0.06f), 1000f, Vector3.zero, Quaternion.identity);
            ArEditorKit.Text(canvas.transform, "Text", "LANDING ALIGN", 26f, ArEditorKit.White, Vector2.zero, new Vector2(200f, 60f), TextAlignmentOptions.Center, FontStyles.Bold);
            return g;
        }

        // ------------------------------------------------------------------ buttons
        static ArPushButtonInteractable[] BuildButtons(Transform parent)
        {
            var row = ArEditorKit.Node("ButtonRow", parent, new Vector3(0f, DeckY + 0.02f, 0.86f)).transform;
            var rot = Quaternion.Euler(50f, 0f, 0f);
            var size = new Vector2(0.165f, 0.065f);
            var defs = new[]
            {
                new { id = "StartButton", label = "START", x = 0f, c = ArMaterialLibraryBuilder.Hex(0x41D96A) },
                new { id = "PauseButton", label = "PAUSE", x = -0.42f, c = ArMaterialLibraryBuilder.Hex(0xFFC13A) },
                new { id = "RecenterButton", label = "RECENTER", x = -0.21f, c = ArMaterialLibraryBuilder.Hex(0x6AA8FF) },
                new { id = "GraphButton", label = "GRAPH", x = 0.21f, c = ArMaterialLibraryBuilder.Hex(0x5FE0F0) },
                new { id = "ComfortButton", label = "COMFORT", x = 0.42f, c = ArMaterialLibraryBuilder.Hex(0xF2F2F2) }
            };
            var list = new List<ArPushButtonInteractable>();
            foreach (var d in defs)
            {
                var b = ArEditorKit.Button(d.id, row, d.label, size, d.c, new Vector3(d.x, 0f, 0f), rot, 30f, 1000f);
                b.rimColor = ArMaterialLibraryBuilder.Hex(0x9AA8C8);
                list.Add(b);
            }
            // lamp behind the START button
            var lamp = ArEditorKit.Place("StartLamp", parent, ArEditorKit.SaveMesh(ArProceduralPrimitiveFactory.Dome("ArCon_Lamp", 0.022f, 0.016f, 12, 3)), M("conSteel"), new Vector3(0f, DeckY + 0.045f, 0.76f));
            lamp.name = "StartLamp";
            return list.ToArray();
        }

        // ------------------------------------------------------------------ gloves
        static GameObject BuildGlove(Transform parent, string name, bool leftHand)
        {
            var root = ArEditorKit.Node(name, parent, new Vector3(leftHand ? -0.95f : 0.95f, DeckY + 0.4f, 0.5f));
            var t = root.transform;
            float s = leftHand ? 1f : -1f;   // thumb side
            var b = new ArMeshBuilder();
            ArProceduralPrimitiveFactory.AddBeveledBox(b, Vector3.zero, new Vector3(0.10f, 0.04f, 0.11f), 0.012f, 0);
            for (int i = 0; i < 4; i++)
            {
                float x = -0.036f + i * 0.024f;
                ArProceduralPrimitiveFactory.AddBeveledBox(b, new Vector3(x, -0.004f, 0.085f), new Vector3(0.022f, 0.026f, 0.06f), 0.006f, 0);
                ArProceduralPrimitiveFactory.AddBeveledBox(b, new Vector3(x, -0.034f, 0.108f), new Vector3(0.022f, 0.05f, 0.024f), 0.006f, 0);
            }
            ArProceduralPrimitiveFactory.AddBeveledBox(b, new Vector3(s * 0.062f, -0.012f, 0.03f), new Vector3(0.03f, 0.03f, 0.075f), 0.008f, 0);
            ArEditorKit.Place("GloveHand", t, ArEditorKit.SaveMesh(b.ToMesh("ArCon_Glove" + (leftHand ? "L" : "R"))), M("glove"), Vector3.zero);
            // cuff and sleeve trailing back toward the learner's body
            var cuff = Cyl("ArCon_GloveCuff", 0.052f, 0.05f, 14);
            ArEditorKit.Place("Cuff", t, cuff, M("gloveCuff"), new Vector3(0f, 0f, -0.075f), Quaternion.Euler(90f, 0f, 0f), Vector3.one);
            var sleeve = Cyl("ArCon_GloveSleeve", 0.046f, 0.40f, 14);
            var dir = new Vector3(s * 0.25f, -0.9f, -0.5f).normalized;
            ArEditorKit.Place("Sleeve", t, sleeve, M("glove"), new Vector3(0f, 0f, -0.1f), Quaternion.FromToRotation(Vector3.up, dir), Vector3.one);
            ArEditorKit.Place("SleeveBand", t, Cyl("ArCon_GloveBand", 0.049f, 0.04f, 14), M("gloveCuff"), new Vector3(0f, 0f, -0.1f) + dir * 0.22f, Quaternion.FromToRotation(Vector3.up, dir), Vector3.one);
            return root;
        }
    }
}
