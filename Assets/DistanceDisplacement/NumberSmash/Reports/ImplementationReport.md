# Number Smash VR: Distance and Displacement, implementation report

Date: 2026-12-02. Unity 6000.5.5f1, URP 17.5, XRI 3.5.1, XR Core Utils 2.6.0, Input System 1.19, uGUI/TMP 2.5.

## How to build

1. Let Unity finish importing and compiling (it creates `.meta` files for the new folder).
2. Run **Tools > Distance And Displacement > Number Smash > Build Scene**.
   - It asks you to save any modified open scene first.
   - It opens `Assets/Scenes/Distance_And_Displacement.unity`, deletes its old contents, and rebuilds it. The file and its GUID (`1871a925d7d5ab940a9e67c11c76d846`) stay the same, so Build Settings and VRLaunch keep working.
   - It creates or updates the generated art under `Assets/DistanceDisplacement/NumberSmash/` (`Art/Models`, `Art/Materials`, `Art/Textures`, `Prefabs/Targets|Environment|XR`, `Data`).
   - It saves only the assets it touched (`AssetDatabase.SaveAssetIfDirty` per asset) plus that one scene. It never calls `AssetDatabase.SaveAssets()`. Writes are guarded by a check that rejects any path outside the feature root.
   - You can run it again at any time (idempotent). Assets are updated in place, so their GUIDs don't change.
3. Run **Tools > Distance And Displacement > Number Smash > Validate Scene**. It checks:
   - 20 unique stations 0-19 at the exact coordinates.
   - Window colliders (trigger, Ignore Raycast layer, no rigidbody, not interactable).
   - Exactly one each of camera, AudioListener, EventSystem with XRUIInputModule, XR Interaction Manager and XR Origin.
   - World-space canvases with a TrackedDeviceGraphicRaycaster.
   - One strike sensor per hand, with reach of 0.2 m or less.
   - All NSGameManager references assigned.
   - The shard pool, return pad and portal.
   - Every level trial, simulated through its stop anchors and compared with the plan's outcome tables.
4. Run the EditMode tests in Test Runner (`NumberSmash.Tests.EditMode`).

## What was deleted

- `Assets/Game_Assets/DistanceDisplacement/` and `Assets/Game_Assets/DistanceDisplacement.meta`. These held the old forest/cabin implementation and its asmdefs `DistanceDisplacement`, `DistanceDisplacement.Editor`, `DistanceDisplacement.Tests` and `DistanceDisplacement.Tests.EditMode`.
- `Assets/Game_Assets/Distance and Displacement/` and its `.meta` (GLB/texture art).

Reference audit before deletion:
- No C# file or asmdef outside these folders referenced their namespaces, types or assemblies. `Assets/Scripts/Level1/Concept.cs` only holds the display string "Distance and Displacement".
- GUID references to deleted assets existed only in `Assets/Scenes/Distance_And_Displacement.unity`, which the builder rebuilds, and in `Assets/_Recovery/0.unity`, which was left alone.
- VRLaunch refers to the scene only by its name, "Distance_And_Displacement", which is unchanged.
- Nothing in `ProjectSettings` or `Packages` referenced them.

## Files created

```
Runtime/NumberSmash.Runtime.asmdef      (refs: XRI, XR.CoreUtils, InputSystem, TextMeshPro, UnityEngine.UI)
Runtime/Core/        NSGameManager, NSStateMachine, NSLevelController, NSSessionProgress, NSPalette
Runtime/Track/       NSTrackGeometry, NSMoveConstraint (+NSLocomotionMath), NSGuidedLocomotion, NSStation,
                     NSRouteGuide, NSReturnPad, NSPortal
Runtime/Measure/     NSJourneyTracker (+NSJourneySnapshot, NSTrailLeg), NSDirection, NSRouteRecord,
                     NSTrailView, NSDisplacementView
Runtime/Interaction/ NSNumberGlass, NSControllerStrikeSensor, NSStrikeValidator, NSShardPool, NSHapticFeedback
Runtime/Levels/      NSLevelData, NSAnswerCheck (+NSAnswerParsing), NSLevelFlow, NSLevelOne, NSLevelTwo, NSLevelThree
Runtime/UI/          NSHUD, NSMissionPanel, NSDialog, NSNumberKeypad, NSMiniMap, NSPauseMenu, NSAssessment,
                     NSFade, NSLazyFollow
Runtime/XR/          NSXRBootstrap, NSComfortOptions, NSComfortVignette
Runtime/Audio/       NSAudioSynth (procedural glass/correct/wrong/click/success clips), NSAudioBank
Editor/NumberSmash.Editor.asmdef, NSSceneBuilder(.Art/.World/.Rig/.Systems/.UI).cs, NSMeshFactory.cs, NSValidation.cs
Tests/EditMode/NumberSmash.Tests.EditMode.asmdef (UNITY_INCLUDE_TESTS, nunit.framework.dll), 4 test files
Tests/PlayMode/NumberSmash.Tests.PlayMode.asmdef + NSSceneSmokeTests.cs (2 PlayMode smoke tests)
Reports/ImplementationReport.md
```

The builder generates: `PF_NS_NumberGlass`, `PF_NS_Portal`, `PF_NS_ReturnPad`, `PF_NS_SmashPad`, about 35 URP Lit/Unlit materials, about 40 procedural meshes, a 9-slice rounded UI sprite and `NS_LightingSettings.lighting` (no baking).

## Design summary

- **Geometry.** The track is a 5 m square with u in [0,20) and the exact formula from plan section 4.2. Windows are offset 0.6 m outward from the centreline, and corner windows sit on the outward bisector. Measurement uses the centreline anchor only.
- **Measurement.**
  - Distance is the unwrapped u, accumulated as the sum of |delta u| in double precision.
  - Displacement is the current position minus the round's origin.
  - Legs are split at corners for drawing, and retraced legs are offset and tagged "x2".
  - Distance and displacement reset only through `Reset` (fade, new trial).
- **Locomotion.**
  - The left stick moves u along the guide arrow and is clamped between stop anchors. It never overshoots and is locked while waiting for a strike.
  - The rig root is rendered at `TrackPoint(u)`.
  - Snap turn (right stick, 45 or 30 degrees) is kept. All other XRI locomotion providers are disabled: continuous move and turn, teleport, climb, grab-move, gravity and jump.
  - The Starter Assets `ControllerInputActionManager` teleport references are cleared.
  - A keyboard W/S or arrow fallback is included for desktop testing with the XR Device Simulator.
- **Strike gate (plan section 5.3).** `NSControllerStrikeSensor` sits at the controller tip (0.08 m radius, 0.06 m tip offset, plus 0.08 m while grip is held). Each frame it does an overlap plus a swept sphere cast against trigger volumes on the Ignore Raycast layer. A contact is reported only when it starts, so the hand must release before it can strike again. Intent is the peak hand speed toward the glass in rig-local space over the last 0.25 s, so rig motion and snap turns are subtracted. `NSStrikeValidator` requires all of:
  - gameplay state and no modal or fade;
  - a tracked, non-stale controller;
  - real contact;
  - loop-aware station distance of 0.2 m or less and head-to-glass distance of 1.0 m or less;
  - rearmed contact;
  - approach speed of at least 0.12 m/s;
  - the window not already broken;
  - level rule = required next target at its anchor;
  - one accepted strike per frame.

  An accepted strike is locked before any effects play. A wrong or out-of-order target gives amber feedback and a hint, and the window stays intact. UI rays exclude the glass layer and ignore triggers.
