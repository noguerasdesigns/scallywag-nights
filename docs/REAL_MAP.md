# Real-world Miami map: audit, import pipeline and first validated block

Status: **playable Brickell behind a development flag.** Open `/?layout=geographic` for the existing cyberpunk city on geographic Brickell streets, including Brickell Key. `/` and `/?layout=legacy` preserve the original grid for comparison. `realmap.html` remains a diagnostic data viewer; its footprint extrusions are not imported into the game.

The original 35 interactive buildings, 71 skyline assemblies, source materials and unique landmarks are retained. Compatible additional lots reuse existing models with instancing; unmatched lots are explicitly identified. The source-repository audit, projection decisions, asset inventory, validation and remaining limitations are documented in `geodata/brickell/README.md`. The old source renderer and art style are not imported.

The sections below describe the original foundation and its first validated block; the new Brickell adapter builds on that infrastructure.

## 1. Audit of the existing coordinate system and map

- Engine: three.js r128, Y up, units nominally metres. x = east, z = south.
- Play area: a stylised 5x5 grid, `BLOCK = 34`, `ROAD = 18`, `PITCH = 52`. The player is clamped to `WORLD = 135` (index.html), with
  a waterfront strip to `EAST_X = 171.4` for Scallywag Towers.
- It is **not georeferenced.** Compared with real Brickell blocks (about 150-170 m), the grid is about 0.3 scale, and its streets do not
  follow real alignments.
- Systems that depend on these coordinates:
  - gang turf rectangles (`GANGS[].zone`, `turfAt`)
  - building lots (`city.json`)
  - street props, solids and lamps (`street-data`)
  - transit (`transit-data`)
  - Scallywag Towers (`tower-data`, x 139-200)
  - weapon and ammo pickups, flying-car lanes, NPC routes
  - `xBound`/`zBound`, car clamps
  - `city.glb` / `street.glb` / `tower.glb`
- Conclusion: a 1:1 real map cannot be dropped into this grid without moving every system above. It has to be a new world layer,
  with gameplay migrated onto it step by step (see section 6).

## 2. Data and licence

- Source: OpenStreetMap via the Overpass API, one export of bbox 25.735-25.790 N, 80.245-80.185 W
  (Little Havana, Brickell, Downtown, Mercy Hospital).
  - OSM base timestamp: 2026-11-01T06:07:35Z.
  - Cached at `geodata/cache/miami_osm_overpass.json` (43.6 MB).
