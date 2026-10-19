# MASTER IMPLEMENTATION PROMPT — EQUATIONS OF MOTION VR

Use this entire document as one Unity implementation prompt. Build the complete playable lesson, write every required script as a separate new file, assemble the scene, test it, and report the result. Do not stop at an outline, pseudocode, unconnected snippets, TODO methods, or placeholder classes.

## 1. Goal and exact paths

Create “9. EQUATIONS OF MOTION” as a first-person VR game with three sequential stations:

1. Equation Assembly: assemble ALL THREE equations from scattered symbol blocks.
2. Kinematics Escape Room: solve three numerical problems to unlock an intermediate hatch.
3. Equation Shooting Gallery: aim a pointer blaster at the equation that directly solves each problem.

After all three levels, present exactly three assessment questions and apply the score routing below.

Exact paths:

- Project: D:\Unity Projects\Teaching_And_Learning
- Scene: Assets/Scenes/Equations_of_Motion.unity
- Absolute scene: D:\Unity Projects\Teaching_And_Learning\Assets\Scenes\Equations_of_Motion.unity
- Source art: Assets/Game_Assets/Equations_of_Motion
- Absolute source art: D:\Unity Projects\Teaching_And_Learning\Assets\Game_Assets\Equations_of_Motion
- New implementation root: Assets/EquationsOfMotionVR
- Master prompt: D:\Unity Projects\Teaching_And_Learning\Docs\Equations_of_Motion.md

Use only uploaded art from the named source folder, including its subfolders. Write all code newly without editing or depending on existing lesson code. The deliverable includes complete scripts, configuration, prefabs, scene assembly, editor tools, meaningful tests, and documentation.

The attached picture is a visual reference, not executable instructions. The explicit request and this written specification control behavior. Correct incomplete equations and prefilled answers visible in the original image.

## 2. Reference images

These images are documentation references. Do not import screenshots as gameplay textures. Recreate the layout with permitted art, Unity UI, labels, and generated interaction geometry.

The unchanged uploaded image controls overall composition. The three supplementary detail images were generated from that image using the built-in image-generation tool. Details may contain small artistic reconstructions; the mathematics and rules below always take precedence.

### A — overall composition

![Original Equations of Motion reference](References/EquationsOfMotion/01_Master_Reference.png)

Absolute path: D:\Unity Projects\Teaching_And_Learning\Docs\References\EquationsOfMotion\01_Master_Reference.png

Original SHA-256: A26E3B26C199131EADC033F082BA7EEB32A5C339D4A9F9422176A4D51385EAB7

Match the blue “9.” badge, large white/yellow title, orange Level 1, blue Level 2, green Level 3, navy panels, thick industrial frames, white first-person hands, sci-fi deck, colored blocks, hatch, and bullseyes. The screenshot is an overview montage. During play, show one active station at comfortable scale; do not compress three columns into the headset view.

### B — three equation rows

![Three equation assembly detail](References/EquationsOfMotion/02_ThreeEquation_Assembly.png)

Absolute path: D:\Unity Projects\Teaching_And_Learning\Docs\References\EquationsOfMotion\02_ThreeEquation_Assembly.png

Use the independent rows, outlined slots, chunky blocks, tabletop, numbered badges, and Check All button. Complete captions in this detail explain the intended final state; hide them in assessed gameplay until success or a requested hint. Loose-block colors in the concept are not an authoritative inventory. Use semantic token IDs below.

### C — problem-solving room

![Escape-room problem detail](References/EquationsOfMotion/03_EscapeRoom_Problems.png)

Absolute path: D:\Unity Projects\Teaching_And_Learning\Docs\References\EquationsOfMotion\03_EscapeRoom_Problems.png

Use blank answer boxes, unit labels, green Submit buttons, Known/Unknown/Equation workbench, numeric keypad, and locked hatch. Actual initial status must be “LOCKED — 0/3 SOLVED.” Update from progress; do not copy ambiguous status text.

### D — equation-selection gallery

![Equation shooting gallery detail](References/EquationsOfMotion/04_Equation_Gallery.png)

