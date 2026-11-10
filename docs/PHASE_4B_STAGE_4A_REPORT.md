# Phase 4B Stage 4A — controlled third civilian

**Complete — scoped functional checks pass; performance costs and existing acceptance holds are retained.** B3 implementation is limited to the approved production geographic pilot. D3 access approval is recorded separately and does not activate a D3 actor.

## Protected baseline and scope

Production baseline **3e7c7c4**; accepted experimental optimization **2b30117**; preparation **af93033**. Implementation commit: **c35eec8**. Report/evidence commit is separate.

No experimental peer-body snapshot/exclusion, passing, directional yielding or retreat logic transfers to production. The original `boxes()` and dynamic peer predicates remain exact. All original roads, coastlines, floors, buildings, stores, character assets, police, vehicles, factions, helicopter, missions, camera/player controls and saves remain unchanged. NPCS_ENABLED=false and VEHICLES_ENABLED=false remain exact.

Normal activation remains `?layout=geographic&npcPilot=on`, default-off, 80 m horizontal/8 m vertical around each original spawn. Legacy stays inert. Maximum registered/occupied production routes: **three globally, Brickell two / Downtown one, one per route**. This is a three-slot cap, not a claim that all three can naturally be active together across the separated neighborhoods.

## Exact implementation

- `config/pedestrian-admissions.json`: globalMaxNPCs 2→3; adds **B3 only**. Original complete B1/D2 JSON leaf text, including order, whitespace and number spellings, is byte-identical to 3e7c7c4. Existing leaf hashes/routes/spawns/models/source tags are unchanged.
- `config/pedestrian-owner-decisions.json`: **D3 decision-only** with exact approved nodes/tags/GPS/fractions/clip/model/midpoint and source hashes, ownerAccessApproved=true, actorActivationApproved=false, runtimeEligible=false. Production does not import this file; D3 is absent from specs, active registry, scheduler, workers and rig ownership.
- `tools/geographic-npc-pilot.js`, `createGeographicPopulationScheduler()`: CAP3; explicit area limits Brickell2/Downtown1 and per-route duplicate rejection. Production registers every approved spec with its area. Generic isolated QA scheduler users may omit an area, but all production registrations supply one. The registration cap bounds active, warming, hidden, pending and cancelled-but-unsettled generations; the same slot cannot start a new producer while its lease is outstanding. Serial admission, timeout settlement, reservations, one frame driver and existing update frequency remain unchanged. Statistics add per-area counts; this is not a new controller loop.
- `createGeographicPedestrian()`: explicit B3 `bodyProfile='circular-buffer-v1'` and `invisibleIdleWarmup=true`. `CONSERVATIVE` selects the circular buffer; `WARM` selects detached/invisible idle warming and checked streamed re-exposure. Existing D2 retains those same behaviors; B1 retains its original square buffered profile and animation behavior. B3 does not depend on a D2-specific ID test to obtain its profile.
- `prepare()`: registry cap validation becomes three. B3 independently uses the original source worker and full standard/buffered route admission, final current colliders/support, player/peer/reservations and visible skinned-bound checks. No collider snapshot or source-proof shortcut is introduced.
- Production specs/IIFE: adds one exact B3 record/hash, same shared scheduler/peers/20 Hz motor; D2 and B1 specs retain their original data.
- `index.html`: embeds the identical reviewed pilot bundle. Reversing the enumerated [patches](../tools/population-stage4a/patches.json) reconstructs the complete baseline pilot and complete 3e7c7c4 index byte-for-byte. No outside-pilot runtime edit is permitted by the new preservation test.

Source/provenance hashes: [source-hashes.json](validation/phase-4b-stage4a/source-hashes.json) records all full SHA-256 values for runtime, registry, worker, raw OSM, geographic runtime, floor/density cell and model. Key current values:

- `index.html`: `dd24c1361f9b66a9e125d0e2ef2abfbabdba66857a2fd6fe57e07d1992f494b8`.
- `tools/geographic-npc-pilot.js`: `26744c71a9a49652a0c997da8bd386b05462c9e39450964734bae61e2caca4b7`.
- B3 leaf admission digest: `b0766bc87eca1770ae4049d1d630cd0b8c9dafa35366769756ab46e2ebb1cde0`.
- Existing civ_m2 GLB: `ce87009eea122b0e5cbdd066623e6737f483098b9be929a97a5dc2f9f2a22e37`.

The independent Python validator verifies exact original adjacent nodes/tags/GPS/projection/fractions, expected hashes and buffered land/road/water envelopes for both approved decisions. No OSM tag, source provenance or geographic data is rewritten.

### Exact B3 approval and independent admission

PUBLIC_SIDEWALK_LOCAL_V1, **w1037135313 / segment13 / nodes 9554238658 → 9554238636**, fractions **0.24759528995727179 → 0.7524047100427282**. Original tags remain `{"footway":"sidewalk","highway":"footway"}`; absent access metadata is not rewritten.

A **(2601.672884924607, 465.5054323146596)** → B **(2581.6897192736105, 466.32585328272756)**. Midpoint **(2591.6813020991085, Y0.06, 465.91564279869357)**. Existing **civ_m2**, 20 m, cell **10_1.json**, one out-and-back pedestrian. No connector, crossing, lateral adjustment or whole-way access.

D3's separate access-only decision retains **w1077290116 / segment10 / nodes 9877780662 → 9877780663**, fractions **0.38686827042971983 → 0.6131317295702802**, civ_m1, midpoint **(2713.3232512584073, Y0.06, −853.2137669628538)** and its exact prepared A/B clip. No D3 actor is constructed or loaded. Reuse of civ_m1 by existing B1 is not a D3 activation.

## Functional validation

**PASS: eight isolated functional documents, plus focused controller/source/ownership regressions.** [Functional raw evidence](validation/phase-4b-stage4a/functional/) and [independent validation](validation/phase-4b-stage4a/validation-summary.json) retain actual counts and source hashes.

- **Real Brickell pair:** B1 civ_m1 + B3 civ_m2 simultaneously visible with two enabled bodies under the unchanged natural activation rule; three registered slots, D2 outside its area, D3 absent. Both complete **B→A→B**.
- B3 independently verifies **66,524,399 source bytes**, completes **135 standard +135 buffered samples**, maximum spacing **0.149254 m**, zero admission contacts/unsupported samples, supported spawn Y0.06 and clear final dynamic admission. Construction in this functional run **1.5 ms**, invisible warmup **230.6 ms**, admission **1,653.8 ms**. Warm visible skinned radius **0.619480 m**, min/max X approximately −0.542655…0.542668 m, top **1.642880 m**, 20,167 sampled vertices, all bounds valid. Per-instance native stride ratio **0.823395038675875**; existing B1 ratio **0.7493731317799953** remains unchanged.
- **Front/side/rear for both:** six actual input approaches brake/hold safely, then resume after clearance. Minimum sampled player-to-visual-root separation **1.275 m** overall (B1 side **1.280 m**). One actor/body per route throughout; each blocked sample ends at zero speed. No player displacement by NPC code, route departure, oscillating creation or forced passing.
- Both Brickell actors hide/disable their own bodies on missing readiness and safely re-expose after recovery. Each completes **three leave/return cycles** with zero owned roots/bodies/private resources after every cleanup, exactly two on return and no pending admission leak.
- **D2 separately:** original civ_m2 source/bounds/warmup/normal walking, streaming hold/recovery and three cleanup/revisit cycles pass in Downtown.
- **B3 source denial:** actual source-worker hash mismatch rejects B3, while B1 stays live; no B3 rig/body is exposed.
- **Cancellation/timeout:** a real B3 pending admission retains its reservation and global producer token until settlement; generation cancellation prevents stale spawning. The accelerated QA timeout leaves B1 live and B3 denied. Production timeout is unchanged.
- **Default-off and legacy:** zero registered/active actors, workers/producer activity or population frame driver; no D3 registration.
- **Cross-area shared model:** B1+B3 cleanup → D2 activation → cleanup → B1+B3 return uses the **same civ_m2 base object**. Event listeners on **30 shared geometry/material/texture resources** observe **zero disposals**; all slot-owned resources clean up. This is test staging between approved pockets, not approval of a connecting walking route.
- All browser documents preserve outer browser storage. No persistent NPC/player state is created or migrated.

