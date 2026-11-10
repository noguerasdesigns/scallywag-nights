# Phase 4B Stage 3D — experimental peer-body lookup optimization

**Complete — Candidate 1 accepted for the isolated encounter.** Collision equivalence, functional regressions and matched actual-loop performance pass. Production and population scope remain unchanged.

## Authorized change and protected baseline

Candidate 1 only: capture registered peer-body identities once per synchronous collider collection and compare candidates directly against that local snapshot.

Protected production runtime: **3e7c7c4**. Accepted experimental baseline: **12a6457 + fee0d85**. Frozen diagnostic baseline: **5b02b5c**. Implementation commit: **2b30117**.

No production B1/D2 code, source admissions, flags, model assets, routes, geography, graphics, renderer quality, camera/player controls, police, vehicles, factions, missions or browser saves change. NPCS_ENABLED and VEHICLES_ENABLED remain false.

Exact implementation:

- `tools/encounter/build_adapter.py`: adds a collection-local peer identity snapshot and passes it to the exclusion helper. Regenerates `actor-adapter.js` and `adapter-patches.json`; the protected production factory hash remains pinned.
- `tools/encounter/actor-adapter.js`, `boxes()`: calls `spec.fixture.peerBodies(spec.id)` once at entry. The resulting array is a local variable, never stored on an actor, cached across frames or returned to async admission code. Candidate iteration, self-body test, deduplication, region filtering, output order and collider references remain unchanged.
- `tools/encounter/fixture.js`: `peerBodies()` uses the current route Map to capture every foreign registered body's identity, including null/undefined/hidden/disabled states. `peerBody()` uses strict identity comparisons against the snapshot. It no longer constructs `[...routes]` or calls `.some()` for every candidate.
- All physical, support, headroom, static/dynamic clearance, peer swept checks, motor, native animations, awareness/yielding, retreat, source/stream admission, cancellation and cleanup code is otherwise byte-identical to the accepted experiment.

The snapshot does not hide or remove peer bodies from the world. Active peers and pending reservations remain in the unchanged dynamic and swept guards. Hidden/disabled body identities retain the exact original static-exclusion behavior. Unrelated world objects and doors are never excluded by shape or coordinates.

The correctness invariant is JavaScript run-to-completion: registered body identities cannot change via an asynchronous callback during synchronous `boxes()`. Supported state fields are ordinary game data, not getters that mutate the registry mid-iteration. A new snapshot is obtained on every invocation, including calls before/after async admission yields, replacement, generation cancellation and cleanup.

## Equivalence evidence

**PASS:** 480 strict predicate comparisons, 66 full collector comparisons, 130 fresh snapshots and 30 door/chunk transitions. The getter read-count check falls from 15 reads to one for the tested foreign body, while ordered outputs remain identical. The pre-activation proof passed first; the extended proof and complete-source restoration checks passed again after the live series. See [equivalence.json](validation/phase-4b-stage3d/equivalence.json) and the independently runnable equivalence test.

The actual accepted and optimized collector functions are evaluated against the same object references and source collections. Tests compare ordered candidate identity, retained static references and helper decisions. Coverage includes self bodies; active, hidden, h=0, pending/null/undefined and cleaned peers; replacement; missing/re-registered slots; unrelated and reservation-shaped objects; moving doors; chunk unload/reload; and refresh after a microtask boundary.

The complete actor source is restored exactly to fee0d85 by undoing only the snapshot local/argument edits. Restoring the two helper definitions reconstructs the entire accepted fixture file. All other collision decisions and lifecycle code therefore remain present, rather than being replaced with an approximation.

Focused tests include `tools/encounter-stage3d/equivalence.cjs`, the existing fixture/policy/controller tests and a historical-baseline adjustment in `tools/encounter-profile/test.cjs`. That test now validates Stage 3C's frozen artifacts against their protected commit and independently verifies the approved Stage 3D delta; it does not silently permit arbitrary experimental changes. The original Stage 3C runtime/instrumentation files remain unchanged. Its old rebuilder intentionally expects a baseline checkout; the new comparison builder generates both versions without rewriting historical evidence.

## Live functional regressions

