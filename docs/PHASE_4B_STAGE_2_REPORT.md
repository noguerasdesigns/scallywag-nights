# Phase 4B Stage 2 — two independent geographic civilians

Implemented only **B1 civ_m1 / Brickell** and **D2 civ_m2 / Downtown**, under the existing default-off `?layout=geographic&npcPilot=on` control. Protected comparison runtime: **e7b30ce**. Implementation commit: **`3e7c7c4`**. Stage 3, a third actor, citywide population, connectors and broader navigation remain unapproved. NPCS_ENABLED and VEHICLES_ENABLED remain false.

## Exact implementation and registry

Production changes are limited to:

- `config/pedestrian-admissions.json`: version-2 container, global maximum two, separate B1/D2 records, one actor maximum per route. The **entire B1 record value is identical** to e7b30ce, including its original owner decision, tags, nodes, fractions, spawn, model and source hashes. D2 records the new explicit owner decision; source tags are not rewritten.
- `tools/geographic-npc-pilot.js` and its exact existing inline boundary in `index.html`: per-route `createGeographicPedestrian` instances; one `createGeographicPopulationScheduler` driver; serialized admission, reservations, cancellation/timeouts, full body admission, peer guards and D2 hidden warm-up/exposure. The old Phase 4A bundle boundary is intentionally retained for protected-code comparisons.
- `tools/npc-pilot-source-worker.js`: retains whole-file hash, raw-way/tag and adjacent-node/GPS verification; additionally checks an explicit segment index, interpolation fractions, route length and midpoint where supplied.

All pre-pilot production code still matches fe46cba using the exact-bundle preservation comparison. No roads, water, buildings, source geography, architectural assets, creator models, player controls, police, helicopter, factions, vehicles, combat, missions or save code changes. New QA/evidence tools are not imported by the production game.

D2 is exactly **w1119021874**, original nodes **10234099499 → 10234099500**, source segment **5**, fractions **0.28377154323373266 → 0.7162284567662672**. Route **(2770.0321219331427, −691.0111815561431) → (2769.485685021177, −711.0037153300609)**; spawn **(2769.75890347716, 0.06 verified, −701.007448443102)**. Length remains 20 m. No whole-way, crossing, storefront, connector, neighbor, police or vehicle grant follows. Failed electronics and held robotics/boutique candidates are untouched.

The runtime pins a separate canonical record digest per slot, checks registry version/cap/profile/CRS and runs each route's own source worker proof. B1 authorization cannot satisfy D2. Hash mismatch, changed record or source identity holds only that route. Two bounded per-route proofs can be reused within the same document, as in B1's accepted lifecycle; **there is no shared raw-data broker or cross-route authorization reuse**. Each first proof separately reads/hashes its inputs in a one-shot worker. Workers are serialized and terminated, not retained with parsed OSM. Source/configuration hot changes require a fresh document; no persistent proof cache or migration is introduced.

## Scheduler, cancellation and peer safety

The scheduler has a hard **CAP=2**, two fixed slots and one frame driver. Registering a third or duplicate slot fails. Pending, hidden, warming and held actors remain owned by their slot; they do not free capacity merely because they are invisible.

One **global admission owner/token** serializes preparation across both routes. A source-bound spawn reservation is installed before asynchronous work. Other preparation cannot start until the producer settles. Cleanup increments its route epoch, aborts tracked requests, cancels its source worker and invalidates exposure. Epoch/area checks follow fetch, registry digest, worker proof, streaming, model loading and warm-up yields. Delayed completion cannot install an obsolete actor. Reservations and jobs disappear on safe settlement, including rapid leave/re-entry.

Registry/model byte fetches have **15 s abort timers**, source workers **60 s** timeout/termination, and the coordinator **90 s** admission timeout. Timeout holds the affected slot. Non-preemptible GLTF decode or streaming continuation retains its global token until safe settlement rather than allowing an old producer to overlap another job. Existing active actors continue updating; new admission can wait on that safe settlement. This limitation is explicit; a hard native decode interrupt is not claimed.

