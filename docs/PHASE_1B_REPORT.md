# Phase 1B — Geographic Navigation and Gameplay Integration Preparation

Date: November 7, 2026. Approved baseline: `5fb397f`, [ROADMAP.md](ROADMAP.md), [DEVELOPMENT_AUDIT.md](DEVELOPMENT_AUDIT.md) and [PHASE_1A_REPORT.md](PHASE_1A_REPORT.md).

**Completed:** offline navigation contracts, a legacy-location inventory, a boundary-registration format, cached vertical-data audit, repeatable route/support tests and an isolated rendering/memory traversal measurement. **No live NPC, vehicle, faction, police or mission navigation was implemented or enabled. Phase 1C has not begun.**

The playable HTML/modules, flags, geographic runtime, shoreline, water levels, buildings, model files, character data and original grid remain unchanged. New JSON is under `geodata/preparation/` and is not consumed by the game. Test code is under `tools/navigation/` and a separate browser harness. Existing user saves were not migrated or cleared.

## 1. Unified geographic navigation contract

[navigation-contract.json](../geodata/preparation/navigation-contract.json), [its schema](../tools/navigation/schemas/navigation-contract.schema.json), and [tools/navigation/README.md](../tools/navigation/README.md) define the preparation interface.

- Existing local Transverse Mercator, metres, X east / Z south / Y up; no new projection.
- Original **OSM node ID** identity. Directed edges retain source index/way segment, endpoint IDs, OSM way ID and layer. Different IDs are never connected merely because rounded XY coordinates coincide.
- The current `geodata/network.json` is reused. Cached `geodata/portmiami/source.osm` segments can be added to a **diagnostic in-memory overlay**, with original node IDs and the same projection. Neither the source network nor the live police graph is changed.
- Source tag precedence/provenance comes from the existing base cache, Brickell Key supplement and Port source. Shared-node coordinate differences greater than 0.1m are reported rather than silently overwritten. This run found **zero** such conflicts.
- Explicit node/layer anchors are supported. Coordinate-only snaps are recorded and limited to 40m; ambiguous coincident-node snaps are held. The unmodeled connector from an off-network activity anchor to the snapped node is **not** certified or fabricated.
- Every output route is `runtimeEligible:false`. Topological reachability does not approve physical movement or legal traffic.

Four distinct profiles:

1. **Pedestrian:** foot/directional-foot/access tags; source segments may be traversed in reverse only when pedestrian rules allow. A one-way car road is not automatically a one-way foot route. Sidewalk/crossing/body clearance remains separate physical acceptance.
2. **Road vehicle:** passenger-car-like profile using `motorcar`, `motor_vehicle`, `vehicle`, then `access`. OSM one-way direction is retained. Other vehicle classes, turn restrictions, dimensions and lane behavior need additional review.
3. **Hover vehicle:** ground/road mode uses the motor-vehicle constraints; airborne mode must request an aerial corridor. Hover capability does not silently bypass a road's restrictions.
4. **Aerial:** no approved edges. Existing helipads, flight obstacles and shuttle planner are referenced for later reuse; they are not replaced, and no new flight lane/altitude authority is invented.

Private, destination-only, customer, delivery and permit access is held without an explicit authorization context. Conditional access/direction tags are held until a condition evaluator exists. Missing source/highway metadata and unknown explicit access values are held. Absent access tags use diagnostic profile defaults, not a legal/public-access guarantee. Tunnel edges are excluded from eligibility because the required playable interiors/vertical profiles do not exist. No turn-restriction relations were found in the inspected base cache; this absence is **not** a turn-legality guarantee.

The headless overlay contains **79,944 directed source-edge records** and metadata for **23,875 cached highway ways**, including context outside current playable coverage. These counts are not the live police graph size, approved routes or new geometry.

## 2. Legacy-location migration manifest

[legacy-locations.json](../geodata/preparation/legacy-locations.json) contains **158 records** with original source IDs or source-array paths/indices, legacy values, provenance, existing-integration observations and pending reasons. Every `approvedDestination` remains null; no record changes a game location.

Coverage:

