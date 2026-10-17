using UnityEngine;

namespace DistanceDisplacement
{
    /// <summary>Waves a small flag mesh on the CPU (a few dozen vertices, so it is cheap). The pole edge stays fixed.</summary>
    [RequireComponent(typeof(MeshFilter))]
    public sealed class DDFlagWave : MonoBehaviour
    {
        public float amplitude = 0.08f;
        public float frequency = 2.2f;
        public float wavelength = 0.9f;
        Mesh mesh;
        Vector3[] rest, moved;
        float width = 1f;

        void Start()
        {
            var filter = GetComponent<MeshFilter>();
            mesh = Instantiate(filter.sharedMesh);
            mesh.MarkDynamic();
            filter.sharedMesh = mesh;
            rest = mesh.vertices;
            moved = new Vector3[rest.Length];
            foreach (var v in rest) width = Mathf.Max(width, v.x);
        }

        void Update()
        {
            if (mesh == null) return;
            float t = Time.time * frequency;
            for (int i = 0; i < rest.Length; i++)
            {
                var v = rest[i];
                float k = Mathf.Clamp01(v.x / width);
                v.z += Mathf.Sin(t - v.x / wavelength * 6.283f) * amplitude * k;
                v.y += Mathf.Sin(t * 0.7f - v.x * 2f) * amplitude * 0.25f * k;
                moved[i] = v;
            }
            mesh.vertices = moved;
            mesh.RecalculateNormals();
        }
    }
}
