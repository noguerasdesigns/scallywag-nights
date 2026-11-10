"""Non-mutating exact B3/D3 approval, source and protected-asset validation."""
import sys
sys.dont_write_bytecode=True
import json,hashlib,math,subprocess
from pathlib import Path
from pyproj import Transformer
from shapely.geometry import LineString,shape
R=Path(__file__).resolve().parents[2];D=R/'docs/validation/phase-4b-stage4a'
def read(p):return json.loads((R/p).read_text())
def sha(p):return hashlib.sha256((R/p).read_bytes()).hexdigest()
r=read('config/pedestrian-admissions.json');decisions=read('config/pedestrian-owner-decisions.json');proposals=read('docs/validation/phase-4b-stage3e/proposals.json');raw=read('geodata/cache/miami_osm_overpass.json');world=read('geodata/brickell/runtime.json');assert r['version']==2 and r['globalMaxNPCs']==3 and set(r['records'])=={'B1','D2','B3'}
old=json.loads(subprocess.check_output(['git','show','3e7c7c4:config/pedestrian-admissions.json'],cwd=R));assert all(r['records'][id]==old['records'][id] for id in ['B1','D2'])
pr=Transformer.from_crs('EPSG:4326',world['crs'],always_xy=True)
for id,a in [('B3',r['records']['B3']),('D3',decisions['decisions']['D3'])]:
 p=next(q for q in proposals if q['slotProposal']==id);seg=p['sourceSegment'];way=next(w for w in raw['elements'] if w['type']=='way' and 'w'+str(w['id'])==a['wayId']);i=a['segmentIndex']
 assert a['wayId']==p['osmWayId'] and a['nodeIds']==list(map(str,way['nodes'][i:i+2]))==seg['nodeIds'] and a['sourceTags']==way['tags']==p['tags'] and a['sourceGPS']==way['geometry'][i:i+2]==seg['GPS']
 assert a['clipFractions']==seg['clipFractions'] and a['routeWorldXZ']==p['routeWorldXZ'] and a['spawnXZ']==p['proposedSpawnXZ'] and a['castId']==p['castProposal']
 for gps,xz in zip(a['sourceGPS'],a['sourceWorldXZ']):
  x,y=pr.transform(gps['lon'],gps['lat']);assert math.dist([x,-y],xz)<1e-8
 for point,t in zip(a['routeWorldXZ'],a['clipFractions']):assert math.dist(point,[a['sourceWorldXZ'][0][k]+(a['sourceWorldXZ'][1][k]-a['sourceWorldXZ'][0][k])*t for k in [0,1]])<1e-8
 assert abs(math.dist(*a['routeWorldXZ'])-20)<1e-7 and a['policyVersion']=='PUBLIC_SIDEWALK_LOCAL_V1'
 assert all(sha(path)==value for path,value in a['sourceHashes'].items())
 envelope=LineString(a['routeWorldXZ']).buffer(.955,resolution=64);assert shape(world['land']).covers(envelope) and all(envelope.intersection(shape(world[k])).area==0 for k in ['roadSurface','bayWater','riverWater'])
assert r['records']['B3']['bodyProfile']=='circular-buffer-v1' and r['records']['B3']['invisibleIdleWarmup']
assert decisions['decisions']['D3']['ownerAccessApproved'] and not decisions['decisions']['D3']['actorActivationApproved'] and not decisions['decisions']['D3']['runtimeEligible']
assert not subprocess.check_output(['git','diff','3e7c7c4','--','geodata','models','cc','realmap.html','tools/brickell-world.js','tools/walkin-stores.js','tools/npc-pilot-source-worker.js'],cwd=R)
paths=['index.html','tools/geographic-npc-pilot.js','config/pedestrian-admissions.json','config/pedestrian-owner-decisions.json','tools/npc-pilot-source-worker.js']+list(r['records']['B3']['sourceHashes'])
(D/'source-hashes.json').write_text(json.dumps({'protectedProduction':'3e7c7c4','experimentalOptimization':'2b30117','current':{p:sha(p) for p in paths},'B3AdmissionHash':hashlib.sha256(json.dumps(r['records']['B3'],separators=(',',':')).encode()).hexdigest(),'B1D2LeafRecordsUnchanged':True,'D3Registered':False,'globalCap':3,'areaLimits':{'Brickell':2,'Downtown':1}},indent=2)+'\n')
print('PASS: exact independently approved B3/D3 source nodes, tags, GPS, fractions, projection, model/cell hashes; B1/D2 unchanged; D3 decision-only; no world/asset/source-worker diff.')
