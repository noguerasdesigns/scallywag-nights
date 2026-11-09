# Phase 4A navigation unblock — candidate validation

November 8, 2026. **Preparation and physical inspection completed; all routes remain UNAPPROVED. No NPC controller or activation.** Protected runtime: `fe46cba`; starting repository checkpoint: `89348ca`.

## Source-way findings and network exclusion

The four ways exist in `geodata/cache/miami_osm_overpass.json`, with original node lists and full geometry. All have `highway=footway`, `footway=sidewalk`. `w1060152486` and `w1077290135` have `surface=concrete`; `w856865193` adds `lit=yes`, `surface=concrete`; `w1060155524` has `level=0`. None carries explicit pedestrian access, pedestrian one-way, conditional-access, bridge or tunnel tags. Missing layer is recorded as a diagnostic ground-level default, not a surveyed elevation.

`tools/geo/osm_import.py` separates ROAD_DRIVE into `roads` and ROAD_FOOT into `paths` (around lines 123–126). Its network construction is explicitly inside `if kind == 'roads'` (around lines 142–150). Consequently sidewalks are rendered/imported as paths but omitted from the prepared driving-oriented `network.json`. This is a graph-construction scope limitation, not absent OSM geometry. The current raw-source candidate representation avoids changing that graph, source tags, city import, police graph or geographic surfaces. No citywide rebuild was run.

The existing preparation access evaluator permits some absent-tag edges for **diagnostic topology only**. Phase 1C `access_review` correctly classifies these four as `public-assumption-only`, always `runtimeEligible:false`. That classification remains unchanged. Distant PortMiami matches from the earlier network-only search remain rejected.

## Proposed access policy — explicit owner approval required

**Proposal `PUBLIC_SIDEWALK_LOCAL_V1`, NOT APPROVED and NOT wired into runtime:** permit a named, reviewed local sidewalk segment under a project policy when its source has `highway=footway`, `footway=sidewalk`, ordinary outdoor ground-level street context, and no contradictory access, private/gated/indoor, construction, crossing, bridge, tunnel, level or conditional-use evidence. Absent access tags remain absent; no legal/public ownership assertion is written back to OSM.

Maintain three distinct admission classes:

1. **Explicit source authorization:** relevant `foot`/directional tags allow the intended pedestrian movement. General access and explicit foot overrides retain their original meaning; still require physical acceptance and current source evidence.
2. **Ordinary sidewalk, no explicit access tags:** eligible only for an owner-approved, way/segment-scoped project interpretation, recorded separately with policy version, original tags, source hash, exact node pair/fractions and reviewer/approval. Approval may be limited to the four segments below. It is not a citywide public-access grant.
3. **Restricted/private/uncertain:** deny or hold `no`, private, destination/customer/delivery/permit restrictions without separately reviewed authority; unresolved conditionals, unknown values, construction, indoor/gated context and ambiguous levels remain held. No generic police, faction or hover override.

Preserve pedestrian-specific one-way/directional access. A vehicle `oneway` is not automatically a pedestrian one-way. If `oneway:foot` forbids return, the proposed out-and-back fails; do not reverse anyway. Preserve original node identity and edge layer, prohibit rounded-XY joins, exclude tunnels/bridges and all road crossings in this pilot. No policy approval was inferred from the instruction to investigate. **Even approval of this policy would not approve failed physical routes, missing connectors or NPC activation.**

## Bounded candidate representation and source nodes

`tools/navigation/phase4a_candidates.py` generates [candidates.json](validation/phase-4a-navigation/candidates.json) from raw geometry in the existing metre-based projection. Each route is contained in one original adjacent-node segment, clipped to at most 20 m and at least 1 m inside that segment's endpoints. Clipped coordinates are explicit linear interpolation fractions on the original segment, not fabricated cross-connections or substituted nodes. Original IDs, full way-node sequence, exact node pair, tags, direction checks, source hashes, layer and clipping fractions are retained. No edge is inserted in the vehicle/police network. All candidates have `runtimeEligible:false`, `ownerPolicyApproval:false`.

Candidate routes and midpoint spawn proposals (X/Z metres; full precision in JSON):

- **Jewelry / Brickell**, `w1060152486`: source nodes **9740335714 → 11490984451**. Candidate **(2607.997275, 447.945820) → (2588.009034, 448.631564)**, 20 m. Proposed spawn **(2598.003154, 448.288692)**.
- **Boutique / Brickell**, `w856865193`: **9740335273 → 7989064001**. Candidate **(2622.968466, -28.958141) → (2622.348375, -48.948526)**, 20 m. Proposed spawn **(2622.658420, -38.953333)**.
- **Electronics / Downtown**, `w1077290135`: **11103124770 → 11105710866**. Candidate **(2618.085900, -836.470628) → (2638.080126, -836.951182)**, 20 m. Proposed spawn **(2628.083013, -836.710905)**. The midpoint is clear in the probe, but most of the route is obstructed; do not admit this slot.
- **Robotics / Downtown**, `w1060155524`: **9740372741 → 9740372740**. Candidate **(2781.585376, -710.984251) → (2782.427897, -693.212379)**, approximately 17.79 m. Proposed spawn **(2782.006636, -702.098315)**.

