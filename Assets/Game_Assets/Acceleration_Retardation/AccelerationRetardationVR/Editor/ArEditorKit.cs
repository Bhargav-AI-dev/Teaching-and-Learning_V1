using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace TeachingAndLearning.AccelerationRetardation.EditorTools
{
    /// <summary>Small construction helpers shared by the prefab and scene builders (nodes, meshes, world-space UI, 3D push buttons).</summary>
    public static class ArEditorKit
    {
        public const float PanelPixelsPerMetre = 300f;

        static Material M(string key) { return ArMaterialLibraryBuilder.M(key); }

        // ------------------------------------------------------------------ nodes and meshes
        public static GameObject Node(string name, Transform parent, Vector3 localPosition)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            return go;
        }

        public static GameObject Node(string name, Transform parent, Vector3 localPosition, Quaternion localRotation)
        {
            var go = Node(name, parent, localPosition);
            go.transform.localRotation = localRotation;
            return go;
        }

        /// <summary>Persists a procedural mesh as an asset (replacing a previous one with the same name) and returns the saved asset.</summary>
        public static Mesh SaveMesh(Mesh mesh)
        {
            ArEditorPaths.EnsureFolder(ArEditorPaths.Meshes);
            string path = ArEditorPaths.Meshes + "/" + mesh.name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                EditorUtility.CopySerialized(mesh, existing);
                Object.DestroyImmediate(mesh);
                return existing;
            }
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        public static MeshRenderer Place(string name, Transform parent, Mesh mesh, Material mat, Vector3 pos, Quaternion rot, Vector3 scale)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            return r;
        }

        public static MeshRenderer Place(string name, Transform parent, Mesh mesh, Material mat, Vector3 pos)
        {
            return Place(name, parent, mesh, mat, pos, Quaternion.identity, Vector3.one);
        }

        public static GameObject SavePrefab(GameObject root, string path)
        {
            ArEditorPaths.EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
            return PrefabUtility.SaveAsPrefabAsset(root, path);
        }

        // ------------------------------------------------------------------ world-space UI
        /// <summary>A world-space canvas whose rect is sizeMetres * ppm pixels, scaled so that one pixel is 1/ppm metres. Readable face is toward -Z.</summary>
        public static Canvas Panel(string name, Transform parent, Vector2 sizeMetres, float ppm, Vector3 localPos, Quaternion localRot)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = new Vector2(sizeMetres.x * ppm, sizeMetres.y * ppm);
            rt.localScale = Vector3.one / ppm;
            rt.localPosition = localPos;
            rt.localRotation = localRot;
            var c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            c.sortingOrder = 0;
            return c;
        }

        public static Image Rect(Transform parent, string name, Vector2 center, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition3D = new Vector3(center.x, center.y, 0f);
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        public static TextMeshProUGUI Text(Transform parent, string name, string text, float size, Color color, Vector2 center, Vector2 box,
            TextAlignmentOptions align = TextAlignmentOptions.Center, FontStyles style = FontStyles.Normal, bool wrap = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<TextMeshProUGUI>();
            t.font = ArMaterialLibraryBuilder.Font();
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.fontStyle = style;
            t.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            t.overflowMode = wrap ? TextOverflowModes.Overflow : TextOverflowModes.Overflow;
            t.raycastTarget = false;
            var rt = t.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = box;
            rt.anchoredPosition3D = new Vector3(center.x, center.y, 0f);
            return t;
        }

        public static readonly Color Navy = ArMaterialLibraryBuilder.Hex(0x0E1A34);
        public static readonly Color NavyLight = ArMaterialLibraryBuilder.Hex(0x1B2C52);
        public static readonly Color Cyan = ArMaterialLibraryBuilder.Hex(0x3FD8F0);
        public static readonly Color Yellow = ArMaterialLibraryBuilder.Hex(0xFFC928);
        public static readonly Color White = ArMaterialLibraryBuilder.Hex(0xF4F6FA);
        public static readonly Color Orange = ArMaterialLibraryBuilder.Hex(0xFF8A2A);
        public static readonly Color Green = ArMaterialLibraryBuilder.Hex(0x39E26A);
        public static readonly Color Red = ArMaterialLibraryBuilder.Hex(0xFF4B3A);

        /// <summary>Frames a rect with four thin lines (HUD outline).</summary>
        public static void Outline(Transform parent, string name, Vector2 center, Vector2 size, float thickness, Color c)
        {
            Rect(parent, name + "_T", new Vector2(center.x, center.y + size.y * 0.5f - thickness * 0.5f), new Vector2(size.x, thickness), c);
            Rect(parent, name + "_B", new Vector2(center.x, center.y - size.y * 0.5f + thickness * 0.5f), new Vector2(size.x, thickness), c);
            Rect(parent, name + "_L", new Vector2(center.x - size.x * 0.5f + thickness * 0.5f, center.y), new Vector2(thickness, size.y), c);
            Rect(parent, name + "_R", new Vector2(center.x + size.x * 0.5f - thickness * 0.5f, center.y), new Vector2(thickness, size.y), c);
        }

        /// <summary>
        /// A framed navy panel: thick bevelled frame bars (3D), a navy back plate and a canvas in front. Returns the canvas root
        /// (pixel space, origin at the centre). Readable face toward -Z.
        /// </summary>
        public static Canvas FramedPanel(string name, Transform parent, Vector2 sizeMetres, float ppm, string frameMaterialKey, Vector3 localPos, Quaternion localRot,
            float frameThickness, out Renderer[] frameRenderers)
        {
            var root = Node(name, parent, localPos, localRot).transform;
            float w = sizeMetres.x, h = sizeMetres.y, t = frameThickness;
            var back = SaveMesh(ArProceduralPrimitiveFactory.Box("ArPanelBack_" + Mathf.RoundToInt(w * 100) + "x" + Mathf.RoundToInt(h * 100), new Vector3(w, h, 0.02f)));
            Place("Back", root, back, M("uiNavy"), new Vector3(0f, 0f, 0.012f));
            var barH = SaveMesh(ArProceduralPrimitiveFactory.BeveledBox("ArPanelBarH_" + Mathf.RoundToInt(w * 100) + "_" + Mathf.RoundToInt(t * 1000), new Vector3(w + t * 2f, t, t * 0.9f), t * 0.28f));
            var barV = SaveMesh(ArProceduralPrimitiveFactory.BeveledBox("ArPanelBarV_" + Mathf.RoundToInt(h * 100) + "_" + Mathf.RoundToInt(t * 1000), new Vector3(t, h, t * 0.9f), t * 0.28f));
            var fr = new System.Collections.Generic.List<Renderer>();
            fr.Add(Place("FrameTop", root, barH, M(frameMaterialKey), new Vector3(0f, h * 0.5f + t * 0.5f, 0f)));
            fr.Add(Place("FrameBottom", root, barH, M(frameMaterialKey), new Vector3(0f, -h * 0.5f - t * 0.5f, 0f)));
            fr.Add(Place("FrameLeft", root, barV, M(frameMaterialKey), new Vector3(-w * 0.5f - t * 0.5f, 0f, 0f)));
            fr.Add(Place("FrameRight", root, barV, M(frameMaterialKey), new Vector3(w * 0.5f + t * 0.5f, 0f, 0f)));
            frameRenderers = fr.ToArray();
            return Panel("Canvas", root, sizeMetres, ppm, new Vector3(0f, 0f, -0.002f), Quaternion.identity);
        }

        // ------------------------------------------------------------------ 3D push button
        /// <summary>
        /// Bevelled bezel, raised bevelled cap that sinks when pressed, light rim, label on the cap. The face points toward -Z.
        /// </summary>
        public static ArPushButtonInteractable Button(string name, Transform parent, string label, Vector2 sizeMetres, Color capColor, Vector3 localPos, Quaternion localRot,
            float labelPixels = 34f, float labelPpm = 1000f)
        {
            var root = Node(name, parent, localPos, localRot).transform;
            float w = sizeMetres.x, h = sizeMetres.y;
            string key = Mathf.RoundToInt(w * 1000) + "x" + Mathf.RoundToInt(h * 1000);
            var bezelMesh = SaveMesh(ArProceduralPrimitiveFactory.BeveledBox("ArBtnBezel_" + key, new Vector3(w + 0.03f, h + 0.03f, 0.03f), 0.006f));
            var rimMesh = SaveMesh(ArProceduralPrimitiveFactory.BeveledBox("ArBtnRim_" + key, new Vector3(w + 0.012f, h + 0.012f, 0.012f), 0.003f));
            var capMesh = SaveMesh(ArProceduralPrimitiveFactory.BeveledBox("ArBtnCap_" + key, new Vector3(w, h, 0.022f), 0.006f));
            var shadow = SaveMesh(ArProceduralPrimitiveFactory.Quad("ArBtnShadow_" + key, w + 0.05f, h + 0.05f));
            Place("Shadow", root, shadow, M("buttonShadow"), new Vector3(0.004f, -0.006f, 0.034f));
            Place("Bezel", root, bezelMesh, M("buttonBezel"), new Vector3(0f, 0f, 0.012f));
            var rim = Place("Rim", root, rimMesh, M("buttonRim"), new Vector3(0f, 0f, -0.006f));
            var cap = Node("Cap", root, new Vector3(0f, 0f, -0.016f));
            var capR = Place("CapMesh", cap.transform, capMesh, M("buttonCap"), Vector3.zero);
            var canvas = Panel("Label", cap.transform, new Vector2(w, h), labelPpm, new Vector3(0f, 0f, -0.0125f), Quaternion.identity);
            var text = Text(canvas.transform, "Text", label, labelPixels, new Color(0.08f, 0.1f, 0.16f), Vector2.zero, new Vector2(w * labelPpm, h * labelPpm), TextAlignmentOptions.Center, FontStyles.Bold, true);
            text.enableAutoSizing = true; text.fontSizeMin = labelPixels * 0.45f; text.fontSizeMax = labelPixels;
            var col = root.gameObject.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(w + 0.03f, h + 0.03f, 0.08f);
            col.center = new Vector3(0f, 0f, -0.02f);
            var b = root.gameObject.AddComponent<ArPushButtonInteractable>();
            b.cap = cap.transform; b.capRenderer = capR; b.rimRenderer = rim; b.label = text;
            b.capColor = capColor; b.buttonId = name;
            return b;
        }
    }
}
