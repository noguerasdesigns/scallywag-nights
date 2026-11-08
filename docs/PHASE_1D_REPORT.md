# Phase 1D — Geographic Streaming and Performance Stabilization

Date: November 8, 2026. Baseline: `4969eff`; authoritative planning: [ROADMAP.md](ROADMAP.md), [DEVELOPMENT_AUDIT.md](DEVELOPMENT_AUDIT.md), [Phase 1A](PHASE_1A_REPORT.md), [Phase 1B](PHASE_1B_REPORT.md), [Phase 1C](PHASE_1C_REPORT.md).

**Result:** the targeted surface cache passes representative visual/collision/data-preservation checks and reduces measured retained surface resources. It is not a global city-memory solution or Phase 1 closure. The matched run reduced the largest observed streaming frame gap, while introducing a small surface-rebuild cost on revisits. GPU upload-count settling still needs longer observation.

## Scope and implementation

Targeted surface-geometry cache management is implemented. **Whole mapped-building chunk disposal is deliberately not implemented:** those groups retain lobby parents, building render batches and collision-related ownership, and a safe complete eviction/reconstruction contract has not been established. Shared assets, architecture templates, materials, textures, floor JSON and all collision indexes remain retained.

Runtime commit: `eafc584`. Editable runtime changes are confined to `tools/brickell-world.js` and the identical bundled adapter in `index.html`. A source-preservation assertion verifies that all HTML outside that adapter remains byte-identical to the Phase 1C baseline. No geographic data generator or broad runtime synchronizer was run. No source geography, building placements, shoreline, water elevation, character data or other runtime module was changed.

Exact changed/added functions:

- `geographicSurface`: marks only newly allocated surface `ShapeGeometry` in an ownership WeakSet. Polygon triangulation, holes, UVs, transforms, materials, receive-shadow behavior and elevations are preserved.
- `geographicNearCell`, `geographicSurfaceProtected`: preserve existing load/visibility radii and define a conservative 1,150 m square protection radius for the demand location, player, camera, helicopter and current shuttle destination.
- `trimGeographicSurfaces`: keeps eight cold, unprotected hidden surface cells by recency. It removes/disposes only direct surface children with explicitly owned geometry. No recursive traversal/disposal and no material/texture disposal.
- `restoreGeographicSurfaces`: recreates the same six layer types from retained geographic JSON, deduplicates concurrent rebuilds, cleans up owned partial surfaces on failure, and yields after a polygon when a chunk's slice exceeds 4 ms. This is cooperative scheduling, not a guarantee that an individual polygon completes in 4 ms.
- `prefetchGeographicData`: at most one optional data-only fetch, no speculative geometry. Up to 12 retained entries in the 650–1,000 m ring; out-of-range entries are dropped as focus changes. A full stationary cache stops fetching. Optional failure never becomes a permanent demand failure.
- `loadBrickellChunk`: consumes prefetched data with normal retry fallback, retains stable group identity, rebuilds released surfaces without invoking mapped-building creation again, and pins the entire initial chunk build while lobbies/building batches finish.
- `streamBrickell`: pins concurrent demand locations, restores previously loaded surface cells in the existing 900 m visibility range before allowing visibility, updates recency and performs trim/prefetch. A two-second recent-use grace protects handoff to position/camera updates. Active demand leases are removed in `finally`.

Rollback: `?layout=geographic&surfaceCache=off` disables surface release, cooperative yielding and speculative prefetch; retained geographic surfaces stay loaded. `/` and `?layout=legacy` still retain the original grid. The setting is URL-only and writes no save/configuration data.

## Ownership and lifecycle rules

**Retained world owners:** `BRICKELL_GEOGRAPHY.chunks` keeps the stable parent group/resolved promise; `floorData` keeps support/map JSON. `floorGrid` triangles remain independent collision/support data. `MAPPED_CITY.groups`, collider arrays, active solids, original building assemblies, infill instance geometry/templates, materials and textures are unchanged. Existing lobby/store controllers retain their parents and instances. The horizon and Port assembly are not candidates for this cache.

