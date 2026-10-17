using System;
using TMPro;
using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>
    /// Plays a recorded attempt with two pooled transparent ghost trains, velocity arrows, live separation and a
    /// marked causal moment (failure) or the decisive moment plus formula (success). Live motors are never touched.
    /// </summary>
    public sealed class VelocityGhostReplayController : MonoBehaviour
    {
        [SerializeField] VelocityTuningProfile tuning;
        [SerializeField] Transform ghostA;
        [SerializeField] Transform ghostB;
        [SerializeField] Transform arrowA;
        [SerializeField] Transform arrowB;
        [SerializeField] Transform causalMarker;
        [SerializeField] GameObject overlayRoot;
        [SerializeField] TMP_Text titleText;
        [SerializeField] TMP_Text infoText;
        [SerializeField] TMP_Text separationText;
        [SerializeField] TMP_Text formulaText;
        [SerializeField] VelocityUIButton skipButton;
        [SerializeField] float arrowHeight = 1.6f;
        [SerializeField] float arrowLengthMultiplier = 1f;

        VelocityReplayRecorder recorder;
        VelocityLevelRoot root;
        Action onFinished;
        float playTime, endTime, causalTime, holdTimer;
        int cursor;
        bool playing, failureMode;
        VelocityTrainId causalTrain;

        public bool IsPlaying => playing;
        public float PlayTime => playing ? playTime : 0f;
        public Vector3 GhostAPosition => ghostA != null ? ghostA.position : Vector3.zero;
        public Vector3 GhostBPosition => ghostB != null ? ghostB.position : Vector3.zero;

        void OnEnable() { if (skipButton != null) skipButton.Pressed += Finish; }
        void OnDisable() { if (skipButton != null) skipButton.Pressed -= Finish; }

        void Awake() { SetVisible(false); }

        public void PlayFailure(VelocityReplayRecorder source, VelocityLevelRoot levelRoot, VelocityFailureReport report, Action finished)
        {
            failureMode = true;
            causalTrain = report.Train;
            float start = Mathf.Max(0f, report.CausalTime - 14f);
            Begin(source, levelRoot, start, report.CausalTime + 0.4f, report.CausalTime, finished);
            if (titleText != null) titleText.text = "WATCH ATTEMPT";
            if (formulaText != null) formulaText.text = report.Message;
        }

        public void PlaySuccess(VelocityReplayRecorder source, VelocityLevelRoot levelRoot, VelocitySuccessReport report, string formula, Action finished)
        {
            failureMode = false;
            float lead = tuning != null ? tuning.successReplayLeadIn : 5f;
            Begin(source, levelRoot, Mathf.Max(0f, report.DecisiveTime - lead), report.DecisiveTime + 3f, report.DecisiveTime, finished);
            if (titleText != null) titleText.text = "REPLAY SUCCESS";
            if (formulaText != null) formulaText.text = formula;
        }

        void Begin(VelocityReplayRecorder source, VelocityLevelRoot levelRoot, float start, float end, float causal, Action finished)
        {
            recorder = source;
            root = levelRoot;
            onFinished = finished;
            causalTime = causal;
            playTime = start;
            endTime = Mathf.Min(end, source != null ? source.Duration : 0f);
            holdTimer = 0f;
            cursor = 0;
            playing = true;
            SetVisible(true);
            if (recorder == null || recorder.Count < 2 || root == null || endTime <= playTime) { holdTimer = 0.8f; return; }
            Apply();
        }

        void LateUpdate()
        {
            if (!playing) return;
            float dt = Time.unscaledDeltaTime;
            if (holdTimer > 0f)
            {
                holdTimer -= dt;
                if (holdTimer <= 0f) Finish();
                return;
            }
            float speed = tuning != null ? tuning.replayPlaybackSpeed : 1.5f;
            if (failureMode && Mathf.Abs(playTime - causalTime) < 1.5f) speed *= 0.4f;
            playTime += dt * speed;
            if (playTime >= endTime)
            {
                playTime = endTime;
                Apply();
                holdTimer = 1.5f;
                return;
            }
            Apply();
        }

        void Apply()
        {
            if (recorder == null || recorder.Count == 0 || root == null) return;
            int last = recorder.Count - 1;
            while (cursor < last - 1 && recorder.Get(cursor + 1).time <= playTime) cursor++;
            var s0 = recorder.Get(cursor);
            var s1 = recorder.Get(Mathf.Min(cursor + 1, last));
            float u = s1.time > s0.time ? Mathf.Clamp01((playTime - s0.time) / (s1.time - s0.time)) : 0f;
            var railA = root.Rail(s0.railA);
            var railB = root.Rail(s0.railB);
            float dA = Mathf.Lerp(s0.distanceA, s1.distanceA, u);
            float dB = Mathf.Lerp(s0.distanceB, s1.distanceB, u);
            float vA = Mathf.Lerp(s0.SignedVelocityA, s1.SignedVelocityA, u);
            float vB = Mathf.Lerp(s0.SignedVelocityB, s1.SignedVelocityB, u);
            Place(ghostA, arrowA, railA, dA, s0.directionA, Mathf.Abs(vA));
            Place(ghostB, arrowB, railB, dB, s0.directionB, Mathf.Abs(vB));

            if (infoText != null) infoText.SetText("t = {0:1} s     v(A) = {1:1} m/s     v(B) = {2:1} m/s", playTime, vA, vB);
            if (separationText != null && railA != null && ghostA != null && ghostB != null)
                separationText.SetText("separation between centres: {0:1} m", (ghostB.position - ghostA.position).magnitude / railA.WorldUnitsPerMetre);

            if (causalMarker != null)
            {
                bool show = failureMode && Mathf.Abs(playTime - causalTime) < 1.5f && Mathf.Repeat(Time.unscaledTime, 0.5f) < 0.3f;
                if (causalMarker.gameObject.activeSelf != show) causalMarker.gameObject.SetActive(show);
                if (show) causalMarker.position = (causalTrain == VelocityTrainId.A ? ghostA : ghostB).position + Vector3.up * 0.4f;
            }
        }

        void Place(Transform ghost, Transform arrow, VelocityRailPath rail, float distance, int direction, float speed)
        {
            if (ghost == null || rail == null) return;
            ghost.SetPositionAndRotation(rail.EvaluatePosition(distance), rail.EvaluateRotation(direction));
            if (arrow == null) return;
            arrow.position = ghost.position + Vector3.up * arrowHeight;
            arrow.rotation = Quaternion.LookRotation(rail.PositiveDirection * (direction < 0 ? -1f : 1f), Vector3.up);
            float max = tuning != null ? tuning.maximumSpeed : 8f;
            var s = arrow.localScale;
            s.z = Mathf.Lerp(0.4f, 2.4f, Mathf.Clamp01(speed / max)) * arrowLengthMultiplier;
            arrow.localScale = s;
        }

        void SetVisible(bool visible)
        {
            if (ghostA != null) ghostA.gameObject.SetActive(visible);
            if (ghostB != null) ghostB.gameObject.SetActive(visible);
            if (arrowA != null) arrowA.gameObject.SetActive(visible);
            if (arrowB != null) arrowB.gameObject.SetActive(visible);
            if (overlayRoot != null) overlayRoot.SetActive(visible);
            if (causalMarker != null) causalMarker.gameObject.SetActive(false);
        }

        /// <summary>Ends playback now and returns control to the popup that started it.</summary>
        public void Finish()
        {
            if (!playing) return;
            playing = false;
            SetVisible(false);
            var callback = onFinished;
            onFinished = null;
            callback?.Invoke();
        }

        public void Stop()
        {
            playing = false;
            onFinished = null;
            SetVisible(false);
        }
    }
}