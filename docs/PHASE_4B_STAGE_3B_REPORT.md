# Phase 4B Stage 3B — isolated two-pedestrian encounter

## Disposition

**Scoped experimental encounter implemented and functionally validated. Population expansion is not approved. Performance acceptance remains held.** Two genuinely active civilians can follow, brake, stop, yield and retreat safely on the approved source clip. The repeated two-actor workload has materially higher p95 frame times than zero/one actor. These results do not establish citywide scalability, a 5% guard pass, or a release budget.

Protected production runtime: **3e7c7c4**. Experimental implementation commit: **12a6457**; QA toolbar/timer correction: **fee0d85**. Production `index.html`, controller, source worker and B1/D2 admission registry remain byte-identical to that protected commit. No game entry point imports the encounter files. NPCS_ENABLED and VEHICLES_ENABLED remain false. No production NPC, route, population cap, asset, road, water, renderer, lighting, store, police, faction, helicopter, mission or save implementation changed.

## Exact experimental authorization

The separate [grant](../tools/encounter/grant.json) records the owner's Stage 3B authorization, PUBLIC_SIDEWALK_LOCAL_V1 and experimental cap two. It does not amend `config/pedestrian-admissions.json`.

- Way **w1060147818**, adjacent nodes **9740300984 → 9740300989**, segment **25**.
- Fractions **0.36519081412227855 → 0.6348091858777214**.
- A **(2817.7059406046496, -766.0075673102867)**; B **(2837.6922804622614, -766.7466336781025)**. Length 20 m.
- s3 **(2820.7038915832914, -766.1184272654591)**; s9 **(2826.699793540575, -766.3401471758038)**; s17 **(2834.6943294836196, -766.6357737229301)**.
- Source tags remain exactly `footway=sidewalk`, `highway=footway`, `surface=concrete`; there is no invented access tag. Original GPS, source fractions, projection and hashes are retained.
- Temporary E_A/civ_m1 and E_B/civ_m2 only. Head-on uses s3/+ and s17/−; following uses s3/+ and s9/+. No lateral movement, crossing, connectors or storefront entry.

Y=.06 is checked against current surfaces, not assumed as a permanent datum. The unchanged source worker verifies the complete approved source hash set, exact tags, adjacent node/GPS identity, segment index, clip interpolation and length. It still verifies the canonical clip midpoint; the fixture separately verifies each approved seed's original-source interpolation and exact registry membership. B1 proof is never substituted for this grant or D2 authorization.

## Implementation and ownership

Only new files under `tools/encounter/` implement the experiment:

- `build_adapter.py`: pins the protected factory SHA256 `dd6114ecdffe863d9d30d38719008db1a5115bf6cd6f41ecc79a9211a46ebb0c`, asserts exact patch matches and generates `actor-adapter.js`, `adapter-patches.json` and `grant-proof.js`. It never writes a production file. Regeneration and protected-byte equality are tested.
- `actor-adapter.js` / `createEncounterPedestrian`: generated QA adaptation of the protected actor. Reuses source worker, 135-sample full admission, support/headroom/collision checks, dynamic clearance, native model attachment, invisible warmup, stride measurement, motor, animation, epochs, aborts and exclusive cleanup. Both experimental profiles use the conservative .955 m circular buffered admission and invisible warming.
- `fixture.js` / `__createEncounter`: one actual shared `createGeographicPopulationScheduler`, two exact slots, serialized admission, existing 90-second lease timeout and generation cancellation. A document-wide reservation prevents concurrent fixture instances, including while actors are pending or hidden. New instances require the previous manager to be ended, with no pending jobs, roots or bodies.
- `policy.js`: fixture-only ahead/behind/opposing classification, .8-second clear hysteresis and swept peer-distance checks. A leading pedestrian is not blocked merely because a peer follows behind. Hard 1.95 m peer clearance remains unconditional.
- Retreat requires zero motor speed, a complete rear-path support/static sweep and peer swept clearance before direction reversal. A blocked rear path leaves the actor stopped. Endpoints hold; there is no sidestep or passing maneuver. Normal movement checks swept support at ≤.05 m and peers before advancing.
- `qa.html`: separate fresh game documents with storage replaced by private in-memory Maps before game scripts execute. Production `npcPilot` is absent. Existing player simulation is paused after normal startup; the experimental scheduler and visible native animation/rendering remain genuinely active. The fixture does not assign player positions or advance unrelated police/vehicle/faction simulation. Camera staging and native time-of-day selection are test controls only.
- `serve.py`: loopback-only static QA server and bounded, named JSON evidence collector. It has no browser-save or production-writing endpoint.
- `test-policy.cjs`, `test-fixture.cjs`, `validate_evidence.py`: deterministic policy, preservation, grant and saved-run validation.

