using System.Collections.Generic;
using TeachingAndLearning.StudentData;
using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>Validates the wiring and the curated data once, then starts a new session.</summary>
    [DefaultExecutionOrder(-100)]
    public sealed class UniformMotionBootstrap : MonoBehaviour
    {
        [SerializeField] internal UniformMotionSceneBindings bindings;
        [SerializeField] internal bool startOnPlay = true;

        public bool Started { get; private set; }

        void Start()
        {
            // Asks who is playing first (once per run; at once for a guest or when there is no class list).
            if (startOnPlay) StudentPrompt.WhenChosen(_ => { if (this != null) Begin(); });
        }

        public bool Begin()
        {
            if (Started) return true;
            var errors = new List<string>();
            Validate(bindings, errors);
            if (errors.Count > 0)
            {
                for (int i = 0; i < errors.Count; i++) Debug.LogError("[Uniform Motion VR] " + errors[i], this);
                return false;
            }
            var s = bindings.settings;
            bindings.clock.Configure(s.clockStepSeconds, s.maxFrameSeconds);
            bindings.coordinator.Configure(s.postHitHoldSeconds, s.timeoutPadding);
            bindings.flow.BeginSession();
            Started = true;
            return true;
        }

        public static void Validate(UniformMotionSceneBindings b, List<string> errors)
        {
            if (b == null) { errors.Add("UniformMotionVR_Root/Systems/UniformMotionSceneBindings is missing"); return; }
            void Need(Object o, string path) { if (o == null) errors.Add("binding '" + path + "' is not assigned on UniformMotionVR_Root/Systems/UniformMotionSceneBindings"); }
            Need(b.settings, "settings"); Need(b.clock, "clock"); Need(b.flow, "flow"); Need(b.director, "director"); Need(b.deck, "deck");
            Need(b.inputRouter, "inputRouter"); Need(b.replayRecorder, "replayRecorder"); Need(b.replayController, "replayController");
            Need(b.quiz, "quiz"); Need(b.nextTopic, "nextTopic"); Need(b.coordinator, "coordinator"); Need(b.hitDetector, "hitDetector");
            Need(b.ballHandler, "ballHandler"); Need(b.headCamera, "headCamera"); Need(b.xrOrigin, "xrOrigin"); Need(b.rail, "rail"); Need(b.ruler, "ruler");
            Need(b.breadcrumbs, "breadcrumbs"); Need(b.learnerMarker, "learnerMarker"); Need(b.correctReveal, "correctReveal"); Need(b.launcher, "launcher");
            Need(b.socket, "socket"); Need(b.ballPool, "ballPool"); Need(b.targetPool, "targetPool"); Need(b.level1, "level1"); Need(b.level2, "level2");
            Need(b.level3, "level3"); Need(b.hud, "hud"); Need(b.physicsPanel, "physicsPanel"); Need(b.briefingPanel, "briefingPanel");
            Need(b.predictionPanel, "predictionPanel"); Need(b.evidencePanel, "evidencePanel"); Need(b.graph, "graph"); Need(b.failurePanel, "failurePanel");
            Need(b.levelCompletePanel, "levelCompletePanel"); Need(b.topicCompletePanel, "topicCompletePanel"); Need(b.pausePanel, "pausePanel");
            if (b.levelDefinitions == null || b.levelDefinitions.Length != 3) { errors.Add("three level definitions are required"); return; }
            if (b.settings == null || b.rail == null || b.launcher == null) return;
            var lane = b.rail.Geometry;
            for (int i = 0; i < 3; i++)
            {
                var def = b.levelDefinitions[i];
                if (def == null) { errors.Add("level definition " + (i + 1) + " is missing"); continue; }
                if (def.variants.Count < 4) errors.Add(def.name + " needs at least four curated variants (has " + def.variants.Count + ")");
                foreach (var v in def.variants) UniformMotionChallengeValidator.Validate(v, b.settings, lane, errors);
            }
        }
    }
}