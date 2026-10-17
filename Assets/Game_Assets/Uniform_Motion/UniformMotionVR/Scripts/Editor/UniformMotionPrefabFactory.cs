using System.IO;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using L = TeachingAndLearning.UniformMotionVR.EditorTools.UniformMotionLayout;
using MF = TeachingAndLearning.UniformMotionVR.EditorTools.UniformMotionMaterialFactory;
using MK = TeachingAndLearning.UniformMotionVR.EditorTools.UniformMotionMeshKit;
using UI = TeachingAndLearning.UniformMotionVR.EditorTools.UniformMotionUIKit;

namespace TeachingAndLearning.UniformMotionVR.EditorTools
{
    /// <summary>Creates the generated prefabs: three level balls (supplied GLB mesh), archery targets (supplied FBX with
    /// removable red/white ring overlays and hit colliders), prediction/reveal/ghost faces, footprints, launcher,
    /// ball rack and glove/controller proxies.</summary>
    public static class UniformMotionPrefabFactory
    {
        public enum TargetKind { Stand, Rail, Face, Footprint }

        public static string PrefabFolder => UniformMotionSourceAssetCatalog.Generated + "/Prefabs";
        public static string GameplayFolder => UniformMotionSourceAssetCatalog.FeatureRoot + "/Prefabs/Gameplay";
        public static string XRFolder => UniformMotionSourceAssetCatalog.FeatureRoot + "/Prefabs/XR";
        public const int IgnoreRaycastLayer = 2;

        static Mesh ballMesh;
        static Material targetMaterial;
        static readonly StringBuilder Log = new StringBuilder();

        public static string Report => Log.ToString();
        public static void ResetCaches() { ballMesh = null; targetMaterial = null; Log.Length = 0; }

        public static void SetBallMesh(Mesh m) { ballMesh = m; }

        static GameObject SavePrefab(GameObject temp, string folder, string name)
        {
            MF.EnsureFolder(folder);
            string path = folder + "/" + name + ".prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(temp, path);
            Object.DestroyImmediate(temp);
            Log.AppendLine("prefab " + path);
            return prefab;
        }

        public static GameObject Instantiate(GameObject prefab, Transform parent, string name)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = name;
            return go;
        }

        // ------------------------------------------------------------------ balls

        public static GameObject BallPrefab(UniformMotionLevelId level)
        {
            string[] names = { "UM_Ball_L1_Red", "UM_Ball_L2_Blue", "UM_Ball_L3_Yellow" };
            var root = new GameObject(names[(int)level]);
            var body = root.AddComponent<UniformMotionBody>();
            var rb = root.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.interpolation = RigidbodyInterpolation.None;
            var col = root.AddComponent<SphereCollider>();
            col.radius = L.BallRadius * 1.6f;
            col.isTrigger = true;
            var spin = UI.Node("Spin", root.transform, Vector3.zero);
            var mf = spin.AddComponent<MeshFilter>();
            mf.sharedMesh = ballMesh;
            var mr = spin.AddComponent<MeshRenderer>();
            mr.sharedMaterials = MF.BallMaterials(level);
            var trailGo = UI.Node("Trail", root.transform, Vector3.zero);
            var trail = trailGo.AddComponent<TrailRenderer>();
            trail.time = 0.35f;
            trail.widthMultiplier = 0.08f;
            trail.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
            trail.minVertexDistance = 0.05f;
            trail.emitting = false;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trail.sharedMaterial = MF.TransparentLit("UM_Trail_L" + level.Number(), new Color(1f, 1f, 1f, 0.35f), 0.1f);
            var ball = root.AddComponent<UniformGuidedBall>();
            ball.body = body;
            ball.rigid = rb;
            ball.spinVisual = spin.transform;
            ball.trail = trail;
            ball.level = level;
            ball.radius = L.BallRadius;
            ball.grabCollider = col;
            var relay = root.AddComponent<UniformPressRelay>();
            relay.pointerColliders = new Collider[] { col };
            return SavePrefab(root, GameplayFolder, names[(int)level]);
        }

        // ------------------------------------------------------------------ targets

        static Material TargetMaterial()
        {
            if (targetMaterial != null) return targetMaterial;
            var baseMap = AssetDatabase.LoadAssetAtPath<Texture2D>(UniformMotionTargetArchiveGuide.BaseColor);
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(UniformMotionTargetArchiveGuide.Normal);
            if (baseMap == null) baseMap = AssetDatabase.LoadAssetAtPath<Texture2D>(UniformMotionSourceAssetCatalog.TargetTextures + "/Archery Target_Target_BaseColor.png");
            targetMaterial = MF.Textured("UM_ArcheryTarget", baseMap, normal, Color.white, 0.2f);
            return targetMaterial;
        }

