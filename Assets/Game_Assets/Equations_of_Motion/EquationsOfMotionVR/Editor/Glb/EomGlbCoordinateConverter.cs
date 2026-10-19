using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion.EditorTools
{
    /// <summary>
    /// glTF (right-handed, +Y up, +Z front, UV origin top-left) to Unity (left-handed, UV origin bottom-left).
    /// X is mirrored, so triangle winding is reversed. Tangent handedness: the X mirror and the V flip each reverse the
    /// bitangent, so the two cancel and tangent.w keeps its sign.
    /// </summary>
    public static class EomGlbCoordinateConverter
    {
        public static Vector3 Position(Vector3 p) { return new Vector3(-p.x, p.y, p.z); }
        public static Vector3 Direction(Vector3 n) { return new Vector3(-n.x, n.y, n.z); }
        public static Vector4 Tangent(Vector4 t) { return new Vector4(-t.x, t.y, t.z, t.w); }
        public static Vector2 Uv(Vector2 uv) { return new Vector2(uv.x, 1f - uv.y); }

        /// <summary>Reverses each triangle (a,b,c) to (a,c,b).</summary>
        public static void FlipWinding(int[] indices)
        {
            for (int i = 0; i + 2 < indices.Length; i += 3) { int t = indices[i + 1]; indices[i + 1] = indices[i + 2]; indices[i + 2] = t; }
        }

        static readonly Matrix4x4 Mirror = Matrix4x4.Scale(new Vector3(-1f, 1f, 1f));

        /// <summary>Change of basis for a glTF-space transform: S * M * S.</summary>
        public static Matrix4x4 Matrix(Matrix4x4 m) { return Mirror * m * Mirror; }

        /// <summary>Unity-space TRS of a glTF-space matrix (for hierarchy-preserving builders and tests).</summary>
        public static void Decompose(Matrix4x4 gltf, out Vector3 position, out Quaternion rotation, out Vector3 scale)
        {
            var u = Matrix(gltf);
            position = u.GetColumn(3);
            scale = new Vector3(u.GetColumn(0).magnitude, u.GetColumn(1).magnitude, u.GetColumn(2).magnitude);
            if (u.determinant < 0f) scale.x = -scale.x;
            rotation = Quaternion.LookRotation(u.GetColumn(2), u.GetColumn(1));
        }
    }
}