# Scallywag Towers: Aston Martin Residences site

The existing Scallywag Towers landmark occupies the Aston Martin Residences site at 300 Biscayne Boulevard Way, Miami, FL 33131. The official location reference is https://www.astonmartinresidences.com/location and the repository's surveyed horizontal reference is OSM way w995059087 (`Aston Martin Residences`). The development retains our fictional cyberpunk tower, not the real building's architecture.

`geodata/scallywag-tower-site.json` stores the explicit projected anchor. The anchor is the actual footprint centroid shifted four metres towards the river to keep our unchanged main tower off the northern mapped road. It is inside the actual footprint. Existing tower scale, heights, materials, models and resident properties are unchanged. Its fictional waterfront podium may extend over water; no coastline or river geometry is filled to accommodate it.

The ordinary reused model previously placed on this lot is replaced by the unique tower. All original architecture assets remain present; this removes only that redundant ordinary instance. The density layer reserves the new tower campus, omits the real site's generated filler building and regenerates mapped fill at the previous location.

Entrances, Skydeck, pool, lounge seats, dance area, yacht, collision boxes, resident anchors and the parked helicopter migrate together. Scallywag Air takes its home coordinates from the migrated rooftop helipad. No public tower marker is added; the landmark remains secret.

Reproduce the relocation on a generated geographic runtime:

```
python tools/geo/relocate_scallywag_towers.py
python tools/geo/populate_mapped_city.py
python tools/sync-city-runtime.py
python tools/geo/validate_tower_site.py
node tools/test-tower-relocation.cjs
```

The geographic placement generator also reads the explicit site configuration so a later rebuild retains this location.
