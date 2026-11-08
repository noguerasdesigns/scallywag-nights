# Architectural ground floors

This pass separates the existing city's ground floors from repeating upper facades. Geographic roads, footprints, placements, building heights, roof silhouettes, original model files, character models and gameplay controls are unchanged.

## Coverage

`geodata/ground-floors/manifest.json` covers all 4,557 streamed mapped buildings, across the current geographic city and PortMiami coverage. Every record has a category, seeded variation and explicit base height. Existing OSM building/use tags take priority. Buildings without use tags are classified from their existing visual style and height; low Port warehouses use an explicitly marked inferred category. These are architectural templates, not claims about real-world tenants.

- 3,589 contained street-facing rooms receive physical furnished lobbies and proximity doors.
- All 388 existing walk-in businesses retain their names, layouts, doors, furniture and existing apertures.
- 580 footprints cannot safely contain the minimum street-facing room. They still receive a distinct architectural base; no entrance is fabricated. Their IDs and reasons are retained in the manifest review list.
- Reused skyline models receive shared structural bands, masonry bases, raised inset glazing and columns. Their upper source geometry/materials are retained. Bespoke original block storefronts and unique landmarks, including Scallywag Towers and the original pub, keep their already-designed bases and established entrances rather than receiving duplicate lobby geometry.

## Rendering and interiors

`tools/ground-floors.js` splits shell triangles at each base height. It interpolates original UVs and normals and retains the original upper material assignments. Lower sections use a separate non-repeating material. Horizontal transition trim, columns, wall bases and raised sill glazing provide an architectural boundary. Ground-floor shell apertures are actually cut out; transparent lobby windows look into furnished 3D rooms.

Residential lobbies contain reception, seating, mail/package areas and elevator portals; offices add security and reception; hotels add concierge/luggage areas; smaller residential entrances use compact mail/stairwell layouts; commercial entries preserve the existing business system; industrial bases use limited glazing, service desks and loading shutters. Elevator/stairwell portals are architectural details; this does not add new transit gameplay. Seeds vary heights, finishes, furniture handedness, reception positions and frontage dimensions. Door height is capped below the actual ceiling, including smaller apartment entries.

New rooms use the existing store proximity-door controller, occupancy hold, delayed closing, furniture instancing, swept collision and interior light pool. Entry/exit is continuous at the existing ground elevation, with no teleportation. Mapped wall collision segments split at frontage boundaries so apertures do not remove adjacent wall collision. Existing storefront clipping handles both the old wall material and the newly separated base material.

Static base geometry is batched with each existing streamed building chunk. Reused skyline details are batched by material before existing instancing. New lobby shells stream within 155 metres and are evicted beyond 245 metres; furniture uses the existing closer detail range. Sign textures are shared by category/variant. No per-building real-time lights or new texture downloads are introduced.

## Validation and inspection

`tools/geo/build_ground_floors.py` reproducibly builds the manifest using the repository's existing OSM cache, density footprints and road graph. It requires the same Shapely environment used by existing geographic tools. `tools/geo/validate_ground_floors.py` validates all 4,557 records, all 3,589 fitted room polygons, original roof limits and six architectural categories. `node tools/test-ground-floors.cjs` tests material splitting, UV interpolation, both old/new facade apertures, deterministic furnishing, bounds and entry corridors.

The ten-building Brickell pilot includes two each of residential, office, hotel, commercial and apartment uses. `tools/qa-ground-floors.html` tests real loaded proximity doors and swept entry/exit in both directions, then exposes facade/interior views and performance measurement. All ten passed initial and final browser testing with open doors, visible furniture and no blocked central path. Industrial layout bounds are validated with all other fitted rooms; industrial geometry uses the same controller.

Existing storefront facade, collision, walk-in store, business catalog, architecture library, mapped collision, geographic infill, Brickell collision, geographic loading, city loading, Port collision, Skydeck navigation and police-world regressions passed. The navigation map scope check passed against the implementation checkpoint. The existing injected browser MutationObserver error is unrelated; a source skyline mesh missing normals was handled before base splitting.

Run the game with `?layout=geographic`; existing legacy layout remains available. The original player tab is left running; refresh it to load this pass. The QA page is separate so verification does not move the player's live character.

Rollback checkpoint on GitHub: `checkpoint-before-ground-floors-2a2c2fa`.

Final local sample (90 animation frames, residential pilot): median 16.7ms, p95 33.2ms; 154 loaded store/lobby states, 11 detailed interiors, 7 visible, two pooled lights; store/lobby update average 0.30ms. This is a local sample, not a hardware-independent frame-rate guarantee or a controlled before/after benchmark.
