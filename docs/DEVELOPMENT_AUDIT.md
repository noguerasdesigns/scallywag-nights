# Scallywag Nights: Miami 2099 — Development Audit

Audit date: November 7, 2026. Audited game commit: **`59c7f650ca1b32b60ff8fad769e4a33386781afd`** (`59c7f65`). The working tree was clean when inspection began. This audit adds only this document and [ROADMAP.md](ROADMAP.md); no game code, assets, manifests, saves, flags, geometry or generated runtime was changed.

## Findings first

The repository is a substantial playable prototype with real geographic city infrastructure, a large existing asset library, walk-in businesses/lobbies, imported playable characters, Skydeck activities, a helicopter shuttle and autonomous police. It is **not a completed twelve-phase game**. The most important integration gap is that a geographic world coexists with dormant grid-based population, traffic, territory and transit systems.

Ambient NPCs and vehicles are explicitly disabled. This was an intentional earlier performance/content choice, not evidence that their code was deleted. However, disabled systems cannot be counted as currently functioning city population or traffic. The official gang matrix/territories are not implemented in this checkout. Character biographies, class names, DJ props and mission-shaped map icons do not establish missions, abilities or playlists.

No canonical roadmap existed in the audited commit. The owner supplied the official four-milestone/twelve-phase roadmap during this audit; it is now recorded in ROADMAP.md. Earlier “Police Phase 1” documentation is a feature-package name, not the official Geography Phase 1.

## Method, scope and confidence

- Inventoried all **4,377 tracked files**, source/module structure, geographic manifests, character/wardrobe/model directories and documentation. The main runtime is a single HTML file with embedded/generated module sections; there is no package.json or repository CI directory.
- Inspected the relevant runtime functions and editable sources for all twelve requested systems. Verified exact embedding of the active top-level city, police, inventory, placement and architectural source modules without running the synchronizer. `tools/miami-geography.js` and `tools/geography-inventory.js` are not exact embedded runtime modules; they are reference/diagnostic code, not an additional authoritative playable world.
- Inspected geographic coverage, building/lobby/business counts and current asset headers. Checked **1,870 binary GLB files** for magic/version/declared-length integrity. This is a structural/header check, not a visual or full skeletal audit of every asset.
- Ran all **39 Node regression files: 35 passed, 4 failed**. Ran nine selected read-only Python checks: eight passed; the historical Biscayne validator stopped on an unavailable Git checkpoint tag. An independent read-only current-data check passed the shoreline controls, river/bay join and all 567 shared floor chunks.
- Did not run builders, regeneration scripts or `validate_brickell.py`, which writes a bridge-route artifact. Did not toggle NPC/vehicle flags or move the player's live character. Existing browser screenshots/performance results are explicitly prior evidence, not a new whole-city runtime certification.
- “Confirmed code conflict” below means an identifiable execution path, not a claim that every edge case was reproduced visually. No exhaustive all-weapon/all-model/device or long-session fleet stress test was performed.

Status meanings follow ROADMAP.md. Broad system status is conservative; COMPLETE is used only for bounded subfeatures supported by evidence.

## 1. Miami map, streets, coastlines, waterways and terrain — PARTIAL

**COMPLETE — local coordinate/provenance foundation within recorded coverage.** [geodata/manifest.json](../geodata/manifest.json) defines local Transverse Mercator, metre units, X east/Z south/Y up and the source anchor. Cached OSM data, node/layer network, supplements and chunks are present. [tools/geo/osm_polygons.py](../tools/geo/osm_polygons.py) preserves multipolygon holes and holds incomplete rings. Polygon and block checks passed.

**COMPLETE — current shared shoreline topology within the tested extent.** [geodata/shoreline/miami.json](../geodata/shoreline/miami.json), [tools/geo/miami_shoreline.py](../tools/geo/miami_shoreline.py), [tools/geo/fix_biscayne_water.py](../tools/geo/fix_biscayne_water.py), and [tools/brickell-world.js](../tools/brickell-world.js) use common shoreline/floor data for the playable world and Canvas map. Current controls identify Downtown–Dodge water, separate island land, Watson/Brickell Key land and the Miami River mouth. All 567 chunk layers match the shared source geometries. Do not rebuild passing shorelines.

