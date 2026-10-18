using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation.EditorTools
{
    /// <summary>
    /// glTF is right-handed (+Y up, -Z forward); Unity is left-handed. The whole scene is reflected through the XY plane
    /// (Unity z = -glTF z): vertices and normals negate z, quaternions become (-x, -y, z, w), local matrices become R M R
    /// with R = diag(1, 1, -1), and triangle winding is reversed so front faces stay front faces.
    /// </summary>
    public static class ArGlbCoordinateConverter
    {
        public static Vector3 Position(Vector3 p) { return new Vector3(p.x, p.y, -p.z); }
        public static Vector3 Normal(Vector3 n) { return new Vector3(n.x, n.y, -n.z); }
        public static Vector3 Translation(Vector3 t) { return new Vector3(t.x, t.y, -t.z); }
        public static Quaternion Rotation(Quaternion q) { return new Quaternion(-q.x, -q.y, q.z, q.w); }
        public static Vector3 Scale(Vector3 s) { return s; }

        /// <summary>Reverses the winding of every triangle in place (swaps the 2nd and 3rd index).</summary>
        public static void FlipWinding(int[] triangles)
        {
            for (int i = 0; i + 2 < triangles.Length; i += 3)
            {
                int t = triangles[i + 1];
                triangles[i + 1] = triangles[i + 2];
                triangles[i + 2] = t;
            }
        }

        /// <summary>R * M * R for a glTF column-major matrix given as 16 floats.</summary>
        public static Matrix4x4 ConvertMatrix(float[] columnMajor)
        {
            var m = new Matrix4x4();
            for (int c = 0; c < 4; c++)
                for (int r = 0; r < 4; r++)
                    m[r, c] = columnMajor[c * 4 + r];
            var R = Matrix4x4.Scale(new Vector3(1f, 1f, -1f));
            return R * m * R;
        }

        /// <summary>Converts a glTF node transform (TRS or matrix) to a Unity local position, rotation and scale.</summary>
        public static void ConvertNodeTransform(ArGlbDocument.Node node, out Vector3 position, out Quaternion rotation, out Vector3 scale)
        {
            if (node.HasMatrix)
            {
                var m = ConvertMatrix(node.Matrix);
                position = new Vector3(m.m03, m.m13, m.m23);
                var cx = new Vector3(m.m00, m.m10, m.m20);
                var cy = new Vector3(m.m01, m.m11, m.m21);
                var cz = new Vector3(m.m02, m.m12, m.m22);
                scale = new Vector3(cx.magnitude, cy.magnitude, cz.magnitude);
                if (Vector3.Dot(Vector3.Cross(cx, cy), cz) < 0f) scale.x = -scale.x;
                var fwd = scale.z != 0f ? cz / scale.z : Vector3.forward;
                var up = scale.y != 0f ? cy / scale.y : Vector3.up;
                rotation = fwd.sqrMagnitude > 0f ? Quaternion.LookRotation(fwd, up) : Quaternion.identity;
                return;
            }
            position = node.Translation != null ? Translation(new Vector3(node.Translation[0], node.Translation[1], node.Translation[2])) : Vector3.zero;
            rotation = node.Rotation != null ? Rotation(new Quaternion(node.Rotation[0], node.Rotation[1], node.Rotation[2], node.Rotation[3])) : Quaternion.identity;
            scale = node.Scale != null ? Scale(new Vector3(node.Scale[0], node.Scale[1], node.Scale[2])) : Vector3.one;
        }
    }
}