These are proposed sidewalk spawn pockets, not replacements automatically applied to the four prior storefront inspection anchors. Existing anchor-to-way minimum distances are 4.788, 12.020, 5.458 and 15.245 m, respectively. **No source-backed entrance/anchor-to-sidewalk connector is registered for any slot.** The tool records null approved connector points rather than drawing a nearest-point line across the gap. Access to the storefront is not implied by source proximity. The original jewelry and electronics staging anchors lie on existing rendered road polygons; none of the four original anchors lies on the rendered sidewalk polygon. They therefore cannot be silently reused as sidewalk spawn points. NPCs are not allowed to cross that gap, enter shops or roam between pockets.

## Complete sampled physical sweeps

A new QA-only page, `tools/qa-phase4a-navigation.html`, fetches the unmodified production document, injects detached probes into an in-memory iframe, replaces both browser storage APIs with temporary Map-backed stores, initializes geographic mode and pauses simulation. No controller is created. Original actor positions/state remain unchanged across the four sweeps. The test records production source SHA-256 **9117d17c4089e0196a5fd4f1ef9a696b105f647c2914faab0a26dbed9109087a**, exactly protected `fe46cba`.

`tools/navigation/phase4a-probe.js` reuses the existing Phase 1C stream helper, actual `CC_GAME.portGroundAt`, `resolveWalls`, `shieldRadius`/height conventions and installed mapped/infill/store/detail/door colliders. Temporary collider aggregation is synchronous and restored before yielding. No door is opened to make a route pass. Nearby room details are constructed only in the isolated test document to include furniture. This tests ground/support and exact collision helpers, not live NPC movement.

Each complete candidate includes both endpoints and both sweep directions, with centre spacing **0.1493–0.1496 m**, standard radius **0.6 m** plus 0.015 m collision skin and height **1.85 m**. Every centre has eight full-radius footprint support samples; endpoints include stationary turnaround disks and a separate stationary midpoint spawn check. The circular body has no orientation-dependent expansion; larger/alternate envelopes are not certified here.

[Raw physical evidence](validation/phase-4a-navigation/physical.json):

- **Jewelry:** 135 centre samples / 1,215 support samples. Zero unsupported points, body contacts, low-headroom findings, step discontinuities or wall-sweep corrections. Both turnaround centres/disks clear. Midpoint support **Y=0.06 m**, no body contact. Sampled physical pass; access and connector still held.
- **Boutique:** 135 / 1,215 samples. Same zero collision/support findings; both turns and midpoint clear at **Y=0.06 m**. Physical sweep alone does not clear the road-envelope warning below.
- **Electronics:** 135 / 1,215 samples. Zero unsupported/step discontinuities, but **120 centre samples with body contacts**, **97 with overhead/headroom contacts**, and maximum exact-helper correction **0.190045 m**. Contacts reference mapped collider cell `10_-4.json`; both route endpoints obstruct the standard body. Midpoint support **Y=0.06 m**, stationary midpoint clear. **HELD — physical failure**; do not move buildings, lower the body or bypass colliders. No automatic shorter/offset route substituted.
- **Robotics:** 120 / 1,080 samples. Zero sampled collision/support/headroom/step findings, both turns clear and midpoint support **Y=0.06 m**. Physical sweep alone does not clear the road-envelope warning.

Totals: **525 centre samples, 4,725 support samples**. Support heights remain 0.06 m throughout, queried with carried feet rather than selecting roofs/canopies. These are existing rendered collision levels, not surveyed terrain measurements; no elevation changed.

### Roads, water and streaming

All four swept body envelopes lie inside the existing land polygon and have **zero area intersection with existing bay/river water polygons**. No cached source crossing way occurs within 1 m of the swept body envelope. This verifies the bounded candidates against available source crossings, not every possible untagged crossing or public-access fact.

A 0.615 m-radius buffered route intersects existing rendered road-surface polygons by **0 m² jewelry, 0.095344 m² boutique, 0 m² electronics, 13.328831 m² robotics**. The latter two warnings may reflect inferred rendered road widths/overlap with sidewalk polygons, rather than deliberate source crossings. Ground support returning the sidewalk's 0.06 m does not resolve road-margin safety. **Hold boutique and robotics road-boundary acceptance pending a scoped source/rendered-width review; do not change road geometry or automatically offset the route.**

For route cells `10_1.json`, `10_-1.json`, `10_-4.json` and `11_-3.json`, the browser records loaded groups, surfacesReady, floorData, mapped groups and mapped collider indexes all present before probing. These short segments do not cross a chunk boundary. This is actual positive readiness evidence; a synthetic missing-chunk test verifies the probe holds failure. It is not live actor streaming/cleanup or load-failure acceptance.