**Static/dynamic ownership correction:** the first attempt correctly held E_B because the static full-route sweep encountered E_A's temporary body. [Failure evidence](validation/phase-4b-stage3b/initial-admission-hold.json) is retained. The experimental adapter now excludes only body objects owned by another registered encounter slot from permanent static-wall collection. It does not exclude arbitrary bodies, world walls, furniture or other actors. Those peer objects remain in dynamic spawn/current/swept clearance and pending reservations. This separates an authorized moving co-occupant from permanent route geometry; it does not grant passing or remove the peer guard. Production body collection is unchanged.

Per-instance ownership remains inherited: private procedural driver geometry/materials/textures and cloned skeletons are disposed; shared imported model geometry/textures, base caches, mocap clips, architectural assets, static indexes and streamed world resources are preserved. No global disposal is introduced. CPU histories are bounded to 600 numeric entries; events to 500.

## Admission and functional evidence

Each exposed actor independently passed **135 standard + 135 buffered samples**, maximum spacing **.1492537313 m**, plus final spawn/player/peer clearance and visible skinned bounds. Source verification covered **70,100,155 bytes per actor**. No route failure was bypassed. A final manual toolbar check additionally found that the original `stop` ID resolved to the browser built-in rather than the button; explicit element bindings and bounded inspection-timer cleanup correct that QA-only issue. API-driven measured teardown was already passing; the corrected manual button is independently verified with [zero roots/bodies and an ended scheduler](validation/phase-4b-stage3b/manual-teardown.json), plus a [cleanup screenshot](validation/phase-4b-stage3b/manual-teardown.png).

Final warm bounds: civ_m1 radius .544643 m, top 1.501745 m; civ_m2 radius approximately .6194–.6195 m, top 1.642880 m. Both fit the checked ±.66 m passive body and 1.85 m headroom envelope. Native stride scales are independently measured: civ_m1 **.7493731318**, civ_m2 **.8233950387**. Existing walk/idle assets are unchanged; cadence correction is per instance.

Saved functional runs:

- [Head-on](validation/phase-4b-stage3b/headon.json): both walk toward each other, brake and remain stopped; minimum sampled separation **2.7885 m**. Both stopped retreats are admitted; actors return toward opposite endpoints and stop there. No passing or route departure.
- [Following](validation/phase-4b-stage3b/following.json): both advance in the same direction; the leader stops, follower brakes, leader resumes and follower clears its latch and resumes. Minimum sampled gap **3.2505 m**; both finish walking at 1.25 m/s.
- [Failed retreat](validation/phase-4b-stage3b/failed-retreat.json): stopped leader's rear path intersects the follower, so retreat is denied. Forward recovery succeeds without moving either actor artificially. Minimum gap **3.2365 m**.
- [Surface loss/recovery](validation/phase-4b-stage3b/stream.json): a QA readiness fault forces the existing unavailable-surface branch; both rigs hide, bodies disable, movement stops, then physical/bounds checks precede recovery. This is **fault injection**, not a claim of actual tile eviction. The initial attempt to sustain loss by toggling the real ready flag was overwritten by the existing loader; that [test failure](validation/phase-4b-stage3b/initial-stream-fault-test.json) is preserved. The final fault can only make readiness stricter and never changes world geometry.
- [Source denial](validation/phase-4b-stage3b/source-denied.json): deliberately incorrect civ_m2 source hash causes source mismatch; zero actors expose. No real source file is modified.
- [Pending cancellation](validation/phase-4b-stage3b/cancel.json): cancellation occurs with a real serialized admission owner/reservation pending. Epoch cancellation and settlement leave zero jobs, actors, roots and bodies; a second fixture is denied while the first document reservation exists.
- [Three lifecycle cycles](validation/phase-4b-stage3b/cycles.json): teardown/recreate uses the same approved seeds, not live teleportation. Each cycle reaches two actors and returns to zero roots, bodies and private resources. Final renderer counts return to **2,293 geometries / 199 textures** after every cycle.
- [Policy tests](validation/phase-4b-stage3b/fixture-tests.log): ahead/behind/opposing traffic, stable jitter hysteresis, swept peer obstruction, self-only exclusion, vertical separation, exact grants, production preservation and existing scheduler cancellation/timeout guards pass.

