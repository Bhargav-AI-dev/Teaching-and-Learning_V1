using UnityEngine;
using UnityEngine.SceneManagement;

namespace TeachingAndLearning.VRLaunch.Scenes
{
    /// <summary>
    /// Quest controllers for Non_Unifrom_Motion (own grip-pose rig). The new "Quest Controller (Left/Right)" tracks the aim pose and holds
    /// the XRI Starter Assets model; the lesson's Left/Right Controller becomes its steadied ray, which NumXRInteractionBinder draws and
    /// points with. The lesson's glove ("Hand") models are hidden. Buttons stay as the lesson maps them.
    /// </summary>
    public static class NonUniformMotionControllers
    {
        public const string SceneName = "Non_Unifrom_Motion";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Register() { QuestControllerInstaller.Register(SceneName, Setup); }

        public static void Setup(Scene scene)
        {
            QuestSceneControllers.CustomRig(scene);
        }
    }
}
