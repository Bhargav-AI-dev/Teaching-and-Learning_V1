using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    public enum VelocityDangerResult { Safe, AEntered, BEntered, CollisionImminent }

    /// <summary>
    /// Level 3 protected zone on the shared rail: live separation and closing speed, zone-entry detection by the
    /// train's leading end, a pre-impact freeze gap and a pulsing warning.
    /// </summary>
    public sealed class VelocityDangerZoneController : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] Renderer zoneRenderer;
        [SerializeField] Transform zoneVisual;
        [SerializeField] VelocityRailPath rail;
        [SerializeField] TMPro.TMP_Text liveLabel;

        float centre, halfWidth, freezeGap = 2f;
        MaterialPropertyBlock block;
        int lastKey = int.MinValue;

        public float ZoneStart => centre - halfWidth;
        public float ZoneEnd => centre + halfWidth;
        public float GapMetres { get; private set; }
        public float ClosingSpeed { get; private set; }
        public bool WarningActive { get; private set; }

        public void Configure(float zoneCentre, float zoneHalfWidth, float collisionFreezeGap)
        {
            centre = zoneCentre;
            halfWidth = zoneHalfWidth;
            freezeGap = collisionFreezeGap;
            WarningActive = false;
            if (zoneVisual != null && rail != null)
            {
                zoneVisual.position = rail.EvaluatePosition(centre) + Vector3.up * 0.03f;
                zoneVisual.rotation = rail.EvaluateRotation(1);
                var s = zoneVisual.localScale;
                float parentScale = zoneVisual.parent != null ? zoneVisual.parent.lossyScale.x : 1f;
                s.z = 2f * halfWidth * rail.WorldUnitsPerMetre / Mathf.Max(1e-4f, parentScale);
                zoneVisual.localScale = s;
            }
        }

        /// <summary>A moves in +x toward the zone from the west; B in -x from the east (both on one rail).</summary>
        public VelocityDangerResult Observe(IVelocityTrainView a, IVelocityTrainView b, float brakingDistanceA, float brakingDistanceB)
        {
            float aEast = a.RailDistance + a.LengthMetres * 0.5f;
            float bWest = b.RailDistance - b.LengthMetres * 0.5f;
            GapMetres = bWest - aEast;
            ClosingSpeed = VelocityKinematics.ClosingSpeed(a.RailDistance, a.SignedVelocity, b.RailDistance, b.SignedVelocity);
            WarningActive = (aEast + brakingDistanceA > ZoneStart && a.SignedVelocity > 0f) || (bWest - brakingDistanceB < ZoneEnd && b.SignedVelocity < 0f);

            int key = Mathf.RoundToInt(GapMetres);
            if (liveLabel != null && key != lastKey)
            {
                lastKey = key;
                liveLabel.SetText("GAP {0:0} m", Mathf.Max(0f, GapMetres));
            }
            UpdateVisual();

            if (GapMetres <= freezeGap) return VelocityDangerResult.CollisionImminent;
            if (aEast >= ZoneStart && bWest <= ZoneEnd && aEast < ZoneEnd && bWest > ZoneStart) return aEast - ZoneStart > ZoneEnd - bWest ? VelocityDangerResult.AEntered : VelocityDangerResult.BEntered;
            if (aEast >= ZoneStart) return VelocityDangerResult.AEntered;
            if (bWest <= ZoneEnd) return VelocityDangerResult.BEntered;
            return VelocityDangerResult.Safe;
        }

        void UpdateVisual()
        {
            if (zoneRenderer == null) return;
            if (block == null) block = new MaterialPropertyBlock();
            float pulse = WarningActive ? 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f) : 0f;
            zoneRenderer.GetPropertyBlock(block);
            block.SetColor(BaseColorId, new Color(1f, 0.12f, 0.08f, 0.35f + 0.35f * pulse));
            zoneRenderer.SetPropertyBlock(block);
        }
    }
}