- **Levels.**
  - Level 1: rounds 2, 4 and 5; round 3 asks for distance, displacement and direction.
  - Level 2: multipliers 3, 4 and 5 give 6, 4 and 3 targets and D = 18, 16, 15 m, ending 2, 4 or 5 m north. An evidence card appears after the second hit, then a numeric check and a "can displacement exceed distance" question.
  - Level 3 A1/A2: direct versus detour (decreasing route 0 -> 15 -> 10 -> 5), compared on the mini-map.
  - Level 3 B: smash 5 and 10, then return to a separate return pad at 5.
  - Level 3 C: full lap. Home window 0 unlocks only after 15. The answer is 20 m and 0 m, and the portal opens.
  - The final three-question assessment uses alternative wording on retries. Progress is in-session only (no PlayerPrefs).
- **State machine.** Intro, LevelSelect, Instructions, TravelAndSmash, Evidence, Answer, Result, NextRound, NextLevel, FinalAssessment, Completed. Paused is an overlay that restores the exact previous state; flow steps can advance underneath it without un-pausing.
- **VRLaunch compatibility.**
  - The scene contains the XRI Starter Assets "XR Origin (XR Rig)", unpacked, with XRI Default Input Actions and aim-pose controllers that carry the Starter Assets ControllerAnimator models. `QuestSceneControllers.XriRig(scene)` therefore finds exactly what it expects.
  - New object names avoid "hand", "glove" and "controllermodel", so VRLaunch does not hide them.
  - If VRLaunch's `VrSimulatorGate` type exists (looked up by reflection, with no compile-time dependency), the XR Device Simulator is added inactive behind the gate.

## Tests (EditMode, `NumberSmash.Tests.EditMode`)

| Area | Tests |
|---|---|
| M01-M08 | M01_TrackCoordinates, M01b_AllStationsUniqueAndOneMetreApart, M01c_GlassOffsetOutwardAndCornerBisector, M02_ForwardFiveThenBackTwo, M03_WrapWithoutJump, M04_AroundOneCorner, M05_ReturnFromTenToFive, M06_FullLap, M07_NoMeasuredChangeWithoutAcceptedLocomotion, M08_ResetStartsFreshWithoutTeleportDistance, Locomotion_StopsExactlyAtAnchorAndBlocksReverse, Corners_SplitPathPointsStayOnTheSquare |
| H01/H02/H04/H05 (validator logic) | ValidNearDeliberateTapIsAccepted, H01_FarAwayContactNeverSmashes, H02_WrongStationOrOutOfOrderIsRejected, ProximityIsLoopAwareAtNineteenToZero, H04_DuplicateStrikesCountOnce, H05_UntrackedResetOrModalNeverSmashes, LocomotionCarryingAStillControllerIsNotAStrike, ResetRoundRestoresWindows |
| L01-L04 | L01_LevelOneRounds, L02_MultipleSmash, L02b_ChoiceFiveIntermediateValues, L03_SameEndpointDifferentRoutes, L04_ReturnSegment, L04b_FullLapHome, HomeWindowIsProtectedUntilAfterFifteen, WrongTargetDoesNotAdvance. These drive each trial with the real locomotion model at 72 Hz and strike through the validator. |
| UI01/UI02 and flow | UI01_ParsingIsInvariantAndStrict, UI01_KeypadEditing, UI01_AnswerCheckingAndMisconceptions, UI02_FinalAssessmentRequiresAllThree, StateMachine_PauseRestoresExactPriorState, StateMachine_GuardsTransitions, Progress_UnlocksInOrderAndStaysInSession |

## Verification actually performed (Unity 6000.5.5f1 batchmode, 2026-12-02)

`U="C:\Program Files\Unity\Hub\Editor\6000.5.5f1\Editor\Unity.exe"`, `P=D:\Unity\Teaching_And_Learning_v1\Teaching_And_Learning\Teaching_And_Learning`

| Step | Command | Result |
|---|---|---|
| Compile + build scene | `U -batchmode -nographics -projectPath P -executeMethod DistanceDisplacement.NumberSmash.Editor.NSSceneBuilder.BuildFromCommandLine -logFile build1.log -quit` | Exit 0, whole project compiled (0 `error CS`, 0 warnings from NumberSmash code). Log: "BUILD OK. Validation VALID: 42 checks passed, 0 errors, 0 warnings." |
| Validate | `... -executeMethod DistanceDisplacement.NumberSmash.Editor.NSValidation.ValidateFromCommandLine -logFile validate.log -quit` | Exit 0. "RESULT VALID: 42 checks passed, 0 errors, 0 warnings." |
| EditMode tests | `U -batchmode -nographics -projectPath P -runTests -testPlatform EditMode -assemblyNames NumberSmash.Tests.EditMode -testResults editmode.xml -logFile editmode.log` | Exit 0. **35 total, 35 passed, 0 failed.** |
| PlayMode smoke | `U -batchmode -projectPath P -runTests -testPlatform PlayMode -assemblyNames NumberSmash.Tests.PlayMode -testResults playmode.xml -logFile playmode2.log` | Exit 0. **2 total, 2 passed, 0 failed.** |

- **Scene.** `Assets/Scenes/Distance_And_Displacement.unity` now contains `NumberSmash_Root`. Its `.meta` GUID is still `1871a925d7d5ab940a9e67c11c76d846`. It has 0 references to deleted-asset GUIDs and 0 missing scripts.
- **VRLaunch in Play Mode.** The log shows "[VR Launch] Distance_And_Displacement: Quest controller models on 2 controller(s).", so the XRI rig is recognised.
- **Rest of the project.** Every other assembly, VRLaunch included, still compiles. The 90 compiler warnings in that log all come from pre-existing code in other lessons; none come from NumberSmash.
- **Batchmode entry points.** Both exit non-zero on failure (1 = exception, 2 = validation failed).
  - `NSSceneBuilder.BuildFromCommandLine` builds the scene and then validates it.
  - `NSValidation.ValidateFromCommandLine` validates only.
- **PlayMode smoke tests** (`Tests/PlayMode`, assembly `NumberSmash.Tests.PlayMode`):
  - `SceneLoadsWithSingleCameraListenerAndEventSystem`: exactly 1 active camera, 1 AudioListener, 1 EventSystem, 1 XR Origin, 20 windows; the manager is in the Intro state; no exceptions.
  - `LevelOneTutorialTravelsExactlyToTheAnchor`: clicks Start, then Go!, then holds the stick forward. The player stops exactly at u = 2 (D = 2 m, 2 m east), the rig root is at (2, 0, 0), and the round is not complete on arrival alone.
  - The tests set VRLaunch's `VrSimulatorGate.HeadsetOverride` through reflection, as VRLaunch's own PlayMode tests do. Without it, the XRI Device Simulator sample UI throws `ArgumentOutOfRangeException` at `XRDeviceSimulatorUI.cs:508` in `-batchmode`, because there is no keyboard device there. That error comes from the shared sample, not from this scene.
