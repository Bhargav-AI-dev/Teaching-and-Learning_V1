using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>
    /// Shows the launch rocket (Levels 1-2) or the landing first stage (Level 3) at the position of the authoritative simulation,
    /// interpolated between fixed states. It never feeds anything back into the physics. The climb is drawn to one scale
    /// (metresToWorldUnits), so the speeding up and slowing down on screen match the HUD and the graph, overshoots included.
    /// </summary>
    [DefaultExecutionOrder(40)]
    public sealed class ArRocketView : MonoBehaviour
    {
        public ArRocketSimulationController simulation;
        public GameObject launchRocket;
        public GameObject landingRocket;
        public Transform launchPadAnchor;
        public Transform landingPadAnchor;
        /// <summary>Degrees of visual lean per m/s of lateral velocity (matches the evaluator's tilt model).</summary>
        public float visualTiltPerMetrePerSecond = 3f;

        ArRocketMissionVariant variant;
        bool landing;
        bool manual;

        /// <summary>When true the flow positions the rocket itself (falling back after a miss); the simulation no longer drives it.</summary>
        public bool Manual { get { return manual; } }

        public void SetManual(bool on) { manual = on; }

        /// <summary>Places the active rocket directly (only meaningful in manual mode).</summary>
        public void SetManualPosition(Vector3 p)
        {
            var r = ActiveRocket;
            if (r != null) r.transform.position = p;
        }

        public void SetRocketVisible(bool visible)
        {
            var r = ActiveRocket;
            if (r != null && r.activeSelf != visible) r.SetActive(visible);
        }

        /// <summary>World position of the active rocket (zero when none).</summary>
        public Vector3 RocketPosition { get { var r = ActiveRocket; return r != null ? r.transform.position : Vector3.zero; } }

        public bool IsLanding { get { return landing; } }
        public GameObject ActiveRocket { get { return landing ? landingRocket : launchRocket; } }

        /// <summary>Selects which rocket is visible and places it at the start state.</summary>
        public void Bind(ArRocketMissionVariant v)
        {
            variant = v;
            manual = false;
            landing = v.kind == ArMissionKind.Landing;
            if (launchRocket != null) launchRocket.SetActive(!landing);
            if (landingRocket != null) landingRocket.SetActive(landing);
            ApplyPose(true);
        }

        /// <summary>World position where the simulation origin (pad contact) lies for the current mission.</summary>
        public Vector3 Origin
        {
            get
            {
                var a = landing ? landingPadAnchor : launchPadAnchor;
                return a != null ? a.position : Vector3.zero;
            }
        }

        /// <summary>Pad contact point for a launch (false) or landing (true) mission.</summary>
        public Vector3 OriginFor(bool landingMode)
        {
            var a = landingMode ? landingPadAnchor : launchPadAnchor;
            return a != null ? a.position : Vector3.zero;
        }

        void LateUpdate() { ApplyPose(false); }

        void ApplyPose(bool initial)
        {
            if (simulation == null || variant == null || !simulation.IsPrepared || manual) return;
            var rocket = ActiveRocket;
            if (rocket == null) return;
            Vector3 p = initial ? ArRocketSimulationController.WorldPosition(variant, simulation.Origin, 0.0, variant.kind == ArMissionKind.Landing ? variant.startLateralOffset : 0.0)
                                : simulation.InterpolatedPosition();
            rocket.transform.position = p;
            if (landing)
            {
                float lean = (float)(simulation.Alignment.LateralVelocity * visualTiltPerMetrePerSecond);
                rocket.transform.rotation = Quaternion.Euler(0f, 0f, -lean);
            }
        }
    }
}