Movement remains maximum **20 Hz**, two bounded 0.05 s substeps, with existing acceleration, braking, endpoint idle/turning, render interpolation, player-awareness latch and per-instance animation cadence. B1's motor/awareness/stride helper are byte-identical to e7b30ce. No future distance-tier throttle is activated.

Collider collection now excludes **only the actor's own passive-body object**. Other managed bodies participate in actual static queries. Dynamic checks explicitly include visible peer actors and pending reservations, because managed rigs are excluded from general cast updates. Same-level peer clearance is conservative; a nearby peer triggers braking/stopping, with the existing style of 0.8 s continuous-clear hysteresis. There is no sidestep, forced pass, player write, teleport, pushing or route extension. Symmetric head-on conflict remains safely stopped rather than inventing a passing lane.

Both approved pockets are about **1,162 m apart**. Actual normal visits have at most **one** active civilian. Unit tests exercise two scheduler adapters and synthetic peer bodies/yielding; **no live two-NPC proximity or simultaneous two-actor rendering acceptance is claimed**.

## Physical admission and exposure

Each activation repeats **135 endpoint-inclusive samples**, spacing ≤0.149254 m, using current floors, support, headroom, mapped/infill/store/door colliders and chunk readiness. Each sample checks the original capsule plus the full passive-body envelope; final spawn clearance is repeated after loading/warm-up immediately before exposure. Source/map data remains unchanged.

B1 retains its original 0.6 m capsule / 0.615 m contact radius and standard height. Its additional actual square body check uses **0.66 m half-width plus 0.015 m skin**, support at corners/edge centres and rectangle separating-axis tests against ordinary or oriented store colliders. D2 retains the independently prepared **0.955 m conservative buffer**, sixteen rim samples and 1.85 m headroom, in addition to the standard capsule.

An early attempt to impose a 0.955 m **circle** on B1 falsely rejected its accepted route because that circle extends past its actual square at cardinal directions. It was replaced by the actual square-and-skin test, **not by removing body checks or narrowing the existing capsule**. Focused tests distinguish a clear 0.8 m cardinal obstacle from a genuine square-corner obstruction. Final B1 admission and gameplay pass with the actual body profile.

D2 uses existing **civ_m2**, existing native rig/dressing and CMU walk/idle assets. Its native stride ratio is independently measured as **0.823395038675875**; B1 remains **0.7493731317799953**. Only each rig's mixer/cadence is adjusted. No model, shared animation, renderer or lighting changes.

D2 is invisible while its existing idle action warms for 60 bounded animation steps, initialized at a deterministic per-instance idle time. Scheduler updates cannot expose a partially warming actor. GPU-equivalent skinned bounds decode normalized integer positions/weights, preserve raw joint indices and check all skinned vertices against the **actual 0.66 m passive square**, 0.955 m conservative radius, top ≤1.85 m and bottom ≥−0.05 m. Readiness/support/player/actor/reservation checks then run again. A failed exposure disposes only D2's owned instance and holds D2; B1 state/proof is independent.

The first circular exposure test held D2 at **0.619523 m radius**, about 4.5 mm beyond a 0.615 m circle, while its X/Z bounds fit the actual passive square. The corrected shape-aware gate retains the validated buffer and physical thresholds. [Bounds investigation](validation/phase-4b-stage2/bounds-investigation.json) records the denied attempt. Final warmed bounds are approximately X−0.543…0.543, Z−0.113…0.347, Y−0.011…1.643 m. Live sampled gait/exposure bounds pass; toe motion remains existing retargeted animation, not perfect foot-lock certification.

Missing streamed geometry holds/hides the actor and sets its passive body height to zero. D2 additionally rechecks current skinned bounds and dynamic support before exposure on recovery. Cleanup removes the owned body/root, stops/uncaches its mixer and disposes only explicit private geometry, materials, skeletons and textures. Engine-shared model/animation/texture/architectural caches are preserved.

## Functional and regression evidence