![Simultaneous production Brickell civilians](validation/phase-4b-stage4a/brickell-two-active.jpg)

The functional browser harness uses the actual production controller/specs/registry in save-isolated documents. All three current production slots remain registered when enabled; B1/B3 are naturally co-eligible in Brickell, while D2 is outside its original radius. No encounter fixture, synthetic route eligibility, new model or automatic fallback is used. Test-only player staging and actual movement-key input exercise the existing controls; production player code is untouched.

B3 source proof preserves the raw OSM tags/node/GPS/fraction identity, expected model/floor/density/raw-world hashes and original projection. Complete source-backed standard and 0.955 m buffered probes run at each activation, then the existing hidden idle warmup and current bounds/clearance gate precede visible exposure. Final spawn permission is never taken from the old preparation snapshot.

Three leave/return cycles verify source/instance lifecycle and full re-admission without duplicate roots/bodies. The streamed-surface test injects an unavailable readiness flag in the isolated document and restores it; it does not claim an actual cache eviction. The cancellation test holds a resolved registry response behind a test barrier, invalidates the real producer generation and releases it later. The timeout test accelerates only the real B3 admission timer in QA; the production 90 s timer and settlement behavior are unchanged. Source mismatch changes only the B3 message sent to the existing worker, demonstrating denial rather than bypass.

### QA reproducibility findings

An initial run stopped before admission because QA player staging incorrectly required the sidewalk's exact Y0.06. Native adjacent road/support elevations can differ; the test now accepts existing supported street-level staging (within −0.01…0.31 m) while NPC floor checks stay unchanged. A later side approach hit existing geometry before reaching B1's path; minimum separation remained safe and B1 correctly continued. The side input was restaged on the open side, without moving any route or weakening the stopping/separation test. Both rejected/inconclusive attempts are retained under `preflight/`.

The geographic map preservation test initially failed its old exact-pilot allowlist after the approved runtime change. `tools/navigation/pilot-preservation.cjs` now recognizes **the exact accepted 3e7c7c4 bundle** as well as existing named baselines/current. Unknown edits still fail. No map/geography behavior was changed to satisfy the test. The initial 22/23 log is retained; final checks are recorded below.

## Matched native-gameplay performance

**Thirty matched fresh documents /14,699 raw frames pass independent validation.** All recorded active actors have visible roots, enabled bodies, advancing motor ticks (at least150/10 s) and actual route-distance movement. Every recorded standard physical call retains its nine support probes; dynamic queries remain present; peer lookup count is zero. Disjoint per-frame timing accounting passes.

Browser reports Chromium **157**, ANGLE Metal **Apple M1 Pro**, 8 hardware threads, deviceMemory16 GiB. Core matched world state, player staging, 1280×720/DPR1/FX1 and common QA source hashes are validated separately for Brickell and Downtown. Broader hidden-world geometry/texture/program residency varies across native asynchronous loading; renderer/heap causal acceptance remains limited by that variation.

Below, CPU values are **median of three per-run means**, milliseconds per frame. Frame p95 lists **all three repetitions**. Complete p50/p95/p99/max, per-actor CPU, query counts, GPU timing and renderer/heap ranges are retained in [analysis.json](validation/phase-4b-stage4a/analysis.json), [summary.json](validation/phase-4b-stage4a/summary.json), [pairs.json](validation/phase-4b-stage4a/pairs.json), [raw documents](validation/phase-4b-stage4a/performance/) and [per-frame CSV](validation/phase-4b-stage4a/frames.csv.gz).

