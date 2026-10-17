using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>Every scene reference the game needs, assigned explicitly by the editor scene builder.
    /// Nothing is looked up at runtime (no Find, tags or reflection).</summary>
    public sealed class UniformMotionSceneBindings : MonoBehaviour
    {
        [Header("Data")]
        public UniformMotionGameSettings settings;
        public UniformMotionLevelDefinition[] levelDefinitions = new UniformMotionLevelDefinition[3];

        [Header("Systems")]
        public UniformSimulationClock clock;
        public UniformMotionGameFlowController flow;
        public UniformMotionLevelDirector director;
        public UniformMotionVariantDeck deck;
        public UniformMotionInputRouter inputRouter;
        public UniformReplayRecorder replayRecorder;
        public UniformReplayController replayController;
        public UniformQuizController quiz;
        public UniformMotionNextTopicRouter nextTopic;
        public UniformTrialCoordinator coordinator;
        public UniformSweptHitDetector hitDetector;
        public UniformBallHandler ballHandler;
        public UniformMotionAudioHooks audioHooks;
        public UniformMotionHapticFeedback haptics;
        public UniformMotionXRModeSelector modeSelector;
        public UniformMotionDesktopInputSource desktopInput;
        public UniformLocomotion locomotion;
        public UniformHudFollower hudFollower;

        [Header("Player")]
        public Transform xrOrigin;
        public Transform cameraOffset;
        public Camera headCamera;
        public Transform leftController;
        public Transform rightController;
        public Transform desktopHoldAnchor;

        [Header("Measurement lane")]
        public UniformLaneRail rail;
        public UniformRulerInteractor ruler;
        public UniformTimeBreadcrumbs breadcrumbs;
        public UniformPredictionMarker learnerMarker;
        public UniformPredictionMarker correctReveal;
        public UniformGuidedLauncher launcher;
        public UniformLauncherSocket socket;
        public UniformBallPool ballPool;
        public UniformTargetPool targetPool;
        public Transform missBoundary;

        [Header("Levels")]
        public UniformMotionLevel01Controller level1;
        public UniformMotionLevel02Controller level2;
        public UniformMotionLevel03Controller level3;
        public GameObject[] levelRoots = new GameObject[3];

        [Header("World UI")]
        public UniformMotionHUD hud;
        public UniformPhysicsPanel physicsPanel;
        public UniformBriefingPanel briefingPanel;
        public UniformPredictionPanel predictionPanel;
        public UniformEvidencePanel evidencePanel;
        public UniformPositionTimeGraph graph;
        public UniformFailurePanel failurePanel;
        public UniformLevelCompletePanel levelCompletePanel;
        public UniformBriefingPanel topicCompletePanel;
        public UniformPausePanel pausePanel;
    }
}