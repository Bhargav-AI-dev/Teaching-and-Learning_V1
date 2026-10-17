using TMPro;
using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>Signed velocity arrow (direction + length proportional to speed) with a numeric label.</summary>
    public sealed class UniformVelocityArrow : MonoBehaviour
    {
        [SerializeField] internal Transform arrowBody;
        [SerializeField] internal TextMeshPro label;
        [SerializeField] internal float metresPerUnitSpeed = 0.3f;
        [SerializeField] internal float minLength = 0.35f;
        [SerializeField] internal float maxLength = 1.4f;

        public float ShownVelocity { get; private set; }

        /// <summary><paramref name="positiveDirection"/> is the world direction of +x on the ruler.</summary>
        public void Show(float signedVelocity, Vector3 positiveDirection)
        {
            ShownVelocity = signedVelocity;
            gameObject.SetActive(true);
            Vector3 dir = positiveDirection.normalized * Mathf.Sign(signedVelocity == 0f ? 1f : signedVelocity);
            if (arrowBody != null)
            {
                arrowBody.gameObject.SetActive(Mathf.Abs(signedVelocity) > 1e-4f);
                float len = Mathf.Clamp(Mathf.Abs(signedVelocity) * metresPerUnitSpeed, minLength, maxLength);
                arrowBody.rotation = Quaternion.LookRotation(dir, Vector3.up);
                arrowBody.localScale = new Vector3(1f, 1f, len);
            }
            if (label != null) label.text = "v = " + UniformMotionMath.FormatSigned(signedVelocity) + " m/s";
        }

        public void Hide() { gameObject.SetActive(false); }
    }
}