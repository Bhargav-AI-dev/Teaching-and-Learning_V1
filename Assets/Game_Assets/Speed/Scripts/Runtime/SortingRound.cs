// SortingRound: plays every level. Setup: the player picks one belt speed from the level's buttons (L1 1-5, L2 5-25,
// L3 10-50; belt speed = number / 10 m/s) -> START -> 3-2-1 -> the belt(s) run at that speed -> grab boxes and put
// them in the bin (L1 COLLECT bin, L2 blue/red, L3 four colours) until the goal (5 / 8 / 12). A box that runs off the
// belt end or is dropped on the floor costs one of 5 lives; 0 lives = retry. Wrong-colour bins do not count.
using System.Collections.Generic;
using TeachingAndLearning.StudentData;
using UnityEngine;

namespace SpeedParcelSort
{
    public class SortingRound : MonoBehaviour
    {
        public GameManager gm;

        public bool IsRunning { get { return running; } }
        public bool IsSetup { get { return setup; } }
        public ScoreLedger Ledger { get { return ledger; } }
        public LevelConfig Config { get { return cfg; } }
        public LevelSpec Spec { get { return spec; } }
        public float Speed { get { return speed; } }
        public RoundOutcome LastOutcome { get; private set; }
        public double Elapsed { get { return elapsed; } }
        public int LivesLeft { get { return spec == null ? 0 : LevelRules.LivesLeft(spec, ledger); } }

        public const double RoundPrefillFrom = 2.5;   // first boxes start beyond the grab zone so GO is fair

        readonly ScoreLedger ledger = new ScoreLedger();
        readonly List<ConveyorBelt> belts = new List<ConveyorBelt>(2);
        LevelConfig cfg;
        LevelSpec spec;
        float speed;
        int lastBeep;
        int missedCount, droppedCount;
        bool runLogged;
        bool setup, counting, running;
        double startTime, elapsed;
        float countdownT;

        public void Setup(LevelConfig c)
        {
            cfg = c;
            spec = gm.SpecFor(c.level);
            missedCount = droppedCount = 0;
            ledger.Reset();
            setup = true; counting = false; running = false;
            elapsed = 0;
            LastOutcome = RoundOutcome.Running;
            belts.Clear();
            if (c.level == 1) belts.Add(gm.beltCenter); else { belts.Add(gm.beltLeft); belts.Add(gm.beltRight); }
            var speeds = LevelRules.SpeedsMps(c.level);
            speed = (float)speeds[0];
            gm.speedPanel.Configure(LevelRules.SpeedLabels(c.level), speeds);
            gm.spawner.Configure(c, gm.beltCenter, gm.beltLeft, gm.beltRight, (int)(System.DateTime.Now.Ticks % 100000));
            foreach (var b in belts)
            {
                b.silentParcels = false;
                b.spawnEnabled = true;
                b.isLocked = false;
                b.SetRunning(false);
                b.SetSpeed(speed);
                b.Prefill(RoundPrefillFrom);
                b.SetRailPulse(true);
            }
            if (gm.startButton) { gm.startButton.lit = true; gm.startButton.glow = true; }
            gm.guide.Say("Collect " + spec.goal + " boxes. " + spec.lives + " lives.");
            if (gm.Logger != null)
            {
                gm.Logger.LevelStarted();
                // The plan's tip is on the level header from the start.
                if (gm.TipFor(cfg.level).Length > 0) gm.Logger.HintShown(false, gm.TipFor(cfg.level));
            }
            RefreshUI();
        }

        string Label(int i) { var l = LevelRules.SpeedLabels(cfg.level); return l[Mathf.Clamp(i, 0, l.Length - 1)].ToString(); }

        public void OnSpeed(float v)
        {
            if (!setup) return;
            if (gm.Logger != null && Mathf.Abs(v - speed) > 1e-4f) gm.Logger.Edited();
            speed = v;
            foreach (var b in belts) { b.SetSpeed(v); b.Prefill(RoundPrefillFrom); }
            RefreshUI();
        }

        public void SelectBelt(int i) { }
        public void ToggleBelt() { }

        void RefreshUI()
        {
            gm.speedPanel.Show(speed, false, !setup);
            RefreshScore();
        }

