using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace DistanceDisplacement.NumberSmash.Editor
{
    public static partial class NSSceneBuilder
    {
        /// <summary>Generated, feature-local art for the "sunny park" theme (materials, meshes, textures, prefabs).</summary>
        sealed class Art
        {
            public Material walkwayMat, stationLine, grout, rail, grass, grassAlt, rock, rockDark, leaf, leafPink, trunk, cloud, cloudPink, cloudLavender, cloudPeach, cloudSea;
            public Material[] crystals, sideTrims, orbs, flowers;
            public Material flowerCentre, mushroomStem, mushroomCap, waterfall, rainbow, motes, confetti, stand;
            public Material glass, glassRim, gem, shard, burstRing, trail, arrow, chevron, home, portalRing, portalInner, panel, vignette, fade, check;
            public Material gloveLeft, gloveRight, gloveCuff, mascotBody, mascotVisor, mascotEye, mascotAccent;
            public Material mapOrange, mapGold, mapBlue, mapGrey, skybox;
            public Mesh walkway, stationLines, sideTrimMesh, rails, islandTop, islandRock, islandSmallRock, islandSmallTop, blobA, blobB, blobC, crystalMesh;
            public Mesh glassPane, glassFrame, gemMesh, quad, shardMesh, burstRingMesh, strip, arrowHead, chevronMesh, dotDisc, homeRing, torus, torusOuter, portalDisc;
            public Mesh checkMesh, gloveMesh, trunkMesh, coneMesh, centreBed, curb, pedestal, cloudSeaDisc, mapBg, waterfallStrip, rainbowArc, flowerMesh, mushroomMesh, orbMesh, slab;
            public Mesh kioskPost, kioskBase, lawnDisc, benchMesh, lampMesh, compassCross, plazaDisc, portalPad, signBoard;
            public Material concrete, concreteDark, paint, metalDark, lampGlass, water, fontOutlined;
            public Texture2D rainbowTex, waterfallTex, moteTex;
            public Sprite rounded;
            public GameObject glassPrefab, portalPrefab, gloveLeftPrefab, gloveRightPrefab;
        }

        static Art art;

        static float Side { get { return (float)NSTrackGeometry.SideLength; } }
        /// <summary>Radius of the park lawn around the square; the fog hides its edge.</summary>
        const float LawnRadius = 170f;
        static float Lane { get { return NSTrackGeometry.LaneHalfWidth; } }

        static void BuildArt()
        {
            art = new Art();

            // ---- textures (feature-local PNGs)
            art.rainbowTex = GradientTexture("T_NS_Rainbow", 8, 64, false, new[]
            {
                new Color(0.62f, 0.38f, 1f, 0f), new Color(0.62f, 0.38f, 1f, 0.8f), new Color(0.35f, 0.55f, 1f, 0.85f), new Color(0.3f, 0.95f, 0.9f, 0.85f),
                new Color(0.55f, 1f, 0.45f, 0.85f), new Color(1f, 0.92f, 0.4f, 0.85f), new Color(1f, 0.6f, 0.35f, 0.85f), new Color(1f, 0.38f, 0.6f, 0.8f), new Color(1f, 0.38f, 0.6f, 0f)
            });
            art.moteTex = SoftDotTexture("T_NS_Mote", 32);
            reusedSources.Clear();
            vegMats.Clear();
            vegetationTris = vegetationCount = vegetationMissing = 0;
            var grassTex = GrassSurface();
            var groundVar = GroundVariation();
            var pavers = PaverSurface();
            var wood = DerivedSurface("WoodPlanks", "Wood", 512, new Color32(120, 86, 60, 255));
            var concreteTex = DerivedSurface("Concrete", "Concrete", 512, new Color32(150, 148, 142, 255));

            // ---- materials (shared, instanced)
            // sunny park: real photo surfaces (paving, lawn, wood, concrete), painted lines, no candy glow
            art.walkwayMat = Mat("M_NS_Walkway", Color.white, 0.22f);
            SetSurface(art.walkwayMat, pavers, 2f, 0.9f);
            art.stationLine = Mat("M_NS_StationLine", new Color(0.95f, 0.95f, 0.92f), 0.3f);
            art.concrete = Mat("M_NS_Concrete", new Color(0.86f, 0.85f, 0.82f), 0.15f);
            SetSurface(art.concrete, concreteTex, 3f, 0.8f);
            art.concreteDark = Mat("M_NS_ConcreteDark", new Color(0.62f, 0.62f, 0.6f), 0.12f);
            SetSurface(art.concreteDark, concreteTex, 3f, 0.8f);
            art.grout = art.concrete;
            art.rail = Mat("M_NS_Rail", new Color(0.92f, 0.86f, 0.8f), 0.25f);
            SetSurface(art.rail, wood, 1.2f, 0.7f);
            art.grass = Mat("M_NS_Grass", new Color(0.95f, 1f, 0.92f), 0.06f);
            SetSurface(art.grass, grassTex, 3.5f, 0.6f, groundVar, 45f);
            art.grassAlt = Mat("M_NS_GrassLawn", new Color(1f, 1.04f, 0.95f), 0.06f);
            SetSurface(art.grassAlt, grassTex, 3f, 0.6f, groundVar, 30f);
            art.rock = Mat("M_NS_Rock", new Color(0.78f, 0.76f, 0.72f), 0.1f);
            SetSurface(art.rock, concreteTex, 2f, 1f);
            art.rockDark = Mat("M_NS_RockDark", new Color(0.55f, 0.54f, 0.52f), 0.08f);
            SetSurface(art.rockDark, concreteTex, 2f, 1f);
            art.leaf = Mat("M_NS_Leaf", new Color(0.30f, 0.52f, 0.24f), 0.1f);
            art.leafPink = art.leaf;
            art.trunk = Mat("M_NS_Trunk", new Color(0.36f, 0.27f, 0.2f), 0.05f);
            art.paint = Mat("M_NS_PaintWhite", new Color(0.95f, 0.95f, 0.92f), 0.3f);
            art.metalDark = Mat("M_NS_MetalDark", new Color(0.13f, 0.17f, 0.15f), 0.55f);
            art.metalDark.SetFloat("_Metallic", 0.6f);
            art.lampGlass = Mat("M_NS_LampGlass", new Color(1f, 0.97f, 0.88f), 0.8f, emission: new Color(0.25f, 0.22f, 0.15f));
            art.water = Mat("M_NS_Water", new Color(0.32f, 0.48f, 0.55f), 0.95f);
            art.fontOutlined = OutlinedFontMaterial();
            art.sideTrims = new Material[4];
            for (int i = 0; i < 4; i++)
            {
                var c = NSPalette.SideAccent(i);
                art.sideTrims[i] = Mat("M_NS_SideTrim" + i, Color.Lerp(c, Color.white, 0.12f), 0.35f, emission: c * 0.25f);
            }
            art.orbs = new[]
            {
                Mat("M_NS_OrbGold", new Color(1f, 0.85f, 0.5f), 0.6f, emission: new Color(1f, 0.75f, 0.35f) * 2f),
                Mat("M_NS_OrbPink", new Color(1f, 0.6f, 0.85f), 0.6f, emission: new Color(1f, 0.45f, 0.75f) * 2f),
                Mat("M_NS_OrbCyan", new Color(0.6f, 1f, 1f), 0.6f, emission: new Color(0.4f, 0.95f, 1f) * 2f)
            };
            art.motes = Mat("M_NS_Motes", Color.white, transparent: true, doubleSided: true, texture: art.moteTex, shaderName: "Universal Render Pipeline/Particles/Unlit");
            art.confetti = Mat("M_NS_Confetti", Color.white, transparent: true, doubleSided: true, texture: art.moteTex, shaderName: "Universal Render Pipeline/Particles/Unlit");
            art.stand = Mat("M_NS_Stand", new Color(0.16f, 0.2f, 0.18f), 0.5f);
            art.stand.SetFloat("_Metallic", 0.55f);
            art.glass = Mat("M_NS_Glass", new Color(0.86f, 0.93f, 1f, 0.3f), 0.9f, emission: new Color(0.04f, 0.06f, 0.08f), transparent: true, doubleSided: true);
            art.glassRim = Mat("M_NS_GlassRim", NSPalette.Cyan, 0.7f, emission: NSPalette.Cyan * 1.1f);
            art.gem = Mat("M_NS_FrameGem", Color.white, 0.9f, emission: Color.white * 1.2f);
            art.shard = Mat("M_NS_Shard", new Color(0.85f, 0.95f, 1f), 0.95f, emission: new Color(0.5f, 0.7f, 0.8f));
            art.burstRing = Mat("M_NS_BurstRing", new Color(1f, 1f, 1f, 0.9f), unlit: true, transparent: true, doubleSided: true);
            art.trail = Mat("M_NS_Trail", NSPalette.DistanceOrange, unlit: true, doubleSided: true);
            art.arrow = Mat("M_NS_Arrow", NSPalette.DisplacementBlue, unlit: true, doubleSided: true);
            art.chevron = Mat("M_NS_Chevron", new Color(1f, 1f, 1f), unlit: true, doubleSided: true);
            art.home = Mat("M_NS_Home", NSPalette.HomeTeal, 0.4f, emission: NSPalette.HomeTeal * 0.7f);
            art.portalRing = Mat("M_NS_PortalRing", NSPalette.Purple, 0.7f, emission: NSPalette.Purple * 0.6f);
            art.portalInner = Mat("M_NS_PortalInner", new Color(1f, 1f, 1f, 0.75f), unlit: true, transparent: true, doubleSided: true, texture: art.rainbowTex);
            art.panel = Mat("M_NS_Panel", new Color(0.067f, 0.118f, 0.212f), unlit: true, doubleSided: true);
            art.vignette = Mat("M_NS_Vignette", new Color(1f, 1f, 1f, 0f), unlit: true, transparent: true, doubleSided: true, queue: 3990);
            art.fade = Mat("M_NS_Fade", new Color(0f, 0f, 0f, 0f), unlit: true, transparent: true, doubleSided: true, queue: 4000);
            art.check = Mat("M_NS_Check", NSPalette.TargetGreen, unlit: true, doubleSided: true);
            art.gloveLeft = Mat("M_NS_GloveLeft", new Color(1f, 0.32f, 0.62f), 0.55f, emission: new Color(1f, 0.25f, 0.55f) * 0.9f);
            art.gloveRight = Mat("M_NS_GloveRight", new Color(0.2f, 0.9f, 1f), 0.55f, emission: new Color(0.15f, 0.8f, 1f) * 0.9f);
            art.gloveCuff = Mat("M_NS_GloveCuff", new Color(1f, 1f, 1f), 0.4f, emission: new Color(0.35f, 0.35f, 0.4f));
            art.mascotBody = Mat("M_NS_MascotBody", new Color(0.96f, 0.95f, 1f), 0.7f);
            art.mascotVisor = Mat("M_NS_MascotVisor", new Color(0.08f, 0.08f, 0.2f), 0.95f);
            art.mascotEye = Mat("M_NS_MascotEye", new Color(0.5f, 1f, 1f), 0.5f, emission: new Color(0.3f, 1f, 1f) * 2.5f);
            art.mascotAccent = Mat("M_NS_MascotAccent", new Color(1f, 0.45f, 0.75f), 0.5f, emission: new Color(1f, 0.3f, 0.6f) * 0.8f);
            art.mapOrange = Mat("M_NS_MapOrange", NSPalette.DistanceOrange, unlit: true, doubleSided: true);
            art.mapGold = Mat("M_NS_MapGold", new Color(1f, 0.85f, 0.4f), unlit: true, doubleSided: true);
            art.mapBlue = Mat("M_NS_MapBlue", NSPalette.DisplacementBlue, unlit: true, doubleSided: true);
            art.mapGrey = Mat("M_NS_MapGrey", new Color(0.32f, 0.40f, 0.52f), unlit: true, doubleSided: true);
            art.skybox = BuildSky();

            // ---- meshes (all derived from the track size)
            float side = Side, lane = Lane;
            art.walkway = SaveMesh(NSMeshFactory.Walkway("NS_Walkway", side, lane, 0.15f), "NS_Walkway");
            art.stationLines = SaveMesh(NSMeshFactory.StationLines("NS_StationLines", side, lane, (float)NSTrackGeometry.StationSpacing, 0.07f, 0.006f), "NS_StationLines");
            // painted kerb lines 10 cm wide, 7 cm inside each edge of the lane (flat paint, not raised trims)
            art.sideTrimMesh = SaveMesh(NSMeshFactory.SideTrims("NS_SideTrims", side, lane - 0.12f, 0.1f, 0.004f), "NS_SideTrims");
            art.rails = SaveMesh(NSMeshFactory.Rails("NS_Rails", side, lane + 0.3f, 0.45f), "NS_Rails");
            art.slab = SaveMesh(NSMeshFactory.Box("NS_TrackSlab", new Vector3(side + 2f * lane + 1.0f, 0.25f, side + 2f * lane + 1.0f)), "NS_TrackSlab");
            art.blobC = SaveMesh(NSMeshFactory.Blob("NS_BlobC", 0.5f, 0.12f, 19, 0), "NS_BlobC");
            art.orbMesh = SaveMesh(NSMeshFactory.Blob("NS_Orb", 0.5f, 0.0f, 2, 1), "NS_Orb");
            art.crystalMesh = SaveMesh(NSMeshFactory.Crystal("NS_Crystal", 0.12f, 0.6f), "NS_Crystal");
            art.glassPane = SaveMesh(NSMeshFactory.Box("NS_GlassPane", new Vector3(0.7f, 0.85f, 0.018f)), "NS_GlassPane");
            art.glassFrame = SaveMesh(NSMeshFactory.ChamferFrame("NS_GlassFrame", 0.78f, 0.93f, 0.14f, 0.05f, 0.06f), "NS_GlassFrame");
            art.gemMesh = SaveMesh(NSMeshFactory.Gem("NS_Gem", 0.035f, 0.05f), "NS_Gem");
            art.quad = SaveMesh(NSMeshFactory.Quad("NS_Quad", 1f, 1f), "NS_Quad");
            art.shardMesh = SaveMesh(NSMeshFactory.Shard("NS_Shard"), "NS_Shard");
            art.burstRingMesh = SaveMesh(NSMeshFactory.Ring("NS_BurstRing", 0.42f, 0.5f, 32), "NS_BurstRing");
            art.strip = SaveMesh(NSMeshFactory.Strip("NS_Strip"), "NS_Strip");
            art.arrowHead = SaveMesh(NSMeshFactory.ArrowHead("NS_ArrowHead"), "NS_ArrowHead");
            art.chevronMesh = SaveMesh(NSMeshFactory.Chevron("NS_Chevron", 0.45f, 0.08f), "NS_Chevron");
            art.dotDisc = SaveMesh(NSMeshFactory.Disc("NS_Dot", 0.2f, 20), "NS_Dot");
            art.homeRing = SaveMesh(NSMeshFactory.Ring("NS_HomeRing", 0.42f, 0.55f, 32), "NS_HomeRing");
            art.torus = SaveMesh(NSMeshFactory.Torus("NS_PortalRing", 1.35f, 0.14f, 32, 6), "NS_PortalRing");
            art.torusOuter = SaveMesh(NSMeshFactory.Torus("NS_PortalRingOuter", 1.7f, 0.07f, 36, 5), "NS_PortalRingOuter");
            art.portalDisc = SaveMesh(RotatedDisc("NS_PortalDisc", 1.28f, 32), "NS_PortalDisc");
            art.checkMesh = SaveMesh(NSMeshFactory.CheckMark("NS_Check", 0.2f, 0.04f), "NS_Check");
            art.gloveMesh = SaveMesh(NSMeshFactory.Glove("NS_PunchGlove"), "NS_PunchGlove");
            art.trunkMesh = SaveMesh(NSMeshFactory.Frustum("NS_Trunk", 0.1f, 0.07f, 0.8f, 6), "NS_Trunk");
            art.coneMesh = SaveMesh(NSMeshFactory.Frustum("NS_TreeCone", 0.6f, 0.0f, 1.4f, 7), "NS_TreeCone");
            art.centreBed = SaveMesh(NSMeshFactory.Box("NS_CentreBed", new Vector3(side - 2f * lane - 0.6f, 0.2f, side - 2f * lane - 0.6f)), "NS_CentreBed");
            float half = (side - 2f * lane - 0.6f) * 0.5f;
            art.curb = SaveMesh(NSMeshFactory.SquareOutline("NS_Curb", -half, half, 0.16f), "NS_Curb");
            art.pedestal = SaveMesh(NSMeshFactory.Frustum("NS_Pedestal", 1.0f, 0.8f, 0.4f, 10), "NS_Pedestal");
            art.mapBg = SaveMesh(NSMeshFactory.Quad("NS_MapBackground", 0.66f, 0.7f), "NS_MapBackground");
            art.kioskPost = SaveMesh(NSMeshFactory.Box("NS_KioskPost", new Vector3(0.16f, 1f, 0.16f)), "NS_KioskPost");
            art.kioskBase = SaveMesh(NSMeshFactory.Frustum("NS_KioskBase", 0.6f, 0.5f, 0.1f, 10), "NS_KioskBase");
            art.lawnDisc = SaveMesh(NSMeshFactory.Disc("NS_LawnDisc", LawnRadius, 72), "NS_LawnDisc");
            art.benchMesh = SaveMesh(NSMeshFactory.ParkBench("NS_ParkBench"), "NS_ParkBench");
            art.lampMesh = SaveMesh(NSMeshFactory.LampPost("NS_LampPost"), "NS_LampPost");
            art.compassCross = SaveMesh(NSMeshFactory.CompassCross("NS_CompassCross", 3.2f, 0.07f, 0.004f), "NS_CompassCross");
            art.plazaDisc = SaveMesh(NSMeshFactory.Frustum("NS_PlazaDisc", 2.0f, 2.0f, 0.06f, 40), "NS_PlazaDisc");
            art.portalPad = SaveMesh(NSMeshFactory.Box("NS_PortalPad", new Vector3(6.5f, 0.2f, 3.4f)), "NS_PortalPad");
            art.signBoard = SaveMesh(NSMeshFactory.Box("NS_SignBoard", new Vector3(3.0f, 1.25f, 0.08f)), "NS_SignBoard");

            art.rounded = RoundedSprite();

            // ---- prefabs
            art.glassPrefab = BuildGlassPrefab();
            art.portalPrefab = BuildPortalPrefab();
            art.gloveLeftPrefab = BuildGlovePrefab("PF_NS_PunchGloveLeft", art.gloveLeft);
            art.gloveRightPrefab = BuildGlovePrefab("PF_NS_PunchGloveRight", art.gloveRight);
        }

        static Mesh RotatedDisc(string name, float radius, int segments)
        {
            // disc standing in the XY plane, visible from both sides through a double-sided material
            var m = NSMeshFactory.Disc(name, radius, segments);
            var v = m.vertices;
            var n = m.normals;
            var uv = new Vector2[v.Length];
            var rot = Quaternion.Euler(-90f, 0f, 0f);
            for (int i = 0; i < v.Length; i++)
            {
                // radial UV (v along the radius) so the vertical rainbow gradient forms rings
                uv[i] = new Vector2(0.5f, Mathf.Clamp01(new Vector2(v[i].x, v[i].z).magnitude / radius));
                v[i] = rot * v[i];
                n[i] = rot * n[i];
            }
            m.vertices = v;
            m.normals = n;
            m.uv = uv;
            m.RecalculateBounds();
            return m;
        }

        // ------------------------------------------------------------------ asset helpers
        static Material Mat(string name, Color color, float smooth = 0.2f, Color? emission = null, bool unlit = false,
            bool transparent = false, bool doubleSided = false, int queue = -1, Texture texture = null, string shaderName = null)
        {
            string path = MaterialDir + "/" + name + ".mat";
            AssertInRoot(path);
            string sn = shaderName ?? (unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit");
            var shader = Shader.Find(sn);
            if (shader == null && shaderName != null) shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) throw new InvalidOperationException("URP shader not found: " + sn);
            bool lit = shader.name == "Universal Render Pipeline/Lit";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool created = m == null;
            if (created) m = new Material(shader); else if (m.shader != shader) m.shader = shader;
            m.name = name;
            m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", texture);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", texture);
            if (lit)
            {
                m.SetFloat("_Smoothness", smooth);
                m.SetFloat("_Metallic", 0f);
            }
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else
            {
                m.DisableKeyword("_EMISSION");
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.black);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            }
            if (transparent)
            {
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                if (m.HasProperty("_SrcBlendAlpha")) m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
                if (m.HasProperty("_DstBlendAlpha")) m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                m.SetOverrideTag("RenderType", "Transparent");
                m.renderQueue = queue > 0 ? queue : (int)RenderQueue.Transparent;
                m.SetShaderPassEnabled("DepthOnly", false);
                m.SetShaderPassEnabled("ShadowCaster", false);
            }
            else
            {
                m.SetFloat("_Surface", 0f);
                m.SetFloat("_SrcBlend", (float)BlendMode.One);
                m.SetFloat("_DstBlend", (float)BlendMode.Zero);
                m.SetFloat("_ZWrite", 1f);
                m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.SetOverrideTag("RenderType", "Opaque");
                m.renderQueue = queue > 0 ? queue : -1;
                m.SetShaderPassEnabled("DepthOnly", true);
                m.SetShaderPassEnabled("ShadowCaster", true);
            }
            if (m.HasProperty("_Cull")) m.SetFloat("_Cull", doubleSided ? 0f : 2f);
            m.enableInstancing = true;
            if (created) AssetDatabase.CreateAsset(m, path);
            MarkTouched(m);
            return m;
        }

        /// <summary>Writes a gradient PNG (vertical: v from bottom stop to top stop; horizontal otherwise) and imports it.</summary>
        static Texture2D GradientTexture(string name, int w, int h, bool horizontal, Color[] stops)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float t = horizontal ? x / (float)(w - 1) : y / (float)(h - 1);
                    float f = t * (stops.Length - 1);
                    int i = Mathf.Min(stops.Length - 2, (int)f);
                    px[y * w + x] = Color.Lerp(stops[i], stops[i + 1], f - i);
                }
            tex.SetPixels(px);
            tex.Apply();
            return WriteTexture(name, tex, TextureWrapMode.Clamp);
        }

        /// <summary>Soft round dot (white, alpha falloff) for gentle ambient motes.</summary>
        static Texture2D SoftDotTexture(string name, int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
                    float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    px[y * size + x] = new Color(1f, 1f, 1f, a * a);
                }
            tex.SetPixels(px);
            tex.Apply();
            return WriteTexture(name, tex, TextureWrapMode.Clamp);
        }

        static Texture2D WriteTexture(string name, Texture2D tex, TextureWrapMode wrap)
        {
            string path = TextureDir + "/" + name + ".png";
            AssertInRoot(path);
            byte[] png = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);
            if (!File.Exists(path) || !BytesEqual(File.ReadAllBytes(path), png))
            {
                File.WriteAllBytes(path, png);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null && (importer.wrapMode != wrap || importer.mipmapEnabled || !importer.alphaIsTransparency))
            {
                importer.textureType = TextureImporterType.Default;
                importer.wrapMode = wrap;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Mesh SaveMesh(Mesh mesh, string name)
        {
            string path = ModelDir + "/" + name + ".asset";
            AssertInRoot(path);
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                existing.Clear();
                EditorUtility.CopySerialized(mesh, existing);
                existing.name = name;
                Object.DestroyImmediate(mesh);
                MarkTouched(existing);
                return existing;
            }
            mesh.name = name;
            AssetDatabase.CreateAsset(mesh, path);
            MarkTouched(mesh);
            return mesh;
        }

        /// <summary>White rounded-rectangle sprite (9-sliced) for flat navy panels and buttons.</summary>
        static Sprite RoundedSprite()
        {
            string path = TextureDir + "/T_NS_Rounded.png";
            AssertInRoot(path);
            const int size = 64, radius = 16;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, radius, size - radius);
                    float cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    float a = Mathf.Clamp01(radius - d + 0.5f);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(px);
            tex.Apply();
            byte[] png = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);
            bool write = !File.Exists(path) || !BytesEqual(File.ReadAllBytes(path), png);
            if (write)
            {
                File.WriteAllBytes(path, png);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                bool changed = importer.textureType != TextureImporterType.Sprite || importer.spriteBorder != new Vector4(radius, radius, radius, radius) || importer.mipmapEnabled;
                if (changed)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.spriteBorder = new Vector4(radius, radius, radius, radius);
                    importer.alphaIsTransparency = true;
                    importer.mipmapEnabled = false;
                    importer.wrapMode = TextureWrapMode.Clamp;
                    importer.SaveAndReimport();
                }
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static bool BytesEqual(byte[] a, byte[] b)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }

        static GameObject SavePrefab(GameObject temp, string dir, string name)
        {
            string path = dir + "/" + name + ".prefab";
            AssertInRoot(path);
            var prefab = PrefabUtility.SaveAsPrefabAsset(temp, path, out bool ok);
            Object.DestroyImmediate(temp);
            if (!ok || prefab == null) throw new IOException("Could not save prefab " + path);
            return prefab;
        }

        // ------------------------------------------------------------------ prefabs
        /// <summary>
        /// PF_NS_NumberGlass: tinted glass pane in a chamfered (octagonal-cornered) bevelled frame with four corner gems and a diamond
        /// crest, a big TMP number readable from 10+ m, a status label, a stationary trigger collider and a check marker.
        /// </summary>
        static GameObject BuildGlassPrefab()
        {
            var root = new GameObject("PF_NS_NumberGlass");
            var col = root.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(0.82f, 0.98f + 2f * NSNumberGlass.FloatBobAmplitude, 0.18f);   // stationary; covers the visual's bob range
            var glass = root.AddComponent<NSNumberGlass>();

            var visual = Child(root.transform, "Visual");
            var pane = MeshObject("Pane", visual, art.glassPane, art.glass);
            var rim = MeshObject("Frame", visual, art.glassFrame, art.glassRim);
            // clean, realistic pane: no corner gems or crest (the rim alone carries the side colour)
            var accents = new System.Collections.Generic.List<Renderer>();

            var number = Text3D(visual, "Number", "0", new Vector3(0f, 0.05f, -0.03f), new Vector2(0.64f, 0.62f), 6f, Color.white);
            number.enableAutoSizing = true;
            number.fontSizeMin = 3f;
            number.fontSizeMax = 6f;
            number.fontSharedMaterial = art.fontOutlined;   // crisp against bright sky and frosted glass
            var status = Text3D(visual, "Status", "", new Vector3(0f, -0.32f, -0.03f), new Vector2(0.64f, 0.12f), 0.95f, NSPalette.Cyan);

            var check = Child(root.transform, "Checked");
            var disc = MeshObject("Ring", check, art.homeRing, art.check);
            disc.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            disc.transform.localScale = Vector3.one * 0.35f;
            MeshObject("Tick", check, art.checkMesh, art.check).transform.localPosition = new Vector3(0f, 0f, -0.005f);
            check.gameObject.SetActive(false);

            glass.visualRoot = visual;
            glass.paneRenderer = pane.GetComponent<MeshRenderer>();
            glass.rimRenderer = rim.GetComponent<MeshRenderer>();
            glass.accentRenderers = accents.ToArray();
            glass.numberLabel = number;
            glass.statusLabel = status;
            glass.hitCollider = col;
            glass.checkMarker = check.gameObject;
            SetLayerRecursive(root, GlassLayer);
            return SavePrefab(root, TargetPrefabDir, "PF_NS_NumberGlass");
        }

        /// <summary>Portal: rainbow swirl disc inside two counter-rotating rings, orbiting orbs and crystal pillars.</summary>
        static GameObject BuildPortalPrefab()
        {
            var root = new GameObject("PF_NS_Portal");
            var portal = root.AddComponent<NSPortal>();
            var ringGo = MeshObject("Ring", root.transform, art.torus, art.portalRing, true);
            ringGo.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            var outer = MeshObject("Outer ring", root.transform, art.torusOuter, art.portalRing);
            outer.transform.localPosition = new Vector3(0f, 1.6f, 0.05f);
            var inner = MeshObject("Inner swirl", root.transform, art.portalDisc, art.portalInner);
            inner.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            var baseGo = MeshObject("Base", root.transform, art.pedestal, art.rock, true);
            baseGo.transform.localScale = new Vector3(1.6f, 0.4f, 0.7f);
            for (int i = 0; i < 2; i++)
            {
                var c = MeshObject("Stone pillar " + i, root.transform, art.crystalMesh, art.rock, true);
                c.transform.localPosition = new Vector3(i == 0 ? -2.1f : 2.1f, 0.1f, 0f);
                c.transform.localScale = new Vector3(2f, 3.2f, 2f);
            }
            var orbs = new Transform[8];
            for (int i = 0; i < orbs.Length; i++)
            {
                var o = MeshObject("Orb " + i, root.transform, art.orbMesh, art.orbs[i % art.orbs.Length]);
                o.transform.localScale = Vector3.one * 0.18f;
                o.transform.localPosition = new Vector3(0f, 1.6f, 0f);
                orbs[i] = o.transform;
            }
            portal.ring = ringGo.GetComponent<MeshRenderer>();
            portal.outerRing = outer.transform;
            portal.outerRingRenderer = outer.GetComponent<MeshRenderer>();
            portal.innerDisc = inner.transform;
            portal.innerRenderer = inner.GetComponent<MeshRenderer>();
            portal.orbs = orbs;
            portal.orbitRadius = 1.9f;
            return SavePrefab(root, EnvironmentPrefabDir, "PF_NS_Portal");
        }

        /// <summary>Glowing low-poly boxing glove / fist gauntlet (pink left, turquoise right) with a white cuff and knuckle band.</summary>
        static GameObject BuildGlovePrefab(string name, Material handMat)
        {
            var root = new GameObject(name);
            // NOTE: no "glove"/"hand" in scene object names: VRLaunch hides renderers named like that under controllers
            var g = MeshObject("Fist mesh", root.transform, art.gloveMesh, handMat);
            g.GetComponent<MeshRenderer>().sharedMaterials = new[] { handMat, art.gloveCuff };
            return SavePrefab(root, XRPrefabDir, name);
        }
    }
}
