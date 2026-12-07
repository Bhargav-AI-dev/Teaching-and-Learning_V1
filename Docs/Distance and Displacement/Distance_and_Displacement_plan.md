# MASTER IMPLEMENTATION PROMPT — NUMBER SMASH VR: DISTANCE AND DISPLACEMENT

**Chapter:** Straight Line Motion  
**Topic:** Distance and Displacement  
**Revision:** 2026-12-01  
**Engine:** Existing Unity project, URP, OpenXR, XR Interaction Toolkit  
**Deliverable:** A fully wired first-person VR scene, playable using two tracked controllers.

## 1. Role and final objective

Act as a senior Unity XR developer, level designer and physics educator. Rebuild the Distance and Displacement lesson in a new standalone scene as **Number Smash VR**. Implement the scene, scripts, prefabs, art, controls, audio, educational measurements and validation. Do not return only a plan or static mockup.

The learner stands on a square arena floating above clouds, with transparent numbered glass windows suspended at regular intervals along its perimeter. The learner must move to the relevant numbered station, get close enough to physically strike the floating window using a tracked VR controller, and smash it. A distant laser pointer, remote trigger, teleport, automatic smash or selection of a number on a menu must never count as a successful hit. Navigation is integral to the learning.

The three levels must teach the following progression:

| Level | Game | Required action | Learning objective |
|---|---|---|---|
| 1 | Find and Smash | Move directly from 0 to a target on the first straight side; hit the target glass | Distance equals displacement magnitude for straight travel without reversal |
| 2 | Multiple Smash | Choose a multiplier; move to and physically break all highlighted positive multiples in increasing order | Path length accumulates; displacement is the vector from start to current position |
| 3 | Motion Master | Complete alternative routes, a return segment and a full round trip | Same endpoints can give different distances; distance increases on return; nonzero distance with zero displacement |

In the new standalone scene, these activities replace the forest paths, cabin, signpost and return-home scenery in the uploaded original plan. They retain its pedagogical objectives, orange path / blue displacement convention, local progress, scene isolation and testing expectations. The new level data below supersedes the old numerical examples (including the 15 m forest route, 20 m detour and 40 m home journey).

## 2. ABSOLUTE WRITE BOUNDARY — NON-NEGOTIABLE

This is the highest-priority implementation rule. It overrides any instruction inherited from the original lesson plan or other reference material. **No file outside the authorized feature folder may be created, modified, moved, renamed or deleted. No exceptions for the existing scene, package manifests, settings, logs, backups, caches or generated metadata.** The user explicitly requested this restriction.

```text
Project root (read-only except feature folder): D:\Unity Projects\Teaching_And_Learning
Only authorized writable root: Assets/DistanceDisplacement/NumberSmash/
New standalone scene: Assets/DistanceDisplacement/NumberSmash/Scenes/NumberSmash.unity
Original scene (READ ONLY): Assets/Scenes/Distance_And_Displacement.unity
Runtime namespace: DistanceDisplacement.NumberSmash
Editor namespace: DistanceDisplacement.NumberSmash.Editor
Editor menu: Tools/Distance And Displacement/Number Smash/
All reports, source archives, local references: inside the authorized root only
```

- Before creating anything, verify the authorized folder already exists with its parent folder metadata, or ask the owner to create it. Creating a folder may cause Unity to generate a sibling `.meta` file outside the writable root; the owner must explicitly provision that metadata before implementation. If the folder is not ready, stop and report. Do not expand the boundary yourself.
- Resolve canonical absolute paths before every write, extraction, move, delete or asset import. Reject traversal, symlinks, junctions, absolute archive entries and any path escaping the authorized folder. Never write to project root, `Docs`, `Work`, `Temp`, `Library`, `Logs`, `Packages`, `ProjectSettings`, other scenes, shared XR assets, or parent folder metadata. Do not change Git configuration or commit automatically. No overwriting earlier files in the feature folder without inspecting ownership; preserve unrelated existing work.
- All new scripts, asmdefs, scene, prefabs, models, materials, audio, textures, shaders, input actions, renderable UI, tests, license files, downloads and build reports must live inside the writable root. Never alter existing shared assets or import settings. Reading installed APIs and instantiating existing assets read-only is permitted; editing source prefab assets is not.
- The original scene is not authorized for modification. Build and save the new standalone scene inside the feature folder. Do not edit Build Settings or chapter menu routing. Document the manual integration steps for the owner to perform later, if authorized. Use local scene previews and in-scene completion UI, not a write to shared routing. Do not silently replace or save the original scene.
- Unity itself may automatically write Library, Temp, Logs, metadata or user/project settings even on import, compilation, scene open or play. Strictly do not invoke Unity or tools in the existing project if their side effects cannot be confined to the writable root. Do not suppress or relocate these writes to another unauthorized location. Instead provide code/assets, static checks and report the blocker; the owner may explicitly authorize an isolated validation workspace or normal Unity cache writes later. No claim of a successful Unity compile, scene wiring or headset test without actual execution. If owner-authorized validation is possible, use installed APIs and save only the new feature scene and assets.
- Before changes create a read-only inventory/hash snapshot of existing project files outside the writable root, recording it **inside** `NumberSmash/Reports/`. Include names, byte sizes and SHA-256, and compare after work for creations, removals, content changes and renames. Do not restore or rewrite protected files without authorization; report any differences immediately. Check for concurrent project activity and distinguish external changes rather than falsely asserting compliance. Never exclude the original scene or project settings from the audit. Do not launch external download tools that persist caches outside the boundary; stream downloads to approved paths only.
- The source plan reports URP, OpenXR, XR Interaction Toolkit, XR Hands, Input System, uGUI and TextMeshPro. Verify installed versions read-only; do not install packages, change render settings, add global physics layers, or edit shared input maps. Use local input assets and object/layer filters using existing layers (or a local marker component), rather than adding project layers. If dependencies are absent, stop at that blocker and report it. A controller-only OpenXR experience is mandatory; desktop tests are not a substitute.

