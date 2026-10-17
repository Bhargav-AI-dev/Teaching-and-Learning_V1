using TMPro;
using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>
    /// Shared physical-lever behaviour: animated handle between two angles, a status lamp, a label and a short
    /// snap-back wiggle when a request is refused. Animation uses unscaled time so it works in every state.
    /// </summary>
    public abstract class VelocityLeverBase : VelocityPointerTarget
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        [SerializeField] protected VelocityGameFlowController flow;
        [SerializeField] protected Transform handlePivot;
        [SerializeField] protected float angleA = -35f;
        [SerializeField] protected float angleB = 35f;
        [SerializeField] protected Renderer lamp;
        [SerializeField] protected TMP_Text label;
        [SerializeField] float animationSpeed = 360f;

        float currentAngle, targetAngle, snapBackTimer;
        bool positionB;
        MaterialPropertyBlock block;
        Color lampColor = Color.clear;

        public bool InPositionB => positionB;
        public float SnapBackRemaining => snapBackTimer;

        public void BindFlow(VelocityGameFlowController controller) { flow = controller; }

        protected void SetPosition(bool b, bool instant = false)
        {
            positionB = b;
            targetAngle = b ? angleB : angleA;
            if (instant) { currentAngle = targetAngle; ApplyAngle(); }
        }

        /// <summary>Refused request: lurch toward the other side, then return.</summary>
        protected void PlaySnapBack() { snapBackTimer = 0.45f; }

        protected void SetLamp(Color c)
        {
            if (lamp == null || c == lampColor) return;
            lampColor = c;
            if (block == null) block = new MaterialPropertyBlock();
            lamp.GetPropertyBlock(block);
            block.SetColor(BaseColorId, c);
            block.SetColor(EmissionColorId, c * 1.6f);
            lamp.SetPropertyBlock(block);
        }

        public virtual void ResetLever()
        {
            snapBackTimer = 0f;
            SetPosition(false, true);
        }

        protected virtual void Update()
        {
            float dt = Time.unscaledDeltaTime;
            float goal = targetAngle;
            if (snapBackTimer > 0f)
            {
                snapBackTimer -= dt;
                float other = positionB ? angleA : angleB;
                goal = snapBackTimer > 0.25f ? Mathf.Lerp(targetAngle, other, 0.45f) : targetAngle;
            }
            currentAngle = Mathf.MoveTowards(currentAngle, goal, animationSpeed * dt);
            ApplyAngle();
            RefreshState();
        }

        void ApplyAngle()
        {
            if (handlePivot != null) handlePivot.localRotation = Quaternion.Euler(currentAngle, 0f, 0f);
        }

        /// <summary>Lamp/label/handle refresh each frame (no allocations).</summary>
        protected abstract void RefreshState();
    }
}