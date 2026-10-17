using TMPro;
using UnityEngine;

namespace DistanceDisplacement
{
    /// <summary>
    /// The glowing BLUE straight arrow on the ground from the start point to the player, with its length at
    /// the midpoint. It ignores the path. Below 15 cm it collapses into a dot.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class DisplacementArrow : MonoBehaviour
    {
        public DisplacementTracker tracker;
        public TMP_Text label;
        public Transform dot;
        public Transform viewer;
        public float height = 0.07f;
        public float shaftWidth = 0.18f;
        public float headLength = 0.55f;
        public float headWidth = 0.55f;
        public bool visible;
        public bool strongGlow;
        Mesh mesh;
        MeshRenderer meshRenderer;
        MaterialPropertyBlock block;
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        static readonly Color Blue = new Color(0.18f, 0.44f, 0.88f);

        void Awake()
        {
            mesh = new Mesh { name = "Displacement arrow" };
            mesh.MarkDynamic();
            GetComponent<MeshFilter>().sharedMesh = mesh;
            meshRenderer = GetComponent<MeshRenderer>();
        }

        public void Show(bool on) { visible = on; if (!on) Apply(Vector3.zero, Vector3.zero, false); }

        void LateUpdate()
        {
            if (tracker == null) return;
            if (!visible) { Apply(Vector3.zero, Vector3.zero, false); return; }
            var a = tracker.start;
            Apply(a, a + tracker.Vector, true);
        }

        /// <summary>Draws the arrow from a to b (world, y ignored). Public for previews and tests.</summary>
        public void Apply(Vector3 a, Vector3 b, bool on)
        {
            if (mesh == null) Awake();
            a.y = height; b.y = height;
            var v = b - a; float len = v.magnitude;
            bool arrow = on && len >= 0.15f;
            meshRenderer.enabled = arrow;
            if (dot != null) { dot.gameObject.SetActive(on && !arrow); dot.position = new Vector3(a.x, height, a.z); }
            if (label != null) label.gameObject.SetActive(on);
            if (!on) return;
            if (label != null)
            {
                label.text = (len < 0.05f ? 0f : len).ToString("0.#") + " m";
                var mid = (a + b) * 0.5f + Vector3.up * 0.45f;
                label.transform.position = mid;
                var cam = viewer != null ? viewer : (Camera.main != null ? Camera.main.transform : null);
                if (cam != null)
                {
                    var look = DDPath.Flat(label.transform.position - cam.position);
                    if (look.sqrMagnitude > 1e-4f) label.transform.rotation = Quaternion.LookRotation(look, Vector3.up);
                }
            }
            if (block == null) block = new MaterialPropertyBlock();
            meshRenderer.GetPropertyBlock(block);
            float pulse = strongGlow ? 2.2f + 0.8f * Mathf.Sin(Time.time * 4f) : 1.2f;
            block.SetColor(EmissionId, Blue * pulse);
            meshRenderer.SetPropertyBlock(block);
            if (!arrow) return;
            var dir = v / len;
            var side = new Vector3(-dir.z, 0f, dir.x);
            float head = Mathf.Min(headLength, len * 0.5f);
            var neck = b - dir * head;
            var verts = new[]
            {
                a - side * shaftWidth * 0.5f, a + side * shaftWidth * 0.5f,
                neck + side * shaftWidth * 0.5f, neck - side * shaftWidth * 0.5f,
                neck - side * headWidth * 0.5f, neck + side * headWidth * 0.5f, b
            };
            for (int i = 0; i < verts.Length; i++) verts[i] = transform.InverseTransformPoint(verts[i]);
            mesh.Clear();
            mesh.vertices = verts;
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2, 4, 6, 5 };
            mesh.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            mesh.RecalculateBounds();
        }
    }
}
