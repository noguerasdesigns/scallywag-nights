# Coastal expansion: geographic frame and first construction pass

The surface expansion uses the original mainland projection without moving, scaling, or rotating the existing city:

`+proj=tmerc +lat_0=25.765717 +lon_0=-80.219525 +k=1 +x_0=0 +y_0=0 +ellps=WGS84 +units=m +no_defs`

Transform WGS84 longitude/latitude into that projection with `always_xy=True`. Projected easting becomes Unity X and projected northing becomes Unity Z. Unity Y is the game's elevation datum. One Unity unit remains one metre. This differs from the older, independently positioned underwater South Beach district's approximate local frame; that district remains intact.

The checked-in coordinate controls compare 1,002 existing mainland road vertices with their original OSM geographic vertices. Maximum numerical residual is about 0.0007 metres, consistent with the existing data's rounding. This verifies coordinate conversion consistency, not survey-level positional accuracy.

## Sources

- [OpenStreetMap API](https://wiki.openstreetmap.org/wiki/API_v0.6), geographic ways, nodes, road classifications, lanes, directions, and ramps. Attribution: © OpenStreetMap contributors, [ODbL 1.0](https://www.openstreetmap.org/copyright).
- [Miami-Dade GeoStreets, layer 73](https://gis.miamidade.gov/arcgis/rest/services/MD_LandInformation/MapServer/73), independent causeway alignment reference.
- [Miami-Dade Highways, layer 71](https://gis.miamidade.gov/arcgis/rest/services/MD_LandInformation/MapServer/71), expressway reference including I-95, I-395, I-195, and SR 836. The filtered reference contains 604 records; an earlier truncated download is not used.
- [City of Miami Beach GIS](https://www.miamibeachfl.gov/city-hall/public-works/geographical-information-systems/), municipal reference portal for subsequent shoreline, historic-district, imagery, and terrain comparisons.

`Converter/data/coastal-osm-gis.tar.gz` archives eleven OSM map extracts and the two county reference extracts. Contributor account identifiers and changeset identifiers are omitted from the archived XML. The generated network manifest records each archived OSM tile's SHA-256, bounding box, and reproducible API URL. The county sources are requested in WGS84 before conversion into the existing Unity frame.

The existing MacArthur OSM geometry lies approximately 1.64 metres from the county reference at the median sampled vertex and 3.89 metres at the 95th percentile. The maximum sampled difference is 9.14 metres. These centreline comparisons include carriageway and junction representation differences. Construction follows the OSM geometry rather than shifting the existing mainland to the county centreline.

## Current construction scope

The first manifest contains 92 MacArthur and western 5th Street roadway and connected approach/ramp ways, including the previously missing eastern connection toward Alton Road and 5th Street. It replaces matching traffic records at runtime while leaving the original mainland archive and its skyline verification hashes unchanged. Three mapped mainland approach nodes and two terrain-level eastern connections connect to the original road network. Original direction and lane tags are retained.

Road geometry streams in geographic chunks. The added roadway has concrete structural depth, paired piers, crossheads, parapets, guardrails, and lane markings. New approach grades are limited to 4.5 percent, and per-vertex elevations are used by the existing traffic graph. Ground support queries include the streamed bridge geometry.

The 6.5-metre elevated deck and approach profile are a fictional 2099 design, **not surveyed bridge elevations or verified navigation clearances**. Real vertical terrain, vessel clearance, bridge lighting, and wayfinding require their own verification. Old low-level pavement beneath reconstructed spans also needs a marine-clearance pass. The first Unity pass verified 31 streamed elevated roadway support samples and a directed native traffic connection to the eastern approach. A native coupe then drove a mapped eastern span, retained solid-deck support, entered flight, descended and landed, and exited with normal walking restored. This is not a full coast-to-coast or marine-clearance validation; the remaining transport districts are separate stages.

The larger surface South Beach district, Art Deco interiors, additional causeways, expressways, canals, boats, and expanded district map remain separate construction stages. The latest surface-world specification keeps the oceanfront identifiable above water; the existing underwater SeaDweller district is preserved separately.

## Rebuild

Install `Converter/requirements-geography.txt` into a Python virtual environment. Extract the archived sources into a temporary directory, then run:

```sh
python Converter/build-coastal-network.py /path/to/extracted/sources
python Converter/audit-coastal-network.py /path/to/extracted/sources
```

The builder reads the existing mainland world archive and writes only `Assets/StreamingAssets/Coastal/network.json`. The audit compares the permanent coordinate controls, source hashes, road tags, approach grades, and county alignment references. Unity Play Mode checks are required independently for physical continuity, native vehicle travel, streaming, collision, and traffic routing.

## Surface island foundation

`build-surface-beach.py` projects the original twelve beach OSM extracts and coastal extracts into the exact mainland frame. It traces the main island shoreline south of the 23rd Street cut, retaining 4.9677 square kilometres of land in 107 streamed 250-metre cells. Its 3,692 street/path segments include Ocean Drive, Collins Avenue, Washington Avenue, Lincoln Road, 5th Street and South Pointe Drive. Two mapped beach areas and nine parks receive distinct surfaces. No operating business or speculative landmark building is emitted by this terrain pass.

The initial validation used an explicit temporary 2.4-metre flat design datum. This initial datum has now been replaced by the coarse USGS interpolation described below. The eastern bridge approach follows actual western 5th Street geometry, descending at no more than 4.5 percent to the sampled street surface height.

The binary audit checks all 107 cell files, index bounds, finite vertices, and float32 triangle winding (80,392 faces). Unity raycasts verified streamed physical support at all six named street corridors. A native coupe subsequently drove the descending 5th Street tie-in and passed flight, descent, landing, and walking-exit checks. These tests must be repeated after material elevation changes. The actual building footprints, Art Deco detail, operating interiors, NPC navigation, canal conversion and expanded map remain unfinished.

Surface terrain rebuild (Python 3.10+ for current Shapely wheels): extract the existing `Converter/data/south-beach-osm.tar.gz` separately, and then run:

```sh
python Converter/build-surface-beach.py /path/to/beach-extracts /path/to/coastal-extracts
python Converter/audit-surface-beach.py
```

Source directories must contain the archived XML files; using unsanitized API downloads changes provenance hashes even when the plan geometry is identical. The surface ground-support query explicitly checks the shoreline polygon as well as chunk presence so a loaded coastal cell does not imply land over its water portion.

## Coarse elevation pass

`Converter/data/south-beach-elevation.json` records all 268 requested USGS EPQS responses on a 150-metre sample grid, including original point-query URLs, resolution fields, and acquisition dates (2019 and 2024). The responses identify 1-metre source raster resolution; **the game's 150-metre sampling does not retain that resolution**. `terrain_elevation.py` uses a shared planar triangular grid, with inverse-distance four-sample estimates at missing boundary grid corners. Every terrain and street polygon is clipped to the same triangular grid before elevation is applied, preventing mismatched interpolation from burying roads beneath terrain. Source elevations range from approximately -0.61 to 6.44 metres. Heights below 0.15 metres are raised to 0.15 as a documented fictional flood adaptation; the unmodified reference values remain archived.

USGS documents NAVD88 for its conterminous-US DEMs. This is not the same as a tide-based datum, and the game's water plane is a design reference. The source is [USGS EPQS](https://epqs.nationalmap.gov/v1/docs/), with [USGS datum guidance](https://www.usgs.gov/faqs/what-projection-horizontal-datum-vertical-datum-and-resolution-a-usgs-digital-elevation-model). No flood-engineering, high-resolution terrain, or marine-clearance accuracy is claimed. Network and surface manifests record the elevation file SHA-256.

The original territory polygons overlap the new public beach approach. Police trespass detection now excludes the mapped public causeway/5th Street corridor and the traced surface island; private PortMiami land outside them remains restricted. The location label identifies the traced main island as South Beach without reindexing existing mainland faction zones.

## Mapped architecture pass

`build-beach-architecture.py` emits 2,374 building envelopes in 95 independently streamed cells. It retains OSM building footprints and courtyards. Compact local plans provide triangulated floors and roofs for the Unity mesh worker. Nearby cells generate recessed windows, cornices, foundations, and slab undersides. Distant cells generate opaque envelopes. Heights use 944 explicit height tags and 236 level counts; 1,194 envelopes use explicit estimates. The eight pastel finishes and low-rise cornices are fictional 2099 treatments, not measured reconstructions of individual historic façades.

Window apertures are physical openings in the wall geometry, with separate transparent glass and structural floors behind them. Roofs, walls, floors, foundations, and glazing provide collision. These remain **unmarked building envelopes**, with no claim that hotel, retail, or residential interiors are furnished or operational. Approved business interiors, accessible entrances, customers, workers, detailed landmark façades and neighborhood lighting remain subsequent work.

```sh
python Converter/build-beach-architecture.py /path/to/beach-extracts /path/to/coastal-extracts
python Converter/audit-beach-architecture.py
```

Beach paths and local streets are included in the cartographic road list. The raised causeway remains the designated traffic route. Map and minimap draw the shoreline and named streets in the existing projection. Full-map scroll zoom and left-button panning use the native Input System and have passed injected mouse-input checks. Independently streamed geographic cells bypass the mainland's old flat crossing and frontage adaptations, while Mirror City's original mainland cells retain them.

Photographed beach sand and park paths use the CC0 [Sand 03](https://polyhaven.com/a/sand_03) and [Grass Path 2](https://polyhaven.com/a/grass_path_2) texture sets. Source file hashes are recorded in `ArtSource/Beach/surface-provenance.json`.
