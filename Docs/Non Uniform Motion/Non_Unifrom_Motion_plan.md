# MASTER IMPLEMENTATION PROMPT — SKY BRIDGE: NON-UNIFORM MOTION VR

**Chapter:** Straight Line Motion · **Topic:** Non-Uniform Motion · **Revision:** 2026-12-01  
**Target:** A complete, first-person, controller-operated Unity VR game.  
**Instruction to the coding agent:** Execute this document as a build specification in the existing Unity project. Deliver a working, wired scene, not another plan or a collection of illustrative scripts.

## 1. Final design and non-negotiable requirements

Replace the former roller-coaster concept with **Sky Bridge – Non-Uniform Motion**. The learner is the traveler, looking through their own eyes at a broken straight floating bridge above a bright open sky world. No external avatar, third-person observer, vehicle, or roller coaster is used. The learner reaches a gap, reads a short numerical problem, calculates the length of the missing link, enters a number using tracked VR controllers, builds the link, and crosses it. The destination is a glowing portal on a floating island.

| Level | Total measured travel distance | Total measured travel time | Missing links to solve | Existing measured sections | Maximum earnable recovery lives |
|---|---:|---:|---:|---:|---:|
| 1 – First Crossing | 10 m | 15 s | 2 | 1 | 2 |
| 2 – Skyway Repair | 20 m | 15 s | 4 | 2 | 2 |
| 3 – Portal of Motion | 30 m | 15 s | 6 | 0 | 2 |

- **Real VR is required:** OpenXR, tracked HMD, two 6DoF controllers, XR Interaction Toolkit, world-space UI and controller ray interactions. A desktop mode is only a testing fallback, not an acceptable substitute.
- No multiple-choice options for bridge distances. Each repair has one numerical entry field, a simple formula, the given average speed and the given duration. The learner must calculate the answer. Do not show correct distances or solved values before submission.
- A wrong submitted numeric answer causes the entire measured bridge to collapse, a first-person fall effect, and a reset to a new challenge variant. All previously built links in that attempt are lost.
- Two recovery opportunities per level; each life must be earned by correctly answering a simple non-uniform-motion concept question before it can be used. No purchasable lives, unlimited replenishment, or reflex requirements.
- After each level show a blocking LEVEL COMPLETE panel and motion evidence. After all three levels, exactly three concept questions route the learner to the next topic or appropriate remediation level.
- All measured movement is straight, horizontal, forward and controlled by the simulation, with unequal distances during equal movement-time intervals. No jumping, turning, physical walking skill, or time pressure during calculations.
- Use a small, simple, attractive floating-island environment; download only approved free assets described below. Do not require paid assets or external web services at runtime.

## 2. Source priority and existing project boundaries

This document supersedes the uploaded roller-coaster `Non_Unifrom_Motion_plan.md` for gameplay, scenery, numerical models, asset restrictions and UI. Preserve its existing-project conventions where compatible: exact scene spelling, feature isolation, adaptive variants, separate code files, level-complete popups and final quiz routing. The older uniform-motion plan is a structural reference only; do not copy its ball-target mechanic or depend on its classes.

Project paths (from the previous plans, not independently inspected in the current environment):

```text
Project root: D:\Unity Projects\Teaching_And_Learning
Target scene: Assets/Scenes/Non_Unifrom_Motion.unity
New feature root: Assets/NonUniformMotionVR
New downloaded art root: Assets/NonUniformMotionVR/ThirdParty
New generated assets: Assets/NonUniformMotionVR/Generated
Documentation: Docs/Non_Unifrom_Motion_plan.md
Reference folder: Docs/References/SkyBridge/
```

The earlier roller-coaster plan used `Docs/Unifrom_Motion_plan.md` as its documentation path despite the non-uniform scene name. Do **not** overwrite the uniform-motion lesson document. Use the new non-uniform filename above. Preserve the exact misspelled scene name.

Earlier project notes report Unity `6000.5.5f1`, URP `17.5.0`, Input System `1.19.0`, XR Interaction Toolkit `3.5.1`, OpenXR `1.17.1`, XR Hands `1.8.1`, uGUI `2.5.0`, Test Framework `1.7.0`, and existing TextMeshPro support. Verify actual editor/package versions and APIs locally before implementation; these are inherited planning facts, not a fresh audit. XR Hands is optional; controllers are required.

- Namespace: `TeachingAndLearning.NonUniformMotionVR`. Prefix new types `SkyBridge` or `NonUniformMotion`. One primary public type per new C# file.
- Inspect the target scene first. If blank, reuse Main Camera and Directional Light. If it contains an earlier implementation, remove/replace only verified obsolete lesson-owned scene roots after recording a backup and diff; preserve unrelated scene objects. Do not create duplicate cameras or rigs.
- Do not edit existing `.cs`, asmdefs, other lessons, shared inputs, existing source art, package manifests or ProjectSettings automatically. The target scene and new feature files are the intended changes. Report any required manual XR settings, package or Build Settings change; do not silently bypass XR requirements.
- If `Assets/NonUniformMotionVR` already exists, audit first. Preserve existing files; put replacement implementation under a new `SkyBridge` subfolder with distinct type names and assembly names where needed. Do not delete legacy files. No dependency on old roller-coaster classes.
- The current explicit requirement to download assets from the web replaces the old uploaded-assets-only rule **for this feature**. Download only from the allowlisted sources in §5; never alter other asset folders.

## 3. Visual references (included with this document)

The following images are concept art, **not screenshots of a working implementation or reliable physics data**. Read this specification as the authority for all numbers, labels, positioning, life rules and runtime behavior. Keep one panel visible at a time; do not reproduce cluttered multi-panel layouts literally. Extract this package into `Docs/` so relative paths resolve.

### A. Primary first-person perspective

![First-person view directly along a floating bridge](References/SkyBridge/01_FirstPerson_ForwardBridge.webp)

Use the eye-level perspective, central vanishing point, open sky, stone deck, glowing gap outlines, minimal heads-up display and distant portal. Replace the answer choices with one numeric input. All measured links must follow the same horizontal axis; no side-view staging or sideways gaps. The VR player is the person crossing.

### B. Level 1 — two repair challenges

![Level 1 calculation reference](References/SkyBridge/02_Level1_Formula.png)

Reference for 10 m / 15 s / 2 fixes, dark blue panels, gold highlights and short distance calculations. Reframe in the forward perspective of A. Show one calculation when the player reaches each missing link, never both together. Use the exact Level 1 data in §7; label v as interval average speed.

### C. Level 2 — four repair challenges

![Level 2 calculation reference](References/SkyBridge/03_Level2_Formula.png)

Reference for 20 m / 15 s / 4 fixes, increasing visual progression and a more involved set of repairs. The generated speed table is mathematically inconsistent with its stated total: discard it and use §8. Do not reproduce its simultaneous calculation panels or collapse inset during ordinary play.

### D. Level 3 — six repair challenges

![Level 3 calculation reference](References/SkyBridge/04_Level3_Formula.png)

Reference for 30 m / 15 s / 6 fixes, progress indicators and a single formula-entry workspace. The depicted speed list is incorrect for 30 m: replace it with §9. Use a central forward route instead of a panorama of sideways links. Hide life questions and warnings during normal calculations.

### E. First-person failure / collapse

