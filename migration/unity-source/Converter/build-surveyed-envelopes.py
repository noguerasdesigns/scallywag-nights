#!/usr/bin/env python3
"""Match measured envelope records to a unique installed atlas footprint."""
import gzip
import json
import math
from pathlib import Path

from shapely import constrained_delaunay_triangles
from shapely.geometry import Polygon

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / 'Assets/StreamingAssets'
ATLAS = ASSETS / 'MiamiRegions'
chart = json.loads((ATLAS / 'regions.json').read_text())
businesses = {entry['id']: entry for entry in
              json.loads((ASSETS / 'City/verified-businesses.json').read_text())['businesses']}
cells = {cell['key']: cell for cell in chart['cells']}


def polygon(points):
    return Polygon(list(zip(points[::2], points[1::2])))


def read_cell(key):
    cell = cells.get(key)
    if cell is None:
        return []
    with (ATLAS / chart['shards'][cell['shard']]['file']).open('rb') as stream:
        stream.seek(cell['offset'])
        raw = gzip.decompress(stream.read(cell['length']))
    if len(raw) != cell['rawLength']:
        raise ValueError(f'Invalid packed cell {key}')
    return json.loads(raw)['buildings']


entries = []
for evidence_path in sorted((ROOT / 'ArtSource/Geography/Lidar').glob('*.json')):
    if evidence_path.name.startswith("."):
        continue
    evidence = json.loads(evidence_path.read_text())
    site = businesses.get(evidence['buildingId'])
    if site is None:
        continue
    footprint = polygon(site['footprint'])
    upper = evidence['estimatedRoofAboveGroundMetres']
    if not 2 < upper < 400:
        raise ValueError(f'Unexpected measured height for {site["name"]}')
    x, z = math.floor(site['x'] / 250), math.floor(-site['z'] / 250)
    candidates = []
    for i in range(x - 1, x + 2):
        for j in range(z - 1, z + 2):
            for building in read_cell(f'{i}_{j}'):
                original = polygon(building['footprint'])
                if not original.intersects(footprint):
                    continue
                match = original.intersection(footprint).area / original.union(footprint).area
                if match >= .80:
                    candidates.append((match, building))
    if len(candidates) != 1:
        raise ValueError(f'{site["name"]}: expected exactly one matching atlas footprint')
    match, building = candidates[0]
    triangles = [round(v, 3) for triangle in constrained_delaunay_triangles(footprint).geoms
                 for point in list(triangle.exterior.coords)[:3] for v in point]
    entries.append(dict(id=building['id'], name=site['name'], sourceBuildingId=site['id'],
                        accuracy='B', exteriorStatus='Mapped footprint and historical roof height',
                        interiorStatus='Awaiting reconstruction', overlap=round(match, 5),
                        source=evidence['metadata'], height=upper,
                        footprint=site['footprint'], originalFootprint=building['footprint'],
                        roofTriangles=triangles))
    print(f'{site["name"]}: atlas footprint match {match:.1%}, measured envelope {upper:.2f} m')
if len({item['id'] for item in entries}) != len(entries):
    raise ValueError('Two evidence records matched the same atlas building')
(ATLAS / 'surveyed-envelopes.json').write_text(json.dumps(dict(entries=entries), indent=2) + '\n')
