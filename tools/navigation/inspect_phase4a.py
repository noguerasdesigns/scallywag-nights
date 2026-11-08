"""Read-only Phase 4A source admission audit; no game import, route grant or save access."""
import argparse
import hashlib
import json
import sys
from pathlib import Path

sys.dont_write_bytecode = True
from pyproj import Transformer
from shapely.geometry import LineString, Point
from preparation import ROOT, access_decision
from phase1c_validation import access_review


def inspect():
    paths = ['geodata/cache/miami_osm_overpass.json', 'geodata/network.json',
             'geodata/brickell/runtime.json', 'geodata/preparation/navigation-contract.json',
             'docs/validation/phase-3-closeout/phase4a-candidates.json']
    runtime = json.loads((ROOT / paths[2]).read_text())
    project = Transformer.from_crs('EPSG:4326', runtime['crs'], always_xy=True)
    source = json.loads((ROOT / paths[0]).read_text())
    network = json.loads((ROOT / paths[1]).read_text())
    network_ways = {e[4] for e in network['edges']}
    candidates = json.loads((ROOT / paths[4]).read_text())['candidates']
    ways = []
    for element in source['elements']:
        tags = element.get('tags', {})
        geometry = element.get('geometry', [])
        if element['type'] != 'way' or tags.get('highway') not in ('footway', 'pedestrian', 'path') or len(geometry) < 2:
            continue
        projected = [project.transform(p['lon'], p['lat']) for p in geometry]
        points = [[x, -y] for x, y in projected]
        ways.append((element, LineString(points), points))
    records = []
    for candidate in candidates:
        anchor = candidate['validatedPlayerStagingXZ']
        point = Point(anchor)
        nearby = []
        for element, line, points in ways:
            distance = line.distance(point)
            if distance > 40:
                continue
            tags = element['tags']
            way_id = 'w' + str(element['id'])
            review = access_review(tags)
            holds = []
            if review['category'] != 'public-explicit':
                holds.append('no-verified-access-context:' + review['category'])
            if not all(access_decision(tags, 'pedestrian', forward)[0] for forward in (True, False)):
                holds.append('out-and-back-profile-denied')
            if tags.get('footway') != 'sidewalk' or 'crossing' in tags:
                holds.append('not-a-verified-noncrossing-sidewalk')
            if tags.get('bridge', 'no') != 'no' or tags.get('tunnel', 'no') != 'no':
                holds.append('bridge-or-tunnel-excluded')
            if tags.get('layer', '0') != '0' or tags.get('level', '0') != '0':
                holds.append('vertical-level-held')
            holds += ['spawn-pocket-and-connector-unverified', 'complete-capsule-sweep-unverified',
                      'ground-and-chunk-availability-unverified']
            nearby.append(dict(osmWayId=way_id, distanceFromInspectionAnchorMetres=round(distance, 3),
                               source=paths[0], tags=tags, sourceNodeIds=list(map(str, element['nodes'])),
                               geometryWorldXZ=points, presentInPreparedNetwork=way_id in network_ways,
                               accessReview=review, holds=holds, runtimeEligible=False))
        nearby.sort(key=lambda item: (item['distanceFromInspectionAnchorMetres'], item['osmWayId']))
        records.append(dict(pilotId=candidate['pilotId'], area=candidate['areaLabel'],
                            castId=candidate['castId'], businessId=candidate['businessId'],
                            inspectionAnchorXZ=anchor, approvedSpawn=None, approvedRoute=None,
                            localSearchRadiusMetres=40, nearbyPedestrianWays=nearby,
                            publicExplicitWays=sum(v['accessReview']['category'] == 'public-explicit' for v in nearby),
                            outcome='HELD: access admission fails before physical activation tests',
                            runtimeEligible=False))
    return dict(version=1, status='inspection-only; no runtime implementation',
                runtimeEnabled=False, activePilotNPCs=0, protectedRuntime='fe46cba',
                sourceSHA256={p: hashlib.sha256((ROOT/p).read_bytes()).hexdigest() for p in paths},
                coordinateSystem=dict(crs=runtime['crs'], units='metre', axes=['east-X', 'south-Z']),
                policy='Reuse existing Phase 1C access review. Absent tags remain public-assumption-only; no grants inferred.',
                records=records)


def self_test():
    # Admission failures are independent of physical geometry; no missing tag grants access.
    assert access_review({'highway': 'footway', 'footway': 'sidewalk'})['category'] == 'public-assumption-only'
    assert access_review({'highway': 'footway', 'foot': 'yes'})['category'] == 'public-explicit'
    assert access_review({'highway': 'footway', 'access': 'destination'})['runtimeEligible'] is False
    assert not access_decision({'highway': 'footway', 'oneway:foot': 'yes'}, 'pedestrian', False)[0]
    assert not access_decision({'highway': 'footway', 'foot:conditional': 'yes @ (Mo-Fr)'}, 'pedestrian')[0]
    assert not access_decision({'highway': 'footway', 'tunnel': 'yes'}, 'pedestrian')[0]
    result = inspect()
    assert len(result['records']) == 4
    assert sorted(r['area'] for r in result['records']) == ['Brickell', 'Brickell', 'Downtown', 'Downtown']
    assert all(r['nearbyPedestrianWays'] and r['publicExplicitWays'] == 0 for r in result['records'])
    assert all(r['approvedSpawn'] is None and r['approvedRoute'] is None and not r['runtimeEligible'] for r in result['records'])
    assert 'const NPCS_ENABLED=false, VEHICLES_ENABLED=false;' in (ROOT/'index.html').read_text()
    return result


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--check', action='store_true', help='run admission tests and verify committed evidence is current')
    args = parser.parse_args()
    result = self_test()
    if args.check:
        expected = json.loads((ROOT/'docs/validation/phase-4a/source-admission.json').read_text())
        assert result == expected, 'stale source-admission evidence'
        print('PASS: four source-backed inspections; absent/restricted/conditional/directional/tunnel gates; no approved spawns/routes; citywide flags disabled.')
    else:
        print(json.dumps(result, indent=2))
