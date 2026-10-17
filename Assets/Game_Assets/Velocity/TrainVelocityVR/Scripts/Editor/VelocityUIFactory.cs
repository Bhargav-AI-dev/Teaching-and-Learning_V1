using TMPro;
using UnityEngine;

namespace TeachingAndLearning.VelocityVR.EditorTools
{
    /// <summary>World-space UI built from primitives + TextMeshPro: rounded charcoal panels with thick coloured borders,
    /// readable text, ray/mouse buttons and physical lever units.</summary>
    public static class VelocityUIFactory
    {
        public const int UILayer = 5;
        public static readonly Color Charcoal = new Color(0.13f, 0.15f, 0.18f);
        public static readonly Color Pale = new Color(0.94f, 0.96f, 0.98f);
        public static readonly Color Amber = new Color(1f, 0.83f, 0.29f);

        public static void SetLayer(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform t in go.transform) SetLayer(t.gameObject, layer);
        }

        public static Material UIColor(Color c)
        {
            string hex = ColorUtility.ToHtmlStringRGB(c);
            return VelocityAssetFactory.Unlit("Velocity_UI_" + hex, c);
        }

        /// <summary>TextMeshPro 3D text. <paramref name="emHeight"/> is the font em height in metres.</summary>
        public static TextMeshPro Text(Transform parent, string name, string text, Vector3 localPos, Vector2 size, float emHeight, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.Center, FontStyles style = FontStyles.Normal)
        {
            var go = new GameObject(name);
            go.layer = UILayer;
            go.transform.SetParent(parent, false);
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.rectTransform.sizeDelta = size;
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.identity;
            tmp.font = VelocityAssetFactory.Font();
            tmp.fontSize = emHeight * 10f;
            tmp.text = text;
            tmp.color = color;
            tmp.alignment = align;
            tmp.fontStyle = style;
            tmp.textWrappingMode = TextWrappingModes.Normal;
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

        /// <summary>Panel facing <paramref name="lookFrom"/> (its +Z points away from the viewer). Returns the root;
        /// put content at local z = FrontZ.</summary>
        public static Transform Panel(Transform parent, string name, Vector3 worldPos, Vector3 lookFrom, Vector2 size, Color fill, Color border, float borderWidth, float depth = 0.02f)
        {
            var root = new GameObject(name);
            root.layer = UILayer;
            root.transform.SetParent(parent, false);
            root.transform.position = worldPos;
            Vector3 facing = worldPos - lookFrom;
            if (facing.sqrMagnitude < 1e-6f) facing = Vector3.forward;
            root.transform.rotation = Quaternion.LookRotation(facing, Vector3.up);
            AddPanelBody(root.transform, size, fill, border, borderWidth, depth);
            return root.transform;
        }

        public static void AddPanelBody(Transform root, Vector2 size, Color fill, Color border, float borderWidth, float depth = 0.02f)
        {
            float radius = Mathf.Min(size.x, size.y) * 0.08f;
            var b = VelocityProceduralEnvironmentBuilder.Place("Border", root, VelocityProceduralEnvironmentBuilder.RoundedPanelMesh(size.x, size.y, depth, radius),
                UIColor(border), new Vector3(0f, 0f, 0.004f), Quaternion.identity, Vector3.one, false, false);
            b.gameObject.layer = UILayer;
            var f = VelocityProceduralEnvironmentBuilder.Place("Fill", root, VelocityProceduralEnvironmentBuilder.RoundedPanelMesh(size.x - borderWidth * 2f, size.y - borderWidth * 2f, depth, Mathf.Max(0.002f, radius - borderWidth * 0.6f)),
                UIColor(fill), new Vector3(0f, 0f, -0.002f), Quaternion.identity, Vector3.one, false, false);
            f.gameObject.layer = UILayer;
        }

        public static float FrontZ(float depth = 0.02f) { return -depth * 0.5f - 0.006f; }

        public static VelocityUIButton Button(Transform parent, string name, string label, Vector3 localPos, Vector2 size, Color color, float em)
        {
            var go = new GameObject(name);
            go.layer = UILayer;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var bg = VelocityProceduralEnvironmentBuilder.Place("Background", go.transform, VelocityProceduralEnvironmentBuilder.RoundedPanelMesh(size.x, size.y, 0.012f, Mathf.Min(size.x, size.y) * 0.3f),
                UIColor(Color.white), Vector3.zero, Quaternion.identity, Vector3.one, false, false);
            bg.gameObject.layer = UILayer;
            var hover = VelocityProceduralEnvironmentBuilder.Place("Hover", go.transform, VelocityProceduralEnvironmentBuilder.RoundedPanelMesh(size.x + 0.024f, size.y + 0.024f, 0.006f, Mathf.Min(size.x, size.y) * 0.32f),
                UIColor(Amber), new Vector3(0f, 0f, 0.006f), Quaternion.identity, Vector3.one, false, false);
            hover.gameObject.layer = UILayer;
            hover.gameObject.SetActive(false);
            var text = Text(go.transform, "Label", label, new Vector3(0f, 0f, -0.009f), size * 0.96f, em, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(size.x, size.y, 0.03f);
            col.isTrigger = true;
            var button = go.AddComponent<VelocityUIButton>();
            button.SetPointerColliders(new Collider[] { col }, hover.gameObject);
            VelocityWiring.Set(button, "label", text);
            VelocityWiring.Set(button, "background", bg);
            VelocityWiring.SetColor(button, "normalColor", color);
            return button;
        }

        /// <summary>Physical lever unit: base, pivoting handle with knob, status lamp, label plate and a ray collider.</summary>
        public static T Lever<T>(Transform parent, string name, Vector3 worldPos, Quaternion worldRot, Color knob, string labelText, float scale, float angleA, float angleB,
            VelocityProceduralEnvironmentBuilder.Palette p) where T : VelocityLeverBase
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(worldPos, worldRot);
            root.transform.localScale = Vector3.one * scale;
            VelocityProceduralEnvironmentBuilder.Place("Base", root.transform, VelocityProceduralEnvironmentBuilder.RoundedPanelMesh(0.09f, 0.12f, 0.035f, 0.015f), p.charcoal,
                new Vector3(0f, 0.0175f, 0f), Quaternion.Euler(90f, 0f, 0f), Vector3.one, false, false);
            VelocityProceduralEnvironmentBuilder.Place("Slot", root.transform, VelocityProceduralEnvironmentBuilder.Cube, p.black, new Vector3(0f, 0.036f, 0f), Quaternion.identity, new Vector3(0.016f, 0.004f, 0.08f), false, false);
            var pivot = new GameObject("Pivot").transform;
            pivot.SetParent(root.transform, false);
            pivot.localPosition = new Vector3(0f, 0.035f, 0f);
            VelocityProceduralEnvironmentBuilder.Place("Handle", pivot, VelocityProceduralEnvironmentBuilder.Cylinder, p.metal, new Vector3(0f, 0.06f, 0f), Quaternion.identity, new Vector3(0.012f, 0.06f, 0.012f), false, false);
            VelocityProceduralEnvironmentBuilder.Place("Knob", pivot, VelocityProceduralEnvironmentBuilder.Sphere, VelocityAssetFactory.Lit("Velocity_Knob_" + ColorUtility.ToHtmlStringRGB(knob), knob, 0.5f),
                new Vector3(0f, 0.125f, 0f), Quaternion.identity, new Vector3(0.036f, 0.036f, 0.036f), false, false);
            var lamp = VelocityProceduralEnvironmentBuilder.Place("Lamp", root.transform, VelocityProceduralEnvironmentBuilder.Sphere, p.signalLamp, new Vector3(0.032f, 0.04f, -0.045f), Quaternion.identity, new Vector3(0.016f, 0.016f, 0.016f), false, false);
            var plate = new GameObject("LabelPlate");
            plate.transform.SetParent(root.transform, false);
            plate.transform.localPosition = new Vector3(0f, 0.037f, -0.078f);
            plate.transform.localRotation = Quaternion.Euler(60f, 0f, 0f);
            VelocityProceduralEnvironmentBuilder.Place("Plate", plate.transform, VelocityProceduralEnvironmentBuilder.Cube, p.charcoal, Vector3.zero, Quaternion.identity, new Vector3(0.11f, 0.045f, 0.004f), false, false);
            var label = Text(plate.transform, "Label", labelText, new Vector3(0f, 0f, -0.003f), new Vector2(0.11f, 0.045f), 0.013f, Pale, TextAlignmentOptions.Center, FontStyles.Bold);
            var hover = VelocityProceduralEnvironmentBuilder.Place("Hover", root.transform, VelocityProceduralEnvironmentBuilder.RoundedPanelMesh(0.105f, 0.135f, 0.004f, 0.02f), UIColor(Amber),
                new Vector3(0f, 0.001f, 0f), Quaternion.Euler(90f, 0f, 0f), Vector3.one, false, false);
            hover.gameObject.SetActive(false);
            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.08f, 0f);
            col.size = new Vector3(0.11f, 0.17f, 0.14f);
            col.isTrigger = true;
            var lever = root.AddComponent<T>();
            lever.SetPointerColliders(new Collider[] { col }, hover.gameObject);
            VelocityWiring.Set(lever, "handlePivot", pivot);
            VelocityWiring.Set(lever, "lamp", lamp);
            VelocityWiring.Set(lever, "label", label);
            VelocityWiring.SetFloat(lever, "angleA", angleA);
            VelocityWiring.SetFloat(lever, "angleB", angleB);
            return lever;
        }
    }
}