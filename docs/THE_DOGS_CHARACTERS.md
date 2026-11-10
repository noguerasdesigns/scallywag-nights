# Four uploaded Dogs characters

Implementation commit: `9f7035c`. Pre-change checkpoint: `51f4974`. Owner requested the same treatment as the OT Boys and Ocho Kings: full-resolution models, animation skeletons, editable names, Play As support and local placements in The Dogs' existing Downtown setting.

## Assets and integration

Stable IDs: `dog1`, `dog2`, `dog3`, `dog4`. Editable default names: Dog 1–4. All four use the existing male roster path and a native 1.78 m baseline. Existing height controls are unchanged.

Untouched originals are preserved in `models/source-upload/`. Runtime skins in `models/chars/` each have one skinned mesh, 25 Mixamo-compatible joints and finite normalized weights for every vertex. Original triangle counts are retained: 718,967; 712,516; 732,614; 715,922. Each retains three 4096 × 4096 textures. There is no decimation, texture resizing, generic-body substitution or new animation library. Exact source/runtime hashes and counts are in `validation/the-dogs/assets.json`.

`tools/characters/the-dogs/rig_all.py` reuses the accepted OT Boys Blender rigging tool. Main-character idle, walking, running and jumping use the existing retargeter and motion assets. Individual fingers and facial expressions are not newly rigged. Original clothing, tactical gear and accessories remain part of the uploaded meshes.

`index.html` adds four imported identities, upload-lighting eligibility and a bounded shared asset cache. Imported identity survives renaming and Play As. The existing Character screen supports the four names and appearance recipes. `tools/character-placement.js` and its embedded copy recognize these local residents for the existing placement controls.

`tools/the-dogs.js`, embedded in the main game, reuses the accepted bounded resident lifecycle: four requested actors maximum, existing frame driver, serial construction, hidden idle warmup, full skinned-vertex bounds before exposure, floor/collision/streaming checks and private resource cleanup. Shared imported geometry and textures are not disposed by resident cleanup.

The group registrar reuses an existing custom group named The Dogs or Dogs. Otherwise it adds `the-dogs` without replacing other groups; conflicting IDs receive a unique suffix. Assignments are added only when a character has no existing assignment record. Subsequent user name, membership, deletion and recall edits remain authoritative. No pre-existing group is renamed or restyled. The group deployment wrapper handles these four local residents rather than activating legacy grid spawning.

## Validated Downtown home

Landmark: the existing Cobalt Signal Electronics Store 020, building `w467880487:0`. The selected sidewalk midpoint is about 51 m away, at `(2576.826608, -833.472284)`. `config/the-dogs-home.json` records the exact four standing positions, source GPS/interpolation fractions and geographic hashes.

Source: OSM way `w1036291198`, segment 7, original nodes `9547367379 → 9877780715`, cell `10_-4.json`. The source search explicitly excludes the separately authorized D3 way `w1077290116`, existing production pedestrian routes and the earlier held/experimental source ways. No civilian pilot route, admission, spawn or actor is relocated or registered by this work.

Both standard and 0.955 m buffered physical sweeps passed: 135 centres at intervals no greater than 0.15 m, including 2,295 support samples per sweep. There were zero unsupported samples, body contacts, headroom violations, step discontinuities or wall corrections; required streamed surfaces and collider indexes were ready. See `validation/the-dogs/physical.json`.

These are standing placements in the existing Downtown/The Dogs setting, not a new territory polygon or autonomous navigation permission. Residents appear only in geographic mode within 75 horizontal metres and 8 vertical metres of their placements. They idle locally; choosing Play As gives the player the existing normal movement controls.

## Gameplay evidence

`tools/characters/the-dogs/qa.html` uses a separate document with in-memory browser storage. QA probes are not loaded by production. Evidence is in `validation/the-dogs/gameplay.json` and `rigged-world.jpg`.

- All four imported meshes attach with 25 mapped bones, no missing required bones and no retargeter warnings.
- Idle → walk → run → jump → idle transitions pass finite sampled skinned-vertex checks.
- Actual player controls moved each character 1.99–3.59 m with the run animation and correct uploaded identity active.
- Rename/save/Play As preserved `dog1`, without switching to a generic body.
- All four residents were simultaneously visible with four enabled passive bodies. Full actual skinned bounds were checked after hidden warmup before exposure.
- Three leave/return cycles produced exactly 0/4 actors, roots and bodies, with no duplicate actors or reported admission errors.
- Existing outer persistent browser storage remained unchanged during QA.

## Resource and performance observations

Observed at 1249 × 720, DPR 1: frame p50/p95/p99 21.3/30.7/47.9 ms; native render CPU 8.9/12.6/24.0 ms; resident-update CPU 0.3/0.4/0.9 ms. Last full frame: 1,554 draw calls and 3,810,332 triangles. Existing automatic effect scaling remained active (final 0.8); no production quality setting was changed. These are observations, not matched baseline comparisons or acceptance of the unresolved global performance budgets.

Renderer geometry count stayed at 3,740 across all three cleanup/recreation cycles. Texture count changed from 405 active to 401 cleaned and back to 405. Each cleanup removed all four private roots/bodies and bone textures. Raw source assets are cached once per model and reused across editor/player/resident instances; only private driver geometry, cloned materials and skeleton resources are disposed.

The high-resolution runtime GLBs total approximately 150 MB, plus the preserved originals. Chromium heap was about 1.58 GB in the observation, including the geographic world and pending GC. This is not a long-session leak guarantee. Extreme creator deformations can be held by conservative resident exposure bounds rather than spawning outside the validated body envelope.

## Preservation and regressions

`tools/characters/the-dogs/runtime-patches.json` records every exact HTML change. Reversing it reproduces `51f4974:index.html` byte for byte. Existing geographic data, architecture, roads, water, other character assets, police, helicopter, gang behavior, civilian routes and source admissions remain unchanged. `NPCS_ENABLED=false` and `VEHICLES_ENABLED=false`. The separate development pedestrian pilot retains its existing three-slot cap, and D3 remains unregistered.

Preservation tooling removes only exact reviewed Dogs patches before testing the accepted Ocho Kings/OT Boys/pedestrian baselines. The only Ocho Kings test change is exact-layer normalization; unknown edits still fail.

All 15 character/protected-pedestrian checks passed, including imported assets, Play As, editor, lighting, memberships, deletion, placement, all three gang asset/registration tests, and existing movement/scheduler checks. See `validation/the-dogs/character-regressions.log`.

The final 23 geographic checks run after the approved asset additions are committed, with that checkpoint explicitly supplied to the existing water preservation validator. This avoids its intentional rejection of newly added model files against an older asset baseline, without weakening any geographic check. Final result: **23/23 geographic checks passed**, with approved asset checkpoint `9f7035c`. Full output is recorded in `validation/the-dogs/geographic-checks.log`. A separate Git comparison confirms no existing models, geographic data, OT Boys/Ocho Kings resident implementations or civilian admissions changed—only the eight new source/runtime model files were added under `models/`.

## Reproduction and rollback

Run `python3 tools/characters/the-dogs/serve.py`, then open loopback port 8009 at `/tools/characters/the-dogs/qa.html`. The server exports only bounded physical/gameplay QA JSON. Existing normal gameplay remains at `/?layout=geographic` on the user's usual localhost origin; changing origin is not required.

Revert the Dogs implementation commit to remove this integration; do not reset browser saves. Additive group/membership records can remain harmlessly stored. Existing user records and untouched originals are preserved in Git history. `integrate.py` is pinned to the pre-change checkpoint and must not be run over unrelated future changes.
