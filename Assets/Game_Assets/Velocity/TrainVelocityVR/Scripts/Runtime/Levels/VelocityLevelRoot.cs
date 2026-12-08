using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>One level's root: its definition, measured rails, objective and alternative scenery layouts.</summary>
    public sealed class VelocityLevelRoot : MonoBehaviour
    {
        [SerializeField] VelocityLevelDefinition definition;
        [SerializeField] VelocityRailPath[] rails = new VelocityRailPath[0];
        [SerializeField] VelocityLevelObjectiveBase objective;
        [SerializeField] GameObject[] sceneryLayouts = new GameObject[0];

        public VelocityLevelDefinition Definition => definition;
        public VelocityLevelObjectiveBase Objective => objective;
        public int RailCount => rails.Length;
        public VelocityRailPath Rail(int index) { return rails.Length == 0 ? null : rails[Mathf.Clamp(index, 0, rails.Length - 1)]; }

        public void Configure(VelocityLevelDefinition levelDefinition, VelocityRailPath[] levelRails, VelocityLevelObjectiveBase levelObjective, GameObject[] layouts)
        {
            definition = levelDefinition;
            rails = levelRails;
            objective = levelObjective;
            sceneryLayouts = layouts ?? new GameObject[0];
        }

        /// <summary>Plays a student's planned variants: a runtime copy of the definition (null = keep the current one).</summary>
        public void UseDefinition(VelocityLevelDefinition levelDefinition) { if (levelDefinition != null) definition = levelDefinition; }

        public void SetSceneryLayout(int index)
        {
            if (sceneryLayouts.Length == 0) return;
            int pick = Mathf.Abs(index) % sceneryLayouts.Length;
            for (int i = 0; i < sceneryLayouts.Length; i++) if (sceneryLayouts[i] != null) sceneryLayouts[i].SetActive(i == pick);
        }
    }
}