"""Audit cached development polygons and fit a small, deterministic pilot."""
import argparse
import hashlib
import json
from pathlib import Path

from pyproj import Transformer
from shapely import affinity
from shapely.geometry import LineString, Point, Polygon, box, mapping, shape
from shapely.ops import unary_union
from shapely.strtree import STRtree

ROOT = Path(__file__).resolve().parents[2]

def read(path):
    return json.loads((ROOT / path).read_text())

runtime = read('geodata/brickell/runtime.json')
raw_path = 'geodata/cache/miami_osm_overpass.json'
raw = read(raw_path)['elements']
project = Transformer.from_crs('EPSG:4326', runtime['crs'], always_xy=True)

def xz(point):
    x, north = project.transform(point['lon'], point['lat'])
    return x, -north

def geometry(element):
    coords = [xz(point) for point in element.get('geometry', [])]
    if len(coords) >= 4 and coords[0] == coords[-1]:
        return Polygon(coords).buffer(0)
    if len(coords) >= 2:
        return LineString(coords)
    if 'lon' in element:
        return Point(xz(element))
    return None

masks = []
def reserve(kind, geom, margin=0):
    if geom is not None and not geom.is_empty:
        masks.append((kind, geom.buffer(margin) if margin else geom))

for key, margin in [('roadSurface', 2), ('sidewalkSurface', 1.5), ('riverWater', 12), ('bayWater', 12)]:
    reserve(key, shape(runtime[key]), margin)
for key in ['roads', 'paths']:
    for way in runtime[key]:
        reserve(key, LineString(way['pts']), max(2.5, way.get('width', 2) / 2 + 1.5))
for row in runtime['flightObstacles']:
    reserve('existing collision envelope', box(row['x0'], row['z0'], row['x1'], row['z1']), 2)
for row in runtime['buildingPlacements']:
    reserve('existing architecture', shape(row['footprint']), 2)
for row in read('geodata/portmiami/runtime.json')['buildingPlacements']:
    reserve('Port architecture', shape(row['footprint']), 2)
for row in read('geodata/brickell/street-props.json')['placements']:
    reserve('street props', shape(row['footprint']), 1)
for row in raw:
    tags = row.get('tags', {})
    if tags.get('building') not in (None, 'no') or 'building:part' in tags:
        reserve('source building footprint', geometry(row), 2)
    elif (tags.get('landuse') in {'grass','railway','recreation_ground','cemetery','forest','port'}
          or 'leisure' in tags or 'railway' in tags or 'man_made' in tags
          or 'amenity' in tags or 'barrier' in tags
          or tags.get('highway') in {'pedestrian','footway','steps','service'}
          or tags.get('area:highway') is not None or 'waterway' in tags):
        reserve('source open space or infrastructure', geometry(row), 2.5)

def reserve_routes(value):
    if isinstance(value, list):
        for child in value:
            reserve_routes(child)
    elif isinstance(value, dict):
        for key, child in value.items():
            if key == 'routeWorldXZ':
                reserve('approved pedestrian route', LineString(child), 5)
            elif key in {'spawnXZ','xz'} and len(child) == 2:
                reserve('NPC staging', Point(child), 12)
            else:
                reserve_routes(child)

for path in sorted((ROOT / 'config').glob('*.json')):
    if path.name.endswith('-home.json') or path.name.startswith(('pedestrian-', 'dex-night')):
        reserve_routes(read(path.relative_to(ROOT)))
network = read('config/playtest-pedestrian-network.json')
for a, b, *_ in network['edges']:
    reserve('city playtest route', LineString([network['nodes'][a][1:3], network['nodes'][b][1:3]]), 3)
tower = runtime['tower']
pads = [(tower['x'], tower['z'])]
for pad in read('geodata/scallywag-helipads.json')['stops']:
    pads.append((pad['x'], pad['z']))
for a, b in zip(pads, pads[1:] + pads[:1]):
    reserve('shuttle leg', LineString([a, b]), 16)
for pad in pads:
    reserve('landing and tower access', Point(pad), 75 if pad == pads[0] else 25)

index = STRtree([geom for _, geom in masks])
land = shape(runtime['land'])
port = shape(runtime['portLand'])
blocks = [shape(block) for block in runtime['blocks']]
cells = {(cell['x'], cell['z']) for cell in runtime['chunks']}