**PARTIAL — road/world migration and geographic coverage.** Runtime has 5,626 road records, 567 floor chunks, 801 named shared-node junctions and 17,638 checked road-surface samples. The populated-city validator passed. [tools/geo/build_brickell_runtime.py:27](../tools/geo/build_brickell_runtime.py#L27) excludes tunnels and some non-ground-layer features; it is not complete tunnel traversal. Current playable bounds are approximately X 755–7,476 / Z -2,691–2,406 metres in the local frame, not all metropolitan Miami. Roads/widths/heights are subject to source approximations. [geodata/brickell/README.md](../geodata/brickell/README.md) still flags metro, distant jail and unmapped props for placement review.

**PARTIAL — world mode and map modes.** [tools/brickell-world.js:4](../tools/brickell-world.js#L4) enables geographic mode by query; `/` is still legacy. [tools/city-map.js](../tools/city-map.js) renders live-world footprints/roads/markers with cached geometry and label collision checks. [tools/miami-map-view.js](../tools/miami-map-view.js) is a separate online Leaflet browsing layer, deliberately without projected game markers; exploring its wider Miami tiles does not expand the game world.

**PARTIAL — elevation, not surveyed terrain.** Ground/road/sidewalk heights in [tools/brickell-world.js:100](../tools/brickell-world.js#L100) are mainly fixed local surfaces, plus indexed model/deck triangles from [tools/port-collision.js:4](../tools/port-collision.js#L4). No authoritative terrain DEM pipeline was found. Runtime water levels remain bay -0.08m, river -0.35m, horizon -0.5m; connected polygons do not imply a shared physical water height. Vertical bridge/tunnel profiles and a deliberate tidal datum decision remain open. Do not change terrain to hide these limitations.

Official roadmap mapping: Phase 1, with Phase 12 streaming dependencies.

## 2. Buildings, architecture, storefronts and interiors — PARTIAL

**COMPLETE — preservation/placement of the bounded existing asset set.** [tools/architecture-library.js](../tools/architecture-library.js) extracts/reuses original triangle/UV/material data; [tools/brickell-world.js](../tools/brickell-world.js) places 35 original interactive identities, 71 skyline assemblies and 105 extra reused placements. Original source assets and Scallywag Towers remain. Tower site validation passed against the recorded Aston Martin footprint, including asset hash and no competing building.

**COMPLETE — mapped footprint fill and base manifest coverage.** [tools/mapped-buildings.js](../tools/mapped-buildings.js), [geodata/density](../geodata/density), and [geodata/ground-floors/manifest.json](../geodata/ground-floors/manifest.json) cover 4,557 mapped buildings. Ground-floor, populated-city and original architecture tests passed. This does not mean every original/custom model has a newly functional lobby.

**PARTIAL — architectural finish and interiors.** [tools/ground-floors.js](../tools/ground-floors.js) separates lower material bands, adds columns/trim and streams fitted lobbies. Counts: 3,589 new lobby specs, 388 preserved existing businesses, 580 reviewed no-fit footprints. All new room polygons fit their original footprints. Reused skyline bases are treated visually; bespoke original storefronts/landmarks retain their existing entrances. Ground-floor purpose is partly inferred from style/height/Port context, not verified real-world tenant use. Elevator/stairwell portals are details, not floor travel. Ten pilot buildings passed prior committed browser checks; all-city visual correctness remains unverified.

**COMPLETE — existing modular business catalog, as geometry/layout.** [tools/business-interiors.js](../tools/business-interiors.js) and [geodata/walkin-stores/catalog.json](../geodata/walkin-stores/catalog.json) provide 30 categories and 150 layout templates; catalog and circulation tests passed. A modeled bank, robotics shop or clinic is not automatically a transactional service/gameplay system.

Official roadmap mapping: Phases 2–3.

## 3. Doors, windows and building interactions — PARTIAL

**COMPLETE — bounded walk-in door/facade mechanics.** [tools/walkin-stores.js:5](../tools/walkin-stores.js#L5) provides proximity opening, occupancy hold, hysteresis and delayed close. Facade clipping removes actual apertures and retains upper UV/material data; oriented collision and streamed furniture support walking through. Facade/store/ground-floor tests passed, including the five existing door styles and old/new apertures.

**PARTIAL — architectural window/interior reach.** Physical lobby windows show actual furniture, but most upper-story windows remain textures and many side glazing panels are opaque architectural inserts. Not every visible window or loading shutter is interactive. No general upper-floor/elevator interaction system was found.

**PARTIAL — coexistence of entry systems.** [index.html:7714](../index.html#L7714) implements older `useDoor`/`enterInterior`/`exitInterior` transfers. [tools/skydeck-staff.js:9](../tools/skydeck-staff.js#L9) transfers into BobbyBeyond's private room. These coexist with continuous walk-in rooms. Preserve their working semantics; do not describe the entire city as seamless interiors or replace the older system during unrelated work.

Official roadmap mapping: Phase 3.

## 4. NPCs, animations and population — PARTIAL

**COMPLETE — scoped creator/import and placement capabilities.** [tools/creator/cc-core.js](../tools/creator/cc-core.js), [tools/creator/cc-ui.js](../tools/creator/cc-ui.js), imported model attachment in [index.html:3147](../index.html#L3147), and [tools/character-placement.js](../tools/character-placement.js) implement editable saved recipes, model-preserving deformation, character selection, drag/pin, duplicate/delete and undo. Imported-character, Play As, lighting, idle-pose, placement and deletion tests passed.

**PARTIAL — active city population.** [index.html:1449](../index.html#L1449) sets `NPCS_ENABLED=false`. [index.html:7967](../index.html#L7967) gates global NPC respawns/Skydeck defense; the main loop allows Skydeck residents and special police paths. [tools/skydeck-staff.js](../tools/skydeck-staff.js) and [tools/skydeck-guests.js](../tools/skydeck-guests.js) provide active staff, stationary authored Blondie/Coco, bar guests and walk/tan/pool cycles. These exceptions do not constitute citywide civilian/gang population.

**PARTIAL — geographic navigation/animation.** `ROAD_LINES`, `toPavement`, kerb steering and `stuckCheck` remain grid-based ([index.html:4571](../index.html#L4571), [index.html:4609](../index.html#L4609)); generic stuck handling/indoor hiding can relocate NPCs. Police and Skydeck have separate navigation. Static uploaded staff preserve authored poses instead of receiving all skeletal actions. This is an intentional distortion workaround, not complete animation coverage.

**BROKEN — optional lite trouser asset.** `cc/lite/m/elvs_male_trouser.glb` is **zero bytes**, while `cc/m/elvs_male_trouser.glb` is 124,576 bytes and the garment is in `cc/catalog.json`. [tools/creator/cc-core.js:29](../tools/creator/cc-core.js#L29) can select the lite path; normal high-resolution gameplay requests `lite:false`, so this is a conditional asset failure, not proof that every trouser or imported model is broken.

Official roadmap mapping: Phase 4 and character prerequisites for Phase 9.

## 5. Hover vehicles and traffic — PARTIAL

**PARTIAL — dormant vehicles/traffic.** Vehicle geometry, car driving, damage, boarding and traffic logic are present, but `VEHICLES_ENABLED=false` and guards disable traffic/boarding/roof support ([index.html:5491](../index.html#L5491), [index.html:5659](../index.html#L5659), [index.html:8312](../index.html#L8312)). Old movement/turning uses the grid; no active geographically routed hover-traffic population exists. Enabling the flag alone would be unsafe integration, not finishing transportation.

**COMPLETE — bounded helicopter round-trip mechanism.** [tools/scallywag-shuttle.js:13](../tools/scallywag-shuttle.js#L13) implements boarding, Go, automatic route legs/stops, exit and passenger following; camera look-around and rotors are present. The uploaded helicopter asset exists at `models/vehicles/scallywag-neon-helicopter.glb`; six pad footprints passed land/road/building checks. Flight can intentionally climb for obstacle clearance; not every route's visibility/clearance was newly inspected in this audit.

**PARTIAL — metro and city transfer.** Boarding, passengers, moving roof support and hatch logic exist and the isolated transit test passes. They are disabled by the vehicle flag and retain placement debt. [tools/area-travel.js](../tools/area-travel.js) provides a separate button transfer; it is not proof of physically traversing every continuous route. No general map-selected teleport-station registry/action was found; hospital/Skydeck/hatch shortcuts are separate features.

Official roadmap mapping: Phase 5.

## 6. Gangs, factions and territory — BROKEN

**PARTIAL — legacy gangs/organization editor.** [index.html:4548](../index.html#L4548) defines Southside Shootaz, Neon Saints, Chrome Owls, Ocho Kings and Scallywags. Custom/default group editing and affiliation persistence exist around [index.html:9310](../index.html#L9310). Red Notice initializes Finley/Fi/Weston and covert lore/behavior. A gang label or contract bio is not a functioning mercenary mission system.

**BROKEN — geographic territory authority.** [index.html:4748](../index.html#L4748) checks rectangular legacy zones; [tools/city-map.js:36](../tools/city-map.js#L36) draws the same rectangles. Geographic migration does not supply official neighborhood polygons. There is no `geodata/territories/` or integrated `tools/faction-ai.js` in the audited checkout. The previously supplied ownership image and off-repo faction drafts are not counted as shipped features. Official OT Boys/Dragons/The Dogs district behavior is absent.

**BROKEN — permanent alliance contract.** [index.html:5010](../index.html#L5010) treats different gang indices as hostile; `CLASHES` includes Scallywags versus Ocho Kings. `checkTrespass`, player hunts and `isSkydeckRival` do not implement the exclusive alliance ([index.html:6549](../index.html#L6549), [index.html:9274](../index.html#L9274), [index.html:8775](../index.html#L8775)). Their usual city simulation is disabled, but re-enabling it exposes incorrect rules. The lore alliance in [tools/police-command.js:11](../tools/police-command.js#L11) is not consulted by these targets.

**PARTIAL — leader/protected-area invariants.** Bully immunity/Skydeck protection are coded. `isGodTier` recognizes only `actor.char==='bully'` ([index.html:3192](../index.html#L3192)); Papo is lore/name data without equivalent runtime immunity. Playing as Bully also requires explicit player-path validation: `playerHit` checks Skydeck protection, while Play As tracks `PLAY_AS` without making `isGodTier(P)` a general guarantee. No conquest/ownership-transfer engine was found; absence of conquest is not the completed official faction system.

**NOT STARTED — integrated advanced faction simulation.** No committed persistent conflict manager with the requested lifecycle, official matrix, faction perception and bounded physical reinforcements was found. Legacy wars/hunts are partial predecessors, not that system.

Official roadmap mapping: Phase 6.

## 7. First- and third-person controls — PARTIAL

**COMPLETE — implemented desktop view switching.** [index.html:9131](../index.html#L9131) and [index.html:9288](../index.html#L9288) implement keys 1/3, first-person bone/head handling and persisted camera selection. [index.html:3761](../index.html#L3761) requests pointer lock; camera collision reuses [tools/character-placement.js:7](../tools/character-placement.js#L7). Movement/flight/aim, menu/editor blocking and transport cameras are present.

**PARTIAL — control integration/coverage.** Placement uses left/right clicks while combat uses mouse fire/aim; pointer-lock state and handler order arbitrate them. Inventory captures I, superseding the older I intel binding ([tools/inventory-ui.js](../tools/inventory-ui.js), [index.html:6715](../index.html#L6715)). Camera/interaction behavior on all uploaded poses, transport modes, input devices and gamepad/mobile configurations is not fully validated; no general gamepad mapping was found. Preserve existing controls until a deliberate input contract is approved.

Official roadmap mapping: Phase 7.

## 8. Weapons, shooting, melee and combat — PARTIAL

**COMPLETE — scoped loadout/inventory/ammo mechanisms.** [tools/inventory-ui.js](../tools/inventory-ui.js), [index.html:4446](../index.html#L4446), [index.html:4453](../index.html#L4453) and arsenal/loadout code implement selection, weapon possession, reload, ammunition display and firing. Inventory/group-weapons tests passed. Melee/combo/block, traces, bolts, damage, KO and police stunners are implemented.

**PARTIAL — inconsistent combat contracts.** [index.html:3930](../index.html#L3930) deliberately staggers ordinary free-roam gang NPCs instead of subtracting health, while `damageChar` and managed-police wrappers use damage. Player weapons and NPC war combat do not therefore share one acceptance rule. This should be resolved as a design/integration decision, not silently “fixed” during an audit.

**PARTIAL — classes.** Shooter/Brawler/Stealthy/Necro/Caster/Shape Shifter/Healer can be assigned; [index.html:8991](../index.html#L8991) stores the archetype. Class-specific powers, healing/resurrection/shapeshifting are **NOT STARTED** as a unified ability system. Existing specialty NPC logic is not an implementation for every chosen class.

Official roadmap mapping: Phase 7, with Phase 6/8 dependencies.

## 9. Autonomous police, mechs, drones and surveillance — PARTIAL

**COMPLETE — bounded command-policy core.** [tools/police-command.js](../tools/police-command.js) defines perception, witnessed-event policy, six wanted levels, finite fleet, search/decay and snapshots. Core tests passed for unwitnessed reports, occlusion, last-known tracking, dispatch caps and persistence. [tools/police-world.js](../tools/police-world.js) supplies physical road routes, camera instancing, pooled units and damage/repair. Camera cap is 160; fleet is six drones, twelve cyborgs, two mechs and one transport. This is substantially implemented and should be extended, not replaced.

**BROKEN — cyborg model integration under the default flag (confirmed code path).** [tools/police-world.js:24](../tools/police-world.js#L24) creates command cyborgs with `makeGangster` but does not explicitly dress the imported robot. [index.html:3323](../index.html#L3323) makes `registerNpc` return before dressing while NPCs are disabled. Later the command visual path reveals the rig. This can expose its generic body despite a loaded robot asset. The old war-spawn path explicitly dresses its actors; the new command path does not. Existing policy tests do not check this visual identity.

**BROKEN — stale legacy dispatch API alias (confirmed binding conflict).** [tools/police-war-response.js:23](../tools/police-war-response.js#L23) assigns `CC_GAME.policeWarResponse` to the earlier immediate war-spawn function. [tools/police-events.js:13](../tools/police-events.js#L13) later reassigns the global function to observation-gated behavior, but never refreshes that API property. The API alias can still invoke the old suspect-side spawn path. Ordinary overridden callers are observation-gated; this is a bypass/integration defect, not proof that every normal response teleports.

**PARTIAL — neighborhood force/repair and travel acceptance.** Overtown permanence falls back to nearby provisional business labels because authoritative polygons are missing ([tools/police-world.js:49](../tools/police-world.js#L49)). Mech indestructibility/Scallywag exemptions and NPC-only fear exist. Conservative building-bound LOS can over-occlude; long-distance routes can block. Full fleet landing/return and extreme-city saves require more testing. [docs/POLICE_SURVEILLANCE_PHASE1.md](POLICE_SURVEILLANCE_PHASE1.md) already records these limits.

Official roadmap mapping: Phase 8, not official Phase 1.

## 10. Playable characters, missions and storylines — PARTIAL

**COMPLETE — bounded playable import/creator selection.** [index.html:7098](../index.html#L7098), [index.html:8942](../index.html#L8942), [index.html:9017](../index.html#L9017) preserve imported model selection through Play As and editor recipes. Authored staff have a static-pose path; source uploads and optimized characters are retained. Tests for imported characters/Play As passed. User-saved characters exist in browser storage and cannot be inferred from repository files alone.

**PARTIAL — character identity/progression metadata.** Names, bios, default/custom groups, Red Notice, classes and equipment exist. Legacy brawl waves/score/upgrades are present ([index.html:4283](../index.html#L4283)); they are not character storylines. “For hire” is metadata, not a contract lifecycle.

**NOT STARTED — mission/storyline engine.** No integrated mission registry/objective state machine, quest chain, mission persistence or per-character campaign was found. Map icon type `mission` is reused for damage/fires/conflicts and must not be counted as a mission system.

Official roadmap mapping: Phase 9 is NOT STARTED in its defining capability; prerequisites are already present.

## 11. Nightclubs, DJs, playlists and activities — PARTIAL

**COMPLETE — scoped venue fixtures and Skydeck cycles.** [tools/business-interiors.js](../tools/business-interiors.js) and [tools/walkin-stores.js:27](../tools/walkin-stores.js#L27) include nightclub layouts, bars, DJ booths/consoles and lounge furniture. [tools/skydeck-guests.js:5](../tools/skydeck-guests.js#L5) contains walk/tan/swim/rejoin cycles; [tools/skydeck-staff.js:22](../tools/skydeck-staff.js#L22) places Fi and bar guests. Activities do not imply the whole city is populated.

**PARTIAL — audible ambience/social actions.** [index.html:4093](../index.html#L4093) synthesizes WebAudio effects/ambience with optional sample-loading support. Pool-party/meeting/follow/drink/fishing-like authored actions exist. [index.html:6985](../index.html#L6985) intentionally disables dance-floor flashing; this is not a defect to undo.

**NOT STARTED — recorded playlists/DJ scheduling and complete venue activities.** No `.mp3/.ogg/.wav/.m4a` files were found in the repository, and no playlist/track queue/DJ schedule implementation was found. DJ props and synthesized ambience do not satisfy that requirement. Blender/source rigs and bar stools do not establish complete hiring, tattoo, dance or purchase gameplay loops.

Official roadmap mapping: Phase 10.

## 12. Building destruction, persistence and performance — PARTIAL

**COMPLETE — scoped supported damage mechanisms.** [index.html:6664](../index.html#L6664) applies scorch/smoke state to legacy buildings. [tools/police-world.js:50](../tools/police-world.js#L50) removes existing storefront glass visibility/collision, supports bounded looting and timed repair; police camera/unit damage is integrated. Tests passed for these supported objects. General building collapse/fracture, persistent rubble/structural destruction across all mapped buildings is **NOT STARTED**. The advanced-faction debris draft is not shipped here.

**PARTIAL — persistence.** Character/group/placement stores and [tools/police-world.js:58](../tools/police-world.js#L58) persist selected world state in localStorage. This is per browser and origin: port 8000 and 8001 do not share a save store. Git commits preserve source/assets, not an individual's browser saves. No unified world schema, cloud save, export/restore contract for all systems, offline simulation or multiplayer authority was found. Destruction/stream eviction/reload combinations need acceptance tests.

**COMPLETE — existing bounded optimizations, as individual techniques.** Instancing, shared materials, spatial collision grids, streaming request limits, near/far animation, effects adaptation and light pools exist in [tools/brickell-world.js](../tools/brickell-world.js), [tools/mapped-buildings.js](../tools/mapped-buildings.js), [tools/ground-floors.js:14](../tools/ground-floors.js#L14), and [index.html:7914](../index.html#L7914). Prior committed [lobby performance evidence](validation/ground-floor-performance.json) measured 16.7ms median/33.2ms p95 and ~0.30ms lobby update at one local scene. It does not prove citywide worst-case performance.

**PARTIAL — release/memory discipline.** Floor chunks and generated mesh groups accumulate in Maps; leaving a cell hides it but does not generally dispose it ([tools/brickell-world.js:19](../tools/brickell-world.js#L19), [tools/mapped-buildings.js:2](../tools/mapped-buildings.js#L2)). New lobby shells do evict; the whole city does not. No long-travel memory plateau/maximum-fleet hardware budget or automated CI/release gate is present. CDN-hosted Three.js/loaders and fonts remain runtime dependencies. README still describes several older behaviors that conflict with actual flags/imports; it is not a reliable completion checklist.

Official roadmap mapping: Phases 11–12.

## Test results and limitations

Node v25.9.0 was used for this audit. All 39 `tools/test-*.cjs` files ran unchanged: **35 PASS, 4 FAIL**.

Failures are reproducible harness failures, not demonstrated browser crashes:

- `test-bully.cjs`: fixture lacks `TOWER.center` used by the current Bully behavior.
- `test-cast-membership.cjs`: extracted VM fixture lacks `SCALLY` for the ThaiKy migration.
- `test-character-editor.cjs`: fixture lacks `CC_GAME.importedModelFor`.
- `test-port-police-hq.cjs`: fixture lacks `geographicWorldActive`.

The remaining tests passed: architecture, Brickell/Port/mapped/store/camera collision, business catalog, deletion, imported model/Play As/lighting/idle pose, placement, loading, city water, geographic infill, ground floors, group weapons, inventory, streets/navigation map, police command/world/war response/jetpack, Red Notice, helicopter shuttle, Skydeck navigation/rules/staff, tower relocation, transit and walk-in stores. Many tests isolate functions or inspect source invariants; passing dormant-system tests does not enable those systems.

Read-only Python checks passed: OSM polygon assembly, shoreline topology failure handling, validated source block, all ground-floor rooms, all walk-in store rooms, tower site, six helipads, and populated-city overlap/road support. The full historical `validate_biscayne_water.py` failed before geographic assertions because `checkpoint-before-biscayne-water-fix-e080a97` is absent from this checkout's tags. It also contains a historical “no later business changes” assertion, so future runs need a deliberate comparison baseline. No validator was edited. Independent current-data checks passed all shoreline control points/topology/river connection and all 567 shared chunks.

Asset header scan: 1,869 of 1,870 binary GLBs have consistent headers/lengths; the zero-byte lite trouser is the exception. `.glb.txt` assets were inspected through their loaders/source inventories and existing tests, not included in that binary-header denominator. This does not certify every texture, pose, skeleton or third-party license.

## Duplicated and conflicting implementation paths

1. **Legacy/grid versus geographic world:** both intentionally retained, but gangs, walkers, traffic, metro and jail still consume legacy assumptions. Keep the rollback layer; migrate consumers through explicit coordinate contracts.
2. **Police war spawner versus command system:** global overrides disable immediate dispatch, while a captured exported alias remains stale. Consolidate authority only through a targeted, separately approved fix.
3. **Three interior paths:** continuous mapped rooms, legacy door transfers and private-network transfer. Different semantics are not inherently bugs; undocumented overlap or blocked apertures would be.
4. **HTML runtime versus editable modules:** source appears exactly embedded for active modules today, but marker-based synchronization is order-sensitive and several adapters monkey-patch earlier functions. A future change can silently revive an older override. Do not casually run all asset builders.
5. **Saved affiliation versus static cast lore:** editor affiliations, character database group labels, legacy group names and police policy names disagree. User-edited assignments must not be overwritten to make labels appear consistent.
6. **Combat and input ownership:** free-roam gang stagger, NPC health damage, command stunners, placement clicks, mouse fire and I inventory/intel each have distinct handlers. Integration tests are needed before more global event hooks.

## Systems that should not be touched in a rebuild

Preserve these working foundations. Targeted maintenance still requires a scoped change and regression checks; “preserve” does not prohibit fixing a proven defect later.

- Existing metre projection, cached OSM/node IDs, shoreline topology, island placement and shared 2D/3D geographic layer. Keep explicit elevation references and legacy rollback.
- Scallywag Towers identity/site/secret-map filtering, source architecture, existing skyline models, materials/neon/lighting and proportions. Keep source asset and migration inventories.
- Existing walk-in businesses, fitted lobby polygons, door occupancy behavior, oriented collision and furniture/light pools.
- Imported character identities, original uploads, creator recipes/wardrobe/skin/height-weight-age values, model-preserving Play As, saved edits and deletion/restore behavior.
- Authored Blondie/Coco pose preservation, bar staff/stools, Skydeck guest routines, wall/camera shields and placement/duplicate/delete/undo.
- Current helicopter model, rotor/camera behavior and tested six-pad route mechanism.
- Existing combat primitives, weapons, ammo/inventory and camera controls. Resolve conflicts through adapters/tests rather than replacing them.
- Police observation/last-known-position policy, finite fleet, physical route graph, bounded sight tests, repair/search logic and isolated QA save namespace.
- Existing localStorage keys/user saves and current deliberately disabled population/traffic flags. Do not auto-enable or clear them during cleanup.
- Existing batching, instancing, quality choices, reflection/light budgets and collision grids. Optimize verified bottlenecks without restyling the game.

## Prioritized bugs and technical risks

No confirmed whole-game blocker/P0 was established by this read-only audit.

### P1 — correctness/integration, before population or combat expansion

1. **Official factions conflict with the live territory/hostility code.** Rectangles and different-index hostility violate geographic ownership and the exclusive alliance. Default population being disabled masks rather than resolves this. Evidence: System 6.
2. **Command cyborg visual identity bypasses model dressing.** Fix the disabled-population path without globally enabling NPCs or altering the imported model. Evidence: System 9.
3. **Stale exported police dispatch alias bypasses observation authority.** Audit callers and test the public API as well as the overwritten global. Evidence: System 9.
4. **Grid consumers cannot simply be enabled on the geographic map.** Walkers/traffic/metro/jail/territory anchors have placement/navigation debt; the default `/` also remains grid mode. Evidence: Systems 1, 4–6.
5. **Leader/player combat invariants lack one contract.** Papo immunity is not implemented; Play As Bully protection and free-roam stagger versus health damage need explicit acceptance. Skydeck/gang respawn updates are gated, while the player intentionally always returns to the Skydeck. Do not undo that later user preference in favor of older generic turf-respawn requests.

### P2 — reproducibility, assets, persistence and performance

6. **Four failing harnesses and a missing historical checkpoint dependency** weaken the regression gate. Repair fixtures/baselines before calling the suite green; do not alter gameplay merely to satisfy stale fixtures.
7. **One empty lite garment asset** can fail optional lite loading. Normal high-resolution paths remain usable. Validate referenced resources and define fallback/error behavior.
8. **No general geographic chunk eviction** creates cumulative CPU/GPU memory risk on long travel. Short samples do not establish a plateau.
9. **Fragmented, origin-scoped saves** risk apparent lost characters after host/port changes; migrations and exports are incomplete. Preserve existing keys and user assignments.
10. **Vertical geography remains approximate:** flat road decks, excluded tunnels and separate river/bay offsets require an explicit data/acceptance decision. Do not fabricate surveyed terrain.
11. **Citywide finish is not verified:** 580 no-fit lobby cases and inferred categories remain, and the ten-building pilot does not cover every room/damage/streaming permutation.
12. **Runtime override/build and CDN dependencies:** preserve module ordering, distinguish diagnostics from game code, and establish supported loading/offline failure behavior before release.

### P3 — planning/content debt

13. Missions, class powers, recorded playlists/DJ scheduling and general building fracture remain absent. Treat them as future phase work, not regressions in features that already shipped.
14. Documentation/lore labels are stale: README still claims lite street models, imported replacement and jetpacks in places where current code preserves imports/disables packs. Update documentation separately after the owner accepts the audit; do not use it to overwrite current functionality.

## Recommended next work: official Phase 1 only

No feature implementation is authorized by this report. After owner review, follow the eight-step Geography and World Foundation sequence in [ROADMAP.md](ROADMAP.md#recommended-order-for-phase-1): baseline/extent and mode decision; reproducible checks; current road/shore/floor connectivity; grid-consumer inventory; vertical-data policy; owner territory registration; movement/floor/map verification; reviewed exception-based completion gate. Reuse passing shoreline and placement work rather than restarting the city.

Police/faction P1 defects should be tracked, but a “Phase 1 geography pass” must not silently become a combat, NPC, architecture or visual redesign.

## Existing features already satisfying bounded future-phase requirements

- **Phase 2:** original architecture preservation, geographic placement, footprint fill, source inventory and mapped architectural bases.
- **Phase 3:** existing business catalogs/layouts, real facade apertures, automatic proximity doors, oriented collision and physical lobby furnishings.
- **Phase 4:** imported rigs/recipes, named cast, Skydeck staff/guest state loops and character placement tools; ambient city navigation remains open.
- **Phase 5:** working reserved-pad helicopter rounds, rotor/look-around and transfer UI; dormant vehicle/train code is reusable, not accepted geographic transport.
- **Phase 6:** editable group/affiliation data and Red Notice exemption behavior; official ownership/matrix and advanced conflicts remain open.
- **Phase 7:** movement/view switching, weapons/reload/ammo, inventory, melee and combat primitives; consistent rules/opponents remain open.
- **Phase 8:** observation-based wanted/command core, 160-camera cap, physical fleet routing, mechs/drones and repair/search/save mechanisms.
- **Phase 9:** playable imported/custom characters and lore are prerequisites only. No completed storyline/mission chain exists.
- **Phase 10:** nightclub/DJ fixtures, bar/pool/tanning/social loops and synthesized ambience; playlists and venue programming remain open.
- **Phase 11:** selected browser persistence, weather/time/water, glass/scorch/repair and looting; unified persistent world and general destruction remain open.
- **Phase 12:** existing instancing/batching/grids, streamed detail/light pools, diagnostics and regression suites; reproducible release and long-session budgets remain open.

Do not rebuild these components merely because their official phase number is later. Bring them forward as tested dependencies, preserve their identities, and close only their documented gaps.
