# Phase 4B plan — bounded geographic pedestrian population

**Population expansion remains PLANNING ONLY.** Separately authorized [Stage 1](PHASE_4B_STAGE_1_REPORT.md) implements shared infrastructure with CAP=1; this does not approve the additional routes, actors, tiers or budgets below. Baseline: `b41b96b`, protected by [PHASE_4A_CLOSEOUT.md](PHASE_4A_CLOSEOUT.md). Maximum proposed population is **four route slots total**, with hard caps **two Brickell / two Downtown**. Only B1 currently has owner-scoped access and functional acceptance. Reserved slots do not become actors merely because coordinates appear below.

## Proposed source-backed locations and holds

All coordinates below use the existing metre-based world **X east / Z south** projection. [phase4b-candidates.json](validation/phase-4a-closeout/phase4b-candidates.json) preserves full precision, original adjacent node IDs, interpolation fractions, tags, provenance hashes and status. It is documentation-only and is not a runtime registry. Do not copy observed Y into an unverified spawn or invent a connector from a storefront staging point.

**B1 — Brickell jewelry sidewalk; reuse the accepted slot.** Existing civ_m1; way **w1060152486**, nodes **9740335714 → 11490984451**. Route **(2607.997275, 447.945820) → (2588.009034, 448.631564)**. Spawn **(2598.003154, 448.288692)**, observed/accepted Y **0.06**. PUBLIC_SIDEWALK_LOCAL_V1 applies to this clipped segment and one civilian only; its original controls must keep working. Reuse full source, physical, dynamic and lifecycle gates. No storefront connector.

**B2 — Brickell boutique sidewalk; reserved and HELD.** Proposed existing civ_f1; way **w856865193**, nodes **9740335273 → 7989064001**. Route **(2622.968466, -28.958141) → (2622.348375, -48.948526)**. Spawn proposal **(2622.658420, -38.953333)**. Historical standard-body support Y **0.06** is an observation, not permission for this rig/spawn. Absent access tags require a separate way/segment-scoped owner decision. The prior **0.095344 m²** rendered-road overlap at the 0.615 m envelope remains unresolved; the passive body's larger conservative envelope must also be reviewed. No offset, narrowed body, road edit or alternative route is authorized to force a pass.

**D1 — Downtown robotics sidewalk; reserved and HELD.** Proposed existing civ_f2; way **w1060155524**, nodes **9740372741 → 9740372740**, original `level=0` retained. Route **(2781.585376, -710.984251) → (2782.427897, -693.212379)**. Spawn **(2782.006636, -702.098315)**. Historical support Y **0.06**, not a new rig/dynamic acceptance. Absent access and the prior **13.328831 m²** road overlap at 0.615 m remain held. Level/layer tags are not surveyed heights. Require independent access, road-margin and complete physical admission before this slot can exist.

**D2 — independent Downtown sidewalk candidate; reserved, source inspection only.** Proposed existing civ_m2; way **w1119021874**, nodes **10234099499 → 10234099500**. Route **(2770.011471, -691.766728) → (2769.465034, -711.759261)**, a 20 m clipped portion of the original adjacent-node segment. Spawn proposal **(2769.738253, -701.762995)**; **Y is unknown/null**. Raw tags are `highway=footway`, `footway=sidewalk`; absent access is **public-assumption-only**, not admission. The 0.94 m map envelope is on existing land with zero existing road/water intersection. **No runtime support, headroom, wall/furniture, endpoint, crossing or spawn test has been performed here.** It needs a separate owner interpretation and independent full validation. This is not the electronics segment or an accepted replacement for it.

**Explicit exclusion:** failed electronics way **w1077290135**, node pair **11103124770 → 11105710866**, is not a Phase 4B slot, fallback, connector or graph edge. Its 120 contact / 97 headroom findings remain registered. A future independent candidate cannot inherit that route's access or physical status; it must be separately reviewed and pass all gates before any activation. D2 is a new proposed source segment, not such a passed route.

