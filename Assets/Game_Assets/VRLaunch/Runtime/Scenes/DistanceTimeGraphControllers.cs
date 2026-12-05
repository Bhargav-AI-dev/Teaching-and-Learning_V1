using UnityEngine;
using UnityEngine.SceneManagement;

namespace TeachingAndLearning.VRLaunch.Scenes
{
    /// <summary>
    /// Quest controllers for Distance_Time_Graph (XRI rig). The lesson's SimpleHands hid the controller models and showed gloves
    /// instead; it is switched off before its Start and the gloves are hidden, so the XRI Starter Assets model shows in the hand
    /// with the rig's steadied near-far rays (stabilized attach, 20 degrees).
    /// </summary>
    public static class DistanceTimeGraphControllers
    {
        public const string SceneName = "Distance_Time_Graph";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Register() { QuestControllerInstaller.Register(SceneName, Setup); }

        public static void Setup(Scene scene)
        {
            QuestSceneControllers.Disable(scene, "SimpleHands");
            foreach (var glove in QuestSceneControllers.FindAll(scene, "Glove")) QuestSceneControllers.HideAll(glove);
            QuestSceneControllers.XriRig(scene);
        }
    }
}
