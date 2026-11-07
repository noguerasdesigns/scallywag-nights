# Mapped cyberpunk city density

`tools/geo/populate_mapped_city.py` adds deterministic randomized cyberpunk buildings only inside existing OSM building footprints within the current playable land. This is now an authorized architectural fill layer; the prior geographic migration's empty-lot restriction no longer applies to these newly generated buildings. Original buildings, their materials and source model files are preserved.

The generated layer has 4,466 building sections across 192 cells. Shapes follow actual footprints, including courtyards. The process preserves existing architecture, mapped roads, water, relocated street props, Scallywag Towers and reserved helipads. Real parks and other open land receive no buildings. Seeded styles and neon colors remain consistent across reloads. Heights use existing data, with generated fallback heights and a 6–180 m range; these fictional buildings are not a claim of surveyed Miami architecture. Small or obstructed remnants are recorded rather than forcing a building onto a road or reserved space.

Geometry loads with nearby 250 m world cells. Each cell batches façades and roofs by shared existing cyberpunk materials, with neon edge accents. Wall collision sets activate within a buffered area around the player and reuse stationary sets; distant neon accents use a lower detail level; rooftop triangles support landing. New buildings are exterior environmental assets, not new interactive interiors.

Actual mapped road surfaces retain their real alignments and widths from the existing import. Dashed paint follows their centerlines. Missing widths still use the import's documented approximations. Underground roads remain subject to the existing pending tunnel/vertical-profile work; no invented surface shortcut is added.

Both navigation maps label named streets and show the nearest real cross streets. Names come from the existing OSM road network's shared node IDs. A `Near` prefix distinguishes a nearby intersection from a junction on the closest street. Labels share the existing collision grid. The full map opens to the playable game area in geographic mode; the wider Miami map remains available through its toggle. Whole city fits the actual playable bounds.

Browsing the map loads cartographic JSON separately from 3D building geometry, so zooming out does not instantiate the whole city.

Reproduce after building the geographic runtime:

```
python tools/geo/populate_mapped_city.py
python tools/sync-city-runtime.py
python tools/geo/validate_populated_city.py
python tools/geo/validate_scallywag_helipads.py
node tools/test-map-streets.cjs
node tools/test-mapped-building-collisions.cjs
```

The fill report is `geodata/density/report.json`. The scope is the currently represented playable geography, not the entire wider online Miami map.

A short local browser sample with 1,326 nearby generated buildings loaded recorded 134 frames over 2.5 seconds (median 16.7 ms, p95 33.4 ms). Active generated collision walls dropped from 7,436 to 1,352 after distance filtering. This is a local scene sample, not a city-wide frame-rate guarantee.