B2/D1 warnings remain held until separately reviewed. A slot that fails remains empty; the target is **up to** four, not an instruction to fill four spaces. No PortMiami, bridge, tunnel, restricted, gang, aerial or road-crossing substitutions. Area names are route-registry labels, not new neighborhood or territory polygons. Existing model/deletion/creator settings must be honored; unavailable/deleted cast holds its slot without restoring it or substituting another model.

## Approval and physical-admission contract

Each route needs its own immutable project-level record: policy version, exact way/adjacent nodes, original tags/GPS, current projection, clipping fractions, source/model/floor/density hashes, owner decision, route/body profile, tested spawn/support and evidence references. PUBLIC_SIDEWALK_LOCAL_V1 is not automatically extended from B1 to another way or another actor count. Keep explicit pedestrian permission, ordinary absent-tag sidewalks awaiting interpretation, and restricted/private/conditional/unknown access distinct.

Preserve `foot` and directional precedence, `oneway:foot`, conditional holds, original node identity/layer and tunnel/bridge exclusions. Do not join coincident XY or infer a connector from source proximity. Do not load legacy kerbs, WANDER_PTS, faction homes or a vehicle/police graph into this service.

Before admission, complete endpoint-inclusive sweeps at **≤0.15 m** with the actual supported actor envelope and passive-body clearance. Test centre/footprint support, current floors, headroom, walls, furniture, doors, turnarounds, land/water/road separation and boundary/chunk failures. Use current installed collision and streamed readiness; do not modify collision or geometry to pass. Existing standard-body samples do not certify a differently sized rig or a larger body envelope. Spawn must have the proven **6 m player exclusion** and no static/dynamic actor or pending-spawn reservation overlap. Verify per-rig stride/asset identity and preserve appearance.

No storefront approach/entry, stairs, vertical transfer or unapproved connector is included. The temporary test player can reach a pocket through a separately controlled QA setup; that does not authorize an NPC connector. No route becomes eligible until access, physical, model, dynamic and lifecycle gates all pass with a recorded owner disposition where required.

## Shared scheduler architecture

Do not launch four copies of GEOGRAPHIC_NPC_PILOT's independent RAF/worker/controller. Propose **one opt-in manager**, one scheduler tick, a maximum-four registry and a bounded activation queue. Reuse the proven motor, awareness latch, rendering/cadence, passive-body semantics and exclusive cleanup through per-instance adapters. Avoid rewriting unrelated game systems.

Each record has an ephemeral stable slot ID (B1/B2/D1/D2), instance generation, area, route/profile, source-proof key, ownership sets, current segment scalar, last supported pose, motor/awareness state, collider/body reference and lifecycle state: dormant, awaiting admission, activating, active, held, hidden or cleaning. It never enters legacy civilian/enemy, police, faction, mission or saved-placement arrays.

Caps count **pending creation plus all instantiated actors, including held/hidden actors**. Reserve a token before async work; release only after cancellation/cleanup prevents stale completion. One actor maximum per proposed route. Enforce global four and per-area two even during reload, asynchronous model completion, manual cleanup and cancellation. No replacement spawn or retry can temporarily exceed them.

Proposed new control, only after approval: `?layout=geographic&npcPopulation=pilot4`. It does **not exist now**. Default/legacy remain inert. Keep `npcPilot=on` as the accepted one-NPC rollback. If both controls are requested, the new population manager must hold with a conflict reason and leave the accepted one-pilot path in control; never run one-plus-four. Citywide NPCS_ENABLED and VEHICLES_ENABLED stay false.

### Proposed distance/visibility tiers

Use the existing accepted street-level vertical scope. For new population mode, propose activation inside **70 m**, cleanup beyond **80 m** or **8 m vertical distance**, with a small activation hysteresis; the accepted one-pilot mode retains its existing thresholds unchanged.

