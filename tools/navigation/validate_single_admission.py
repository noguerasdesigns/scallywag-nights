"""Validate the preserved B1 admission without changing OSM tags or preparation provenance."""
import json,hashlib,sys,math
sys.dont_write_bytecode=True
from pathlib import Path
from shapely.geometry import LineString,shape
from phase4a_candidates import build,ROOT
from preparation import access_decision
registry=json.loads((ROOT/'config/pedestrian-admissions.json').read_text());admission=registry.get('records',{}).get('B1',registry);candidate=build()['records'][0]
assert admission['policyVersion']=='PUBLIC_SIDEWALK_LOCAL_V1' and admission['maxNPCs']==1 and admission['castId']=='civ_m1'
assert admission['wayId']==candidate['osmWayId']=='w1060152486'
assert admission['nodeIds']==candidate['sourceSegment']['nodeIds']==['9740335714','11490984451']
assert admission['routeWorldXZ']==candidate['routeWorldXZ'] and admission['spawnXZ']==candidate['proposedSpawnXZ']
assert admission['sourceTags']==candidate['tags'] and candidate['access']['category']=='public-assumption-only'
assert candidate['connector']['approvedPoints'] is None and not candidate['runtimeEligible'],'no inherited grant to other preparation data'
assert all(access_decision(admission['sourceTags'],'pedestrian',forward)[0] for forward in [True,False])
assert all(hashlib.sha256((ROOT/p).read_bytes()).hexdigest()==h for p,h in admission['sourceHashes'].items())
r=json.loads((ROOT/'geodata/brickell/runtime.json').read_text());capsule=LineString(admission['routeWorldXZ']).buffer(.615)
assert shape(r['land']).covers(capsule)
assert capsule.intersection(shape(r['roadSurface'])).area==0
assert capsule.intersection(shape(r['bayWater']).union(shape(r['riverWater']))).area==0
assert math.dist(*admission['routeWorldXZ'])<=20.001
print('PASS: exact one-segment owner policy; current source hashes/node IDs/tags/fractions; no roads/water; no inherited connector or other-slot grant from B1.')
