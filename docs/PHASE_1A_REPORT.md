# Phase 1A — Geographic World Stabilization

Date: November 7, 2026. Baseline: `4ab6327` and the official [ROADMAP.md](ROADMAP.md) / [DEVELOPMENT_AUDIT.md](DEVELOPMENT_AUDIT.md).

**Result:** the existing geographic world is verified as the canonical **development entry point**, `/?layout=geographic`. The existing `/` and `/?layout=legacy` modes remain unchanged as legacy/rollback entry points. This phase does not redirect the root URL, rebuild the city, enable population/traffic, or approve Phase 1B.

Only this report and geographic test-harness files changed. The focused suite verified protected HTML, geographic data, model files and creator data were byte-identical before and after its checks. No synchronizer, map/building generator, character editor, save reset or behavior change was run.

## 1. Canonical development entry and runtime entry points

Use `http://127.0.0.1:8001/?layout=geographic` on the current local server. The URL is a workflow contract, not a newly altered game default. Keep the same host/port for a player's existing origin-scoped saves.

Seven query contracts are checked by [tools/test-geographic-entrypoints.cjs](../tools/test-geographic-entrypoints.cjs), using the actual `geographicLayoutRequested` function from [tools/brickell-world.js:4](../tools/brickell-world.js#L4):

- `/`: legacy, unchanged.
- `?layout=geographic`: geographic development world.
- `?layout=legacy`: explicit rollback.
- `?area=brickell`: existing geographic alias.
- `?layout=legacy&area=brickell`: explicit rollback wins.
- `?area=port`: does not by itself request the geographic Brickell adapter. Do not use it as the canonical geographic start URL.
- `?layout=geographic&area=port`: requests geographic mode and Port context; it is not a guarantee that the player spawns at the Port. The later Skydeck-start hook intentionally determines player arrival.

Runtime authority/entry inventory:

- **Explore/start:** [index.html:4355](../index.html#L4355), `startRun`, initializes the existing game; the final `CC_GAME.onGeographicStart` binding in [tools/skydeck-staff.js:25](../tools/skydeck-staff.js#L25) routes through `spawnOnSkydeck`. It supersedes the earlier geography-start callback. Preserve the owner's later always-spawn-on-Skydeck preference.
- **Geographic assembly:** [tools/brickell-world.js:67](../tools/brickell-world.js#L67), `buildGeographicBrickell`, reuses the source architecture and migrates anchors. It is guarded against applying the transform twice.
- **Explicit diagnostic preview:** `CC_GAME.previewGeographicBrickell` builds/streams the same world but deliberately places the QA player at the geographic spawn. It is a diagnostic action, not an alternate projection.
- **Port builder and preview:** [tools/port-world.js](../tools/port-world.js) and [tools/area-travel.js](../tools/area-travel.js) are separate builder/transfer paths. The transfer button changes position/area context and URL; it is not continuous walking or driving.
- **Character Play As / respawn / Skydeck shortcuts:** [index.html:7098](../index.html#L7098), [index.html:8801](../index.html#L8801), and `spawnOnSkydeck` use existing appearance/arrival paths. These were inspected, not rewritten.
- **Helicopter approach:** [tools/scallywag-shuttle.js](../tools/scallywag-shuttle.js) requests the existing geographic floor stream before arrival. It retains its own routing and camera behavior.
- **Periodic geographic streaming:** [tools/brickell-world.js](../tools/brickell-world.js) streams floor/building cells around the player and supplies geographic bounds/floor queries. It does not migrate every legacy system simply by being active.
- **`realmap.html`:** diagnostic OSM/imagery viewer, not the playable game.
- **Leaflet “Miami” mode:** [tools/miami-map-view.js](../tools/miami-map-view.js) is an online geographic browsing layer without game markers. Its wider coverage is not the playable extent.
- **Original-grid rollback:** original scene, constants and source assets remain; explicit legacy mode does not activate the geographic adapter.

Browser checks in the separate [tools/qa-geographic-stability.html](../tools/qa-geographic-stability.html) confirmed:

- Geographic mode activated, reported metre units / scale 1, retained 35 original interactive building identities, and had 43 floor chunks loaded at the sampled Skydeck scene. Player coordinates were approximately `(3122.897, 110, -528.059)`.
- The map API returned the **same runtime object** as the playable geographic world (`mapDataIdentity:true`).
- Explicit legacy mode booted successfully with geographic mode inactive, at approximately `(153, 110, 17)` on the original Skydeck.
- The geographic floor API returned underlying land height `0.02` at the sampled geographic X/Z. This does **not** by itself test the Skydeck deck height: the deck is supported by the existing model/solid collision path. Collision tests below cover that separate mechanism.

The user's existing play tab was not reloaded or repositioned. The QA harness invokes normal startup in its own iframe and uses the existing isolated police test namespace; it does not clear or rewrite user save stores. Normal startup still executes the game's existing initialization/migrations.

## 2. Confirmed working geographic systems

### Projection, scale and source authority

[geodata/manifest.json](../geodata/manifest.json) and [geodata/brickell/runtime.json](../geodata/brickell/runtime.json) share the same local Transverse Mercator CRS. One world unit is one metre; X is east, Z is south, Y is up. The playable runtime bounds remain approximately `[755.011, -2690.839, 7475.636, 2405.880]`. Cached source coverage and the playable extent are distinct; neither is a surveyed municipal boundary.

The existing projection round trip and distance check passed. No coordinates, scale or extent changed.

### Roads, bridges, islands and water

- All required Brickell street names remain: Brickell Avenue, South Miami Avenue, SW 7th/8th, SE 8th/12th and Brickell Key Drive.
- The existing OSM-node/layer network supplies a checked approximately **995m** route onto Brickell Key using actual bridge ways. The validator now compares its computed route to the committed route instead of overwriting it.
- **17,638** samples along imported roads have rendered road-surface support; **801** shared-node named junctions passed the populated-city checks.
- Downtown/Brickell mainland, Brickell Key, Dodge Island and Watson Island land controls passed. Downtown–Dodge channels, water around Dodge, actual Port Boulevard bridge water and the Miami River mouth passed.
- Coastline/multipolygon winding and holes passed existing topology tests. Missing coastline input is rejected rather than silently closed.
- All **567** playable floor chunks match the shared shoreline source for land/bay/river geometry. Water is not a map-only patch.
- Water elevations remain exactly bay **-0.08m**, river **-0.35m**, horizon **-0.5m**. No datum change was made or approved.

Sources: [tools/geo/validate_brickell.py](../tools/geo/validate_brickell.py), [tools/geo/validate_populated_city.py](../tools/geo/validate_populated_city.py), [tools/geo/validate_biscayne_water.py](../tools/geo/validate_biscayne_water.py), [geodata/shoreline/miami.json](../geodata/shoreline/miami.json).

### Sidewalks, architecture and collision surfaces

- The existing road/sidewalk floor layers and triangle-height queries remain active in geographic mode. The bridge route's sampled support includes the union of land, roads and sidewalks.
- All **35** original interactive buildings, **71** original skyline assemblies, **105** extra reused placements and their protected source asset hashes passed the placement checks.
- **4,557** mapped buildings passed source-footprint, road/water exclusion and non-overlap checks, including the explicitly recorded coastal exceptions. These are checks within existing approved coverage, not proof that all real Miami buildings are present.
- **784** migrated original street-prop placements passed the Brickell validator.
- Original transformed building shields, mapped collision activation, swept character/roof collision, Port triangle floors, oriented store walls/door apertures, and fitted ground-floor room bounds passed their focused checks.
- Scallywag Towers remains on its recorded Aston Martin site, with no duplicate competing building; six helipad footprints remain on land and clear of tested obstacles.

Passing checks do not certify every kerb, narrow alley, roof edge, tall-character doorway or streaming-time landing. The unchanged simulation still needs location-specific acceptance for those cases.

## 3. Minimap and full-map alignment

[tools/city-map.js](../tools/city-map.js) places the player marker directly at `P.x/P.z`; its view transform uses `(x-view.x)` and `(z-view.z)` with one scale. [tools/brickell-world.js](../tools/brickell-world.js) exposes the active runtime object and floor tiles used by the playable geometry. Map loading and floor loading populate the same geographic tile data.

The entry-point test checks these source contracts and CRS equality. The live browser check verifies the map data object is the geographic world's actual runtime object. Existing street/navigation-map tests also passed for collision-free labels, cross-street data, live-world inputs, cache/index use and secret-location filtering.

Limitations: no new pixel-by-pixel marker accuracy or every zoom/pan trajectory test was performed. The optional **territory overlay still uses legacy rectangles**, so geographic base-map correctness must not be mistaken for correct neighborhood ownership. The separate Leaflet view intentionally has no game-marker projection.

## 4. Geographic defects and incomplete features requiring later correction

No reproduced regression requires replacing the passing shoreline or moving existing buildings in Phase 1A. The following gaps remain real:

1. **Vertical geography is approximate.** Ground/road/sidewalk surfaces are mostly fixed heights plus model/deck support. No surveyed DEM or complete bridge/tunnel vertical profiles are present. Connected river/bay polygons use different recorded render levels; a consistent tidal-datum decision requires explicit approval and evidence.
2. **Tunnel traversal is incomplete.** The runtime road import excludes tunnel ways; map data connectivity does not establish a walkable/drivable Port tunnel interior.
3. **Legacy metro and distant jail placement are unresolved.** Their original objects/behavior remain, but geographic arrival, exits, station access and incarceration routes have not been migrated/accepted.
4. **Geographic political/ownership boundaries are absent.** The owner's supplied territory reference is not committed as an authoritative registered polygon layer. Existing gang rectangles and provisional business-area labels cannot provide exact neighborhood routing or repair policy.
5. **Some pickups, underground hatches and activity anchors remain in the grid frame.** A generated world can render correctly while these interactions stay far outside its active bounds.
6. **Runtime graph authority differs between systems.** `geodata/network.json` preserves directed OSM node/layer edges; the police adapter builds its own bidirectional, rounded-position graph using `road.deck||0` and endpoint linking. That graph has working tested routes, but must not be treated as authoritative one-way/layer-safe vehicle navigation without a separate audit. Police behavior was not modified.
7. **Coverage is bounded and widths are inferred.** Missing road widths, sidewalk suitability, accessibility and height tags are not resolved by centreline/footprint accuracy. Geographic context near a district edge does not establish complete Overtown, Edgewater, greater Miami or Miami Beach gameplay.
8. **Collision/streaming acceptance is incomplete citywide.** Current checks cover static surfaces and selected paths. Missing-chunk traversal, collision activation radius at high speed and memory growth over long tours require stress testing.
9. **Architectural fit exceptions remain.** The existing 580 no-fit room cases, inferred base categories and original/custom entrances are recorded; they were not “fixed” by generating replacement buildings. This is mainly Phases 2–3 debt, not permission to alter architecture during Phase 1B.

## 5. Legacy-grid dependency inventory

These consumers remain in source. Some are deliberately disabled; none was enabled or refactored here.

- **World dimensions and procedural placement:** `BLOCK=34`, `ROAD=18`, `PITCH=52`, `WORLD=135`; original city/transit/street manifests ([index.html:1540](../index.html#L1540)). Preserve them for rollback, not as geographic navigation coordinates.
- **Pedestrian pavement/steering:** `ROAD_LINES`, `onRoad`, `toPavement`, `nearLine`, `kerbPush`, `WANDER_PTS`, detours and stuck recovery ([index.html:4571](../index.html#L4571), [index.html:4609](../index.html#L4609), [index.html:6536](../index.html#L6536)). Existing simulation can clamp or recover to old-grid points.
- **Actor bounds:** `xBound/zBound` use geographic bounds only for the player, flagged geographic actors or special police paths; other actors retain old clamps ([index.html:6157](../index.html#L6157)). Ordinary NPC creation does not automatically grant valid geographic routing.
- **Gang ownership/patrol/home/HQ/war locations:** `GANGS[].zone/route/spots`, `turfAt`, `CLASHES`, `checkTrespass`, player hunts and faction-dependent respawn remain legacy-dependent ([index.html:4548](../index.html#L4548), [index.html:4748](../index.html#L4748), [index.html:5193](../index.html#L5193)). Migration of some anchors is not migration of territory or perception.
- **Traffic and ground driving:** junction/turn/lane selection follows the old road grid; `driveCar` fixes vehicle Y to zero. Re-enabling traffic would not make it follow geographic roads ([index.html:5491](../index.html#L5491), [index.html:5706](../index.html#L5706)).
- **Hover-car bounds:** `flyCar` clamps X approximately -330..420 and Z -330..330, outside the geographic city's typical X range. This is a specific blocker, not merely a missing traffic art asset ([index.html:5691](../index.html#L5691)).
- **Metro/train:** original route/station coordinates and vehicle gating remain ([index.html:8312](../index.html#L8312)). Roof/hatch/passenger mechanisms can pass isolated tests while geographically unavailable in normal play.
- **Jail:** `EXTRA.jail`/cells and jail map point remain original-coordinate consumers. The source documentation explicitly holds placement pending review.
- **Underground hatches:** `HATCHES` uses a literal list around ±104/±137 and legacy turf names ([index.html:6431](../index.html#L6431)). BobbyBeyond's tower-relative room is a different system.
- **Weapon/ammo/other pickups:** literal arsenal/activity spawn positions and grid-derived scatter points require an anchor inventory before relocation ([index.html:8505](../index.html#L8505) onward). Existing inventory/equipment is not changed.
- **Map fallback and territory rendering:** grid roads are intentionally drawn in legacy mode; geographic mode must use active runtime tiles. Territory rectangles are still incorrect as geographic ownership ([tools/city-map.js](../tools/city-map.js)).
- **Hospital/doors/unique landmarks:** geographic anchor migration exists and passes focused tests; those migrated anchors must be distinguished from still-unmapped jail/hatch/metro/pickup consumers. Do not apply a second blanket coordinate transform.
- **Alternate map/preview entry points:** area transfer, standalone Port preview and Leaflet browsing have different semantics. Keep explicit mode/context instead of assuming any Miami-looking screen is the canonical playable world.

## 6. Blockers to geographically correct NPC and vehicle navigation

Ordered prerequisites, **not implemented work**:

1. Adopt one explicit geographic route/anchor contract backed by existing OSM node IDs, layers, direction/access information and validated surfaces; distinguish pedestrian, car, hover and air routes.
2. Supply authoritative registered neighborhood/territory data and correctly positioned homes, HQs, businesses and exits without inventing boundaries.
3. Migrate ordinary actor bounds, sidewalk selection, detour/stuck handling and spawn/return points. Living agents must not recover to grid coordinates or teleport to mask a disconnected route.
4. Specify valid sidewalks/crossings, floor support and vertical transitions; flat centreline buffers alone are insufficient for real kerb, bridge-ramp or tunnel navigation.
5. Replace vehicle grid-lane assumptions and hard-coded flight/ground clamps through a separately approved adapter; preserve existing vehicle physics/art and keep disabled flags off until acceptance.
6. Audit metro/jail/hatch/pickup access and arrivals; preserve existing original modes while holding locations that cannot be honestly migrated.
7. Test portal/collision widths, body sizes, collision activation distances and chunk readiness along routes before enabling population or high-speed traffic.
8. Set finite simulation/rendering budgets, layer-safe graph tests and long-travel memory tests. The existing police and Skydeck navigation are useful implementations to reuse carefully, not proof of a universal navmesh.

`NPCS_ENABLED=false` and `VEHICLES_ENABLED=false` remain unchanged. Official factions, police responses, characters and animations were inspected only. The audit's cyborg-model/public-dispatch issues remain tracked outside this geographic stabilization scope.

## 7. Test-harness repairs and repeatable commands

### Approved repairs made

- **`tools/geo/validate_biscayne_water.py`:** all current topology, holes, controls, visible-water exclusion, bridge water, chunk consistency and fixed elevation assertions always run. Historical preservation checks now require an explicit `--baseline-ref COMMIT` instead of a missing local tag. Without a baseline, the historical comparison is clearly reported as SKIP; it is not silently passed. A supplied missing ref fails. The approved audit baseline `4ab6327` passes preservation checks without rejecting unrelated later business work against an obsolete pre-water snapshot.
- **`tools/geo/validate_brickell.py`:** computes the OSM bridge route in memory and compares its node sequence/length to the committed artifact. Validation no longer rewrites `geodata/brickell/brickell-key-route.json`.
- **`tools/geo/validate_block.py`:** no longer rewrites `geodata/block_report.json` / `block.geojson` by default. Optional `--output-dir DIR` exports diagnostics only on request. The audit had found no diff because those writes were deterministic; the actual write side effect is now removed from the default check.
- **`tools/test-geographic-entrypoints.cjs`:** source-contract checks for seven entry combinations, explicit rollback precedence, direct minimap player/view axes, shared tile API and metre/CRS agreement.
- **`tools/run-geographic-checks.py`:** runs the focused checks with per-check timeout and failures reported independently; hashes protected HTML/geodata/models/creator files before and after. It does not regenerate a runtime or install dependencies.
- **`tools/qa-geographic-stability.html`:** optional browser-only test page using public exported interfaces and existing startup. It verifies active mode, map/runtime identity and basic geographic readiness without changing production functions. It is not bundled into the game.

### Commands and environment

From repository root, with Python dependencies already available:

```sh
python3 tools/run-geographic-checks.py --baseline-ref 4ab6327
```

For an archive checkout without Git history:

```sh
python3 tools/run-geographic-checks.py
```

The second command still runs current geometry checks; it cannot establish historical asset/style preservation and reports that distinction. Tested environment: Python 3.9.6, Shapely 2.0.7, pyproj 3.6.1, NetworkX 3.2.1, NumPy 2.0.2, Node 25.9.0. No new runtime dependency was added.

### Results

**23/23 focused checks passed**, including explicit baseline preservation. Protected HTML, geodata, models and creator files remained byte-identical through the suite.

Node checks: entry points, bounded geographic loading/retry, transformed Brickell shields, Port floors, swept collision, mapped collision activation, architecture preservation, geographic infill, streets, navigation map, city water, store collision and ground floors.

Python checks: OSM multipolygons, shoreline failure handling, representative block, Brickell placement/bridge/projection/assets, Biscayne topology/shared chunks/preservation, populated city/road samples, tower site, six helipads, ground-floor fits and existing walk-in store fits.

Browser: geographic boot PASS; legacy boot PASS; geographic active-map identity PASS. These verify actual initialization in addition to source contracts.

### Remaining limitations

- This focused gate does not repair the four unrelated failing harnesses recorded in DEVELOPMENT_AUDIT.md (Bully, membership, editor and Port HQ). No character/police fixture work was expanded into Phase 1A.
- The Brickell route check is an undirected walkability/connectivity check. It does not certify legal vehicle one-way routing or traffic/access restrictions.
- Source minimap transform checks and runtime object identity are not exhaustive visual/zoom accuracy tests.
- Header/asset preservation checks do not certify every rendered animation/material or every street-level camera interaction.
- Static floor/footprint tests are not all-speed, all-size player/vehicle navigation tests, surveyed vertical accuracy, tunnel travel or missing-network resilience.
- Short browser initialization checks are not long-tour memory/performance/fleet benchmarks. Chunk visibility is not general chunk disposal.
- Geographic visual styling and ordinary gameplay remain as they were; unresolved active-system bugs are not concealed by enabling dormant systems.

## 8. Recommended Phase 1B tasks — awaiting approval

1. Approve a bounded geographic anchor-migration plan: identify each remaining metro/jail/hatch/pickup/home/HQ consumer, map it to a source coordinate or mark it held. Preserve identity and do not apply double transforms.
2. Audit one authoritative layer/direction/access-aware route contract against existing data. Start with a pedestrian connection and mainland–Port corridor; record excluded tunnels and disconnected/ambiguous segments. No population or traffic enablement yet.
3. Decide the vertical-data policy: which surveyed sources are available, which existing flat decks remain accepted approximations, and whether/when a tidal water-level decision will be submitted. No unapproved water/terrain change.
4. Register the owner's territory reference with measured alignment/provenance for later official faction integration; do not change hostility, ownership or police policy as part of coordinate preparation.
5. Add targeted read-only/browser floor and collision acceptance along approved routes, including streaming boundaries and high-speed approach distances; add long-travel memory measurements before proposing eviction changes.
6. Agree a defect-by-defect change list and preservation baseline before modifying game behavior, placement or navigation consumers. Keep original assets, architectural bases, shoreline and rollback mode intact.

**Phase 1B has not begun. No approval for Phase 1B is inferred from completing this report.**
