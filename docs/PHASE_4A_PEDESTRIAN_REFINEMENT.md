# Phase 4A pedestrian refinement

Scoped to the **existing single civ_m1 pilot and the same approved Brickell segment**. Baseline: `86ffea7`. No additional population, routes, storefront entry, source admission, vehicle or gameplay-system activation.

## Exact changes

`tools/geographic-npc-pilot.js` and its exact appended index.html bundle now provide:

- **Player awareness with hysteresis.** A small directional corridor and close-range check anticipate front, side and rear approach. A blocked condition remains latched until the player is outside the larger release margin continuously for **0.8 seconds**. Waiting does not repeatedly restart a half-second walk or choose an alternative route.
- **Braking and stable waiting.** Normal approach requests deceleration at **1.6 m/s²**; actual collision/clearance failures still stop immediately. Clearing the path resumes the original direction from the current segment position. Proximity no longer calls cleanup/despawns the NPC. The previous out-of-area, deletion, page-exit and stale-async cleanup rules remain.
- **Smooth movement and endpoint pivots.** Trapezoidal distance integration averages previous/new speed rather than advancing solely with the new speed. Endpoint distance remains clamped to the same segment. Yaw velocity is limited to **2.2 rad/s**, angular acceleration to **6 rad/s²**, easing into/out of the pivot; endpoint idle pauses and the same walk/idle assets remain. Render position and yaw interpolate at frame cadence while movement remains 20 Hz, maximum two simulation steps per frame.
- **Per-instance cadence synchronization.** Animation advances according to interpolated visible distance, rather than intended motor speed. Only this rig's mixer compensates the shared walk clip's minimum playback clamp; low-speed movement is permitted to use the existing walk clip without changing shared animation thresholds. Native-to-mocap leg lengths are measured from the existing skeletons: this civilian's stride ratio is **0.749373**. Its clip pace includes that proportion, with no model scaling, deformation, replacement or new animation. Unverifiable proportions hold admission and clean any partial instance.
- **A private passive body.** One owned collision record, half-width 0.66 m and standard 1.85 m height, participates in existing player collision. Normal movement cannot walk through the stopped civilian. The NPC's movement guard uses a larger player-clearance margin so it cannot sweep that body into the player. The controller never assigns player position or velocity. It does not push, teleport or steer the player; ordinary collision stops a requested penetrating step. The collider is excluded from the NPC's own static probes, disabled during an unavailable-surface hold, and removed on cleanup.

The conservative 0.94 m envelope covering the collision record's corners stays on existing land and has zero intersection with the existing road surface. This changes no rendered geometry, floor, road, building, footprint, source coordinate or material.

## Preserved boundary

The same `PUBLIC_SIDEWALK_LOCAL_V1` record, exact source node pair, interpolation fractions, 20 m segment and midpoint spawn remain unchanged. `config/pedestrian-admissions.json` and `tools/npc-pilot-source-worker.js` are byte-identical to `86ffea7`. Current-source hashes, the worker check, all 135 full-route admission samples, standard-body static/headroom/support checks, actor spawn checks, streamed-cell readiness and the private one-instance lifecycle remain active.

`civ_m1` still uses `models/chars/civ_m1.glb`, existing CMU walk/idle clips and existing dressing/retargeting. No shared animation function, player-control function, renderer, lighting or quality setting is changed. Existing police, helicopter, factions, stores, combat and mission code remain outside the pilot addition. `NPCS_ENABLED=false, VEHICLES_ENABLED=false` remains exact; default and legacy pilot exclusion still pass.

## Normal-gameplay visual evidence

The QA iframe runs the existing game/animation loop and camera, with real input flags driving the unmodified player movement/collision system. Test-only setup stages the player for front, side and rear approaches; the controller does not stage or move the player. Browser storage is isolated. These are actual browser captures, not mockups or rendered edits:

![Normal first-person approach/resume view](validation/phase-4a-refinement/approach-view.jpg)

![Normal third-person walking view](validation/phase-4a-refinement/gait-view.jpg)

[Cleanup view](validation/phase-4a-refinement/cleanup-view.jpg) records the existing storefront after the final pilot removal. The captures show the same model, store, lighting and scene appearance. Still images verify appearance, not foot-contact correctness or a complete motion cycle; the time series below supplies the movement evidence. Some captures precede the final leg-proportion cadence adjustment; they are appearance evidence of the same unchanged assets, not substituted final-runtime measurements.

## Interaction and animation results

Final source-matched time series: [live.json](validation/phase-4a-refinement/live.json). Separate steady-walking observation: [gait.json](validation/phase-4a-refinement/gait.json). Reproduce the saved-data calculations with `tools/navigation/summarize_pedestrian_refinement.py`.

The normal-input tests drive W toward the NPC from the front, road-facing side and behind, then release input while standing nearby. Each case requires one actor, the same creation identity and no overlap. The NPC stops, stays stationary during the last second of the blocked observation and resumes after clearance. There is no proximity despawn, alternative point or player displacement by the controller. Unit tests additionally cover 16 normal collision approach directions, a stationary boundary player and jitter around the awareness threshold.

