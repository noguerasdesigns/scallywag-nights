#!/usr/bin/env python3
"""Verify that the streamed beach envelopes reproduce the building footprint plans."""

import hashlib
import json
import math
from collections import Counter
from pathlib import Path

from shapely.geometry import Polygon

ROOT = Path(__file__).resolve().parents[1]
folder = ROOT / 'Assets/StreamingAssets/SurfaceBeach/Architecture'
plan = json.loads((folder / 'architecture.json').read_text())
surface = json.loads((folder.parent / 'district.json').read_text())
assert plan['sourceWorldSha256'] == surface['sourceWorldSha256'] == hashlib.sha256(
    (ROOT / 'Assets/StreamingAssets/City/world.json').read_bytes()).hexdigest()
assert plan['elevationSourceSha256'] == surface['elevationSourceSha256'] == hashlib.sha256(
    (ROOT / 'Converter/data/south-beach-elevation.json').read_bytes()).hexdigest()

counts = Counter()
seen = set()
max_area_error = 0
for cell in plan['cells']:
    source = json.loads((folder / 'cells' / (cell['key'] + '.json')).read_text())
    assert all(source[field] == cell[field] for field in ('key', 'x', 'z'))
    assert len(source['buildings']) == cell['buildings']
    for building in source['buildings']:
        assert building['id'] not in seen
        seen.add(building['id'])
        points = building['footprint']
        holes = [hole['points'] for hole in building['holes']]
        geometry = Polygon(list(zip(points[::2], points[1::2])),
                           [list(zip(hole[::2], hole[1::2])) for hole in holes])
        assert not geometry.is_empty and geometry.area > 5.99
        triangles = building['roofTriangles']
        assert len(triangles) >= 6 and len(triangles) % 6 == 0
        assert all(math.isfinite(value) for value in points + triangles)
        triangle_area = sum(abs((u - x) * (r - z) - (p - x) * (v - z)) / 2
                            for x, z, u, v, p, r in zip(*(triangles[i::6] for i in range(6))))
        error = abs(geometry.area - triangle_area)
        assert error < max(.02, geometry.area * .002), building['id']
        max_area_error = max(max_area_error, error)
        assert math.isfinite(building['height']) and building['height'] > 0
        assert building['base'] >= .15 and building['foundationDepth'] >= .15
        assert 0 <= building['style'] < 8 and building['storeys'] >= 1
        counts['buildings'] += 1
        counts[building['heightBasis']] += 1
assert dict(counts) == plan['counts'] and counts['buildings'] >= 1200
print(f"PASS {counts['buildings']} mapped footprints in {len(plan['cells'])} cells")
print(f'PASS triangulated roof/courtyard area, maximum numerical difference {max_area_error:g} m²')
print('PASS shared source and elevation hashes. Height sources:', dict(counts))
