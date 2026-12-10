using TMPro;
using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>
    /// Console telemetry: CURRENT SPEED, TARGET SPEED, NET ACCELERATION, TIME REMAINING, stage, plain-language state,
    /// target-band meters, vertical-motion arrow, cruise streak and the Level 3 distance / offset / tilt rows.
    /// Text is rewritten only when the displayed string changes. Values come from the evaluator snapshot (unrounded) of the
    /// single authoritative simulation.
    /// </summary>
    [DefaultExecutionOrder(60)]
    public sealed class ArMissionHudPresenter : MonoBehaviour
    {
        [Header("Modules")]
        public TMP_Text speedTitle, speedValue, speedUnit;
        public TMP_Text targetTitle, targetValue, targetUnit;
        public TMP_Text accelTitle, accelValue, accelUnit, accelNote;
        public Transform accelIcon;
        public TMP_Text timeTitle, timeValue, timeUnit;
        [Header("Status")]
        public TMP_Text stageText;
        public TMP_Text stateText;
        public TMP_Text axisText;
        public TMP_Text streakText;
        public TMP_Text distanceText, offsetText, tiltText;
        public TMP_Text captionText;
        /// <summary>When not empty it replaces the stage name (LAUNCH, HOVER, CLIMB, ALERT ...).</summary>
        public string stageOverride = string.Empty;
        public TMP_Text motionCaption;
        [Header("Meters")]
        public ArTargetBandGraphic speedMeter;
        public ArTargetBandGraphic accelMeter;
        public TMP_Text[] speedMeterLabels = new TMP_Text[0];
        public TMP_Text meterCaption;
        public TMP_Text accelMeterCaption;
        [Header("Direction arrow")]
        public Transform arrow;
        public Renderer arrowRenderer;
        public Color highContrastValue = Color.white;
        public Color normalSpeed = new Color(1f, 0.85f, 0.2f);
        public Color normalAccel = new Color(1f, 0.85f, 0.2f);

        public ArRocketSimulationController simulation;
        public ArAccessibilitySettings settings;

        ArRocketMissionDefinition definition;
        ArRocketMissionVariant variant;
        float captionTimer;

        // last displayed strings (change detection avoids needless TMP rebuilds)
        string lSpeed, lAccel, lTime, lStage, lState, lStreak, lDistance, lOffset, lTilt;

        static void Set(TMP_Text t, ref string last, string s)
        {
            if (t == null || last == s) return;
            last = s;
            t.text = s;
        }

        static void SetStatic(TMP_Text t, string s) { if (t != null && t.text != s) t.text = s; }

        /// <summary>Configures titles, units, meter ranges and the axis arrow for the mission.</summary>
        public void Configure(ArRocketMissionDefinition def, ArRocketMissionVariant v)
        {
            definition = def; variant = v;
            bool landing = v.kind == ArMissionKind.Landing;
            stageOverride = string.Empty;
            SetStatic(speedTitle, "CURRENT SPEED");
            SetStatic(targetTitle, landing ? "TARGET SPEED" : "TARGET HEIGHT");
            SetStatic(accelTitle, "ACCELERATION");
            SetStatic(accelNote, landing ? "(downward)" : string.Empty);
            if (accelIcon != null) accelIcon.localRotation = landing ? Quaternion.Euler(0f, 0f, 180f) : Quaternion.identity;
            SetStatic(timeTitle, landing ? "TIME REMAINING" : (v.kind == ArMissionKind.Cruise ? "CLIMB TIME LEFT" : "BURN TIME LEFT"));
            SetStatic(speedUnit, "m/s"); SetStatic(targetUnit, landing ? "m/s" : "m"); SetStatic(accelUnit, "m/s²"); SetStatic(timeUnit, "s");
            SetStatic(targetValue, landing ? "+5" : ArFailureFeedbackFormatter.Num(v.targetHeight, "0"));
            SetStatic(axisText, landing ? "+s ↓ DOWN" : "+s ↑ UP");
            SetStatic(motionCaption, landing ? "Descending" : "Ascending");
            if (arrow != null) arrow.localRotation = landing ? Quaternion.Euler(0f, 0f, 180f) : Quaternion.identity;
            if (arrowRenderer != null) arrowRenderer.sharedMaterial = arrowRenderer.sharedMaterial;
            float max = (float)v.graphMaxSpeed;
            float bmin, bmax;
            if (landing) { bmin = (float)v.qualificationMin; bmax = (float)v.qualificationMax; }
            else { bmin = bmax = -1000f; }
            if (speedMeter != null) { speedMeter.neutralMode = !landing; speedMeter.SetRange(0f, max, bmin, bmax); }
            for (int i = 0; i < speedMeterLabels.Length; i++)
            {
                if (speedMeterLabels[i] == null) continue;
                float val = max * i / Mathf.Max(1, speedMeterLabels.Length - 1);
                SetStatic(speedMeterLabels[i], ArFailureFeedbackFormatter.Num(val, "0"));
            }
            SetStatic(meterCaption, "SPEED (m/s)");
            if (accelMeter != null)
            {
                accelMeter.neutralMode = !landing;
                if (landing) accelMeter.SetRange(-6f, 1f, (float)(v.targetAcceleration - v.averageAccelerationTolerance), (float)(v.targetAcceleration + v.averageAccelerationTolerance));
                else if (v.kind == ArMissionKind.Cruise) accelMeter.SetRange(-12f, 12f, -1000f, -1000f);
                else accelMeter.SetRange(-2f, 24f, -1000f, -1000f);
            }
            SetStatic(accelMeterCaption, v.kind == ArMissionKind.Acceleration ? "ACCELERATION (m/s²)  speeding up when positive"
                : v.kind == ArMissionKind.Cruise ? "ACCELERATION (m/s²)  0 means constant speed" : "NET PATH ACCELERATION  (target -5 m/s²)");
            if (streakText != null) streakText.gameObject.SetActive(false);
            if (distanceText != null) distanceText.gameObject.SetActive(true);
            if (offsetText != null) offsetText.gameObject.SetActive(landing);
            if (tiltText != null) tiltText.gameObject.SetActive(landing);
            lSpeed = lAccel = lTime = lStage = lState = lStreak = lDistance = lOffset = lTilt = null;
            ApplyAccessibility();
            RefreshNow();
        }

        public void ApplyAccessibility()
        {
            if (settings == null) return;
            Color sc = settings.highContrast ? highContrastValue : normalSpeed;
            if (speedValue != null) speedValue.color = sc;
            if (accelValue != null) accelValue.color = settings.highContrast ? highContrastValue : normalAccel;
            float scale = settings.largeText ? 1.18f : 1f;
            foreach (var t in new[] { speedValue, accelValue, timeValue, targetValue })
                if (t != null) t.transform.localScale = Vector3.one * scale;
        }

        public void ShowCaption(string text, float seconds = 2.2f)
        {
            if (captionText == null) return;
            if (settings != null && !settings.captions) return;
            captionText.text = text;
            captionTimer = seconds;
        }

        void LateUpdate()
        {
            if (captionTimer > 0f)
            {
                captionTimer -= Time.unscaledDeltaTime;
                if (captionTimer <= 0f && captionText != null) captionText.text = string.Empty;
            }
            RefreshNow();
        }

        /// <summary>Reads the evaluator snapshot and updates only what changed.</summary>
        public void RefreshNow()
        {
            if (simulation == null || variant == null || simulation.Evaluator == null) return;
            var snap = simulation.Evaluator.Snapshot;
            var cur = simulation.Current;
            double speed = cur.Speed;
            bool landing = variant.kind == ArMissionKind.Landing;
            Set(speedValue, ref lSpeed, landing ? ArFailureFeedbackFormatter.Signed(speed, "0.0") : ArFailureFeedbackFormatter.Num(speed));
            Set(accelValue, ref lAccel, ArFailureFeedbackFormatter.Signed(simulation.IsRunning || simulation.IsFinished ? cur.Acceleration : 0.0, "0.0"));
            double remaining = simulation.IsPrepared ? snap.TimeRemaining : variant.durationSeconds;
            if (!simulation.IsRunning && !simulation.IsFinished) remaining = variant.durationSeconds;
            Set(timeValue, ref lTime, ArFailureFeedbackFormatter.Num(remaining));
            string stage = string.IsNullOrEmpty(stageOverride) ? StageName(snap.Segment) : stageOverride;
            Set(stageText, ref lStage, stage);
            Set(stateText, ref lState, simulation.IsRunning ? ArFailureFeedbackFormatter.PlainState(cur.Acceleration) : (simulation.IsFinished ? "MISSION ENDED" : "READY"));
            // the live state, not the snapshot: after a launch is judged the rocket coasts on and its altitude keeps changing
            if (!landing) Set(distanceText, ref lDistance, "ALTITUDE  " + ArFailureFeedbackFormatter.Num(cur.Distance, "0") + " m");
            if (landing)
            {
                Set(distanceText, ref lDistance, "DISTANCE TO PAD  " + ArFailureFeedbackFormatter.Num(snap.DistanceToPad) + " m");
                Set(offsetText, ref lOffset, "PAD OFFSET  " + ArFailureFeedbackFormatter.Signed(snap.LateralOffset, "0.0") + " m");
                Set(tiltText, ref lTilt, "TILT  " + ArFailureFeedbackFormatter.Num(snap.TiltDegrees) + "°");
            }
            if (speedMeter != null) speedMeter.SetValue((float)speed);
            if (accelMeter != null) accelMeter.SetValue((float)cur.Acceleration);
        }

        static string StageName(ArMissionSegment s)
        {
            switch (s)
            {
                case ArMissionSegment.Ramp: return "LAUNCH";
                case ArMissionSegment.Cruise: return "CRUISE";
                case ArMissionSegment.Braking: return "BRAKING";
                case ArMissionSegment.FinalApproach: return "FINAL APPROACH";
                default: return "READY";
            }
        }
    }
}
