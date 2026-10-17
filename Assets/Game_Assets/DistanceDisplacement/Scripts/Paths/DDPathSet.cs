using UnityEngine;

namespace DistanceDisplacement
{
    /// <summary>All paths in the scene, looked up by id (L1_A, L1_B, L1_C, L2_Detour, L3_Out, L3_Return).</summary>
    public sealed class DDPathSet : MonoBehaviour
    {
        public DDPath[] paths = new DDPath[0];

        public DDPath Get(string id)
        {
            foreach (var p in paths) if (p != null && p.pathId == id) return p;
            return null;
        }
    }
}
