using System;
using System.Linq;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Casters;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;
using UnityEngine.XR.Interaction.Toolkit.UI;
using Object = UnityEngine.Object;
using TrackedPoseDriver = UnityEngine.InputSystem.XR.TrackedPoseDriver;

namespace DistanceDisplacement.NumberSmash.Editor
{
    public static partial class NSSceneBuilder
    {
        const string RigPrefabFallback = "Assets/Samples/XR Interaction Toolkit/3.5.1/Starter Assets/Prefabs/XR Origin (XR Rig).prefab";
        const string SimulatorPrefabFallback = "Assets/Samples/XR Interaction Toolkit/3.5.1/XR Device Simulator/XR Device Simulator.prefab";

        static string FindSampleAsset(string search, string fileName, string fallback)
        {
            foreach (var guid in AssetDatabase.FindAssets(search))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                if (p.EndsWith("/" + fileName, StringComparison.Ordinal) && p.Contains("XR Interaction Toolkit")) return p;
            }
            return fallback;
        }

        /// <summary>
        /// XRI Starter Assets rig (same rig VRLaunch expects for Distance_And_Displacement): XRI Default Input Actions, aim-pose
        /// controllers with the Starter Assets models, near-far interactors whose rays select UI only. Continuous move, teleport,
        /// climb, grab-move, gravity and jump are disabled; snap turn stays on the right stick.
        /// </summary>
        static void BuildRig(SceneRefs r)
        {
            string rigPath = FindSampleAsset("\"XR Origin (XR Rig)\" t:Prefab", "XR Origin (XR Rig).prefab", RigPrefabFallback);
            var rigAsset = AssetDatabase.LoadAssetAtPath<GameObject>(rigPath);
            if (rigAsset == null) throw new InvalidOperationException("XR Interaction Toolkit Starter Assets rig not found: " + rigPath + ". Import the XRI 'Starter Assets' sample.");
            var rig = (GameObject)PrefabUtility.InstantiatePrefab(rigAsset, r.xrParent);
            PrefabUtility.UnpackPrefabInstance(rig, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            rig.name = "XR Origin (XR Rig)";
            rig.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 90f, 0f));
            Log("Rig from " + rigPath);

            var origin = rig.GetComponent<XROrigin>();
            if (origin == null) throw new InvalidOperationException("Rig prefab has no XROrigin.");
            origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Floor;
            origin.CameraYOffset = 1.6f;
            var eye = origin.Camera;
            eye.tag = "MainCamera";
            eye.nearClipPlane = 0.02f;
            eye.farClipPlane = 600f;
            eye.clearFlags = CameraClearFlags.Skybox;
            r.eye = eye;

            // ---- locomotion policy: guided track movement replaces continuous move and teleport
            foreach (var provider in rig.GetComponentsInChildren<LocomotionProvider>(true))
                provider.enabled = provider is SnapTurnProvider;
            var snap = rig.GetComponentInChildren<SnapTurnProvider>(true);
            if (snap != null)
            {
                snap.turnAmount = 45f;
                snap.enableTurnAround = false;
                if (snap.leftHandTurnInput != null) snap.leftHandTurnInput.inputSourceMode = XRInputValueReader.InputSourceMode.Unused;
                EditorUtility.SetDirty(snap);
            }
            foreach (var body in rig.GetComponentsInChildren<XRBodyTransformer>(true)) body.useCharacterControllerIfExists = false;
            var cc = rig.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            foreach (var t in rig.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name;
                if (n == "Move" || n == "Teleportation" || n == "Climb" || n == "Grab Move" || n == "Gravity" || n == "Jump") t.gameObject.SetActive(false);
                if (n.Contains("Teleport") && (t.GetComponent<XRRayInteractor>() != null || n.Contains("Interactor"))) t.gameObject.SetActive(false);
            }
            foreach (var ray in rig.GetComponentsInChildren<XRRayInteractor>(true))
                if (ray.name.Contains("Teleport")) ray.gameObject.SetActive(false);

