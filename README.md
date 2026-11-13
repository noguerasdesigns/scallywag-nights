# Scallywag Nights — Unity 6

Unity 6 (6000.6.9f1, HDRP) migration of the Three.js game in `noguerasdesigns/scallywag-nights`.
The progress of every system is tracked in [MIGRATION.md](MIGRATION.md).

- Open the project in Unity Hub, then open `Assets/ScallywagNights/Scenes/Miami2099.unity` and press Play.
- Regenerate the materials, characters, animations and scene: **Scallywag Nights ▸ Setup ▸ Run All**.
- Build: **Scallywag Nights ▸ Build ▸ macOS / Windows x64**. From the CLI:
  `Unity -batchmode -quit -projectPath . -executeMethod ScallywagNights.EditorTools.BuildScript.MacOS`
- Regenerate the city data from the original repo:
  `node Converter/convert-city.mjs ../scallywag-nights .` (needs `npm i earcut`).

Controls: WASD to move, the mouse to look, Shift to sprint, C to crouch, Space to jump, F to fly (Space up, Ctrl down),
right mouse to aim, V for first or third person, Esc to free the cursor. Gamepad is supported.
