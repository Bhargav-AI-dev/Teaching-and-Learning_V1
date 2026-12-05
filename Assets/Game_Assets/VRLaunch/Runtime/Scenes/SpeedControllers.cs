using UnityEngine;
using UnityEngine.SceneManagement;

namespace TeachingAndLearning.VRLaunch.Scenes
{
    /// <summary>
    /// Quest controllers for Speed (XRI rig). The Quest 2 models saved on its controllers (with GripPoseVisual) are switched off and the
    /// rig's XRI Starter Assets model is shown instead, with the rig's steadied near-far rays (stabilized attach, 20 degrees). The
    /// desktop gloves (Hand_L / Hand_R) belong to the no-headset rig and are left alone.
    /// </summary>
    public static class SpeedControllers
    {
        public const string SceneName = "Speed";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Register() { QuestControllerInstaller.Register(SceneName, Setup); }

        public static void Setup(Scene scene)
        {
            QuestSceneControllers.XriRig(scene);
        }
    }
}