Visual evidence: [two admitted native rigs](validation/phase-4b-stage3b/two-visible-rigs.png) and [head-on stopping](validation/phase-4b-stage3b/head-on-visual.png), captured in the actual protected world through the isolated QA camera.

All recorded functional and timed runs preserve the post-boot player XYZ snapshot and outer browser local/session storage snapshot. No writes are forwarded from the in-memory storage layer. Temporary actors are not entered into saved population records.

## Repeated true-active performance observations

Nine **fresh documents**, three per condition. Order: 0/1/2, then 2/1/0, then 0/1/2. Same browser session/hardware, approved site, camera, native renderer/postprocessing, CSS/canvas **1280×720**, DPR **1**, FX scale **1**, native hour **13**, rain, frozen clock and identical geographic cell set (**35 loaded chunks, 32 mapped cells**). No quality reduction or renderer/material override was used. Unrelated game simulation is paused consistently; one shared scheduler animates/simulates the experiment.

Browser: Chrome **157.0.0.0** in the in-app browser, Mac user-agent, **8 reported logical processors**, **16 GiB deviceMemory hint**. These are browser-reported hints, not measured physical RAM or GPU identity.

Admission, invisible 60-step idle warmup, exposure, 1.5 seconds visible warmup and acceleration to walking precede the three-second timed windows. Each moving actor advances **60 motor ticks / about 3.75 m** during timing. The independent [validator](../tools/encounter/validate_evidence.py) checks every saved frame's exact active/visible/body/walk count, source/bounds admission, actual tick/distance changes and cleanup. Two registered slots are never used as a substitute for two active actors.

Frame values below are **p50 / p95 / p99 / maximum, milliseconds**:

- **0 actors:** 16.7 / 17.6 / 17.7 / 17.7; repeated identically in all three runs, 181 intervals each.
- **1 actor:** 16.7 / 17.5 / 17.7 / 17.7 (180); 16.7 / 17.6 / 17.6 / 17.7 (180); 16.7 / 17.6 / 17.6 / 17.6 (180).
- **2 actors:** 16.7 / **32.9** / 34.3 / 34.3 (169); 16.7 / **32.7** / 33.4 / 34.3 (170); 16.7 / **33.4** / 33.6 / 33.7 (160).

The median two-actor p95 is **32.9 ms**, approximately **86.9% above** the 17.6 ms zero-actor median. This is a repeatable fixture cost, not a performance pass or evidence that two actors scale linearly. It is unrelated to changing the four facade designs: no architecture changed in this experiment.

Per-actor timed update CPU p95: civ_m1 alone **4.1–4.4 ms**; civ_m1 with peer **5.2–5.5 ms**; civ_m2 with peer **5.2–5.4 ms**. Logic p95: alone **4.0–4.2 ms**, paired **5.0–5.3 ms**. Animation p95 **.2 ms per actor**. Motor callback p95 **1.5–1.6 ms alone**, **1.6–2.0 ms paired**, inclusive of its support/collision callbacks. Shared scheduler rolling overhead p95 rounds to **0 ms** at this browser timer precision; this is not proof of zero overhead. Admission-dispatch and cleanup histories remain separately recorded.

Timed query p95: support **.1 ms/query**; complete physical check **.5–.6 ms**; static narrow-phase loop **0 ms at timer precision**; dynamic checks **.1 ms**; peer swept checks **0 ms at precision**; awareness **0–.1 ms**. These are bounded per-query histories, not total per-frame query costs. Broad-phase box collection is still inside overall logic timing and is **not separately isolated**. Motor/physical/support timings are nested: **do not add their percentiles**. Further diagnosis should separate broad-phase preparation and render/CPU scheduling before proposing an optimization. No guard was reduced to obtain these numbers.

Median full-frame calls/triangles: **2064 / 330,767** (zero), **2075 / 369,043** (one), **2085 / 405,661** (two). Programs remain stable within each timed window: **41 / 46 / 46** respectively. Full native render CPU p95 ranges **8.8–9.7 / 9.1–11.3 / 10.5–11.1 ms**. No outer-document long tasks were reported in the short windows. This is not GPU timing or exhaustive inner-frame/GC observation; GPU timing and explicit GC are unavailable in this evidence.

