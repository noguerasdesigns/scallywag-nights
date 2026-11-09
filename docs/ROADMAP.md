# Scallywag Nights: Miami 2099 — Official Development Roadmap

Recorded November 7, 2026 from the owner's externally established roadmap. Phase names, numbering and milestone grouping below are official. Status and acceptance criteria are audit recommendations based on repository commit `59c7f65`; they are not a claim that previously requested work shipped. See [DEVELOPMENT_AUDIT.md](DEVELOPMENT_AUDIT.md) for evidence and test results.

**Planning status updated November 8, 2026:** Phase 1A–1D are complete at protected runtime baseline `4dc3b90`. Phase 1 is **FOUNDATION COMPLETE — CONDITIONAL**, not fully complete or release-approved. See [PHASE_1_CLOSEOUT.md](PHASE_1_CLOSEOUT.md) and [OPEN_DEPENDENCIES.md](OPEN_DEPENDENCIES.md). Other phase statuses retain their audit meaning unless explicitly updated below. Phase 2 and Phase 3 now have separately approved conditional foundation closeouts; neither is citywide or performance acceptance. This closeout changes documentation only.

## Status definitions

- **FOUNDATION COMPLETE — CONDITIONAL:** the Phase 1 development baseline, rollback and focused validation are established; explicitly registered geographic/navigation/migration/performance holds transfer to the named future-phase gates. This does not approve those holds or certify live navigation/release readiness.
- **COMPLETE:** the explicitly scoped feature is implemented and supported by repository evidence/checks. It does not certify an entire release.
- **PARTIAL:** useful implementation exists, but coverage, integration, enabled behavior or validation is incomplete.
- **NOT STARTED:** no integrated implementation of the phase's defining capability was found. Assets or descriptive metadata alone do not count.
- **BROKEN:** existing behavior demonstrably conflicts with the required behavior, or an implementation cannot function as delivered. Disabled-by-choice systems are not automatically broken.

## Milestone 1 — Build New Miami

### 1. Geography and World Foundation — FOUNDATION COMPLETE — CONDITIONAL

Phase 1A–1D establish the existing metre-based geographic Miami development world, legacy rollback, repeatable 23-check geographic gate, inactive navigation contracts, all 158 legacy-location reviews, representative physical validation and a bounded/reversible surface-geometry cache. Existing cyberpunk architecture and protected gameplay systems remain intact. Protected runtime baseline: `4dc3b90f75b0ffa60b7d71e9ef15e84fb598c8ec`.

Development: `http://127.0.0.1:8000/?layout=geographic` when serving the repository on port 8000 (use the same path on another local server port). `/` and `?layout=legacy` retain the grid. `?layout=geographic&surfaceCache=off` retains geographic mode while disabling surface-cache release, yielding and prefetch. URLs are mode selections, not a claim that a server is running.

Conditions: routes remain unapproved where held; access/direction/layer, complete physical navigation, vertical/tunnel data, the river/bay datum, territory registration, remaining location/instance migrations, mapped/shared retention, cold-streaming budgets and GPU plateau evidence remain open. [OPEN_DEPENDENCIES.md](OPEN_DEPENDENCIES.md) assigns lead phases and consumer gates, including Phases 4, 5, 6, 8, 11 and 12. No population/vehicle activation, migration, boundary ownership or budget approval follows from closeout.

Transition: Phase 2 Buildings and Architecture can safely begin **conditionally after separate authorization**, using this baseline and scoped architectural review. It must preserve established geography, recognizable models/materials and functioning stores/characters/police/helicopter systems; pull forward a dependency only with explicit scope approval, or hold the dependent change. No Phase 2 implementation is included here. Prior reports remain historical evidence; this closeout supersedes their administrative “Phase 1 closure blocked” wording only, without resolving their technical findings.

### 2. Buildings and Architecture — ARCHITECTURE FOUNDATION COMPLETE — CONDITIONAL

Present: 35 original interactive buildings, 71 original skyline assemblies, 105 additional reused placements, 4,557 footprint-derived mapped buildings and distinct mapped ground floors. Scallywag Towers remains at its recorded Aston Martin site. Skyline bases and materials are reused; bespoke landmarks retain their authored bases.

