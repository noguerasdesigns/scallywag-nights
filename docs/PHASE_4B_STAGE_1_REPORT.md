# Phase 4B Stage 1 — shared geographic population scheduler

Implementation commit: **`e7b30ce`**. Implemented infrastructure for **one approved civilian on one approved route**. Stage 2 and additional population remain unapproved. Protected comparison runtime: `b41b96b1785dd104f27897e39741a778720ad5e8`; Phase 4A remains SINGLE-PEDESTRIAN FOUNDATION COMPLETE — CONDITIONAL.

## Architecture and exact changes

`tools/geographic-npc-pilot.js`, mirrored exactly inside the existing pilot boundary in `index.html`, adds `createGeographicPopulationScheduler`. The scheduler owns one frame driver, slot registration, eligibility dispatch, exclusive admission reservation, asynchronous settlement, update dispatch, cleanup coordination and bounded diagnostic histories. Stage 1 has a compile-time **CAP=1**, one B1 adapter and no additional route registry. Registering a duplicate or second slot throws. No new activation flag is added.

The existing controller is adapted through `eligibility`, `hasActor`, `occupied`, `canPrepare`, `prepare`, `clean`, `update`, `status` and `fail`. The common scheduler dispatches the unchanged route-specific admission pipeline; source verification and physical/dynamic spawn clearance are not replaced by generic eligibility. Exactly one source/admission job can be reserved. A cancelled reservation is retained until its asynchronous chain settles, so re-entering cannot start overlapping admission. Actor epoch invalidation prevents stale completion. A new post-registry-fetch epoch/area check prevents cancelled registry requests from starting stale source workers. Cleanup is idempotent per generation; document exit stops the frame driver and cancels pending work.

The actor's former `step` becomes `updateActor`; activation/out-of-area/deletion coordination moves to the scheduler. The actual actor-update body, awareness, motor, animation/cadence, physical/dynamic probes, source-worker function and exclusive disposal function remain byte-identical to Phase 4A. Current motion still uses **20 Hz**, at most two 0.05 s substeps per rendered update, with the same render interpolation. Support, current-body collision, player awareness and streamed-readiness checks retain frame cadence. There is no distance throttling of this civilian.

Future tier design remains near ≤25 m / interacting at full cadence, middle 25–50 m and far-visible 50–80 m proposed 10 Hz bounded scheduling, with visibility/lifecycle tiers subject to separate approval and visual/safety validation. The scheduler exposes descriptive future Hz metadata only. These proposals do not change the current 80 m / 8 m vertical activation scope, animation cadence or safety checks. Future multiple adapters would share this driver and admission coordination; **changing the cap or registering another route is not authorized by Stage 1**.

`CC_GAME.npcPilotStats()` now includes separate scheduler bookkeeping, synchronous admission-dispatch and cleanup timings, reservation/job counts, lifecycle phases and bounded counters. Actor CPU, logic and animation remain separately available. Scheduler overhead excludes synchronous actor update, admission dispatch and cleanup work. Timing instrumentation and stats polling themselves have costs; sub-0.1 ms observations are resolution-limited. Asynchronous admission continuation CPU and worker peak memory are not isolated by these counters.

Test/support changes:

- `tools/navigation/test-population-scheduler.cjs`: one-driver/cap, disabled mode, async cancellation/settlement, teardown, bounded timings, accepted-helper preservation, source denial and rapid registry-fetch cancellation.
- `tools/navigation/pilot-preservation.cjs`: additionally recognizes the exact accepted `b41b96b` bundle for historical comparison; arbitrary pilot edits still fail. Existing production code outside the bundle must still equal `fe46cba`.
- `tools/qa-population-scheduler.html`: isolated one-document baseline/current gait or default/legacy observations. QA-only fixed day/DPR/FX settings never modify production lighting or quality settings.
- `tools/navigation/summarize_population_stage1.py`: validates saved source-matched functional observations and any completed gait/disabled observations. The accepted baseline pilot fixture under validation is QA-only, never imported by the game.

## Preserved admission and systems