Absolute path: D:\Unity Projects\Teaching_And_Learning\Docs\References\EquationsOfMotion\04_Equation_Gallery.png

Use the problem board, equally readable plaques, three target discs, safe laser pointer, first-person grip, and round counter. The pointing beam is an aiming cue, not the solution. Never pre-highlight the correct target.

## 3. Verified project facts

At preparation time:

- Unity 6000.5.5f1, revision d16e074b49fd.
- URP 17.5.0.
- Input System 1.19.0.
- XR Interaction Toolkit 3.5.1.
- OpenXR 1.17.1.
- uGUI 2.5.0.
- Test Framework 1.7.0.
- Target scene contains only Main Camera and Directional Light.
- Scene GUID: 3ed529c7c81f4024cb7ea328a3ece69e.
- Scene is absent from Editor Build Settings.
- No glTF importer is declared in the manifest.
- The three GLBs use DefaultImporter.
- The two FBXs use ModelImporter.

Recheck material differences before implementation. Establish API compatibility from installed packages and their local source. Do not install packages or change their versions.

## 4. Allowed asset inventory

### blaster_concept.glb

- 30,635,860 bytes; four nodes; one mesh; one material; three embedded textures/images.
- POSITION, NORMAL, TANGENT, TEXCOORD_0; float attributes and unsigned 32-bit indices.
- No animation or skins.
- SHA-256: defcea76fcee9dc2f617cd005be2d9a34cd01a1ae9585d44d8d60ee2ae640cc8.
- Embedded credit: “Blaster concept,” futaba@blender, CC BY 4.0.
- Embedded source: https://sketchfab.com/3d-models/blaster-concept-bf6f4924beeb434ca5c88fe5c8e10612

Use for the gallery pointer. Normalize it under a clean grip root, add MuzzleAnchor and a simple collider, and preserve the source.

### colored_cubes.glb

- 18,508,924 bytes; four nodes; two meshes; one material; three embedded textures/images.
- POSITION, NORMAL, TANGENT, TEXCOORD_0; float attributes and unsigned 32-bit indices.
- No animation or skins.
- SHA-256: a57df843f9a72f023b5b7b0840332ff327a2dd0197767949a36a1f7e38cb7eab.
- Embedded credit: “colored cubes,” HQ3DMOD, CC BY 4.0.
- Embedded source: https://sketchfab.com/3d-models/colored-cubes-747650969b3a4afebd7b522c33e8609b

Two mesh objects are not proof of individual cube prefabs. Inspect bounds and geometry, then derive a reusable cube visual preserving its material/UV data. Duplicate separate block prefabs and attach readable labels. If reliable separation is impossible, document it and use Unity cube primitives for required interactive blocks while using the supplied cubes as decorative art. Do not download substitutes.

### low_poly-_sci-fi_room_laboratory_free_download.glb

- 600,112 bytes; nineteen nodes; fourteen meshes/materials; one embedded texture/image.
- POSITION and NORMAL; some primitives include TEXCOORD_0.
- Float attributes and unsigned 32-bit indices; no animation or skins.
- Optional extensions: KHR_materials_emissive_strength, KHR_materials_specular.
- SHA-256: 43708ddaecc4fa7e915f1c1117d5b33005d1050442cd86237b81fcb13cdfee4a.
- Embedded credit: “Low poly- Sci-Fi Room Laboratory [FREE] Download,” IQINISO, CC BY 4.0.
- Embedded source: https://sketchfab.com/3d-models/low-poly-sci-fi-room-laboratory-free-download-fc04b621fb484908a4a2b4e2b612358d

Use as the main laboratory/backdrop after local conversion and visual inspection.

### low-poly-laboratory-assets/source/LowPolyLabAssets.fbx

- 1,419,632 bytes; already handled by Unity ModelImporter.
- Inspect the imported hierarchy before selecting tables and props.
- Author, licence, and semantic hierarchy were not established by the audit; do not invent them.

### sci-fi-interior-pack-lowpoly/source/_CombinedAssets_DisplayPack.fbx