Remaining: 580 mapped footprints cannot fit a safe new room; use categories are partly inferred; citywide street-level visual review exceeds the ten-building pilot. Architectural entrance orientation/spacing must be reviewed before considering every location finished.

Owner-approved conditional closeout: Phase 2A–2C establish the existing architecture foundation, four-ID passive pilot and representative validation. Protected runtime `ddf0e81`; inspection checkpoint `d2c17de`; Phase 2C evidence `ef5db3e`. This is not citywide architectural or performance acceptance. C2-01–04, all 580 no-fit holds, geographic/access/navigation/vertical/migration restrictions and the strict Phase 2B performance hold remain registered in OPEN_DEPENDENCIES.md. Phase 3A is authorized only for the four existing jewelry/boutique/electronics/robotics stores; no new interior system or expansion follows.

### 3. Interactive Buildings and Interiors — INTERACTIVE INTERIOR FOUNDATION COMPLETE — CONDITIONAL

Owner-approved conditional closeout: protected runtime **`fe46cba`** retains the four corrected original signs and functioning jewelry/boutique/electronics/robotics interiors. Phase 3A records 24 first/third-person, multi-size player entry/exit cases. Phase 3B diagnoses sunlight reaching floors despite opaque shell blockers under default shadowing, but establishes no safe production correction. Blanket directional-light suppression was rejected because it removes valid frontage illumination and darkens other rooms. See [PHASE_3_CLOSEOUT.md](PHASE_3_CLOSEOUT.md), [PHASE_3A_REPORT.md](PHASE_3A_REPORT.md) and [PHASE_3B_REPORT.md](PHASE_3B_REPORT.md).

C2-02, all 580 no-fit holds, unverified interiors/navigation and the independent Phase 2B strict performance acceptance remain open. Interior lighting realism, citywide navigation and every interior are not complete. No Phase 3C or citywide interior rollout is authorized.

Present: 388 existing walk-in businesses; 30 business categories/150 layout templates; 3,589 new fitted lobby specifications; automatic doors, furniture collision and continuous entry. Older interactive interiors and BobbyBeyond's room also exist.

Remaining: older interiors still use a separate transfer system; new elevator/stairwell portals are visual details rather than functioning floor travel; many fixtures have no business/service interaction; physical room availability depends on streaming and fit.

Exit criteria: document intentional entry modes, verify door/window/camera/collision behavior under streaming and damage, and separately specify actual business interactions and vertical travel. Do not replace working storefronts just to standardize implementation.

## Milestone 2 — Bring the City to Life

### 4. NPCs and Population — PARTIAL

**Phase 4A — SINGLE-PEDESTRIAN FOUNDATION COMPLETE — CONDITIONAL.** Owner accepts the one-segment civilian and pedestrian refinement at runtime `b41b96b`. See [PHASE_4A_CLOSEOUT.md](PHASE_4A_CLOSEOUT.md). Preserve PUBLIC_SIDEWALK_LOCAL_V1 for w1060152486 / nodes 9740335714 → 11490984451, exact admitted geometry, source/physical/dynamic guards, civ_m1, player awareness, passive collision, streaming cleanup and default-off activation. Citywide NPCS_ENABLED and VEHICLES_ENABLED remain false. This is not four-NPC, citywide navigation or population-performance acceptance; the overall Phase 4 remains PARTIAL.

**Phase 4B — TWO-ROUTE DEVELOPMENT PILOT IMPLEMENTED; BROADER POPULATION HELD.** Separately approved [Stage 2](PHASE_4B_STAGE_2_REPORT.md) retains B1/civ_m1 and adds the exact owner-reviewed D2/civ_m2 Downtown segment under the same default-off geographic npcPilot control. Global cap two, one per route; one shared driver and serialized admissions. Both actual routes have independent source/physical, B,A,B, player-yielding and cleanup evidence. They are geographically separated: two registered slots are not two simultaneously nearby actors. No third civilian, connector, citywide navigation, peer-proximity or release-performance acceptance follows. The [population plan](PHASE_4B_PLAN.md) remains historical planning beyond these approved two slots; boutique/robotics/electronics and existing migration, lighting, access and performance holds remain in OPEN_DEPENDENCIES.md. Stage 3 requires separate approval.

