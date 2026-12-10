using System;
using System.Collections;
using System.Collections.Generic;
using TeachingAndLearning.StudentData;
using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation
{
    // Results: success and level change, the rescue question, lost attempts, the blast and the return to Level 1.
    public sealed partial class ArFreePlayDirector
    {
        void OnMissionFinished(ArMissionResult result)
        {
            lastResult = result;
            result.AttemptNumber = chances.CurrentChanceNumber;
            router.commandsEnabled = false;
            states.TryEnter(ArMissionPhase.Evaluation);
            if (variant.kind == ArMissionKind.Landing) effects.StopAll();
            else if (variant.kind == ArMissionKind.Acceleration)
            {
                // burn over: engine off, the rocket keeps rising and slows down at g to its highest point
                effects.externalFlame = 0f;
                sim.BeginCoast(-ArFreePlayRules.Gravity);
                if (hud != null) hud.stageOverride = "ENGINE OFF";
            }
            else effects.externalFlame = result.Success ? 0.4f : 0f;
            StartCoroutine(ResolveRoutine(result));
        }

        IEnumerator ResolveRoutine(ArMissionResult result)
        {
            bool instant = result.Outcome == ArMissionOutcome.Rescued || result.Outcome == ArMissionOutcome.AlertTimeout;
            if (!skipDelays && !instant) yield return new WaitForSecondsRealtime(resultDelaySeconds);
            if (result.Outcome == ArMissionOutcome.Rescued) { ShowRescuedMessage(result); yield break; }
            if (result.Success) { ShowSuccess(result); yield break; }
            if (result.Outcome == ArMissionOutcome.AlertTimeout) { OnAttemptLost(result); yield break; }
            StartRescue(result);
        }

        void Show(string title, string body, string footer, string button, ArMessagePresenter.Tone tone)
        {
            lastMessageTitle = title;
            card.Hide(); rescue.Hide();
            message.ShowMessage(title, body, footer, button, tone);
            console.SetStartLabel("CONTINUE");
            console.SetStartLamp(true);
        }

        void ShowSuccess(ArMissionResult result)
        {
            states.TryEnter(ArMissionPhase.Success);
            LogAttempt(result, false);
            int levelDone = chances.Level;
            chances.CompleteLevel();
            if (audioService != null) audioService.PlaySuccess();
            if (levelDone >= ArChanceTracker.LevelCount)
            {
                string status = string.Empty;
                if (gateway != null) { gateway.Invoke(); status = gateway.StatusMessage; LastGatewayStatus = status; }
                states.TryEnter(ArMissionPhase.TopicComplete);
                if (logger != null) logger.End(SessionStatus.Ended);
                Show("TOPIC COMPLETE", ArFreePlayFeedback.LandingSuccess(result, variant)
                    + "\n\nYou launched with v = 2 \u00D7 h \u00F7 t, climbed at a constant speed with distance \u00F7 time, and slowed down to land: speeding up, constant speed and slowing down.",
                    string.IsNullOrEmpty(status) ? "TOPIC COMPLETE" : status, "PLAY AGAIN", ArMessagePresenter.Tone.Good);
                return;
            }
            string body;
            if (levelDone == 1) body = ArFreePlayFeedback.LaunchSuccess(result, variant, pick);
            else if (usedFix)
                body = "You corrected the climb to <color=#FFC928>" + ArFailureFeedbackFormatter.Num(fixSpeed, "0") + " m/s</color> with distance left \u00F7 time left, so the rocket kept a <color=#39E26A>constant speed</color> and reached "
                    + ArFailureFeedbackFormatter.Num(variant.targetHeight, "0") + " m.\n" + ArFreePlayFeedback.MassNote;
            else body = ArFreePlayFeedback.ClimbSuccess(variant, climbPick);
            Show("LEVEL " + levelDone + " COMPLETE", body, "NEXT: LEVEL " + chances.Level + "   (2 chances)", "NEXT LEVEL", ArMessagePresenter.Tone.Good);
        }

        void AfterSuccess()
        {
            if (chances.TopicComplete) return;
            message.Hide();
            EnterLevel();
        }

        void PlayAgain()
        {
            message.Hide();
            chances.RestartAll();
            EnterLevel();
        }

        // ------------------------------------------------------------------ failures and the rescue question
        void StartRescue(ArMissionResult result)
        {
            failedResult = result;
            states.TryEnter(ArMissionPhase.Rescue);
            var q = picker.NextQuestion();
            questionLogged = false;
            timer.Start(q);
            if (logger != null) logger.QuestionShown(ArPlanLoader.QuestionId(q.Kind));
            string what = variant.kind == ArMissionKind.Landing
                ? ArFailureFeedbackFormatter.Headline(result) + ". "
                : (result.Outcome == ArMissionOutcome.FellShort ? "The launch fell short. " : "The launch overshot. ");
            rescue.ShowPanel("RESCUE QUESTION \u2014 ANSWER IN 10 s", what + "Answer correctly to save the attempt.", q, false);
            rescue.SetCountdown(timer);
            if (audioService != null) audioService.PlayFailure();
        }

        /// <summary>Answers the rescue question (buttons, keys 1-3).</summary>
        public void OnRescueAnswer(int index)
        {
            if (!initialised || paused || index < 0 || index > 2) return;
            var phase = states.Phase;
            if (phase == ArMissionPhase.Rescue && timer.IsRunning)
            {
                LogQuestion(index, "rescue");
                bool ok = timer.Answer(index);
                rescue.LockAnswers(index, ok, (ok ? "CORRECT.  " : "Not quite.  ") + timer.Question.Explanation);
                if (ok) chances.RegisterRescue();
                StartCoroutine(AfterRescueAnswer(ok));
            }
            else if (phase == ArMissionPhase.Alert && timer.IsRunning)
            {
                bool ok = index == timer.Question.CorrectIndex;
                LogQuestion(index, "alert");
                rescue.LockAnswers(index, ok, (ok ? "CORRECT.  " : "Not quite.  Fix the speed on the dial and press CLIMB.  ") + timer.Question.Explanation);
                if (ok)
                {
                    timer.Answer(index);
                    chances.RegisterRescue();
                    sim.RequestFinish(false, ArMissionOutcome.Rescued);
                }
            }
        }

        IEnumerator AfterRescueAnswer(bool saved)
        {
            if (!skipDelays) yield return new WaitForSecondsRealtime(rescueFeedbackSeconds);
            if (saved) ShowRescuedMessage(failedResult);
            else OnRescueFailed();
        }

        void ShowRescuedMessage(ArMissionResult result)
        {
            LogAttempt(result, true);
            if (states.Phase == ArMissionPhase.Evaluation) states.TryEnter(ArMissionPhase.Rescue);
            rescue.Hide();
            Show("RESCUE SUCCESSFUL", "The abort system saved the rocket. This attempt does not use up a chance.\nSame mission again: use distance, time and speed (m/s).",
                "CHANCES LEFT: " + chances.ChancesLeft, "TRY AGAIN", ArMessagePresenter.Tone.Good);
        }

        void AfterRescued()
        {
            message.Hide();
            SetupAttempt(variant);
        }

        void OnRescueFailed()
        {
            if (states.Phase != ArMissionPhase.Rescue || timer.Current == ArRescueTimer.State.Saved) return;
            LogQuestion(-1, "rescue");   // the ten seconds ran out (a wrong answer was logged already)
            rescue.Hide();
            OnAttemptLost(failedResult != null ? failedResult : lastResult);
        }

        void OnAlertExpired()
        {
            if (states.Phase != ArMissionPhase.Alert) return;
            LogQuestion(-1, "alert");
            rescue.Hide();
            sim.RequestFinish(false, ArMissionOutcome.AlertTimeout);
        }

        /// <summary>The attempt is lost (rescue missed or alert expired). Uses a chance; Level 1 misses only blast after the last chance.</summary>
        void OnAttemptLost(ArMissionResult result)
        {
            LogAttempt(result, false);
            var outcome = chances.RegisterFailure();
            bool final = outcome == ArChanceTracker.FailureResult.FinalFailure;
            bool blast = chances.Level != 1 || final;
            failedResult = result;
            if (blast)
            {
                if (variant.kind == ArMissionKind.Acceleration && !skipDelays)
                {
                    if (fallRoutine != null) StopCoroutine(fallRoutine);
                    fallRoutine = StartCoroutine(FallRoutine(() => StartBlast(final)));
                }
                else StartBlast(final);
            }
            else
            {
                states.TryEnter(ArMissionPhase.Failed);
                if (!skipDelays) { if (fallRoutine != null) StopCoroutine(fallRoutine); fallRoutine = StartCoroutine(FallRoutine(null)); }
                string reason = result != null ? ArFreePlayFeedback.LaunchFailure(result, variant, pick) : string.Empty;
                Show("LAUNCH MISSED", reason, "1 CHANCE LEFT   (new mission)", "TRY AGAIN", ArMessagePresenter.Tone.Warn);
            }
        }

        IEnumerator FallRoutine(Action onDone)
        {
            sim.StopCoast();
            rocketView.SetManual(true);
            effects.externalFlame = 0f;
            Vector3 start = rocketView.RocketPosition;
            float ground = rocketView.Origin.y;
            float t = 0f;
            while (t < fallSeconds)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / fallSeconds);
                rocketView.SetManualPosition(new Vector3(start.x, Mathf.Lerp(start.y, ground, k * k), start.z));
                yield return null;
            }
            rocketView.SetManualPosition(new Vector3(start.x, ground, start.z));
            fallRoutine = null;
            if (onDone != null) onDone();
        }

        // ------------------------------------------------------------------ the blast
        void StartBlast(bool final)
        {
            blastFinal = final;
            BlastCount++;
            states.TryEnter(ArMissionPhase.Blast);
            Vector3 pos = rocketView.RocketPosition;
            float ground = rocketView.Origin.y;
            rocketView.SetRocketVisible(false);
            effects.StopAll();
            effects.externalFlame = variant != null && variant.kind == ArMissionKind.Landing ? -1f : 0f;
            if (explosion != null) explosion.Play(pos, ground, blastSeed++);
            if (audioService != null) audioService.PlayExplosion();
            if (haptics != null) haptics.Pulse(1, 0.8f, 0.25f);
            if (hud != null) hud.ShowCaption("[explosion]", 3f);
            blastTimer = skipDelays ? 0f : blastSeconds;
            if (skipDelays) ShowBlastMessage();
        }

        void ShowBlastMessage()
        {
            if (states.Phase != ArMissionPhase.Blast) return;
            blastTimer = 0f;
            var r = failedResult != null ? failedResult : lastResult;
            string why;
            if (variant.kind == ArMissionKind.Acceleration) why = r != null ? ArFreePlayFeedback.LaunchFailure(r, variant, pick) : string.Empty;
            else if (variant.kind == ArMissionKind.Cruise)
                why = "The launch kept failing and the ten seconds ran out.\nFix: set the dial to <color=#FFC928>distance left \u00F7 time left</color> and press CLIMB, or answer the rescue question.";
            else why = r != null ? ArFreePlayFeedback.LandingFailure(r, variant) : string.Empty;
            if (blastFinal)
            {
                chances.BlastAndReturnToLevelOne();
                Show("ROCKET LOST \u2014 BACK TO LEVEL 1", why + "\n\nBoth chances are used. A new rocket is on the pad at Level 1.", "LEVEL 1  (2 chances)", "RESTART LEVEL 1", ArMessagePresenter.Tone.Bad);
            }
            else
            {
                chances.LoseRocketKeepLevel();
                Show("ROCKET LOST", why, "1 CHANCE LEFT   (new rocket, new mission)", "TRY AGAIN", ArMessagePresenter.Tone.Bad);
            }
        }

        void AfterBlast()
        {
            message.Hide();
            EnterLevel();
        }

        // ------------------------------------------------------------------ session log
        /// <summary>Records the attempt once it is decided: a success, a failure a rescue answer saved, or a lost chance.</summary>
        void LogAttempt(ArMissionResult r, bool rescued)
        {
            if (logger == null || attemptLogged || variant == null) return;
            attemptLogged = true;
            bool ok = r != null && r.Success;
            var values = new List<NamedValue>();
            if (variant.kind == ArMissionKind.Acceleration)
            {
                values.Add(new NamedValue("pick", pick));
                values.Add(new NamedValue("answer", (float)ArFreePlayRules.L1AnswerVelocity(variant.targetHeight, variant.durationSeconds)));
                values.Add(new NamedValue("height", (float)variant.targetHeight));
                values.Add(new NamedValue("seconds", (float)variant.durationSeconds));
                if (r != null) values.Add(new NamedValue("reached", (float)r.Distance));
            }
            else if (variant.kind == ArMissionKind.Cruise)
            {
                values.Add(new NamedValue("pick", (float)climbPick));
                values.Add(new NamedValue("answer", (float)ArFreePlayRules.L2AnswerVelocity(variant)));
                values.Add(new NamedValue("hover", (float)variant.hoverAltitude));
                values.Add(new NamedValue("target", (float)variant.targetHeight));
                values.Add(new NamedValue("seconds", (float)variant.durationSeconds));
                values.Add(new NamedValue("fixed", usedFix ? 1f : 0f));
                if (usedFix) values.Add(new NamedValue("fixSpeed", (float)fixSpeed));
            }
            else if (r != null)
            {
                values.Add(new NamedValue("touched", r.TouchedDown ? 1f : 0f));
                values.Add(new NamedValue("touchdown", (float)r.ContactSpeed));
                values.Add(new NamedValue("offset", (float)r.ContactOffset));
                values.Add(new NamedValue("tilt", (float)r.ContactTilt));
                values.Add(new NamedValue("brakeSpeed", (float)r.StageOneSpeed));
                values.Add(new NamedValue("startSpeed", (float)variant.startSpeed));
                values.Add(new NamedValue("assist", settings != null && settings.landingAssist ? 1f : 0f));
            }
            values.Add(new NamedValue("rescued", rescued ? 1f : 0f));
            string reason = ok ? "" : ArPlanLoader.Reason(variant.kind, r != null ? r.Outcome : ArMissionOutcome.None);
            logger.Attempt(variant.level - 1, variant.variantId, ok, reason, tipShown, values.ToArray());
        }

        /// <summary>Records the first answer to the current rescue or alert question (-1: time ran out) as a one-question quiz.</summary>
        void LogQuestion(int answer, string route)
        {
            if (logger == null || questionLogged || timer.Question == null) return;
            questionLogged = true;
            var q = timer.Question;
            if (answer >= 0) logger.AnswerPicked(ArPlanLoader.QuestionId(q.Kind), answer);
            logger.Quiz(new[] { ArPlanLoader.QuestionId(q.Kind) }, new[] { ArPlanLoader.Concept(q.Kind) }, new[] { q.Prompt },
                new[] { answer }, new[] { q.CorrectIndex }, route);
        }
    }
}