- **Unity side effects outside the feature folder:**
  - `ProjectSettings/ProjectSettings.asset`: Unity removed `SENTIS_ANALYTICS_ENABLED` from the Standalone scripting defines. This is the AI Inference/Sentis package updating its own define on load.
  - `ProjectSettings/EditorBuildSettings.asset`: rewritten with identical content (hash unchanged).
  - `Assets/XR/Settings/OpenXR Package Settings.asset`: rewritten by the OpenXR package on load. Its diff against HEAD also contains earlier uncommitted work, so it cannot be attributed here.
  - `UserSettings/AI.*`: editor user settings.
  - None of these were reverted.
- **Still pending (needs a headset).** Plan section 15 items H03, XR01 and XR02: a real physical tap with local haptic and shards, first-person tracked play, and comfort/performance on Quest.

## Known limitations and assumptions

- **Visuals not reviewed.** The builder ran successfully in batchmode, but nobody has looked at the scene. The URP transparent glass material (set through `_Surface`, `_Blend`, `_ZWrite`, `_Cull`, `_EMISSION`) and the layout should be checked by eye in the Editor and in a headset.
- **XRI rig layout.** The builder assumes XRI 3.5.1 Starter Assets object names ("Left Controller", "Right Controller", "Move", "Teleportation" and others). It falls back to tracked pose drivers when a name is missing.
- **Stick mapping.** With `followGuide` on (the default), pushing the stick forward moves along the guide arrow, including on decreasing routes; pulling back is blocked on one-way steps. Plan section 5.1 maps forward to increasing u. That literal mapping is available by turning `followGuide` off on NSGuidedLocomotion.
- **Stopping short of a target.** Strikes are accepted within 0.05 m of the stop anchor. If the player stopped slightly short, an accepted hit applies a short, measured snap onto the exact anchor, as the plan allows.
- **Snap turn.** The rig root is re-placed at `TrackPoint(u)` every frame, so snap turns pivot about the rig root rather than the head.
- **Audio.** The glass, chime and click sounds are synthesised at runtime (`NSAudioSynth`). No WAV files or downloaded art are used. Haptics use `HapticImpulsePlayer` on the striking controller, falling back to `UnityEngine.XR.InputDevices`.
- **Menu button.** Bound to `<XRController>{LeftHand}/{MenuButton}`, with Escape as a desktop fallback.
- **Integration.** Build Settings and chapter routing were not edited. The scene keeps its original path and GUID.

## Update: untracked headset and desktop fallback (2026-12-02, after the first Editor play test)

**Problem reported.** In the Editor (Quest Link installed but the headset not worn):
- The camera sat on the floor (Floor tracking mode, untracked HMD).
- The two untracked controllers and their smash-pad spheres sat at the rig origin, covering the view (the large cyan octagon).
- No intro panel was visible, and nothing explained the task.

**Fixes.** All are runtime changes and work with the already-saved scene; the builder mirrors them for future rebuilds.

| Area | Change |
|---|---|
| `NSXRBootstrap` | Detects a real headset: XR active, HMD tracking-state position bit set, and camera at least 0.5 m above the floor. If not tracked (decided on the first frame, then with 0.5 s hysteresis), it enters **desktop mode**: the Camera Offset is raised so the eye is at 1.6 m, and controller models are hidden (kept hidden even if VRLaunch re-enables them). When tracking returns, the offset, pitch and models are handed back. Raises `ModeChanged`. |
| `NSControllerStrikeSensor` | New `PoseValid` (tracking bit and controller not parked within 3 cm of the rig origin). The smash pad is shown, and contacts detected, only while it is valid (`Active`). |
| `NSLazyFollow` | Panel height is clamped to at least 1.2 m above the floor. Recentres on dialogs and on mode changes. |
| `NSInfoBoard` (new) | Permanent "HOW TO PLAY" board over the centre garden at (3.2, 1.55, 1.8), facing the start and never over the lane. It shows the goal (orange = distance, blue = displacement), the controls (VR or desktop keys) and the **CURRENT TASK** with its checklist, mirrored live from `NSMissionPanel`. It builds its canvas at runtime. |
| `NSDesktopControls` (new) | **Desktop/Editor testing only; active only while the headset is not tracking.** W/S or Up/Down move along the track (same guided locomotion and measurement). A/D, Left/Right or right-mouse drag look around. Left-click presses panel buttons (a `GraphicRaycaster` is added to the canvases only in this mode). Space, or left-click on a window, sends a "desktop tap" through the same validator (station proximity and order gates still apply). An on-screen key hint is shown. |
| `NSGameManager` | Creates the board and desktop controls at runtime when the scene lacks them. Adds `ReportDesktopTap` (ignored unless in desktop mode). New intro paragraph ("YOUR TASK ..."). Large green **START LEVEL 1** and **GO!** buttons. Hint text adapts to desktop mode. |
| `NSDialog` | `Show(..., emphasizeFirst)` makes the first option a large green primary button. |
| `NSGuidedLocomotion` | Keyboard movement only when `keyboardEnabled` (set in desktop mode). |
| Builder / validation | The builder adds the board and `NSDesktopControls` and wires them. Validation treats these two references as optional (a warning, not an error) for scenes built before this update. |
| PlayMode tests | Added `UntrackedHeadsetUsesDesktopFallback`: eye at 1.6 m, pads hidden, intro dialog straight ahead, board present, keyboard enabled. |

**Verification.** The Editor was open in Play mode, so batchmode was not used. All four assemblies (Runtime, Editor, EditMode tests, PlayMode tests) compile offline with Unity's Roslyn: 0 errors, 0 warnings. The 35 EditMode tests pass under the offline harness. The new PlayMode test has not run yet.

**What the user must do.** Stop Play mode, let Unity recompile, then press Play. Re-running Build Scene is **not required**: the board and desktop controls are created at runtime. Re-running it later only saves those two objects into the scene and clears the two validation warnings.

**Known limit.** If an idle headset reports *valid* tracking at a plausible height (for example, resting on a desk at 1 m), the scene treats it as tracked and shows the headset's view. Put the headset on, or disconnect Link, to use the desktop mode.

## Update: PUNCH to break, 10 m x 10 m track, candy-neon theme (2026-12-02)

The Unity Editor was open for this whole update, so it was verified with offline Roslyn compiles and the offline test harness only. **The user must run Build Scene**: the track size, materials, prefabs and environment are baked into the scene by the builder.

### 1. Punch to break
- **Punch speed.** `NSControllerStrikeSensor.PunchSpeedAlong(normal)` takes the fist's speed relative to the rig (locomotion and snap turn removed), projected onto the window's normal into the glass, and uses the peak of the last 3 tracked frames.
- **Thresholds (`NSStrikeSettings`).** `minPunchSpeed` is 1.2 m/s (Normal). The pause menu has **Punch: Easy** at 0.6 m/s. `softTouchSpeed` is 0.08 m/s.
- **New validator outcome `TooSoft`.** A deliberate contact slower than the punch speed makes the window give a white crack flash and wobble (`NSNumberGlass.Crack`), plays a small crack sound and a tiny haptic, and shows the hint "PUNCH it harder!". The glass stays intact.
- **All earlier gates are unchanged:** station proximity (approach tolerance now 0.3 m, head distance 1.2 m), target order, rearm (one hit per punch), same-frame dedupe, untracked controllers ignored, nothing remote.
- **Gloves.** `PF_NS_PunchGloveLeft` (pink) and `PF_NS_PunchGloveRight` (turquoise) are glowing low-poly boxing gloves with a white cuff and knuckle band. They replace the smash-pad sphere and are hidden whenever the controller is untracked or parked at the rig origin. The scene objects are named "NS Punch Fist L/R", because VRLaunch hides renderers whose names contain "glove" or "hand".
- **Break feedback, scaled with punch power (1x to 2x):**
  - about 30 shards with coloured glints, 14 impact sparks and an expanding burst ring, all pooled; shards fly away from the face and are gone within 1 s;
  - a layered synthesized smash (crack, ringing partials, low thump, crash tail, 26 tinkles);
  - a strong, short haptic on the punching controller only.