Final index SHA-256: **42b40f7c1ac73c4958d5d50f3f863807b6d811741baa6aa8766565329b88d31f**. [B1 live](validation/phase-4b-stage2/b1-live.json), [D2 live](validation/phase-4b-stage2/d2-live.json), [lifecycle](validation/phase-4b-stage2/lifecycle.json) and [summary](validation/phase-4b-stage2/summary.json) are source-matched, save-isolated browser evidence from the actual game loop.

Both actors independently pass source/135-sample capsule/body admission, full **B,A,B** travel, source-segment bounds, normal-input front/side/rear block/wait/resume, no duplicate root/body and three leave/return cycles. Each full functional run ends with **four creations/four cleanups, zero actor/root/body/reservation/pending job**, with unchanged origin-storage digest. D2's first visible exposure and sampled later bounds pass.

The separate lifecycle run performs **three pending activation cancellations per route** and **three missing-surface holds/recoveries per route**. No stale actor remains after producer settlement. Holds have zero enabled pilot bodies; each recovery restores the same route actor safely. Both final area cleanups have zero roots, bodies, private root resources and pending jobs. No browser saves are migrated, reset or forwarded from the isolated documents.

Unit/validation coverage includes global two-slot/one-route caps, one driver, serialized reservations, timeout/cancellation settlement, registry-fetch and registry-digest races, D2 source denial without B1 mutation, self-only collider exclusion, synthetic yielding/hysteresis, buffered contact, missing floor/headroom/stream denial, exact source node/index/GPS/fraction/length/spawn checks, and preservation of B1's record and original motor/awareness/stride.

**23/23 geographic checks pass**, plus affected store, collision, four-sign/facade, surface-cache, police command/world/war response, helicopter shuttle and Skydeck tests. Original game flags remain disabled; default-off and legacy exclusions are included in unit and fresh browser observations. Test/provenance logs remain under `docs/validation/phase-4b-stage2/`.

## Performance and resource observations

These are local diagnostic observations, not approval of release/population budgets or PERF-2B. Full functional runs include interaction, sampling and visibility-bound observers; B1 and Downtown have different scenery. B1 warm frame p50/p95/p99 is **16.7/33.4/33.9 ms**, actor CPU **0.9/1.2/1.4 ms**, logic p95 **1.1 ms**, animation p95 **0.2 ms**. D2 warm frame **32.5/34.1/34.3 ms**, actor CPU **0.7/0.9/1.2 ms**, logic p95 **0.8 ms**, animation p95 **0.2 ms**. They are not a matched geographic speed comparison.

Initial rig construction was approximately **2.0 ms B1 / 2.1 ms D2** in these runs, excluding asset verification, loading and later bounds work. D2's 60-step invisible warm-up used about **177.8 ms wall time** including animation-frame yields. Complete readiness and cleanup timing/counters are in the evidence; asynchronous wall time is not CPU allocation. Scheduler bookkeeping is recorded separately from actor logic/animation, admission dispatch and cleanup; many warm samples are below the browser's approximately 0.1 ms effective timing resolution.

Owned live instance counts remain **31 driver geometries / 18 materials / 11 skeletons / zero private material textures** for B1, and **31 / 17 / 10 / zero** for D2, plus one passive body each when visible. QA attribution measures **54,552 bytes of private driver buffers** per actor and **45,056 B1 / 40,960 D2 bytes of unique skeleton CPU buffers** after upload. Bone matrix and bone-texture CPU storage alias; they are deduplicated, not summed twice. Cloned bone textures number eleven/ten. This is partial typed-buffer attribution, **not total private heap or GPU residency**.

Engine-shared model geometry/textures remain cached after actor cleanup by the existing engine contract. Source-worker peak memory, true GPU allocation, driver/material/mixer object overhead, GC attribution and long-session plateau are not measured. World heaps vary around 0.9–1.3 GB in these documents; they must not be called per-actor memory or proof of a leak/improvement. No shared eviction or quality downgrade is introduced.

