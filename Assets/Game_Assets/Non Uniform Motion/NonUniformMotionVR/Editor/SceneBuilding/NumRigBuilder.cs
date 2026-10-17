using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.Rendering.Universal;
using K = TeachingAndLearning.NonUniformMotionVR.EditorTools.NumUIKit;
using MK = TeachingAndLearning.NonUniformMotionVR.EditorTools.NumMeshKit;
using ML = TeachingAndLearning.NonUniformMotionVR.EditorTools.NumMaterialLibraryBuilder;

namespace TeachingAndLearning.NonUniformMotionVR.EditorTools
{
    /// <summary>The red hero cart (GLB, body recoloured), cockpit (dashboard, handles, white low-poly gloves, velocity
    /// arrow), the seated XR Origin re-using the scene's Main Camera, tracked controllers, and the desktop fallback.</summary>
    public static class NumRigBuilder
    {
        public sealed class Cart
        {
            public Transform root, visual, seat, eye, leftHandle, rightHandle, dashboardRoot, arrowRoot;
            public NumDashboardPresenter dashboard;
            public Renderer[] arrowRenderers;
            public Transform[] gloves;
        }

        public sealed class Rig
        {
            public Transform origin, cameraOffset, left, right, desktopRig, lookPivot;
            public Camera head;
            public NumXRInteractionBinder xr;
            public NumDesktopInteractionDriver desktop;
            public Renderer vignette, fade;
            public Transform leftHandVisual, rightHandVisual;
        }

        public const float SeatZ = 0.95f;

