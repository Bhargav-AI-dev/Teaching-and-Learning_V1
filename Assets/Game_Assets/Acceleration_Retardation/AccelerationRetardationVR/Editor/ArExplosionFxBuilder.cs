using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation.EditorTools
{
    /// <summary>Builds the pooled explosion prefab: fireball, smoke and spark particle systems, a light and a small set of debris pieces.</summary>
    public static class ArExplosionFxBuilder
    {
        public const string PrefabName = "ArExplosionFX.prefab";
        const int DebrisCount = 14;

        static ParticleSystem Burst(string name, Transform parent, string material, int max, float life, float speed, float size, Gradient colour, float angle, float radius, bool additive)
        {
            var ps = ArProceduralPrefabBuilder.MakePs(name, parent, Vector3.zero, Quaternion.identity, material, max, life, speed, size, colour, false, angle, radius, additive);
            var main = ps.main;
            main.loop = false;
            main.gravityModifier = additive ? 0.1f : -0.02f;
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius = radius;
            var em = ps.emission; em.rateOverTime = 0f;
            return ps;
        }

        public static GameObject Build()
        {
            var root = new GameObject("ExplosionFX");
            try
            {
                var fx = root.AddComponent<ArExplosionEffect>();
                var fire = new Gradient();
                fire.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.95f, 0.75f), 0f), new GradientColorKey(new Color(1f, 0.45f, 0.1f), 0.4f), new GradientColorKey(new Color(0.25f, 0.1f, 0.05f), 1f) },
                    new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.95f, 0.06f), new GradientAlphaKey(0f, 1f) });
                var grey = new Gradient();
                grey.SetKeys(new[] { new GradientColorKey(new Color(0.35f, 0.3f, 0.28f), 0f), new GradientColorKey(new Color(0.55f, 0.52f, 0.5f), 1f) },
                    new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.7f, 0.12f), new GradientAlphaKey(0f, 1f) });
                var spark = new Gradient();
                spark.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.95f, 0.6f), 0f), new GradientColorKey(new Color(1f, 0.5f, 0.15f), 1f) },
                    new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
                fx.fireball = Burst("Fireball", root.transform, "flame", 90, 1.3f, 18f, 14f, fire, 360f, 1.2f, true);
                fx.smoke = Burst("Smoke", root.transform, "smoke", 80, 4f, 9f, 18f, grey, 360f, 2f, false);
                fx.sparks = Burst("Sparks", root.transform, "spark", 90, 1.6f, 30f, 1.2f, spark, 360f, 0.4f, true);
                var lightGo = ArEditorKit.Node("Flash", root.transform, Vector3.zero);
                var l = lightGo.AddComponent<Light>();
                l.type = LightType.Point; l.range = 120f; l.intensity = 0f; l.color = new Color(1f, 0.7f, 0.4f); l.shadows = LightShadows.None; l.enabled = false;
                fx.flash = l;
                var debris = new Transform[DebrisCount];
                var mesh = ArEditorKit.SaveMesh(ArProceduralPrimitiveFactory.Box("ArFx_Debris", new Vector3(0.6f, 0.25f, 0.4f)));
                string[] mats = { "rktWhite", "steelDark", "rktRed", "rktCharcoal" };
                var holder = ArEditorKit.Node("Debris", root.transform, Vector3.zero).transform;
                for (int i = 0; i < DebrisCount; i++)
                {
                    float s = 0.7f + (i % 5) * 0.35f;
                    var r = ArEditorKit.Place("Piece_" + i, holder, mesh, ArMaterialLibraryBuilder.M(mats[i % mats.Length]), Vector3.zero, Quaternion.Euler(i * 31f, i * 47f, i * 13f), new Vector3(s, s, s));
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    r.gameObject.SetActive(false);
                    debris[i] = r.transform;
                }
                fx.debris = debris;
                return ArEditorKit.SavePrefab(root, ArEditorPaths.PrefabsRocket + "/" + PrefabName);
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}