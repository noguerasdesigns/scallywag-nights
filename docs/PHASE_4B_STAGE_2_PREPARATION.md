# Phase 4B Stage 2 preparation — independent Downtown civilian

**PREPARATION COMPLETE; ACCESS AND IMPLEMENTATION UNAPPROVED. No second NPC activated.** Protected runtime remains **`e7b30ce`**, index SHA-256 `c62c6acd32e44d45420c466d3a5fd363940781514203a1ea6fddebaa84e486a4`. The accepted Brickell B1 civilian, scheduler CAP=1, admission registry, source worker, geometry, characters and saves are unchanged. `NPCS_ENABLED=false` and `VEHICLES_ENABLED=false` remain exact.

## Source search and exact proposal

Read-only search of the existing cached OSM reviewed **662 sidewalk ways** in a bounded Downtown search window X2200–3300 / Z−1900–−300. This is a QA search window, not a neighborhood/territory boundary. Filters require `highway=footway`, `footway=sidewalk`; exclude restricted/conditional access, bridge/tunnel/covered/indoor tags, nonzero/ambiguous level/layer and pedestrian one-way conflicts. A single original adjacent-node segment must accommodate a centred 20 m clip. The conservative 0.955 m capsule must lie on existing land without rendered-road/water/building-footprint overlap or a nearby crossing way. This yields **390 offline candidate segments**, not 390 admitted routes. Eight source-backed candidates were physically inspected; only the following one is proposed for separate review. No automatic fallback is authorized.

**Proposed D2 route:** OSM **w1119021874**, original adjacent nodes **10234099499 → 10234099500**, source segment index **5**. Exact tags: `{"footway":"sidewalk","highway":"footway"}`. Original GPS endpoints: **(lat25.7718334, lon−80.1919068)** and **(lat25.7722507, lon−80.1919193)**. Original projected X/Z endpoints: **(2770.390685389839, −677.8923898692799)** and **(2769.1271215644806, −724.1225070169241)**.

Interpolation fractions **0.28377154323373266 → 0.7162284567662672** yield:

- A: **(2770.0321219331427, −691.0111815561431)**.
- B: **(2769.485685021177, −711.0037153300609)**.
- Midpoint spawn proposal: **X2769.75890347716, Y0.06 observed, Z−701.007448443102**.
- Walking length: **20.000000000000053 m**; out-and-back only. No connector, road crossing, storefront entry or arbitrary extension.

The metre-based existing projection is `+proj=tmerc +lat_0=25.765717 +lon_0=-80.219525 +k=1 +x_0=0 +y_0=0 +ellps=WGS84 +units=m +no_defs`; world Z is negative projected northing. [Proposed segment](validation/phase-4b-stage2-preparation/proposed-segment.json) retains full-precision source GPS, route/spawn GPS, original nodes, tags, fractions and current hashes. It is **documentation-only**, not a runtime admission record.

This is the independent D2 **way** identified for investigation in the earlier population plan. Preparation now chooses a source-segment-centred clip explicitly; it differs from that earlier unapproved clip by about 0.756 m along the same source segment. It is not a lateral offset or modification of the robotics candidate. Failed electronics **w1077290135** and held robotics **w1060155524** were excluded entirely from the search output. Their findings remain held. Boutique is also untouched.

## Access evidence and requested policy scope

There are no explicit `foot`, `access`, conditional, bridge, tunnel, layer or level tags on this way. The source therefore supplies **ordinary sidewalk geometry with absent access tags**, classified `public-assumption-only`; it does not explicitly authorize access. Topological direction checks pass both ways but are not an owner admission. No evidence of a level conflict was found on this bounded segment; absent layer tags are not surveyed elevation data.

Propose a separate owner decision using **PUBLIC_SIDEWALK_LOCAL_V1 as a template**, limited to this exact way/node pair, clip, midpoint and one existing civilian. Proposed decision: interpret absent access tags as eligible for this short outdoor pedestrian pocket only, contingent on current source/physical/dynamic admission. No other part of the way, crossing, connector, neighborhood, vehicle/police/faction profile or ownership boundary follows. `ownerDecision=null`, `ownerPolicyApproval=false` and `runtimeEligible=false` remain in the preparation record. A global cap change and Stage 2 implementation require separate authorization in addition to this access decision.

## Complete sampled physical validation

[Final browser evidence](validation/phase-4b-stage2-preparation/physical-and-model.json) uses the actual game in a save-isolated geographic QA document with **npcPilot absent**, no civilian/controller registration and unchanged actor snapshots. Existing floor, wall-resolution, mapped/infill, shell, door and furniture collision helpers supply the probes. Nearby existing architectural detail is installed in the isolated QA document for inspection; production architecture/interaction code is not modified.

