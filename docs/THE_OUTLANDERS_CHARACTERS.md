# Four uploaded Outlanders — distributed waterfront presence

Implementation commit: `6ad4dbe`. Pre-change checkpoint: `6b07139`. Owner requested the same rigged/editable/playable treatment as the previous uploaded crews, then specified: “The Outlanders live in the shadows of all neighborhoods and the outskirts by the waters edges.”

## Assets and character editing

Stable IDs and editable defaults: `outlander1`–`outlander4`, Outlander 1–4. Models 1/2 use a 1.78 m male baseline; models 3/4 use a 1.72 m female baseline. Both creator height mappings are mirrored in the embedded UI and `tools/creator/cc-ui.js`; previous baselines remain unchanged.

Untouched uploads are preserved in `models/source-upload/`. Runtime skins in `models/chars/` each have one skinned mesh, 25 Mixamo-compatible joints and finite normalized weights for every exported vertex. Original triangle counts remain 735,220; 741,222; 740,475; 720,929. Each retains three 4096 × 4096 maps. No decimation, texture resizing, generic-body replacement or new animation library was introduced. Exact hashes and counts are in `validation/the-outlanders/assets.json`.

Outlander 3 was authored facing sideways. The new, separately scoped rigging tool adds an explicit per-model yaw correction; model 3 receives −90° around Blender's vertical axis before normalization and skinning. The original GLB is untouched. `original-front.png` and `corrected-facing.png` document this correction. Other models use zero correction. The accepted previous rigging tools are unchanged.

Existing game idle, walk, run and jump animations drive the new rigs. Original cybernetic limbs, clothing, hair, tattoos and gear remain intact. Individual finger/facial animation is not newly added. Existing Character screen names, body recipes and Play As retain imported identity through saving and renaming.

## Non-exclusive crew and four shoreline locations

The registrar reuses a custom group named Outlanders/The Outlanders or creates `the-outlanders` without replacing unrelated groups. Initial affiliations are additive; later edits, deletion and recall remain authoritative. Its biography describes all-neighborhood waterfront presence. **No exclusive territory polygon, neighborhood ownership or citywide wandering is created.**

One member is assigned to each supported area:

- Outlander 1: Brickell waterfront, way `w968277498`, segment 3, point `(3076.209768, 628.349095)`, cell `12_2.json`, source route approximately 2.74 m from mapped water.
- Outlander 2: Downtown waterfront, way `w170175387`, segment 8, point `(3326.305767, -1374.611836)`, cell `13_-6.json`, approximately 11.96 m from water.
- Outlander 3: western Miami River edge, way `w860141792`, segment 24, point `(1897.638796, -900.354264)`, cell `7_-4.json`, approximately 11.22 m from water.
- Outlander 4: northern bay edge, way `w414284616`, segment 3, point `(3406.633281, -2217.947455)`, cell `13_-9.json`, approximately 6.52 m from water.

`config/the-outlanders-home.json` records original nodes, tags, GPS, interpolation fractions, complete candidate clips, source hashes and per-member cells/yaws. Distances are source-clip-to-water minimum distances, not surveyed measurements. This covers four representative supported waterfront areas, not every neighborhood, restricted PortMiami grounds or an expansion beyond current world coverage.

Four selected clips passed complete standard and 0.955 m buffered runtime sweeps: 135 centres per profile at intervals no greater than 0.15 m, 2,295 support samples each, zero unsupported samples, body contacts, headroom violations, step discontinuities or wall corrections. Original source access tags were preserved; these are standing placements, not navigation grants.

Rejected alternatives remain unused. The initial Downtown clip `OD-w484563439-1` had mapped collision contacts. Initial northern clips lacked mapped-building group/collider readiness. Other colliding alternatives were also held. `physical-initial.json` and `physical.json` retain failures and passing alternatives; no geometry or clearance rule was changed to make them pass.

## Independent bounded lifecycle

`tools/the-outlanders.js`, embedded in the main game, reuses the existing rigging, animation, passive collision, placement and frame-update mechanisms. It adapts the accepted local-resident lifecycle to distinct cells:

- Hard maximum four requested actors; independent 75 m horizontal / 8 m vertical eligibility per member.
- Per-member cell promise/group readiness and existing floor/collider-index checks. One location's loaded group cannot authorize another.
- One serialized construction job, generation cancellation, live range checks after asynchronous loading and during hidden warmup.
- Full actual skinned-vertex bounds and final dynamic clearance before exposure. A changed player/obstacle condition cancels construction safely for a later retry.
- Private bodies/roots are removed when leaving each location. Missing/replaced geometry hides and holds that member independently.
- Per-slot loaded references are bounded and released on departure; shared geometry, materials, textures and architectural data are not globally disposed.

