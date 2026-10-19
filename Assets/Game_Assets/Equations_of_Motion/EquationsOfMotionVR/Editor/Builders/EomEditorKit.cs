using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TextCore.LowLevel;

namespace TeachingAndLearning.EquationsOfMotion.EditorTools
{
    /// <summary>Generated materials, font, saved meshes, 3D text, framed navy panels and push buttons.</summary>
    public static class EomEditorKit
    {
        public static Color Hex(int rgb) { return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f); }

        public static readonly Color Navy = Hex(0x0D1830);
        public static readonly Color Yellow = Hex(0xFFCC1F);
        public static readonly Color White = Hex(0xF4F6FA);
        public static readonly Color Cyan = Hex(0x3FD8F0);
        public static readonly Color ButtonGreen = Hex(0x22B04A);
        public static readonly Color LevelOrange = Hex(0xEE4A12);
        public static readonly Color LevelBlue = Hex(0x1E78F0);
        public static readonly Color LevelGreen = Hex(0x23A845);
        public static readonly Color KeyBlue = Hex(0x23406E);
        public static readonly Color[] BlockColors = { Hex(0xE52B22), Hex(0x1F5FE8), Hex(0x22B04A), Hex(0xF08A1C), Hex(0x8A2BE2), Hex(0x4A5160) };

        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();
        static readonly Dictionary<string, Mesh> meshCache = new Dictionary<string, Mesh>();
        static TMP_FontAsset font;

        public static void ResetCache() { cache.Clear(); meshCache.Clear(); font = null; }

        // ------------------------------------------------------------------ materials
        static Material LoadOrCreate(string name, string shader)
        {
            EomEditorPaths.EnsureFolder(EomEditorPaths.Materials);
            var sh = Shader.Find(shader);
            if (sh == null) throw new System.InvalidOperationException("shader not found: " + shader);
            return EomGlbMaterialBuilder.LoadOrCreate(EomEditorPaths.Materials + "/" + name + ".mat", sh);
        }