For the proposed route, both the standard **0.6 m-radius / 1.85 m-height capsule with 0.015 m contact skin** and a separate **0.955 m buffered envelope / 1.85 m height** pass:

- **135 endpoint-inclusive centres** each, maximum spacing **0.149253731343284 m**.
- Sixteen rim checks plus centre support: **2,295 support samples per sweep**, **4,590** across the two profiles. All support is at **Y0.06**, with zero unsupported samples or step discontinuities.
- Zero wall/furniture contacts, low-headroom samples or bidirectional wall-resolution corrections.
- Both endpoint turn disks supported and unobstructed; no endpoint movement outside the approved source clip is proposed.
- Full buffered map capsule: land contains it; **zero road, water and building-footprint overlap**. Centreline road clearance is approximately **2.341 m** and nearest recorded building footprint **14.256 m** (w300232869:0). No crossing way is within the reviewed envelope margin.
- Chunk **11_-3.json** is loaded, surfaces ready, floor data present, mapped group present and mapped collision index present. Its density source contains six buildings. All route/spawn points stay within this cell. Hashes of its floor/density data are recorded separately.

There are **zero nearby colliders inside the probe's expanded local bounds** for this particular open sidewalk segment. This is reported explicitly, not interpreted as a missing-index pass: the cell's mapped group/index are ready and nearby building footprints are well outside that local bounds window. Probes still collect installed solids and all loaded mapped/infill/store collision references intersecting the bounds. This certifies the sampled current collision representation, not a new surveyed mesh/terrain system.

The midpoint has supported ground and no static contact. The dynamic snapshot contains no nearby actor and the existing player is on a different level, approximately 393.2 m away horizontally. It therefore passes the **snapshot** 6 m player exclusion and actor-clearance review. No NPC is spawned there. Future activation must repeat exact full-route admission and final spawn checks against the then-current player, peer reservations, actors, doors and streamed geometry. A current snapshot cannot grant future dynamic clearance.

The 0.955 m envelope conservatively contains the current 0.66 m half-width square passive body, its corners and skin, including endpoint turns. It is not a request to shrink collision or move roads/buildings. Chunk loss must hold/hide and disable the owned body, then revalidate before resuming, using the proven controller behavior.

## Existing model and animation compatibility

Select **civ_m2**, existing `models/chars/civ_m2.glb`, the existing generic Civilian/Local identity registered in index.html. No new model, creator modification or save restoration is proposed. Honor deletion/unavailability at eventual admission; never replace or restore a deleted character automatically.

A **detached bones-only driver fixture** recreates the existing mocap bone hierarchy and calls the unmodified `attachGLBCharacter`, `animateRig` and stride helper. It never calls `buildRig/registerNpc`, adds a root to the scene, enters CAST_RIGS/CIVS, creates a passive body or starts an NPC controller. Existing CMU idle/walk clips and native imported proportions are used. The fixture loads its own test GLB rather than changing CHAR_MODELS. Only its explicit test resources are disposed; shared environment resources are excluded.

Results: **36,618 triangles, 10 skinned meshes, 52 bones, 22 mapped roles, no missing roles or attachment warnings**. Existing source GLB has no authored animation clips; compatibility comes from the current retargeter. Native attachment report height is **1.476 m**, preserved unchanged; retargeted sampled top reaches **1.689 m**. Stride ratio is **0.823395038675875**, independently measured rather than copied from civ_m1.

Three 180-update sequences produce **idle → walk → idle**, finite bone transforms and the expected clips. GPU-equivalent skinned bounds are sampled every twelfth update. Settled walking fits approximately X−0.289…0.322, Z−0.504…0.435 m, within the standard skinned contact envelope; maximum top remains below 1.85 m. Startup idle/blending reaches approximately X−0.809…0.821 and Z−0.202…0.335 m, wider than the current passive square but fully inside the **0.955 m conservative buffer**. Subsequent settled idle is narrower. Minimum sampled toe/mesh Y reaches approximately −0.0195 m relative to root: this remains a small existing retargeting diagnostic, not perfect foot-lock acceptance.

**Before visible spawn**, separately approved implementation must warm/settle the existing idle pose while detached/invisible and validate its current bounds/player exclusion. Do not expose a broad startup pose beside the player, scale the model, add animation assets or change global animation. Compatibility is established at the attachment/clip/bounds level; live gait, cadence, player/peer interactions and visible-spawn acceptance remain Stage 2 tests.

