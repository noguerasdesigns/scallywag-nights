# Third-party notices

The MIT License in [LICENSE](LICENSE) covers the original Scallywag Nights source code,
tools and documentation written for this project. It does **not** cover the third-party
material listed below. Each item stays under its own license and terms, and nothing in
this repository relicenses it.

## OpenStreetMap data — ODbL 1.0

Map and geographic data in `geodata/` (including `geodata/cache/`, `geodata/brickell/`,
`geodata/portmiami/`, `geodata/supplements/`, `geodata/migration/` and data derived from
them) comes from OpenStreetMap.

© OpenStreetMap contributors. Available under the Open Database License (ODbL) 1.0.
https://www.openstreetmap.org/copyright

## Character Creator assets — CC0 / CC-BY

Clothing, hair, skins, eyes, base bodies and thumbnails in `cc/`, and the catalog in
`tools/creator/items.json`, come from the MakeHuman community asset packs
(makehumancommunity.org) and from models originally published on Sketchfab. Each item
keeps the license recorded for it in the catalog (`lic`, CC0 or CC-BY) and its author
(`by`). CC-BY authors are credited under "Asset credits" inside the Character Creator.

Some catalog entries name a Sketchfab source without stating a license; those items are
not covered by the MIT License and their terms are under review.

## Mixamo animation

`models/anim/Jumping.fbx` and the jump clip converted from it come from Adobe Mixamo and
are used under Adobe's Mixamo terms. They are not covered by the MIT License.

## Motion capture

The walk and idle clips derived from the Carnegie Mellon University Motion Capture
Database (mocap.cs.cmu.edu) are used under that database's terms and are not covered by
the MIT License.

## 3D models

The models in `models/` (including `models/chars/`, `models/source-upload/`,
`models/cyber/`, `models/animated-skydeck/`, `models/units/`, `models/vehicles/`,
`models/wardrobe/`, `models/props.glb.txt` and `models/the-artist.glb*`) are not covered
by the MIT License unless a later notice in this file says otherwise. Some were generated
with third-party tools (for example Tripo) or come from outside sources, and their terms
are under review.

## Libraries loaded at runtime

These are loaded from public CDNs and are not stored in this repository:

- three.js r128 and its examples — MIT License, © three.js authors
- proj4js 2.9.0 — MIT License
- Leaflet 1.9.4 — BSD 2-Clause License, © Volodymyr Agafonkin, © CloudMade
