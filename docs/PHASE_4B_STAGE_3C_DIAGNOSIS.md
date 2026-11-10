# Phase 4B Stage 3C — two-pedestrian performance diagnosis

## Conclusion and scope

**The confirmed actor-side hot path is broad-phase collider collection.** Its per-candidate experimental peer-body lookup is a measured, source-backed correction candidate; its exact exclusive fraction of frame CPU is not established. Two collections run on every RAF, including idle/yielding frames. This consumes **5.73–6.23 ms/frame on average in the lower-detail moving controls**, before legitimate support checks and native render submission. Detailed instrumentation measures **7.01–7.36 ms/frame** for collection.

The controlled workload is under **main-thread frame-budget pressure**: native rendering, repeated collector work and 20 Hz support-probe bursts combine to exceed 16.7 ms. GPU saturation, shader compilation, animation mixing and scheduler bookkeeping are not supported as the primary explanation in these traces. Native render-submission CPU remains substantial and contributes to the budget; its internal residual is not fully isolated.

**Exact missed-frame frequency remains sensitive to instrumentation and system/JIT/load variance.** Detailed two-actor moving p95 is 33.3–33.4 ms. Lower-detail controls produce 33.3, 17.6 and 32.5 ms. Therefore this investigation identifies a safe first target, not an exact uninstrumented causal percentage or a performance acceptance pass.

**No optimization is implemented. No population expansion or new route permission is granted.** Protected production runtime **3e7c7c4** and accepted experimental runtime **12a6457 / fee0d85** remain byte-identical. Instrumentation commit: **5b02b5c**. Existing geography, assets, models, architecture, rendering quality, police, factions, helicopter, controls and browser saves are preserved. NPCS_ENABLED=false and VEHICLES_ENABLED=false remain unchanged.

## Reproducible protocol

The existing save-isolated Stage 3B encounter is reused through measurement-only derived files. Nothing in the normal game imports `tools/encounter-profile/`.

**Primary comparison:** twelve fresh documents, three each with zero actors, civ_m1 alone, civ_m2 alone, and both actors. Run order: 0/A/B/2, 2/B/A/0, A/0/2/B. Three additional fresh two-actor lower-detail controls test instrumentation sensitivity. All primary/control inputs, settings and admissions pass an independent validator.

- Same approved w1060147818 clip, original nodes/fractions and PUBLIC_SIDEWALK_LOCAL_V1 grant. civ_m1 uses E_A/s3; civ_m2 uses E_B/s9. Both move forward on the same clip; there is no relocation of B1/D2 or lateral passing.
- Native 1280×720 canvas, DPR 1, FX scale 1, camera `(2828,8,-753)` looking at `(2828,1,-766.3)`, native hour 13/rain/frozen clock. Same observed 35 geographic chunks, 32 mapped cells and 35 floor tiles. The unchanged loader predicate and fixed recorded player/site/seed coordinates reconstruct the identical 35-cell cohort: [cohort proof](validation/phase-4b-stage3c/chunk-cohort-proof.json). Live key/event inventories were not separately serialized; this is a deterministic source/input proof plus matching live counts. No renderer-quality override or reduced checks.
- Same in-app browser, Chrome 157, 8 reported logical processors, 16 GiB device-memory hint. WebGL reports **ANGLE Metal / Apple M1 Pro**. These are browser-reported identifiers, not a physical RAM/CPU inventory.
- Normal geographic startup completes, then unrelated player/world simulation is paused consistently. The actual shared encounter RAF, motor, animations, bodies and native full rendering remain active. Production npcPilot stays disabled. Local/session storage are private in-memory Maps before game code loads; outer storage and post-boot player XYZ snapshots remain unchanged.
- Each actor independently passes source verification, 135 standard plus 135 buffered route samples, final current-collider/stream/player/peer clearance and invisible pose warmup/skinned bounds. The same source worker and full safety code execute unchanged.
- Warm visible models for 1.5 seconds. Capture idle/held for 2 seconds; release and reach >1.2 m/s/walk clip; moving for 3 seconds; command the leader to stop and capture 3.5 seconds; require 1.2 seconds stable stopped before a 3-second yielding/stopped window. Zero/solo controls use corresponding no-peer windows. Requested durations are not substituted for observed frame timestamps.
- Every timed frame records actual visible actors, enabled bodies, route scalar, motor ticks, speed and clip. Moving windows verify real displacement (>3 m) and at least 55 ticks per actor. Two registered slots are not counted as two active actors.