def fit(available):
    left, bottom, right, top = available.bounds
    for width, depth in [(28,22),(22,26),(20,18),(16,20),(16,14),(12,16)]:
        for x in range(int(left + width/2) + 1, int(right - width/2), 2):
            for z in range(int(bottom + depth/2) + 1, int(top - depth/2), 2):
                candidate = box(x-width/2,z-depth/2,x+width/2,z+depth/2)
                if available.covers(candidate.buffer(1)) and (x//250,z//250) in cells:
                    return candidate
    return None

audit = []
eligible = []
for row in raw:
    tags = row.get('tags', {})
    use = tags.get('landuse')
    if use not in {'brownfield','greenfield','construction'}:
        continue
    parcel = geometry(row)
    if parcel is None or parcel.geom_type not in {'Polygon','MultiPolygon'} or parcel.is_empty:
        continue
    point = parcel.representative_point()
    district = ('PortMiami' if port.covers(point) else
                'Brickell' if 2200 < point.x < 3550 and -535 < point.y < 1500 else
                'Downtown' if 2200 < point.x < 3550 and -2100 < point.y <= -535 else 'Other')
    entry = dict(id='w'+str(row['id']), district=district, tags=tags, parcelM2=round(parcel.area,1),
                 center=[round(point.x,2),round(point.y,2)])
    audit.append(entry)
    if district == 'Other' or not land.intersects(parcel):
        entry['status'] = 'outside pilot extent'
        continue
    if use != 'brownfield' or 'layer' in tags:
        entry['status'] = 'active construction or unconfirmed open land'
        continue
    hits = [masks[i] for i in index.query(parcel, predicate='intersects')]
    remaining = parcel.intersection(land).difference(unary_union([geom for _, geom in hits]))
    entry.update(clearM2=round(remaining.area,1), exclusions=sorted({kind for kind,_ in hits}),
                 status='no safe footprint')
    footprint = fit(remaining) if remaining.area >= 200 else None
    if footprint is not None:
        entry['status'] = 'eligible candidate'
        eligible.append((entry, footprint, parcel))

# At most two buildings in each independently screened neighborhood.
buildings = []
for district, designs in {
    'Brickell': [('condominium',68,0),('hotel and retail podium',44,1)],
    'Downtown': [('mixed-use offices',53,2),('retail and office mid-rise',28,3)],
}.items():
    candidates = sorted((row for row in eligible if row[0]['district']==district),
                        key=lambda row: (-row[1].area,row[0]['id']))
    for design, height, style in designs:
        for entry, footprint, parcel in candidates:
            if entry['status'] != 'eligible candidate' or any(
                footprint.distance(shape(b['footprint'])) < 5 for b in buildings
            ):
                continue
            sx, sz = [(0.82,1),(1,0.82),(0.91,0.91),(1,0.74)][style]
            footprint = affinity.scale(footprint, xfact=sx, yfact=sz)
            assert land.covers(footprint)
            assert not len(index.query(footprint, predicate='intersects'))
            entry['status'] = 'pilot'
            x,z = footprint.centroid.coords[0]
            buildings.append(dict(id='infill-pilot:'+entry['id'], source=entry['id'], district=district,
                                  design=design, height=height, style=style, center=[x,z],
                                  cell=f'{int(x//250)}_{int(z//250)}.json', bounds=list(footprint.bounds),
                                  footprint=mapping(footprint), parcel=mapping(parcel)))
            break

existing = STRtree([shape(row['footprint']) for row in runtime['buildingPlacements']])
for entry in audit:
    point = Point(entry['center'])
    containing = next((block for block in blocks if block.covers(point)), None)
    if containing is not None:
        footprints = [existing.geometries[i] for i in existing.query(containing, predicate='intersects')]
        entry['blockM2'] = round(containing.area,1)
        entry['existingBlockCoverage'] = round(unary_union(footprints).intersection(containing).area / containing.area,4)
data = dict(source=raw_path, sourceSHA256=hashlib.sha256((ROOT/raw_path).read_bytes()).hexdigest(),
            buildings=buildings, audit=audit)
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('--check', action='store_true', help='Verify committed output without writing files')
args = parser.parse_args()
output = ROOT/'geodata/infill-pilot/phase-1.json'
encoded = json.dumps(data,indent=2)+'\n'
if args.check:
    assert output.read_text() == encoded, 'Infill audit output is stale'
else:
    output.write_text(encoded)
for b in buildings:
    print(b['id'], b['district'], b['design'], b['center'], b['bounds'])
for entry in audit:
    if entry['district'] != 'Other':
        print(entry)
