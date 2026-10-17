using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TeachingAndLearning.VelocityVR.EditorTools
{
    /// <summary>
    /// Low-poly scenery, signs, hands/controllers, arrows and helper meshes built only from Unity primitives,
    /// procedural meshes and new solid-colour URP materials (no external art).
    /// </summary>
    public static class VelocityProceduralEnvironmentBuilder
    {
        public sealed class Palette
        {
            public Material grass, grassDark, dirt, ballast, stone, stoneDark, rock, mountain, snow, foliage, foliageDark, foliageLight, trunk;
            public Material water, riverBed, cloud, wood, woodDark, metal, charcoal, white, black, blue, red, orange, green, cyan, yellow;
            public Material warningRed, lampGlow, glove, controller, controllerAccent, platform, roofRed, roofBlue, brick, zoneCyan, zoneRed, zoneAmber;
            public Material ghostBlue, ghostRed, halo, motionLine, rayLine, brakingStrip, signalLamp;
        }

        static Palette palette;
        static readonly Dictionary<string, Mesh> meshCache = new Dictionary<string, Mesh>();
        static Mesh cubeMesh, sphereMesh, cylinderMesh, capsuleMesh, quadMesh, planeMesh;

        public static void ResetCaches() { palette = null; meshCache.Clear(); cubeMesh = sphereMesh = cylinderMesh = capsuleMesh = quadMesh = planeMesh = null; }

        public static Palette Materials()
        {
            if (palette != null) return palette;
            var H = (System.Func<int, Color>)VelocityAssetFactory.Hex;
            palette = new Palette
            {
                grass = VelocityAssetFactory.Lit("Velocity_Grass", H(0x7DBA4F), 0.05f),
                grassDark = VelocityAssetFactory.Lit("Velocity_GrassDark", H(0x5E9A3E), 0.05f),
                dirt = VelocityAssetFactory.Lit("Velocity_Dirt", H(0xB79466), 0.05f),
                ballast = VelocityAssetFactory.Lit("Velocity_Ballast", H(0x8C8378), 0.05f),
                stone = VelocityAssetFactory.Lit("Velocity_Stone", H(0xA8A39A), 0.08f),
                stoneDark = VelocityAssetFactory.Lit("Velocity_StoneDark", H(0x7E7A73), 0.08f),
                rock = VelocityAssetFactory.Lit("Velocity_Rock", H(0x8E8A84), 0.05f),
                mountain = VelocityAssetFactory.Lit("Velocity_Mountain", H(0x8796AE), 0.03f),
                snow = VelocityAssetFactory.Lit("Velocity_Snow", H(0xF2F5FA), 0.2f),
                foliage = VelocityAssetFactory.Lit("Velocity_Foliage", H(0x3F8F3A), 0.05f),
                foliageDark = VelocityAssetFactory.Lit("Velocity_FoliageDark", H(0x2E6E34), 0.05f),
                foliageLight = VelocityAssetFactory.Lit("Velocity_FoliageLight", H(0x77B347), 0.05f),
                trunk = VelocityAssetFactory.Lit("Velocity_Trunk", H(0x7A5233), 0.05f),
                water = VelocityAssetFactory.TransparentLit("Velocity_Water", new Color(0.25f, 0.62f, 0.86f, 0.86f), 0.85f),
                riverBed = VelocityAssetFactory.Lit("Velocity_RiverBed", H(0x5D7F8F), 0.1f),
                cloud = VelocityAssetFactory.Lit("Velocity_Cloud", H(0xFFFFFF), 0.0f, 0f, true, new Color(0.35f, 0.35f, 0.38f)),
                wood = VelocityAssetFactory.Lit("Velocity_Wood", H(0x8A5A32), 0.1f),
                woodDark = VelocityAssetFactory.Lit("Velocity_WoodDark", H(0x5A3A22), 0.1f),
                metal = VelocityAssetFactory.Lit("Velocity_Metal", H(0x6E7680), 0.45f, 0.4f),
                charcoal = VelocityAssetFactory.Lit("Velocity_Charcoal", H(0x2A2E35), 0.2f),
                white = VelocityAssetFactory.Lit("Velocity_White", H(0xF4F4F0), 0.2f),
                black = VelocityAssetFactory.Unlit("Velocity_TunnelDark", H(0x0D0F12)),
                blue = VelocityAssetFactory.Lit("Velocity_Blue", H(0x2E7DF0), 0.35f, 0f, true, Color.black),
                red = VelocityAssetFactory.Lit("Velocity_RedOrange", H(0xE8502E), 0.35f, 0f, true, Color.black),
                orange = VelocityAssetFactory.Lit("Velocity_Orange", H(0xF08A1C), 0.3f),
                green = VelocityAssetFactory.Lit("Velocity_Green", H(0x37B34A), 0.3f),
                cyan = VelocityAssetFactory.Lit("Velocity_Cyan", H(0x2CCBEA), 0.3f, 0f, true, H(0x0E5A6A)),
                yellow = VelocityAssetFactory.Lit("Velocity_Yellow", H(0xFFC81E), 0.3f, 0f, true, H(0x3A2C00)),
                warningRed = VelocityAssetFactory.Lit("Velocity_WarningRed", H(0xE0261B), 0.3f, 0f, true, H(0x300000)),
                lampGlow = VelocityAssetFactory.Lit("Velocity_LampGlow", H(0xFFE7A0), 0.3f, 0f, true, H(0xFFD060) * 1.4f),
                glove = VelocityAssetFactory.Lit("Velocity_Glove", H(0xF2F2EE), 0.25f),
                controller = VelocityAssetFactory.Lit("Velocity_ControllerDark", H(0x24262B), 0.45f),
                controllerAccent = VelocityAssetFactory.Lit("Velocity_ControllerAccent", H(0x4A4E57), 0.5f),
                platform = VelocityAssetFactory.Lit("Velocity_Platform", H(0xC9C1B2), 0.1f),
                roofRed = VelocityAssetFactory.Lit("Velocity_RoofRed", H(0xB8432F), 0.1f),
                roofBlue = VelocityAssetFactory.Lit("Velocity_RoofBlue", H(0x3D5F9E), 0.1f),
                brick = VelocityAssetFactory.Lit("Velocity_Brick", H(0xC78D5F), 0.05f),
                zoneCyan = VelocityAssetFactory.Unlit("Velocity_ZoneCyan", new Color(0.15f, 0.8f, 1f, 0.35f), true),
                zoneRed = VelocityAssetFactory.Unlit("Velocity_ZoneRed", new Color(1f, 0.12f, 0.08f, 0.45f), true),
                zoneAmber = VelocityAssetFactory.Unlit("Velocity_ZoneAmber", new Color(1f, 0.8f, 0.2f, 0.4f), true),
                ghostBlue = VelocityAssetFactory.Unlit("Velocity_GhostBlue", new Color(0.35f, 0.65f, 1f, 0.45f), true),
                ghostRed = VelocityAssetFactory.Unlit("Velocity_GhostRed", new Color(1f, 0.45f, 0.3f, 0.45f), true),
                halo = VelocityAssetFactory.Unlit("Velocity_Halo", new Color(0.3f, 0.8f, 1f, 0.25f), true),
                motionLine = VelocityAssetFactory.Unlit("Velocity_MotionLine", new Color(0.6f, 0.9f, 1f, 0.6f), true),
                rayLine = VelocityAssetFactory.Unlit("Velocity_RayLine", new Color(1f, 1f, 1f, 0.6f), true),
                brakingStrip = VelocityAssetFactory.Unlit("Velocity_BrakingStrip", new Color(0.3f, 0.9f, 0.35f, 0.75f), true),
                signalLamp = VelocityAssetFactory.Lit("Velocity_SignalLamp", H(0xFF2010), 0.6f, 0f, true, H(0xFF2010)),
            };
            return palette;
        }

        static Mesh Builtin(PrimitiveType type, ref Mesh cache)
        {
            if (cache != null) return cache;
            var go = GameObject.CreatePrimitive(type);
            cache = go.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(go);
            return cache;
        }

        public static Mesh Cube => Builtin(PrimitiveType.Cube, ref cubeMesh);
        public static Mesh Sphere => Builtin(PrimitiveType.Sphere, ref sphereMesh);
        public static Mesh Cylinder => Builtin(PrimitiveType.Cylinder, ref cylinderMesh);
        public static Mesh Capsule => Builtin(PrimitiveType.Capsule, ref capsuleMesh);
        public static Mesh QuadMesh => Builtin(PrimitiveType.Quad, ref quadMesh);
        public static Mesh PlaneMesh => Builtin(PrimitiveType.Plane, ref planeMesh);

        public static GameObject Node(string name, Transform parent, Vector3 localPosition, Quaternion? localRotation = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = localRotation ?? Quaternion.identity;
            return go;
        }

        public static MeshRenderer Place(string name, Transform parent, Mesh mesh, Material material, Vector3 localPosition, Quaternion localRotation, Vector3 localScale, bool isStatic = true, bool castShadows = true)
        {
            return Place(name, parent, mesh, new[] { material }, localPosition, localRotation, localScale, isStatic, castShadows);
        }

        public static MeshRenderer Place(string name, Transform parent, Mesh mesh, Material[] materials, Vector3 localPosition, Quaternion localRotation, Vector3 localScale, bool isStatic = true, bool castShadows = true)
        {
            var go = Node(name, parent, localPosition, localRotation);
            go.transform.localScale = localScale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = materials;
            mr.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.receiveShadows = true;
            if (isStatic) GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
            return mr;
        }

        public static MeshRenderer Box(string name, Transform parent, Material m, Vector3 pos, Vector3 size, Quaternion? rot = null, bool isStatic = true)
        {
            return Place(name, parent, Cube, m, pos, rot ?? Quaternion.identity, size, isStatic);
        }

        // ------------------------------------------------------------------ meshes

        static Mesh Cached(string name, System.Func<Mesh> build)
        {
            if (meshCache.TryGetValue(name, out var m) && m != null) return m;
            m = VelocityAssetFactory.SaveMesh(build(), name);
            meshCache[name] = m;
            return m;
        }

        static readonly Vector3[] IcoVerts =
        {
            new Vector3(-1, 1.618f, 0), new Vector3(1, 1.618f, 0), new Vector3(-1, -1.618f, 0), new Vector3(1, -1.618f, 0),
            new Vector3(0, -1, 1.618f), new Vector3(0, 1, 1.618f), new Vector3(0, -1, -1.618f), new Vector3(0, 1, -1.618f),
            new Vector3(1.618f, 0, -1), new Vector3(1.618f, 0, 1), new Vector3(-1.618f, 0, -1), new Vector3(-1.618f, 0, 1)
        };
        static readonly int[] IcoTris =
        {
            0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
            3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1
        };

        static void Ico(VelocityMeshBuilder b, Vector3 centre, Vector3 radius, System.Random rng, float jitter, int sub)
        {
            var v = new Vector3[12];
            for (int i = 0; i < 12; i++)
            {
                var n = IcoVerts[i].normalized;
                float j = 1f + (float)(rng.NextDouble() * 2 - 1) * jitter;
                v[i] = centre + Vector3.Scale(n * j, radius);
            }
            for (int i = 0; i < IcoTris.Length; i += 3) b.Triangle(v[IcoTris[i]], v[IcoTris[i + 1]], v[IcoTris[i + 2]], sub);
        }

        public static Mesh MountainMesh(int seed)
        {
            return Cached("Velocity_Mountain_" + seed, () =>
            {
                var rng = new System.Random(seed);
                var b = new VelocityMeshBuilder();
                int n = 8;
                var ring0 = new Vector3[n]; var ring1 = new Vector3[n]; var ring2 = new Vector3[n];
                float twist = (float)rng.NextDouble();
                for (int i = 0; i < n; i++)
                {
                    float a = twist + i * Mathf.PI * 2f / n;
                    float r0 = 1f + (float)(rng.NextDouble() * 0.3 - 0.15);
                    float r1 = 0.55f + (float)(rng.NextDouble() * 0.16 - 0.08);
                    float r2 = 0.24f + (float)(rng.NextDouble() * 0.08 - 0.04);
                    ring0[i] = new Vector3(Mathf.Cos(a) * r0, 0f, Mathf.Sin(a) * r0);
                    ring1[i] = new Vector3(Mathf.Cos(a + 0.2f) * r1, 0.48f + (float)(rng.NextDouble() * 0.12), Mathf.Sin(a + 0.2f) * r1);
                    ring2[i] = new Vector3(Mathf.Cos(a - 0.15f) * r2, 0.78f + (float)(rng.NextDouble() * 0.06), Mathf.Sin(a - 0.15f) * r2);
                }
                var apex = new Vector3((float)(rng.NextDouble() * 0.1 - 0.05), 1f, (float)(rng.NextDouble() * 0.1 - 0.05));
                for (int i = 0; i < n; i++)
                {
                    int j = (i + 1) % n;
                    b.Quad(ring0[i], ring1[i], ring1[j], ring0[j], 0);
                    b.Quad(ring1[i], ring2[i], ring2[j], ring1[j], 0);
                    b.Triangle(ring2[i], apex, ring2[j], 1);
                }
                return b.ToMesh("Velocity_Mountain_" + seed);
            });
        }

        public static Mesh PineMesh()
        {
            return Cached("Velocity_Pine", () =>
            {
                var b = new VelocityMeshBuilder();
                b.Frustum(Vector3.zero, 0.07f, 0.06f, 0f, 0.3f, 6, 0f, 1);
                b.Frustum(Vector3.zero, 0.46f, 0f, 0.22f, 0.75f, 7, 0.2f, 0, true);
                b.Frustum(Vector3.zero, 0.37f, 0f, 0.5f, 0.98f, 7, 0.6f, 0, true);
                b.Frustum(Vector3.zero, 0.27f, 0f, 0.76f, 1.18f, 7, 1.0f, 0, true);
                return b.ToMesh("Velocity_Pine");
            });
        }

        public static Mesh RoundTreeMesh()
        {
            return Cached("Velocity_RoundTree", () =>
            {
                var b = new VelocityMeshBuilder();
                var rng = new System.Random(7);
                b.Frustum(Vector3.zero, 0.07f, 0.05f, 0f, 0.45f, 6, 0f, 1);
                Ico(b, new Vector3(0f, 0.72f, 0f), new Vector3(0.42f, 0.38f, 0.42f), rng, 0.12f, 0);
                Ico(b, new Vector3(0.18f, 0.92f, 0.05f), new Vector3(0.24f, 0.22f, 0.24f), rng, 0.1f, 0);
                return b.ToMesh("Velocity_RoundTree");
            });
        }

        public static Mesh RockMesh(int seed)
        {
            return Cached("Velocity_Rock_" + seed, () =>
            {
                var b = new VelocityMeshBuilder();
                Ico(b, new Vector3(0f, 0.25f, 0f), new Vector3(0.5f, 0.35f, 0.45f), new System.Random(seed), 0.25f, 0);
                return b.ToMesh("Velocity_Rock_" + seed);
            });
        }

        public static Mesh CloudMesh(int seed)
        {
            return Cached("Velocity_Cloud_" + seed, () =>
            {
                var b = new VelocityMeshBuilder();
                var rng = new System.Random(seed);
                int puffs = 4 + seed % 2;
                for (int i = 0; i < puffs; i++)
                {
                    float x = (i - (puffs - 1) * 0.5f) * 0.55f;
                    float rad = 0.45f + (float)rng.NextDouble() * 0.35f;
                    Ico(b, new Vector3(x, rad * 0.35f, (float)(rng.NextDouble() * 0.3 - 0.15)), new Vector3(rad, rad * 0.62f, rad * 0.8f), rng, 0.08f, 0);
                }
                return b.ToMesh("Velocity_Cloud_" + seed);
            });
        }

        /// <summary>Velocity arrow along +Z from 0 to 1 with a vertical and a horizontal fin, readable from any side.</summary>
        public static Mesh ArrowMesh()
        {
            return Cached("Velocity_Arrow", () =>
            {
                var b = new VelocityMeshBuilder();
                b.Box(new Vector3(0f, 0f, 0.36f), new Vector3(0.14f, 0.14f, 0.72f), Quaternion.identity);
                float t = 0.05f;
                Vector3 tip = new Vector3(0f, 0f, 1f);
                Vector3 hl = new Vector3(-0.32f, 0f, 0.68f), hr = new Vector3(0.32f, 0f, 0.68f);
                Vector3 up = Vector3.up * t;
                b.Triangle(hl + up, tip + up, hr + up);
                b.Triangle(hl - up, hr - up, tip - up);
                b.Quad(hl - up, hl + up, hr + up, hr - up);
                b.Quad(hl - up, tip - up, tip + up, hl + up);
                b.Quad(hr - up, hr + up, tip + up, tip - up);
                Vector3 vu = new Vector3(0f, 0.32f, 0.68f), vd = new Vector3(0f, -0.32f, 0.68f);
                Vector3 side = Vector3.right * t;
                b.Triangle(vu + side, tip + side, vd + side);
                b.Triangle(vu - side, vd - side, tip - side);
                b.Quad(vu - side, vu + side, vd + side, vd - side);
                b.Quad(vu - side, tip - side, tip + side, vu + side);
                b.Quad(vd - side, vd + side, tip + side, tip - side);
                return b.ToMesh("Velocity_Arrow");
            });
        }

        /// <summary>Half ring (arch) in the XY plane, inner radius 1, outer 1.22, depth 1 along Z.</summary>
        public static Mesh ArchMesh()
        {
            return Cached("Velocity_Arch", () =>
            {
                var b = new VelocityMeshBuilder();
                int seg = 12;
                float rIn = 1f, rOut = 1.22f;
                for (int i = 0; i < seg; i++)
                {
                    float a0 = Mathf.PI * i / seg, a1 = Mathf.PI * (i + 1) / seg;
                    Vector3 i0 = new Vector3(Mathf.Cos(a0) * rIn, Mathf.Sin(a0) * rIn, 0f), i1 = new Vector3(Mathf.Cos(a1) * rIn, Mathf.Sin(a1) * rIn, 0f);
                    Vector3 o0 = new Vector3(Mathf.Cos(a0) * rOut, Mathf.Sin(a0) * rOut, 0f), o1 = new Vector3(Mathf.Cos(a1) * rOut, Mathf.Sin(a1) * rOut, 0f);
                    Vector3 front = new Vector3(0, 0, -0.5f), back = new Vector3(0, 0, 0.5f);
                    b.Quad(i0 + front, i1 + front, o1 + front, o0 + front);
                    b.Quad(i0 + back, o0 + back, o1 + back, i1 + back);
                    b.Quad(o0 + front, o1 + front, o1 + back, o0 + back);
                    b.Quad(i0 + front, i0 + back, i1 + back, i1 + front);
                }
                return b.ToMesh("Velocity_Arch");
            });
        }

        /// <summary>Rounded-rectangle slab in the XY plane (thickness along Z), for softly rounded panel frames.</summary>
        public static Mesh RoundedPanelMesh(float w, float h, float d, float radius)
        {
            string name = "Velocity_Panel_" + Mathf.RoundToInt(w * 1000) + "x" + Mathf.RoundToInt(h * 1000) + "x" + Mathf.RoundToInt(d * 1000) + "r" + Mathf.RoundToInt(radius * 1000);
            return Cached(name, () =>
            {
                var b = new VelocityMeshBuilder();
                float rad = Mathf.Min(radius, Mathf.Min(w, h) * 0.5f - 1e-4f);
                var outline = new List<Vector2>();
                int seg = 5;
                Vector2[] centres = { new Vector2(w / 2 - rad, h / 2 - rad), new Vector2(-w / 2 + rad, h / 2 - rad), new Vector2(-w / 2 + rad, -h / 2 + rad), new Vector2(w / 2 - rad, -h / 2 + rad) };
                for (int c = 0; c < 4; c++)
                    for (int i = 0; i <= seg; i++)
                    {
                        float a = (c * 90f + i * 90f / seg) * Mathf.Deg2Rad;
                        outline.Add(centres[c] + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rad);
                    }
                float z0 = -d / 2, z1 = d / 2;
                for (int i = 0; i < outline.Count; i++)
                {
                    var p0 = outline[i]; var p1 = outline[(i + 1) % outline.Count];
                    b.Triangle(new Vector3(0, 0, z0), new Vector3(p1.x, p1.y, z0), new Vector3(p0.x, p0.y, z0));
                    b.Triangle(new Vector3(0, 0, z1), new Vector3(p0.x, p0.y, z1), new Vector3(p1.x, p1.y, z1));
                    b.Quad(new Vector3(p0.x, p0.y, z0), new Vector3(p1.x, p1.y, z0), new Vector3(p1.x, p1.y, z1), new Vector3(p0.x, p0.y, z1));
                }
                return b.ToMesh(name);
            });
        }

        // ------------------------------------------------------------------ scenery

        public static void Ground(Transform parent, Palette p)
        {
            var g = Place("Ground", parent, PlaneMesh, p.grass, new Vector3(0f, 0f, 30f), Quaternion.identity, new Vector3(70f, 1f, 70f), true, false);
            g.receiveShadows = true;
        }

        public static void Mountains(Transform parent, Palette p)
        {
            var rng = new System.Random(11);
            var mats = new[] { p.mountain, p.snow };
            int seed = 0;
            for (int i = 0; i < 16; i++)
            {
                float x = -190f + i * 25f + (float)(rng.NextDouble() * 10 - 5);
                float z = 150f + (float)(rng.NextDouble() * 30);
                float h = 45f + (float)rng.NextDouble() * 35f, w = 45f + (float)rng.NextDouble() * 25f;
                Place("Mountain_Back_" + i, parent, MountainMesh(seed++ % 6), mats, new Vector3(x, -1f, z), Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f), new Vector3(w, h, w), true, false);
            }
            for (int i = 0; i < 12; i++)
            {
                float x = -150f + i * 27f + (float)(rng.NextDouble() * 12 - 6);
                if (Mathf.Abs(x) < 25f) x += x < 0 ? -25f : 25f;
                float z = 100f + (float)(rng.NextDouble() * 20);
                float h = 22f + (float)rng.NextDouble() * 18f, w = 28f + (float)rng.NextDouble() * 18f;
                Place("Mountain_Mid_" + i, parent, MountainMesh(seed++ % 6), mats, new Vector3(x, -1f, z), Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f), new Vector3(w, h, w), true, false);
            }
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 6; i++)
                {
                    float z = -70f + i * 28f + (float)(rng.NextDouble() * 10);
                    float x = side * (95f + (float)rng.NextDouble() * 30f);
                    float h = 26f + (float)rng.NextDouble() * 22f, w = 34f + (float)rng.NextDouble() * 20f;
                    Place("Mountain_Side_" + (side < 0 ? "W" : "E") + i, parent, MountainMesh(seed++ % 6), mats, new Vector3(x, -1f, z), Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f), new Vector3(w, h, w), true, false);
                }
        }

        public static bool BlockedForScenery(Vector3 pos)
        {
            if (pos.z > -6f && pos.z < 6f && pos.x > -40f && pos.x < 95f) return true;          // all track bands + embankments
            if (pos.x > -21f && pos.x < -11f && pos.z > -16f && pos.z < 24f) return true;      // level 2 north line + station
            if (pos.x > 11f && pos.x < 29f && pos.z > -30f && pos.z < 112f) return true;       // level 3 river valley
            if (pos.x > -16f && pos.x < 16f && pos.z > 0f && pos.z < 24f) return true;          // central station building
            if (pos.x > -45f && pos.x < -24f && pos.z > -16f && pos.z < 8f) return true;       // player start area
            if (pos.z > 44f && pos.z < 64f) return true;                                         // background river + viaduct
            return false;
        }
        public static int Forest(Transform parent, Palette p, int seed, Rect area, int count, System.Func<Vector3, bool> blocked)
        {
            var rng = new System.Random(seed);
            int placed = 0;
            for (int i = 0; i < count * 3 && placed < count; i++)
            {
                var pos = new Vector3(area.xMin + (float)rng.NextDouble() * area.width, 0f, area.yMin + (float)rng.NextDouble() * area.height);
                if (blocked != null && blocked(pos)) continue;
                bool pine = rng.NextDouble() < 0.7;
                float s = pine ? 3.2f + (float)rng.NextDouble() * 2.8f : 2.4f + (float)rng.NextDouble() * 1.8f;
                var mats = pine ? new[] { rng.NextDouble() < 0.5 ? p.foliage : p.foliageDark, p.trunk } : new[] { p.foliageLight, p.trunk };
                Place((pine ? "Pine_" : "Tree_") + placed, parent, pine ? PineMesh() : RoundTreeMesh(), mats, pos, Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f), Vector3.one * s, true, true);
                placed++;
            }
            return placed;
        }

        public static void Rocks(Transform parent, Palette p, int seed, Rect area, int count, System.Func<Vector3, bool> blocked)
        {
            var rng = new System.Random(seed);
            int placed = 0;
            for (int i = 0; i < count * 3 && placed < count; i++)
            {
                var pos = new Vector3(area.xMin + (float)rng.NextDouble() * area.width, -0.05f, area.yMin + (float)rng.NextDouble() * area.height);
                if (blocked != null && blocked(pos)) continue;
                float s = 0.6f + (float)rng.NextDouble() * 1.8f;
                Place("Rock_" + placed, parent, RockMesh(placed % 5), p.rock, pos, Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f), new Vector3(s, s * 0.8f, s), true, true);
                placed++;
            }
        }

        public static void Clouds(Transform parent, Palette p)
        {
            var rng = new System.Random(5);
            for (int i = 0; i < 16; i++)
            {
                var pos = new Vector3(-160f + (float)rng.NextDouble() * 320f, 30f + (float)rng.NextDouble() * 18f, 40f + (float)rng.NextDouble() * 150f);
                float s = 9f + (float)rng.NextDouble() * 10f;
                Place("Cloud_" + i, parent, CloudMesh(i % 4), p.cloud, pos, Quaternion.Euler(0f, (float)rng.NextDouble() * 40f - 20f, 0f), new Vector3(s, s * 0.7f, s * 0.8f), true, false);
            }
        }

        public static void LampPost(Transform parent, Palette p, Vector3 pos, string name)
        {
            var root = Node(name, parent, pos);
            Place("Pole", root.transform, Cylinder, p.charcoal, new Vector3(0f, 0.7f, 0f), Quaternion.identity, new Vector3(0.07f, 0.7f, 0.07f));
            Place("Base", root.transform, Cylinder, p.charcoal, new Vector3(0f, 0.06f, 0f), Quaternion.identity, new Vector3(0.16f, 0.06f, 0.16f));
            Place("Lantern", root.transform, Cube, p.charcoal, new Vector3(0f, 1.48f, 0f), Quaternion.Euler(0f, 45f, 0f), new Vector3(0.2f, 0.06f, 0.2f));
            Place("Glow", root.transform, Sphere, p.lampGlow, new Vector3(0f, 1.38f, 0f), Quaternion.identity, new Vector3(0.16f, 0.18f, 0.16f), true, false);
        }

        public static void Fence(Transform parent, Palette p, Vector3 from, Vector3 to, string name)
        {
            var root = Node(name, parent, Vector3.zero);
            Vector3 d = to - from;
            float len = d.magnitude;
            int posts = Mathf.Max(2, Mathf.CeilToInt(len / 1.4f) + 1);
            var rot = Quaternion.LookRotation(d.normalized, Vector3.up);
            for (int i = 0; i < posts; i++)
                Place("Post_" + i, root.transform, Cube, p.woodDark, from + d * (i / (float)(posts - 1)) + Vector3.up * 0.18f, rot, new Vector3(0.06f, 0.36f, 0.06f));
            Place("RailTop", root.transform, Cube, p.wood, (from + to) * 0.5f + Vector3.up * 0.3f, rot, new Vector3(0.03f, 0.04f, len));
            Place("RailLow", root.transform, Cube, p.wood, (from + to) * 0.5f + Vector3.up * 0.15f, rot, new Vector3(0.03f, 0.04f, len));
        }

        public static void BufferStop(Transform parent, Palette p, Vector3 pos, Vector3 facing, string name)
        {
            var root = Node(name, parent, pos, Quaternion.LookRotation(facing, Vector3.up));
            Place("Beam", root.transform, Cube, p.warningRed, new Vector3(0f, 0.22f, 0f), Quaternion.identity, new Vector3(0.62f, 0.12f, 0.08f));
            Place("Stripe", root.transform, Cube, p.white, new Vector3(0f, 0.22f, -0.045f), Quaternion.identity, new Vector3(0.2f, 0.12f, 0.01f));
            Place("LegL", root.transform, Cube, p.charcoal, new Vector3(-0.22f, 0.12f, 0.1f), Quaternion.Euler(-35f, 0f, 0f), new Vector3(0.06f, 0.3f, 0.06f));
            Place("LegR", root.transform, Cube, p.charcoal, new Vector3(0.22f, 0.12f, 0.1f), Quaternion.Euler(-35f, 0f, 0f), new Vector3(0.06f, 0.3f, 0.06f));
            Place("Lamp", root.transform, Sphere, p.signalLamp, new Vector3(0f, 0.36f, 0f), Quaternion.identity, new Vector3(0.09f, 0.09f, 0.09f), true, false);
        }

        /// <summary>Railway signal: pole, head and one lamp (returned so a controller can colour it).</summary>
        public static Renderer Signal(Transform parent, Palette p, Vector3 pos, float yaw, string name, float height = 1.1f)
        {
            var root = Node(name, parent, pos, Quaternion.Euler(0f, yaw, 0f));
            Place("Pole", root.transform, Cylinder, p.charcoal, new Vector3(0f, height * 0.5f, 0f), Quaternion.identity, new Vector3(0.05f, height * 0.5f, 0.05f));
            Place("Head", root.transform, Cube, p.charcoal, new Vector3(0f, height + 0.08f, 0f), Quaternion.identity, new Vector3(0.16f, 0.26f, 0.1f));
            var lamp = Place("Lamp", root.transform, Sphere, p.signalLamp, new Vector3(0f, height + 0.1f, -0.055f), Quaternion.identity, new Vector3(0.11f, 0.11f, 0.05f), false, false);
            return lamp;
        }

        public static void TunnelPortal(Transform parent, Palette p, Vector3 pos, float yaw, string name)
        {
            var root = Node(name, parent, pos, Quaternion.Euler(0f, yaw, 0f));
            Place("Mound", root.transform, MountainMesh(2), new[] { p.grassDark, p.rock }, new Vector3(0f, -0.5f, 5f), Quaternion.identity, new Vector3(9f, 7f, 9f));
            Place("Arch", root.transform, ArchMesh(), p.stone, new Vector3(0f, 1.2f, 0f), Quaternion.identity, new Vector3(1.4f, 1.4f, 0.8f));
            Place("WallL", root.transform, Cube, p.stone, new Vector3(-1.75f, 0.6f, 0f), Quaternion.identity, new Vector3(0.6f, 1.2f, 0.8f));
            Place("WallR", root.transform, Cube, p.stone, new Vector3(1.75f, 0.6f, 0f), Quaternion.identity, new Vector3(0.6f, 1.2f, 0.8f));
            Place("Face", root.transform, Cube, p.stoneDark, new Vector3(0f, 3.0f, 0.3f), Quaternion.identity, new Vector3(4.6f, 1.4f, 0.6f));
            Place("Dark", root.transform, QuadMesh, p.black, new Vector3(0f, 1.2f, 0.35f), Quaternion.identity, new Vector3(2.8f, 2.6f, 1f), true, false);
        }

        public static void Viaduct(Transform parent, Palette p, Vector3 start, Vector3 end, float height, int arches, string name)
        {
            var root = Node(name, parent, Vector3.zero);
            Vector3 d = end - start;
            float len = d.magnitude;
            var rot = Quaternion.LookRotation(d.normalized, Vector3.up) * Quaternion.Euler(0f, 90f, 0f);
            float span = len / arches;
            float radius = span * 0.5f / 1.22f * 0.98f;
            for (int i = 0; i <= arches; i++)
            {
                Vector3 c = start + d * (i / (float)arches);
                Place("Pier_" + i, root.transform, Cube, p.stoneDark, c + Vector3.up * (height - radius) * 0.5f, rot, new Vector3(span * 0.18f, height - radius, 1.6f));
            }
            for (int i = 0; i < arches; i++)
            {
                Vector3 c = start + d * ((i + 0.5f) / arches);
                Place("Arch_" + i, root.transform, ArchMesh(), p.stone, c + Vector3.up * (height - radius * 1.22f - 0.2f), rot, new Vector3(radius, radius, 1.5f));
            }
            Place("Deck", root.transform, Cube, p.stone, (start + end) * 0.5f + Vector3.up * (height - 0.15f), rot, new Vector3(len + 1f, 0.5f, 1.8f));
            Place("Parapet", root.transform, Cube, p.stoneDark, (start + end) * 0.5f + Vector3.up * (height + 0.2f) + rot * new Vector3(0f, 0f, -0.8f), rot, new Vector3(len + 1f, 0.3f, 0.2f));
        }

        public static Transform StationHut(Transform parent, Palette p, Vector3 pos, float yaw, Material roof, string name)
        {
            var root = Node(name, parent, pos, Quaternion.Euler(0f, yaw, 0f));
            Place("Walls", root.transform, Cube, p.brick, new Vector3(0f, 0.45f, 0f), Quaternion.identity, new Vector3(2.4f, 0.9f, 1.1f));
            Place("RoofL", root.transform, Cube, roof, new Vector3(0f, 1.05f, -0.3f), Quaternion.Euler(-28f, 0f, 0f), new Vector3(2.6f, 0.08f, 0.75f));
            Place("RoofR", root.transform, Cube, roof, new Vector3(0f, 1.05f, 0.3f), Quaternion.Euler(28f, 0f, 0f), new Vector3(2.6f, 0.08f, 0.75f));
            Place("Door", root.transform, Cube, p.woodDark, new Vector3(0f, 0.3f, -0.56f), Quaternion.identity, new Vector3(0.36f, 0.6f, 0.02f));
            Place("WindowL", root.transform, Cube, p.cyan, new Vector3(-0.75f, 0.52f, -0.56f), Quaternion.identity, new Vector3(0.4f, 0.28f, 0.02f));
            Place("WindowR", root.transform, Cube, p.cyan, new Vector3(0.75f, 0.52f, -0.56f), Quaternion.identity, new Vector3(0.4f, 0.28f, 0.02f));
            return root.transform;
        }

        // ------------------------------------------------------------------ hands and controllers

        /// <summary>Dark low-poly controller (body, tracking ring, thumbstick, trigger). Local +Z points along the ray.</summary>
        public static GameObject Controller(Transform parent, Palette p, bool left)
        {
            var root = Node(left ? "ControllerModel_L" : "ControllerModel_R", parent, Vector3.zero);
            float sx = left ? 1f : -1f;
            Place("Body", root.transform, Capsule, p.controller, new Vector3(0f, -0.035f, -0.035f), Quaternion.Euler(-55f, 0f, 0f), new Vector3(0.04f, 0.06f, 0.04f), false, false);
            Place("Ring", root.transform, Cylinder, p.controllerAccent, new Vector3(0.012f * sx, 0.012f, 0.02f), Quaternion.Euler(-35f, 0f, 0f), new Vector3(0.085f, 0.006f, 0.085f), false, false);
            Place("Face", root.transform, Cylinder, p.controller, new Vector3(0f, 0.008f, -0.01f), Quaternion.Euler(-35f, 0f, 0f), new Vector3(0.05f, 0.01f, 0.05f), false, false);
            Place("Stick", root.transform, Cylinder, p.controllerAccent, new Vector3(0f, 0.022f, -0.012f), Quaternion.Euler(-35f, 0f, 0f), new Vector3(0.012f, 0.008f, 0.012f), false, false);
            Place("StickCap", root.transform, Sphere, p.controller, new Vector3(0f, 0.03f, -0.006f), Quaternion.identity, new Vector3(0.02f, 0.01f, 0.02f), false, false);
            Place("Trigger", root.transform, Cube, p.controllerAccent, new Vector3(0f, -0.02f, 0.02f), Quaternion.Euler(-20f, 0f, 0f), new Vector3(0.014f, 0.024f, 0.016f), false, false);
            return root;
        }

        /// <summary>White glove-like hand closed around the controller grip.</summary>
        public static GameObject Glove(Transform parent, Palette p, bool left)
        {
            var root = Node(left ? "Glove_L" : "Glove_R", parent, Vector3.zero);
            float sx = left ? -1f : 1f;
            Place("Palm", root.transform, Cube, p.glove, new Vector3(0.03f * sx, -0.045f, -0.05f), Quaternion.Euler(-55f, 0f, 0f), new Vector3(0.03f, 0.085f, 0.075f), false, false);
            Place("Cuff", root.transform, Cylinder, p.glove, new Vector3(0.025f * sx, -0.075f, -0.115f), Quaternion.Euler(35f, 0f, 0f), new Vector3(0.055f, 0.03f, 0.055f), false, false);
            for (int i = 0; i < 4; i++)
            {
                float y = -0.03f - i * 0.019f;
                float z = -0.005f - i * 0.012f;
                Place("Finger_" + i, root.transform, Capsule, p.glove, new Vector3(-0.004f * sx, y, z + 0.018f), Quaternion.Euler(0f, 0f, 90f), new Vector3(0.019f, 0.03f, 0.019f), false, false);
            }
            Place("Thumb", root.transform, Capsule, p.glove, new Vector3(-0.006f * sx, 0.026f, -0.03f), Quaternion.Euler(60f, 25f * sx, 0f), new Vector3(0.018f, 0.025f, 0.018f), false, false);
            return root;
        }
    }
}