// SpeedTextureGen: draws every procedural texture (belt chevrons, hazard stripes, barcode, floor tiles, UI sprites and
// icons) with anti-aliased signed-distance shapes and saves them as PNGs under Assets/Game_Assets/Speed/Generated/Textures.
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace SpeedParcelSort.Editor
{
    public static class SpeedTextureGen
    {
        public const string Dir = "Assets/Game_Assets/Speed/Generated/Textures/";

        sealed class Canvas
        {
            public readonly int w, h;
            public readonly Color[] px;
            public Canvas(int w, int h, Color fill) { this.w = w; this.h = h; px = new Color[w * h]; for (int i = 0; i < px.Length; i++) px[i] = fill; }

            /// <summary>Paint where sdf(x,y) &lt; 0 (pixel units) with 1 px anti-aliasing. y grows upward.</summary>
            public void Fill(Func<float, float, float> sdf, Color c)
            {
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        float d = sdf(x + 0.5f, y + 0.5f);
                        float a = Mathf.Clamp01(0.5f - d) * c.a;
                        if (a <= 0f) continue;
                        int i = y * w + x;
                        Color b = px[i];
                        float outA = a + b.a * (1f - a);
                        Color o = outA > 0f ? (c * a + b * b.a * (1f - a)) / outA : Color.clear;
                        o.a = outA;
                        px[i] = o;
                    }
            }
        }

        static float Box(float x, float y, float cx, float cy, float hx, float hy, float r = 0f)
        {
            float dx = Mathf.Abs(x - cx) - (hx - r), dy = Mathf.Abs(y - cy) - (hy - r);
            float ox = Mathf.Max(dx, 0f), oy = Mathf.Max(dy, 0f);
            return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(dx, dy), 0f) - r;
        }
        static float Circle(float x, float y, float cx, float cy, float r) { return Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r; }
        static float Seg(float x, float y, float ax, float ay, float bx, float by, float r)
        {
            float px = x - ax, py = y - ay, vx = bx - ax, vy = by - ay;
            float t = Mathf.Clamp01((px * vx + py * vy) / (vx * vx + vy * vy));
            float dx = px - vx * t, dy = py - vy * t;
            return Mathf.Sqrt(dx * dx + dy * dy) - r;
        }
        static float Tri(float x, float y, Vector2 a, Vector2 b, Vector2 c)
        {
            float d = Mathf.Min(Seg(x, y, a.x, a.y, b.x, b.y, 0), Mathf.Min(Seg(x, y, b.x, b.y, c.x, c.y, 0), Seg(x, y, c.x, c.y, a.x, a.y, 0)));
            bool inside = Side(x, y, a, b) >= 0 && Side(x, y, b, c) >= 0 && Side(x, y, c, a) >= 0 || Side(x, y, a, b) <= 0 && Side(x, y, b, c) <= 0 && Side(x, y, c, a) <= 0;
            return inside ? -d : d;
        }
        static float Side(float x, float y, Vector2 a, Vector2 b) { return (b.x - a.x) * (y - a.y) - (b.y - a.y) * (x - a.x); }

        static Texture2D Save(Canvas c, string name, bool sprite, TextureWrapMode wrap, Vector4 border = default, bool mip = true)
        {
            var tex = new Texture2D(c.w, c.h, TextureFormat.RGBA32, false);
            tex.SetPixels(c.px);
            tex.Apply();
            string path = Dir + name + ".png";
            Directory.CreateDirectory(Dir);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = sprite ? TextureImporterType.Sprite : TextureImporterType.Default;
            if (sprite) { imp.spriteImportMode = SpriteImportMode.Single; imp.spriteBorder = border; imp.spritePixelsPerUnit = 100; }
            imp.wrapMode = wrap;
            imp.mipmapEnabled = mip && !sprite;
            imp.alphaIsTransparency = true;
            imp.maxTextureSize = 1024;
            imp.anisoLevel = sprite ? 1 : 8;
            imp.textureCompression = TextureImporterCompression.CompressedHQ;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        public static Color Hex(int rgb, float a = 1f) { var c = SpeedTheme.Hex(rgb); c.a = a; return c; }

        public static void GenerateAll()
        {
            BeltChevron(); Hazard(); Barcode(); Floor();
            RoundedRect(); RoundedOutline(); Glow();
            Stopwatch(); Lock(); Star(true); Star(false); Magnifier(); Chevrons();
            foreach (ParcelColor pc in Enum.GetValues(typeof(ParcelColor))) CubeIcon(pc);
            Shape("Shape_Square"); Shape("Shape_Triangle"); Shape("Shape_Circle"); Shape("Shape_Plus");
        }

        // Ribbed charcoal belt with a white chevron; v = 1 tile = 0.60 m (v grows toward the far end of the belt).
        static void BeltChevron()
        {
            int s = 512;
            var c = new Canvas(s, s, Hex(0x2B2E3A));
            for (int k = 0; k < 12; k++)
            {
                float y0 = k * s / 12f;
                c.Fill((x, y) => Box(x, y, s / 2f, y0 + 7f, s, 5f), Hex(0x22252F));
                c.Fill((x, y) => Box(x, y, s / 2f, y0 + 14f, s, 1.2f), Hex(0x3A3E4D));
            }
            Vector2 apex = new Vector2(s / 2f, s * 0.70f);
            c.Fill((x, y) => Mathf.Min(Seg(x, y, apex.x, apex.y, s * 0.25f, s * 0.48f, 18f), Seg(x, y, apex.x, apex.y, s * 0.75f, s * 0.48f, 18f)), Hex(0xF2F4F8));
            Save(c, "T_BeltChevron", false, TextureWrapMode.Repeat);
        }

        // Yellow/black 45 degree stripes, one period (8 cm) across the texture width.
        static void Hazard()
        {
            int s = 128;
            var c = new Canvas(s, s, Hex(0x111111));
            c.Fill((x, y) =>
            {
                float u = (x + y) / s;
                float f = u - Mathf.Floor(u);
                return (Mathf.Abs(f - 0.25f) - 0.25f) * s * 0.7f;
            }, Hex(0xFFC21A));
            Save(c, "T_Hazard", false, TextureWrapMode.Repeat);
        }

        static void Barcode()
        {
            int w = 256, h = 128;
            var c = new Canvas(w, h, Color.white);
            var rnd = new System.Random(77);
            float x0 = 22f;
            while (x0 < w - 26f)
            {
                float bw = rnd.Next(2, 7);
                float cx = x0 + bw / 2f;
                c.Fill((x, y) => Box(x, y, cx, h * 0.56f, bw / 2f, h * 0.30f), Hex(0x111111));
                x0 += bw + rnd.Next(2, 6);
            }
            c.Fill((x, y) => Box(x, y, w / 2f, 14f, w * 0.38f, 3f), Hex(0x555555));
            Save(c, "T_Barcode", false, TextureWrapMode.Clamp);
        }

        static void Floor()
        {
            int s = 512;
            var c = new Canvas(s, s, Hex(0xE9EEF5));
            c.Fill((x, y) => Mathf.Min(Mathf.Abs(x - 1f), Mathf.Abs(y - 1f)) - 1.2f, Hex(0xD3DAE4));
            c.Fill((x, y) => Box(x, y, s * 0.3f, s * 0.7f, s * 0.12f, s * 0.05f, 30f), Hex(0xF4F7FB, 0.6f));
            Save(c, "T_Floor", false, TextureWrapMode.Repeat);
        }

        static void RoundedRect()
        {
            int s = 96;
            var c = new Canvas(s, s, Color.clear);
            c.Fill((x, y) => Box(x, y, s / 2f, s / 2f, s / 2f - 1f, s / 2f - 1f, 30f), Color.white);
            Save(c, "UI_Rounded", true, TextureWrapMode.Clamp, new Vector4(36, 36, 36, 36));
        }

        static void RoundedOutline()
        {
            int s = 96;
            var c = new Canvas(s, s, Color.clear);
            c.Fill((x, y) => Mathf.Abs(Box(x, y, s / 2f, s / 2f, s / 2f - 5f, s / 2f - 5f, 26f)) - 3.5f, Color.white);
            Save(c, "UI_RoundedOutline", true, TextureWrapMode.Clamp, new Vector4(38, 38, 38, 38));
        }

        static void Glow()
        {
            int s = 128;
            var c = new Canvas(s, s, Color.clear);
            for (int k = 0; k < 10; k++)
            {
                float inset = 4f + k * 2.2f;
                c.Fill((x, y) => Box(x, y, s / 2f, s / 2f, s / 2f - inset, s / 2f - inset, 34f), new Color(1f, 1f, 1f, 0.1f));
            }
            Save(c, "UI_Glow", true, TextureWrapMode.Clamp, new Vector4(48, 48, 48, 48));
        }

        static void Stopwatch()
        {
            int s = 128;
            var c = new Canvas(s, s, Color.clear);
            c.Fill((x, y) => Mathf.Abs(Circle(x, y, 64, 56, 40)) - 7f, Color.white);
            c.Fill((x, y) => Box(x, y, 64, 108, 12, 7, 3), Color.white);
            c.Fill((x, y) => Seg(x, y, 64, 56, 64, 82, 6), Color.white);
            c.Fill((x, y) => Seg(x, y, 64, 56, 82, 56, 5), Color.white);
            Save(c, "Icon_Stopwatch", true, TextureWrapMode.Clamp);
        }

        static void Lock()
        {
            int s = 128;
            var c = new Canvas(s, s, Color.clear);
            c.Fill((x, y) => Box(x, y, 64, 44, 36, 30, 8), Color.white);
            c.Fill((x, y) => Mathf.Max(Mathf.Abs(Circle(x, y, 64, 76, 24)) - 7f, 70f - y), Color.white);
            c.Fill((x, y) => Circle(x, y, 64, 46, 8), new Color(0.1f, 0.12f, 0.2f, 1f));
            Save(c, "Icon_Lock", true, TextureWrapMode.Clamp);
        }

        static void Star(bool full)
        {
            int s = 128;
            var c = new Canvas(s, s, Color.clear);
            Vector2[] p = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float a = Mathf.PI / 2f + i * Mathf.PI / 5f;
                float r = i % 2 == 0 ? 58f : 24f;
                p[i] = new Vector2(64 + Mathf.Cos(a) * r, 62 + Mathf.Sin(a) * r);
            }
            Func<float, float, float> sdf = (x, y) =>
            {
                float d = float.MaxValue;
                for (int i = 0; i < 10; i++) d = Mathf.Min(d, Mathf.Min(Tri(x, y, new Vector2(64, 62), p[i], p[(i + 1) % 10]), d));
                return d;
            };
            if (full) c.Fill(sdf, Color.white);
            else c.Fill((x, y) => Mathf.Abs(sdf(x, y)) - 3.5f, Color.white);
            Save(c, full ? "Icon_StarFull" : "Icon_StarEmpty", true, TextureWrapMode.Clamp);
        }

        static void Magnifier()
        {
            int s = 128;
            var c = new Canvas(s, s, Color.clear);
            c.Fill((x, y) => Mathf.Abs(Circle(x, y, 54, 74, 34)) - 8f, Color.white);
            c.Fill((x, y) => Seg(x, y, 78, 50, 112, 14, 11), Color.white);
            c.Fill((x, y) => Circle(x, y, 54, 74, 27), new Color(0.55f, 0.8f, 1f, 0.5f));
            Save(c, "Icon_Magnifier", true, TextureWrapMode.Clamp);
        }

        static void Chevrons()
        {
            int w = 256, h = 128;
            var c = new Canvas(w, h, Color.clear);
            for (int i = 0; i < 3; i++)
            {
                float ox = 24 + i * 72;
                c.Fill((x, y) => Mathf.Min(Seg(x, y, ox, 108, ox + 46, 64, 15), Seg(x, y, ox + 46, 64, ox, 20, 15)), Color.white);
            }
            Save(c, "Icon_Chevrons", true, TextureWrapMode.Clamp);
        }

        static void CubeIcon(ParcelColor pc)
        {
            int s = 128;
            var c = new Canvas(s, s, Color.clear);
            var theme = ScriptableObject.CreateInstance<SpeedTheme>();
            Color baseC = theme.Parcel(pc);
            UnityEngine.Object.DestroyImmediate(theme);
            Color top = Color.Lerp(baseC, Color.white, 0.35f), right = Color.Lerp(baseC, Color.black, 0.3f);
            Vector2 t0 = new Vector2(64, 122), l = new Vector2(10, 94), r = new Vector2(118, 94), m = new Vector2(64, 66), b = new Vector2(64, 6), lb = new Vector2(10, 34), rb = new Vector2(118, 34);
            c.Fill((x, y) => Mathf.Max(Tri(x, y, t0, l, m), -1e5f) , top);
            c.Fill((x, y) => Tri(x, y, t0, m, r), top);
            c.Fill((x, y) => Mathf.Min(Tri(x, y, l, m, lb), Tri(x, y, m, b, lb)), baseC);
            c.Fill((x, y) => Mathf.Min(Tri(x, y, m, r, rb), Tri(x, y, m, rb, b)), right);
            Save(c, "Icon_Cube_" + pc, true, TextureWrapMode.Clamp);
        }

        static void Shape(string name)
        {
            int s = 128;
            var c = new Canvas(s, s, Color.clear);
            Color k = new Color(0.08f, 0.09f, 0.12f, 1f);
            switch (name)
            {
                case "Shape_Square": c.Fill((x, y) => Box(x, y, 64, 64, 44, 44, 6), k); break;
                case "Shape_Triangle": c.Fill((x, y) => Tri(x, y, new Vector2(64, 116), new Vector2(12, 18), new Vector2(116, 18)), k); break;
                case "Shape_Circle": c.Fill((x, y) => Circle(x, y, 64, 64, 48), k); break;
                default: c.Fill((x, y) => Mathf.Min(Box(x, y, 64, 64, 16, 50, 4), Box(x, y, 64, 64, 50, 16, 4)), k); break;
            }
            Save(c, name, true, TextureWrapMode.Clamp);
        }

        public static Texture2D Load(string name) { return AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + name + ".png"); }
        public static Sprite Sprite(string name) { return AssetDatabase.LoadAssetAtPath<Sprite>(Dir + name + ".png"); }
    }
}