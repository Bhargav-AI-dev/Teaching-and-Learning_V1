using TMPro;
using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>Level badge and objective (left), target counter / speed card (right), live telemetry, the
    /// NEXT STEP instruction line and short toasts.</summary>
    public sealed class UniformMotionHUD : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] internal TMP_Text levelBadgeText;
        [SerializeField] internal Renderer levelBadgeFill;
        [SerializeField] internal TMP_Text objectiveText;
        [SerializeField] internal GameObject counterRoot;
        [SerializeField] internal TMP_Text counterText;
        [SerializeField] internal GameObject infoCardRoot;
        [SerializeField] internal TMP_Text infoTitle;
        [SerializeField] internal TMP_Text infoValue;
        [SerializeField] internal TMP_Text infoSub;
        [SerializeField] internal TMP_Text telemetryText;
        [SerializeField] internal TMP_Text instructionText;
        [SerializeField] internal TMP_Text toastText;
        [SerializeField] internal float toastSeconds = 1.8f;

        MaterialPropertyBlock block;
        float toastUntil;

        public string Instruction => instructionText != null ? instructionText.text : "";
        public string Counter => counterText != null ? counterText.text : "";
        public string Telemetry => telemetryText != null ? telemetryText.text : "";
        public string Objective => objectiveText != null ? objectiveText.text : "";
        public string InfoValue => infoValue != null ? infoValue.text : "";

        public void SetLevel(UniformMotionLevelDefinition def)
        {
            if (levelBadgeText != null) levelBadgeText.text = def.badge;
            if (objectiveText != null) objectiveText.text = def.objective;
            if (levelBadgeFill != null)
            {
                if (block == null) block = new MaterialPropertyBlock();
                levelBadgeFill.GetPropertyBlock(block);
                block.SetColor(BaseColorId, def.accent);
                levelBadgeFill.SetPropertyBlock(block);
            }
        }

        public void SetCounter(bool visible, string text)
        {
            if (counterRoot != null && counterRoot.activeSelf != visible) counterRoot.SetActive(visible);
            if (counterText != null) counterText.text = text;
        }

        public void SetInfoCard(bool visible, string title, string value, string sub)
        {
            if (infoCardRoot != null && infoCardRoot.activeSelf != visible) infoCardRoot.SetActive(visible);
            if (!visible) return;
            if (infoTitle != null) infoTitle.text = title;
            if (infoValue != null) infoValue.text = value;
            if (infoSub != null) infoSub.text = sub;
        }

        public void SetTelemetry(string text) { if (telemetryText != null) telemetryText.text = text; }

        /// <summary>Allocation-free live telemetry: TextMeshPro formats {0:2}/{1:1} placeholders without building strings.</summary>
        public void SetTelemetry(string format, float a, float b = 0f) { if (telemetryText != null) telemetryText.SetText(format, a, b); }
        public void SetInstruction(string text) { if (instructionText != null) instructionText.text = text; }

        public void Toast(string text)
        {
            if (toastText == null) return;
            toastText.text = text;
            toastText.gameObject.SetActive(true);
            toastUntil = Time.time + toastSeconds;
        }

        void Update()
        {
            if (toastText != null && toastText.gameObject.activeSelf && Time.time > toastUntil) toastText.gameObject.SetActive(false);
        }
    }
}