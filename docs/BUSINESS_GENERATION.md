# Procedural businesses — Miami 2099

360 new businesses plus the preserved 15-store Little Havana pilot and 13 named mapped establishments: **388 walk-in stores**. Checkpoint: `checkpoint-before-business-catalog-4e32772`.

## Categories and layouts

All 30 requested categories are implemented with category-specific modular furniture:

- Cuban Cafeteria
- Bodega
- Tattoo Parlor
- Barbershop
- Beauty Salon
- Clothing Boutique
- Sneaker Store
- Jewelry Store
- Electronics Store
- Gun Shop
- Pawn Shop
- Pharmacy
- Medical Clinic
- Fitness Gym
- Boxing / MMA Gym
- Restaurant
- Fast Food Restaurant
- Bakery
- Cigar Lounge
- Liquor Store
- Nightclub
- Neighborhood Bar
- Laundromat
- Auto Repair Garage
- Motorcycle Dealership
- Cybernetics Clinic
- Robotics Store
- Virtual Reality Arcade
- Bank / Financial Center
- Florist / Plant Shop

Each category has five explicit zone blueprints: gallery, one-sided work wall, staggered bays, rear workshop, and perimeter showroom. Roles change position and order; two templates add rear service rooms and partition screens. This produces **150 base layouts**, all represented by actual fitted businesses. Seeded mirroring, materials, façade trim, signs, canopies and additional stations in larger vacant bays add variation. These are modular stylized interiors using the existing box/cylinder asset pool, not newly imported detailed furniture models.

## Geographic fit and persistence

The expansion fits rectangular rooms entirely inside unchanged, road-facing OSM building polygons, below original roofs. It excludes named establishments, civic buildings, explicitly classified residential buildings, water and road-surface overlaps. Streets, neighborhood/gang boundaries, landmarks, building footprints, characters and gameplay remain unchanged. The existing pilot and named-store manifests are byte-identical to the checkpoint.

New businesses have stable IDs, fictional names, category, building/cell/street references, façade and interior seeds, template ID, entrance coordinates, door type, hours and furniture references. Metadata for the preserved stores is stored separately in `legacyMetadata`; their original furnishing plans remain intact. Hours are informational and do not introduce access restrictions.

**Placement review limitations:** The repository has no administrative neighborhood boundary polygons. Neighborhood names are explicitly marked as provisional merchandising areas, not new geographic boundaries. South Beach is outside the existing playable coverage and is held for a future geographic stage. Of the 360 new businesses, 13 occupy explicitly classified commercial/retail/office buildings; 347 are proposed mixed-use ground floors in OSM `building=yes` footprints with unknown occupancy, individually flagged for review. They do not overwrite classified homes or existing named businesses. Existing rollout review entries remain held.

Area counts (provisional): Brickell: 24, Downtown: 83, Little Havana: 110, Overtown: 143. Neighborhood-preferred categories receive higher distribution weight while every category remains available elsewhere.

## Runtime integration and performance

The existing mapped-building façade aperture and walk-in collision adapter are reused. Windows use real transparent glass and show actual 3D furnishings. Five existing proximity-door mechanisms provide smooth sliding, double sliding, swinging, security and segmented entrances, with both-sided detection, occupied-doorway reopening and delayed closing. There is no teleport or loading transition.

`catalog.json` is the editable template source; the existing sync tool compiles its registry into the city adapter. Shells cull beyond 180m, detail builds within 110m, displays within 125m, and releases instance buffers beyond 240m. Door/collision updates activate within 90m. Furniture is instanced by shared primitive/material; two primitive geometry buffers and at most two pooled, non-shadowing lights serve interiors. No reflection rendering pass is added.

Final browser sample at the new cafeteria: median frame **16.7ms**, p95 **17.6ms**, store update **0.325ms**, two visible interiors and two lights. The earlier pilot sample was 16.7ms median / 17.6ms p95 / approximately 0.25ms store update. These short local samples are not a universal hardware guarantee. A 45-store tour retained only two nearby detailed interiors; its pre-shell-culling sample was 16.7ms median / 33.4ms p95.

## Verification

- `node tools/test-business-catalog.cjs`: 30 categories, 150 distinct plans, complete fixture roles, finite bounded modular geometry, deterministic identities, door proximity/occupancy/exit/elevation rules.
- `node tools/test-store-collision.cjs`: all 388 fitted rooms, actual swept movement, both directions, diagonal wall/camera handling, floor, ceiling and closed-door collision.
- `node tools/test-store-facade.cjs`: original upper façade retained, actual ground-floor aperture and all five open-door clearances.
- `node tools/test-walkin-stores.cjs`: preserved 28-store pilot/rollout layout and door regressions.
- `python tools/geo/validate_walkin_stores.py`: all 388 rooms inside original footprints, roof clearance and Calle Ocho frontage.
- `python tools/geo/validate_biscayne_water.py`: shoreline/water/road regression passes.
- Generator regeneration produces byte-identical `businesses.json` (SHA256 `ac291fb97cbc342f0b104ff55d595b2dd2b447f435a8524043fb2503e4f05d44`). No identical façade design indices occur within 45m among the new stores.
- Live browser: all 15 pilot stores plus one representative of every category (45 stores total) passed automatic-opening, real movement sweeps, stable layout and entry/exit checks. Keyboard W/S successfully entered and exited a cafeteria, with no legacy interior transition. Transparent façades were inspected in day and night views.
- Main HTML outside the city-adapter bundle is byte-identical to the checkpoint. Geographic runtime, pilot and named-store manifests are unchanged.
- Four pre-existing standalone harness failures reproduce with checkpoint HTML: `test-bully.cjs` (missing tower center mock), `test-cast-membership.cjs` (missing SCALLY mock), `test-character-editor.cjs` (missing importedModelFor mock), and `test-port-police-hq.cjs` (missing geographicWorldActive mock). No unrelated gameplay code was changed to address those old mocks. The navigation-map scope test compares against current HEAD, so it must be run after commit for a non-map feature.

## Modified files

- `geodata/walkin-stores/catalog.json`: 30-category template registry.
- `geodata/walkin-stores/businesses.json`: 360 fitted persistent identities, legacy metadata and review notes.
- `tools/geo/build_business_catalog.py`: deterministic geometry-aware fitter using a road spatial index.
- `tools/business-interiors.js`: layout assembly and shared modular furniture.
- `tools/walkin-stores.js`: manifest integration, varied façades, category doors, instance disposal and distance culling.
- `tools/sync-city-runtime.py`, `index.html`: existing bundle integration.
- `tools/test-business-catalog.cjs`, `tools/test-store-collision.cjs`, `tools/test-walkin-stores.cjs`, `tools/geo/validate_walkin_stores.py`: catalog and geographic/collision validation.
- `tools/qa-walkin-stores.html`: developer-only pilot/category browser checks and selector; no gameplay UI redesign.

## Reproduce / inspect

Use the repository's existing Shapely environment to run `python tools/geo/build_business_catalog.py`, then `python tools/sync-city-runtime.py`. Start a static server from the repository with `python3 -m http.server 8000 --bind 127.0.0.1`. Open `/?layout=geographic` for normal play or `/tools/qa-walkin-stores.html` to choose a business and stand on its sidewalk. Use W/S to enter/exit normally; the test page's placement control only prepares developer checks.
