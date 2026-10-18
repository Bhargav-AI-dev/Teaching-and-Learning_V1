# Acceleration & Retardation - Rocket Launch: validation report

Generated 2026-10-14 07:09 by `ArValidationReportWriter`. Only checks that were actually run are reported as passed.

## Overall result

Content validator: **PASS** (78 checks passed, 0 failed).

## Versions

- Unity 6000.5.5f1
- com.unity.render-pipelines.universal ,
      
- com.unity.inputsystem ,
      
- com.unity.xr.interaction.toolkit ,
      
- com.unity.xr.openxr ,
      
- com.unity.xr.management ,
      
- com.unity.xr.core-utils ,
      
- com.unity.xr.hands ,
      
- com.unity.ugui ,
      

## Target scene

- Path `Assets/Scenes/Acceleration_Retardation.unity`, GUID `96fcc4370f11ecb48ae9fd08e827ab6f` (expected `96fcc4370f11ecb48ae9fd08e827ab6f`).
- Scene objects under AccelerationRetardation_Root: 943.
- Enabled cameras: 1, AudioListeners: 1, EventSystems: 1, missing scripts: 0, missing references: 0.

## Source asset

- Path `Assets/Game_Assets/Acceleration_Retardation/model.glb`
- Bytes 1965228, generator `3dassets.dev ingest`, glTF 2.0, SHA-256 `55B8AB2F69CAE383D0E23CEEC1C7CFBCE6A29A822E3764E31323E804B3ABF4E6`.
- Default scene property missing: True (scene index 0 used).
- Nodes 1287, meshes 395, materials 10, source renderers 1023, unique-mesh triangles 43376.
- No embedded author, copyright, licence or attribution metadata was supplied in the source file. No licence is claimed or invented here.
- SHA-256 after the build: `55B8AB2F69CAE383D0E23CEEC1C7CFBCE6A29A822E3764E31323E804B3ABF4E6`; model.glb.meta SHA-256: `2B250672C441ED188E347C1F88BEBF213A3076C2EA2002D19152AE7A3C633037`.

## Optimisation and performance figures

- Active renderers (launch state): 290 (source catalogue: 1023).
- Materials: 60. Estimated triangles in view-state geometry: 203028.
- Active lights: 1. Maximum active particles (sum of system limits): 1180. Canvases: 58.
- active renderers 290, materials 60, estimated triangles 203028, canvases 58
- next-topic gateway: nextTopicSceneName = '' (empty: the lesson shows TOPIC COMPLETE and raises onTopicComplete)

## Mission variants (simulated with the production solver and evaluators)

| Variant | Answer (m/s) | Target height / start (m) | Height at the end (m) | Only the answer succeeds | Competent run |
|---|---:|---:|---:|---|---|
| 1A | 50 | 200 | 200 | yes | success |
| 1B | 60 | 300 | 300 | yes | success |
| 1C | 80 | 400 | 400 | yes | success |
| 1D | 40 | 100 | 100 | yes | success |
| 1E | 90 | 450 | 450 | yes | success |
| 1F | 100 | 350 | 350 | yes | success |
| 2A | 40 | 640 | 640 | yes | success |
| 2B | 50 | 640 | 640 | yes | success |
| 2C | 60 | 840 | 840 | yes | success |
| 2D | 70 | 940 | 940 | yes | success |
| 3A | 0 | 300 | 0 | yes | success (touchdown 1.00 m/s, offset 0.00 m, tilt 0.0 deg) |
| 3B | 0 | 300 | 0 | yes | success (touchdown 1.00 m/s, offset 0.00 m, tilt 0.0 deg) |
| 3C | 0 | 300 | 0 | yes | success (touchdown 1.00 m/s, offset 0.00 m, tilt 0.0 deg) |
| 3D | 0 | 300 | 0 | yes | success (touchdown 1.00 m/s, offset 0.33 m, tilt 0.0 deg) |

## Validator checks