The inspector samples circular footprint support in eight radial directions, rather than proving every point of a floor polygon continuously. Exact collider helpers are swept in steps below 0.15 m; unsampled sub-centimetre ground holes, scene geometry absent from collision indexes, all character sizes/speeds and future dynamic obstacles remain limitations. Missing storefront connectors were not invented or swept as routes.

## Migration-inventory discrepancy: semantics, not rewritten provenance

[Reproducible semantic comparison](validation/phase-4a-navigation/migration-drift.json), produced by `tools/navigation/audit_migration_drift.py`, establishes:

- The stored hashes exactly match the inventory's declared baseline **5fb397f** (also the same sources at 59c7f65), not the later runtime.
- Only three source-changing commits intervene: **eafc584** adds surface-cache ownership/release/reload/prefetch and demand-stream handling; **ddf0e81** adds four passive facades and their queue hook; **fe46cba** changes four original sign depths.
- The existing bounded literal extractor produces **identical** gangs, hatch names/coordinates, transit, extra jail/cell data, tower activities and pickup records between 5fb397f and fe46cba.
- `geoTransform`, `migrateBrickellTower` and `migrateGeographicAnchors` are **byte-identical**, with matching function hashes.

Thus the full-file hash gate is stale relative to later approved unrelated code changes. This does not prove all dynamic saved placements, runtime instance selection or all migration dependencies correct. **The inventory, its original source hashes, approvedDestination values and all 158 records are unchanged.** No migration or save read/write occurred. `test_preparation.py` still fails its historical full-file provenance assertion; do not report it passing. A future separately reviewed preparation change could add supplemental current-source/semantic evidence while preserving historical provenance; none is applied here.

## Regression evidence, reproduction and protected systems

The offline candidate builder `--check` also tests explicit foot access, private/no/destination/conditional/tunnel holds and pedestrian versus vehicle one-way semantics. The semantic drift audit and `test-phase4a-probe.cjs` exercise source identity/fractions, route length, unapproved status, endpoint inclusion, full-radius support, thin walls, low overhead obstruction, missing floor/chunk and collider restoration. These are validation tools, never imported by index.html. The **23/23 geographic checks pass**. Geographic and preservation results are recorded in [geographic-tests.txt](validation/phase-4a-navigation/geographic-tests.txt). No runtime/asset/source-geography changes or global settings are made.

To reproduce from repository root with the existing geographic Python environment:

```sh
../work/geo-env/bin/python tools/navigation/phase4a_candidates.py --check
../work/geo-env/bin/python tools/navigation/audit_migration_drift.py
node tools/navigation/test-phase4a-probe.cjs
../work/geo-env/bin/python tools/run-geographic-checks.py --baseline-ref 4dc3b90
```

Serve the repository and open `/tools/qa-phase4a-navigation.html`, then click **Run four detached sidewalk sweeps** and download the result. The page is opt-in QA only; do not load its injection in the normal game. No `npcPilot` activation control or NPC controller was added. Existing geographic/legacy/cache/facade/sign rollback controls remain unchanged.

The browser flow is QA button → fetch existing HTML/probes/candidates → isolated iframe geographic streaming → detached exact-helper sweeps → visible JSON/download. Successful source hash, storage isolation, unchanged actor snapshot and readiness evidence are in the downloaded result. There is no API backend, credential requirement or database mutation in this flow.

Preserve all stores, signs, rooms, character models, faction/police/helicopter behavior, browser saves, disabled citywide flags, legacy rollback, 580 no-fit holds and all other open dependencies. No active-NPC frame-time/heap/update-budget acceptance or Phase 2B performance waiver is claimed.

## Remaining live-activation blockers

1. Owner approval of a precise project sidewalk-access interpretation; all four retain absent-tag admission holds.
2. Electronics collision/headroom failure along the proposed segment. A future sourced alternative would require independent review/probes; none was substituted.
3. Boutique/robotics road-envelope overlap review; source sidewalk tags alone do not resolve current rendered-road margins.
4. Missing source-backed connectors from the previous storefront anchors, plus final nonblocking spawn admission (including player-distance/yield tests) for every slot.
5. Future live controller lifecycle, default-off activation, bounded updates, animation/state transitions, streaming return/cleanup and matched performance acceptance, only after routes pass and implementation is separately authorized.
6. Historical migration provenance test remains failing; semantic comparison narrows its cause without changing inventory or granting migrations.

**No route is approved and no NPC is enabled. Do not proceed to Phase 4B.** Policy approval alone cannot override the remaining physical or boundary findings.

## Git and rollback

This investigation is committed separately; its exact commit is recorded in Git history under `Validate four local pedestrian pockets without granting access`. Revert only that inspection/preparation commit to remove these new tools and documents. Protected runtime `fe46cba` needs no rollback and no browser-save reset. No production `npcPilot` flag or new runtime script import exists.
