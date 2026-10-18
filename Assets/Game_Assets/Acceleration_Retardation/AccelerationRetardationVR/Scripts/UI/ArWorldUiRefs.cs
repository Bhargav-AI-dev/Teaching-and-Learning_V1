using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>Holds the presenters of the WorldUI prefab so the scene builder can wire them to the systems in one place.</summary>
    public sealed class ArWorldUiRefs : MonoBehaviour
    {
        public ArMissionHudPresenter hud;
        public ArSpeedTimeGraphPresenter consoleGraph;
        public ArSpeedTimeGraphPresenter boardGraph;
        public ArInstructionBoardPresenter board;
        public ArComfortSettingsPresenter comfort;
        public ArPausePresenter pause;
    }
}