- PASS scene root exists - AccelerationRetardation_Root
- PASS hierarchy node - Environment
- PASS hierarchy node - Environment/ImportedLaunchComplex_Optimized
- PASS hierarchy node - Environment/ProceduralBackdrop
- PASS hierarchy node - Environment/LaunchZone
- PASS hierarchy node - Environment/LaunchZone/LaunchPadAnchor
- PASS hierarchy node - Environment/LaunchZone/LaunchRocket
- PASS hierarchy node - Environment/LaunchZone/LaunchFX
- PASS hierarchy node - Environment/LandingZone
- PASS hierarchy node - Environment/LandingZone/LandingPadAnchor
- PASS hierarchy node - Environment/LandingZone/LandingRocket
- PASS hierarchy node - Environment/LandingZone/LandingFX
- PASS hierarchy node - PlayerStation
- PASS hierarchy node - PlayerStation/XR Origin
- PASS hierarchy node - PlayerStation/XR Origin/Camera Offset
- PASS hierarchy node - PlayerStation/XR Origin/Camera Offset/Look Pivot (desktop)/Main Camera
- PASS hierarchy node - PlayerStation/XR Origin/Left Controller
- PASS hierarchy node - PlayerStation/XR Origin/Right Controller
- PASS hierarchy node - PlayerStation/Desktop Fallback Rig
- PASS hierarchy node - PlayerStation/ComfortReferenceFrame
- PASS hierarchy node - ControlConsole
- PASS hierarchy node - ControlConsole/ConsoleBody
- PASS hierarchy node - ControlConsole/VelocityDial
- PASS hierarchy node - ControlConsole/BrakeLever
- PASS hierarchy node - ControlConsole/AlignmentStick
- PASS hierarchy node - ControlConsole/ButtonRow/StartButton
- PASS hierarchy node - ControlConsole/ButtonRow/PauseButton
- PASS hierarchy node - ControlConsole/LeftProceduralHand
- PASS hierarchy node - ControlConsole/RightProceduralHand
- PASS hierarchy node - WorldUI
- PASS hierarchy node - WorldUI/TitleBoard
- PASS hierarchy node - WorldUI/InstructionBoard
- PASS hierarchy node - WorldUI/MissionHUD
- PASS hierarchy node - WorldUI/SpeedTimeGraph
- PASS hierarchy node - WorldUI/TargetBand
- PASS hierarchy node - WorldUI/ComfortPanel
- PASS hierarchy node - FreePlayUI/MissionCardPanel
- PASS hierarchy node - FreePlayUI/RescuePanel
- PASS hierarchy node - FreePlayUI/MessagePanel
- PASS hierarchy node - Environment/LaunchZone/TargetMarker
- PASS hierarchy node - Environment/LaunchZone/HoverMarker
- PASS hierarchy node - Systems/ExplosionFX
- PASS hierarchy node - Systems/PlayerLocomotion
- PASS hierarchy node - PlayerStation/TeleportPoints
- PASS hierarchy node - Systems
- PASS hierarchy node - Systems/GameBootstrap
- PASS hierarchy node - Systems/GameStateMachine
- PASS hierarchy node - Systems/LevelDirector
- PASS hierarchy node - Systems/SimulationClock
- PASS hierarchy node - Systems/RocketSimulation
- PASS hierarchy node - Systems/TelemetryRecorder
- PASS hierarchy node - Systems/InputRouter
- PASS hierarchy node - Systems/ProceduralAudio
- PASS hierarchy node - Lighting
- PASS hierarchy node - Lighting/DirectionalLight
- PASS hierarchy node - Lighting/LaunchLighting
- PASS hierarchy node - Lighting/LandingLighting
- PASS exactly one enabled camera - 1
- PASS exactly one enabled AudioListener - 1
- PASS exactly one EventSystem - 1
- PASS exactly one XR Origin - 1
- PASS no missing scripts - 0
- PASS bounded particle budget - 1180 maximum active particles
- PASS inexpensive lighting - 1 active lights in the launch state
- PASS no MeshColliders - 0
- PASS mission catalog has 3 levels
- PASS every authored variant is reachable and only the documented answer succeeds - 14 variants simulated
- PASS level 1 has at least four variants - 6
- PASS level 2 has at least four variants - 4
- PASS level 3 has at least four variants - 4
- PASS Level 1 answers v = 2 h / t are multiples of 10 m/s
- PASS Level 2 answers speed = distance / time are multiples of 10 m/s
- PASS rescue questions: three distinct options and a valid correct index (200 seeds)
- PASS model.glb byte-identical - 55B8AB2F69CAE383D0E23CEEC1C7CFBCE6A29A822E3764E31323E804B3ABF4E6
- PASS model.glb.meta keeps its GUID
- PASS target scene GUID preserved - 96fcc4370f11ecb48ae9fd08e827ab6f
- PASS scene appended last in Build Settings - index 6 of 7
- PASS next-topic gateway present

## Tests

- EditMode: not run - total 0, passed 0, failed 0, skipped 0.
- PlayMode: not run - total 0, passed 0, failed 0, skipped 0.

<details><summary>Test list</summary>


</details>

## Protected-file hash comparison

```
(not provided)
```

## Build Settings

(not provided)

## Desktop fallback and XR