        public static Material Lit(string name, Color c, float smooth = 0.25f, float metal = 0f, Color? emission = null, bool doubleSided = false)
        {
            Material m;
            if (cache.TryGetValue(name, out m) && m != null) return m;
            m = LoadOrCreate(name, "Universal Render Pipeline/Lit");
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            EomGlbMaterialBuilder.SetSurface(m, false, doubleSided);
            if (emission.HasValue) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emission.Value); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; }
            else { m.DisableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black); }
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            cache[name] = m;
            return m;
        }

        public static Material Textured(string name, Texture2D albedo, Texture2D normal, Color tint, float smooth, float metal, Vector2 tiling, Texture2D emission = null, Color? emissionColor = null)
        {
            Material m;
            if (cache.TryGetValue(name, out m) && m != null) return m;
            m = LoadOrCreate(name, "Universal Render Pipeline/Lit");
            m.SetColor("_BaseColor", tint);
            m.SetTexture("_BaseMap", albedo);
            m.SetTextureScale("_BaseMap", tiling);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            m.SetTexture("_BumpMap", normal);
            if (normal != null) m.EnableKeyword("_NORMALMAP"); else m.DisableKeyword("_NORMALMAP");
            if (emission != null)
            {
                m.EnableKeyword("_EMISSION"); m.SetTexture("_EmissionMap", emission);
                m.SetColor("_EmissionColor", emissionColor ?? Color.white); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            EomGlbMaterialBuilder.SetSurface(m, false, false);
            EditorUtility.SetDirty(m);
            cache[name] = m;
            return m;
        }

        public static Material Unlit(string name, Color c, bool transparent = false, bool overlay = false)
        {
            Material m;
            if (cache.TryGetValue(name, out m) && m != null) return m;
            m = LoadOrCreate(name, "Universal Render Pipeline/Unlit");
            m.SetColor("_BaseColor", c);
            EomGlbMaterialBuilder.SetSurface(m, transparent, overlay);
            if (overlay) { m.SetFloat("_ZTest", (float)CompareFunction.Always); m.renderQueue = 4000; }
            EditorUtility.SetDirty(m);
            cache[name] = m;
            return m;
        }

        /// <summary>Named palette (unknown keys throw, so a typo fails the build instead of rendering pink).</summary>
        public static Material M(string key)
        {
            switch (key)
            {
                case "navy": return Lit("Eom_PanelNavy", Navy, 0.35f);
                case "navyRow": return Lit("Eom_PanelNavyRow", Hex(0x081022), 0.3f);
                case "frameBrown": return Lit("Eom_FrameBrown", Hex(0x9A5A26), 0.35f, 0.25f);
                case "frameSteel": return Lit("Eom_FrameSteel", Hex(0x4B525C), 0.5f, 0.6f);
                case "bolt": return Lit("Eom_Bolt", Hex(0x2C3036), 0.5f, 0.7f);
                case "buttonCap": return Lit("Eom_ButtonCap", Color.white, 0.45f);
                case "buttonBezel": return Lit("Eom_ButtonBezel", Hex(0x1A1F28), 0.4f, 0.4f);
                case "slotOutline": return Unlit("Eom_SlotOutline", Hex(0xD8DEEA));
                case "slotFill": return Lit("Eom_SlotFill", Hex(0x0A1124), 0.2f);
                case "rail": return Lit("Eom_RailYellow", Hex(0xF2B01E), 0.45f, 0.2f);
                case "railDark": return Lit("Eom_RailPost", Hex(0x9C6A16), 0.4f, 0.3f);
                case "deckTrim": return Lit("Eom_DeckTrim", Hex(0xE8A21C), 0.35f, 0.2f);
                case "steelDark": return Lit("Eom_SteelDark", Hex(0x3B4049), 0.45f, 0.6f);
                case "wood": return Lit("Eom_WoodStand", Hex(0x8A5528), 0.25f);
                case "hazardYellow": return Lit("Eom_HazardYellow", Hex(0xF4C21A), 0.3f);
                case "hazardBlack": return Lit("Eom_HazardBlack", Hex(0x18191C), 0.3f);
                case "lampRed": return Lit("Eom_LampRed", Hex(0xFF3B28), 0.6f, 0f, Hex(0xFF3B28) * 2f);
                case "lampAmber": return Lit("Eom_LampAmber", Hex(0xFF9A1F), 0.6f, 0f, Hex(0xFF9A1F) * 2f);
                case "screenRed": return Lit("Eom_ScreenRed", Hex(0x3A0606), 0.6f, 0f, Hex(0x5A0A08));
                case "discRed": return Lit("Eom_DiscRed", Hex(0xE3221B), 0.35f);
                case "discWhite": return Lit("Eom_DiscWhite", Hex(0xF5F2EE), 0.35f);
                case "plaqueOrange": return Lit("Eom_PlaqueOrange", Hex(0xE5401A), 0.4f);
                case "plaqueBlue": return Lit("Eom_PlaqueBlue", Hex(0x1C5FE0), 0.4f);
                case "plaqueGold": return Lit("Eom_PlaqueGold", Hex(0xD99A12), 0.4f);
                case "glove": return Lit("Eom_GloveWhite", Hex(0xF2F2F0), 0.3f);
                case "operator": return Lit("Eom_OperatorBlock", BlockColors[5], 0.45f, 0.3f);
                case "mesaA": return Lit("Eom_MesaA", Hex(0xB86246), 0.05f, 0f, null, true);
                case "mesaB": return Lit("Eom_MesaB", Hex(0xC9825A), 0.05f, 0f, null, true);
                case "mesaC": return Lit("Eom_MesaC", Hex(0x9A5040), 0.05f, 0f, null, true);
                case "pine": return Lit("Eom_Pine", Hex(0x2E6B38), 0.05f);
                case "trunk": return Lit("Eom_Trunk", Hex(0x5A3B26), 0.05f);
                case "valley": return Lit("Eom_Valley", Hex(0x7E8F4A), 0.05f);
                case "towerRust": return Lit("Eom_TowerRust", Hex(0x8A5A2E), 0.2f, 0.3f);
                case "towerYellow": return Lit("Eom_TowerYellow", Hex(0xE0A21A), 0.3f, 0.2f);
                case "cloud": return Unlit("Eom_Cloud", new Color(1f, 1f, 1f, 0.92f), true);
                case "ray": return Unlit("Eom_Ray", new Color(0.3f, 0.9f, 1f, 0.8f), true);
                case "aim": return Unlit("Eom_AimBeam", new Color(1f, 0.15f, 0.12f, 0.75f), true);
                case "shot": return Unlit("Eom_ShotBeam", new Color(1f, 0.3f, 0.25f, 1f), true);
                case "fade": return Unlit("Eom_Fade", new Color(0.02f, 0.03f, 0.06f, 0f), true, true);
                case "highlight": return Unlit("Eom_Highlight", new Color(1f, 0.8f, 0.15f, 1f));
                default: throw new System.ArgumentException("unknown material key " + key);
            }
        }

        public static Material Skybox()
        {
            var m = LoadOrCreate("Eom_SkyCanyon", "Skybox/Procedural");
            m.SetFloat("_SunDisk", 1f);
            m.SetFloat("_SunSize", 0.04f);
            m.SetFloat("_AtmosphereThickness", 0.75f);
            m.SetColor("_SkyTint", new Color(0.3f, 0.55f, 0.98f));
            m.SetColor("_GroundColor", new Color(0.62f, 0.5f, 0.42f));
            m.SetFloat("_Exposure", 1.3f);
            EditorUtility.SetDirty(m);
            return m;
        }

        // ------------------------------------------------------------------ font
        public const string Glyphs = " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~\u00b2\u00bd\u00d7\u2212\u2014\u2013\u2022\u00b7\u2192\u2190\u00b0";

        public static TMP_FontAsset Font()
        {
            if (font != null) return font;
            EomEditorPaths.EnsureFolder(EomEditorPaths.Fonts);
            string path = EomEditorPaths.Fonts + "/EomLiberationSans SDF.asset";
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (font == null)
            {
                var src = AssetDatabase.LoadAssetAtPath<Font>("Assets/TextMesh Pro/Fonts/LiberationSans.ttf");
                if (src == null) { font = TMP_Settings.defaultFontAsset; return font; }
                var fa = TMP_FontAsset.CreateFontAsset(src, 90, 9, GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, false);
                fa.name = "EomLiberationSans SDF";
                AssetDatabase.CreateAsset(fa, path);
                fa.atlasTextures[0].name = "EomLiberationSans Atlas";
                AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
                fa.material.name = "EomLiberationSans Material";
                AssetDatabase.AddObjectToAsset(fa.material, fa);
                font = fa;
            }
            if (!font.HasCharacters(Glyphs))
            {
                font.atlasPopulationMode = AtlasPopulationMode.Dynamic;
                string missing;
                font.TryAddCharacters(Glyphs, out missing);
                if (!string.IsNullOrEmpty(missing)) Debug.LogWarning("[Eom] font is missing glyphs: " + missing);
            }
            font.atlasPopulationMode = AtlasPopulationMode.Static;
            EditorUtility.SetDirty(font);
            AssetDatabase.SaveAssets();
            return font;
        }

        // ------------------------------------------------------------------ meshes / nodes
        public static Mesh SaveMesh(Mesh mesh)
        {
            Mesh cached;
            if (meshCache.TryGetValue(mesh.name, out cached) && cached != null) { Object.DestroyImmediate(mesh); return cached; }
            EomEditorPaths.EnsureFolder(EomEditorPaths.Meshes);
            var saved = EomGlbPrefabBuilder.SaveMesh(mesh, EomEditorPaths.Meshes + "/" + mesh.name + ".asset");
            meshCache[saved.name] = saved;
            return saved;
        }

        public static Mesh BoxMesh(Vector3 size, float uvPerMetre = 0f)
        {
            string n = "EomBox_" + Mathf.RoundToInt(size.x * 1000) + "x" + Mathf.RoundToInt(size.y * 1000) + "x" + Mathf.RoundToInt(size.z * 1000) + (uvPerMetre > 0 ? "_uv" + Mathf.RoundToInt(uvPerMetre * 100) : string.Empty);
            Mesh cached;
            if (meshCache.TryGetValue(n, out cached) && cached != null) return cached;
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(EomEditorPaths.Meshes + "/" + n + ".asset");
            if (existing != null) { meshCache[n] = existing; return existing; }
            return SaveMesh(EomMeshFactory.Box(n, size, uvPerMetre));
        }

        public static GameObject Node(string name, Transform parent, Vector3 localPos, Quaternion? localRot = null)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot ?? Quaternion.identity;
            return go;
        }

        public static MeshRenderer Place(string name, Transform parent, Mesh mesh, Material mat, Vector3 pos, Quaternion? rot = null, Vector3? scale = null)
        {
            var go = Node(name, parent, pos, rot);
            if (scale.HasValue) go.transform.localScale = scale.Value;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            return r;
        }

        public static MeshRenderer Box(string name, Transform parent, Vector3 size, Material mat, Vector3 pos, Quaternion? rot = null, bool collider = false)
        {
            var r = Place(name, parent, BoxMesh(size), mat, pos, rot);
            if (collider) r.gameObject.AddComponent<BoxCollider>().size = size;
            return r;
        }

        // ------------------------------------------------------------------ text
        /// <summary>World-space TextMeshPro. Readable side faces -Z. capMetres is the approximate letter height.</summary>
        public static TextMeshPro Text(string name, Transform parent, string text, float capMetres, Color color, Vector3 pos, Vector2 box,
            TextAlignmentOptions align = TextAlignmentOptions.Center, bool bold = false, bool wrap = true)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<TextMeshPro>();
            t.font = Font();
            t.text = text;
            t.fontSize = capMetres * 14f;
            t.color = color;
            t.alignment = align;
            t.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            t.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow;
            t.rectTransform.sizeDelta = box;
            t.rectTransform.localPosition = pos;
            t.rectTransform.localRotation = Quaternion.identity;
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null) { mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false; }
            return t;
        }

        // ------------------------------------------------------------------ panels and buttons
        /// <summary>Navy board with a thick frame (brown or steel bars) and corner bolts. Content plane is z = -0.03 (face toward -Z).</summary>
        public static Transform Panel(string name, Transform parent, Vector2 size, Vector3 pos, Quaternion rot, string frame = "frameBrown", float bar = 0.07f, string face = "navy")
        {
            var root = Node(name, parent, pos, rot).transform;
            Box("Face", root, new Vector3(size.x, size.y, 0.03f), M(face), Vector3.zero);
            float d = 0.06f;
            Box("FrameTop", root, new Vector3(size.x + bar * 2, bar, d), M(frame), new Vector3(0, size.y / 2 + bar / 2, -0.01f));
            Box("FrameBottom", root, new Vector3(size.x + bar * 2, bar, d), M(frame), new Vector3(0, -size.y / 2 - bar / 2, -0.01f));
            Box("FrameLeft", root, new Vector3(bar, size.y, d), M(frame), new Vector3(-size.x / 2 - bar / 2, 0, -0.01f));
            Box("FrameRight", root, new Vector3(bar, size.y, d), M(frame), new Vector3(size.x / 2 + bar / 2, 0, -0.01f));
            var bolt = SaveMesh(EomMeshFactory.Cylinder("EomBolt", bar * 0.22f, 0.02f, 10, true));
            int k = 0;
            foreach (var c in new[] { new Vector2(-1, -1), new Vector2(-1, 1), new Vector2(1, -1), new Vector2(1, 1) })
                Place("Bolt" + k++, root, bolt, M("bolt"), new Vector3(c.x * (size.x / 2 + bar / 2), c.y * (size.y / 2 + bar / 2), -0.045f));
            return root;
        }

        /// <summary>A pressable 3D button: dark bezel, coloured cap (tinted at runtime), bold label. Collider is a trigger.</summary>
        public static EomPressButton Button(string name, Transform parent, string label, Vector2 size, Color color, Vector3 pos, Quaternion? rot = null, float labelCap = 0f, Color? labelColor = null)
        {
            var root = Node(name, parent, pos, rot).transform;
            Box("Bezel", root, new Vector3(size.x + 0.02f, size.y + 0.02f, 0.02f), M("buttonBezel"), new Vector3(0, 0, 0.005f));
            var cap = Node("Cap", root, new Vector3(0, 0, -0.012f)).transform;
            var capMesh = SaveMesh(EomMeshFactory.Chamfered("EomBtnCap_" + Mathf.RoundToInt(size.x * 1000) + "x" + Mathf.RoundToInt(size.y * 1000), new Vector3(size.x, size.y, 0.02f), Mathf.Min(size.x, size.y) * 0.12f));
            var capR = Place("CapMesh", cap, capMesh, Lit("Eom_ButtonCap_" + ColorUtility.ToHtmlStringRGB(color), color, 0.45f), Vector3.zero);
            float lc = labelCap > 0 ? labelCap : Mathf.Min(size.y * 0.42f, 0.05f);
            var text = Text("Label", cap, label, lc, labelColor ?? White, new Vector3(0, 0, -0.0115f), new Vector2(size.x * 0.94f, size.y), TextAlignmentOptions.Center, true, false);
            text.enableAutoSizing = true; text.fontSizeMin = text.fontSize * 0.4f; text.fontSizeMax = text.fontSize;
            var col = root.gameObject.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(size.x + 0.02f, size.y + 0.02f, 0.06f);
            col.center = new Vector3(0, 0, -0.015f);
            var b = root.gameObject.AddComponent<EomPressButton>();
            b.buttonId = name; b.cap = cap; b.capRenderer = capR; b.label = text; b.baseColor = color;
            return b;
        }

        /// <summary>A rounded label badge (e.g. LEVEL 1 tab, numbered circle).</summary>
        public static TextMeshPro Badge(string name, Transform parent, string text, Vector2 size, Color fill, Vector3 pos, float cap, Color? textColor = null)
        {
            var root = Node(name, parent, pos).transform;
            var mesh = SaveMesh(EomMeshFactory.Chamfered("EomBadge_" + Mathf.RoundToInt(size.x * 1000) + "x" + Mathf.RoundToInt(size.y * 1000), new Vector3(size.x, size.y, 0.03f), Mathf.Min(size.x, size.y) * 0.18f));
            Place("Fill", root, mesh, Lit("Eom_Badge_" + ColorUtility.ToHtmlStringRGB(fill), fill, 0.45f), Vector3.zero);
            return Text("Text", root, text, cap, textColor ?? White, new Vector3(0, 0, -0.017f), size, TextAlignmentOptions.Center, true, false);
        }

        public static TextMeshPro CircleBadge(string name, Transform parent, string text, float radius, Color fill, Vector3 pos)
        {
            var root = Node(name, parent, pos).transform;
            var disc = SaveMesh(EomMeshFactory.Cylinder("EomCircleBadge_" + Mathf.RoundToInt(radius * 1000), radius, 0.02f, 24, true));
            Place("Fill", root, disc, Lit("Eom_Badge_" + ColorUtility.ToHtmlStringRGB(fill), fill, 0.5f), Vector3.zero);
            var ring = SaveMesh(EomMeshFactory.Ring("EomCircleBadgeRing_" + Mathf.RoundToInt(radius * 1000), radius * 0.92f, radius * 1.08f, 32));
            Place("Rim", root, ring, M("discWhite"), new Vector3(0, 0, -0.011f));
            return Text("Text", root, text, radius * 0.9f, White, new Vector3(0, 0, -0.012f), new Vector2(radius * 2, radius * 2), TextAlignmentOptions.Center, true, false);
        }

        public static GameObject SavePrefab(GameObject root, string path)
        {
            EomEditorPaths.EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'));
            var p = PrefabUtility.SaveAsPrefabAsset(root, path);
            return p;
        }
    }
}