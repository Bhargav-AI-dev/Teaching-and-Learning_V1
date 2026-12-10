using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace TeachingAndLearning.NonUniformMotionVR.EditorTools
{
    /// <summary>
    /// Builds the world-space uGUI/TextMeshPro panels (1000 px = 1 m) with large controller-friendly buttons, wired to
    /// their view components. Each canvas has a TrackedDeviceGraphicRaycaster (controller rays) and a GraphicRaycaster
    /// (desktop mouse). Positions are relative to the WorldUI root, which follows the route body.
    /// </summary>
    public static class SkyBridgeUIFactory
    {
        const float Scale = 0.001f;
        static Camera eventCamera;
        static Sprite rounded, heart;
        static TMP_FontAsset font;

        public static void Init(Camera cam, Sprite roundedSprite, Sprite heartSprite)
        {
            eventCamera = cam;
            rounded = roundedSprite;
            heart = heartSprite;
            font = TMP_Settings.defaultFontAsset;
        }

        // ------------------------------------------------------------------ primitives

        public static RectTransform Canvas(string name, Transform parent, Vector3 localPos, Vector3 euler, Vector2 size, bool background = true)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(TrackedDeviceGraphicRaycaster));
            go.layer = LayerMask.NameToLayer("UI");
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.localPosition = localPos;
            rt.localRotation = Quaternion.Euler(euler);
            rt.localScale = Vector3.one * Scale;
            rt.sizeDelta = size;
            var c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            c.worldCamera = eventCamera;
            go.GetComponent<CanvasScaler>().dynamicPixelsPerUnit = 2f;
            if (background)
            {
                var edge = Image(rt, "Edge", -6, -6, size.x + 12, size.y + 12, SkyBridgeTheme.PanelEdge);
                edge.raycastTarget = false;
                var bg = Image(rt, "Background", 0, 0, size.x, size.y, SkyBridgeTheme.Panel);
                bg.raycastTarget = true;   // blocks rays from passing through the panel
            }
            return rt;
        }

        public static Image Image(RectTransform parent, string name, float x, float y, float w, float h, Color color, Sprite sprite = null)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.layer = parent.gameObject.layer;
            var rt = Place(go, parent, x, y, w, h);
            var img = go.GetComponent<Image>();
            img.sprite = sprite != null ? sprite : rounded;
            img.type = sprite != null && sprite == heart ? UnityEngine.UI.Image.Type.Simple : UnityEngine.UI.Image.Type.Sliced;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        public static TextMeshProUGUI Text(RectTransform parent, string name, float x, float y, float w, float h, float size, string text,
                                           TextAlignmentOptions align = TextAlignmentOptions.TopLeft, FontStyles style = FontStyles.Normal, Color? color = null)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.layer = parent.gameObject.layer;
            Place(go, parent, x, y, w, h);
            var t = go.GetComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            t.fontSize = size;
            t.text = text;
            t.alignment = align;
            t.fontStyle = style;
            t.color = color ?? SkyBridgeTheme.Text;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.overflowMode = TextOverflowModes.Overflow;
            t.raycastTarget = false;
            t.richText = true;
            return t;
        }

        public static SkyBridgeButtonLabel Button(RectTransform parent, string name, float x, float y, float w, float h, string label, Color color, float fontSize = 34)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(SkyBridgeButtonLabel));
            go.layer = parent.gameObject.layer;
            var rt = Place(go, parent, x, y, w, h);
            var img = go.GetComponent<Image>();
            img.sprite = rounded;
            img.type = UnityEngine.UI.Image.Type.Sliced;
            img.color = color;
            img.raycastTarget = true;
            var b = go.GetComponent<Button>();
            b.targetGraphic = img;
            var colors = b.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.25f, 1.25f, 1.1f, 1f);
            colors.selectedColor = Color.white;
            colors.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
            colors.disabledColor = new Color(0.75f, 0.75f, 0.75f, 0.7f);
            colors.colorMultiplier = 1.4f;
            colors.fadeDuration = 0.06f;
            b.colors = colors;
            var nav = b.navigation; nav.mode = Navigation.Mode.None; b.navigation = nav;
            var t = Text(rt, "Label", 8, 4, w - 16, h - 8, fontSize, label, TextAlignmentOptions.Center, FontStyles.Bold);
            var bl = go.GetComponent<SkyBridgeButtonLabel>();
            bl.button = b;
            bl.label = t;
            bl.background = img;
            bl.baseColor = color;
            return bl;
        }

        static RectTransform Place(GameObject go, RectTransform parent, float x, float y, float w, float h)
        {
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            rt.localScale = Vector3.one;
            return rt;
        }

        public static SkyBridgeLifeView Lives(RectTransform parent, float x, float y)
        {
            var go = new GameObject("Lives", typeof(RectTransform), typeof(SkyBridgeLifeView));
            go.layer = parent.gameObject.layer;
            var rt = Place(go, parent, x, y, 620, 130);
            var v = go.GetComponent<SkyBridgeLifeView>();
            v.summary = Text(rt, "Summary", 0, 26, 340, 60, 32, "Recovery lives: 0/2", TextAlignmentOptions.Left, FontStyles.Bold);
            for (int i = 0; i < 2; i++)
            {
                v.hearts[i] = Image(rt, "Heart" + (i + 1), 360 + i * 130, 0, 80, 72, SkyBridgeTheme.HeartLocked, heart);
                v.labels[i] = Text(rt, "HeartLabel" + (i + 1), 330 + i * 130, 76, 140, 44, 26, "Locked", TextAlignmentOptions.Center);
            }
            return v;
        }

        // ------------------------------------------------------------------ views

        public static SkyBridgeHUD HUD(Transform parent)
        {
            // in the left periphery: above the rails, outside the central panels and the lane ahead
            var rt = Canvas("HUD", parent, new Vector3(-1.15f, 1.15f, 1.15f), new Vector3(10f, -45f, 0f), new Vector2(1100, 400));
            rt.localScale = Vector3.one * 0.0008f;
            var v = rt.gameObject.AddComponent<SkyBridgeHUD>();
            v.header = Text(rt, "Header", 30, 18, 1040, 44, 32, "SKY BRIDGE  |  NON-UNIFORM MOTION", TextAlignmentOptions.TopLeft, FontStyles.Bold, SkyBridgeTheme.Gold);
            v.levelLine = Text(rt, "Level", 30, 66, 1040, 44, 30, "");
            v.motionLine = Text(rt, "Motion", 30, 112, 1040, 44, 30, "Motion time: 0.0 / 15 s");
            v.status = Text(rt, "Status", 30, 158, 1040, 44, 30, "", TextAlignmentOptions.TopLeft, FontStyles.Bold, SkyBridgeTheme.Muted);
            v.toast = Text(rt, "Toast", 30, 204, 1040, 44, 30, "", TextAlignmentOptions.TopLeft, FontStyles.Bold, SkyBridgeTheme.Gold);
            v.lives = Lives(rt, 30, 258);
            for (int i = 0; i < v.progressMarkers.Length; i++) v.progressMarkers[i] = Image(rt, "Fix" + (i + 1), 660 + i * 44, 268, 34, 34, SkyBridgeTheme.HeartLocked);
            Text(rt, "FixesLabel", 660, 308, 280, 34, 24, "repairs", TextAlignmentOptions.TopLeft, FontStyles.Normal, SkyBridgeTheme.Muted);
            v.pauseButton = Button(rt, "Pause", 940, 280, 140, 96, "Pause", SkyBridgeTheme.Button, 30);
            return v;
        }

        public static SkyBridgeMessageView Message(Transform parent)
        {
            var rt = Canvas("Message", parent, new Vector3(0f, 1.5f, 1.8f), Vector3.zero, new Vector2(1300, 880));
            var v = rt.gameObject.AddComponent<SkyBridgeMessageView>();
            v.title = Text(rt, "Title", 40, 30, 1220, 70, 50, "", TextAlignmentOptions.Top, FontStyles.Bold, SkyBridgeTheme.Gold);
            v.body = Text(rt, "Body", 50, 116, 1200, 600, 40, "");
            v.primary = Button(rt, "Primary", 440, 740, 420, 110, "Continue", SkyBridgeTheme.ButtonPrimary, 42);
            v.secondary = Button(rt, "Secondary", 40, 740, 320, 110, "", SkyBridgeTheme.Button, 34);
            v.secondary.SetVisible(false);
            rt.gameObject.SetActive(false);
            return v;
        }

        public static SkyBridgeBriefingView Briefing(Transform parent)
        {
            var rt = Canvas("Briefing", parent, new Vector3(0f, 1.45f, 1.85f), Vector3.zero, new Vector2(1420, 1040));
            var v = rt.gameObject.AddComponent<SkyBridgeBriefingView>();
            v.title = Text(rt, "Title", 40, 28, 1340, 70, 50, "", TextAlignmentOptions.Top, FontStyles.Bold, SkyBridgeTheme.Gold);
            v.body = Text(rt, "Body", 50, 112, 1320, 560, 38, "");
            v.lives = Lives(rt, 50, 700);
            v.comfort = Button(rt, "Comfort", 760, 700, 610, 100, "Crossing: Glide", SkyBridgeTheme.Button, 32);
            v.help = Button(rt, "Help", 50, 880, 330, 116, "Worked example", SkyBridgeTheme.Button, 32);
            v.earnLife = Button(rt, "EarnLife", 400, 880, 470, 116, "Earn a life (question)", SkyBridgeTheme.Button, 32);
            v.start = Button(rt, "Start", 890, 880, 480, 116, "START", SkyBridgeTheme.ButtonPrimary, 48);
            rt.gameObject.SetActive(false);
            return v;
        }

        public static SkyBridgeFormulaPopup Formula(Transform parent)
        {
            // to the right of the lane so the gap stays visible straight ahead
            var rt = Canvas("FormulaPopup", parent, new Vector3(0.7f, 1.32f, 1.4f), new Vector3(6f, 27f, 0f), new Vector2(820, 1000));
            var v = rt.gameObject.AddComponent<SkyBridgeFormulaPopup>();
            v.title = Text(rt, "Title", 30, 24, 760, 60, 42, "BUILD MISSING LINK", TextAlignmentOptions.TopLeft, FontStyles.Bold, SkyBridgeTheme.Gold);
            v.givens = Text(rt, "Givens", 30, 92, 760, 120, 42, "");
            v.formula = Text(rt, "Formula", 30, 222, 600, 90, 32, "", TextAlignmentOptions.TopLeft, FontStyles.Bold);
            v.helpButton = Button(rt, "Help", 640, 214, 150, 66, "Help", SkyBridgeTheme.Button, 30);
            var padGo = new GameObject("Choices", typeof(RectTransform), typeof(SkyBridgeChoicePad));
            padGo.layer = rt.gameObject.layer;
            var pr = Place(padGo, rt, 0, 0, 820, 1000);
            var pad = padGo.GetComponent<SkyBridgeChoicePad>();
            for (int i = 0; i < SkyBridgeChoiceGenerator.Count; i++)
                pad.options[i] = Button(pr, "Choice" + (i + 1), 60, 320 + i * 136, 700, 116, "", SkyBridgeTheme.Button, 52);
            pad.build = Button(pr, "BuildLink", 60, 740, 700, 116, "Choose a length", SkyBridgeTheme.ButtonPrimary, 42);
            v.helpText = Text(rt, "HelpText", 30, 870, 760, 120, 26, "", TextAlignmentOptions.TopLeft, FontStyles.Normal, SkyBridgeTheme.Muted);
            v.helpText.gameObject.SetActive(false);
            v.controlsHint = Text(rt, "ControlsHint", 30, 876, 760, 110, 28,
                "Pick: point + <b>trigger</b>, or flick the <b>thumbstick</b>\nBuild: <b>BUILD LINK</b> or <b>A / X</b>      Help: <b>B / Y</b>",
                TextAlignmentOptions.TopLeft, FontStyles.Normal, SkyBridgeTheme.Muted);
            v.choices = pad;
            rt.gameObject.SetActive(false);
            return v;
        }

        public static SkyBridgeLevelCompleteView LevelComplete(Transform parent)
        {
            var rt = Canvas("LevelComplete", parent, new Vector3(0f, 1.45f, 1.95f), Vector3.zero, new Vector2(1520, 1160));
            var v = rt.gameObject.AddComponent<SkyBridgeLevelCompleteView>();
            v.title = Text(rt, "Title", 40, 26, 1440, 70, 56, "LEVEL COMPLETE", TextAlignmentOptions.Top, FontStyles.Bold, SkyBridgeTheme.Good);
            v.stats = Text(rt, "Stats", 50, 108, 1420, 110, 34, "");
            var ev = new GameObject("Evidence", typeof(RectTransform), typeof(SkyBridgeEvidenceView));
            ev.layer = rt.gameObject.layer;
            var er = Place(ev, rt, 50, 228, 1420, 560);
            var e = ev.GetComponent<SkyBridgeEvidenceView>();
            Text(er, "EvidenceTitle", 0, 0, 1420, 44, 32, "Recorded intervals (bar length = distance, same scale)", TextAlignmentOptions.TopLeft, FontStyles.Bold, SkyBridgeTheme.Gold);
            e.maxBarWidth = 620f;
            for (int i = 0; i < 6; i++)
            {
                e.bars[i] = (RectTransform)Image(er, "Bar" + (i + 1), 0, 54 + i * 54, 620, 42, Color.cyan).transform;
                e.barLabels[i] = Text(er, "BarLabel" + (i + 1), 640, 54 + i * 54, 780, 46, 30, "");
            }
            e.compareTitle = Text(er, "CompareTitle", 0, 392, 1420, 44, 30, "", TextAlignmentOptions.TopLeft, FontStyles.Bold, SkyBridgeTheme.Gold);
            e.compareA = (RectTransform)Image(er, "CompareA", 0, 444, 300, 38, SkyBridgeTheme.HeartLocked).transform;
            e.compareLabelA = Text(er, "CompareLabelA", 320, 442, 1000, 44, 30, "");
            e.compareB = (RectTransform)Image(er, "CompareB", 0, 496, 300, 38, SkyBridgeTheme.Gold).transform;
            e.compareLabelB = Text(er, "CompareLabelB", 320, 494, 1000, 44, 30, "");
            v.evidence = e;
            v.explanation = Text(rt, "Explanation", 50, 800, 1420, 200, 34, "");
            v.replay = Button(rt, "Replay", 50, 1020, 560, 110, "Replay evidence", SkyBridgeTheme.Button, 36);
            v.next = Button(rt, "Next", 960, 1020, 510, 110, "Next level", SkyBridgeTheme.ButtonPrimary, 44);
            rt.gameObject.SetActive(false);
            return v;
        }

        public static SkyBridgeFailureView Failure(Transform parent)
        {
            var rt = Canvas("Failure", parent, new Vector3(0f, 1.5f, 1.8f), Vector3.zero, new Vector2(1300, 880));
            var v = rt.gameObject.AddComponent<SkyBridgeFailureView>();
            v.title = Text(rt, "Title", 40, 30, 1220, 70, 46, "", TextAlignmentOptions.Top, FontStyles.Bold, SkyBridgeTheme.Bad);
            v.reason = Text(rt, "Reason", 50, 124, 1200, 150, 40, "");
            v.guidance = Text(rt, "Guidance", 50, 290, 1200, 120, 34, "", TextAlignmentOptions.TopLeft, FontStyles.Normal, SkyBridgeTheme.Muted);
            v.lives = Lives(rt, 50, 440);
            v.useLife = Button(rt, "UseLife", 50, 730, 560, 116, "Use life & retry", SkyBridgeTheme.ButtonPrimary, 40);
            v.earnLife = Button(rt, "EarnLife", 50, 730, 560, 116, "Earn a life (question)", SkyBridgeTheme.ButtonPrimary, 38);
            v.restart = Button(rt, "Restart", 690, 730, 560, 116, "Restart level", SkyBridgeTheme.Button, 38);
            rt.gameObject.SetActive(false);
            return v;
        }

        public static SkyBridgeQuestionView Question(Transform parent)
        {
            var rt = Canvas("LifeQuestion", parent, new Vector3(0f, 1.48f, 1.8f), Vector3.zero, new Vector2(1300, 1000));
            var v = rt.gameObject.AddComponent<SkyBridgeQuestionView>();
            v.title = Text(rt, "Title", 40, 26, 1220, 60, 44, "LIFE CHECKPOINT", TextAlignmentOptions.Top, FontStyles.Bold, SkyBridgeTheme.Gold);
            v.prompt = Text(rt, "Prompt", 50, 104, 1200, 170, 40, "");
            for (int i = 0; i < 3; i++) v.options[i] = Button(rt, "Option" + (i + 1), 50, 284 + i * 128, 1200, 112, "", SkyBridgeTheme.Button, 34);
            v.feedback = Text(rt, "Feedback", 50, 676, 1200, 160, 32, "");
            v.submit = Button(rt, "Submit", 840, 862, 410, 108, "Submit", SkyBridgeTheme.ButtonPrimary, 40);
            v.continueButton = Button(rt, "Continue", 840, 862, 410, 108, "Continue", SkyBridgeTheme.ButtonPrimary, 40);
            rt.gameObject.SetActive(false);
            return v;
        }

        public static SkyBridgeQuizView Quiz(Transform parent)
        {
            var rt = Canvas("FinalQuiz", parent, new Vector3(0f, 1.46f, 1.9f), Vector3.zero, new Vector2(1420, 1100));
            var v = rt.gameObject.AddComponent<SkyBridgeQuizView>();
            v.title = Text(rt, "Title", 40, 26, 1340, 60, 46, "FINAL CHECK", TextAlignmentOptions.Top, FontStyles.Bold, SkyBridgeTheme.Gold);
            v.progress = Text(rt, "Progress", 50, 100, 1320, 46, 32, "", TextAlignmentOptions.TopLeft, FontStyles.Normal, SkyBridgeTheme.Muted);
            v.prompt = Text(rt, "Prompt", 50, 156, 1320, 190, 40, "");
            for (int i = 0; i < 3; i++) v.options[i] = Button(rt, "Option" + (i + 1), 50, 360 + i * 130, 1320, 112, "", SkyBridgeTheme.Button, 34);
            v.back = Button(rt, "Back", 50, 960, 260, 108, "Back", SkyBridgeTheme.Button, 38);
            v.next = Button(rt, "Next", 330, 960, 260, 108, "Next", SkyBridgeTheme.Button, 38);
            v.submit = Button(rt, "Submit", 820, 960, 550, 108, "Submit answers", SkyBridgeTheme.ButtonPrimary, 38);
            v.result = Text(rt, "Result", 50, 110, 1320, 820, 34, "");
            v.continueButton = Button(rt, "Continue", 940, 960, 430, 108, "Continue", SkyBridgeTheme.ButtonPrimary, 40);
            rt.gameObject.SetActive(false);
            return v;
        }

        public static SkyBridgePauseView Pause(Transform parent)
        {
            var rt = Canvas("Pause", parent, new Vector3(0f, 1.45f, 1.6f), Vector3.zero, new Vector2(980, 960));
            var v = rt.gameObject.AddComponent<SkyBridgePauseView>();
            v.title = Text(rt, "Title", 40, 26, 900, 60, 50, "PAUSED", TextAlignmentOptions.Top, FontStyles.Bold, SkyBridgeTheme.Gold);
            v.note = Text(rt, "Note", 50, 100, 880, 100, 32, "", TextAlignmentOptions.Top, FontStyles.Normal, SkyBridgeTheme.Muted);
            v.resume = Button(rt, "Resume", 140, 210, 700, 110, "Resume", SkyBridgeTheme.ButtonPrimary, 44);
            v.comfort = Button(rt, "Comfort", 140, 340, 700, 110, "Crossing", SkyBridgeTheme.Button, 32);
            v.haptics = Button(rt, "Haptics", 140, 470, 700, 110, "Haptics", SkyBridgeTheme.Button, 34);
            v.fall = Button(rt, "Fall", 140, 600, 700, 110, "Fall effect", SkyBridgeTheme.Button, 32);
            v.restart = Button(rt, "Restart", 140, 770, 700, 110, "Restart level", SkyBridgeTheme.Button, 34);
            rt.gameObject.SetActive(false);
            return v;
        }
    }
}