- 9,284,512 bytes; already handled by ModelImporter.
- Inspect room, door, floor, wall, and crate components before selecting them.
- Do not assume display-pack geometry is already separated into usable prefabs.
- Twelve supplied PNGs under its textures folder provide diffuse, bump, and emission maps for crates, doors, doorways, floors, and walls.
- Preserve source spelling such as wall_straight_Difuse_00.png.
- Inspect Bump maps; a filename alone does not establish a tangent-space normal map.
- Create derived URP materials under the new root without changing source import settings.

Generate local credits and ThirdPartyAttribution.md from verified GLB metadata, including the supplied source links, CC BY 4.0 link, and notes on modifications. Record unverified FBX attribution without inventing terms. No metadata link needs to be visited or downloaded.

## 5. Isolation boundary

Create new content under Assets/EquationsOfMotionVR. Use namespace TeachingAndLearning.EquationsOfMotion and public-type prefix Eom. Put one public class, struct, enum, or interface in each new .cs file.

Separate Runtime, Editor, EditMode-test, and PlayMode-test assemblies.

Do not modify or depend on:

- Existing C# or lesson systems.
- Source art, textures, materials, or their .meta files.
- Unrelated scenes/assets.
- Packages/manifest.json or packages-lock.json.
- Global XR/input/URP/quality settings.
- Art from other folders or external sources.

Allowed construction resources: uploaded art and local derivatives, installed Unity components, primitives needed for blocks/targets/colliders/frames, procedural line/mesh geometry, UI/TextMeshPro, generated materials, and optional code-generated audio.

The builder may modify only the named scene. Add that scene to Build Settings as the single permitted settings change, preserving existing entries and order. Do not invent a next-topic scene.

## 6. Mathematical truth contract

Display: “These equations apply to straight-line motion with constant acceleration.”

Symbols:

- u: initial velocity, m/s.
- v: final velocity, m/s.
- a: constant acceleration, m/s².
- t: elapsed time, s.
- s: displacement, m.

Equations:

1. v = u + at
2. s = ut + ½at²
3. v² = u² + 2as

Multiplication uses adjacent factors or optional ×. Treat t², u², v², and ½ as individual semantic tokens. Do not confuse t² with 2t or misplace the fraction.

Displacement and velocity are signed along a declared positive axis. Displacement is not always total distance; velocity is not always speed.

For the upward ball, show “positive direction is upward,” use a = −10 m/s² as a rounded educational gravity value, and explain that v = 0 at the highest point does not make a zero. Acceleration remains −10 m/s².

For the no-time equation, square rooting produces a magnitude and needs directional information. Restrict positive-root questions to explicitly continued forward motion. Reject negative radicands; do not conceal them with absolute values.

Gallery questions ask for the equation that directly uses given quantities to find the unknown without introducing another unknown. Avoid ambiguous scored cases, especially a = 0, or accept all genuinely equivalent direct solutions.

## 7. Level 1 — all three assembly rows

All three broken equations appear at once. One or two correct rows do not unlock Level 2.

| Row | Slots | Canonical tokens |
|---|---:|---|
| 1 | 6 | v, =, u, +, a, t |
| 2 | 8 | s, =, u, t, +, ½, a, t² |
| 3 | 7 | v², =, u², +, 2, a, s |

Create 21 blocks:

- v ×1; u ×2; a ×3; t ×2; s ×2.
- v² ×1; u² ×1; t² ×1; ½ ×1; 2 ×1.
- = ×3; + ×3.

Each block has token ID, unique instance ID, front/top label, simple collider, rigidbody, XRGrabInteractable, home position, and current socket reference. Use consistent colors by token identity; never score from color.

Start with empty slots, all required blocks scattered in reachable tray cells, and 0/3 EQUATIONS COMPLETE. Hide full formula captions. Offer optional symbol-definition help.

Interaction:

1. Grab with either hand.
2. Near a slot, show neutral hover.
3. On release, atomically claim an empty slot and snap.
4. Occupied slots retain their block; the new block returns safely.
5. Wrong tokens may occupy slots, allowing meaningful attempted assembly.
6. Validate on CHECK ROW or CHECK ALL.
7. Wrong answers get a conceptual hint, not automatic placement.
8. Verified rows turn green and lock against accidental grabs.
9. Reset Row explicitly unlocks that row.
10. All three verified rows produce LEVEL COMPLETE and unlock Level 2.

