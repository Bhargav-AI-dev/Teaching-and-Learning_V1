using UnityEngine;
using UnityEngine.SceneManagement;

namespace TeachingAndLearning.VRLaunch.Scenes
{
    /// <summary>
    /// Quest controllers for Rest_and_Motion (XRI rig in the elevator): aim-pose tracking, the XRI Starter Assets model in the hand,
    /// shown while tracked, and the rig's steadied near-far rays (stabilized attach, 20 degrees).
    /// </summary>
    public static class RestAndMotionControllers
    {
        public const string SceneName = "Rest_and_Motion";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Register() { QuestControllerInstaller.Register(SceneName, Setup); }

        public static void Setup(Scene scene)
        {
            QuestSceneControllers.XriRig(scene);
        }
    }
}
