using System.Collections.Generic;
using TeachingAndLearning.StudentData;
using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>Validates bindings once, creates the event channel and a clean session, initialises every system in
    /// a fixed order and starts the state machine.</summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class VelocityBootstrap : MonoBehaviour
    {
        [SerializeField] VelocitySceneBindings bindings;
        [Tooltip("0 = random variant order; any other value makes the variant order reproducible.")]
        [SerializeField] int variantSeed;
        [SerializeField] bool autoStart = true;

        VelocityGameEvents events;
        VelocitySessionProgress progress;
        bool ready;

        public bool Ready => ready;
        public VelocityGameEvents Events => events;
        public VelocitySceneBindings Bindings => bindings;

        void Awake()
        {
            if (bindings == null)
            {
                Debug.LogError("[Velocity] VelocityBootstrap has no VelocitySceneBindings assigned.", this);
                return;
            }
            var errors = new List<string>();
            if (bindings.Validate(errors) > 0)
            {
                for (int i = 0; i < errors.Count; i++) Debug.LogError("[Velocity] Binding error: " + errors[i], bindings);
                return;
            }
            events = new VelocityGameEvents();
            progress = new VelocitySessionProgress();

            bindings.telemetry.Initialize(bindings.registry);
            bindings.variantManager.Initialize(variantSeed);
            bindings.inputRouter.Initialize(events);
            bindings.audioHooks.Initialize(events);
            bindings.hud.Initialize(events, bindings.registry, bindings.flow);
            bindings.quiz.Initialize(bindings.flow);
            bindings.flow.Initialize(bindings, events, progress);
            bindings.levelManager.DeactivateAll();
            ready = true;
        }

        void Start()
        {
            // Asks who is playing first (once per run; at once for a guest or when there is no class list).
            if (ready && autoStart) StudentPrompt.WhenChosen(_ => { if (this != null) bindings.flow.BeginSession(); });
        }

        /// <summary>Restart hook for tests and a future menu (keeps preferences).</summary>
        public void RestartSession()
        {
            if (ready) bindings.flow.BeginSession();
        }
    }
}