![Bridge collapse from the player's perspective](References/SkyBridge/05_FirstPerson_Collapse.png)

Use the falling bridge fragments, hands, red warning, open sky and sense of height. All measured bridge sections collapse together, including previously repaired pieces. Do not display this reference's old distance numbers. Show the recovery question only after fading/respawning onto a stable safety platform, never while the camera is falling.

### F. Life checkpoint and concept question

![Life recovery concept question](References/SkyBridge/06_Life_Concept_Question.png)

Use the stable checkpoint, shield/heart icon, short question and three neutral answer options. Unlike repair problems, concept questions may be multiple-choice. The displayed full hearts in concept art are not authoritative: slots start locked, then change to earned/spent according to §10.

### G. Numeric workspace and bridge art

![Numeric keypad reference](References/SkyBridge/07_Numeric_Workspace.png)

Reuse keypad layout and formula panel styling for bridge input only. Do not replace the conceptual life questions with speed-only arithmetic.

![Alternative wooden bridge look](References/SkyBridge/08_FirstPerson_WoodenBridge.webp)

Optional wood deck and simple rope/lantern style. Choose one consistent material system (stone preferred), preserve readable gap edges, and keep UI clear. This image shows multiple choice, which is superseded by the numeric entry mechanic.

## 4. Scientific contract and curriculum alignment

Teach the two equivalent observations for forward straight-line non-uniform speed:

1. Unequal distances in equal intervals of time.
2. Equal distances covered in unequal intervals of time.

A journey may contain uniform stretches but remain non-uniform overall. Equal total time and distance do not prove uniformity. This is the lesson after uniform motion and before velocity/acceleration; avoid requiring equations of constant acceleration, graphs, velocity vectors, or calculating average speed of a whole journey as the primary game mechanic.

For measured interval i with average speed `vAvg[i]`, duration `dt[i]` and distance `d[i]`:

```text
d[i] = vAvg[i] × dt[i]
D = sum(d[i]); T = sum(dt[i])
x[i+1] = x[i] + d[i]
```

Model each segment as idealized constant forward speed (therefore the segment average equals its constant speed), with different speeds across segments. In a given level all segment durations are equal. An abrupt mathematical speed change at a segment boundary is a simplified piecewise model, not a simulation of acceleration forces. Explain this once; do not add arbitrary easing that changes measured distances/times. If comfort requires a different presentation, preserve analytical data and disclose the presentation mode.

One Unity unit = 1 m. Use a single logical movement clock and the cumulative positions from the data. Position is `xStart + speed × elapsedWithinSegment`; calculate from clock, not accumulated frame deltas. Use a fixed world lane axis (+Z), and one straight horizontal line at constant height. HUD, bridge length, collider extents, ruler, time ticks and evaluator use the same values.

**15 s is active measured motion time, not a 15 s puzzle countdown.** Freeze the lesson clock while solving, building, reading feedback, using life questions, paused or in comfort/failure transitions. These are intentional experiment pauses; they are not included in the recorded motion. Clearly label `Motion time` and `Paused for repair`; do not claim the physical real-world elapsed play session is 15 s. At completion offer an optional continuous evidence replay with no problem pauses (15 simulated seconds) so the full motion pattern can be seen as one journey. In comfort mode this replay can use a stationary miniature/ghost on the same bridge rather than moving the camera.

At segment endpoints, automatically record position and time; display distance for the completed interval, then compare intervals side-by-side. Add optional `Equal-distance evidence` card after the level: choose a distance contained in two different-speed segments and compare exact travel times, e.g. Level 1 at 0.4 and 1 m/s, 1 m takes 2.5 and 1 s. This demonstrates the second definition without adding a separate graph game.

**Geometry convention:** The measured bridge is partitioned into consecutive spans between analytical checkpoints. A span includes its deck and any thin landing strip within the span; do not insert additional walkway distances between spans. Start/goal plazas extend outward beyond the measured route, not into it. Adjacent missing links are valid: the last repaired segment provides the safe standing edge for the next problem. At a seam use a tiny non-measured visual marker or invisible safety volume, not an extra traversed platform. The pending gap has no traversable collider until built. The body stops at exact analytical boundaries; the user's tracked head offsets are visual only and never influence the motion model. Use route body reference point (not head/hand) for distance. Keep collision edges aligned with xStart/xEnd; avoid overlapping colliders that let the user skip a gap.

## 5. Web asset acquisition — free, legal, automated where possible

The agent is authorized to download the listed free art packs for this lesson. The following publisher pages were checked on 2026-12-01 and advertise CC0. Direct ZIP URLs below were found in public source listings; actual ZIP payloads have not been downloaded or tested here. Revalidate at implementation time. Prefer the creator's own download; if a direct URL changes, use the official page's Download action (including free/continue-without-donating when offered). Do not guess archive URLs or scrape restricted content.

| Asset pack / creator | Publisher source (free download) | Use in Sky Bridge | Priority |
|---|---|---|---|
| Kenney Nature Kit | https://kenney.nl/assets/nature-kit | Low-poly trees, bushes, rocks, foliage; decorate island tops | Required art source, or Quaternius Nature fallback |
| Kenney Fantasy Town Kit | https://kenney.nl/assets/fantasy-town-kit | Stone/wood architectural dressing, posts, arch/ruin pieces where available | Preferred |
| Kenney UI Pack – Sci-Fi | https://kenney.nl/assets/ui-pack-sci-fi | Panel/button sprites, neutral buttons, progress frames | Preferred |
| Kenney Interface Sounds | https://kenney.nl/assets/interface-sounds | Numeric key, selection, success and confirmation sounds | Preferred |
| Kenney Impact Sounds | https://kenney.nl/assets/impact-sounds | Short bridge break/stone impact effects | Optional |
| Quaternius Ultimate Stylized Nature Pack | https://quaternius.com/packs/ultimatestylizednature.html | Alternative rocks, vegetation; FBX available | Fallback, not mandatory |
| Quaternius Modular Platformer Pack | https://quaternius.com/packs/modularplatformer.html | Optional clouds, modular platforms and collectible shapes; FBX available | Fallback |

Direct archive candidates (verify HTTP status, final origin, ZIP magic, contents, and license before importing):

```text
https://kenney.nl/media/pages/assets/nature-kit/37ac38a37b-1677698939/kenney_nature-kit.zip
https://kenney.nl/media/pages/assets/fantasy-town-kit/efe948d309-1754222374/kenney_fantasy-town-kit_2.0.zip
https://kenney.nl/media/pages/assets/ui-pack-sci-fi/d83f166279-1724181109/kenney_ui-pack-space-expansion.zip
https://kenney.nl/media/pages/assets/interface-sounds/fa43c1dd4d-1677589452/kenney_interface-sounds.zip
```

Creator-posted backup download pages (ZIP links are listed on these pages):

- Fantasy Town Kit: https://opengameart.org/content/fantasy-town-kit
- UI Pack – Sci-Fi: https://opengameart.org/content/ui-pack-sci-fi
- CC0 legal text: https://creativecommons.org/publicdomain/zero/1.0/

### Required acquisition and import procedure

1. Create a feature-local `Tools/DownloadSkyBridgeAssets.ps1` (or cross-platform Python script using standard library) and a machine-readable manifest of allowlisted pack IDs, page URLs, direct candidates, expected format, destination, license. Script downloads from the web at build/preparation time, not when playing VR. Use bounded retries/timeouts, HTTPS and a descriptive user agent; no account/password or paid purchase.
2. Download each archive to `Tools/Cache` outside Unity Assets (or feature-local staging outside Assets). Verify archive format, maximum size, safe extraction paths (no traversal, symlinks outside root, executables), and publisher license. Record SHA-256, final URL, date, pack/version if available. Preserve license text. Do not treat arbitrary third-party code as an asset.
3. Extract to staging. Prefer FBX to avoid requiring a new glTF importer; use OBJ with material/texture mapping only if necessary. Import a curated subset of meshes, PNGs, and WAV/OGG files, not every demo or editor script. Never import vendor `.unitypackage` blindly, execute code from an archive, or copy demo scenes, prefabs with scripts, sample Input Actions or package manifests.
4. Put imported copies under `Assets/NonUniformMotionVR/ThirdParty/<Creator>/<Pack>/`. Keep raw imported source files unchanged after import. Create wrapper prefabs, normalized scale/pivots, generated URP materials and collider meshes under `Generated/`. Keep only used textures, model and audio variants. Record all selected files in `ThirdParty/ASSET_PROVENANCE.md` and manifest. Include author credits even for CC0.
5. Do not assume a named bridge, floating island, portal, controller model or heart icon exists in a pack. Generate those essential pieces with simple Unity primitives/procedural meshes, text/icons, and URP materials when absent. Imported art should decorate, never define measured geometry. Generate sky gradient, low-poly floating rock/grass island, bridge deck, lanterns, runes, portal ring, cloud billboards and controller proxies as needed. No AI concept image is used as a runtime texture or UI screenshot.
6. If downloads are unavailable, keep the project compiling and construct a complete procedural environment with identical gameplay. Log which packs were blocked and the URL/manual download procedure; do not pretend the art was imported. Missing optional audio uses silence plus visual/haptic feedback. At least one selected external art pack should be imported and visible if network/host access permits.

## 6. Player controls, first-person motion and common loop

### Controller controls (both hands supported)

| Input | Action |
|---|---|
| Tracked HMD | Look naturally; never rotate the camera programmatically |
| Controller ray / aim | Point at buttons, keypad, help, portal |
| Trigger / select | Activate hovered world UI; enter a digit, confirm, build, begin guided crossing |
| Grip | Optional direct press or hold a visual tool; no required physical grip skill |
| Primary button | Confirm/continue when a valid action is available (same semantic action as UI) |
| Secondary button | Backspace while keypad focused; otherwise contextual help/back |
| Menu / supported pause action | Pause/resume; always provide a visible Pause button |
| Thumbstick | Optional snap turn only in unmeasured safe area, default off; no free locomotion during measured crossing |

Use feature-owned Input System actions with OpenXR controller bindings appropriate to installed interaction profiles. Set up action-based XRI controllers/ray interactors and XR UI input module per installed XRI version. Provide clear controller prompts and left/right-hand support. One EventSystem, one active XR Origin and camera, one AudioListener. Do not require hand tracking. Display controller proxies or simple gloves at tracked positions. Use ray and direct press UI interaction safely without double submissions.

### Core play loop

`Briefing → optional life questions → Start → Traverse existing section (if any) → Reach gap → Pause motion clock → Calculate → Enter numeric distance → Build → Cross at specified speed → Record interval → Next gap → Goal → Evidence → Level complete`.

1. Start on a safe platform with the objective and visible portal. Press Start via controller.
2. Travel is guided along the straight bridge. At each gap stop at the seam and show a single world-space panel. The player selects digits, decimal point, delete, clear and Build Link. A formula hint shows `d = v × t`; v is the current interval's average speed. No answer choices, no highlighted correct value, no other gaps' answer fields. Units fixed to metres.
3. Correct submission spawns/assembles an exact-length bridge link with a satisfying short build animation (clock paused). Activate the collider after assembly. Display `Link repaired`; press Cross or Continue to begin the measured movement. The crossing uses exactly that segment's duration and speed. Stop automatically at the next checkpoint. No extra transition time is counted.
4. At a prebuilt section, prompt Continue or traverse automatically after a previous checkpoint; always record its interval. Do not skip existing sections in total distance or time.
5. At the end of every segment show a small recorded strip: `5 s • 3 m`, for example. The result is visible only after the interval is completed. The learner can see that successive equal-time ticks have unequal spacing.
6. On reaching the goal, verify all required repairs, exact total motion time, endpoint, and completed evidence samples. Show the summary and level-complete modal. Portal advances only after acknowledgement and the required concept reflection.

### Numeric entry contract

Use invariant-culture decimal parsing (accept device-local decimal separator by normalization), positive finite values only. Blank/malformed text disables Build Link and does not cost a life. A well-formed but incorrect submitted length triggers failure. Compare exact decimal target where practical, or tolerance of 0.01 m; do not build a link with the slightly rounded input. Always generate accepted geometry from authoritative `d[i]`. Clamp keypad length (e.g. 6 characters) and reject negative/NaN/infinite inputs. Use a semantic submit guard so repeated triggers do not charge multiple lives. Formula help shows variable meanings, not the final answer. L1 worked example on a separate non-assessed panel may show `2 m/s × 2 s = 4 m`; no answers for the actual links before submission.

## 7. Level 1 — First Crossing (10 m / 15 s / 2 fixes)

**Learning goal:** Experience unequal distances in equal 5-second intervals, and apply the distance formula with small numbers.

Environment: a small sunny grass island, short stone bridge, two broken spans, lanterns and a clearly visible portal. Keep the same visual language as reference A/B. Use three measured spans. The first is already intact, so the student experiences a 2 m crossing before encountering a repair. The portal is exactly 10 m from the measured origin, not counting the approach plaza.

### Canonical variant L1-A (developer answer key, never show entire answer key during play)

| Span | Motion interval | Duration | Given average speed | Required length | End position | State at start |
|---|---|---:|---:|---:|---:|---|
| 1 | 0–5 s | 5 s | 0.4 m/s | 2 m | 2 m | Existing |
| 2 | 5–10 s | 5 s | 0.6 m/s | 3 m | 5 m | Fix 1 |
| 3 | 10–15 s | 5 s | 1 m/s | 5 m | 10 m | Fix 2 |

First popup at x=2 m:

```text
FIX 1 OF 2
Find the missing bridge length.
Average speed: 0.6 m/s
Crossing time: 5 s
Formula: d = v × t
Distance = [        ] m
[0–9 keypad] [.] [Delete] [Clear]
[BUILD LINK]
```

Expected 3 m. On success build and cross from 2 to 5 m in exactly 5 motion seconds. Second popup at x=5 m gives 1 m/s and 5 s. Expected 5 m. Cross to x=10 m at t=15 s.

Wrong answer example: learner enters 2 m for Fix 1. Show `Chosen: 2 m; required: 3 m; d = 0.6 × 5 = 3 m` after submission. The attempt collapses and the learner needs an earned life to try a different variant. Never carry over a repaired link from a failed attempt.

Completion: show the three equal-duration intervals and 2 m, 3 m, 5 m traveled; visually compare unequal lengths. Explain: `Each interval lasted 5 seconds, but the distances were different. Your journey was non-uniform.` Acknowledge the explanation to unlock Level 2. Optional comparison: a 1 m portion takes 2.5 s at 0.4 m/s, but 1 s at 1 m/s.

## 8. Level 2 — Skyway Repair (20 m / 15 s / 4 fixes)

**Learning goal:** Repeat the same formula using a shorter equal time interval; compare equal distances at different speeds; recognize that the whole journey is non-uniform even if some spans repeat.

Environment: reuse the island/bridge/portal prefabs; a longer straight skyway above a cloud layer with cyan crystals. Add two intact sections and four actual missing spans. Keep the camera directly along the lane; do not arrange the four repairs side-by-side.

### Canonical variant L2-A

| Span | Motion interval | Duration | Given average speed | Required length | End position | State at start |
|---|---|---:|---:|---:|---:|---|
| 1 | 0–2.5 s | 2.5 s | 1 m/s | 2.5 m | 2.5 m | Existing |
| 2 | 2.5–5 s | 2.5 s | 2 m/s | 5 m | 7.5 m | Fix 1 |
| 3 | 5–7.5 s | 2.5 s | 1 m/s | 2.5 m | 10 m | Fix 2 |
| 4 | 7.5–10 s | 2.5 s | 2 m/s | 5 m | 15 m | Fix 3 |
| 5 | 10–12.5 s | 2.5 s | 1 m/s | 2.5 m | 17.5 m | Existing |
| 6 | 12.5–15 s | 2.5 s | 1 m/s | 2.5 m | 20 m | Fix 4 |

Each popup uses the same formula; input remains blank. Fix 1 and Fix 3: `2 × 2.5`; Fix 2 and Fix 4: `1 × 2.5`. Do not require division or complex decimals. The learner may optionally reveal variable definitions using Help. The given quantities and formula remain visible; the student does the calculation. On correct answers, build 5 m, 2.5 m, 5 m and 2.5 m respectively, in route order, one at a time. Read these answers only in developer tests and after each commitment.

The motion evidence panel contains 6 samples. Compare span 2 at 2 m/s and span 3 at 1 m/s: a distance of 2.5 m takes 1.25 s at the higher speed, 2.5 s at the lower speed. Do not imply span 2's entire 5 m took 1.25 s. Show this as a small subsegment illustration, not an additional required repair.

Spans 5 and 6 have the same speed. In the continuous 15-second replay, those two spans form a uniform stretch of 5 m in 5 s, while the full 20 m journey is non-uniform. Show the contrast using measured marker spacing. `LEVEL 2 COMPLETE` then Next Level.

## 9. Level 3 — Portal of Motion (30 m / 15 s / 6 fixes)

**Learning goal:** Independently apply the formula repeatedly, experience several different distances in equal time, and use evidence to justify the motion classification. Increase number of repairs, not arithmetic complexity.

Environment: a longer straight suspended bridge with six consecutive missing spans, gold/violet goal arch, six small progress markers in HUD. Keep surroundings simple and use distant scenery to imply height. The initial safe platform is outside the measured route. Each repaired deck provides the safe edge of the next gap. No alternate routes.

### Canonical variant L3-A

| Span / Fix | Motion interval | Duration | Given average speed | Required length | End position |
|---|---|---:|---:|---:|---:|
| 1 | 0–2.5 s | 2.5 s | 1 m/s | 2.5 m | 2.5 m |
| 2 | 2.5–5 s | 2.5 s | 2 m/s | 5 m | 7.5 m |
| 3 | 5–7.5 s | 2.5 s | 3 m/s | 7.5 m | 15 m |
| 4 | 7.5–10 s | 2.5 s | 2 m/s | 5 m | 20 m |
| 5 | 10–12.5 s | 2.5 s | 1 m/s | 2.5 m | 22.5 m |
| 6 | 12.5–15 s | 2.5 s | 3 m/s | 7.5 m | 30 m |

Popup example (Fix 3): `Average speed 3 m/s; Crossing time 2.5 s; Find d = [ ] m; Build Link`. Expected 7.5 m. Include formula support on request; default panel still displays given quantities, units and a small `d = v × t` label. Do not change to a different formula or introduce acceleration equations. Each repair is separately assessed. The user crosses every repaired span and the portal activates only at 30 m and 15 motion seconds with all 6 repairs completed.

After completion, show `2.5, 5, 7.5, 5, 2.5, 7.5 m` with one 2.5 s time label per interval, then `LEVEL 3 COMPLETE`. Explain why the distances are unequal and that larger distances within identical intervals represent greater average speed. Offer optional 15-second continuous replay. Next action opens the final three-question assessment, not a fourth bridge level.

## 10. Collapse, life system and adaptive retries

### Exact life policy (explicit design decision resolving “two lives”)

Each level has **one initial attempt plus up to two earned recovery retries**. At level entry, both life slots are locked, no life is earned, and the player may start without earning either. The HUD says `Recovery lives: 0/2` with two locked heart slots, rather than pretending two lives are already secured. Provide an optional Earn Life checkpoint action before starting and after a collapse. Correct answers unlock one specific heart. A heart can only be earned once in the current level session and spent once. Do not let a spent heart recharge. A new level or explicit full level restart starts a new session with two locked slots; never reset the slots merely because an attempt changes variant.

- On wrong numeric submission, set failure guard, freeze measured movement and disable all repair interactions. Show the attempted value and correct formula/result. Animate **all measured bridge decks**, including intact and previously repaired links, crumbling/falling into the open sky. Keep decorative islands and the start/goal plazas intact. Disable colliders in a controlled order. Do not collapse unrelated scene/environment objects.
- Simulate a short first-person fall using fragments passing the player's hands, visual vignette and fade. Default VR mode avoids camera free-fall; see §14. Do not include falling in measured motion. At black fade, return to a stable start/recovery platform. The repair attempt is failed even if no life is available.
- If an earned heart exists, offer `Use life & retry` (consume exactly one) or `Restart level` (new session, reset earned lives). If no earned heart exists but a locked slot remains, present one short concept question for that slot. Correct: mark Earned, show `Life secured`; then allow Use Life, spending it exactly once. Incorrect: explain why; that slot becomes unavailable for the current level session (no infinite guessing). If another locked slot exists, offer its distinct question. If neither usable earned nor locked slot remains, show `LEVEL FAILED – RESTART LEVEL`. Do not silently give a free retry.
- After spending a heart, select a different same-level variant, reset time, position, repaired links, all colliders and evidence, then show the new briefing. Do not preserve the failed answer key or restore the partially built bridge. Previously secured, unspent hearts remain secured. After a successful level, unused hearts do not transfer.
- Full restart (including when recovery is exhausted) resets life slots but must choose a different validated variant. The learner is not locked out permanently. Record restarts, not a punitive score.

### Concept question bank for recovery (not a speed-only numerical quiz)

Use shuffled single-answer options, one question per earned-life attempt, distinct questions within a level. Display three short choices, none pre-highlighted. Mark the slot only after submission, no question countdown.

| ID | Question | Correct choice | Distractor 1 | Distractor 2 |
|---|---|---|---|---|
| R1 | Which describes non-uniform motion? | Unequal distances in equal time intervals | Equal distances in equal time intervals throughout | The object stays at rest throughout |
| R2 | A traveler covers 2 m, 4 m and 3 m in successive 1 s intervals. What is the motion? | Non-uniform | Uniform | At rest |
| R3 | A traveler covers 4 m in 1 s, then another 4 m in 2 s. What does this show? | Non-uniform motion | Constant speed throughout | No motion |
| R4 | A traveler covers 1 m and then 3 m, each in 1 s. Which interval is faster on average? | The 3 m interval | The 1 m interval | Both have the same average speed |
| R5 | Can a non-uniform journey include a constant-speed stretch? | Yes | No | Only if total distance is zero |
| R6 | Two travelers finish 10 m in 5 s. Must both have moved uniformly? | No, individual interval distances may differ | Yes, always | Yes, if they start together |
| R7 | Two equal 5 m sections take 2 s and 5 s. Which has greater average speed? | The 2 s section | The 5 s section | Both are equal |
| R8 | Distances are 2 m, 2 m, 5 m in equal consecutive intervals. Is the whole trip uniform? | No | Yes, because two intervals match | Yes, because the intervals have equal time |

R1–R8 may be used across levels; prefer R1/R2 in Level 1, R3/R4/R7 in Level 2, R5/R6/R8 in Level 3, rotating variants and avoiding immediate repeats. Give one-sentence concept feedback on every question.

### Curated level variants (all retain distance, time, number of repairs)

Store these as data assets, not conditional code. Each list is the full ordered array of span distances. Derive speeds as `length / duration`; keep `Existing` indices as specified (1-based). Missing links are all other indices. The player sees only current givens and past completed evidence. Do not display the hidden distance sequence before the trial.

| ID | Duration per span | Distances (m) | Existing span indices | Theme accent |
|---|---:|---|---|---|
| L1-A | 5 s | 2, 3, 5 | 1 | Cyan |
| L1-B | 5 s | 3, 5, 2 | 1 | Amber |
| L1-C | 5 s | 4, 2, 4 | 1 | Teal |
| L1-D | 5 s | 2, 4, 4 | 1 | Violet |
| L2-A | 2.5 s | 2.5, 5, 2.5, 5, 2.5, 2.5 | 1, 5 | Cyan |
| L2-B | 2.5 s | 5, 2.5, 2.5, 2.5, 5, 2.5 | 1, 4 | Amber |
| L2-C | 2.5 s | 2.5, 2.5, 5, 2.5, 2.5, 5 | 2, 5 | Teal |
| L2-D | 2.5 s | 2.5, 5, 5, 2.5, 2.5, 2.5 | 1, 6 | Violet |
| L3-A | 2.5 s | 2.5, 5, 7.5, 5, 2.5, 7.5 | None | Cyan |
| L3-B | 2.5 s | 5, 7.5, 2.5, 2.5, 7.5, 5 | None | Amber |
| L3-C | 2.5 s | 7.5, 2.5, 5, 5, 7.5, 2.5 | None | Teal |
| L3-D | 2.5 s | 5, 2.5, 7.5, 7.5, 2.5, 5 | None | Violet |

Validate every variant before saving and loading: correct total distance and time; number of missing links exactly 2/4/6; positive finite speed, at least two unequal lengths at equal time; achievable geometry; no more than 3 m/s; a changed numeric pattern and visibly different layout/accent compared with the immediate previous attempt. Use shuffled bag, unseen-first then reshuffle excluding the previous ID. Canonical A may be first for new learners; shuffle subsequent picks. Include no immediate repeat after failed attempt, full restart or remediation. Keep the difficulty stable; do not make randomized nonsensical numbers. If a data row is invalid, refuse to start it and log the specific failure.

## 11. Final assessment and chapter routing

After every successful level show a modal `LEVEL COMPLETE` with `Motion distance`, `Motion time`, `Links repaired`, interval evidence, short explanation, `Replay evidence` and `Next`. All game movement stops while this UI is open. On Level 3, Next opens exactly three single-answer concept questions. Do not mix recovery answers into the final score. Require all three answers before Submit; shuffle option order, show no correctness until submission.

| Question | Correct answer | Distractor A | Distractor B |
|---|---|---|---|
| 1. You travel 2 m, 3 m and 5 m, each in 5 s. What type of motion is this? | Non-uniform motion | Uniform motion | At rest |
| 2. Two equal 4 m sections take 2 s and 4 s. Which statement is true? | The motion is non-uniform overall | The motion is uniform because the distances match | The average speed in both sections is equal |
| 3. A traveler covers 2 m, 2 m, then 5 m in three equal intervals, at constant speed within each interval. How should the full journey be classified? | Non-uniform overall, with an initial uniform stretch | Uniform overall | Entirely at rest |

Exact score routes inherited from the existing chapter convention:

- 3/3: show `TOPIC COMPLETE`, invoke serialized `NextTopicRequested` event and optionally load configured next scene (`Velocity` scene name must be confirmed in the actual project, not guessed). If scene is absent from Build Settings or unconfigured, leave completion panel visible and report actionable warning.
- 2/3: preserve Level 1 completion, reset Levels 2 and 3 and their life sessions, begin a different Level 2 variant.
- 0–1/3: reset all three levels and life sessions, start a different Level 1 variant.

Clear quiz answers on remediation. Retain variant history, accessibility settings and session evidence summary. Each level must be completed again as routed. Life slots earned in prior completed sessions do not transfer.

## 12. Required scene hierarchy and asset structure

Build only one reusable scene, with one active level at a time. Suggested hierarchy:

```text
SkyBridge_Root
  Systems
    Bootstrap / SceneBindings
    GameFlow / LevelDirector / VariantDeck / SessionProgress
    SimulationClock / MotionModel / GuidedTraversal
    RepairController / BridgeBuilder / CollapseController
    RecoveryLifeController / RecoveryQuestionController
    EvidenceRecorder / ReplayController / FinalAssessment / NextTopicRouter
    InputRouter / XRInteractionManager / EventSystem
  Player
    XROrigin
      CameraOffset
        Main Camera
        LeftController (tracked, ray, optional direct press)
        RightController (tracked, ray, optional direct press)
    DesktopFallback (inactive in XR)
  Environment
    Sky / DistantClouds / FloatingIslandBackdrop
    StartIsland / GoalIsland / Portal
    DecorativeTreesRocks / Waterfalls / Lanterns / Crystals
    Lighting
  MeasuredRoute
    StartAnchor / EndAnchor
    SpanPool (six maximum)
    CheckpointMarkers / GapOutlines / RecordedTimeMarkers
    CollapseFragmentPool / SafetyBounds
  WorldUI
    Intro / Briefing / HUD
    FormulaPopup / Keypad / FormulaHelp
    IntervalEvidence / LevelComplete
    CollapseFeedback / RecoveryCheckpoint / LifeQuestion
    Pause / Settings / FinalQuiz / QuizResult / TopicComplete
```

```text
Assets/NonUniformMotionVR/
  SkyBridge/ (use if feature root is already occupied; all paths below relative to chosen feature root)
  Scripts/Runtime/{Core,Data,Motion,Gameplay,Input,UI,Replay,Audio}
  Scripts/XR/
  Scripts/Editor/
  Assemblies/ (or colocated asmdefs at script folder roots)
  Input/SkyBridge.inputactions
  Data/{Levels,Variants,Questions,Settings}
  Prefabs/{Environment,Bridge,UI,XR}
  ThirdParty/{Kenney,Quaternius,ASSET_PROVENANCE.md}
  Generated/{Meshes,Materials,Prefabs,ImportReports}
  Tests/{EditMode,PlayMode}
  Tools/ (scripts/manifest; store archive cache outside Unity Assets)
```

Feature-owned runtime, XR, editor, EditMode-test and PlayMode-test assembly definitions. Put asmdefs at boundaries so nested scripts compile into the intended assemblies; don't create an empty Assemblies folder with no applicable scripts. Core has no XR dependency. Guard optional XR adapters using installed package/version defines without substituting desktop for the required VR experience. Editor and test assemblies are not part of the player build.

## 13. Implementation architecture and required separate scripts

Create each named file with complete compile-ready implementation or document an equivalent clean separation. Do not return empty stubs. Keep dependencies explicit via serialized SceneBindings, prefab references and ScriptableObjects. Runtime logic must not depend on UnityEditor. No scene-object searches, string-based discovery, or use of other lesson managers. Avoid recurring allocations while traversing.

| Script file | Responsibility |
|---|---|
| `SkyBridgeMath.cs` | Pure interval length, cumulative position, average speed, numeric comparison and input validation. |
| `SkyBridgeSegmentData.cs` | Immutable/runtime segment snapshot: index, speed, dt, length, cumulative endpoints and initial repair state. |
| `SkyBridgeVariantDefinition.cs` | ScriptableObject variant ID, span data, initial existing indices, decoration palette. |
| `SkyBridgeLevelDefinition.cs` | Level target distance/time/fix count, learning text and variant references. |
| `SkyBridgeSettings.cs` | Tolerances, accessibility, replay/comfort defaults, next-topic config. |
| `SkyBridgeVariantValidator.cs` | Rejects invalid totals, count, lengths, durations, speed limits, uniform-only patterns or duplicate IDs. |
| `SkyBridgeVariantDeck.cs` | Unseen-first variant selection with no immediate repeats. |
| `SkyBridgeSimulationClock.cs` | Authoritative paused/resumed logical clock; deterministic logical stepping. |
| `ISkyBridgeClock.cs` | Clock contract; fake clock for tests. |
| `SkyBridgeManualClock.cs` | Deterministic injectable clock. |
| `SkyBridgeMotionModel.cs` | Analytical piecewise-linear position and interval boundary sampling. |
| `SkyBridgeGuidedTraversal.cs` | Controller-initiated crossing, route reference body, XR Origin position integration, exact endpoint. |
| `SkyBridgeGameState.cs` | Explicit state enum and transition policy. |
| `SkyBridgeGameFlow.cs` | Sole owner of progression, failure, retries, completion and quiz transitions. |
| `SkyBridgeSessionProgress.cs` | Attempts, life slots, completion, variants seen, evidence and settings. |
| `SkyBridgeLevelDirector.cs` | Applies validated data, resets scene pools, exposes current segment. |
| `SkyBridgeSceneBindings.cs` | All serialized systems/prefab/UI/scene dependencies. |
| `SkyBridgeBootstrap.cs` | Validates scene/data and safely initializes active mode. |
| `SkyBridgeRouteBuilder.cs` | Creates/updates span meshes, anchors, gap outlines and collider sizes from data. |
| `SkyBridgeSpanView.cs` | Individual deck visual and collider state, initially missing/assembled/collapsing. |
| `SkyBridgeSpanPool.cs` | Reuses six spans and marker sets; allocation-free during crossing. |
| `SkyBridgeRepairController.cs` | Current repair request, numeric submission and one-shot evaluation. |
| `SkyBridgeRepairResult.cs` | Immutable result, selected value, required value, error, variant/attempt IDs. |
| `SkyBridgeCollapseController.cs` | All-span collapse presentation, collider shutdown, fragment pool and reset. |
| `SkyBridgeFragmentPool.cs` | Preallocated, bounded visual-only debris rigidbodies or scripted animation. |
| `SkyBridgeLifeController.cs` | Two locked/earned/spent/unavailable slots; atomic earn/spend rules. |
| `SkyBridgeQuestionDefinition.cs` | ScriptableObject question with answer IDs, distractors and feedback. |
| `SkyBridgeRecoveryQuestionController.cs` | Unique life question selection, evaluation and state transitions. |
| `SkyBridgeFinalQuizController.cs` | Exactly three final questions and answer gating. |
| `SkyBridgeAssessmentRouter.cs` | Pure routing by score; 3/2/0–1. |
| `SkyBridgeNextTopicRouter.cs` | Serialized event and validated optional scene load. |
| `ISkyBridgeInputSource.cs` | Semantic input contract (select, confirm, pause, keypad, cross). |
| `SkyBridgeInputRouter.cs` | Shared semantic actions and UI gating. |
| `SkyBridgeXRInputSource.cs` | XRI/OpenXR controller action adapter. |
| `SkyBridgeXRModeSelector.cs` | Valid HMD/controller detection and optional desktop testing mode. |
| `SkyBridgeDesktopInputSource.cs` | Mouse/keyboard testing controls. |
| `SkyBridgeComfortController.cs` | Vignette, fade, comfort modes, safe respawn, unforced HMD pose. |
| `SkyBridgeHaptics.cs` | Short optional controller pulses, capability checks. |
| `SkyBridgeKeypad.cs` | Numeric buffer, decimal separator, delete/clear and one-shot submit. |
| `SkyBridgeFormulaPopup.cs` | Displays current givens, formula and empty numeric field. |
| `SkyBridgeHUD.cs` | Level, motion time, target, progress and heart states. |
| `SkyBridgeBriefingView.cs` | Objective and Start/Earn Life actions. |
| `SkyBridgeIntervalRecorder.cs` | Authoritative checkpoint/interval samples from model. |
| `SkyBridgeEvidenceView.cs` | Recorded time-distance table/markers and equal-distance comparison. |
| `SkyBridgeReplayController.cs` | Optional continuous replay or stationary ghost, no changes to score or life. |
| `SkyBridgeFailureView.cs` | Error reason, substitution and retry/life actions. |
| `SkyBridgeLifeView.cs` | Clear locked/earned/spent/unavailable heart UI. |
| `SkyBridgeQuestionView.cs` | Neutral concept answer options, feedback after submit. |
| `SkyBridgeLevelCompleteView.cs` | Blocking level summary, replay and next. |
| `SkyBridgeQuizView.cs` | Final assessment, submission and result. |
| `SkyBridgePauseView.cs` | Pause, resume, comfort/settings and controlled restart. |
| `SkyBridgeAudio.cs` | Optional CC0 audio and silent fallback. |

Editor-only scripts:

| Script | Responsibility |
|---|---|
| `SkyBridgeAssetCatalog.cs` | Reads import provenance and identifies curated models/audio/sprites. |
| `SkyBridgeMaterialFactory.cs` | New shared URP materials, no edits to original source. |
| `SkyBridgeMeshFactory.cs` | Procedural island, straight span/deck, portal and safety geometry. |
| `SkyBridgePrefabFactory.cs` | Builds normalized wrappers and reusable UI/bridge/controller prefabs. |
| `SkyBridgeDataFactory.cs` | Creates 3 level assets, 12 variants, recovery bank, exactly 3 final questions. |
| `SkyBridgeEnvironmentBuilder.cs` | Composes simple open sky landscape using downloaded and procedural art. |
| `SkyBridgeXRBuilder.cs` | Builds feature-owned XR rig, action asset and world UI with installed package APIs. |
| `SkyBridgeSceneBuilder.cs` | Idempotent assembly of only the new SkyBridge root in exact target scene. |
| `SkyBridgeDependencyAudit.cs` | Verifies feature isolation and allowed package/source dependencies. |
| `SkyBridgeProjectValidator.cs` | Checks scene, wiring, data, XR, cameras, UI, geometry and build readiness. |

### State machine (only GameFlow changes state)

```text
Boot → Intro → LevelBriefing
LevelBriefing ↔ OptionalLifeQuestion
LevelBriefing → AtCheckpoint
AtCheckpoint → RepairInput (missing) or ReadyToCross (existing)
RepairInput → Building (correct) or Collapse (wrong)
Building → ReadyToCross
ReadyToCross → Traversing → IntervalEvidence → AtCheckpoint
IntervalEvidence (last span) → LevelComplete
Collapse → SafeRespawn → FailureFeedback
FailureFeedback → RecoveryQuestion or SpendLife or LevelFailed
RecoveryQuestion → FailureFeedback (earned or unavailable slot)
SpendLife → VariantReset → LevelBriefing
LevelFailed → RestartLevel → VariantReset → LevelBriefing
LevelComplete ↔ ReplayEvidence
LevelComplete → LevelBriefing (next) or FinalQuiz (after L3)
FinalQuiz → QuizResult → TopicComplete or Remediation → LevelBriefing
```

Pause is an orthogonal feature state that remembers the prior state; do not globally set `Time.timeScale`. UI remains usable. Input routing is state-based: prevent movement during numeric entry, prevent keypad presses during crossing, ignore duplicate confirms during builds, disallow life spending outside failure recovery. Unsubscribe event handlers symmetrically. Treat attempt ID and failure guard as authoritative to prevent stale events on retries.

## 14. XR rig, locomotion and comfort (mandatory)

Implement actual first-person headset play. The original references show a person at the front of the bridge; maintain that framing at each gap and keep the path straight into the distance. Never attach a follow camera to a separate robot. Do not move the player's real body or require walking to a physical edge.

- Reuse the existing Main Camera if appropriate as a child of XR Origin camera offset. Set tracked pose driver / input action tracking using installed XRI/OpenXR APIs. Maintain natural head pose and hand motion in local tracking space. Set camera clipping planes and height calibration for seated and standing (comfortable nominal eye height around 1.5–1.7 m). Do not force head height if physical tracking provides it.
- Controller interaction must work with both hands, no dependence on a mouse, keyboard, external controller models, touchscreen or physical hand tracking. Bind supported OpenXR profiles in the installed project (e.g. Touch Controller, Index, simple controller where supported; confirm device-specific bindings). Feature-owned actions, ray and controller feedback. Provide a visible start, pause, cross, build, and keypad button even if a hardware menu/primary button is unavailable.
- **Default guided crossing:** user confirms Cross with controller; translated XR Origin follows analytical reference body horizontally at prescribed speed. No camera rotation, bob, shakes, forced head motion, rail turns, sudden view pitch, or physics-based player velocity. Use a forward comfort vignette while moving. Segment transitions and clock behavior are documented in §4. User may stop via Pause (feature time freezes). Keep option to reduce or disable haptics.
- **Comfort alternative:** fade/teleport between validated endpoints on the same straight path while a stationary viewpoint or small route marker visibly animates the exact motion interval. Keep controller interaction and model time correct; clearly label comfort presentation as not continuous physical locomotion. Do not change distance or speed to accommodate comfort. Give users a choice before starting and during safe pauses. Do not claim a teleport demonstrates continuous player walking.
- **Collapse:** visually destroy the bridge, with warning and short falling illusion. Default comfort mode uses a vignette/fade and stationary-view falling debris, then respawns in a safe location (no actual accelerated HMD camera fall). Optional brief downward XR Origin movement may be offered only with explicit opt-in, gentle bounded effect, fade and no forced rotation. Always permit skip and immediate fade. Never show the concept quiz during the fall. A failed calculation counts once whether fall presentation is skipped or shown.
- Limit tracking displacement for gameplay using a route-reference anchor and safety volume. Warn and pause if physical head moves beyond the comfortable safe region; do not move the camera to compensate for real head movement. Ignore tracked head motion in scientific calculations.
- Use world-space canvas with XR-compatible raycasting/input module, physically sized and comfortably placed 1.5–2.5 m away, controller rays visible while UI is open, large readable buttons and high contrast. Keep one EventSystem. Test both seated and standing on real hardware if accessible.
- Desktop fallback: mouse point/click, numeric keyboard, Backspace, Enter, Escape/P; `Cross` can be clicked; same flow and evidence. Desktop is not the final intended experience. If XR hardware unavailable, report precisely what was tested and what remains unverified. Never mark VR hardware acceptance passed based only on desktop or mocked input.

## 15. UI design, asset construction and level art direction

Use a simple sky world with a few floating grass-topped rocks, a soft blue sky gradient, sparse low-poly clouds, 2–3 decorative waterfalls, small trees, crystals, lanterns and an arch/portal. No giant procedural open-world terrain, moving weather, unrelated exploration, enemies, or vehicles. Background islands are decorative, not reachable. All three levels reuse scenery and materials with distance/length and accent changes. Avoid bright overlapping emissive panels that hide the gap. Keep realistic relative bridge scale: width about 1.8–2.2 m, deck thickness 0.15–0.25 m; all longitudinal extents driven by data. Use guardrail decoration along completed sections where it doesn't occlude the view; do not create invisible rails over missing sections. Do not use floating platforms positioned sideways or stair-height steps in measured lane. Use a visible open drop under the deck, not a flat painted plane.

Persistent HUD, minimal and never revealing future answers:

```text
SKY BRIDGE  |  NON-UNIFORM MOTION
LEVEL 2       Target: 20 m / 15 s       Fixes: 1/4
Motion time: 5.0 / 15 s     Distance: 7.5 / 20 m (example after first fix)
Recovery lives: [earned/locked/spent icons]  Pause
```

All readings in example are illustrative states; actual values come from current variant. Distinguish total motion time, elapsed motion time and repair popup status. Display `Paused for repair` when necessary. The current gap marker says `Fix 2 of 4`, not the correct length. Show formula input as a single panel:

```text
BUILD MISSING LINK 2
Average speed = 1 m/s
Crossing time = 2.5 s
Distance = speed × time
[       ] m
[7][8][9]  [4][5][6]  [1][2][3]  [0][.][⌫]
[CLEAR]        [BUILD LINK]
```

Do not prefill the substitution result. On valid answer, dismiss popup, assemble bridge, green check plus text, optional gentle haptic and sound. Wrong answer: red warning and text plus collapse (not color alone). Use TextMeshPro, 9-sliced UI sprites or generated panel material, large typography, accessible controller hit areas and no blinking warnings. Numeric inputs must remain fully controllable using rays. Build UI in actual uGUI/TMP canvas, never flattened screenshots. Use clear disabled states and visible unit labels.

Evidence panel: each completed interval has a horizontal bar whose length matches actual distance, a duration label and time endpoint. Use a common scale and compare across intervals. No graph-plotting tasks; subsequent curriculum already teaches graphs. For equal-distance comparison, show two short equal-length strips with different time labels. `LEVEL COMPLETE` blocks traversal; one Next and optional Replay. At life checkpoint show one question and three choices. On correct concept response `Life secured` plus one glowing heart. On failure reason show entered and correct value and substitution. Final quiz has three separate questions, no timer pressure.

### Performance and optimization

Target a stable native headset refresh rate (at least 72 FPS on an intended standalone headset supporting it), verify on target hardware rather than declaring success. URP with single-pass instanced/multiview where supported, baked/simple lighting, one main directional light, modest shadow distance and no expensive post-processing. Use low-poly art, shared materials, GPU instancing when supported, simple particles, no expensive translucent waterfall meshes. Pool bridge and debris views, cap collapse fragments (e.g. 36–48), disable inactive physics and avoid per-frame allocations/UI rebuilds. Use capped texture sizes for distant decor, static batching where suitable and profiling on hardware. Maintain readable text at headset resolution. Do not modify shared quality settings silently; document recommended headset settings if necessary.

## 16. Build sequence — execute in this order

1. **Audit and protect:** verify project root, actual package versions and target scene; hash existing scripts and relevant assets, backup target scene; identify existing feature paths and boundaries. Confirm XR is installed/configured; report any missing dependencies or settings requiring manual approval. Create only new feature files and assemblies.
2. **Acquire web assets:** execute the allowlisted downloader with license and checksum manifest; inspect/import curated FBX, textures, UI and audio. Generate clean URP materials and wrappers. Document download errors and fallback art. Do not add a new glTF package just for art.
3. **Implement and test pure logic:** math, variants, clock, motion model, repair parser/evaluator, life slot rules, quiz routing. Validate all 12 variants before building any geometry. Make unit tests fail on incorrect totals rather than normalizing values silently.
4. **Create level and question data:** write the three canonical variants, nine alternatives, level settings and question banks. Validate counts and exact quiz routes. Use developer-only answer keys in data/testing; never expose future answer keys to learner UI.
5. **Create scene/asset prefabs:** reusable islands, sky backdrop, portal, bridge decks sized analytically, safe anchor seams, gap outlines, hand proxies, HUD panels, keypad and feedback views. Use the references only as art direction.
6. **Build flow and scene:** implement semantic events, one authoritative state machine, repair animation/colliders, guided traversal, interval evidence, all-span collapse, life recovery and variant reset. Wire explicitly; no search-based runtime injection. Build exact scene with Editor menu `Tools/Sky Bridge/Build Scene` and `Tools/Sky Bridge/Validate Scene`. Builder can run twice without duplicate roots, cameras, input modules or asset changes outside scope.
7. **Configure actual XR controls:** use installed XRI package and OpenXR profiles. Ensure world-space UI works by controller ray and tracked pose. Provide seated/standing calibration, default comfort, optional comfort presentation and pause. Test desktop only as supplemental flow testing.
8. **Wire assessments and completion:** verify all three levels, 2/4/6 successful repairs, recovery after failure, new variant, level complete and final three-question routes.
9. **Validate and deliver:** run all tests, scene validator, dependency audit, build smoke test and headset smoke test if hardware available. Report Build Settings/next-topic config and all actual results. Save the scene and report changed-file hashes. Do not claim a complete implementation if the scene does not run, controller input is not wired or hardware has not been verified.

## 17. Required automated tests and manual VR acceptance

### EditMode (pure and deterministic)

- All 12 variants sum to their exact 10/20/30 m target, exactly 15 s, and exactly 2/4/6 missing links. Validate positive finite data, uniform durations, speed variation, no duplicate IDs. Test incorrect totals and counts rejected.
- Canonical results: L1 required lengths 3 and 5; L2 required lengths 5, 2.5, 5, 2.5; L3 required lengths 2.5, 5, 7.5, 5, 2.5, 7.5. Recompute from speed × time rather than repeating hardcoded answer assertions only.
- Motion model exact endpoints and sample positions, fixed direction, no added distance between spans. Compare results across different step sizes and pause/resume sequences. 15 s excludes repair/feedback/fall durations. Model replay samples identical to measured run.
- Numeric parsing: blank, malformed, negative, nonfinite, localized decimal, valid decimal, tolerance edge, duplicate submit. Wrong valid submission fails exactly once; invalid input doesn't collapse. Geometry uses canonical length on tolerated correct entry.
- Variant deck unseen-first and no immediate repeat on all failure/restart routes. Current life state remains intact after variant change.
- Life slots: start locked, earn only after correct question, spend once, incorrect question unavailable, no third recovery, no negative count, no transfer to next level, restart resets only new session. Test duplicate question submission and stale callback.
- Final quiz requires exactly 3 responses; scores 0,1,2,3 route precisely; invalid next-topic scene safely stays on complete panel.
- State transitions reject illegal crossing, build, collapse or recovery actions and stale attempt IDs.

### PlayMode (scene/gameplay integration)

- Scene has exactly one active camera, AudioListener, XR Origin, XR interaction manager and EventSystem in XR mode; desktop fallback switches safely without duplicate active cameras. No missing script/serialized bindings.
- Each canonical level starts with exact number of missing spans. Missing span has no collider across gap, accepted repair creates correctly sized mesh/collider, next checkpoint matches analytical position. Traversal cannot bypass required repairs. All spans use one straight axis/height.
- Controller semantic events drive numeric field, Build, Cross, pause, recovery question, and next actions. Correct repair never exposes future answers. Only one active calculation popup. Timer does not advance while UI is modal.
- Complete L1–L3 using expected numeric answers; confirm all interval samples, total 10/20/30 m and 15 s, exactly 2/4/6 fixes, one Level Complete popup per completed level.
- Submit wrong answer after one or more correct repairs: all measured decks collapse, all route repair state resets, safe respawn, one failure event, previous variant excluded. No old fragments/colliders remain. Fall time excluded. Test life questions wrong/correct, earned/spent state, exhausted recovery and explicit restart.
- Pause/resume during traversing, at repair, at recovery; no double counting. Continuous replay independent of score and lives. Comfort mode endpoint presentation preserves recorded totals.
- Complete final assessment all score routes. Scene routing fails safely for missing destination. No stale answers or duplicated events after remediation.
- Build scene twice, assert idempotence. Audit only allowed feature assets and installed package dependencies. Existing project file hashes unchanged except intended scene and explicitly approved additions.

### Real headset manual smoke-test checklist

- OpenXR runtime starts; headset stereoscopic rendering and 6DoF tracked HMD and both controllers function.
- Start and every numeric key, decimal, delete, submit, Cross, pause, life question and Next can be performed exclusively with controllers; no keyboard dependency.
- Readable UI at natural distances, no eye strain from forced focus, no camera rotation, stable viewpoint during quiz, no unsafe real walking requirement. Default fall fade works; optional fall effect disabled until explicitly chosen.
- Complete all three levels at least once on intended headset, including wrong-answer collapse/recovery, and complete final quiz. Test seated and standing and left-handed use. Record refresh rate/frame timing and comfort issues without inventing hardware results.
- Confirm actual build target and XR loader; if device is unavailable, clearly mark all headset checks `Not tested – hardware unavailable` and provide exact reproducible smoke-test steps. Desktop pass alone is not VR acceptance.

## 18. Definition of done and delivery report

Deliver a runnable Unity lesson, not just this specification. The implementation is accepted when:

- `Assets/Scenes/Non_Unifrom_Motion.unity` is saved, wired and opens without missing scripts. Only the intended scene and new feature-owned assets changed.
- The player is the first-person VR traveler with two tracked controllers; no spectator viewpoint or third-person substitute. All interaction is possible with VR controllers.
- The visual scene is a simple floating sky bridge matching the reference style, with correct forward geometry, visible open gaps, clean HUD and goal portal. Approved external art is actually used where accessible; license/provenance is present.
- Levels have exactly 10 m / 15 s / 2 fixes, 20 m / 15 s / 4 fixes, 30 m / 15 s / 6 fixes; numeric repairs require simple speed-times-duration calculation, not guessing choices or reading a displayed answer. All measured positions, timers and geometry agree.
- Wrong answers collapse the full measured bridge and trigger safe first-person failure/reset. A different variant appears on every retry. Two life slots are earnable by concept questions and are never duplicated or refilled during a session.
- Learner can see actual unequal distance measurements for equal time intervals and compare equal-distance travel times, and understands uniform stretches in a non-uniform journey.
- Exactly three level-complete popups and a final three-question assessment with specified score routing. No quiz score polluted by life answers.
- Compile/test/validation results are truthful, desktop fallback available, headset verified if accessible, and limitations explicitly documented.

Final implementation report must include:

1. New files grouped by folder, scene path, hierarchy and Inspector wiring.
2. Actual Unity, package, XR loader and controller-profile audit; manual project setting/Build Settings steps if required.
3. Web acquisition manifest, actual successful/failed asset URLs, archive checksums, license/credit files, selected asset inventory, URP remaps and procedural fallbacks.
4. Variant table with verified totals and exact initial/missing indices; canonical interval results.
5. State flow, controller mapping, pause/fall behavior, life state rules and final assessment routing.
6. EditMode/PlayMode results, validation output, dependency audit, changed-file hashes, desktop and headset smoke tests, measured performance when available.
7. All remaining limitations or unverified hardware conditions; do not fabricate test results or claim deployment without evidence.

**Begin implementation now.** First inspect the actual project and reference folder, then acquire permitted assets and implement in the stated order. Do not return another design plan. Do not stop after generating code without assembling the scene. Preserve scientific consistency over any erroneous image labels.

---

### Source and provenance notes for this specification

- User-supplied earlier `Non_Unifrom_Motion_plan.md` and `Unifrom_Motion_plan.md`: existing project conventions, exact scene spelling, reported Unity/package versions, isolation, adaptive variants and final score routing. The new Sky Bridge design replaces the previous roller-coaster motion model entirely.
- User's latest Sky Bridge conversation: first-person floating bridge, direct numerical repairs, 10/20/30 m targets, 15 seconds, 2/4/6 fixes, collapse and two earned lives per level. The motion interval schedule, recovery interpretation and controller comfort choices are explicit proposed implementation decisions.
- Included images: previously generated concept references from this conversation; not actual screenshots. The numerical data in §§7–10 is authoritative.
- Asset publisher links in §5 were checked for free CC0 packs. Archive candidate URLs are sourced from publicly indexed links (e.g. https://www.puckarcade.com/credits/ for Nature Kit, https://github.com/Mcamento8/open-game-sfx-index/blob/main/SOURCES.md for Interface Sounds, https://github.com/GordenSun/Games/blob/main/assets/kenney/LICENSES.md for Sci-Fi UI, and https://opengameart.org/content/fantasy-town-kit for the Fantasy Town package/version). Revalidate binary download availability and license contents on the implementation host. No external asset archive has been bundled or downloaded into the existing Unity project by the author of this prompt.