Prevent duplicate claims, two-hand races, one block in multiple slots, callback duplication, and lost-block deadlocks.

Accept mathematically equivalent multiplication order within terms: ta in row 1; tu and permutations of ½,a,t² in row 2; permutations of 2,a,s in row 3. Keep equality and additive-term structure fixed. Explain canonical formatting after acceptance. Use structural token-group validation, not unsafe expression execution or label-string comparison.

## 8. Level 2 — escape-room tasks

First attempt has three cards with BLANK inputs:

### A — final velocity

A car starts from rest and accelerates uniformly at 2 m/s² for 5 s. Find final velocity.

u = 0, a = +2, t = 5; use v = u + at; answer 10 m/s.

### B — displacement

A train moves in a straight line at 15 m/s for 4 s with zero acceleration. Find forward-positive displacement.

u = +15, a = 0, t = 4; s = ut + ½at² reduces to ut; answer +60 m.

### C — upward motion

Positive is upward. A ball starts at +20 m/s with constant a = −10 m/s². Find velocity after 2 s.

Use v = u + at; answer 0 m/s. Explain that acceleration remains −10 at the highest point.

The learner marks known quantities, identifies the unknown, selects a direct equation, enters the result, and submits with fixed unit labels beside the box.

Build a shared Known/Unknown/Equation workbench and keypad with digits, minus, decimal, backspace, Clear, and Submit. Accept zero and signed decimals. Reject blank, malformed, NaN, and infinity without consuming a learning attempt.

Score raw numbers using configurable tolerance, for example max(0.05, 0.005 × absolute expected value). Round only for display. Use invariant parsing for keypad input.

Solved cards cannot increment progress twice. Show substitution only after submission or a requested scaffold. Keep the hatch locked until 3/3 tasks are solved. Then animate it safely, show LEVEL COMPLETE, and transition to Level 3 after confirmation or an enabled passage trigger.

This is an intermediate hatch. The final topic exit remains locked until the final assessment permits it.

## 9. Level 3 — equation gallery

Use the supplied blaster as an educational pointer. Three bullseyes carry three equally legible equation plaques. Shuffle equation-to-target mapping each round.

Require one correct round per equation family:

| Round | Given/unknown | Direct equation | Explanation after answer |
|---|---|---|---|
| A | u=10, a=3, t=5; find v | v=u+at | v=25 m/s |
| B | u=4, a=2, t=3; find s | s=ut+½at² | s=21 m |
| C | u=6, a=2, s=16; continued forward motion; find v without time | v²=u²+2as | v=+10 m/s |

Show units on every given quantity and state constant acceleration.

Raycast from MuzzleAnchor with blocking environment, bounded range, target-layer filtering, and one selection per trigger press. No-hit is neutral practice, not an incorrect equation. Use pooled line effects; no physics bullet is required. Correctness follows equation ID, never target color/position.

Wrong selection gives missing-variable/unknown feedback, then replaces that family’s problem with a new equivalent variant and changes target order. Correct selection marks the family solved, explains substitution, and advances. Require all three families to pass.

Offer aim assist and UI/ray alternative so motor skill does not determine physics success.

## 10. Adaptive failure

Every failed educational retry must change layout or numerical evidence.

Level 1: equations stay identical but block positions, row order, and scaffolding change. CHECK ALL failure gives feedback first. Allow Revise This Attempt; choosing TRY NEW SETUP starts a fresh board, resets row progress, and supplies all tokens. Recovering a dropped block is not failure.

Level 2: replace only the failed task with unseen equivalent data; preserve other solved cards.

Level 3: replace the failed family’s problem and target arrangement; retain solved families.

At least three variants per family/layout. Example banks:

- Final velocity: (u,a,t)=(0,2,5)→10, (3,2,4)→11, (2,3,4)→14.
- Zero-a displacement: (u,t)=(15,4)→60, (12,5)→60, (8,6)→48.
- Upward motion: (u,a,t)=(20,−10,2)→0, (30,−10,2)→10, (15,−10,1)→5.
- No-time forward velocity: (u,a,s)=(6,2,16)→10, (4,3,8)→8, (0,2,25)→10.

Use a seeded shuffled bag that chooses unseen IDs before cycling and excludes the immediately previous ID. Persist enough state across reloads.

Hints progress through symbol meaning, known/unknown highlighting, absent-variable explanation, one missing term, and a worked example with different numbers. Never auto-fill the scored answer.

## 11. Popups, final assessment, and routing

Every success shows LEVEL COMPLETE, concept learned, evidence, Continue, and Replay New Setup.

After Level 3, present exactly three questions:

1. u=3 m/s, a=2 m/s², t=4 s. Find v. Correct: 11 m/s.
2. u=2 m/s, a=2 m/s², t=3 s. Find s. Correct: 15 m.
3. u=6 m/s, a=2 m/s², s=16 m; continued forward motion. Which equation finds v without time? Correct: v²=u²+2as.

One at a time, shuffled choices, no pre-submission answers. Later assessments use equivalent validated questions, one per family.

- 3 correct → unlock final exit and invoke next-topic gateway.
- 2 correct → restart Level 2 with new variants, then Level 3 and fresh assessment.
- 0 or 1 correct → restart Level 1 with new layout, then remaining levels and fresh assessment.

Expose optional nextTopicSceneName and completion UnityEvent. If blank or invalid, show TOPIC COMPLETE and invoke the event safely. Do not invent a destination.

## 12. Environment, first-person controls, and comfort

One connected laboratory platform has orange assembly workshop, blue escape bay, and green gallery. Use supplied room, interior, table, floor, door, and prop art after inspection. Generate only missing simple interaction shapes/background silhouettes. No external art.

Panels have navy faces, brown/steel frames, yellow headings, white copy, cyan hover, green success, and red/amber mistake with text.

Calibrate reach and height. Keep grab objects normally 0.7–1.2 m ahead and text at readable distances. For seated play, add row focus or adjustable board height rather than requiring high reaches.

Use installed XRI direct grab and ray UI. One XR Origin, active camera/listener, EventSystem, and XRInteractionManager.

Provide seated/standing recenter, left-handed blaster, toggle grab, snap assist, lost-block recovery, pause, captions, reduced haptics/audio, aim assist, and fade transitions. Preserve headset tracking. No forced camera shake, roll, look direction, or head movement. Doors never push the player.

Desktop mode calls the same command logic: mouse select/drag/click-to-place, keypad/keyboard numeric entry, number choices, mouse gallery aim, Escape pause, R recovery/recenter. Desktop block dragging uses a workspace plane and the same socket rules.

## 13. New architecture and folder tree

State flow:

Boot → Introduction → Assembly → LevelComplete → EscapeTasks → HatchUnlocked → Gallery → FinalAssessment → Remediation or TopicComplete.

Pause overlays the current state and disables scored actions.

~~~text
Assets/EquationsOfMotionVR/
  Runtime/
    Core/
    Data/
    Mathematics/
    Assembly/
    Escape/
    Gallery/
    Input/
    UI/
    Feedback/
  Editor/
    Glb/
    Builders/
    Validation/
  Tests/
    EditMode/
    PlayMode/
  Generated/
    Meshes/
    Textures/
    Materials/
    SourcePrefabs/
  Config/
  Prefabs/
  Settings/
  Documentation/
~~~

Create separate Runtime/Editor/EditMode/PlayMode asmdefs. Presenters display typed state; correctness never comes from UI text/colors. Cache dependencies; no repeated scene-wide Find calls.

## 14. Separate new runtime code manifest

Write every named public type in its own complete file:

| Group | Files |
|---|---|
| Core | EomBootstrap.cs, EomGameFlowController.cs, EomGameState.cs, EomSessionProgress.cs, EomProgressRepository.cs, EomNextTopicGateway.cs |
| Data | EomGameConfig.cs, EomEquationId.cs, EomTokenId.cs, EomEquationDefinition.cs, EomProblemDefinition.cs, EomProblemVariant.cs, EomAssemblyLayout.cs, EomQuestionDefinition.cs, EomLevelResult.cs, EomRetryContext.cs |
| Mathematics | EomKinematicsMath.cs, EomEquationApplicability.cs, EomAnswerEvaluator.cs, EomEquationTokenValidator.cs, EomWorkedSolution.cs |
| Assembly | EomAssemblyController.cs, EomEquationRow.cs, EomSymbolBlock.cs, EomEquationSocket.cs, EomBlockSnapController.cs, EomBlockRecovery.cs, EomTokenInventory.cs, EomAssemblyLayoutSpawner.cs |
| Escape | EomEscapeController.cs, EomProblemCard.cs, EomKnownUnknownSelector.cs, EomNumericEntry.cs, EomNumericKeypad.cs, EomHatchController.cs |
| Gallery | EomGalleryController.cs, EomEquationTarget.cs, EomBlasterController.cs, EomGalleryTargetLayout.cs, EomShotFeedbackPool.cs |
| Adaptation | EomVariantSelector.cs, EomRetryController.cs, EomHintController.cs |
| Assessment | EomFinalAssessmentController.cs, EomAssessmentRoutingPolicy.cs, EomQuestionBank.cs |
| Input | EomInputRouter.cs, EomXRInputBridge.cs, EomDesktopInputBridge.cs, EomDesktopBlockDrag.cs, EomPlayerStationController.cs |
| UI | EomTitlePresenter.cs, EomInstructionPresenter.cs, EomAssemblyPresenter.cs, EomProblemPresenter.cs, EomGalleryPresenter.cs, EomLevelResultPresenter.cs, EomAssessmentPresenter.cs, EomPausePresenter.cs, EomSymbolLegendPresenter.cs, EomCreditsPresenter.cs |
| Feedback | EomHapticFeedback.cs, EomProceduralAudio.cs, EomComfortSettings.cs |

Bootstrap validates dependencies. Flow guards transitions. Progress stores solved IDs. Math validates signs/finite values. Socket claims ownership atomically. Assembly gates all rows. Escape deduplicates solved tasks. Gallery checks equation IDs. Variant selector excludes repeats. Routing policy owns final-score destinations.

Use inspectable ScriptableObjects for definitions/layouts/question banks and serializable data for results. Create new Input Actions beneath Settings; never use imported XR samples or global input edits.

## 15. Separate editor code manifest

Create:

- EomGlbDocument.cs, EomGlbReader.cs, EomGlbJsonParser.cs.
- EomGlbAccessorReader.cs, EomGlbCoordinateConverter.cs.
- EomGlbMeshBuilder.cs, EomGlbTextureBuilder.cs, EomGlbMaterialBuilder.cs.
- EomGlbPrefabBuilder.cs, EomCubeVisualExtractor.cs.
- EomSourceAssetManifest.cs, EomPrefabBuilder.cs, EomContentDataBuilder.cs.
- EomSceneBuilder.cs, EomContentValidator.cs.
- EomValidationReportWriter.cs, EomBuildMenu.cs.

The converter is explicit/menu-driven and reads only the three permitted GLBs. Never register global ScriptedImporter or reuse an unrelated reader.

Support actual features: GLB header/chunks/length, JSON/BIN, hierarchy/matrices/TRS, position/normal/tangent/UV, missing UV, accessor offsets/stride, float attributes, 32-bit indices, IndexFormat.UInt32, embedded images, samplers, PBR factors/maps, normal/emission maps, alpha/double-sided settings, handedness/winding/tangent conversion.

glTF metallic-roughness map uses green roughness and blue metallic. Generate a URP-compatible metallic/smoothness map; do not plug incompatible channels directly into URP. Base color/emission use sRGB; numerical maps use linear handling.

Implement KHR_materials_emissive_strength. Document a URP approximation for optional KHR_materials_specular if exact representation is unavailable. Reject unsupported required extensions clearly.

No animation/skinning support is needed for these audited files.

