using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace TeachingAndLearning.AccelerationRetardation.EditorTools
{
    /// <summary>Parses the glTF JSON chunk into an <see cref="ArGlbDocument"/> (no external JSON package is used).</summary>
    public static class ArGlbJsonParser
    {
        sealed class Reader
        {
            readonly string s;
            int i;
            public Reader(string text) { s = text; }

            void Ws() { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }

            public object ParseTop()
            {
                var v = Value();
                Ws();
                if (i != s.Length) throw new ArGlbException("unexpected trailing JSON text at " + i);
                return v;
            }

            object Value()
            {
                Ws();
                if (i >= s.Length) throw new ArGlbException("unexpected end of JSON");
                char c = s[i];
                if (c == '{') return Obj();
                if (c == '[') return Arr();
                if (c == '"') return Str();
                if (c == 't') { Expect("true"); return true; }
                if (c == 'f') { Expect("false"); return false; }
                if (c == 'n') { Expect("null"); return null; }
                return Num();
            }

            void Expect(string w)
            {
                if (string.CompareOrdinal(s, i, w, 0, w.Length) != 0) throw new ArGlbException("bad JSON literal at " + i);
                i += w.Length;
            }

            Dictionary<string, object> Obj()
            {
                var d = new Dictionary<string, object>();
                i++;
                Ws();
                if (s[i] == '}') { i++; return d; }
                while (true)
                {
                    Ws();
                    string k = Str();
                    Ws();
                    if (s[i] != ':') throw new ArGlbException("expected ':' at " + i);
                    i++;
                    d[k] = Value();
                    Ws();
                    if (s[i] == ',') { i++; continue; }
                    if (s[i] == '}') { i++; return d; }
                    throw new ArGlbException("expected ',' or '}' at " + i);
                }
            }

            List<object> Arr()
            {
                var l = new List<object>();
                i++;
                Ws();
                if (s[i] == ']') { i++; return l; }
                while (true)
                {
                    l.Add(Value());
                    Ws();
                    if (s[i] == ',') { i++; continue; }
                    if (s[i] == ']') { i++; return l; }
                    throw new ArGlbException("expected ',' or ']' at " + i);
                }
            }

            string Str()
            {
                if (s[i] != '"') throw new ArGlbException("expected string at " + i);
                i++;
                var sb = new StringBuilder();
                while (i < s.Length && s[i] != '"')
                {
                    char c = s[i++];
                    if (c == '\\')
                    {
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
                    else sb.Append(c);
                }
                if (i >= s.Length) throw new ArGlbException("unterminated string");
                i++;
                return sb.ToString();
            }

            double Num()
            {
                int st = i;
                while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
                double v;
                if (!double.TryParse(s.Substring(st, i - st), NumberStyles.Float, CultureInfo.InvariantCulture, out v))
                    throw new ArGlbException("bad number at " + st);
                return v;
            }
        }

        static Dictionary<string, object> D(object o) { return o as Dictionary<string, object>; }
        static List<object> L(object o) { return o as List<object>; }

        static int Int(Dictionary<string, object> d, string key, int def)
        {
            object v;
            return d != null && d.TryGetValue(key, out v) && v is double ? (int)(double)v : def;
        }

        static string Str(Dictionary<string, object> d, string key, string def)
        {
            object v;
            return d != null && d.TryGetValue(key, out v) && v is string ? (string)v : def;
        }

        static float[] Floats(Dictionary<string, object> d, string key, int expected)
        {
            object v;
            if (d == null || !d.TryGetValue(key, out v)) return null;
            var l = L(v);
            if (l == null || l.Count != expected) throw new ArGlbException("property '" + key + "' must hold " + expected + " numbers");
            var f = new float[expected];
            for (int i = 0; i < expected; i++) f[i] = (float)(double)l[i];
            return f;
        }

        static List<object> Items(Dictionary<string, object> d, string key)
        {
            object v;
            if (d != null && d.TryGetValue(key, out v) && v is List<object>) return (List<object>)v;
            return new List<object>();
        }

        /// <summary>Parses the JSON text. The BIN chunk is attached by <see cref="Parse(ArGlbBinaryReader.Container)"/>.</summary>
        public static ArGlbDocument ParseJson(string json)
        {
            var root = D(new Reader(json).ParseTop());
            if (root == null) throw new ArGlbException("glTF JSON root is not an object");
            var doc = new ArGlbDocument();

            var asset = D(root.ContainsKey("asset") ? root["asset"] : null);
            doc.Generator = Str(asset, "generator", string.Empty);
            doc.Version = Str(asset, "version", string.Empty);
            if (doc.Version != "2.0") throw new ArGlbException("glTF asset version must be 2.0, found '" + doc.Version + "'");

            doc.DeclaredScene = Int(root, "scene", -1);

            foreach (var o in Items(root, "extensionsUsed")) doc.ExtensionsUsed.Add((string)o);
            foreach (var o in Items(root, "extensionsRequired")) doc.ExtensionsRequired.Add((string)o);
            foreach (var r in doc.ExtensionsRequired)
                if (r != "KHR_mesh_quantization") throw new ArGlbException("required extension '" + r + "' is not supported");

            foreach (var o in Items(root, "scenes"))
            {
                var d = D(o);
                var sc = new ArGlbDocument.Scene { Name = Str(d, "name", string.Empty) };
                foreach (var n in Items(d, "nodes")) sc.Nodes.Add((int)(double)n);
                doc.Scenes.Add(sc);
            }

            foreach (var o in Items(root, "nodes"))
            {
                var d = D(o);
                var n = new ArGlbDocument.Node { Name = Str(d, "name", string.Empty), Mesh = Int(d, "mesh", -1) };
                foreach (var c in Items(d, "children")) n.Children.Add((int)(double)c);
                n.Matrix = Floats(d, "matrix", 16);
                n.HasMatrix = n.Matrix != null;
                n.Translation = Floats(d, "translation", 3);
                n.Rotation = Floats(d, "rotation", 4);
                n.Scale = Floats(d, "scale", 3);
                if (d.ContainsKey("skin") || d.ContainsKey("weights")) throw new ArGlbException("skins and morph weights are not supported");
                doc.Nodes.Add(n);
            }

            foreach (var o in Items(root, "meshes"))
            {
                var d = D(o);
                var m = new ArGlbDocument.Mesh { Name = Str(d, "name", string.Empty) };
                foreach (var po in Items(d, "primitives"))
                {
                    var pd = D(po);
                    var p = new ArGlbDocument.Primitive { Indices = Int(pd, "indices", -1), Material = Int(pd, "material", -1), Mode = Int(pd, "mode", 4) };
                    var attrs = D(pd.ContainsKey("attributes") ? pd["attributes"] : null);
                    p.Position = Int(attrs, "POSITION", -1);
                    p.Normal = Int(attrs, "NORMAL", -1);
                    if (pd.ContainsKey("targets")) throw new ArGlbException("morph targets are not supported");
                    m.Primitives.Add(p);
                }
                doc.Meshes.Add(m);
            }

            foreach (var o in Items(root, "accessors"))
            {
                var d = D(o);
                var a = new ArGlbDocument.Accessor
                {
                    BufferView = Int(d, "bufferView", -1),
                    ByteOffset = Int(d, "byteOffset", 0),
                    ComponentType = Int(d, "componentType", 0),
                    Count = Int(d, "count", 0),
                    Type = Str(d, "type", string.Empty),
                    Sparse = d.ContainsKey("sparse")
                };
                object nv;
                a.Normalized = d.TryGetValue("normalized", out nv) && nv is bool && (bool)nv;
                doc.Accessors.Add(a);
            }

            foreach (var o in Items(root, "bufferViews"))
            {
                var d = D(o);
                doc.BufferViews.Add(new ArGlbDocument.BufferView
                {
                    Buffer = Int(d, "buffer", 0),
                    ByteOffset = Int(d, "byteOffset", 0),
                    ByteLength = Int(d, "byteLength", 0),
                    ByteStride = Int(d, "byteStride", 0)
                });
            }
            doc.BufferCount = Items(root, "buffers").Count;

            foreach (var o in Items(root, "materials"))
            {
                var d = D(o);
                var m = new ArGlbDocument.Material { Name = Str(d, "name", string.Empty), AlphaMode = Str(d, "alphaMode", "OPAQUE") };
                var pbr = D(d.ContainsKey("pbrMetallicRoughness") ? d["pbrMetallicRoughness"] : null);
                if (pbr != null)
                {
                    var bc = Floats(pbr, "baseColorFactor", 4);
                    if (bc != null) m.BaseColor = bc;
                    object v;
                    if (pbr.TryGetValue("metallicFactor", out v) && v is double) m.Metallic = (float)(double)v;
                    if (pbr.TryGetValue("roughnessFactor", out v) && v is double) m.Roughness = (float)(double)v;
                    if (pbr.ContainsKey("baseColorTexture") || pbr.ContainsKey("metallicRoughnessTexture")) throw new ArGlbException("textures are not supported");
                }
                doc.Materials.Add(m);
            }
            return doc;
        }

        /// <summary>Parses a validated GLB container (JSON plus BIN) into a document.</summary>
        public static ArGlbDocument Parse(ArGlbBinaryReader.Container container)
        {
            var doc = ParseJson(container.Json);
            doc.Bin = container.Bin;
            if (doc.Scenes.Count == 0) throw new ArGlbException("glTF has no scenes");
            int idx = doc.EffectiveSceneIndex;
            if (idx >= doc.Scenes.Count) throw new ArGlbException("scene index " + idx + " is out of range");
            return doc;
        }
    }
}
