using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace DistanceDisplacement.NumberSmash.Editor
{
    /// <summary>
    /// "Sunny park" art: surface textures derived from real photo textures already in the project (downsized for Quest and
    /// saved in the feature's Art/Textures folder), a real HDRI sky converted to an LDR panorama, and HQP vegetation placed by
    /// reference. Every source is optional: a missing file falls back to a procedural texture or a simple procedural tree.
    /// </summary>
    public static partial class NSSceneBuilder
    {
        // ---- reused project assets (read only; never modified)
        const string SrcGrass = "Assets/circuit-de-spa-francorchamps-2022-layout/textures/grass-detail19.png";
        const string SrcRealistic = "Assets/Game_Assets/DistanceTimeGraph/Textures/Realistic/";
        const string SrcSky = SrcRealistic + "DTG_Sky_PartlyCloudy_4k.hdr";
        const string Hqp = "Assets/HQP STUDIOS/Low Poly Trees and Vegetation - Pack/Prefabs/";

        /// <summary>Where the sun should appear (azimuth in the XZ plane, degrees from +X toward +Z): behind-right of a learner at START.</summary>
        const float SunAzimuthDeg = -120f;

        /// <summary>Result of the sky conversion: sun direction (toward the sun), fog / ambient colours (sRGB).</summary>
        static Vector3 skySunDir = new Vector3(-0.35f, 0.74f, -0.57f).normalized;
        static Color skyFog = new Color(0.78f, 0.83f, 0.9f), skyZenith = new Color(0.55f, 0.68f, 0.88f), skyHorizon = new Color(0.78f, 0.83f, 0.9f);
        static float skyRotation;
        static readonly List<string> reusedSources = new List<string>();
        static int vegetationTris, vegetationCount, vegetationMissing;
        static readonly Dictionary<string, Material> vegMats = new Dictionary<string, Material>();

        // ------------------------------------------------------------------ pixel helpers
        static Color32[] LoadPixels(string path, out int w, out int h)
        {
            w = h = 0;
            if (!File.Exists(path)) return null;
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            try
            {
                if (!t.LoadImage(File.ReadAllBytes(path), false)) return null;
                w = t.width; h = t.height;
                if (!reusedSources.Contains(path)) reusedSources.Add(path);
                return t.GetPixels32();
            }
            finally { Object.DestroyImmediate(t); }
        }

        /// <summary>Box-filter downsample by an integer factor (sources are power-of-two photo textures).</summary>
        static Color32[] Downsample(Color32[] src, int w, int h, int tw, int th)
        {
            int fx = Mathf.Max(1, w / tw), fy = Mathf.Max(1, h / th);
            var dst = new Color32[tw * th];
            int n = fx * fy;
            for (int y = 0; y < th; y++)
                for (int x = 0; x < tw; x++)
                {
                    int r = 0, g = 0, b = 0, a = 0;
                    for (int j = 0; j < fy; j++)
                    {
                        int row = (Mathf.Min(h - 1, y * fy + j)) * w;
                        for (int i = 0; i < fx; i++)
                        {
                            var c = src[row + Mathf.Min(w - 1, x * fx + i)];
                            r += c.r; g += c.g; b += c.b; a += c.a;
                        }
                    }
                    dst[y * tw + x] = new Color32((byte)(r / n), (byte)(g / n), (byte)(b / n), (byte)(a / n));
                }
            return dst;
        }

        /// <summary>Downsampled normal map: decode, average, renormalise.</summary>
        static Color32[] DownsampleNormal(Color32[] src, int w, int h, int tw, int th)
        {
            int fx = Mathf.Max(1, w / tw), fy = Mathf.Max(1, h / th);
            var dst = new Color32[tw * th];
            for (int y = 0; y < th; y++)
                for (int x = 0; x < tw; x++)
                {
                    Vector3 sum = Vector3.zero;
                    for (int j = 0; j < fy; j++)
                        for (int i = 0; i < fx; i++)
                        {
                            var c = src[Mathf.Min(h - 1, y * fy + j) * w + Mathf.Min(w - 1, x * fx + i)];
                            sum += new Vector3(c.r / 127.5f - 1f, c.g / 127.5f - 1f, c.b / 127.5f - 1f);
                        }
                    dst[y * tw + x] = EncodeNormal(sum);
                }
            return dst;
        }

        static Color32 EncodeNormal(Vector3 n)
        {
            if (n.sqrMagnitude < 1e-8f) n = Vector3.forward;
            n.Normalize();
            return new Color32((byte)Mathf.Clamp(Mathf.RoundToInt((n.x * 0.5f + 0.5f) * 255f), 0, 255),
                               (byte)Mathf.Clamp(Mathf.RoundToInt((n.y * 0.5f + 0.5f) * 255f), 0, 255),
                               (byte)Mathf.Clamp(Mathf.RoundToInt((n.z * 0.5f + 0.5f) * 255f), 0, 255), 255);
        }

        /// <summary>Tangent-space normal map from a (tileable) height field.</summary>
        static Color32[] NormalFromHeight(float[] height, int w, int h, float strength)
        {
            var dst = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float l = height[y * w + (x - 1 + w) % w], r = height[y * w + (x + 1) % w];
                    float d = height[((y - 1 + h) % h) * w + x], u = height[((y + 1) % h) * w + x];
                    dst[y * w + x] = EncodeNormal(new Vector3((l - r) * strength, (d - u) * strength, 1f));
                }
            return dst;
        }

        static float Lum(Color32 c) { return (0.299f * c.r + 0.587f * c.g + 0.114f * c.b) / 255f; }

        /// <summary>Tileable fractal value noise in [0,1] (deterministic).</summary>
        static float[] TileNoise(int size, int baseCells, int octaves, int seed)
        {
            var result = new float[size * size];
            var rng = new System.Random(seed);
            float amp = 1f, total = 0f;
            for (int o = 0; o < octaves; o++)
            {
                int cells = baseCells << o;
                var grid = new float[cells * cells];
                for (int i = 0; i < grid.Length; i++) grid[i] = (float)rng.NextDouble();
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float gx = x * cells / (float)size, gy = y * cells / (float)size;
                        int x0 = (int)gx, y0 = (int)gy;
                        float tx = gx - x0, ty = gy - y0;
                        tx = tx * tx * (3f - 2f * tx); ty = ty * ty * (3f - 2f * ty);
                        int x1 = (x0 + 1) % cells, y1 = (y0 + 1) % cells;
                        float a = Mathf.Lerp(grid[y0 * cells + x0], grid[y0 * cells + x1], tx);
                        float b = Mathf.Lerp(grid[y1 * cells + x0], grid[y1 * cells + x1], tx);
                        result[y * size + x] += Mathf.Lerp(a, b, ty) * amp;
                    }
                total += amp;
                amp *= 0.5f;
            }
            for (int i = 0; i < result.Length; i++) result[i] /= total;
            return result;
        }

        /// <summary>Writes a surface texture PNG (only when its bytes changed) and sets up its importer for tiling on Quest.</summary>
        static Texture2D WriteSurface(string name, Color32[] px, int w, int h, bool normal, int maxSize = 1024, bool mips = true,
            TextureWrapMode wrapU = TextureWrapMode.Repeat, TextureWrapMode wrapV = TextureWrapMode.Repeat)
        {
            string path = TextureDir + "/" + name + ".png";
            AssertInRoot(path);
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.SetPixels32(px);
            tex.Apply();
            byte[] png = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);
            if (!File.Exists(path) || !BytesEqual(File.ReadAllBytes(path), png))
            {
                File.WriteAllBytes(path, png);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti != null)
            {
                var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                bool changed = ti.textureType != type || ti.mipmapEnabled != mips || ti.wrapModeU != wrapU || ti.wrapModeV != wrapV
                               || ti.maxTextureSize != maxSize || ti.anisoLevel != 4 || ti.alphaSource != TextureImporterAlphaSource.None
                               || (!normal && !ti.sRGBTexture);
                if (changed)
                {
                    ti.textureType = type;
                    if (!normal) ti.sRGBTexture = true;
                    ti.mipmapEnabled = mips;
                    ti.wrapModeU = wrapU;
                    ti.wrapModeV = wrapV;
                    ti.maxTextureSize = maxSize;
                    ti.anisoLevel = 4;
                    ti.alphaSource = TextureImporterAlphaSource.None;
                    ti.alphaIsTransparency = false;
                    ti.SaveAndReimport();
                }
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // ------------------------------------------------------------------ surface textures
        sealed class Surface { public Texture2D albedo, normal; }

        /// <summary>Fresh lawn: the project's photo grass (spa track pack), graded a little greener, plus a normal map from its luminance.</summary>
        static Surface GrassSurface()
        {
            const int S = 1024;
            var src = LoadPixels(SrcGrass, out int w, out int h);
            Color32[] px;
            if (src != null) px = Downsample(src, w, h, S, S);
            else
            {
                // procedural fallback: mottled green noise
                var n = TileNoise(S, 16, 6, 11);
                px = new Color32[S * S];
                for (int i = 0; i < px.Length; i++)
                    px[i] = new Color32((byte)(60 + 50 * n[i]), (byte)(95 + 80 * n[i]), (byte)(40 + 30 * n[i]), 255);
            }
            var height = new float[S * S];
            for (int i = 0; i < px.Length; i++)
            {
                var c = px[i];
                float r = c.r / 255f, g = c.g / 255f, b = c.b / 255f;
                height[i] = 0.299f * r + 0.587f * g + 0.114f * b;
                // greener, a touch brighter and more saturated: a mown summer lawn instead of dry autumn grass
                r *= 0.84f; g *= 1.08f; b *= 0.70f;
                float l = 0.299f * r + 0.587f * g + 0.114f * b;
                r = Mathf.Lerp(l, r, 1.18f) * 1.1f; g = Mathf.Lerp(l, g, 1.18f) * 1.1f; b = Mathf.Lerp(l, b, 1.18f) * 1.1f;
                px[i] = new Color32((byte)Mathf.Clamp(r * 255f, 0f, 255f), (byte)Mathf.Clamp(g * 255f, 0f, 255f), (byte)Mathf.Clamp(b * 255f, 0f, 255f), 255);
            }
            return new Surface
            {
                albedo = WriteSurface("T_NS_Grass", px, S, S, false),
                normal = WriteSurface("T_NS_Grass_N", NormalFromHeight(height, S, S, 2.2f), S, S, true)
            };
        }

        /// <summary>Large-scale lawn variation (URP Lit detail albedo, x2 multiply): lush and dry patches that break up tiling.</summary>
        static Texture2D GroundVariation()
        {
            const int S = 256;
            var n1 = TileNoise(S, 4, 4, 21);
            var n2 = TileNoise(S, 3, 3, 37);
            var px = new Color32[S * S];
            for (int i = 0; i < px.Length; i++)
            {
                float v = 0.5f + (n1[i] - 0.5f) * 0.16f;
                float dry = (n2[i] - 0.5f) * 0.07f;
                px[i] = new Color32((byte)Mathf.Clamp((v + dry) * 255f, 0f, 255f), (byte)Mathf.Clamp(v * 255f, 0f, 255f),
                                    (byte)Mathf.Clamp((v - dry * 1.4f) * 255f, 0f, 255f), 255);
            }
            return WriteSurface("T_NS_GroundVariation", px, S, S, false, 256);
        }

        /// <summary>Photo texture pair from the project's Distance-Time-Graph realistic set (Poly Haven, CC0), downsized.</summary>
        static Surface DerivedSurface(string srcName, string name, int size, Color32 fallback)
        {
            var a = LoadPixels(SrcRealistic + "DTG_" + srcName + "_Albedo.jpg", out int w, out int h);
            var n = LoadPixels(SrcRealistic + "DTG_" + srcName + "_Normal.jpg", out int nw, out int nh);
            var s = new Surface();
            if (a != null) s.albedo = WriteSurface("T_NS_" + name, Downsample(a, w, h, size, size), size, size, false);
            else
            {
                var noise = TileNoise(size, 8, 5, name.Length * 13);
                var px = new Color32[size * size];
                for (int i = 0; i < px.Length; i++)
                {
                    float k = 0.8f + 0.4f * noise[i];
                    px[i] = new Color32((byte)Mathf.Clamp(fallback.r * k, 0, 255), (byte)Mathf.Clamp(fallback.g * k, 0, 255), (byte)Mathf.Clamp(fallback.b * k, 0, 255), 255);
                }
                s.albedo = WriteSurface("T_NS_" + name, px, size, size, false);
            }
            if (n != null) s.normal = WriteSurface("T_NS_" + name + "_N", DownsampleNormal(n, nw, nh, size, size), size, size, true);
            return s;
        }

        /// <summary>
        /// Square stone pavers (0.5 m slabs, 2 m per texture repeat) with recessed grout and bevelled edges. Each slab samples
        /// the project's concrete photo texture at its own offset and gets a slight tint, so the walkway reads as real paving.
        /// </summary>
        static Surface PaverSurface()
        {
            const int S = 1024, tile = 256, grout = 5, bevel = 7;
            var conc = LoadPixels(SrcRealistic + "DTG_Concrete_Albedo.jpg", out int cw, out int ch);
            int CS = 1024;
            Color32[] detail = conc != null ? Downsample(conc, cw, ch, CS, CS) : null;
            float[] noise = detail == null ? TileNoise(CS, 16, 6, 5) : null;
            var rng = new System.Random(19);
            int tiles = S / tile;
            var tint = new Vector3[tiles * tiles];
            var offs = new Vector2Int[tiles * tiles];
            for (int i = 0; i < tint.Length; i++)
            {
                float l = 0.9f + 0.18f * (float)rng.NextDouble();
                float warm = ((float)rng.NextDouble() - 0.5f) * 0.06f;
                tint[i] = new Vector3(l * (1f + warm), l, l * (1f - warm));
                offs[i] = new Vector2Int(rng.Next(CS), rng.Next(CS));
            }
            var baseCol = new Vector3(0.60f, 0.58f, 0.55f);
            var groutCol = new Vector3(0.30f, 0.29f, 0.27f);
            var px = new Color32[S * S];
            var height = new float[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    int tx = x / tile, ty = y / tile, lx = x % tile, ly = y % tile;
                    int edge = Mathf.Min(Mathf.Min(lx, tile - 1 - lx), Mathf.Min(ly, tile - 1 - ly));
                    int k = ty * tiles + tx;
                    float d;
                    if (detail != null)
                    {
                        var c = detail[((y + offs[k].y) % CS) * CS + (x + offs[k].x) % CS];
                        d = Lum(c);
                    }
                    else d = 0.45f + 0.2f * noise[((y + offs[k].y) % CS) * CS + (x + offs[k].x) % CS];
                    Vector3 col;
                    float hgt;
                    if (edge < grout) { col = groutCol * (0.85f + 0.3f * d); hgt = 0f; }
                    else
                    {
                        float b = Mathf.Clamp01((edge - grout) / (float)bevel);
                        b = b * b * (3f - 2f * b);
                        var t = tint[k];
                        col = Vector3.Scale(baseCol, t) * (0.72f + 0.6f * d) * Mathf.Lerp(0.88f, 1f, b);
                        hgt = 0.55f + 0.45f * b + (d - 0.5f) * 0.12f;
                    }
                    px[y * S + x] = new Color32((byte)Mathf.Clamp(col.x * 255f, 0f, 255f), (byte)Mathf.Clamp(col.y * 255f, 0f, 255f), (byte)Mathf.Clamp(col.z * 255f, 0f, 255f), 255);
                    height[y * S + x] = hgt;
                }
            return new Surface
            {
                albedo = WriteSurface("T_NS_Pavers", px, S, S, false),
                normal = WriteSurface("T_NS_Pavers_N", NormalFromHeight(height, S, S, 3.5f), S, S, true)
            };
        }

        /// <summary>URP Lit setup for a textured, tiling surface (UVs are in metres, so tileMetres = one texture repeat).</summary>
        static void SetSurface(Material m, Surface s, float tileMetres, float bump, Texture detail = null, float detailMetres = 40f)
        {
            var scale = Vector2.one / tileMetres;
            if (s.albedo != null)
            {
                m.SetTexture("_BaseMap", s.albedo);
                m.SetTextureScale("_BaseMap", scale);
                if (m.HasProperty("_MainTex")) { m.SetTexture("_MainTex", s.albedo); m.SetTextureScale("_MainTex", scale); }
            }
            if (s.normal != null)
            {
                m.SetTexture("_BumpMap", s.normal);
                m.SetFloat("_BumpScale", bump);
                m.EnableKeyword("_NORMALMAP");
            }
            else
            {
                m.SetTexture("_BumpMap", null);
                m.DisableKeyword("_NORMALMAP");
            }
            if (detail != null)
            {
                // URP applies the detail ST on top of the base map's UVs
                m.SetTexture("_DetailAlbedoMap", detail);
                m.SetTextureScale("_DetailAlbedoMap", Vector2.one * (tileMetres / detailMetres));
                m.SetFloat("_DetailAlbedoMapScale", 1f);
                m.EnableKeyword("_DETAIL_MULX2");
            }
            else
            {
                if (m.HasProperty("_DetailAlbedoMap")) m.SetTexture("_DetailAlbedoMap", null);
                m.DisableKeyword("_DETAIL_MULX2");
            }
            MarkTouched(m);
        }

        // ------------------------------------------------------------------ sky
        /// <summary>
        /// Converts the project's partly-cloudy HDRI (Poly Haven, CC0; used by the Distance-Time-Graph scene) into a 2048x1024 LDR
        /// panorama for Skybox/Panoramic (cheap on Quest), finds the sun in it, rotates the sky so the sun stands behind the learner
        /// at START, and samples fog / ambient colours from it. Falls back to the procedural skybox when the file is missing.
        /// </summary>
        static Material BuildSky()
        {
            string path = MaterialDir + "/M_NS_Skybox.mat";
            AssertInRoot(path);
            Texture2D pano = null;
            float[] rgb = null;
            int W = 0, H = 0;
            try { rgb = DecodeHdrHalf(SrcSky, out W, out H); }
            catch (Exception e) { Log("Sky HDRI could not be decoded (" + e.Message + "): procedural sky used."); }

            if (rgb != null)
            {
                reusedSources.Add(SrcSky);
                const float exposure = 1.55f;
                int best = 0; float bestL = -1f;
                var px = new Color32[W * H];
                Vector3 zen = Vector3.zero, hor = Vector3.zero; int zn = 0, hn = 0;
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        int i = y * W + x;
                        float r = rgb[i * 3], g = rgb[i * 3 + 1], b = rgb[i * 3 + 2];
                        float l = r + g + b;
                        if (y < H / 2 && l > bestL) { bestL = l; best = i; }
                        var c = new Vector3(ToSrgb(1f - Mathf.Exp(-r * exposure)), ToSrgb(1f - Mathf.Exp(-g * exposure)), ToSrgb(1f - Mathf.Exp(-b * exposure)));
                        // file rows run top (zenith) to bottom; Unity textures are stored bottom-up
                        px[(H - 1 - y) * W + x] = new Color32((byte)(c.x * 255f), (byte)(c.y * 255f), (byte)(c.z * 255f), 255);
                        if (y < H * 0.22f) { zen += c; zn++; }
                        else if (y > H * 0.46f && y < H * 0.495f) { hor += c; hn++; }
                    }
                pano = WriteSurface("T_NS_SkyPanorama", px, W, H, false, 2048, false, TextureWrapMode.Repeat, TextureWrapMode.Clamp);
                if (zn > 0) { zen /= zn; skyZenith = new Color(zen.x, zen.y, zen.z); }
                if (hn > 0) { hor /= hn; skyHorizon = new Color(hor.x, hor.y, hor.z); skyFog = skyHorizon; }

                // sun direction in panorama space (Skybox/Panoramic: u = 0.5 - atan2(z,x)/2pi, v = 1 - acos(y)/pi)
                float u = (best % W + 0.5f) / W, vTop = (best / W + 0.5f) / H;
                float lat = vTop * Mathf.PI, lon = 2f * Mathf.PI * (0.5f - u);
                float az = lon * Mathf.Rad2Deg;
                // the shader samples at R(rotation) * dir, i.e. a world direction at azimuth (az - rotation) shows the sun
                skyRotation = Mathf.Repeat(az - SunAzimuthDeg, 360f);
                float worldAz = (az - skyRotation) * Mathf.Deg2Rad;
                skySunDir = new Vector3(Mathf.Sin(lat) * Mathf.Cos(worldAz), Mathf.Cos(lat), Mathf.Sin(lat) * Mathf.Sin(worldAz)).normalized;
                Log("Sky: HDRI sun at elevation " + (90f - lat * Mathf.Rad2Deg).ToString("0.0") + " deg; sky rotated " + skyRotation.ToString("0.0") + " deg.");
            }

            var shader = Shader.Find(pano != null ? "Skybox/Panoramic" : "Skybox/Procedural");
            if (shader == null) return null;
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool created = m == null;
            if (created) m = new Material(shader); else m.shader = shader;
            m.name = "M_NS_Skybox";
            if (pano != null)
            {
                m.SetTexture("_MainTex", pano);
                if (m.HasProperty("_Mapping")) m.SetFloat("_Mapping", 1f);       // latitude-longitude layout
                if (m.HasProperty("_ImageType")) m.SetFloat("_ImageType", 0f);   // 360 degrees
                if (m.HasProperty("_Exposure")) m.SetFloat("_Exposure", 1f);
                if (m.HasProperty("_Tint")) m.SetColor("_Tint", new Color(0.5f, 0.5f, 0.5f));
                if (m.HasProperty("_Rotation")) m.SetFloat("_Rotation", skyRotation);
            }
            else
            {
                if (m.HasProperty("_SunSize")) m.SetFloat("_SunSize", 0.04f);
                if (m.HasProperty("_AtmosphereThickness")) m.SetFloat("_AtmosphereThickness", 0.9f);
                if (m.HasProperty("_SkyTint")) m.SetColor("_SkyTint", new Color(0.5f, 0.55f, 0.65f));
                if (m.HasProperty("_GroundColor")) m.SetColor("_GroundColor", new Color(0.42f, 0.45f, 0.4f));
                if (m.HasProperty("_Exposure")) m.SetFloat("_Exposure", 1.25f);
            }
            if (created) AssetDatabase.CreateAsset(m, path);
            MarkTouched(m);
            return m;
        }

        static float ToSrgb(float c)
        {
            c = Mathf.Clamp01(c);
            return c <= 0.0031308f ? 12.92f * c : 1.055f * Mathf.Pow(c, 1f / 2.4f) - 0.055f;
        }

        /// <summary>Minimal Radiance .hdr (RGBE, new-style RLE) reader; returns linear RGB at half resolution (2x2 box filter).</summary>
        static float[] DecodeHdrHalf(string path, out int outW, out int outH)
        {
            outW = outH = 0;
            if (!File.Exists(path)) return null;
            byte[] d = File.ReadAllBytes(path);
            int pos = 0, W = 0, H = 0;
            while (true)
            {
                int e = Array.IndexOf(d, (byte)'\n', pos);
                if (e < 0) throw new InvalidDataException("no resolution line");
                string line = System.Text.Encoding.ASCII.GetString(d, pos, e - pos).Trim();
                pos = e + 1;
                if (line.StartsWith("-Y"))
                {
                    var parts = line.Split(' ');
                    H = int.Parse(parts[1]); W = int.Parse(parts[3]);
                    break;
                }
            }
            outW = W / 2; outH = H / 2;
            var result = new float[outW * outH * 3];
            var scan = new byte[W * 4];
            var pow = new float[256];
            for (int i = 1; i < 256; i++) pow[i] = (float)Math.Pow(2.0, i - 136) * 0.25f;   // 0.25: 2x2 average into one output pixel
            for (int y = 0; y < H; y++)
            {
                if (d[pos] == 2 && d[pos + 1] == 2 && (d[pos + 2] << 8 | d[pos + 3]) == W)
                {
                    pos += 4;
                    for (int c = 0; c < 4; c++)
                    {
                        int x = 0;
                        while (x < W)
                        {
                            int n = d[pos++];
                            if (n > 128) { n -= 128; byte v = d[pos++]; for (int k = 0; k < n; k++) scan[(x + k) * 4 + c] = v; }
                            else { for (int k = 0; k < n; k++) scan[(x + k) * 4 + c] = d[pos++]; }
                            x += n;
                        }
                    }
                }
                else
                {
                    Buffer.BlockCopy(d, pos, scan, 0, W * 4);   // flat (uncompressed) scanline
                    pos += W * 4;
                }
                int oy = y / 2;
                for (int x = 0; x < W; x++)
                {
                    int ex = scan[x * 4 + 3];
                    if (ex == 0) continue;
                    float f = pow[ex];
                    int o = (oy * outW + x / 2) * 3;
                    result[o] += scan[x * 4] * f;
                    result[o + 1] += scan[x * 4 + 1] * f;
                    result[o + 2] += scan[x * 4 + 2] * f;
                }
            }
            return result;
        }

        // ------------------------------------------------------------------ vegetation (HQP prefabs by reference)
        /// <summary>
        /// Places an HQP prefab with its base on the ground, scaled to the wanted height. All vegetation shares one URP Lit
        /// material per source texture, so static batching merges it into very few draw calls. Returns null if the pack is missing.
        /// </summary>
        static GameObject Vegetation(Transform parent, string relPath, Vector3 groundPos, float height, float yaw, bool shadows)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Hqp + relPath);
            if (prefab == null) { vegetationMissing++; return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.localScale = Vector3.one;
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, yaw, 0f));
            var rends = go.GetComponentsInChildren<MeshRenderer>(true);
            if (rends.Length == 0) { Object.DestroyImmediate(go); vegetationMissing++; return null; }
            var b = rends[0].bounds;
            foreach (var rr in rends) b.Encapsulate(rr.bounds);
            float s = height / Mathf.Max(0.01f, b.size.y);
            go.transform.localScale = Vector3.one * s;
            go.transform.position = groundPos + Vector3.up * (-b.min.y * s - 0.03f);
            foreach (var rr in rends)
            {
                var mats = rr.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = VegetationMaterial(mats[i]);
                rr.sharedMaterials = mats;
                rr.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                rr.receiveShadows = true;
                GameObjectUtility.SetStaticEditorFlags(rr.gameObject, StaticEditorFlags.BatchingStatic);
                var mf = rr.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                    for (int k = 0; k < mf.sharedMesh.subMeshCount; k++) vegetationTris += (int)mf.sharedMesh.GetIndexCount(k) / 3;
            }
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            vegetationCount++;
            return go;
        }

        static Material VegetationMaterial(Material src)
        {
            Texture tex = src != null ? src.mainTexture : null;
            Color col = src != null && src.HasProperty("_BaseColor") ? src.GetColor("_BaseColor") : src != null && src.HasProperty("_Color") ? src.color : Color.white;
            string key = tex != null ? tex.name : "Col" + ColorUtility.ToHtmlStringRGB(col);
            key = key.Replace(' ', '_');
            Material m;
            if (vegMats.TryGetValue(key, out m)) return m;
            // a slightly darker, less saturated tint turns the pack's lime greens into natural summer foliage
            m = Mat("M_NS_Veg_" + key, (tex != null ? Color.white : col) * new Color(0.74f, 0.8f, 0.7f, 1f), 0.1f, texture: tex);
            vegMats[key] = m;
            return m;
        }

        /// <summary>TextMeshPro material with a dark outline so floor labels and window numbers stay crisp on any background.</summary>
        static Material OutlinedFontMaterial()
        {
            string path = MaterialDir + "/M_NS_FontOutlined.mat";
            AssertInRoot(path);
            var src = font.material;
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool created = m == null;
            if (created) m = new Material(src); else { m.shader = src.shader; m.CopyPropertiesFromMaterial(src); }
            m.name = "M_NS_FontOutlined";
            m.EnableKeyword("OUTLINE_ON");
            if (m.HasProperty("_OutlineWidth")) m.SetFloat("_OutlineWidth", 0.2f);
            if (m.HasProperty("_OutlineColor")) m.SetColor("_OutlineColor", new Color(0.06f, 0.08f, 0.12f, 1f));
            if (m.HasProperty("_FaceDilate")) m.SetFloat("_FaceDilate", 0.12f);
            if (created) AssetDatabase.CreateAsset(m, path);
            MarkTouched(m);
            return m;
        }
    }
}