All remaining sections must be interpreted under this absolute write boundary. A request for additional permissions must be explicit and must not be assumed. Implement what is safely possible and clearly identify what still requires the owner.

## 3. Approved visual references

These are concept images, not screenshots of a working game. Use their aesthetic and physical interaction as guidance. The exact coordinates, panel numbers, distances, sequence, progress and HUD in this document take precedence over any inaccurate or duplicated numbers in the images. Do not reproduce the illustrated remote laser targeting, pedestal-heavy windows, inconsistent HUD values or a third-person camera.

### Reference A — Level 2, highlighted numbered glass

![Multiple Smash reference](References/NumberSmash/01_MultipleSmash.png)

Use the sky island, square layout, neon-accented track, floating glass numbers and selected target highlights. All windows hover unsupported at reachable height. The controller ray in the image is permitted for selecting menu controls only, never for smashing glass. View the world from the student's actual tracked eye position on the perimeter, not an elevated spectator view.

### Reference B — Close-range controller strike

![First-person tracked controller breaking a glass window](References/NumberSmash/02_ControllerStrike.png)

This is the primary interaction reference. The hand/controller must physically touch the near glass face; a small virtual impact tool is optional. Use locally spawned stylized shards, a crack flash, sound and short controller haptic pulse. The student must already be at the corresponding numbered station. Do not require a powerful swing.

### Reference C — Final square route

![Final square challenge reference](References/NumberSmash/03_FinalChallenge.png)

Use the square arena, orange travelled-path line, blue straight displacement arrow and final portal. In the actual game all 20 numbered windows exist, not just four corners. Default interaction is a controller-mounted short smash pad rather than a large hammer. The scene's actual position and counters must agree, including during the round trip.

## 4. Environment and exact arena geometry

### 4.1 Visual direction

Build a compact, bright low-poly floating island with a square paved track, a non-walkable decorative center, a few rocks, plants, crystals, distant islands, clouds and a portal/exit. Use a restrained cyan and purple glow, warm golden lighting, clean navy world-space panels and readable white numbers. Avoid excessive sci-fi machinery, dense scenery, high-frequency particles and oversized HUDs. The player's hands/controllers remain visible. No vehicle, combat, external avatar or automatic camera ride.

Provide a safe virtual track with low outer barriers and a clearly visible inner boundary. No falling off the island is required or rewarded in this lesson. Do not reuse Sky Bridge's collapse mechanic.

### 4.2 Track dimensions and coordinate system

Use Unity metres (1 Unity world unit = 1 m). Set the measured track centerline as a closed 5 m × 5 m square at fixed floor height. Define X as east, Z as north, Y as up. Start station 0 at `(0,0,0)`. The other corners are station 5 `(5,0,0)`, station 10 `(5,0,5)`, station 15 `(0,0,5)`; after station 19, station 0 is one more metre ahead. The number sequence follows increasing perimeter arclength, not a signed 1D coordinate. There are exactly 20 unique stations numbered 0–19, each one metre apart along the track. Never spawn a second station 20 or duplicate a number at a corner.

```text
North (+Z)
    15 --14 --13 --12 --11 --10
    |                       |
    16                      9
    |                       |
    17                      8
    |                       |
    18                      7
    |                       |
    19                      6
    |                       |
     0 ---1 ---2 ---3 ---4 ---5  East (+X)
    START / HOME
```

For station or continuous perimeter coordinate `s` normalized to `[0,20)`:

```csharp
// Y is fixed at floor height; x and z are measured in metres.
if (s <= 5)       return new Vector3(s, floorY, 0);
else if (s <= 10) return new Vector3(5, floorY, s - 5);
else if (s <= 15) return new Vector3(15 - s, floorY, 5);
else              return new Vector3(0, floorY, 20 - s);
```

Use a walkable width about 1.3–1.6 m around the centerline with rail/boundary art outside the movement path. The center of the square is scenery only; the blue displacement arrow may cross it, but the player cannot take that shortcut. Station labels identify locations along the route, not distance already travelled. A player returning to 0 after one lap has travelled 20 m, not 0 m.

For glass placement, offset each window about 0.5–0.65 m toward the outer side of the track, leaving the walking lane unobstructed. At corners use the outward angle bisector and face the station approach/standing position. The measurement anchor remains on the centerline, not the window position. All measured movement is horizontal; the decorative glass offsets do not enter the calculations.

### 4.3 Learning scope

Level 1 is strictly straight-line motion. Levels 2 and 3 use connected straight-line sides of the square as an intentional two-dimensional extension to show path length versus net displacement. Never describe the complete square route as one-dimensional motion. Use corner examples and axis-aligned final positions for simple numerical questions; for non-corner diagonal positions show computed magnitude and components without forcing trigonometry or a Pythagoras exercise.