- **Near / interacting:** within 25 m, or player within 8 m of the actor/body, or predicted interaction. Movement at 20 Hz; at most two 0.05 s integration steps per frame; close animation at normal render cadence. Safety/readiness and passive-body validity remain frame-cadence checks. Never reduce the near player's animation fidelity to meet a budget.
- **Middle / visible, 25–50 m:** proposed scheduling at 10 Hz using two bounded 0.05 s motor substeps, current shared collision snapshots and interpolated root movement. Proposed skeletal evaluation at 30 Hz with elapsed-time advancement; root interpolation stays at render cadence. This is unapproved until visual/cadence and failure tests match the near baseline; retain full cadence or hold density if it does not.
- **Far-visible, 50–80 m:** keep safe bounded ground motion at 10 Hz and proposed 15–30 Hz skeletal evaluation only if visual acceptance supports it. Do not hide a visible NPC just to pass CPU criteria. Promote before any interaction; no long catch-up after a missed update.
- **Far and out of view:** stop at the last verified pose, disable its passive body when hidden, and check lifecycle/readiness at at most 2 Hz. A proposed one-second hidden grace may reuse the same instance; then clean it. Do not simulate unseen neighborhood travel or pin distant chunks. Resume only after support/dynamic revalidation, with no position catch-up/teleport. Pending hidden actors still count toward caps.

Movement/profile safety takes priority over optional animation/admission work. Scheduler overload pauses safe motion or defers activation; it cannot skip a collision check, stretch a timestep, discard source restrictions or silently lower existing global quality. Existing police/helicopter/Skydeck update loops remain untouched.

### Shared queries and admission work

Build one local player/actor broadphase per simulation frame, with explicit vertical bounds, rather than four repeated scans of every cast. Snapshot current door/detail colliders and local cell readiness once per cell/revision, sharing immutable references and a bounded local spatial index. Keep the full-admission static overhang references discovered by the proven scan; a local cell shortcut must not lose them. Dynamic queries must exclude only the querying actor's own body, not other pilot bodies or protected actors.

Use one source-verification service, at most one worker and one verification batch in flight. Cache common raw-OSM/runtime hash results **per document and exact content hash**, not one 66.6 MB source pass per NPC. Each way/node/tag/clip record still needs individual verification; model/floor/density hashes remain distinct. New models share existing engine geometry/textures by model identity, without creating four base copies or recursively disposing shared assets.

Proof keys include policy/owner decision, source and configuration hashes, route coordinates/node identity, body/model profile and collision revision. Readiness loss or relevant revision changes invalidate admission; newly loaded or reconstructed data must be rechecked. Do not accept a new source/configuration hot update through stale proofs; require a fresh reviewed document. Cache size is limited to these four route records and their required source/model keys. No persistent cache, save migration or source-tag rewrite.

Physical activation remains complete per actor/reactivation as in Phase 4A; shared static snapshots avoid duplicate collection, not the required route tests. Queue at most **eight route samples total per frame**, with a proposed **1 ms admission-work soft budget**, stopping before another sample if exhausted. A single non-preemptible helper can exceed the target: record it and hold additional activation until understood. Do not claim a hard millisecond guarantee without profiling.

## NPC-to-NPC yielding and passive bodies

Keep one owned passive collision body per active actor and the existing player-clearance behavior. Include all peer bodies in future guards and pending spawn reservations; do not accidentally exclude every `geographicPilotBody` while filtering self. Preserve source positions; no sidestep off a pocket, push, teleport or grid detour.

Before entering a shared narrow conflict interval, use a deterministic reservation: current occupant has priority, then earlier admitted waiter, with slot ID breaking ties. Losers brake before the protected margin and remain latched. Reuse the 0.8 s continuous-clear release rule and larger release envelope. A reservation cannot authorize a crossing/connector or allow traversal through another body.

