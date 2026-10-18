// SpeedSceneBuilder.Panels: world-space uGUI + TextMeshPro panels (1 canvas pixel = 1 mm). CONVEYOR SPEED bar, belt
// selector, LEVEL header + instruction card, question board, timer, score, control strip, results, welcome, guide bubble,
// help card and countdown. Every button has a collider + XRSimpleInteractable (ray/poke), a uGUI Button (VR trigger via
// TrackedDeviceGraphicRaycaster) and is pressed by the desktop mouse hand through the same PressableButton.Press path.
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace SpeedParcelSort.Editor
{
    public static partial class SpeedSceneBuilder
    {
        static Sprite Spr(string n) { return SpeedTextureGen.Sprite(n); }

        static RectTransform Canvas3D(string name, Transform parent, Vector3 localPos, Quaternion localRot, Vector2 sizePx, bool interactive)
        {
            var g = new GameObject(name, typeof(RectTransform));
            g.transform.SetParent(parent, false);
            var c = g.AddComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)g.transform;
            rt.sizeDelta = sizePx;
            rt.localPosition = localPos;
            rt.localRotation = localRot;
            rt.localScale = Vector3.one * 0.001f;
            if (interactive) g.AddComponent<TrackedDeviceGraphicRaycaster>();
            return rt;
        }

        static RectTransform Rect(RectTransform parent, string name, Vector2 pos, Vector2 size)
        {
            var g = new GameObject(name, typeof(RectTransform));
            g.transform.SetParent(parent, false);
            var rt = (RectTransform)g.transform;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        static Image Img(RectTransform parent, string name, Vector2 pos, Vector2 size, Color c, Sprite s, bool sliced)
        {
            var rt = Rect(parent, name, pos, size);
            var im = rt.gameObject.AddComponent<Image>();
            im.sprite = s;
            im.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            im.color = c;
            im.raycastTarget = false;
            im.preserveAspect = !sliced && s != null;
            return im;
        }

        static TextMeshProUGUI Txt(RectTransform parent, string name, Vector2 pos, Vector2 size, string text, float fs, Color c, FontStyles style, TextAlignmentOptions align)
        {
            var rt = Rect(parent, name, pos, size);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = font;
            t.text = text;
            t.fontSize = fs;
            t.color = c;
            t.fontStyle = style;
            t.alignment = align;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.overflowMode = TextOverflowModes.Overflow;
            t.raycastTarget = false;
            t.richText = true;
            return t;
        }

        static T Btn<T>(RectTransform parent, string name, Vector2 pos, Vector2 size, string label, float fs) where T : PressableButton
        {
            var rt = Rect(parent, name, pos, size);
            var g = rt.gameObject;
            var fill = Img(rt, "Fill", Vector2.zero, size, theme.idleButton, Spr("UI_Rounded"), true);
            fill.raycastTarget = true;
            var ol = Img(rt, "Outline", Vector2.zero, size + new Vector2(10f, 10f), theme.idleOutline, Spr("UI_RoundedOutline"), true);
            var lab = Txt(rt, "Label", Vector2.zero, size - new Vector2(20f, 10f), label, fs, Color.white, FontStyles.Bold | FontStyles.Italic, TextAlignmentOptions.Center);
            lab.textWrappingMode = TextWrappingModes.NoWrap;
            var lk = Img(rt, "Lock", new Vector2(size.x * 0.5f - 34f, size.y * 0.5f - 34f), new Vector2(46f, 46f), Color.white, Spr("Icon_Lock"), false);
            lk.gameObject.SetActive(false);
            var cg = g.AddComponent<CanvasGroup>();
            var ub = g.AddComponent<Button>();
            ub.transition = Selectable.Transition.None;
            ub.targetGraphic = fill;
            ub.navigation = new Navigation { mode = Navigation.Mode.None };
            var col = g.AddComponent<BoxCollider>();
            col.size = new Vector3(size.x, size.y, 30f);
            col.center = new Vector3(0f, 0f, -15f);
            g.AddComponent<XRSimpleInteractable>();
            var pb = g.AddComponent<T>();
            pb.background = fill; pb.outline = ol; pb.label = lab; pb.lockIcon = lk.gameObject; pb.group = cg;
            pb.idleFill = theme.idleButton; pb.selectedFill = theme.selectBlue;
            pb.hoverFill = Color.Lerp(theme.idleButton, theme.selectBlue, 0.45f);
            pb.idleOutline = theme.idleOutline; pb.selectedOutline = theme.glow;
            pb.hoverOutline = Color.Lerp(theme.glow, Color.white, 0.5f);
            return pb;
        }

        static void Panel(RectTransform c, Vector2 size, Color outline, float alpha = 0.96f)
        {
            var bg = theme.cardNavy; bg.a = alpha;
            Img(c, "Glow", Vector2.zero, size + new Vector2(60f, 60f), new Color(outline.r, outline.g, outline.b, 0.45f), Spr("UI_Glow"), true);
            Img(c, "Background", Vector2.zero, size, bg, Spr("UI_Rounded"), true);
            Img(c, "Outline", Vector2.zero, size + new Vector2(8f, 8f), outline, Spr("UI_RoundedOutline"), true);
        }

        static RectTransform FacingCanvas(string name, Transform parent, Vector3 pos, Vector2 size, bool interactive)
        {
            var c = Canvas3D(name, parent, pos, FaceEye(pos), size, interactive);
            var fp = c.gameObject.AddComponent<FacePoint>();
            fp.applyOnEnable = false;
            return c;
        }

        static void BuildPanels(SceneRefs r)
        {
            var root = GO("Panels", null, Vector3.zero).transform;
            Color white = Color.white;

            // ---- CONVEYOR SPEED bar ----
            var sb = FacingCanvas("SpeedBar", root, new Vector3(0f, 2.62f, 3.60f), new Vector2(3000f, 520f), true);
            r.speedBarRoot = sb.gameObject;
            var barArea = Rect(sb, "Bar", new Vector2(0f, 50f), new Vector2(3000f, 420f));
            Panel(barArea, new Vector2(3000f, 420f), theme.idleOutline, 1f);
            barArea.Find("Background").GetComponent<Image>().color = theme.panelNavy;
            Img(barArea, "Chevrons", new Vector2(-1345f, 0f), new Vector2(180f, 95f), theme.chevronOrange, Spr("Icon_Chevrons"), false);
            Txt(barArea, "Title", new Vector2(-690f, 8f), new Vector2(880f, 200f), "CONVEYOR SPEED", 100f, white, FontStyles.Bold | FontStyles.Italic, TextAlignmentOptions.Center).textWrappingMode = TextWrappingModes.NoWrap;
            Txt(barArea, "Unit", new Vector2(-215f, -112f), new Vector2(330f, 80f), "\u00D70.1 m/s", 46f, SpeedTheme.Hex(0x8FB6FF), FontStyles.Bold, TextAlignmentOptions.Center);
            var panel = sb.gameObject.AddComponent<SpeedPanel>();
            panel.buttons = new SpeedButton[5];
            for (int i = 0; i < 5; i++)
            {
                var b = Btn<SpeedButton>(barArea, "Speed_" + SpeedMath.Mps(SpeedMath.Speeds[i]), new Vector2(40f + i * 258f, 0f), new Vector2(236f, 300f), SpeedMath.Mps(SpeedMath.Speeds[i]), 118f);
                b.speed = (float)SpeedMath.Speeds[i];
                var halo = Img((RectTransform)b.transform, "Halo", Vector2.zero, new Vector2(300f, 364f), new Color(0.16f, 0.71f, 1f, 0.9f), Spr("UI_Glow"), true);
                halo.transform.SetAsFirstSibling();
                halo.gameObject.SetActive(false);
                b.glowHalo = halo.gameObject;
                var sw = Img((RectTransform)b.transform, "Stopwatch", new Vector2(-78f, 98f), new Vector2(62f, 62f), Color.white, Spr("Icon_Stopwatch"), false);
                sw.gameObject.SetActive(false);
                b.stopwatchIcon = sw.gameObject;
                panel.buttons[i] = b;
            }
            panel.testButton = Btn<PressableButton>(barArea, "TEST", new Vector2(1352f, 0f), new Vector2(230f, 300f), "TEST", 78f);
            panel.testButton.gameObject.SetActive(false);
            var ro = Img(sb, "ReadoutBg", new Vector2(0f, -215f), new Vector2(1760f, 88f), new Color(theme.cardNavy.r, theme.cardNavy.g, theme.cardNavy.b, 0.92f), Spr("UI_Rounded"), true);
            panel.readout = Txt(sb, "Readout", new Vector2(0f, -215f), new Vector2(1740f, 88f), "Selected belt speed 0.2 m/s", 50f, SpeedTheme.Hex(0xBFE3FF), FontStyles.Normal, TextAlignmentOptions.Center);
            panel.pedestalKeys = r.speedKeys;
            r.speedPanel = panel;

            // ---- belt selector ----
            var bs = FacingCanvas("BeltSelector", root, new Vector3(0f, 2.255f, 3.55f), new Vector2(1600f, 150f), true);
            r.selectorRoot = bs.gameObject;
            var sel = bs.gameObject.AddComponent<BeltSelector>();
            sel.leftTab = Btn<PressableButton>(bs, "LeftBelt", new Vector2(-402f, 0f), new Vector2(780f, 140f), "LEFT BELT \u2022 0.4 m/s", 64f);
            sel.rightTab = Btn<PressableButton>(bs, "RightBelt", new Vector2(402f, 0f), new Vector2(780f, 140f), "RIGHT BELT \u2022 0.8 m/s", 64f);
            r.beltSelector = sel;

            // ---- level header + instruction card ----
            var hd = FacingCanvas("LevelHeader", root, new Vector3(0f, 1.85f, 3.50f), new Vector2(2200f, 620f), false);
            r.headerRoot = hd.gameObject;
            var h = hd.gameObject.AddComponent<LevelHeader>();
            Img(hd, "TabGlow", new Vector2(0f, 200f), new Vector2(2260f, 280f), new Color(0.16f, 0.71f, 1f, 0.35f), Spr("UI_Glow"), true);
            h.tabFill = Img(hd, "TabFill", new Vector2(0f, 200f), new Vector2(2200f, 220f), theme.l1Blue, Spr("UI_Rounded"), true);
            h.tabDark = Img(hd, "TabDark", new Vector2(560f, 200f), new Vector2(1060f, 196f), SpeedTheme.Hex(0x002B8A), Spr("UI_Rounded"), true);
            h.levelText = Txt(hd, "LevelText", new Vector2(-560f, 200f), new Vector2(1000f, 220f), "LEVEL 1", 156f, white, FontStyles.Bold | FontStyles.Italic, TextAlignmentOptions.Left);
            h.chevrons = Img(hd, "Chevrons", new Vector2(780f, 200f), new Vector2(320f, 160f), SpeedTheme.Hex(0x2E9BFF), Spr("Icon_Chevrons"), false);
            var card = Rect(hd, "Card", new Vector2(0f, -105f), new Vector2(2200f, 400f));
            h.card = card.gameObject;
            var cbg = theme.cardNavy; cbg.a = 0.97f;
            Img(card, "CardBg", Vector2.zero, new Vector2(2200f, 400f), cbg, Spr("UI_Rounded"), true);
            h.cardOutline = Img(card, "CardOutline", Vector2.zero, new Vector2(2208f, 408f), theme.l1Blue, Spr("UI_RoundedOutline"), true);
            h.magnifier = Img(card, "Magnifier", new Vector2(-800f, 50f), new Vector2(180f, 180f), Color.white, Spr("Icon_Magnifier"), false);
            h.cubes = new Image[4];
            for (int i = 0; i < 4; i++) h.cubes[i] = Img(card, "Cube_" + ColorNames[i], new Vector2(-780f + i * 100f, 62f), new Vector2(96f, 96f), Color.white, Spr("Icon_Cube_" + (ParcelColor)i), false);
            h.cardTitle = Txt(card, "Title", new Vector2(60f, 62f), new Vector2(1500f, 120f), "Observe the belt speed.", 100f, white, FontStyles.Bold | FontStyles.Italic, TextAlignmentOptions.Center);
            h.cardBody = Txt(card, "Body", new Vector2(0f, -90f), new Vector2(2050f, 190f), "Is this belt fast or slow?", 60f, SpeedTheme.Hex(0xC9D8FF), FontStyles.Normal, TextAlignmentOptions.Center);
            r.header = h;

            // ---- question board (replaces the instruction card in the Level 1 challenge) ----
            var qb = FacingCanvas("QuestionBoard", root, new Vector3(0f, 1.85f, 3.48f), new Vector2(2200f, 800f), true);
            r.questionRoot = qb.gameObject;
            Panel(qb, new Vector2(2200f, 800f), theme.l1Blue);
            var q = qb.gameObject.AddComponent<QuestionBoard>();
            q.flashPanel = Img(qb, "Flash", Vector2.zero, new Vector2(2200f, 800f), new Color(0, 0, 0, 0), Spr("UI_Rounded"), true);
            q.header = Txt(qb, "Header", new Vector2(0f, 320f), new Vector2(2000f, 120f), "QUESTION 1 / 5", 96f, white, FontStyles.Bold | FontStyles.Italic, TextAlignmentOptions.Center);
            q.subtitle = Txt(qb, "Subtitle", new Vector2(0f, 235f), new Vector2(2000f, 80f), "Observation Challenge", 58f, SpeedTheme.Hex(0x8FB6FF), FontStyles.Bold, TextAlignmentOptions.Center);
            q.question = Txt(qb, "Question", new Vector2(0f, 110f), new Vector2(2000f, 170f), "", 64f, white, FontStyles.Normal, TextAlignmentOptions.Center);
            var grp = Rect(qb, "AnswerGroup", Vector2.zero, new Vector2(2200f, 800f));
            q.questionGroup = grp.gameObject;
            q.answers = new PressableButton[5];
            for (int i = 0; i < 5; i++) q.answers[i] = Btn<PressableButton>(grp, "Answer_" + SpeedMath.Mps(SpeedMath.Speeds[i]), new Vector2(-840f + i * 420f, -80f), new Vector2(380f, 180f), SpeedMath.Mps(SpeedMath.Speeds[i]), 104f);
            Txt(grp, "Unit", new Vector2(0f, -195f), new Vector2(800f, 60f), "answers in m/s", 44f, SpeedTheme.Hex(0x8FB6FF), FontStyles.Normal, TextAlignmentOptions.Center);
            q.watchAgain = Btn<PressableButton>(grp, "WatchAgain", new Vector2(-640f, -310f), new Vector2(640f, 120f), "WATCH AGAIN (2)", 54f);
            q.feedback = Txt(grp, "Feedback", new Vector2(330f, -310f), new Vector2(1300f, 130f), "", 58f, white, FontStyles.Bold, TextAlignmentOptions.Center);
            q.startChallenge = Btn<PressableButton>(qb, "StartChallenge", new Vector2(0f, -120f), new Vector2(1100f, 230f), "START CHALLENGE", 100f);
            q.startChallenge.selectedFill = SpeedTheme.Hex(0x1FBF3A);
            q.startChallenge.gameObject.SetActive(false);
            r.questions = q;

            // ---- timer + guide (left), score + controls (right) ----
            var tb = FacingCanvas("TimerBoard", root, new Vector3(-1.75f, 1.95f, 2.70f), new Vector2(800f, 450f), false);
            r.timerRoot = tb.gameObject;
            Panel(tb, new Vector2(800f, 450f), theme.idleOutline);
            var tm = tb.gameObject.AddComponent<TimerBoard>();
            tm.title = Txt(tb, "Title", new Vector2(0f, 165f), new Vector2(760f, 90f), "STOPWATCH", 66f, white, FontStyles.Bold | FontStyles.Italic, TextAlignmentOptions.Center);
            tm.value = Txt(tb, "Value", new Vector2(0f, 25f), new Vector2(760f, 190f), "00.00 s", 156f, white, FontStyles.Bold, TextAlignmentOptions.Center);
            tm.sub = Txt(tb, "Sub", new Vector2(0f, -150f), new Vector2(760f, 110f), "A \u2192 B = 2 m", 46f, SpeedTheme.Hex(0x8FB6FF), FontStyles.Bold, TextAlignmentOptions.Center);
            r.timer = tm;

            var gb = FacingCanvas("GuideBubble", root, new Vector3(-1.75f, 2.33f, 2.70f), new Vector2(800f, 260f), false);
            r.guideRoot = gb.gameObject;
            Img(gb, "Bubble", Vector2.zero, new Vector2(800f, 260f), new Color(1f, 1f, 1f, 0.95f), Spr("UI_Rounded"), true);
            Img(gb, "Accent", new Vector2(-370f, 0f), new Vector2(26f, 220f), theme.chevronOrange, Spr("UI_Rounded"), true);
            var guide = gb.gameObject.AddComponent<GuideBubble>();
            guide.text = Txt(gb, "Text", new Vector2(15f, 0f), new Vector2(730f, 240f), "", 42f, theme.cardNavy, FontStyles.Bold, TextAlignmentOptions.Center);
            guide.voice = gb.gameObject.AddComponent<AudioSource>();
            guide.voice.playOnAwake = false; guide.voice.spatialBlend = 0f;
            guide.blip = SpeedAudioGen.Load("blip");
            r.guide = guide;

            var scb = FacingCanvas("ScoreBoard", root, new Vector3(1.75f, 1.95f, 2.70f), new Vector2(800f, 550f), false);
            r.scoreRoot = scb.gameObject;
            Panel(scb, new Vector2(800f, 550f), theme.idleOutline);
            var sc = scb.gameObject.AddComponent<ScoreBoard>();
            sc.title = Txt(scb, "Title", new Vector2(0f, 210f), new Vector2(760f, 110f), "SCORE 0", 90f, white, FontStyles.Bold | FontStyles.Italic, TextAlignmentOptions.Center);
            sc.lines = Txt(scb, "Lines", new Vector2(0f, -45f), new Vector2(740f, 400f), "", 54f, white, FontStyles.Bold, TextAlignmentOptions.Center);
            r.score = sc;

            var cs = FacingCanvas("ControlStrip", root, new Vector3(1.75f, 2.32f, 2.70f), new Vector2(800f, 170f), true);
            r.controlStrip = cs.gameObject;
            var bStart = Btn<PressableButton>(cs, "START", new Vector2(-268f, 0f), new Vector2(250f, 140f), "START", 62f);
            bStart.idleFill = SpeedTheme.Hex(0x157A35); bStart.hoverFill = SpeedTheme.Hex(0x1FBF3A);
            var bRestart = Btn<PressableButton>(cs, "RESTART", new Vector2(0f, 0f), new Vector2(250f, 140f), "RESTART", 54f);
            var bMenu = Btn<PressableButton>(cs, "MENU", new Vector2(268f, 0f), new Vector2(250f, 140f), "MENU", 62f);
            r.controlButtons.Add(bStart); r.controlButtons.Add(bRestart); r.controlButtons.Add(bMenu);

            // ---- results ----
            var rs = FacingCanvas("ResultsPanel", root, new Vector3(0f, 1.75f, 2.30f), new Vector2(1800f, 1100f), true);
            r.resultsRoot = rs.gameObject;
            Panel(rs, new Vector2(1800f, 1100f), theme.glow);
            var res = rs.gameObject.AddComponent<ResultsPanel>();
            res.title = Txt(rs, "Title", new Vector2(0f, 470f), new Vector2(1700f, 130f), "LEVEL COMPLETE!", 104f, white, FontStyles.Bold | FontStyles.Italic, TextAlignmentOptions.Center);
            res.stars = new Image[3];
            for (int i = 0; i < 3; i++) res.stars[i] = Img(rs, "Star_" + i, new Vector2(-190f + i * 190f, i == 1 ? 345f : 330f), new Vector2(160f, 160f), Color.white, Spr("Icon_StarFull"), false);
            res.starFull = Spr("Icon_StarFull"); res.starEmpty = Spr("Icon_StarEmpty");
            res.stats = Txt(rs, "Stats", new Vector2(0f, 150f), new Vector2(1720f, 250f), "", 40f, white, FontStyles.Normal, TextAlignmentOptions.Center);
            res.table = Txt(rs, "Table", new Vector2(0f, -110f), new Vector2(1500f, 280f), "", 38f, white, FontStyles.Normal, TextAlignmentOptions.Center);
            res.message = Txt(rs, "Message", new Vector2(0f, -315f), new Vector2(1700f, 120f), ResultsPanel.ClosingMessage, 42f, SpeedTheme.Hex(0xFFC21A), FontStyles.Bold, TextAlignmentOptions.Center);
            res.retry = Btn<PressableButton>(rs, "RETRY", new Vector2(-540f, -462f), new Vector2(460f, 130f), "RETRY", 66f);
            res.next = Btn<PressableButton>(rs, "NEXT", new Vector2(0f, -462f), new Vector2(460f, 130f), "NEXT LEVEL", 62f);
            res.menu = Btn<PressableButton>(rs, "MENU", new Vector2(540f, -462f), new Vector2(460f, 130f), "MENU", 66f);
            r.results = res;

            // ---- welcome ----
            var wc = FacingCanvas("WelcomePanel", root, new Vector3(0f, 1.75f, 2.30f), new Vector2(1800f, 1100f), true);
            r.welcomeRoot = wc.gameObject;
            Panel(wc, new Vector2(1800f, 1100f), theme.glow);
            var wel = wc.gameObject.AddComponent<WelcomePanel>();
            wel.title = Txt(wc, "Title", new Vector2(0f, 410f), new Vector2(1700f, 150f), "Welcome to Parcel Sort VR", 112f, white, FontStyles.Bold | FontStyles.Italic, TextAlignmentOptions.Center);
            wel.subtitle = Txt(wc, "Subtitle", new Vector2(0f, 300f), new Vector2(1700f, 100f), "Speed Challenge", 84f, theme.glow, FontStyles.Bold | FontStyles.Italic, TextAlignmentOptions.Center);
            Txt(wc, "Tagline", new Vector2(0f, 215f), new Vector2(1700f, 70f), "", 46f, SpeedTheme.Hex(0xC9D8FF), FontStyles.Normal, TextAlignmentOptions.Center);
            wel.startTutorial = Btn<PressableButton>(wc, "StartTutorial", new Vector2(-330f, 90f), new Vector2(600f, 150f), "START TUTORIAL", 64f);
            wel.startTutorial.idleFill = SpeedTheme.Hex(0x157A35); wel.startTutorial.hoverFill = SpeedTheme.Hex(0x1FBF3A);
            wel.skip = Btn<PressableButton>(wc, "Skip", new Vector2(0f, 90f), new Vector2(600f, 150f), "PLAY", 64f);
            wel.startTutorial.gameObject.SetActive(false);
            wel.levels = new PressableButton[3];
            for (int i = 0; i < 3; i++) wel.levels[i] = Btn<PressableButton>(wc, "Level_" + (i + 1), new Vector2(-560f + i * 560f, -110f), new Vector2(500f, 140f), "LEVEL " + (i + 1), 60f);
            wel.seated = Btn<PressableButton>(wc, "Seated", new Vector2(0f, -280f), new Vector2(700f, 110f), "SEATED MODE: OFF", 50f);
            wel.info = Txt(wc, "Info", new Vector2(0f, -420f), new Vector2(1700f, 120f), "", 38f, SpeedTheme.Hex(0x8FB6FF), FontStyles.Normal, TextAlignmentOptions.Center);
            r.welcome = wel;

            // ---- help card (H) ----
            var hc = FacingCanvas("HelpCard", root, new Vector3(0f, 1.72f, 2.20f), new Vector2(1400f, 900f), false);
            Panel(hc, new Vector2(1400f, 900f), theme.chevronOrange);
            Txt(hc, "Title", new Vector2(0f, 370f), new Vector2(1300f, 110f), "CONTROLS", 90f, white, FontStyles.Bold | FontStyles.Italic, TextAlignmentOptions.Center);
            Txt(hc, "Body", new Vector2(0f, -40f), new Vector2(1300f, 700f),
                "<b>Desktop</b>   Left-click button = press   \u2022   Hold left-click near a box = grab, release = drop / throw\n" +
                "Mouse wheel = raise / lower hand   \u2022   Right-drag = look around   \u2022   Middle-click = recentre\n" +
                "1-5 = speeds 0.2-1.0 m/s   \u2022   Tab = switch belt   \u2022   Space = START   \u2022   R = restart   \u2022   Esc = menu   \u2022   H = this card\n\n" +
                "<b>VR</b>   Point + trigger = press panels   \u2022   Poke = pedestal buttons   \u2022   Grip = grab (also short far grab)\n" +
                "Release grip = drop / throw   \u2022   Both hands can hold a box", 44f, white, FontStyles.Normal, TextAlignmentOptions.Center);
            r.help = hc.gameObject;
            r.help.SetActive(false);

            // ---- countdown ----
            var cd = FacingCanvas("Countdown", root, new Vector3(0f, 1.62f, 2.45f), new Vector2(900f, 520f), false);
            var cdt = Txt(cd, "Text", Vector2.zero, new Vector2(900f, 520f), "3", 400f, white, FontStyles.Bold | FontStyles.Italic, TextAlignmentOptions.Center);
            cdt.outlineWidth = 0.2f;
            cdt.outlineColor = new Color32(2, 25, 81, 255);
            r.countdown = cdt;
            r.countdownRoot = cd.gameObject;
            cdt.gameObject.SetActive(true);
            cd.gameObject.SetActive(true);
            r.countdown.gameObject.SetActive(false);
            Note("panels built");
        }
    }
}