## 5. Required VR interaction: approach, strike, shatter

### 5.1 XR setup

Use a single XR Origin with the installed XR Interaction Toolkit and action-based controller bindings compatible with the existing project. Use tracked HMD position and rotation; two tracked controllers are mandatory. XR Hands is optional and not a substitute for controller operation. Use the installed Input System and OpenXR interaction profiles for the intended headset. One active AudioListener, one XR camera, one XR Interaction Manager, one XR-compatible EventSystem and world-space raycast canvases. Do not replace the player's camera with an orbit or overhead camera.

| Input | Action |
|---|---|
| Left thumbstick forward/back | Smooth guided movement in increasing/decreasing perimeter direction |
| Right thumbstick left/right | 30° or 45° snap turn, configurable |
| Grip or handedness selection | Enable/hold a short controller-mounted smash pad |
| Move tracked controller/hand into nearby glass | Physical impact, no trigger required |
| Trigger/ray | Select world-space menu, multiplier choice or keypad only |
| Menu button | Pause, comfort settings, resume |

Allow left- or right-handed striking, with both controllers visible. Locomotion should be player-driven, not an auto-run. Use a smooth low-speed default (~1.2 m/s, configurable up to 1.6 m/s), optional comfort vignette and snap turning. Do not force camera rotation at corners. The route guide indicates forward/back along the track; provide a short tutorial so students understand controls independent of headset yaw. Disable continuous locomotion while a modal is active. No timed movement challenge or physical exertion requirement.

### 5.2 Floating glass prefab

Create `PF_NS_NumberGlass` containing:

- `StationId` integer 0–19 and unique persistent identity for the active round.
- Transparent tinted glass quad/thin box, approximately 0.55 m wide × 0.65 m high; beveled emissive rim and large TextMeshPro number. Default center at about 1.15–1.3 m above floor, adjustable for seated/reach accessibility. Hover without support; no large obstruction across the track.
- Optional 1–2 cm purely visual bob on the mesh only. Do not move the logical collider unpredictably; use a stable collider enclosing the visual and its small motion.
- Dedicated `NSNumberGlass` marker component and collider (use an existing suitable layer, never add a global layer); stationary intact body, no gravity. Interaction collider faces the standing station. Not an XR Grab Interactable; windows cannot be picked up or moved.
- States `Idle`, `Highlighted`, `NextTarget`, `InReach`, `WrongFeedback`, `Broken`. Neutral blue for ordinary numbers; green for all eligible targets; gold pulsing outline for the next target; broken panel disappears, leaves a small checked marker and no hit collider. Use labels/icons as well as color.
- One-shot crack/shatter animation or pooled low-poly shard pieces; disable intact mesh/label/collider immediately on accepted hit. Shards disperse away from the player's face, fade in 0.5–1.0 s and never block locomotion or trigger another panel. A fresh round restores the panel.

### 5.3 Mandatory proximity and real strike gate

The student must navigate to the correct station, stop close to it and physically reach out to strike. Use a small `NSControllerStrikeSensor` at the tracked controller tip (radius around 0.06–0.10 m); optional short virtual padded hammer, at most ~0.2 m beyond controller. Do not use a long weapon or a raycast for impact. Enable sensor only during gameplay, disable menu rays' hit ability for glass. Use trigger overlap plus swept sphere cast between prior/current tip positions to avoid tunneling at VR refresh rates; validate using tracked controller motion and collision, not a button event.

For any smash, require ALL of:

1. Gameplay state is `TravelAndSmash`; no modal, pause, fade or reset.
2. Player's logical centerline position is within the target station's approach tolerance (e.g. 0.20 m along the loop), and horizontal head/standing distance to glass is within configured near range (e.g. 1.0 m). Use loop-aware station distance at 19/0. A long room-scale lean or reaching from another station cannot bypass this.
3. A tracked, active controller tip actually overlaps or sweeps through the intact glass's collision volume. Require a fresh intentional approach gesture (e.g. small movement toward the glass at ≥0.12 m/s relative to the rig, configurable); ordinary touching without a swing is sufficient for accessibility when deliberate. Do not demand force or fast punching. Mere locomotion carrying an unmoving controller into glass is not a strike; subtract rig movement/rotation when testing intention, and require a fresh reach after arriving.
4. The target has not already been broken, contact has been rearmed after release, and the level rules allow the hit. Lock duplicate acceptance before spawning effects or raising events. If both controllers hit in the same frame, count once.

A correct hit cracks the window, spawns shards, plays a glass sound and sends haptics to the striking controller only. A non-target or out-of-order intentional hit produces amber feedback and a hint; keep that glass intact. A distant hit does nothing. The learner can move onward only by physically navigating; smashing must not transport them to the next station.

Implement accessible low-force contact mode using fresh deliberate near-field controller contact after station arrival; do not offer a remote-smash or keyboard replacement as normal VR gameplay. Show "Move closer" when aimed at a distant target, "Reach out and tap the glass" when near. Never encourage students to swing at real objects. Keep guardian/room boundary intact and recommend seated/standing play with controller locomotion and small wrist movement.

## 6. Physics measurement model and feedback

### 6.1 Source of truth

