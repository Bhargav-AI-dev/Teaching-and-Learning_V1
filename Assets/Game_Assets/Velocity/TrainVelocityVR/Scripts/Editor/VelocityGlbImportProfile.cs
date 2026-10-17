using System;
using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.VelocityVR.EditorTools
{
    /// <summary>A world-space (glTF metres) translation applied to one node subtree, e.g. to couple two cab cars.</summary>
    [Serializable]
    public struct VelocityGlbNodeOffset
    {
        public string nodeName;
        public Vector3 offset;
    }

    /// <summary>Import settings for one supplied GLB: scale, node exclusions/inclusions, texture limits and output names.</summary>
    [CreateAssetMenu(menuName = "Velocity VR/GLB Import Profile", fileName = "VelocityGlbImportProfile")]
    public sealed class VelocityGlbImportProfile : ScriptableObject
    {
        public string sourceAssetPath = "Assets/Game_Assets/Velocity/Track_1.glb";
        public string outputName = "Velocity_Track1";
        [Min(0.0001f)] public float uniformScale = 1f;
        [Tooltip("Nodes (and their subtrees) left out of the generated prefab.")]
        public List<string> excludedNodes = new List<string>();
        [Tooltip("If not empty, only these mesh nodes (by name) are imported.")]
        public List<string> includeOnlyMeshNodes = new List<string>();
        public List<VelocityGlbNodeOffset> nodeOffsets = new List<VelocityGlbNodeOffset>();
        [Tooltip("Move the result so its footprint is centred on X/Z and it rests on Y = 0.")]
        public bool recentreBottom = true;
        [Tooltip("One child renderer per material (needed for per-part tinting).")]
        public bool childPerMaterial = true;
        [Range(256, 4096)] public int maxTextureSize = 2048;
        [Tooltip("Resize generated texture copies to maxTextureSize on disk (source bytes are never changed).")]
        public bool resizeTextureCopies = true;
        [Range(256, 4096)] public int androidMaxTextureSize = 1024;
        public bool enableEmissionOnTintable;
        public List<string> tintableMaterials = new List<string>();
        [Tooltip("Optional cap on glTF metallicFactor so flat-lit rails do not turn black without probes.")]
        [Range(0f, 1f)] public float metallicCap = 1f;
    }
}