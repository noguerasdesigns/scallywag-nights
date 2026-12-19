#!/usr/bin/env python3
"""Project reviewed site and feature outlines without assigning fictional dimensions."""
import json
import xml.etree.ElementTree as ET
from pathlib import Path

from pyproj import Transformer
from shapely import union_all
from shapely.geometry import LineString, Polygon
from shapely.ops import polygonize

ROOT = Path(__file__).resolve().parents[1]
DESTINATION = ROOT / 'Assets/StreamingAssets/City/landmark-reference.json'
CRS = json.loads((DESTINATION.parent.parent / 'Coastal/network.json').read_text())['crs']
project = Transformer.from_crs('EPSG:4326', CRS, always_xy=True)
extract = ET.parse(ROOT / 'Converter/data/vizcaya-osm.osm').getroot()
nodes = {n.get('id'): project.transform(float(n.get('lon')), float(n.get('lat')))
         for n in extract.findall('node')}
ways = {way.get('id'): LineString([nodes[node.get('ref')] for node in way.findall('nd')])
        for way in extract.findall('way')}
site_edges = [ways[member.get('ref')] for member in extract.find("relation[@id='19672042']")
              if member.tag == 'member' and member.get('role') == 'outer']
site = list(polygonize(union_all(site_edges)))
assert site and all(polygon.is_valid for polygon in site)


def record(identifier, name, polygons, reference, height_tag=None):
    for polygon in polygons:
        assert polygon.is_valid and polygon.area > 1
    point = max(polygons, key=lambda shape: shape.area).representative_point()
    return dict(id=identifier, name=name, x=round(point.x, 3), z=round(point.y, 3),
                outlines=[{'points': [round(v, 3) for point in polygon.exterior.coords for v in point]}
                          for polygon in polygons],
                reference=reference, mappedHeightMetres=height_tag,
                reconstructionStatus='Awaiting building-specific model')


records = [
    record('osm/relation/19672042', 'Vizcaya Museum and Gardens', site,
           'https://www.vizcaya.org/'),
    record('osm/way/301895039', 'Villa Vizcaya', [Polygon(ways['301895039'])],
           'https://npgallery.nps.gov/AssetDetail/NRIS/70000181', 21.5),
    record('osm/way/617992333', 'Vizcaya Stone Barge', [Polygon(ways['617992333'])],
           'https://www.loc.gov/item/fl0873/'),
]
DESTINATION.write_text(json.dumps(dict(version=1, crs=CRS,
    attribution='© OpenStreetMap contributors, ODbL 1.0',
    source='https://api.openstreetmap.org/api/0.6/map?bbox=-80.214,25.741,-80.209,25.746',
    features=records), indent=2, ensure_ascii=False) + '\n')
print('Verified projected site, villa and barge outlines.')