            // Starter Assets input managers: never toggle teleport; left stick = guided movement, right stick = snap turn
            foreach (var mb in rig.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb == null || mb.GetType().Name != "ControllerInputActionManager") continue;
                bool left = IsLeft(mb.transform);
                var so = new SerializedObject(mb);
                SetRef(so, "m_TeleportInteractor", null);
                SetRef(so, "m_TeleportMode", null);
                SetRef(so, "m_TeleportModeCancel", null);
                SetBool(so, "m_SmoothMotionEnabled", left);
                SetBool(so, "m_SmoothTurnEnabled", false);
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // rays select world-space UI only; windows sit on the Ignore Raycast layer and are triggers
            foreach (var nf in rig.GetComponentsInChildren<NearFarInteractor>(true))
            {
                nf.enableUIInteraction = true;
                nf.enableFarCasting = true;
            }
            foreach (var caster in rig.GetComponentsInChildren<CurveInteractionCaster>(true))
            {
                caster.raycastMask = caster.raycastMask.value & ~(1 << GlassLayer);
                caster.raycastTriggerInteraction = QueryTriggerInteraction.Ignore;
            }
            foreach (var rayI in rig.GetComponentsInChildren<XRRayInteractor>(true))
            {
                rayI.raycastMask = rayI.raycastMask.value & ~(1 << GlassLayer);
                rayI.raycastTriggerInteraction = QueryTriggerInteraction.Ignore;
            }

            // ---- controllers and strike sensors
            var leftController = FindController(rig.transform, "Left Controller", "{LeftHand}");
            var rightController = FindController(rig.transform, "Right Controller", "{RightHand}");
            if (leftController == null || rightController == null) throw new InvalidOperationException("Could not find Left/Right Controller in the XRI rig.");
            r.leftSensor = AddSensor(leftController, rig.transform, true);
            r.rightSensor = AddSensor(rightController, rig.transform, false);

            // ---- head-locked comfort vignette and fade (local feature materials)
            var vignetteGo = MeshObject("NS Comfort vignette", eye.transform, art.quad, art.vignette);
            vignetteGo.transform.localPosition = new Vector3(0f, 0f, 0.12f);
            vignetteGo.transform.localScale = new Vector3(0.5f, 0.5f, 1f);
            var fadeGo = MeshObject("NS Fade", eye.transform, art.quad, art.fade);
            fadeGo.transform.localPosition = new Vector3(0f, 0f, 0.1f);
            fadeGo.transform.localScale = new Vector3(0.6f, 0.6f, 1f);
            vignetteGo.GetComponent<MeshRenderer>().enabled = false;
            fadeGo.GetComponent<MeshRenderer>().enabled = false;
            r.vignette = vignetteGo.AddComponent<NSComfortVignette>();
            r.vignette.quad = vignetteGo.GetComponent<MeshRenderer>();
            r.fade = fadeGo.AddComponent<NSFade>();
            r.fade.quad = fadeGo.GetComponent<MeshRenderer>();

            // ---- bootstrap, interaction manager, event system
            var bootGo = new GameObject("NS XR Bootstrap");
            bootGo.transform.SetParent(r.xrParent, false);
            r.xr = bootGo.AddComponent<NSXRBootstrap>();
            r.xr.origin = origin;
            r.xr.head = eye;
            r.xr.leftController = leftController;
            r.xr.rightController = rightController;
            r.xr.snapTurn = snap;

            var manager = new GameObject("XR Interaction Manager");
            manager.transform.SetParent(r.xrParent, false);
            manager.AddComponent<XRInteractionManager>();

            var events = new GameObject("EventSystem");
            events.transform.SetParent(r.xrParent, false);
            events.AddComponent<EventSystem>();
            events.AddComponent<XRUIInputModule>();