**15 accepted documents, 10,093 complete RAF batches and 10,093 valid disjoint-checked GPU samples.** All requested active counts, source/physical admission, route bounds, separation, cleanup and storage/player snapshots pass. [Validation summary](validation/phase-4b-stage3c/validation-summary.json).

A preliminary two-actor trace, three preliminary lower-detail controls and a loader failure are retained separately. The first controls overlapped offline trace parsing; all three controls were repeated with no offline analysis commands during the final control sequence. The transient fetch failure occurred before actor construction and was not included as a sample or bypassed. A fresh document reran unchanged inputs. The cause of that loader failure is unresolved.

## Instrumentation and timing definitions

New files only:

- `tools/encounter-profile/build.py`: pins the accepted actor against fee0d85 and generates `actor.js`, `fixture.js`, `instrumentation-patches.json`. Timing/counter transformations are reversible: stripping them reconstructs the exact accepted actor. No source worker, grant, motor decision or guard is replaced.
- `profiler.js`: fixed-array nested inclusive/exclusive timing; per-frame counts; duplicate-input diagnostics; complete scheduler callback and native game/render/rig hooks. One shared simulation driver remains. Diagnostic Maps never cache or reuse physical answers.
- `qa.html`: matched fresh-document workload runner. `serve.py`: loopback-only, bounded, whitelisted evidence collector, writing only Stage 3C artifacts.
- `analyze.py`: computes per-frame unions and lagged cadence statistics. `export.py`: CSV and SVG budget timeline. `test.cjs` / `validate.py`: preservation, equivalent query returns/counts, attribution and saved-evidence checks.

Times are **synchronous main-thread elapsed time**, not hardware cycle counts. Native driver waits, preemption and GC inside a measured function can contribute. Separate render GPU elapsed queries are asynchronous, capped at eight pending, checked for disjoint results and deleted after retrieval; no fences or GPU waits are used.

Quantiles use sorted[min(n−1, floor(n×p))]. Phase-boundary frames without a preceding interval are kept for count/ownership validation and excluded from interval/cadence aggregates. The recorder groups all callbacks sharing a RAF timestamp. It measures the complete native game callback, complete population callback, each actor update, broad collection, physical/support/static/headroom/dynamic-peer work, animation/mixer/GLB pose, Skeleton.update and renderer.render submission. Frame start lateness and end timestamps expose scheduling pressure outside individual functions. Recorder boundary work is recorded separately.

Collision/support CPU is computed **per frame** from disjoint root scopes: broad collection + physical + dynamic + peer swept checks + peer-policy awareness. Physical already includes support, static and headroom children. Animation includes mixer/pose; rendering includes its skeleton/upload work. **Nested percentiles are never added.** The graph stacks disjoint per-frame components.

Counters run for every call in detailed mode. Peer-body lookup timing is sampled 1/128 to avoid timing tens of thousands of tiny calls individually; its exact call count is retained. A separate read-only microbenchmark calls the original unchanged helper after all frame windows. Sampled/microbenchmark timings are not claimed as exact whole-frame exclusive attribution.

Lower-detail mode retains broad/actor/manager/game/render/RAF timers but disables detailed counters, query timers and duplicate-input Maps. **Zero detail fields in those controls mean unmeasured, not skipped game checks.** The inherited resource probe's `lastRenderCpuMs` field is unused; CPU conclusions use the new render/submit scopes.

## Repeated frame results

Moving-window RAF interval **p95**, milliseconds, in repeat order:

- Zero: **17.5 / 17.5 / 17.5**.
- civ_m1 alone: **17.5 / 17.4 / 17.4**.
- civ_m2 alone: **17.4 / 17.2 / 17.5**.
- Two detailed: **33.4 / 33.3 / 33.4**; p50 16.7 in all runs; p99 34.2 / 33.4 / 34.1; maximum 34.3 / 33.4 / 34.3.
- Lower-detail controls with two actors: **33.3 / 17.6 / 32.5**. Their moving windows contain respectively 15/165, 0/180 and 9/170 intervals above 25 ms; the best control genuinely had no such slow intervals.

Complete measured RAF callback work **mean per frame**: zero **7.44–8.59 ms**, civ_m1 **12.48–12.89**, civ_m2 **12.91–14.06**, two detailed **18.13–19.47**, two lower-detail **16.16–17.78**. Detailed two-actor work p95 is **20.5–21.7 ms**. The lower-detail comparison confirms sensitivity near the frame deadline; it does not establish a precise profiler tax because runs are sequential and native CPU/load variation remains.

![Measured two-actor frame budget](validation/phase-4b-stage3c/frame-budget.jpg)

## CPU breakdown and query counts

For both detailed moving actors combined, **means per frame across the three runs**, followed by the range of measured frame-level p95:

- Broad-phase collection: **7.01–7.36 ms**; p95 **7.5–7.8**.
- Complete physical checks: **1.68–1.77 ms**; p95 **3.6–3.8**. Support probes are nested here: **1.60–1.69 ms**, p95 **3.4–3.6**.
- Static narrow phase exclusive of its vertical/headroom filter: small, generally below .1 ms/frame at this timer precision. The inclusive static loop mean is **.020–.024 ms**, p95 **.1**; headroom-filter mean **.008–.010**, p95 **.1**. Headroom means the actual vertical capsule/AABB eligibility test, not an invented extra raycast.
- Dynamic clearance: **.055–.058 ms**, p95 **.2**. Its peer iteration is nested: **.010–.011 ms**. Separate swept-peer and peer-awareness scopes each average **less than .01 ms**.
- **Total collision/support/peer-query union: 8.76–9.20 ms/frame**, p95 **10.8–11.2**. This includes broad collection once; it does not double-count support inside physical.
- Both actor animation calls: **.217–.242 ms**, p95 **.3–.4**. Mixer evaluation **.035–.040 ms**, GLB pose/retarget update **.097–.099 ms**, both nested in animation.
- Render-time and other skeleton evaluation: **.496–.524 ms**, p95 **.6–.7**. Actor-owned skeleton means are about **.25–.27 ms** for civ_m1 and **.23–.24** for civ_m2. There are 21 private skeleton objects across the two rigs, not 21 actors; total observed Skeleton.update calls include one world-owned call.
- Native full render CPU: **9.02–9.89 ms**, p95 **10.3–10.8**, including skeleton work and rendering submission. All renderer.render calls are separately timed; there are 15 submissions/passes per frame. Texture-upload CPU averages **.035–.052 ms**.
- Complete population callback: **9.03–9.50 ms**, p95 **11.1–11.6**. Its exclusive scheduler bookkeeping p95 is **.1 ms**. Game work outside render is small; neither is the dominant actor-side cost.

Each actor's complete moving update averages roughly **4.47–4.81 ms**, with p95 **5.8–6.0**. Per-actor timings, all workload scopes and exact distributions are retained in [analysis.json](validation/phase-4b-stage3c/analysis.json).

Actual counts per two-actor moving frame:

- **2 broad collections**, including **30,508 global-solid visits** and **54,834 peer-body identity calls** across global/static/local sources. The global array contains 15,254 objects, including the two pilot bodies.
- Both collectors retain the same **14 world-collider references**. Their identity overlap is measured; the shared global input list is scanned again. The .955 m physical probes are actor-position-specific and are not interchangeable merely because candidate objects overlap.
- Physical checks average **4.21–4.38**, peak **8**; support calls average **55.55–58.53**, peak **120**. Static/headroom/distance tests average **58.92–61.38**, peak **112**.
- Dynamic checks average **2.74–2.80**, peak **4**; swept-peer checks **.74–.80**, peak **2**. Each dynamic check iterates current peers/reservations without excluding the other actor.
- **2 animation and 2 mixer updates**, **22 skeleton updates**, **22 texture-upload calls**, no steady-state buffer uploads or shader compile/link calls.
- Idle additionally repeats the same current/envelope checks across RAFs; that persistence is not permission to reuse answers across changing streamed/collision state. Exact repeated support inputs within a moving frame average **.74–.80 per frame**. These are primarily the same actor's current-point/from-point checks. The two actors' probe disks remain separated; the evidence does not justify sharing support answers between actors. Duplicate support inputs are a small fraction of total probes.