Measure the learner's virtual journey along the guided route, not real-world head bob, controller hand travel, camera rotation, or numeric label differences. Constrain logical locomotion to the track centerline; allow normal small tracked head/hand offsets for XR comfort and interaction, without adding them to the measured model. Clearly label this as "distance along the track" in the HUD.

Represent motion by unwrapped scalar `u` (metres along the continuous perimeter, allowed to increase or decrease across lap boundaries). Render the XR rig root at `TrackPoint(Repeat(u,20))`. Advance `u` only by accepted locomotion movement; if a collision or boundary blocks movement, use accepted/clamped delta. Split large frame steps at corner boundaries so trail geometry stays on the square. Avoid changing the rig's physical headset yaw to follow the track. Station capture/snap, if used, must be a short visible guided correction included in distance, not an unmeasured teleport. For accurate assessment, constrain required routes and stop movement at exact target anchors; allow reverse where instructed. Use the same movement model for headset and automated tests.

```text
Distance D = sum of absolute accepted changes in u (always nonnegative)
Displacement vector = current measured world position − journey start world position
Displacement magnitude = sqrt(deltaX² + deltaZ²)
```

Never compute displacement as `abs(currentStation - startStation)` on the square. Never reset D when breaking a panel or turning a corner. A new round/level or explicit retry resets both measures, trail and origin together after a fade. Reset/fade/recenter/teleport must not generate measured distance. Do not accumulate distance while stationary, during popups or while swinging the hand. For the final zero-displacement challenge stop exactly at anchor 0.

Use `double` or sufficient precision for the odometer, display metres to one decimal or two decimal places where required, and assess using measured values (recommended station/route tolerance ±0.05 m, displacement ±0.05 m). No grading based on rounded screen values alone. Direction of zero displacement is undefined; display "0 m — start = finish", not "0 m east".

### 6.2 Visible evidence

Orange path/trail records the actual accepted route, with arrows showing movement direction. Record repeat traversals as separate legs; use parallel thin offsets or count tags when an orange segment is traversed twice. Orange always denotes accumulated distance. Blue line/arrow runs directly from the round's origin to current measured position, with arrowhead at current position and magnitude/direction label. The blue arrow can cross the non-walkable center. On return to the origin the arrow collapses to a blue dot. Never make displacement follow the perimeter. Keep geometry slightly above floor; do not obstruct physical targets.

World-space HUD: `Distance travelled: D m` (orange), `Displacement: |Δr| m` (blue, direction separately), `Current station`, `Target progress`, `Level`. At diagonals optionally show east/north components, not compass angle. In prediction tasks conceal the requested numerical result until submission; show the relevant visual evidence and path lengths instead, to avoid copying answers. During normal exploration the live meters are visible.

## 7. Level 1 — Find and Smash: direct journey

**Goal:** Learn what distance means and when its value equals displacement magnitude. Keep movement on the first straight side of the square (stations 0–5). The rest of the arena remains visible but is not an allowed route in this level.

### Round sequence

| Round | Start | Target | Allowed travel | Distance | Displacement |
|---|---:|---:|---|---:|---|
| 1 tutorial | 0 | 2 | Increasing along first side only | 2 m | 2 m east |
| 2 practice | 0 | 4 | Increasing along first side only | 4 m | 4 m east |
| 3 challenge | 0 | 5 | Increasing along first side only | 5 m | 5 m east |

1. Spawn at 0, standing eye-level looking down first side. Introduce one-metre station spacing and the controller movement/tap interaction. Show short mission: "Travel from 0 to 2. Reach the glowing window and smash it." Highlight only target 2. The initial zero is a home marker, not a smash target.
2. Student moves using joystick. Track actual path and update orange/blue meters. Stop at the target anchor (no overshoot and no stepping farther); movement remains disabled until the correct glass has been struck. If attempted from far, show approach hint.
3. The student taps with the tracked controller; window physically shatters. Play feedback and mark 1/1. Do not complete on arrival alone.
4. Display a simple result with the orange path and blue arrow overlapping in the same direction. "You travelled 2 m and ended 2 m east of the start. Here distance and displacement magnitude are equal." On the third round, ask the student to enter the distance and displacement magnitude (numeric inputs) and select direction east. Hide the numerical answers before submission. Formula hint: distance = sum of travelled segments; displacement = end position minus start position for this straight side. Wrong answer highlights the relevant path and gives retry; no penalty for learning attempts.
5. Reset to station 0 with fade, rebuild all windows, reset origin/distance, and load next round. After all three rounds and final check, show LEVEL 1 COMPLETE and a Next Level button. Do not auto-load before feedback is read.

**Acceptance:** No remote hits. Each round requires one actual arrival and strike. Final result of last round is 5 m / 5 m east. Student should be able to say that these quantities are equal in magnitude because the journey was straight with no change of direction, not simply because they both use metres.

## 8. Level 2 — Multiple Smash: path versus displacement

**Goal:** Move around corners of the square and discover that the total distance and displacement can be different.

### 8.1 Student-selected multiples

At level start, present a world-space popup: "Choose your number challenge: multiples of 3, 4 or 5." This is the student's choice, not a right/wrong mathematics quiz. Once selected, highlight every positive multiple less than 20 in green automatically. Zero is excluded because it is the start/home station, even though it is mathematically a multiple of each choice. The next required target pulses gold, and the UI shows the target count. Non-target windows remain intact and visible. Do not reselect the multiplier mid-journey unless the student explicitly restarts the whole level.

