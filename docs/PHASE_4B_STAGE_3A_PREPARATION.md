# Phase 4B Stage 3A — two-pedestrian encounter preparation

**PREPARATION ONLY — new route access, two-actor co-occupancy and fixture implementation are NOT APPROVED.** Protected runtime is **3e7c7c4**; its index SHA-256 remains `42b40f7c1ac73c4958d5d50f3f863807b6d811741baa6aa8766565329b88d31f`. B1 and D2, their exact admission records, spawn locations, source worker, shared scheduler and production cap of two are unchanged. NPCS_ENABLED=false and VEHICLES_ENABLED=false remain exact.

No encounter actor/controller/fixture was implemented or activated. The only browser work was **detached physical site inspection with the production pilot disabled**. Therefore two-active-actor CPU/rendering/cleanup measurements are **NOT RUN**, pending approval. Stage 2's two-registered/one-active measurements are not reused as two-actor evidence.

## Independent source-backed encounter candidate

Reused the cached source search, examining 662 sidewalk ways in the existing Downtown QA window; 390 source-adjacent segments passed the conservative offline land/road/water/building/crossing filter. Selection excludes the entire approved B1/D2 ways and the failed electronics/held robotics/boutique ways. Four independent candidates remained in the nearest inspected shortlist; only the following one is proposed. No fallback or additional grant follows.

**Way w1060147818**, adjacent original nodes **9740300984 → 9740300989**, source segment **25**. Exact source tags: `{"footway":"sidewalk","highway":"footway","surface":"concrete"}`.

Original source endpoints:

- GPS **lat25.7726197, lon−80.1917048**; world X/Z **(2790.6349822111088, −765.0065218444465)**.
- GPS **lat25.7726443, lon−80.1909658**; world X/Z **(2864.7632388558022, −767.7476791439427)**.

Clipping fractions **0.36519081412227855 → 0.6348091858777214** define the proposed **20 m** centreline:

- **A = (2817.7059406046496, −766.0075673102867)**.
- **B = (2837.6922804622614, −766.7466336781025)**.

World units remain metres, X east / Z south, using the existing `+proj=tmerc +lat_0=25.765717 +lon_0=-80.219525 +k=1 +x_0=0 +y_0=0 +ellps=WGS84 +units=m +no_defs` projection. The search window is a QA selection region, not a new neighborhood or territory boundary.

Three source-interpolated **spawn proposals** were inspected; Y=0.06 is an observation subject to future runtime revalidation:

- **s3:** 3 m from A, source fraction **0.40563356988559524**, X/Z **(2820.7038915832914, −766.1184272654591)**.
- **s9:** 9 m from A, source fraction **0.4865190814122286**, X/Z **(2826.699793540575, −766.3401471758038)**.
- **s17:** 17 m from A, source fraction **0.5943664301144065**, X/Z **(2834.6943294836196, −766.6357737229301)**.

Head-on proposal uses s3 facing B and s17 facing A, initially 14 m apart. Following uses s3 and s9 facing B, initially 6 m apart. These are **new temporary fixture instances**, not relocated B1/D2 actors. [Candidate/source records](validation/phase-4b-stage3a/candidate.json) and [proposed grant](validation/phase-4b-stage3a/proposed-grant.json) retain full precision and source/model/floor hashes. They are documentation-only and are not runtime admissions.

## Access and co-occupancy status

The way has no explicit foot/access, conditional access, pedestrian one-way, bridge, tunnel, level or layer tags. The cached geometry is an ordinary concrete sidewalk, but absent access is **public-assumption-only**, not explicit permission. Topology-eligible utility fields do not grant runtime access. Flat sampled support is not surveyed layer/height evidence.

Propose **PUBLIC_SIDEWALK_LOCAL_V1 as an interpretation template only**, scoped to this exact adjacent-node clip, three spawn seeds, two existing civilian models and an isolated experiment. Neither B1's nor D2's owner decision authorizes this way. The owner must separately approve **two-actor co-occupancy** and the operating protocol, including stopped reversals/retreat on the same clip. No whole-way, road, crossing, connector, storefront, passing lane, neighboring territory or other movement profile is included. No production registry record was added.

## Detached physical evidence