PUBLIC_SIDEWALK_LOCAL_V1, way **w1060152486**, original nodes **9740335714 → 11490984451**, exact route **(2607.9972746621106,447.9458200369784) → (2588.0090342339467,448.63156385643515)** and midpoint spawn **(2598.0031544480285,448.28869194670676)** at verified Y=0.06 remain unchanged. All 135 ≤0.15 m physical samples, source hashes/tags, standard body, endpoint clearance and final dynamic spawn exclusion remain mandatory.

`config/pedestrian-admissions.json`, `tools/npc-pilot-source-worker.js`, geographic data, models, creator data and realmap remain unchanged. `civ_m1`, existing walk/idle assets, per-rig stride correction, player-awareness hysteresis and one passive body remain. No source tags, coordinates, connectors, buildings, materials, lights, player controls, police, helicopter, factions, combat, missions, vehicles or saves are changed. `NPCS_ENABLED=false, VEHICLES_ENABLED=false` remains exact.

## Functional and regression evidence

[Current live evidence](validation/phase-4b-stage1/current-live.json), [accepted baseline live evidence](validation/phase-4b-stage1/baseline-live.json) and [derived summary](validation/phase-4b-stage1/summary.json) are save-isolated normal-game-loop tests. Current runtime index SHA-256: `c62c6acd32e44d45420c466d3a5fd363940781514203a1ea6fddebaa84e486a4`; baseline: `e0ed99c0a1933cf50e18fd474a74d430f319f7822f297a38bd65969090d3f4d7`.

- Full **B,A,B** movement, source-segment bounds and walk/idle transitions pass.
- Normal-input front/side/rear approaches maintain minimum separation **1.275000 / 1.281704 / 1.275023 m**, stable one-actor identity and zero route displacement during each final blocked second. Clearance resumes the same actor. Existing braking, 0.8 s clearance latch and no player writes remain tested.
- Missing streamed geometry holds/hides the same actor; restoration resumes without a duplicate. The unchanged actor-update body disables its passive body during the hold.
- Three leave/return cycles produce four creations/four cleanups overall. Every revisit has one actor/root/body; final actor/root/body/reservation/pending-job counts are zero. Origin storage digests are unchanged.
- Integrated source mismatch creates no actor and does not retry a fatal proof. Rapid leave/re-entry during registry fetch cannot launch stale worker/admission or another reserved generation. Existing worker tests deny changed hash/node identity.
- Fresh save-isolated browser [default-off](validation/phase-4b-stage1/default.json) and [legacy](validation/phase-4b-stage1/legacy.json) cases confirm zero actors, registered slots and running scheduler; unit tests also verify no worker/request/frame-driver allocation; one slot cannot register a second actor. No `npcPopulation` control or other routes are implemented.
- **23/23 geographic checks pass**, plus the existing single-NPC, refinement, exact admission and source-worker tests. Ten protected store/collision/sign/facade/cache/police/helicopter/Skydeck regressions pass. Logs are under [validation/phase-4b-stage1](validation/phase-4b-stage1/).

The [cleanup screenshot](validation/phase-4b-stage1/cleanup-view.png) shows the existing game/test result after actor removal. It is not evidence of gait quality; normal-input time series and unchanged animation source supply that evidence. No new appearance redesign is claimed.

## CPU, frame time, resources and limitations

The source-matched full functional runs use the same local in-app browser, 1280×720 viewport, DPR1, day 13, normal route/input protocol and production game/animation loop in isolated storage. Exact FX/resource fields are in each JSON. Hardware identity was not available through the sandbox; these are local observations, not a multi-device release budget.

The final 180-frame observation records baseline frame p50/p95/p99 **17.0/34.1/34.3 ms**, versus Stage 1 **16.7/33.4/33.9 ms**. Baseline actor CPU p50/p95/p99 **1.3/1.6/1.8 ms**, versus Stage 1 **1.0/1.4/1.8 ms**. Logic p95 is **1.5 → 1.3 ms**; animation p95 **0.2 → 0.2 ms**. This single comparison does not establish a speedup or causal regression. Actor CPU previously included eligibility checks now attributed to the scheduler.