On a single-file head-on deadlock, neither actor may force through. Hold both at supported positions; a reversal/backoff is allowed only if that exact route's owner-approved operating policy and complete rear clearance permit it. Otherwise remain held and report deadlock. Do not invent a passing bay. Player exclusion always overrides the reservation without moving the player. Fairness means bounded reservation age and logged waits, not unsafe permission to move; repeated deadlock blocks acceptance.

The present candidate pockets are disjoint. Their normal operation does not itself prove live head-on yielding. Require synthetic/detached mutual-collision tests first and a separately approved save-isolated two-actor encounter setup or co-occupied route admission before claiming live NPC-to-NPC encounter acceptance. Do not activate a second actor on B1 under its current one-civilian decision merely to demonstrate a test.

## Performance plan — estimates, allocations and uncertainty

Measured Phase 4A anchor: total pilot CPU p50/p95/p99 **1.0/1.4/1.9 ms per rendered update**, logic p95 **1.3 ms**, animation p95 **0.2 ms**, in one instrumented 1280×720 DPR1/FX1 run. This includes repeated safety/query work and is not isolated per-motor cost. **Do not multiply these p95s by four, sum percentile components, or claim linear scalability.** Shared scheduling, model differences, visibility, cache state, GPU work and GC must be measured with actual admitted actors.

Expected cost structure: one shared source/admission/collision service plus private motor/awareness/rig/body work per instantiated actor. Existing civ_m1 owned counts are **31 driver geometries, 18 instance materials, 11 skeletons, zero private textures and one plain body**; other proposed rigs are not yet measured. Actual private CPU/GPU byte costs are unknown. Source file size is not decoded memory, and the observed ~1.286 GB total JS heap is not per-actor memory.

**Proposed engineering allocations, not approved/predicted measurements:** private actor bookkeeping/motor/collision work ≤0.25 ms p95 per eligible actor step after sharing; skeletal evaluation ≤0.35 ms p95 per evaluated close actor; aggregate manager logic plus all pilot animation ≤3 ms p95 per rendered frame and ≤5 ms p99 in the eventual maximum-admitted workload. Profile shared, per-actor and admission costs separately. If a target fails, hold expansion or reduce the admitted count explicitly; do not weaken checks or assume four will fit.

Propose initial memory review thresholds of **≤8 MiB private main-thread heap per actor**, **≤2 MiB owned CPU geometry buffers per actor**, **≤1 MiB private skeleton/bone-texture allocation per actor**, plus separately attributed shared base-model costs. These are provisional ceilings to test, not claims about today's assets. Track all pilot references and the four route records; no unbounded history/task cache. Existing engine-owned CHAR_MODELS resources cannot be evicted to force a pass. If shared asset attribution/ownership or available memory cannot be established, hold new activation rather than disposing shared material/texture data.

Source verification has about **66.6 MB input** in the single-pilot case; worker peak memory is unmeasured. Proposed transient worker ceiling **256 MiB** must be measured, with one worker only. Do not allocate one worker/source parse per actor. First admission and GLB parse/build costs need separate latency/long-task reporting; the prior ~1.2 s cold and ~0.27 s warm readiness are not four-NPC forecasts.

Activation construction is serialized: **one pending actor build and one completed activation per frame maximum**. Proposed main-thread build/cleanup task p95 ≤4 ms, no pilot-attributable long task >16 ms; synchronous loader operations may exceed this and must be diagnosed before acceptance. Teardown is one actor at a time unless safety requires immediate hiding/body disabling. Generation cancellation prevents delayed loads from recreating removed actors. Never delay safety cleanup to preserve density.

### Proposed acceptance measurements

