# Phase 4A — single geographic NPC pilot

**Implemented: one opt-in Brickell civilian on the owner's exact approved segment.** No other slot, citywide population or vehicle system is activated. Runtime foundation: `fe46cba`; starting inspection checkpoint: `7aaa7d0`. All original production HTML outside the explicitly marked pilot block remains byte-identical to `fe46cba`.

## Admission and final source evidence

Owner decision of November 8, 2026 approves `PUBLIC_SIDEWALK_LOCAL_V1` for **w1060152486**, original adjacent nodes **9740335714 → 11490984451**, only between **(2607.9972746621106, 447.9458200369784)** and **(2588.0090342339467, 448.63156385643515)**. Spawn is their source-derived midpoint **(2598.0031544480285, 448.28869194670676)**, supported at **Y=0.06 m**. Full-precision coordinates match the rounded owner decision; the length is 20 m within floating-point tolerance.

[config/pedestrian-admissions.json](../config/pedestrian-admissions.json) records the exact policy version, decision, segment/fractions, original node IDs, original GPS/tag values, existing CRS, one-civilian cap and source hashes. It is a separate project-level interpretation, not an OSM tag edit, geographic network rebuild or global access default. The sidewalk's original absent access tags remain absent. Other preparation records and their null connectors/approval states remain unchanged.

On first local activation, a one-shot worker verifies current SHA-256 bytes for the raw OSM cache, existing geographic runtime, floor tile `10_1.json`, mapped density tile `10_1.json` and `models/chars/civ_m1.glb`. It confirms original way tags, adjacent node IDs and GPS geometry. A mismatching source, geometry or admission holds the pilot. The worker processes **66,579,243 input bytes**, then terminates; it does not return/retain the raw city dataset in the main window. No source is regenerated or modified.

Offline admission validation reproduces the existing projection, exact interpolation fractions and zero land/water/road conflict for the complete 0.615 m buffered segment. A fresh runtime admission checks all **135 endpoint-inclusive positions**, spacing **0.149254 m**, current static/store/infill collision and headroom, centre plus eight radial ground samples at radius 0.6 m, full 1.85 m body height and 0.015 m collision skin. It requires loaded floor/surface/mapped groups and collision indexes before creating any actor. The runtime rejects a changed/nonflat floor rather than guessing a new elevation. Source validation is cached for the document, while physical admission is repeated on each reactivation; use a fresh document after changing source or admission files.

Final live admission records **zero unsupported positions and zero contacts**, endpoint and spawn clearance, source verification and clear dynamic spawn admission. The previous detached sweep/water-envelope evidence remains in PHASE_4A_NAVIGATION_UNBLOCK; the new runtime admission independently checks the current loaded world. This certifies this standard body and this exact segment only, not arbitrary entrances, larger sizes or neighborhood travel.

## Runtime implementation

- `tools/geographic-npc-pilot.js`, bundled once at the end of the existing game script: a separate one-actor controller and scalar segment walker. No legacy walker functions are called and no existing frame-loop function is edited.
- `tools/npc-pilot-source-worker.js`: one-shot current-source verification, with timeout/error/cancellation holding admission. Leaving during verification cancels the worker and its timeout; an epoch guard rejects stale asynchronous completion.
- `config/pedestrian-admissions.json`: the one owner-approved policy scope, separate from geographic source and migration inventory.

The controller owns its actor outside `CIVS`, enemies, police, faction and placement registries. It does not impersonate a police/Skydeck exemption or join combat, missions, store customers or saved NPC systems. The existing `NPCS_ENABLED=false, VEHICLES_ENABLED=false` declaration is unchanged. No other civilian cast sequence or character record is created.

Movement uses a single scalar coordinate on the exact source segment. Maximum speed **1.25 m/s**, acceleration **0.8 m/s²**, braking **1.1 m/s²**, yaw turn limit **3 rad/s**, initial idle **1 second**, endpoint pauses **2 seconds**. The actor stops, turns, returns and repeats. Simulation is **20 Hz**, with at most two 0.05-second steps per frame and no unbounded catch-up; visual transforms interpolate between safe segment positions and existing animation updates retain normal frame cadence. The actor starts at the approved midpoint, visits B, then completes B→A→B; no connector, crossing, room entry or wandering is generated.

Activation requires the controlled player within **80 m horizontally and 8 m vertically** of the approved pocket, geographic readiness and playing state. Spawning requires **6 m player clearance**, full static support/clearance and no other actor overlap. The same location is held while occupied; no substitute point is selected. During movement the controller checks current support, headroom, nearby walls/furniture and player/actor clearance. It pauses on an obstruction; an intruding player can cause pilot-only cleanup rather than moving the player. If streamed support becomes unavailable, it holds at the last verified position and hides the actor until readiness returns. No geometry or collision is weakened to permit motion.