**Zero actors, actual 0→0 actors:** population 0.011 → 0.011; broad collision 0.000 → 0.000; collision/support union 0.000 → 0.000; native render 9.755 → 9.356; complete RAF work 20.357 → 19.052; GPU 9.381 → 9.117. Frame p95 **[33.7, 33.3, 33.5] → [33.4, 33.3, 33.4] ms**.

**B1 alone, actual 1→1 actors:** population 1.365 → 1.288; broad collision 0.793 → 0.724; collision/support union 1.213 → 1.148; native render 10.339 → 10.024; complete RAF work 21.327 → 20.936; GPU 9.629 → 9.539. Frame p95 **[33.7, 33.4, 33.7] → [33.4, 33.6, 33.5] ms**.

**B3 addition, actual 0→1 actors:** population 0.010 → 1.175; broad collision 0.000 → 0.635; collision/support union 0.000 → 1.034; native render 9.868 → 10.092; complete RAF work 19.154 → 19.843; GPU 9.316 → 9.343. Frame p95 **[33.4, 33.5, 33.4] → [33.4, 33.4, 33.4] ms**.

**B1+B3 addition, actual 1→2 actors:** population 1.372 → 2.324; broad collision 0.772 → 1.346; collision/support union 1.210 → 2.102; native render 10.615 → 10.464; complete RAF work 20.871 → 22.685; GPU 9.329 → 9.624. Frame p95 **[33.6, 33.6, 33.5] → [33.5, 33.4, 33.5] ms**.

**D2 separately, actual 1→1 actors:** population 0.964 → 1.011; broad collision 0.548 → 0.588; collision/support union 0.813 → 0.858; native render 9.089 → 9.735; complete RAF work 18.679 → 19.384; GPU 9.380 → 9.651. Frame p95 **[33.3, 33.4, 33.4] → [33.4, 33.4, 33.4] ms**.

For the real pair, median population callback rises **1.372→2.324 ms/frame** (+0.952 ms); collision/support **1.210→2.102** (+0.892 ms), while complete measured RAF work rises **20.871→22.685** (+1.814 ms). These are measured additions under this normal-gameplay workload, not Stage3D speedup estimates. The three new two-active windows each include real walking by both actors.

Pair median-run p50 **16.7→16.8 ms**, p95 **33.6→33.5 ms**, p99 **34.2→34.2 ms**. Despite similar p95, the >25 ms missed-refresh proxy **increases from median28.36% to39.12%** (baseline runs21.59/32.96/28.36%; candidate37.76/39.12/39.44%). This is a material added workload, not a smooth-60-fps acceptance. Zero-actor native gameplay already has p95 approximately33.5 ms. Same-count B1/D2 refresh p95 remains near that existing floor, with native world/render/GPU variance; no strict no-regression claim follows.

Population-specific support and animation components are available per actor in the analysis. Global `CPU.support`/`CPU.animation` also include native world/player/other-model work; they are not mislabeled as all pilot cost. GPU samples are asynchronous and disjoint-checked; no forced synchronization or quality reduction is used.

![Native gameplay costs and actual active counts](validation/phase-4b-stage4a/performance.svg)

The full native game is running here. Stage3D's isolated paused-world encounter timings are **not directly comparable** and do not establish a production optimization. Numeric release/5% budgets and earlier global performance holds remain open.

Thirty fresh documents form three repeated comparisons for five requested conditions. The second repeat reverses before/after order. Baseline is the exact 3e7c7c4 runtime and registry; candidate is the source-hashed current runtime. Both receive identical reversible timing/counter wrappers and QA controls.

For solo/zero controls, an isolated admission-suppression mask may hold unwanted approved slots. Every original registration and original 80 m/8 m eligibility calculation still executes. The mask can only deny admission, never force a spawn, widen eligibility, skip a physical/source gate or register an unapproved actor. The pair functional tests run without that mask.

Actual baseline→candidate counts are **zero 0→0, B1 1→1, B3 0→1, pair 1→2, D2 1→1**. B3 and pair comparisons are population increments, not same-count optimizations; baseline B3 does not exist and is never fabricated. The candidate retains registered B1/D2/B3, with actual active/visible counts recorded separately.