- Freeze browser/device, viewport/DPR, graphics/FX/day/weather, route, player position and input schedule; record hardware when available. Keep near-model quality and original global rendering settings. Run at least three alternating manager-off/on comparisons for each admitted count; distinguish initial compilation/loading/admission from warm walking and interactions.
- Measure frame p50/p95/p99/max, manager logic/animation/admission CPU, draw calls/triangles/programs, heap snapshots where available, owned resources/bone textures, streaming events, task queues and activation/cleanup latency. The single-pilot captures are references, not matched multi-actor baselines.
- Proposed warm p95 frame delta **≤5%** versus its matched manager-off run, alongside absolute manager CPU allocations above. This is a new population proposal, not a passed guard and not a waiver/closure of independent PERF-2B. Any baseline noise must be diagnosed, not averaged into acceptance.
- Three leave/return laps plus at least a proposed 30-minute local session: no duplicate actors/bodies or pending generations, stable owned-resource endpoint counts, no monotonic attributable growth after controlled GC where observable. Global world heap/streaming variation remains separately reported; no GPU plateau claim from CPU buffers alone.
- After each cleanup: no pilot-owned body, instance material/skeleton or pending task remains for that slot; shared base resources remain valid and bounded by actual keys. No new missing floor, texture or model on return. Network/hash/chunk failure and document-exit tests must fail closed.

With these geographically separated slots and an 80 m cleanup radius, **four slots do not imply four simultaneously visible/live actors**. B1/B2 are far apart; the two Downtown pockets are near each other. Measure the actual one/two-near workloads and four-slot lifecycle/cap behavior honestly. A synthetic four-job scheduler stress test is not a four-actor production render acceptance. Additional simultaneous-density test placements need separately reviewed source-backed admission; do not invent clustered spawns just for a benchmark.

## Staged implementation and stop gates

1. **Review only (current deliverable):** approve/refine this plan and its budgets. No code, scheduler, registry extension or new NPC is implemented now.
2. **Source/route preparation:** separately review D2 access and perform independent full physical/body/spawn/chunk/crossing probes. Keep B2/D1 held pending their road-margin reviews. Keep failed electronics excluded. Record exact owner decisions without changing raw tags or inventing coordinates. Empty slots are valid outcomes.
3. **Shared service with B1 only:** after implementation approval, adapt the accepted one-actor behavior under one scheduler, preserving its rollback and all tests. Compare source admission, movement, player approach, passive body, streaming and cleanup before admitting any other slot.
4. **One independently admitted additional slot:** D2 is a possible candidate, not an authorization. Verify new rig stride, exact route/support, player exclusion, cleanup and per-slot performance before adding it. The two-area traversal must not trigger legacy civilian/vehicle systems or affect saves.
5. **Remaining held slots only after resolution:** admit B2/D1 individually only with specific access/physical/road-margin approval. Enforce per-area/global caps while pending/hidden, and stop at the supported count if any gate fails.
6. **Interaction/performance acceptance:** approved mutual-actor tests, distance/visibility promotions, 0/1/2 actual nearby workloads, four-slot cap/cancellation tests, identical-condition timings, repeated cleanup and missing-source/chunk tests. No full population acceptance based on one actor or noninteracting disjoint pockets.

Regression gate: all 23 geographic checks; proven controller/cadence/awareness/source denial tests; affected store/facade/collision/cache/police/helicopter tests; default/legacy/no-population checks; browser-save digest equality. Preserve original models and animations, source geometry, police/helicopter/faction behavior, stores and every existing no-fit/lighting/migration/performance dependency.

## Rollback and approval boundary

Current working development control remains `?layout=geographic&npcPilot=on`; omit it or use legacy for existing exclusion. No proposed population flag is active. Preserve surface-cache/facade/sign comparison controls, no save reset and no source regeneration.

A future manager-off control must restore the exact accepted B1 behavior without retaining extra bodies/tasks. Keep the manager addition in separately reviewable commits; reverting those commits restores `b41b96b`, not a pre-refinement NPC. Source-policy extensions need independent rollback records; never globally relabel sidewalks public. **Await plan approval before Phase 4B implementation.**