Keep untouched generated source prefabs. Build optimized/interactive derivatives separately. Use existing Unity FBX import output and local derived materials without editing source importers.

Menu:

~~~text
Tools/Teaching & Learning/Equations of Motion/1 Import Allowed Models
Tools/Teaching & Learning/Equations of Motion/2 Build Data and Prefabs
Tools/Teaching & Learning/Equations of Motion/3 Build Scene
Tools/Teaching & Learning/Equations of Motion/4 Validate
Tools/Teaching & Learning/Equations of Motion/Build All
~~~

Builder is idempotent, uses Undo, replaces only its own root/generated assets, preserves hand-edited config unless explicit rebuild selected, reuses existing Camera/Light, preserves scene GUID, saves only the target, and does not duplicate managers/listeners.

## 16. Scene hierarchy

~~~text
EquationsOfMotionVR_Root
  Systems
    Bootstrap
    GameFlow
    Progress
    VariantSelector
    Assessment
    InputRouter
  Player
    XR Origin
      Camera Offset
        Main Camera
      Left Controller
      Right Controller
    DesktopFallback
  Environment
    SuppliedLaboratory
    DerivedInterior
    AllowedProps
    Lighting
  Stations
    Level1_Assembly
      Board
        EquationRow1
        EquationRow2
        EquationRow3
      TokenTray
      SymbolBlocks
      CheckAllButton
    Level2_EscapeRoom
      ProblemCards
      KnownUnknownWorkbench
      EquationSelector
      NumericKeypad
      IntermediateHatch
    Level3_Gallery
      ProblemBoard
      EquationTargets
      BlasterStand
      ShotEffectsPool
  WorldUI
    TitleBoard
    SymbolLegend
    LevelResult
    Feedback
    PauseComfort
    FinalAssessment
    Credits
  FinalExit
~~~

Locked stations may be visible but cannot accept scored actions. Avoid imported geometry intersecting calibrated stations.

## 17. Detailed construction sequence

### Step 1 — baseline

Record all existing C# hashes, source art/meta hashes, package hashes, target scene GUID, and Build Settings. Save a baseline manifest under new Documentation.

### Step 2 — isolation

Create folders and four asmdefs with only required installed-package references. Compile the initial root before interaction. No other lesson assembly references.

### Step 3 — model conversion

Implement/test the editor GLB converter. Generate local meshes/textures/materials/prefabs. Validate mesh orientation, texture bindings, winding, tangent signs, bounds, and scale. Generate credits.

### Step 4 — source art inspection

Preview supplied room and FBX interiors/props. Identify actual reusable pieces by hierarchy and bounds. Record source-to-prefab mapping. Normalize wrappers, preserve child geometry, and create local URP material derivatives.

### Step 5 — block/socket prototype

Make one labelled block and one socket. Test direct grabbing, release snap, two-hand races, occupancy, reset, desktop placement, and recovery. Only then generate all 21 blocks.

### Step 6 — assembly station

Generate 6/8/7 slots, complete duplicated token inventory, structural validation, commutative-factor acceptance, row locking, and the all-three gate. Neutral hover cannot reveal correctness.

### Step 7 — mathematical data

Implement formulas, signs, direct-equation applicability, tolerance, finite/radicand guards, and question banks. Compute correct answers from typed data rather than label strings.

### Step 8 — escape station

Build blank cards, shared workbench, keypad, submissions, per-task feedback, variant replacement, progress deduplication, and hatch only at 3/3.

### Step 9 — gallery

Normalize supplied blaster, establish grip/muzzle, build targets, implement raycast/occlusion/debounce/no-hit policy, shuffled equation IDs, family progress, and accessible selection.

### Step 10 — game progression

Implement guarded transitions, popups, persistence, retry bags, scaffolds, final assessment, and exact score routing. Remediation resets the required later levels.

### Step 11 — visual assembly

Use permitted rooms, floors, doors, tables, props, cubes, and blaster. Add generated frames, sockets, labels, bullseyes, simple backdrop shapes, lighting, and feedback. Match references while keeping one station active at readable size.

