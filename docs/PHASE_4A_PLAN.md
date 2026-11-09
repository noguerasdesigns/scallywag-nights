# Phase 4A proposed plan — controlled geographic pedestrian pilot

Current owner scope supersedes the broader four-slot proposal: only the one reviewed jewelry-sidewalk segment is admitted conditionally. See [PHASE_4A_SINGLE_NPC_REPORT.md](PHASE_4A_SINGLE_NPC_REPORT.md). The other three slots remain held; do not activate them.

**Historical four-slot proposal: initially HELD before activation.** See [PHASE_4A_REPORT.md](PHASE_4A_REPORT.md) for that inspection checkpoint. The later single-NPC owner decision and implementation above supersede this status for the exact jewelry segment only. The original broader proposal below remains unapproved for expansion. Baseline: `fe46cba`; authorities: ROADMAP, PHASE_3_CLOSEOUT and OPEN_DEPENDENCIES. This plan does not approve routes or resolve Phase 2B performance acceptance.

## Scope and explicit population

Maximum **four ephemeral test NPCs**, two Brickell and two Downtown; no automatic population replacement or density expansion. Stage 0 has zero NPCs during route inspection. Stage 1 admits up to two Brickell actors after their gates pass; Stage 2 admits up to two Downtown actors after their independent gates pass. A failed slot remains empty.

Reuse existing cast recipes/rigs/animations: `civ_m1`, `civ_f1`, `civ_m2`, `civ_f2`, respectively below, at standard collision scale 1 (radius 0.6 m, height 1.85 m). Respect deleted/unavailable cast records and current model settings; never recreate deleted characters or substitute story, gang or police actors. No changes to existing animation assets, character creator or named character behavior.

Proposed geographic spawn **inspection locations**, in existing metre-based world X/Z, are the documented Phase 3A player staging points:

- Brickell jewelry `w435566455:0`, Southwest 13th Street: **(2598.167326, 453.073993)**; `civ_m1`.
- Brickell boutique `w300462441:0`, South Miami Avenue: **(2610.644539, -38.580669)**; `civ_f1`.
- Downtown electronics `w467880487:0`, Southeast 1st Street: **(2627.951879, -842.166933)**; `civ_m2`.
- Downtown robotics `w300232869:0`, Southeast 1st Avenue: **(2797.182605, -703.923094)**; `civ_f2`.

These precise locations are source-backed inspection anchors, **not approved NPC spawn pockets**. Player standing/entry evidence does not certify sidewalk access or a walkable network connector. Y must come from verified existing support, not an invented elevation. Each spawn remains held until an exterior pocket and local route pass full validation; if the exact point is in a road/aperture or lacks a source-backed pedestrian connection, hold the slot and submit a specific sourced alternative for review. Do not silently relocate it.

[Planning fixture](validation/phase-3-closeout/phase4a-candidates.json) records full precision, source hashes and `runtimeEligible:false`. Its sidewalk-only network search returned PortMiami matches 1.4–2.2 km away: **rejected**, not local routes or fallback spawns. Area labels derive from existing storefront inspection context, not invented neighborhood or faction polygons.

## Navigation gates before any actor activation

1. Review the local OSM nodes, directed edges, original way IDs, layer and access provenance through the existing navigation preparation contract. Register the exact approved exterior segment and connector. Missing tags, topology connectivity and `highway=footway` alone are not public-access approval.
2. Limit each initial route to one verified same-layer, ground-level sidewalk segment, at most 30 m per leg, out and back. No road crossings, intersections requiring unresolved permissions, bridges, tunnels, ramps, layer transitions, interiors or stairs. No river, Brickell Key, PortMiami, faction/restricted or aerial routes. Keep pedestrian and vehicle profiles distinct; never join rounded XY across layers.
3. Sweep the actual capsule along the entire connector and route at intervals no greater than 0.15 m, including endpoints and turnaround clearance; verify continuous support, ceiling/headroom, wall clearance and door swing/aperture exclusion using existing collision queries. Record actual support heights and source/collision ownership. Do not change floors, terrain, water, doors or collision to pass.
4. Require loaded, stable geographic support before spawn and each movement step. If a chunk is unavailable or a path is blocked, suspend safely at the last validated supported point; never fall back to grid kerbs, teleport through obstructions or force streaming indefinitely.
5. Verify an exterior nonblocking spawn pocket, at least 6 m from the controlled player at activation, and yield behavior that keeps storefront entry and player movement usable. Do not invent a replacement pocket when blocked. No NPC room entry in this pilot; retain automatic doors and player interactions unchanged.