Members stand/idle locally. Player movement remains normal through Play As. There is no unverified autonomous travel, route connector, old grid spawning or faction/police behavior change.

## Gameplay and regression evidence

`tools/characters/the-outlanders/qa.html` uses save-isolated documents with in-memory storage. QA probes are not imported by production. Results are in `validation/the-outlanders/gameplay.json`; four individual views are `waterfront-1.jpg` through `waterfront-4.jpg`. Preview-only tangent camera controls avoid an obstructed QA viewing angle without changing the game's camera or production placements.

- All four rigs attach with 25 mapped bones, no missing roles and no retargeter warnings.
- Idle → walk → run → jump → idle transitions pass finite sampled skin checks.
- Actual existing player controls move each uploaded character along a physically checked source clip, retaining imported identity.
- Rename/save/Play As retains Outlander 1 rather than substituting a generic body.
- All four production locations were visited and independently admitted. At each location exactly one nearby Outlander was genuinely active.
- Each member completed three leave/return cleanup cycles: exactly 0/1 actors, roots and bodies, without duplicates or reported errors.
- Outer persistent browser storage remained unchanged during QA.

The four sites are geographically separated. **This work does not claim simultaneous four-active performance or live peer-proximity testing.**

All 17 character/protected-pedestrian checks pass, including previous crews, memberships, editing, placement and existing scheduler/movement tests. New tests verify per-location readiness isolation, range gating, replaced-surface holds, bounded reference cleanup, group reuse/collision safety, exact runtime preservation and the two new female baselines. See `character-regressions.log`.

## Performance and resource observations

With one genuinely active member at each separate site, observed frame p50/p95/p99 (ms) was:

- Brickell: 18.2 / 20.9 / 22.9.
- Downtown: 16.6 / 17.8 / 18.8.
- Western river: 18.5 / 20.5 / 21.9.
- Northern bay: 16.8 / 19.0 / 21.7.

Resident update p95 was approximately 0.2 ms at each site. Detailed native-render, draw/resource counts and heap observations are in the JSON. Original default QA views were used for these observations; later side-view previews are not a new benchmark. Graphics settings were not modified. Existing adaptive effect scaling remained active. These are observations, not matched acceptance measurements or approval of held global performance budgets.

Heap estimates ranged roughly 1.37–1.70 GB during traversal, including the existing world, cached assets and pending GC. High-resolution raw asset caches are bounded to four models for this crew, but cumulative retention across all uploaded crews is not a long-session memory acceptance. Cleanup releases only private driver geometry/materials/skeletons and passive bodies, preserving shared editor/player assets. No speculative global eviction was added.

## Protected baseline, geographic checks and rollback

Every exact HTML change is recorded in `tools/characters/the-outlanders/runtime-patches.json`; reversing it reproduces `6b07139:index.html` byte for byte. Existing geography, coastlines, water elevation, roads, architecture, previous crew implementations, police, helicopter and civilian admissions are unchanged. `NPCS_ENABLED=false`, `VEHICLES_ENABLED=false`; the separate civilian pilot still has its three-slot cap, and D3 remains unregistered.

Preservation tooling normalizes only exact reviewed Outlanders patches; unknown edits fail. The Dragons preservation test normalizes this exact HTML layer and the two approved Outlander female-height entries before applying its older baseline comparison; unknown differences still fail. Final 23-check geographic output is recorded in `geographic-checks.log`, using the committed approved model/creator additions as the explicit asset checkpoint for the unchanged water preservation validator. Final result: **23/23 passed** against `6ad4dbe`; the 17-check character suite also passed after the exact creator-baseline comparison was updated. A separate Git comparison confirms existing geography, previous crew implementations, civilian admissions and old model files are unchanged.

Run `python3 tools/characters/the-outlanders/serve.py` and open loopback port 8011 at `/tools/characters/the-outlanders/qa.html` for reproduction. Normal gameplay stays on the user's usual localhost origin at `/?layout=geographic`; no save-origin change is required.

Revert the Outlanders implementation commit for rollback. Do not reset browser saves. Additive membership data may remain harmlessly stored; original uploads and existing user records are preserved. The integration generator is pinned to its baseline and must not overwrite unrelated future changes.