Normal native world/game update, player, police, environmental and render callbacks remain running during the timed window. The isolated benchmark fixes the view and rain/hour13 and freezes adaptive scaling at the existing initial quality to keep visual settings matched; it never lowers DPR/FX/shadows or modifies production graphics. After actual admission/visibility, three seconds of warmup precede ten seconds of native gameplay, including natural walking, stopping, idle and turns. Source/model/room warmup and construction are outside that steady window and reported separately. Actors must have advancing simulation ticks and actual route-distance movement, not merely registered slots.

The shared Stage 3C instrumentation is adapted only for B1/B3/D2 attribution. Complete callback CPU, native render/submission, animation/skeleton, broad collection, support, physical/static/headroom and dynamic peer queries retain all original calls/returns. Collision/support totals sum disjoint broad+physical+dynamic per-frame roots; support/static already live inside physical and are not added twice. No nested percentiles are summed. CPU and asynchronous GPU times overlap and are not summed.

Timing instrumentation, fixed camera and admission masks are QA-only derivations; both directions restore exactly to their original source. Complete RAF CPU covers the instrumented game/population callbacks, not every browser task. Long-task/GC/GPU availability and recording overhead are included in raw metadata.

## Ownership, cleanup and resource measurements

All eight functional documents and all30 profiling documents finish with **zero owned pilot roots, bodies, pending jobs, reservations and private resource lists**. The functional pair and D2 each pass three cleanup/revisit cycles. Cross-area resource watchers directly confirm no shared-model disposal and stable base identity.

Steady pair private ownership is unchanged per model:

- B1: **54,552 driver-buffer bytes**, 18 instance materials, 11 skeletons and approximately45,056 unique skeleton CPU-buffer bytes after GPU bone-texture creation.
- B3: **54,552 driver-buffer bytes**, 17 instance materials, 10 skeletons and approximately40,960 unique skeleton CPU-buffer bytes after upload. A just-exposed return snapshot can still have33,280 raw bone-matrix bytes and zero bone textures before its first GPU draw; this is native lazy upload, not missing ownership.

Across the three matched pair candidate runs: B1/B3 construction **1.5–2.3 ms/instance**, B3 warmup **324.8–333.2 ms**, B3 admission **1,723.4–1,918.7 ms**; global cleanup p95 per document **0.3–2.4 ms**. Solo B3 construction **2.0–3.1 ms**, warmup **249.2–325.8 ms**, admission **1,677.9–2,875.9 ms**. D2 admission **2,313.2–5,410.7 ms**, showing native cold loading/streaming variance. These values exclude neither the required source proofs nor the full physical sweeps, and are not a claim to pass an approved admission/cleanup budget.

The pair candidate's fixed view records **2,000 draw calls /431,571 triangles** at each before-window snapshot. Solo B3 records **1,989 /393,295**; D2 **1,682 /338,280** in its different view. Complete ranges for every frame, variant and condition are retained, not summed across views.

Retained native resources are not identical across fresh native-world documents: pair candidate before-window geometry counts **3,122–3,778**, textures **320–428**, programs **61–67**, although that fixed visible view's draw calls/triangles match. Its post-cleanup geometry counts **3,126–3,784**, textures **299–407**, programs **56–67** also reflect the test's leave/stream location. These are world/model/cache residency, not private actor counts. In the longer functional pair traversal, first visits add retained geographic resources (initial3,781 geometries, first cleanup5,119); later cleanup counts **5,116 /5,117**, programs85, with private lists empty. No shared/world resource is disposed to force a smaller total.

Pair candidate heap estimates before timing are **1,266.45 /1,325.91 /1,271.75 MiB**, post-cleanup **1,269.39 /1,308.73 /1,289.90 MiB**. D2's cold second run reaches approximately**1,796.96 MiB** before timing and1,703.50 MiB after cleanup. These estimates include world/cache/context/GC state and do not isolate per-actor heap. The browser exposes no GC PerformanceObserver entry; empty GC records are not evidence of no collection or pause.

