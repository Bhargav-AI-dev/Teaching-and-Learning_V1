using TMPro;
using UnityEditor;
using UnityEngine;
using MK = TeachingAndLearning.UniformMotionVR.EditorTools.UniformMotionMeshKit;
using MF = TeachingAndLearning.UniformMotionVR.EditorTools.UniformMotionMaterialFactory;

namespace TeachingAndLearning.UniformMotionVR.EditorTools
{
    /// <summary>World-space UI pieces built from meshes and TextMeshPro in the reference style: navy panels with thick
    /// brown frames, bold white headings with yellow highlights, rounded coloured buttons.</summary>
    public static class UniformMotionUIKit
    {
        public const int UILayer = 5;
        public static readonly Color Yellow = MF.Hex(0xFFC928);
        public static readonly Color Cyan = MF.Hex(0x3FD8F0);
        public static readonly Color Navy = MF.Hex(0x17223F);
        public static readonly Color Frame = MF.Hex(0x6E431E);
        public static readonly Color FrameLight = MF.Hex(0xA0662F);
        public static readonly Color ButtonBlue = MF.Hex(0x1E7FE0);
        public static readonly Color ButtonGreen = MF.Hex(0x2EA44F);
        public static readonly Color ButtonOrange = MF.Hex(0xE98A1C);
        public static readonly Color ButtonGrey = MF.Hex(0x4A5468);
        public const float FrontZ = -0.03f;

        public static void SetLayer(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform t in go.transform) SetLayer(t.gameObject, layer);
        }

        public static GameObject Node(string name, Transform parent, Vector3 localPos, Quaternion? rot = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = rot ?? Quaternion.identity;
            return go;
        }

        public static MeshRenderer Place(string name, Transform parent, Mesh mesh, Material mat, Vector3 pos, Quaternion rot, Vector3 scale, bool shadows = false, bool isStatic = false)
        {
            var go = Node(name, parent, pos, rot);
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = shadows;
            if (isStatic) GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            return mr;
        }

        /// <summary>TextMeshPro 3D text; <paramref name="em"/> is the font em height in metres.</summary>
        public static TextMeshPro Text(Transform parent, string name, string text, Vector3 localPos, Vector2 size, float em, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.Center, FontStyles style = FontStyles.Normal, bool heading = false)
        {
            var go = new GameObject(name);
            go.layer = UILayer;
            go.transform.SetParent(parent, false);
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.font = MF.Font();
            if (heading) tmp.fontSharedMaterial = MF.HeadingMaterial();
            tmp.fontSize = em * 10f;
            tmp.text = text;
            tmp.color = color;
            tmp.alignment = align;
            tmp.fontStyle = style;
            tmp.textWrappingMode = heading ? TextWrappingModes.NoWrap : TextWrappingModes.Normal;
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

        /// <summary>Navy board with a thick brown frame and a lighter bevel line; content goes at local z = FrontZ.</summary>
        public static Transform Board(Transform parent, string name, Vector3 worldPos, Quaternion worldRot, Vector2 size, float frame = 0.07f, Material fill = null, Material border = null)
        {
            var root = new GameObject(name);
            root.layer = UILayer;
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(worldPos, worldRot);
            AddBoardBody(root.transform, size, frame, fill, border);
            return root.transform;
        }

        public static void AddBoardBody(Transform root, Vector2 size, float frame, Material fill = null, Material border = null)
        {
            var p = MF.Materials();
            float r = Mathf.Min(size.x, size.y) * 0.08f;
            Place("Frame", root, MK.RoundedPanel(size.x, size.y, 0.05f, r), border ?? p.frame, new Vector3(0, 0, 0.012f), Quaternion.identity, Vector3.one);
            Place("Bevel", root, MK.RoundedPanel(size.x - frame * 0.9f, size.y - frame * 0.9f, 0.03f, Mathf.Max(0.004f, r - frame * 0.4f)), p.frameLight, new Vector3(0, 0, 0.004f), Quaternion.identity, Vector3.one);
            Place("Fill", root, MK.RoundedPanel(size.x - frame * 2f, size.y - frame * 2f, 0.03f, Mathf.Max(0.004f, r - frame)), fill ?? p.navy, new Vector3(0, 0, -0.004f), Quaternion.identity, Vector3.one);
            SetLayer(root.gameObject, UILayer);
        }

        public static MeshRenderer Badge(Transform parent, string name, Vector3 localPos, Vector2 size, Material mat)
        {
            var mr = Place(name, parent, MK.RoundedPanel(size.x, size.y, 0.03f, Mathf.Min(size.x, size.y) * 0.22f), mat, localPos, Quaternion.identity, Vector3.one);
            mr.gameObject.layer = UILayer;
            return mr;
        }

        public static UniformUIButton Button(Transform parent, string name, string label, Vector3 localPos, Vector2 size, Color color, float em)
        {
            var go = Node(name, parent, localPos);
            go.layer = UILayer;
            var bg = Place("Background", go.transform, MK.RoundedPanel(size.x, size.y, 0.02f, Mathf.Min(size.x, size.y) * 0.3f), MF.UIColor(Color.white), Vector3.zero, Quaternion.identity, Vector3.one);
            var hover = Place("Hover", go.transform, MK.RoundedPanel(size.x + 0.03f, size.y + 0.03f, 0.01f, Mathf.Min(size.x, size.y) * 0.34f), MF.UIColor(Yellow), new Vector3(0, 0, 0.008f), Quaternion.identity, Vector3.one);
            hover.gameObject.SetActive(false);
            var text = Text(go.transform, "Label", label, new Vector3(0, 0, -0.014f), size * 0.95f, em, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(size.x, size.y, 0.04f);
            col.isTrigger = true;
            var button = go.AddComponent<UniformUIButton>();
            button.pointerColliders = new Collider[] { col };
            button.hoverVisual = hover.gameObject;
            button.label = text;
            button.background = bg;
            button.normalColor = color;
            SetLayer(go, UILayer);
            return button;
        }

        /// <summary>Places a board in the design view at a screen rectangle (u/v 0..1 from top-left) and depth.</summary>
        public static Transform ScreenBoard(Transform parent, string name, float u0, float v0, float u1, float v1, float depth, float frame, out Vector2 size, Material fill = null, Material border = null)
        {
            Vector3 c = UniformMotionLayout.ScreenPoint((u0 + u1) * 0.5f, (v0 + v1) * 0.5f, depth);
            size = UniformMotionLayout.ScreenSize(u1 - u0, v1 - v0, depth);
            return Board(parent, name, c, UniformMotionLayout.DesignRotation, size, frame, fill, border);
        }

        /// <summary>Slides a screen-placed board along its view ray to a new depth and rescales it, so it keeps exactly
        /// the same size and place on screen but sits in front of nearer scenery (e.g. the deck fence).</summary>
        public static void MoveToDepth(Transform board, float fromDepth, float toDepth)
        {
            float k = toDepth / fromDepth;
            Vector3 eye = UniformMotionLayout.Eye;
            board.position = eye + (board.position - eye) * k;
            board.localScale = board.localScale * k;
        }

        /// <summary>Screen-placed empty root (no body), facing the design eye.</summary>
        public static Transform ScreenRoot(Transform parent, string name, float u, float v, float depth)
        {
            Vector3 c = UniformMotionLayout.ScreenPoint(u, v, depth);
            var go = Node(name, parent, Vector3.zero);
            go.transform.SetPositionAndRotation(c, UniformMotionLayout.DesignRotation);
            go.layer = UILayer;
            return go.transform;
        }
    }
}