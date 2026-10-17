using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>Copy, theme, success count and curated variants of one level.</summary>
    [CreateAssetMenu(menuName = "Uniform Motion VR/Level Definition", fileName = "UniformMotionLevel")]
    public sealed class UniformMotionLevelDefinition : ScriptableObject
    {
        public UniformMotionLevelId id;
        public string title = "LEVEL 1 \u2014 STATIONARY TARGETS";
        public string badge = "LEVEL 1";
        [Tooltip("Objective shown on the left board; rich text, highlighted words use <color=#FFC928>.")]
        [TextArea] public string objective = "Hit <color=#FFC928>stationary</color> targets.";
        [TextArea] public string briefing = "";
        public string ballName = "Red";
        public Color ballColor = Color.red;
        public Color accent = new Color(0.12f, 0.53f, 0.9f);
        [Min(1)] public int successesRequired = 3;
        public string completeTitle = "LEVEL 1 COMPLETE";
        [TextArea] public string completeText = "";
        public List<UniformMotionChallengeVariant> variants = new List<UniformMotionChallengeVariant>();
    }
}