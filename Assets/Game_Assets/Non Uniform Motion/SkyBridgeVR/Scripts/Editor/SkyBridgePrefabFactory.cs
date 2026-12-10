using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace TeachingAndLearning.NonUniformMotionVR.EditorTools
{
    /// <summary>
    /// Builds the measured-route pieces: six pooled span views (deck, rails, gap outline, labels, seam marker), the
    /// debris pool, the evidence-replay ghost and ticks, the comfort marker, plus small helpers for mesh objects and
    /// world-space labels. Lengths come only from data at runtime.
    /// </summary>
    public static class SkyBridgePrefabFactory
    {
        public static GameObject MeshObject(string name, Transform parent, Mesh mesh, Material[] materials, Vector3 localPos, Vector3 localScale,
                                            bool shadows = true, Quaternion? rotation = null)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = rotation ?? Quaternion.identity;
            go.transform.localScale = localScale;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterials = materials;
            r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }

        public static GameObject MeshObject(string name, Transform parent, Mesh mesh, Material material, Vector3 localPos, Vector3 localScale, bool shadows = true)
            => MeshObject(name, parent, mesh, new[] { material }, localPos, localScale, shadows);

        public static TextMeshPro Label(string name, Transform parent, Vector3 localPos, float size, string text, Color color)
        {
            var go = new GameObject(name, typeof(TextMeshPro));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var t = go.GetComponent<TextMeshPro>();
            if (TMP_Settings.defaultFontAsset != null) t.font = TMP_Settings.defaultFontAsset;
            t.fontSize = size;
            t.text = text;
            t.color = color;
            t.alignment = TextAlignmentOptions.Center;
            t.fontStyle = FontStyles.Bold;
            t.rectTransform.sizeDelta = new Vector2(6f, 1.5f);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            return t;
        }

        /// <summary>Planks per span: enough for the longest span (15 m) at the 0.3 m plank pitch.</summary>
        public const int PlanksPerSpan = 52;

        public sealed class WoodKit
        {
            public Material[] planks;
            public Material beam, rope, post, cap, ghost;
            public Mesh lantern;
        }

        public static SkyBridgeSpanPool Spans(Transform route, Mesh cube, WoodKit wood, Material accent, Material seam)
        {
            var poolGo = new GameObject("SpanPool");
            poolGo.transform.SetParent(route, false);
            var pool = poolGo.AddComponent<SkyBridgeSpanPool>();
            for (int i = 0; i < SkyBridgeSpanPool.Capacity; i++)
            {
                var span = new GameObject("Span" + (i + 1));
                span.transform.SetParent(poolGo.transform, false);
                var v = span.AddComponent<SkyBridgeSpanView>();
                // the deck is collider only: its extent is the analytical span, the planks are what you see
                var d = new GameObject("DeckCollider", typeof(BoxCollider));
                d.transform.SetParent(span.transform, false);
                v.deck = d.transform;
                v.deckCollider = d.GetComponent<BoxCollider>();
                var planks = new GameObject("Planks").transform;
                planks.SetParent(span.transform, false);
                v.planks = new Transform[PlanksPerSpan];
                for (int p = 0; p < PlanksPerSpan; p++)
                    v.planks[p] = MeshObject("Plank" + (p + 1), planks, cube, wood.planks[(p * 7 + i) % wood.planks.Length], Vector3.zero, Vector3.one).transform;
                v.beamLeft = MeshObject("BeamLeft", span.transform, cube, wood.beam, Vector3.zero, Vector3.one).transform;
                v.beamRight = MeshObject("BeamRight", span.transform, cube, wood.beam, Vector3.zero, Vector3.one).transform;
                v.railLeft = MeshObject("RopeLeft", span.transform, cube, wood.rope, Vector3.zero, Vector3.one, false).transform;
                v.railRight = MeshObject("RopeRight", span.transform, cube, wood.rope, Vector3.zero, Vector3.one, false).transform;
                string[] postNames = { "PostStartL", "PostStartR", "PostEndL", "PostEndR" };
                v.posts = new Transform[4];
                v.postCaps = new Renderer[4];
                for (int k = 0; k < 4; k++)
                {
                    v.posts[k] = MeshObject(postNames[k], span.transform, cube, wood.post, Vector3.zero, Vector3.one).transform;
                    // a small glowing lantern on top of each post (placed by the span view, not parented to the scaled post)
                    v.postCaps[k] = MeshObject("Lantern" + (k + 1), span.transform, wood.lantern, wood.cap, Vector3.zero, Vector3.one * 0.13f, false).GetComponent<Renderer>();
                }
                var ghost = MeshObject("GhostDeck", span.transform, cube, wood.ghost, Vector3.zero, Vector3.one, false);
                v.ghostDeck = ghost.GetComponent<Renderer>();
                string[] names = { "OutlineLeft", "OutlineRight", "OutlineNear", "OutlineFar" };
                for (int k = 0; k < 4; k++) v.outline[k] = MeshObject(names[k], span.transform, cube, accent, Vector3.zero, Vector3.one, false).transform;
                v.gapLabel = Label("GapLabel", span.transform, Vector3.zero, 0.9f, "Fix", Color.white);
                v.gapLabel.transform.localRotation = Quaternion.Euler(20f, 0f, 0f);
                v.stripLabel = Label("RecordedStrip", span.transform, Vector3.zero, 0.7f, "", new Color(1f, 0.85f, 0.35f));
                v.stripLabel.transform.localRotation = Quaternion.Euler(0f, 0f, 0f);
                v.seamMarker = MeshObject("SeamMarker", span.transform, cube, seam, Vector3.zero, new Vector3(2.02f, 0.02f, 0.05f), false).transform;
                pool.spans[i] = v;
                span.SetActive(false);
            }
            return pool;
        }

        /// <summary>Particles with no motion of their own, stretched by the camera's motion: speed streaks during a fall.</summary>
        public static ParticleSystem FallStreaks(Transform camera, Material mat)
        {
            var go = new GameObject("FallStreaks", typeof(ParticleSystem));
            go.transform.SetParent(camera, false);
            go.transform.localPosition = new Vector3(0f, -5f, 0f);
            var ps = go.GetComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.duration = 1f;
            main.startLifetime = 0.9f;
            main.startSpeed = 0f;
            main.startSize = 0.035f;
            main.startColor = new Color(1f, 1f, 1f, 0.6f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 400;
            var em = ps.emission;
            em.rateOverTime = 0f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(7f, 8f, 7f);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.cameraVelocityScale = 0.07f;
            r.velocityScale = 0f;
            r.lengthScale = 1f;
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            return ps;
        }

        /// <summary>Little sparks in the level's colour where each plank lands (emitted by the flow).</summary>
        public static ParticleSystem BuildSparks(Transform parent, Material mat)
        {
            var go = new GameObject("BuildSparks", typeof(ParticleSystem));
            go.transform.SetParent(parent, false);
            var ps = go.GetComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f);
            main.gravityModifier = 0.6f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 300;
            var em = ps.emission;
            em.rateOverTime = 0f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Hemisphere;
            shape.radius = 0.4f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            return ps;
        }

        public static SkyBridgeFragmentPool Fragments(Transform parent, Mesh cube, Material stone, int count)
        {
            var go = new GameObject("CollapseFragmentPool");
            go.transform.SetParent(parent, false);
            var pool = go.AddComponent<SkyBridgeFragmentPool>();
            pool.fragments = new Transform[count];
            for (int i = 0; i < count; i++)
            {
                var f = MeshObject("Fragment" + (i + 1), go.transform, cube, stone, Vector3.zero, Vector3.one * 0.3f, false);
                f.SetActive(false);
                pool.fragments[i] = f.transform;
            }
            return pool;
        }

        public static SkyBridgeReplayController Replay(Transform parent, Transform lane, Mesh sphere, Mesh cube, Material ghost, Material tick)
        {
            var go = new GameObject("ReplayController");
            go.transform.SetParent(parent, false);
            var r = go.AddComponent<SkyBridgeReplayController>();
            r.laneOrigin = lane;
            var g = MeshObject("ReplayGhost", go.transform, sphere, ghost, Vector3.zero, Vector3.one * 0.45f, false);
            g.SetActive(false);
            r.ghost = g.transform;
            for (int i = 0; i < r.ticks.Length; i++)
            {
                var t = new GameObject("TimeTick" + i);
                t.transform.SetParent(go.transform, false);
                MeshObject("Bar", t.transform, cube, tick, Vector3.zero, new Vector3(0.5f, 0.04f, 0.08f), false);
                MeshObject("Post", t.transform, cube, tick, new Vector3(0f, 0.3f, 0f), new Vector3(0.05f, 0.6f, 0.05f), false);
                r.tickLabels[i] = Label("TickLabel", t.transform, new Vector3(-0.4f, 0.95f, 0f), 0.5f, "", Color.white);
                t.SetActive(false);
                r.ticks[i] = t.transform;
            }
            return r;
        }
    }
}