An initial CPU bounds diagnostic was rejected because r128 CPU attribute getters did not normalize this model's quantized POSITION/WEIGHTS values. The corrected fixture decodes normalized integer attributes using GPU semantics while retaining raw joint indices. [Rejected diagnostic](validation/phase-4b-stage2-preparation/initial-model-diagnostic.json) and a focused normalization test preserve the investigation; the initial enormous CPU bounds are **not a demonstrated asset deformation**. Final bounds use the corrected probe.

## Peer collision and yielding design — not implemented

Current one-actor code intentionally filters all `geographicPilotBody` records from its own probes and removes its rig from general cast updating. That is safe for one actor, **not sufficient for peers**. A cap increase alone must not ship.

Future design:

1. One shared frame snapshot of eligible player/actor/peer bodies with vertical bounds and bounded local spatial buckets. Querying actors exclude **only their own body**, never all pilot bodies. Explicitly include manager-owned actors; do not rely on CAST_RIGS membership. Keep current static/headroom and support checks intact.
2. Reserve spawn space before asynchronous creation and recheck before exposure. Count pending, hidden and held instances toward per-route/global caps. No two actors may reserve overlapping space; player clearance always wins without writing player position/velocity.
3. Predict occupied swept intervals using both buffered profiles and braking distance. Yield priority: existing interval occupant, then earlier waiter, then stable slot ID. Brake before overlap; hard guards remain authoritative. Reuse at least the proven 0.8 s continuous-clear latch and larger release margin to prevent oscillation.
4. No pushing, sidestep off-route, connector, teleport or forced pass. Head-on deadlock holds both. Reversal/backoff requires separately approved route operation and complete rear clearance; reservation age cannot override collision safety.
5. Hidden/unready actors have disabled bodies and cannot reserve passage as if moving. Safety/cancellation cleanup removes only owned bodies, mixers, skeletons and private resources. Player controls/collision implementation stays unchanged.

B1 and D2 spawns are **1,162.06 m apart**; with the existing 80 m activation range they do not naturally create a two-nearby-actor encounter. Synthetic detached peer tests can validate decision logic, but do not certify live head-on encounters. A separately approved encounter fixture/admission is required before claiming live peer-yielding acceptance; never add a second actor to B1's one-civilian route merely for testing.

## Two-slot source proofs, scheduling and ownership plan

Stage 1 remains CAP=1 with one frame driver. Proposed future caps: **global two, Brickell one, Downtown one, one per exact admitted pocket**. No citywide flags or legacy civilians. Current eligibility, per-frame safety/animation and 20 Hz bounded motion remain unchanged; no distance-tier reduction is included in preparation.

Inspection shows leases are currently per registered slot. They prevent one-slot duplicates, but simply raising CAP would permit two separate admission jobs/workers. Before Stage 2, add a **global serialized admission queue/token**, generation-specific cancellation and pending-space reservations. A cancelled job must retain its token until safe settlement; delayed fetch/model completion must not install an obsolete actor. Require bounded fetch/source/model timeout and cancellation semantics, tested without releasing a still-capable producer. Current worker cancellation and 60 s source timeout do not by themselves bound a registry fetch or model parse.

Source-proof broker proposal: validate common raw-OSM/runtime bytes once per exact document/hash in one worker, then verify each route's own original nodes/tags/GPS/fractions/policy. Verify distinct model/floor/density hashes per route. B1 proof is not a D2 proof. Existing worker output is single-route and terminates after verification; it is not yet a shared multi-route broker. Separately review any worker/schema adaptation with existing mismatch/identity-denial tests intact. Retain only bounded immutable proof records, not the full raw OSM in main-thread memory. Revalidate on policy/source/model/collision/readiness revision; no persistent proof cache or save migration.

Keep full physical admission for each activation; shared immutable cell snapshots may deduplicate collection but cannot skip samples, dynamic checks or off-frame mutation. Queue preparation work under a measured budget while prioritizing the active actor's safety; serialize rig builds and cleanup. Model base geometry/textures are engine-shared by model key; each live clone owns its mixer, cloned materials/skeletons and passive body. Never recursively dispose shared geometry, texture, architectural or animation caches.

## Incremental resource/performance estimates and holds

Measured detached fixture: **57.7 ms** load/parse/local material processing wall time; idle animation CPU p95 approximately **0.2 ms** initially, walking **0.1 ms**, settled idle **0.1 ms**. These are synchronous warm fixture timings, include no live render/collision/streaming load and are resolution-limited. They are **not a frame-time forecast**. Previous civ_m1 logic/animation cannot be multiplied by two or added as percentile components.

