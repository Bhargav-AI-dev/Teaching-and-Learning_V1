using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace DistanceDisplacement.Editor
{
    /// <summary>
    /// Low-poly colour palette: one small texture with flat colour cells. Procedural meshes (meadow, pines,
    /// boulders, mountains, clouds, boardwalk) point their UVs at a cell, so they all share ONE URP/Lit
    /// material (few draw calls, GPU instancing and static batching friendly).
    /// </summary>
    public static class DDPalette
    {
        public const string TexturePath = DDSceneBuilder.Root + "/Materials/Ground/T_DDPalette.png";
        const int Cells = 8, CellPx = 8;
        static readonly List<Color> colors = new List<Color>();

        public static readonly Color Grass1 = Hex("7CC152"), Grass2 = Hex("6DB548"), Grass3 = Hex("8ACB5C"), Grass4 = Hex("5FA843");
        public static readonly Color Dirt = Hex("C99A64"), DirtDark = Hex("B5854F"), Clearing = Hex("B98B5A");
        public static readonly Color Pine1 = Hex("2F7D3A"), Pine2 = Hex("38914A"), Pine3 = Hex("42A556"), Trunk = Hex("6B4423");
        public static readonly Color Rock1 = Hex("808A93"), Rock2 = Hex("6E7780"), Rock3 = Hex("97A0A8");
        public static readonly Color Mountain1 = Hex("6F8FB8"), Mountain2 = Hex("7D9CC4"), Mountain3 = Hex("8AA6C9"), Snow = Hex("F4F7FB");
        public static readonly Color Cloud = Hex("FFFFFF"), CloudShade = Hex("E3ECF7");
        public static readonly Color Plank1 = Hex("B07A45"), Plank2 = Hex("A06C3C"), Post = Hex("6B4423"), Rail = Hex("7B5030");
        public static readonly Color Fence = Hex("8A5A33"), Pole = Hex("D9D9D9"), WaterBed = Hex("2E6FB8"), Bank = Hex("9C8B6A");

        public static Color Hex(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var c); return c; }

        static void EnsureList()
        {
            if (colors.Count > 0) return;
            foreach (var c in new[] { Grass1, Grass2, Grass3, Grass4, Dirt, DirtDark, Clearing, Pine1, Pine2, Pine3, Trunk, Rock1, Rock2, Rock3,
                Mountain1, Mountain2, Mountain3, Snow, Cloud, CloudShade, Plank1, Plank2, Post, Rail, Fence, Pole, WaterBed, Bank,
                Hex("D2463C"), Hex("2F6FE0"), Hex("3FA34D"), Hex("E0352B"), Hex("4CAF50"), Hex("3E8F3E"), Hex("FFD24A"), Hex("5A3418") })
                colors.Add(c);
        }

        /// <summary>UV at the centre of the palette cell closest to c (adds c when there is room).</summary>
        public static Vector2 UV(Color c)
        {
            EnsureList();
            int best = 0; float bestD = float.MaxValue;
            for (int i = 0; i < colors.Count; i++)
            {
                float d = Sq(colors[i].r - c.r) + Sq(colors[i].g - c.g) + Sq(colors[i].b - c.b);
                if (d < bestD) { bestD = d; best = i; }
            }
            if (bestD > 0.0004f && colors.Count < Cells * Cells) { colors.Add(c); best = colors.Count - 1; }
            return new Vector2((best % Cells + 0.5f) / Cells, (best / Cells + 0.5f) / Cells);
        }

        static float Sq(float x) => x * x;

        /// <summary>Writes the palette PNG (call after all meshes were built) and returns the texture asset.</summary>
        public static Texture2D Save()
        {
            EnsureList();
            int size = Cells * CellPx;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color[size * size];
            for (int i = 0; i < Cells * Cells; i++)
            {
                var c = i < colors.Count ? colors[i] : Color.magenta;
                int cx = i % Cells, cy = i / Cells;
                for (int y = 0; y < CellPx; y++) for (int x = 0; x < CellPx; x++) px[(cy * CellPx + y) * size + cx * CellPx + x] = c;
            }
            tex.SetPixels(px); tex.Apply();
            var bytes = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);
            bool changed = !File.Exists(TexturePath) || !System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(TexturePath), bytes);
            if (changed) { File.WriteAllBytes(TexturePath, bytes); AssetDatabase.ImportAsset(TexturePath, ImportAssetOptions.ForceSynchronousImport); }
            var importer = (TextureImporter)AssetImporter.GetAtPath(TexturePath);
            if (importer.filterMode != FilterMode.Point || importer.mipmapEnabled || importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                importer.filterMode = FilterMode.Point; importer.mipmapEnabled = false; importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.wrapMode = TextureWrapMode.Clamp; importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath);
        }

        public static void Reset() { colors.Clear(); }
    }
}