NAV-01/02 and INT-01 remain dependencies. Held ACCESS-01–04, vertical, territory and migration issues are not bypassed. Existing police routes and helicopter/Skydeck navigation remain separate and protected.

## Proposed implementation boundary, only after approval

Introduce a separate opt-in bounded pilot controller; proposed URL `?layout=geographic&npcPilot=brickell-downtown`, default off and inert in legacy mode. Keep citywide `NPCS_ENABLED=false` and `VEHICLES_ENABLED=false`. The flag and controller do not exist as part of this plan.

Reuse existing rig construction/animation and collision/support adapters. Do not activate `spawnCivilians`, `updateCivilians`, `stepCivilian`, `toPavement`, `kerbPush` or `WANDER_PTS`: those retain grid assumptions and automatic population growth. Keep pilot actors outside legacy CIVS/enemy registries and their respawn/combat/traffic lifecycle. Do not disguise them as police or Skydeck exceptions to bypass disabled-population hiding.

Use a dedicated group and memory-only IDs. Respect source deletion/model settings read-only; never write character, placement, faction, police or browser-save stores. Do not alter incident, hostility, targeting, missions or existing protected actors. The pilot adds walking/yielding only; no new combat or activity behavior.

Maximum four rigs and four cached approved paths. Proposed active distance is 80 m from the player with valid loaded support; suspend/hide outside it, retaining no collision/streaming pins indefinitely. Resume only after support revalidation; no duplicate spawn on reload/stream return. Share existing assets without disposing shared geometry/materials/textures. Dispose only proven pilot-owned resources when the pilot document/controller ends.

Prefer prevalidated short paths, with no runtime citywide A*. Proposed fixed movement tick 10 Hz with interpolated transforms and normal existing rig animation; verify smoothness before acceptance. No renderer, visual quality, lighting or cache changes. Counters must expose actor count, route validity, update cost and suspend reasons without persistent save writes.

## Acceptance tests and staged approval

- Stage 0: source/provenance/access/physical evidence for every proposed spawn, route and connector; zero actors until a slot passes. Test denials for unknown/restricted/destination-only ways, layer mismatch, tunnels, missing support and unloaded chunks. No held route becomes eligible.
- Default/legacy: zero pilot actors, unchanged flags, no grid walker calls, no resource additions. All pre-existing Skydeck staff, police and helicopter behavior remain unchanged.
- Stages 1/2: enforce two/four maximum with no auto-respawn expansion. Verify endpoints, turnarounds, yielding, blocking, pause/return/reload and graceful chunk failure. Zero unsupported steps, wall penetration or duplicated actors.
- Player compatibility: first/third-person approach, automatic open/close, entry/exit at all four shops using smallest/standard/largest supported envelopes, with NPCs nearby. Door triggers/layout/signs/business identity stay intact.
- Preservation: compare browser-save values before/after; no writes or migration. Preserve deleted records. Run all 23 geographic checks and affected store/collision/asset tests; add meaningful controller/access/cap/suspension regressions when implementation exists.
- Streaming: three matched outward/return laps through both areas, checking unique actor IDs, support, room/sign reconstruction, cache on/off, no indefinite chunk pins or repeated-lap growth in pilot-owned resources.
- Performance: fixed browser/hardware/viewport/DPR/day-night/route/settings, pilot off/on alternating runs; record p50/p95/p99, pilot CPU cost, draw calls, triangles, programs, heap/resources and streaming events. Separate cold construction from steady state. Proposed local CPU target: p95 pilot movement tick ≤1 ms for four actors; this is a proposal to verify, not an approved global budget. No attributable new stalls or unbounded owned-resource growth. Keep PERF-2B and PERF-01–03 explicitly held; no claim that the global 5% guard passes.

Stop and report any required change to protected police/faction behavior, building geometry, doors, access or saves. Hold an unverified slot rather than expanding scope. Report the implemented pilot and its evidence before any broader population, interior activity, transport or Phase 4B approval. **This document authorizes no implementation; wait for owner approval.**
