# Native MacArthur pavement overlays

`Converter/build-coastal-road-overrides.py` removes the superseded flat pavement beneath the rebuilt western MacArthur spans without rewriting the original City archive. It uses the canonical original OSM shoreline, archived in `Converter/data/coastal-native-shoreline.json`, in the same mainland transverse-Mercator frame. Its source south-positive Z is negated to Unity north-positive Z.

Only original roads listed by the active coastal manifest's `replaceIds` create the removal corridor. The corridor includes the wider of original/rebuilt road half-widths plus a three-metre allowance for the associated old sidewalk and kerb. Mapped land and a 20-centimetre protection strip are excluded. Only low road, sidewalk/kerb, and marking layers (kinds 3, 4, and 5; heights -0.10 through 0.25 metres) are eligible. Land, buildings, water, and every other layer remain byte-identical. Horizontal faces are polygon-clipped and re-triangulated with interpolated source UV attributes. Vertical kerb faces are clipped in their own along-edge/elevation plane.

Four overlays (`13_-10` through `16_-10`) remove the old low caps. The build clips 635 horizontal source triangles and 553 vertical kerb triangles. Their 4,743 source triangles become 3,777 retained/re-triangulated triangles. Approximately 18,385 square metres of the combined old low pavement footprint are removed; this excludes overlapping paint and sidewalk representations from double counting.

## Guards and source preservation

`CoastalRoadOverrides.ForCell` resolves the manifest before the city loader worker starts. It checks the original world and primary bridge-network SHA-256 values. Each selected source cell and its replacement also have guarded hashes. Invalid or stale inputs retain the original cell and produce a developer-console warning. Rebuild the overlays after changing the primary network.

`CityStreamer.Load` parses replacement bytes only for the native city. It still passes the **original bytes** to skyline verification. Mirror City reads the original cell files through its independent loader and does not receive the overlays. No original City file is modified.

The exporter verifies unchanged layers and vertex attributes, original file hashes, no new pavement outside the source faces, no residual pavement inside the removal mask, and no substantive removal outside the water corridor/protected-land boundary. A two-millimetre geometry tolerance accounts for float32 cut-point quantization; raw boundary slivers outside the exact mask are below 0.005 square metres per cell. The per-cell clipping window has a one-centimetre overlap to cover source vertices quantized across cell seams, without expanding the global water-only removal mask.

## Rebuild and independent checks

With Python 3.10+ and Shapely 2.1+:

```sh
python Converter/build-coastal-road-overrides.py
```

The script writes four cells into `Assets/StreamingAssets/Coastal/RoadOverrides` and `Coastal/road-overrides.json`. Its manifest contains 25 `clearanceSamples` where old source pavement was present and the replacement has no low cap. For Unity validation, stream each site while standing on the elevated road, then test a short downward ray from roughly 0.75 metres over the water and an independent elevated-deck support ray. New structural piers and crossheads deliberately remain solid.

This is **not a vessel-clearance certification**. The current rebuilt 6.5-metre deck and its structural underside are fictional game design elevations; actual boat classes, routes, heights, and collisions require separate live tests.

One original ambient pedestrian path, `w230521237`, runs for about 481 metres inside the removed water corridor. Native pedestrian routing still assigns its source paths a low fixed Y. It needs exclusion or a separate elevated-deck route before ambient bridge walkers use it. Mirror City's original path is unaffected.
