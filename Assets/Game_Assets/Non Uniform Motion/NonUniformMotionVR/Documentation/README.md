# Non-Uniform Motion VR - Roller Coaster Ride

Scene: `Assets/Scenes/Non_Unifrom_Motion.unity` (GUID a77222c4a3166874090059cdb88fc484, not added to Build Settings).
Code and generated content: `Assets/Game_Assets/Non Uniform Motion/NonUniformMotionVR` (namespace `TeachingAndLearning.NonUniformMotionVR`).
Source art (read-only, hashes unchanged): `roller_coaster_cart.glb`, `roller_coaster_pack.glb` in the same folder.

## Menus
- Tools > Teaching & Learning > Non-Uniform Motion > 1 Import Allowed GLBs: converts the two GLBs (local reader, no package) into Generated/.
- 2 Build or Rebuild Scene: idempotent; replaces only `NonUniformMotionVR_Root`, re-uses Main Camera and Directional Light, saves only this scene.
- 3 Validate Content: writes `Documentation/ValidationReport.md`.
- Track Authoring Window: knots, sections, per-variant simulation.

## Approved deviations from the plan (user decisions, 2026-10-13)
- One custom red track laid out from the station seat to match the reference picture (the pack's own hill course is a 36 x 22 m knot). Pack hill course and helix are background rides; the loop group is extracted but unused.
- Code lives in Game_Assets/Non Uniform Motion/NonUniformMotionVR (like the other games), not Assets/NonUniformMotionVR.
- All three levels share the one course: L1 station -> lift -> unpowered climb -> hold past the crest; L2 crest -> drop -> stop after the curve; L3 full ride with a planned stop after the curve.
- Test asmdefs are in Tests/EditMode and Tests/PlayMode (Unity allows one asmdef per folder).
- World buttons use physics raycasts, so the scene needs no EventSystem/uGUI canvas.

## Physics (1 unit = 1 m)
a = g_along - (rolling + k v^2) + drive - brake, v' = max(0, v + a dt), d' = d + v' dt, dt = 0.02 s, 10 Hz samples.
Drive only in labelled powered sections (station, transfer, lift, return); brake only in the labelled brake zone and hold brakes.
Comfort "slow ride" scales the whole run in time (g, resistance, brakes by k^2, set speeds by k), so the displayed speed is always the true speed of the motion shown.

## Controls
Desktop: mouse aim, left click select, hold right button look, Space start/confirm, 1-4 answers, P pause/comfort, R recenter, G graph, Z/X/C tag a section, E emergency stop.
XR: trigger + ray press, grip holds handles, A/X confirm, B/Y pause/comfort, right stick click recenter, left stick click graph.

## Rebuild loop used during development
Edit in `Work/NonUniformMotion/BuildProject`, run batch `NumBatch.BatchBuild`, then the EditMode and PlayMode test runners, `NumBatch.BatchValidate`, then copy the folder and the scene back and run `python Work/NonUniformMotion/hashes.py x Work/NonUniformMotion/hashes-before.json`.
## Redesign (2026-10-13, user request)
- Track: the coaster pack's own straight piece (#777) scaled 0.55 and bent along each course (NumPackTrackBuilder); cart keeps its GLB colours; supports are generated (the pack has no columns).
- Level 1 (TrackPath_L1, x = -55): launch along a straight bridge, sudden rise, ~5 s high-speed drop, climb to a stop - 14.8-15.7 s.
- Level 2 (main reference course): lift, crest, big drop, brake, curve, other hill - 20.5-21.5 s; nothing floats in the centre while riding.
- Level 3 (TrackPath_L3, x = +62): launch on a raised bridge, 47 m top, plunge to the river, steady run - 18.3-18.9 s.
- Each level = sub-level A (learner picks gates every 5/10/20 m; each gate shows the gap time) + sub-level B (learner picks a marker every 1/2/3 s; each marker shows the gap distance), then a results board. No questions inside levels.
- Final check: exactly 3 questions, one per level, built from the learner's own readings (NumFinalQuestionBuilder); 3/3 next topic, 2/3 Level 2, 0-1/3 Level 1.
- Tests: 31 EditMode + 13 PlayMode pass; validation PASS.
