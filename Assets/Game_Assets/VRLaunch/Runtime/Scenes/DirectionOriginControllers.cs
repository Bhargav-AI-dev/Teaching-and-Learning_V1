using UnityEngine;
using UnityEngine.SceneManagement;

namespace TeachingAndLearning.VRLaunch.Scenes
{
    /// <summary>
    /// Quest controllers for Direction_Origin (XRI rig from the Number Line Playground): aim-pose tracking, the XRI Starter Assets model
    /// in the hand, shown while tracked, and the rig's own steadied near-far rays (stabilized attach, 20 degrees).
    /// </summary>
    public static class DirectionOriginControllers
    {
        public const string SceneName = "Direction_Origin";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Register() { QuestControllerInstaller.Register(SceneName, Setup); }

        public static void Setup(Scene scene)
        {
            QuestSceneControllers.XriRig(scene);
        }
    }
}
