using System.Collections.Generic;
using TeachingAndLearning.StudentData;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// Composition root: validates the scene bindings and every variant, asks who is playing (shared StudentPrompt),
    /// then initialises and starts the flow. Invalid data stops the lesson with logged reasons instead of playing it.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class SkyBridgeBootstrap : MonoBehaviour
    {
        public SkyBridgeSceneBindings bindings;
        public SkyBridgeGameFlow flow;
        public bool autoStart = true;
        [Tooltip("0 = time-based seed.")]
        public int seed;

        /// <summary>Tests set a fixed seed before the scene loads.</summary>
        public static int TestSeed;

        public bool Started { get; private set; }
        public List<string> Problems { get; private set; } = new List<string>();

        void Start()
        {
            if (autoStart) Boot();
        }

        public void Boot()
        {
            if (Started) return;
            Problems = bindings != null ? bindings.Validate() : new List<string> { "missing binding: bindings" };
            if (flow == null) Problems.Add("missing binding: flow");
            foreach (var p in Problems) Debug.LogError("[Sky Bridge] " + p);
            if (Problems.Count > 0) return;
            Started = true;
            StudentPrompt.WhenChosen(s => { if (this != null) Run(s); });
        }

        void Run(RosterEntry student)
        {
            int s = TestSeed != 0 ? TestSeed : seed != 0 ? seed : System.Environment.TickCount;
            flow.Initialize(student, s);
            flow.StartLesson();
        }
    }
}