        void RefreshScore()
        {
            int lives = LivesLeft;
            gm.score.ShowLives(ledger, spec.goal, lives, spec.lives);
            gm.timer.Message("LIVES", lives + " / " + spec.lives, "Collect " + spec.goal + " boxes");
        }

        public void BeginCountdown()
        {
            setup = false;
            counting = true;
            countdownT = 3f;
            lastBeep = 4;
            foreach (var b in belts) { b.isLocked = true; b.SetRailPulse(false); }
            if (gm.startButton) { gm.startButton.lit = false; gm.startButton.glow = false; }
            if (gm.countdownText) { gm.countdownText.gameObject.SetActive(true); gm.countdownText.text = "3"; }
            gm.guide.Say(SpeedMath.Mps(speed) + " m/s");
            RefreshUI();
        }

        public void Run()
        {
            counting = false;
            running = true;
            runLogged = false;
            startTime = Time.timeAsDouble;
            foreach (var b in belts) b.SetRunning(true);
            gm.guide.Say("GO!");
        }

        void Update()
        {
            if (counting)
            {
                countdownT -= Time.deltaTime;
                int n = Mathf.CeilToInt(countdownT);
                if (n < lastBeep && n >= 1)
                {
                    lastBeep = n;
                    if (gm.countdownText) gm.countdownText.text = n.ToString();
                    if (AudioService.Instance) AudioService.UI(AudioService.Instance.countdown);
                }
                if (countdownT <= 0f)
                {
                    counting = false;
                    if (gm.countdownText) gm.countdownText.text = "GO!";
                    if (AudioService.Instance) AudioService.UI(AudioService.Instance.go);
                    Invoke("HideCountdown", 0.7f);
                    gm.Flow.Fire(FlowEvent.CountdownDone);
                }
                return;
            }
            if (!running) return;
            elapsed = Time.timeAsDouble - startTime;
            var o = LevelRules.Evaluate(spec, ledger);
            if (o != RoundOutcome.Running) Finish(o);
        }

        void HideCountdown() { if (gm.countdownText) gm.countdownText.gameObject.SetActive(false); }

        public void OnBin(SortBin bin, Parcel p)
        {
            if (!running || p.counted) return;
            Vector3 at = bin.mouth ? bin.mouth.position : bin.transform.position + Vector3.up;
            int hand = p.lastHand;
            if (bin.Accepts(p.color))
            {
                var a = ledger.RegisterCorrect(p.originSpeed, p.originBelt == gm.beltRight ? 1 : 0);
                p.Resolve(ParcelState.Sorted, 0.6f);
                Color c = gm.theme.Parcel(p.color);
                bin.Flash(c);
                if (FeedbackFX.Instance) FeedbackFX.Instance.Sparks(at, c, 30);
                string txt = (ledger.Correct + " / " + spec.goal) + "\n+" + (a.basePoints + a.speedBonus + a.combo);
                if (FeedbackFX.Instance) FeedbackFX.Instance.Float(txt, at + Vector3.up * 0.25f, new Color(0.5f, 1f, 0.6f));
                if (AudioService.Instance) AudioService.At(AudioService.Instance.chime, at, 1f);
                HapticsService.Pulse(hand, HapticsService.CorrectAmp, HapticsService.CorrectDur);
            }
            else
            {
                ledger.RegisterWrong();
                p.Resolve(ParcelState.WrongBin, 0.6f);
                bin.Flash(new Color(1f, 0.1f, 0.1f));
                if (FeedbackFX.Instance) FeedbackFX.Instance.Float("Wrong Color!", at + Vector3.up * 0.25f, new Color(1f, 0.35f, 0.3f));
                if (AudioService.Instance) AudioService.At(AudioService.Instance.buzz, at, 1f);
                HapticsService.Double(this, hand, HapticsService.WrongAmp, HapticsService.WrongDur);
            }
            RefreshScore();
        }

        void LoseLife(Vector3 at, string why)
        {
            ledger.RegisterMissed();
            if (FeedbackFX.Instance) FeedbackFX.Instance.Float(why + "\n-1 LIFE", at, new Color(1f, 0.45f, 0.3f));
            if (AudioService.Instance) AudioService.At(AudioService.Instance.missed, at, 0.9f);
            HapticsService.Both(HapticsService.MissedAmp, HapticsService.MissedDur);
            RefreshScore();
        }

