# Sky Bridge – Non-Uniform Motion (VR)

Replaces the earlier roller-coaster lesson. Spec: `Docs/Non Uniform Motion/Non_Unifrom_Motion_plan.md`.
Scene: `Assets/Scenes/Non_Unifrom_Motion.unity` (exact misspelling kept). Feature root: this folder.

## Build, validate, play

- **Tools ▸ Sky Bridge ▸ Build Scene**: idempotent; it removes `SkyBridge_Root` (and the retired `NonUniformMotionVR_Root`), then rebuilds the data, materials, meshes and the whole scene.
- **Tools ▸ Sky Bridge ▸ Validate Scene**: one camera, AudioListener, XR Origin, interaction manager and EventSystem; no missing scripts; bindings; 12 variants with exact totals; straight lane; Build Settings and XR loader report.
- **Tools ▸ Sky Bridge ▸ Dependency Audit**: assembly references, outside references and scene dependencies.
- **Tools ▸ Sky Bridge ▸ Create or Update Data**: writes only the data assets.

## Hierarchy

```
SkyBridge_Root
  Systems      XRInteractionManager, EventSystem (XRUIInputModule), XRInput, XRModeSelector, GuidedTraversal, Comfort,
               Haptics, Audio, InputRouter, NextTopicRouter, LevelDirector, SceneBindings, GameFlow, Bootstrap
  Player       XROrigin > CameraOffset > Main Camera (+ Fade, ComfortVignette), LeftController, RightController (UI rays); DesktopFallback
  Environment  Lighting, StartIsland, GoalIsland (moved to x = D per level; portal), FloatingIslandBackdrop, DistantClouds
  MeasuredRoute LaneOrigin (+Z lane, deck top y = 0) > StartAnchor, EndAnchor, SpanPool (6); CollapseFragmentPool (48); ReplayController; ComfortRouteMarker
  WorldUI      HUD, Message, Briefing, FormulaPopup (+ Keypad), LevelComplete (+ Evidence), Failure, LifeQuestion, FinalQuiz, Pause
```

Every reference is wired by the builder through `SkyBridgeSceneBindings`; nothing is looked up at runtime.

## Code

| Assembly | Folder | Notes |
|---|---|---|
| `…SkyBridge.Runtime` | `Scripts/Runtime/{Core,Data,Motion,Gameplay,Input,UI,Replay,Audio}` | No XR dependency. References StudentData, Input System, TMP, uGUI. |
| `…SkyBridge.XR` | `Scripts/XR` | XRI/OpenXR controller buttons (`SkyBridgeXRInputSource`) and headset/desktop selection (`SkyBridgeXRModeSelector`). |
| `…SkyBridge.Editor` | `Scripts/Editor` | Data, material, mesh, UI, environment, XR rig and scene builders; validator; audit. |
| `…EditModeTests` / `…PlayModeTests` | `Tests/` | 38 EditMode cases; PlayMode flow tests on the real scene. |

Pure logic (unit-tested): `SkyBridgeMath`, `SkyBridgeVariantValidator`, `SkyBridgeVariantDeck`, `SkyBridgeSimulationClock` / `SkyBridgeManualClock`, `SkyBridgeMotionModel`, `SkyBridgeRepairController`, `SkyBridgeIntervalRecorder`, `SkyBridgeLifeController`, `SkyBridgeRecoveryQuestionController`, `SkyBridgeFinalQuizController`, `SkyBridgeAssessmentRouter`, `SkyBridgeStateTransitions`.
`SkyBridgeGameFlow` is the only class that changes state.

## Science and timing

- Each span has a constant speed, so its average speed is that speed. Every span lasts 5 s. Level targets: **L1 20 m / 15 s, L2 40 m / 30 s, L3 60 m / 30 s** (L2/L3 use six 5 s spans so speeds stay at 1–3 m/s, comfortable for gliding in VR).
- **Answering:** each gap offers three lengths: the correct d = v × t and two typical mistakes (v + t when it is not too close to the answer, otherwise 2d, d/2, t ÷ v or d + t). Pick one, then BUILD LINK (one commit per gap). A wrong pick collapses the bridge.
- **Crossing is automatic:** after Start, and 0.5 s after each link is built, you cross by yourself; there is no Cross button.
- Position is computed analytically from the motion clock: x = xStart + v·(t − tStart). The clock stops exactly on each span end, so the recorded totals are exact whatever the frame rate.
- **Motion time** runs only while crossing. Solving, building, feedback, the fall, life questions and pause are outside it (HUD: "Paused for repair").
- The evidence replay runs the whole journey in the level's motion time on its own clock with a ghost marker, dropping a tick at every equal-time boundary. It never affects score or lives.

