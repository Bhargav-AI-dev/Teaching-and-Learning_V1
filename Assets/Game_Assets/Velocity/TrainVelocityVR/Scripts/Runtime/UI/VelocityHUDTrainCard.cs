using System;
using TMPro;
using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>References for one train's console card (Train A or Train B).</summary>
    [Serializable]
    public sealed class VelocityHUDTrainCard
    {
        public VelocityTrainId trainId;
        public TMP_Text valueText;
        public TMP_Text directionText;
        public TMP_Text targetText;
        public Transform currentBar;
        public Transform targetMarker;
        public float barWidth = 0.3f;
        public GameObject selectedFrame;

        [NonSerialized] public int lastValueKey = int.MinValue;
        [NonSerialized] public int lastTargetKey = int.MinValue;
        [NonSerialized] public int lastDirectionKey = int.MinValue;
    }
}