### Why broad collection is expensive

In the accepted experimental adapter, `boxes()` performs the peer-body exclusion before region/deduplication rejection. The helper in `tools/encounter/fixture.js` executes `[...routes].some(...)` for each candidate. The instrumented two-actor workload invokes it **54,834 times every RAF**, even when both actors are stopped. Solo invokes it **27,416 times**.

The two-slot source-level operation entails **109,668 Map-entry materialization opportunities plus 54,834 outer temporary-array constructions per frame**, before considering predicate closures. V8 can optimize/elide allocations, so these are source-level pressure counts, not a heap-allocation census or proof of GC duration.

The unchanged helper alone takes **2.8–3.6 ms for 30,508 calls** in the separate read-only batches. Combined with the measured broad-phase dominance, this identifies a concrete expensive operation. Scaling that microbenchmark to all candidate calls would be an estimate, not a measured exclusive frame time.

This extra helper is specific to the Stage 3B experimental exclusion adapter. Production collider collection remains unchanged. No production bottleneck or citywide scaling claim follows automatically.

## 20 Hz movement and browser scheduling

The motor advances at the existing maximum 20 Hz; **the whole actor update does not run only at 20 Hz**. Current support/dynamic checks, collider collection and animation still execute every RAF.

At 1.25 m/s, a .05-second motor step travels .0625 m. The preserved ≤.05 m sweep samples three points; each buffered point performs 17 support queries. When both actors advance on the same RAF, the frame reaches **120 support calls and eight physical checks**, versus 18 support calls/two current physical checks on a no-sweep frame.

Measured moving CPU means, grouped by **actual motor calls on that RAF**:

- No motor call: **16.89–18.24 ms** across repeats.
- One motor call: **18.53–19.92 ms**.
- Two motor calls: **20.40–21.28 ms**.

The following frame exceeds 25 ms in **1.6–12.8%** of zero-motor cases, **13.8–16.7%** of one-motor cases and **22.9–31.3%** of two-motor cases. This is a lagged association, not proof that every movement tick misses a deadline. The two motor accumulators are not always in phase.

Between **85.8% and 100%** of detailed moving frames with a successor have measured synchronous callback work above 16.7 ms. The next-frame interval is not a one-to-one threshold detector: GPU/compositor work overlaps, callback lateness accumulates, and the browser can deliver a late RAF before skipping a refresh. Two-actor first-callback lateness p95 is **15.7–16.6 ms**, versus approximately **.2–1.7 ms** in zero/solo moving runs.

**Interpretation:** repeated per-RAF work leaves little/no main-thread headroom, and legitimate 20 Hz probe bursts worsen it. The approximately 33 ms intervals reflect the resulting scheduling/deadline pressure; they are not an intentional 30 Hz NPC update rate. Moving simulation or collision checks to a lower frequency is not recommended or authorized.

## Moving, stopping, yielding and idle

Detailed two-actor p95 by workload, repeat order:

- Idle: **33.4 / 32.9 / 33.4 ms**; broad collection still averages **7.12–7.52 ms/frame**.
- Moving: **33.4 / 33.3 / 33.4**; support mean rises to **1.60–1.69 ms/frame**.
- Stopping: **33.4 / 33.3 / 33.5**; probe work falls as speeds decrease.
- Stable yielding: **33.4 / 17.5 / 33.4**; broad work persists while movement probes mostly disappear.