            AddSimulatorGate(r.xrParent);
        }

        static bool IsLeft(Transform t)
        {
            for (var p = t; p != null; p = p.parent)
            {
                if (p.name.Contains("Left")) return true;
                if (p.name.Contains("Right")) return false;
            }
            return false;
        }

        static void SetRef(SerializedObject so, string prop, Object value)
        {
            var p = so.FindProperty(prop);
            if (p != null && p.propertyType == SerializedPropertyType.ObjectReference) p.objectReferenceValue = value;
        }

        static void SetBool(SerializedObject so, string prop, bool value)
        {
            var p = so.FindProperty(prop);
            if (p != null && p.propertyType == SerializedPropertyType.Boolean) p.boolValue = value;
        }

        /// <summary>Named controller from the rig, else the shallowest tracked pose driver bound to that hand.</summary>
        static Transform FindController(Transform rig, string name, string hand)
        {
            foreach (var t in rig.GetComponentsInChildren<Transform>(true))
                if (t.name == name && t.GetComponent<TrackedPoseDriver>() != null) return t;
            Transform best = null;
            int bestDepth = int.MaxValue;
            foreach (var tpd in rig.GetComponentsInChildren<TrackedPoseDriver>(true))
            {
                var action = tpd.positionInput.action;
                if (action == null || !action.bindings.Any(b => b.path != null && b.path.Contains(hand))) continue;
                int depth = 0;
                for (var p = tpd.transform; p != null && p != rig; p = p.parent) depth++;
                if (depth < bestDepth) { best = tpd.transform; bestDepth = depth; }
            }
            return best;
        }

        static NSControllerStrikeSensor AddSensor(Transform controller, Transform rigRoot, bool left)
        {
            var go = new GameObject(left ? "NS Strike Sensor L" : "NS Strike Sensor R");
            go.transform.SetParent(controller, false);
            var sensor = go.AddComponent<NSControllerStrikeSensor>();
            sensor.isLeft = left;
            sensor.rigRoot = rigRoot;
            sensor.radius = 0.09f;
            sensor.tipOffset = 0.05f;
            sensor.gripExtension = 0f;   // punching: the fist itself is the impact volume
            sensor.glassMask = 1 << GlassLayer;
            sensor.poseDriver = controller.GetComponent<TrackedPoseDriver>();
            sensor.hapticPlayer = controller.GetComponent<HapticImpulsePlayer>();
            if (sensor.hapticPlayer == null) sensor.hapticPlayer = controller.GetComponentInParent<HapticImpulsePlayer>();
            var pad = (GameObject)PrefabUtility.InstantiatePrefab(left ? art.gloveLeftPrefab : art.gloveRightPrefab, go.transform);
            pad.name = left ? "NS Punch Fist L" : "NS Punch Fist R";   // avoid "glove"/"hand": VRLaunch hides such renderers
            pad.transform.localPosition = new Vector3(0f, 0f, sensor.tipOffset);
            sensor.padVisual = pad.transform;
            return sensor;
        }

        /// <summary>
        /// Optional desktop testing: the XRI Device Simulator saved inactive and gated by VRLaunch's VrSimulatorGate (enabled only when
        /// no headset is present). Added by reflection so this feature has no compile-time dependency on VRLaunch.
        /// </summary>
        static void AddSimulatorGate(Transform parent)
        {
            var gateType = TypeCache.GetTypesDerivedFrom<MonoBehaviour>().FirstOrDefault(t => t.FullName == "TeachingAndLearning.VRLaunch.VrSimulatorGate");
            string simPath = FindSampleAsset("\"XR Device Simulator\" t:Prefab", "XR Device Simulator.prefab", SimulatorPrefabFallback);
            var simAsset = AssetDatabase.LoadAssetAtPath<GameObject>(simPath);
            if (gateType == null || simAsset == null) { Log("XR Device Simulator gate skipped (VRLaunch gate or simulator prefab not found)."); return; }
            var sim = (GameObject)PrefabUtility.InstantiatePrefab(simAsset, parent);
            sim.name = "XR Device Simulator (desktop only)";
            sim.SetActive(false);
            var gateGo = new GameObject("XR Simulator Gate");
            gateGo.transform.SetParent(parent, false);
            var gate = gateGo.AddComponent(gateType);
            var so = new SerializedObject(gate);
            SetRef(so, "simulator", sim);
            so.ApplyModifiedPropertiesWithoutUndo();
            Log("XR Device Simulator added inactive behind VrSimulatorGate.");
        }

        /// <summary>The XRI Default Input Actions reference for the left-hand Move action (read alongside the local binding).</summary>
        static InputActionReference FindXriLeftMove()
        {
            foreach (var guid in AssetDatabase.FindAssets("\"XRI Default Input Actions\""))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                if (!p.EndsWith(".inputactions", StringComparison.Ordinal)) continue;
                foreach (var a in AssetDatabase.LoadAllAssetsAtPath(p))
                {
                    var reference = a as InputActionReference;
                    if (reference == null || reference.action == null || reference.action.actionMap == null) continue;
                    if (reference.action.actionMap.name == "XRI Left Locomotion" && reference.action.name == "Move") return reference;
                }
            }
            return null;
        }
    }
}