[Physical browser evidence](validation/phase-4b-stage3a/physical.json) comes from the current game in an isolated-storage QA document, with npcPilot absent. Registered/active production pilots and running population drivers are all **zero**. Existing sampled actor snapshots remain unchanged and zero persistent writes are forwarded. No encounter model/rig/body is created.

For each of s3/s9/s17, the inspector repeats the complete clip at two profiles:

- Standard **0.6 m capsule, 0.615 m contact radius, 1.85 m headroom**.
- Conservative **0.955 m buffered envelope, 1.85 m headroom**, covering the existing 0.66 m passive square and skin.

All six sweeps pass: **135 endpoint-inclusive centres per sweep**, spacing ≤**0.149254 m**, sixteen rim checks plus centre support (**2,295 support queries per sweep; 13,770 overall**). Floors remain **Y0.06**. There are zero unsupported samples, wall/furniture contacts, low-headroom findings, step discontinuities or bidirectional wall-resolution corrections. Both endpoint turn disks pass. Fourteen nearby collider records are included; this is not an empty-index clearance assumption.

Chunk **11_-4.json** is loaded with surfaces ready, floor data, mapped group and mapped collision index present. Its floor/density source hashes are recorded. The full buffered map capsule lies on existing land, with **zero rendered-road, water and building-footprint overlap**, and no crossing way within the reviewed margin.

All three exact seed points are supported and statically clear. Snapshot dynamic checks find no nearby actor; the existing player is on another level, roughly 374–385 m away horizontally. These are **snapshots**, not future spawn permission. Real fixture admission must repeat source proof, every physical sample, current collision/readiness, model bounds, player exclusion and **peer/pending-reservation clearance before each activation**.

This establishes sampled static readiness for the selected profiles. It does **not** establish safe live two-actor movement, passing width, animated bounds in every pose, future dynamic clearance or failure recovery. Repeated sweeps of the same surface are not simultaneous NPC tests.

## Proposed isolated fixture — design only

Use a separate save-isolated QA document, built from the actual game and pinned runtime, with **production npcPilot disabled**. Do not patch B1/D2 coordinates, reuse their instances, relabel their IDs or alter their registry. Temporary slots **E_A / E_B** use existing **civ_m1 / civ_m2** model files. The experimental document has at most **two** managed actors, including pending/warming/hidden actors; the production cap remains two and its routes remain untouched.

After approval, use one shared scheduler/frame driver, the existing 20 Hz bounded motor, existing walk/idle assets, per-instance native-stride measurement, private passive bodies, source verification and exclusive cleanup. Warm both temporary rigs invisibly and validate current skinned bounds before exposure; separate successful Stage 2 rig tests do not approve a new two-body encounter. Do not activate legacy civilians, traffic, police, factions or missions.

The source-backed centreline is single-file for this proposal. **Do not invent lateral passing lanes or offsets.** Scalar order cannot exchange on one line without overlap. Head-on success means safe stopping and an explicitly approved retreat/recovery protocol, not walking through or past a partner.

### Required cases and expected behavior

1. **Head-on:** E_A starts s3→B, E_B s17→A. Both source/body-admitted and visible before release. Anticipation requests natural braking; the hard peer-body guard remains authoritative. Record actual separation, speed, route scalar, clip, support, reservation and yield transitions. Both must stop without overlap, snapping, pushing or leaving the clip.
2. **Following:** E_A s3→B behind E_B s9→B. Both walk at their existing pace; then the leader is asked to brake/idle through a fixture stop signal, without position writes. The follower brakes behind it. A forward-clear leader must not freeze just because a follower is behind; when it resumes and the gap clears, the follower releases after hysteresis.
3. **Stopped/yielding:** exercise unequal arrival times, stationary peer, near-threshold distance jitter and deterministic interval priority. No rapid stop/start oscillation, repeated despawn or body filtering of all pilot peers. Hard overlap denial overrides any priority.
4. **Blocked passage:** hold the leader or use normal player movement to block the clip. Both NPCs retain route/support and wait safely. Never move the player from the controller. Clearing the blocker must permit measured, latched recovery without source departure.
5. **Head-on recovery:** after both stop, a supervisor may request **stopped, rear-clear reversals away from each other toward A/B**, only if that maneuver is explicitly approved. Use existing gradual turning and acceleration; do not write positions or reverse a moving actor. The directional yield policy must allow movement away from a peer while retaining hard clearance. Hold at entry endpoints to prevent an immediate repeated head-on bounce. If player/actor/support blocks the retreat, remain held; never force a passing solution.
6. **Failure/lifecycle:** loss of required surfaces hides/holds the affected actor and disables its body. Restore only after source/readiness/support/bounds/dynamic checks. Test pending cancellations, timeouts, one failed model/admission, three complete leave/return or teardown/recreate cycles, document exit and no stale generations/duplicate resources. No replacement actor or route is substituted.

