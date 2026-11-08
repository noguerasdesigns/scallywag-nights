# Phase 1C — Geographic Navigation Validation and Performance

Date: November 7, 2026. Baseline: `5e71015`, [official roadmap](ROADMAP.md), [development audit](DEVELOPMENT_AUDIT.md), [Phase 1A](PHASE_1A_REPORT.md), [Phase 1B](PHASE_1B_REPORT.md).

**Preparation and representative validation completed; Phase 1 closure remains blocked.** No live navigation was enabled. Only new validation tools, preparation JSON and evidence were added. Production HTML/modules, models, architecture, geographic geometry, water levels, lore, saved data, police/helicopter behavior and disabled population/vehicle flags are unchanged. Geographic mode remains `?layout=geographic`; the default/legacy grid remains available.

## 1. Route access and connectivity

[Access review](../geodata/preparation/phase1c/access-review.json) reuses the Phase 1B original-node, directed, layer-aware graph and cached OSM metadata. The diagnostic overlay has 79,944 directed source edges and 23,875 cached highway ways, including context beyond playable coverage. It does not replace the live police graph.

- **Brickell Key: held for access.** Bridge ways `w38997223` and `w38997220` carry `access=destination`. The existing 995.452 m physical path passes the representative body probe, but that is not public permission or an approved destination context.
- **Mainland–PortMiami pedestrian: topology only.** The retained source-node path is 4,912.642 m, with a 21.496 m off-network source connector. Representative start, warning-lot and arrival sections and that connector pass physical sampling. The entire route has not been physically walked or certified; sidewalk/crossing continuity and destination authorization remain separate gates.
- **Mainland–PortMiami road/ground-hover: held.** Existing restricted access/disconnection is preserved. No private edge, tunnel exclusion, one-way rule or layer boundary was bypassed to force a passing route.
- **Police authorization: no grants.** A police name, HQ label or faction membership never overrides private/destination access. A future reviewed context needs explicit source-supported authorization, evidence and individual way scope; it still cannot override direction or physical constraints. Synthetic tests exercise this distinction; no synthetic grant is shipped as permission.
- Unknown and conditional access remains held. Missing tags are diagnostic assumptions, not proof of public access. Cached classifications: 21,963 public-assumption-only, 249 explicit-public, 1,579 restricted, 10 destination-only, 6 conditional, 59 permissive-review and 9 unknown.

Every reviewed route remains `runtimeEligible:false`. OSM IDs, directions, layer and source access tags remain available in the preparation output. Hover road mode uses vehicle rules; aerial movement has no newly approved corridor.

## 2. Physical collision findings

Authoritative corrected evidence: [phase-1c-physical.json](validation/phase-1c-physical.json). Eleven cases use the existing shield dimensions at scale 1: radius **0.6 m**, height **1.85 m**, skin **0.015 m**, sampling at most **0.15 m** apart. The detached probe calls the actual `resolveWalls` and `shieldCeiling`, gathers installed, mapped, infill and store collision boxes, and queries existing floor support. It restores the temporary fixture collider array synchronously. Actors remained unchanged; isolated storage forwarded zero persistent writes.

Ten representative cases pass with zero blocked, unsupported, headroom or excessive-step samples:

- Brickell Key historical path: 6,683 samples.
- Mainland start: 1,201; Port warning-lot section: 803; Port arrival: 1,211.
- Off-network mainland connector: 144.
- Three original-building external approaches: 21 each.
- Existing lobby pilots `w954745216:0` and `w483446239:0`: 54 each. Existing proximity doors/details are installed in the isolated fixture; no runtime interior transfer is invoked.

**Skydeck direct activity links are held:** 748 samples, 279 collision corrections above 3 cm and 111 headroom findings, no missing floors or step discontinuities. The first contacts are near X 3111.19 / Z -559.12, feet Y 110, against installed solids. These are straight links between existing waitress waypoints, not output from the existing authored A* planner. They establish that naive direct connections are unsafe; they do not prove the current planner fails. Future activity adapters must use the actual planner and certify its detours and body clearance.

**Port source-lot warning:** source footprint `w435882523`, center [5441.94547900204, -703.2640712179274], approximately 22.39 × 17.22 m, cannot accommodate a suitable original unscaled model under the existing fit rules. It is not a generated Port lot. The nearby 120 m route section has no actual collision/support finding. A source-footprint proximity warning must not be promoted into a rendered-wall defect; the unfilled lot remains a placement/data-review issue, with no building moved or created.

An early probe used a high fixed floor reference and incorrectly selected overhead canopy surfaces on two entrance approaches. The corrected probe carries standing feet between samples. A headless regression demonstrates canopy exclusion, actual thin-wall detection, unsupported-floor holding and collider restoration. The preliminary physical rows retained inside the traversal evidence are superseded by the dedicated corrected physical evidence.

Limitations: representative samples, not a citywide navmesh or swept full-player traversal; normal-sized body only; no stairs/jumps/flight/door-lock authorization or all-character-size certification. Ground support does not establish approved sidewalk crossing. Existing activity access and saved placements were not altered.

