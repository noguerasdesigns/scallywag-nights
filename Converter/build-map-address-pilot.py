#!/usr/bin/env python3
"""Project the county's source-confirmed pilot address records into the game CRS."""
import argparse
import hashlib
import json
from pathlib import Path

from pyproj import Transformer


ROOT = Path(__file__).resolve().parents[1]
ATLAS = ROOT / "Assets/StreamingAssets/MiamiRegions/regions.json"
OUTPUT = ROOT / "Assets/StreamingAssets/City/map-addresses.json"
SOURCE = "https://gis.miamidade.gov/arcgis/rest/services/AddressSearchMap_PropertiesWithZip/MapServer/0"
RECORDS = {495528, 829416, 919745, 896792, 210101}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("county_geojson", type=Path)
    args = parser.parse_args()
    evidence = args.county_geojson.read_bytes()
    atlas = json.loads(ATLAS.read_bytes())
    transform = Transformer.from_crs("EPSG:4326", atlas["crs"], always_xy=True)
    left, bottom, right, top = atlas["bounds"]
    entries = []
    for feature in json.loads(evidence)["features"]:
        data = feature["properties"]
        if data["ADDRESSID"] not in RECORDS:
            continue
        x, z = transform.transform(*feature["geometry"]["coordinates"])
        if not (left <= x <= right and bottom <= z <= top):
            raise ValueError(f"Address point outside atlas: {data['ADDRESSID']}")
        entries.append({
            "id": data["ADDRESSID"], "address": f"{data['HSE_NUM']} {data['SNAME']}",
            "municipality": data["MUNIC_NAME"], "zip": str(data["ZIP"]),
            "x": round(x, 3), "z": round(z, 3),
        })
    if {entry["id"] for entry in entries} != RECORDS or len(entries) != len(RECORDS):
        raise ValueError("County response did not contain exactly one point per selected address")
    OUTPUT.write_text(json.dumps({
        "source": SOURCE, "source_sha256": hashlib.sha256(evidence).hexdigest(),
        "addresses": sorted(entries, key=lambda entry: entry["id"]),
    }, indent=2) + "\n")


if __name__ == "__main__":
    main()
