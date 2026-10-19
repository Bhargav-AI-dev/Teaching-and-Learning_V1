using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion.EditorTools
{
    /// <summary>Minimal JSON reader plus the mapping of glTF properties onto <see cref="EomGlbDocument"/>.</summary>
    public static class EomGlbJsonParser
    {
        /// <summary>Extensions this converter implements or deliberately approximates. Any other REQUIRED extension is rejected.</summary>
        public static readonly string[] SupportedExtensions = { "KHR_materials_emissive_strength", "KHR_materials_specular" };

        sealed class Reader
        {
            readonly string s; int i;
            public Reader(string text) { s = text; }
            void Ws() { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }
            public object Top() { var v = Value(); Ws(); if (i != s.Length) throw new EomGlbFormatException("trailing JSON text at " + i); return v; }
            object Value()
            {
                Ws();
                if (i >= s.Length) throw new EomGlbFormatException("unexpected end of JSON");
                char c = s[i];
                if (c == '{') return Obj();
                if (c == '[') return Arr();
                if (c == '"') return Str();
                if (c == 't') { Lit("true"); return true; }
                if (c == 'f') { Lit("false"); return false; }
                if (c == 'n') { Lit("null"); return null; }
                return Num();
            }
            void Lit(string w) { if (string.CompareOrdinal(s, i, w, 0, w.Length) != 0) throw new EomGlbFormatException("bad literal at " + i); i += w.Length; }
            Dictionary<string, object> Obj()
            {
                var d = new Dictionary<string, object>(); i++; Ws();
                if (s[i] == '}') { i++; return d; }
                while (true)
                {
                    Ws(); string k = Str(); Ws();
                    if (s[i] != ':') throw new EomGlbFormatException("expected ':' at " + i);
                    i++; d[k] = Value(); Ws();
                    if (s[i] == ',') { i++; continue; }
                    if (s[i] == '}') { i++; return d; }
                    throw new EomGlbFormatException("expected ',' or '}' at " + i);
                }
            }
            List<object> Arr()
            {
                var l = new List<object>(); i++; Ws();
                if (s[i] == ']') { i++; return l; }
                while (true)
                {
                    l.Add(Value()); Ws();
                    if (s[i] == ',') { i++; continue; }
                    if (s[i] == ']') { i++; return l; }
                    throw new EomGlbFormatException("expected ',' or ']' at " + i);
                }
            }
            string Str()
            {
                if (s[i] != '"') throw new EomGlbFormatException("expected string at " + i);
                i++; var sb = new StringBuilder();
                while (i < s.Length && s[i] != '"')
                {
                    char c = s[i++];
                    if (c != '\\') { sb.Append(c); continue; }
                    char e = s[i++];
                    switch (e)
                    {
                        case 'n': sb.Append('\n'); break;
                        case 't': sb.Append('\t'); break;
                        case 'r': sb.Append('\r'); break;
                        case 'b': sb.Append('\b'); break;
                        case 'f': sb.Append('\f'); break;
                        case 'u': sb.Append((char)Convert.ToInt32(s.Substring(i, 4), 16)); i += 4; break;
                        default: sb.Append(e); break;
                    }
                }
                if (i >= s.Length) throw new EomGlbFormatException("unterminated string");
                i++; return sb.ToString();
            }
            double Num()
            {
                int st = i;
                while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
                double v;
                if (!double.TryParse(s.Substring(st, i - st), NumberStyles.Float, CultureInfo.InvariantCulture, out v)) throw new EomGlbFormatException("bad number at " + st);
                return v;
            }
        }

        public static object ParseValue(string json) { return new Reader(json).Top(); }

        static Dictionary<string, object> D(Dictionary<string, object> d, string k) { object v; return d != null && d.TryGetValue(k, out v) ? v as Dictionary<string, object> : null; }
        static List<object> L(Dictionary<string, object> d, string k) { object v; return d != null && d.TryGetValue(k, out v) && v is List<object> ? (List<object>)v : new List<object>(); }
        static int I(Dictionary<string, object> d, string k, int def) { object v; return d != null && d.TryGetValue(k, out v) && v is double ? (int)(double)v : def; }
        static float F(Dictionary<string, object> d, string k, float def) { object v; return d != null && d.TryGetValue(k, out v) && v is double ? (float)(double)v : def; }
        static string S(Dictionary<string, object> d, string k, string def) { object v; return d != null && d.TryGetValue(k, out v) && v is string ? (string)v : def; }
        static bool B(Dictionary<string, object> d, string k) { object v; return d != null && d.TryGetValue(k, out v) && v is bool && (bool)v; }
        static float[] Fs(Dictionary<string, object> d, string k, int n)
        {
            var l = L(d, k);
            if (l.Count == 0) return null;
            if (l.Count != n) throw new EomGlbFormatException("property '" + k + "' must hold " + n + " numbers");
            var f = new float[n];
            for (int j = 0; j < n; j++) f[j] = (float)(double)l[j];
            return f;
        }
        static EomGlbDocument.TextureRef Tex(Dictionary<string, object> d, string k)
        {
            var t = D(d, k);
            var r = new EomGlbDocument.TextureRef();
            if (t == null) return r;
            r.Index = I(t, "index", -1); r.TexCoord = I(t, "texCoord", 0);
            r.Scale = F(t, "scale", F(t, "strength", 1f));
            if (D(t, "extensions") != null && D(D(t, "extensions"), "KHR_texture_transform") != null) throw new EomGlbFormatException("KHR_texture_transform is not supported");
            return r;
        }

        /// <summary>Column-major glTF matrix to a Matrix4x4 (math container only, still glTF space).</summary>
        public static Matrix4x4 FromColumnMajor(float[] m)
        {
            var r = new Matrix4x4();
            for (int c = 0; c < 4; c++) for (int row = 0; row < 4; row++) r[row, c] = m[c * 4 + row];
            return r;
        }

        public static EomGlbDocument Parse(string json)
        {
            var root = ParseValue(json) as Dictionary<string, object>;
            if (root == null) throw new EomGlbFormatException("glTF JSON root is not an object");
            var doc = new EomGlbDocument();
            var asset = D(root, "asset");
            doc.Version = S(asset, "version", string.Empty);
            doc.Generator = S(asset, "generator", string.Empty);
            if (doc.Version != "2.0") throw new EomGlbFormatException("glTF asset version must be 2.0, found '" + doc.Version + "'");
            var extras = D(asset, "extras");
            doc.Title = S(extras, "title", string.Empty); doc.Author = S(extras, "author", string.Empty);
            doc.License = S(extras, "license", string.Empty); doc.Source = S(extras, "source", string.Empty);
            doc.DefaultScene = I(root, "scene", -1);

            foreach (var o in L(root, "extensionsUsed")) doc.ExtensionsUsed.Add((string)o);
            foreach (var o in L(root, "extensionsRequired"))
            {
                string e = (string)o;
                doc.ExtensionsRequired.Add(e);
                if (Array.IndexOf(SupportedExtensions, e) < 0) throw new EomGlbFormatException("required extension '" + e + "' is not supported");
            }

            foreach (var o in L(root, "scenes")) { var l = new List<int>(); foreach (var n in L(o as Dictionary<string, object>, "nodes")) l.Add((int)(double)n); doc.Scenes.Add(l); }

            foreach (var o in L(root, "nodes"))
            {
                var d = (Dictionary<string, object>)o;
                if (d.ContainsKey("skin") || d.ContainsKey("weights")) throw new EomGlbFormatException("skins and morph weights are not supported");
                var n = new EomGlbDocument.Node { Name = S(d, "name", string.Empty), Mesh = I(d, "mesh", -1) };
                foreach (var c in L(d, "children")) n.Children.Add((int)(double)c);
                var m = Fs(d, "matrix", 16);
                if (m != null) n.Local = FromColumnMajor(m);
                else
                {
                    var t = Fs(d, "translation", 3) ?? new[] { 0f, 0f, 0f };
                    var r = Fs(d, "rotation", 4) ?? new[] { 0f, 0f, 0f, 1f };
                    var s = Fs(d, "scale", 3) ?? new[] { 1f, 1f, 1f };
                    n.Local = Matrix4x4.TRS(new Vector3(t[0], t[1], t[2]), new Quaternion(r[0], r[1], r[2], r[3]), new Vector3(s[0], s[1], s[2]));
                }
                doc.Nodes.Add(n);
            }

            foreach (var o in L(root, "meshes"))
            {
                var d = (Dictionary<string, object>)o;
                var mesh = new EomGlbDocument.Mesh { Name = S(d, "name", string.Empty) };
                foreach (var po in L(d, "primitives"))
                {
                    var pd = (Dictionary<string, object>)po;
                    if (pd.ContainsKey("targets")) throw new EomGlbFormatException("morph targets are not supported");
                    var p = new EomGlbDocument.Primitive { Indices = I(pd, "indices", -1), Material = I(pd, "material", -1), Mode = I(pd, "mode", 4) };
                    var attrs = D(pd, "attributes");
                    if (attrs != null) foreach (var kv in attrs) p.Attributes[kv.Key] = (int)(double)kv.Value;
                    mesh.Primitives.Add(p);
                }
                doc.Meshes.Add(mesh);
            }

            foreach (var o in L(root, "accessors"))
            {
                var d = (Dictionary<string, object>)o;
                doc.Accessors.Add(new EomGlbDocument.Accessor
                {
                    BufferView = I(d, "bufferView", -1), ByteOffset = I(d, "byteOffset", 0), ComponentType = I(d, "componentType", 0),
                    Normalized = B(d, "normalized"), Count = I(d, "count", 0), Type = S(d, "type", string.Empty), Sparse = d.ContainsKey("sparse")
                });
            }
            foreach (var o in L(root, "bufferViews"))
            {
                var d = (Dictionary<string, object>)o;
                doc.BufferViews.Add(new EomGlbDocument.BufferView { Buffer = I(d, "buffer", 0), ByteOffset = I(d, "byteOffset", 0), ByteLength = I(d, "byteLength", 0), ByteStride = I(d, "byteStride", 0) });
            }
            foreach (var o in L(root, "materials"))
            {
                var d = (Dictionary<string, object>)o;
                var m = new EomGlbDocument.Material { Name = S(d, "name", string.Empty), AlphaMode = S(d, "alphaMode", "OPAQUE"), AlphaCutoff = F(d, "alphaCutoff", 0.5f), DoubleSided = B(d, "doubleSided") };
                var pbr = D(d, "pbrMetallicRoughness");
                if (pbr != null)
                {
                    var bc = Fs(pbr, "baseColorFactor", 4);
                    if (bc != null) m.BaseColor = new Color(bc[0], bc[1], bc[2], bc[3]);
                    m.Metallic = F(pbr, "metallicFactor", 1f); m.Roughness = F(pbr, "roughnessFactor", 1f);
                    m.BaseColorTexture = Tex(pbr, "baseColorTexture"); m.MetallicRoughnessTexture = Tex(pbr, "metallicRoughnessTexture");
                }
                m.NormalTexture = Tex(d, "normalTexture"); m.OcclusionTexture = Tex(d, "occlusionTexture"); m.EmissiveTexture = Tex(d, "emissiveTexture");
                var ef = Fs(d, "emissiveFactor", 3);
                if (ef != null) m.Emissive = new Color(ef[0], ef[1], ef[2], 1f);
                var ext = D(d, "extensions");
                var es = D(ext, "KHR_materials_emissive_strength");
                if (es != null) m.EmissiveStrength = F(es, "emissiveStrength", 1f);
                var sp = D(ext, "KHR_materials_specular");
                if (sp != null) { m.HasSpecularExtension = true; m.SpecularFactor = F(sp, "specularFactor", 1f); }
                doc.Materials.Add(m);
            }
            foreach (var o in L(root, "textures")) { var d = (Dictionary<string, object>)o; doc.Textures.Add(new EomGlbDocument.Texture { Sampler = I(d, "sampler", -1), Source = I(d, "source", -1) }); }
            foreach (var o in L(root, "images")) { var d = (Dictionary<string, object>)o; doc.Images.Add(new EomGlbDocument.Image { Name = S(d, "name", string.Empty), MimeType = S(d, "mimeType", string.Empty), BufferView = I(d, "bufferView", -1), Uri = S(d, "uri", null) }); }
            foreach (var o in L(root, "samplers")) { var d = (Dictionary<string, object>)o; doc.Samplers.Add(new EomGlbDocument.Sampler { MagFilter = I(d, "magFilter", 0), MinFilter = I(d, "minFilter", 0), WrapS = I(d, "wrapS", 10497), WrapT = I(d, "wrapT", 10497) }); }

            if (doc.Scenes.Count == 0) throw new EomGlbFormatException("glTF has no scenes");
            if (doc.SceneIndex >= doc.Scenes.Count) throw new EomGlbFormatException("scene index out of range");
            return doc;
        }
    }
}