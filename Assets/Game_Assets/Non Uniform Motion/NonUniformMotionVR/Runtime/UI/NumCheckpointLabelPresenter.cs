using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// Floating checkpoint cards above the rail. A card's number is filled in only from the sample recorded at its own
    /// checkpoint; before that it shows "? m/s". The trend subtitle is revealed after the ride from the recorded
    /// data. Cards fade to 35% once passed.
    /// </summary>
    public sealed class NumCheckpointLabelPresenter : MonoBehaviour
    {
        public NumMotionRecorder recorder;
        public NumTrackPath path;
        public NumCoasterController coaster;
        public NumPhysicsSettings physics;
        public NumCheckpointCard[] cards = new NumCheckpointCard[0];
        public NumTrackCheckpoint[] anchors = new NumTrackCheckpoint[0];
        public float cardHeight = 4.6f;
        [Tooltip("Cards keep about the same apparent size: scale = distance / referenceDistance (clamped).")]
        public float referenceDistance = 30f;
        public Vector2 scaleLimits = new Vector2(0.45f, 1.9f);
        public Transform viewer;
        public float lowTrackY = 8f;
        public float passedAlpha = 0.35f;
        public float fadeDelay = 2f;

        readonly List<NumCheckpointDefinition> active = new List<NumCheckpointDefinition>();

        public int ActiveCount => active.Count;

        void OnEnable() { if (recorder != null) recorder.CheckpointRecorded += OnRecorded; }
        void OnDisable() { if (recorder != null) recorder.CheckpointRecorded -= OnRecorded; }

        public NumCheckpointCard CardFor(string id)
        {
            foreach (var c in cards) if (c != null && c.gameObject.activeSelf && c.CheckpointId == id) return c;
            return null;
        }

        public void Configure(IList<NumCheckpointDefinition> defs)
        {
            active.Clear();
            for (int i = 0; i < cards.Length; i++)
            {
                var card = cards[i];
                if (card == null) continue;
                bool on = i < defs.Count;
                card.gameObject.SetActive(on);
                if (i < anchors.Length && anchors[i] != null) anchors[i].gameObject.SetActive(on);
                if (!on) continue;
                var d = defs[i];
                active.Add(d);
                card.CheckpointId = d.id;
                card.Distance = d.distance;
                card.PassedTime = -1f;
                card.BaseTitle = d.title;
                if (card.title != null) card.title.text = d.title;
                if (card.value != null) card.value.text = "? m/s";
                var f = path.Evaluate(d.distance);
                // low track gets a taller stem so its card stays above the cockpit line in the seat view
                card.HeightAboveRail = cardHeight + Mathf.Max(0f, lowTrackY - f.position.y) * 0.9f;
                card.transform.position = f.position + Vector3.up * card.HeightAboveRail;
                card.SetAccent(d.color);
                card.SetAlpha(1f);
                if (card.highlightGlow != null) card.highlightGlow.SetActive(false);
                if (i < anchors.Length && anchors[i] != null) anchors[i].Configure(path, d);
            }
        }

        void OnRecorded(NumCheckpointResult r)
        {
            var card = CardFor(r.checkpointId);
            if (card == null) return;
            if (card.value != null) card.value.text = NumAnswerEvaluator.FormatSpeed(r.Speed);
            card.PassedTime = Time.time;
        }

        /// <summary>After the ride: add "(Speed Decreases)" style subtitles computed from the recorded acceleration and
        /// mark the lowest / highest readings.</summary>
        public void RevealSubtitles()
        {
            var cps = recorder.CheckpointList;
            int min = NumVelocityAnalyzer.IndexOfMinSpeed(cps), max = NumVelocityAnalyzer.IndexOfMaxSpeed(cps);
            for (int i = 0; i < cps.Count; i++)
            {
                var card = CardFor(cps[i].checkpointId);
                if (card == null || card.title == null) continue;
                string sub;
                if (i == min && cps.Count > 2) sub = "(Lowest Speed)";
                else if (i == max && cps.Count > 2) sub = "(Highest Speed)";
                else
                {
                    // trend of the recorded speeds through the checkpoint's own track section
                    string sec = cps[i].sample.sectionId;
                    float v0 = -1f, v1 = -1f;
                    foreach (var s in recorder.Samples) if (s.sectionId == sec) { if (v0 < 0f) v0 = s.speed; v1 = s.speed; }
                    float band = physics != null ? physics.speedTolerance : 0.6f;
                    float dv = v0 < 0f ? 0f : v1 - v0;
                    sub = dv > band ? "(Speed Increases)" : dv < -band ? "(Speed Decreases)" : "(Speed About Constant)";
                }
                card.title.text = card.BaseTitle + "\n" + sub;
            }
        }

        public void Highlight(IEnumerable<string> ids)
        {
            foreach (var c in cards) if (c != null && c.highlightGlow != null) c.highlightGlow.SetActive(false);
            if (ids == null) return;
            foreach (var id in ids) { var c = CardFor(id); if (c != null && c.highlightGlow != null) c.highlightGlow.SetActive(true); }
        }

        /// <summary>Restores full opacity (evidence review).</summary>
        public void ShowAllOpaque() { foreach (var c in cards) if (c != null) { c.PassedTime = -1f; c.SetAlpha(1f); } }

        void LateUpdate()
        {
            var v = viewer != null ? viewer : (Camera.main != null ? Camera.main.transform : null);
            if (v == null) return;
            foreach (var c in cards)
            {
                if (c == null || !c.gameObject.activeSelf) continue;
                float s = Mathf.Clamp(Vector3.Distance(v.position, c.transform.position) / referenceDistance, scaleLimits.x, scaleLimits.y);
                c.transform.localScale = Vector3.one * s;
                c.FitStem();
            }
        }

        void Update()
        {
            foreach (var c in cards)
            {
                if (c == null || !c.gameObject.activeSelf || c.PassedTime < 0f) continue;
                float t = (Time.time - c.PassedTime - fadeDelay) / 1.2f;
                if (t <= 0f) continue;
                float a = Mathf.Lerp(1f, passedAlpha, Mathf.Clamp01(t));
                if (Mathf.Abs(a - c.Alpha) > 0.01f) c.SetAlpha(a);
            }
        }
    }
}