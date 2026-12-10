using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>Every dependency of the lesson, wired by the scene builder. Nothing is searched for at runtime.</summary>
    public sealed class SkyBridgeSceneBindings : MonoBehaviour
    {
        [Header("Data")]
        public SkyBridgeSettings settings;
        public SkyBridgeLevelDefinition[] levels = new SkyBridgeLevelDefinition[3];
        public SkyBridgeQuestionDefinition[] recoveryQuestions = new SkyBridgeQuestionDefinition[0];
        public SkyBridgeQuestionDefinition[] finalQuestions = new SkyBridgeQuestionDefinition[3];

        [Header("Systems")]
        public SkyBridgeLevelDirector director;
        public SkyBridgeRouteBuilder routeBuilder;
        public SkyBridgeCollapseController collapse;
        public SkyBridgeGuidedTraversal traversal;
        public SkyBridgeComfortController comfort;
        public SkyBridgeHaptics haptics;
        public SkyBridgeAudio audioFx;
        public SkyBridgeReplayController replay;
        public SkyBridgeInputRouter input;
        public SkyBridgeNextTopicRouter nextTopic;
        public Renderer portalGlow;
        public SkyBridgeFallEffects fallFx;
        public ParticleSystem buildSparks;

        [Header("World UI")]
        public SkyBridgeHUD hud;
        public SkyBridgeMessageView message;
        public SkyBridgeBriefingView briefing;
        public SkyBridgeFormulaPopup formula;
        public SkyBridgeLevelCompleteView levelComplete;
        public SkyBridgeFailureView failure;
        public SkyBridgeQuestionView question;
        public SkyBridgeQuizView quiz;
        public SkyBridgePauseView pause;

        public List<string> Validate()
        {
            var p = new List<string>();
            void Need(Object o, string name) { if (o == null) p.Add("missing binding: " + name); }
            Need(settings, "settings");
            if (levels == null || levels.Length != 3) p.Add("three levels required");
            else for (int i = 0; i < 3; i++) Need(levels[i], "level " + (i + 1));
            if (finalQuestions == null || finalQuestions.Length != 3) p.Add("exactly three final questions required");
            else for (int i = 0; i < 3; i++) Need(finalQuestions[i], "final question " + (i + 1));
            if (recoveryQuestions == null || recoveryQuestions.Length < 2) p.Add("at least two recovery questions required");
            Need(director, "director"); Need(routeBuilder, "routeBuilder"); Need(collapse, "collapse"); Need(traversal, "traversal");
            Need(comfort, "comfort"); Need(haptics, "haptics"); Need(audioFx, "audio"); Need(replay, "replay"); Need(input, "input");
            Need(nextTopic, "nextTopic"); Need(fallFx, "fallFx");Need(hud, "hud"); Need(message, "message"); Need(briefing, "briefing"); Need(formula, "formula");
            Need(levelComplete, "levelComplete"); Need(failure, "failure"); Need(question, "question"); Need(quiz, "quiz"); Need(pause, "pause");
            if (formula != null) Need(formula.choices, "formula.choices");
            if (settings != null && levels != null)
                foreach (var l in levels)
                    if (l != null) p.AddRange(SkyBridgeVariantValidator.ValidateLevel(l, settings.maxSpeed));
            return p;
        }
    }
}
