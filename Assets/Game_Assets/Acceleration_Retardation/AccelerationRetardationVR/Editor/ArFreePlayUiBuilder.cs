using TMPro;
using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation.EditorTools
{
    /// <summary>
    /// Builds the FreePlayUI prefab: the mission card (with the LAUNCH button), the rescue / alert panel with the very large ten-second
    /// countdown and the three answer buttons, and the result message panel. Same navy faces, thick frames and large text as the rest of
    /// the world UI.
    /// </summary>
    public static class ArFreePlayUiBuilder
    {
        public const string PrefabName = "ArFreePlayUI.prefab";
        static TextAlignmentOptions C { get { return TextAlignmentOptions.Center; } }

        public static GameObject Build()
        {
            var root = new GameObject("FreePlayUI");
            try
            {
                var refs = root.AddComponent<ArFreePlayUiRefs>();
                refs.card = BuildCard(root.transform);
                refs.rescue = BuildRescue(root.transform);
                refs.message = BuildMessage(root.transform);
                return ArEditorKit.SavePrefab(root, ArEditorPaths.PrefabsUI + "/" + PrefabName);
            }
            finally { Object.DestroyImmediate(root); }
        }

        /// <summary>
        /// Scales a popup to 65 percent and keeps its bottom edge 1.82 m above the floor. The console's top lip (about 1.6 m high, 1.47 m
        /// ahead) hides everything below the sight line over it: for eyes at 1.45 m (a seated or shorter learner in a headset) that line
        /// meets the panels at 1.8 m, so a lower panel loses its bottom row (the third answer, the LAUNCH button) behind the console.
        /// </summary>
        static void Fit(ArWorldUiPrefabBuilder.Popup p, float heightMetres)
        {
            const float scale = 0.65f;
            p.root.localScale = Vector3.one * scale;
            p.root.localPosition = new Vector3(0f, 1.82f + heightMetres * scale * 0.5f, 3.3f);
        }

        static ArMissionCardPresenter BuildCard(Transform root)
        {
            var p = ArWorldUiPrefabBuilder.MakePopup(root, "MissionCardPanel", 4.6f, 2.7f, "uiFrameOrange");
            var pres = p.root.gameObject.AddComponent<ArMissionCardPresenter>();
            pres.panelRoot = p.root.gameObject;
            Fit(p, 2.7f);
            pres.title = ArEditorKit.Text(p.canvas.transform, "Title", "", 54f, ArEditorKit.Yellow, new Vector2(0f, 355f), new Vector2(p.w - 80f, 80f), C, FontStyles.Bold);
            ArWorldUiPrefabBuilder.FitText(pres.title, 34f, 54f);
            pres.body = ArWorldUiPrefabBuilder.Body(p, "Body", "", 34f, ArEditorKit.White, new Vector2(0f, 70f), new Vector2(p.w - 120f, 330f));
            pres.pickText = ArEditorKit.Text(p.canvas.transform, "Pick", "", 40f, ArEditorKit.Cyan, new Vector2(0f, -110f), new Vector2(p.w - 100f, 60f), C, FontStyles.Bold);
            pres.footer = ArEditorKit.Text(p.canvas.transform, "Footer", "", 28f, ArEditorKit.Cyan, new Vector2(0f, -175f), new Vector2(p.w - 100f, 40f), C);
            pres.primaryButton = ArWorldUiPrefabBuilder.Btn(p, "PrimaryButton", "LAUNCH", new Vector2(1.2f, 0.3f), ArMaterialLibraryBuilder.Hex(0x41D96A), new Vector2(0f, -0.9f));
            return pres;
        }

        static ArRescuePresenter BuildRescue(Transform root)
        {
            var p = ArWorldUiPrefabBuilder.MakePopup(root, "RescuePanel", 4.6f, 3.5f, "uiFrameRed");
            var pres = p.root.gameObject.AddComponent<ArRescuePresenter>();
            pres.panelRoot = p.root.gameObject;
            Fit(p, 3.5f);
            pres.title = ArEditorKit.Text(p.canvas.transform, "Title", "", 52f, ArEditorKit.Red, new Vector2(0f, 480f), new Vector2(p.w - 60f, 80f), C, FontStyles.Bold);
            ArWorldUiPrefabBuilder.FitText(pres.title, 32f, 52f);
            pres.countdown = ArEditorKit.Text(p.canvas.transform, "Countdown", "10", 240f, ArEditorKit.Yellow, new Vector2(0f, 300f), new Vector2(520f, 260f), C, FontStyles.Bold);
            pres.countdownCaption = ArEditorKit.Text(p.canvas.transform, "CountdownCaption", "SECONDS LEFT", 28f, ArEditorKit.White, new Vector2(0f, 160f), new Vector2(600f, 36f), C, FontStyles.Bold);
            pres.info = ArWorldUiPrefabBuilder.Body(p, "Info", "", 29f, ArEditorKit.White, new Vector2(0f, 85f), new Vector2(p.w - 120f, 110f), TextAlignmentOptions.Center);
            pres.question = ArWorldUiPrefabBuilder.Body(p, "Question", "", 40f, ArEditorKit.Cyan, new Vector2(0f, -35f), new Vector2(p.w - 120f, 100f), TextAlignmentOptions.Center, FontStyles.Bold);
            pres.feedback = ArWorldUiPrefabBuilder.Body(p, "Feedback", "", 26f, ArEditorKit.Cyan, new Vector2(0f, -492f), new Vector2(p.w - 120f, 44f), TextAlignmentOptions.Center);
            var answers = new ArPushButtonInteractable[3];
            for (int i = 0; i < 3; i++)
                answers[i] = ArWorldUiPrefabBuilder.Btn(p, "Answer" + (i + 1), "", new Vector2(3.6f, 0.28f), Color.white, new Vector2(0f, -0.62f - i * 0.37f));
            pres.answerButtons = answers;
            return pres;
        }

        static ArMessagePresenter BuildMessage(Transform root)
        {
            var p = ArWorldUiPrefabBuilder.MakePopup(root, "MessagePanel", 4.6f, 2.6f, "uiFrameBlue");
            var pres = p.root.gameObject.AddComponent<ArMessagePresenter>();
            pres.panelRoot = p.root.gameObject;
            Fit(p, 2.6f);
            pres.title = ArEditorKit.Text(p.canvas.transform, "Title", "", 60f, ArEditorKit.Green, new Vector2(0f, 300f), new Vector2(p.w - 60f, 90f), C, FontStyles.Bold);
            ArWorldUiPrefabBuilder.FitText(pres.title, 36f, 60f);
            pres.body = ArWorldUiPrefabBuilder.Body(p, "Body", "", 34f, ArEditorKit.White, new Vector2(0f, 40f), new Vector2(p.w - 120f, 380f));
            pres.footer = ArEditorKit.Text(p.canvas.transform, "Footer", "", 28f, ArEditorKit.Cyan, new Vector2(0f, -205f), new Vector2(p.w - 100f, 40f), C);
            pres.primaryButton = ArWorldUiPrefabBuilder.Btn(p, "PrimaryButton", "CONTINUE", new Vector2(1.7f, 0.3f), ArMaterialLibraryBuilder.Hex(0x41D96A), new Vector2(0f, -1.0f));
            return pres;
        }
    }
}