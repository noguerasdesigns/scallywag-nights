# Playbook: migrating a Three.js game into Unity, step by step

This is the recipe used for Scallywag Nights. It is written so that another AI agent (or a person) can repeat it
on this project or copy it for a different one. Follow the steps in order. Each step ends with a check; do not
go on until the check passes.

## Rules that never change

1. **Never edit the original game.** Read from `../scallywag-nights`; write only inside this Unity project.
2. **Convert, don't redraw.** Geometry, coordinates, stats and rules come from the original files and code.
   Do not invent street layouts, character rosters, weapon numbers or lore.
3. **Say only what you tested.** "Compiles" is not "works". A feature is *Tested* only after you ran it in play
   mode and looked at a screenshot or a diagnostics line. Record the status in `MIGRATION.md`.
4. **One coordinate rule.** Three.js is right-handed (x east, y up, z south). Unity is left-handed.
   World data: `(x, y, z) → (x, y, −z)`. Models imported by glTFast are mirrored on x instead, so a Three.js
   yaw θ on a placed model becomes `180° − θ`. Scale stays 1 unit = 1 metre.
5. **Small steps.** Change a little, sync, compile, read the errors, play, screenshot. Never write five systems
   and then compile for the first time.

## Step 0: Set up the loop (once)

| What | How |
|---|---|
| Create the project | Unity Hub ▸ New project ▸ *High Definition 3D* template, name `scallywag-nights-unity`. |
| Drive the editor without clicking | `Assets/ScallywagNights/Editor/Bridge/ClaudeBridge.cs`. Drop JSON into `Bridge/inbox/`, read answers in `Bridge/outbox/`. Commands: `ping`, `refresh`, `packages`, `exec` (any static method), `open`, `play`, `stop`, `shot`. |
| Send a command | `bash .sync/b.sh <label> <cmd> [args…]` on the Mac. It writes the file atomically, waits, prints `OK …` or `FAIL …`. |
| Copy files cloud → Mac | `python3 Converter/pack.py` (packs only changed files into 9 MB parts in `/mnt/user-data/outputs/snu/`), commit the parts to `<project>/.sync/`, then `bash .sync/apply.sh` on the Mac. |
| Packages | `packages` command with: `com.unity.cinemachine`, `com.unity.ai.navigation`, `com.unity.animation.rigging`, `com.unity.cloud.gltfast`, `com.unity.meshopt.decompress`. |

**Check:** `ping` answers with the Unity version.

Traps met here:
- The pack tool remembers what it packed. If you pack twice before applying, the first archive is overwritten
  and those files never reach the Mac. Apply every pack, or `touch` the files and pack again.
- Files cannot be deleted on the Mac side. To remove a script, overwrite it with a one-line comment.
- Give every bridge command a fresh id (the helper adds a timestamp). A reused id returns the old answer.

## Step 1: Inventory the original

List, with counts: models, animations, data files, and every top-level system in the code (`grep` the big
`const NAME =` blocks and the `tools/*.js` modules). Put one row per system in `MIGRATION.md` with status
*Not started*. This table is the contract: nothing is "done" until its row says *Tested*.

**Check:** every system the owner named in the brief has a row.

## Step 2: World data → engine-ready files

Write a converter script (here `Converter/convert-city.mjs`) that reads the original data and writes:
- one binary file per streamed cell, already triangulated (earcut), split into layers by material
  (water, land, roads, sidewalks, markings, ground floors, walls, roofs, neon lines);
- one `world.json` with everything gameplay needs (roads, footways, junctions, districts, spawn, landmarks).

Do the heavy work here, not in Unity: triangulation, extrusion, UVs in metres, per-building variation.

**Check:** the script prints cell and building counts that match the original (567 cells, 4,557 buildings).

## Step 3: Stream it

`CityStreamer`: read cell files on a worker thread, build meshes on the main thread a few per frame, attach
mesh colliders only near the player. Materials come from one ScriptableObject in `Resources`.

**Check:** play, then `exec ScallywagNights.Diagnostics.Report` shows cells loaded and `grounded True`; a
screenshot shows the right streets.

## Step 4: Materials and look

Generate textures in an editor script so they are reproducible (`CityMaterialBuilder`): base colour, emission
(lit windows), mask map (metal/smoothness), normal map from a height image. Tune light with real units:
emission in nits, lamps in lumen, fixed exposure. If a screenshot is washed out, lower emission before touching
bloom.

**Check:** street-level and aerial screenshots. Look for: repeating patterns, blown-out glow, black walls.

## Step 5: Characters

1. Copy the GLBs; glTFast imports them.
2. Build a Humanoid avatar per model from its bone names (`CharacterBuilder`) and save a prefab.
3. Retarget the original animation data into Humanoid clips with `HumanPoseHandler`; import FBX clips as
   Humanoid, looped, in place.
4. One Animator Controller for everyone: a speed blend tree plus an override layer for actions.

**Check:** the build report lists every character with `bones 22` and a sensible height (1.6–2.2 m).

## Step 6: Player

Input System actions built in code (rebindable), a `CharacterController` mover, Cinemachine third-person camera
with collision plus aim and first-person cameras. The player must refuse to move while the ground under it has
no collider yet, or it falls through the world after a teleport.

**Check:** `Report` shows `grounded True` at spawn and after each teleport.

## Step 7: Systems, one at a time

Port each system as its own script, in this order, testing each before the next:
traffic → pedestrians → landmarks → factions → weapons → police → taxi → UI → save/load → the rest.
For each one: read the original module first, copy its rules and numbers, add a line to `Diagnostics` that
reports its state, and add a test hook if it needs one (teleport, set wanted level, call a taxi).

Imported models have unknown scale, pivot and facing. Always wrap them in a unit-scale holder, measure their
bounds, and move/rotate the model inside the holder so the origin and forward axis are what your code expects.

**Check:** the diagnostics line shows the system doing its job (cars moving, taxi `Riding`, units spawned).

## Step 8: Compile check that cannot lie

After every `refresh`, count `error CS` lines in `Logs/Editor.log` before and after. If the count grew, print
the new lines and fix them. Do not trust a "0 errors" summary for one assembly; a failed assembly can hide
behind a successful one, and then `exec` reports "method not found".

## Step 9: Build

`exec ScallywagNights.EditorTools.BuildScript.MacOS` (about 5 minutes; write the command file and poll for the
answer). Windows needs the Windows build module installed in Unity Hub and must be run on Windows before it is
called verified.

## Step 10: Report

Update `MIGRATION.md` statuses, commit, and tell the owner in plain words: what was seen working, what is
built but unchecked, what is not started, and what you need from them.

## Quick reference

```bash
# cloud
python3 Converter/pack.py                      # then commit /mnt/user-data/outputs/snu/part-* to <project>/.sync/
# Mac (inside the project)
bash .sync/apply.sh
bash .sync/b.sh rf refresh                     # wait ~40 s, then check Logs/Editor.log for new "error CS"
bash .sync/b.sh run exec ScallywagNights.EditorTools.SceneBuilder.RunAll
bash .sync/b.sh pl play
bash .sync/b.sh d exec ScallywagNights.Diagnostics.Report
bash .sync/b.sh s shot name.png 1280 720       # saved in Bridge/
bash .sync/b.sh st stop
```
