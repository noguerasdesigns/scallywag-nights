#!/usr/bin/env python3
"""Measure a candidate roof height from NOAA EPT building and ground classifications."""
import argparse
import hashlib
import io
import json
from pathlib import Path
from urllib.request import urlopen

import laspy
import numpy as np
from pyproj import Transformer
from shapely import contains_xy
from shapely.geometry import Polygon

ROOT = Path(__file__).resolve().parents[1]
EPT = 'https://noaa-nos-coastal-lidar-pds.s3.amazonaws.com/entwine/geoid18/10338'
METADATA = 'https://www.fisheries.noaa.gov/inport/item/76028'


def collect(query, cache):
    def fetch(relative):
        path = cache / relative.replace('/', '_')
        if not path.exists():
            with urlopen(f'{EPT}/{relative}', timeout=30) as response:
                path.write_bytes(response.read())
        return path.read_bytes()

    header = json.loads(fetch('ept.json'))
    if header['srs']['horizontal'] != '6346' or header['srs']['vertical'] != '5703':
        raise ValueError('Unexpected LiDAR horizontal or vertical CRS')
    low_x, low_y, _, high_x, high_y, _ = header['bounds']
    min_x, min_y, max_x, max_y = query.bounds

    def intersects(key):
        depth, x, y, _ = map(int, key.split('-'))
        w, h = (high_x - low_x) / 2**depth, (high_y - low_y) / 2**depth
        return (low_x + x*w <= max_x and low_x + (x+1)*w >= min_x and
                low_y + y*h <= max_y and low_y + (y+1)*h >= min_y)

    pending = ['0-0-0-0']
    visited, tile_names = set(), set()
    while pending:
        page = pending.pop()
        if page in visited:
            continue
        visited.add(page)
        hierarchy = json.loads(fetch(f'ept-hierarchy/{page}.json'))
        for key, count in hierarchy.items():
            if not intersects(key):
                continue
            if count == -1:
                pending.append(key)
            elif count > 0:
                tile_names.add(key)

    provenance = []
    points = []
    for name in sorted(tile_names, key=lambda key: tuple(map(int, key.split('-')))):
        source = f'ept-data/{name}.laz'
        raw = fetch(source)
        tile = laspy.read(io.BytesIO(raw))
        x, y = np.asarray(tile.x), np.asarray(tile.y)
        classes = np.asarray(tile.classification)
        mask = contains_xy(query, x, y) & np.isin(classes, [2, 6])
        if not np.any(mask):
            continue
        points.append(np.column_stack((x[mask], y[mask], np.asarray(tile.z)[mask], classes[mask])))
        provenance.append(dict(url=f'{EPT}/{source}', sha256=hashlib.sha256(raw).hexdigest(),
                               selectedReturns=int(np.count_nonzero(mask))))
    if not points:
        raise ValueError('No building or ground returns in the requested area')
    return np.concatenate(points), provenance


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('building_id', help='ID in the verified business registry or Vizcaya reference layer')
    parser.add_argument('cache', type=Path)
    parser.add_argument('output', type=Path)
    parser.add_argument('--footprint-file', type=Path, help='Reviewed record with a projected footprint')
    args = parser.parse_args()
    city = ROOT / 'Assets/StreamingAssets/City'
    crs = json.loads((city.parent / 'Coastal/network.json').read_text())['crs']
    business = next((entry for entry in json.loads((city / 'verified-businesses.json').read_text())['businesses']
                     if entry['id'] == args.building_id), None)
    if args.footprint_file:
        record = json.loads(args.footprint_file.read_text())
        if record['id'] != args.building_id:
            raise ValueError('Requested building ID does not match the reviewed footprint')
        footprint = record['footprint']
    elif business is not None:
        footprint = business['footprint']
    else:
        landmark = next(entry for entry in json.loads((city / 'landmark-reference.json').read_text())['features']
                        if entry['id'] == args.building_id)
        if len(landmark['outlines']) != 1:
            raise ValueError('Select a single building outline')
        footprint = landmark['outlines'][0]['points']

    project = Transformer.from_crs(crs, 'EPSG:6346', always_xy=True)
    building = Polygon(list(zip(*project.transform(footprint[::2], footprint[1::2]))))
    if not building.is_valid or not 10 < building.area < 10000:
        raise ValueError('Choose a valid single building footprint between 10 and 10,000 m²')
    args.cache.mkdir(parents=True, exist_ok=True)
    query = building.buffer(14)
    samples, sources = collect(query, args.cache)
    x, y, z, classes = samples.T
    roof_mask = (classes == 6) & contains_xy(building.buffer(-.5), x, y)
    ground_mask = (classes == 2) & ~contains_xy(building.buffer(2), x, y)
    roof, ground = z[roof_mask], z[ground_mask]
    if len(roof) < 50 or len(ground) < 50:
        raise ValueError(f'Insufficient classified returns: {len(roof)} roof / {len(ground)} ground')
    upper_roof = float(np.percentile(roof, 95))
    typical_ground = float(np.median(ground))
    evidence = dict(buildingId=args.building_id, metadata=METADATA, datasetYear=2021,
                    horizontalCrs='EPSG:6346', verticalCrs='EPSG:5703', units='metres',
                    roofReturns=len(roof), groundReturns=len(ground),
                    roofP95Metres=round(upper_roof, 3), groundMedianMetres=round(typical_ground, 3),
                    estimatedRoofAboveGroundMetres=round(upper_roof - typical_ground, 3),
                    roofP10P50P90Metres=[float(v) for v in np.round(np.percentile(roof, [10, 50, 90]), 3)],
                    scope='Historical height evidence. No current roof shape, facade, or survey certification.',
                    sourceTiles=sources)
    args.output.write_text(json.dumps(evidence, indent=2) + '\n')
    print(f"{args.building_id}: {evidence['estimatedRoofAboveGroundMetres']:.2f} m from "
          f"{len(roof):,} roof returns and {len(ground):,} ground returns.")


if __name__ == '__main__':
    main()
