#!/usr/bin/env python3
"""Build an offline inventory of road references and FDOT interchange evidence."""
import argparse
from collections import Counter
import hashlib
import json
import math
from pathlib import Path
import sqlite3


ROOT = Path(__file__).resolve().parents[1] / "Assets/StreamingAssets"
FDOT = "https://services1.arcgis.com/O1JpcwDW8sjYuddV/ArcGIS/rest/services/Interchange_TDA/FeatureServer/0"
SOURCES = {
    "mainland": "City/world.json",
    "county": "MiamiRegions/regions.json",
    "coastal": "Coastal/network.json",
}


def build(connection, interchanges):
    with connection:
        connection.execute("DROP TABLE IF EXISTS transport_roads")
        connection.execute("DROP TABLE IF EXISTS transport_interchanges")
        connection.execute("DROP TABLE IF EXISTS transport_sources")
        connection.execute("CREATE TABLE transport_sources (id TEXT PRIMARY KEY, path TEXT, sha256 TEXT)")
        connection.execute("""CREATE TABLE transport_roads (
            source TEXT, geographic_id TEXT, source_row INTEGER, name TEXT, classification TEXT, direction INTEGER,
            lanes INTEGER, bridge INTEGER, tunnel INTEGER, deck REAL, geometry TEXT,
            elevations TEXT, municipalities TEXT, verification TEXT,
            PRIMARY KEY (source, source_row))""")
        connection.execute("""CREATE TABLE transport_interchanges (
            fid INTEGER PRIMARY KEY, roadway TEXT, exit_number TEXT, interchange_type TEXT,
            milepost REAL, lon REAL, lat REAL, verification TEXT)""")
        counts = {}
        for source, relative in SOURCES.items():
            path = ROOT / relative
            data = path.read_bytes()
            connection.execute("INSERT INTO transport_sources VALUES (?,?,?)",
                               (source, relative, hashlib.sha256(data).hexdigest()))
            totals = Counter()
            seen = set()
            for row, road in enumerate(json.loads(data)["roads"]):
                points = road.get("pts") or []
                geometry_valid = len(points) >= 4 and len(points) % 2 == 0 and all(
                    math.isfinite(point) for point in points)
                totals["segments"] += 1
                totals["repeated_source_ids"] += road["id"] in seen
                seen.add(road["id"])
                totals["invalid_geometry"] += not geometry_valid
                totals["mapped_motorway_links"] += road.get("highway") == "motorway_link"
                totals["missing_lane_count"] += not road.get("lanes")
                totals["with_elevation_profile"] += bool(road.get("elevations")) and len(road["elevations"]) * 2 == len(points)
                totals["play_mode_verified_by_this_audit"] += 0
                verification = "reference_only" if source == "county" else "imported_unverified_in_this_audit"
                connection.execute("INSERT INTO transport_roads VALUES (?,?,?,?,?,?,?,?,?,?,?,?,?,?)", (
                    source, road["id"], row, road.get("name"), road.get("highway"), road.get("oneway"),
                    road.get("lanes"), road.get("bridge"), road.get("tunnel"), road.get("deck"),
                    json.dumps(points), json.dumps(road.get("elevations")),
                    json.dumps(road.get("municipalities")), verification))
            counts[source] = dict(totals)
        evidence = interchanges.read_bytes()
        connection.execute("INSERT INTO transport_sources VALUES (?,?,?)",
                           ("fdot_interchanges", FDOT, hashlib.sha256(evidence).hexdigest()))
        exit_counts = Counter()
        for feature in json.loads(evidence)["features"]:
            properties = feature["properties"]
            if properties["COUNTY"] != "Miami-Dade":
                continue
            lon, lat = feature["geometry"]["coordinates"]
            exit_number = (properties.get("EXIT_NO") or "").strip() or None
            connection.execute("INSERT INTO transport_interchanges VALUES (?,?,?,?,?,?,?,?)", (
                properties["FID"], properties["ROADWAY"], exit_number, properties["INTERCHG_T"],
                properties["BEGIN_POST"], lon, lat, "fdot_reference_ramp_unmatched"))
            exit_counts["source_records"] += 1
            exit_counts["with_official_exit_number"] += exit_number is not None
        return {"road_sources": counts, "fdot_interchanges": dict(exit_counts)}


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("fdot_geojson", type=Path)
    parser.add_argument("database", type=Path)
    args = parser.parse_args()
    with sqlite3.connect(args.database) as db:
        print(json.dumps(build(db, args.fdot_geojson), indent=2))
