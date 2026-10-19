using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>Inspectable game configuration and content banks. Built by the editor from <see cref="EomDefaultContent"/>.</summary>
    [CreateAssetMenu(menuName = "Teaching & Learning/Equations of Motion/Game Config", fileName = "EomGameConfig")]
    public sealed class EomGameConfig : ScriptableObject
    {
        [Header("Randomness")]
        public int seed = 9;

        [Header("Answer tolerance: max(absolute, relative * |expected|)")]
        public double absoluteTolerance = 0.05;
        public double relativeTolerance = 0.005;

        [Header("Assembly")]
        public float snapRadius = 0.11f;
        public float snapAssistRadius = 0.2f;
        public float grabRadius = 0.13f;
        public float recoveryDistance = 3f;
        public int layoutCount = 6;

        [Header("Gallery")]
        public float galleryRange = 30f;
        public float aimAssistDegrees = 6f;
        public float shotCooldown = 0.25f;

        [Header("Topic exit")]
        public string nextTopicSceneName = string.Empty;

        [Header("Content")]
        public List<EomProblemDefinition> escapeProblems = new List<EomProblemDefinition>();
        public List<EomProblemDefinition> galleryProblems = new List<EomProblemDefinition>();
        public List<EomQuestionDefinition> questions = new List<EomQuestionDefinition>();
        [TextArea(3, 8)] public string creditsText = string.Empty;

        public EomProblemDefinition Escape(EomProblemFamily f) { foreach (var p in escapeProblems) if (p.family == f) return p; return null; }
        public EomProblemDefinition Gallery(EomProblemFamily f) { foreach (var p in galleryProblems) if (p.family == f) return p; return null; }

        /// <summary>Fills empty banks from the default content (used at runtime when the asset was created by hand, and in tests).</summary>
        public void EnsureContent()
        {
            if (escapeProblems.Count == 0) escapeProblems = EomDefaultContent.EscapeProblems();
            if (galleryProblems.Count == 0) galleryProblems = EomDefaultContent.GalleryProblems();
            if (questions.Count == 0) questions = EomDefaultContent.Questions();
        }

        public static EomGameConfig CreateDefault()
        {
            var c = CreateInstance<EomGameConfig>();
            c.EnsureContent();
            return c;
        }
    }
}