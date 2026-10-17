using TMPro;
using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>
    /// Floating velocity card above a train: name, signed velocity, compass direction, a 3D direction arrow that
    /// points along the actual world velocity, and a magnitude bar. Text updates are allocation-free.
    /// </summary>
    public sealed class VelocityVectorVisualizer : MonoBehaviour
    {
        [SerializeField] VelocityTrainController train;
        [SerializeField] Transform viewer;
        [SerializeField] Transform card;
        [SerializeField] float heightAboveTrain = 2.2f;
        [SerializeField] TMP_Text valueText;
        [SerializeField] TMP_Text directionText;
        [SerializeField] Transform arrow;
        [SerializeField] float arrowHeightAboveCard = 0.9f;
        [SerializeField] float arrowMinLength = 0.5f;
        [SerializeField] float arrowMaxLength = 2.2f;
        [SerializeField] Transform barFill;
        [SerializeField] float barFullWidth = 1.8f;
        [Tooltip("Local X of the bar's left edge on the card.")]
        [SerializeField] float barLeft = -0.9f;

        int lastKey = int.MinValue;
        int lastDirectionKey = int.MinValue;

        public Vector3 ArrowDirection => arrow != null ? arrow.forward : Vector3.zero;
        public float DisplayedSignedVelocity { get; private set; }
        public VelocityTrainController Train => train;

        public void Configure(VelocityTrainController owner, Transform viewerTransform) { train = owner; viewer = viewerTransform; }

        void LateUpdate()
        {
            if (train == null || train.Rail == null) return;
            Vector3 anchor = train.transform.position + Vector3.up * heightAboveTrain;
            if (card != null)
            {
                card.position = anchor;
                if (viewer != null)
                {
                    Vector3 look = anchor - viewer.position;
                    look.y = 0f;
                    if (look.sqrMagnitude > 1e-4f) card.rotation = Quaternion.LookRotation(look, Vector3.up);
                }
            }

            float signed = train.SignedVelocity;
            float speed = Mathf.Abs(signed);
            Vector3 heading = train.Rail.PositiveDirection * train.DirectionSign;
            if (arrow != null)
            {
                arrow.position = anchor + Vector3.up * arrowHeightAboveCard;
                arrow.rotation = Quaternion.LookRotation(heading, Vector3.up);
                float max = train.Motor.MaximumSpeed > 0f ? train.Motor.MaximumSpeed : 8f;
                var s = arrow.localScale;
                s.z = Mathf.Lerp(arrowMinLength, arrowMaxLength, Mathf.Clamp01(speed / max));
                arrow.localScale = s;
            }
            if (barFill != null)
            {
                float max = train.Motor.MaximumSpeed > 0f ? train.Motor.MaximumSpeed : 8f;
                float w = Mathf.Clamp01(speed / max) * barFullWidth;
                var s = barFill.localScale;
                s.x = Mathf.Max(0.001f, w);
                barFill.localScale = s;
                var p = barFill.localPosition;
                p.x = barLeft + w * 0.5f;
                barFill.localPosition = p;
            }

            int key = Mathf.RoundToInt(signed * 10f);
            DisplayedSignedVelocity = key / 10f;
            if (key != lastKey && valueText != null)
            {
                lastKey = key;
                if (key >= 0) valueText.SetText("v = +{0:1} m/s", key / 10f);
                else valueText.SetText("v = -{0:1} m/s", -key / 10f);
            }
            int dirKey = DirectionKey(heading);
            if (dirKey != lastDirectionKey && directionText != null)
            {
                lastDirectionKey = dirKey;
                directionText.text = dirKey == 0 ? "EAST" : dirKey == 1 ? "WEST" : dirKey == 2 ? "NORTH" : "SOUTH";
            }
        }

        static int DirectionKey(Vector3 heading)
        {
            if (Mathf.Abs(heading.x) >= Mathf.Abs(heading.z)) return heading.x >= 0f ? 0 : 1;
            return heading.z >= 0f ? 2 : 3;
        }
    }
}