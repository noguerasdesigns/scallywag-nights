# Phase 4A conditional closeout

Owner-approved status: **SINGLE-PEDESTRIAN FOUNDATION COMPLETE — CONDITIONAL**. This accepts the single geographic civilian and its scoped pedestrian refinement. It does not accept four NPCs, citywide navigation, new access, all character envelopes or full population performance.

## Protected baseline

Runtime baseline: **b41b96b1785dd104f27897e39741a778720ad5e8**. `index.html` SHA-256: **e0ed99c0a1933cf50e18fd474a74d430f319f7822f297a38bd65969090d3f4d7**. Original game code outside the exact pilot addition still matches `fe46cba`; `86ffea7` is the preceding functionally accepted single-NPC implementation. This closeout changes documentation only, not these runtime files, source data, admission registry or browser saves.

Protect:

- `config/pedestrian-admissions.json`: **PUBLIC_SIDEWALK_LOCAL_V1**, only way **w1060152486**, adjacent source nodes **9740335714 → 11490984451** and the exact clipped 20 m segment.
- Route X/Z **(2607.9972746621106, 447.9458200369784) → (2588.0090342339467, 448.63156385643515)**. Spawn **(2598.0031544480285, 448.28869194670676)**, verified support **Y=0.06 m**. No connector, crossing, alternative spawn or whole-way traversal is approved.
- Original source tags, GPS/node identity, CRS and current-source hash verification. The one-shot worker and full physical admission remain mandatory, not optional startup optimizations to bypass.
- All 135 endpoint-inclusive route samples, standard 0.6 m radius / 1.85 m height, footprint support, static/headroom/dynamic checks, actor/player exclusion and current streamed geometry requirements.
- **civ_m1**, the existing GLB and CMU walk/idle assets, local stride measurement/cadence, bounded motor, smooth turns, player awareness, hysteresis, passive collision and exclusive-resource cleanup.
- Single-instance lifecycle, missing-surface hold/hide/resume, pending-generation cancellation, default-off activation, legacy exclusion and `NPCS_ENABLED=false, VEHICLES_ENABLED=false`.

The Phase 4A public-sidewalk decision is a project interpretation for this exact segment, not a change to OSM access tags or a legal/public-access statement for every sidewalk. No faction, police or vehicle navigation grant follows.

## Completed functionality and evidence

[Single-NPC report](PHASE_4A_SINGLE_NPC_REPORT.md) records initial source/route/spawn admission, actual B→A→B movement, streaming hold, default/legacy exclusion, no duplicate actors and save isolation. Its historical measurements belong to that report's earlier source hash, not the refined baseline.

[Pedestrian refinement](PHASE_4A_PEDESTRIAN_REFINEMENT.md) and [final source-matched summary](validation/phase-4a-refinement/summary.json) record:

- Front/side/rear normal-input approaches: minimum separations **1.2750 / 1.2841 / 1.2750 m**, zero along-route displacement during the final blocked second, same one actor identity and no proximity despawn.
- Stable waits and clearance resumption; the controller writes no player position/velocity. The passive body uses original player collision, with no pushing or waypoint relocation by the NPC controller.
- Full **B,A,B** endpoint sequence, existing idle/walk transitions, no recorded departure from the source segment, current full physical checks and streamed support.
- Three leave/return cycles: four total creations and four cleanups, never more than one actor/root/body, final counts zero. Persistent-origin storage digests unchanged; no migration/reset.
- Existing model/animation assets and original gameplay systems preserved; normal-gameplay appearance captures and bounded cadence diagnostics remain linked in the refinement report.

The sampled lower-toe diagnostic improved after native stride correction, but it does not certify perfect foot locking or every imported skeleton. The approved envelope is the tested standard civilian only. Historical initial-pilot behavior that removed an actor on player proximity was superseded by `b41b96b`'s stable wait; retain the refined behavior for future work.

## Conditional limitations and dependency ownership

[OPEN_DEPENDENCIES.md](OPEN_DEPENDENCIES.md) retains its existing IDs and gates. This closeout narrows only the one accepted pedestrian foundation:

- **NAV-01/02, INT-01:** broader source/profile/access registration, complete physical routes, off-network entrances, crossings, alternate envelopes and failure coverage remain held. All storefront connectors remain unapproved. No grid walker activation.
- **ACCESS-01–04 / NAV-03–04:** Brickell Key destination context, Port pedestrian/vehicle/police permissions, protected Skydeck connections and aerial corridors remain separate unresolved gates. The pilot provides no override.
- **GEO-01/02 / VERT-01/02:** coverage/width uncertainty, bridge/tunnel heights, water datum and all **580 no-fit holds** remain unchanged. No road, coast, terrain or water correction is approved here.
- **TERR-01 / MIG-01–05 / QA-01:** no new territory ownership or migration. Preserve all **158 inventory records**, historical source hashes, user placements and the existing stale full-file migration assertion. Semantic investigation did not grant destinations or rewrite provenance.
- **C2-02:** interior lighting realism remains unresolved; the rejected blanket light suppression is not restored. Preserve existing stores, rooms, signs, door controllers and the protected architecture. C2-03/04 also remain held.
- **PERF-01–03 and PERF-2B:** global streaming, memory/GPU/GC, release budgets and the independent strict Phase 2B 5% acceptance remain open. Single-pedestrian success is not population performance acceptance.

Latest diagnostic single-pedestrian observations: frame p50/p95/p99 **16.7 / 33.6 / 34.2 ms**, total pilot CPU **1.0 / 1.4 / 1.9 ms**, logic p95 **1.3 ms**, animation p95 **0.2 ms**, at 1280×720, DPR1, FX1 on the local in-app browser. Estimated total JS heap **1,286,335,776 bytes** is world/context memory, not an isolated per-actor allocation. Owned sets are 31 driver geometries, 18 instance materials, 11 skeletons, zero private textures and one passive body. Shared model resources and the approximately 66.6 MB verification input must not be multiplied into speculative four-NPC performance claims. Per-actor byte attribution and worker peak memory remain unmeasured.

## Reproducibility and closeout checks

**Fresh results: 23/23 geographic checks PASS; single-NPC, pedestrian-refinement, source-worker and exact-admission regressions PASS.** Protected runtime paths (`index.html`, `tools/`, `config/`, `geodata/`, `models/`, `cc/`) have no diff from `b41b96b`; `git diff --check` passes. No new runtime/browser measurement was required for documentation-only changes.

Fresh read-only checks are saved under [validation/phase-4a-closeout](validation/phase-4a-closeout/). The existing geographic gate and affected controller/admission/source regressions are rerun without a browser or save access. Previously accepted visual/gameplay evidence remains historical source-matched evidence; no new gameplay or performance run is claimed by this documentation closeout.

Reproduce using the existing geographic Python environment:

```sh
../work/geo-env/bin/python tools/run-geographic-checks.py --baseline-ref 4dc3b90
node tools/navigation/test-single-npc.cjs
node tools/navigation/test-pedestrian-refinement.cjs
node tools/navigation/test-pilot-source-worker.cjs
../work/geo-env/bin/python tools/navigation/validate_single_admission.py
```

## Development, rollback and Phase 4B handoff

Serve the existing repository, then use `http://127.0.0.1:8001/?layout=geographic&npcPilot=on` (substitute the actual local server port). The normal Skydeck spawn is unchanged; enter street-level activation range near X2598/Z448 with at least 6 m spawn clearance. No extra map marker or teleport is added.

A fresh `?layout=geographic` document or `npcPilot=off` excludes the pilot. `/` and `?layout=legacy` retain the grid, and legacy remains inert even with `npcPilot=on`. Existing `surfaceCache=off`, `facadePilot=off` and `storeSignLayer=off` comparison controls remain independent; do not reset saves. Reverting the documentation closeout commit removes only its documents. A reviewed revert of `b41b96b` restores the older accepted movement behavior, including its less desirable proximity handling; it is not required or recommended for this closeout.

[PHASE_4B_PLAN.md](PHASE_4B_PLAN.md) is **planning only**. It proposes at most four route slots, separate per-route approvals and a shared scheduler. Only one current route admission exists. Additional NPCs, new admission records and scheduler/runtime changes require review and approval; nothing in this closeout implements Phase 4B or lifts any remaining hold.
