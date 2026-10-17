using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace TeachingAndLearning.VelocityVR.EditorTools
{
    /// <summary>Builds the Train A / Train B wrapper prefabs and the two pooled ghost prefabs from the one imported train.</summary>
    public static class VelocityTrainFactory
    {
        const string PrefabFolder = VelocityAssetFactory.Root + "/Prefabs/Runtime";
        static readonly string[] Tintable = { "TrainBody", "TrainHead", "TrainRear", "TrainTopSide" };

        public sealed class Trains
        {
            public GameObject prefabA, prefabB, ghostA, ghostB;
            public Bounds modelBounds;
        }

        public static Trains Build(GameObject basePrefab, VelocityTuningProfile tuning, VelocityProceduralEnvironmentBuilder.Palette p)
        {
            var result = new Trains();
            var probe = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
            result.modelBounds = VelocityModelNormalizer.RendererBounds(probe);
            Object.DestroyImmediate(probe);
            result.prefabA = BuildTrain("Velocity_TrainA_Blue", VelocityTrainId.A, basePrefab, result.modelBounds, tuning, p,
                VelocityAssetFactory.Hex(0x4D86FF), VelocityAssetFactory.Hex(0x34C6FF), p.blue);
            result.prefabB = BuildTrain("Velocity_TrainB_Red", VelocityTrainId.B, basePrefab, result.modelBounds, tuning, p,
                VelocityAssetFactory.Hex(0xFF6A3D), VelocityAssetFactory.Hex(0xFF8A3A), p.red);
            result.ghostA = BuildGhost("Velocity_GhostTrainA", basePrefab, p.ghostBlue);
            result.ghostB = BuildGhost("Velocity_GhostTrainB", basePrefab, p.ghostRed);
            return result;
        }

        static GameObject BuildTrain(string name, VelocityTrainId id, GameObject basePrefab, Bounds b, VelocityTuningProfile tuning,
            VelocityProceduralEnvironmentBuilder.Palette p, Color tint, Color accent, Material accentMat)
        {
            float k = VelocityLayout.TrainScale;
            float f = k / VelocityLayout.K;
            var root = new GameObject(id == VelocityTrainId.A ? "TrainA_Blue" : "TrainB_Red");
            var body = root.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            var col = root.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, b.size.y * k * 0.5f, 0f);
            col.size = new Vector3(b.size.x * k * 1.15f, b.size.y * k, b.size.z * k);

            var model = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
            model.name = "Model";
            model.transform.SetParent(root.transform, false);
            model.transform.localScale = Vector3.one * k;
            var tintRenderers = new List<Renderer>();
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                foreach (var t in Tintable) if (r.name == t) tintRenderers.Add(r);
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }

            float L = b.size.z * k, W = b.size.x * k, Hh = b.size.y * k;
            var halo = VelocityProceduralEnvironmentBuilder.Place("SelectionHalo", root.transform, VelocityProceduralEnvironmentBuilder.Cube,
                VelocityAssetFactory.Unlit("Velocity_Halo_" + id, new Color(accent.r, accent.g, accent.b, 0.25f), true),
                new Vector3(0f, Hh * 0.5f, 0f), Quaternion.identity, new Vector3(W * 1.5f, Hh * 1.2f, L * 1.04f), false, false);
            halo.gameObject.SetActive(false);

            var lines = new List<Transform>();
            var lineRenderers = new List<Renderer>();
            for (int s = -1; s <= 1; s += 2)
            {
                var pivot = new GameObject("MotionLine_" + (s < 0 ? "L" : "R")).transform;
                pivot.SetParent(root.transform, false);
                pivot.localPosition = new Vector3(s * W * 0.75f, Hh * 0.45f, -L * 0.5f);
                pivot.localScale = new Vector3(f, f, 1f);
                var bar = VelocityProceduralEnvironmentBuilder.Place("Streak", pivot, VelocityProceduralEnvironmentBuilder.Cube,
                    VelocityAssetFactory.Unlit("Velocity_MotionLine_" + id, new Color(accent.r, accent.g, accent.b, 0.6f), true),
                    new Vector3(0f, 0f, -0.5f), Quaternion.identity, new Vector3(0.025f, 0.025f, 1f), false, false);
                lines.Add(pivot);
                lineRenderers.Add(bar);
                var pivot2 = new GameObject("MotionLineHigh_" + (s < 0 ? "L" : "R")).transform;
                pivot2.SetParent(root.transform, false);
                pivot2.localPosition = new Vector3(s * W * 0.65f, Hh * 0.8f, -L * 0.5f);
                pivot2.localScale = new Vector3(f, f, 1f);
                var bar2 = VelocityProceduralEnvironmentBuilder.Place("Streak", pivot2, VelocityProceduralEnvironmentBuilder.Cube,
                    VelocityAssetFactory.Unlit("Velocity_MotionLine_" + id, new Color(accent.r, accent.g, accent.b, 0.6f), true),
                    new Vector3(0f, 0f, -0.5f), Quaternion.identity, new Vector3(0.018f, 0.018f, 1f), false, false);
                lines.Add(pivot2);
                lineRenderers.Add(bar2);
            }

            // headlights (front = +Z, the facing direction) and tail lights
            for (int s = -1; s <= 1; s += 2)
            {
                VelocityProceduralEnvironmentBuilder.Place("Headlight_" + s, root.transform, VelocityProceduralEnvironmentBuilder.Sphere, p.lampGlow,
                    new Vector3(s * W * 0.28f, Hh * 0.33f, L * 0.5f + 0.01f), Quaternion.identity, Vector3.one * 0.06f * f, false, false);
                VelocityProceduralEnvironmentBuilder.Place("TailLight_" + s, root.transform, VelocityProceduralEnvironmentBuilder.Sphere, p.signalLamp,
                    new Vector3(s * W * 0.28f, Hh * 0.33f, -L * 0.5f - 0.01f), Quaternion.identity, Vector3.one * 0.05f * f, false, false);
            }

            // A/B identity: letter plates on both sides and a pattern that is not colour-only
            var decorations = new List<GameObject>();
            for (int s = -1; s <= 1; s += 2)
            {
                var plate = new GameObject("IdPlate_" + (s < 0 ? "L" : "R"));
                plate.transform.SetParent(root.transform, false);
                plate.transform.localPosition = new Vector3(s * (W * 0.5f + 0.012f), Hh * 0.58f, 0f);
                plate.transform.localRotation = Quaternion.LookRotation(new Vector3(-s, 0f, 0f), Vector3.up);
                plate.transform.localScale = Vector3.one * f;
                if (id == VelocityTrainId.A)
                {
                    VelocityProceduralEnvironmentBuilder.Place("Disc", plate.transform, VelocityProceduralEnvironmentBuilder.Cylinder, accentMat, Vector3.zero, Quaternion.Euler(90f, 0f, 0f), new Vector3(0.36f, 0.005f, 0.36f), false, false);
                    VelocityProceduralEnvironmentBuilder.Place("Stripe", plate.transform, VelocityProceduralEnvironmentBuilder.Cube, p.white, new Vector3(0f, -0.26f, 0.004f), Quaternion.identity, new Vector3(L * 0.86f / f, 0.04f, 0.004f), false, false);
                }
                else
                {
                    VelocityProceduralEnvironmentBuilder.Place("Diamond", plate.transform, VelocityProceduralEnvironmentBuilder.Cube, accentMat, Vector3.zero, Quaternion.Euler(0f, 0f, 45f), new Vector3(0.27f, 0.27f, 0.01f), false, false);
                    for (int c = -3; c <= 3; c++)
                    {
                        if (c == 0) continue;
                        VelocityProceduralEnvironmentBuilder.Place("Chevron_" + c, plate.transform, VelocityProceduralEnvironmentBuilder.Cube, p.yellow, new Vector3(c * 0.55f, -0.26f, 0.004f), Quaternion.Euler(0f, 0f, 35f), new Vector3(0.05f, 0.12f, 0.004f), false, false);
                    }
                }
                var letter = VelocityUIFactory.Text(plate.transform, "Letter", id.Letter(), new Vector3(0f, 0f, -0.012f), new Vector2(0.4f, 0.4f), 0.3f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
                letter.gameObject.layer = 0;
                decorations.Add(plate);
            }

            var controller = root.AddComponent<VelocityTrainController>();
            var visuals = root.AddComponent<VelocityTrainVisualFeedback>();
            var safety = root.AddComponent<VelocityTrainSafetySensor>();
            var select = root.AddComponent<VelocityTrainSelectionInteractor>();
            VelocityWiring.SetInt(controller, "trainId", (int)id);
            VelocityWiring.Set(controller, "tuning", tuning);
            VelocityWiring.Set(controller, "body", body);
            VelocityWiring.Set(controller, "visuals", visuals);
            VelocityWiring.Set(controller, "safety", safety);
            VelocityWiring.SetFloat(controller, "lengthMetres", b.size.z);
            VelocityWiring.Set(visuals, "train", controller);
            VelocityWiring.Set(visuals, "modelRoot", model);
            VelocityWiring.SetArray(visuals, "tintRenderers", tintRenderers.ToArray());
            VelocityWiring.SetColor(visuals, "bodyTint", tint);
            VelocityWiring.SetColor(visuals, "accent", accent);
            VelocityWiring.Set(visuals, "selectionHalo", halo.gameObject);
            VelocityWiring.Set(visuals, "haloRenderer", halo);
            VelocityWiring.SetArray(visuals, "motionLines", lines.ToArray());
            VelocityWiring.SetArray(visuals, "motionLineRenderers", lineRenderers.ToArray());
            VelocityWiring.SetFloat(visuals, "motionLineFullLength", 3.2f * f);
            VelocityWiring.SetArray(visuals, "decorations", decorations.ToArray());
            VelocityWiring.Set(safety, "train", controller);
            VelocityWiring.SetInt(select, "trainId", (int)id);
            select.SetPointerColliders(new Collider[] { col }, null);

            string path = PrefabFolder + "/" + name + ".prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        static GameObject BuildGhost(string name, GameObject basePrefab, Material ghost)
        {
            var root = new GameObject(name);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
            model.name = "GhostModel";
            model.transform.SetParent(root.transform, false);
            model.transform.localScale = Vector3.one * VelocityLayout.TrainScale;
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = ghost;
                r.sharedMaterials = mats;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            string path = PrefabFolder + "/" + name + ".prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }
    }
}