- Five gang HQ **selectors**, preserving `default:0`–`default:4`. HQ doors are chosen at runtime from existing doors/turf/kind/distance ordering, so the manifest does not invent a fixed selected building.
- Ten gang spot/home anchors and 21 route/patrol anchors.
- Two metro route definitions and eight named station/kiosk records, retaining original array positions and deck data.
- Jail bounds and eight original cell locations.
- Fifteen indexed underground hatches, with original names, source literals and pavement-postprocessing caveats.
- Thirty-three weapon/ammo pickup definitions, retaining item IDs, source list/index and existing coordinate formulas.
- Thirty-five existing original-building interaction/door identities and their already-implemented rigid transforms.
- Twelve activity records/families, including tower-relative bar/pool/lounge/helipad/elevator/dance/entrances, private network, riot/fishing/interior references.
- Dynamic actor-home, follower/summon, saved-placement, indoor-instance, agency-location, generated-drop and legacy transport-anchor families.

Important correction to a simplistic “everything remains at grid coordinates” interpretation: [tools/brickell-world.js:migrateGeographicAnchors](../tools/brickell-world.js) already maps gang spots/routes and eligible outdoor actor homes to a nearest original building's geographic road anchor. It also derives bounding rectangles from migrated buildings. The manifest records these **existing heuristics as unapproved observations**. They are neither authoritative neighborhood ownership nor permission to transform them again. Original building doors and tower-relative activities are similarly already transformed; preserve their identities and avoid double migration.

Dynamic user-created and runtime actor instances cannot be honestly enumerated from source alone. Their families are explicitly pending. No browser character/group/placement saves were read to assign destinations. Source hashes make stale inventories fail the validation tool. Audit `sourceId` pointers do not replace game IDs, and no new persistent IDs were injected into the runtime.

## 3. Bridge, tunnel, support and elevation audit

[vertical-audit.json](../geodata/preparation/vertical-audit.json) lists **330 bridge-tagged ways** and **131 tunnel-tagged ways** from the combined cached highway metadata. They include out-of-extent context and are source-way counts, not counts of verified structures or open routes.

Existing approximations retained for rendering/rollback, **not newly approved as surveyed navigation data**:

- Land about Y 0.02m, road 0.04m, sidewalk 0.06m, plus existing indexed model/deck collision surfaces. No DEM was introduced.
- Flat rendered bridge support and OSM layers remain. Layer numbers establish ordering/context; they do not establish deck clearance, ramp gradient, headroom or a measured elevation profile.
- Tunnel alignments remain cached where available, but live physical interiors/approaches are absent or excluded. No tunnel was opened by this work.
- Bay **-0.08m**, tidal river **-0.35m**, horizon **-0.5m** remain unchanged. The river/bay offset is **0.27m**. Connected horizontal polygons do not establish a common physical water level. A datum decision still needs explicit approval.
- Road widths and some heights remain inferred under the existing provenance. No source fact was promoted from “approximate” to “surveyed.”

Unresolved requirements: measured bridge/tunnel profiles; authoritative or explicitly accepted terrain and tidal datum; approach slopes/headroom; pedestrian sidewalk/crossing continuity; traffic direction/turn/access rules; off-network entry connectors; missing cached access metadata and current-world coverage boundaries.

The existing layer-aware source network is the preparation authority. The live police rounded-position/bidirectional graph remains useful working behavior but is not altered or assumed to be a legal vehicle route graph. Existing police and shuttle navigation components remain intact for later carefully scoped adapter reuse.

## 4. Neighborhood boundary registration format

[boundary-registration.schema.json](../tools/navigation/schemas/boundary-registration.schema.json) and [boundary-registration.json](../geodata/preparation/boundary-registration.json) establish a compatible **local-world, GeoJSON-shaped** registration format:

- Polygon/MultiPolygon coordinates in `[x,z]` world metres with the existing CRS. This is not RFC 7946 longitude/latitude data and must not be fed directly to Leaflet as degrees.
- Closed rings, preserved holes, nonempty valid geometry and overlap reporting. No automatic trimming, ownership reassignment or rectangle approximation.
- Source reference and SHA256, explicit source frame, at least three source/world control pairs, transform type/parameters, maximum residual in metres and reviewer.
- Supported format kinds: identity, projection, similarity-2D or affine-2D. Source frame semantics are documented in the navigation README.
- Nullable owner IDs. Assignment requires explicit reviewed approval; existing group/character data is not overwritten.