Matched fresh-document observations use the same local in-app browser, 1280×720 viewport, DPR1, FX1, fixed hour 13/rain and Brickell staging/camera. Existing global quality is unchanged; these settings are QA-only. Samples are sequential 0→1→2, one world per document, not three repeated acceptance comparisons:

- **0 registered / 0 active:** frame p50/p95/p99 **16.7/33.6/34.2 ms**; **2,067 calls / 366,621 triangles / 3,019 geometries / 277 textures / 77 programs**. Estimated main heap **1,293,061,798 bytes**; no pilot resources or running driver.
- **1 registered / 1 active B1:** frame **16.8/33.7/34.3 ms**; actor CPU **1.2/1.5/2.0 ms**, logic p95 **1.4 ms**, animation **0.2 ms**; scheduler bookkeeping p95 below effective clock resolution. **2,080 calls / 404,901 triangles / 3,031 geometries / 299 textures / 82 programs**; estimated heap **1,281,566,327 bytes**.
- **2 registered / 1 active B1:** frame **16.8/34.2/34.3 ms**; actor CPU **1.1/1.4/2.0 ms**, logic p95 **1.3 ms**, animation **0.2 ms**; scheduler bookkeeping p95 approximately **0.1 ms**. **2,080 calls / 404,901 triangles / 3,031 geometries / 299 textures / 78 programs**; estimated heap **1,312,582,638 bytes**.

Raw [zero](validation/phase-4b-stage2/performance-0.json), [one](validation/phase-4b-stage2/performance-1.json), [two](validation/phase-4b-stage2/performance-2.json) observations record actual registration/active counts and private resources. Shader/program and heap states vary despite matched visible settings; no causal overhead, linear scalability or strict 5% acceptance is established. Percentile components are not summed. Native/private GPU allocation and source-worker peak remain unobserved.

In the full functional cleanup cycles, B1 textures alternate **299 cleaned / 310 active** and D2 **299 / 309**, matching eleven/ten private bone textures. Global geometry counts settle at **4,352 B1 / 4,294 D2** after the first return; first-return increases include existing world streaming/cache work and are not treated as private actor growth. Final owned roots/bodies are zero. Four removal samples have maximum cleanup CPU **3.1 ms B1 / 3.2 ms D2**; this does not approve the proposed global cleanup budget. Initial readiness was about **1.132 s B1 / 1.149 s D2**; final warm reactivation about **0.286 s / 0.453 s**, including asynchronous waits and D2 idle warm-up.

Fresh default-off and [legacy](validation/phase-4b-stage2/legacy.json) observations have zero registered/active actors and no running scheduler; origin storage remains unchanged. Streaming tests inject required-surface readiness loss in isolated documents rather than deleting or rebuilding world geometry.

 The one-slot case filters only registration in a QA copy; it is not a production flag or an extra route. The two-slot case has both approved records registered and **one active B1** at the matched Brickell site. No two-nearby-actor scalability claim follows.

![D2 after verified invisible warm-up](validation/phase-4b-stage2/d2-visible.png)

The image is an actual paused, save-isolated gameplay preview after source, physical and exposure checks; it is not a new model or rendered mockup. Full movement evidence is in the linked time series.

## Commit, rollback and remaining scope

The implementation and documentation commits are recorded in Git history and the completion response. Use `git revert 3e7c7c4` after reviewing later dependencies, reverting the implementation as a unit to restore e7b30ce's controller and flat B1 registry together; do not roll back only one half of the schema change. The report/evidence commit can be reverted independently without changing runtime. Runtime comparison/default exclusion: use a fresh `?layout=geographic` document or `npcPilot=off`; `/` or `?layout=legacy` retains the grid and never starts the pilot. Existing surface-cache/facade/sign controls remain independent. No save reset is needed.

Remaining limitations: no live peer proximity test; no unrestricted navigation/connectors; no shared raw-source broker; native decode/stream cancellation cannot be forcibly preempted; memory/GPU/long-session and strict performance acceptance remain held. Existing access/vertical/territory/migration/lighting/no-fit and PERF-01–03/PERF-2B dependencies are not waived. Stage 3, additional actors/routes and citywide activation require separate approval.
