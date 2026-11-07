# Skydeck and geographic city pass — 2026-11-07

## Character arrangement
Left-drag a visible character to place that instance on a clear surface at its current level. Right-click a character for Duplicate or Delete. Undo placement reverses the latest action (30 actions per session). Arranged characters stand in place until their placement is undone. Source models, saved recipes, and other instances are unaffected. Arrangements persist locally and are separated between geographic and original layouts.

## Skydeck
- Spawn, Play As, and player respawn return to the Skydeck. NPC turf respawns are preserved.
- Blondie and Coco use their untouched uploaded standing meshes beside the pool, with no procedural skinning or sway.
- Fi tends the bar. Proph, Weston, Finley, and ThaiKy occupy stools; ThaiKy receives an editable initial Scallywag affiliation.
- Four copies each of the user's Southside Hoe, Southside Hoe 2, Ocho Kings Hoe, and Blanca 1 recipes circulate, tan, and swim. Geometry is built once per recipe and shared across independent rigs.
- Glass, curved walls, railings and bar shelving have collision proxies derived from the existing tower model. Camera sweeps use analytic box intersections, including close walls. Character routes use a cached walkable grid; pool transitions retain wall collisions while crossing deck height.
- Idle animation blends finish before their poses are held still, avoiding the unweighted bind pose that caused extended arms.
- BobbyBeyond's private simulated network room sits beneath the tower, reached by an unmarked service hatch. Underground floor and camera checks respect negative elevation.

## Helicopter
Uses the supplied neon helicopter mesh. Its rotor triangles are separated into a rotating pivot without decimation or UV changes. Board and Go work for the controlled character, including uploaded models. Drag or arrow keys control the orbit during flight. Routes normally cruise at 65 meters and rise locally for roof clearance rather than flying at a uniformly high altitude.

## Geographic review
Google Earth aerial views were inspected for Brickell, Downtown and PortMiami. These were visual references only; no imagery, textures, or 3D assets were copied. Geometry remains sourced from the repository's OpenStreetMap data and existing projection.

References: https://earth.google.com/web/search/Brickell+Miami/ ; https://earth.google.com/web/search/Downtown+Miami/ ; https://earth.google.com/web/search/PortMiami/

A PortMiami coverage gap came from reserving entire real warehouse footprints for undersized architecture clones. The density pass now fills 66 affected port lots using their mapped footprints and existing cyberpunk materials; remaining port architecture and police HQ identities are retained. Overall: 4,557 mapped building sections, 801 shared-node named junctions. Parks, waterways, container yards and other unmapped open spaces remain open. Existing `models/cyber` assets are unchanged.

Water shares existing environment reflections and physical dielectric materials with animated world-space wave normals, rainfall ripples, and continuous bay coverage. No additional reflection render passes are introduced.

## Validation
Automated checks cover thin-wall tunneling, curved wall/bar proxies, camera clearance, all 16 guest cycles, actual-geometry route completion, imported Play As identity, tower relocation, rooftop protections, underground floor handling, helicopter access/tour/landings, low cruise and roof clearance, and water setup. Geographic validation finds no generated-building overlaps with roads, water, or other buildings and verifies 17,799 road support samples. Browser checks cover uploaded staff appearance, drag/duplicate/delete/undo, the underground hatch, boarding/Go, and free orbit in flight.

## Follow-up city pass
Mapped-building geometry jobs now run through one shared queue and yield between six-millisecond construction slices, preventing concurrent neighborhood loads from monopolizing a frame. This changes scheduling only: footprints, vertex data, materials, lighting, and rendering batches remain unchanged. The helicopter orbit also checks walls both at its requested location and along its smoothed camera path.
