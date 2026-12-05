using UnityEngine;
using UnityEngine.SceneManagement;

namespace TeachingAndLearning.VRLaunch.Scenes
{
    /// <summary>
    /// Quest controllers for Unfirom_Motion (own grip-pose rig). The new "Quest Controller (Left/Right)" tracks the aim pose and holds the
    /// XRI Starter Assets model; LeftController / RightController become its steadied ray. The lesson's pointer ray and held ball ride on
    /// LeftHandSmoothed / RightHandSmoothed, so those followers switch from their own UniformSmoothFollow to the same steadied ray rule,
    /// and their hand proxy models ("Visuals") are hidden. Buttons stay as the lesson maps them.
    /// </summary>
    public static class UniformMotionControllers
    {
        public const string SceneName = "Unfirom_Motion";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Register() { QuestControllerInstaller.Register(SceneName, Setup); }

        public static void Setup(Scene scene)
        {
            var controllers = QuestSceneControllers.CustomRig(scene);
            string[] followers = { "LeftHandSmoothed", "RightHandSmoothed" };
            for (int i = 0; i < 2; i++)
                foreach (var follower in QuestSceneControllers.FindAll(scene, followers[i]))
                {
                    QuestSceneControllers.Steady(follower, controllers[i], "UniformSmoothFollow");
                    var visuals = follower.Find("Visuals");
                    QuestSceneControllers.HideAll(visuals);
                }
        }
    }
}
