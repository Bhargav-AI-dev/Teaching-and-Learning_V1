using System.Linq;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;

namespace TeachingAndLearning.VRLaunch.EditorTools
{
    /// <summary>One-off, idempotent scene fixes so every lesson scene works in a headset over Link.</summary>
    public static class VrLaunchSceneSetup
    {
        public const string DirectionOrigin = "Assets/Scenes/Direction_Origin.unity";
        public const string DistanceTimeGraph = "Assets/Scenes/Distance_Time_Graph.unity";
        public const string RigName = "VR Player (XR Origin)";
        public const string GateName = "VR Launch Gate";

        static InputActionProperty Action(string name, string binding, string control)
        {
            return new InputActionProperty(new InputAction(name, InputActionType.Value, binding, expectedControlType: control));
        }

        static void Tracked(GameObject go, string device)
        {
            var tpd = go.GetComponent<TrackedPoseDriver>();
            if (tpd == null) tpd = go.AddComponent<TrackedPoseDriver>();
            tpd.trackingType = TrackedPoseDriver.TrackingType.RotationAndPosition;
            tpd.updateType = TrackedPoseDriver.UpdateType.UpdateAndBeforeRender;
            bool hmd = device == "HMD";
            tpd.positionInput = Action(go.name + " Position", hmd ? "<XRHMD>/centerEyePosition" : "<XRController>{" + device + "}/devicePosition", "Vector3");
            tpd.rotationInput = Action(go.name + " Rotation", hmd ? "<XRHMD>/centerEyeRotation" : "<XRController>{" + device + "}/deviceRotation", "Quaternion");
            tpd.trackingStateInput = Action(go.name + " Tracking State", hmd ? "<XRHMD>/trackingState" : "<XRController>{" + device + "}/trackingState", "Integer");
        }

        static GameObject Part(PrimitiveType type, Transform parent, Vector3 pos, Vector3 euler, Vector3 scale, Color color)
        {
            var g = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos; g.transform.localEulerAngles = euler; g.transform.localScale = scale;
            var r = g.GetComponent<Renderer>();
            var mat = new Material(r.sharedMaterial) { color = color };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            string folder = "Assets/Game_Assets/VRLaunch/Materials";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/Game_Assets/VRLaunch", "Materials");
            string path = folder + "/VrLaunch_" + ColorUtility.ToHtmlStringRGB(color) + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing == null) { AssetDatabase.CreateAsset(mat, path); existing = mat; }
            r.sharedMaterial = existing;
            return g;
        }

        static void ControllerModel(Transform c, bool left)
        {
            var dark = new Color(0.12f, 0.13f, 0.16f);
            var ring = left ? new Color(0.3f, 0.6f, 1f) : new Color(1f, 0.45f, 0.25f);
            Part(PrimitiveType.Capsule, c, new Vector3(0f, -0.03f, -0.02f), new Vector3(60f, 0f, 0f), new Vector3(0.035f, 0.06f, 0.035f), dark).name = "Handle";
            Part(PrimitiveType.Cylinder, c, new Vector3(0f, 0.01f, 0.03f), new Vector3(70f, 0f, 0f), new Vector3(0.08f, 0.006f, 0.08f), ring).name = "TrackingRing";
            Part(PrimitiveType.Sphere, c, new Vector3(0f, 0.022f, 0.0f), Vector3.zero, Vector3.one * 0.018f, dark).name = "Thumbstick";
        }

        /// <summary>Direction_Origin had only a plain camera. Wraps it in an XR Origin with tracked head and controllers.</summary>
        public static string SetupDirectionOrigin()
        {
            var scene = EditorSceneManager.OpenScene(DirectionOrigin, OpenSceneMode.Single);
            if (scene.GetRootGameObjects().Any(g => g.name == RigName)) return "Direction_Origin: rig already present";
            // It now holds a copy of the Number Line Playground, which brings its own XR Interaction Toolkit rig.
            if (scene.GetRootGameObjects().Any(g => g.GetComponentInChildren<XROrigin>(true) != null)) return "Direction_Origin: has its own XR Origin";
            var cam = scene.GetRootGameObjects().Select(g => g.GetComponent<Camera>()).FirstOrDefault(c => c != null);
            if (cam == null) return "Direction_Origin: no root camera found";
            var pos = cam.transform.position;
            var e = cam.transform.eulerAngles;
            float pitch = e.x > 180f ? e.x - 360f : e.x;
            const float eye = 1.6f;
            var rigGo = new GameObject(RigName);
            Undo.RegisterCreatedObjectUndo(rigGo, "VR rig");
            rigGo.transform.SetPositionAndRotation(new Vector3(pos.x, pos.y - eye, pos.z), Quaternion.Euler(0f, e.y, 0f));
            var offset = new GameObject("Camera Offset");
            offset.transform.SetParent(rigGo.transform, false);
            cam.transform.SetParent(offset.transform, false);
            cam.transform.localPosition = new Vector3(0f, eye, 0f);
            cam.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            cam.nearClipPlane = Mathf.Min(cam.nearClipPlane, 0.05f);
            Tracked(cam.gameObject, "HMD");
            var origin = rigGo.AddComponent<XROrigin>();
            origin.Camera = cam; origin.CameraFloorOffsetObject = offset;
            origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Floor; origin.CameraYOffset = 0f;
            foreach (var side in new[] { "Left", "Right" })
            {
                var c = new GameObject(side + " Controller");
                c.transform.SetParent(offset.transform, false);
                c.transform.localPosition = new Vector3(side == "Left" ? -0.2f : 0.2f, 1.1f, 0.3f);
                Tracked(c, side + "Hand");
                ControllerModel(c.transform, side == "Left");
            }
            var rig = rigGo.AddComponent<VrBasicRig>();
            rig.origin = rigGo.transform; rig.head = cam; rig.eyeHeight = eye; rig.startPitch = pitch;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return "Direction_Origin: XR rig added at " + rigGo.transform.position.ToString("F2") + " (eye " + pos.ToString("F2") + ", pitch " + pitch.ToString("F1") + ")";
        }

        /// <summary>Distance_Time_Graph kept the XR Device Simulator always on; it removes the real headset. Gate it.</summary>
        public static string SetupDistanceTimeGraph()
        {
            var scene = EditorSceneManager.OpenScene(DistanceTimeGraph, OpenSceneMode.Single);
            var sim = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MonoBehaviour>(true))
                .FirstOrDefault(m => m != null && m.GetType().Name == "XRDeviceSimulator");
            if (sim == null) return "Distance_Time_Graph: no XR Device Simulator found";
            var gate = Object.FindAnyObjectByType<VrSimulatorGate>(FindObjectsInactive.Include);
            if (gate == null)
            {
                var g = new GameObject(GateName);
                Undo.RegisterCreatedObjectUndo(g, "VR gate");
                gate = g.AddComponent<VrSimulatorGate>();
            }
            gate.simulator = sim.gameObject;
            sim.gameObject.SetActive(false);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return "Distance_Time_Graph: simulator '" + sim.gameObject.name + "' saved inactive and gated";
        }

        [MenuItem("Tools/Teaching & Learning/VR Launch/Apply Scene Fixes")]
        public static void Apply()
        {
            Debug.Log("[VR Launch] " + SetupDirectionOrigin());
            Debug.Log("[VR Launch] " + SetupDistanceTimeGraph());
        }

        public static void BatchApply()
        {
            bool ok = true;
            try { Apply(); } catch (System.Exception ex) { Debug.LogError("[VR Launch] " + ex); ok = false; }
            EditorApplication.Exit(ok ? 0 : 2);
        }
    }
}