using UnityEngine;

namespace DistanceDisplacement.NumberSmash
{
    /// <summary>One of the 20 numbered stations: a centreline measurement anchor plus its floating window.</summary>
    [DisallowMultipleComponent]
    public sealed class NSStation : MonoBehaviour
    {
        [SerializeField] int stationId;
        public NSNumberGlass glass;
        [Tooltip("Floor marker on the centreline (measurement anchor). The window offset never enters the calculations.")]
        public Transform anchor;
        /// <summary>Half the window's height (its bottom edge hovers this far below the centre height).</summary>
        public const float GlassHalfHeight = 0.47f;

        public int StationId { get { return stationId; } }
        public double AnchorU { get { return NSTrackGeometry.StationU(stationId); } }

        public void SetStationId(int id) { stationId = id; }

        /// <summary>Moves the window to the configured centre height (standing or seated reach).</summary>
        public void SetGlassHeight(float height, float floorY = 0f)
        {
            if (glass == null) return;
            glass.transform.position = NSTrackGeometry.GlassPosition(stationId, height, floorY);   // floats: nothing underneath to move
        }
    }
}
