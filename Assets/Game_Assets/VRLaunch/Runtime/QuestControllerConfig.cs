using UnityEngine;
using UnityEngine.InputSystem;

namespace TeachingAndLearning.VRLaunch
{
    /// <summary>
    /// Assets used by <see cref="QuestControllerInstaller"/>. Lives in a Resources folder as "QuestControllerConfig".
    /// </summary>
    public sealed class QuestControllerConfig : ScriptableObject
    {
        public const string ResourceName = "QuestControllerConfig";

        [Tooltip("Animated left controller model shown in every scene (XRI Starter Assets 'XR Controller Left', as in Distance_And_Displacement).")]
        public GameObject leftVisual;
        [Tooltip("Animated right controller model (XRI Starter Assets 'XR Controller Right').")]
        public GameObject rightVisual;
        [Tooltip("Actions the controller models read (XRI Default Input Actions). Enabled on every scene load.")]
        public InputActionAsset inputActions;
    }
}
