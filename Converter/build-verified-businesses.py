#!/usr/bin/env python3
"""Join operator-confirmed addresses to mapped building footprints in Unity space."""
import argparse
import hashlib
import json
from pathlib import Path

from pyproj import Transformer
from shapely.geometry import Point, Polygon

root = Path(__file__).resolve().parents[1]
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('osm_extract', type=Path)
args = parser.parse_args()
records = json.loads((root / 'Converter/data/verified-businesses.json').read_text())
city = root / 'Assets/StreamingAssets/City'
chart = json.loads((city.parent / 'Coastal/network.json').read_text())
project = Transformer.from_crs('EPSG:4326', chart['crs'], always_xy=True)
raw = args.osm_extract.read_bytes()
elements = json.loads(raw)['elements']
nodes = {e['id']: (e['lon'], e['lat']) for e in elements if e['type'] == 'node'}
ways = {e['id']: e for e in elements if e['type'] == 'way'}
assert len({r['osmId'] for r in records}) == len(records)
for business in records:
    identifier = business['osmId']
    way = ways[identifier]
    polygon = Polygon([project.transform(*nodes[i]) for i in way['nodes']])
    assert polygon.is_valid and polygon.area > 0
    poi_node = business.get('osmPoiNode')
    point = Point(project.transform(*nodes[poi_node])) if poi_node else polygon.representative_point()
    if not polygon.covers(point):
        raise ValueError(f"Business point lies outside mapped building {identifier}")
    lon, lat = project.transform(point.x, point.y, direction='INVERSE')
    business.update(id=f'osm/way/{identifier}', buildingId=f'w{identifier}',
                    x=round(point.x, 3), z=round(point.y, 3), longitude=lon, latitude=lat,
                    footprint=[round(v, 3) for pair in polygon.exterior.coords for v in pair],
                    geometrySource=f'https://www.openstreetmap.org/way/{identifier}',
                    operatingStatus='operator-listed', designation='present-day',
                    exteriorStatus='mapped footprint', interiorStatus='awaiting build',
                    assetLicensingStatus='no brand artwork imported')
data = dict(version=1, attribution='© OpenStreetMap contributors, ODbL 1.0',
            worldSha256=hashlib.sha256((city / 'world.json').read_bytes()).hexdigest(),
            geometrySha256=hashlib.sha256(raw).hexdigest(), businesses=records)
(city / 'verified-businesses.json').write_text(json.dumps(data, ensure_ascii=False, indent=2) + '\n')
print(f'Validated {len(records)} unique operator-confirmed locations and their mapped building footprints.')