**PASS, all seven fresh functional documents:**

- Head-on: both stop safely; approved stopped retreats succeed and recover at endpoints. Minimum sampled center separation **2.789 m**.
- Following: both walk, leader stops, follower brakes, waits and resumes after clearance. Minimum separation **3.250 m**.
- Denied retreat: rear peer clearance rejects reversal (`swept-peer-clearance`) and recovery remains functional; minimum separation **3.237 m**.
- Missing streamed readiness: actors hold and recover after the strict injected surface fault; minimum separation **5.282 m**.
- Source mismatch: both admissions denied, zero actors.
- Pending cancellation: one real pending admission/reservation is cancelled, no stale spawn; document cap also rejects a second fixture.
- Three complete teardown/recreate cycles: each reaches two visible bodies, then zero roots/bodies/pending jobs and an empty private-resource list.

Policy tests additionally pass ahead/behind/opposing classification, stable hysteresis under jitter and swept/self/vertical guards. Relevant controller tests pass player blocking/clearance, source and physical denials, scheduler cancellation and cleanup. Ten protected store/collision/cache/police/helicopter/Skydeck suites pass. The geographic runner passes **23/23**, preserving protected HTML, geography, models and creator bytes.

Evidence: [functional JSON](validation/phase-4b-stage3d/functional/), [controller tests](validation/phase-4b-stage3d/controller-tests.json), [protected tests](validation/phase-4b-stage3d/protected-system-tests.json), [geographic log](validation/phase-4b-stage3d/geographic.log).

The isolated QA documents retain in-memory local/session storage. Each run verifies the post-bootstrap player XYZ and outer storage snapshots. Maximum two temporary actors, exact approved clip/seeds, independent source proof and complete standard/buffered admission remain mandatory. No saved actor records are created.

Streaming recovery uses the same stricter readiness-fault injection accepted in Stage 3B; it is not a claim of actual tile eviction. Hysteresis/jitter additionally has deterministic policy tests. Complete source/probe/stream guards remain enabled.

## Matched game-loop methodology

**Measured improvement in the actual two-active game loop; retain Candidate 1.** No microbenchmark is used for acceptance. All 30 fresh documents pass independent evidence validation, covering **20,350 raw frames**, valid non-disjoint GPU samples, matched settings, actual visible rigs/bodies/movement and unchanged player/storage snapshots.

Browser: ChatGPT in-app Chromium **157**, ANGLE Metal **Apple M1 Pro**, 8 hardware threads reported, deviceMemory 16 GiB reported. Fixed FOV 56, camera (2828, 8, −753), 35 geographic chunks/35 floor tiles/32 mapped cells, 1280×720 DPR1. Settings and common source hashes are recorded in [validation-summary.json](validation/phase-4b-stage3d/validation-summary.json). Each paired moving window is 3 seconds after acceleration; idle 2 seconds, stopping 3.5 seconds and yielding/stopped 3 seconds. The second repeat reverses baseline/optimized order. All four actor conditions have three independently loaded pairs.

Below, CPU values are the **median of the three per-run means**, milliseconds per rendered frame. Frame p95 lists **all three runs** in repeat order. The full p50/p95/p99/max, every workload and per-frame traces remain in [analysis.json](validation/phase-4b-stage3d/analysis.json), [pairs.json](validation/phase-4b-stage3d/pairs.json), [metric summary](validation/phase-4b-stage3d/metric-summary.txt), [raw JSON](validation/phase-4b-stage3d/performance/) and [CSV](validation/phase-4b-stage3d/frames.csv.gz).

**Zero actors, detailed:** collection 0.000 → 0.000; collision/support 0.000 → 0.000; full population callback 0.004 → 0.005; native render 9.147 → 7.796; complete RAF CPU 9.274 → 7.891. Frame p95 **[18.6, 17.5, 17.6] → [18.5, 17.6, 17.5] ms**.

**civ_m1 only, detailed:** collection 3.123 → 1.286; collision/support 3.949 → 2.074; full population callback 4.125 → 2.228; native render 9.547 → 8.713; complete RAF CPU 13.756 → 11.021. Frame p95 **[18.4, 17.5, 17.6] → [18.2, 17.6, 17.5] ms**.