Lower-detail idle controls are **17.7 / 17.5 / 17.5 ms** p95; moving controls **33.3 / 17.6 / 32.5**; stopping **33.3 / 17.6 / 17.6**; yielding **33.3 / 17.5 / 17.6**. This difference is important: detailed observation can itself push a marginal workload over a refresh boundary. Do not report instrumented idle as proof that every uninstrumented idle encounter must miss frames.

Zero/solo controls remain approximately 17–18 ms across these states. Complete raw phase/call-count traces are retained, including slow frames and preliminary controls.

## GPU, residency, allocation and remaining uncertainty

All 10,093 primary/control frame GPU queries resolve without a disjoint flag. Detailed two-actor moving GPU means are **7.31–7.73 ms**, p95 **8.77–9.14**. Zero/solo GPU ranges overlap these values. GPU elapsed time overlaps CPU execution and must not be added to main-thread CPU. GPU saturation is not supported as the main cause of the doubled frame tail.

Resources are stable within each timed window:

- Zero: **2,064 calls / 330,767 triangles**, 41 programs, 177 textures, 2,273 geometries.
- civ_m1: **2,075 / 369,043**, 46 programs, 199 textures, 2,283–2,284 geometries across documents.
- civ_m2: **2,074 / 367,385**, 46 programs, 198 textures, 2,283–2,284 geometries.
- Two: **2,085 / 405,661**, 46 programs, 220 textures, 2,292–2,296 geometries.

No timed shader compile/link or geometry buffer upload is observed. Native renderer CPU still increases with model count and remains a major baseline cost; the residual internal scene/matrix/driver submission work is not exhaustively partitioned. No quality/material/light/postprocessing change is proposed to mask it.

Private ownership remains unchanged: each rig has 54,552 driver-buffer bytes; civ_m1 has 45,056 unique skeleton CPU bytes / 11 skeletons / 18 materials, civ_m2 40,960 / 10 / 17. Bone-matrix/texture backing aliases are deduplicated. All actors, roots, bodies and private resources disappear after cleanup; shared imported base assets remain cached normally. The GPU timer queries are also retrieved/deleted, with bounded pending ownership.

The browser does **not** expose `gc` PerformanceObserver entries here. Heap estimates and downward >1 MiB steps are recorded, not relabeled as GC events. Moving windows show roughly **41–44 such downward steps with two actors**, **15–22 with one**, and **3 with zero**. This is consistent with increased allocation pressure but is not causal GC attribution. Shared contexts, profiling allocations, estimate granularity and pending collection remain confounders. Example two-actor pre/post-cleanup heap estimates range about **936–1,344 MiB** across fresh documents; they do not establish an actor leak or approved memory budget.

Startup long tasks are retained separately; the example detailed two-actor runs report 80–92 ms long tasks before timed phases. No evidence makes these startup tasks the cause of the steady moving 33 ms intervals. Direct GC pause tracing, full driver-wait attribution and an exact uninstrumented effect size remain unresolved.

## Ranked candidates — proposals only

1. **Allocation-free experimental peer identity exclusion. High expected benefit, lowest scope/risk.** Snapshot the current registered peer-body references once per synchronous `boxes()` collection, then perform identity comparisons while visiting the same candidates. Preserve self-only exclusion and all peer/pending/current-body semantics. The measured 5.7–6.2 ms lower-detail broad-phase budget and original-helper microbenchmark support a possible multi-millisecond improvement; **3–5 ms/frame is a hypothesis, not an accepted saving**. No support/collision answer is cached and no guard is removed.
2. **Earlier existing-region rejection or candidate collection reuse. Additional benefit unquantified; moderate safety risk.** There are tens of thousands of rejected/duplicate candidates for only 14 retained boxes. Any later proposal must prove exact candidate-set equivalence with dynamic doors, hidden bodies, streaming and cleanup. Do not combine it with candidate 1 in the first causal test.
3. **Spatially bounded world-collider inventory. Potentially useful longer term; higher integration risk.** Reuse existing indexes only after ownership/versioning and live-door/body coverage are demonstrated. This is broader than the recommended first correction and touches existing geographic dependencies.
4. **Support-result caching or reduced probe frequency: not recommended from this evidence.** Exact duplicate inputs are a small fraction, and current points differ across actors. Stale support or skipped probes could weaken safety. Preserve all checks.
5. **Animation/scheduler rewrites or graphics reductions: not justified as the first correction.** Measured mixer/pose and exclusive scheduler costs are small. If budget pressure remains after candidate 1, separately profile the remaining native render-submission CPU; do not change rendering quality or visual identity.

