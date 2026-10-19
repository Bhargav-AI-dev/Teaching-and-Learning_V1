using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion.EditorTools
{
    /// <summary>One converted primitive in Unity space (node transforms baked in).</summary>
    public sealed class EomGlbMeshData
    {
        public string Name = string.Empty;
        public Vector3[] Positions;
        public Vector3[] Normals;
        public Vector4[] Tangents;
        public Vector2[] Uv;
        public int[] Indices;
        public int Material = -1;
        public int TriangleCount { get { return Indices == null ? 0 : Indices.Length / 3; } }
    }
}