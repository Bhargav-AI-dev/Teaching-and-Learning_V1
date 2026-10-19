using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion.EditorTools
{
    /// <summary>The glTF 2.0 subset the three permitted GLBs use. Values stay in glTF space; conversion happens in the mesh builder.</summary>
    public sealed class EomGlbDocument
    {
        public sealed class Node
        {
            public string Name = string.Empty;
            public List<int> Children = new List<int>();
            public int Mesh = -1;
            /// <summary>Local matrix in glTF space (built from "matrix" or from TRS).</summary>
            public Matrix4x4 Local = Matrix4x4.identity;
        }

        public sealed class Primitive
        {
            public Dictionary<string, int> Attributes = new Dictionary<string, int>();
            public int Indices = -1;
            public int Material = -1;
            public int Mode = 4;
            public int Attribute(string name) { int v; return Attributes.TryGetValue(name, out v) ? v : -1; }
        }

        public sealed class Mesh { public string Name = string.Empty; public List<Primitive> Primitives = new List<Primitive>(); }

        public sealed class Accessor
        {
            public int BufferView = -1;
            public int ByteOffset;
            public int ComponentType;
            public bool Normalized;
            public int Count;
            public string Type = string.Empty;
            public bool Sparse;
        }

        public sealed class BufferView { public int Buffer; public int ByteOffset; public int ByteLength; public int ByteStride; }

        public sealed class TextureRef { public int Index = -1; public int TexCoord; public float Scale = 1f; public bool Valid { get { return Index >= 0; } } }

        public sealed class Material
        {
            public string Name = string.Empty;
            public Color BaseColor = Color.white;          // linear factors as stored in glTF
            public float Metallic = 1f;
            public float Roughness = 1f;
            public TextureRef BaseColorTexture = new TextureRef();
            public TextureRef MetallicRoughnessTexture = new TextureRef();
            public TextureRef NormalTexture = new TextureRef();
            public TextureRef OcclusionTexture = new TextureRef();
            public TextureRef EmissiveTexture = new TextureRef();
            public Color Emissive = Color.black;
            public float EmissiveStrength = 1f;              // KHR_materials_emissive_strength
            public bool HasSpecularExtension;                // KHR_materials_specular (approximated)
            public float SpecularFactor = 1f;
            public string AlphaMode = "OPAQUE";
            public float AlphaCutoff = 0.5f;
            public bool DoubleSided;
        }

        public sealed class Texture { public int Sampler = -1; public int Source = -1; }
        public sealed class Image { public string Name = string.Empty; public string MimeType = string.Empty; public int BufferView = -1; public string Uri; }
        public sealed class Sampler { public int MagFilter; public int MinFilter; public int WrapS = 10497; public int WrapT = 10497; }

        public string Generator = string.Empty;
        public string Version = string.Empty;
        public string Title = string.Empty;
        public string Author = string.Empty;
        public string License = string.Empty;
        public string Source = string.Empty;
        public int DefaultScene = -1;
        public List<List<int>> Scenes = new List<List<int>>();
        public List<Node> Nodes = new List<Node>();
        public List<Mesh> Meshes = new List<Mesh>();
        public List<Accessor> Accessors = new List<Accessor>();
        public List<BufferView> BufferViews = new List<BufferView>();
        public List<Material> Materials = new List<Material>();
        public List<Texture> Textures = new List<Texture>();
        public List<Image> Images = new List<Image>();
        public List<Sampler> Samplers = new List<Sampler>();
        public List<string> ExtensionsUsed = new List<string>();
        public List<string> ExtensionsRequired = new List<string>();
        public byte[] Bin;

        public int SceneIndex { get { return DefaultScene >= 0 ? DefaultScene : 0; } }

        /// <summary>Raw bytes of an embedded image (bufferView based).</summary>
        public byte[] ImageBytes(int imageIndex)
        {
            if (imageIndex < 0 || imageIndex >= Images.Count) throw new EomGlbFormatException("image index " + imageIndex + " out of range");
            var im = Images[imageIndex];
            if (im.BufferView < 0) throw new EomGlbFormatException("image " + imageIndex + " is not embedded (external URIs are not read)");
            var bv = BufferViews[im.BufferView];
            if (Bin == null || bv.ByteOffset + bv.ByteLength > Bin.Length) throw new EomGlbFormatException("image buffer view runs past the BIN chunk");
            var bytes = new byte[bv.ByteLength];
            System.Buffer.BlockCopy(Bin, bv.ByteOffset, bytes, 0, bv.ByteLength);
            return bytes;
        }

        /// <summary>Image index behind a texture reference, or -1.</summary>
        public int ImageOf(TextureRef r)
        {
            if (r == null || !r.Valid || r.Index >= Textures.Count) return -1;
            return Textures[r.Index].Source;
        }
    }
}