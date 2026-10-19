# Equations of Motion VR - Validation Report (2026-10-19)

## Result
- Validator (`4 Validate`): **PASS, 93 checks, 0 failures** (see ValidatorOutput.md).
- EditMode tests: **73 / 73 passed** (`-runTests -testPlatform EditMode -assemblyNames TeachingAndLearning.EquationsOfMotion.EditModeTests`).
- PlayMode tests: **17 / 17 passed** (`-testPlatform PlayMode -assemblyNames TeachingAndLearning.EquationsOfMotion.PlayModeTests`), run on the real scene in desktop mode.
- Built and tested in an isolated copy (`Work/EquationsOfMotion/BuildProject`), then installed. Protected-file hash comparison after install: 6,696 files compared, **only the target scene changed**, no new files outside the new folder.

## What changed in the project
- New folder `Assets/Game_Assets/Equations_of_Motion/EquationsOfMotionVR` (+ its .meta): 79 runtime, 30 editor and 13 test C# files, 4 asmdefs (Runtime / Editor / EditMode / PlayMode), Config/EomGameConfig.asset, Prefabs (blaster, environment wrappers), Generated (209 meshes, 84 materials, textures, font, 3 untouched source prefabs), Documentation.
- `Assets/Scenes/Equations_of_Motion.unity` rebuilt in place, GUID 3ed529c7c81f4024cb7ea328a3ece69e preserved. Backup of the previous file: `Backups/EquationsOfMotion/Equations_of_Motion.unity.before`.
- **Build Settings were NOT changed** (the user asked that no existing file be modified). Add the scene manually if it should be in a player build.
- Source art, its .meta files, other lessons, packages and global settings: unchanged (hash-verified).

## Source-to-generated mapping
| Source | Generated / use |
|---|---|
| blaster_concept.glb | Generated/SourcePrefabs/Blaster_Source.prefab; Prefabs/Eom_Blaster.prefab (grip root, MuzzleAnchor, trigger collider, derived red/white base colour, URP mask from MR+AO) |
| colored_cubes.glb | 16 cube components found; one un-rotated unit cube per colour (Red/Blue/Green/Yellow/Purple) used as the 15 symbol blocks; operators (=, +) are generated steel blocks |
| low_poly-_sci-fi_room_laboratory_free_download.glb | Prefabs/Environment/Eom_LabPod.prefab (emissive strength applied) beside Level 1 |
| _CombinedAssets_DisplayPack.fbx + textures | deck floor tiles, doorway frames for hatch and exit, crates; derived URP materials; "Bump" maps inspected: all five are greyscale height maps, converted to local normal maps |
| LowPolyLabAssets.fbx | token-tray desk, side lab desk, computer, glassware, stools, fridge, bin (x11 scale, cm source) |
| generated | canyon mesas, pines, rig towers, railings, boards, slots, bullseyes, gloves, buttons |

Credits: ThirdPartyAttribution.md (CC BY 4.0 metadata read from each GLB; FBX attribution not recorded and not invented). In-game credits plaque and pause-menu credits.

## Mathematics verified (tests + validator)
- Level 2 first attempt: 10 m/s, +60 m, 0 m/s (a stays -10 m/s^2). Retries: (3,2,4)->11, (2,3,4)->14; (12,5)->60, (8,6)->48; (30,-10,2)->10, (15,-10,1)->5.
- Level 3: v = 25 m/s, s = 21 m, v = +10 m/s (forward root); retries (2,4,3)->14, (5,2,6)->17; (0,4,5)->50, (2,2,4)->24; (4,3,8)->8, (0,2,25)->10. No scored item uses a = 0; every item has exactly one direct equation.
- Final check: 11 m/s, 15 m, v^2 = u^2 + 2as (later rounds draw unseen equivalents).
- Negative radicand rejected; signed displacement/velocity tested; tolerance max(0.05, 0.005|x|).

## Unlock and routing verification (PlayMode)
One or two correct rows do not unlock Level 2; three do. Double submit counts once; invalid input costs no attempt; hatch locked until 3/3; wrong answers replace only that card. Occlusion blocks shots; misses are neutral; correctness follows equation IDs after shuffling; all three families required. Pause blocks scored input. XR pointer and mouse press the same buttons through one router. 3/3 opens the exit and a missing next scene is safe; 2/3 restarts Level 2; 1/3 restarts Level 1 with a new layout. Repeated builds create no duplicate root, camera, listener, EventSystem or manager.

## Deviations from the master prompt (deliberate)
- Folder is `Assets/Game_Assets/Equations_of_Motion/EquationsOfMotionVR` (user's choice) instead of `Assets/EquationsOfMotionVR`.
- Build Settings not edited (user instruction: don't change existing files).
- Grabbing, sockets and rays use a small custom interaction layer on the Input System instead of XRGrabInteractable/XRSocketInteractor, so that claims are atomic and XR and desktop share one code path. XR Origin (XR Core Utils), TrackedPoseDrivers, one EventSystem (InputSystemUIInputModule) are present; no XRInteractionManager is needed.
- Look: outdoor canyon deck like the reference images (user's choice), so the canyon, mesas and towers are generated silhouettes; the supplied indoor art is used as props, floor, doorways and textures.

## Remaining checks on a real headset
Comfortable reach to the board top row (board can be raised/lowered in the comfort menu), blaster grip angle in the hand, haptics strength, text readability of the gallery problem board at 8 m, and frame rate (target 72 fps; the scene has ~1.4k objects, combined backdrop meshes, the blaster at 11k triangles and 2048 px textures).

## Next topic
`nextTopicSceneName` is blank, so TOPIC COMPLETE is shown and `onTopicComplete` is invoked.