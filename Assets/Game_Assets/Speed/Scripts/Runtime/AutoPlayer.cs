// AutoPlayer: a bot that drives the desktop mouse hand (virtual mode) through the whole game: tutorial, then each
// level (pick the slowest speed, START, grab boxes and drop them in the right bin until the goal). Used by validation
// V-15 and the PlayMode tests; it only uses the same public paths a player uses (buttons, grab, release).
using System.Collections;
using UnityEngine;

namespace SpeedParcelSort
{
    public class AutoPlayer : MonoBehaviour
    {
        public GameManager gm;
        public MouseHandInput hand;
        public bool playOnStart;
        public float maxSeconds = 300f;
        public int speedIndex;
        public bool Done { get; private set; }
        public string Log { get; private set; } = "";
        public int Sorted { get; private set; }
        public FlowState Reached { get; private set; }

        float started;

        void Start() { if (playOnStart) Begin(); }

        public void Begin()
        {
            started = Time.time;
            Done = false;
            hand.SetVirtual(true);
            StartCoroutine(Play());
        }

        void Note(string s) { Log += "[" + (Time.time - started).ToString("0.0") + "s] " + s + "\n"; }
        bool TimeUp { get { return Time.time - started > maxSeconds; } }

        IEnumerator WaitState(FlowState s, float timeout = 60f)
        {
            float t = 0f;
            while (gm.Flow.State != s && t < timeout && !TimeUp) { t += Time.deltaTime; yield return null; }
            if (gm.Flow.State == s) Reached = s;
        }

        IEnumerator Press(PressableButton b)
        {
            yield return new WaitForSeconds(0.25f);
            if (b) { hand.PressButton(b); Note("press " + b.name + " in " + gm.Flow.State); }
            yield return null;
        }

        IEnumerator MoveTo(Vector3 p, float timeout = 1.5f)
        {
            hand.MoveTo(p);
            float t = 0f;
            while (!hand.AtTarget(0.04f) && t < timeout) { t += Time.deltaTime; yield return null; }
        }

        IEnumerator Play()
        {
            yield return WaitState(GameFlow.Setup(1), 10f);

            for (int lv = 1; lv <= 3 && !TimeUp; lv++)
            {
                yield return PlayLevel(lv);
                yield return WaitState(GameFlow.Results(lv), 120f);
                Note("L" + lv + " " + gm.sorting.LastOutcome + " collected " + gm.sorting.Ledger.Correct + " lives left " + gm.sorting.LivesLeft + " score " + gm.sorting.Ledger.Score);
                yield return new WaitForSeconds(0.5f);
                if (gm.Flow.LastLevelPassed) yield return Press(gm.results.next);
                else if (lv < 3) { Note("L" + lv + " not passed, unlocking the next level for the run"); gm.Unlock(lv + 1); gm.Flow.Fire(FlowEvent.Menu); yield return null; gm.Flow.Fire(lv == 1 ? FlowEvent.SelectLevel2 : FlowEvent.SelectLevel3); }
            }
            yield return WaitState(FlowState.FinalQuiz, 5f);
            while (gm.Flow.State == FlowState.FinalQuiz && !TimeUp)
            {
                if (gm.quiz.AnswersOpen && gm.quiz.Current != null)
                {
                    int idx = SpeedMath.SpeedIndex(gm.quiz.Current.answer);
                    yield return Press(gm.questions.answers[idx]);
                }
                yield return null;
            }
            Note("quiz " + gm.quiz.Correct + " / " + FinalQuiz.Count);
            yield return WaitState(FlowState.FinalResults, 3f);
            Note("final state " + gm.Flow.State);
            hand.SetVirtual(false);
            Done = true;
        }

        IEnumerator PlayLevel(int lv)
        {
            yield return WaitState(GameFlow.Setup(lv), 10f);
            yield return Press(gm.speedPanel.buttons[Mathf.Clamp(speedIndex, 0, 4)]);
            yield return Press(gm.startButton);
            yield return WaitState(GameFlow.Run(lv), 6f);
            Note("run L" + lv + " at " + gm.sorting.Speed + " m/s");
            while (gm.Flow.State == GameFlow.Run(lv) && !TimeUp)
            {
                Parcel target = PickTarget();
                if (target == null) { hand.MoveTo(new Vector3(0f, 1.15f, 1.3f)); yield return null; continue; }
                float lead = target.belt ? target.belt.speed * 0.12f : 0f;
                yield return MoveTo(target.transform.position + Vector3.up * 0.10f + Vector3.back * lead, 0.6f);
                if (!hand.TryGrab()) { yield return null; continue; }
                SortBin bin = BinFor(target.color);
                if (bin == null) { hand.ReleaseHeld(); continue; }
                yield return MoveTo(bin.mouth.position + Vector3.up * 0.20f, 1.2f);
                yield return new WaitForSeconds(0.12f);
                hand.ReleaseHeld();
                Sorted++;
                yield return new WaitForSeconds(0.35f);
            }
        }

        Parcel PickTarget()
        {
            Parcel best = null;
            float bestT = float.MaxValue;
            foreach (var b in new[] { gm.beltCenter, gm.beltLeft, gm.beltRight })
            {
                if (!b || !b.isActiveAndEnabled) continue;
                for (int i = 0; i < b.parcels.Count; i++)
                {
                    var p = b.parcels[i];
                    float z = b.LocalZ(p);
                    if (z > BeltKinematics.GrabZoneMax - 0.05f || z < BeltKinematics.GrabZoneMin + 0.15f) continue;
                    float t = b.TimeToEnd(p);
                    if (t < bestT) { bestT = t; best = p; }
                }
            }
            return best;
        }

        SortBin BinFor(ParcelColor c)
        {
            var cfg = gm.sorting.Config;
            GameObject root = cfg == null || cfg.level == 1 ? gm.director.binsLevel1 : (cfg.level == 3 && !cfg.level3TwoBinMode ? gm.director.binsLevel3 : gm.director.binsLevel2);
            foreach (var b in root.GetComponentsInChildren<SortBin>()) if (b.Accepts(c)) return b;
            return null;
        }
    }
}