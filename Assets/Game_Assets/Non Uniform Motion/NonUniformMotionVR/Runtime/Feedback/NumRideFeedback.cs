using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>Restrained ride feedback: a moderate haptic pulse and chime at each checkpoint crossing, a soft pulse of
    /// the one-second markers (scaffold), no continuous haptics, no camera shake.</summary>
    public sealed class NumRideFeedback : MonoBehaviour
    {
        public NumCoasterController coaster;
        public NumInputRouter router;
        public NumProceduralRideAudio rideAudio;
        public NumEqualTimeMarkerPool markers;
        public bool pulseMarkers;

        public int CheckpointPulses { get; private set; }

        void OnEnable() { if (coaster != null) coaster.CheckpointCrossed += OnCheckpoint; }
        void OnDisable() { if (coaster != null) coaster.CheckpointCrossed -= OnCheckpoint; }

        void OnCheckpoint(NumCheckpointResult r)
        {
            CheckpointPulses++;
            if (router != null) router.PulseBoth(0.45f, 0.08f);
            if (rideAudio != null) rideAudio.PlayCheckpoint();
        }

        void Update()
        {
            if (markers == null) return;
            float s = pulseMarkers ? 1f + 0.35f * Mathf.Sin(Time.time * 6f) : 1f;
            markers.transform.localScale = Vector3.one;
            foreach (Transform t in markers.transform) if (t.gameObject.activeSelf) t.localScale = new Vector3(s, s, s);
        }
    }
}