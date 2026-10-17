using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// Composition root: validates references, detects XR, loads this lesson's progress, seeds the variant selector,
    /// starts the flow at Level 1 Introduction.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class NumAppBootstrap : MonoBehaviour
    {
        public NumGameConfig config;
        public NumGameFlowController flow;
        public NumInputRouter router;
        public NumCoasterController coaster;
        public NumTrackPath path;
        public bool autoStart = true;
        [Tooltip("0 = time-based seed; tests set a fixed seed.")]
        public int seed;
        [Tooltip("Clear saved progress on start (testing).")]
        public bool resetProgressOnStart;

        /// <summary>Test hooks (set before the scene loads): fixed seed, cleared progress.</summary>
        public static int TestSeed;
        public static bool TestResetProgress;

        public bool Started { get; private set; }
        public List<string> Problems { get; } = new List<string>();

        public List<string> Validate()
        {
            Problems.Clear();
            if (config == null) Problems.Add("NumAppBootstrap: config missing");
            else { string e = config.Validate(); if (e != null) Problems.Add("config: " + e); }
            if (flow == null) Problems.Add("NumAppBootstrap: flow missing");
            if (router == null) Problems.Add("NumAppBootstrap: input router missing");
            if (coaster == null) Problems.Add("NumAppBootstrap: coaster missing");
            if (path == null || path.knots.Count < 4) Problems.Add("NumAppBootstrap: track path missing or too short");
            if (flow != null)
            {
                if (flow.levels == null || flow.levels.Length != 3) Problems.Add("flow: needs three level controllers");
                else for (int i = 0; i < 3; i++) if (flow.levels[i] == null) Problems.Add("flow: level " + (i + 1) + " controller missing");
                if (flow.console == null) Problems.Add("flow: question console missing");
                if (flow.popup == null) Problems.Add("flow: result popup missing");
                if (flow.quiz == null) Problems.Add("flow: final quiz missing");
                if (flow.recorder == null) Problems.Add("flow: recorder missing");
            }
            return Problems;
        }

        void Start()
        {
            if (!autoStart) return;
            Boot();
        }

        public void Boot()
        {
            if (Started) return;
            var problems = Validate();
            foreach (var p in problems) Debug.LogError("[Non-Uniform Motion] " + p);
            if (problems.Count > 0 && (config == null || flow == null || coaster == null)) return;
            var repo = new NumProgressRepository(config.progressKey);
            if (resetProgressOnStart || TestResetProgress) repo.Reset();
            var progress = repo.Load();
            progress.results.Clear();
            progress.finalScore = -1;
            progress.completed = false;
            if (router != null) router.SelectSource();
            int s = TestSeed != 0 ? TestSeed : seed != 0 ? seed : System.Environment.TickCount;
            flow.Initialize(progress, repo, s);
            Started = true;
            flow.StartLesson();
        }
    }
}