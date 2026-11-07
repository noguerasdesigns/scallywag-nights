Current building fill layer: see `docs/MAPPED_CITY_DENSITY.md`. The preserved-asset migration counts below describe the original geographic stage; newly authorized footprint buildings now fill 649 of its formerly empty Brickell lots, plus mapped lots elsewhere in the playable territory.

# Geographic Brickell — existing cyberpunk city

## Compare in the actual game

- `/?layout=geographic`: geographically placed Brickell, including Brickell Key and its bridge.
- `/` or `/?layout=legacy`: the original grid, preserved for comparison.
- `?area=brickell` remains a geographic-preview alias. The explicit `layout=legacy` wins over that alias.

Checkpoint before this source audit: `checkpoint/brickell-before-source-audit-ae41d04`. The earlier pre-geographic checkpoint is `e2e50b6`. Source model files remain byte-identical; no old-repository renderer, building generator, palette, material, lighting, or camera code is imported.

## Geographic source decisions

The old `slop-newyork` reference is pinned at `968dcb28958327bb9996219adfc85c34a2732d54`. Its OSM snapshot is July 28, 2026; the destination's base snapshot is November 1, 2026. The old generated frame is an equirectangular approximation centered at 25.78, -80.17. Its generated world coordinates and rounded-coordinate graph are not copied.

Only 62 missing Brickell Key ways outside the base query coverage are transferred from raw WGS84 geometry: 38 service roads, 13 footways, one pedestrian way, and 10 building footprints. Shared nodes use the newer destination coordinates. Eighteen older missing features inside the newer query coverage are held for review rather than reintroduced. The newer destination already contains Brickell's principal streets, the island coastline and the Miami River bank multipolygon. Its existing importer, OSM-node/layer network, projection and 250 m chunk format are reused.

The source renderer's arbitrary coastline closures and fixed 5 m bridge height are rejected. Existing destination multipolygon relations are now assembled from actual closed outer/inner way rings, including building courtyards and river-bank outlines; incomplete rings are held rather than guessed. The developer viewer honors those holes. River polygons stream by chunk.

Detailed decisions: `geodata/migration/miami-source-audit.json`. Protected dimensions, positions, materials and asset hashes: `geodata/migration/cyberpunk-city-inventory.json` and `geodata/brickell/skyline-assets.json`.

## Environment preservation and placement

All 35 original interactive building identities and all 71 existing skyline assemblies are retained, including the five original Brickell Key towers. The native Crown & Lion and unique Scallywag Towers are preserved. Original skyline façades, roofs, crowns and neon strips are recovered from their existing material-batched geometry; nothing is regenerated or restyled.

Compatible additional lots reuse ordinary existing models through instancing. Models remain at unit scale. Placement includes conservative overhang clearance, street-facing orientation, water/road exclusion and neighboring-model checks. Every real lot has a status and source id in `lotStatus`; incompatible lots remain identified placeholders. No modern-Miami building models are imported.

Original lamps, palms, planters, benches, bins, manholes, puddles and steam anchors migrate as complete rigid assemblies. Their original materials, UVs and geometry are reused, with static batches per geographic cell. Collision and lamp-light anchors move with their models. The original river-water material is used for the real Miami River; the original bay-water material is used for the bay. No lighting settings, shaders, camera controls or render-quality settings are changed.

The geographic adapter preserves the original doors, hospital, building numbers and placement-dependent anchors. No NPCs, vehicles, combat, missions or traffic systems are added. Existing disabled ambient systems stay disabled.

Scallywag Towers is placed in a clear mainland waterfront block at unit scale. Its existing residents and spatial anchors migrate together; the Skydeck has no navigation label, marker or footprint hint.

## Performance and verification

Floor geometry loads near the player in 250 m cells. Requests are bounded and retry transient failures. Additional ordinary buildings share source geometry/materials through instancing. Visibility and active collision shields are limited by geographic cells; roof surfaces are indexed when their cells become relevant. Original architecture and rendering quality are preserved.

Validation checks required street names, metre scale, source asset hashes, model clearance, all original identities, Brickell Key land, bay water, Miami River water, and a route across the actual Brickell Key bridge using the destination's OSM node-id/layer network. It does not invent intersections from rounded coordinates. `tools/qa-brickell.html` verifies the main playable iframe, floor support, interactions and frame timing; it also loads the original grid for comparison.

Local browser validation: original grid sample 60.4 FPS (median 16.7 ms, p95 17.6 ms); optimized geographic spawn sample 60.8 FPS (median 16.7 ms, p95 17.6 ms). Each sample is 2.5 seconds at the same viewport and render quality, not a city-wide performance guarantee. Distant Port architecture loads on approach or explicit travel. Stationary collision cell sets are reused. Geographic JSON revalidates its HTTP cache so regenerated bridge chunks are used on reload.

## Explicit limits

This is the Brickell district stage. Existing out-of-scope context and the previously built port layer are retained; no other neighborhood is expanded by this work. The stage extent is not presented as an administrative district boundary.

Missing road widths remain flagged approximations. Bridge horizontal alignments and connectivity are checked, but surveyed vertical deck/tunnel profiles are unavailable in these inputs. Flat preview decks are not claimed to be surveyed heights. Old fixed bridge-height rules are not imported. Original grid bridge decorations and paint that cannot be placed honestly remain preserved in the rollback layer pending geographic review.

The legacy metro and distant jail remain pending their own placement audit. Their behavior is not rewritten as part of this city-only change.

## Reproduce

Use Python with Shapely, pyproj, numpy and networkx:

```
python tools/geo/audit_miami_sources.py /path/to/sparse/slop-newyork
python tools/geo/inventory_skyline.py
python tools/geo/osm_import.py geodata/cache/miami_osm_overpass.json geodata geodata/supplements/brickell-key-osm.json
python tools/geo/prepare_brickell.py
python tools/geo/build_brickell_runtime.py
python tools/geo/build_brickell_street_props.py
python tools/geo/validate_brickell.py
node tools/test-geographic-loading.cjs
node tools/test-brickell-colliders.cjs
node tools/test-collision.cjs
node tools/test-port-collision.cjs
node tools/test-architecture-library.cjs
```

Geographic data: © OpenStreetMap contributors, ODbL 1.0. See the existing manifest and source documentation. New data retains source OSM identities and provenance.