        public void OnMissed(Parcel p, ConveyorBelt belt)
        {
            if (!running) return;
            missedCount++;
            LoseLife(belt.transform.TransformPoint(0f, 1.15f, 0.3f), "MISSED");
        }

        public void OnDropped(Parcel p)
        {
            p.Resolve(ParcelState.Dropped, 0.3f);
            if (!running) return;
            droppedCount++;
            LoseLife(p.transform.position + Vector3.up * 0.4f, "DROPPED");
        }

        void Finish(RoundOutcome o)
        {
            running = false;
            LastOutcome = o;
            foreach (var b in belts) b.SetRunning(false);
            bool passed = LevelRules.Passed(spec, ledger);
            int lives = LivesLeft;
            int stars = StarRating.FromLives(passed, lives);
            LogRun(passed, "out_of_lives");
            if (passed) gm.Unlock(cfg.level + 1);
            gm.RecordBest(cfg.level, ledger.Score, stars);
            gm.Flow.LastLevelPassed = passed;
            gm.Flow.Fire(FlowEvent.RoundOver);

            string stats =
                (passed ? "You collected " + ledger.Correct + " boxes" : "Out of lives - collected " + ledger.Correct + " of " + spec.goal) +
                "   \u2022   Lives left <b>" + lives + " / " + spec.lives + "</b>   \u2022   Score <b>" + ledger.Score + "</b>\n" +
                "Your speed: <b>" + SpeedMath.Mps(speed) + " m/s</b>   \u2022   2 m took " + SpeedMath.Sec(SpeedMath.TravelTime(2, speed)) + " s   \u2022   catch window (" + SpeedMath.Metres(SpeedMath.GrabZoneLength) + " m) " + SpeedMath.Sec(SpeedMath.CatchWindow(SpeedMath.GrabZoneLength, speed)) + " s\n" +
                "Time " + elapsed.ToString("0") + " s   \u2022   Wrong bin " + ledger.Wrong + "   \u2022   Best streak " + ledger.BestStreak;
            string heading = passed ? "LEVEL " + cfg.level + " COMPLETE!" : "LEVEL " + cfg.level + " - TRY AGAIN";
            gm.ShowResults(heading, stars, stats, new[] { speed }, LevelRules.SpeedsMps(cfg.level), passed, cfg.level == 3 ? "FINISH" : "NEXT LEVEL");
            if (AudioService.Instance) AudioService.UI(passed ? AudioService.Instance.fanfare : AudioService.Instance.buzz);
        }

        /// <summary>Logs a run the student is leaving (restart, menu, quit) as restarted.</summary>
        public void LogLeft() { if (running) LogRun(false, "restarted"); }

        void LogRun(bool passed, string reason)
        {
            if (runLogged || gm.Logger == null || cfg == null || spec == null) return;
            runLogged = true;
            gm.Logger.Attempt(cfg.level - 1, "", passed, reason, gm.TipFor(cfg.level).Length > 0,
                new NamedValue("speed", Mathf.Round(speed * 100f) / 100f), new NamedValue("goal", spec.goal), new NamedValue("lives", spec.lives),
                new NamedValue("collected", ledger.Correct), new NamedValue("wrongBin", ledger.Wrong),
                new NamedValue("missed", missedCount), new NamedValue("dropped", droppedCount),
                new NamedValue("livesLeft", LivesLeft), new NamedValue("seconds", Mathf.Round((float)elapsed * 10f) / 10f),
                new NamedValue("stars", StarRating.FromLives(passed, LivesLeft)), new NamedValue("score", ledger.Score));
        }

        public void End()
        {
            LogLeft();
            setup = counting = running = false;
            CancelInvoke();
            if (gm.countdownText) gm.countdownText.gameObject.SetActive(false);
            foreach (var b in new[] { gm.beltCenter, gm.beltLeft, gm.beltRight })
            {
                if (!b) continue;
                b.SetRunning(false);
                b.SetRailPulse(false);
                b.isLocked = false;
                b.Clear();
            }
        }
    }
}