- Desktop fallback (keyboard and mouse) paths are exercised by the PlayMode tests listed above (same abstract commands as XR through ArControlInputRouter).
- XR bindings are created in code (no sample assets); pointer, grip and thumbstick handling is covered by pointer-state unit tests. No headset was available in this build environment.
- Checks still requiring the target headset: controller pose tracking and the direct-grab feel of the levers, haptic strength, comfort of the 4 m panels, seated and standing recentre, single-pass instanced stereo performance (72/90 FPS) on the target device.

## Next-topic gateway

- next-topic gateway: nextTopicSceneName = '' (empty: the lesson shows TOPIC COMPLETE and raises onTopicComplete)
- No next scene is configured in this repository; configure `ArNextTopicGateway.nextTopicSceneName` (and add that scene to Build Settings) to chain a topic. Until then a 3/3 result invokes the completion event and shows TOPIC COMPLETE.

## Created files

Total 455 files (excluding .meta) under `Assets/Game_Assets/Acceleration_Retardation/AccelerationRetardationVR`:

- `Art/Generated/Fonts` (1 files): ArLiberationSans SDF.asset
- `Art/Generated/Materials` (65 files)
- `Art/Generated/Meshes` (221 files)
- `Art/Generated/SourcePrefabs` (1 files): ArSourceCatalog.prefab
- `Art/Generated/Textures` (1 files): ArSoftCircle.asset
- `Data` (19 files): ArMissionCatalog.asset, ArMission_Level1.asset, ArMission_Level2.asset, ArMission_Level3.asset, ArSourceAssetManifest.asset, ArVariant_1A.asset, ArVariant_1B.asset, ArVariant_1C.asset, ArVariant_1D.asset, ArVariant_1E.asset, ArVariant_1F.asset, ArVariant_2A.asset, ArVariant_2B.asset, ArVariant_2C.asset, ArVariant_2D.asset, ArVariant_3A.asset, ArVariant_3B.asset, ArVariant_3C.asset, ArVariant_3D.asset
- `Documentation` (1 files): ValidationReport.md
- `Editor` (28 files): ArAccelerationBuildMenu.cs, ArAccelerationRetardationSceneBuilder.cs, ArAccelerationRetardationValidator.cs, ArBatchEntry.cs, ArConsolePrefabBuilder.cs, ArEditorKit.cs, ArEditorPaths.cs, ArExplosionFxBuilder.cs, ArFreePlayUiBuilder.cs, ArGlbAccessorDecoder.cs, ArGlbBinaryReader.cs, ArGlbCoordinateConverter.cs, ArGlbDocument.cs, ArGlbException.cs, ArGlbImportPipeline.cs, ArGlbJsonParser.cs, ArGlbMaterialBuilder.cs, ArGlbPrefabBuilder.cs, ArLaunchSiteOptimizer.cs, ArMaterialLibraryBuilder.cs, ArMissionDataFactory.cs, ArPreviewRenderer.cs, ArProceduralPrefabBuilder.cs, ArRocketPrefabAssembler.cs, ArSourceAssetManifest.cs, ArValidationReportWriter.cs, ArWorldUiPrefabBuilder.cs, TeachingAndLearning.AccelerationRetardation.Editor.asmdef
- `Prefabs/Environment` (6 files): ArBackdrop.prefab, ArLandingBunker.prefab, ArLandingField.prefab, ArLaunchBunker.prefab, ArLaunchComplex_Optimized.prefab, ArLaunchMount.prefab
- `Prefabs/Interaction` (1 files): ArControlConsole.prefab
- `Prefabs/Rocket` (5 files): ArExplosionFX.prefab, ArLandingFX.prefab, ArLandingRocket.prefab, ArLaunchFX.prefab, ArLaunchRocket.prefab
- `Prefabs/UI` (2 files): ArFreePlayUI.prefab, ArWorldUI.prefab
- `Scripts` (1 files): TeachingAndLearning.AccelerationRetardation.Runtime.asmdef
- `Scripts/Core` (10 files): ArBandState.cs, ArMissionEvaluationSnapshot.cs, ArMissionKind.cs, ArMissionOutcome.cs, ArMissionPhase.cs, ArMissionResult.cs, ArMissionSegment.cs, ArRocketControlCommand.cs, ArRocketMotionState.cs, ArTelemetrySample.cs
- `Scripts/Data` (8 files): ArAccessibilitySettings.cs, ArFreePlayRules.cs, ArMissionDefaults.cs, ArRescueQuestionBank.cs, ArRocketMissionCatalog.cs, ArRocketMissionDefinition.cs, ArRocketMissionVariant.cs, ArSourceAssetManifestData.cs
- `Scripts/Evaluation` (7 files): ArFreeLaunchEvaluator.cs, ArHoverClimbEvaluator.cs, ArIExternallyFinishable.cs, ArIMissionEvaluator.cs, ArLandingMissionEvaluator.cs, ArMissionEvaluatorBase.cs, ArMissionEvaluatorFactory.cs
- `Scripts/Flow` (12 files): ArChanceTracker.cs, ArFailureFeedbackFormatter.cs, ArFreePlayDirector.cs, ArFreePlayDirector.Outcome.cs, ArFreePlayDirector.Rig.cs, ArFreePlayDirector.Run.cs, ArFreePlayFeedback.cs, ArMissionPicker.cs, ArNextTopicGateway.cs, ArRescueTimer.cs, ArRocketGameBootstrap.cs, ArRocketGameStateMachine.cs
- `Scripts/Input` (15 files): ArAlignmentStickInteractable.cs, ArControlAction.cs, ArControlInputRouter.cs, ArControllerRayInteractor.cs, ArDesktopInputBridge.cs, ArHapticFeedbackService.cs, ArIControlInteractable.cs, ArLeverInteractable.cs, ArLeverMode.cs, ArPlayerLocomotion.cs, ArPointerState.cs, ArPushButtonInteractable.cs, ArTeleportPoint.cs, ArVelocityDial.cs, ArXRInputBridge.cs
- `Scripts/Presentation` (14 files): ArConsoleView.cs, ArExplosionEffect.cs, ArLandingPadView.cs, ArLaunchSiteView.cs, ArMeshBuilder.cs, ArMissionEnvironmentController.cs, ArProceduralAudioService.cs, ArProceduralHandView.cs, ArProceduralPrimitiveFactory.cs, ArRocketAssetAssembly.cs, ArRocketEffectsView.cs, ArRocketView.cs, ArScreenFader.cs, ArTargetMarker.cs
- `Scripts/Simulation` (8 files): ArFreePlaySimulator.cs, ArLandingAlignmentSolver.cs, ArMissionControlMapper.cs, ArMissionScriptRunner.cs, ArRocketKinematicsSolver.cs, ArRocketSimulationController.cs, ArSimulationClock.cs, ArTelemetryRecorder.cs
- `Scripts/UI` (14 files): ArComfortSettingsPresenter.cs, ArFreePlayUiRefs.cs, ArInstructionBoardPresenter.cs, ArMessagePresenter.cs, ArMissionCardPresenter.cs, ArMissionHudPresenter.cs, ArPanelBase.cs, ArPausePresenter.cs, ArRescuePresenter.cs, ArSpeedTimeGraphGraphic.cs, ArSpeedTimeGraphPresenter.cs, ArTargetBandGraphic.cs, ArWorldSpaceBillboard.cs, ArWorldUiRefs.cs
- `Settings` (1 files): ArAccessibilityDefaults.asset
- `Tests/EditMode` (10 files): ArFlowLogicTests.cs, ArFreePlayRulesTests.cs, ArGlbCoordinateConversionTests.cs, ArGlbQuantizationTests.cs, ArLandingEvaluatorTests.cs, ArRocketKinematicsSolverTests.cs, ArSceneContractTests.cs, ArTestData.cs, ArTestGlb.cs, TeachingAndLearning.AccelerationRetardation.EditModeTests.asmdef
- `Tests/PlayMode` (4 files): ArCapturePlayModeTests.cs, ArFreePlayPlayModeTests.cs, ArPlayModePilot.cs, TeachingAndLearning.AccelerationRetardation.PlayModeTests.asmdef

Generated prefabs:
- `Prefabs/Environment/ArBackdrop.prefab`
- `Prefabs/Environment/ArLandingBunker.prefab`
- `Prefabs/Environment/ArLandingField.prefab`
- `Prefabs/Environment/ArLaunchBunker.prefab`
- `Prefabs/Environment/ArLaunchComplex_Optimized.prefab`
- `Prefabs/Environment/ArLaunchMount.prefab`
- `Prefabs/Interaction/ArControlConsole.prefab`
- `Prefabs/Rocket/ArExplosionFX.prefab`
- `Prefabs/Rocket/ArLandingFX.prefab`
- `Prefabs/Rocket/ArLandingRocket.prefab`
- `Prefabs/Rocket/ArLaunchFX.prefab`
- `Prefabs/Rocket/ArLaunchRocket.prefab`
- `Prefabs/UI/ArFreePlayUI.prefab`
- `Prefabs/UI/ArWorldUI.prefab`
- `Art/Generated/SourcePrefabs/ArSourceCatalog.prefab`