### Step 12 — XR and desktop

Configure installed XRI, preserve tracked head motion, calibrate reach/height, add left-handed controls, optional haptics/aim assist, pause/recenter, and confirmed fade transitions. Test shared commands across both modes.

### Step 13 — save/build entry

Build only the exact scene, preserve GUID, use one listener/camera/EventSystem/XR manager, and add target to Build Settings without altering other entries.

### Step 14 — verify

Run meaningful EditMode/PlayMode tests, audit source dependencies, recheck protected hashes, validate token counts, question ambiguity, retry changes, unlocks, and score routing. Save report.

## 18. Meaningful tests

Create separate test files for mathematics, token validation, sockets, inventory, variants, routing, GLB conversion, scene contracts, and play progression.

EditMode:

- v(0,2,5)=10.
- s(15,0,4)=60.
- v(20,−10,2)=0 with a still −10.
- s(4,2,3)=21.
- v²(6,2,16)=100 and forward v=+10.
- Negative-radicand rejection.
- Signed displacement distinction.
- Correct sequences and equivalent factor order.
- Missing ½/t, wrong squares, and 2t versus t² rejection.
- Exact 21-token inventory.
- Tolerance boundaries and invalid input.
- Gallery known/unknown applicability and ambiguous-bank rejection.
- Variant non-repetition/exhaustion.
- Final routes 0/1/2/3.
- GLB offsets/strides, 32-bit indices, handedness, tangent sign, and channel conversion.

PlayMode:

- One block cannot occupy two sockets.
- First occupant survives a second claim.
- Grab/release ownership and physics reset safely.
- Recovery does not duplicate tokens.
- One/two correct rows do not unlock Level 2; all three do.
- Double Submit cannot double-count.
- Invalid input consumes no educational attempt.
- Hatch remains locked until three tasks pass.
- Occlusion blocks gallery hits.
- No-hit is neutral.
- Correctness follows IDs after shuffle.
- All three equation families required.
- Failure changes problem/layout ID.
- Pause blocks scored input.
- Desktop/XR commands produce the same educational outcome.
- Remediation resets correct levels.
- Missing next scene is safe.
- Repeated Build All creates no duplicate roots/managers.
- Target scene has no missing references.

Do not claim tests passed unless actually executed.

## 19. Performance and definition of done

Aim for stable 72 FPS or better on the target headset. Profile supplied blaster/cube geometry and textures; file size is not a performance guarantee. Create reduced derived textures/geometry if needed while preserving sources. Use simple colliders, pooled shot feedback, shared materials, bounded UI updates, and no runtime GLB parsing.

Completion requires the exact scene compiling/opening, isolated new code, all three equations in Level 1, three blank-input tasks in Level 2, all three equation families in Level 3, changed retries, correct units/signs/conditions, hidden unsubmitted answers, working XR/desktop/accessibility, exact final routing, unchanged protected files, and passed tests/validation.

## 20. Final report

Save Assets/EquationsOfMotionVR/Documentation/ValidationReport.md with:

- New files grouped by purpose.
- Prefabs/config/generated materials/textures.
- Target scene change list and GUID.
- Build Settings addition.
- Source-to-generated mapping and credits.
- Token counts and unlock verification.
- Canonical/retry problem calculations.
- Test commands/results.
- Protected-file hash comparison.
- Remaining physical-headset checks.
- Next-topic configuration or completion-event fallback.

Do not claim game completion while compilation, wiring, scene save, tests, or validation remain undone. State genuine blockers precisely and leave a compiling, reviewable result.

## Appendix — detail-image production briefs

The built-in image-generation tool used the uploaded image as the sole visual reference:

1. Assembly: isolate Level 1, show all three correct equation structures, outlined slots, scattered blocks, hands, and Check All.
2. Escape: isolate Level 2, show original scientific problems with blank inputs, known/unknown/equation selector, keypad, and locked hatch.
3. Gallery: isolate Level 3, show all three correct equations, safe pointer, bullseyes, direct-equation question, and no highlighted solution.

These briefs govern documentation visuals; the main specification governs the playable game.
