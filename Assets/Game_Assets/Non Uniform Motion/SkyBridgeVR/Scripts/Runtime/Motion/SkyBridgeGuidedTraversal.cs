using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// Places the route body (the XR Origin, i.e. the player's play-space centre) on the lane at a measured position.
    /// Only translation along the lane: no rotation, bob or pitch is ever applied, and the tracked head stays free.
    /// The world UI root follows the body. In the marker presentation a glowing marker shows the motion instead.
    /// </summary>
    public sealed class SkyBridgeGuidedTraversal : MonoBehaviour
    {
        public Transform laneOrigin;
        public Transform body;
        public Transform[] followers = new Transform[0];
        public Transform marker;
        [Tooltip("Where the player stands on the start plaza after a collapse (measured x, negative = before the route).")]
        public float recoveryX = -1.6f;

        Vector3[] followerOffsets;

        public double RouteX { get; private set; }
        public float DropY { get; private set; }

        void Awake()
        {
            followerOffsets = new Vector3[followers.Length];
            for (int i = 0; i < followers.Length; i++)
                if (followers[i] != null && body != null) followerOffsets[i] = followers[i].position - body.position;
        }

        public void SetRoutePosition(double x)
        {
            RouteX = x;
            Apply();
        }

        /// <summary>Straight-down offset of the body during a free fall (never part of the measured motion); 0 restores
        /// the deck height. The world UI falls with the player.</summary>
        public void SetDrop(float y)
        {
            DropY = Mathf.Clamp(y, -200f, 0f);
            Apply();
        }

        void Apply()
        {
            if (body == null || laneOrigin == null) return;
            var p = laneOrigin.TransformPoint(new Vector3(0f, DropY, (float)RouteX));
            body.position = p;
            if (followerOffsets == null) Awake();
            for (int i = 0; i < followers.Length; i++)
                if (followers[i] != null) followers[i].position = p + followerOffsets[i];
        }

        public void ShowMarker(bool on, double x = 0)
        {
            if (marker == null) return;
            if (marker.gameObject.activeSelf != on) marker.gameObject.SetActive(on);
            if (on) marker.position = laneOrigin.TransformPoint(new Vector3(0f, 0.45f, (float)x));
        }
    }
}
