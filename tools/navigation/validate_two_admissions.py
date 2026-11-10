"""Validate exactly the two owner-approved route records; no source or save mutation."""
import json,hashlib,math,subprocess,sys
sys.dont_write_bytecode=True
from pathlib import Path
from shapely.geometry import LineString,shape,MultiPoint
R=Path(__file__).resolve().parents[2];registry=json.loads((R/'config/pedestrian-admissions.json').read_text());assert registry['version']==2 and registry['globalMaxNPCs']==3 and set(registry['records'])=={'B1','D2','B3'}
assert registry['records']['B1']==json.loads(subprocess.check_output(['git','show','e7b30ce:config/pedestrian-admissions.json'],cwd=R))
proposal=json.loads((R/'docs/validation/phase-4b-stage2-preparation/proposed-segment.json').read_text());d=registry['records']['D2'];assert d['routeWorldXZ']==proposal['routeWorldXZ'] and d['spawnXZ']==proposal['proposedSpawnXZ'] and d['nodeIds']==['10234099499','10234099500'] and d['wayId']=='w1119021874' and d['segmentIndex']==5
raw=json.loads((R/'geodata/cache/miami_osm_overpass.json').read_text());rt=json.loads((R/'geodata/brickell/runtime.json').read_text())
# Original B1/D2 invariants; B3 has an independent Stage4A validator.
for id,a in ((id,registry['records'][id]) for id in ['B1','D2']):
 assert a['policyVersion']=='PUBLIC_SIDEWALK_LOCAL_V1' and a['maxNPCs']==1 and a['crs']==rt['crs']
 assert all(hashlib.sha256((R/p).read_bytes()).hexdigest()==h for p,h in a['sourceHashes'].items())
 way=next(w for w in raw['elements'] if w['type']=='way' and 'w'+str(w['id'])==a['wayId']);i=next(i for i in range(len(way['nodes'])-1) if list(map(str,way['nodes'][i:i+2]))==a['nodeIds']);assert way['tags']==a['sourceTags'] and way['geometry'][i:i+2]==a['sourceGPS']
 for point,t in zip(a['routeWorldXZ'],a['clipFractions']):assert math.dist(point,[a['sourceWorldXZ'][0][k]+(a['sourceWorldXZ'][1][k]-a['sourceWorldXZ'][0][k])*t for k in [0,1]])<1e-7
 assert math.dist(*a['routeWorldXZ'])<=20.001
 envelope=LineString(a['routeWorldXZ']).buffer(.955) if id=='D2' else MultiPoint([[x+dx,z+dz] for x,z in a['routeWorldXZ'] for dx,dz in [(-.675,-.675),(.675,-.675),(.675,.675),(-.675,.675)]]).convex_hull
 assert shape(rt['land']).covers(envelope) and envelope.intersection(shape(rt['roadSurface'])).area==0 and envelope.intersection(shape(rt['bayWater']).union(shape(rt['riverWater']))).area==0
print('PASS: exact B1 record retained; D2 exact owner-approved segment/identity/GPS/fractions/model; all source hashes and buffered land/road/water envelopes; approved global cap3, original two leaf records unchanged; B3 is validated separately; no D3 admission.')
