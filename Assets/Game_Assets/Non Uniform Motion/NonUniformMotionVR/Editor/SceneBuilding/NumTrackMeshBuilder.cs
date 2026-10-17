using System.Collections.Generic;
using UnityEngine;
using MK = TeachingAndLearning.NonUniformMotionVR.EditorTools.NumMeshKit;

namespace TeachingAndLearning.NonUniformMotionVR.EditorTools
{
    /// <summary>Red steel coaster track swept along the ride path (two tubular rails, a box spine, ties), dark steel
    /// supports to the ground, and glowing zone arrows that hug the rail.</summary>
    public static class NumTrackMeshBuilder
    {
        public const float Gauge = 1.1f;
        public const float RailRadius = 0.075f;

        static void Tube(MK.Builder b, NumTrackPath path, float from, float to, float step, Vector3 offset, float radius, int sides, int sub)
        {
            int n = Mathf.Max(2, Mathf.CeilToInt((to - from) / step) + 1);
            int baseIndex = b.VertexCount;
            for (int i = 0; i < n; i++)
            {
                float d = Mathf.Min(to, from + i * step);
                var f = path.Evaluate(d);
                Vector3 c = f.position + f.right * offset.x + f.up * offset.y;
                for (int s = 0; s < sides; s++)
                {
                    float a = s * Mathf.PI * 2f / sides;
                    Vector3 nrm = f.right * Mathf.Cos(a) + f.up * Mathf.Sin(a);
                    b.SmoothVertex(c + nrm * radius, nrm, new Vector2(s / (float)sides, d));
                }
            }
            for (int i = 0; i < n - 1; i++)
                for (int s = 0; s < sides; s++)
                {
                    int a0 = baseIndex + i * sides + s, a1 = baseIndex + i * sides + (s + 1) % sides;
                    int b0 = a0 + sides, b1 = a1 + sides;
                    b.Index(a0, b1, b0, sub); b.Index(a0, a1, b1, sub);
                }
        }

        /// <summary>Dark steel supports from the pack track's spine down to the ground (the pack has no standalone columns).</summary>
        public static void BuildSupports(NumTrackPath path, Transform parent, NumTerrainFunction terrain, float from, float to, string name)
        {
            var pal = NumMaterialLibraryBuilder.Materials();
            float L = to;
            // supports
            var sb = new MK.Builder();
            for (float d = from + 3f; d < L; d += 6.5f)
            {
                var f = path.Evaluate(d);
                Vector3 top = f.position - f.up * (NumPackTrackBuilder.SpineDepth * 0.9f);
                float ground = terrain.Height(top.x, top.z);
                float h = top.y - Mathf.Max(ground, -1.2f);
                if (h < 0.8f) continue;
                Vector3 baseP = new Vector3(top.x, Mathf.Max(ground, -1.2f), top.z);
                if (h > 7f)
                {
                    Vector3 side = Vector3.Cross(Vector3.up, f.tangent).normalized * Mathf.Min(1.6f, 0.6f + h * 0.06f);
                    Vector3 l0 = baseP - side, r0 = baseP + side;
                    sb.Beam(top, l0, 0.22f, 0); sb.Beam(top, r0, 0.22f, 0);
                    int braces = Mathf.FloorToInt(h / 3.5f);
                    for (int i = 1; i <= braces; i++)
                    {
                        float t0 = (i - 1f) / (braces + 1f), t1 = i / (braces + 1f);
                        Vector3 a = Vector3.Lerp(l0, top, t0), bb = Vector3.Lerp(r0, top, t1);
                        Vector3 c = Vector3.Lerp(r0, top, t0), dd = Vector3.Lerp(l0, top, t1);
                        sb.Beam(a, bb, 0.09f, 1); sb.Beam(c, dd, 0.09f, 1);
                        sb.Beam(dd, bb, 0.1f, 1);
                    }
                    sb.Box(l0 + Vector3.up * 0.2f, new Vector3(0.9f, 0.5f, 0.9f), Quaternion.identity, 2);
                    sb.Box(r0 + Vector3.up * 0.2f, new Vector3(0.9f, 0.5f, 0.9f), Quaternion.identity, 2);
                }
                else
                {
                    sb.Beam(top, baseP, 0.26f, 0);
                    sb.Box(baseP + Vector3.up * 0.2f, new Vector3(0.9f, 0.5f, 0.9f), Quaternion.identity, 2);
                }
            }
            var sm = MK.Store(sb.ToMesh("NUM_TrackSupports_" + name), "NUM_TrackSupports_" + name);
            var sgo = new GameObject("TrackSupports_" + name);
            sgo.transform.SetParent(parent, false);
            sgo.AddComponent<MeshFilter>().sharedMesh = sm;
            sgo.AddComponent<MeshRenderer>().sharedMaterials = new[] { pal.support, pal.supportLight, pal.concrete };
            sgo.isStatic = true;
        }

        /// <summary>Glowing ribbon arrow lying just above the rails from <paramref name="from"/> to <paramref name="to"/>.</summary>
        public static GameObject ZoneArrow(NumTrackPath path, Transform parent, string name, float from, float to, Material mat, float lift = 1.1f, float width = 0.55f)
        {
            var b = new MK.Builder();
            float head = Mathf.Min(3.2f, (to - from) * 0.3f);
            float shaftEnd = to - head;
            float step = 0.4f;
            int baseIndex = b.VertexCount;
            int n = Mathf.Max(2, Mathf.CeilToInt((shaftEnd - from) / step) + 1);
            for (int i = 0; i < n; i++)
            {
                float d = Mathf.Min(shaftEnd, from + i * step);
                var f = path.Evaluate(d);
                Vector3 c = f.position + f.up * lift;
                float w = width * 0.5f * Mathf.Clamp01((d - from) / 2f + 0.3f);
                b.SmoothVertex(c - f.right * w, f.up, Vector2.zero);
                b.SmoothVertex(c + f.right * w, f.up, Vector2.zero);
            }
            for (int i = 0; i < n - 1; i++)
            {
                int a = baseIndex + i * 2;
                b.Index(a, a + 2, a + 1); b.Index(a + 1, a + 2, a + 3);
                b.Index(a, a + 1, a + 2); b.Index(a + 1, a + 3, a + 2);
            }
            var fh = path.Evaluate(shaftEnd);
            var ft = path.Evaluate(to);
            Vector3 h0 = fh.position + fh.up * lift - fh.right * width * 1.2f, h1 = fh.position + fh.up * lift + fh.right * width * 1.2f, tip = ft.position + ft.up * lift;
            b.Tri(h0, tip, h1); b.Tri(h0, h1, tip);
            var mesh = MK.Store(b.ToMesh("NUM_Zone_" + name), "NUM_Zone_" + name);
            var go = new GameObject("ZoneArrow_" + name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }
    }
}