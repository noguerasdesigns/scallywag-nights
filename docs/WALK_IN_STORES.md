# Automatic storefronts and walk-in interiors

The geographic game now supports real ground-floor stores inside existing mapped building footprints. The player walks through a physical opening into the same Three.js scene. No fade, transit, coordinate swap, extra NPCs or new gameplay is involved.

## Coverage

The first stage has 15 stores along actual Southwest 8th Street in Little Havana, spanning convenience stores, tattoo studios, restaurants, boutiques, barbershops, electronics stores, nightclubs and a gym. Each is named, seeded and fitted within its existing building polygon. After pilot entry/exit checks passed, 13 compatible mapped commercial buildings were added using existing OSM business tags.

Twelve other commercial sites are retained in `geodata/walkin-stores/rollout.json` under `review`: smaller or unsuitable frontage, malls, or categories requiring another dedicated template. Their geometry remains unchanged. The system does not turn residential buildings into random shops. Existing mission interiors and their gameplay are preserved.

## Runtime and collision

- Five category-selected automatic door styles: single sliding glass, double sliding glass, swinging pairs, segmented overhead panels and heavy security doors.
- Approximately three-metre approach range, wider hold area, delayed close and hysteresis. Occupied thresholds reopen and hold for both the player and NPCs. No NPC behaviour is added.
- Actual animated leaves have collision boxes that move with them. Thin storefront windows, room walls, ceilings and furniture are solid. Floors join sidewalk height with a small step.
- Rotated fixtures use exact local-coordinate contact and ray tests through the existing collision solver. This avoids false blocking in diagonal Miami buildings. Legacy objects follow their original paths unchanged.
- Original building footprints, roofs and upper façades stay intact. Only the designated ground-floor façade aperture is clipped. Store frames, transparent windows and interior shells occupy the fitted room.
- Existing camera collision understands these new shapes; camera controls are unchanged. Rain particles are excluded below the new store ceilings without changing the weather outside.

## Interior variation and assets

Each configuration stores an immutable seed derived from its building ID. Room dimensions, ceiling height, palette, counter side, fixture offsets and merchandise differ between stores and remain stable between visits. Logical templates maintain clear central routes and side access to equipment. Furniture includes open stocked shelves, cooler displays, reception desks, mirrors, tattoo stations, dining tables and chairs, kitchen equipment, clothing racks, mannequins, device displays, DJ/bar/lounge fixtures, cardio equipment and weight benches.

Furniture shares two primitive geometry buffers and a small global material library. Prop pieces are instanced by geometry and material. Detailed contents are created within 110 metres and hidden beyond 125 metres; distant windows retain lightweight real shells. Door collision/proximity work is restricted to nearby stores. Lighting uses at most two shared non-shadowing point lights, with emissive fixtures and existing environment reflections; no reflection render passes are added.

## Sources and maintenance

- `tools/walkin-stores.js`: configuration, templates, geometry clipping, doors, local-shape collision adapters and distance loading.
- `tools/mapped-buildings.js`: integrates designated apertures and store shells into the existing geographic construction batches.
- `geodata/walkin-stores/pilot.json`, `rollout.json`: persistent placements, identities, seeds and review records.
- `tools/geo/build_walkin_pilot.py`, `build_store_rollout.py`: fit rooms using existing mapped polygons and roads.
- `tools/geo/validate_walkin_stores.py`: room containment, roof clearance and pilot frontage checks.
- Run `python3 tools/sync-city-runtime.py` after editing runtime modules.

## Verification

`tools/qa-walkin-stores.html` provides local test setup and real-game inspection. Setting the test player outside a store is a QA operation, not part of entering a business. Normal W/S movement was used to approach, enter, exit and watch the first automatic door close. Player coordinates remained continuous and `P.inside` stayed null. All 28 stores then passed live bidirectional sweep tests against the actual game collision set, including the two diagonal sites that originally exposed oversized collision bounds. Repeated layout generation matched each stored plan.

Node tests: `test-walkin-stores.cjs`, `test-store-facade.cjs`, `test-store-collision.cjs`. They cover layout bounds/aisles/seeds, eight categories/five styles, opening/holding/hysteresis/closing, façade clipping, rotated contact, floor/ceiling support, open/closed leaf clearance and camera rays. Existing collision, imported-character, Skydeck, shuttle, water and geometry-loading checks also pass. No model files, street data, neighborhood geometry or building footprints are modified.

Local performance sample at the convenience-store frontage: median frame 16.7 ms, p95 17.6 ms; store update averaged 0.25 ms. Three interiors were detailed/visible, with two pooled lights and two shared primitive buffers. These are measurements from this local browser, not a hardware-independent frame-rate guarantee.
