using System;
using System.IO;
using System.Linq;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Casters;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Management;

namespace DistanceDisplacement.Editor
{
    public static partial class DDSceneBuilder
    {
        const string RigPrefabPath = "Assets/Samples/XR Interaction Toolkit/3.5.1/Starter Assets/Prefabs/XR Origin (XR Rig).prefab";

        static DDGameManager BuildGameplay(Transform gameplay, PathBundle paths)
        {
            var game = gameplay.gameObject.AddComponent<DDGameManager>();
            game.score = gameplay.gameObject.AddComponent<DDScoreManager>();
            game.levelManager = gameplay.gameObject.AddComponent<DDLevelManager>();
            game.pathSet = paths.set;
            game.markerSets = paths.spawners.ToArray();
            game.odometer = gameplay.gameObject.AddComponent<OdometerTracker>();
            game.displacement = gameplay.gameObject.AddComponent<DisplacementTracker>();

            var arrowGo = new GameObject("Displacement arrow (blue)", typeof(MeshFilter), typeof(MeshRenderer));
            arrowGo.transform.SetParent(gameplay, false);
            var arrowMat = Mat("Materials/Markers/M_DisplacementArrow", new Color(0.3f, 0.55f, 1f), 0.4f, emission: Blue * 1.2f);
            arrowGo.GetComponent<MeshRenderer>().sharedMaterial = arrowMat;
            arrowGo.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            var arrow = arrowGo.AddComponent<DisplacementArrow>();
            arrow.tracker = game.displacement;
            arrow.label = Text(arrowGo.transform, "Length label", "0 m", Vector3.zero, new Vector2(2.4f, 0.6f), 3.2f, new Color(0.55f, 0.75f, 1f));
            arrow.label.outlineWidth = 0.18f;
            arrow.label.outlineColor = new Color32(10, 20, 50, 255);
            var dot = MeshObject("Zero dot", arrowGo.transform, SaveMesh(DDMeshTools.Disc("Dot", 0.22f, 20, true), Gen("Arrow_Dot")), arrowMat, false, false);
            arrow.dot = dot.transform;
            game.arrow = arrow;
            arrow.label.gameObject.SetActive(false); dot.SetActive(false);

            var trailGo = new GameObject("Walked trail (orange)", typeof(LineRenderer));
            trailGo.transform.SetParent(gameplay, false);
            var line = trailGo.GetComponent<LineRenderer>();
            line.widthMultiplier = 0.22f;
            line.alignment = LineAlignment.TransformZ;
            trailGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            line.numCornerVertices = 3; line.numCapVertices = 3;
            line.sharedMaterial = Mat("Materials/Markers/M_Trail", new Color(1f, 0.6f, 0.15f), 0.2f, emission: new Color(1f, 0.5f, 0.1f) * 1.6f, doubleSided: true);
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.positionCount = 0;
            game.trail = trailGo.AddComponent<TrailRecorder>();

            game.guide = gameplay.gameObject.AddComponent<PathFollowGuide>();
            game.routes = gameplay.gameObject.AddComponent<RoutePrediction>();
            game.routes.paths = new[] { paths.a, paths.b, paths.c };
            game.routes.colors = DDGameManager.RouteColors;

            var audio = gameplay.gameObject.AddComponent<AudioSource>();
            audio.playOnAwake = false; audio.spatialBlend = 0f;
            game.feedback = gameplay.gameObject.AddComponent<FeedbackPresenter>();
            game.feedback.source = audio;
            game.feedback.correctClip = DDAssetPrep.Clip("correct");
            game.feedback.wrongClip = DDAssetPrep.Clip("wrong");
            game.feedback.chimeClip = DDAssetPrep.Clip("marker_chime");
            game.feedback.selectClip = DDAssetPrep.Clip("select");
            game.feedback.footDirt = DDAssetPrep.Clip("footstep_dirt");
            game.feedback.footStone = DDAssetPrep.Clip("footstep_stone");
            game.feedback.footWood = DDAssetPrep.Clip("footstep_wood");
            var wind = new GameObject("Wind ambience").AddComponent<AudioSource>();
            wind.transform.SetParent(gameplay, false);
            wind.clip = DDAssetPrep.Clip("wind"); wind.loop = true; wind.playOnAwake = true; wind.volume = 0.18f; wind.spatialBlend = 0f;

            game.miniViewFrom = new[] { new Vector3(0f, 9f, -9f), new Vector3(-34f, 10f, -9.5f), new Vector3(52f, 10f, 10f) };
            game.miniViewAt = new[] { new Vector3(0f, 0f, 9f), new Vector3(-34f, 0f, 2.2f), new Vector3(40f, 0f, 10f) };
            game.resultPanelPosition = S3 + new Vector3(0f, 1.75f, -3.4f);
            game.resultPanelYaw = 180f;
            game.finalPanelPosition = S3 + new Vector3(0f, 1.75f, -3.4f);
            game.finalPanelYaw = 180f;
            return game;
        }

