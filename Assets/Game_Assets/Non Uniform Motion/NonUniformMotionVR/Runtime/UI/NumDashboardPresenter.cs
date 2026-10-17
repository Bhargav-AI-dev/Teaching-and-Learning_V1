using TMPro;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>Cockpit dashboard: CURRENT SPEED, speed (m/s), longitudinal acceleration (m/s^2), section name and a
    /// compass needle for the velocity direction. Reads the recorder's live motion sample every frame.</summary>
    [DefaultExecutionOrder(50)]
    public sealed class NumDashboardPresenter : MonoBehaviour
    {
        public NumMotionRecorder recorder;
        public NumTrackSectionSensor sensor;
        public TMP_Text speedText;
        public TMP_Text accelerationText;
        public TMP_Text sectionText;
        public Transform compassNeedle;
        public NumWorldButton graphToggle;
        public NumInputRouter router;

        void Awake() { if (graphToggle != null) graphToggle.Pressed += () => { if (router != null) router.Dispatch(NumInteractionCommand.ToggleGraph, "dashboard"); }; }

        public string ShownSpeed => speedText != null ? speedText.text : "";
        public float ShownSpeedValue { get; private set; }

        void Update() { Refresh(); }

        public void Refresh()
        {
            if (recorder == null) return;
            var s = recorder.Current;
            ShownSpeedValue = s.speed;
            if (speedText != null) speedText.text = s.speed.ToString("0.0") + " m/s";
            if (accelerationText != null)
            {
                float a = s.longitudinalAcceleration;
                string sign = a > 0.05f ? "+" : a < -0.05f ? "\u2212" : "";
                accelerationText.text = "a = " + sign + Mathf.Abs(a).ToString("0.00") + " m/s\u00B2";
            }
            if (sectionText != null && sensor != null) sectionText.text = sensor.CurrentName;
            if (compassNeedle != null && s.tangent.sqrMagnitude > 0.5f)
            {
                float heading = s.HeadingDegrees;
                compassNeedle.localRotation = Quaternion.Euler(0f, 0f, -heading);
            }
        }
    }
}