using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>Creates the runtime settings copy, wires the director and starts the lesson.</summary>
    [DefaultExecutionOrder(-100)]
    public sealed class ArRocketGameBootstrap : MonoBehaviour
    {
        public ArFreePlayDirector director;
        public ArAccessibilitySettings defaultSettings;
        public bool autoStart = true;
        public int seed;

        public ArAccessibilitySettings RuntimeSettings { get; private set; }

        void Awake()
        {
            RuntimeSettings = defaultSettings != null ? defaultSettings.Clone() : ScriptableObject.CreateInstance<ArAccessibilitySettings>();
            int s = seed != 0 ? seed : System.Environment.TickCount;
            director.Initialise(RuntimeSettings, s);
        }

        void Start()
        {
            if (autoStart) director.Begin();
        }
    }
}