```text
3: 3, 6, 9, 12, 15, 18 (six windows)
4: 4, 8, 12, 16 (four windows)
5: 5, 10, 15 (three windows)
```

The learner must travel in increasing-number order from 0, following the perimeter, and physically strike each highlighted glass at its station. Every required target is a stop anchor until successfully smashed. Passing a non-target is permitted; wrong-target strikes do not count. Guide movement in increasing order only for this round; reverse exploration belongs to Level 3. Do not permit a direct shortcut across the center or remote laser breaking. D continues to accumulate between targets and never resets after a hit.

### 8.2 Exact outcome table (all supported choices)

| Choice | Required sequence after 0 | Distance at finish | Final position (X,Z) | Displacement |
|---|---|---:|---|---|
| 3 | 3 → 6 → 9 → 12 → 15 → 18 | 18 m | (0,2) | 2 m north |
| 4 | 4 → 8 → 12 → 16 | 16 m | (0,4) | 4 m north |
| 5 | 5 → 10 → 15 | 15 m | (0,5) | 5 m north |

Example when the learner chooses 5:

| Hit | Leg just travelled | Total distance | Displacement magnitude/direction |
|---|---:|---:|---|
| 5 | 5 m east | 5 m | 5 m east |
| 10 | 5 m north | 10 m | √50 m ≈ 7.07 m northeast (components 5 m east, 5 m north) |
| 15 | 5 m west | 15 m | 5 m north |

Show a short evidence card after the second target (or once the journey has crossed a corner): "The orange line follows your route; the blue arrow goes straight from where you began to where you are now." D may increase while displacement magnitude later decreases. The learner need not calculate diagonal magnitudes in this introductory lesson. Let the live display and mini-map show them automatically.

### 8.3 Finish check

After all selected windows are physically smashed, stop the student at the last target. Show route preview and two blank numerical fields with a direction selector: total distance and displacement magnitude/direction. Values must derive from the selected choice and actual recorded journey. Offer a formula/evidence hint rather than revealing answers: add the lengths of the travelled legs; measure the straight start-to-finish arrow. On success show both numbers, trail, arrow and a short explanation. Optional misconception question: "Can displacement magnitude be greater than the total distance?" Answer: No. Any incorrect response gets an explanatory retry. Complete the level after correct final check; allow replay with another multiplier but do not require all three options for progression.

**Acceptance:** Choosing 3 highlights exactly six targets, 4 exactly four, 5 exactly three. All three choices yield the stated distance and displacement; no breaking from afar or skipping a required target.


## 9. Level 3 — Motion Master: understand the difference by playing

Use three sequential sub-challenges on the same arena. Reset the measured journey and rebuild glass at the beginning of each separate trial, never mid-trial. Make all missions use actual controller locomotion and close-range strike gates. In the result panel hide the answer until the learner submits it. All distances below are ideal measured track distances; enforce stop anchors to achieve the exact totals. A student must complete all challenges, not just answer a quiz.

### 9.1 Challenge A: same endpoint, different distance

Run A1 and A2 as paired trials with a persistent comparison record. Both begin at 0 and finish at 5. A1 requires increasing movement directly to 5; A2 requires decreasing movement around the other three sides of the square. Use required waypoint strikes to prevent shortcuts.

| Trial | Required sequence | Segment lengths | Total distance | Final displacement |
|---|---|---|---:|---|
| A1 Direct | 0 → 5 | 5 | 5 m | 5 m east |
| A2 Detour | 0 → 15 → 10 → 5 | 5 + 5 + 5 | 15 m | 5 m east |

1. Present “Reach window 5 by the short route.” Permit only the first side, physically strike 5, save result. Reset with a fade and restore windows.
2. Present “Reach the same window 5 using the other three sides. Smash 15, 10 and 5.” Guide decreasing direction around the 19/0 boundary. Require approach and controller strike at each station.
3. Replay both paths side by side on a small world-space square mini-map. The blue displacement arrows overlap. Orange paths differ. Ask “Which journey had greater distance?” and “Did the displacement change?” Correct answers: detour; no, both 5 m east. Ask for one numerical comparison (5 versus 15) with a simple keypad if desired. Show why.

### 9.2 Challenge B: returning reduces displacement, not distance

Mission “Smash 5, smash 10, return to station 5 to activate its return pad.” Start at 0. Go forward to 5, then 10. At each target, stop and strike. Reverse along the same side from 10 to 5, and stop on the return pad at 5; the already-broken window need not be smashed again. Use a separate return marker, not a duplicate intact numbered window. Track repeat path with orange parallel strips or a ×2 marker.

| Event | Distance accumulated | Displacement from station 0 |
|---|---:|---|
| At 5 | 5 m | 5 m east |
| At 10 | 10 m | √50 m ≈ 7.07 m northeast |
| Back at 5 | 15 m | 5 m east |

Ask: “When you came back from 10 to 5, did the total distance decrease?” No, it increased from 10 to 15 m. “Did the magnitude of displacement decrease?” Yes. Do not require manual diagonal calculation. The scene illustrates displacement automatically.

### 9.3 Challenge C: complete the square and return home