- **Text.** All texts and hints say "PUNCH". The desktop Space/click is labelled as a test-only punch.

### 2. Bigger track
- **One constant:** `NSTrackGeometry.StationSpacing = 2`. Side length (10 m), perimeter (40 m), `StationU(id)`, `StationAt(u)`, `DistanceToStation`, track points, corners, glass placement (0.6 m outward), the trail, the arrow, the mini-map scale and every mesh size all derive from it.
- **u is now metres;** station anchors are `id * 2`.
- **Level data** (all texts derived from the geometry):
  - Level 1: 4 / 8 / 10 m east.
  - Level 2: multiples of 3 give 36 m and 4 m north; multiples of 4 give 32 m and 8 m north; multiples of 5 give 30 m and 10 m north.
  - Level 3 A: 10 m vs 30 m, both 10 m east.
  - Level 3 B: 10, then 20 (14.14 m NE), then 30 m with 10 m east.
  - Level 3 C: 40 m and 0 m.
  - Final check: 8 m / 8 m east; 30 m / 10 m east; 40 m / 0 m.
  - Optional variants were added (`NSLevelData.OptionalVariants`).
- **Movement:** default locomotion speed is 2.0 m/s; comfort steps are 1.5, 2.0, 2.5 and 3.0 m/s.
- **Island:** about 35 m across, with a 2 m tiled walkway (1 m tiles), rails at 1.3 m, and a large decorative non-walkable centre garden.

### 3. Candy-neon sky island
- **Sky and light:** a gradient sky (Skybox/Panoramic with a generated latitude gradient; falls back to the procedural skybox), lavender-pink fog, pastel trilight ambient and one warm shadow-casting sun.
- **Per-side accents:** each side has its own accent colour (pink, turquoise, violet, periwinkle) on the glowing lane trims, the idle window frames and the floor numbers. State colours still override: green target, gold next, amber wrong, orange trail, blue arrow.
- **Windows:** chamfered octagonal-cornered bevelled frames with four corner gems and a diamond crest, and a 6-unit TMP number readable from 10+ m.
- **Scenery:**
  - crystal clusters in four hues, mushrooms, flower patches and candy trees;
  - four scrolling waterfalls off the island edge (UV scroll through a MaterialPropertyBlock);
  - 16 slowly bobbing lanterns;
  - 11 distant islets (some with waterfalls), two layers of pastel clouds and a cloud sea;
  - a rainbow arch in the northern sky;
  - a gentle ambient-mote particle system (90 max, slow, alpha fades, no flashing).
- **Portal:** a rainbow swirl, two counter-rotating rings cycling through hues, 8 orbiting orbs and crystal pillars.
- **Mascot:** a floating robot guide (`NSMascot`) beside the How-to-play board. It bobs, faces the player, blinks and says "Hi! Read the board, then PUNCH the glass!".
- **Quest performance:** shared, GPU-instanced URP Lit/Unlit materials, one shadow light, pooled effects and no per-frame allocations in effects.

### 4. VR first
- Panels stay 1.0–1.55 m from the head.
- The How-to-play board is bigger (2.75 m x 2 m) and sits about 5.4 m from the start, facing it.
- The desktop fallback is unchanged.

### Verification
- All 4 assemblies (Runtime, Editor, EditMode tests, PlayMode tests) compile with Unity's Roslyn: 0 errors, 0 warnings.
- **EditMode tests: 38 / 38 pass** in the offline harness. New tests cover:
  - geometry derived from the spacing;
  - punch thresholds (`SoftTouchOnlyCracksTheGlass`, `EasyPunchAccessibilityThreshold`);
  - every updated M / H / L / UI02 expectation.
- **Not yet run:** the scene builder, Validate Scene, the Unity Test Runner, the PlayMode tests and any headset test.

### What the user must do
1. Close or leave Play mode and let Unity recompile.
2. Run **Tools > Distance And Displacement > Number Smash > Build Scene**. It rebuilds `Distance_And_Displacement.unity` (same GUID) and regenerates the art.
3. Run **Validate Scene** and the EditMode / PlayMode tests in the Test Runner.
4. Play in the headset. Punch the windows (about 1.2 m/s, or turn on Easy punch in the pause menu).

## Redesign: concept levels, static kiosks, tutor agent (2026-12-02)

This update answers the playtest feedback:
- windows floated past the ground edge;
- question panels followed the head;
- questions were unclear;
- the levels were "go to 2, hit, go to 4, hit";
- nothing taught what distance and displacement are;
- the numbers were a little far;
- it was not much fun.

Punch-to-break, the candy-neon theme, the gloves, the desktop fallback and the measurement model are unchanged. (The 10 m layout described in the previous section is superseded.)

### Layout
- `NSTrackGeometry.StationSpacing = 5` and `StationCount = 16` (4 per side). The track is a **20 m x 20 m square** with an 80 m perimeter. Everything is derived from these two constants.
- **Every window's number is its position in metres along the track from START**: 0, 5, 10 ... 75 (`NSTrackGeometry.Label`). Corners are 0 (0,0), 20 (20,0), 40 (20,20) and 60 (0,20). The same unit is used on the windows ("15 m"), on the painted floor numbers, in the HUD and in every question.
- **Walkway and windows:**
  - The walkway is 3 m wide with 1 m tiles. The rails are 1.8 m from the centreline.
  - Each window sits 0.75 m outward, over the walkway, on its own **stand**: a pad in the side's accent colour on the ground and a column up to the glass. No window floats past the ground.
- **Island:** about 49 m across (`IslandRadius`), with open ground beyond the rails.
- **Free routes:** free-route challenges move with `NSMoveConstraint.Free`, which stops at every window. Let go of the stick and push again to continue.

### Level design (what each level teaches and how)
Every challenge starts at START with a fresh odometer. The plan chooses each level's challenges, their order, the questions and the hint level (`NSLevelData`, ids shared with the agent).