Final source hash: `e0ed99c0a1933cf50e18fd474a74d430f319f7822f297a38bd65969090d3f4d7`. Front/side/rear minimum separations were **1.2750 / 1.2841 / 1.2750 m**. Each final blocked interval had zero along-route movement, with one actor and the same creation count.

The complete route again visits **B,A,B**, including both 20 m legs, with all recorded positions on the approved source segment. The unavailable-streamed-surface injection holds/hides the same NPC and disables its private body; restoration resumes safely. Three leave/return cycles create exactly one actor/body at a time; final cleanup has zero actor, root and body. The existing exclusive rig resources remain bounded, and only the owned collision record is removed.

Cadence investigation identified two effects: the shared minimum clip speed and the imported skeleton's shorter stride. A pre-correction steady walk showed a median **+0.327 m/s** along-route velocity in the sampled low-vertical-motion lower toe. After measuring the native stride, that signed median is approximately **+0.028 m/s**. The corresponding median absolute value is approximately **0.122 m/s**, versus **0.331 m/s** before. These are source-matched bone-motion diagnostics (body moving above 0.7 m/s, sample gap below 80 ms, lower toe with vertical speed below 0.05 m/s), not force-plate ground truth. Natural toe pivots and lateral motion remain in the original retargeted clips; this is not a new foot-locking/IK system or a claim of mathematically zero foot motion. The major forward skating mismatch is corrected without modifying the asset.

The same idle/walk clips remain visible across the recorded transitions. There is no new authored turn clip: the endpoint uses a gradually eased pivot and the existing idle/walk blend. Endpoint corrections are at most the existing millimetre-scale clamp, not a new waypoint teleport.

## Performance and resources

Final interaction-window and steady-gait observations are retained separately. They use the local in-app browser, 1280×720 game viewport and DPR 1. The initial cold game may have selected a different existing adaptive FX scale before the test freezes adaptation; exact settings are in each JSON. No production quality setting was changed. The QA feet/stat polling itself adds measurement work; these are observations, not controlled release-budget comparisons or a Phase 2B performance waiver.

One actor owns the same 31 driver geometries, 18 per-instance materials, 11 private skeletons and zero private textures as before, plus one plain collision record and bounded awareness fields. No render mesh or material was added for the body. The fixed-size CPU histories, transition history and endpoint history remain bounded. Source verification/model caching and cleanup ownership are unchanged; shared Three.js resources are not disposed.

The final interaction window records frame p50/p95/p99 **16.7 / 33.6 / 34.2 ms**; total pilot CPU p50/p95/p99 **1.0 / 1.4 / 1.9 ms**, logic p95 **1.3 ms** and animation p95 **0.2 ms**. At that observation the existing renderer reports **4,353 geometries, 311 textures, 83 programs**, and estimated JS heap **1,286,335,776 bytes**. The independent 300-frame steady gait sample records **16.8 / 34.2 / 34.3 ms** and pilot CPU p95 **1.5 ms**. Final interaction settings were FX scale 1; the earlier appearance captures used the unchanged adaptive scale selected during cold startup. Exact final values are recorded in [summary.json](validation/phase-4a-refinement/summary.json). CPU includes safety checks and animation, not only the 20 Hz simulation step. Repeated-lap resource endpoints are in live.json; heap estimates include normal world streaming and uncollected objects, not isolated actor allocations. Global performance, GPU/GC and Phase 2B strict acceptance remain held.

## Regression results and files

- `test-pedestrian-refinement.cjs`: front/side/rear awareness, braking, stable wait, clear-time latch, boundary jitter, route bounds, source admission preservation, original collision response from 16 directions, no stationary shove, owned body cleanup and skeleton stride measurement/denial.
- Existing `test-single-npc.cjs`, source-worker tests and single-admission validator: same one-actor/default/legacy/source boundary and original runtime outside the pilot.
- **23/23 geographic checks pass**; ten affected store/facade/collision/cache/police/helicopter tests pass: logs under `validation/phase-4a-refinement/`.

`pilot-preservation.cjs` now recognizes only the exact tested current bundle or exact accepted `86ffea7` bundle, so historical scope tests can compare the prior pilot to this refinement. Unknown edits still fail, and the rest of index.html must still equal `fe46cba`. No assertion about the protected map, stores or assets was removed.

Added QA pages are `tools/qa-pedestrian-refinement.html` and `tools/qa-pedestrian-gait.html`; both use save-isolated copies. Test staging and input helpers exist only there. The runtime contains no persistent storage calls and before/after origin-storage digests remain equal. Character/placement saves and migration provenance are not rewritten.

## Commit, rollback and remaining scope

Committed separately as **Refine single pedestrian awareness and animation cadence**; the exact commit is recorded in Git history and the completion message. A fresh `?layout=geographic&npcPilot=on` document opts into the same pilot. Omit `npcPilot=on` to exclude it; legacy remains inert. A reviewed revert of this refinement commit restores accepted `86ffea7` behavior without clearing saves or reverting the original protected game systems.

No Phase 4B, additional civilian, route, connector, storefront entry, vehicle or faction/police expansion is authorized. Broader character envelopes, citywide navigation, perfect foot locking, additional crowd dynamics, and existing geography/lighting/performance dependencies remain outside this accepted one-pedestrian scope.
