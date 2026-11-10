# Four uploaded Dragons characters

Implementation commit: `282e124`. Pre-change checkpoint: `ad705fb`. Owner requested the same uploaded-character treatment as the OT Boys, Ocho Kings and Dogs.

## Models, skeletons and character editor

Stable IDs: `dragon1`, `dragon2`, `dragon3`, `dragon4`. Editable default names are Dragon 1–4. Dragon 2 uses the female roster and a native 1.72 m height baseline; the other three use 1.78 m. Existing characters' creator settings and height baselines are unchanged.

Untouched originals are preserved in `models/source-upload/`; weighted runtime skins are in `models/chars/`. Each has one skinned mesh, 25 Mixamo-compatible joints and finite normalized weights for every exported vertex. Original triangle counts are preserved: 741,974; 717,450; 725,710; 751,414. Every model retains three 4096 × 4096 textures. No mesh decimation, texture resizing, generic-body replacement or new animation library was introduced. Exact source/runtime hashes, vertex counts and texture sizes are in `validation/the-dragons/assets.json`.

The batch rigging script reuses the accepted OT Boys Blender tool. Existing game motion drives idle, walking, running and jumping. Original clothing, hair, tattoos, gear and accessories remain part of the uploaded meshes. Individual fingers and facial animation are not newly rigged.

`index.html` registers the four imported identities, upload-lighting eligibility and a bounded shared asset cache. The existing Character screen supports editable names, appearance recipes and Play As. Imported identity survives save/rename/Play As. The single new female height baseline is mirrored in `tools/creator/cc-ui.js` and tested against the previous source. Existing placement controls recognize the local residents.

`tools/the-dragons.js`, embedded in the game, provides the same bounded four-resident lifecycle as the accepted previous crews: existing frame driver, serial construction, hidden idle warmup, full skinned-vertex exposure bounds, current floor/collision/streaming gates and private-resource cleanup. Shared imported assets are never globally disposed.

The registrar reuses an existing custom group named The Dragons or Dragons; otherwise it adds `the-dragons`. Conflicting IDs receive a unique suffix. Existing group properties and unrelated affiliations are preserved. Only missing character affiliation records receive initial assignments; subsequent edits, deletion and recall remain authoritative. Deployment of these four local residents does not activate legacy grid spawning.

## Northern-world placement and geographic limitation

The project lore identifies the Dragons with Edgewater. **The current playable geographic world stops near NE 15th Street/Venetian Way and does not provide a complete Edgewater environment.** This task does not expand that coverage or invent an administrative/ownership polygon.

The four receive physically validated standing placements at the supported northern map edge near the existing Ember Vista Tattoo Parlor 239 (`w468023501:0`), about 13 m from its anchor. These are explicitly recorded as **Dragons staging**, not proof of full Edgewater navigation or a newly approved territory boundary.

`config/the-dragons-home.json` records the exact four positions, original GPS/interpolation data and geographic hashes. Source: OSM way `w927824471`, segment 2, nodes `8607624480 → 8607624481`, cell `12_-11.json`, midpoint approximately `(3113.719457, -2650.401094)`.

Both standard and 0.955 m buffered physical sweeps passed: 135 centres per sweep at intervals no greater than 0.15 m, including 2,295 support samples. Zero unsupported samples, body contacts, headroom violations, step discontinuities or wall corrections; streamed surfaces and collision indexes were ready. See `validation/the-dragons/physical.json`.

Residents appear only in geographic mode within 75 horizontal metres and 8 vertical metres, maximum four, and idle at their standing placements. No autonomous route grant, road crossing or civilian pilot expansion is created. Player-controlled movement uses the existing normal game controls.

## Gameplay evidence

`tools/characters/the-dragons/qa.html` creates a save-isolated document with in-memory storage. QA probes are not imported by production. Results and the actual game screenshot are in `validation/the-dragons/gameplay.json` and `rigged-world.jpg`.

- All four attach as uploaded skinned models with 25 mapped bones, no missing required bones and no retargeter warnings.
- Idle → walk → run → jump → idle transitions pass finite sampled skinned-vertex checks.
- Actual controls moved each uploaded player model 2.27–3.44 m with its correct identity and run animation active.
- Rename/save/Play As retained `dragon1` without substituting a generic body.
- Four visible actors and four enabled passive bodies were admitted together; complete actual skinned bounds were checked after hidden warmup before exposure.
- Three leave/return cycles produced exactly 0/4 actors, roots and bodies, without duplicate actors or reported admission errors.
- Outer persistent browser storage remained unchanged during QA.

## Resource/performance observations

At 1249 × 720, DPR 1, observed frame p50/p95/p99 was 16.7/17.7/19.0 ms; native render CPU 5.6/5.8/7.5 ms; resident update CPU 0.3/0.4/0.4 ms. Last full frame: 291 draw calls, 3,719,085 triangles. Existing automatic effect scaling remained active (final scale 1); no production renderer quality setting was changed. These are observations, not matched baseline performance acceptance or approval of outstanding global budgets.

Renderer geometry count stayed at 2,894 across all three cleanup/recreation cycles. Texture count changed from 401 active to 397 cleaned and back to 401. Cleanup removes private roots/bodies and bone textures; only owned driver geometry, cloned materials and skeleton resources are disposed. Raw assets remain cached once per model for editor/player/resident reuse.

Full-resolution models remain expensive. Heap was about 1.55 GB in this fresh-document observation, including the existing world and pending GC. Cumulative retention after visiting all uploaded crews is not a long-session memory acceptance; no speculative shared-resource eviction was added. Extreme creator deformation can be held by conservative resident exposure bounds rather than spawning outside the verified envelope.

## Preservation and regressions

Every exact HTML change is in `tools/characters/the-dragons/runtime-patches.json`. Reversing it reproduces `ad705fb:index.html` byte for byte. Existing geographic data, architecture, road/water geometry, original models, previous crew implementations, police, helicopter, civilian routes and source admissions are unchanged. Citywide `NPCS_ENABLED` and `VEHICLES_ENABLED` remain false. The separate pedestrian pilot retains its three-slot cap; D3 remains unregistered.

Preservation tooling strips only exact reviewed Dragons patches before evaluating the accepted previous baselines. The only Dogs test change is this exact-layer normalization; unknown runtime edits still fail.

All 16 character/protected-pedestrian checks pass: imported assets, Play As, editor, lighting, memberships, deletion, placement, all four crew asset/registration tests, and existing movement/scheduler tests. See `validation/the-dragons/character-regressions.log`.

The final 23 geographic checks run after approved model/creator additions are committed, with that checkpoint explicitly supplied to the existing water asset-preservation validator. No geographic validator is weakened. Final result: **23/23 geographic checks passed**, with approved asset checkpoint `282e124`. Full output is recorded in `validation/the-dragons/geographic-checks.log`. A separate Git comparison confirms all existing geographic data, previous crew implementations, civilian admissions and original models remain unchanged; only the eight new source/runtime model files were added under `models/`.

## Reproduction and rollback

Run `python3 tools/characters/the-dragons/serve.py`, then open loopback port 8010 at `/tools/characters/the-dragons/qa.html`. The server exports only bounded physical/gameplay QA JSON. Use the normal game on the user's existing localhost origin at `/?layout=geographic`; changing save origin is not required.

Revert the Dragons implementation commit for rollback; do not reset browser saves. Additive group/membership records may remain harmlessly stored. Originals and existing user data are preserved. `integrate.py` is pinned to the pre-change checkpoint and must not be run over unrelated future work.