### Proposed narrowly scoped next change, requiring approval

Authorize **candidate 1 only in the experimental encounter adapter**. Obtain current peer-body identities once per synchronous collection; preserve the exact boolean exclusions for active, hidden/disabled and pending/cleaned states. Do not reuse the snapshot across frames or async admission yields. Keep the original source/access/physical admission, dynamic peer reservations, swept clearance, motor, awareness, retreat, frequency, animations and cleanup intact. Production B1/D2 and all production files remain unchanged.

No implementation of this correction, alternate optimized predicate or query cache exists in this commit. The microbenchmark runs the original helper only.

## Required validation and rollback

Before accepting any future correction:

- Prove candidate-set and exclusion-result equivalence for self, current peer, hidden body, disabled h=0 body, null/pending body, generation cancellation, replacement/cleanup and unrelated world objects.
- Repeat the complete Stage 3B encounter suite: head-on, following, leader stop/recovery, jitter/hysteresis, safe stopped retreat, denied retreat, support/stream holds, source denial, pending cancellation and three teardown/recreate cycles.
- Preserve full 135+135 admission sampling and all per-check support/headroom/static/dynamic/swept decisions. Compare safety calls for identical logical inputs; higher FPS may legitimately produce more per-frame checks, not fewer checks per update.
- Repeat matched fresh 0/A/B/2 documents, three each, plus lower-detail controls. Compare complete per-frame CPU, broad-phase counts, deadline misses, GPU/residency and private ownership. No population increase, guard reduction or graphics change.
- Pass all 23 geographic checks and affected controller, store/collision, police, helicopter and ownership regressions. Keep existing performance/migration/lighting/access/territory/vertical/no-fit holds open unless separately resolved.

**Current checks:** 23/23 geographic and 10/10 protected-system checks pass, as do preserved scheduler/controller/source/awareness tests and new reversible-instrumentation/attribution validations. [Geographic log](validation/phase-4b-stage3c/geographic.log), [protected checks](validation/phase-4b-stage3c/protected-system-tests.json), [profile tests](validation/phase-4b-stage3c/profile-tests.log), [validation](validation/phase-4b-stage3c/validation.log).

Reproduce: `python3 tools/encounter-profile/build.py`; `python3 tools/encounter-profile/serve.py`; open `http://127.0.0.1:8003/tools/encounter-profile/qa.html?case=trace-0-1&auto=1&batch=1`. The fixed sequence runs the twelve detailed documents then three lower-detail controls. Do not parse traces concurrently with a clean control sequence. Afterwards run `python3 tools/encounter-profile/analyze.py`, `python3 tools/encounter-profile/validate.py`, `python3 tools/encounter-profile/export.py`.

The lower-detail counter/timing fields are explicitly unavailable in the analysis/CSV, rather than reported as zero work. The [vector diagram](validation/phase-4b-stage3c/frame-budget.svg) and its browser-rendered JPEG show the same measured data.

Raw evidence: [directory](validation/phase-4b-stage3c/), [analysis](validation/phase-4b-stage3c/analysis.json), [per-frame CSV](validation/phase-4b-stage3c/frames.csv.gz). The [QA completion capture](validation/phase-4b-stage3c/profiling-complete.jpg) records the final completed control; screenshots are not substituted for timing data. Every accepted trace records exact imported source hashes.

Rollback requires only reverting the new instrumentation/report commits, starting with their documentation/evidence commit, then **5b02b5c**. Ordinary geographic gameplay and the accepted Stage 3B fixture already use their unchanged files; closing the diagnostic document removes all diagnostic hooks. No save reset or production rollback is needed.

**Stop here. Candidate 1 remains a proposal. Stage 3 population expansion remains unapproved.**
