using UnityEngine;
using UnityEngine.SceneManagement;

namespace TeachingAndLearning.VRLaunch.Scenes
{
    /// <summary>
    /// Quest controllers for Equations_of_Motion (own grip-pose rig). The new "Quest Controller (Left/Right)" tracks the aim pose and holds
    /// the XRI Starter Assets model; the lesson's Left/Right Controller becomes its steadied ray, so EomXRInputBridge's rays, block grabs
    /// and the blaster on BlasterMount follow where the hand points. Buttons stay as the lesson maps them.
    /// </summary>
    public static class EquationsOfMotionControllers
    {
        public const string SceneName = "Equations_of_Motion";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Register() { QuestControllerInstaller.Register(SceneName, Setup); }

        public static void Setup(Scene scene)
        {
            QuestSceneControllers.CustomRig(scene);
        }
    }
}