**civ_m2 only, detailed:** collection 3.108 → 1.250; collision/support 3.915 → 2.040; full population callback 4.073 → 2.186; native render 9.621 → 8.430; complete RAF CPU 13.723 → 10.667. Frame p95 **[18.5, 17.6, 17.6] → [18.2, 17.5, 17.5] ms**.

**Two active actors, detailed:** collection 7.537 → 2.822; collision/support 9.363 → 4.433; full population callback 9.642 → 4.703; native render 9.706 → 9.979; complete RAF CPU 19.361 → 14.666. Frame p95 **[33.4, 33.4, 33.5] → [17.1, 17.5, 16.9] ms**.

**Two active actors, lower-detail control:** collection 6.121 → 1.030; fine collision scopes unmeasured; full population callback 8.085 → 2.863; native render 9.191 → 9.170; complete RAF CPU 17.360 → 11.959. Frame p95 **[33.3, 33.0, 33.3] → [17.6, 17.6, 17.5] ms**.

For two detailed moving actors, collection falls **62.6%** (7.537 → 2.822 ms), collision/support **52.7%** (9.363 → 4.433), population callback **51.2%** (9.642 → 4.703) and complete RAF CPU **24.2%** (19.361 → 14.666). Lower-detail moving collection falls **83.2%** (6.121 → 1.030), population callback 8.085 → 2.863 and total RAF 17.360 → 11.959. All individual pairs improve; a slower third detailed baseline is retained rather than discarded.

Two-actor detailed moving frame p50 remains **16.7 ms**; median run p95 **33.4 → 17.1 ms**, p99 **34.3 → 17.6 ms**. Missed-refresh intervals (>25 ms, a tolerant 60 Hz missed-refresh proxy) fall from median **18.30% to 0%**, with zero missed intervals in every optimized moving window. Lower-detail moving missed-refresh frequency falls **6.51% → 0%**; p95 **33.3 → 17.6 ms** and p99 **33.9 → 17.7 ms**. This is not a browser refresh/deadline API or a claim that every CPU callback is below 16.7 ms.

Two-actor detailed idle/stopping/yielding collection means are respectively **7.595/7.563/7.703 → 2.852/2.905/2.760 ms**; their median run p95 intervals are **33.4/33.4/33.4 → 17.4/17.2/17.5 ms**. Solo and zero-actor refresh p95 remain near the existing refresh floor. No shader-compilation or construction work is included in these warm movement windows.

Native two-actor moving render CPU is **9.706 → 9.979 ms**, not improved by this change. Detailed GPU elapsed mean is **7.483 → 8.819 ms**; lower-detail **7.820 → 8.044 ms**. GPU time is not the saved CPU lookup work and cannot be added to overlapping CPU times. Increased render rate/scheduling and system variation remain possible contributors; no claim of GPU improvement is made. Same draw counts, triangles, assets and graphics settings are verified. CPU gains persist in the lower-detail controls and are concentrated in the edited collection path.

![Actual two-actor comparison](validation/phase-4b-stage3d/before-after.svg)

The new focused harness builds a frozen baseline from fee0d85 and the optimized current adapter using the same Stage 3C timing transforms. Baseline generated actor/fixture bytes are checked against the archived diagnostic copies. Both variants share one profiler, including the snapshot counters, GPU queries and observer settings.

The final series uses 24 fresh detailed documents: three baseline/optimized pairs for zero, civ_m1, civ_m2 and two active actors. Pair order reverses during the second repetition. Six further fresh lower-detail documents provide three two-actor pairs with detailed counters disabled.

Settings match Stage 3C: 1280×720, DPR 1, FX scale 1, fixed camera/site, native hour 13/rain/frozen clock, geographic chunks and native graphics. Unrelated world/player simulation is paused consistently; the actual shared population driver, motor, rigs, bodies and full native rendering stay active. Timed moving windows require both visible walking rigs, enabled bodies, real simulation ticks and route displacement.

