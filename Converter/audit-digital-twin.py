#!/usr/bin/env python3
"""Index the installed Unity map into a reproducible, evidence-based reconstruction backlog."""

import argparse
import gzip
import json
import sqlite3
from collections import Counter
from contextlib import ExitStack
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
STREAMING = ROOT / 'Assets/StreamingAssets'


def read(path):
    return json.loads(path.read_text())


def region_cells(folder, manifest):
    with ExitStack() as stack:
        shards = [stack.enter_context((folder / shard['file']).open('rb'))
                  for shard in manifest['shards']]
        for cell in manifest['cells']:
            stream = shards[cell['shard']]
            stream.seek(cell['offset'])
            raw = gzip.decompress(stream.read(cell['length']))
            if len(raw) != cell['rawLength']:
                raise ValueError(f"Incomplete regional cell {cell['key']}")
            yield json.loads(raw)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('database', type=Path)
    parser.add_argument('--report', type=Path, required=True)
    args = parser.parse_args()
    args.database.parent.mkdir(parents=True, exist_ok=True)
    world = read(STREAMING / 'City/world.json')
    region = STREAMING / 'MiamiRegions'
    manifest = read(region / 'regions.json')
    profile_path = region / 'surveyed-envelopes.json'
    surveys = {entry['id']: entry for entry in read(profile_path)['entries']} if profile_path.is_file() else {}
    applied = set()
    el_bosque_path = STREAMING / 'City/el-bosque-reference.json'
    el_bosque = read(el_bosque_path) if el_bosque_path.exists() else {}

    with sqlite3.connect(args.database) as db:
        db.executescript("""
            CREATE TABLE IF NOT EXISTS building_inventory (
                id TEXT PRIMARY KEY, source_id TEXT NOT NULL, source TEXT NOT NULL,
                district TEXT, name TEXT, x REAL, z REAL, cell TEXT,
                height_m REAL, height_evidence TEXT, footprint TEXT,
                accuracy TEXT NOT NULL CHECK (accuracy IN ('B', 'C'))
            );
            CREATE TABLE IF NOT EXISTS business_inventory (
                id TEXT PRIMARY KEY, name TEXT, address TEXT, building_id TEXT,
                category TEXT, x REAL, z REAL, source TEXT, verified_on TEXT,
                designation TEXT, operating_status TEXT, interior_status TEXT
            );
            CREATE TABLE IF NOT EXISTS reconstruction_evidence (
                building_id TEXT PRIMARY KEY, exterior_source TEXT NOT NULL,
                height_source TEXT, license_status TEXT NOT NULL,
                exterior_status TEXT NOT NULL, interior_status TEXT NOT NULL,
                model_uri TEXT, validation_date TEXT
            );
        """)
        # Inventory regeneration is transactional. Authored evidence is stored separately.
        db.execute('DELETE FROM building_inventory')
        db.execute('DELETE FROM business_inventory')
        insert = 'INSERT INTO building_inventory VALUES (?,?,?,?,?,?,?,?,?,?,?,?)'

        def add(source, row, cell, district=None, basis=None, accuracy='C'):
            footprint = row.get('footprint')
            db.execute(insert, (source + '/' + row['id'], row['id'], source, district,
                                row.get('name') or None, row['x'], row['z'], cell,
                                row.get('height', row.get('h')), basis,
                                json.dumps(footprint, separators=(',', ':')) if footprint else None,
                                accuracy))

        for building in world['buildings']:
            district = world['districts'][building['zone']]
            if building['id'] == el_bosque.get('id'):
                reference = {**building, 'name': el_bosque['name'], 'footprint': el_bosque['footprint']}
                add('authored-city', reference, el_bosque['cell'], district,
                    'Legacy modeled height. OSM confirms five storeys. Street elevations partially reconstructed.', 'B')
            else:
                add('authored-city', building, None, district,
                    'Legacy Unity geometry. Per-building height evidence needs an audit.')
        for cell in region_cells(region, manifest):
            for building in cell['buildings']:
                surveyed = surveys.get(building['id'])
                if surveyed and surveyed['originalFootprint'] == building['footprint']:
                    updated = {**building, 'height': surveyed['height'], 'name': surveyed['name'],
                               'footprint': surveyed['footprint']}
                    add('county-atlas', updated, cell['key'], building.get('municipality'),
                        surveyed['source'], 'B')
                    applied.add(building['id'])
                else:
                    add('county-atlas', building, cell['key'], building.get('municipality'),
                        building['heightBasis'])
        if applied != set(surveys):
            raise ValueError('Some surveyed replacements no longer match the installed atlas.')
        beach = STREAMING / 'SurfaceBeach/Architecture'
        for cell in read(beach / 'architecture.json')['cells']:
            for building in read(beach / 'cells' / (cell['key'] + '.json'))['buildings']:
                basis = building['heightBasis']
                add('south-beach', building, cell['key'], 'South Beach',
                    'OSM ' + basis if basis != 'estimated' else 'Explicit design estimate',
                    'B' if basis in ('height', 'levels') else 'C')

        def add_game_store(store, group):
            db.execute('INSERT INTO business_inventory VALUES (?,?,?,?,?,?,?,?,?,?,?,?)',
                       (group + '/' + store['id'], store['name'], None, store.get('buildingId'),
                        store['category'], *store['origin'], None, None, 'existing game location',
                        'not verified as a present-day business', 'registered template'))

        for store in world['stores']:
            add_game_store(store, 'authored')
        for filename in ('critical-storefronts.json', 'storefront-replication.json'):
            path = STREAMING / 'City' / filename
            if path.exists():
                for entry in read(path)['replicas']:
                    add_game_store(entry['store'], filename)
        for business in read(STREAMING / 'City/verified-businesses.json')['businesses']:
            db.execute('INSERT INTO business_inventory VALUES (?,?,?,?,?,?,?,?,?,?,?,?)',
                       tuple(business[key] for key in ('id', 'name', 'address', 'buildingId', 'category',
                            'x', 'z', 'source', 'verifiedOn', 'designation', 'operatingStatus', 'interiorStatus')))
        buildings = db.execute('SELECT source, accuracy, COUNT(*) FROM building_inventory GROUP BY source, accuracy').fetchall()
        counts = Counter()
        for _, accuracy, count in buildings:
            counts[accuracy] += count
        business_counts = dict(db.execute('SELECT designation, COUNT(*) FROM business_inventory GROUP BY designation'))
        report = {
            'accuracyCounts': dict(counts), 'buildingsBySource': buildings,
            'businessesByDesignation': business_counts, 'regionalCells': len(manifest['cells']),
            'scope': 'Installed map records. Inventory rows do not certify finished exteriors or interiors.',
            'levelA': 0, 'appliedSurveyedEnvelopes': sorted(applied),
        }
    args.report.write_text(json.dumps(report, indent=2) + '\n')
    print(json.dumps(report, indent=2))


if __name__ == '__main__':
    main()
