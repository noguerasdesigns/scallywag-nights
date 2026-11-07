# Playable Brickell geographic stage

The original layout is checkpointed at `e2e50b6` (before geographic changes). Finley/Red Notice is separately saved in `7029c5d`. Use `/?layout=legacy` to run the original city; `/?area=port&layout=legacy` retains the original port preview. Normal Explore now loads the geographic stage. No source asset files were edited.

This stage uses the repository's cached OpenStreetMap data, its existing metre-based transverse Mercator CRS, and the existing PortMiami OSM extract. Positive X is east; positive Z is south. Horizontal scale is one Three.js unit per metre. OpenStreetMap contributors, ODbL; see the existing geodata source and license documentation.

## Implemented

- All 35 original interactive building identities are retained, repositioned and rotated into compatible real lots. Geometry and materials are reused at unit scale. The native Crown & Lion remains its original model.
- The Brickell core placement extent is bounded, rather than presented as an invented administrative boundary. Downtown terrain and the existing PortMiami area share the same coordinate space.
- Existing street alignments, water boundaries, paths and bridge ways provide the geography. The Miami River crossings and Port Boulevard connect Brickell to Dodge Island. The checked road-centerline route is approximately 5 km.
- Geographic land, streets, sidewalks and bay water use existing materials. Floors load in 250 m cells near the player, with bounded requests and retry recovery; map browsing also loads visible cells. Roof support comes from the relocated mesh geometry.
- Rotated collision volumes are fitted as narrow inscribed strips so enclosing boxes do not obstruct entrances. Source collision heights and movement/interaction code are preserved.
- Doors, building numbers, hospital sign/respawn point, faction anchors, existing outdoor actors, lamp meshes and lighting anchors move with the geography. Interior coordinates are separated from the expanded exterior. No NPCs or vehicles are created.
- Scallywag Towers remains unique and unscaled, placed in a clear real waterfront block, with the yacht over water. Its metadata, existing residents and coordinate anchors migrate together. The Skydeck remains unmarked on navigation maps.
- The existing PortMiami travel button remains available in addition to the continuous road connection. It preserves the selected character, inventory and return position.

## Explicit review items

- OSM horizontal geometry is used directly; missing street widths retain inference flags. Bridge decks currently provide a flat walkable surface. Surveyed vertical bridge/tunnel profiles require a later geography stage; tunnels are not represented as surface streets.
- Real lots without compatible existing assets remain empty. No new buildings are generated to fill them.
- The original metro and distant jail remain in the legacy layer pending geographic placement. Their route/control systems were not rewritten. Unassigned benches, planters and remaining environmental dressing are retained in the original asset layer for review, rather than deleted or replaced.
- Faction zones remain fictional game territories, not claims about real neighborhood administrative boundaries. Existing disabled ambient NPC/vehicle systems remain disabled.
- This is a bounded Brickell/Downtown/Port connection stage, not a reconstruction of all Miami.

## Reproduce and verify

Run with Python including Shapely, pyproj and networkx:

```
python tools/geo/prepare_brickell.py
python tools/geo/build_brickell_runtime.py
python tools/geo/validate_brickell.py
node tools/test-geographic-loading.cjs
node tools/test-brickell-colliders.cjs
node tools/test-port-collision.cjs
node tools/test-collision.cjs
node tools/test-architecture-library.cjs
```

`tools/qa-brickell.html` checks the actual playable iframe, uploaded asset scale, hospital entry/exit, road-floor samples and the existing area travel control. `connection-route.json` is a QA route derived from existing OSM centerlines, not a fabricated road.
