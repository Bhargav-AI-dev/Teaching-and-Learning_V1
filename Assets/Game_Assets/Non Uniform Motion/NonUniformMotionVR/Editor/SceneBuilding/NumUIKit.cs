using TMPro;
using UnityEngine;
using MK = TeachingAndLearning.NonUniformMotionVR.EditorTools.NumMeshKit;
using ML = TeachingAndLearning.NonUniformMotionVR.EditorTools.NumMaterialLibraryBuilder;

namespace TeachingAndLearning.NonUniformMotionVR.EditorTools
{
    /// <summary>Editor helpers for world-space UI in the reference style (navy faces, thick warm-brown bevelled frames,
    /// yellow headings, white body text, cyan numbers) and the design-view screen mapping.</summary>
    public static class NumUIKit
    {
        public const int UILayer = 5;
        public static readonly Color Yellow = ML.Hex(0xFFC928);
        public static readonly Color Cyan = ML.Hex(0x3FD8F0);
        public static readonly Color White = ML.Hex(0xF4F6FA);
        public static readonly Color Blue = ML.Hex(0x1E7FE0);
        public static readonly Color Green = ML.Hex(0x2EA44F);
        public static readonly Color Orange = ML.Hex(0xE98A1C);
        public static readonly Color Grey = ML.Hex(0x4A5468);
        public static readonly Color Red = ML.Hex(0xD9342B);

        // ---- design view (station seat) -------------------------------------------------------------
        public static Quaternion DesignRotation => Quaternion.Euler(NumCourseDesign.DesignPitch, 0f, 0f);
        static float TV => Mathf.Tan(NumCourseDesign.DesignFov * 0.5f * Mathf.Deg2Rad);
        static float TH => TV * 1.5f;

        /// <summary>World point at reference-image position (u, v in 0..1 from top-left) and view depth (metres).</summary>
        public static Vector3 ScreenPoint(float u, float v, float depth)
        {
            var r = DesignRotation;
            Vector3 dir = r * new Vector3((u - 0.5f) * 2f * TH, (0.5f - v) * 2f * TV, 1f);
            return NumCourseDesign.DesignEye + dir * depth;
        }

        public static Vector2 ScreenSize(float du, float dv, float depth) { return new Vector2(du * 2f * TH * depth, dv * 2f * TV * depth); }

        // ---- primitives ------------------------------------------------------------------------------
        public static void SetLayer(GameObject go, int layer) { go.layer = layer; foreach (Transform t in go.transform) SetLayer(t.gameObject, layer); }

        public static GameObject Node(string name, Transform parent, Vector3 localPos, Quaternion? rot = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = rot ?? Quaternion.identity;
            return go;
        }

        public static MeshRenderer Place(string name, Transform parent, Mesh mesh, Material mat, Vector3 pos, Quaternion rot, Vector3 scale, bool shadows = false)
        {
            var go = Node(name, parent, pos, rot);
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = shadows;
            return mr;
        }

        public static TextMeshPro Text(Transform parent, string name, string text, Vector3 localPos, Vector2 size, float em, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.Center, FontStyles style = FontStyles.Normal, bool heading = false, bool wrap = true)
        {
            var go = new GameObject(name);
            go.layer = UILayer;
            go.transform.SetParent(parent, false);
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.font = ML.Font();
            if (heading) tmp.fontSharedMaterial = ML.HeadingMaterial();
            tmp.fontSize = em * 10f;
            tmp.text = text;
            tmp.color = color;
            tmp.alignment = align;
            tmp.fontStyle = style;
            tmp.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.richText = true;
            tmp.enableAutoSizing = false;
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null) { mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false; }
            var rect = tmp.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition3D = localPos;
            rect.localRotation = Quaternion.identity;
            return tmp;
        }

        /// <summary>Navy board with a thick brown bevelled frame. Content sits at local z = -0.6 * depth.</summary>
        public static Transform Board(Transform parent, string name, Vector2 size, float frame, float depth)
        {
            var pal = ML.Materials();
            var root = new GameObject(name);
            root.layer = UILayer;
            root.transform.SetParent(parent, false);
            float r = Mathf.Min(size.x, size.y) * 0.06f;
            Place("Frame", root.transform, MK.RoundedPanel(size.x, size.y, depth, r), pal.frame, new Vector3(0, 0, depth * 0.1f), Quaternion.identity, Vector3.one, true);
            Place("Bevel", root.transform, MK.RoundedPanel(size.x - frame * 0.8f, size.y - frame * 0.8f, depth * 0.6f, Mathf.Max(0.004f, r * 0.8f)), pal.frameLight, new Vector3(0, 0, -depth * 0.25f), Quaternion.identity, Vector3.one);
            Place("Face", root.transform, MK.RoundedPanel(size.x - frame * 2f, size.y - frame * 2f, depth * 0.5f, Mathf.Max(0.004f, r * 0.6f)), pal.navy, new Vector3(0, 0, -depth * 0.4f), Quaternion.identity, Vector3.one);
            SetLayer(root, UILayer);
            return root.transform;
        }

