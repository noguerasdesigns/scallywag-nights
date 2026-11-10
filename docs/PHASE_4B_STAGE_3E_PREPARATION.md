# Phase 4B Stage 3E — production review and four-slot preparation

**PREPARATION COMPLETE; production optimization and population expansion NOT IMPLEMENTED.** Protected production is **3e7c7c4**, SHA-256 of `index.html` **42b40f7c1ac73c4958d5d50f3f863807b6d811741baa6aa8766565329b88d31f**. Accepted experimental optimization is **2b30117**, with evidence at **31929fb**. This preparation preserves both exactly. Production cap stays **two**, B1/D2 admissions and behavior remain unchanged, and NPCS_ENABLED=false / VEHICLES_ENABLED=false. No new route grants, actors, saves or world modifications are made.

## 1. Production integration findings

The Stage 3D optimization is **not directly applicable to the current production collector**.

- Production `createGeographicPedestrian().boxes()` in `tools/geographic-npc-pilot.js:118` and its identical embedded copy in `index.html:10343` exclude `q===s.body`, then deduplicate and bound candidates. There is **no per-candidate peer helper, Map spread, temporary route array or `.some()` identity search** here.
- Accepted experimental `tools/encounter/actor-adapter.js:11` additionally excludes registered foreign bodies from the static list. `fixture.peerBodies()` snapshots those identities once per synchronous collection; `peerBody()` compares against that local array. Stage 3D removed the repeated lookup added by the experimental adapter, not code already present in production.
- Production includes foreign bodies in `solids` as static candidates when they intersect the route region, including hidden or h=0 objects at collection time. Later physical checks apply vertical/height eligibility. Its unchanged dynamic guard separately checks active peer positions and pending reservations. Experimental static exclusion is coupled to its separate swept peer/recovery behavior. Blindly transplanting it would change production collision decisions.
- Production `peers()` does allocate snapshots in dynamic/awareness checks; scheduler reservation checks also contain `.some()`. These are different sites/semantics. Neither is Candidate 1, and no optimization of them is proposed without a separate production diagnosis.

[production-review.json](validation/phase-4b-stage3e/production-review.json) executes both **actual extracted collector functions**, rather than a hand-written imitation. Full-admission and steady-state fixtures prove self exclusion, stable order/deduplication, unrelated objects, dynamic doors and mapped/infill/store candidates. A direct experimental transplant removes active/hidden/disabled foreign objects that production retains. Fresh replacement/cleanup snapshots restore those identities when no longer registered. These results are a **negative equivalence finding**, not permission to change the predicate.

**Minimum Candidate 1 production changes: zero.** Keep the existing direct self-identity comparison. Do not add snapshot allocation where there is no repeated lookup to replace. The experimental speedup is not a forecast of production speedup. Owner acknowledgment of this no-op integration recommendation should precede any differently scoped peer-collection change.

### Future production equivalence gate

If a later approved implementation introduces a peer-body lookup, first distinguish it from this baseline and explicitly authorize any semantic change. A pure optimization must compare its immediate unoptimized reference against the optimized version with exact ordered object identities, retained `staticBoxes`, and physical/dynamic decisions for:

1. Own body in every source, duplicate references and structurally equal unrelated bodies.
2. Active peers retained in dynamic checks, pending reservations, hidden, h=0, null/undefined, missing and cancelled slots.
3. Body replacement, cleanup and generation cancellation; fresh captures after every async admission yield. No snapshot may cross a synchronous collection boundary.
4. Full-admission scans versus retained/local-cell steady collection; streamed removal/reload, changing door leaves, furniture, rotated store shapes, nonintersecting objects and height/layer separation.
5. Actual support/headroom/static/dynamic/swept query returns and counts; no timing wrapper may skip a check. Player and peer blocking must remain authoritative.

Compare existing B1/D2 record hashes, source worker, exact routes/spawns, rig/cadence, player awareness, 20 Hz motor, streaming hold/exposure and exclusive cleanup. Any intended candidate-set change is a **new collision behavior review**, not an equivalence pass. The present review implements neither.

## 2. Two independent candidate routes

Names **B3/D3** distinguish these from held boutique B2 and robotics D1. They do not activate new slots or replace those unresolved findings. Search-area labels are planning metadata, not newly invented neighborhood/territory polygons.