Workloads are idle, moving, stopping and stable yielding/stopped. Source verification, full admission, invisible pose warmup and visible/shader warmup precede timing. Analysis runs after collection, not alongside the final measurement series. Per-frame traces retain timing scopes, actual call counts, actor liveness, browser scheduling, GPU duration, renderer resources and heap estimates.

CPU totals are formed from disjoint per-frame root scopes before aggregation. Physical timing already contains support/static/headroom children; render includes skeleton/submission work. Nested timing percentiles are not added. The total collision/support union follows the Stage 3C definition. Lower-detail query fields are unmeasured, not zero safety work.

An initial partial series is retained under `preflight/` and excluded from the final comparison: diagnostic bookkeeping was found to differ between variants. Final detailed identity instrumentation executes the same counter calls on both variants; lower-detail predicate wrappers bypass those counters for both. The canonical optimization and functional tests did not change during that instrumentation correction.

## Safety-check frequency and allocations

Every detailed two-active RAF still performs **54,834 logical peer identity predicate calls** and two complete collider collections. Baseline materializes **54,834 route arrays and 109,668 Map entries per RAF** at this site. Optimized materializes **two short snapshot arrays containing two foreign-body references total**, with zero per-candidate route arrays. One-actor runs retain 27,416 predicates/RAF and one empty foreign snapshot; zero actors perform none. These are executed source-level materialization counts, not a claim of exact V8 allocation bytes or GC events.

Snapshot capture timing, including diagnostic overhead, averages **0.0017–0.0050 ms/RAF** across the three optimized moving pairs. This extra capture instrumentation is included, not subtracted from collection CPU. Identity-sample timings are in the raw evidence and are not extrapolated into an acceptance microbenchmark.

All 20,350 raw frames pass disjoint-scope accounting; detailed frames additionally pass exact per-frame candidate/probe/identity count equations. Current checks retain nine support probes per actor; buffered physical checks retain 17 each; headroom/static/narrow distances remain 14 per physical query. Dynamic queries remain actor count plus peer swept checks. The full candidate-set equivalence proof preserves candidate identity and order, and active peers/reservations still deny clearance independently.

20 Hz simulation is unchanged. The moving-window cadence, complete native animation and actual displacement are verified independently for both rigs (at least 55 ticks and over 3 m movement each). More rendered frames alter the mix of current and fixed-rate buffered checks per frame, not their safety frequency. No cached physical answers or support results are introduced.

Logical peer identity predicate calls are intentionally preserved. The change removes repeated route-array materialization and `.some()` searching, not collision tests. A local snapshot creates at most one reference array per collection; it is discarded with the synchronous closure. No support answer, collider candidate result, dynamic clearance decision or peer reservation is cached across frames.

The validator checks current/support/sweep algebra per recorded frame: standard current checks retain nine support samples per actor; buffered physical checks retain 17 each. Headroom and narrow-phase counts follow the unchanged candidate set. More rendered frames can produce more safety checks per second; a lower per-frame moving-probe average is not treated as a reduced probe frequency.

## Resource ownership and cleanup

All 30 documents finish with **zero roots, zero bodies, zero pending admissions/reservations and no private resources**. The three functional recreate cycles also finish empty. Private driver/skeleton ownership is unchanged: each rig has 54,552 driver-buffer bytes; civ_m1 has 18 instance materials and 11 private skeletons/45,056 skeleton CPU-buffer bytes; civ_m2 has 17 materials and 10 skeletons/40,960 bytes. No new model/animation resources are created.

Two-active rendering is identical at **2,085 draw calls, 405,661 triangles, 220 textures and 46 programs** throughout all detailed workloads. Native geometry residency ranges **2,292–2,294 before / 2,293–2,294 after**; existing background/template residency varies slightly between fresh documents. Scene identity inventory remains 9,726 geometry objects with 190,915,952 buffer bytes, then 9,644 /189,212,496 after cleanup, for both variants. After the next render, draw counts return to 2,064 /330,767 triangles; textures/programs return to 199/41. Reusable shared assets remain intentionally resident, not globally disposed.