Owner-approved single-segment pilot: [PHASE_4A_SINGLE_NPC_REPORT.md](PHASE_4A_SINGLE_NPC_REPORT.md). Its scoped [pedestrian refinement](PHASE_4A_PEDESTRIAN_REFINEMENT.md) adds stable player yielding and per-instance cadence correction without expansion. Exactly one existing civilian can walk the reviewed Brickell sidewalk under `?layout=geographic&npcPilot=on`, after source/physical/dynamic checks. Default/legacy remain inert; citywide NPC/vehicle flags remain disabled. No other slot, storefront connector, faction or broader navigation approval is implied.

Historical pre-activation evidence: [PHASE_4A_REPORT.md](PHASE_4A_REPORT.md) records the initial hold: raw OSM local sidewalks exist but access admission and physical spawn/connector validation remain unestablished. [Navigation-unblock evidence](PHASE_4A_NAVIGATION_UNBLOCK.md) now adds bounded raw-OSM segments and complete sampled sweeps: electronics is obstructed, boutique/robotics road margins need review, and access policy/connectors remain unapproved. No actor was enabled at that inspection checkpoint. The original four-slot proposal remains in [PHASE_4A_PLAN.md](PHASE_4A_PLAN.md); current authorization is only the single segment described above. Legacy/grid and citywide NPC systems remain disabled.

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

Present: chunk visibility, geometry/material reuse, instancing, collision grids, request limits, light pools, adaptive effects and imported-asset budgets. Phase 1D adds protected hidden-surface geometry release/reload and bounded data-only prefetch. The focused geographic gate passes 23/23 checks; matched three-lap evidence and cache/collision regressions are recorded in PHASE_1D_REPORT.md.

Remaining: four historical unrelated failing harnesses, an empty optional clothing asset, retained mapped/shared/interior/collision resources without a safe whole-chunk eviction contract, no repository CI/release gate, and limited hardware/long-session/GPU performance evidence. The missing geographic-validator checkpoint issue was repaired in Phase 1A; it is not an open blocker. Cold-gap/readiness and other proposed budgets remain unapproved or unmet; surface-only eviction is not global memory stabilization. See PERF-01–03 and QA-01 in OPEN_DEPENDENCIES.md.

Exit criteria: reproducible checks, tested asset integrity/loading failures, long-travel memory plateau, device-specific budgets and end-to-end release smoke tests. No visual downgrade is authorized by this planning document.

## Original Phase 1 audit sequence and handoff

The following sequence is retained as planning history. Phase 1A–1D now supply the evidence and conditional handoff above; unfinished items remain explicit dependencies, not silently completed tasks:

1. Record the supported geographic extent, metre axes, legacy/geographic entry modes, accepted approximations and protected asset/identity baseline.
2. Make existing foundation checks reproducible without an unavailable checkpoint tag or mutating route data; establish a small repeatable read-only smoke suite.
3. Verify the current connected mainland–Port–Brickell Key road/floor network against the existing OSM/layer data. Keep passing shoreline geometry intact.
4. Inventory all remaining grid-coordinate consumers: gang zones, walkers, traffic, metro, jail, pickups, hatches and agency anchors. Specify placement transforms/holds before changing each consumer.
5. Acquire/validate vertical data or formally retain documented approximations; resolve the river/bay datum/profile decision explicitly. Do not lift terrain to conceal water or bridge errors.
6. Register the owner's official neighborhood/territory reference for later faction use without inventing political boundaries or enabling population.
7. Verify locomotion, landing, roof support, bridge continuity, missing-chunk behavior, minimap alignment and preserved landmarks throughout the approved extent.
8. Record reviewed exceptions, source provenance, repeatable tests and committed evidence. Phase 1 is now conditionally closed through PHASE_1_CLOSEOUT.md; proceed to separately authorized Phase 2–3 work within its gates, reusing existing later-phase components.

The old document title “Police Phase 1” describes an earlier feature package; it corresponds to **official roadmap Phase 8**, not Geography Phase 1. Likewise the external faction draft called “Phase 2” belongs to official Phase 6. Existing names are preserved; this roadmap disambiguates them.
