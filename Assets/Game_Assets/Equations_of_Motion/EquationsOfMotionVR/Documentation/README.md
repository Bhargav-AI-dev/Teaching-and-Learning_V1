# 9. Equations of Motion (VR)

Scene: `Assets/Scenes/Equations_of_Motion.unity` (GUID `3ed529c7c81f4024cb7ea328a3ece69e`, unchanged).
Code and generated content: `Assets/Game_Assets/Equations_of_Motion/EquationsOfMotionVR` (namespace `TeachingAndLearning.EquationsOfMotion`, prefix `Eom`).
Nothing outside this folder and the target scene was changed. Source art in `Assets/Game_Assets/Equations_of_Motion` is only read.

## Lesson flow
Boot -> Introduction -> **Level 1 Equation Assembly** -> LEVEL COMPLETE -> **Level 2 Kinematics Escape Room** -> hatch opens ->
**Level 3 Equation Shooting Gallery** -> LEVEL COMPLETE -> **Final check (3 questions)** -> 3/3 opens the EXIT, 2/3 replays from Level 2, 0-1 replays from Level 1 (new layout).

- Level 1: all three rows at once (6/8/7 slots, 21 blocks). CHECK per row or CHECK ALL; verified rows lock green; RESET ROW unlocks. Factor order inside a term may vary. A failed CHECK ALL gives hints and offers TRY NEW SETUP (new row order and tray positions).
- Level 2: three blank cards with fixed units, KNOWN / UNKNOWN / EQUATION workbench, keypad (0-9, +/-, ., backspace, CLEAR, SUBMIT, HINT). Invalid input costs nothing; a wrong answer explains and then replaces only that card's numbers. Hatch: "LOCKED 0/3 SOLVED" until 3/3.
- Level 3: supplied blaster (red/white derived material) as a pointer. Shoot (or press SELECT n, or keys 1-3) the equation that directly solves the problem. Plaque order is shuffled every round and after every wrong pick; misses and blocked shots are neutral. Aim assist optional.

## Controls
| | XR | Desktop |
|---|---|---|
| Press buttons | ray + trigger | left click |
| Blocks | grip near a block (or trigger on it) and release over a slot | drag, or click to pick up and click to place |
| Blaster | trigger (right hand; left in comfort menu) | click |
| Keypad / choices | buttons | digits, `.`, `-`, Backspace, Delete, Enter; 1-4 for choices |
| Hint / confirm | X / A | H / Space |
| Pause + comfort | B or Y | Esc |
| Recover blocks / recenter | left / right stick click | R |
| Look | head | hold right mouse and drag |

Comfort menu: snap assist, aim assist, toggle grab, blaster hand, seated (+0.35 m), haptics, volume, captions, reduced effects, board height. Station changes use a fade; the camera is never moved during tracking, rolled or shaken.

## Editor menu
`Tools/Teaching & Learning/Equations of Motion/`: 1 Import Allowed Models, 2 Build Data and Prefabs (2b discards config edits), 3 Build Scene, 4 Validate, Build All.
Batch: `-executeMethod TeachingAndLearning.EquationsOfMotion.EditorTools.EomBatchEntry.BuildAll`.

## Next topic
`Systems/GameFlow` > `EomNextTopicGateway.nextTopicSceneName` (also `Config/EomGameConfig.nextTopicSceneName`) is blank. When blank or not in the build, the game shows TOPIC COMPLETE and invokes `onTopicComplete`.