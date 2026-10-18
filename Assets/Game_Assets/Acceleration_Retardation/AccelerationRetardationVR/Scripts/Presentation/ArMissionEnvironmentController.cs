using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>
    /// Switches between the bright daytime launch yard (Levels 1-2) and the warm dusk landing field (Level 3). Between Level 2 and
    /// Level 3 it fades out, moves the whole station rig (player, console and world UI) to the landing-field seat, switches the
    /// lighting and fades back in. The player is never moved during active play.
    /// </summary>
    public sealed class ArMissionEnvironmentController : MonoBehaviour
    {
        [Serializable]
        public sealed class LightingMode
        {
            public Material skybox;
            public Color sunColor = Color.white;
            public float sunIntensity = 1.2f;
            public Vector3 sunEuler = new Vector3(50f, -30f, 0f);
            public Color ambientSky = new Color(0.6f, 0.7f, 0.9f);
            public Color ambientEquator = new Color(0.55f, 0.55f, 0.5f);
            public Color ambientGround = new Color(0.35f, 0.33f, 0.3f);
            public Color fogColor = new Color(0.75f, 0.82f, 0.92f);
            public float fogDensity = 0.0009f;
            public GameObject[] enableObjects = new GameObject[0];
        }

        public Light sun;
        public LightingMode dayMode = new LightingMode();
        public LightingMode duskMode = new LightingMode();
        /// <summary>Everything that moves with the learner: PlayerStation, ControlConsole, WorldUI.</summary>
        public Transform[] stationParts = new Transform[0];
        public Transform launchSeat;
        public Transform landingSeat;
        public ArScreenFader fader;
        public ArDesktopInputBridge desktop;
        public float launchPitch = 0f;
        public float landingPitch = -8f;
        public ArInstructionBoardPresenter board;

        public bool IsLandingMode { get; private set; }
        public bool IsTransitioning { get; private set; }
        public int TransitionCount { get; private set; }

        /// <summary>Applies lighting and station pose immediately (scene load, tests, builder).</summary>
        public void ApplyMode(bool landing, bool moveStation)
        {
            IsLandingMode = landing;
            ApplyLighting(landing ? duskMode : dayMode);
            if (moveStation) MoveStationTo(landing ? landingSeat : launchSeat);
            if (desktop != null) { desktop.startPitch = landing ? landingPitch : launchPitch; desktop.ResetLook(); }
            if (board != null) board.Place();
        }

        void ApplyLighting(LightingMode m)
        {
            if (m == null) return;
            if (m.skybox != null) RenderSettings.skybox = m.skybox;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = m.ambientSky;
            RenderSettings.ambientEquatorColor = m.ambientEquator;
            RenderSettings.ambientGroundColor = m.ambientGround;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = m.fogColor;
            RenderSettings.fogDensity = m.fogDensity;
            if (sun != null)
            {
                sun.color = m.sunColor; sun.intensity = m.sunIntensity;
                sun.transform.rotation = Quaternion.Euler(m.sunEuler);
            }
            var other = m == dayMode ? duskMode : dayMode;
            if (other != null) foreach (var o in other.enableObjects) if (o != null) o.SetActive(false);
            foreach (var o in m.enableObjects) if (o != null) o.SetActive(true);
            DynamicGI.UpdateEnvironment();
        }

        /// <summary>Moves the rigid station set so the player rig origin lands on the seat transform (position and yaw).</summary>
        public void MoveStationTo(Transform seat)
        {
            if (seat == null || stationParts.Length == 0) return;
            Transform reference = stationParts[0];
            Quaternion delta = Quaternion.Euler(0f, seat.eulerAngles.y - reference.eulerAngles.y, 0f);
            Vector3 pivot = reference.position;
            Vector3 shift = seat.position - reference.position;
            foreach (var p in stationParts)
            {
                if (p == null) continue;
                p.position = seat.position + delta * (p.position - pivot);
                p.rotation = delta * p.rotation;
            }
            if (shift.sqrMagnitude < 0f) return;
        }

        /// <summary>Fades out, relocates the station and lighting, fades back in. Never runs during active play.</summary>
        public IEnumerator Transition(bool landing, Action onDone)
        {
            if (IsLandingMode == landing) { if (onDone != null) onDone(); yield break; }
            IsTransitioning = true;
            if (fader != null) yield return fader.FadeTo(1f);
            ApplyMode(landing, true);
            TransitionCount++;
            if (fader != null) yield return fader.FadeTo(0f);
            IsTransitioning = false;
            if (onDone != null) onDone();
        }
    }
}