**Disposable owner:** only geometry allocated by `geographicSurface`, attached as a direct marked child of a registered Brickell floor group. Existing code does not share these surface geometries with buildings/templates/collision indexes. Ownership is tracked by WeakSet, avoiding a new strong-reference geometry registry. Disposed mesh children are detached so their CPU arrays can become collectible; `BufferGeometry.dispose()` releases renderer-side allocations where present.

**Pinned:** visible groups; surface builds; complete chunk builds; active concurrent demand areas; recent use within two seconds; demand/player/camera/helicopter/shuttle destination protection regions. Surface eviction never edits collision boxes, triangles, floor JSON, active actor state, store roots, building geometry or shared resources. Persistent maps are intentionally not advertised as globally bounded.

**State transitions:** first request → retained parent/data + building/index initialization + resident surfaces; hidden/unprotected after grace → eight-entry cold surface cache; oldest excess → detached/disposed surfaces, parent/data/buildings/indexes retained; return request → same parent and newly allocated identical surfaces; visibility only after surfaces are ready. Rebuild failure leaves the cell held/not visible and allows a later retry. Optional prefetch remains separate from authoritative `floorData` until demand consumes it.

The cap is eight **unprotected cold surface cells**, not eight total city chunks. Visible/protected/recently used cells can exceed it safely. The speculative data cap is 12 entries plus one active fetch (the active promise occupies a capped entry). Geographic support/map data and mapped architecture retention remain unresolved broader memory owners.

## Verification method

`tools/qa-phase1d.html` and `tools/navigation/phase1d-probe.js` extend the existing save-isolated Phase 1C fixture. The same eight source-backed stops, three laps, fixed **1280×720 DPR 1**, effect scale 1 and unchanged visual settings are used for both runs. Each stop retains 300 warmed RAF intervals. The same local computer/browser and renderer are used sequentially, with a fresh iframe and paused actors for each run. This is camera traversal, not newly activated walking/traffic. Storage is in-memory and forwards zero persistent writes.

The harness uses `cache:'no-store'` for its source/probe documents and records SHA256 of the game document. An earlier attempt reused an old browser document; it was discarded and the paired runs were repeated with source verification. “Cold” here means not yet built in that fresh world instance; HTTP geographic/asset caches are not purged. No forced GC, isolated heap snapshot, GPU timer or thermal control is claimed. No clean release-hardware certification is inferred from a single pair.

The benchmark accounts for surface meshes/CPU buffers separately from total geometry buffers, renderer resources, heap estimates, collision indexes and chunk retention. It also counts missing visible surface meshes against source polygon layers. A dedicated round-trip uses actual Three.js geometry, comparing all position/normal/UV/index buffer bytes by a deterministic fingerprint and byte/mesh counts; it verifies original material/group/map/collider/store identity and unchanged floor-index reference count. The fixture temporarily relaxes its own cooldown/cold-cell count to exercise a safely hidden candidate; production policy is restored immediately.

`tools/test-geographic-surface-cache.cjs` tests exclusive disposal and shared-resource preservation; visible/player/camera/helicopter pins; pending surface/full chunk and concurrent-demand pins; rollback; deduplicated concurrent restoration; bounded, stationary non-churning speculation; failed-prefetch demand fallback; and byte-identical runtime scope outside the adapter. Existing production collision helpers are exercised again through the Phase 1C body probe.

## Remaining geographic blockers

Phase 1C route authorization, full-route/body-size/sidewalk and activity-planner acceptance, vertical survey/tunnel/headroom limitations, water-datum approval, legacy migration and territory registration remain held. This work does not approve or apply location migrations. It does not alter Skydeck navigation, helicopter/police logic, factions, combat, missions, character models or saves. `NPCS_ENABLED=false` and `VEHICLES_ENABLED=false` remain unchanged.

