# Scallywag Nights: Miami 2099 — Official Development Roadmap

Recorded November 7, 2026 from the owner's externally established roadmap. Phase names, numbering and milestone grouping below are official. Status and acceptance criteria are audit recommendations based on repository commit `59c7f65`; they are not a claim that previously requested work shipped. See [DEVELOPMENT_AUDIT.md](DEVELOPMENT_AUDIT.md) for evidence and test results.

**This is a planning document. No new game features were implemented during this audit.**

## Status definitions

- **COMPLETE:** the explicitly scoped feature is implemented and supported by repository evidence/checks. It does not certify an entire release.
- **PARTIAL:** useful implementation exists, but coverage, integration, enabled behavior or validation is incomplete.
- **NOT STARTED:** no integrated implementation of the phase's defining capability was found. Assets or descriptive metadata alone do not count.
- **BROKEN:** existing behavior demonstrably conflicts with the required behavior, or an implementation cannot function as delivered. Disabled-by-choice systems are not automatically broken.

## Milestone 1 — Build New Miami

### 1. Geography and World Foundation — PARTIAL

Present: local metre-based projection, cached OSM data, geographic Brickell/Downtown/Port context, shared shoreline and water chunks, road surfaces, sidewalks, geographic building placement and collision floors. The legacy grid remains a rollback/comparison mode.

Remaining: surveyed/explicitly accepted vertical profiles, audited tunnels and transport/jail anchors, authoritative neighborhood ownership boundaries, source-data coverage/width uncertainties, and a reproducible end-to-end foundation gate. The geographic map is opt-in through `?layout=geographic`; `/` still selects the legacy grid.

Exit criteria: document the canonical world mode and supported extent; verify mainland/island/bridge connectivity and player support; distinguish approximated widths/heights from surveyed data; list all held anchors without silently moving or deleting them; preserve architecture/material identity and the rollback option.

### 2. Buildings and Architecture — PARTIAL

Present: 35 original interactive buildings, 71 original skyline assemblies, 105 additional reused placements, 4,557 footprint-derived mapped buildings and distinct mapped ground floors. Scallywag Towers remains at its recorded Aston Martin site. Skyline bases and materials are reused; bespoke landmarks retain their authored bases.

Remaining: 580 mapped footprints cannot fit a safe new room; use categories are partly inferred; citywide street-level visual review exceeds the ten-building pilot. Architectural entrance orientation/spacing must be reviewed before considering every location finished.

Exit criteria: resolve or explicitly accept reviewed lots, retain upper silhouettes/footprints, and validate all template categories and neighborhood samples without rebuilding recognizable assets.

### 3. Interactive Buildings and Interiors — PARTIAL

Present: 388 existing walk-in businesses; 30 business categories/150 layout templates; 3,589 new fitted lobby specifications; automatic doors, furniture collision and continuous entry. Older interactive interiors and BobbyBeyond's room also exist.

Remaining: older interiors still use a separate transfer system; new elevator/stairwell portals are visual details rather than functioning floor travel; many fixtures have no business/service interaction; physical room availability depends on streaming and fit.

Exit criteria: document intentional entry modes, verify door/window/camera/collision behavior under streaming and damage, and separately specify actual business interactions and vertical travel. Do not replace working storefronts just to standardize implementation.

## Milestone 2 — Bring the City to Life

### 4. NPCs and Population — PARTIAL

Present: cast and creator libraries, imported rig handling, patrol/civilian code, Skydeck staff/guests, placement/duplicate/delete controls and animation safeguards.

Remaining: ambient population is deliberately disabled; legacy walking/avoidance uses the old grid; global NPC respawn/defense updates are gated; managed police model dressing needs integration review.

Exit criteria: geographically valid navigation, bounded population budgets, coherent save/deletion behavior, imported-model identity, and observed activity without enabling old grid walkers wholesale.

### 5. Hover Vehicles and Transportation — PARTIAL

Present: vehicle models/driving/traffic code, helicopter shuttle with automatic rounds and look-around, six reserved pads, legacy metro boarding/roof/hatch code, and city/Port transfer.

Remaining: ambient vehicles/traffic and train interaction are disabled; old driving and metro/jail placement are not geographically migrated; there is no active citywide hover traffic network.

Exit criteria: real-road/flight-route integration with bridge/tunnel separation, safe boarding and floor support, bounded traffic, and one consistent transport authority. Retain the existing working helicopter.

### 6. Factions and Territory — BROKEN

Present: editable legacy gangs/custom organizations, membership, legacy intrusion/war combat, Scallywag protections, and Red Notice stealth metadata/behavior.

Conflicts: live territory checks and map overlays still use grid rectangles; official OT Boys/Dragons/The Dogs geography is absent; the exclusive Ocho Kings–Scallywags alliance is not enforced by legacy targeting. No integrated advanced faction module or uploaded ownership polygons are committed.

Exit criteria: import the owner's territory reference with provenance into the existing world coordinates; enforce the official matrix and leader protections; migrate local perception/navigation; then add bounded physical reinforcement and persistent conflicts. Do not reinterpret police lore metadata as implemented faction AI.

