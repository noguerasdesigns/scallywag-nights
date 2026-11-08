# Phase 4A — geographic NPC pilot admission report

**HELD BEFORE ACTIVATION. Zero pilot NPCs implemented or enabled.** November 8, 2026. Owner authorized a maximum of four NPCs, contingent on verified pedestrian access and physical support; the explicit stop condition applies. This is not a completed movement pilot or approval for Phase 4B.

## Baseline and exact changes

Protected runtime remains **fe46cba**. Starting documentation checkpoint: `53f41c0`. Production `index.html` SHA-256 remains `9117d17c4089e0196a5fd4f1ef9a696b105f647c2914faab0a26dbed9109087a`. Existing tracked runtime, tools, geographic source and models are unchanged relative to `fe46cba`; only the new offline inspector, this report, planning/dependency notes and validation evidence are added.

New `tools/navigation/inspect_phase4a.py` audits the raw cached OSM geometry in the established projection, rather than searching only prepared network edges. It calls the existing Phase 1C `access_review` and profile rules, preserves exact source way/node IDs and tags, and writes no game data or browser storage. Its normal output is a JSON report to stdout; `--check` tests admission failures and compares the committed evidence. It is never imported by the playable game and does not supply an access grant.

## Spawn and route evidence

The four approved inspection anchors remain unchanged; **no spawn position or route is approved**:

- Brickell jewelry `w435566455:0`: X/Z **2598.167326, 453.073993**. Nearest cached sidewalk **w1060152486**, 4.788 m away; 10 pedestrian ways within the 40 m inspection radius.
- Brickell boutique `w300462441:0`: **2610.644539, -38.580669**. Nearest sidewalk **w856865193**, 12.020 m away; six nearby pedestrian ways.
- Downtown electronics `w467880487:0`: **2627.951879, -842.166933**. Nearest sidewalk **w1077290135**, 5.458 m away; 15 nearby pedestrian ways.
- Downtown robotics `w300232869:0`: **2797.182605, -703.923094**. Nearest sidewalk **w1060155524**, 15.245 m away; five nearby pedestrian ways. Its `level=0` tag is preserved, not a surveyed height.

Distances are point-to-polyline distances under the existing metre projection, not traversable connector lengths. Full precision, original node IDs, complete projected way geometry, source hashes, tags and individual holds appear in [source-admission.json](validation/phase-4a/source-admission.json). No inspected pedestrian way within these four local searches has explicit public pedestrian access metadata. Existing policy classifies absent access as **public-assumption-only**, with no recorded authorization context. It may pass diagnostic topology defaults but cannot become verified runtime admission merely by passing that function. This finding is not a claim that Miami's real sidewalks are private; it is an unresolved evidence/acceptance gate in this project's current contract.

The nearest sidewalks exist in `geodata/cache/miami_osm_overpass.json` but are **absent from prepared `geodata/network.json` edges**. This corrects a limitation of the Phase 4A plan's earlier network-only search, which returned distant PortMiami matches. Those remote matches remain rejected. No source data is missing simply because it was excluded from the prepared road graph; do not re-fetch or rebuild the city to address this distinction.

No automatic relocation, endpoint snap, road-crossing shortcut, restricted route, PortMiami substitution or inferred layer junction was made. All four records retain `approvedSpawn:null`, `approvedRoute:null`, `runtimeEligible:false`.

## Models, animation and movement

Planned existing cast IDs remain `civ_m1`, `civ_f1`, `civ_m2`, `civ_f2`, respectively. Existing `buildRig`/`animateRig` select the current mocap/procedural implementation; no particular loaded clip or asset instance is claimed here because **no NPC rig was instantiated**. No imported model, animation or creator setting changed, and deleted cast records were not restored.

The proposed geographic controller, walking/turning/stopping/idle transitions, activation radius, cleanup and update loop were **not implemented** after the admission failure. Legacy `spawnCivilians`/`updateCivilians`/grid walking remain inactive; citywide `NPCS_ENABLED=false, VEHICLES_ENABLED=false` are unchanged. Existing police, helicopter, factions and Skydeck systems are preserved. No route was added to their navigation graphs.

## Physical validation and its limits

Physical activation tests are **NOT RUN for these candidate routes**, because no local route passed access admission and no exact source-backed spawn pocket/connector is approved. The Phase 3A player staging evidence does not establish a sidewalk connector or a full pedestrian route. Accordingly this report claims no complete capsule sweep, turnaround clearance, real chunk readiness, water/furniture exclusion, floor height, player yielding or movement-state pass for new NPCs.

