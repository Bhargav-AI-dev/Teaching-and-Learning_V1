using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;

namespace DistanceDisplacement.NumberSmash
{
    public enum NSStrikeHand { Both, Left, Right }

    /// <summary>
    /// In-session comfort and accessibility settings (never persisted): vignette, snap-turn angle, guided speed, striking hand,
    /// haptics, sound and window height (standing or seated reach).
    /// </summary>
    public sealed class NSComfortOptions : MonoBehaviour
    {
        public static readonly float[] SpeedSteps = { 1.5f, 2.0f, 2.5f, 3.0f };
        public const float DefaultSpeed = 2.0f;
        public const float StandingGlassHeight = 1.2f;
        public const float SeatedGlassHeight = 0.95f;

        [Header("Settings")]
        public bool vignette = true;
        public float snapAngle = 45f;
        public float moveSpeed = DefaultSpeed;
        public NSStrikeHand strikeHand = NSStrikeHand.Both;
        public bool haptics = true;
        public bool sound = true;
        public bool seated;
        [Tooltip("Easy punch: 0.6 m/s instead of 1.2 m/s breaks the glass (accessibility).")]
        public bool easyPunch;

        [Header("Targets")]
        public SnapTurnProvider snapTurn;
        public NSComfortVignette vignetteView;
        public NSGuidedLocomotion locomotion;
        public NSHapticFeedback hapticFeedback;
        public NSAudioBank audioBank;
        public NSControllerStrikeSensor leftSensor;
        public NSControllerStrikeSensor rightSensor;

        public event Action Changed;

        public float GlassHeight { get { return seated ? SeatedGlassHeight : StandingGlassHeight; } }

        void Start() { Apply(); }

        public void ToggleVignette() { vignette = !vignette; Apply(); }
        public void ToggleSnapAngle() { snapAngle = Mathf.Approximately(snapAngle, 45f) ? 30f : 45f; Apply(); }
        public void ToggleHaptics() { haptics = !haptics; Apply(); }
        public void ToggleSound() { sound = !sound; Apply(); }
        public void ToggleSeated() { seated = !seated; Apply(); }
        public void ToggleEasyPunch() { easyPunch = !easyPunch; Apply(); }

        public void CycleSpeed()
        {
            int i = Array.FindIndex(SpeedSteps, s => Mathf.Approximately(s, moveSpeed));
            moveSpeed = SpeedSteps[(i + 1) % SpeedSteps.Length];
            Apply();
        }

        public void CycleStrikeHand()
        {
            strikeHand = (NSStrikeHand)(((int)strikeHand + 1) % 3);
            Apply();
        }

        public void Apply()
        {
            if (snapTurn != null) snapTurn.turnAmount = snapAngle;
            if (vignetteView != null) vignetteView.vignetteEnabled = vignette;
            if (locomotion != null) locomotion.speed = Mathf.Clamp(moveSpeed, 0.6f, 3f);
            if (hapticFeedback != null) hapticFeedback.hapticsEnabled = haptics;
            if (audioBank != null) audioBank.Muted = !sound;
            if (leftSensor != null) leftSensor.StrikeEnabled = strikeHand != NSStrikeHand.Right;
            if (rightSensor != null) rightSensor.StrikeEnabled = strikeHand != NSStrikeHand.Left;
            if (Changed != null) Changed();
        }

        public string Describe(string key)
        {
            switch (key)
            {
                case "vignette": return "Vignette: " + (vignette ? "On" : "Off");
                case "snap": return "Snap turn: " + Mathf.RoundToInt(snapAngle) + " deg";
                case "speed": return "Speed: " + moveSpeed.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " m/s";
                case "hand": return "Smash hand: " + strikeHand;
                case "haptics": return "Haptics: " + (haptics ? "On" : "Off");
                case "sound": return "Sound: " + (sound ? "On" : "Off");
                case "height": return "Windows: " + (seated ? "Seated" : "Standing");
                case "punch": return "Punch: " + (easyPunch ? "Easy (0.6 m/s)" : "Normal (1.2 m/s)");
                default: return key;
            }
        }
    }
}
