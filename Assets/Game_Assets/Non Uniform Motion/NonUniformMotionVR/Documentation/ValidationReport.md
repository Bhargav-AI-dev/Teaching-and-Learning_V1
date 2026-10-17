# Non-Uniform Motion VR - validation report

Generated 2026-10-13 19:42

**RESULT: PASS**


## Versions

```
Unity 6000.5.5f1
com.unity.inputsystem 1.19.0
com.unity.render-pipelines.universal 17.5.0
com.unity.test-framework 1.7.0
com.unity.ugui 2.5.0
com.unity.xr.hands 1.8.1
com.unity.xr.core-utils 2.6.0
com.unity.xr.openxr 1.17.1
com.unity.render-pipelines.universal-config 17.5.0
com.unity.xr.interaction.toolkit 3.5.1
com.unity.test-framework.performance 3.5.0
```

## Scene

```
Assets/Scenes/Non_Unifrom_Motion.unity
GUID a77222c4a3166874090059cdb88fc484 (unchanged)
```

## Source GLB hashes (current)

```
Assets/Game_Assets/Non Uniform Motion/roller_coaster_cart.glb  sha256 a2d7483fe90092d599f12987183f4e8411e6f9274db9101119e9e5d8ccedb942
Assets/Game_Assets/Non Uniform Motion/roller_coaster_cart.glb.meta  sha256 fae99a65c8921a30864f8a5dfe1f2d18f9a795790625536fbc645cd82e004532
Assets/Game_Assets/Non Uniform Motion/roller_coaster_pack.glb  sha256 4beb0e841051040853266abac5798ee3dcb6e550e303579abaadefb0c0a9c5ae
Assets/Game_Assets/Non Uniform Motion/roller_coaster_pack.glb.meta  sha256 e4a16b32dbd4168fe689312773d5bdc23303d0b32363f4b548d9fbad93b546c1
```

## Hierarchy

```
ok      Systems/NUM_AppBootstrap
ok      Systems/NUM_GameFlow
ok      Systems/NUM_InputRouter
ok      Systems/NUM_VariantSelector
ok      Systems/NUM_MotionRecorder
ok      Systems/NUM_RideFeedback
ok      Player/XR Origin/Camera Offset
ok      Player/XR Origin/Left Controller
ok      Player/XR Origin/Right Controller
ok      Player/Desktop Preview Rig
ok      Coaster/CartRoot/CartVisual
ok      Coaster/CartRoot/SeatAnchor
ok      Coaster/CartRoot/LeftSafetyHandle
ok      Coaster/CartRoot/RightSafetyHandle
ok      Coaster/CartRoot/DashboardCanvas
ok      Coaster/CartRoot/DirectionArrow
ok      Coaster/MotionController
ok      LevelRoots/Level1_Uphill
ok      LevelRoots/Level2_Downhill
ok      LevelRoots/Level3_ComplexRide
ok      Environment/ImportedTrackVisual
ok      Environment/ProceduralTerrain
ok      Environment/Mountains
ok      Environment/Water
ok      Environment/Trees
ok      Environment/Bridges
ok      Environment/Tunnels
ok      WorldUI/TitleBoard
ok      WorldUI/InstructionsBoard
ok      WorldUI/SpeedTimeGraphBoard
ok      WorldUI/CockpitPanels/ObjectiveBoard
ok      WorldUI/CockpitPanels/PredictionConsole
ok      WorldUI/CockpitPanels/LevelResultPopup
ok      WorldUI/CockpitPanels/FinalQuizPanel
ok      WorldUI/CockpitPanels/CreditsPanel
ok      Lighting
ok      Main Camera inside XR Origin/Camera Offset
```

## Singletons

```
active cameras 1, audio listeners 1, EventSystems 0 (world buttons use physics raycasts, none needed), XR Origins 1, bootstraps 1
```

## Missing references

```
missing scripts 0, broken object references 0
```

## Variant simulation

| Variant | Level | Trend | Checkpoint speeds (m/s) | Duration | Valid |
|---|---|---|---|---|---|
| L1-A | 1 | launch 17.5 m/s on the bridge, about 5 m/s at the top, ~5 s drop speeding up, climb to a stop (~15 s) | Bridge 16.67, Top of Rise 5.00, Bottom of Drop 17.26, Final Climb 13.36 | 15.3 s | yes |
| L1-B | 1 | launch 17.8 m/s on the bridge, about 5.6 m/s at the top, ~5 s drop speeding up, climb to a stop (~15 s) | Bridge 16.89, Top of Rise 5.60, Bottom of Drop 17.39, Final Climb 13.51 | 14.8 s | yes |
| L1-C | 1 | launch 17.3 m/s on the bridge, about 4.5 m/s at the top, ~5 s drop speeding up, climb to a stop (~15 s) | Bridge 16.50, Top of Rise 4.50, Bottom of Drop 17.17, Final Climb 13.26 | 15.7 s | yes |
| L2-A | 2 | slows on the climb, speeds up on the drop, slows in the brake zone, about 10 m/s in the curve (~20 s) | Climbing Uphill 4.00, Top of Hill 1.81, Going Downhill 17.65, Curve/Turn 10.00, Another Hill 13.32 | 21.5 s | yes |
| L2-B | 2 | slows on the climb, speeds up on the drop, slows in the brake zone, about 10.5 m/s in the curve (~20 s) | Climbing Uphill 4.50, Top of Hill 2.07, Going Downhill 17.69, Curve/Turn 10.50, Another Hill 13.68 | 20.7 s | yes |
| L2-C | 2 | slows on the climb, speeds up on the drop, slows in the brake zone, about 11 m/s in the curve (~20 s) | Climbing Uphill 4.20, Top of Hill 2.20, Going Downhill 17.69, Curve/Turn 11.00, Another Hill 14.02 | 20.5 s | yes |
| L3-A | 3 | launch 31.0 m/s, about 10 m/s at the very top (slowest), fastest at the very bottom, about constant on the steady run (~21 s) | Bridge 28.87, Very Top 10.00, Very Bottom 29.23, Steady Run 18.28 | 18.5 s | yes |
| L3-B | 3 | launch 31.3 m/s, about 10.5 m/s at the very top (slowest), fastest at the very bottom, about constant on the steady run (~21 s) | Bridge 29.06, Very Top 10.50, Very Bottom 29.39, Steady Run 18.49 | 18.3 s | yes |
| L3-C | 3 | launch 30.4 m/s, about 9 m/s at the very top (slowest), fastest at the very bottom, about constant on the steady run (~21 s) | Bridge 28.49, Very Top 9.00, Very Bottom 28.95, Steady Run 17.91 | 18.9 s | yes |


