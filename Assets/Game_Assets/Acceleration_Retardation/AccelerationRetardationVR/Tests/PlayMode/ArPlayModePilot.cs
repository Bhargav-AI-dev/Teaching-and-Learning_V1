using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TeachingAndLearning.AccelerationRetardation.Tests
{
    /// <summary>Test driver: loads the lesson scene and plays it through the same router, dial and panels a learner uses.</summary>
    internal sealed class ArPlayModePilot
    {
        public const string ScenePath = "Assets/Scenes/Acceleration_Retardation.unity";

        public ArFreePlayDirector director;
        public ArControlInputRouter router;
        public ArRocketSimulationController sim;
        public ArTelemetryRecorder recorder;
        public ArRocketGameStateMachine states;
        public ArMissionEnvironmentController environment;
        public ArWorldUiRefs ui;
        public ArFreePlayUiRefs fp;
        public ArConsoleView console;
        public ArDesktopInputBridge desktop;
        public ArPlayerLocomotion locomotion;
        public ArExplosionEffect explosion;
        public ArRocketView rocketView;

        public IEnumerator Load(bool skipDelays = true)
        {
            global::TeachingAndLearning.StudentData.CurrentStudent.Set(null);   // a guest: no picker, nothing recorded
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
            yield return SceneManager.LoadSceneAsync(ScenePath);
#endif
            yield return null;
            director = UnityEngine.Object.FindAnyObjectByType<ArFreePlayDirector>();
            router = UnityEngine.Object.FindAnyObjectByType<ArControlInputRouter>();
            sim = UnityEngine.Object.FindAnyObjectByType<ArRocketSimulationController>();
            recorder = UnityEngine.Object.FindAnyObjectByType<ArTelemetryRecorder>();
            states = UnityEngine.Object.FindAnyObjectByType<ArRocketGameStateMachine>();
            environment = UnityEngine.Object.FindAnyObjectByType<ArMissionEnvironmentController>();
            ui = UnityEngine.Object.FindAnyObjectByType<ArWorldUiRefs>();
            fp = UnityEngine.Object.FindAnyObjectByType<ArFreePlayUiRefs>();
            console = UnityEngine.Object.FindAnyObjectByType<ArConsoleView>();
            desktop = UnityEngine.Object.FindAnyObjectByType<ArDesktopInputBridge>();
            locomotion = UnityEngine.Object.FindAnyObjectByType<ArPlayerLocomotion>();
            explosion = UnityEngine.Object.FindAnyObjectByType<ArExplosionEffect>();
            rocketView = UnityEngine.Object.FindAnyObjectByType<ArRocketView>();
            director.skipDelays = skipDelays;
            yield return null;
        }

        public void Cleanup() { Time.timeScale = 1f; }

        public IEnumerator WaitUntil(Func<bool> condition, float seconds, string what)
        {
            float t = 0f;
            while (!condition())
            {
                t += Time.unscaledDeltaTime;
                if (t > seconds) throw new TimeoutException("timeout waiting for " + what + " (phase " + director.Phase + ", level " + director.Level + ")");
                yield return null;
            }
        }

        public ArMissionPhase Phase { get { return states.Phase; } }

        public IEnumerator ReachCard()
        {
            yield return WaitUntil(() => Phase == ArMissionPhase.Card, 30f, "mission card");
            yield return null;
        }

        public int Answer { get { return (int)Math.Round(ArFreePlayRules.L1AnswerVelocity(director.Variant.targetHeight, director.Variant.durationSeconds)); } }
        public int WrongPick { get { int a = Answer; return a > 10 ? a - 10 : a + 10; } }

        /// <summary>Level 1: sets the dial (the same path the buttons use), presses START / LAUNCH and runs until the outcome shows.</summary>
        public IEnumerator FlyLevel1(int pick, float timeScale = 6f)
        {
            director.SetPick(pick);
            router.Raise(ArControlAction.StartConfirm);
            Time.timeScale = timeScale;
            yield return WaitUntil(() => Phase != ArMissionPhase.Flying && Phase != ArMissionPhase.Evaluation, 60f, "level 1 outcome");
            Time.timeScale = 1f;
            yield return null;
        }

        public void AnswerRescue(bool correct)
        {
            int idx = director.RescueTimer.Question.CorrectIndex;
            if (!correct) idx = (idx + 1) % 3;
            router.Raise(idx == 0 ? ArControlAction.Answer1 : (idx == 1 ? ArControlAction.Answer2 : ArControlAction.Answer3));
        }

        /// <summary>Plays Level 1 correctly and presses NEXT LEVEL. Ends on the Level 2 card.</summary>
        public IEnumerator CompleteLevel1()
        {
            yield return ReachCard();
            yield return FlyLevel1(Answer);
            if (Phase != ArMissionPhase.Success) throw new InvalidOperationException("expected Success, got " + Phase);
            router.Raise(ArControlAction.StartConfirm);
            yield return ReachCard();
        }

        /// <summary>Level 2 played correctly (the answer on the dial). Ends on the Success message.</summary>
        public IEnumerator FlyLevel2(bool correct, float timeScale = 6f)
        {
            router.Raise(ArControlAction.StartConfirm);
            Time.timeScale = timeScale;
            yield return WaitUntil(() => Phase == ArMissionPhase.Hover, 60f, "hover");
            var v = director.Variant;
            int answer = (int)Math.Round(ArFreePlayRules.L2AnswerVelocity(v));
            director.SetPick(correct ? answer : (answer > 10 ? answer - 10 : answer + 10));
            router.Raise(ArControlAction.StartConfirm);
            if (correct) yield return WaitUntil(() => Phase == ArMissionPhase.Success, 60f, "level 2 success");
            Time.timeScale = 1f;
            yield return null;
        }

        /// <summary>Level 3: brake at the planned rate, then flare. Returns when the outcome shows.</summary>
        public IEnumerator PlayLanding(float timeScale = 4f)
        {
            var v = director.Variant; var def = director.Definition;
            Time.timeScale = timeScale;
            router.Raise(ArControlAction.StartConfirm);
            router.brakeLever.SetValue((float)ArMissionControlMapper.LeverForAcceleration(def, v, v.targetAcceleration));
            yield return WaitUntil(() => sim.Current.Time >= v.durationSeconds - 1e-6 || sim.IsFinished, 40f, "braking stage end");
            if (!sim.IsFinished)
            {
                double remaining = Math.Max(0.5, v.LandingStartDistance - sim.Current.Distance);
                double needed = (1.0 - sim.Current.Speed * sim.Current.Speed) / (2.0 * remaining);
                double lever = ArMissionControlMapper.LeverForAcceleration(def, v, needed);
                router.brakeLever.SetValue(double.IsNaN(lever) ? 1f : (float)lever);
            }
            yield return WaitUntil(() => Phase == ArMissionPhase.TopicComplete || Phase == ArMissionPhase.Rescue || Phase == ArMissionPhase.Blast, 60f, "landing outcome");
            Time.timeScale = 1f;
            yield return null;
        }

        public static string RenderFolder
        {
            get { return Path.GetFullPath(Path.Combine(Application.dataPath, "../../renders")); }
        }

        public void Shot(string name, int width = 1600, int height = 900)
        {
            var cam = Camera.main;
            Directory.CreateDirectory(RenderFolder);
            var rt = new RenderTexture(width, height, 24) { antiAliasing = 4 };
            var prev = cam.targetTexture;
            cam.targetTexture = rt; cam.Render(); cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0); tex.Apply();
            cam.targetTexture = prev; RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(RenderFolder, name + ".png"), tex.EncodeToPNG());
            UnityEngine.Object.Destroy(tex); rt.Release(); UnityEngine.Object.Destroy(rt);
        }
    }
}