Per-instance construction: **1.5–2.1 ms**. Complete source/physical/model/warm admission latency: **845–1,114 ms** per actor across final timed runs; this is elapsed latency, not source-worker CPU. Cleanup: **.2–1.9 ms**. Cold startup/admission are outside steady walking measurements.

Private CPU buffers: civ_m1 **54,552 driver + 45,056 skeleton bytes**, 18 instance materials/11 skeletons; civ_m2 **54,552 + 40,960 bytes**, 17 materials/10 skeletons. Bone-matrix and bone-texture CPU backing aliases are deduplicated. Private bone textures total **11 / 21** for one/two actors and disappear on cleanup. Renderer textures: zero **177**; one **199 → 188** after cleanup; two **220 → 199**. Retained imported base-model textures are shared cache resources, not disposed actor textures. Actor-owned material texture sets remain zero.

Observed retained renderer geometries vary between fresh documents (**2273–2298**) even with the same rendered base scene/chunks, and the cause of those allocation differences has not been isolated. No synthetic identical cache state was forced. Heap estimates range approximately **899–1128 MiB** and can increase or decrease after cleanup. They include shared contexts and pending collection. Therefore these short runs **do not establish whole-world heap leak freedom or strict causal performance acceptance**. The scoped private-resource and repeated-lifecycle checks pass; existing memory/streaming budgets remain open.

Raw measurements and independent summary: [evidence directory](validation/phase-4b-stage3b/), [summary.json](validation/phase-4b-stage3b/summary.json). The later toolbar-only correction does not change the measured actor/scheduler/peer source or timing calculations; the saved imported-runtime hashes still match current files. Each performance file includes exact imported harness hashes, native renderer resources, per-frame live trace, CPU histories, construction/cleanup, heap and post-cleanup ownership.

## Regression results and limitations

- **23/23 geographic checks PASS** against baseline 4dc3b90: [log](validation/phase-4b-stage3b/geographic.log).
- **10/10 protected-system checks PASS**, including stores, collision, signs/facades, surface cache, police and Skydeck: [results](validation/phase-4b-stage3b/protected-system-tests.json).
- Existing scheduler, two-pedestrian admission, pedestrian refinement and source-worker tests PASS; new fixture/policy/preservation tests PASS.
- The normal production entry points still do not load the fixture; original default-off/legacy exclusion is unchanged by byte comparison. Production B1/D2 routes, model identities, spawns, source records and cap two are unchanged.
- Peer encounters are real co-located active rigs/bodies, not the geographically separated B1/D2 slots. Waiting jitter is additionally tested synthetically; actor positions are never teleported to manufacture it.
- Surface loss is a stricter-readiness fault test, not real tile eviction. This is one 20 m clip and short performance windows, not long-distance population or long-session memory acceptance. Paused unrelated systems are preserved by source/regression evidence, not newly accepted live mission/police behavior.
- Phase 2B strict performance acceptance, geographic/access/vertical/territory/migration/no-fit/lighting holds remain unresolved. No route or population expansion follows from this experiment.

## Reproduction and rollback

From the repository, run `python3 tools/encounter/serve.py`. Open `http://127.0.0.1:8002/tools/encounter/qa.html?case=headon` and click **Run approved encounter**. `&auto=1&batch=1` runs the fixed functional/fresh-document sequence. `?case=headon&auto=1&inspect=1` holds two admitted actors for inspection; **Release walking inspection** starts them. Closing the document or **Teardown** cancels and cleans the fixture. No production flag is added.

Repeat offline checks with `node tools/encounter/test-fixture.cjs`, `node tools/encounter/test-policy.cjs`, and `python3 tools/encounter/validate_evidence.py`. The geographic command remains `../work/geo-env/bin/python tools/run-geographic-checks.py --baseline-ref 4dc3b90`.

Normal geographic gameplay remains `?layout=geographic`; existing opt-in B1/D2 remains `?layout=geographic&npcPilot=on`; original grid rollback remains available by omitting geographic layout. None loads the experiment. Revert **fee0d85**, then **12a6457**, to remove the QA implementation in reverse dependency order; documentation/evidence and its saved-evidence validator additions may be reverted separately. Do not revert protected production commits or reset saves.

**Next decision:** retain the experimental safety foundation, hold any Stage 3 population expansion, and separately approve a focused diagnosis of the repeatable two-actor CPU/frame-tail cost before proposing optimization or more civilians.
