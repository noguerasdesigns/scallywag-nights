# Biscayne Bay shoreline correction

The missing water was caused by incomplete geographic topology, not by the map palette. Cached mainland coastline ways ended at OSM node `1326280666` and resumed at `4395340410`. The connecting coastline way `1301088912` was absent. Polygonizing that incomplete line against the stage rectangle filled part of the Downtown–Port channel as mainland. The old island selection also missed coastlines assembled from several open OSM ways, including Watson Island.

The complete missing way and its original nodes are stored in `geodata/supplements/downtown-coast-gap.osm`, retrieved from the official OSM API:
https://api.openstreetmap.org/api/0.6/way/1301088912/full

`tools/geo/miami_shoreline.py` assembles existing cached coastlines, the existing PortMiami XML and that supplement by stable node IDs. It checks for dangling coastline endpoints inside the current extent and classifies polygonized faces using OSM's land-side direction, accounting for the game's z = -north projection. It refuses ambiguous or incomplete topology instead of guessing a closing edge. Existing multipolygon outer/inner handling supplies water and river boundaries.

`geodata/shoreline/miami.json` is the shared shoreline record. `tools/geo/fix_biscayne_water.py` changes only land, water and river layers in the existing floor chunks and runtime geography. The minimap and full-screen map read those same chunks as the playable Three.js world. The ordinary runtime builder calls the same repair writer so a subsequent rebuild cannot restore the faulty fill.

## Preservation

- Current geographic bounds and chunk inventory stay exact.
- Roads, bridges, paths, sidewalks, object placements, building footprints and source assets retain their original data and positions.
- No map size, default zoom, cartographic styling, lighting, material, shader or gameplay changes.
- Existing water offsets remain separate from terrain: bay -0.08 m, river -0.35 m, horizon fallback -0.5 m, all relative to the existing world Y datum. The renderer reads the same recorded offsets; no terrain elevation changes were used.
- True coastline land is never expanded to cover buildings. Three existing source coastal roof/structure overhangs are retained at their original positions and narrowly recorded under `shorelineOverhangs`. Visible water is masked below building footprints and at-grade road decks. Actual bridge crossings retain underlying water. These masks do not create land.

## Validation

`tools/geo/validate_biscayne_water.py` checks the Downtown–Dodge channel, river mouth, mainland/Brickell/Brickell Key/Dodge/Watson land controls, island separation, the water band surrounding Dodge, valid holes and complete land/water coverage. It verifies every existing tile against the shared shoreline, visible water clearance at buildings and at-grade roads, and water beneath actual Port Boulevard bridge ways. It also compares protected runtime fields and map styling/assets against the pre-fix checkpoint.

Existing city placement validation retains strict checks, accounting only for the three explicitly verified coastal structures and a 5 mm projected-coordinate precision tolerance. No buildings are moved or reshaped. Other water, collision, store and geographic regression checks remain in place.

`tools/qa-biscayne-water.html` tests actual Three.js floor meshes using downward ray casts at the same geographic control points. It verifies the real minimap water color at a known water sample west of the Dodge shoreline. The map preview uses existing map controls for viewing and zooming; its production defaults are unchanged.

Source: © OpenStreetMap contributors, ODbL 1.0. Existing destination data and projection are reused.
