using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>
    /// Explicit serialized references to every system, train, level root, UI panel, camera and interaction. Nothing
    /// in gameplay searches the scene; the assembler wires this component and the validator checks it.
    /// </summary>
    public sealed class VelocitySceneBindings : MonoBehaviour
    {
        [Header("Systems")]
        public VelocityGameFlowController flow;
        public VelocityLevelManager levelManager;
        public VelocityAdaptiveVariantManager variantManager;
        public VelocityInputRouter inputRouter;
        public VelocityReplayRecorder replayRecorder;
        public VelocityGhostReplayController ghostReplay;
        public VelocityQuizController quiz;
        public VelocityAudioHooks audioHooks;
        public VelocityTuningProfile tuning;

        [Header("Trains")]
        public VelocityTrainRegistry registry;
        public VelocityTrainTelemetry telemetry;
        public VelocityTrainController trainA;
        public VelocityTrainController trainB;

        [Header("Levels")]
        public VelocityLevelRoot[] levelRoots = new VelocityLevelRoot[3];

        [Header("Player and cameras")]
        public Transform xrOrigin;
        public Camera headCamera;
        public VelocityCameraFeedController cameraFeed;
        public VelocityTrainFollowCameraRig followRig;

        [Header("UI")]
        public VelocityHUDController hud;
        public VelocityBriefingPanel briefing;
        public VelocityObjectivePanel objectivePanel;
        public VelocityFailurePopup failurePopup;
        public VelocityLevelCompletePopup completePopup;
        public VelocityLevelBoard levelBoard;
        public VelocityPausePanel pausePanel;
        public VelocityLevelQuestionPopup levelQuestion;
        [Tooltip("Train cards and table buttons; hidden while a blocking window is open so they never cover it.")]
        public GameObject[] tableControls = new GameObject[0];

        [Header("Interactions")]
        public VelocityStartSignalLever startLever;
        public VelocityDirectionLever directionLeverA;
        public VelocityDirectionLever directionLeverB;
        public VelocityCrossingSignalLever crossingLever;
        public VelocityStationGate gateA;
        public VelocityStationGate gateB;
        public VelocityEmergencyBrakeLever emergencyLever;

        /// <summary>Collects one message per missing reference (with the object path) and returns the count.</summary>
        public int Validate(List<string> errors)
        {
            int before = errors.Count;
            Need(flow, "flow", errors); Need(levelManager, "levelManager", errors); Need(variantManager, "variantManager", errors);
            Need(inputRouter, "inputRouter", errors); Need(replayRecorder, "replayRecorder", errors); Need(ghostReplay, "ghostReplay", errors);
            Need(quiz, "quiz", errors); Need(audioHooks, "audioHooks", errors); Need(tuning, "tuning", errors);
            Need(registry, "registry", errors); Need(telemetry, "telemetry", errors); Need(trainA, "trainA", errors); Need(trainB, "trainB", errors);
            Need(xrOrigin, "xrOrigin", errors); Need(headCamera, "headCamera", errors); Need(cameraFeed, "cameraFeed", errors); Need(followRig, "followRig", errors);
            Need(hud, "hud", errors); Need(briefing, "briefing", errors); Need(objectivePanel, "objectivePanel", errors); Need(failurePopup, "failurePopup", errors);
            Need(completePopup, "completePopup", errors); Need(levelBoard, "levelBoard", errors); Need(pausePanel, "pausePanel", errors); Need(levelQuestion, "levelQuestion", errors);
            Need(startLever, "startLever", errors); Need(directionLeverA, "directionLeverA", errors); Need(directionLeverB, "directionLeverB", errors);
            Need(crossingLever, "crossingLever", errors); Need(gateA, "gateA", errors); Need(gateB, "gateB", errors); Need(emergencyLever, "emergencyLever", errors);
            if (levelRoots == null || levelRoots.Length != 3) errors.Add(PathOf() + ": levelRoots must hold exactly 3 level roots");
            else for (int i = 0; i < levelRoots.Length; i++)
            {
                if (levelRoots[i] == null) { errors.Add(PathOf() + ": levelRoots[" + i + "] is missing"); continue; }
                if (levelRoots[i].Definition == null) errors.Add(levelRoots[i].name + ": level definition missing");
                else if (levelRoots[i].Definition.VariantCount < 3) errors.Add(levelRoots[i].name + ": needs at least 3 variants");
                if (levelRoots[i].Objective == null) errors.Add(levelRoots[i].name + ": objective missing");
                if (levelRoots[i].RailCount == 0) errors.Add(levelRoots[i].name + ": no rails");
            }
            if (registry != null && !registry.IsValid) errors.Add(PathOf() + ": registry must hold exactly one Train A and one Train B");
            return errors.Count - before;
        }

        void Need(Object o, string field, List<string> errors)
        {
            if (o == null) errors.Add(PathOf() + ": '" + field + "' is not assigned");
        }

        string PathOf()
        {
            var t = transform;
            string path = t.name;
            while (t.parent != null) { t = t.parent; path = t.name + "/" + path; }
            return path;
        }
    }
}