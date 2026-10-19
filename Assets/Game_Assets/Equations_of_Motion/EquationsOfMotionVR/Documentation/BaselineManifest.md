# Baseline manifest (recorded 2026-10-19 before any change)

- Protected files hashed: 6,696 (all .cs/.asmdef, everything under Assets/Game_Assets and Assets/Scenes except the target scene, package manifest/lock, key ProjectSettings). Full list: `Work/EquationsOfMotion/hashes-before.json` (outside Assets).
- Target scene `Assets/Scenes/Equations_of_Motion.unity`: GUID 3ed529c7c81f4024cb7ea328a3ece69e, SHA-256 before 313c5d2832b678fd56e944d63e7197b275743f166b3f90eeb21b77f9868b1bfd (Main Camera + Directional Light only).
- `ProjectSettings/EditorBuildSettings.asset` SHA-256 744370ca9778f46e67b1245df0f7a790fd66b3999d0bef9dea74da50cb8e1fa9. The scene is not in Build Settings and was deliberately left out (the user asked that existing files stay unchanged).
- GLB sources: SHA-256 as audited in the master prompt (re-verified by the validator on every run).