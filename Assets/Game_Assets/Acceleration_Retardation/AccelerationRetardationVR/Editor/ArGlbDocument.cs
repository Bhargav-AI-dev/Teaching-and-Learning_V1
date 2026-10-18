using System.Collections.Generic;

namespace TeachingAndLearning.AccelerationRetardation.EditorTools
{
    /// <summary>The glTF 2.0 subset used by the source model: scenes, nodes, meshes, accessors, buffer views, materials.</summary>
    public sealed class ArGlbDocument
    {
        public sealed class Scene { public string Name; public List<int> Nodes = new List<int>(); }

        public sealed class Node
        {
            public string Name;
            public List<int> Children = new List<int>();
            public int Mesh = -1;
            public bool HasMatrix;
            public float[] Matrix;          // 16 floats, column-major as in glTF
            public float[] Translation;     // 3
            public float[] Rotation;        // 4 (x, y, z, w)
            public float[] Scale;           // 3
        }

        public sealed class Primitive
        {
            public int Position = -1;
            public int Normal = -1;
            public int Indices = -1;
            public int Material = -1;
            public int Mode = 4;
        }

        public sealed class Mesh { public string Name; public List<Primitive> Primitives = new List<Primitive>(); }

        public sealed class Accessor
        {
            public int BufferView = -1;
            public int ByteOffset;
            public int ComponentType;
            public bool Normalized;
            public int Count;
            public string Type;
            public bool Sparse;
        }

        public sealed class BufferView
        {
            public int Buffer;
            public int ByteOffset;
            public int ByteLength;
            public int ByteStride;
        }

        public sealed class Material
        {
            public string Name;
            public float[] BaseColor = { 1f, 1f, 1f, 1f };
            public float Metallic = 1f;
            public float Roughness = 1f;
            public string AlphaMode = "OPAQUE";
        }

        public string Generator;
        public string Version;
        /// <summary>The top-level default scene index, or -1 when the property is missing.</summary>
        public int DeclaredScene = -1;
        public List<Scene> Scenes = new List<Scene>();
        public List<Node> Nodes = new List<Node>();
        public List<Mesh> Meshes = new List<Mesh>();
        public List<Accessor> Accessors = new List<Accessor>();
        public List<BufferView> BufferViews = new List<BufferView>();
        public List<Material> Materials = new List<Material>();
        public List<string> ExtensionsUsed = new List<string>();
        public List<string> ExtensionsRequired = new List<string>();
        public int BufferCount;
        public byte[] Bin;

        /// <summary>Scene to convert: the declared one, otherwise scene index 0 (glTF default).</summary>
        public int EffectiveSceneIndex { get { return DeclaredScene >= 0 ? DeclaredScene : 0; } }
        public bool SceneIndexWasMissing { get { return DeclaredScene < 0; } }
    }
}