## Variants (all validated: totals, counts, speeds ≤ 3 m/s, not uniform)

| ID | Δt | Distances (m) | Intact spans | Accent |
|---|---:|---|---|---|
| L1-A | 5 s | 4, 6, 10 | 1 | Cyan |
| L1-B | 5 s | 6, 10, 4 | 1 | Amber |
| L1-C | 5 s | 8, 4, 8 | 1 | Teal |
| L1-D | 5 s | 4, 8, 8 | 1 | Violet |
| L2-A | 5 s | 5, 10, 5, 10, 5, 5 | 1, 5 | Cyan |
| L2-B | 5 s | 10, 5, 5, 5, 10, 5 | 1, 4 | Amber |
| L2-C | 5 s | 5, 5, 10, 5, 5, 10 | 2, 5 | Teal |
| L2-D | 5 s | 5, 10, 10, 5, 5, 5 | 1, 6 | Violet |
| L3-A | 5 s | 5, 10, 15, 10, 5, 15 | none | Cyan |
| L3-B | 5 s | 10, 15, 5, 5, 15, 10 | none | Amber |
| L3-C | 5 s | 15, 5, 10, 10, 15, 5 | none | Teal |
| L3-D | 5 s | 10, 5, 15, 15, 5, 10 | none | Violet |

Canonical answers: L1 6, 10; L2 10, 5, 10, 5; L3 5, 10, 15, 10, 5, 15 (recomputed from v × t in tests).
The variant deck is shuffled: unseen variants first, never the one just played. Canonical A comes first for a new learner, and a plan's order is used when one exists.

## Wooden bridge, plank build and free fall

