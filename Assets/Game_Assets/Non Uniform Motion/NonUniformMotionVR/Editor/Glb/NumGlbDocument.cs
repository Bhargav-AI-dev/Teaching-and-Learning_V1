using System.Collections.Generic;

namespace TeachingAndLearning.NonUniformMotionVR.EditorTools
{
    /// <summary>A parsed GLB: the JSON chunk as generic objects plus the binary chunk.</summary>
    public sealed class NumGlbDocument
    {
        public string SourcePath;
        public uint Version;
        public uint DeclaredLength;
        public Dictionary<string, object> Json;
        public byte[] Bin;

        public List<object> Nodes => NumGlbJson.A(NumGlbJson.Get(Json, "nodes"));
        public List<object> Meshes => NumGlbJson.A(NumGlbJson.Get(Json, "meshes"));
        public List<object> Accessors => NumGlbJson.A(NumGlbJson.Get(Json, "accessors"));
        public List<object> BufferViews => NumGlbJson.A(NumGlbJson.Get(Json, "bufferViews"));
        public List<object> Materials => NumGlbJson.A(NumGlbJson.Get(Json, "materials"));
        public List<object> Textures => NumGlbJson.A(NumGlbJson.Get(Json, "textures"));
        public List<object> Images => NumGlbJson.A(NumGlbJson.Get(Json, "images"));
        public List<object> Samplers => NumGlbJson.A(NumGlbJson.Get(Json, "samplers"));

        public Dictionary<string, object> Node(int i) { return NumGlbJson.O(Nodes[i]); }

        public List<int> SceneRoots()
        {
            var scenes = NumGlbJson.A(NumGlbJson.Get(Json, "scenes"));
            int s = NumGlbJson.Int(Json, "scene", 0);
            var r = new List<int>();
            if (scenes.Count == 0) return r;
            foreach (var n in NumGlbJson.A(NumGlbJson.Get(NumGlbJson.O(scenes[s]), "nodes"))) r.Add((int)(double)n);
            return r;
        }

        /// <summary>Embedded attribution from asset.extras (Sketchfab exports: title, author, license, source).</summary>
        public Dictionary<string, string> Attribution()
        {
            var r = new Dictionary<string, string>();
            var asset = NumGlbJson.O(NumGlbJson.Get(Json, "asset"));
            var extras = NumGlbJson.O(NumGlbJson.Get(asset, "extras"));
            if (extras != null) foreach (var kv in extras) if (kv.Value is string s) r[kv.Key] = s;
            string gen = NumGlbJson.Str(asset, "generator");
            if (gen != null) r["generator"] = gen;
            return r;
        }
    }
}