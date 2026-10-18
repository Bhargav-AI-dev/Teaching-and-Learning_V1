using System;
using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation
{
    // Input handling, the run itself (Level 1 burn, Level 2 launch / hover / climb / alert, Level 3 descent) and the per-frame update.
    public sealed partial class ArFreePlayDirector
    {
        // ------------------------------------------------------------------ input
        void OnAction(ArControlAction action)
        {
            if (!initialised) return;
            switch (action)
            {
                case ArControlAction.StartConfirm: OnConfirm(); break;
                case ArControlAction.PauseToggle: TogglePause(); break;
                case ArControlAction.Recenter: Recenter(); break;
                case ArControlAction.ToggleGraph: ToggleGraph(); break;
                case ArControlAction.OpenComfort: if (comfortPanel.IsShown) CloseComfort(); else OpenComfort(); break;
                case ArControlAction.ResetAttempt: ResetAttempt(); break;
                case ArControlAction.Answer1: OnRescueAnswer(0); break;
                case ArControlAction.Answer2: OnRescueAnswer(1); break;
                case ArControlAction.Answer3: OnRescueAnswer(2); break;
                case ArControlAction.DialUp: NudgeDial(1); break;
                case ArControlAction.DialDown: NudgeDial(-1); break;
            }
        }

        void NudgeDial(int steps)
        {
            if (paused || comfortPanel.IsShown || def == null || def.kind == ArMissionKind.Landing) return;
            if (locomotion != null && !locomotion.InReach) { OnReachChanged(false); return; }
            var p = states.Phase;
            if (p != ArMissionPhase.Card && p != ArMissionPhase.Hover && p != ArMissionPhase.Alert) return;
            console.dial.Nudge(steps);
        }

        /// <summary>Sets the dial directly (tests and scripted play use the same path as the buttons).</summary>
        public void SetPick(int value)
        {
            console.dial.SetValue(value);
        }

        void OnDialChanged(int value)
        {
            pick = value;
            console.ShowDialValue(value);
            if (states.Phase == ArMissionPhase.Card) card.SetPick(variant, value);
            else if (states.Phase == ArMissionPhase.Hover) card.ShowHover(def, variant, chances.CurrentChanceNumber, chances.MaxChances, value);
        }

        /// <summary>The big green button, the card button, Space and the XR primary button.</summary>
        public void OnConfirm()
        {
            if (!initialised || paused || transitioning || comfortPanel.IsShown) return;
            switch (states.Phase)
            {
                case ArMissionPhase.Card: BeginRun(); break;
                case ArMissionPhase.Hover:
                case ArMissionPhase.Alert: PressClimb(); break;
                case ArMissionPhase.Success: AfterSuccess(); break;
                case ArMissionPhase.Failed: EnterLevel(); break;
                case ArMissionPhase.Blast: if (blastTimer <= 0f && message.IsShown) AfterBlast(); break;
                case ArMissionPhase.Rescue: if (timer.Current == ArRescueTimer.State.Saved) AfterRescued(); break;
                case ArMissionPhase.TopicComplete: PlayAgain(); break;
            }
        }

        // ------------------------------------------------------------------ the run
        /// <summary>Starts the attempt (button, key). Level 1 uses the dial pick, Level 2 runs the launch autopilot, Level 3 releases the descent.</summary>
        public void BeginRun()
        {
            if (states.Phase != ArMissionPhase.Card || !sim.IsPrepared) return;
            card.Hide();
            states.TryEnter(ArMissionPhase.Flying);
            console.SetStartLamp(false);
            if (variant.kind == ArMissionKind.Landing)
            {
                router.commandsEnabled = true;
            }
            else if (variant.kind == ArMissionKind.Acceleration)
            {
                double a = ArFreePlayRules.L1Acceleration(pick, variant.durationSeconds);
                double burn = variant.durationSeconds;
                sim.accelerationProgram = s => s.Time + 1e-9 < burn ? a : 0.0;
                effects.externalFlame = 1f;
                hud.stageOverride = "BURN";
                if (launchSite != null) launchSite.SetClamps(true);
            }
            else
            {
                l2Stage = L2Stage.Launch;
                sim.accelerationProgram = LaunchProgram;
                sim.stepHook = OnL2Step;
                effects.externalFlame = 1f;
                hud.stageOverride = "LAUNCH";
                if (launchSite != null) launchSite.SetClamps(true);
            }
            sim.StartRun();
            if (audioService != null) audioService.PlayLaunch();
        }

        static double LaunchProgram(ArRocketMotionState s)
        {
            double t = s.Time + 1e-9;
            if (t < ArFreePlayRules.L2RampSeconds) return ArFreePlayRules.L2LaunchAcceleration;
            if (t < ArFreePlayRules.L2RampSeconds + ArFreePlayRules.L2CruiseSeconds) return 0.0;
            if (t < ArFreePlayRules.L2LaunchSeconds) return -ArFreePlayRules.L2LaunchAcceleration;
            return 0.0;
        }

        // Called after every fixed step so the stage changes land on the exact step.
        void OnL2Step(ArRocketMotionState s)
        {
            double t = s.Time + 1e-9;
            var ev = sim.Evaluator as ArHoverClimbEvaluator;
            switch (l2Stage)
            {
                case L2Stage.Launch:
                    if (ev != null)
                    {
                        ev.CurrentSegment = t < ArFreePlayRules.L2RampSeconds ? ArMissionSegment.Ramp
                            : (t < ArFreePlayRules.L2RampSeconds + ArFreePlayRules.L2CruiseSeconds ? ArMissionSegment.Cruise : ArMissionSegment.Braking);
                    }
                    hud.stageOverride = t < ArFreePlayRules.L2RampSeconds ? "SPEEDING UP" : (t < ArFreePlayRules.L2RampSeconds + ArFreePlayRules.L2CruiseSeconds ? "CONSTANT SPEED" : "SLOWING DOWN");
                    if (t >= ArFreePlayRules.L2LaunchSeconds)
                    {
                        sim.SetSpeedImmediate(0.0);
                        l2Stage = L2Stage.Hover;
                        EnterHover();
                    }
                    break;
                case L2Stage.Climb:
                    if (alertPending && t >= climbStart + ArFreePlayRules.L2AlertTime(variant))
                    {
                        alertPending = false;
                        sim.SetSpeedImmediate(0.0);
                        EnterAlert(s);
                    }
                    else if (!alertPending && t >= climbEnd)
                    {
                        l2Stage = L2Stage.Done;
                        bool ok = Math.Abs(s.Distance - variant.targetHeight) <= variant.heightTolerance;
                        sim.RequestFinish(ok, ok ? ArMissionOutcome.Success : (s.Distance < variant.targetHeight ? ArMissionOutcome.FellShort : ArMissionOutcome.Overshot));
                    }
                    break;
            }
        }

        void EnterHover()
        {
            states.TryEnter(ArMissionPhase.Hover);
            sim.Paused = true;
            var ev = sim.Evaluator as ArHoverClimbEvaluator;
            if (ev != null) ev.CurrentSegment = ArMissionSegment.Idle;
            effects.externalFlame = 0.55f;
            hud.stageOverride = "HOVER";
            pick = console.dial.Value;
            console.SetStartLabel("CLIMB");
            console.SetStartLamp(true);
            card.ShowHover(def, variant, chances.CurrentChanceNumber, chances.MaxChances, pick);
            if (hud != null) hud.ShowCaption("[rocket hovering, engine fire on]");
        }

        void EnterAlert(ArRocketMotionState s)
        {
            states.TryEnter(ArMissionPhase.Alert);
            AlertWasShown = true;
            var ev = sim.Evaluator as ArHoverClimbEvaluator;
            if (ev != null) ev.CurrentSegment = ArMissionSegment.Idle;
            effects.externalFlame = 0.3f;
            hud.stageOverride = "ALERT";
            var q = ArRescueQuestionBank.Create(picker.NextSeed());
            timer.Start(q);
            double left = ArFreePlayRules.L2DistanceLeft(climbPick, variant);
            rescue.ShowPanel("LAUNCH IS FAILING \u2014 CHANGE THE SPEED",
                ArFreePlayFeedback.AlertInfo(variant, climbPick, s.Distance, left, ArFreePlayRules.L2TimeLeft(variant)), q, true);
            rescue.SetCountdown(timer);
            console.SetStartLabel("CLIMB");
            console.SetStartLamp(true);
            if (audioService != null) audioService.PlayAlarm();
            if (haptics != null) haptics.Warning(1);
        }

        /// <summary>Level 2: starts the climb at the dial speed (hover) or applies the fix (alert).</summary>
        public void PressClimb()
        {
            if (variant == null || variant.kind != ArMissionKind.Cruise) return;
            if (states.Phase == ArMissionPhase.Hover)
            {
                pick = console.dial.Value;
                climbPick = pick;
                card.Hide();
                sim.Paused = false;
                sim.SetSpeedImmediate(pick);
                l2Stage = L2Stage.Climb;
                climbStart = sim.Current.Time;
                climbEnd = climbStart + variant.durationSeconds;
                alertPending = ArFreePlayRules.L2NeedsAlert(pick, variant);
                var ev = sim.Evaluator as ArHoverClimbEvaluator;
                if (ev != null) { ev.CurrentSegment = ArMissionSegment.Cruise; ev.ClimbEndTime = climbEnd; }
                effects.externalFlame = 1f;
                hud.stageOverride = "CLIMB";
                console.SetStartLamp(false);
                states.TryEnter(ArMissionPhase.Flying);
            }
            else if (states.Phase == ArMissionPhase.Alert && timer.IsRunning)
            {
                double need = ArFreePlayRules.L2RecoverySpeed(climbPick, variant);
                int dialValue = console.dial.Value;
                if (Math.Abs(dialValue - need) < 1e-6)
                {
                    usedFix = true; fixSpeed = need;
                    timer.MarkSaved();
                    rescue.Hide();
                    sim.SetSpeedImmediate(need);
                    climbEnd = sim.Current.Time + ArFreePlayRules.L2TimeLeft(variant);
                    var ev = sim.Evaluator as ArHoverClimbEvaluator;
                    if (ev != null) { ev.CurrentSegment = ArMissionSegment.Cruise; ev.ClimbEndTime = climbEnd; }
                    effects.externalFlame = 1f;
                    hud.stageOverride = "CLIMB";
                    console.SetStartLamp(false);
                    states.TryEnter(ArMissionPhase.Flying);
                    if (hud != null) hud.ShowCaption("[speed fixed: " + ArFailureFeedbackFormatter.Num(need, "0") + " m/s]");
                    if (audioService != null) audioService.PlaySuccess();
                }
                else
                {
                    rescue.feedback.color = new Color(1f, 0.29f, 0.23f);
                    rescue.feedback.text = "Not yet: " + dialValue + " m/s will still miss. Use distance \u00F7 time.";
                    if (haptics != null) haptics.Warning(1);
                }
            }
        }

        // ------------------------------------------------------------------ frame update
        void Update()
        {
            if (!initialised || paused || transitioning) return;
            float dt = Time.deltaTime;
            switch (states.Phase)
            {
                case ArMissionPhase.Flying:
                case ArMissionPhase.Hover:
                    sim.Tick(dt, router.Command);
                    break;
                case ArMissionPhase.Alert:
                    sim.Tick(dt, router.Command);
                    if (states.Phase == ArMissionPhase.Alert && timer.IsRunning)
                    {
                        bool expired = timer.Tick(dt);
                        rescue.SetCountdown(timer);
                        if (expired) OnAlertExpired();
                    }
                    break;
                case ArMissionPhase.Rescue:
                    if (timer.IsRunning)
                    {
                        bool expired = timer.Tick(dt);
                        rescue.SetCountdown(timer);
                        if (expired) OnRescueFailed();
                    }
                    break;
                case ArMissionPhase.Blast:
                    if (blastTimer > 0f)
                    {
                        blastTimer -= dt;
                        if (blastTimer <= 0f) ShowBlastMessage();
                    }
                    break;
            }
        }
    }
}