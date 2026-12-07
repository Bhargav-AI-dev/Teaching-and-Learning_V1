using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace DistanceDisplacement.NumberSmash.Editor
{
    public static partial class NSSceneBuilder
    {
        static void BuildSystems(SceneRefs r)
        {
            var sys = r.systems;
            var managerGo = Child(sys, "NS Game Manager").gameObject;
            r.manager = managerGo.AddComponent<NSGameManager>();

            var locoGo = Child(sys, "NS Guided Locomotion").gameObject;
            r.locomotion = locoGo.AddComponent<NSGuidedLocomotion>();
            r.locomotion.xr = r.xr;
            r.locomotion.floorY = 0f;
            r.locomotion.speed = NSComfortOptions.DefaultSpeed;
            r.locomotion.followGuide = true;
            r.locomotion.xriMoveAction = FindXriLeftMove();
            r.vignette.locomotion = r.locomotion;

            // floor chevrons ahead of the player
            var guideGo = Child(sys, "NS Route Guide");
            r.routeGuide = guideGo.gameObject.AddComponent<NSRouteGuide>();
            r.routeGuide.locomotion = r.locomotion;
            r.routeGuide.chevrons = new Transform[3];
            for (int i = 0; i < 3; i++)
            {
                var c = MeshObject("Guide chevron " + i, guideGo, art.chevronMesh, art.chevron);
                c.transform.localScale = Vector3.one * 1.3f;
                c.SetActive(false);
                r.routeGuide.chevrons[i] = c.transform;
            }

            var shardsGo = Child(sys, "NS Shard Pool").gameObject;
            r.shards = shardsGo.AddComponent<NSShardPool>();
            r.shards.shardMesh = art.shardMesh;
            r.shards.shardMaterial = art.shard;
            r.shards.ringMesh = art.burstRingMesh;
            r.shards.ringMaterial = art.burstRing;

            var hapticsGo = Child(sys, "NS Haptics").gameObject;
            r.haptics = hapticsGo.AddComponent<NSHapticFeedback>();

            var audioGo = Child(sys, "NS Audio").gameObject;
            r.audio = audioGo.AddComponent<NSAudioBank>();
            var ui = audioGo.AddComponent<AudioSource>();
            ui.playOnAwake = false;
            ui.spatialBlend = 0f;
            r.audio.uiSource = ui;
            r.audio.spatialSources = new AudioSource[3];
            for (int i = 0; i < 3; i++)
            {
                var s = Child(audioGo.transform, "3D source " + i).gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.spatialBlend = 1f;
                s.minDistance = 1f;
                s.maxDistance = 25f;
                s.rolloffMode = AudioRolloffMode.Linear;
                r.audio.spatialSources[i] = s;
            }

            var comfortGo = Child(sys, "NS Comfort Options").gameObject;
            r.comfort = comfortGo.AddComponent<NSComfortOptions>();
            r.comfort.snapTurn = r.xr.snapTurn;
            r.comfort.vignetteView = r.vignette;
            r.comfort.locomotion = r.locomotion;
            r.comfort.hapticFeedback = r.haptics;
            r.comfort.audioBank = r.audio;
            r.comfort.leftSensor = r.leftSensor;
            r.comfort.rightSensor = r.rightSensor;
            r.comfort.moveSpeed = NSComfortOptions.DefaultSpeed;

            r.desktop = managerGo.AddComponent<NSDesktopControls>();
            r.desktop.xr = r.xr;
            r.desktop.manager = r.manager;
            r.desktop.locomotion = r.locomotion;

            r.leftSensor.manager = r.manager;
            r.rightSensor.manager = r.manager;
        }

        static void BuildEvidence(SceneRefs r)
        {
            var ev = r.evidence;

            // orange trail
            var trailGo = Child(ev, "Orange path (distance)").gameObject;
            r.trail = trailGo.AddComponent<NSTrailView>();
            var lineGo = new GameObject("Leg template");
            lineGo.transform.SetParent(trailGo.transform, false);
            lineGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var line = lineGo.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.alignment = LineAlignment.TransformZ;
            line.widthMultiplier = 0.12f;
            line.numCornerVertices = 2;
            line.numCapVertices = 2;
            line.sharedMaterial = art.trail;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.positionCount = 0;
            r.trail.lineTemplate = line;
            var chev = MeshObject("Chevron template", trailGo.transform, art.chevronMesh, art.trail);
            chev.transform.localScale = new Vector3(0.9f, 1f, 0.9f);
            r.trail.chevronTemplate = chev.transform;
            var tag = Text3D(trailGo.transform, "Leg length tag template", "15 m", Vector3.zero, new Vector2(1.6f, 0.5f), 4.5f, NSPalette.DistanceOrange);
            tag.fontSharedMaterial = art.fontOutlined;
            r.trail.countTagTemplate = tag;
            r.trail.viewer = r.eye.transform;

            // blue displacement arrow
            var dispGo = Child(ev, "Blue arrow (displacement)").gameObject;
            r.displacement = dispGo.AddComponent<NSDisplacementView>();
            r.displacement.shaft = MeshObject("Shaft", dispGo.transform, art.strip, art.arrow).transform;
            r.displacement.head = MeshObject("Head", dispGo.transform, art.arrowHead, art.arrow).transform;
            var dot = MeshObject("Zero dot", dispGo.transform, art.dotDisc, art.arrow);
            dot.SetActive(false);
            r.displacement.dot = dot.transform;
            r.displacement.label = Text3D(dispGo.transform, "Label", "", Vector3.zero, new Vector2(3.2f, 0.5f), 3.0f, NSPalette.DisplacementBlue);
            r.displacement.label.fontSharedMaterial = art.fontOutlined;
            r.displacement.viewer = r.eye.transform;
        }

        static void WireManager(SceneRefs r)
        {
            var m = r.manager;
            m.xr = r.xr;
            m.locomotion = r.locomotion;
            m.routeGuide = r.routeGuide;
            m.sensors = new[] { r.leftSensor, r.rightSensor };
            m.trail = r.trail;
            m.displacement = r.displacement;
            m.stations = r.stations;
            m.portal = r.portal;
            m.shards = r.shards;
            m.haptics = r.haptics;
            m.audioBank = r.audio;
            m.comfort = r.comfort;
            m.fade = r.fade;
            m.uiFollow = r.uiFollow;
            m.hud = r.hud;
            m.mission = r.mission;
            m.dialog = r.dialog;
            m.pauseMenu = r.pause;
            m.infoBoard = r.infoBoard;
            m.kiosk = r.kiosk;
            m.instructions = r.instructions;
            m.wrist = r.wrist;
            m.confetti = r.confetti;
            m.desktopControls = r.desktop;
            r.desktop.uiRoots = new[] { r.kiosk.root, r.uiFollow.transform, r.infoBoard.transform, r.instructions.transform };
            m.floorY = 0f;
            EditorUtility.SetDirty(m);
        }
    }
}