- Licence: ODbL 1.0. Attribution "© OpenStreetMap contributors" (https://www.openstreetmap.org/copyright) must stay visible wherever
  the map is shown.
- Reproduce: re-run the Overpass query in `tools/geo/README` (to come), or use a Geofabrik Florida extract. Do not scrape tile servers.

## 3. Coordinate system (new real-world layer)

- CRS: local Transverse Mercator `+proj=tmerc +lat_0=25.765717 +lon_0=-80.219525 +k=1 +x_0=0 +y_0=0 +ellps=WGS84 +units=m +no_defs`.
- 1 three.js unit = 1 ground metre.
- Anchor (0,0) = SW 8th St x SW 15th Ave = 25.7657173, -80.2195252 (osm node n99117796).
- Every feature keeps its OSM id (`w…`/`r…`/`n…`) and WGS84 coordinates.
- Chunks: 250 m tiles in `geodata/chunks/c_i_j.json` (616 chunks). Each tile has separate layers: roads, paths/sidewalks,
  buildings, water, parks, landuse, transit, controls.
- Road network: `geodata/network.json`, a directed graph built only from shared OSM nodes. Bridges keep their layer, so overpasses never
  create false intersections.

## 4. Measured accuracy (what is actually verified)

**Projection**
- Round-trip error: 2e-06 mm.
- Planar (game) vs WGS84 geodesic distance from the anchor:
  - Mercy Hospital: 2883.164 m vs 2883.201 m (-12.94 ppm)
  - Brickell City Centre: 2614.562 m vs 2614.581 m (-6.94 ppm)
  - Downtown: 2759.549 m vs 2759.556 m (-2.65 ppm)
  - Bayfront Park: 3516.973 m vs 3516.982 m (-2.54 ppm)

**Validated block: SW 8th–9th St, SW 15th–16th Ave, Little Havana**
- Bounding streets: Southwest 15th Avenue (living_street), Southwest 15th Avenue (pedestrian), Southwest 15th Avenue (residential), Southwest 16th Avenue (residential), Southwest 8th Street (primary), Southwest 9th Street (residential).
- Area 8996.93 m² planar vs 8996.93 m² geodesic. Perimeter 380.262 m, error 0.0 mm.
- 7 buildings. Height sources: {'osm:height': 5, 'approx:default-6m': 2}.
- The east side of the block is a **pedestrian** stretch of SW 15th Ave beside Domino Park in OSM. It is imported as such, not turned into a road.

**Network (whole bbox)**
- 40342 nodes, 68718 directed edges.
- 16 connected components; the largest has 99.65% of nodes. The others are mostly service roads cut by the bbox edge.
- Strongly connected (one-way aware): the largest component has 96.47%.
- 450 crossings between different layers, correctly left unconnected.
- 9 same-layer crossings with no shared node, flagged for review (OSM data issues or missing layer/bridge tags).

**Not verified**
- Absolute positional accuracy of OSM itself (needs imagery or survey comparison; planned for comparison mode with USGS public-domain imagery).
- Kerb lines and real road widths.
- Building heights are taken as tagged; they were not re-measured.

## 5. Missing data (flagged, approximated only for rendering; placement unchanged)

| Item | Missing | Approximation |
|---|---|---|
| Road width | 100.0% of roads | lanes x 3.3 m, flagged `approx:lanes*3.3m` |
| Lane count | 48.48% of roads | default by road class, flagged |
| Building height | 5.86% of buildings | 6 m default, flagged; another 0.55% derived from levels |
| Bridge deck heights | all | OSM layer x 6.5 m, flagged |
| Open sea polygon | not built | coastline imported as lines; open water still to be derived |
| Speed limits | 6192 road ways | none applied |

## 6. Migration plan (nothing replaced yet)

1. **Real-map viewer** (done, `realmap.html`, open it at `/realmap.html` on the game server): `realmap.html` with layered rendering, 250 m chunk streaming, merged and instanced geometry, building LOD,
   culling, bridge decks at layer height, GPS inspector, distance tool, missing-data highlighting, connectivity test, and a comparison
   map (OSM tiles / USGS imagery) with the imported geometry overlaid.
2. **Expand** past the block to Little Havana, Brickell, Downtown and Mercy Hospital, re-validating each.
3. **Game integration** behind a switch, keeping the current world as the default until each system is ported:
   collision from building footprints, walkable and drivable masks from the network, turf polygons on real streets, transit on the
   OSM Metrorail/Metromover alignments, then Scallywag Towers placed on its real Brickell waterfront lot.

Scripts: `tools/geo/osm_import.py` (import, chunking, network, report) and `tools/geo/validate_block.py` (block validation).

## 7. Developer viewer (`realmap.html`)

**Rendering**
- Separate layers: buildings, roads, sidewalks/paths, water, parks, land use, transit, traffic controls, bridge piers. Each can be toggled.
- 250 m chunk streaming. "Validated block" loads only the block area; "Stream around camera" loads and unloads chunks as you move.
- Merged geometry per chunk and layer. Instanced markers for traffic controls. Building LOD (instanced boxes beyond about 700 m). Frustum culling.
- Elevated roads and rails sit at their (flagged) deck height, with piers underneath. Different layers never share nodes.

**Tools**
- GPS inspector on hover: local x/z/y, lat/lon, and the feature's OSM id, tags and data sources, with approximations marked ⚠.
- Distance tool: click two points to get the planar distance vs the Vincenty WGS84 geodesic distance.
- "Highlight missing / approximated data": approximated building heights turn orange, approximated road widths ochre or orange.
- Connectivity test: runs on the directed network for the loaded chunks. Shows components, strongly connected share and dead ends (red).
- Comparison map: USGS public-domain imagery or OSM tiles, with the loaded geometry re-projected from game metres back to WGS84
  and overlaid, so the whole projection chain is checked against the reference.

**Checked in a headless browser (validated block, radius 1)**
- proj4js round trip 0.0000 mm.
- 900 network nodes, 4 components (largest 97.6%), 86.8% strongly connected, 73 dead ends (mostly cuts at the edge of the loaded area).
- The GPS inspector returns the OSM building id and its height source.

**Not checked:** the comparison map tiles were not tested here (the test machine can't reach tile servers). They should be checked in a normal browser.