**The registry is empty.** The owner-supplied territory drawing is recorded as a pending source reference only. No boundaries, neighborhood ownership or fake geographic coordinates were created. Transform fitting and actual image registration remain pending. Synthetic polygons used for closure/hole tests exist only inside the test process.

## 5. Repeatable route, collision-support and streaming tests

[tools/navigation/test_preparation.py](../tools/navigation/test_preparation.py) is read-only by default. It validates the exact JSON Schema vocabulary used by the three schemas, additional semantic rules and negative fixtures. It is not a general-purpose schema engine.

Checks passed for:

- Source hashes, unique inventory identities, empty ownership registry and disabled/non-live preparation state.
- All four profile definitions; private/destination/conditional holds; foot-specific reverse direction; car/footway separation; no aerial routing over road edges.
- Different OSM IDs at the same coordinates stay disconnected; ambiguous and nonexistent node/layer anchors are held.
- Boundary ring closure, holes, schema-required metadata, and ownership/overlap guards.
- Source-ID route connectivity and preserved layer/way provenance, with held outcomes reported explicitly instead of silently snapping through restrictions.

### Connectivity findings

- Public mainland control: **599.673m pedestrian topology** and **600.779m road/ground-hover topology**. Physical/live acceptance remains pending.
- Mainland–PortMiami: **4,912.642m pedestrian topology** using the source-ID overlay. The first anchor snaps 21.496m to an eligible node; that connector is unverified. Road/ground-hover results remain **pending: disconnected or restricted** under the conservative policy.
- Brickell Key: the historical 995m geometry route remains physically supported, but the source bridge ways include `access=destination`. The new no-authorization-context policy correctly holds the island route. This is an access distinction, not evidence that the bridge or water must be rebuilt.
- Aerial: pending for every case because no corridor has been approved.

### Detached movement/support findings

No actor was spawned or moved for these tests. A detached point probe advances at a maximum **0.3m per 50ms tick** (6m/s), samples actual existing chunk land/road/sidewalk support and detects chunk transitions.

- Brickell Key physical geometry: **995.452m**, **3,451 samples**, six chunk transitions, six unique chunks, **zero unsupported samples**. A 0.42m-radius 2D footprint-capsule query found no candidate footprint conflicts.
- Mainland–Port topology: **4,912.642m**, **16,723 samples**, 23 chunk transitions, 24 unique chunks, **zero unsupported samples**. The footprint-capsule query found **one review candidate, `w435882523`**, near `(5441.945,-703.264)`.

That Port candidate is a recorded source lot for which no existing unscaled original model fits the placement selector; it is not in `generatedPortLots`. Therefore this is a **source-footprint clearance warning**, not a demonstrated rendered wall collision or permission to move a building. It matters before future footprint population or nav-clearance approval. Horizontal support tests do not certify 3D headroom, current collision-body sweeps, legal access or free movement through all façades. Routes remain ineligible for runtime use.

Full machine-readable outcomes: [route-evidence.json](../geodata/preparation/route-evidence.json).

### Existing Phase 1A regression gate

The existing focused gate was rerun against `5fb397f`: **23/23 checks passed**, including bridge/shoreline/source-asset preservation, all 4,557 mapped buildings, road support, sidewalks along the checked bridge route, collision primitives, loading and map alignment. Protected HTML, geographic/model/creator data were byte-identical before and after the run. The new preparation checks also pass.

The four unrelated older harness failures documented in DEVELOPMENT_AUDIT.md were not expanded into this phase. No game behavior was changed to make a test green.

## 6. Controlled frame and memory measurement

[tools/qa-geographic-traversal.html](../tools/qa-geographic-traversal.html) creates a separate in-memory instrumented copy of the current game document. It shadows that fixture's localStorage with a Map, pauses simulation and moves **only a test camera** through Brickell → Brickell Key → PortMiami → Key → Brickell, repeated twice. It calls existing streaming/visibility functions, retains existing assets/rendering, and does not import preparation routes into live controllers.

The camera path is a rendering probe, including camera-only interpolation between stops, **not an approved walking/driving/flight corridor**. Pausing excludes ordinary AI/gameplay cost. It is intentionally not presented as a live player-travel benchmark.