Read-only cached-source search reviewed **63 Brickell** and **146 Downtown** sidewalk ways in bounded local windows. It found **36 /50** offline passing original adjacent-node segments; these are not admissions. The search retained six ranked candidates per area and physically inspected the nearest one in each. It excludes entire ways for B1, D2, the experimental encounter **w1060147818**, failed electronics **w1077290135**, held robotics **w1060155524**, and boutique **w856865193**. No automatic fallback is authorized.

The 20 m clips are centered on original adjacent-node geometry. No lateral offset, fabricated connector, map rebuild or road modification is used. [candidates.json](validation/phase-4b-stage3e/candidates.json) records the search/rejections; [proposals.json](validation/phase-4b-stage3e/proposals.json) records exact GPS, projection, fractions, tags, per-cell/model/source hashes and unapproved status. Coordinates use the existing metre-based transverse-Mercator CRS, world X east / Z negative northing:

`+proj=tmerc +lat_0=25.765717 +lon_0=-80.219525 +k=1 +x_0=0 +y_0=0 +ellps=WGS84 +units=m +no_defs`.

### B3 — Brickell, proposed civ_m2

- Way **w1037135313**, segment index **13**, original adjacent nodes **9554238658 → 9554238636**.
- Exact tags: `{"footway":"sidewalk","highway":"footway"}`.
- Original GPS endpoints (lat,lon): **(25.7615164, −80.1934933) → (25.7615018, −80.1938879)**.
- Original projected endpoints: **(2611.474084143086, 465.10303814491243) → (2571.8885200551313, 466.7282474524747)**.
- Clip fractions: **0.24759528995727179 → 0.7524047100427282**.
- Route A: **X2601.672884924607, Z465.5054323146596**.
- Route B: **X2581.6897192736105, Z466.32585328272756**.
- Midpoint proposal: **X2591.6813020991085, Z465.91564279869357**; **Y0.06 observed only**.
- Length **20 m**, one civilian, out-and-back only. Cell **10_1.json**.
- Full 0.955 m buffered route lies on land with **zero rendered-road, water or building-footprint overlap**. Centerline clearance: roads **2.577 m**, building footprints **18.486 m**. No crossing way within the reviewed margin.
- B1 spawn is **18.726 m** away; minimum route-to-route distance **17.332 m**, with no buffered overlap. Their 80 m activation disks overlap, allowing a future authorized two-actor Brickell workload without moving B1.

### D3 — Downtown, proposed civ_m1

- Way **w1077290116**, segment index **10**, original adjacent nodes **9877780662 → 9877780663**. This is not failed electronics w1077290135.
- Exact tags: `{"footway":"sidewalk","highway":"footway","surface":"concrete"}`.
- Original GPS endpoints: **(25.7734265, −80.1920349) → (25.7734056, −80.1929158)**.
- Original projected endpoints: **(2757.5041133017994, −854.3805348010179) → (2669.1423892150156, −852.0469991246897)**.
- Clip fractions: **0.38686827042971983 → 0.6131317295702802**.
- Route A: **X2723.319765932157, Z−853.4777638899308**.
- Route B: **X2703.3267365846577, Z−852.9497700357769**.
- Midpoint proposal: **X2713.3232512584073, Z−853.2137669628538**; **Y0.06 observed only**.
- Length **20 m**, one civilian, out-and-back only. Cell **10_-4.json**.
- Buffered route: **zero rendered-road, water or building overlap**; centerline clearance roads **5.002 m**, footprints **5.315 m**. No crossing way within the reviewed margin.
- D2 spawn is **162.332 m** away; minimum route distance **149.767 m**, with no buffered overlap. **The spawn-centered 80 m activation disks do not overlap.** Do not alter D2, extend eligibility or slide D3 to make simultaneous activation appear to pass.

### Access interpretation — two separate approvals required

Both ways are `highway=footway / footway=sidewalk`, without explicit `foot/access`, conditional access, bridge, tunnel, covered/indoor, layer/level or `oneway:foot` tags. Original tags remain untouched. The source supports ordinary sidewalk geometry with **absent access metadata**, not explicit pedestrian authorization or surveyed vertical data. Preparation's directional review does not find a pedestrian-direction conflict; its eligibility classification is not an owner grant.