## Graph and motion consistency

```
graph mapping round-trip error over 216 samples: 0.0000 m/s (axis 0-20 m/s, 0-25 s)
10 Hz sampling: worst interval deviation 0.0400 s (last sample may be the stop)
curve: speed 9.89 -> 9.89 m/s while heading turns 135 degrees (velocity changes, speed nearly constant)
```

## State machine and routing

```
legal transitions accepted: True; illegal transitions rejected: True
final score 0 -> RestartLevel1
final score 1 -> RestartLevel1
final score 2 -> RestartLevel2
final score 3 -> NextTopic
next topic scene: not configured -> safe completion panel + LessonCompleted event (set NUM_GameConfig.nextTopicSceneName to enable)
```

## XR and desktop bindings

```
router True, XR binder True, desktop driver True, tracked pose drivers 3
```

## Dependency audit

```
156 dependencies; outside the allowed set: 0
```

## Generated files and course extraction

```
Assets/Game_Assets/Non Uniform Motion/NonUniformMotionVR/Generated/Materials/NUM_Cart_mat0.mat
Assets/Game_Assets/Non Uniform Motion/NonUniformMotionVR/Generated/Materials/NUM_Cart_mat1.mat
Assets/Game_Assets/Non Uniform Motion/NonUniformMotionVR/Generated/Materials/NUM_Cart_mat2.mat
Assets/Game_Assets/Non Uniform Motion/NonUniformMotionVR/Generated/Materials/NUM_Cart_mat3.mat
Assets/Game_Assets/Non Uniform Motion/NonUniformMotionVR/Generated/Materials/NUM_Cart_mat4.mat
Assets/Game_Assets/Non Uniform Motion/NonUniformMotionVR/Generated/Materials/NUM_Cart_mat5.mat
Assets/Game_Assets/Non Uniform Motion/NonUniformMotionVR/Generated/Materials/NUM_Pack_mat0.mat
Assets/Game_Assets/Non Uniform Motion/NonUniformMotionVR/Generated/Meshes/NUM_Cart_Meshes.asset
Assets/Game_Assets/Non Uniform Motion/NonUniformMotionVR/Generated/Meshes/NUM_Pack_Meshes.asset
Assets/Game_Assets/Non Uniform Motion/NonUniformMotionVR/Generated/Meshes/NUM_ProceduralMeshes.asset
Assets/Game_Assets/Non Uniform Motion/NonUniformMotionVR/Generated/Prefabs/NUM_Cart_Full.prefab
Assets/Game_Assets/Non Uniform Motion/NonUniformMotionVR/Generated/Prefabs/NUM_Pack_FullCatalog.prefab
Assets/Game_Assets/Non Uniform Motion/NonUniformMotionVR/Generated/Prefabs/NUM_Pack_Helix.prefab
Assets/Game_Assets/Non Uniform Motion/NonUniformMotionVR/Generated/Prefabs/NUM_Pack_HillCourse.prefab
Assets/Game_Assets/Non Uniform Motion/NonUniformMotionVR/Generated/Prefabs/NUM_Pack_LoopGroup.prefab
Assets/Game_Assets/Non Uniform Motion/NonUniformMotionVR/Generated/Textures/NUM_Cart_img0.png
Assets/Game_Assets/Non Uniform Motion/NonUniformMotionVR/Generated/Textures/NUM_Cart_img1.png
Assets/Game_Assets/Non Uniform Motion/NonUniformMotionVR/Generated/Textures/NUM_Cart_img2.png
Assets/Game_Assets/Non Uniform Motion/NonUniformMotionVR/Generated/Textures/NUM_Cart_img3.png
Assets/Game_Assets/Non Uniform Motion/NonUniformMotionVR/Generated/Textures/NUM_Cart_img4.png
Assets/Game_Assets/Non Uniform Motion/NonUniformMotionVR/Generated/Textures/NUM_Cart_img5.png
Assets/Game_Assets/Non Uniform Motion/NonUniformMotionVR/Generated/Textures/NUM_Pack_img0.png
total generated assets: 22
NUM_Pack_HillCourse.prefab: 23 top-level nodes
NUM_Pack_Helix.prefab: 132 top-level nodes
NUM_Pack_LoopGroup.prefab: 18 top-level nodes
```

## Attribution

```
ThirdPartyAttribution.md ok, in-game credits ok
```

## Automated tests

```
editmode.xml: Passed total 31, passed 31, failed 0
playmode.xml: Passed total 13, passed 13, failed 0
```

## Remaining headset-only checks

```
- Text legibility of the cockpit panels and world cards at the target headset resolution.
- Seated eye height and recenter on the target device.
- Comfort of the drop and banking with vignette Off/Low/Medium/High.
- Controller ray reach to every button; grip on the safety handles.
- Haptic pulse strength at checkpoints.
- Frame pacing at 72 FPS on the target headset.
```
