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
            if (paused || comfortPanel.IsShown || def == null) return;
            if (locomotion != null && !locomotion.InReach) { OnReachChanged(false); return; }
            var p = states.Phase;
            if (p != ArMissionPhase.Card && p != ArMissionPhase.Hover && p != ArMissionPhase.Alert) return;
            // Level 3: thumbstick (or arrow key) DOWN means brake harder, two settings per flick (-1, -3, -5 ...)
            if (def.kind == ArMissionKind.Landing) steps *= -LandingDialStepsPerFlick;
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
            if (logger != null && states.Phase != ArMissionPhase.Flying) logger.Edited();
            if (states.Phase == ArMissionPhase.Card && variant.kind != ArMissionKind.Landing) card.SetPick(variant, value);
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
                // Level 3: the learner chose the retardation on the dial; LAND releases the rocket with the retro-rockets
                // firing at that setting. Nothing has to be timed: the choice decides the landing.
                router.commandsEnabled = true;
                sim.accelerationProgram = null;
                landingRetardation = pick;
                if (hud != null) hud.ShowCaption("Retro-rockets at -" + pick + " m/s²: watch the speed on the graph.", 4f);
                StartDescent();
                return;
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

        /// <summary>Level 3: releases the rocket; the flight computer brakes it to the target speed and then lands it.</summary>
        void StartDescent()
        {
            releaseCountdown = -1f;
            hud.stageOverride = null;
            sim.accelerationProgram = LandingProgram;
            sim.StartRun();
            if (audioService != null) audioService.PlayLaunch();
        }

        /// <summary>
        /// Level 3. Braking stage (the part the lesson judges): the retro-rockets give the retardation the learner chose on the
        /// dial, so the right choice ((v - u) / t) slows the rocket to the target speed just as the timer ends; too little hits
        /// the pad too fast, too much stops it above the pad. After a good braking stage the flight computer lands it: the rocket
        /// follows the speed profile v(d) = sqrt(v_touch^2 + 2 a d) (a = TouchdownEasing), easing to TouchdownSpeed at contact.
        /// Steered within the engine's range (gravity to full brake).
        /// </summary>
        double LandingProgram(ArRocketMotionState s)
        {
            if (s.Time + 1e-9 < variant.durationSeconds)
            {
                if (hud != null) hud.stageOverride = "BRAKING -" + landingRetardation + " m/s²";
                return Math.Max(variant.gravityContribution - variant.reverseThrustMax, Math.Min(variant.gravityContribution, -(double)landingRetardation));
            }
            if (hud != null) hud.stageOverride = "AUTO TOUCHDOWN";
            double d = Math.Max(0.0, variant.LandingStartDistance - s.Distance);
            double wanted = Math.Sqrt(TouchdownSpeed * TouchdownSpeed + 2.0 * TouchdownEasing * d);
            // the profile's own slow-down plus a correction toward it (correction alone lags and lands too fast)
            double a = -TouchdownEasing + 3.0 * (wanted - s.Speed);
            return Math.Max(variant.gravityContribution - variant.reverseThrustMax, Math.Min(variant.gravityContribution, a));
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
                    // hovering at the alert: the old climb end must not end the run while the learner has the 10 s to fix the speed
                    if (states.Phase == ArMissionPhase.Alert) break;
                    // Every speed change is centred on the lesson's moment (alert time, climb end), so the slow-down that starts half a
                    // change early ends at exactly the altitude the instant stop would have given.
                    double half = ArFreePlayRules.SpeedChangeSeconds * 0.5;
                    double stopAt = alertPending ? climbStart + ArFreePlayRules.L2AlertTime(variant) : climbEnd;
                    if (!stopping && t >= stopAt - half)
                    {
                        stopping = true;
                        BeginSpeedChange(s.Time, s.Speed, 0.0);
                    }
                    else if (stopping && t >= stopAt + half)
                    {
                        stopping = false;
                        sim.SetSpeedImmediate(0.0);   // clears rounding left by the slow-down
                        if (alertPending)
                        {
                            alertPending = false;
                            EnterAlert(s);
                            break;
                        }
                        l2Stage = L2Stage.Done;
                        bool ok = Math.Abs(s.Distance - variant.targetHeight) <= variant.heightTolerance;
                        sim.RequestFinish(ok, ok ? ArMissionOutcome.Success : (s.Distance < variant.targetHeight ? ArMissionOutcome.FellShort : ArMissionOutcome.Overshot));
                        break;
                    }
                    UpdateClimbStage(t);
                    break;
            }
        }

        /// <summary>Spreads a speed change over SpeedChangeSeconds from <paramref name="start"/> (the rocket never jumps speed in one frame).</summary>
        void BeginSpeedChange(double start, double from, double to)
        {
            rampStart = start; rampFrom = from; rampTo = to;
            sim.accelerationProgram = ClimbProgram;
            UpdateClimbStage(start + 1e-9);
        }

        double ClimbProgram(ArRocketMotionState s)
        {
            return rampStart < 0.0 ? 0.0 : ArFreePlayRules.SpeedChangeAcceleration(s.Time + 1e-9, rampStart, rampFrom, rampTo);
        }

        void UpdateClimbStage(double t)
        {
            bool changing = rampStart >= 0.0 && t >= rampStart && t < rampStart + ArFreePlayRules.SpeedChangeSeconds;
            var ev = sim.Evaluator as ArHoverClimbEvaluator;
            if (!changing)
            {
                if (ev != null) ev.CurrentSegment = ArMissionSegment.Cruise;
                hud.stageOverride = "CLIMB";
                return;
            }
            bool up = rampTo > rampFrom;
            if (ev != null) ev.CurrentSegment = up ? ArMissionSegment.Ramp : ArMissionSegment.Braking;
            hud.stageOverride = up ? "SPEEDING UP" : "SLOWING DOWN";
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
            card.ShowHover(def, variant, chances.CurrentChanceNumber, chances.MaxChances, pick, CurrentTip);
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
            var q = picker.NextQuestion();
            questionLogged = false;
            timer.Start(q);
            if (logger != null) logger.QuestionShown(ArPlanLoader.QuestionId(q.Kind));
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
                l2Stage = L2Stage.Climb;
                // the climb clock starts half-way through the speed-up, where a constant-speed climb from the hover point would start
                climbStart = sim.Current.Time + ArFreePlayRules.SpeedChangeSeconds * 0.5;
                climbEnd = climbStart + variant.durationSeconds;
                alertPending = ArFreePlayRules.L2NeedsAlert(pick, variant);
                stopping = false;
                var ev = sim.Evaluator as ArHoverClimbEvaluator;
                if (ev != null) ev.ClimbEndTime = climbEnd;
                BeginSpeedChange(sim.Current.Time, 0.0, pick);
                effects.externalFlame = 1f;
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
                    climbEnd = sim.Current.Time + ArFreePlayRules.SpeedChangeSeconds * 0.5 + ArFreePlayRules.L2TimeLeft(variant);
                    stopping = false;
                    var ev = sim.Evaluator as ArHoverClimbEvaluator;
                    if (ev != null) ev.ClimbEndTime = climbEnd;
                    BeginSpeedChange(sim.Current.Time, 0.0, need);
                    effects.externalFlame = 1f;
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
            // the judged Level 1 rocket coasts on while the result, rescue question or message is shown
            if (sim.IsCoasting) sim.Tick(dt, router.Command);
            switch (states.Phase)
            {
                case ArMissionPhase.Flying:
                case ArMissionPhase.Hover:
                    if (releaseCountdown > 0f)
                    {
                        releaseCountdown -= dt;
                        double net = ArMissionControlMapper.NetAcceleration(def, variant, router.Command);
                        hud.stageOverride = "SET " + ArFailureFeedbackFormatter.Signed(net, "0.0") + " m/s² · RELEASE IN " + Mathf.CeilToInt(releaseCountdown);
                        if (releaseCountdown <= 0f) StartDescent();
                        break;
                    }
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