Propose **separate PUBLIC_SIDEWALK_LOCAL_V1 decisions** for each exact way/node/segment/fraction clip, midpoint, model and one-civilian scope above, contingent on current source/physical/dynamic admission. No whole-way, crossing, connector, storefront, experimental co-occupancy, vehicle/police/faction access or territory ownership follows. Every preparation record retains `ownerDecision=null`, `ownerAccessApproved=false`, `runtimeEligible=false` and `connectorApproved=false`.

### Physical and dynamic evidence

[physical.json](validation/phase-4b-stage3e/physical.json) comes from the actual unchanged game in an isolated **actor-free** QA document. npcPilot is absent; the scheduler is disabled with zero registered/active/reserved/pending slots and zero preparation/update calls. Player/actor snapshots and outer browser storage are unchanged; local/session storage are isolated in memory. No model, controller, body or NPC is created for this task.

Each candidate passes both **0.6 m-radius /0.615 m contact** and **0.955 m buffered** sweeps, height **1.85 m**:

- **135 endpoint-inclusive centers/profile**, maximum spacing **0.149254 m**.
- Sixteen rim samples plus center: **2,295 support probes/profile**, **9,180 total** across both routes/four sweeps.
- Continuous support **Y0.06**, zero unsupported samples, step discontinuities, wall/furniture contacts, low-headroom samples or bidirectional wall-resolution corrections.
- Both endpoint turn disks supported and clear; no turnaround beyond the source clip.
- Loaded chunks, ready surfaces, floor data, mapped groups and mapped collision indexes present for both exact cells.
- **Zero local colliders** intersect the expanded local probe bounds at both sites. This is explicitly reported, not treated as an absent-index pass; map footprints and actual collider-index readiness are checked independently. This does not certify unmodeled future clutter.
- Midpoint static and dynamic snapshots pass. Player is on a different level, horizontally **1,127.021 m /522.950 m** away respectively; no nearby actor is found. **No live B1/D2 or new peer exists in these probes.** Pairwise source routes and their buffers do not overlap, but live player/peer clearance and pending reservations must be repeated before any future spawn and exposure.

These are sampled current collision/geometry findings, not a permanent terrain/height guarantee. Streaming loss, new doors/actors/placements, source changes or future geometry revisions must hold activation. No road crossing, entrance connection, tunnel or bridge is proposed.

### Existing models and animation compatibility

B3 proposes **civ_m2**; D3 proposes **civ_m1**, using the existing GLBs, native proportions, retargeter and embedded CMU walk/idle assets. Reusing models does not authorize duplication of persistent named character state. New temporary instances would need distinct slot-owned state; honor existing deletion/unavailability without restoring saved characters.

[model-compatibility.json](validation/phase-4b-stage3e/model-compatibility.json) verifies current model hashes against approved records and source-matched Stage 3D live rig/gait evidence. Both models walked with visible rigs/enabled bodies, valid skinned bounds and existing clips at the identical production source hash. Independently measured stride ratios: civ_m1 **0.7493731317799953**, civ_m2 **0.823395038675875**. Recorded maximum warm visible radii **0.545 /0.619 m** and tops **1.502 /1.643 m** fit the verified envelopes. This is **historical compatible-asset evidence**, not a new activation or a guarantee about every future blend pose. Require per-instance cadence, invisible idle warmup, current actual skinned bounds and final clearance before any new actor exposure.

## 3. Four-slot scheduler and collision design — not implemented

Proposed total is exactly **B1+B3 Brickell, D2+D3 Downtown**. Keep production at cap2 until separately approved. Geographic labels below are per-slot scheduling metadata, not faction ownership or neighborhood boundary modifications.

Future design:

1. Hard **global cap4**, **Brickell2 /Downtown2**, **one per exact route**. Count unique generation-owned occupied slots: pending source/model jobs, reserved spawns, hidden warm rigs, visible actors and streamed-held actors. Do not double-count a lease and its own warming rig; do not omit cancelled but unsettled producers. A stale generation cannot reserve a second instance.
2. Retain one shared RAF driver. Full current safety/animation on rendered callbacks and the existing maximum **20 Hz motor**, with no probe reduction or new distance-tier throttling. Activation stays 80 m/8 m vertically by default; no citywide mode. Actor-only distances do not substitute for the actual player's eligibility checks.
3. Keep globally serialized admission/token ownership, generation invalidation, pending-space reservation and safe timeout settlement. Existing fetch/source/model paths remain bounded as far as cancellation permits; a non-preemptible continuation retains its lease until settled. Never free a still-capable producer merely to make a later actor appear faster.
4. Preserve B1/D2 exact records/hashes/routes/spawns/model-specific behavior. Add independent new records only after their own explicit grants. Current registry-version/globalMax checks, scheduler registration cap and hard-coded spec list must be reviewed together; a cap edit alone fails admission and is not an implementation.
5. Current `D2=spec.id==='D2'` controls circular buffer, invisible warmup and bounds re-exposure behavior. New civ_m2 B3 must not accidentally inherit B1's branch because of its ID. Propose **explicit reviewed per-new-slot body/warmup profiles**, keeping existing B1/D2 branches byte-equivalent. Apply the tested conservative circular profile and invisible warmup to new slots; do not globally change B1 or reclassify D2.
6. Each route needs exact source/node/tag/GPS/fraction/model/cell proof and full physical re-admission per activation. Shared immutable raw-byte verification may be keyed by exact source hash, but route policy/record proof remains separate. Current one-shot per-route worker can remain for the first implementation; sharing/brokering it is a different measured optimization, not a prerequisite to bypass proof.
7. Keep self-only exclusion in production; foreign registered bodies remain in current static and dynamic checks. Preserve player exclusion, active peer/reservation checks and stable 0.8 s clear hysteresis. No experimental static-peer exclusion, directional priority/retreat code or passing maneuver transfers automatically.
8. The proposed routes are disjoint. Unexpected overlap uses conservative braking/hold, never pushing, sidestepping, teleporting, enlarging routes or moving the player. Before new-slot safety acceptance, separately review swept peer clearance/reservation tests including newly warming/hidden bodies and head-on/following blockers. Adding directional yielding or reverse retreat to existing production actors is a separately approved behavior change. Deadlock must hold safely when no approved resolution exists.
9. If required streamed geometry is unavailable, hold movement; hide and disable only the owned body where existing safety behavior requires it; recheck body bounds/support/static/dynamic space before exposure. Hidden/held instances still consume the population budget until clean. Do not dispose world geometry or change surface-cache ownership to retain actors.
10. Each slot owns its driver geometry, cloned instance materials, mixer/actions, cloned skeleton/bone textures and passive body. Model base geometry/textures and CMU animation data remain shared. Cleanup removes owned references once, cancels sources, stops/uncaches its mixer and disposes only exclusive sets. Every teardown/revisit must leave zero orphan bodies/roots/leases and preserve shared templates/assets/interiors.

### Minimum future expansion patch, separate from Candidate 1

Only after approval: update scheduler/per-area/per-route cap accounting; add B3/D3 specs and separate registry records/hashes; adapt registry cap validation without modifying the existing B1/D2 leaf records; add explicit new-slot collision/warmup metadata; extend targeted admission/cancellation/ownership tests. Source-worker API can already check adjacent nodes, optional segment index, fractions, midpoint and hashes; do not replace it or rebuild navigation. Any required peer sweep/yield adaptation must have its own reviewed behavior tests. None is implemented here.

## 4. Performance acceptance plan

Do not transfer Stage 3D's measured 62.6% collection gain into a production estimate. Candidate 1 is a no-op here; no production before/after optimization benchmark is claimed or needed to prove a nonexistent patch.

### Matched protocols and genuine active counts

For each separately approved runtime change, pin a baseline commit and candidate commit. Use **fresh documents**, one game/world per document, same Chromium/browser/hardware, 1280×720/DPR1/FX1, fixed graphics, camera/FOV, hour/weather and identical preloaded world cells, sources, saves-isolation and warmup. Alternate baseline/candidate order; **at least three pairs for each 0/1/2/3/4 actual-active condition**. Preserve every failure/outlier and the exact selected slot/model combination. Include civ_m1 and civ_m2 solo controls and same-model instance combinations rather than assuming equal model cost.