## Milestone 3 — Make It Playable

### 7. Player Controls and Combat — PARTIAL

Present: desktop movement, jump/sprint/flight, first/third person, pointer/mouse aim, melee/combo/block, weapons/reload/ammo HUD and inventory. Imported and created characters can be selected.

Remaining: free-roam gang damage differs from ordinary/enforced police combat; character class abilities are metadata-only; immunity/control edge cases, input ownership and geographically enabled opponents require acceptance tests.

Exit criteria: explicitly approved damage/relationship rules, consistent camera/input behavior, and end-to-end encounters across supported models, locations and transports. Do not discard the existing combat engine.

### 8. Autonomous Police and Surveillance — PARTIAL

Present: bounded camera/drone perception, observed incidents, wanted levels, command logic, physical route dispatch, cyborgs/mechs/transport, search/repair and browser persistence.

Remaining: imported cyborg dressing under the default population flag; stale legacy dispatch API aliases; approximate neighborhood repair labels; long-distance fleet arrival/landing and maximum-pool validation.

Exit criteria: observe before dispatch, no through-wall/global tracking, correct imported unit models, no legacy API bypasses, bounded fleet performance and verified save/restore/return routes.

### 9. Character Storylines and Missions — NOT STARTED

Present prerequisites: playable named/imported/custom characters, biographies, archetypes, Red Notice lore, legacy brawl/wave/score mechanics and social actions.

Missing defining capability: no integrated mission registry, objective lifecycle, character story progression, mission dependency/save model or playable storyline chain was found.

Exit criteria: implement a small complete character mission chain after core world/interaction contracts stabilize. Bios, `forHire` flags and a map icon named `mission` are not mission implementations.

## Milestone 4 — Make It a Game

### 10. Nightlife and Activities — PARTIAL

Present: nightclub/DJ fixture templates, bar/seating/pool/tanning/guest loops, Skydeck staff and synthesized sound/ambience.

Remaining: no recorded audio tracks or playlist/player system found; no autonomous DJ scheduling, citywide venue programming or complete playable activity/service loops.

Exit criteria: define actual activity interactions and audio controls/rights, connect existing venues and staff, and preserve authored poses and current lighting.

### 11. World Persistence and Environmental Systems — PARTIAL

Present: local character/group/placement saves, police/world-damage records, weather/time, water shaders, supported glass/scorch damage, bounded store looting and repair.

Remaining: fragmented browser-origin localStorage state; no unified/versioned world-save contract or offline world simulation; general building destruction/debris is not implemented; exact permanent-damage territory classification is unavailable.

Exit criteria: explicit save schema/migrations/export/restore, consistent damage/repair ownership, reload and stream-out/in tests, and environmental performance budgets. Preserve current water elevation offsets unless a separately approved geographic change justifies altering them.

### 12. Optimization and Playable Release — PARTIAL

Present: chunk visibility, geometry/material reuse, instancing, collision grids, request limits, light pools, adaptive effects, imported-asset budgets and 39 Node regression files.

Remaining: four failing harnesses, missing historical checkpoint dependency for a geographic validator, an empty optional clothing asset, retained city chunks without true eviction, no repository CI/release gate, and limited hardware/long-session performance evidence.

Exit criteria: reproducible checks, tested asset integrity/loading failures, long-travel memory plateau, device-specific budgets and end-to-end release smoke tests. No visual downgrade is authorized by this planning document.

## Recommended order for Phase 1

Only after the owner reviews this audit:

1. Record the supported geographic extent, metre axes, legacy/geographic entry modes, accepted approximations and protected asset/identity baseline.
2. Make existing foundation checks reproducible without an unavailable checkpoint tag or mutating route data; establish a small repeatable read-only smoke suite.
3. Verify the current connected mainland–Port–Brickell Key road/floor network against the existing OSM/layer data. Keep passing shoreline geometry intact.
4. Inventory all remaining grid-coordinate consumers: gang zones, walkers, traffic, metro, jail, pickups, hatches and agency anchors. Specify placement transforms/holds before changing each consumer.
5. Acquire/validate vertical data or formally retain documented approximations; resolve the river/bay datum/profile decision explicitly. Do not lift terrain to conceal water or bridge errors.
6. Register the owner's official neighborhood/territory reference for later faction use without inventing political boundaries or enabling population.
7. Verify locomotion, landing, roof support, bridge continuity, missing-chunk behavior, minimap alignment and preserved landmarks throughout the approved extent.
8. Close Phase 1 only with reviewed exceptions, source provenance, repeatable tests and committed evidence. Then progress through Phases 2–3; reuse already completed later-phase components rather than rebuilding them.

The old document title “Police Phase 1” describes an earlier feature package; it corresponds to **official roadmap Phase 8**, not Geography Phase 1. Likewise the external faction draft called “Phase 2” belongs to official Phase 6. Existing names are preserved; this roadmap disambiguates them.
