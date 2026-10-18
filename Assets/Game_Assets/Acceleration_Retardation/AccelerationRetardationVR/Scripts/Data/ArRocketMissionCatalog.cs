using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>Catalog of the three mission definitions.</summary>
    [CreateAssetMenu(menuName = "Teaching & Learning/Acceleration/Mission Catalog", fileName = "ArMissionCatalog")]
    public sealed class ArRocketMissionCatalog : ScriptableObject
    {
        public List<ArRocketMissionDefinition> levels = new List<ArRocketMissionDefinition>();

        public int LevelCount { get { return levels.Count; } }

        /// <summary>Returns the definition for a 1-based level number, or null.</summary>
        public ArRocketMissionDefinition GetLevel(int level)
        {
            for (int i = 0; i < levels.Count; i++)
                if (levels[i] != null && levels[i].level == level) return levels[i];
            return null;
        }

        public ArRocketMissionVariant FindVariant(string variantId)
        {
            for (int i = 0; i < levels.Count; i++)
            {
                var v = levels[i] != null ? levels[i].Find(variantId) : null;
                if (v != null) return v;
            }
            return null;
        }
    }
}