        public static MeshRenderer Badge(Transform parent, string name, Vector3 localPos, Vector2 size, Material mat, float radiusFrac = 0.22f)
        {
            var mr = Place(name, parent, MK.RoundedPanel(size.x, size.y, 0.02f * Mathf.Max(1f, size.x), Mathf.Min(size.x, size.y) * radiusFrac), mat, localPos, Quaternion.identity, Vector3.one);
            mr.gameObject.layer = UILayer;
            return mr;
        }

        /// <summary>Physical push button: shadow, dark metal bezel, light rim, raised bevelled lit cap with the label,
        /// travelling 1 cm when pressed. Front faces -Z like the boards.</summary>
        public static NumWorldButton Button(Transform parent, string name, string label, Vector3 localPos, Vector2 size, Color color, float em)
        {
            var pal = ML.Materials();
            var go = Node(name, parent, localPos);
            go.layer = UILayer;
            float r = Mathf.Min(size.x, size.y) * 0.32f;
            float rimW = Mathf.Max(0.004f, size.y * 0.07f);
            float bezel = Mathf.Max(0.008f, size.y * 0.16f);
            float capDepth = Mathf.Clamp(size.y * 0.24f, 0.012f, 0.03f);
            Place("Shadow", go.transform, MK.RoundedPanel(size.x + bezel * 2.2f, size.y + bezel * 2.2f, 0.002f, r + bezel), pal.buttonShadow, new Vector3(bezel * 0.35f, -bezel * 0.6f, 0.004f), Quaternion.identity, Vector3.one);
            Place("Bezel", go.transform, MK.BeveledPanel(size.x + bezel * 2f, size.y + bezel * 2f, 0.012f, r + bezel, bezel * 0.5f), pal.buttonBezel, new Vector3(0f, 0f, -0.002f), Quaternion.identity, Vector3.one, true);
            var rim = Place("Rim", go.transform, MK.RoundedPanel(size.x + rimW * 2f, size.y + rimW * 2f, 0.004f, r + rimW), pal.buttonRim, new Vector3(0f, 0f, -0.009f), Quaternion.identity, Vector3.one);
            var cap = Node("Cap", go.transform, new Vector3(0f, 0f, -0.011f - capDepth * 0.5f));
            var face = Place("Face", cap.transform, MK.BeveledPanel(size.x, size.y, capDepth, r, Mathf.Min(size.y * 0.16f, 0.012f)), pal.buttonCap, Vector3.zero, Quaternion.identity, Vector3.one, true);
            face.receiveShadows = false;
            var text = Text(cap.transform, "Label", label, new Vector3(0f, 0f, -capDepth * 0.5f - 0.0015f), size * 0.9f, em, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(size.x + bezel * 2f, size.y + bezel * 2f, 0.05f);
            col.center = new Vector3(0f, 0f, -0.015f);
            col.isTrigger = true;
            var b = go.AddComponent<NumWorldButton>();
            b.hoverVisual = null;
            b.label = text;
            b.background = face;
            b.cap = cap.transform;
            b.rim = rim;
            b.pressDepth = Mathf.Min(0.01f, capDepth * 0.7f);
            b.normalColor = color;
            SetLayer(go, UILayer);
            return b;
        }

        /// <summary>Number in a coloured circle (instruction steps).</summary>
        public static void NumberCircle(Transform parent, string n, Vector3 pos, float diameter, Color c)
        {
            var pal = ML.Materials();
            Place("Circle" + n + "_Rim", parent, MK.Disc(28), ML.UIColor(Color.white), pos + new Vector3(0, 0, 0.004f), Quaternion.identity, Vector3.one * diameter * 1.08f).gameObject.layer = UILayer;
            Place("Circle" + n, parent, MK.Disc(28), ML.UIColor(c), pos, Quaternion.identity, Vector3.one * diameter).gameObject.layer = UILayer;
            Text(parent, "Circle" + n + "_Text", n, pos + new Vector3(0, 0, -0.01f), new Vector2(diameter, diameter), diameter * 0.75f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold, true, false);
        }
    }
}