        /// <summary>Instantiates the generated cart prefab centred under a clean parent whose +Z follows the path.</summary>
        public static Transform CartVisual(Transform parent, string name, bool hero)
        {
            var pal = ML.Materials();
            var holder = K.Node(name, parent, Vector3.zero).transform;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(NumEditorPaths.CartPrefab);
            if (prefab == null) { Debug.LogWarning("[Non-Uniform Motion] cart prefab missing (run 1 Import)"); return holder; }
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, holder);
            inst.transform.localPosition = Vector3.zero;
            var b = new Bounds(); bool first = true;
            foreach (var r in inst.GetComponentsInChildren<Renderer>(true)) { if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); }
            Vector3 c = holder.InverseTransformPoint(b.center);
            float bottom = holder.InverseTransformPoint(b.min).y;
            inst.transform.localPosition = new Vector3(-c.x, -bottom + 0.08f, -c.z);
            // the GLB cart keeps its own materials (exact asset)
            foreach (var r in inst.GetComponentsInChildren<MeshRenderer>(true))
            {
                r.shadowCastingMode = hero ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;
            }
            return holder;
        }

        static void Glove(Transform parent, bool left, Material skin, Material shade)
        {
            float m = left ? -1f : 1f;
            K.Place("Palm", parent, MK.Cube(), skin, new Vector3(0f, 0f, 0f), Quaternion.identity, new Vector3(0.09f, 0.035f, 0.1f));
            for (int i = 0; i < 4; i++)
            {
                float x = (-0.033f + i * 0.022f) * m;
                K.Place("Finger" + i, parent, MK.Cube(), skin, new Vector3(x, -0.02f, 0.075f), Quaternion.Euler(55f, 0f, 0f), new Vector3(0.019f, 0.022f, 0.07f));
                K.Place("Tip" + i, parent, MK.Cube(), skin, new Vector3(x, -0.06f, 0.095f), Quaternion.Euler(110f, 0f, 0f), new Vector3(0.018f, 0.02f, 0.035f));
            }
            K.Place("Thumb", parent, MK.Cube(), skin, new Vector3(0.05f * -m, -0.012f, 0.035f), Quaternion.Euler(30f, 40f * m, 0f), new Vector3(0.022f, 0.024f, 0.06f));
            K.Place("Cuff", parent, MK.Cube(), shade, new Vector3(0f, 0.004f, -0.075f), Quaternion.identity, new Vector3(0.1f, 0.05f, 0.06f));
            K.Place("Wrist", parent, MK.Cube(), skin, new Vector3(0f, 0.012f, -0.13f), Quaternion.Euler(-8f, 0f, 0f), new Vector3(0.085f, 0.06f, 0.07f));
        }

        public static Cart BuildCart(Transform coaster, NumMotionRecorder recorder, NumTrackSectionSensor sensor)
        {
            var pal = ML.Materials();
            var cart = new Cart();
            var root = K.Node("CartRoot", coaster, Vector3.zero).transform;
            cart.root = root;
            cart.visual = CartVisual(root, "CartVisual", true);
            cart.seat = K.Node("SeatAnchor", root, new Vector3(0f, NumCourseDesign.EyeAboveRail, SeatZ)).transform;
            cart.eye = cart.seat;

            // cockpit: dashboard bezel + screen
            var dash = K.Node("DashboardCanvas", root, new Vector3(0f, 0.8f, SeatZ + 0.98f), Quaternion.Euler(-36f, 0f, 0f)).transform;
            cart.dashboardRoot = dash;
            dash.localScale = Vector3.one * 1.25f;
            K.Place("Housing", dash, MK.RoundedPanel(0.66f, 0.36f, 0.16f, 0.05f), pal.handle, new Vector3(0, -0.01f, 0.07f), Quaternion.identity, Vector3.one, false);
            K.Place("Bezel", dash, MK.RoundedPanel(0.56f, 0.3f, 0.06f, 0.04f), pal.dashboard, new Vector3(0, 0, -0.01f), Quaternion.identity, Vector3.one);
            K.Place("Screen", dash, MK.RoundedPanel(0.48f, 0.23f, 0.02f, 0.025f), pal.screen, new Vector3(0, 0, -0.04f), Quaternion.identity, Vector3.one);
            var dp = dash.gameObject.AddComponent<NumDashboardPresenter>();
            dp.recorder = recorder;
            dp.sensor = sensor;
            K.Text(dash, "Label", "CURRENT SPEED", new Vector3(-0.03f, 0.075f, -0.055f), new Vector2(0.4f, 0.05f), 0.034f, K.Cyan, TMPro.TextAlignmentOptions.Center, TMPro.FontStyles.Bold, false, false);
            dp.speedText = K.Text(dash, "Speed", "0.0 m/s", new Vector3(-0.03f, 0.0f, -0.055f), new Vector2(0.4f, 0.1f), 0.085f, ML.Hex(0xE6F7FF), TMPro.TextAlignmentOptions.Center, TMPro.FontStyles.Bold, true, false);
            dp.accelerationText = K.Text(dash, "Acceleration", "a = 0.00 m/s\u00B2", new Vector3(-0.03f, -0.065f, -0.055f), new Vector2(0.4f, 0.04f), 0.025f, K.Cyan, TMPro.TextAlignmentOptions.Center, TMPro.FontStyles.Normal, false, false);
            dp.sectionText = K.Text(dash, "Section", "", new Vector3(-0.03f, -0.097f, -0.055f), new Vector2(0.42f, 0.03f), 0.018f, Color.white, TMPro.TextAlignmentOptions.Center, TMPro.FontStyles.Normal, false, false);
            var compass = K.Node("Compass", dash, new Vector3(0.205f, 0.0f, -0.05f)).transform;
            K.Place("Dial", compass, MK.Disc(20), ML.UIColor(ML.Hex(0x1C2C48)), Vector3.zero, Quaternion.identity, Vector3.one * 0.075f);
            K.Text(compass, "N", "N", new Vector3(0f, 0.03f, -0.004f), new Vector2(0.02f, 0.02f), 0.014f, Color.white, TMPro.TextAlignmentOptions.Center, TMPro.FontStyles.Bold, false, false);
            var needle = K.Node("Needle", compass, new Vector3(0f, 0f, -0.006f)).transform;
            K.Place("Arrow", needle, MK.FlatArrow(), ML.UIColor(ML.Hex(0x39E26A)), new Vector3(0f, -0.022f, 0f), Quaternion.Euler(-90f, 0f, 0f), new Vector3(0.05f, 1f, 0.05f));
            dp.compassNeedle = needle;
            K.Text(compass, "Caption", "velocity\ndirection", new Vector3(0f, -0.06f, -0.004f), new Vector2(0.08f, 0.03f), 0.01f, K.Cyan, TMPro.TextAlignmentOptions.Center, TMPro.FontStyles.Normal, false, false);
            dp.graphToggle = K.Button(dash, "GraphToggle", "GRAPH (G)", new Vector3(0f, -0.2f, -0.02f), new Vector2(0.17f, 0.05f), K.Blue, 0.022f);
            cart.dashboard = dp;

            // red cowl around the cockpit (reference: red cart nose with a dark dashboard in the middle)
            var cowl = K.Node("Cowl", root, Vector3.zero).transform;
            K.Place("CowlLeft", cowl, MK.RoundedPanel(0.34f, 0.9f, 0.2f, 0.08f), pal.dashboard, new Vector3(-0.52f, 0.72f, SeatZ + 0.8f), Quaternion.Euler(90f, 0f, 0f), Vector3.one, false);
            K.Place("CowlRight", cowl, MK.RoundedPanel(0.34f, 0.9f, 0.2f, 0.08f), pal.dashboard, new Vector3(0.52f, 0.72f, SeatZ + 0.8f), Quaternion.Euler(90f, 0f, 0f), Vector3.one, false);
            K.Place("CowlFront", cowl, MK.RoundedPanel(1.3f, 0.3f, 0.24f, 0.1f), pal.dashboard, new Vector3(0f, 0.68f, SeatZ + 1.3f), Quaternion.Euler(70f, 0f, 0f), Vector3.one, false);
            K.Place("CowlFloor", cowl, MK.Cube(), pal.dashboard, new Vector3(0f, 0.5f, SeatZ + 0.6f), Quaternion.identity, new Vector3(0.66f, 0.06f, 0.9f), false);

            // safety handles (dark U bars) with resting gloves
            Transform Handle(string n, float x)
            {
                var h = K.Node(n, root, new Vector3(x, 0.88f, SeatZ + 0.72f)).transform;
                K.Place("PostL", h, MK.Cube(), pal.handle, new Vector3(-0.07f, -0.07f, 0f), Quaternion.identity, new Vector3(0.045f, 0.2f, 0.06f));
                K.Place("PostR", h, MK.Cube(), pal.handle, new Vector3(0.07f, -0.07f, 0f), Quaternion.identity, new Vector3(0.045f, 0.2f, 0.06f));
                K.Place("Grip", h, MK.Cube(), pal.handle, new Vector3(0f, 0.04f, 0f), Quaternion.identity, new Vector3(0.19f, 0.06f, 0.07f));
                var col = h.gameObject.AddComponent<BoxCollider>();
                col.size = new Vector3(0.22f, 0.25f, 0.1f); col.isTrigger = true;
                return h;
            }
            cart.leftHandle = Handle("LeftSafetyHandle", -0.44f);
            cart.rightHandle = Handle("RightSafetyHandle", 0.44f);
            cart.gloves = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                var h = i == 0 ? cart.leftHandle : cart.rightHandle;
                var g = K.Node(i == 0 ? "GloveOnHandleL" : "GloveOnHandleR", h, new Vector3(0f, 0.085f, -0.02f), Quaternion.Euler(18f, 0f, 0f)).transform;
                g.localScale = Vector3.one * 1.0f;
                Glove(g, i == 0, pal.glove, pal.gloveShade);
                cart.gloves[i] = g;
            }

            // velocity arrow ahead of the cart
            var arrowRoot = K.Node("DirectionArrow", root, new Vector3(0f, 0.55f, 3.2f)).transform;
            var shaft = K.Place("ArrowMesh", arrowRoot, MK.SolidArrow(), pal.arrow, Vector3.zero, Quaternion.identity, new Vector3(0.9f, 0.9f, 1f));
            var mar = root.gameObject.AddComponent<NumMotionArrowRenderer>();
            mar.recorder = recorder;
            mar.arrow = arrowRoot;
            mar.arrowRenderers = new Renderer[] { shaft };
            cart.arrowRoot = arrowRoot;
            cart.arrowRenderers = mar.arrowRenderers;
            var trigger = root.gameObject.AddComponent<BoxCollider>();
            trigger.isTrigger = true; trigger.center = new Vector3(0f, 0.6f, 0f); trigger.size = new Vector3(1.2f, 1.2f, 3.1f);
            return cart;
        }

        static InputActionProperty Action(string name, string binding, string control)
        {
            return new InputActionProperty(new InputAction(name, InputActionType.Value, binding, expectedControlType: control));
        }

        static TrackedPoseDriver Tracked(GameObject go, string device)
        {
            var tpd = go.GetComponent<TrackedPoseDriver>() ?? go.AddComponent<TrackedPoseDriver>();
            tpd.trackingType = TrackedPoseDriver.TrackingType.RotationAndPosition;
            tpd.updateType = TrackedPoseDriver.UpdateType.UpdateAndBeforeRender;
            bool hmd = device == "HMD";
            tpd.positionInput = Action(go.name + " Position", hmd ? "<XRHMD>/centerEyePosition" : "<XRController>{" + device + "}/devicePosition", "Vector3");
            tpd.rotationInput = Action(go.name + " Rotation", hmd ? "<XRHMD>/centerEyeRotation" : "<XRController>{" + device + "}/deviceRotation", "Quaternion");
            tpd.trackingStateInput = Action(go.name + " Tracking State", hmd ? "<XRHMD>/trackingState" : "<XRController>{" + device + "}/trackingState", "Integer");
            return tpd;
        }

        public static Rig BuildRig(Transform player, GameObject existingCamera)
        {
            var pal = ML.Materials();
            var rig = new Rig();
            var origin = K.Node("XR Origin", player, Vector3.zero);
            var offset = K.Node("Camera Offset", origin.transform, Vector3.zero);
            var lookPivot = K.Node("Look Pivot (desktop)", offset.transform, Vector3.zero);
            var camGo = existingCamera != null ? existingCamera : new GameObject("Main Camera");
            camGo.name = "Main Camera";
            for (int i = camGo.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(camGo.transform.GetChild(i).gameObject);
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(lookPivot.transform, false);
            camGo.transform.localPosition = Vector3.zero;
            camGo.transform.localRotation = Quaternion.identity;
            var cam = camGo.GetComponent<Camera>() ?? camGo.AddComponent<Camera>();
            if (camGo.GetComponent<AudioListener>() == null) camGo.AddComponent<AudioListener>();
            cam.nearClipPlane = 0.03f;
            cam.farClipPlane = 900f;
            cam.fieldOfView = NumCourseDesign.DesignFov;
            cam.clearFlags = CameraClearFlags.Skybox;
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = false;
            data.antialiasing = AntialiasingMode.None;
            Tracked(camGo, "HMD");
            var xrOrigin = origin.AddComponent<Unity.XR.CoreUtils.XROrigin>();
            xrOrigin.Camera = cam;
            xrOrigin.CameraFloorOffsetObject = offset;
            xrOrigin.RequestedTrackingOriginMode = Unity.XR.CoreUtils.XROrigin.TrackingOriginMode.Device;
            xrOrigin.CameraYOffset = 0f;
            rig.origin = origin.transform;
            rig.cameraOffset = offset.transform;
            rig.lookPivot = lookPivot.transform;
            rig.head = cam;

            // comfort overlays on the camera: dynamic vignette ring and full fade sphere
            var vig = K.Place("ComfortVignette", camGo.transform, MK.Ring(0.55f, 40), pal.vignette, new Vector3(0, 0, 0.2f), Quaternion.identity, Vector3.one * 0.62f);
            var fade = K.Place("FadeSphere", camGo.transform, MK.Sphere(), pal.fade, Vector3.zero, Quaternion.identity, Vector3.one * 0.5f);
            fade.GetComponent<MeshFilter>().sharedMesh = InvertedSphere();
            vig.enabled = false; fade.enabled = false;
            rig.vignette = vig; rig.fade = fade;

            var left = K.Node("Left Controller", origin.transform, new Vector3(-0.22f, -0.45f, 0.35f));
            var right = K.Node("Right Controller", origin.transform, new Vector3(0.22f, -0.45f, 0.35f));
            Tracked(left, "LeftHand");
            Tracked(right, "RightHand");
            var lv = K.Node("Hand", left.transform, Vector3.zero).transform; Glove(lv, true, pal.glove, pal.gloveShade);
            var rv = K.Node("Hand", right.transform, Vector3.zero).transform; Glove(rv, false, pal.glove, pal.gloveShade);
            var rayGo = K.Node("PointerRay", origin.transform, Vector3.zero);
            var ray = rayGo.AddComponent<LineRenderer>();
            ray.positionCount = 2; ray.useWorldSpace = true; ray.widthMultiplier = 0.006f;
            ray.sharedMaterial = pal.ray;
            ray.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var hit = K.Place("RayHit", origin.transform, MK.Sphere(), ML.UIColor(Color.white), Vector3.zero, Quaternion.identity, Vector3.one * 0.02f);
            hit.gameObject.SetActive(false);
            var xr = origin.AddComponent<NumXRInteractionBinder>();
            xr.leftController = left.transform;
            xr.rightController = right.transform;
            xr.rayLine = ray;
            xr.rayHitMarker = hit.transform;
            xr.xrVisuals = new[] { lv.gameObject, rv.gameObject, rayGo };
            lv.gameObject.SetActive(false); rv.gameObject.SetActive(false); rayGo.SetActive(false);
            rig.left = left.transform; rig.right = right.transform; rig.xr = xr;
            rig.leftHandVisual = lv; rig.rightHandVisual = rv;

            var desktopGo = K.Node("Desktop Preview Rig", player, Vector3.zero);
            var desktop = desktopGo.AddComponent<NumDesktopInteractionDriver>();
            desktop.viewCamera = cam;
            desktop.lookPivot = lookPivot.transform;
            desktop.startPitch = NumCourseDesign.DesignPitch;
            rig.desktop = desktop;
            rig.desktopRig = desktopGo.transform;
            return rig;
        }

        static Mesh InvertedSphere()
        {
            var c = MK.Cached("NUM_InvertedSphere"); if (c != null) return c;
            var src = MK.Sphere();
            var m = Object.Instantiate(src);
            var t = m.triangles;
            for (int i = 0; i < t.Length; i += 3) { int x = t[i + 1]; t[i + 1] = t[i + 2]; t[i + 2] = x; }
            m.triangles = t;
            var n = m.normals; for (int i = 0; i < n.Length; i++) n[i] = -n[i]; m.normals = n;
            return MK.Store(m, "NUM_InvertedSphere");
        }
    }
}