Stage 1 scheduler warm overhead p50/p95/p99 is approximately **0/0/0.1 ms** in this window: zero means below effective clock resolution, not no work. Earlier admission-window bookkeeping p95 is approximately **0.1 ms**. Synchronous admission dispatch p95 is **0.7 ms** across five attempts; full readiness elapsed time is about **1.09 s** initially and **0.274 s** on the last revisit. These wall-clock latencies include waits and are not CPU estimates. Cleanup p95 is **4.3 ms** across four removals, above the plan's provisional 4 ms aspiration; it is not silently accepted as a population budget.

Warm draw calls/triangles/programs match: **2,095 / 405,071 / 82**. No new render meshes, materials, textures or collision shapes are added by scheduling. The actor retains **31 owned driver geometries, 18 materials, 11 skeletons, zero private textures and one plain passive body**. Shared model/animation caches remain owned by the engine; cleanup only disposes the existing explicit private sets. No shared-resource eviction is introduced.

Across all three current cleanup/revisit cycles, renderer geometries stay **4,357**; textures alternate **300 cleaned / 311 active**, with no growth across those cycles. Baseline warm geometries/textures were **4,350/310**, current **4,357/311**. Global streaming/renderer counters are not actor-private allocation evidence. Warm estimated total heap is **1,294,534,721 → 943,415,265 bytes**; startup current heap was about 1.81 GB before later collection. These large moving totals include world/GC/other contexts and cannot measure scheduler or per-actor bytes, or prove reduced retention. Scheduler storage is one slot plus three histories capped at 600 samples each; worker peak/GPU attribution remains unmeasured.

Separate fresh-document 300-frame walking samples ([baseline](validation/phase-4b-stage1/baseline-gait.json), [scheduler](validation/phase-4b-stage1/current-gait.json)) fix viewport 1280×720, DPR1, FX1, hour 13, the same route/staging and existing gait test. Current was sampled before baseline in this pair. Frame p50/p95/p99 is **16.7/33.6/34.3 → 16.7/33.4/34.0 ms**; actor CPU p95 is **1.5 → 1.5 ms**, with scheduler-only overhead p95 approximately **0.1 ms**. Draw calls/triangles/geometries/textures match at **2,080/404,901/3,030/299**. Programs differ **63 → 83** and estimated total heap **1,164,215,213 → 1,268,503,649 bytes**. Shader/cache/GC state is not controlled well enough to attribute those differences or certify strict performance acceptance. No shader/material creation is added by scheduler source. This is one additional diagnostic pair, not three accepted repeated comparisons or an isolated memory estimate.

An attempted six-world comparison in one QA document crashed before exporting a complete result. The last observed progress had completed two cases; no partial timings are treated as accepted repeated measurements. Repeated iframe/world retention is a diagnostic hypothesis, not a confirmed root cause or a scheduler-specific finding. The QA tool now runs one world per document. Repeated matched performance acceptance, crash diagnosis, GC/GPU plateau and existing PERF-01–03/PERF-2B remain held. No renderer/cache/quality workaround is applied.

## Activation, rollback and second-NPC gates

Existing development URL only: `http://127.0.0.1:8001/?layout=geographic&npcPilot=on` (substitute actual server port). Default or `npcPilot=off` excludes it; `/` and `?layout=legacy` preserve rollback and never activate the pilot. No save reset is required. Source/collision failure holds admission; there is no fallback route.

Runtime rollback: run `git revert e7b30ce` after reviewing any later dependent changes, restoring the accepted `b41b96b` controller while preserving later documentation. Reverting the report/evidence commit alone does not change runtime. Existing surface-cache, facade and store-sign comparison flags remain independent.

Before any second NPC: separately approve an exact source-backed segment/policy/body profile, resolve its road-margin/access holds and complete physical/headroom/stream/spawn validation; verify its existing rig/cadence and private/shared ownership; approve per-area/global caps and pending-job reservations; implement/test peer-body exclusion and yielding with approved encounters; validate source-proof sharing and scheduler budgets without weakening current checks; repeat matched fresh-document performance and cleanup tests. Failed electronics remains excluded; boutique/robotics remain held; no Downtown candidate is admitted by this work. Stage 2 requires explicit approval.