| Level | Concept card (on the START kiosk) | Challenges | Questions (kiosk) |
|---|---|---|---|
| 1 ODOMETER RUSH | DISTANCE = the total length of the path you travel; it only ever goes up. | `l1_warmup` punch 10 (10 m); `l1_corner_back` 15, then 30 round the corner, then BACK to 20 (40 m); `l1_predict` predict the odometer for 0 to 35 and back to 25, then walk it (45 m); `l1_target40` free route: make the odometer read exactly 40 m, then punch that window | distance totals (keypad); "When you walked back, did your odometer go up or down?"; the prediction |
| 2 ARROW HUNTER | DISPLACEMENT = the straight arrow from START to you: how far and which way. The odometer is hidden. | `l2_arrow_intro` window 20, 20 m east; `l2_find_east` find the window 15 m EAST; `l2_find_north` find the window 20 m NORTH (window 60); `l2_far` as far as possible (window 40, 28.3 m); `l2_shrink` 20, then back HOME: the arrow shrinks to 0 | arrow size and direction (keypad); "same displacement whichever way round" |
| 3 SAME PLACE, DIFFERENT JOURNEY | Same end, different distance; a full lap is 80 m of distance and 0 m of displacement; displacement is never bigger than distance. | bet, then `l3_short` race A (20 m); `l3_long` race B the long way (60 m), with both routes on the map; bet, then `l3_boss` ROUND TRIP BOSS (80 m, 0 m), which opens the portal | both numbers (keypad); "Can displacement be bigger than distance?" |

**What happens in each challenge.** The sequence is:
1. A prediction or bet, if the plan includes one.
2. The mission card with a tip, depending on the hint level.
3. A 3-2-1 GO! countdown, with no time limit after it.
4. Play.
5. A feedback card on a kiosk placed next to the learner. It shows the result (with the prediction checked), the odometer and the arrow.
6. The questions about that challenge.

**Fun:**
- **Stars per level** (1-3, from answers right first try, not speed).
- A **combo** counter.
- **Confetti** on level complete.
- The punch effects.
- The final check (3 questions) ends with "Topic Complete", the stars and a Replay button.

**Question quality.** The 22 questions live in `StudentData/distance_displacement/question_bank.json`. The game carries an identical built-in copy, `Runtime/Levels/NSQuestionBankDefaults.cs`. Both are generated from one script, `Tools~/make_bank.py`.
- Each question carries one idea in plain words.
- It names the start and end windows ("You started at window 0 (START) ... you are at window 20").
- It states what to give and the unit ("(Distance, in metres)").
- Every wrong option has its own one- or two-sentence explanation.
- After 3 wrong tries the answer and explanation are shown, so nobody gets stuck.
- The keypad shows only the fields asked for (distance, displacement plus direction, or both).

### Static boards
- Questions, missions, results and the route map live on **`NSKiosk`**, a world-fixed board on a stand. It never follows the head. It is placed only when a new card starts:
  - at a fixed spot near START for intros, level select and the final check;
  - just ahead of the learner, on the inner side over the garden, facing back toward them, after each challenge.
- Kiosk canvases are 1.6 mm per pixel, read from about 2 m away, with large ray-friendly buttons. The first button is a big green primary button.
- Only the HUD (odometer, arrow, combo, hint line) and the pause/comfort menu follow the head.
- A big orange **wrist odometer** floats above the left fist.
- The How-to-play board and the robot mascot stand over the garden, clear of every lane.

### Tutor agent and StudentData
- **Unity side.** At start the game shows the shared "WHO IS PLAYING?" panel (`StudentPrompt`). `NSSessionRecorder` then:
  - reads `students/<id>/distance_displacement/plan.json` and the question bank, falling back to the built-in defaults;
  - cleans the plan with `NSPlanLoader.Sanitize`, which uses the same limits as the agent's `rules.py`: unknown items are dropped, core challenges are restored, race A always comes before race B, and the hint level is clamped;
  - logs the session in the common format: one attempt per level run (`variantId` = the challenges played, joined with `+`), with values `wrongPunches`, `softPunches`, `wrongWindows`, `odometerOff`, `wrongPredictions`, `questions`, `firstTryRight`, `stars`; one quiz per level (routes L1, L2, L3) plus the `final` quiz. A numeric answer is logged as the typical answer it matches.
  - A guest plays the defaults and nothing is written.
- **Agent side.** `Agent/tutor_agent/modules/distance_displacement/` was rewritten: models, rules, heuristic, prompts, build, demo and `__init__`.
  - **Struggling** level: every challenge, every question, hint level 2.
  - **Developing** level: the standard challenges plus the practice challenge for the mistake logged, hint level 1.
  - **Strong** level: the core challenges only, hint 0.
  - The final check starts with the weakest concept, and the core skip check still applies.
  - The tests in `Agent/tests/test_distance_displacement.py` were rewritten.

### Verification (Unity was open, so no batchmode)
- **Agent:** `Agent\.venv\Scripts\python -m pytest`: **162 passed** (155 before; the module now has 21 tests).
- **Agent trial:** `--no-llm` demo and plan on a scratch copy of StudentData wrote valid, personalised plans.
- **Unity compile:** all four assemblies (Runtime, Editor, EditMode tests, PlayMode tests) compile with Unity's Roslyn: 0 errors, 0 warnings.
- **EditMode tests:** **42 / 42 pass** in the offline harness. They cover:
  - the geometry and labels;
  - free roaming;
  - every challenge's exact distance and displacement;
  - free-route goals;
  - the punch gate;
  - the bank's checks and option matching;
  - the plan sanitizer;
  - assessment retries, reveal and stars.
- **Not yet run:** Build Scene, Validate Scene, the Unity Test Runner and any headset test.

### What the user must do
1. Stop Play mode and let Unity recompile.
2. Run **Tools > Distance And Displacement > Number Smash > Build Scene**. It rebuilds the 20 m layout, the window stands, the kiosk and the wrist odometer.
3. Run **Validate Scene**, then the EditMode and PlayMode tests.
4. Optionally, plan students with the agent: `Agent\.venv\Scripts\python -m tutor_agent -m dd plan --all` (add `--no-llm` to use the rule-based planner).

## Fix: stale scene, ground, floor labels, kiosk and HUD (2026-12-03)

### Root cause
The Quest screenshots show the FIRST build's world: 1 m tiles numbered 0-19, the old ring markers, the head-following
mission banner high up and the large HUD in mid-view. `Distance_And_Displacement.unity` and every generated asset still
date from 14:24 on 2026-12-02. Build Scene was never run after the redesign (the project Editor.log has Play sessions
but no `[Number Smash build]` lines). As a result the new runtime, which uses 20 m sides with a window every 5 m, was
running on the old 5 m ground, so the windows floated away from the walkway.

### Stale scenes are now caught automatically
- `Runtime/Core/NSSceneVersion.cs`: the builder stamps `builtVersion` (code constant `NSSceneVersion.Current`, now 5) and
  a hash of the builder sources into the scene. At runtime, a mismatch shows a large red world-space message,
  "SCENE OUT OF DATE - RUN BUILD SCENE". The same message appears if the scene has no stamp at all; that check runs in
  NSGameManager.Start.
- `Editor/NSSceneAutoRebuild.cs` (`[InitializeOnLoad]`): reads the stamp directly from the scene file.
  - On Play (ExitingEditMode), if the lesson scene or the launcher scene is open and the stamp is stale, it cancels
    Play, saves the other open scenes, rebuilds the lesson scene, restores the scene setup and starts Play again.
  - It also rebuilds when the lesson scene is opened, or when the scene is already open after a script reload.
  - If the build fails, it logs "AUTO-REBUILD FAILED - Play was cancelled".
  - It never runs in batchmode.
