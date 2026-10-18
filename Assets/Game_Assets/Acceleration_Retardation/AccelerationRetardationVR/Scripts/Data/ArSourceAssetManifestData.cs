using System;
using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>Provenance record of the single permitted source model plus the source-to-generated node manifest.</summary>
    [CreateAssetMenu(menuName = "Teaching & Learning/Acceleration/Source Asset Manifest", fileName = "ArSourceAssetManifest")]
    public sealed class ArSourceAssetManifestData : ScriptableObject
    {
        [Serializable]
        public sealed class NodeEntry
        {
            public int sourceNodeIndex;
            public string sourceName = string.Empty;
            public string generatedPath = string.Empty;
            public string note = string.Empty;
        }

        public string sourcePath = string.Empty;
        public long byteLength;
        public string sha256 = string.Empty;
        public string generator = string.Empty;
        public string gltfVersion = string.Empty;
        public int sceneIndexUsed;
        public bool sceneIndexWasMissing;
        public int nodeCount;
        public int meshCount;
        public int materialCount;
        public int sourceRendererCount;
        public int sourceTriangleCount;
        public string rightsNote = "No embedded author, copyright, licence or attribution metadata was supplied in the source file. No licence is claimed or invented here.";
        public List<NodeEntry> nodes = new List<NodeEntry>();
    }
}
