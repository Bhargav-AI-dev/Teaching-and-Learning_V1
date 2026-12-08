// GameFlow: the pure state machine. Boot goes straight to Level 1 (no intro); MENU opens the level-select panel. For each level: Setup (pick a speed) -> Countdown -> Run
// (collect boxes) -> Results -> next level ... -> Final. RETRY returns to the level's Setup, MENU to Welcome.
using System;

namespace SpeedParcelSort
{
    public enum FlowState
    {
        Boot, Welcome, Tutorial,
        L1Setup, L1Countdown, L1Run, L1Results,
        L2Setup, L2Countdown, L2Run, L2Results,
        L3Setup, L3Countdown, L3Run, L3Results,
        FinalResults,
        FinalQuiz
    }

    public enum FlowEvent { Booted, StartTutorial, Skip, TutorialDone, Start, CountdownDone, RoundOver, Next, Retry, Menu, SelectLevel1, SelectLevel2, SelectLevel3, QuizDone }

    public sealed class GameFlow
    {
        public FlowState State { get; private set; }
        public int Unlocked { get; private set; } = 1;
        public bool LastLevelPassed { get; set; }
        /// <summary>The level Booted opens (1-3, at most Unlocked); the plan's start level.</summary>
        public int BootLevel { get; set; } = 1;
        public event Action<FlowState, FlowState> Changed;

        public GameFlow(int unlocked = 1) { Unlocked = Math.Max(1, Math.Min(3, unlocked)); State = FlowState.Boot; }

        public static int LevelOf(FlowState s)
        {
            if (s >= FlowState.L1Setup && s <= FlowState.L1Results) return 1;
            if (s >= FlowState.L2Setup && s <= FlowState.L2Results) return 2;
            if (s >= FlowState.L3Setup && s <= FlowState.L3Results) return 3;
            return 0;
        }

        /// <summary>0 setup, 1 countdown, 2 run, 3 results (or -1 outside a level).</summary>
        public static int PhaseOf(FlowState s)
        {
            int lv = LevelOf(s);
            return lv == 0 ? -1 : (int)s - (int)Setup(lv);
        }

        public static FlowState Setup(int level) { return (FlowState)((int)FlowState.L1Setup + (level - 1) * 4); }
        public static FlowState Countdown(int level) { return Setup(level) + 1; }
        public static FlowState Run(int level) { return Setup(level) + 2; }
        public static FlowState Results(int level) { return Setup(level) + 3; }

        public void Unlock(int level) { if (level > Unlocked) Unlocked = Math.Min(3, level); }

        FlowState? Target(FlowEvent e)
        {
            var s = State;
            if (e == FlowEvent.Menu && s != FlowState.Boot) return FlowState.Welcome;
            int lv = LevelOf(s);
            if (e == FlowEvent.Retry)
            {
                if (lv > 0) return Setup(lv);
                if (s == FlowState.FinalResults) return FlowState.Welcome;
                return null;
            }
            switch (s)
            {
                case FlowState.Boot: return e == FlowEvent.Booted ? Setup(Math.Max(1, Math.Min(BootLevel, Unlocked))) : (FlowState?)null;
                case FlowState.Welcome:
                    if (e == FlowEvent.StartTutorial) return Setup(1);
                    if (e == FlowEvent.Skip || e == FlowEvent.SelectLevel1) return Setup(1);
                    if (e == FlowEvent.SelectLevel2 && Unlocked >= 2) return Setup(2);
                    if (e == FlowEvent.SelectLevel3 && Unlocked >= 3) return Setup(3);
                    return null;
                case FlowState.Tutorial: return e == FlowEvent.TutorialDone || e == FlowEvent.Skip ? Setup(1) : (FlowState?)null;
                case FlowState.FinalQuiz: return e == FlowEvent.QuizDone ? FlowState.FinalResults : (FlowState?)null;
            }
            if (lv == 0) return null;
            int ph = PhaseOf(s);
            if (ph == 0 && e == FlowEvent.Start) return Countdown(lv);
            if (ph == 1 && e == FlowEvent.CountdownDone) return Run(lv);
            if (ph == 2 && e == FlowEvent.RoundOver) return Results(lv);
            if (ph == 3 && e == FlowEvent.Next)
            {
                if (lv < 3) return Unlocked >= lv + 1 ? Setup(lv + 1) : (FlowState?)null;
                return LastLevelPassed ? FlowState.FinalQuiz : (FlowState?)null;
            }
            return null;
        }

        public bool CanFire(FlowEvent e) { return Target(e).HasValue; }

        public bool Fire(FlowEvent e)
        {
            var t = Target(e);
            if (!t.HasValue) return false;
            var old = State;
            State = t.Value;
            Changed?.Invoke(old, State);
            return true;
        }
    }
}