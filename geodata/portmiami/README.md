# PortMiami core preview

Source: OpenStreetMap API, © OpenStreetMap contributors, ODbL 1.0.
https://www.openstreetmap.org/copyright

The source XML covers a bounded core extract. It contains complete returned ways extending beyond the query bounds.
`layout.json` retains WGS84 geometry, stable OSM IDs and tags in the existing metre-based CRS.
`runtime.json` uses Dodge Island's actual closed coastline (w23874211), real road centerlines,
and 92 existing OSM building lots. Missing widths are flagged as approximations; no width is represented as a surveyed value.

An opt-in game preview is available at `/?area=port`. Existing building geometry/materials are copied
with translation and rotation only where they fit the source lot. No character or source asset is modified.
Lots without fitting assets are explicitly retained in the review list. No new interiors or missions are created.

This is not the completed geographic migration. Tunnel grades and bridge elevations require validation;
tunnels are not incorrectly drawn as surface roads. The normal game URL stays in the existing city.
The preview's local gameplay map still uses the original city data; the separate Miami browsing map remains available.
Port roads currently use class-derived width estimates. Buildings are existing game assets on real lots,
not replicas of actual port terminal architecture. Connection coverage must be checked before normal-world activation.

Rebuild using tools/geo/prepare_portmiami.py and tools/geo/build_port_layout.py with the geo environment.