Full source/collision admission scans once before spawn. Steady-state collision reads use nine local cells plus retained references to all matching static colliders discovered by full admission; dynamic door/detail/installed-solid references are refreshed. This avoids scanning the entire retained mapped city every frame without discarding any admitted static collider. No cache ownership, eviction, global renderer or visual-quality change is made.

## Exact model, animation and resource ownership

Civilian **civ_m1**, existing **models/chars/civ_m1.glb**, is loaded through existing `loadGLBCharacter` / `CHAR_SRC` and dressed with the existing `buildRig` / `dressNpc` path. Existing embedded `index.html#mocap-data` CMU **walk** and **idle** clips are selected by the unmodified `animateRig`/`animateMocap` logic. No new animation, procedural replacement model, outfit, material vocabulary or asset file is introduced. The live records show `civ_m1` with both `walk` and `idle`; deleted/unavailable civilians hold the slot instead of restoring or replacing them.

Per instance, explicit owned sets contain **31 freshly constructed driver geometries, 18 driver/cloned materials, 11 cloned skeletons and zero private textures** in the tested model. Cleanup removes only the pilot root, stops/uncaches its mixer, removes any temporary cast/deletion references and disposes these exclusive resources. It uses the repository's Three.js **r128** `parent.remove(root)` API. Private skeleton bone textures are released; shared GLB geometry, source materials/textures, animation clips and the existing model cache are retained. Hidden driver geometries need not all have been uploaded; owned counts are not GPU allocation counts.

Leaving the activation area cleans the actor and discards route-instance state; re-entry repeats physical/spawn admission and creates at most one new instance. Page exit stops its private loop and cleans resources. A pending flag plus generation token prevents duplicate or stale creation. No browser saves, user character records or existing actor state are rewritten.

## Live validation evidence

[Final live run](validation/phase-4a-single/live.json) used the in-app browser, the existing local Mac host, **1280×720 game viewport, DPR 1, FX scale 1**, initial daytime hour 13 and the original game simulation/animation loop in a save-isolated iframe. It records production HTML SHA-256 **528a39f4ff939acf14e8ad7d4fc269844dc412b8f979386401964abe4615b96d**. This is the new approved pilot addition on the protected original runtime, not a claim that index.html still has the old whole-file hash.

Observed results:

- Player placed on the exact spawn: **zero actors**, `spawn:player-clearance`. Moving the test player away allows the same spawn only after source, full-route and final dynamic checks pass.
- **One actor maximum / one scene pilot root maximum** during live walking. Both existing clips appear; idle, turning and walking transitions are recorded.
- Endpoint sequence **B,A,B**, including full 20 m legs both ways; all recorded positions stay on the exact segment. Runtime admissions on initial/revisit creation each have 135 clear supported samples.
- Marking the required streamed surface unavailable in the isolated test: status HELD, unchanged position/tick progress and hidden root. Restoring readiness resumes the same actor safely, without a duplicate.
- Three leave/return cycles: four total creations, four cleanups, never more than one root; final actor/root count zero.
- Persistent-origin storage digest unchanged. Both storage APIs inside the iframe are Map-backed, so existing game systems may update temporary test data but cannot forward persistent writes. The controller itself contains no storage calls. No user saves were reset or migrated.

[Off-mode run](validation/phase-4a-single/off.json) and [legacy run](validation/phase-4a-single/legacy.json) verify zero actor creations, zero ticks and no pilot source verification/loading when excluded. The actual legacy URL also remains inert even with `npcPilot=on`. Unit regressions additionally check other-actor spawn exclusion, source-hash/node mismatches, blocked motion, endpoint bounds, cleanup of exclusive resources and inert default/legacy execution.

The browser test is opt-in `/tools/qa-single-npc.html`; it changes only its isolated test player to reach the pocket and exercise cleanup. It does not teleport the real saved player or alter the production camera. A single diagnostic QA camera capture was made before the live measurement window; resource endpoints can include the resulting existing geographic surface warming. No screenshot export is required for or used as navigation admission.

## Performance measurements and limits

Final live warm window (180 RAF intervals): **p50 16.7 ms, p95 33.4 ms, p99 33.9 ms**. Total controller per-frame CPU rolling window (600 samples): **p50 0.9 ms, p95 1.2 ms, p99 1.4 ms**; logic/guards p95 **1.1 ms**, existing animation p95 **0.2 ms**. These include frame-cadence safety checks/animation, not just the fixed 20 Hz motion step. The proposed 1 ms movement-only budget has not been formally certified by these aggregate counters.

