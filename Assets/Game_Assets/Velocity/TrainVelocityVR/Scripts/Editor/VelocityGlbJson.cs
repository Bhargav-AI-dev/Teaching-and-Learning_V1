using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace TeachingAndLearning.VelocityVR.EditorTools
{
    /// <summary>Minimal JSON reader for the glTF chunk: objects become Dictionary, arrays List, numbers double.</summary>
    public static class VelocityGlbJson
    {
        public static object Parse(string json)
        {
            int i = 0;
            var value = ReadValue(json, ref i);
            return value;
        }

        static void SkipWhite(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }

        static object ReadValue(string s, ref int i)
        {
            SkipWhite(s, ref i);
            if (i >= s.Length) throw new FormatException("Unexpected end of JSON");
            char c = s[i];
            if (c == '{') return ReadObject(s, ref i);
            if (c == '[') return ReadArray(s, ref i);
            if (c == '"') return ReadString(s, ref i);
            if (c == 't') { i += 4; return true; }
            if (c == 'f') { i += 5; return false; }
            if (c == 'n') { i += 4; return null; }
            return ReadNumber(s, ref i);
        }

        static Dictionary<string, object> ReadObject(string s, ref int i)
        {
            var d = new Dictionary<string, object>();
            i++;
            SkipWhite(s, ref i);
            if (s[i] == '}') { i++; return d; }
            while (true)
            {
                SkipWhite(s, ref i);
                string key = ReadString(s, ref i);
                SkipWhite(s, ref i);
                i++; // ':'
                d[key] = ReadValue(s, ref i);
                SkipWhite(s, ref i);
                if (s[i] == ',') { i++; continue; }
                i++; // '}'
                return d;
            }
        }

        static List<object> ReadArray(string s, ref int i)
        {
            var list = new List<object>();
            i++;
            SkipWhite(s, ref i);
            if (s[i] == ']') { i++; return list; }
            while (true)
            {
                list.Add(ReadValue(s, ref i));
                SkipWhite(s, ref i);
                if (s[i] == ',') { i++; continue; }
                i++; // ']'
                return list;
            }
        }

        static string ReadString(string s, ref int i)
        {
            var sb = new StringBuilder();
            i++;
            while (i < s.Length)
            {
                char c = s[i++];
                if (c == '"') break;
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
            return sb.ToString();
        }

        static double ReadNumber(string s, ref int i)
        {
            int start = i;
            while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
            return double.Parse(s.Substring(start, i - start), NumberStyles.Float, CultureInfo.InvariantCulture);
        }

        // ---- typed helpers
        public static Dictionary<string, object> Obj(object o, string key)
        {
            return o is Dictionary<string, object> d && d.TryGetValue(key, out var v) ? v as Dictionary<string, object> : null;
        }

        public static List<object> Arr(object o, string key)
        {
            return o is Dictionary<string, object> d && d.TryGetValue(key, out var v) ? v as List<object> : null;
        }

        public static int Int(object o, string key, int fallback = -1)
        {
            return o is Dictionary<string, object> d && d.TryGetValue(key, out var v) && v is double n ? (int)n : fallback;
        }

        public static float Float(object o, string key, float fallback)
        {
            return o is Dictionary<string, object> d && d.TryGetValue(key, out var v) && v is double n ? (float)n : fallback;
        }

        public static string Str(object o, string key, string fallback = null)
        {
            return o is Dictionary<string, object> d && d.TryGetValue(key, out var v) && v is string str ? str : fallback;
        }

        public static bool Has(object o, string key) { return o is Dictionary<string, object> d && d.ContainsKey(key); }

        public static float[] Floats(object o, string key)
        {
            var a = Arr(o, key);
            if (a == null) return null;
            var r = new float[a.Count];
            for (int i = 0; i < a.Count; i++) r[i] = a[i] is double n ? (float)n : 0f;
            return r;
        }
    }
}