Model-source/decoded planning evidence:

- GLB **1,056,820 bytes**; unique decoded geometry/index/attribute CPU buffers **787,044 bytes** in the detached base+clone (shared buffers counted once).
- Fixture base+clone totals **10 geometry objects, 19 material objects, 20 skeleton objects, 11 textures**. These combined fixture totals are not a full new actor's private allocation. Clone materials/skeletons are private; base geometry/textures can be shared by subsequent instances of this model. The future ordinary driver adds its existing private resources and must be measured separately.
- Eleven embedded images total **3,031,040 pixels**. An **RGBA8-equivalent estimate** is **12,124,160 bytes** before mips or approximately **16,165,547 bytes** with a full mip chain. This is a source-image assumption, not measured browser/GPU allocation; compressed file size is not decoded texture residency.
- Ten private clone skeletons with 52 bones each imply roughly **33,280 bytes of bone matrices**, and, if this renderer uses 16×16 RGBA32F bone textures, approximately **40,960 bytes** of clone bone-texture storage. These are layout estimates; actual uploads/ownership require live measurement. No GPU upload occurs for the detached fixture.
- Actual per-actor heap, driver allocation, source-worker peak, shader compilation, GPU/frame cost and cleanup CPU are **unmeasured for live civ_m2**. Fixture registries/scene/body counts return exactly unchanged. Stage 1's four cleanup removals observed 4.3 ms p95; a second model cannot inherit a smaller cleanup estimate by mesh-count scaling. The provisional 4 ms cleanup aspiration remains held.

Future acceptance should separately measure scheduler bookkeeping, source/admission work, per-actor logic, animation, construction/cleanup and rendering. Retain proposed budgets from PHASE_4B_PLAN.md as **unapproved engineering targets**: manager+animation ≤3 ms p95 / 5 ms p99, private heap ≤8 MiB per actor, no attributable resource growth over three cycles and a longer session. Profile actual instance ownership before using those memory thresholds. Do not reduce visual quality or weaken collision to pass. Fresh-document matched 0/1/available-two workloads must record actual active count; these far-apart pockets normally exercise one nearby actor and cross-area lifecycle, not two simultaneous visible actors.

The earlier multi-world QA crash, strict Phase 2B performance hold, PERF-01–03, migration/access/vertical/territory/lighting/no-fit dependencies remain unresolved. This preparation approves none of them.

## Evidence, regressions and rollback

New files are non-runtime tools only: `prepare_stage2_candidates.py`, `stage2-probe.js`, `stage2-model-probe.js`, their focused probe tests, `validate_stage2_preparation.py`, and `tools/qa-stage2-preparation.html`; no production import or bundling is added. Evidence/proposed records live only under `docs/validation/phase-4b-stage2-preparation/`.

**23/23 geographic checks pass.** Existing scheduler/refinement/source-worker/exact Brickell admission tests pass. New probes test wall, headroom, missing-floor/chunk holds, full-buffer obstruction, attribute normalization, detached non-registration and saved source/physical/model evidence. Runtime index matches `git show e7b30ce:index.html` byte-for-byte; protected registry, worker, geography, model and creator paths have no diff. Browser tests keep actors unchanged, forward zero persistent writes and run with the NPC pilot disabled. This task makes no claim to have activated or live-tested a second NPC.

Reproduce offline candidate inspection with `../work/geo-env/bin/python tools/navigation/prepare_stage2_candidates.py`; inspect in a fresh document at `/tools/qa-stage2-preparation.html`; validate saved evidence with `../work/geo-env/bin/python tools/navigation/validate_stage2_preparation.py`. Probe screenshot: [detached validation](validation/phase-4b-stage2-preparation/detached-validation.png). The image shows the isolated existing city, not a new civilian.

Rollback is documentation/test-tool only: revert this preparation commit. Production remains `e7b30ce` plus later documentation. Existing `?layout=geographic&npcPilot=on`, default-off behavior, legacy grid and surface/facade/sign rollback controls are preserved; no save reset is needed.

**Remaining gates:** owner approval of this exact D2 absent-access interpretation; separate Stage 2 implementation authorization; registry/schema/global-cap review; shared proof/token/cancellation design; final dynamic readiness/spawn admission; detached idle warm-up/visible bounds and full actor gait tests; peer safety tests; measured live construction/cleanup/CPU/memory/GPU performance. No second actor may activate until its applicable gates pass. Do not proceed to population expansion automatically.