- The builder deletes everything in the generated folders (Art/Models, Art/Materials, Art/Textures, Prefabs/*) that the
  current build did not write. This removes old leftovers such as PF_NS_SmashPad, NS_SmashPadSphere, the old boundary
  meshes and NS_TrackTiles.
- Meshes, materials, textures and prefabs are overwritten on every build, as before.
- Validate Scene now fails on:
  - a missing or old stamp;
  - a station with no floor label or more than one;
  - a window that is not on its pad and column, or that stands off the walkway;
  - a kiosk card that is not centred at about 1.4 m;
  - a kiosk that is not 2-3 m from START;
  - a HUD that is too big or too central.

### Ground and labels
- The walkway is one continuous surface, 3 m wide with no tiles and no gaps (`NSMeshFactory.Walkway`). A thin white line
  crosses the lane at every station; corner stations get a diagonal line (`NS_StationLines`).
- Each station has exactly ONE flat floor label ("15 m"). It sits on the inner half of the lane, and its top points in
  the direction you arrive from, so it reads upright as you walk toward it (`NSSceneBuilder.FloorLabelPose`).
- The station anchor is now an empty transform, so the stray ring markers are gone.

### Kiosk and HUD
- Kiosk cards (mission, question dialog, keypad, route map) are all centred at 1.4 m
  (`NSSceneBuilder.KioskCentreY`). The header sits just above the cards, at 2.1 m.
- The mission card shares its slot with the dialog and keypad: NSKiosk hides it while either one is open.
- The kiosk stands 1.6 m ahead and 2.1 m to the inner side of the learner, which puts it 2.6 m away, over the garden.
  Near corners it slides along the track so it never stands on another side's walkway. A new EditMode test checks this
  at every 2.5 m in both directions.
- The HUD is small (37 cm wide, 0.0006 m per pixel) and sits at the lower edge of the view, about 35 degrees below the
  gaze line and tilted toward the eye. The orange odometer is still on the left wrist.
- Eye height: the rig is in Floor tracking mode, so the Quest uses the real head height. The desktop fallback uses 1.6 m.

### Verification
- Unity stayed open the whole time (PID 45944, "Teaching_And_Learning - Distance_And_Displacement"), so no batchmode run
  or real render was possible.
- All four assemblies compile with Roslyn.
- EditMode: 43/43 pass offline (42 earlier tests plus the new kiosk test).
- `Editor/NSSceneScreenshots.cs` renders five PNGs from 1.6 m eye height: START along the track, START toward the
  kiosk, the 10 m station, the 20 m corner and an overview. Run it from
  Tools > Distance And Displacement > Number Smash > Render Verification Screenshots, or in batchmode WITHOUT -nographics:
  `-executeMethod DistanceDisplacement.NumberSmash.Editor.NSSceneScreenshots.RenderFromCommandLine -nsShotDir <folder>`.

### What the user must do
Switch back to Unity and let it recompile. The open lesson scene is stale, so it rebuilds automatically, and pressing Play
also rebuilds it first if needed. Build Scene can still be run by hand. Then run Validate Scene.

### Follow-up: verified in the open Editor and simplified (2026-12-03)
- The auto-rebuild ran inside the open Editor after each recompile. The source hash is now captured at compile time, so
  an edit that has not been compiled yet can never be stamped as current.
- `Editor/NSEditorFileTrigger.cs`: a file trigger polled every 2 s, only when the Editor is idle and not in Play mode.
  Drop one of these files into Temp/NumberSmashShots/:
  - `request.txt` renders the 5 PNGs;
  - `validate.txt` writes `validate_result.txt`;
  - `rebuild.txt` runs Build Scene;
  - `refresh.txt` refreshes the asset database.
  It refuses to run if another open scene has unsaved changes.
- Validate Scene: VALID, 51 checks passed, 0 errors, 0 warnings.
- Simplified:
  - HOW TO PLAY is a short 4-line sign outside the rails to the right of START, away from the kiosk. It no longer
    repeats the current task.
  - The kiosk shows one card at a time: a title and one short sentence, in larger text. The floating "NUMBER SMASH VR"
    header is gone.
  - The HUD has three lines: odometer, blue arrow, target. A hint strip appears only while a hint is showing.
  - Hints appear only on the HUD, not on the kiosk or the wrist.
  - Removed the floating lanterns, the ambient motes, the rainbow and the mascot's mirrored speech sign.
  - Fewer garden and island props: 24 and 30 instead of 70 and 60, kept 2 m back from the lane.

## Floating windows (scene v6)

- The numbered glass windows now float in the air: the per-station "Window stand" (ground pad + column) is gone from
  `NSSceneBuilder.World.cs`, and `NSStation.plinth` plus the stand meshes (`NS_WindowPad`, `NS_WindowStand`) were removed.
- Height is unchanged: the window centre sits at `NSComfortOptions.StandingGlassHeight` (1.2 m); the seated toggle still moves
  it via `NSStation.SetGlassHeight` (now just moves the window, nothing underneath).
- Hover motion (`NSNumberGlass.Hover`): the *visual* child bobs +/-0.06 m at ~0.4 Hz (peak ~0.15 m/s) with a slow yaw/tilt
  sway of at most 2 degrees; each station has a golden-angle phase offset so neighbours never move in sync. It stops when the
  window is broken (visual hidden, Update returns) and resets to rest on `Restore()`.
- Punch gate unaffected: the root transform, trigger collider and `FaceNormal` (root +Z, read live each contact) never move;
  punch speed is rig-relative fist velocity. The collider was made 0.12 m taller so it covers the whole bob range.
- No ground shadow/glow blob added (avoids extra floor circles); floor "N m" labels kept. NSComfortOptions has no
  reduced-motion toggle, so none is wired.
- Validation: the stand check is replaced by "Every window floats at punch height over the walkway (no stand), gentle bob
  covered by its collider". `NSSceneVersion.Current` = 6.

## v7: level instruction pop-ups and the sunny-park environment

**Instruction pop-up (`Runtime/UI/NSInstructionPopup.cs`)**
- When each challenge starts (including L3 Race A, Race B and the Round Trip Boss, plus the Final check), a world-fixed window pops up 1.8 m in front of the learner at eye height, facing them. It is placed once and never follows the head. It scales and fades in with a soft chime (`NSAudioBank.PlayPopup`).
- It shows the level title ("Level 1: Distance"), the challenge name, a one-line concept (`NSLevelInfo.OneLine`), YOUR TASK (the challenge's `Mission`) and an optional tip (Hint1 when the plan gives hints, or "odometer hidden" in Level 2).
- It closes by itself after 7 s, when GOT IT is pressed (XR ray or poke; mouse in desktop mode), or when the learner's head moves more than 0.75 m from where it appeared. The timer stops while the game is paused. After it closes, the task stays on the HUD "Target:" line. The pause menu's new **Repeat instructions** button shows the last pop-up again.
- The pop-up replaces the blocking level-intro card (LET'S GO!) and the challenge mission card (READY!). The 3-2-1-GO countdown starts 3 s after the pop-up appears, or sooner if GOT IT is pressed. The kiosk's mission card is hidden while the pop-up is open, so only one instruction display shows at a time.
- Validation adds one check: exactly one pop-up exists, it is not under the head-follow group, it has a canvas with a tracked raycaster, its timeout is 6-8 s and its spawn distance 1.6-2.0 m, and it is wired to the kiosk, the game manager and the pause Repeat button. The PlayMode smoke test now checks for the pop-up instead of clicking the two removed cards.

**Environment (Editor/NSSceneBuilder.Park.cs, .World.cs, .Art.cs; NSMeshFactory.Park.cs)**
- Sky: the project's CC0 Poly Haven HDRI (`Game_Assets/DistanceTimeGraph/Textures/Realistic/DTG_Sky_PartlyCloudy_4k.hdr`) is decoded in the editor into a 2048x1024 LDR panorama (`T_NS_SkyPanorama`) for Skybox/Panoramic. The sky is rotated so the sun stands behind and to the right of a learner at START. The directional light, the linear fog colour and the trilight ambient are taken from the sky.
- Surfaces generated from project textures and saved in Art/Textures at 512-1024 px:
  - Lawn: the spa track pack's `grass-detail19.png`, graded greener, with a generated normal map and a large-scale detail-noise map to hide tiling.
  - Walkway: stone pavers built from the DTG concrete photo, with a normal map.
  - Fence, benches and kiosk base: DTG wood planks.
  - Border, kerbs and portal: DTG concrete.
- Vegetation: HQP Low Poly Trees and Vegetation prefabs, placed by reference. There are 138 instances (about 79k triangles): oak and birch trees near the square, fir and oak trees fading into the haze, bushes, flowers and rocks. All of it is kept off the track, the portal approach and the How-to-play board. Every instance uses one shared, slightly desaturated material, so static batching merges it into very few draw calls.
- Removed: the floating island, the islets, the waterfalls, the pastel clouds and cloud sea, the mushrooms, the crystals and the glowing trims. The side colours are now painted kerb lines. The centre is a flat lawn with a paved N/E/S/W compass plaza (nothing tall, so the 6 cm blue arrow stays visible). Four benches and four lamp posts were added outside the fence.
- Glass windows: frosted pane, no gems or crest, calmer idle rim glow. The window numbers and floor labels use an outlined TMP material (`M_NS_FontOutlined`) so they stay crisp.
- Track, stations, colliders, label poses and kiosk placement are unchanged. NSSceneVersion is now v7.
- Quest notes: there are no post FX. The sun is the only shadow caster, and the project's Mobile URP asset limits its shadows to 50 m, one cascade, 1024 px (that asset is outside the feature and was left unchanged).

## v8: three fixed levels, OK-only pop-ups, West compass (2026-12-03)

**Flow (NSGameManager, NSLevelData).** Exactly three levels, the same for every student, with no sub-challenges, warm-ups, races, boss or final check. Each level runs in this order:
1. Intro pop-up with OK.
2. Walk and PUNCH the named windows in order. A wrong window shows "Not this one — go to window X".
3. Measurement question(s): multiple choice on the world-fixed kiosk. A wrong option shows its own hint, then the learner tries again.
4. Reveal pop-up with OK. Leg lengths float over the orange path, and the blue arrow is labelled (for example "10 m West").
5. Concept question.
6. Level-complete pop-up with OK, then the next level.

After Level 3 a summary shows the score per level (questions right first try).

| Level | Walk | Questions |
|---|---|---|
| 1 Distance | START → 15 → 5 (25 m) | l1_q_distance, l1_q_back |
| 2 Displacement | START → 20 (West) → 10 (30 m, 10 m West) | l2_q_displacement, l2_q_lap |
| 3 Distance vs Displacement | START → 40 (40 m, 28.3 m South-West), then on to START (80 m, 0 m; the odometer keeps counting) | l3_q_far_distance, l3_q_far_displacement, l3_q_lap_distance, l3_q_lap_displacement, l3_q_rule |

**Pop-ups (NSInstructionPopup).**
- No timer, no timer bar, no closing on walking away, and no 3-2-1 countdown. Each pop-up stays until OK.
- The layout is a title, a body, an optional YOUR TASK block, and an OK button.
- Pause → **Repeat instructions** re-shows the current level intro. Any pop-up that was waiting comes back after OK (`ShowOver`).
- Pause → Restart level / Start over.

**HUD.** It stays visible while walking and has three lines:
- "Odometer (distance): 25 m"
- "Blue arrow (displacement): 10 m West"
- the task line ("Go to window 15 and PUNCH it")

While a question is open, the HUD, the wrist odometer and the world arrow label show "?". The numbers come back in the reveal.

**Compass.** START → window 20 (+X) is West, so +Z is South (`NSDirectionUtil`). The track did not move.
- The plaza letters were relabelled.
- A new standing sign "W ← → E" (with "← to window 20 / to START →") stands beside the first side at (9, 0, -2.7).

**Removed.** NSNumberKeypad, NSMiniMap, NSRouteRecord, NSReturnPad (and its prefab and material), NSAnswerCheck/NSAnswerParsing, NSPlanData (the plan), free-route goals, and stars/combo. NSStateMachine was trimmed to: Intro, Instructions, TravelAndSmash, Answer, Result, NextLevel, Completed, Paused.

**Question bank.** `Tools~/make_bank.py` regenerates `StudentData/distance_displacement/question_bank.json` and `NSQuestionBankDefaults.cs`. It contains 9 choice questions with the same schema. Unity reads the StudentData bank (falling back to the defaults). Validation checks that the two copies match.

**Agent.** `modules/distance_displacement` is now **report-only** (like rest_and_motion), because the game reads no plan.
- models.py holds the new ids, `WRONG_OPTIONS` (first wrong option → misconception) and the report.
- build/heuristic/prompts/rules were removed.
- Tests were rewritten.

**Tooling.** New `Editor/NSEditorTestTrigger.cs`: `tests_edit.txt` / `tests_play.txt` in Temp/NumberSmashShots run the Test Runner in the open Editor and write `tests_*_result.txt`. To support this, the Editor asmdef now references UnityEditor.TestRunner.

**Scene version.** `NSSceneVersion.Current = 8`.

**Verification (Unity was open; all runs used the file triggers).**
- Compile: 0 errors.
- Build Scene: OK.
- Validate: **VALID, 44 checks, 0 errors, 0 warnings**.
- EditMode: **40/40 pass**.
- PlayMode: 2/3 pass, including the new end-to-end `LevelOneFlow`:
  - the intro stays open for more than 8.5 s and starts nothing until OK;
  - the walk starts right after OK;
  - the HUD stays live;
  - a wrong window gets the gentle hint;
  - the question hides the numbers;
  - a wrong option shows its hint, the right option opens the reveal ("15 m + 10 m = 25 m"), then the concept question, then level complete with a score of 1/2.
- PlayMode failure: `UntrackedHeadsetUsesDesktopFallback` fails on the glove-visibility assertion (glove active while its sensor reports inactive). This happens in the open Editor with Quest Link, is about the glove/desktop fallback rather than this redesign, and was not resolved.
- Agent tests: `python -m pytest Agent/tests`: **150 passed**.

**Renders** (`Temp/NumberSmashShots/`):
- 01–05: the track, the kiosk, the compass sign, 10 m, the 20 m corner
- 06: the Level 1 intro pop-up
- 07, 07b: the Level 1 question panel, and the same panel with its hint
- 08: the Level 2 reveal on the track ("10 m West", "20 m"/"10 m" tags)
- 09: the Level 2 reveal pop-up
- 10: overview

**Not verified:** a headset play-through, and Levels 2 and 3 end to end in Play mode (they are covered by EditMode walk simulations and validation).

## v9: adaptive between sessions (2026-12-03)

Number Smash now adapts **between sessions**, in the same way as the eight other adaptive modules. After a session,
`python -m tutor_agent plan <id>` (or `watch`) writes `students/<id>/distance_displacement/plan.json`. The game reads
it at session start. If there is no plan, the player is a guest, or the plan is bad, the original v8 lesson plays.
The flow is unchanged: three levels, each with intro + OK, walk + punch, measurement question(s), reveal, one concept
question, then level complete.

**Walk tiers (NSLevelData, mirrored in the agent's models.py `CHALLENGES`).** Each level has three walks. Tier 1 is
the v8 walk.

| Level | tier 1 | tier 2 | tier 3 |
|---|---|---|---|
| 1 Distance | 15 → 5: 25 m | 25 → 10 → 20: 50 m | 35 → 15 → 25: 65 m (round a corner) |
| 2 Displacement | 20 → 10: 10 m West | 30: √(20²+10²) = 22.4 m South-West | 50 → 35: 25 m South-West (15-20-25) |
| 3 Distance vs Displacement | 40 (40 m / 28.3 m), then on to START (80 m / 0 m) | 30 → 10: 50 m vs 10 m West | 25 → 5 → 45: 85 m vs 25 m South-West |

- Each answer is computed from the track geometry in C# (`Finish`) and in Python (`walk_outcome`), and checked
  against the bank by tests and validation.
- `NSLevelData.Level(n)` still returns the original level. `Level(n, tier, conceptQuestion)` builds a planned level.

**Question bank.** `Tools~/make_bank.py` writes `StudentData/distance_displacement/question_bank.json` and
`NSQuestionBankDefaults.cs`. There are now 23 multiple-choice questions, in two kinds:
- **Measurement questions** (`challenge` = walk id, `when` = "after"). There is one set per tier, and difficulty = tier.
- **Concept questions** (`challenge` = "", `when` = "concept"). There is a pool of three per level, with difficulty
  1, 2 and 3:
  - Level 1: `l1_q_back`, `l1_c_odometer`, `l1_c_three_legs`
  - Level 2: `l2_c_direction`, `l2_q_lap`, `l2_c_path`
  - Level 3: `l3_c_equal`, `l3_c_lap`, `l3_q_rule`

Every wrong option has its own hint and a misconception code. The new codes are `never_equal`, `direction_ignored`,
`path_matters` and `label_as_displacement`. The v8 questions keep their text, with two exceptions:
- Two `l1_q_back` hints no longer quote the tier-1 numbers, because that question can now follow any Level 1 walk.
- Measurement-question difficulty is now the walk's tier (1 for all the v8 measurement questions).

`NSQuestionBank.Errors` now accepts `challenge` = "" (concept question). It also checks that a measurement question's
walk is on its level and that difficulty is 1-3.

**Plan (`Runtime/Levels/NSPlan.cs`, the C# copy of the agent's `rules.py`).** `NSPlan : PlanHeader` has
`levels[{level, tier, walks, questions}]`, `questionIds` (the concept question of Level 1, 2 and 3, in order) and
`startLevel`. `NSPlanLoader.Sanitize` repairs a plan like this:
- A tier outside 1-3 is clamped.
- A repeated or unknown level is dropped.
- When `walks`/`questions` disagree with the tier, the tier wins (the mismatch is noted in the fixes).
- A concept question that is not in its level's pool falls back to that level's default.
- A bad `startLevel` becomes 0.

**Game.**
- `NSSessionRecorder.Begin` loads the bank, then the plan, and opens the log under the plan's id (`<id>-default`
  without a plan, as in the other modules) with the plan's start level.
- `NSGameManager` plays `Plan.Level(n)` (tier + concept question) and starts at `Plan.startLevel`. "Start over" goes
  back to that start level. The summary shows "already mastered" for a level the plan skipped.
- Each attempt logs `variantId` = the walks (e.g. `l1_walk_2`), so the tier is traceable, plus a new value `tier`.

**Agent (`modules/distance_displacement`, no longer report-only).** The module adds `models.py` (DDPlan, DDDecision),
`build.py`, `heuristic.py`, `prompts.py` and `rules.py`. `play_scores` adds per level `lastTier`/`tiers`,
`misconceptionsByLevel` and `lastSessionQuestionIds`. The rule-based plan works like this:
- **Tier, per level.** Look at the latest run of that level:
  - every question right first try: one tier up (maximum 3);
  - at least half right: the same tier;
  - fewer than half right: one tier down (minimum 1);
  - level not played: tier 1.
- **Concept question, per level.** The first rule that separates the pool decides:
  1. Prefer a question whose wrong options name a misconception the student showed in that level.
  2. Avoid a jump of 2 difficulty steps.
  3. Avoid questions asked in the last session.
  4. Prefer the difficulty closest to the concept's mastery (the level's tier when the concept was never tested).
  5. Prefer the weakest concept.
- **Start level.** A level is skipped only when it is strong at tier 3 with all answers right, and the core skip
  check (passed in 2+ sessions) allows it.

The LLM (Foundry) decides when it is configured and is validated by `plan_errors`, which checks:
- the tier range;
- that walks and measurement questions match the tier;
- that the tier's questions are in the bank;
- that `questionIds[i]` is in Level i+1's concept pool.

The teacher report (`report.py`) now shows the tier reached per level. The plan's teacherNote gives, per level, the
tier played, the score, and the tier for next time.

**Scene version.** `NSSceneVersion.Current = 9`. The layout is unchanged; the bump records the adaptive lesson.

**Verification (Unity open; file triggers).**
- Compile: the NumberSmash assemblies compiled with 0 errors. At the time, the Rest & Motion files (another agent's
  work) had transient errors; those files were not touched.
- Build Scene: OK.
- Validate: **VALID, 68 checks, 0 errors, 0 warnings**. The new checks cover:
  - every tier's anchors;
  - each walk's outcome against its questions' stored answers;
  - the concept pools;
  - the StudentData bank copy, now also compared on level, difficulty, challenge, concept and hints;
  - the v9 stamp.
- EditMode: **47/47 pass**. The new tests are:
  - `NSPlanTests`: agent plan parsing, the default/guest/bad-JSON fallback, the repairs, and the pools and tiers;
  - `EveryTierWalkMatchesItsQuestions`: every tier walked with the headset locomotion model, with the right option
    equal to the measured value;
  - `TierWalksExactValues`.
- PlayMode: 2/3 pass, including `LevelOneFlow` (a guest gets the default lesson). `UntrackedHeadsetUsesDesktopFallback`
  fails with the same glove assertion as in v8; it is unrelated to this change.
- Agent: `python -m pytest Agent/tests`: **160 passed**. The module has 20 tests: the heuristic path, validation
  failures, an LLM repair loop, and a round trip (demo session → plan → next session on the new tiers → plan).
- End to end, on a scratch copy of StudentData with the real student_05 session (L1 2/2 on tier 1, L2 1/2, left during
  Level 3), `--no-llm plan student_05` gave:
  - tiers 2/1/1;
  - concept questions `l1_c_three_legs`, `l2_c_direction`, `l3_c_equal`;
  - start Level 1.

**Not verified:**
- A headset play-through of the tier 2/3 walks. They are covered by EditMode locomotion simulations and validation.
- A Play-mode run with a student plan on disk.