Final measured run: ten stop samples, approximately **11,938m** accumulated camera displacement, 59 retained frame intervals per stop.

- Per-stop median frame interval: **16.7ms** throughout.
- Per-stop p95: **17.3–34.0ms**.
- Largest measured first-lap stream wall time: **3,651.7ms**; this includes loading/geometry work and is important despite smooth warmed frame samples.
- Maximum second-lap stream wall time: **1.2ms**, reflecting revisiting cached cells.
- Retained floor chunks: **60 → 102**; mapped chunks reached 67 and stayed there on this repeated corridor.
- Renderer geometry counts: **2,677 → 2,936**; textures **274 → 276**; programs **57 → 57**. Counts are resource proxies, not GPU byte measurements.
- Chromium's reported used-JS-heap estimate: approximately **1.53–1.56 GB** (decimal). This is high, instrumentation/browser-context dependent, potentially quantized and not an allocation-isolated process or GPU measurement.
- The fixture's snapshot of actor positions, health and identities remained unchanged. Its save API remained isolated and forwarded **zero** writes to persistent storage.
- Other already-open game/QA tabs independently changed origin storage during the run. The harness reports this ambient change separately; it does not falsely claim global browser storage stayed frozen or blame the isolated fixture for unrelated writes. No user save was cleared or migrated.

Raw evidence: [docs/validation/phase-1b-traversal.json](validation/phase-1b-traversal.json). `lastRenderPass*` counters describe the last postprocessing render pass, not whole-scene draw calls.

Interpretation: warm revisits reuse cached work, but this does not prove general eviction or a bounded memory plateau over newly visited city areas. The existing world caches still retain chunks. These samples do not certify full-speed streaming, concurrent AI, maximum fleets, all hardware, frame latency during loading, or collision stability under a moving player. No optimization or quality reduction was applied.

## 7. Reproduction and change scope

From repository root with the same geographic Python environment and Node available:

```sh
python3 tools/navigation/test_preparation.py
python3 tools/run-geographic-checks.py --baseline-ref 5fb397f
```

Optional explicit preparation-only refresh:

```sh
python3 tools/navigation/build_preparation.py
python3 tools/navigation/test_preparation.py --write-evidence
```

No map generator or runtime synchronizer is called. The explicit writers target only `geodata/preparation/`. Schemas and the traversal harness are described in [tools/navigation/README.md](../tools/navigation/README.md). The underlying dependency versions are those recorded in PHASE_1A_REPORT.md; no new runtime dependency or service was installed.

The separate Phase 1B commit contains only preparation schemas/manifests/tools, the isolated test harness, measurement evidence and this report. Original source IDs and original grid rollback remain available. `NPCS_ENABLED=false` and `VEHICLES_ENABLED=false` remain exact; faction hostility and police policy/functions are untouched.

## 8. Remaining blockers and proposed Phase 1C tasks

**Awaiting separate approval:**

1. Specify authorized-destination contexts and lawful foot/vehicle access semantics, conditional evaluator and turn/access completeness. Review the held Key/Port routes; do not waive restrictions just to obtain a route.
2. Review actual collision-body clearance and the unplaced Port source-lot warning. Approve tested off-network connectors to entrances/anchors, including the 21.496m mainland snap. Do not move existing buildings to fit navigation.
3. Measure vertical profiles/terrain/headroom and submit an explicit water-datum decision if needed. Continue preserving current offsets until approved.
4. Obtain and register the owner's boundary source with measured controls, residuals and approval; keep owner IDs null until explicitly approved.
5. Review the 158-entry inventory by stable identity, especially existing heuristically mapped homes/routes and runtime-selected HQs. Approve destinations individually; design an instance inventory for user-created placements without clearing saves or applying double transforms.
6. Define long-travel CPU/GPU/heap budgets and a larger cold-area traversal test. Investigate the high heap estimate and retained chunk growth before proposing narrowly scoped eviction changes.
7. Design a live adapter acceptance plan for walking/hover ground/air/metro profiles, but do not enable NPCs/vehicles or alter police/faction behavior without the later phase's approval and tests.

No Phase 1C implementation, live navigation activation, geographic rebuild or gameplay integration is included in this preparation work.
