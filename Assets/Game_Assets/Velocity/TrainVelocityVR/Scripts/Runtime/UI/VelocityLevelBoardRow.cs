using System;
using TMPro;
using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>One row of the 3 LEVELS board.</summary>
    [Serializable]
    public sealed class VelocityLevelBoardRow
    {
        public Renderer badge;
        public TMP_Text stateText;
        public Color accent = Color.white;
        public GameObject lockIcon;
        public GameObject tickIcon;
    }
}