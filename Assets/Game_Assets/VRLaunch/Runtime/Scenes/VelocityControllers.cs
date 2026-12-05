using UnityEngine;
using UnityEngine.SceneManagement;

namespace TeachingAndLearning.VRLaunch.Scenes
{
    /// <summary>
    /// Quest controllers for Velocity (own grip-pose rig). The new "Quest Controller (Left/Right)" tracks the aim pose and holds the XRI
    /// Starter Assets model; LeftController / RightController become its steadied ray, which VelocityXRTrainControlInput draws (left
    /// hand's Ray and RayHit) and points with. The old controller, glove and hand-label models under "Visuals" are hidden. Buttons stay
    /// as the lesson maps them.
    /// </summary>
    public static class VelocityControllers
    {
        public const string SceneName = "Velocity";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Register() { QuestControllerInstaller.Register(SceneName, Setup); }

        public static void Setup(Scene scene)
        {
            QuestSceneControllers.CustomRig(scene);
        }
    }
}