## 3. Vertical data and water

[Vertical review](../geodata/preparation/phase1c/vertical-review.json) covers 330 cached bridge-tagged and 131 tunnel-tagged ways, including outside current coverage. Bridge-tag availability: no `ele`, `height`, `bridge:height` or `maxheight:physical`; two `maxheight`, two `incline`. A clearance restriction is not a surveyed deck profile. No surveyed terrain model, bridge profile, tunnel interior/headroom survey or authoritative vertical datum is present in this preparation data.

Existing flat land/road/sidewalk support and rendered bridge approximations remain observations, not newly approved real elevations. Layers express ordering, not metres. Tunnel physical connectivity remains held without actual approaches, support and headroom geometry.

Water is unchanged: bay -0.08 m, river -0.35 m, horizon -0.5 m; connected river/bay references differ by 0.27 m. Resolve the datum explicitly before any future elevation change. No terrain or shoreline was adjusted to hide missing vertical information.

## 4. All 158 legacy records reviewed

[Migration review](../geodata/preparation/phase1c/migration-review.json) preserves each source identity, evidence, observations and null approved destination. **No migration applied; no user-created placements read to assign destinations.**

- **43 already-integrated frames:** 35 original door/building interactions and eight tower-relative activity records. Preserve existing rigid transformations and avoid double migration; frame correctness is not full physical certification.
- **30 existing heuristics needing approval:** current nearest-building/road transformations for gang/home/route anchors. Do not interpret them as official neighborhood ownership.
- **5 runtime-selected identities:** HQ selectors require instance resolution rather than inventing fixed building IDs.
- **19 source-backed proposals:** 12 pickups uniquely contained in an original source-building footprint can use that building's existing rigid placement transform, retaining source Y; seven station records have exact cached-name candidates. Proposals are unapproved and do not certify vertical access or interaction suitability.
- **61 pending source/instance review:** retain original locations, including ambiguous/dynamic families and unsupported jail/hatch/activity assignments.

Exact station candidates retain OSM node IDs and world coordinates. Brickell has separate mode/position candidates and Government Center also has multiple candidates; reviewer/mode resolution is required. Eighth Street has no exact-name match; no alias coordinate was invented. No verified cached prison POI was found for jail relocation. Underground cells/hatches require a coherent approved vertical/interior plan. No territory boundary or ownership was invented; the existing empty boundary registration remains unchanged.

## 5. Expanded performance and retention

Raw [traversal evidence](validation/phase-1c-traversal.json): two laps of eight source-backed camera stops across west/south/north Brickell coverage, Brickell Key and PortMiami/east Port, returning to Brickell. Accumulated camera path approximately **50,784 m**. This is paused camera traversal with existing streamers, not continuous walking, traffic simulation or proof of route legality. A fresh isolated document was used; HTTP caches were not purged and GC was not forced.

Measured at DPR 1, effect scale 1, canvas **1280×504 initially, 1265×504 thereafter** (UI scrollbar change). Original visual settings were retained. These small viewport results cannot certify 1080p/desktop release performance.

- Steady sample median 16.6–16.7 ms; per-stop p95 16.8–49.8 ms (59 retained frame intervals per stop).
- Cold-area stream await up to **4,836.2 ms**; largest observed RAF gap during streaming **783.4 ms**. Warm zero-gap values in the initial evidence mean no positive interval observed, not guaranteed zero streaming cost; the harness now records sample counts and null for no observation.
- Chromium heap estimate **1,017,632,630–1,588,679,286 bytes**; engine-reported heap limit 4,395,630,592 bytes. The 80% guard did not trigger. Estimates may include shared contexts and pending GC; no isolated heap allocation or GPU-memory claim is made.
- Whole-frame draw calls **868–1,407**, triangles **157,222–343,896**. Sampled render CPU submission **8.1–10.8 ms**, not GPU duration or a CPU p95 distribution.
- Geographic chunks/floor tiles grew **60→149**, mapped chunks **55→93**. They remained 149/93 on lap two. Renderer geometry resources grew **2,685→4,400**, textures **274→281**, shader programs **57→58**; GPU uploads can occur after a chunk is first visited.
- Final unique geometry objects 15,876; deduplicated geometry/instance ArrayBuffer bytes **343,949,078**, visible-buffer bytes **70,448,090**, ratio approximately **4.88**. These are reachable CPU buffers, not whole heap or allocated GPU bytes.
- Final floor grid: 9,551 cells, 221,922 triangle references, 84,952 unique triangle objects. Mapped collision cache: 93 cells, 96,681 records.