Mission “Smash windows 5, 10 and 15 in order, then return to window 0 and smash the home window.” All stations are visible; corners pulse in sequence. Station 0 is initially a protected home marker; enable its glass as the final target only after 15. Require one full increasing-direction lap; reaching 0 early does not count. Four physical strikes, one at each corner including home.

| Segment | Leg distance | Cumulative distance |
|---|---:|---:|
| 0 → 5 | 5 m | 5 m |
| 5 → 10 | 5 m | 10 m |
| 10 → 15 | 5 m | 15 m |
| 15 → 0 | 5 m | 20 m |

The blue arrow shrinks to zero at the home marker while the orange trail remains visible around all four sides. After returning, ask the student to enter distance and displacement in metres. Correct: 20 and 0. On success, open the local portal visually, play a success sound and display LEVEL 3 COMPLETE. Never auto-transport before the answer is submitted. No direction for zero displacement.

**Acceptance:** Each subchallenge must record measured travel and validated physical hits. A1 and A2 finish at identical coordinates with different distance. B demonstrates distance rising on reverse travel and displacement magnitude falling. C verifies distance 20 m, displacement vector zero, all four hits and no reset before the result is recorded.

## 10. Feedback, progression and final assessment

Use a clear state machine: `Intro → LevelSelect/Instructions → TravelAndSmash → Evidence/Answer → Result → NextRound/NextLevel → FinalAssessment → Completed`. Add `Paused` as an overlay state that restores the exact prior state. Transitions must be deterministic and guarded against repeat hits/clicks. Never increment distance or accept hits during UI overlays. Keep progress local to the feature session, or persist only in the feature folder when explicitly permitted and feasible; avoid PlayerPrefs if strict writes cannot be verified. Do not edit any shared save system.

- No compulsory countdown. Wrong glass stays intact and gives “This is not your next target”; no life loss for accessibility mistakes. No collapse/fall in this topic. Offer a restart trial button with confirmation and brief fade. Provide unlimited concept retries and short explanatory hints after first error. This is a design choice to keep the lesson concept-focused. The hearts in concept art are decorative and not a required mechanic; omit them from the live UI.
- Numeric input: world-space keypad with digits, decimal point, backspace, clear and submit. Units shown next to field. Use invariant numeric parsing, reject empty, negative distance, NaN and infinity. Direction input via simple East/North/West/South selector or “none” at zero. No reliance on desktop keyboard or speech. Use numeric tolerance and direction independently. Student should not copy a visible answer; conceal the exact numeric field while testing and keep route evidence visible.
- Instructor text is short, readable and optional voice narration. Use color plus icon/label, not color alone. Incorrect answers explain the misconception: path length is cumulative; displacement depends only on endpoints; zero displacement does not imply no movement; displacement magnitude cannot exceed distance. Allow a retry without losing the journey evidence.

Final assessment is a local three-question panel after Level 3. All required levels must already be complete. Do not show the answers until submission; give feedback after each. Require all three correct, allowing retries with alternative wording. Then show “Distance and Displacement — Topic Complete”, per-level result summaries and a local Replay button. No cross-scene routing changes are authorized.

| Question | Expected answer | Feedback |
|---|---|---|
| Move 4 m east along a straight line. What is distance and displacement? | 4 m; 4 m east | Same magnitude on one straight, non-reversing journey. |
| Go from 0 to 5 by the other three sides. Compare total distance with displacement. | 15 m; 5 m east | Different path, same endpoints. |
| Walk a full 5 m × 5 m square and return to 0. What is distance and displacement? | 20 m; 0 m | Round-trip distance is not zero. |

Optional variants: 3 m east then 1 m west → distance 4 m, displacement 2 m east; choose multiples of 4 → 16 m, 4 m north; 0→15 by the short west-side route in decreasing order → 5 m, 5 m north. Present the route and units explicitly. Track misconception categories locally; do not upload personal or learner data.

## 11. Additional visual references — precise implementation diagrams

The three earlier images are generated visual inspiration; the following seven are purpose-built technical reference images. These take priority for correct numbers, geometry, interaction and learning UI. They are not runtime screenshots. All ten are bundled with relative paths; do not import the concept images as in-game textures. Keep them as documentation within the authorized folder if copying them into the project.

![04 Exact square layout](References/NumberSmash/04_ArenaLayout.png)

![05 Approach and controller strike](References/NumberSmash/05_ApproachStrike.png)

![06 Level 1 straight route](References/NumberSmash/06_Level1.png)

![07 Level 2 multiple choice highlights](References/NumberSmash/07_Level2.png)

![08 Level 3 route comparison](References/NumberSmash/08_Level3Routes.png)

![09 Level 3 return and round trip](References/NumberSmash/09_Level3Return.png)

![10 Concept answer and feedback UI](References/NumberSmash/10_AssessmentUI.png)

## 12. Asset acquisition — download from original web sources

Use lightweight CC0 art, and only download what is needed. The authoritative publisher pages below list their packs as CC0; archive URLs were surfaced from the publisher download links on 2026-12-01, but archive bytes were not downloaded or inspected here. The implementation agent must verify current URLs, contents and license before import. A direct archive may change; use the official page Download control if it fails. Do not substitute unlicensed marketplace rips or download executable installers. Do not install a package or add a global project dependency to import art.