Further resource work should begin with mapped-batch/interior/index ownership and a heap allocation/retention study. The smallest next implementation candidate is explicitly separable mapped render batches with exact reconstruction and persistent collision/interior ownership; do not globally dispose a chunk or reusable architectural template. Largest individual triangulations and mapped-building batch creation still need profiling before a worker or scheduler change is justified. Do not lower visual quality to meet the budget.

## Regression evidence and reproduction

[Regression log](validation/phase-1d-regressions.txt): **23/23 geographic checks pass** at implementation commit `eafc584`, with the explicit `4969eff` geographic baseline. The gate also verifies protected files do not mutate while tests run. The legacy entrypoint, architecture/infill, map, water/shoreline, building/site, floor/store and collision checks all pass.

The historical map-only test compares uncommitted HTML against `HEAD`; it initially rejected the intentionally changed geographic adapter before the isolated runtime commit. It passes after that commit. The new surface-cache test independently compares all non-adapter HTML against the fixed Phase 1C baseline, so committing cannot hide unrelated runtime changes. Geographic source data, models, creator data and all non-adapter runtime modules are unchanged from `4969eff`.

The new cache regression, existing exact-collision probe regression and Phase 1C preparation validator also pass. The latter still reviews all 158 records with no migrations or grants applied. These tests do not close the four unrelated historical character/cast/editor/Port-HQ fixture issues recorded in earlier phases.

Commands from the repository root:

```sh
node tools/test-geographic-surface-cache.cjs
node tools/navigation/test-physical-probe.cjs
../work/geo-env/bin/python tools/navigation/phase1c_validation.py
../work/geo-env/bin/python tools/run-geographic-checks.py --baseline-ref 4969eff
python3 tools/navigation/compare_phase1d.py
```

Serve the repository root. Run `/tools/qa-phase1d.html?label=baseline&cache=off` and then `/tools/qa-phase1d.html?label=cache&cache=on` sequentially, using the full three-lap button; preserve the visible result JSON as the before/after files. The physical-only button is useful for focused follow-up. Browser source/probe fetches bypass document caching; geographic asset fetch policies remain unchanged. The benchmark records game-source hash, actual canvas size, DPR/effect scale, browser agent and reported hardware concurrency. This host reports eight concurrent logical workers; full hardware/GPU specifications and thermal state were not collected.

Validation-only files/functions: `tools/qa-phase1d.html` (`boot`, run/physical buttons, fixed iframe, source hash/storage isolation), `tools/navigation/phase1d-probe.js` (surface accounting, visible-mesh checks, camera-only streaming override, actual geometry round-trip), `tools/test-geographic-surface-cache.cjs` (VM lifecycle/prefetch/scope tests), `tools/navigation/compare_phase1d.py` (read-only paired-evidence checks), and new evidence under `docs/validation/`. None are bundled into the playable game.


## Matched before-and-after measurements

Evidence: [before](validation/phase-1d-before.json), [after](validation/phase-1d-after.json), [read-only comparison](validation/phase-1d-comparison.json). Both runs loaded game-source SHA256 `1845f1d0460f2a9bf21c0a22a0671c6f8c7920c40a09580dbd4aa59cc3a90513`; only the URL cache policy differs. Both complete 24 stop samples over three laps, approximately **76,176 m** accumulated camera travel. Canvas 1280×720, DPR 1 and effect scale 1 match at every stop; browser UA is Chromium 157 on the same Mac host, reporting eight logical concurrency slots.

At the final Brickell return:

- Resident surface cells **149 → 62** (maximum sampled enabled residency 91). Stable parent/floor-data cells remain 149; mapped chunks remain 93. These unchanged retained counts are intentional.
- Surface meshes **7,414 → 2,492**, a **66.4% reduction**.
- Surface geometry buffers **6,090,418 → 2,712,320 bytes**, a **55.5% reduction** (3,378,098 bytes released).
- Total reachable geometry/instance buffers **343,980,270 → 340,602,172 bytes**, approximately **0.98% reduction**. Non-surface buffers are exactly **337,889,852 bytes in both runs**; most retention is therefore still in protected architecture/shared assets. Buffer bytes do not include geometry parameter objects, whole heap or GPU allocation bytes.
- Unique geometry objects **15,903 → 10,981**. Renderer geometry resource counts **4,562 → 4,311**; textures **282 → 282**. Program counts 60/59 reflect lazy compilation; no shader or quality setting was changed.