Across all six two-active documents per variant, per-actor construction is **1.4–2.0 ms baseline /1.3–2.1 ms optimized**; scheduler cleanup p95 **1.4–1.8 /1.3–1.9 ms**. Scheduler exclusive p95 remains at timer resolution, **0–0.1 ms**. Admission is outside warm windows and preserves 135 standard plus 135 buffered physical samples per actor, ≤0.149254 m spacing, zero contacts/unsupported samples and verified visible skinned bounds.

Browser heap estimates before timing vary **920.7–1,116.6 MiB baseline /697.5–1,082.3 MiB optimized**; after cleanup **924.5–1,111.6 /707.6–1,093.8 MiB**. These cross-context, GC-sensitive estimates are not evidence of a guaranteed heap reduction. No retained private resources are observed; long-term citywide leak freedom is not established by short fixture runs. See [resource/functional summary](validation/phase-4b-stage3d/resource-functional-summary.json).

No geometry, materials, textures, skeletons or animation clips are added by the optimization. Existing private driver/skeleton ownership and shared imported-model/cache ownership remain unchanged. Snapshots contain references only and cannot retain cleaned peers past the collection through actor/coordinator state. Native GPU query objects belong to the diagnostic document and are retrieved/deleted with bounded pending ownership.

Heap estimates and negative heap steps are allocation-related observations, not direct GC pause telemetry. The current browser does not expose GC PerformanceObserver events. No forced GC or global resource disposal is used.

## Limitations and acceptance

**Accept Candidate 1 for this isolated experimental fixture only.** Exact safety equivalence passes and the actual two-active workload improves reproducibly in all three detailed and all three lower-detail comparisons. Production remains unchanged/default-off; no population or route expansion follows from this result.

Important limits:

- One machine/browser/site and short warm workloads; no statistically universal speedup claim. Baseline is rebuilt from accepted Stage 3C sources and rerun contemporaneously, rather than compared only with old historical numbers.
- Detail instrumentation adds measurable work. Counter parity and lower-detail controls address this; they do not turn instrumented times into uninstrumented production measurements.
- Optimized detailed moving callbacks still exceed 16.7 ms in **16–33 of 179 frames** per run, despite no >25 ms moving RAF intervals. Absolute performance/release budgets remain held.
- Existing rendering/submission and support-query costs remain. No second optimization is attempted; GPU times do not improve consistently.
- Heap and allocation observations cannot attribute GC pause duration; GC events are unavailable. Hardware power/thermal and browser scheduling are not controlled by a lab governor.
- Streaming safety is fault injection, not live eviction validation. Experimental defaults, production source access and earlier geographic/vertical/migration/lighting dependencies remain held.

The historical diagnostic runtime files stay byte-identical to 5b02b5c. Production source hashes and exact protected comparisons are recorded in [protected-hashes.json](validation/phase-4b-stage3d/protected-hashes.json).

This is the same bounded experimental sidewalk fixture. Production NPC routing, citywide population scalability, legacy migration/access/vertical/territory restrictions, interior lighting and existing formal performance budgets remain unresolved. No strict global 5% frame guard or release readiness is implied.

All 23 geographic checks and affected store, collision, police, helicopter, controller and ownership regressions pass. The protected production files and unrelated Stage 3B systems are compared byte-for-byte.

## Reproduction and rollback

Run `node tools/encounter-stage3d/equivalence.cjs`, `python3 tools/encounter-stage3d/build.py`, then `python3 tools/encounter-stage3d/serve.py`. Open `http://127.0.0.1:8004/tools/encounter-stage3d/functional.html?case=headon&auto=1&batch=1&profileNext=1` for functional cases followed by the paired profiling series. For profiling alone, start `qa.html?case=before-trace-0-1&auto=1&batch=1`.

After collection: `python3 tools/encounter-stage3d/analyze.py`, `python3 tools/encounter-stage3d/validate.py`, `python3 tools/encounter-stage3d/export.py`. The independent validator verifies exact safety-call counts, source admission, active actors, matched settings, source hashes and cleanup.

Revert the documentation/evidence commit, then run `git revert 2b30117`, to restore the accepted experimental lookup and focused tests. Production remains on its unchanged runtime throughout. No save reset, geography rebuild or source migration is needed.

**No further optimization or population expansion is approved or implemented.**
