using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TeachingAndLearning.EquationsOfMotion.EditorTools
{
    /// <summary>Builds the Level 1 assembly workshop and the Level 2 escape bay (geometry + runtime components, unwired systems).</summary>
    public static class EomStationBuilder
    {
        static Material M(string k) { return EomEditorKit.M(k); }
        static readonly Color W = EomEditorKit.White;
        static readonly Color Y = EomEditorKit.Yellow;

        // ================================================================== LEVEL 1
        public sealed class L1
        {
            public Transform Root, Board, TrayOrigin, BlocksRoot;
            public EomEquationRow[] Rows = new EomEquationRow[3];
            public List<EomSymbolBlock> Blocks = new List<EomSymbolBlock>();
            public List<EomEquationSocket> Sockets = new List<EomEquationSocket>();
            public EomAssemblyLayoutSpawner Spawner;
            public EomAssemblyPresenter Presenter;
            public EomPressButton CheckAll, NewSetup, Hint, Legend;
            public EomSymbolLegendPresenter LegendPresenter;
        }

        public const float BoardZ = 0.95f, BoardY = 1.42f, BoardTilt = 10f;
        public const float SlotStartX = -0.74f, SlotSpacing = 0.163f, BlockSize = 0.11f;

        public static L1 Level1(Transform stations, Transform worldUi)
        {
            var r = new L1();
            r.Root = EomEditorKit.Node("Level1_Assembly", stations, Vector3.zero).transform;
            r.Board = EomEditorKit.Panel("Board", r.Root, new Vector2(2.0f, 1.25f), new Vector3(0f, BoardY, BoardZ), Quaternion.Euler(BoardTilt, 0f, 0f));
            var b = r.Board;
            EomEditorKit.Badge("LevelTab", b, "LEVEL 1", new Vector2(0.62f, 0.17f), EomEditorKit.LevelOrange, new Vector3(0f, 0.74f, -0.05f), 0.085f);
            EomEditorKit.Text("Title", b, "EQUATION ASSEMBLY", 0.07f, Y, new Vector3(0f, 0.545f, -0.035f), new Vector2(1.9f, 0.12f), TextAlignmentOptions.Center, true, false);
            EomEditorKit.Text("Subtitle", b, "Assemble all three equations to unlock Level 2.", 0.03f, W, new Vector3(0f, 0.47f, -0.035f), new Vector2(1.4f, 0.06f), TextAlignmentOptions.Center, false, false);
            r.Presenter = b.gameObject.AddComponent<EomAssemblyPresenter>();
            r.Presenter.progress = EomEditorKit.Text("Progress", b, "0/3 EQUATIONS COMPLETE", 0.024f, EomEditorKit.Cyan, new Vector3(0.74f, 0.47f, -0.035f), new Vector2(0.5f, 0.05f), TextAlignmentOptions.Right, true, false);
            r.Presenter.feedback = EomEditorKit.Text("Feedback", b, string.Empty, 0.025f, W, new Vector3(0f, -0.57f, -0.035f), new Vector2(1.9f, 0.1f), TextAlignmentOptions.Center, false, true);

            var outline = EomEditorKit.SaveMesh(EomMeshFactory.DashedOutline("EomSlotDashed", 0.14f, 0.14f, 0.007f, 0.022f, 0.012f, 0.004f));
            var fill = EomEditorKit.BoxMesh(new Vector3(0.136f, 0.136f, 0.003f));
            float[] rowY = { 0.25f, -0.05f, -0.35f };
            for (int i = 0; i < 3; i++)
            {
                var rowRoot = EomEditorKit.Node("EquationRow" + (i + 1), b, new Vector3(0f, rowY[i], 0f)).transform;
                var bg = EomEditorKit.Box("RowBackground", rowRoot, new Vector3(1.92f, 0.28f, 0.006f), M("navyRow"), new Vector3(0f, 0f, -0.018f));
                if (i > 0) EomEditorKit.Box("Separator", rowRoot, new Vector3(1.96f, 0.022f, 0.02f), M("frameBrown"), new Vector3(0f, 0.15f, -0.022f));
                var row = rowRoot.gameObject.AddComponent<EomEquationRow>();
                row.rowIndex = i; row.background = bg; row.slotStartX = SlotStartX; row.slotSpacing = SlotSpacing;
                row.badge = EomEditorKit.CircleBadge("Number", rowRoot, (i + 1).ToString(), 0.055f, EomEditorKit.LevelBlue, new Vector3(-0.875f, 0.03f, -0.035f));
                var sockets = new EomEquationSocket[8];
                for (int k = 0; k < 8; k++)
                {
                    var s = EomEditorKit.Node("Socket" + (k + 1), rowRoot, new Vector3(SlotStartX + k * SlotSpacing, 0.03f, -0.083f)).transform;
                    var o = EomEditorKit.Place("Outline", s, outline, M("slotOutline"), new Vector3(0f, 0f, 0.058f));
                    o.shadowCastingMode = ShadowCastingMode.Off;
                    EomEditorKit.Place("Fill", s, fill, M("slotFill"), new Vector3(0f, 0f, 0.061f)).shadowCastingMode = ShadowCastingMode.Off;
                    var sock = s.gameObject.AddComponent<EomEquationSocket>();
                    sock.row = row; sock.index = k; sock.outline = o;
                    sockets[k] = sock;
                    r.Sockets.Add(sock);
                }
                row.sockets = sockets;
                row.caption = EomEditorKit.Text("Caption", rowRoot, string.Empty, 0.03f, W, new Vector3(-0.17f, -0.078f, -0.035f), new Vector2(1.2f, 0.05f), TextAlignmentOptions.Center, true, false);
                row.status = EomEditorKit.Text("Status", rowRoot, string.Empty, 0.019f, W, new Vector3(-0.15f, -0.117f, -0.035f), new Vector2(1.3f, 0.04f), TextAlignmentOptions.Center, false, false);
                row.status.enableAutoSizing = true; row.status.fontSizeMin = row.status.fontSize * 0.6f; row.status.fontSizeMax = row.status.fontSize;
                row.checkButton = EomEditorKit.Button("CheckRow" + (i + 1), rowRoot, "CHECK", new Vector2(0.2f, 0.075f), EomEditorKit.ButtonGreen, new Vector3(0.74f, 0.05f, -0.045f));
                row.resetButton = EomEditorKit.Button("ResetRow" + (i + 1), rowRoot, "RESET ROW", new Vector2(0.2f, 0.058f), EomEditorKit.Hex(0x55606E), new Vector3(0.74f, -0.05f, -0.045f));
                r.Rows[i] = row;
            }

            // token tray on the supplied lab desk
            var trayRoot = EomEditorKit.Node("TokenTray", r.Root, Vector3.zero).transform;
            EomEnvironmentBuilder.Inst(EomPrefabBuilder.PrefabsEnv + "/Eom_LabDesk.prefab", trayRoot, new Vector3(0f, 0f, 0.42f), 0f, new Vector3(0.95f, 1.2f, 0.6f)).name = "SuppliedLabDesk";
            EomEditorKit.Box("TrayPlate", trayRoot, new Vector3(1.6f, 0.03f, 0.46f), M("steelDark"), new Vector3(0f, 0.845f, 0.42f));
            EomEditorKit.Box("TrayLipFront", trayRoot, new Vector3(1.64f, 0.05f, 0.03f), M("deckTrim"), new Vector3(0f, 0.86f, 0.19f));
            EomEditorKit.Box("TrayLipBack", trayRoot, new Vector3(1.64f, 0.05f, 0.03f), M("deckTrim"), new Vector3(0f, 0.86f, 0.65f));
            r.TrayOrigin = EomEditorKit.Node("TrayOrigin", trayRoot, new Vector3(0f, 0.86f, 0.42f)).transform;

            // blocks
            r.BlocksRoot = EomEditorKit.Node("SymbolBlocks", r.Root, Vector3.zero).transform;
            var cubeMat = AssetDatabase.LoadAssetAtPath<Material>(EomPrefabBuilder.CubeMaterial);
            string[] colourNames = { "Red", "Blue", "Green", "Yellow", "Purple" };
            var opMesh = EomEditorKit.SaveMesh(EomMeshFactory.Chamfered("EomOperatorBlock", Vector3.one, 0.12f));
            var inventory = EomTokenInventory.Required();
            for (int i = 0; i < inventory.Count; i++)
            {
                var tok = inventory[i];
                string label = EomTokenInventory.Label(tok);
                var go = new GameObject("Block_" + tok + "_" + (i + 1));
                go.transform.SetParent(r.BlocksRoot, false);
                go.transform.position = r.TrayOrigin.position + new Vector3(0f, 0.06f, 0f);
                var vis = EomEditorKit.Node("Visual", go.transform, Vector3.zero).transform;
                vis.localScale = Vector3.one * BlockSize;
                int key = EomTokenInventory.ColorKey(tok);
                Mesh mesh = key < 5 ? AssetDatabase.LoadAssetAtPath<Mesh>(EomEditorPaths.Meshes + "/Eom_Cube_" + colourNames[key] + ".asset") : null;
                MeshRenderer body;
                if (mesh != null && cubeMat != null) body = EomEditorKit.Place("Cube", vis, mesh, cubeMat, Vector3.zero);
                else body = EomEditorKit.Place("Cube", vis, opMesh, key < 5 ? EomEditorKit.Lit("Eom_BlockFallback_" + key, EomEditorKit.BlockColors[key], 0.4f) : M("operator"), Vector3.zero);
                var front = EomEditorKit.Text("LabelFront", go.transform, label, 0.06f, W, new Vector3(0f, 0f, -BlockSize / 2f - 0.0015f), new Vector2(BlockSize, BlockSize), TextAlignmentOptions.Center, true, false);
                var top = EomEditorKit.Text("LabelTop", go.transform, label, 0.06f, W, new Vector3(0f, BlockSize / 2f + 0.0015f, 0f), new Vector2(BlockSize, BlockSize), TextAlignmentOptions.Center, true, false);
                top.rectTransform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                var rb = go.AddComponent<Rigidbody>();
                rb.isKinematic = true; rb.useGravity = false;
                var col = go.GetComponent<BoxCollider>(); if (col == null) col = go.AddComponent<BoxCollider>();
                col.size = Vector3.one * BlockSize;
                var blk = go.AddComponent<EomSymbolBlock>();
                blk.token = tok; blk.instanceId = i + 1; blk.labels = new TMP_Text[] { front, top }; blk.body = body;
                r.Blocks.Add(blk);
            }
            r.Spawner = r.Root.gameObject.AddComponent<EomAssemblyLayoutSpawner>();
            r.Spawner.tray = r.TrayOrigin; r.Spawner.columns = 7; r.Spawner.cellX = 0.21f; r.Spawner.cellZ = 0.135f; r.Spawner.blockLift = BlockSize / 2f + 0.002f;
            r.Spawner.rows = r.Rows; r.Spawner.blocks = r.Blocks.ToArray();

            // controls on the desk front
            r.CheckAll = EomEditorKit.Button("CheckAllButton", r.Root, "CHECK ALL", new Vector2(0.42f, 0.11f), EomEditorKit.ButtonGreen, new Vector3(0f, 0.74f, 0.1f));
            r.Hint = EomEditorKit.Button("HintButton", r.Root, "HINT", new Vector2(0.2f, 0.08f), EomEditorKit.LevelBlue, new Vector3(-0.42f, 0.74f, 0.1f));
            r.Legend = EomEditorKit.Button("SymbolsButton", r.Root, "SYMBOLS", new Vector2(0.24f, 0.08f), EomEditorKit.Hex(0x6A3FC8), new Vector3(-0.68f, 0.74f, 0.1f));
            r.NewSetup = EomEditorKit.Button("TryNewSetupButton", r.Root, "TRY NEW SETUP", new Vector2(0.34f, 0.08f), EomEditorKit.LevelOrange, new Vector3(0.52f, 0.74f, 0.1f));
            r.NewSetup.gameObject.SetActive(false);

            // symbol legend card (optional help)
            var legend = EomEditorKit.Node("SymbolLegend", worldUi, Vector3.zero).transform;
            var card = EomEditorKit.Panel("LegendCard", legend, new Vector2(0.62f, 0.5f), new Vector3(-1.5f, 1.48f, 0.82f), Quaternion.Euler(8f, -28f, 0f), "frameSteel", 0.04f);
            r.LegendPresenter = legend.gameObject.AddComponent<EomSymbolLegendPresenter>();
            r.LegendPresenter.card = card.gameObject;
            EomEditorKit.Text("Heading", card, "SYMBOLS", 0.035f, Y, new Vector3(0f, 0.2f, -0.035f), new Vector2(0.58f, 0.06f), TextAlignmentOptions.Center, true, false);
            r.LegendPresenter.body = EomEditorKit.Text("Body", card, EomSymbolLegendPresenter.Text(), 0.021f, W, new Vector3(0f, -0.04f, -0.035f), new Vector2(0.56f, 0.38f), TextAlignmentOptions.TopLeft, false, true);
            card.gameObject.SetActive(false);
            return r;
        }

        // ================================================================== LEVEL 2
        public sealed class L2
        {
            public Transform Root;
            public EomProblemCard[] Cards = new EomProblemCard[3];
            public EomKnownUnknownSelector Workbench;
            public EomNumericKeypad Keypad;
            public EomHatchController Hatch;
            public EomProblemPresenter Presenter;
            public EomPressButton Hint;
        }

        public const float L2Z = 11.8f;

        public static EomHatchController Hatch(string name, Transform parent, Vector3 pos, string screenTitle, string screenDetail, string sign, Color signColor, bool walls)
        {
            var root = EomEditorKit.Node(name, parent, pos).transform;
            // wall around the opening (supplied wall texture on generated boxes)
            var wallMat = AssetDatabase.LoadAssetAtPath<Material>(EomEditorPaths.Materials + "/Eom_Wall.mat") ?? M("steelDark");
            if (walls)
            {
                EomEditorKit.Place("WallLeft", root, EomEditorKit.BoxMesh(new Vector3(3.55f, 4.2f, 0.4f), 0.35f), wallMat, new Vector3(-3.03f, 2.1f, 0.25f));
                EomEditorKit.Place("WallRight", root, EomEditorKit.BoxMesh(new Vector3(3.55f, 4.2f, 0.4f), 0.35f), wallMat, new Vector3(3.03f, 2.1f, 0.25f));
                EomEditorKit.Place("WallTop", root, EomEditorKit.BoxMesh(new Vector3(2.5f, 1.95f, 0.4f), 0.35f), wallMat, new Vector3(0f, 3.225f, 0.25f));
            }
            else
            {
                EomEditorKit.Place("PillarLeft", root, EomEditorKit.BoxMesh(new Vector3(0.5f, 3.0f, 0.5f), 0.35f), wallMat, new Vector3(-1.55f, 1.5f, 0.25f));
                EomEditorKit.Place("PillarRight", root, EomEditorKit.BoxMesh(new Vector3(0.5f, 3.0f, 0.5f), 0.35f), wallMat, new Vector3(1.55f, 1.5f, 0.25f));
                EomEditorKit.Place("Lintel", root, EomEditorKit.BoxMesh(new Vector3(3.6f, 0.5f, 0.5f), 0.35f), wallMat, new Vector3(0f, 3.0f, 0.25f));
            }
            EomEnvironmentBuilder.Inst(EomPrefabBuilder.PrefabsEnv + "/Eom_Doorway.prefab", root, new Vector3(0f, 0f, 1.3f), 0f, Vector3.one * 0.62f).name = "SuppliedDoorwayFrame";
            var doorMat = AssetDatabase.LoadAssetAtPath<Material>(EomEditorPaths.Materials + "/Eom_Door.mat") ?? M("steelDark");
            var left = EomEditorKit.Node("LeftLeaf", root, new Vector3(-0.6f, 1.1f, 0f)).transform;
            var right = EomEditorKit.Node("RightLeaf", root, new Vector3(0.6f, 1.1f, 0f)).transform;
            EomEditorKit.Place("Leaf", left, EomEditorKit.BoxMesh(new Vector3(1.2f, 2.2f, 0.12f), 0.45f), doorMat, Vector3.zero);
            EomEditorKit.Place("Leaf", right, EomEditorKit.BoxMesh(new Vector3(1.2f, 2.2f, 0.12f), 0.45f), doorMat, Vector3.zero);
            // lock dial on the left leaf's inner edge
            var disc = EomEditorKit.SaveMesh(EomMeshFactory.Ring("EomLockFace", 0f, 0.17f, 32));
            var ring = EomEditorKit.SaveMesh(EomMeshFactory.Ring("EomLockRing", 0.17f, 0.21f, 32));
            EomEditorKit.Place("LockRing", left, ring, M("steelDark"), new Vector3(0.6f, -0.05f, -0.065f));
            var lockR = EomEditorKit.Place("LockDisc", left, disc, M("lampRed"), new Vector3(0.6f, -0.05f, -0.075f));
            EomEditorKit.Box("PadlockBody", left, new Vector3(0.09f, 0.07f, 0.02f), M("discWhite"), new Vector3(0.6f, -0.07f, -0.085f));
            EomEditorKit.Box("PadlockShackle", left, new Vector3(0.06f, 0.05f, 0.012f), M("discWhite"), new Vector3(0.6f, -0.02f, -0.085f));
            // hazard stripes on the threshold and amber lamps
            for (int i = 0; i < 10; i++)
                EomEditorKit.Box("Hazard" + i, root, new Vector3(0.25f, 0.06f, 0.2f), M(i % 2 == 0 ? "hazardYellow" : "hazardBlack"), new Vector3(-1.125f + i * 0.25f, 0.03f, -0.18f));
            var lamps = new List<Renderer> { lockR };
            foreach (float x in new[] { -1.38f, 1.38f })
                lamps.Add(EomEditorKit.Box("Lamp", root, new Vector3(0.12f, 0.45f, 0.08f), M("lampAmber"), new Vector3(x, 1.35f, 0.0f)));
            // status screen
            var screen = EomEditorKit.Node("StatusScreen", root, new Vector3(0f, 1.6f, -0.12f)).transform;
            EomEditorKit.Box("Bezel", screen, new Vector3(0.86f, 0.4f, 0.04f), M("steelDark"), new Vector3(0f, 0f, 0.01f));
            EomEditorKit.Box("Glass", screen, new Vector3(0.78f, 0.32f, 0.02f), M("screenRed"), new Vector3(0f, 0f, -0.012f));
            var title = EomEditorKit.Text("Title", screen, screenTitle, 0.085f, new Color(1f, 0.35f, 0.25f), new Vector3(0f, 0.05f, -0.024f), new Vector2(0.76f, 0.13f), TextAlignmentOptions.Center, true, false);
            var detail = EomEditorKit.Text("Detail", screen, screenDetail, 0.038f, W, new Vector3(0f, -0.09f, -0.024f), new Vector2(0.76f, 0.07f), TextAlignmentOptions.Center, true, false);
            if (!string.IsNullOrEmpty(sign))
            {
                var signRoot = EomEditorKit.Node("Sign", root, new Vector3(0f, 2.62f, -0.06f)).transform;
                EomEditorKit.Box("SignPlate", signRoot, new Vector3(1.0f, 0.34f, 0.06f), M("steelDark"), Vector3.zero);
                EomEditorKit.Text("SignText", signRoot, sign, 0.16f, signColor, new Vector3(0f, 0f, -0.032f), new Vector2(0.96f, 0.3f), TextAlignmentOptions.Center, true, false);
            }
            var blocker = root.gameObject.AddComponent<BoxCollider>();
            blocker.size = new Vector3(2.4f, 2.3f, 0.3f); blocker.center = new Vector3(0f, 1.15f, 0f);
            var h = root.gameObject.AddComponent<EomHatchController>();
            h.leftLeaf = left; h.rightLeaf = right; h.blocker = blocker; h.statusTitle = title; h.statusDetail = detail; h.lamps = lamps.ToArray();
            h.slide = 1.15f; h.lockedTitle = screenTitle;
            return h;
        }

        static EomProblemCard Card(Transform parent, int i, Vector3 pos)
        {
            var p = EomEditorKit.Panel("Card" + (i + 1), parent, new Vector2(1.6f, 1.05f), pos, Quaternion.identity, "frameBrown", 0.06f);
            var c = p.gameObject.AddComponent<EomProblemCard>();
            c.index = i;
            EomEditorKit.CircleBadge("Number", p, (i + 1).ToString(), 0.075f, EomEditorKit.LevelBlue, new Vector3(-0.68f, 0.36f, -0.035f));
            c.prompt = EomEditorKit.Text("Prompt", p, string.Empty, 0.048f, W, new Vector3(0.09f, 0.25f, -0.035f), new Vector2(1.36f, 0.42f), TextAlignmentOptions.TopLeft, false, true);
            c.prompt.enableAutoSizing = true; c.prompt.fontSizeMin = c.prompt.fontSize * 0.7f; c.prompt.fontSizeMax = c.prompt.fontSize;
            EomEditorKit.Box("InputStrip", p, new Vector3(1.4f, 0.2f, 0.01f), M("navyRow"), new Vector3(0f, -0.12f, -0.02f));
            c.unknownLabel = EomEditorKit.Text("Unknown", p, "v = ?", 0.058f, W, new Vector3(-0.48f, -0.12f, -0.035f), new Vector2(0.32f, 0.12f), TextAlignmentOptions.Center, true, false);
            c.selectButton = EomEditorKit.Button("AnswerBox", p, string.Empty, new Vector2(0.42f, 0.13f), Color.white, new Vector3(-0.04f, -0.12f, -0.045f), null, 0.06f, new Color(0.08f, 0.1f, 0.16f));
            c.selectButton.selectedColor = new Color(0.82f, 0.97f, 1f);
            c.answerText = c.selectButton.label;
            c.unitLabel = EomEditorKit.Text("Unit", p, "m/s", 0.05f, W, new Vector3(0.36f, -0.12f, -0.035f), new Vector2(0.3f, 0.12f), TextAlignmentOptions.Left, true, false);
            c.submitButton = EomEditorKit.Button("Submit", p, "SUBMIT", new Vector2(0.44f, 0.1f), EomEditorKit.ButtonGreen, new Vector3(-0.04f, -0.3f, -0.045f));
            c.feedback = EomEditorKit.Text("Feedback", p, string.Empty, 0.022f, W, new Vector3(0f, -0.445f, -0.035f), new Vector2(1.52f, 0.12f), TextAlignmentOptions.Center, false, true);
            c.feedback.enableAutoSizing = true; c.feedback.fontSizeMin = c.feedback.fontSize * 0.6f; c.feedback.fontSizeMax = c.feedback.fontSize;
            var frame = EomEditorKit.Place("ActiveFrame", p, EomEditorKit.SaveMesh(EomMeshFactory.Outline("EomCardActiveFrame", 1.82f, 1.27f, 0.03f, 0.01f)), M("highlight"), new Vector3(0f, 0f, -0.05f));
            frame.shadowCastingMode = ShadowCastingMode.Off;
            c.activeFrame = frame;
            frame.enabled = false;
            return c;
        }

        static Transform Lectern(string name, Transform parent, Vector3 floorPos, float yaw, Vector2 panelSize, float tilt = 38f)
        {
            var root = EomEditorKit.Node(name, parent, floorPos, Quaternion.Euler(0f, yaw, 0f)).transform;
            EomEditorKit.Box("Pedestal", root, new Vector3(0.3f, 0.95f, 0.3f), M("steelDark"), new Vector3(0f, 0.475f, 0.05f));
            EomEditorKit.Box("Foot", root, new Vector3(0.6f, 0.05f, 0.5f), M("deckTrim"), new Vector3(0f, 0.025f, 0.05f));
            return EomEditorKit.Panel("Panel", root, panelSize, new Vector3(0f, 1.12f, 0f), Quaternion.Euler(tilt, 0f, 0f), "frameBrown", 0.045f);
        }

        public static L2 Level2(Transform stations)
        {
            var r = new L2();
            r.Root = EomEditorKit.Node("Level2_EscapeRoom", stations, Vector3.zero).transform;
            // header
            var header = EomEditorKit.Panel("Header", r.Root, new Vector2(3.6f, 0.52f), new Vector3(0f, 3.9f, 14.2f), Quaternion.identity, "frameBrown", 0.06f);
            EomEditorKit.Badge("LevelTab", header, "LEVEL 2", new Vector2(0.7f, 0.2f), EomEditorKit.LevelBlue, new Vector3(0f, 0.37f, -0.05f), 0.1f);
            EomEditorKit.Text("Title", header, "KINEMATICS ESCAPE ROOM", 0.1f, Y, new Vector3(0f, 0.08f, -0.035f), new Vector2(3.4f, 0.18f), TextAlignmentOptions.Center, true, false);
            EomEditorKit.Text("Subtitle", header, "Solve the three motion problems to open the hatch.", 0.04f, W, new Vector3(0f, -0.13f, -0.035f), new Vector2(3.4f, 0.1f), TextAlignmentOptions.Center, false, false);
            // cards
            var cards = EomEditorKit.Node("ProblemCards", r.Root, Vector3.zero).transform;
            for (int i = 0; i < 3; i++) r.Cards[i] = Card(cards, i, new Vector3(-1.78f + 1.78f * i, 2.92f, 14.15f));
            // hatch
            r.Hatch = Hatch("IntermediateHatch", r.Root, new Vector3(0f, 0f, 14.45f), "LOCKED", "0/3 SOLVED", null, Color.white, true);
            // feedback strip
            var strip = EomEditorKit.Panel("FeedbackStrip", r.Root, new Vector2(2.7f, 0.28f), new Vector3(0f, 2.08f, 13.95f), Quaternion.identity, "frameSteel", 0.035f);
            r.Presenter = strip.gameObject.AddComponent<EomProblemPresenter>();
            r.Presenter.activeCardLabel = EomEditorKit.Text("ActiveCard", strip, string.Empty, 0.026f, EomEditorKit.Cyan, new Vector3(-1.02f, 0f, -0.035f), new Vector2(0.62f, 0.24f), TextAlignmentOptions.Left, true, true);
            r.Presenter.feedback = EomEditorKit.Text("Feedback", strip, string.Empty, 0.026f, W, new Vector3(0.3f, 0f, -0.035f), new Vector2(2.0f, 0.26f), TextAlignmentOptions.Center, false, true);
            r.Presenter.feedback.enableAutoSizing = true; r.Presenter.feedback.fontSizeMin = r.Presenter.feedback.fontSize * 0.6f; r.Presenter.feedback.fontSizeMax = r.Presenter.feedback.fontSize;

            // workbench (left)
            var wb = Lectern("KnownUnknownWorkbench", r.Root, new Vector3(-1.4f, 0f, 12.75f), -30f, new Vector2(1.15f, 0.82f));
            var sel = wb.gameObject.AddComponent<EomKnownUnknownSelector>();
            EomEditorKit.Badge("KnownHead", wb, "KNOWN", new Vector2(0.5f, 0.07f), EomEditorKit.LevelBlue, new Vector3(-0.29f, 0.35f, -0.04f), 0.04f);
            EomEditorKit.Badge("UnknownHead", wb, "UNKNOWN", new Vector2(0.5f, 0.07f), EomEditorKit.LevelBlue, new Vector3(0.29f, 0.35f, -0.04f), 0.04f);
            EomEditorKit.Badge("EquationHead", wb, "EQUATION", new Vector2(0.5f, 0.07f), EomEditorKit.LevelBlue, new Vector3(0.29f, 0.02f, -0.04f), 0.04f);
            string[] known = { "u (initial velocity)", "v (final velocity)", "a (acceleration)", "t (time)", "s (displacement)" };
            sel.knownButtons = new EomPressButton[5];
            for (int q = 0; q < 5; q++)
                sel.knownButtons[q] = EomEditorKit.Button("Known_" + (EomQuantity)q, wb, known[q], new Vector2(0.5f, 0.082f), EomEditorKit.KeyBlue, new Vector3(-0.29f, 0.24f - q * 0.105f, -0.045f), null, 0.03f);
            sel.unknownButtons = new EomPressButton[5];
            var uq = new[] { EomQuantity.V, EomQuantity.S, EomQuantity.A, EomQuantity.T };
            for (int k = 0; k < 4; k++)
                sel.unknownButtons[(int)uq[k]] = EomEditorKit.Button("Unknown_" + uq[k], wb, EomEquationApplicability.Symbol(uq[k]), new Vector2(0.22f, 0.08f), EomEditorKit.KeyBlue, new Vector3(0.17f + (k % 2) * 0.24f, 0.24f - (k / 2) * 0.1f, -0.045f), null, 0.045f);
            sel.equationButtons = new EomPressButton[3];
            for (int e = 0; e < 3; e++)
                sel.equationButtons[e] = EomEditorKit.Button("Equation_" + (EomEquationId)e, wb, EomEquationDefinition.All[e].Display, new Vector2(0.5f, 0.078f), EomEditorKit.KeyBlue, new Vector3(0.29f, -0.09f - e * 0.1f, -0.045f), null, 0.036f);
            r.Workbench = sel;

            // keypad (right)
            var kp = Lectern("NumericKeypad", r.Root, new Vector3(1.4f, 0f, 12.75f), 30f, new Vector2(0.95f, 0.9f));
            var keypad = kp.gameObject.AddComponent<EomNumericKeypad>();
            EomEditorKit.Badge("InputHead", kp, "INPUT", new Vector2(0.86f, 0.07f), EomEditorKit.LevelBlue, new Vector3(0f, 0.39f, -0.04f), 0.042f);
            keypad.digits = new EomPressButton[10];
            string[,] grid = { { "7", "8", "9", "<" }, { "4", "5", "6", "+/-" }, { "1", "2", "3", "." } };
            for (int row = 0; row < 3; row++)
                for (int col = 0; col < 4; col++)
                {
                    string l = grid[row, col];
                    var pos = new Vector3(-0.3225f + col * 0.215f, 0.26f - row * 0.145f, -0.045f);
                    string label = l == "<" ? "\u2190" : l;
                    var btn = EomEditorKit.Button("Key_" + (l == "<" ? "Back" : l == "+/-" ? "Sign" : l == "." ? "Dot" : l), kp, label, new Vector2(0.19f, 0.12f), EomEditorKit.KeyBlue, pos, null, 0.055f);
                    int d;
                    if (int.TryParse(l, out d)) keypad.digits[d] = btn;
                    else if (l == "<") keypad.backspaceButton = btn;
                    else if (l == "+/-") keypad.signButton = btn;
                    else keypad.decimalButton = btn;
                }
            keypad.digits[0] = EomEditorKit.Button("Key_0", kp, "0", new Vector2(0.405f, 0.12f), EomEditorKit.KeyBlue, new Vector3(-0.215f, -0.175f, -0.045f), null, 0.055f);
            keypad.clearButton = EomEditorKit.Button("Key_Clear", kp, "CLEAR", new Vector2(0.405f, 0.12f), EomEditorKit.KeyBlue, new Vector3(0.215f, -0.175f, -0.045f), null, 0.045f);
            r.Hint = EomEditorKit.Button("HintButton", kp, "HINT", new Vector2(0.3f, 0.1f), EomEditorKit.LevelOrange, new Vector3(-0.27f, -0.335f, -0.045f));
            keypad.submitButton = EomEditorKit.Button("Key_Submit", kp, "SUBMIT", new Vector2(0.5f, 0.1f), EomEditorKit.ButtonGreen, new Vector3(0.17f, -0.335f, -0.045f));
            r.Keypad = keypad;
            return r;
        }
    }
}