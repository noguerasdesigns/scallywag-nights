# Submerged South Beach geography

The playable South Beach district uses OpenStreetMap coordinates for its coastline, streets, footways, building footprints, parks, and landmarks. The playable island runs from Government Cut to a development cutoff near 23rd Street. The [City of Miami Beach defines South Beach as the area south of 23rd Street](https://www.miamibeachfl.gov/city-hall/city-clerk/boards-and-committees/transportation-parking-and-bicycle-pedestrian-facilities-committee/).

The 165-metre flood depth, flat submerged ground level, seabed grade, and facade finishes are fictional. OpenStreetMap heights are used where present, with heights derived from mapped floor counts or estimated where those tags are absent. The northern limit is a latitude cut rather than a surveyed neighborhood boundary. The map covers the main island and does not model the mainland approaches or neighboring islands as playable land.

The archived extracts and the district's derived geographic data are © OpenStreetMap contributors, available under the Open Database License. See the [OpenStreetMap data credit and license](https://www.openstreetmap.org/copyright). The extracted geometry was obtained from the OSM API 0.6 map endpoint with matching edges at these longitude and latitude values:

- Longitude: −80.153, −80.142, −80.133, −80.120
- Latitude: 25.762, 25.773, 25.783, 25.793, 25.802

The archived snapshot excludes mapper account and changeset metadata. Map object IDs, tags, coordinates, and way or relation membership remain in the data. The generated manifest records SHA-256 hashes of the archived extracts. Regenerate the Unity cells from the checked-in snapshot with Python and Shapely 2.1:

```sh
tiles=$(mktemp -d)
tar -xzf Converter/data/south-beach-osm.tar.gz -C "$tiles"
python Converter/build-south-beach.py "$tiles"
```

In Play Mode, use the Rivermouth waterfront airlock and board the submarine to South Beach. The Ocean Drive beacon returns you to Rivermouth. The chart shows the beacon in green and the player's position in gold. Use the existing swim controls to explore the submerged streets and rooftops.