        /// <summary>Wraps the supplied FBX so its face is a disc of radius FaceRadius facing -Z (towards the player).</summary>
        static Transform TargetModel(Transform parent, out float halfThickness)
        {
            var wrapper = UI.Node("ModelWrapper", parent, Vector3.zero);
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(UniformMotionTargetArchiveGuide.Fbx);
            halfThickness = 0.03f;
            if (asset == null)
            {
                Debug.LogError("[Uniform Motion VR] Archery target FBX not found at " + UniformMotionTargetArchiveGuide.Fbx);
                UI.Place("FallbackDisc", wrapper.transform, MK.Cylinder, MF.Materials().woodLight, Vector3.zero, Quaternion.Euler(90f, 0f, 0f), new Vector3(1f, 0.03f, 1f), true);
                return wrapper.transform;
            }
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(asset, wrapper.transform);
            inst.name = "ArcheryTarget_FBX";
            var mat = TargetMaterial();
            foreach (var r in inst.GetComponentsInChildren<MeshRenderer>())
            {
                var mats = new Material[Mathf.Max(1, r.sharedMaterials.Length)];
                for (int i = 0; i < mats.Length; i++) mats[i] = mat;
                r.sharedMaterials = mats;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }
            Bounds b = WorldBounds(inst);
            Vector3 s = b.size;
            Quaternion rot = Quaternion.identity;
            if (s.x <= s.y && s.x <= s.z) rot = Quaternion.Euler(0f, 90f, 0f);
            else if (s.y <= s.x && s.y <= s.z) rot = Quaternion.Euler(90f, 0f, 0f);
            wrapper.transform.localRotation = rot;
            b = WorldBounds(inst);
            float scale = 2f * L.FaceRadius / Mathf.Max(b.size.x, b.size.y);
            wrapper.transform.localScale = Vector3.one * scale;
            b = WorldBounds(inst);
            wrapper.transform.localPosition -= b.center - parent.position;
            halfThickness = Mathf.Max(0.01f, WorldBounds(inst).size.z * 0.5f);
            Log.AppendLine("target FBX normalised: raw " + s.ToString("F3") + " -> scale " + scale.ToString("F5") + ", rotation " + rot.eulerAngles + ", face thickness " + (halfThickness * 2f).ToString("F3") + " m");
            return wrapper.transform;
        }

        static Bounds WorldBounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            Bounds b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        /// <summary>Removable primitive overlay: bold red/white concentric rings like the reference.</summary>
        static Renderer[] RingOverlay(Transform parent, float z, float radius)
        {
            var p = MF.Materials();
            var root = UI.Node("RingOverlay", parent, new Vector3(0f, 0f, z));
            var list = new Renderer[5];
            for (int i = 0; i < 5; i++)
            {
                float inner = radius * i / 5f, outer = radius * (i + 1) / 5f;
                var mat = i % 2 == 0 ? p.red : p.targetWhite;
                list[i] = UI.Place("Ring_" + i, root.transform, MK.Ring(inner, outer, 40), mat, new Vector3(0, 0, -0.001f * i), Quaternion.identity, Vector3.one);
            }
            return list;
        }

