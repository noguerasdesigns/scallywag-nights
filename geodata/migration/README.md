# Geographic coordinate migration — stage 1

Checkpoint: `f304ea2`. No live-game changes have been made in this stage.

The existing OpenStreetMap cache (OSM base 2026-11-01) is the authoritative source.
`little-havana-stage.json` stages the validated block near SW 8th Street / SW 15th Avenue,
its WGS84 polygon and meter-based local coordinates, and intersecting road/path records.
One game unit is one meter; +X east, +Z south, +Y up. No square-grid fitting or model scaling.
OSM data attribution: © OpenStreetMap contributors, ODbL 1.0.
https://www.openstreetmap.org/copyright

`protected-assets.sha256.json` fingerprints existing models, character resources, and cards.
Geographic OSM building footprints are layout evidence only; they must not generate replacement buildings.
No object has been automatically matched to an OSM building. Unknown correspondences remain unresolved.

## Integration conflicts requiring a map-only adapter

- The live world uses BLOCK=34, ROAD=18, PITCH=52 and WORLD=135.
- ROAD_LINES, ROADS, pavement snapping, traffic routes, turf lookup, collision/world bounds,
  and transit use synthetic coordinates. Replacing geometry alone would break their alignment.
- Blender city meshes combine road surfaces and protected building/detail content.
  First inventory mesh ownership and separate existing road geometry from existing building groups,
  retaining vertex data, materials, textures and object identities for every building.
- Existing buildings need confirmed destinations; use a reviewed placement manifest with rigid
  translation/rotation only. Unknown buildings must stay in the review list, not be deleted.
- The cache extent is 25.735…25.790 N, −80.245…−80.185 E; it does not cover the full requested territory.
  Fetch authoritative OSM coverage for PortMiami, Miami Beach, Coral Gables and Wynwood before staging them.
- Previous hand-drawn geographic map artwork is not an authoritative layout source.

## Controlled activation sequence

1. Validate the Little Havana block and protected asset fingerprints (this stage).
2. Inventory existing building groups, doors, collision boxes, attached signs and interior anchors.
3. Review real-world placement correspondences. Preserve unplaced objects in an explicit review registry.
4. Add a geographic layout adapter for surface lookup, network lookup and bounds; retain existing behavior.
5. Activate just the validated block after collision, door/interior and movement checks pass.
6. Expand authoritative coverage and repeat per section; do not infer missing streets or district boundaries.

Reproduce using Python with pyproj, shapely and networkx:

    python tools/geo/validate_block.py
    python tools/geo/prepare_migration.py

Live activation is intentionally absent until the specific protected-system conflicts above are resolved.