        static void BuildRig(Transform root, DDGameManager game)
        {
            var rigAsset = AssetDatabase.LoadAssetAtPath<GameObject>(RigPrefabPath);
            if (rigAsset == null) throw new FileNotFoundException("XR Interaction Toolkit Starter Assets rig is required.", RigPrefabPath);
            var rig = (GameObject)PrefabUtility.InstantiatePrefab(rigAsset, root);
            rig.name = "XR Origin - VR player (room-scale + thumbstick)";
            rig.transform.SetPositionAndRotation(Eye1, Quaternion.identity);
            var origin = rig.GetComponent<XROrigin>();
            origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Floor;
            origin.CameraYOffset = 1.6f;
            origin.CameraFloorOffsetObject.transform.localPosition = Vector3.up * 1.6f;
            var eye = origin.Camera;
            eye.tag = "MainCamera";
            eye.fieldOfView = 72f;
            eye.nearClipPlane = 0.03f;
            eye.farClipPlane = 700f;
            eye.clearFlags = CameraClearFlags.Skybox;
            eye.stereoTargetEye = StereoTargetEyeMask.Both;
            eye.cullingMask = ~(1 << MiniOnlyLayer);
            eye.transform.localRotation = Quaternion.Euler(12f, 0f, 0f);
            var data = eye.GetComponent<UniversalAdditionalCameraData>();
            if (data == null) data = eye.gameObject.AddComponent<UniversalAdditionalCameraData>();
            data.allowXRRendering = true;
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; data.antialiasingQuality = AntialiasingQuality.High;

            foreach (var behaviour in rig.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (behaviour == null) continue;
                string type = behaviour.GetType().Name;
                // No teleport (it would break the distance count) and no XRI move/turn: DDLocomotion does both.
                if (type.Contains("MoveProvider") || type.Contains("TurnProvider") || type.Contains("TeleportationProvider") || type.Contains("GravityProvider") || type.Contains("ClimbProvider") || type.Contains("GrabMoveProvider") || type.Contains("JumpProvider"))
                    behaviour.enabled = false;
            }
            foreach (var ray in rig.GetComponentsInChildren<XRRayInteractor>(true))
            {
                if (ray.gameObject.name.Contains("Teleport")) ray.gameObject.SetActive(false);
                else { ray.maxRaycastDistance = 60f; ray.enableUIInteraction = false; }
            }
            foreach (var interactor in rig.GetComponentsInChildren<NearFarInteractor>(true))
            {
                interactor.enableFarCasting = true;
                interactor.enableUIInteraction = false;
                bool left = interactor.GetComponentsInParent<Transform>(true).Any(t => t.name == "Left Controller");
                string hand = left ? "LeftHand" : "RightHand";
                var select = new InputAction("DD " + hand + " Select", InputActionType.Button);
                select.AddBinding("<XRController>{" + hand + "}/triggerPressed");
                select.AddBinding("<XRController>{" + hand + "}/gripPressed");
                var value = new InputAction("DD " + hand + " Select Value", InputActionType.Value);
                value.AddBinding("<XRController>{" + hand + "}/trigger");
                value.AddBinding("<XRController>{" + hand + "}/grip");
                interactor.selectInput.inputSourceMode = XRInputButtonReader.InputSourceMode.InputAction;
                interactor.selectInput.inputActionPerformed = select;
                interactor.selectInput.inputActionValue = value;
            }
            foreach (var caster in rig.GetComponentsInChildren<CurveInteractionCaster>(true)) caster.castDistance = 60f;
            foreach (var t in rig.GetComponentsInChildren<Transform>(true))
                if (t.name.Contains("Teleport") && t.GetComponent<XRRayInteractor>() == null && t.name.Contains("Interactor")) t.gameObject.SetActive(false);

            var setup = rig.AddComponent<DDXRRigSetup>();
            setup.origin = origin;
            setup.eye = eye;
            setup.fallbackManager = DesktopXRManager();
            var desktop = rig.AddComponent<DesktopFallbackRig>();
            desktop.eye = eye;
            desktop.cameraOffset = origin.CameraFloorOffsetObject.transform;
            desktop.game = game;
            desktop.startPitch = 12f;
            foreach (var child in rig.GetComponentsInChildren<Transform>(true))
                if (child.name == "Left Controller" || child.name == "Right Controller") desktop.controllerRoots.Add(child.gameObject);
            var locomotion = rig.AddComponent<DDLocomotion>();
            locomotion.origin = origin;
            locomotion.head = eye.transform;

            // Head-locked quads: comfort vignette, answer flash, level fade.
            var quad = SaveMesh(DDMeshTools.Quad("HeadQuad", 1f, 1f), Gen("UI_HeadQuad"));
            var vignette = MeshObject("Comfort vignette", eye.transform, quad, Mat("Materials/UI/M_Vignette", new Color(0f, 0f, 0f, 0f), unlit: true, transparent: true, doubleSided: true, queue: 4000), false, false);
            vignette.transform.localPosition = new Vector3(0f, 0f, 0.09f); vignette.transform.localScale = new Vector3(0.42f, 0.42f, 1f);
            locomotion.vignette = vignette.AddComponent<ComfortVignette>();
            var flash = MeshObject("Answer flash", eye.transform, quad, Mat("Materials/UI/M_Flash", new Color(0f, 1f, 0f, 0f), unlit: true, transparent: true, doubleSided: true, queue: 4001), false, false);
            flash.transform.localPosition = new Vector3(0f, 0f, 0.085f); flash.transform.localScale = new Vector3(0.5f, 0.5f, 1f);
            var fade = MeshObject("Level fade", eye.transform, quad, Mat("Materials/UI/M_Fade", new Color(0f, 0f, 0f, 0f), unlit: true, transparent: true, doubleSided: true, queue: 4002), false, false);
            fade.transform.localPosition = new Vector3(0f, 0f, 0.08f); fade.transform.localScale = new Vector3(0.6f, 0.6f, 1f);
            foreach (var q in new[] { vignette, flash, fade })
            {
                var mr = q.GetComponent<MeshRenderer>();
                mr.sharedMaterial.SetFloat("_ZTest", (float)CompareFunction.Always);
                mr.enabled = false;
            }

            game.rig = setup;
            game.head = eye.transform;
            game.desktop = desktop;
            game.locomotion = locomotion;
            game.feedback.flash = flash.GetComponent<MeshRenderer>();
            game.levelManager.rig = setup;
            game.levelManager.head = eye.transform;
            game.levelManager.fade = fade.AddComponent<DDScreenFade>();
            game.odometer.head = eye.transform;
            game.displacement.head = eye.transform;
            game.trail.head = eye.transform;
            game.arrow.viewer = eye.transform;
            game.guide.rig = rig.transform;
            game.guide.head = eye.transform;
            game.guide.odometer = game.odometer;
            game.routes.head = eye.transform;
            if (UnityEngine.Object.FindAnyObjectByType<XRInteractionManager>() == null)
                new GameObject("XR Interaction Manager", typeof(XRInteractionManager)).transform.SetParent(root, false);
        }

        static XRManagerSettings DesktopXRManager()
        {
            var settings = UnityEditor.XR.Management.XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Standalone);
            if (settings == null || settings.Manager == null) { Log("WARNING: no Standalone XR manager settings; desktop mode only."); return null; }
            return settings.Manager;
        }
    }
}



