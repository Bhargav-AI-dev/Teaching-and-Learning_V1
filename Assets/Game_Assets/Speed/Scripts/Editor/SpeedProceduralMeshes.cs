// SpeedProceduralMeshes: low-poly mesh generation for the builder (rounded boxes, UV-scaled boxes, quads, the parcel with
// tape/barcode/icon sub-meshes, the scrolling belt surface) and the straightened copy of the supplied conveyor FBX
// (user decision: the FBX is an inclined, rod-hung conveyor; its import is never changed, a flattened copy is written).
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpeedParcelSort.Editor
{
    public sealed class MeshBuilder
    {
        public readonly List<Vector3> v = new List<Vector3>();
        public readonly List<Vector3> n = new List<Vector3>();
        public readonly List<Vector2> uv = new List<Vector2>();
        public readonly List<List<int>> sub = new List<List<int>>();

        List<int> Sub(int i) { while (sub.Count <= i) sub.Add(new List<int>()); return sub[i]; }

        public int Vert(Vector3 p, Vector3 nn, Vector2 t) { v.Add(p); n.Add(nn); uv.Add(t); return v.Count - 1; }

        /// <summary>Adds a triangle whose front face points along 'outward' (winding fixed automatically).</summary>
        public void Tri(int s, int a, int b, int c, Vector3 outward)
        {
            var l = Sub(s);
            if (Vector3.Dot(Vector3.Cross(v[b] - v[a], v[c] - v[a]), outward) >= 0f) { l.Add(a); l.Add(b); l.Add(c); }
            else { l.Add(a); l.Add(c); l.Add(b); }
        }

        /// <summary>Quad centred at c spanning right*w and up*h; its front faces -cross direction = normal.</summary>
        public void Quad(int s, Vector3 c, Vector3 right, Vector3 up, float w, float h, Vector3 normal, Rect? uvRect = null)
        {
            Rect r = uvRect ?? new Rect(0, 0, 1, 1);
            Vector3 hr = right.normalized * (w * 0.5f), hu = up.normalized * (h * 0.5f);
            int a = Vert(c - hr - hu, normal, new Vector2(r.xMin, r.yMin));
            int b = Vert(c + hr - hu, normal, new Vector2(r.xMax, r.yMin));
            int d = Vert(c + hr + hu, normal, new Vector2(r.xMax, r.yMax));
            int e = Vert(c - hr + hu, normal, new Vector2(r.xMin, r.yMax));
            Tri(s, a, b, d, normal); Tri(s, a, d, e, normal);
        }

        /// <summary>Axis-aligned box (optionally rotated). uvPerMetre &gt; 0 maps U to the box's local Z length (for stripes).</summary>
        public void Box(int s, Vector3 center, Vector3 size, Quaternion rot, float uvPerMetre = 0f)
        {
            Vector3 h = size * 0.5f;
            Vector3[] dirs = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            foreach (var d in dirs)
            {
                Vector3 up = Mathf.Abs(d.y) > 0.5f ? Vector3.forward : Vector3.up;
                Vector3 right = Vector3.Cross(up, d);
                float w = Mathf.Abs(Vector3.Dot(right, size)), hh = Mathf.Abs(Vector3.Dot(up, size));
                Vector3 c = center + rot * Vector3.Scale(d, h);
                Rect r = new Rect(0, 0, 1, 1);
                if (uvPerMetre > 0f)
                {
                    float lenAlongRight = Mathf.Abs(right.z) > 0.5f ? size.z : (Mathf.Abs(up.z) > 0.5f ? 0f : 0f);
                    if (Mathf.Abs(right.z) > 0.5f) r = new Rect(0, 0, size.z * uvPerMetre, 1);
                    else if (Mathf.Abs(up.z) > 0.5f) r = new Rect(0, 0, 1, size.z * uvPerMetre);
                    else r = new Rect(0, 0, w * uvPerMetre, 1);
                    if (lenAlongRight < 0f) r = new Rect(0, 0, 1, 1);
                }
                Quad(s, c, rot * right, rot * up, w, hh, rot * d, r);
            }
        }

        /// <summary>Rounded box: cube grid points pulled onto an inner box + radius (smooth bevel normals).</summary>
        public void RoundedBox(int s, Vector3 center, Vector3 size, float radius, Quaternion rot)
        {
            Vector3 h = size * 0.5f;
            radius = Mathf.Min(radius, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.95f);
            Vector3 inner = h - Vector3.one * radius;
            for (int axis = 0; axis < 3; axis++)
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    int ua = (axis + 1) % 3, va = (axis + 2) % 3;
                    float[] cu = Coords(h[ua], radius), cv = Coords(h[va], radius);
                    var idx = new int[cu.Length, cv.Length];
                    Vector3 faceN = Vector3.zero; faceN[axis] = sign;
                    for (int i = 0; i < cu.Length; i++)
                        for (int j = 0; j < cv.Length; j++)
                        {
                            Vector3 q = Vector3.zero;
                            q[axis] = sign * h[axis]; q[ua] = cu[i]; q[va] = cv[j];
                            Vector3 cl = new Vector3(Mathf.Clamp(q.x, -inner.x, inner.x), Mathf.Clamp(q.y, -inner.y, inner.y), Mathf.Clamp(q.z, -inner.z, inner.z));
                            Vector3 dir = q - cl;
                            Vector3 nn = dir.sqrMagnitude > 1e-12f ? dir.normalized : faceN;
                            Vector3 p = cl + nn * radius;
                            Vector2 t = new Vector2(cu[i] / (2 * h[ua]) + 0.5f, cv[j] / (2 * h[va]) + 0.5f);
                            idx[i, j] = Vert(center + rot * p, rot * nn, t);
                        }
                    Vector3 outN = rot * faceN;
                    for (int i = 0; i < cu.Length - 1; i++)
                        for (int j = 0; j < cv.Length - 1; j++)
                        {
                            Tri(s, idx[i, j], idx[i + 1, j], idx[i + 1, j + 1], outN);
                            Tri(s, idx[i, j], idx[i + 1, j + 1], idx[i, j + 1], outN);
                        }
                }
        }

        static float[] Coords(float h, float r)
        {
            if (r <= 1e-5f) return new[] { -h, h };
            return new[] { -h, -h + r * 0.3f, -h + r, h - r, h - r * 0.3f, h };
        }

        public void Append(Mesh m, Matrix4x4 t, int targetSub)
        {
            var mv = m.vertices; var mn = m.normals; var mu = m.uv;
            int baseI = v.Count;
            for (int i = 0; i < mv.Length; i++)
            {
                v.Add(t.MultiplyPoint3x4(mv[i]));
                n.Add(mn.Length > i ? t.MultiplyVector(mn[i]).normalized : Vector3.up);
                uv.Add(mu.Length > i ? mu[i] : Vector2.zero);
            }
            var l = Sub(targetSub);
            for (int s = 0; s < m.subMeshCount; s++) foreach (var k in m.GetTriangles(s)) l.Add(baseI + k);
        }

        public Mesh ToMesh(string name)
        {
            var m = new Mesh { name = name };
            if (v.Count > 65000) m.indexFormat = IndexFormat.UInt32;
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv);
            m.subMeshCount = sub.Count;
            for (int i = 0; i < sub.Count; i++) m.SetTriangles(sub[i], i);
            m.RecalculateBounds();
            m.RecalculateTangents();
            return m;
        }
    }

    public static class SpeedProceduralMeshes
    {
        public const string Dir = "Assets/Game_Assets/Speed/Generated/Meshes/";

        public static Mesh Save(Mesh m)
        {
            Directory.CreateDirectory(Dir);
            string path = Dir + m.name + ".asset";
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (old != null) { EditorUtility.CopySerialized(m, old); EditorUtility.SetDirty(old); return old; }
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        public static Mesh RoundedBox(string name, Vector3 size, float r)
        {
            var b = new MeshBuilder();
            b.RoundedBox(0, Vector3.zero, size, r, Quaternion.identity);
            return Save(b.ToMesh(name));
        }

        public static Mesh StripedBox(string name, Vector3 size, float period)
        {
            var b = new MeshBuilder();
            b.Box(0, Vector3.zero, size, Quaternion.identity, 1f / period);
            return Save(b.ToMesh(name));
        }

        /// <summary>Belt surface: one quad, local z 0..length, UV v = z / tile so the scroll offset is in belt metres.</summary>
        public static Mesh BeltSurface(float width, float length, float tile)
        {
            var b = new MeshBuilder();
            b.Quad(0, new Vector3(0, 0, length * 0.5f), Vector3.right, Vector3.forward, width, length, Vector3.up, new Rect(0, 0, 1, length / tile));
            return Save(b.ToMesh("BeltSurface"));
        }

        /// <summary>Parcel: 0.28 m rounded cube (1 cm bevel) + tape (sub 1) + barcode labels on +-X (sub 2) + shape icons on top/front (sub 3).</summary>
        public static Mesh Parcel()
        {
            const float s = 0.28f, hs = 0.14f, e = 0.0025f;
            var b = new MeshBuilder();
            b.RoundedBox(0, Vector3.zero, Vector3.one * s, 0.01f, Quaternion.identity);
            // tape: over the top (along z) and down the front and back
            b.Quad(1, new Vector3(0, hs + e, 0), Vector3.right, Vector3.forward, 0.08f, s - 0.004f, Vector3.up);
            b.Quad(1, new Vector3(0, hs - 0.06f, -hs - e), Vector3.right, Vector3.up, 0.08f, 0.12f, Vector3.back);
            b.Quad(1, new Vector3(0, hs - 0.06f, hs + e), Vector3.left, Vector3.up, 0.08f, 0.12f, Vector3.forward);
            // barcode labels on +-X and on the front lower right
            b.Quad(2, new Vector3(hs + e, -0.03f, 0f), Vector3.forward, Vector3.up, 0.15f, 0.08f, Vector3.right);
            b.Quad(2, new Vector3(-hs - e, -0.03f, 0f), Vector3.back, Vector3.up, 0.15f, 0.08f, Vector3.left);
            b.Quad(2, new Vector3(0.065f, -0.075f, -hs - e), Vector3.right, Vector3.up, 0.10f, 0.055f, Vector3.back);
            // shape icons: top (beside the tape) and front (left of the barcode)
            b.Quad(3, new Vector3(-0.085f, hs + e, -0.06f), Vector3.right, Vector3.forward, 0.065f, 0.065f, Vector3.up);
            b.Quad(3, new Vector3(-0.075f, -0.055f, -hs - e), Vector3.right, Vector3.up, 0.065f, 0.065f, Vector3.back);
            return Save(b.ToMesh("Parcel"));
        }

        public static Mesh Primitive(PrimitiveType t)
        {
            var go = GameObject.CreatePrimitive(t);
            var m = go.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(go);
            return m;
        }

        // ---------------- conveyor FBX ----------------
        public sealed class ConveyorResult
        {
            public Mesh mesh;
            public string report;
        }

        /// <summary>
        /// Reads the supplied conveyor mesh (read-only), finds its long axis, removes the ~10 degree incline with a vertical
        /// shear (rods stay vertical), turns the rods downward as legs, maps long axis to Z, scales uniformly so the frame is
        /// 0.66 m wide, then Z-only to exactly 'length', and puts the belt top at local y = 0.
        /// </summary>
        public static ConveyorResult StraightenConveyor(string fbxPath, float width, float length)
        {
            var src = AssetDatabase.LoadAllAssetsAtPath(fbxPath).OfType<Mesh>().FirstOrDefault();
            var sb = new StringBuilder();
            sb.AppendLine("Conveyor FBX report - " + System.DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
            sb.AppendLine("Source: " + fbxPath + "  (import settings untouched; read-only)");
            if (src == null) { sb.AppendLine("ERROR: no mesh found"); return new ConveyorResult { report = sb.ToString() }; }
            Vector3[] pv = src.vertices; Vector3[] pn = src.normals; Vector2[] puv = src.uv;
            Bounds bb = src.bounds;
            sb.AppendLine("Mesh '" + src.name + "': " + pv.Length + " vertices, " + src.subMeshCount + " sub-mesh(es)");
            sb.AppendLine("Measured mesh bounds (mesh units): size " + bb.size.ToString("F3") + " centre " + bb.center.ToString("F3"));

            int L = 0;
            for (int i = 1; i < 3; i++) if (bb.size[i] > bb.size[L]) L = i;
            int a1 = (L + 1) % 3, a2 = (L + 2) % 3;
            int H = bb.size[a1] >= bb.size[a2] ? a1 : a2;
            int Wd = H == a1 ? a2 : a1;
            string[] nm = { "X", "Y", "Z" };
            sb.AppendLine("Long axis " + nm[L] + ", height axis " + nm[H] + " (rods + incline), width axis " + nm[Wd]);

            double ml = 0, mh = 0; foreach (var p in pv) { ml += p[L]; mh += p[H]; } ml /= pv.Length; mh /= pv.Length;
            double cov = 0, var = 0; foreach (var p in pv) { cov += (p[L] - ml) * (p[H] - mh); var += (p[L] - ml) * (p[L] - ml); }
            float slope = (float)(cov / var);
            sb.AppendLine("Incline: slope " + slope.ToString("F4") + " = " + (Mathf.Atan(slope) * Mathf.Rad2Deg).ToString("F2") + " deg -> removed by vertical shear");

            var hs = new float[pv.Length];
            for (int i = 0; i < pv.Length; i++) hs[i] = pv[i][H] - slope * (pv[i][L] - (float)ml);
            var sorted = (float[])hs.Clone(); System.Array.Sort(sorted);
            float med = sorted[sorted.Length / 2], hmin = sorted[0], hmax = sorted[sorted.Length - 1];
            bool rodsUp = (hmax - med) > (med - hmin);
            float flip = rodsUp ? -1f : 1f;
            sb.AppendLine("Rods/hangers point " + (rodsUp ? "UP (hangers) -> rotated 180 deg about the long axis to become legs" : "DOWN (legs) -> kept"));

            // linear map: x = flip*w, y = flip*(h - slope*l), z = l  (before scaling)
            var M = Matrix4x4.zero;
            M[0, Wd] = flip;
            M[1, H] = flip; M[1, L] = -flip * slope;
            M[2, L] = 1f;
            M[3, 3] = 1f;
            float det = M.determinant;
            var outV = new Vector3[pv.Length];
            for (int i = 0; i < pv.Length; i++) outV[i] = M.MultiplyPoint3x4(pv[i]);
            Bounds ob = new Bounds(outV[0], Vector3.zero);
            foreach (var p in outV) ob.Encapsulate(p);
            float uni = width / ob.size.x;
            float zLen = ob.size.z * uni;
            float zScale = length / zLen;
            sb.AppendLine("Flattened size (mesh units): " + ob.size.ToString("F3"));
            sb.AppendLine("Uniform scale to frame width " + width + " m: " + uni.ToString("F5") + "  -> module length " + zLen.ToString("F3") + " m");
            sb.AppendLine("Z-only scale to cover " + length + " m (z 0.25 -> 8.25): " + zScale.ToString("F4") + "  (one module)");
            var S = Matrix4x4.Scale(new Vector3(uni, uni, uni * zScale));
            var T = Matrix4x4.Translate(new Vector3(-ob.center.x, -ob.max.y, -ob.min.z));
            var full = S * T * M;
            var nrmM = full.inverse.transpose;
            var fv = new Vector3[pv.Length]; var fn = new Vector3[pv.Length];
            for (int i = 0; i < pv.Length; i++)
            {
                fv[i] = full.MultiplyPoint3x4(pv[i]);
                fn[i] = pn.Length > i ? nrmM.MultiplyVector(pn[i]).normalized : Vector3.up;
            }
            var m = new Mesh { name = "ConveyorFrame_Straight" };
            if (fv.Length > 65000) m.indexFormat = IndexFormat.UInt32;
            m.vertices = fv; m.normals = fn;
            if (puv.Length == fv.Length) m.uv = puv;
            m.subMeshCount = src.subMeshCount;
            for (int s = 0; s < src.subMeshCount; s++)
            {
                var tris = src.GetTriangles(s);
                if (det < 0f) for (int k = 0; k < tris.Length; k += 3) { int t = tris[k + 1]; tris[k + 1] = tris[k + 2]; tris[k + 2] = t; }
                m.SetTriangles(tris, s);
            }
            m.RecalculateBounds();
            m.RecalculateTangents();
            sb.AppendLine("Result bounds (m): size " + m.bounds.size.ToString("F3") + "  min " + m.bounds.min.ToString("F3") + "  max " + m.bounds.max.ToString("F3"));
            sb.AppendLine("Winding " + (det < 0f ? "flipped (mirror map)" : "kept") + ". Belt top at local y = 0; placed at y = 0.898 so the overlay sits at 0.900.");
            sb.AppendLine("Texture: FBX asks for 'Conveyor Belt.png' (space); file is 'Conveyor_Belt.png' (underscore). Not renamed; M_ConveyorFrame.mat uses it as Base Map.");
            return new ConveyorResult { mesh = Save(m), report = sb.ToString() };
        }
    }
}