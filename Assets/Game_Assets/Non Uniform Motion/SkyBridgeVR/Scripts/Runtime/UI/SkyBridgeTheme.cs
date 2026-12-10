using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>The lesson's palette: dark blue panels, gold highlights, and state colours that always come with text.</summary>
    public static class SkyBridgeTheme
    {
        public static readonly Color Panel = new Color(0.05f, 0.11f, 0.24f, 1f);
        public static readonly Color PanelEdge = new Color(0.95f, 0.76f, 0.25f, 1f);
        public static readonly Color Gold = new Color(1f, 0.8f, 0.3f, 1f);
        public static readonly Color Text = new Color(0.94f, 0.96f, 1f, 1f);
        public static readonly Color Muted = new Color(0.68f, 0.76f, 0.9f, 1f);
        public static readonly Color Button = new Color(0.14f, 0.3f, 0.56f, 1f);
        public static readonly Color ButtonPrimary = new Color(0.88f, 0.62f, 0.12f, 1f);
        public static readonly Color ButtonSelected = new Color(0.2f, 0.62f, 0.86f, 1f);
        public static readonly Color ButtonDisabled = new Color(0.22f, 0.26f, 0.34f, 0.9f);
        public static readonly Color Good = new Color(0.36f, 0.9f, 0.5f, 1f);
        public static readonly Color Bad = new Color(1f, 0.36f, 0.32f, 1f);
        public static readonly Color HeartLocked = new Color(0.45f, 0.5f, 0.6f, 1f);
        public static readonly Color HeartEarned = new Color(1f, 0.32f, 0.42f, 1f);
        public static readonly Color HeartSpent = new Color(0.32f, 0.2f, 0.24f, 1f);
        public static readonly Color HeartUnavailable = new Color(0.2f, 0.22f, 0.26f, 1f);

        public static string Hex(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);
    }
}