First activation including source verification/model/admission: **1,138.5 ms asynchronous elapsed time**. Three warm reactivations: **285.7 / 267.1 / 269.4 ms**, including admission's scheduled frame yields. These are readiness latencies, not uninterrupted main-thread stalls. Source-worker peak memory and GPU timing are not measured.

At the warm live observation: **2,064 whole-render-call draw calls**, **401,615 triangles**, **3,289 renderer geometries**, **309 textures**, **82 programs**, approximate JS heap **1,318,204,976 bytes**. Counts include normal postprocessing passes and world state, not just the actor. During three warm revisits geometry endpoints are **3,299 → 3,299 → 3,299**; textures alternate **309 active / 298 cleaned**, programs **82 / 77**, and owned actor sets remain fixed. Heap observations are approximately **1.322 / 1.322 / 1.323 GB** and are not forced-GC or allocation-isolated plateaus. No repeated-lap growth in pilot actor/root or owned-resource counts was observed; this does not close global retention dependencies.

The off-mode observation records p50/p95/p99 **16.7/33.4/50.0 ms**, approximate heap **1,377,347,596 bytes**, 2,053 render calls, 363,339 triangles, 3,013 geometries, 277 textures and 77 programs in off.json. It is a single diagnostic comparison, not alternating matched cold/warm release benchmarking: residency, collection and initialization differ. Do not derive a causal frame-time percentage or pass the independent Phase 2B 5% guard from it. Hardware model interrogation was unavailable under the current sandbox; no release-device coverage is claimed.

An earlier working implementation scanned all retained mapped collider records. [before-spatial-bound.json](validation/phase-4a-single/before-spatial-bound.json) records total CPU p95 **2.5 ms**, logic p95 **2.4 ms**. The specific diagnostic hypothesis was unnecessary citywide collider iteration; local reads plus full-admission static references reduced the recorded costs above without changing geometry/quality. These sequential runs support the bounded-read change, not a universal performance claim. PERF-01–03 and PERF-2B remain open.

## Regression and preservation results

- **23/23 geographic checks pass**, with no protected-file mutation during the final run: [geographic-tests.txt](validation/phase-4a-single/geographic-tests.txt).
- Ten relevant existing store, collision, sign, facade, surface-cache, police, helicopter and Skydeck tests pass: [protected-system-tests.json](validation/phase-4a-single/protected-system-tests.json).
- New controller/motion/cleanup/dynamic-denial checks pass: [controller-tests.txt](validation/phase-4a-single/controller-tests.txt).
- New source-worker denial checks pass: [source-worker-tests.txt](validation/phase-4a-single/source-worker-tests.txt).
- Current single-segment admission, source/tag/node identity, water/road separation and no extra-slot/connector scope checks pass: [admission-tests.txt](validation/phase-4a-single/admission-tests.txt).

`tools/navigation/pilot-preservation.cjs` verifies and removes only the exact byte-identical appended pilot bundle for historical scope comparisons. The navigation-map and store-sign historical harnesses use that helper so they can continue proving their own protected scope. A new test independently asserts the entire remaining index equals **fe46cba**. These changes do not remove geographic/store assertions or mask arbitrary runtime edits. An initial geographic run overlapped active development and correctly reported source mutation; it was discarded and rerun against the final frozen runtime. Existing player, store, police, helicopter and faction function bodies remain byte-exact; no claim is made of a newly rerun full mission/combat/transport campaign.

The old migration-inventory whole-file assertion remains historical and unresolved; its source hashes are not refreshed to hide this pilot addition. All existing records, saves, geographic data and character/architectural assets remain unchanged. Phase 3's lighting and Phase 2B's independent performance holds persist.

## Activation, rollback and remaining scope

Development only: **http://127.0.0.1:8001/?layout=geographic&npcPilot=on** (use the actual server port). Approach the approved jewelry-sidewalk pocket near **X=2598, Z=448** at street level; the player must be at least 6 m from the spawn. The usual Skydeck spawn is preserved; this feature adds no teleport or map marker. `CC_GAME.npcPilotStats()` provides read-only diagnostics.

A fresh `?layout=geographic` document, `npcPilot=off`, or `?layout=legacy&npcPilot=on` excludes the pilot. Existing legacy, surface-cache, facade and sign rollback controls are unchanged. To roll back code, review a revert of the separate `Add opt-in single geographic civilian on approved sidewalk` commit recorded in Git history; do not reset saves or revert the protected sign implementation.

**Remaining Phase 4A blockers:** the other three slots remain unapproved; electronics collision/headroom, boutique/robotics road margins, all storefront connectors, broader access/vertical/territory/migration decisions, longer dynamic-failure coverage, additional supported collision envelopes and global performance acceptance remain held. No citywide population, vehicles, gang AI, police changes or Phase 4B implementation follows from this one-segment pilot.