Instrument actual visible roots, enabled bodies, admitted generation, simulation ticks, displacement and current animation per actor, every frame. Also record active-but-offscreen/hidden/held, registered, reserved and pending counts separately. For walking windows require real movement for every claimed walking actor; for stop/yield workloads require actual active simulation. A 4-slot registry with one actor is a **one-active result**.

**Eligibility blocker:** B1/D2 remain 1,162 m apart; B1/B3 overlap activation areas, D2/D3 do not. With a single actual player and unchanged 80 m spawn-centered eligibility, natural gameplay can exercise **0, 1 or 2 nearby actors**, not 3/4. Do not enlarge production activation, relocate routes/player or use encounter permission to fake the missing counts.

Proposed test tracks:

- **Production fidelity:** normal player traversal, baseline B1/D2 and subsequently approved new pockets. Matched zero/solo/B1+B3 local controls; normal Downtown lifecycle separately; record actual counts. Test player-front/side/rear blocking, doors/stores, police/helicopter coexistence and three leave/return cycles per slot.
- **Multi-area 3/4-active CPU/lifecycle QA — separately approved fixture required:** save-isolated document at exact independently approved route coordinates, production pilot disabled inside the fixture, one shared driver and a separately reviewed bounded eligibility adapter allowing at most the chosen approved slots concurrently. Admit every source/physical/dynamic gate; pin/check required cells without changing production cache ownership. Keep the real player fixed and clearance authoritative. No route, spawn, graphics or production eligibility change. No fixture is implemented/authorized by this preparation.
- **Rendering honesty:** fixed normal street camera for each area, same loaded cells and view in every paired condition. Report genuinely simulated count and separately visible/in-frustum rigs. With the existing 600 m camera far plane and widely separated routes, this cannot certify four simultaneously visible pedestrians. Do not change far plane, zoom, quality or actor positions to claim that result. Four-active multi-area CPU evidence is not four-nearby rendered-population acceptance; local four-visible testing would require a new separately approved encounter surface/co-occupancy design.

If the fixture is not authorized, **hold the 3/4-active rows as unmeasured**, rather than using registered slots, summing solo timings or extending current grants. This is an explicit acceptance dependency, not a missing implementation to silently fill.

### Required measurements and gates

Record per-frame p50/p95/p99/max, >25 ms missed-refresh proxy and CPU-over-16.7 ms frequency, complete population callback and shared exclusive scheduling overhead, per-actor logic/motor/awareness/animation, broad collection and identity allocation counters if applicable, static narrow phase, support, headroom, dynamic/reservation and swept query CPU/call counts. Aggregate disjoint CPU scopes per frame before computing percentiles; do not sum nested percentiles or CPU+overlapping GPU times.

Record native render CPU/submission/skeleton work, asynchronous GPU queries where supported, draw calls, triangles, geometries, textures/programs, compilation/load/stream events, long tasks, recorder overhead and GC only when actually exposed. Separate cold admission/load/compilation from warmed idle/moving/braking/yielding windows. Retain a lower-detail control series to diagnose instrumentation overhead; do not skip safety checks to obtain a passing number.

Measure construction, load/admission wall latency, cancellation settlement and cleanup separately. Attribute private driver/material/skeleton/bone-texture buffers with alias deduplication; shared GLB geometry/textures and source-worker peaks are separate. Stage 3D per-instance ownership is planning evidence only: civ_m1 31 driver geometries/18 materials/11 skeletons, civ_m2 31/17/10; **do not multiply these or single-actor p95 into a four-actor frame forecast**. Heap estimates include world/context/GC noise.

Run three complete activation/teardown/revisit cycles per slot, stream-loss/recovery, rapid cancellation/timeout, source mismatch for one route without affecting others, replaced-body exclusion checks and default-off/legacy exclusion. Then a **minimum 30-minute controlled session**, alternating idle/moving/blocking and cross-area visits. Sample heap/private ownership/renderer/loaded cells every 30 s; distinguish first-visit shared-cache growth from persistent generation/resource leaks. No forced global GC/disposal or save reset. End with zero owned actors/bodies/jobs and intact shared world assets.