Scenario reset is cleanup followed by newly admitted temporary instances at approved seeds, **outside timing windows**. It is not teleportation of live actors. Player staging/input is QA-only and storage-isolated. No new obstacle/building geometry is needed.

## Confirmed code limitations and required implementation review

Source inspection of 3e7c7c4 finds `geographicPilotPeerYield` reacts to any nearby same-level peer within `3.2 + speed×0.3` m. It lacks an ahead/behind test: a close following pair can mutually wait. The current motor flips direction at endpoints, not a reviewed mid-route retreat. These are **code limitations to address before testing**, not fabricated observations of a live encounter.

The existing factory also starts at a midpoint, pins B1/D2 digests, permits one actor per admitted route and contains D2-specific warm-up/profile handling. The source worker's production spawn rule verifies a midpoint. Simply changing IDs/cap or feeding two seeds into those checks would not be a valid encounter implementation.

Required separately approved batches:

- **Fixture authority:** new experimental grant/manifest with exact source geometry, co-occupancy max two, models, seed fractions and allowed maneuvers. It must not be consumed as a third production record. Keep production B1/D2 midpoint/one-per-route checks unchanged. Verify experimental seed fractions against the source independently rather than treating a midpoint proof as spawn authorization.
- **Reusable actor adapter:** small reviewed extraction/parameterization for body profile, validated initial scalar/direction and trusted fixture-only grant provider. Defaults must preserve production behavior. Reuse current source/physical/dynamic/animation/cleanup logic, rather than duplicating an unguarded actor loop or copying a live production actor to the site.
- **Peer policy adapter:** direction-aware following, swept interval occupancy, deterministic wait priority and explicit stopped retreat state. Include all peer bodies and pending reservations; exclude self only. Keep player exclusion, static/headroom support and hard peer clearance at least as conservative as Stage 2. Do not silently change production peer rules merely to pass the fixture.
- **Scheduler/lifecycle:** one driver, two-slot hard cap counting pending/hidden instances, one global admission job, generation-safe abort/settlement and bounded reservations. Preserve shared geometry/material/texture/animation ownership. A common source identity proof may be reused only under the new co-occupancy grant; it is not B1/D2 permission. Each actor still needs its own model/profile and dynamic admission.
- **Instrumentation/tests:** actor/clip/root/body counters, projected route distance, collisions/support, minimum separation, direction, yielding reasons, reservation age, readiness events and private resource attribution. Keep diagnostics outside saves and normal UI. Prove default/legacy and original B1/D2 admission/behavior unchanged.

No batch above is implemented in this preparation. No generic arbitrary-way URL loader, production encounter flag, third slot or controller is added.

## Genuine zero/one/two-active measurement protocol — NOT RUN

Approval and a functioning isolated fixture are prerequisites to these measurements. Current Stage 2 two-slot observations had **one** active actor; they cannot satisfy this gate. Do not extrapolate two-actor CPU/memory from one actor or sum percentiles.

Use matched **fresh documents**, one game world per sample, same browser/hardware, viewport/DPR, original graphics quality, camera, fixed day/weather, source hashes and loaded cell set. Do not repeat the earlier multi-world-in-one-document crash pattern. Record hardware when available and any unavailable metrics. No global lighting, quality, renderer or cache ownership changes to force a pass.

Conditions: **0 active**, **1 active civ_m1**, **1 active civ_m2**, **2 genuinely active/visible actors**. Use the approved source seeds and the same experiment configuration. Run at least three comparisons per condition, alternating order to expose warm-cache/compilation/GC variance. Distinguish cold source/model/admission/build from warm actor updates and rendering.

