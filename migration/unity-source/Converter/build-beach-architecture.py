#!/usr/bin/env python3
"""Export original beach footprints and pre-triangulated roofs for local Unity streaming."""

import argparse
import hashlib
import json
import math
import xml.etree.ElementTree as ET
from collections import Counter, defaultdict
from pathlib import Path

from pyproj import Transformer
from shapely import constrained_delaunay_triangles, make_valid, union_all
from shapely.geometry import LineString, Polygon
from shapely.geometry.polygon import orient
from shapely.ops import polygonize

from terrain_elevation import BeachElevation

ROOT = Path(__file__).resolve().parents[1]
SURFACE = ROOT / 'Assets/StreamingAssets/SurfaceBeach'


def polygons(geometry):
    if geometry.geom_type == 'Polygon':
        yield geometry
    elif hasattr(geometry, 'geoms'):
        for part in geometry.geoms:
            yield from polygons(part)


def packed_ring(ring):
    return [round(value, 3) for point in ring.coords for value in point]


def height_of(tags):
    raw = tags.get('height', '')
    try:
        if "'" in raw:
            return max(2.5, float(raw.split("'")[0]) * .3048), 'height'
        if raw.endswith(' ft'):
            return max(2.5, float(raw[:-3]) * .3048), 'height'
        return max(2.5, float(raw.rstrip('m '))), 'height'
    except ValueError:
        try:
            return max(2.5, float(tags['building:levels']) * 3.2), 'levels'
        except (KeyError, ValueError):
            return (5.5 if tags.get('building') in {'house', 'bungalow', 'garage'} else 8), 'estimated'


def read_sources(folders, project):
    nodes, ways, relations, provenance = {}, {}, {}, []
    for folder in folders:
        for path in sorted(folder.glob('*.osm')):
            raw = path.read_bytes()
            document = ET.fromstring(raw)
            provenance.append({'file': path.name, 'sha256': hashlib.sha256(raw).hexdigest()})
            for node in document.iter('node'):
                nodes[node.get('id')] = project.transform(float(node.get('lon')), float(node.get('lat')))
            for way in document.iter('way'):
                refs = [node.get('ref') for node in way.findall('nd')]
                tags = {tag.get('k'): tag.get('v') for tag in way.findall('tag')}
                ways[way.get('id')] = refs, tags
            for relation in document.iter('relation'):
                members = [member.attrib for member in relation.findall('member')]
                tags = {tag.get('k'): tag.get('v') for tag in relation.findall('tag')}
                relations[relation.get('id')] = members, tags
    shapes = {key: LineString([nodes[node] for node in refs])
              for key, (refs, _) in ways.items() if len(refs) > 1 and all(node in nodes for node in refs)}
    return shapes, ways, relations, provenance


def footprints(shapes, ways, relations):
    excluded = set()
    for key, (members, tags) in relations.items():
        if tags.get('building', 'no') == 'no':
            continue
        outer = [shapes[m['ref']] for m in members
                 if m['type'] == 'way' and m['role'] == 'outer' and m['ref'] in shapes]
        inner = [shapes[m['ref']] for m in members
                 if m['type'] == 'way' and m['role'] == 'inner' and m['ref'] in shapes]
        faces = list(polygonize(union_all(outer)))
        if faces:
            courtyard = union_all(list(polygonize(union_all(inner))))
            yield 'r' + key, make_valid(union_all(faces).difference(courtyard)), tags
            excluded.update(m['ref'] for m in members if m['role'] == 'outer')
    for key, shape in shapes.items():
        tags = ways[key][1]
        if shape.is_ring and key not in excluded and tags.get('building', 'no') != 'no':
            yield 'w' + key, make_valid(Polygon(shape)), tags


def write_json(path, value):
    path.write_text(json.dumps(value, separators=(',', ':'), ensure_ascii=False) + '\n')


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('sources', type=Path, nargs='+')
    parser.add_argument('--output', type=Path, default=SURFACE / 'Architecture')
    args = parser.parse_args()

    chart = json.loads((SURFACE / 'district.json').read_text())
    project = Transformer.from_crs('EPSG:4326', chart['crs'], always_xy=True)
    outline = chart['shoreline']
    land = Polygon(list(zip(outline[::2], outline[1::2])))
    elevation = BeachElevation()
    shapes, ways, relations, provenance = read_sources(args.sources, project)
    cells = defaultdict(list)
    counts = Counter()
    landmarks = []
    for key, geometry, tags in footprints(shapes, ways, relations):
        height, basis = height_of(tags)
        try:
            storeys = max(1, round(float(tags['building:levels'])))
            storey_basis = 'OSM levels'
        except (KeyError, ValueError, OverflowError):
            storeys = max(1, round(height / 3.5))
            storey_basis = 'inferred from envelope height'

        for part_index, area in enumerate(polygons(make_valid(geometry.intersection(land)))):
            if area.area < 6:
                continue
            area = orient(area)
            center = area.centroid
            design_heights = [elevation.playable(x, z) for x, z in area.exterior.coords]
            datum = max(design_heights)
            triangles = [round(value, 3) for face in constrained_delaunay_triangles(area).geoms
                         for point in list(face.exterior.coords)[:3] for value in point]
            feature = {
                'id': key if part_index == 0 else f'{key}:{part_index}',
                'name': tags.get('name', ''),
                'height': height,
                'heightBasis': basis,
                'storeys': storeys,
                'storeyBasis': storey_basis,
                'base': round(datum, 4),
                'foundationDepth': round(datum - min(design_heights) + .15, 4),
                'x': round(center.x, 3),
                'z': round(center.y, 3),
                'cornices': height < 38,
                'style': int(key[1:]) % 8,
                'footprint': packed_ring(area.exterior),
                'holes': [{'points': packed_ring(hole)} for hole in area.interiors],
                'roofTriangles': triangles,
            }
            cells[(math.floor(center.x / 250), math.floor(-center.y / 250))].append(feature)
            if feature['name']:
                landmarks.append({field: feature[field] for field in ('id', 'name', 'x', 'z')})
            counts['buildings'] += 1
            counts[basis] += 1
    if counts['buildings'] < 1200:
        raise ValueError('Incomplete beach building coverage')

    data_folder = args.output / 'cells'
    data_folder.mkdir(parents=True, exist_ok=True)
    index = []
    for (x, z), buildings in sorted(cells.items()):
        key = f'{x}_{z}'
        index.append({'key': key, 'x': x, 'z': z, 'buildings': len(buildings)})
        write_json(data_folder / f'{key}.json', {'key': key, 'x': x, 'z': z, 'buildings': buildings})
    metadata = {
        'version': 2, 'crs': chart['crs'], 'attribution': chart['attribution'],
        'sourceWorldSha256': chart['sourceWorldSha256'],
        'elevationSourceSha256': hashlib.sha256(elevation.path.read_bytes()).hexdigest(),
        'cellSize': 250, 'cells': index, 'landmarks': landmarks, 'counts': dict(counts),
        'tiles': provenance,
        'scope': 'Mapped envelopes with streamed windows, foundations and floor slabs. Height estimates are recorded where tags are missing.',
    }
    write_json(args.output / 'architecture.json', metadata)
    print(json.dumps({'cells': len(index), 'counts': dict(counts)}))


if __name__ == '__main__':
    main()
