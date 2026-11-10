# Four uploaded Ocho Kings characters

Implementation commit: `64aecf6`. Pre-change checkpoint: `d1ed83b`. Owner requested the same treatment as the OT Boys: full-resolution uploaded characters, humanoid skeletons, editable names, Play As support and a validated local home in their territory.

## Assets and integration

Stable IDs are `ochoking1`, `ochoking2`, `ochoking3`, `ochoking4`, with editable default names Ocho King 1–4. Files 2 and 3 use the existing female roster path and a 1.72 m baseline; files 1 and 4 use a 1.78 m baseline.

The untouched uploads are preserved in `models/source-upload/`. Rigged versions in `models/chars/` each have one skinned mesh, 25 Mixamo-compatible joints and finite normalized vertex weights. Original triangle counts are preserved: 719,505; 738,307; 745,462; 733,306. Every model retains three 4096 × 4096 textures. There is no decimation, texture resizing, generic-body substitution, or new animation library. `validation/ocho-kings/assets.json` records exact source/runtime SHA-256 values and counts.

`tools/characters/ocho-kings/rig_all.py` reuses the accepted OT Boys Blender rigging tool. Main-character movement uses the existing retargeter, walk, run, jump and idle clips. Individual fingers and facial expressions are not newly rigged.

`index.html` adds the four imported identities, upload lighting eligibility, shared four-asset cache and female height baselines. `tools/creator/cc-ui.js` mirrors the embedded creator change. Imported model identity survives renaming and Play As. Character names can be edited through the existing Character screen.

`tools/ocho-kings.js`, embedded in the main game, provides four bounded local residents using the existing frame driver. It reuses the accepted OT Boys lifecycle: serial construction, hidden warmup, full skinned-vertex bounds before exposure, source-backed standing positions, streamed-surface/floor/collision guards, private resource cleanup and shared asset preservation. Existing placement controls recognize the four actors.

The four join the **existing** Ocho Kings gang, stable ID `default:3`. No duplicate custom gang is created; existing gang name, appearance, settings and other memberships are preserved. First-load assignment is additive. Later user reassignment or deletion is not overwritten.

## Validated Little Havana home

Home landmark: the existing Ocho Quick Mart, building `w435518187:0`, approximately 35 m from the selected sidewalk midpoint. `config/ocho-kings-home.json` records four standing placements on source way `w859935412`, adjacent nodes `8015185426 → 8015185425`, source segment 0, cell `3_-1.json`. Original tags, GPS, interpolation fractions and source-world hashes are retained.

This is a local standing placement in the existing Little Havana/Ocho Kings setting. It does not create a territory polygon or authorize autonomous sidewalk travel. Residents appear in geographic mode within 75 horizontal metres and 8 vertical metres, with a hard cap of four and bounded lazy asset loading. They idle at their placements; choosing Play As enables normal player-controlled movement.

Both standard and 0.955 m buffered physical sweeps passed: 135 centres per sweep at intervals no greater than 0.15 m, including 2,295 support samples. Zero unsupported samples, body contacts, low headroom, step discontinuities or wall correction. Required geographic surfaces and collider indexes were ready. Detailed evidence: `validation/ocho-kings/physical.json`.

## Gameplay validation

The save-isolated QA page is `tools/characters/ocho-kings/qa.html`. It injects probes only into a document with in-memory storage. No QA code is imported by production.

- All four uploaded models attach with 25 mapped bones, no missing required roles or retargeter warnings.
- Idle → walk → run → jump → idle transitions pass finite sampled skinned-vertex checks.
- Actual player controls move each character 2.40–3.44 m, with the original uploaded identity and run animation active.
- Rename/save/Play As retains `ochoking1` rather than substituting a generic model.
- Four visible actors and four enabled bodies are admitted together. Every source vertex is checked against the standing exposure bounds after invisible warmup.
- Three leave/return cycles produce exactly 0/4 actors, roots and bodies, without errors or duplicates.
- Persistent outer browser storage remains unchanged. Detailed results: `validation/ocho-kings/gameplay.json`.
- Four-member street preview: `validation/ocho-kings/rigged-world.jpg`. The optional `?preview=1` QA view uses a slightly wider camera position for inspection only.

## Resource and performance observations

At a 1048 × 720 viewport, DPR 1, the four-resident observation recorded frame p50/p95/p99 of 20.0/21.4/22.4 ms; native render CPU 7.1/7.7/9.2 ms; resident update CPU 0.2/0.3/0.4 ms. Last full frame: 1,275 draw calls and 4,219,672 triangles. These are observations, not a matched before/after performance acceptance. Existing automatic effect scaling was active (final 0.85); no renderer quality setting was changed.

After streaming stabilized, renderer geometry count remained 3,608 across the last two cleanup/recreation cycles; private bone textures changed from 402 active to 398 cleaned and returned to 402. Shared imported geometry, textures and reusable assets are never globally disposed. Only private driver geometry/materials/skeletons are released. The four raw asset promises remain bounded and reusable for editor/player/resident instances.

Full-resolution assets remain expensive (roughly 149 MB of runtime GLBs plus the preserved originals). Chromium heap was about 1.62 GB in this observation, including the existing geographic world and pending GC. This is not a long-session leak guarantee or approval of outstanding global performance budgets.

## Protected baseline and regressions

Every exact HTML patch is recorded in `tools/characters/ocho-kings/runtime-patches.json`. Reversing those patches reproduces `d1ed83b:index.html` byte for byte. The OT Boys resident implementation, original assets, geographic data, architecture, water, police, helicopter, existing civilian routes and source admissions are unchanged. Citywide `NPCS_ENABLED` and `VEHICLES_ENABLED` remain false; the separate three-slot development pedestrian pilot is not expanded, and D3 is not registered.

Preservation tooling removes only exact reviewed Ocho Kings patches before evaluating the existing OT Boys/pedestrian baseline; unknown edits continue to fail. The only OT Boys test change is this exact-layer normalization.

All 14 character/protected-pedestrian checks pass, including original imported characters, Play As, editor, lighting, memberships, deletion, placement, both gang asset/registration tests and the existing movement/scheduler regressions. See `validation/ocho-kings/character-regressions.log`.

The 23 geographic checks must run after committing the approved model/creator additions, with that asset checkpoint passed explicitly to the water preservation validator. That validator intentionally rejects new model files against an older asset baseline. No geographic validator is weakened. Final result: **23/23 geographic checks passed**, using the approved asset checkpoint `64aecf6`. Full output is recorded in `validation/ocho-kings/geographic-checks.log`. A separate Git comparison confirms that all geographic data, water rendering, original models, OT Boys resident code and existing pedestrian admissions remain unchanged.

## Reproduction and rollback

Run `python3 tools/characters/ocho-kings/serve.py` and open loopback port 8008 at `/tools/characters/ocho-kings/qa.html`. The server exports only bounded physical/gameplay QA JSON. The normal game remains playable on the existing localhost server at `/?layout=geographic`.

Revert the Ocho Kings implementation commit to remove this integration; do not reset saves. Additive membership keys can remain harmlessly stored. Existing user records and original source uploads remain preserved in Git history. `integrate.py` is pinned to the pre-change checkpoint for reproducibility and must not be run over unrelated future work.
