using TMPro;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// The optional continuous evidence replay: a glowing ghost crosses the whole bridge in the level's 15 motion
    /// seconds without repair pauses, dropping a tick at every equal-time boundary so the unequal spacing shows.
    /// The player stays where they are. It uses its own clock and never touches score, lives or the lesson clock.
    /// </summary>
    public sealed class SkyBridgeReplayController : MonoBehaviour
    {
        public Transform laneOrigin;
        public Transform ghost;
        public Transform[] ticks = new Transform[7];
        public TMP_Text[] tickLabels = new TMP_Text[7];

        readonly SkyBridgeManualClock clock = new SkyBridgeManualClock();
        SkyBridgeMotionModel model;
        int nextTick;

        public bool Playing { get; private set; }
        public double Time => clock.Time;

        public void Play(SkyBridgeMotionModel motion)
        {
            model = motion;
            clock.Time = 0;
            clock.Running = true;
            Playing = true;
            nextTick = 0;
            HideTicks();
            if (ghost != null) ghost.gameObject.SetActive(true);
            DropTick();
            Place();
        }

        public void Tick(float dt)
        {
            if (!Playing || dt <= 0f) return;
            clock.Advance(dt);
            if (clock.Time >= model.TotalTime) clock.Time = model.TotalTime;
            while (nextTick <= model.Count && clock.Time >= (nextTick < model.Count ? model[nextTick].tStart : model.TotalTime) - 1e-9) DropTick();
            Place();
            if (clock.Time >= model.TotalTime) { Playing = false; clock.Running = false; }
        }

        public void Stop()
        {
            Playing = false;
            if (ghost != null) ghost.gameObject.SetActive(false);
            HideTicks();
        }

        void Place()
        {
            if (ghost != null) ghost.position = laneOrigin.TransformPoint(new Vector3(0f, 0.5f, (float)model.PositionAt(clock.Time)));
        }

        void DropTick()
        {
            int i = nextTick;
            nextTick++;
            if (i >= ticks.Length || ticks[i] == null) return;
            double t = i < model.Count ? model[i].tStart : model.TotalTime;
            double x = model.PositionAt(t);
            ticks[i].gameObject.SetActive(true);
            ticks[i].position = laneOrigin.TransformPoint(new Vector3(-1.25f, 0.02f, (float)x));
            if (i < tickLabels.Length && tickLabels[i] != null) tickLabels[i].text = "t = " + SkyBridgeMath.Format(t) + " s\nx = " + SkyBridgeMath.Format(x) + " m";
        }

        void HideTicks()
        {
            foreach (var t in ticks) if (t != null) t.gameObject.SetActive(false);
        }
    }
}