        public static GameObject TargetPrefab(TargetKind kind, string name)
        {
            var p = MF.Materials();
            var root = new GameObject(name);
            var body = kind == TargetKind.Stand || kind == TargetKind.Rail ? root.AddComponent<UniformMotionBody>() : null;
            var visual = UI.Node("Visual", root.transform, Vector3.zero);
            var faces = new System.Collections.Generic.List<Renderer>();
            float half = 0.03f;
            if (kind == TargetKind.Footprint)
            {
                faces.Add(UI.Place("Disc", visual.transform, MK.Ring(0f, L.FaceRadius * 0.92f, 32), p.targetWhite, new Vector3(0, 0, 0.002f), Quaternion.identity, Vector3.one));
                faces.AddRange(RingOverlay(visual.transform, -0.002f, L.FaceRadius * 0.85f));
            }
            else
            {
                var model = TargetModel(visual.transform, out half);
                foreach (var r in model.GetComponentsInChildren<MeshRenderer>()) faces.Add(r);
                faces.AddRange(RingOverlay(visual.transform, -half - 0.004f, L.FaceRadius * 0.9f));
            }
            var view = root.AddComponent<UniformTargetView>();
            view.visualRoot = visual;
            view.faceRenderers = faces.ToArray();
            view.predictionMaterial = p.prediction;
            view.revealMaterial = p.reveal;
            view.ghostMaterial = kind == TargetKind.Footprint ? p.footprint : p.ghost;
            var solidOnly = new System.Collections.Generic.List<GameObject>();
            var colliders = new System.Collections.Generic.List<Collider>();
            UniformTargetMover mover = null;
            if (body != null)
            {
                mover = root.AddComponent<UniformTargetMover>();
                mover.body = body;
                mover.view = view;
                var hit = UI.Node("HitZone", visual.transform, Vector3.zero, Quaternion.Euler(90f, 0f, 0f));
                hit.transform.localScale = new Vector3(2f * L.FaceRadius, half, 2f * L.FaceRadius);
                hit.layer = IgnoreRaycastLayer;
                var mc = hit.AddComponent<MeshCollider>();
                mc.sharedMesh = MK.Cylinder;
                mc.convex = true;
                mc.isTrigger = true;
                var sensor = hit.AddComponent<UniformTargetHitSensor>();
                sensor.target = mover;
                colliders.Add(mc);
                var pointer = UI.Place("ActivePointer", visual.transform, MK.DownCone(0.13f, 0.28f, 6), p.activePointer, new Vector3(0f, 0.95f, 0f), Quaternion.identity, Vector3.one, true);
                view.activeIndicator = pointer.gameObject;
                var glow = UI.Place("HitGlow", visual.transform, MK.Ring(L.FaceRadius * 0.95f, L.FaceRadius * 1.3f, 40), p.hitGlow, new Vector3(0f, 0f, -half - 0.02f), Quaternion.identity, Vector3.one);
                view.hitGlow = glow.gameObject;
                pointer.gameObject.SetActive(false);
                glow.gameObject.SetActive(false);
            }
            if (kind == TargetKind.Stand)
            {
                var stand = UI.Node("Stand", visual.transform, Vector3.zero);
                float postTop = -L.FaceRadius + 0.02f;
                float water = L.WaterY - L.LaneHeight;
                float len = postTop - (water + 0.15f);
                UI.Place("Post", stand.transform, MK.Cylinder, p.woodDark, new Vector3(0f, postTop - len * 0.5f, 0.06f), Quaternion.identity, new Vector3(0.11f, len * 0.5f, 0.11f), true);
                UI.Place("Easel_L", stand.transform, MK.Cube, p.wood, new Vector3(-0.22f, -0.75f, 0.12f), Quaternion.Euler(0f, 0f, -12f), new Vector3(0.06f, 1.1f, 0.06f), true);
                UI.Place("Easel_R", stand.transform, MK.Cube, p.wood, new Vector3(0.22f, -0.75f, 0.12f), Quaternion.Euler(0f, 0f, 12f), new Vector3(0.06f, 1.1f, 0.06f), true);
                UI.Place("Platform", stand.transform, MK.Prism(8, 0.95f, 0.22f), p.plankA, new Vector3(0f, water + 0.16f, 0f), Quaternion.identity, Vector3.one, true);
                UI.Place("PlatformTop", stand.transform, MK.Prism(8, 0.78f, 0.06f), p.plankB, new Vector3(0f, water + 0.29f, 0f), Quaternion.Euler(0f, 22.5f, 0f), Vector3.one, true);
                UI.Place("Float", stand.transform, MK.Prism(8, 1.0f, 0.12f), p.woodDark, new Vector3(0f, water + 0.02f, 0f), Quaternion.identity, Vector3.one, true);
                solidOnly.Add(stand);
            }
            else if (kind == TargetKind.Rail)
            {
                var carriage = UI.Node("Carriage", visual.transform, Vector3.zero);
                float top = L.RailBeamTop - L.LaneHeight;
                UI.Place("Car", carriage.transform, MK.Cube, p.metal, new Vector3(0f, top + 0.07f, 0.02f), Quaternion.identity, new Vector3(0.6f, 0.12f, 0.36f), true);
                UI.Place("WheelL", carriage.transform, MK.Cylinder, p.black, new Vector3(-0.2f, top + 0.03f, -0.19f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.12f, 0.02f, 0.12f), true);
                UI.Place("WheelR", carriage.transform, MK.Cylinder, p.black, new Vector3(0.2f, top + 0.03f, -0.19f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.12f, 0.02f, 0.12f), true);
                UI.Place("Post", carriage.transform, MK.Cylinder, p.woodDark, new Vector3(0f, (top + 0.13f - L.FaceRadius) * 0.5f, 0.05f), Quaternion.identity, new Vector3(0.08f, Mathf.Abs(-L.FaceRadius - top - 0.13f) * 0.5f + 0.03f, 0.08f), true);
                solidOnly.Add(carriage);
                var arrowRoot = UI.Node("VelocityArrow", root.transform, new Vector3(0f, 0.86f, -0.05f));
                var arrowBody = UI.Node("ArrowBody", arrowRoot.transform, Vector3.zero);
                UI.Place("Mesh", arrowBody.transform, MK.Arrow(0.22f, 0.32f), MF.Unlit("UM_VelocityArrow", MF.Hex(0x3FD8F0)), Vector3.zero, Quaternion.identity, Vector3.one);
                var label = UI.Text(arrowRoot.transform, "Label", "v = +2 m/s", new Vector3(0f, 0.24f, 0f), new Vector2(1.6f, 0.3f), 0.17f, MF.Hex(0x3FD8F0), TextAlignmentOptions.Center, FontStyles.Bold, true);
                label.gameObject.layer = 0;
                var arrow = arrowRoot.AddComponent<UniformVelocityArrow>();
                arrow.arrowBody = arrowBody.transform;
                arrow.label = label;
                mover.arrow = arrow;
                arrowRoot.SetActive(false);
            }
            view.solidOnly = solidOnly.ToArray();
            view.physicalColliders = colliders.ToArray();
            string folder = kind == TargetKind.Footprint || kind == TargetKind.Face ? PrefabFolder : GameplayFolder;
            return SavePrefab(root, folder, name);
        }

