using TMPro;
using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>A bullseye with an equation plaque. Its identity is the assigned equation ID, never its colour or position.</summary>
    public sealed class EomEquationTarget : MonoBehaviour
    {
        public int slotIndex;
        public TMP_Text plaqueText;
        public Transform disc;
        public EomPressButton selectButton;
        public Transform aimPoint;
        public EomEquationId Equation { get; private set; }
        public int Hits { get; private set; }
        float wobble;

        public Vector3 AimPoint { get { return aimPoint != null ? aimPoint.position : transform.position; } }

        public void Assign(EomEquationId id)
        {
            Equation = id;
            if (plaqueText != null) plaqueText.text = EomEquationDefinition.Get(id).Display;
        }

        public void Flash() { Hits++; wobble = 0.35f; }

        void Update()
        {
            if (disc == null || wobble <= 0f) return;
            wobble -= Time.deltaTime;
            disc.localRotation = Quaternion.Euler(Mathf.Sin(wobble * 40f) * 12f * wobble, 0f, 0f);
            if (wobble <= 0f) disc.localRotation = Quaternion.identity;
        }
    }
}