See [resource-summary.json](validation/phase-4b-stage4a/resource-summary.json). Private cleanup and source/model identity pass; asynchronous hidden-resource retention, cross-context memory and native rendering variance remain limitations for formal performance acceptance.

Production cleanup remains the original exclusive-resource implementation. Each instance owns its driver geometry/material sets, cloned materials/skeletons/bone textures, mixer/actions and passive body; imported model geometry/textures, architectural templates, shared animation data and collision indexes are not globally disposed. No world/cache ownership change is introduced.

Heap figures are browser estimates covering world/cache/context/GC state. A reusable model becoming resident is not an orphaned actor or proof of a private leak. This short scoped pilot does not close long-session, streaming, GPU/GC or citywide memory dependencies.

## Regression results and limitations

**23/23 geographic checks PASS**, including final navigation-map preservation. Ten protected store, sign, facade, collision, geographic cache, police, war-response, helicopter and Skydeck suites PASS. Affected motor/player-awareness/peer/source-worker/scheduler/admission/preservation tests PASS; the new B3 tests include pending reservation clearance, buffered contacts, missing support/headroom/stream denial, exact original leaf bytes, complete baseline-source restoration and source denial isolated to B3.

Evidence: [geographic.log](validation/phase-4b-stage4a/geographic.log), [controller-tests.json](validation/phase-4b-stage4a/controller-tests.json), [protected-system-tests.json](validation/phase-4b-stage4a/protected-system-tests.json), [source hashes](validation/phase-4b-stage4a/source-hashes.json), [validation summary](validation/phase-4b-stage4a/validation-summary.json).

**Scoped functional implementation complete.** B3 passes current admission and remains opt-in. The documented added frame workload and native-world variance prevent any citywide/performance-budget acceptance claim. No further optimization is implemented to mask those measurements.

- D3 actor activation remains **HELD** despite the separate exact access decision. No fourth slot or citywide activation follows.
- Natural geographic co-activation is only B1+B3; D2 is measured separately. No claim of three simultaneous active actors or four-person scalability.
- Original conservative peer blocking can hold safely; no passing or retreat behavior is introduced. The disjoint routes do not constitute a new head-on encounter grant.
- Preparation and runtime sweeps certify the current sampled collision representation, not future street clutter or surveyed terrain/bridge headroom.
- Existing access/navigation/vertical/territory/migration/no-fit/interior-lighting dependencies and PERF-01–03/PERF-2B remain open. No strict global 5% guard or release budget is waived.
- The old Stage 3C/3D tools retain historical production byte pins and must be reproduced at their protected baseline; their runtime files are unchanged. Current Stage4A preservation and regressions explicitly validate the authorized delta instead of silently weakening those historical snapshots.

## Reproduction, commit and rollback

Run `node tools/population-stage4a/test.cjs`, `../work/geo-env/bin/python tools/population-stage4a/validate_sources.py` and affected navigation tests. `tools/population-stage4a/implement.py` deterministically derives only the approved source/config patch from 3e7c7c4 and verifies old leaf bytes; it is not an automatic runtime migration.

For QA: `python3 tools/population-stage4a/serve.py` exposes loopback **8006**. Use `functional.html?case=pair&auto=1&batch=1` for the seven core functional documents, plus `functional.html?case=transfer&auto=1` for shared-model cross-area ownership. Use `performance.html?case=before-zero-1&auto=1&batch=1` for the thirty matched fresh profiling documents, after `python3 tools/population-stage4a/build_profile.py`. Run analysis/validation only after timed collection finishes. No network service is published.

Implementation **c35eec8**; revert the report/evidence commit and then run `git revert c35eec8` to restore production 3e7c7c4's two-route pilot and original scheduler cap. The exact D3 approval remains in Git history and this report; rollback grants no activation. No save reset or source data rebuild is required. A fresh geographic document with `npcPilot` absent/off is the immediate development rollback; legacy remains available. Existing surfaceCache/facadePilot/storeSignLayer controls remain independent.

**No D3 activation, fourth civilian, further optimization or population expansion is authorized or implemented.**