Safety acceptance is strict: zero source/access bypass, unsupported samples, penetrations, stale/duplicate generations, lost resources or persistent writes. Performance must show matched measurements with exact active counts and no unexplained repeated-cycle owned-resource growth. Proposed numeric CPU/private-memory/frame guards from earlier plans and the independent **PERF-2B 5% hold remain unapproved**. Owner must choose numeric acceptance targets after the measurement context is reviewed; do not declare them passed from Stage 3D or this preparation.

## 5. Explicit remaining blockers and approvals

1. Acknowledge **Candidate 1 needs no production patch**. Any new static-peer exclusion or other lookup optimization requires a new diagnosis/scope; current experimental semantics are not production-equivalent.
2. Approve or reject **each exact B3/D3 clipped route and absent-access interpretation separately**. No new access is granted in this document. Source geometry, physical pass and model compatibility do not replace owner decisions.
3. Separately approve implementation scope: new temporary slot/model/profile identities, global4/area2/route1 cap coordination, registry/spec changes, new-slot warmup and peer-safety tests. B1/D2 remain protected.
4. Repeat complete source/current geometry/dynamic/visible-bounds checks during actual activation, including player/peer reservations. Preparation snapshots are insufficient for future spawn admission.
5. Resolve measurement authorization for genuine 3/4-active conditions. Current eligibility cannot produce them, and four-nearby visual performance cannot be certified by geographically separated actors. No experimental encounter grant is promoted to production.
6. Retain boutique/robotics road-margin holds, failed electronics, all connectors, access/navigation/vertical/water-datum/territory/migration/no-fit/interior-lighting restrictions and existing PERF-01–03/PERF-2B holds. No later phase or citywide acceptance follows.

Suggested implementation order, **subject to separate approval**: accept the no-op integration finding; review route grants; implement/test cap/profile/lifecycle infrastructure with existing B1/D2 still pinned; admit one new slot at a time with independent gates; run the separately authorized actual-count comparisons; approve or hold the fourth slot based on evidence. Do not enable citywide NPCS_ENABLED or VEHICLES_ENABLED at any step.

## 6. Preparation evidence, regression results and rollback

New files are actor-free tools only: `tools/navigation/prepare_stage3e.py`, `test-stage3e-review.cjs`, `validate_stage3e.py`, `serve_stage3e.py`, `tools/qa-stage3e-preparation.html`, this report and `docs/validation/phase-4b-stage3e/`. They are not imported by production. Existing probes are reused unchanged. No live controller, admission, cap or population fixture is added.

Reproduce: run `../work/geo-env/bin/python tools/navigation/prepare_stage3e.py`, `node tools/navigation/test-stage3e-review.cjs`, then `python3 tools/navigation/serve_stage3e.py` and open `/tools/qa-stage3e-preparation.html` at loopback port8005. Click the actor-free inspection button, then run `../work/geo-env/bin/python tools/navigation/validate_stage3e.py`. The validator checks exact raw nodes/tags/GPS/projection/fractions/hashes, both full buffered map envelopes, all sampled physical results, readiness/turn/spawn snapshots, zero activation, unchanged storage/player state, model source identity and protected runtime bytes.

Regression results: **23/23 geographic checks PASS**; all ten focused source/review/probe/model-normalization/scheduler/peer/player/source-worker/exact-admission/Stage 3D equivalence checks PASS. See [geographic.log](validation/phase-4b-stage3e/geographic.log), [tests.json](validation/phase-4b-stage3e/tests.json) and [validation-summary.json](validation/phase-4b-stage3e/validation-summary.json). Protected runtime, registry, source worker, geography/models/creator and architecture sources remain unchanged. No performance run or new NPC activation is claimed.

Preparation checkpoint: the Git commit containing this report (parent **31929fb**). Revert that preparation commit to remove only documentation/QA tools. Production stays **3e7c7c4**, experimental lookup stays **2b30117**. Existing `?layout=geographic&npcPilot=on` enables only accepted B1/D2; absent/off and legacy remain inert. `surfaceCache=off`, `facadePilot=off`, `storeSignLayer=off` and normal saved data remain untouched.

For a future authorized runtime change, use its own isolated commit and explicit URL rollback/new-document control, preserve B1/D2 record hashes and protected source comparisons, and revert that commit on any safety/candidate-set failure. No rollback requires resetting saves or changing source provenance.

**STOP: no production optimization, route grants, additional NPCs or population expansion is implemented.**