        // ------------------------------------------------------------------ hands

        public static GameObject Controller(Transform parent, bool left)
        {
            var p = MF.Materials();
            var root = UI.Node(left ? "ControllerModel_L" : "ControllerModel_R", parent, Vector3.zero);
            float sx = left ? 1f : -1f;
            UI.Place("Body", root.transform, MK.Capsule, p.controller, new Vector3(0f, -0.035f, -0.035f), Quaternion.Euler(-55f, 0f, 0f), new Vector3(0.04f, 0.06f, 0.04f));
            UI.Place("Ring", root.transform, MK.Cylinder, p.controllerAccent, new Vector3(0.012f * sx, 0.012f, 0.02f), Quaternion.Euler(-35f, 0f, 0f), new Vector3(0.085f, 0.006f, 0.085f));
            UI.Place("Face", root.transform, MK.Cylinder, p.controller, new Vector3(0f, 0.008f, -0.01f), Quaternion.Euler(-35f, 0f, 0f), new Vector3(0.05f, 0.01f, 0.05f));
            UI.Place("Trigger", root.transform, MK.Cube, p.controllerAccent, new Vector3(0f, -0.02f, 0.02f), Quaternion.Euler(-20f, 0f, 0f), new Vector3(0.014f, 0.024f, 0.016f));
            return root;
        }

        /// <summary>White cartoon glove (primitive proxy; no hand art was supplied).</summary>
        public static GameObject Glove(Transform parent, bool left, float scale = 1f)
        {
            var p = MF.Materials();
            var root = UI.Node(left ? "Glove_L" : "Glove_R", parent, Vector3.zero);
            root.transform.localScale = Vector3.one * scale;
            float sx = left ? -1f : 1f;
            UI.Place("Palm", root.transform, MK.Cube, p.glove, new Vector3(0.03f * sx, -0.045f, -0.05f), Quaternion.Euler(-55f, 0f, 0f), new Vector3(0.035f, 0.09f, 0.08f));
            UI.Place("Cuff", root.transform, MK.Cylinder, p.glove, new Vector3(0.025f * sx, -0.08f, -0.12f), Quaternion.Euler(35f, 0f, 0f), new Vector3(0.065f, 0.035f, 0.065f));
            for (int i = 0; i < 4; i++)
                UI.Place("Finger_" + i, root.transform, MK.Capsule, p.glove, new Vector3(-0.004f * sx, -0.03f - i * 0.02f, 0.012f - i * 0.012f), Quaternion.Euler(0f, 0f, 90f), new Vector3(0.021f, 0.032f, 0.021f));
            UI.Place("Thumb", root.transform, MK.Capsule, p.glove, new Vector3(-0.008f * sx, 0.026f, -0.03f), Quaternion.Euler(60f, 25f * sx, 0f), new Vector3(0.02f, 0.027f, 0.02f));
            return root;
        }

        public static GameObject HandProxyPrefab(bool left)
        {
            var root = new GameObject(left ? "UM_HandProxy_L" : "UM_HandProxy_R");
            Controller(root.transform, left);
            Glove(root.transform, left);
            return SavePrefab(root, XRFolder, root.name);
        }
    }
}