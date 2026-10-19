using TMPro;
using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion.EditorTools
{
    /// <summary>Title board, introduction, LEVEL COMPLETE popup, final assessment panel, pause/comfort menu and credits.</summary>
    public static class EomWorldUiBuilder
    {
        static readonly Color W = EomEditorKit.White;
        static readonly Color Y = EomEditorKit.Yellow;

        public sealed class Ui
        {
            public EomTitlePresenter Title;
            public EomInstructionPresenter Instructions;
            public EomLevelResultPresenter Result;
            public EomAssessmentPresenter Assessment;
            public EomPausePresenter Pause;
            public EomCreditsPresenter Credits;
        }

        public static readonly string[] Options = { "snap", "aim", "toggleGrab", "leftHanded", "seated", "haptics", "volume", "captions", "effects", "boardUp", "boardDown" };

        public static Ui Build(Transform worldUi, EomGameConfig config)
        {
            var u = new Ui();
            // title board (overview banner above the Level 1 board)
            var titleRoot = EomEditorKit.Node("TitleBoard", worldUi, Vector3.zero).transform;
            var tb = EomEditorKit.Panel("Banner", titleRoot, new Vector2(3.5f, 0.62f), new Vector3(0f, 2.78f, 1.45f), Quaternion.identity, "frameBrown", 0.08f);
            EomEditorKit.Badge("Number", tb, "9.", new Vector2(0.4f, 0.36f), EomEditorKit.LevelBlue, new Vector3(-1.42f, 0.07f, -0.04f), 0.2f);
            u.Title = tb.gameObject.AddComponent<EomTitlePresenter>();
            u.Title.title = EomEditorKit.Text("Title", tb, "EQUATIONS <color=#FFCC1F>OF MOTION</color>", 0.16f, W, new Vector3(0.25f, 0.08f, -0.035f), new Vector2(2.75f, 0.3f), TextAlignmentOptions.Center, true, false);
            u.Title.subtitle = EomEditorKit.Text("Subtitle", tb, "Complete the challenges in three levels to open the exit.", 0.05f, W, new Vector3(0.0f, -0.2f, -0.035f), new Vector2(3.3f, 0.12f), TextAlignmentOptions.Center, false, false);

            // introduction / topic complete
            var introRoot = EomEditorKit.Node("Introduction", worldUi, Vector3.zero).transform;
            var ip = EomEditorKit.Panel("Panel", introRoot, new Vector2(1.7f, 1.15f), Vector3.zero, Quaternion.identity, "frameBrown", 0.06f);
            u.Instructions = introRoot.gameObject.AddComponent<EomInstructionPresenter>();
            u.Instructions.root = ip.gameObject;
            u.Instructions.heading = EomEditorKit.Text("Heading", ip, "9. EQUATIONS OF MOTION", 0.075f, Y, new Vector3(0f, 0.46f, -0.035f), new Vector2(1.6f, 0.13f), TextAlignmentOptions.Center, true, false);
            u.Instructions.body = EomEditorKit.Text("Body", ip, string.Empty, 0.03f, W, new Vector3(0f, 0.02f, -0.035f), new Vector2(1.55f, 0.68f), TextAlignmentOptions.Center, false, true);
            u.Instructions.body.enableAutoSizing = true; u.Instructions.body.fontSizeMin = u.Instructions.body.fontSize * 0.6f; u.Instructions.body.fontSizeMax = u.Instructions.body.fontSize;
            u.Instructions.primaryButton = EomEditorKit.Button("PrimaryButton", ip, "START", new Vector2(0.5f, 0.12f), EomEditorKit.ButtonGreen, new Vector3(0.32f, -0.45f, -0.045f));
            u.Instructions.secondaryButton = EomEditorKit.Button("SecondaryButton", ip, "RESTART TOPIC", new Vector2(0.5f, 0.1f), EomEditorKit.LevelOrange, new Vector3(-0.32f, -0.45f, -0.045f));

            // level result popup
            var resRoot = EomEditorKit.Node("LevelResult", worldUi, Vector3.zero).transform;
            var rp = EomEditorKit.Panel("Panel", resRoot, new Vector2(1.55f, 0.98f), Vector3.zero, Quaternion.identity, "frameBrown", 0.06f);
            u.Result = resRoot.gameObject.AddComponent<EomLevelResultPresenter>();
            u.Result.root = rp.gameObject;
            u.Result.title = EomEditorKit.Text("Title", rp, "LEVEL COMPLETE", 0.08f, Y, new Vector3(0f, 0.38f, -0.035f), new Vector2(1.45f, 0.13f), TextAlignmentOptions.Center, true, false);
            u.Result.concept = EomEditorKit.Text("Concept", rp, string.Empty, 0.03f, EomEditorKit.Cyan, new Vector3(0f, 0.22f, -0.035f), new Vector2(1.45f, 0.14f), TextAlignmentOptions.Center, true, true);
            u.Result.evidence = EomEditorKit.Text("Evidence", rp, string.Empty, 0.03f, W, new Vector3(0f, -0.06f, -0.035f), new Vector2(1.4f, 0.36f), TextAlignmentOptions.Center, false, true);
            u.Result.evidence.enableAutoSizing = true; u.Result.evidence.fontSizeMin = u.Result.evidence.fontSize * 0.6f; u.Result.evidence.fontSizeMax = u.Result.evidence.fontSize;
            u.Result.continueButton = EomEditorKit.Button("ContinueButton", rp, "CONTINUE", new Vector2(0.56f, 0.11f), EomEditorKit.ButtonGreen, new Vector3(0.33f, -0.38f, -0.045f));
            u.Result.replayButton = EomEditorKit.Button("ReplayButton", rp, "REPLAY NEW SETUP", new Vector2(0.56f, 0.1f), EomEditorKit.LevelBlue, new Vector3(-0.33f, -0.38f, -0.045f));
            rp.gameObject.SetActive(false);

            // final assessment
            var asRoot = EomEditorKit.Node("FinalAssessment", worldUi, Vector3.zero).transform;
            var ap = EomEditorKit.Panel("Panel", asRoot, new Vector2(2.0f, 1.36f), new Vector3(0f, 1.55f, 20.75f), Quaternion.identity, "frameBrown", 0.07f);
            u.Assessment = asRoot.gameObject.AddComponent<EomAssessmentPresenter>();
            u.Assessment.root = ap.gameObject;
            u.Assessment.header = EomEditorKit.Text("Header", ap, "FINAL CHECK", 0.05f, Y, new Vector3(0f, 0.59f, -0.035f), new Vector2(1.9f, 0.1f), TextAlignmentOptions.Center, true, false);
            u.Assessment.prompt = EomEditorKit.Text("Prompt", ap, string.Empty, 0.036f, W, new Vector3(0f, 0.33f, -0.035f), new Vector2(1.85f, 0.38f), TextAlignmentOptions.Center, false, true);
            u.Assessment.prompt.enableAutoSizing = true; u.Assessment.prompt.fontSizeMin = u.Assessment.prompt.fontSize * 0.55f; u.Assessment.prompt.fontSizeMax = u.Assessment.prompt.fontSize;
            u.Assessment.choiceButtons = new EomPressButton[4];
            for (int i = 0; i < 4; i++)
                u.Assessment.choiceButtons[i] = EomEditorKit.Button("Choice" + (i + 1), ap, string.Empty, new Vector2(1.5f, 0.13f), EomEditorKit.KeyBlue, new Vector3(0f, 0.06f - i * 0.16f, -0.045f), null, 0.045f);
            u.Assessment.feedback = EomEditorKit.Text("Feedback", ap, string.Empty, 0.024f, EomEditorKit.Cyan, new Vector3(0f, -0.6f, -0.035f), new Vector2(1.9f, 0.06f), TextAlignmentOptions.Center, false, false);
            u.Assessment.continueButton = EomEditorKit.Button("ContinueButton", ap, "CONTINUE", new Vector2(0.5f, 0.12f), EomEditorKit.ButtonGreen, new Vector3(0f, -0.52f, -0.045f));
            ap.gameObject.SetActive(false);

            // pause / comfort
            var pRoot = EomEditorKit.Node("PauseComfort", worldUi, Vector3.zero).transform;
            var pp = EomEditorKit.Panel("Panel", pRoot, new Vector2(1.3f, 1.08f), new Vector3(0f, 1.5f, 1.3f), Quaternion.identity, "frameSteel", 0.05f);
            u.Pause = pRoot.gameObject.AddComponent<EomPausePresenter>();
            u.Pause.root = pp.gameObject;
            EomEditorKit.Text("Heading", pp, "PAUSED", 0.06f, Y, new Vector3(0f, 0.47f, -0.035f), new Vector2(1.2f, 0.1f), TextAlignmentOptions.Center, true, false);
            System.Func<string, string, float, Color, EomPressButton> act = (n, l, y, c) =>
            {
                var b = EomEditorKit.Button(n, pp, l, new Vector2(0.5f, 0.1f), c, new Vector3(-0.32f, y, -0.045f), null, 0.035f);
                b.allowWhilePaused = true; return b;
            };
            u.Pause.resumeButton = act("Resume", "RESUME", 0.32f, EomEditorKit.ButtonGreen);
            u.Pause.recenterButton = act("Recenter", "RECENTER VIEW", 0.19f, EomEditorKit.LevelBlue);
            u.Pause.recoverButton = act("Recover", "RECOVER BLOCKS", 0.06f, EomEditorKit.LevelBlue);
            u.Pause.restartButton = act("Restart", "RESTART TOPIC", -0.07f, EomEditorKit.LevelOrange);
            u.Pause.creditsButton = act("Credits", "CREDITS", -0.2f, EomEditorKit.Hex(0x55606E));
            u.Pause.optionIds = Options;
            u.Pause.optionButtons = new EomPressButton[Options.Length];
            for (int i = 0; i < Options.Length; i++)
            {
                var b = EomEditorKit.Button("Option_" + Options[i], pp, Options[i].ToUpperInvariant(), new Vector2(0.56f, 0.07f), EomEditorKit.KeyBlue, new Vector3(0.32f, 0.37f - i * 0.083f, -0.045f), null, 0.026f);
                b.allowWhilePaused = true;
                u.Pause.optionButtons[i] = b;
            }
            u.Pause.credits = EomEditorKit.Text("CreditsText", pp, config != null ? config.creditsText : string.Empty, 0.018f, W, new Vector3(-0.32f, -0.4f, -0.05f), new Vector2(0.56f, 0.26f), TextAlignmentOptions.TopLeft, false, true);
            u.Pause.credits.gameObject.SetActive(false);
            pp.gameObject.SetActive(false);

            // credits plaque (always visible, beside Level 1)
            var cRoot = EomEditorKit.Node("Credits", worldUi, Vector3.zero).transform;
            var cp = EomEditorKit.Panel("Plaque", cRoot, new Vector2(0.72f, 0.42f), new Vector3(-2.35f, 1.15f, 0.6f), Quaternion.Euler(10f, -50f, 0f), "frameSteel", 0.03f);
            u.Credits = cRoot.gameObject.AddComponent<EomCreditsPresenter>();
            u.Credits.config = config;
            u.Credits.text = EomEditorKit.Text("Text", cp, config != null ? config.creditsText : string.Empty, 0.017f, W, new Vector3(0f, 0f, -0.035f), new Vector2(0.68f, 0.38f), TextAlignmentOptions.TopLeft, false, true);
            EomEditorKit.Node("Feedback", worldUi, Vector3.zero);
            return u;
        }
    }
}