The existing physical-probe regression passes its synthetic canopy/wall/missing-support fixtures using production collision helpers. This verifies probe behavior, not physical approval of these four source ways. Once local admission is established, validate the complete approved sidewalk segment and connector at ≤0.15 m spacing with the standard 0.6 m-radius/1.85 m body, current streamed collision, support, headroom, endpoint turns and door exclusions before any actor activates. Missing support must hold the actor, never move terrain or use grid fallback.

## Activation, rollback and preservation

**There is no new activation control yet.** `?layout=geographic&npcPilot=on` does not activate this unimplemented pilot; do not advertise it as playable. No automatic substitution or partial actor activation occurs. The zero-pilot state also applies in legacy mode.

Existing geographic development URL and rollback controls remain as documented in PHASE_3_CLOSEOUT: `?layout=geographic`, `/` or `?layout=legacy`, `&surfaceCache=off`, `&facadePilot=off`, `&storeSignLayer=off`. No runtime rollback is required for this investigation. Revert the Phase 4A inspection/documentation commit alone if needed; do not revert the protected signs, clear saves or regenerate data.

All 388 businesses, 3,589 fitted lobbies and 580 no-fit holds remain intact. No browser was opened or browser save accessed for this offline admission audit. Existing character placements, doors, store identities, first/third-person controls, police, helicopter and factions are unchanged by source comparison; focused tests below exercise their existing contracts. New live coexistence with moving NPCs is untested because no NPC was admitted.

## Performance and regression evidence

Pilot resources added to the playable scene: **zero rigs, zero geometries/materials/textures, zero controller updates**. No runtime source changes mean no new update cost is introduced. Browser frame p50/p95/p99, heap, streaming laps, movement/idle behavior and cleanup/duplicate tests are **not measured for an active pilot**, not recorded as zero or passed. Offline inspection timings are not substitutes for runtime performance. PERF-01–03 and strict Phase 2B performance acceptance remain held.

Read-only evidence:

- [Admission checks](validation/phase-4a/admission-tests.txt): source-backed four-anchor audit, no inferred access grants, direction/conditional/tunnel denial tests and disabled global flags pass.
- [Geographic gate](validation/phase-4a/geographic-tests.txt): **23/23 passed**, with original protected-source preservation checks.
- [Physical-probe regression](validation/phase-4a/physical-probe-tests.txt): passes synthetic probe fixtures, not local route certification.
- [Protected-system tests](validation/phase-4a/protected-system-tests.json): eight pass — walk-in stores, store collision, four sign corrections, Skydeck navigation, Scallywag shuttle, police command, police war response and police world.
- [Navigation preparation check](validation/phase-4a/navigation-tests.txt): **FAILS an existing migration-inventory source-hash assertion** before its later route tests. `legacy-locations.json` records index hash `5b88b393…` and brickell-world hash `70425e75…`; current hashes `9117d17c…` and `60ad754f…` exactly match protected `fe46cba`. [Preservation evidence](validation/phase-4a/preservation.json) records full hashes. This is pre-existing fixture provenance drift, not a new runtime edit. Do not silently refresh hashes or regenerate migration proposals; audit their semantic differences under preparation scope first.

Reproduce with the existing geographic Python environment:

```sh
../work/geo-env/bin/python tools/navigation/inspect_phase4a.py --check
../work/geo-env/bin/python tools/run-geographic-checks.py --baseline-ref 4dc3b90
../work/geo-env/bin/python tools/navigation/test_preparation.py
node tools/navigation/test-physical-probe.cjs
```

## Required next work before a live Phase 4A or Phase 4B

1. Review and record way-scoped pedestrian admission evidence for the specific local sidewalk candidates. Missing explicit tags must not be changed to permission by code. If source-backed local alternatives are proposed, submit their exact coordinates/IDs and access evidence; do not activate them automatically.
2. Prepare a bounded pedestrian-only local route representation directly from raw OSM geometry/node IDs without replacing the road/vehicle network, inventing joins or modifying police routing. Keep original directions, layers and restrictions.
3. Verify a spawn pocket, connector, support/chunk coverage and complete physical sweep per slot. Exact source sidewalk geometry may not coincide with currently rendered clear surfaces; report mismatches without moving buildings/roads/water.
4. Review the stale migration-inventory hashes without applying migrations or changing saves. Preserve all other access, territory, vertical, migration and no-fit holds.
5. Only after admission and physical validation, implement the approved default-off bounded controller and run the planned movement, player/store, cleanup, streaming and matched performance acceptance. Maximum four, two per area; no grid, citywide population, traffic, gang or police changes.

**Decision: stop before enabling NPCs as requested. Phase 4A movement acceptance and Phase 4B remain blocked; no performance or route hold is waived.**