Before each timed window, assert the requested **actor roots, visible rigs and enabled bodies**, successful independent profile/source admission, no pending build, current support and actual simulation updates for every participant. Two registered slots, two warming objects or one hidden actor do not count as two active actors. For walking windows require both distance deltas and walk clips, not only update counters.

Record separate **following/moving**, **head-on braking/turning**, and **both-stopped/yielding** workloads. Begin only after both requested instances are ready; do not let the first admitted actor wander while the second loads. Warm shaders/poses outside timing. On the 20 m clip use short steady-motion windows clear of endpoints (e.g. three simulation seconds), reporting actual frame count/wall duration. Repeat admitted scenarios when more samples are needed; never stretch the route or teleport actors inside a timing window to obtain 300 frames.

Capture frame p50/p95/p99/max, per-actor motor/awareness/animation CPU, shared scheduler overhead, **separately timed support/static/peer collision queries**, source/admission/build/cleanup CPU and elapsed latency, render CPU, draw calls, triangles, programs, geometry/texture counts, heap estimates, long tasks/GC where observable and streaming events. Measure GPU timing only if available; do not relabel CPU/RAF timing as GPU time. Use identical instrumentation across controls and note its overhead.

Attribute owned driver buffers, cloned materials, skeleton/bone-texture buffers with alias deduplication, and separate engine-shared model textures/geometry. Zero owned instance resources after cleanup must coexist with intact shared assets. Run three lifecycle cycles and a separately scoped longer local session; report any growth, first-visit cache allocation and uncertainty rather than disposing shared resources to force a plateau.

Existing proposed 3 ms p95/5 ms p99 manager+animation and 5% frame-delta ideas remain **unapproved**. Report observations and causal uncertainty; do not waive PERF-2B or existing geographic/streaming/memory holds. Formal performance acceptance remains blocked if shader/cache/GC state or two-active counting cannot be established reliably.

## Validation, rollback and remaining blockers

New preparation files are only `prepare_stage3a_encounter.py`, `validate_stage3a_preparation.py`, the **actor-free** `/tools/qa-stage3a-site.html` inspector, this report and evidence. The inspector reuses existing physical probes; it does not instantiate an encounter manager, rig or body. [Site capture](validation/phase-4b-stage3a/site-inspection.png) shows the inspected existing environment, not an implemented encounter.

**Fresh regression results: 23/23 geographic checks PASS; production two-admission, shared scheduler, peer/physical and detached probe checks PASS.**

The saved-evidence validator checks exact raw nodes/tags/GPS/fractions, all six sampled sweeps and three spawn snapshots, unapproved status, zero registered/active pilots, and byte equality of runtime/registry/worker with 3e7c7c4. Existing two-admission, scheduler, peer/physical probe and geographic regressions are preserved; logs are under [validation/phase-4b-stage3a](validation/phase-4b-stage3a/). No B1/D2 spawn or source record is changed. Reverting this preparation commit removes documentation/tools only; it does not alter production or browser saves.

**Remaining blockers:** explicit new route/access grant; two-actor co-occupancy and maneuver approval; fixture implementation approval; reviewed seeded/profile/peer/recovery adapters; live two-body collision and model-bound tests; true two-active measurements and cleanup acceptance. Passing static probes does not close any of these. Existing geography/access/vertical/territory/migration/lighting/no-fit/performance dependencies remain open.

### Approval request — before any implementation

Please review and explicitly approve or amend: **w1060147818 / nodes 9740300984 → 9740300989 / segment25 / fractions 0.36519081412227855 → 0.6348091858777214**, the exact A/B clip and s3/s9/s17 seed positions above; PUBLIC_SIDEWALK_LOCAL_V1 interpretation for that clip only; **two temporary civ_m1/civ_m2 actors co-occupying it in an isolated document**; head-on/following/stopping/blocker recovery and stopped rear-clear retreat on the same clip; and the scoped fixture/instrumentation changes described here. Production B1/D2, their admissions/spawns and the cap of two must remain unchanged.

**Stop here. No encounter fixture or Stage 3 population expansion is authorized or implemented.**
