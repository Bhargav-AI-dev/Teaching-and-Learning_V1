using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    public enum VelocityCrossingOwner { None = 0, A = 1, B = 2 }
    public enum VelocityCrossingResult { Clear, RedSignalA, RedSignalB, Conflict }

    /// <summary>
    /// Exclusive crossing occupancy for perpendicular rails. A train may only enter the protected square while the
    /// signal shows green for it; two trains in the square at once is a conflict, detected before they touch.
    /// </summary>
    public sealed class VelocityCrossingOccupancyController : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        [SerializeField] Renderer lampA;
        [SerializeField] Renderer lampB;
        [SerializeField] Renderer crossingPad;
        [SerializeField] TMPro.TMP_Text signalLabel;

        float crossingA, crossingB, halfWidth;
        bool signalsEnabled = true;
        bool occupiedA, occupiedB;
        MaterialPropertyBlock block;

        public VelocityCrossingOwner Owner { get; private set; }
        public bool SignalsEnabled => signalsEnabled;

        /// <summary>No signal: any train may enter; the only rule is never two trains inside at once.</summary>
        public void ConfigureUnsignalled(float crossingDistanceA, float crossingDistanceB, float protectedHalfWidth)
        {
            Configure(crossingDistanceA, crossingDistanceB, protectedHalfWidth, VelocityCrossingOwner.None);
            signalsEnabled = false;
            RefreshVisuals();
        }
        public int PassesA { get; private set; }
        public int PassesB { get; private set; }
        public bool OccupiedA => occupiedA;
        public bool OccupiedB => occupiedB;

        public void Configure(float crossingDistanceA, float crossingDistanceB, float protectedHalfWidth, VelocityCrossingOwner initialOwner)
        {
            crossingA = crossingDistanceA;
            crossingB = crossingDistanceB;
            halfWidth = protectedHalfWidth;
            Owner = initialOwner;
            signalsEnabled = true;
            occupiedA = occupiedB = false;
            PassesA = PassesB = 0;
            RefreshVisuals();
        }

        public VelocityCrossingOwner Toggle()
        {
            Owner = Owner == VelocityCrossingOwner.A ? VelocityCrossingOwner.B : VelocityCrossingOwner.A;
            RefreshVisuals();
            return Owner;
        }

        /// <summary>
        /// Automatic signal: while nobody holds the crossing, the first train to come within
        /// <paramref name="approachMetres"/> of it gets GREEN; the other stays RED until the first has cleared.
        /// </summary>
        public void AutoAssign(IVelocityTrainView a, IVelocityTrainView b, float approachMetres = 30f)
        {
            bool aDone = PassesA > 0, bDone = PassesB > 0;
            var before = Owner;
            if (Owner == VelocityCrossingOwner.A && aDone && !occupiedA) Owner = VelocityCrossingOwner.None;
            if (Owner == VelocityCrossingOwner.B && bDone && !occupiedB) Owner = VelocityCrossingOwner.None;
            if (Owner == VelocityCrossingOwner.None && !occupiedA && !occupiedB)
            {
                float da = aDone ? float.PositiveInfinity : (crossingA - halfWidth) - (a.RailDistance + a.LengthMetres * 0.5f);
                float db = bDone ? float.PositiveInfinity : (crossingB - halfWidth) - (b.RailDistance + b.LengthMetres * 0.5f);
                bool aNear = da <= approachMetres, bNear = db <= approachMetres;
                if (aNear && (!bNear || da <= db)) Owner = VelocityCrossingOwner.A;
                else if (bNear) Owner = VelocityCrossingOwner.B;
            }
            if (Owner != before) RefreshVisuals();
        }

        public VelocityCrossingResult Observe(IVelocityTrainView a, IVelocityTrainView b)
        {
            bool inA = VelocityTrainSafetySensor.SpanOverlaps(a, crossingA - halfWidth, crossingA + halfWidth);
            bool inB = VelocityTrainSafetySensor.SpanOverlaps(b, crossingB - halfWidth, crossingB + halfWidth);
            VelocityCrossingResult result = VelocityCrossingResult.Clear;
            if (signalsEnabled && inA && !occupiedA && Owner != VelocityCrossingOwner.A) result = VelocityCrossingResult.RedSignalA;
            else if (signalsEnabled && inB && !occupiedB && Owner != VelocityCrossingOwner.B) result = VelocityCrossingResult.RedSignalB;
            else if (inA && inB) result = VelocityCrossingResult.Conflict;
            if (occupiedA && !inA) PassesA++;
            if (occupiedB && !inB) PassesB++;
            if (occupiedA != inA || occupiedB != inB) { occupiedA = inA; occupiedB = inB; RefreshVisuals(); }
            return result;
        }

        void RefreshVisuals()
        {
            if (block == null) block = new MaterialPropertyBlock();
            if (signalsEnabled)
            {
                SetLamp(lampA, Owner == VelocityCrossingOwner.A);
                SetLamp(lampB, Owner == VelocityCrossingOwner.B);
            }
            else
            {
                SetAmber(lampA);
                SetAmber(lampB);
            }
            if (crossingPad != null)
            {
                crossingPad.GetPropertyBlock(block);
                Color c = occupiedA && occupiedB ? new Color(1f, 0.1f, 0.1f, 0.6f) : (occupiedA || occupiedB) ? new Color(1f, 0.65f, 0.1f, 0.55f) : new Color(1f, 0.85f, 0.2f, 0.35f);
                block.SetColor(BaseColorId, c);
                crossingPad.SetPropertyBlock(block);
            }
            if (signalLabel != null)
                signalLabel.text = !signalsEnabled ? "CROSSING: ONE TRAIN AT A TIME" : Owner == VelocityCrossingOwner.A ? "CROSSING: GREEN FOR A" : Owner == VelocityCrossingOwner.B ? "CROSSING: GREEN FOR B" : "CROSSING: FIRST TRAIN GETS GREEN";
        }

        void SetAmber(Renderer lamp)
        {
            if (lamp == null) return;
            lamp.GetPropertyBlock(block);
            Color c = new Color(1f, 0.7f, 0.1f);
            block.SetColor(BaseColorId, c);
            block.SetColor(EmissionColorId, c * 2f);
            lamp.SetPropertyBlock(block);
        }

        void SetLamp(Renderer lamp, bool green)
        {
            if (lamp == null) return;
            lamp.GetPropertyBlock(block);
            Color c = green ? new Color(0.15f, 1f, 0.3f) : new Color(1f, 0.12f, 0.1f);
            block.SetColor(BaseColorId, c);
            block.SetColor(EmissionColorId, c * 2f);
            lamp.SetPropertyBlock(block);
        }
    }
}