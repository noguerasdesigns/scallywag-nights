#!/usr/bin/env python3
"""Capture the addressed El Bosque footprint in the authored city frame."""

import argparse
import json
import xml.etree.ElementTree as ET
from pathlib import Path

from pyproj import Transformer
from shapely.geometry import Polygon

root = Path(__file__).resolve().parents[1]
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('osm', type=Path, help='OSM way/414051391/full extract')
args = parser.parse_args()
source = ET.parse(args.osm).getroot()
way = source.find("way[@id='414051391']")
tags = {tag.get('k'): tag.get('v') for tag in way.findall('tag')}
assert tags['addr:housenumber'] == '777' and tags['building:levels'] == '5'
crs = json.loads((root / 'Assets/StreamingAssets/Coastal/network.json').read_text())['crs']
project = Transformer.from_crs('EPSG:4326', crs, always_xy=True)
nodes = {item.get('id'): project.transform(float(item.get('lon')), float(item.get('lat')))
         for item in source.findall('node')}
ring = [nodes[item.get('ref')] for item in way.findall('nd')]
shape = Polygon(ring)
assert shape.is_valid and shape.area > 1000
output = {
    'id': 'w414051391:0', 'cell': '4_-1', 'name': 'El Bosque Condominium',
    'address': '777 Southwest 9th Avenue, Miami, FL 33130', 'stories': 5,
    'footprint': [round(v, 3) for point in ring for v in point],
    'geometrySource': 'https://www.openstreetmap.org/way/414051391',
    'attribution': '© OpenStreetMap contributors, ODbL 1.0',
    'streetReference': 'https://www.zillow.com/homedetails/777-SW-9th-Ave-APT-516-Miami-FL-33130/43866297_zpid/',
    'aerialReference': 'https://www.realtor.com/realestateandhomes-detail/777-SW-9th-Ave-Apt-409_Miami_FL_33130_M58215-84387',
    'coverage': 'Street frontage and two street-facing elevations observed. Rear elevations require independent views.',
    'scope': 'Original modeled geometry; reference imagery is not imported into Unity.'
}
dest = root / 'Assets/StreamingAssets/City/el-bosque-reference.json'
dest.write_text(json.dumps(output, indent=2, ensure_ascii=False) + '\n')
print(f'El Bosque: {shape.area:.1f} m² footprint, {len(ring)-1} mapped segments.')