| Purpose | Publisher page | Direct ZIP URL (verify on use) |
|---|---|---|
| Modular low-poly platforms, basic shapes | https://kenney.nl/assets/prototype-kit | https://kenney.nl/media/pages/assets/prototype-kit/4d3b7073ed-1724832076/kenney_prototype-kit.zip |
| Clean sci-fi buttons/panels | https://kenney.nl/assets/ui-pack-sci-fi | https://kenney.nl/media/pages/assets/ui-pack-sci-fi/b67c2acd31-1724181109/kenney_ui-pack-space-expansion.zip (publisher link; verify exact pack contents) |
| Short impact SFX | https://kenney.nl/assets/impact-sounds | https://kenney.nl/media/pages/assets/impact-sounds/87b4ddecda-1677589768/kenney_impact-sounds.zip |
| Menu/confirmation sounds | https://kenney.nl/assets/interface-sounds | https://kenney.nl/media/pages/assets/interface-sounds/fa43c1dd4d-1677589452/kenney_interface-sounds.zip |

Optional vegetation reference: https://kenney.nl/assets/nature-kit (page could not be fetched in this preparation; confirm license/download before use). Procedurally generated low-poly plants are an adequate fallback.

**Download/import procedure:** stream HTTPS responses directly into `Assets/DistanceDisplacement/NumberSmash/SourceDownloads/` after canonical path check. Validate HTTP status, MIME/signature, size and archive entries; compute SHA-256. Extract only needed FBX/OBJ/PNG/WAV/OGG assets and license text into feature-local `Art/ThirdParty/` and `Audio/ThirdParty/`. Keep source ZIPs as documentation or remove only feature-owned temporary files. Avoid ZIP traversal, executable files, symlinks, package imports that can write elsewhere. Record source URLs, license, archive hash, paths and modifications in `Licenses/AssetManifest.md`. If no network/download permission, use procedural meshes/materials and generated or existing legally available sounds; report that fallback. Do not claim specific glass audio exists in a pack before listening and verifying. Build a simple short glass-like crack sound locally if necessary. No external write locations, including temporary extraction or download caches, are authorized.

**Asset map:** floating base = low-poly wedge rock mesh and flat tile platform; square path = 1 m modular floor tiles / border; home and portal = procedural ring; number window = transparent bevelled quad with local TMP number; shard mesh = procedural small triangles; markers = simple decals/line renderers; rails = primitive meshes; distant islands/clouds = static low-poly decorative meshes; UI = world-space canvas with flat readable panels. Most interactive assets should be generated locally because their measured geometry is critical. Do not use asset dimensions to infer track distances. Use a prefab for each and shared feature-local materials. Render glass with an inexpensive tinted transparent URP-compatible material and emissive rim (no expensive screen-space refraction). Keep materials and textures under the authorized root. If TMP essential resources are missing, use available local font resources or report blocker; do not invoke an importer that writes outside the root.

## 13. Feature-local architecture and scene assembly

```text
Assets/DistanceDisplacement/NumberSmash/
  Scenes/NumberSmash.unity
  Runtime/NumberSmash.Runtime.asmdef
  Runtime/Core/NSGameManager.cs, NSStateMachine.cs, NSLevelController.cs
  Runtime/Track/NSTrackGeometry.cs, NSGuidedLocomotion.cs, NSStation.cs
  Runtime/Measure/NSJourneyTracker.cs, NSTrailView.cs, NSDisplacementView.cs
  Runtime/Interaction/NSNumberGlass.cs, NSControllerStrikeSensor.cs, NSStrikeValidator.cs
  Runtime/Interaction/NSShardPool.cs, NSHapticFeedback.cs
  Runtime/Levels/NSLevelOne.cs, NSLevelTwo.cs, NSLevelThree.cs, NSLevelData.cs
  Runtime/UI/NSHUD.cs, NSMissionPanel.cs, NSNumberKeypad.cs, NSAssessment.cs
  Runtime/XR/NSXRBootstrap.cs, NSComfortOptions.cs
  Editor/NumberSmash.Editor.asmdef, NSSceneBuilder.cs, NSValidation.cs
  Tests/EditMode/, Tests/PlayMode/ (if installed test infrastructure allows)
  Prefabs/Environment/, Prefabs/Targets/, Prefabs/UI/, Prefabs/XR/
  Art/Models/, Art/Materials/, Art/Textures/, Audio/, Data/, Input/
  References/, SourceDownloads/, Licenses/, Reports/
```

Use separate namespaced scripts with serialized dependencies; avoid monolithic game manager or global singletons that interfere with other scenes. Adapt filenames to installed package APIs; no global class definitions or cross-lesson references. Keep mathematical model testable without XR; `NSTrackGeometry` pure coordinate mapping, `NSJourneyTracker` accepts movement delta and returns immutable result, `NSStrikeValidator` evaluates explicit evidence, `NSLevelController` owns current ordered targets. Runtime UI observes events rather than editing measurements. Use local serialized assets, not global Resources names that collide. Only one XR input setup and local action maps. The builder must be idempotent and only save assets in the allowed root; fail before a write outside it. Use a local scene object container for generated content. Do not add global layers/tags; use marker components and existing layer masks. Never call SaveAssets indiscriminately if other project assets are dirty.

Scene hierarchy:

```text
NumberSmash_Root
  XR_Origin (HMD camera; left/right tracked controllers; local input actions)
  Systems (state, track, measurement, level flow, assessment, audio, pool)
  Arena (5m square centerline, walkable strip, start, rails, blocked center)
  Stations (Station_00 ... Station_19; each anchor + floating glass)
  Evidence (orange trail; blue arrow; overhead mini-map)
  Environment (floating rock base, sparse props, distant islands, portal)
  UI (world-space HUD, mission, multiplier picker, keypad, feedback, pause)
  Lighting (local directional/ambient scene setup if safely allowed)
```

All scene object references must be serialized or constructed deterministically by feature-local code. Validate unique station IDs and exact coordinates, level targets, required colliders, controller action bindings, event system, canvas interaction, shard pool, and single XR camera/audio listener. Scene setup must not mutate shared renderer assets or global lighting settings outside the scene.

## 14. VR performance and comfort

Target stable headset refresh (72/90 Hz as appropriate to actual hardware), not merely editor frame rate. Use simple lighting, modest geometry, atlased materials, pooled shards and minimal transparent overdraw. Avoid per-frame allocations and repeated object searches. Use short non-violent glass effects, no camera shake or forced yaw/pitch, no fall animation, no flashing high-frequency UI. Haptic pulse short/low intensity; allow disabling haptics/audio and adjusting height/handedness. Keep controller tap within normal reach; users need not physically walk 20 metres in a room. Use joystick locomotion along the virtual path and actual tracked near-field taps. Respect the headset guardian. Provide pause, reset and seated comfort settings. Do not count real-world head/hand movement in the virtual track model; label the model clearly. Avoid teleportation during measured travel. No forced stopwatch, no skill penalty for slow movements.

## 15. Validation and acceptance tests

Record results, not only test names. In the strict folder-only mode, perform static analysis and pure mathematical tests when tools can write exclusively inside the authorized root; report runtime checks as pending if Unity would write elsewhere. Never invent passing headset results. Suggested test cases:

| ID | Test | Expected |
|---|---|---|
| M01 | Track coordinates at 0, 5, 10, 15, 19, 20 | (0,0), (5,0), (5,5), (0,5), (0,1), (0,0) |
| M02 | Forward 5 then backward 2 | D=7; displacement 3 m east |
| M03 | Increasing 19→20 or decreasing 0→−1 | One metre measured, no wrap jump |
| M04 | 0→5→10 | D=10; displacement magnitude √50 |
| M05 | 0→5→10→5 | D=15; displacement 5 m east |
| M06 | Full increasing lap | D=20; displacement 0 |
| M07 | Head bob, snap turn, controller swing, pause | No measured D change |
| M08 | Reset/fade | New origin, D=0, no teleport accumulation |
| H01 | Ray/trigger from far | No smash |
| H02 | Touch from wrong station or out of order | No accepted smash |
| H03 | Valid near-field deliberate tracked tap | Exactly one smash, local haptic, shards |
| H04 | Two simultaneous strikes or held overlap | One accepted event only |
| H05 | Untracked/stale controller, reset, modal | No accepted smash |
| L01 | All Level 1 targets | D=2/4/5, same displacement magnitude east |
| L02 | Multiple 3/4/5 | 6/4/3 hits and D=18/16/15, displacement=2/4/5 north |
| L03 | Same endpoint alternative routes | D=5 and 15; both displacement 5 east |
| L04 | Return segment and full lap | Exact outcomes in section 9 |
| UI01 | Wrong answer, blank answer, decimals, directions | Validated, helpful retry, no false completion |
| UI02 | Final assessment | All three correct required, replay local |
| XR01 | Physical controller and HMD | Real first-person tracked play; no remote smash |
| XR02 | Comfort and performance | Verified on named headset if permission permits |
| S01 | Read-only audit | Zero writes outside allowed root (including original scene and metadata) |

Test an intentional wrong-panel hit, physical tap while near, tracking loss/recovery, pause during overlap, corner crossing, backtracking, same destination comparison, return pad, final home smash, and reset. Check text legibility in headset and no clipping; inspect glass at close range and ensure shards do not approach eyes. Verify no missing references, no duplicate event subscriptions, no errors in authorized validation. Include actual findings and remaining blockers in the report.

## 16. Implementation order and deliverable contract

1. Confirm provisioned writable root and perform read-only inventory; verify package availability. Stop if unable to enforce boundary.
2. Build pure geometry/measurement and level data; validate exact coordinates and numeric outcomes.
3. Create local art, glass prefab, strike gate, shaders/materials, audio and controller interaction. Use publisher downloads when possible; log provenance.
4. Assemble isolated scene and XR setup only if side effects can be contained; otherwise supply feature-local builder/script artifacts for owner-authorized execution. Build level flows and feedback. Do not alter original scene, Build Settings or chapter menu.
5. Run permitted tests; report actual pass/fail/pending. Recheck all protected paths and inventory. Deliver a summary of changed files strictly inside the authorized root, dependency blockers and manual integration instructions.

Required outcome is a first-person two-controller VR game, not a third-person demo or static picture. All levels must demand proximity, actual controller collision and correct conceptual understanding. Finish with a clear implementation status: built artifacts, what was tested, what remains pending. Acknowledge that the square uses 2D connected straight segments after Level 1. Do not claim completion if the original folder restriction prevents Unity execution. Do not broaden permissions yourself.
