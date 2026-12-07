using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DistanceDisplacement.NumberSmash
{
    /// <summary>
    /// Short permanent HOW TO PLAY sign (4 lines) standing just outside the track beside START, facing it. It does not
    /// repeat the current task: that lives only on the kiosk. Builds its own world-space canvas at runtime.
    /// </summary>
    public sealed class NSInfoBoard : MonoBehaviour
    {
        /// <summary>Outside the rails to the right of START (clear of the kiosk on the left and of the windows ahead), facing START.</summary>
        public static readonly Vector3 DefaultPosition = new Vector3(4.5f, 1.8f, -4.5f);
        static readonly Vector3 StartEye = new Vector3(0f, 1.6f, 0f);

        public Camera eventCamera;
        public float pixelSize = 0.0024f;

        TMP_Text controls;
        bool built;
        bool desktop;

        const string VrLines =
            "Move with the <b>left stick</b>.\n" +
            "<b>PUNCH</b> the glass window the kiosk asks for.\n" +
            "Window numbers = metres from START.\n" +
            "Answer on the kiosk with the <b>trigger</b>.";

        const string DesktopLines =
            "<color=#FFD45A>DESKTOP TEST MODE</color>\n" +
            "<b>W/S</b> move, <b>A/D</b> or right-drag look.\n" +
            "<b>Space</b> punches the window you stand at.\n" +
            "<b>Click</b> kiosk buttons, <b>Esc</b> pause.";

        /// <summary>Places the board at its default spot, facing the start position.</summary>
        public void PlaceDefault()
        {
            var flat = DefaultPosition - StartEye; flat.y = 0f;
            transform.SetPositionAndRotation(DefaultPosition, Quaternion.LookRotation(flat.normalized, Vector3.up));
        }

        void Awake() { Build(); }

        public void Build()
        {
            if (built) return;
            built = true;
            var canvasGo = new GameObject("How to play board (canvas)", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasGo.layer = 5;
            var rt = (RectTransform)canvasGo.transform;
            rt.SetParent(transform, false);
            rt.sizeDelta = new Vector2(900f, 420f);
            rt.localScale = Vector3.one * pixelSize;
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = eventCamera;
            canvasGo.GetComponent<CanvasScaler>().dynamicPixelsPerUnit = 3f;

            Box(rt, "Background", Vector2.zero, new Vector2(900f, 420f), new Color(0.067f, 0.118f, 0.212f, 0.96f));
            Box(rt, "Accent", new Vector2(0f, 203f), new Vector2(900f, 14f), NSPalette.Cyan);
            Text(rt, "Heading", "HOW TO PLAY", new Vector2(0f, 150f), new Vector2(840f, 70f), 56f, Color.white, true);
            controls = Text(rt, "Lines", VrLines, new Vector2(0f, -40f), new Vector2(840f, 280f), 44f, NSPalette.TextSoft, false);
            Refresh();
        }

        static Image Box(Transform parent, string name, Vector2 pos, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.layer = 5;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        static TMP_Text Text(Transform parent, string name, string value, Vector2 pos, Vector2 size, float fontSize, Color color, bool bold)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var t = go.AddComponent<TextMeshProUGUI>();
            if (TMP_Settings.defaultFontAsset != null) t.font = TMP_Settings.defaultFontAsset;
            t.text = value;
            t.fontSize = fontSize;
            t.enableAutoSizing = true;
            t.fontSizeMin = fontSize * 0.5f;
            t.fontSizeMax = fontSize;
            t.color = color;
            t.alignment = TextAlignmentOptions.Center;
            t.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.richText = true;
            t.raycastTarget = false;
            return t;
        }

        /// <summary>Kept for callers; the current task is shown only on the kiosk.</summary>
        public void SetTask(string title, string body) { }

        /// <summary>Kept for callers; targets are shown on the kiosk and the HUD.</summary>
        public void SetChecklist(string text) { }

        public void SetDesktopMode(bool value)
        {
            desktop = value;
            Refresh();
        }

        void Refresh()
        {
            if (controls != null) controls.text = desktop ? DesktopLines : VrLines;
        }
    }
}