- **The bridge.** Each span is wooden planks (pitch 0.3 m, exactly filling the span's data length) laid on two beams, with rope rails and four posts whose caps glow in the level's accent colour. An invisible collider covers exactly the analytical extent. A cloud sea lies about 21 m under the bridge.
- **The build.** After a correct answer the link builds **one plank after another**, `plankInterval` 0.045 s apart; a 3 m link takes about 0.6 s. Each plank drops in from above with a twist, lands with a small overshoot and glows in the accent colour as it cools to wood. Each landing makes a wooden knock, a spark burst and a light controller tick. The beams grow underneath as the planks land, and the rails and posts appear when it is done. The collider is enabled only after the last plank.
- **The free fall** (default). On a wrong answer:
  1. A crack sound, a red vignette and splinters bursting from under your feet; for 0.4 s the planks shudder.
  2. The whole bridge breaks loose, nearest you first, and you drop with it under gravity (up to 22 m/s).
  3. Wind rises with your speed, camera-motion speed streaks rush past, and the vignette narrows.
  4. After 2.4 s you sink into the cloud sea and fade to cloud white, then fade in on the start island, where the failure panel appears.

  The camera is never rotated, and none of this is motion time. Pause ▸ "On a collapse" switches to **Fade only** for comfort: no fall, the view fades to black. B/Y skips the fall.

## Lives and routing

- Each level session starts with two **locked** hearts. A correct concept question (R1–R8, the level's preferred ones first) earns one specific heart. A wrong answer makes that heart unavailable. An earned heart is spent once. Hearts never recharge and never transfer to the next level.
- A wrong length collapses every measured deck (colliders first), shows a red vignette, then fades to the start island. Only after that does the failure panel appear, showing the entered value, the required value and the substitution. The available options are Use life & retry, Earn a life, or Restart level / LEVEL FAILED. Every retry uses a different variant.
- Final check (3 questions, Submit only when all are answered): 3/3 shows TOPIC COMPLETE and loads `Velocity` (it is in Build Settings). 2/3 keeps Level 1 and repeats Levels 2–3. 0–1/3 repeats all three levels.

## Controls

| Input | Action |
|---|---|
| Controller ray + trigger (either hand) | Press any world button: length choices, Build Link, Next, answers |
| Thumbstick flick (either hand) | Up/left or down/right moves the highlight through the length choices or a life question's answers (wraps; one step per flick) |
| A / X (primary) | Confirm the one valid action (builds the highlighted length at a gap, submits the highlighted answer, Start, Next…) |
| B / Y (secondary) | Formula help at a gap; skip the fall presentation |
| Menu | Pause / resume (there is also a Pause button on the HUD) |
| Desktop testing | Mouse click on UI, keys 1–3 or arrow keys pick a length, Enter/Space, Esc/P, right-drag to look |

So a whole level can be played with the stick and A/X alone, without pointing. The gap panel shows these controls under BUILD LINK. Controller pulses use the XR input-device haptics that OpenXR supports on Quest Touch controllers. If the OpenXR session starts late (for example after the VRLaunch loader restart), the lesson switches to headset mode as soon as the headset appears, at any time.

No free locomotion: the lesson moves the XR Origin along the lane. Two presentations, chosen on the briefing or the pause panel:
- **Glide** (default): the origin slides along the lane with a comfort vignette.
- **Marker + fade**: a marker crosses the span while you stay put, then the view fades to the span's end. Times and distances are identical in both.

A collapse is a free fall by default; the pause menu offers fade only. If the head moves more than 0.9 m from the play-space centre during a crossing, the crossing pauses with a warning.

## Personalisation agent and session log

- The module key is still `non_uniform_motion`.
- `plan.json` still loads: `levels[].variants` orders the variants (ids unknown to Sky Bridge are dropped) and `levels[].focusTip` shows the level's focus line. The roller-coaster `distanceTip`/`timeTip` fields are ignored.
- Each attempt is logged: success, or `wrong_length` with `fix`, `entered` (the chosen length), `choice` (its index), `required`, `speed`, `duration`, `fixesBefore`; or `restarted`.
- Final-check ids are `final_L1`, `final_L2`, `final_L3`. Answers are logged as authoring-order indices (0 = correct).
- **Agent/tutor_agent/modules/non_uniform_motion was not changed.** Its rules and prompts still describe the roller coaster and should be updated to these variant ids, reasons and concepts.

## Third-party assets

`Tools/DownloadSkyBridgeAssets.ps1` + `Tools/SkyBridgeAssetManifest.json` fetch the allowlisted Kenney CC0 packs into `ThirdParty/`, caching archives in `Library/SkyBridgeAssetCache`. On the build machine (2026-12-01) every download failed: the network proxy's TLS certificate for kenney.nl was untrusted. `ThirdParty/ASSET_PROVENANCE.md` records the failure.

Instead, the scenery uses **40 curated models copied from the project's HQP "Low Poly Trees and Vegetation" pack** into `ThirdParty/HQP/Models` (plus its `ColorGrid` and `BirchTreeTexture` textures); the original pack folder is untouched. They dress themed islands: Meadow Landing (start), Portal Ruins (goal, stone circle), Autumn Grove, Pine Peak, Crystal Isle, Windmill Farm, Tropical Lagoon, Mushroom Isle, Stone Circle, plus a drifting hot-air balloon, circling birds, bobbing rocks and a cloud sea (`SkyBridgeAmbientMotion`). Islands, crystals, windmill, balloon and the portal are procedural; UI tones are synthesised. If the Kenney download is ever run, the builder also uses those packs.

## Not verified

- No headset was tested. OpenXR loaders are set (Standalone and Android), but every headset check in §17 is **Not tested – hardware unavailable in this session**: stereo rendering, tracked controllers, ray UI, comfort, frame rate.
- The PlayMode tests (updated for choices and auto-crossing) compile but were not run through the Test Runner. The same flows were exercised in Play mode: all three levels with correct choices, collapse and recovery, final check 3/3.
- `Assets/Scenes/Non_Unifrom_Motion.unity` is not in Build Settings. Add it to include the lesson in a player build.
