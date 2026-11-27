# StudentData

Files shared by the VR modules and the personalisation agent (`Agent/`). See `Agent/README.md`.

- `roster.json`: the class list shown in the game's WHO IS PLAYING? panel, e.g.
  `{"students": [{"id": "s01", "name": "Asha", "grade": 9}]}`. Ids: letters, digits, `-` and `_` only.
- `question_bank.json`: final-check questions. `level` is the level (1-3) whose idea the question checks,
  `difficulty` is 1-3, `correct` is the index of the right option (0-2). Placeholders such as `{L1.goal}`,
  `{L2.waitPad}` and `{L3.back}` are filled with the student's own course numbers (list: `Agent/tutor_agent/modules/distance_time_graph/rules.py`).
- `students/<id>/`: written by the games (`sessions/`) and the agent (`plan.json`, `profile.json`, and
  `summary.json` across all modules). Not in git.
- `class_summary.json`: written by the agent, every student's progress in one table. Not in git.