Latency and frame measurements:

- Largest stream-await time **1,349.2 → 1,334.7 ms**. First-lap total **2,724.3 → 2,696.8 ms**. This roughly 1% wall-time difference is too small and the pair too limited to claim a general cold-loading speedup or isolate prefetch benefit.
- Largest observed streaming RAF gap **167.3 → 117.2 ms**, approximately **30% lower** in this pair. The worst enabled gap still exceeds the proposed 100 ms target. Largest new-area readiness still exceeds the proposed 1,000 ms target.
- Repeated-lap maximum stream wait **1.2 → 26.0 ms**. Released surfaces must be rebuilt: bounded retention trades near-instant permanent-cache revisits for this measured rebuild cost. It remains below the proposed 50 ms warmed readiness target in this route.
- Warm medians remain **16.7 ms** at every stop. Per-stop p95 ranges **16.8–17.7 ms before**, **16.9–17.7 ms after**; each uses 300 retained intervals. These are per-stop p95s, not a pooled distribution or GPU timings.
- Chromium heap estimates span **954,454,285–1,330,319,785 bytes before**, **919,984,482–1,258,213,852 after**. Endpoint heap is **961,441,590 before / 972,772,594 after**. GC/context variance prevents assigning a whole-heap saving to this change; no engine heap guard triggered.

**Visible output and physical preservation:** at all 24 paired stops, visible geometry-buffer bytes, whole-frame draw calls and triangles match exactly. Final values are 70,448,090 visible buffer bytes, 1,279 draw calls and 317,395 triangles in both runs. No missing visible surface mesh was detected at any stop. No browser console errors were captured in the final validation tab. Both actor snapshots are unchanged and both fixtures forward zero persistent writes. No global claim about unrelated tabs' save activity is made.

All **11 physical result records match exactly** between runs. Ten representative Key/Port/connector/entrance/lobby cases retain zero blocked/unsupported/headroom/step findings. The existing direct Skydeck waypoint-link case remains held with 279 collision and 111 headroom findings; its authored planner and behavior were not modified. This is representative support validation, not certification of every route/body size.

Actual Three.js release/reload round-trip for cell `6_-2.json`: **109 meshes, 61,302 buffer bytes, fingerprint 3182002125** before and after. It passed release, identical geometry bytes, shared material identity, same parent, same map JSON, same mapped group/collider arrays, unchanged floor-index count and unchanged existing store identity. This proves reconstruction for that exercised cell; source-preservation and general regression tests provide the broader safeguards.

**Repeated-lap retention:** enabled lap endpoints 1/2/3 are identical at 2,712,320 surface-buffer bytes, 2,492 surface meshes and 340,602,172 total geometry-buffer bytes. Floor/collision caches also remain constant (221,922 floor triangle references; 96,681 mapped collider records). Release/reload counters rise as intended, not as retained mesh accumulation. There is no progressive retained CPU geometry/cache growth on these laps.

Renderer geometry upload/resource endpoints are **3,813 → 4,306 → 4,311**. The five-resource difference between laps two and three does not accompany any endpoint increase in reachable geometry objects or bytes. Rebuilding visible subsets changes which retained geometries have been uploaded; the aggregate counter alone cannot identify individual GPU ownership or establish a leak. **A complete GPU plateau is not certified.** Longer fixed-route runs with allocation/disposal attribution remain a blocker before broadening eviction or declaring release-level memory stability. No global GPU-memory-byte measurement is claimed.

The targeted resource-reduction criterion is met on this route, with unchanged measured visible/physical outputs and 23 passing geographic regressions. Overall geographic/performance closure remains held for the cold-gap/readiness budgets, protected mapped/template retention, longer GPU stability evidence, and earlier geographic authorization/vertical/migration blockers. No Phase 2 system has been enabled.
