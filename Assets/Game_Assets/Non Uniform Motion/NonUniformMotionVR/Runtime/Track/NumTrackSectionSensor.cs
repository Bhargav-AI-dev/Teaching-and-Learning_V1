using System;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>Exposes the section the cart is in (display name and colour) for the dashboard and feedback.</summary>
    public sealed class NumTrackSectionSensor : MonoBehaviour
    {
        public NumCoasterController coaster;
        public NumTrackPath path;

        public string CurrentId { get; private set; } = "";
        public string CurrentName { get; private set; } = "";
        public Color CurrentColor { get; private set; } = Color.white;
        public event Action<string> Entered;

        void OnEnable() { if (coaster != null) coaster.SectionChanged += OnSection; }
        void OnDisable() { if (coaster != null) coaster.SectionChanged -= OnSection; }

        void OnSection(string id)
        {
            CurrentId = id;
            CurrentName = DisplayName(id);
            var s = path != null ? path.FindSection(id) : null;
            CurrentColor = s != null ? s.color : (id == NumRideSimulation.LiftSectionId ? new Color(0.6f, 0.64f, 0.7f) : Color.white);
            Entered?.Invoke(id);
        }

        public string DisplayName(string id)
        {
            if (id == NumRideSimulation.LiftSectionId) return "LIFT (powered, not measured)";
            if (id == NumRideSimulation.HoldSectionId) return "HOLD BRAKE (planned stop)";
            var s = path != null ? path.FindSection(id) : null;
            return s != null ? s.displayName : id;
        }
    }
}