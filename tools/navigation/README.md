# Geographic navigation preparation

These tools are **offline/test-only**. They are not imported by `index.html`, do not enable controllers and do not update browser saves. See `docs/PHASE_1B_REPORT.md` for limits and measurements.

## Files and authority

- `geodata/preparation/navigation-contract.json`: profiles and source/provenance contract.
- `geodata/preparation/legacy-locations.json`: source-ID inventory; all approved destinations remain null. An observed existing transform is evidence, not permission to apply another migration.
- `geodata/preparation/vertical-audit.json`: cached bridge/tunnel way tags and unchanged water reference levels.
- `geodata/preparation/boundary-registration.json`: empty local-world boundary registry. No ownership is assigned.
- `schemas/*.schema.json`: JSON Schema 2020-12 descriptions for the contract, inventory and registration format.
- `preparation.py`: diagnostic routing over existing OSM identities. It preserves original network edge provenance and can add cached Port way segments to an **in-memory overlay**, never to live `network.json` or the police graph.

Nodes use original OSM ID strings, never rounded-position identities. Edges retain source index/way segment, endpoint IDs, layer and metadata provenance. A shared OSM node can represent an explicit source junction; coincident different IDs are never joined. Layer transitions, 3D clearance, one-way legality under missing restrictions and same-ID source errors still require acceptance.

Pedestrian routes may reverse a source segment only if pedestrian direction/access tags permit it. Road/ground-hover profiles represent a passenger-car-like motor vehicle and use `motorcar`, `motor_vehicle`, `vehicle`, then `access`; other vehicle classes need their own profile. Hover airborne travel is an aerial request, not permission to ignore ground restrictions. Aerial routes require separately approved corridors, altitude and obstacles; there are no approved aerial edges here. Existing helipads, flight obstacles and shuttle planner are references, not replaced systems.

Private/destination/customer/delivery/permit-only access is held without an explicit authorization context. Conditional access is held until an evaluator exists. Absent access tags use a diagnostic profile default; they do not certify public access or jurisdiction-specific permissions. No turn-restriction relations were present in the inspected base cache; that absence is not a legal-turn guarantee. Tunneled edges are held because their physical interiors/vertical profiles are missing. Eligible routes are **topology-only**, always `runtimeEligible:false`.

Coordinate anchors may snap within a recorded 40m diagnostic limit. The off-network connector is not generated or certified. Explicit `{nodeId, layer}` anchors avoid guessing between coincident nodes; ambiguous XY snaps are held. No fabricated endpoint-to-road links are added.

## Boundary registration format

Coordinates are local-world `[x,z]` metres, not RFC 7946 longitude/latitude. Do not feed this format directly into Leaflet as geographic degrees. Polygon/MultiPolygon rings must close; holes remain holes; overlaps are flagged rather than trimmed or assigned. Registration records require source reference/hash, source frame, at least three source/world control pairs, transform parameters, residuals and reviewer. WGS84 source pairs are `[longitude, latitude]`; image pairs are `[pixelX,pixelY]`; the destination is always `[eastMetres,southMetres]` under the existing projection.

`ownerId` is nullable. A future owner assignment requires explicit reviewed approval and a reviewer; the tools do not supply names, default territories or overwrite existing affiliations. The current registry has no features. Transform fitting and source-image registration are pending work, not implied by having a schema.

## Repeatable checks

Use Python with the existing geographic dependencies (`shapely`, `pyproj`, `numpy`, `networkx`) and Node on PATH:

```sh
python3 tools/navigation/test_preparation.py
python3 tools/run-geographic-checks.py --baseline-ref 5fb397f
```

The first command is read-only by default. It validates the exact schema vocabulary used here plus semantic rules, profile/access negative cases, original-ID graph separation, routes and detached point/capsule support. It is not a general-purpose JSON Schema engine. The second command retains the Phase 1A geographic/asset preservation gate.

To intentionally refresh **preparation artifacts only** after inspecting source changes:

```sh
python3 tools/navigation/build_preparation.py
python3 tools/navigation/test_preparation.py --write-evidence
```

These output only `geodata/preparation/`; no city builder, sync script or live navigation is invoked. `inventory_legacy.cjs` evaluates bounded data literals in a Node VM, not the game. Source hashes make stale inventory inputs fail validation. Dynamic actor homes, generated drops and user-created placements remain family records until a separately approved runtime-instance inventory; no user browser data is read to guess them.

Browser camera/streaming measurement: `/tools/qa-geographic-traversal.html`. This loads an in-memory instrumented copy of the existing document with Map-backed test storage, pauses simulation and moves only a detached test camera. It uses existing stream/visibility functions and scene assets. It is not a live movement, police, NPC, car, physics or route-authorization test. The original HTML/source, actors and persistent storage are not rewritten. Other open tabs may independently change origin storage; the harness reports that separately from its own isolated storage. Resource counts and Chromium heap estimates have distinct meanings; postprocessing render-pass counters are not whole-scene draw counts.
