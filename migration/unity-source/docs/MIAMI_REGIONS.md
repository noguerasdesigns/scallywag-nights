The regional atlas extends the authored map across Miami, Miami Beach, Hialeah, South Miami, and the land between them. It uses the existing one-metre Unity coordinate frame documented in COASTAL_GEOGRAPHY.md.

The county source query returned 55,437 street records and 286,399 building records. Geographic clipping and authored-area exclusions leave 54,983 road traces and 277,766 building plans. The building inventory records 2015 updates. Regional buildings use an eight-metre design height because the source height units are unverified. Regional ground uses the existing game datum. South Beach uses its separate sampled elevations.

Sources include [county streets](https://gis.miamidade.gov/arcgis/rest/services/MD_LandInformation/MapServer/73), [municipal coast polygons](https://gis.miamidade.gov/arcgis/rest/services/MD_LandInformation/MapServer/77), and the [county building inventory](https://gisweb.miamidade.gov/arcgis/rest/services/MapCache/BaseMap/MapServer/7). Exact source references and geographic coverage are recorded in the runtime atlas.

The game reads one compressed geographic cell at a time. Near buildings generate masonry, floor slabs and glazing. Distant cells use simpler forms. The world map includes municipal boundaries, street names, zoom, and panning. Local foundation roads are physical surfaces. Additional traffic routing, furnished businesses, building-specific heights, and the remaining raised causeways are separate work.

Run build-miami-regions.py with the county extracts, then run audit-miami-regions.py on the loose output folder. Run pack-miami-regions.py with the loose folder and a separate output folder. The packer verifies every compressed cell against its original. Install the packed output in Assets/StreamingAssets/MiamiRegions.