Source-backed retention causes: `tools/brickell-world.js:loadBrickellChunk` keeps resolved promises/groups and `floorData`; visibility does not evict these. `loadGeographicMapTile` also fills floorData. `GEOGRAPHIC_INFILL` retains reusable templates/chunks and indexed triangle references. `tools/mapped-buildings.js:loadMappedBuildings` retains groups and collider arrays. Shared triangles occur in multiple grid cells; that is not equivalent to duplicate geometry allocations. The second-lap plateau is evidence of retained coverage, not proof of an unbounded leak. Resource growth, strong references and buffer accounting justify a targeted heap snapshot/ownership study before proposing eviction. No eviction, disposal, LOD or quality change was implemented.

### Proposed desktop budgets — review required

Reference future protocol: record hardware/browser, clean isolated document, fixed **1280×720 DPR 1**, existing visual quality, at least 300 warmed frame intervals/stop and three repeated cold-area runs. Also measure target 1080p separately. Budgets below are proposals, not new runtime enforcement or accepted release criteria.

- Warm median ≤16.7 ms, p95 ≤33.3 ms, p99 ≤50 ms; render CPU p95 ≤8 ms to leave future simulation headroom.
- Streaming-induced frame gap ≤100 ms; new-region readiness ≤1,000 ms; warmed repeat readiness ≤50 ms. Current worst cold measurements fail these proposed targets.
- Working-route JS heap ≤1.5 GB decimal; current peak exceeds this provisional ceiling. Require post-settle/GC-aware trend analysis before declaring a leak or fitting a cache size.
- Reachable geometry buffers ≤256 MiB and retained/visible ratio ≤2 after a future approved cache strategy; current endpoint exceeds both. Shared templates/collision requirements need explicit ownership accounting before disposal is safe.
- No sustained second-lap growth in retained chunk/CPU-buffer counts; geometry upload counts must settle on a third lap before GPU-resource stability is certified.

Draw-call and triangle counts remain diagnostic rather than arbitrary hard caps until hardware/GPU timings and fixed-viewport scaling are measured. This run does not provide stable GPU timings, isolated per-tab heap, p99 confidence, a third-lap upload plateau or citywide maximum coverage.

## 6. Inactive movement acceptance plan

All future adapters must remain behind approval/disabled flags until these gates pass:

1. **Common contract:** preserve OSM node/way IDs, directed edges, layers and source provenance; test public, destination, private, police-specific, conditional, unknown and wrong-scope authorization. Never join different-layer nodes because XY rounds equally. Reject out-of-coverage anchors and incomplete stream failures.
2. **Pedestrian:** authorized route plus sidewalk/crossing review, actual collision clearance across representative body sizes, connected support and measured steps/headroom; approved off-network entrance/activity connectors; use existing doorway and activity planners. Test unloaded boundary crossings, return traversal and stream failure without unsafe movement.
3. **Road/hover:** directed road rules, reviewed turns/lanes/access and physical vehicle envelope; bridge slopes/support and tunnel profiles required. Road-hover does not bypass restrictions. A transition to air requires a separate approved aerial corridor and clearance validation.
4. **Aerial:** reviewed obstacle/altitude and landing envelopes, pad authority, vertical coverage, streamed approach/abort behavior and safe failure. No invented flight height or tunnel clearance. Preserve existing working helicopter and police planners; any later adapters require explicit regression tests rather than a rewrite.
5. **Operational gate:** fixed-view repeated cold/warm performance, memory ownership/plateau evidence, deterministic route results, saved-data preservation and legacy rollback checks. No citywide activation as part of validation.

## 7. Reproduction and remaining blockers

Serve the repository root and open `/tools/qa-phase1c.html`. Full button runs both traversal and collision probes; physical-only button repeats corrected clearance checks in a new save-isolated document. Outputs are visible JSON for evidence capture. Browser probe code is injected into an in-memory test copy only and is not consumed by the production game. Existing actors are paused; no user placements or persistent storage are modified. Ambient storage changes in the full run came from other open contexts; fixture writes forwarded zero.

Headless commands from repository root (Python environment needs Shapely, pyproj and NetworkX):

```sh
node tools/navigation/test-physical-probe.cjs
../work/geo-env/bin/python tools/navigation/phase1c_validation.py
../work/geo-env/bin/python tools/run-geographic-checks.py --baseline-ref 5e71015
```

The preparation tool is read-only by default; explicit `--write-preparation` regenerates only its five Phase 1C preparation JSON files. JSON coordinates are normalized to arrays for deterministic comparison. It checks all 158 records, disabled outputs, source-based generation and authorization synthetic cases. The physical regression passes. Existing geographic regression gate: **23/23 passed**, protected source/assets byte-identical. Four previously recorded unrelated fixture failures (Bully, cast membership, character editor, Port HQ) remain outside this work; no claim they are fixed.

**Before Phase 1 closes:** approve/access-review destination and Port routes; certify complete physical routes and authored activity detours across body sizes; resolve station identities and remaining migration evidence without applying unapproved saves; obtain or explicitly accept vertical approximations/datum; measure fixed-viewport repeated cold traversals/GPU/heap ownership and approve a performance remediation scope. Current streaming stalls and retained coverage exceed the proposed targets. No Phase 2 or gameplay activation is authorized by this report.
