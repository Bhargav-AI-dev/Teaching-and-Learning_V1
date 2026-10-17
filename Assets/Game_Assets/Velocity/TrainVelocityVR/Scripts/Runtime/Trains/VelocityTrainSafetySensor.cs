using System;
using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>
    /// Detects rail ends, train contact (trigger backup), and zone membership for one train. Objectives poll it; it
    /// also freezes its own train at a rail end so nothing ever leaves the track.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class VelocityTrainSafetySensor : MonoBehaviour
    {
        [SerializeField] VelocityTrainController train;
        [SerializeField, Min(0f)] float railEndMarginMetres = 0.5f;

        bool railEndReached;
        bool contactDetected;

        public event Action<VelocityTrainSafetySensor, VelocityFailureCause> UnsafeStateDetected;

        public VelocityTrainController Train => train;
        public bool RailEndReached => railEndReached;
        public bool ContactDetected => contactDetected;

        public void Initialize(VelocityTrainController owner) { train = owner; }

        public void ResetSensor() { railEndReached = false; contactDetected = false; }

        void FixedUpdate()
        {
            if (train == null || train.Rail == null || railEndReached) return;
            if (IsBeyondRailEnd(train.MinEndDistance, train.MaxEndDistance, train.RailMinimum, train.RailMaximum, railEndMarginMetres))
            {
                railEndReached = true;
                train.Motor.ClampDistance(train.RailMinimum + train.LengthMetres * 0.5f, train.RailMaximum - train.LengthMetres * 0.5f);
                train.Freeze();
                UnsafeStateDetected?.Invoke(this, VelocityFailureCause.RailEnd);
            }
        }

        /// <summary>True when either end of a train has reached the buffer zone at a rail end.</summary>
        public static bool IsBeyondRailEnd(float minEnd, float maxEnd, float railMin, float railMax, float margin)
        {
            return minEnd <= railMin + margin || maxEnd >= railMax - margin;
        }

        /// <summary>Does the train's full span overlap [start, end] (rail metres)?</summary>
        public static bool SpanOverlaps(IVelocityTrainView t, float start, float end)
        {
            float lo = t.RailDistance - t.LengthMetres * 0.5f, hi = t.RailDistance + t.LengthMetres * 0.5f;
            return hi >= start && lo <= end;
        }

        public static bool CentreInside(IVelocityTrainView t, float start, float end)
        {
            return t.RailDistance >= start && t.RailDistance <= end;
        }

        void OnTriggerEnter(Collider other)
        {
            if (train == null) return;
            var otherSensor = other.GetComponentInParent<VelocityTrainSafetySensor>();
            if (otherSensor == null || otherSensor == this || contactDetected) return;
            contactDetected = true;
            UnsafeStateDetected?.Invoke(this, VelocityFailureCause.Collision);
        }
    }
}