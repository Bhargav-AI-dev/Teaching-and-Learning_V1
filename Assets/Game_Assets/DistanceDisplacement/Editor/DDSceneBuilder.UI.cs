using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace DistanceDisplacement.Editor
{
    public static partial class DDSceneBuilder
    {
        static readonly Color TextSoft = new Color(0.79f, 0.84f, 0.95f);
        static readonly Color RowColor = new Color(0.106f, 0.165f, 0.302f);

        static Material PanelMat => Mat("Materials/UI/M_PanelNavy", new Color(Navy.r, Navy.g, Navy.b, 1f), unlit: true, doubleSided: true);
        static Material SolidMat(string name, Color c) => Mat("Materials/UI/" + name, c, unlit: true, doubleSided: true);

        static GameObject Panel(Transform parent, string name, Vector2 size, Vector3 local, float radius, Material mat)
        {
            var mesh = SaveMesh(DDMeshTools.RoundedRect(name, size.x, size.y, radius), Gen("UI_" + name.Replace(" ", "") + "_" + Mathf.RoundToInt(size.x * 100) + "x" + Mathf.RoundToInt(size.y * 100)));
            var go = MeshObject(name, parent, mesh, mat, false, false);
            go.transform.localPosition = local;
            go.GetComponent<MeshRenderer>().receiveShadows = false;
            return go;
        }

        static LineRenderer Frame(Transform parent, Vector2 size, Vector3 local, float width)
        {
            var hw = size.x / 2f; var hh = size.y / 2f;
            return Outline(parent, new[] { new Vector3(-hw, -hh, 0f) + local, new Vector3(-hw, hh, 0f) + local, new Vector3(hw, hh, 0f) + local, new Vector3(hw, -hh, 0f) + local }, width);
        }

        static AnswerButton Button(Transform parent, string name, string caption, Vector3 local, Vector2 size, float fontSize, DDGameManager game, string command, int index)
        {
            var root = Child(parent, name, local);
            var face = Panel(root, "Face", size, Vector3.zero, Mathf.Min(size.y * 0.3f, 0.02f), SolidMat("M_ButtonFace", RowColor));
            var col = root.gameObject.AddComponent<BoxCollider>();
            col.size = new Vector3(size.x, size.y, 0.03f);
            var xr = root.gameObject.AddComponent<XRSimpleInteractable>();
            xr.colliders.Clear(); xr.colliders.Add(col);
            var b = root.gameObject.AddComponent<AnswerButton>();
            b.game = game; b.command = command; b.index = index;
            b.face = face.GetComponent<MeshRenderer>();
            b.outline = Frame(root, size, new Vector3(0f, 0f, -0.004f), 0.003f);
            var label = Text(root, "Label", caption, new Vector3(0f, 0f, -0.006f), size - new Vector2(0.02f, 0.008f), fontSize, Color.white);
            label.enableAutoSizing = true; label.fontSizeMin = fontSize * 0.75f; label.fontSizeMax = fontSize;
            b.label = label;
            return b;
        }

        static void BuildUi(Transform ui, DDGameManager game)
        {
            var eye = game.head;
            var panels = Child(ui, "Lesson panels (lazy follow, 2.2 m)");
            panels.position = eye.position + Vector3.forward * 1.2f;
            panels.localScale = Vector3.one * 0.75f;
            var follow = panels.gameObject.AddComponent<DDLazyFollow>();
            follow.head = eye; follow.distance = 1.2f; follow.heightOffset = 0.07f;
            game.levelManager.panels = follow;

            // ---- Title card (upper left)
            var titleRoot = Child(panels, "TitleCard", new Vector3(-0.92f, 0.66f, 0f));
            titleRoot.localRotation = Quaternion.identity;
            Panel(titleRoot, "Title background", new Vector2(1.2f, 0.27f), Vector3.zero, 0.035f, PanelMat);
            BuildMapIcon(titleRoot, new Vector3(-0.47f, 0f, -0.005f));
            var title = titleRoot.gameObject.AddComponent<TitleCard>();
            title.title = Text(titleRoot, "Title", "Choose the Shortest Route", new Vector3(0.09f, 0.062f, -0.006f), new Vector2(0.95f, 0.09f), 0.62f, Color.white, TextAlignmentOptions.Left);
            title.subtitle = Text(titleRoot, "Subtitle", "Three paths reach the same destination.\nPredict which has the smallest distance.", new Vector3(0.09f, -0.048f, -0.006f), new Vector2(0.95f, 0.12f), 0.38f, TextSoft, TextAlignmentOptions.TopLeft, false);
            title.title.enableAutoSizing = true; title.title.fontSizeMin = 0.4f; title.title.fontSizeMax = 0.62f;
            game.titleCard = title;

            // ---- Instructor subtitles (always on), under the title
            var sub = Child(panels, "Subtitles (instructor)", new Vector3(-0.92f, 0.45f, 0f));
            sub.localRotation = Quaternion.identity;
            Panel(sub, "Subtitle background", new Vector2(1.2f, 0.13f), Vector3.zero, 0.03f, PanelMat);
            var voice = sub.gameObject.AddComponent<InstructorVoice>();
            voice.subtitle = Text(sub, "Line", "", new Vector3(0f, 0f, -0.006f), new Vector2(1.14f, 0.11f), 0.38f, new Color(1f, 0.93f, 0.7f), TextAlignmentOptions.Left);
            voice.subtitle.enableAutoSizing = true; voice.subtitle.fontSizeMin = 0.24f; voice.subtitle.fontSizeMax = 0.38f;
            var voiceSource = sub.gameObject.AddComponent<AudioSource>(); voiceSource.playOnAwake = false; voiceSource.spatialBlend = 0f;
            voice.source = voiceSource;
            game.voice = voice;
            game.guide.voice = voice;

            // ---- Distance HUD (lower left)
            var hudRoot = Child(panels, "DistanceHUD", new Vector3(-0.98f, -0.66f, 0.0f));
            hudRoot.localRotation = Quaternion.identity;
            Panel(hudRoot, "HUD background", new Vector2(1.2f, 0.15f), Vector3.zero, 0.03f, PanelMat);
            var hud = hudRoot.gameObject.AddComponent<DistanceHUD>();
            var dotMesh = SaveMesh(DDMeshTools.Disc("HudDot", 0.022f, 20, false), Gen("UI_HudDot"));
            MeshObject("Orange dot", hudRoot, dotMesh, SolidMat("M_DotOrange", Orange), false, false).transform.localPosition = new Vector3(-0.55f, 0.03f, -0.006f);
            MeshObject("Blue dot", hudRoot, dotMesh, SolidMat("M_DotBlue", new Color(0.35f, 0.62f, 1f)), false, false).transform.localPosition = new Vector3(0.02f, 0.03f, -0.006f);
            hud.distance = Text(hudRoot, "Distance", "DISTANCE  0.0 m", new Vector3(-0.255f, 0.03f, -0.006f), new Vector2(0.52f, 0.07f), 0.4f, new Color(1f, 0.7f, 0.28f), TextAlignmentOptions.Left);
            hud.displacement = Text(hudRoot, "Displacement", "DISPLACEMENT  0.0 m", new Vector3(0.31f, 0.03f, -0.006f), new Vector2(0.56f, 0.07f), 0.4f, new Color(0.45f, 0.7f, 1f), TextAlignmentOptions.Left);
            hud.scoreText = Text(hudRoot, "Score", "Score 0", new Vector3(-0.38f, -0.04f, -0.006f), new Vector2(0.4f, 0.05f), 0.26f, TextSoft, TextAlignmentOptions.Left, false);
            hud.hint = Text(hudRoot, "Hint", "WASD walk | right-drag look | 1-4 choose | Enter | G auto-walk", new Vector3(0.2f, -0.04f, -0.006f), new Vector2(0.76f, 0.05f), 0.24f, new Color(0.7f, 0.76f, 0.88f), TextAlignmentOptions.Right, false);
            game.hud = hud;

            // ---- Step cards (right column)
            var stepsRoot = Child(panels, "StepCards", new Vector3(1.12f, 0.06f, 0f));
            stepsRoot.localRotation = Quaternion.identity;
            var steps = stepsRoot.gameObject.AddComponent<StepCards>();
            var cardSizes = new[] { new Vector2(0.66f, 0.5f), new Vector2(0.66f, 0.5f), new Vector2(0.66f, 0.6f) };
            var cardY = new[] { 0.54f, 0.0f, -0.58f };
            var cardTitles = new[] { "Look at the Three Paths", "Predict the Shortest Distance", "Find Out the Answer" };
            var badgeMesh = SaveMesh(DDMeshTools.Disc("Badge", 0.03f, 28, false), Gen("UI_Badge"));
            var cards = new Transform[3];
            for (int i = 0; i < 3; i++)
            {
                var card = Child(stepsRoot, "Card " + (i + 1), new Vector3(0f, cardY[i], 0f));
                card.localRotation = Quaternion.identity;
                cards[i] = card;
                Panel(card, "Card background", cardSizes[i], Vector3.zero, 0.03f, PanelMat);
                steps.frames[i] = Frame(card, cardSizes[i], new Vector3(0f, 0f, -0.003f), 0.003f);
                float top = cardSizes[i].y / 2f - 0.045f;
                var badge = MeshObject("Number badge", card, badgeMesh, SolidMat("M_Badge", Color.white), false, false);
                badge.transform.localPosition = new Vector3(-0.285f, top, -0.006f);
                steps.badges[i] = badge.GetComponent<MeshRenderer>();
                Text(card, "Number", (i + 1).ToString(), new Vector3(-0.285f, top, -0.009f), new Vector2(0.06f, 0.06f), 0.34f, Color.white);
                steps.titles[i] = Text(card, "Title", cardTitles[i], new Vector3(0.04f, top, -0.006f), new Vector2(0.56f, 0.06f), 0.36f, Color.white, TextAlignmentOptions.Left);
                steps.titles[i].enableAutoSizing = true; steps.titles[i].fontSizeMin = 0.28f; steps.titles[i].fontSizeMax = 0.36f;
            }
            var screenMesh1 = SaveMesh(DDMeshTools.Quad("MiniView1", 0.61f, 0.36f), Gen("UI_MiniView1"));
            var mini1 = MeshObject("Mini view (live camera)", cards[0], screenMesh1, SolidMat("M_MiniView", Color.white), false, false);
            mini1.transform.localPosition = new Vector3(0f, -0.035f, -0.005f);
            steps.miniView1 = mini1.GetComponent<MeshRenderer>();
            var screenMesh3 = SaveMesh(DDMeshTools.Quad("MiniView3", 0.61f, 0.25f), Gen("UI_MiniView3"));
            var mini3 = MeshObject("Mini view (answer)", cards[2], screenMesh3, SolidMat("M_MiniView", Color.white), false, false);
            mini3.transform.localPosition = new Vector3(0f, 0.105f, -0.005f);
            steps.miniView3 = mini3.GetComponent<MeshRenderer>();
            var banner = Panel(cards[2], "Answer banner", new Vector2(0.6f, 0.085f), new Vector3(0f, -0.03f, -0.008f), 0.015f, SolidMat("M_Banner", new Color(0.07f, 0.23f, 0.55f)));
            Frame(banner.transform, new Vector2(0.6f, 0.085f), new Vector3(0f, 0f, -0.002f), 0.004f).startColor = new Color(0.36f, 0.62f, 1f);
            steps.banner = banner;
            steps.bannerText = Text(banner.transform, "Banner text", "Path B is the shortest route (smallest distance).", new Vector3(0f, 0f, -0.004f), new Vector2(0.57f, 0.078f), 0.3f, Color.white);
            steps.bannerText.enableAutoSizing = true; steps.bannerText.fontSizeMin = 0.22f; steps.bannerText.fontSizeMax = 0.3f;
            steps.info = Text(cards[2], "Info", "", new Vector3(0f, -0.145f, -0.006f), new Vector2(0.61f, 0.115f), 0.27f, TextSoft, TextAlignmentOptions.TopLeft, false);
            steps.info.enableAutoSizing = true; steps.info.fontSizeMin = 0.2f; steps.info.fontSizeMax = 0.27f;
            for (int i = 0; i < 3; i++)
                steps.actions[i] = Button(cards[2], "Action " + (i + 1), "Continue", new Vector3(-0.205f + i * 0.205f, -0.255f, -0.006f), new Vector2(0.195f, 0.065f), 0.26f, game, "continue", i);

            var miniCam = new GameObject("Mini camera (step cards)").AddComponent<Camera>();
            miniCam.transform.SetParent(ui, false);
            miniCam.enabled = false;
            miniCam.cullingMask = ~(1 << UiLayer);
            miniCam.fieldOfView = 50f; miniCam.nearClipPlane = 0.3f; miniCam.farClipPlane = 600f;
            miniCam.clearFlags = CameraClearFlags.Skybox;
            var miniData = miniCam.gameObject.AddComponent<UniversalAdditionalCameraData>(); miniData.renderShadows = false; miniData.renderPostProcessing = false;
            steps.miniCamera = miniCam;
            game.steps = steps;

            // ---- Answer board (inside card 2)
            var board = cards[1].gameObject.AddComponent<AnswerBoard>();
            board.prompt = Text(cards[1], "Prompt", "", new Vector3(0f, 0.13f, -0.006f), new Vector2(0.61f, 0.075f), 0.3f, TextSoft, TextAlignmentOptions.Left, false);
            board.prompt.enableAutoSizing = true; board.prompt.fontSizeMin = 0.22f; board.prompt.fontSizeMax = 0.3f;
            var squareMesh = SaveMesh(DDMeshTools.RoundedRect("BadgeSquare", 0.055f, 0.055f, 0.008f), Gen("UI_BadgeSquare"));
            for (int i = 0; i < 4; i++)
            {
                var row = Button(cards[1], "Row " + (char)('A' + i), "Option", new Vector3(0f, 0.05f - i * 0.085f, -0.006f), new Vector2(0.6f, 0.075f), 0.34f, game, "answer", i);
                row.label.alignment = TextAlignmentOptions.Left;
                row.label.transform.localPosition = new Vector3(0.05f, 0f, -0.006f);
                row.label.rectTransform.sizeDelta = new Vector2(0.48f, 0.065f);
                var badge = MeshObject("Letter badge", row.transform, squareMesh, SolidMat("M_Badge", Color.white), false, false);
                badge.transform.localPosition = new Vector3(-0.255f, 0f, -0.007f);
                board.badges[i] = badge.GetComponent<MeshRenderer>();
                board.letters[i] = Text(row.transform, "Letter", ((char)('A' + i)).ToString(), new Vector3(-0.255f, 0f, -0.01f), new Vector2(0.055f, 0.055f), 0.3f, Color.white);
                board.rows[i] = row;
            }
            game.board = board;

            SetLayerRecursive(panels.gameObject, UiLayer);
            OverlayUi(panels);
            BuildResultPanel(ui, game);
            BuildMapBoard(ui, game);
        }

        /// <summary>
        /// The lazy-follow lesson panels are drawn on top of the world (depth test off, fixed order), so the signpost,
        /// trees or a stone can never cover the HUD or the step cards. World boards keep normal depth.
        /// </summary>
        static void OverlayUi(Transform panels)
        {
            var cache = new Dictionary<Material, Material>();
            Directory.CreateDirectory(Root + "/Materials/UI/Overlay");
            Material Overlay(Material m, int queue)
            {
                if (m == null) return null;
                if (cache.TryGetValue(m, out var o)) return o;
                string path = Root + "/Materials/UI/Overlay/" + m.name + "_Overlay.mat";
                o = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (o == null) { o = new Material(m); AssetDatabase.CreateAsset(o, path); }
                o.shader = m.shader; o.CopyPropertiesFromMaterial(m);
                o.SetFloat("_ZTest", (float)CompareFunction.Always);
                o.SetFloat("unity_GUIZTestMode", (float)CompareFunction.Always);
                o.renderQueue = queue;
                EditorUtility.SetDirty(o);
                cache[m] = o;
                return o;
            }
            foreach (var r in panels.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
                if (r.GetComponent<TMP_Text>() != null) continue;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    string n = mats[i].name;
                    int q = r is LineRenderer ? 3115 : n.Contains("PanelNavy") ? 3100 : n.Contains("Badge") || n.Contains("Dot") || n.Contains("Pin") || n.Contains("Fold") ? 3120 : n.Contains("Banner") ? 3112 : 3110;
                    mats[i] = Overlay(mats[i], q);
                }
                r.sharedMaterials = mats;
            }
            var fontMat = Overlay(font.material, 3200);
            foreach (var t in panels.GetComponentsInChildren<TMP_Text>(true)) t.fontSharedMaterial = fontMat;
        }

        static void BuildMapIcon(Transform parent, Vector3 local)
        {
            var icon = Child(parent, "Map-pin icon", local);
            var mapMesh = SaveMesh(DDMeshTools.RoundedRect("MapIcon", 0.15f, 0.13f, 0.012f), Gen("UI_MapIcon"));
            MeshObject("Map", icon, mapMesh, SolidMat("M_MapIcon", new Color(0.78f, 0.88f, 1f)), false, false).transform.localRotation = Quaternion.Euler(0f, 0f, -4f);
            var fold = SaveMesh(DDMeshTools.Quad("Fold", 0.006f, 0.13f), Gen("UI_MapFold"));
            foreach (float x in new[] { -0.025f, 0.025f }) MeshObject("Fold", icon, fold, SolidMat("M_MapFold", new Color(0.55f, 0.68f, 0.88f)), false, false).transform.localPosition = new Vector3(x, 0f, -0.001f);
            var pin = MeshObject("Pin", icon, SaveMesh(DDMeshTools.Disc("Pin", 0.028f, 20, false), Gen("UI_Pin")), SolidMat("M_Pin", new Color(0.84f, 0.2f, 0.2f)), false, false);
            pin.transform.localPosition = new Vector3(0.012f, 0.03f, -0.003f);
            var tip = new DDMeshBuilder();
            tip.Tri(new Vector3(-0.016f, 0.02f, 0f), new Vector3(0.016f, 0.02f, 0f), new Vector3(0f, -0.03f, 0f), Color.white);
            MeshObject("Pin tip", icon, SaveMesh(DDMeshTools.Make("PinTip", tip.v, tip.t, null, null, true), Gen("UI_PinTip")), SolidMat("M_Pin", new Color(0.84f, 0.2f, 0.2f)), false, false).transform.localPosition = new Vector3(0.012f, 0.03f, -0.003f);
        }

        static void BuildResultPanel(Transform ui, DDGameManager game)
        {
            var root = Child(ui, "ResultPanel (world board)");
            var panel = root.gameObject.AddComponent<ResultPanel>();
            Panel(root, "Board", new Vector2(2.1f, 1.3f), Vector3.zero, 0.06f, PanelMat);
            Frame(root, new Vector2(2.1f, 1.3f), new Vector3(0f, 0f, -0.004f), 0.008f).startColor = new Color(0.36f, 0.62f, 1f);
            var pair = Child(root, "Pair (Level 3)");
            panel.pairRoot = pair.gameObject;
            Panel(pair, "Distance box", new Vector2(0.92f, 0.62f), new Vector3(-0.5f, 0.12f, -0.006f), 0.04f, SolidMat("M_ResultDistance", new Color(0.35f, 0.2f, 0.06f)));
            Panel(pair, "Displacement box", new Vector2(0.92f, 0.62f), new Vector3(0.5f, 0.12f, -0.006f), 0.04f, SolidMat("M_ResultDisplacement", new Color(0.08f, 0.2f, 0.45f)));
            panel.leftTitle = Text(pair, "Left title", "TOTAL DISTANCE", new Vector3(-0.5f, 0.33f, -0.01f), new Vector2(0.86f, 0.1f), 0.42f, new Color(1f, 0.75f, 0.35f));
            panel.leftValue = Text(pair, "Left value", "40 m", new Vector3(-0.5f, 0.08f, -0.01f), new Vector2(0.86f, 0.36f), 2.4f, new Color(1f, 0.7f, 0.25f));
            panel.rightTitle = Text(pair, "Right title", "DISPLACEMENT", new Vector3(0.5f, 0.33f, -0.01f), new Vector2(0.86f, 0.1f), 0.42f, new Color(0.55f, 0.75f, 1f));
            panel.rightValue = Text(pair, "Right value", "0 m", new Vector3(0.5f, 0.08f, -0.01f), new Vector2(0.86f, 0.36f), 2.4f, new Color(0.45f, 0.7f, 1f));
            panel.caption = Text(pair, "Caption", "", new Vector3(0f, -0.42f, -0.01f), new Vector2(1.9f, 0.3f), 0.34f, Color.white);
            panel.caption.enableAutoSizing = true; panel.caption.fontSizeMin = 0.2f; panel.caption.fontSizeMax = 0.34f;

            var final = Child(root, "Final screen");
            panel.finalRoot = final.gameObject;
            panel.finalTitle = Text(final, "Title", "Lesson complete!", new Vector3(0f, 0.5f, -0.01f), new Vector2(1.9f, 0.16f), 0.7f, Color.white);
            var starMesh = SaveMesh(DDMeshTools.Star("Star", 0.05f, 0.022f, 0.012f), Gen("UI_Star"));
            var starMat = Mat("Materials/UI/M_Star", new Color(1f, 0.78f, 0.2f), 0.4f, emission: new Color(0.6f, 0.4f, 0.05f));
            for (int i = 0; i < 3; i++)
            {
                float y = 0.27f - i * 0.17f;
                panel.levelNames[i] = Text(final, "Level " + (i + 1), "Level", new Vector3(-0.38f, y, -0.01f), new Vector2(1.15f, 0.12f), 0.32f, Color.white, TextAlignmentOptions.Left);
                panel.levelNames[i].enableAutoSizing = true; panel.levelNames[i].fontSizeMin = 0.2f; panel.levelNames[i].fontSizeMax = 0.32f;
                panel.levelScores[i] = Text(final, "Score " + (i + 1), "0 / 0", new Vector3(0.4f, y, -0.01f), new Vector2(0.36f, 0.12f), 0.32f, TextSoft, TextAlignmentOptions.Right);
                for (int k = 0; k < 3; k++)
                {
                    var star = MeshObject("Star " + (i + 1) + "." + (k + 1), final, starMesh, starMat, false, false);
                    star.transform.localPosition = new Vector3(0.67f + k * 0.12f, y, -0.012f);
                    panel.stars[i * 3 + k] = star.GetComponent<MeshRenderer>();
                }
            }
            panel.totalText = Text(final, "Total", "Total score 0", new Vector3(0f, -0.25f, -0.01f), new Vector2(1.9f, 0.12f), 0.45f, new Color(1f, 0.85f, 0.4f));
            panel.replayButton = Button(final, "Replay button", "Replay", new Vector3(-0.32f, -0.47f, -0.01f), new Vector2(0.5f, 0.13f), 0.38f, game, "replaygame", 0);
            panel.nextButton = Button(final, "Next button", "Next", new Vector3(0.32f, -0.47f, -0.01f), new Vector2(0.5f, 0.13f), 0.38f, game, "nextscene", 1);
            root.gameObject.SetActive(false);
            game.results = panel;
        }

        static void BuildMapBoard(Transform ui, DDGameManager game)
        {
            var root = Child(ui, "Map board (at the cabin)");
            root.position = new Vector3(-3.1f, 0f, 13.9f);
            root.rotation = Quaternion.Euler(0f, 10f, 0f);
            var board = root.gameObject.AddComponent<MapBoard>();
            var mb = new DDMeshBuilder();
            mb.Box(new Vector3(-0.6f, 0.75f, 0.06f), new Vector3(0.1f, 1.5f, 0.1f), Quaternion.identity, DDPalette.Fence);
            mb.Box(new Vector3(0.6f, 0.75f, 0.06f), new Vector3(0.1f, 1.5f, 0.1f), Quaternion.identity, DDPalette.Fence);
            MeshObject("Stand", root, SaveMesh(mb.Build("MapStand"), Gen("UI_MapStand")), PaletteMaterial, false);
            Panel(root, "Board", new Vector2(1.55f, 1.62f), new Vector3(0f, 2.05f, 0f), 0.05f, PanelMat);
            board.heading = Text(root, "Heading", "MAP: the three paths", new Vector3(0f, 2.76f, -0.01f), new Vector2(1.45f, 0.12f), 0.48f, Color.white);
            var screen = MeshObject("Map picture", root, SaveMesh(DDMeshTools.Quad("MapScreen", 1.2f, 1.2f), Gen("UI_MapScreen")), SolidMat("M_MiniView", Color.white), false, false);
            screen.transform.localPosition = new Vector3(0f, 2.08f, -0.01f);
            board.screen = screen.GetComponent<MeshRenderer>();
            var colors = new[] { Red, Blue, Green };
            for (int i = 0; i < 3; i++)
                board.lengthLabels[i] = Text(root, "Length " + "ABC"[i], "ABC"[i] + "  ? m", new Vector3(-0.48f + i * 0.48f, 1.38f, -0.01f), new Vector2(0.46f, 0.12f), 0.5f, Color.Lerp(colors[i], Color.white, 0.25f));
            var cam = new GameObject("Map camera (top-down)").AddComponent<Camera>();
            cam.transform.SetParent(root, false);
            cam.transform.SetPositionAndRotation(new Vector3(0f, 45f, 8.0f), Quaternion.Euler(90f, 0f, 0f));
            cam.orthographic = true; cam.orthographicSize = 11.5f; cam.nearClipPlane = 1f; cam.farClipPlane = 80f;
            cam.cullingMask = ~((1 << UiLayer) | (1 << MiniOnlyLayer));
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.45f, 0.7f, 0.35f);
            cam.enabled = false;
            var data = cam.gameObject.AddComponent<UniversalAdditionalCameraData>(); data.renderShadows = false; data.renderPostProcessing = false;
            board.mapCamera = cam;
            root.gameObject.SetActive(false);
            game.mapBoard = board;
        }

        // ------------------------------------------------------------------ renders for the comparison with the reference
        public static void CaptureViews(DDGameManager game, string folder)
        {
            Directory.CreateDirectory(folder);
            var eye = game.head.GetComponent<Camera>();
            var follow = game.levelManager.panels;
            follow.Snap();
            var steps = game.steps;
            steps.SendMessage("Awake", SendMessageOptions.DontRequireReceiver);
            steps.SetActive(1);
            game.board.ShowRoutes("Which path has the smallest distance?", new[] { "Path A (Left)", "Path B (Middle)", "Path C (Right)" }, DDGameManager.RouteColors);
            game.board.Select(1);
            steps.ShowMini3(true);
            steps.ShowBanner("Path B is the shortest route (smallest distance).");
            steps.HideActions();
            game.voice.subtitle.text = "Three paths reach the same cabin. Look at each one.";
            steps.RenderMini(1, game.miniViewFrom[0], game.miniViewAt[0]);
            steps.RenderMini(3, game.miniViewFrom[0], game.miniViewAt[0]);
            foreach (var t in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None)) t.ForceMeshUpdate();
            game.arrow.label.gameObject.SetActive(false);
            Render(eye, folder + "/02_start_view.png", 1536, 1024);
            Render(steps.miniCamera, folder + "/10_minicam.png", 768, 540);
            game.board.Clear("");
            steps.HideBanner();
            steps.ShowMini3(false);
            game.voice.subtitle.text = "";
            var pos = eye.transform.position; var rot = eye.transform.rotation;
            int mask = eye.cullingMask;
            eye.cullingMask = mask & ~(1 << UiLayer);
            foreach (var (name, p, look) in new[]
            {
                ("03_scene_no_ui", pos, pos + rot * Vector3.forward),
                ("04_overview_L1", new Vector3(14f, 16f, -12f), new Vector3(0f, 0f, 9f)),
                ("05_cabin_front", new Vector3(0f, 2f, 7f), new Vector3(0f, 2.5f, 16f)),
                ("06_level2", new Vector3(-34f, 9f, -11f), new Vector3(-34f, 0f, 2f)),
                ("07_level3", new Vector3(50f, 8f, -6f), new Vector3(40f, 0f, 8f)),
                ("08_home_L1", new Vector3(0f, 3f, -1f), new Vector3(0f, 3f, -13f)),
                ("09_boardwalk", new Vector3(10f, 3f, 2f), new Vector3(5f, 0.5f, 9f)),
            })
            {
                eye.transform.SetPositionAndRotation(p, Quaternion.LookRotation(look - p));
                Render(eye, folder + "/" + name + ".png", 1280, 800);
            }
            eye.cullingMask = mask;
            eye.transform.SetPositionAndRotation(pos, rot);
        }

        public static void Render(Camera cam, string file, int w, int h)
        {
            var rt = new RenderTexture(w, h, 24) { antiAliasing = 4 };
            var prevT = cam.targetTexture; var prevA = RenderTexture.active;
            try
            {
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var img = new Texture2D(w, h, TextureFormat.RGB24, false);
                img.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                img.Apply();
                File.WriteAllBytes(file, img.EncodeToPNG());
                Object.DestroyImmediate(img);
            }
            finally
            {
                cam.targetTexture = prevT; RenderTexture.active = prevA;
                rt.Release(); Object.DestroyImmediate(rt);
            }
        }
    }
}









