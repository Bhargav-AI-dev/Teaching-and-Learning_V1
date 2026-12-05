using UnityEngine;
using UnityEngine.SceneManagement;

namespace TeachingAndLearning.VRLaunch.Scenes
{
    /// <summary>
    /// Quest controllers for Distance_And_Displacement, the reference scene: XRI rig on the aim pose, the XRI Starter Assets model in the
    /// hand (from the rig prefab), shown while tracked, and the rig's steadied near-far rays (stabilized attach, 20 degrees).
    /// </summary>
    public static class DistanceAndDisplacementControllers
    {
        public const string SceneName = "Distance_And_Displacement";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Register() { QuestControllerInstaller.Register(SceneName, Setup); }

        public static void Setup(Scene scene)
        {
            QuestSceneControllers.XriRig(scene);
        }
    }
}
