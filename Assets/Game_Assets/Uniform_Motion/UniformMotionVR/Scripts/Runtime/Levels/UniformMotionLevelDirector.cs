using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>Activates exactly one level root and its controller.</summary>
    public sealed class UniformMotionLevelDirector : MonoBehaviour
    {
        [SerializeField] internal UniformMotionLevelControllerBase[] levels = new UniformMotionLevelControllerBase[3];
        [SerializeField] internal GameObject[] railObjects = new GameObject[0];

        public UniformMotionLevelControllerBase Current { get; private set; }

        public UniformMotionLevelControllerBase Get(UniformMotionLevelId id) { return levels[(int)id]; }

        public UniformMotionLevelControllerBase Activate(UniformMotionLevelId id)
        {
            for (int i = 0; i < levels.Length; i++) if (i != (int)id && levels[i] != null) levels[i].Deactivate();
            for (int i = 0; i < railObjects.Length; i++) if (railObjects[i] != null) railObjects[i].SetActive(id != UniformMotionLevelId.Level1StationaryTargets);
            Current = levels[(int)id];
            Current.Activate();
            return Current;
        }

        public int ActiveRootCount
        {
            get { int n = 0; for (int i = 0; i < levels.Length; i++) if (levels[i] != null && levels[i].RootActive) n++; return n; }
        }
    }
}