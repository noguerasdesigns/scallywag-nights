"""Validate actor-free preparation evidence and preserve exact production/source bytes."""
import sys
sys.dont_write_bytecode=True
import json,hashlib,math,subprocess
from pathlib import Path
from pyproj import Transformer
from shapely.geometry import LineString,shape
from shapely.ops import unary_union
R=Path(__file__).resolve().parents[2];D=R/'docs/validation/phase-4b-stage3e'
def sha(p):return hashlib.sha256((R/p).read_bytes()).hexdigest()
def read(p):return json.loads((R/p).read_text())
c=read('docs/validation/phase-4b-stage3e/candidates.json');e=read('docs/validation/phase-4b-stage3e/physical.json');review=read('docs/validation/phase-4b-stage3e/production-review.json')
assert review['pass'] and not review['productionRepeatedPeerIdentityLookup'] and review['minimumCandidate1ProductionChanges']==0
assert e['completed'] and e['storageIsolated'] and e['outerStorageUnchanged'] and e['actorsUnchanged'] and e['persistentWritesForwarded']==0 and e['sourceSHA256']==sha('index.html')
s=e['population']['scheduler'];assert s['cap']==2 and not any(s[k] for k in ['enabled','registered','active','reserved','pendingJobs','running','prepares','updates'])
for p,h in c['sourceSHA256'].items():assert sha(p)==h,p
for p in ['index.html','tools/geographic-npc-pilot.js','tools/npc-pilot-source-worker.js','config/pedestrian-admissions.json']:
 assert (R/p).read_bytes()==subprocess.check_output(['git','show','3e7c7c4:'+p],cwd=R),p
for p in ['geodata','models','cc','realmap.html','tools/brickell-world.js','tools/walkin-stores.js']:
 assert not subprocess.check_output(['git','diff','3e7c7c4','--',p],cwd=R),p
raw=read('geodata/cache/miami_osm_overpass.json');rt=read('geodata/brickell/runtime.json');registry=read('config/pedestrian-admissions.json');assert set(registry['records'])=={'B1','D2'} and registry['globalMaxNPCs']==2
pr=Transformer.from_crs('EPSG:4326',c['crs'],always_xy=True);inverse=Transformer.from_crs(c['crs'],'EPSG:4326',always_xy=True)
land=shape(rt['land']);roads=shape(rt['roadSurface']);water=shape(rt['bayWater']).union(shape(rt['riverWater']));buildings=unary_union([shape(q['footprint']) for q in rt['buildingPlacements']]);proposals=[]
for slot in ['B3','D3']:
 route=c['areas'][slot]['records'][0];way=next(w for w in raw['elements'] if w['type']=='way' and 'w'+str(w['id'])==route['osmWayId']);seg=route['sourceSegment'];i=seg['index'];assert route['osmWayId'] not in c['excludedWays']
 assert list(map(str,way['nodes'][i:i+2]))==seg['nodeIds'] and way['tags']==route['tags'] and way['geometry'][i:i+2]==seg['GPS']
 for gps,xz in zip(seg['GPS'],seg['worldXZ']):
  x,y=pr.transform(gps['lon'],gps['lat']);assert math.dist([x,-y],xz)<1e-8
 for p,t in zip(route['routeWorldXZ'],seg['clipFractions']):assert math.dist(p,[seg['worldXZ'][0][k]+(seg['worldXZ'][1][k]-seg['worldXZ'][0][k])*t for k in [0,1]])<1e-8
 assert abs(math.dist(*route['routeWorldXZ'])-20)<1e-7 and not route['ownerAccessApproved'] and not route['runtimeEligible'] and route['ownerDecision'] is None and not route['connectorApproved']
 assert route['tags']['highway']=='footway' and route['tags']['footway']=='sidewalk' and route['tags'].get('access') is None and route['tags'].get('foot') is None
 assert not any('conditional' in k or k in ['bridge','tunnel','covered','indoor','layer','level','oneway:foot'] for k in route['tags'])
 envelope=LineString(route['routeWorldXZ']).buffer(.955,resolution=64);assert land.covers(envelope) and all(envelope.intersection(g).area==0 for g in [roads,water,buildings])
 row=next(x for x in e['rows'] if x['slot']==slot);assert row['routeId']==route['id']
 for profile in ['standard','buffered']:
  p=row[profile];assert p['runtimeEligible'] is False and p['centreSamples']==135 and p['supportSamples']==2295 and p['spacingMetres']<=.15 and len(p['samples'])==135
  assert not any(p[k] for k in ['unsupported','bodyContacts','lowHeadroom','stepDiscontinuities','maxSweepCorrection'])
  assert all(v['supported'] and not any(v[k] for k in ['rimUnsupported','contacts','headroom','correction']) for v in p['samples'])
  assert all(all(q[k] for k in ['loaded','surfacesReady','floorData','mappedColliderIndex','mappedGroup']) for q in p['chunks'])
  assert all(x['supported'] and not x['rimUnsupported'] and not x['bodyContact'] and not x['lowHeadroom'] for x in p['turnarounds'])
  assert p['spawn']['supported'] and p['spawn']['dynamicClear'] and p['spawn']['player']['clear'] and not p['spawn']['approved'] and p['spawn']['feet']==.06
 paths=['geodata/cache/miami_osm_overpass.json','geodata/brickell/runtime.json','models/chars/'+route['castProposal']+'.glb','index.html','config/pedestrian-admissions.json']
 for key in route['cellKeys']:paths.extend(['geodata/brickell/chunks/'+key,'geodata/density/'+key])
 proposals.append({**route,'status':'PROPOSED ONLY; access interpretation and implementation separately require owner approval','supportYObserved':.06,'sourceSHA256':{p:sha(p) for p in paths},'routeGPS':[dict(zip(['lon','lat'],inverse.transform(x,-z))) for x,z in route['routeWorldXZ']],'spawnGPS':dict(zip(['lon','lat'],inverse.transform(route['proposedSpawnXZ'][0],-route['proposedSpawnXZ'][1])))})
allRoutes={k:dict(routeWorldXZ=v['routeWorldXZ'],spawnXZ=v['spawnXZ']) for k,v in registry['records'].items()};allRoutes.update({p['slotProposal']:dict(routeWorldXZ=p['routeWorldXZ'],spawnXZ=p['proposedSpawnXZ']) for p in proposals});pairEvidence=[]
for i,(id,a) in enumerate(allRoutes.items()):
 for peer,b in list(allRoutes.items())[i+1:]:
  pairEvidence.append(dict(slots=[id,peer],spawnDistance=math.dist(a['spawnXZ'],b['spawnXZ']),minimumRouteDistance=LineString(a['routeWorldXZ']).distance(LineString(b['routeWorldXZ'])),bufferedRoutesOverlap=LineString(a['routeWorldXZ']).buffer(.955).intersects(LineString(b['routeWorldXZ']).buffer(.955)),activationDisksOverlap=math.dist(a['spawnXZ'],b['spawnXZ'])<160))
assert not any(p['bufferedRoutesOverlap'] for p in pairEvidence)
# Historical live compatibility is source-matched evidence, not a new actor activation.
historical=read('docs/validation/phase-4b-stage3d/performance/after-trace-2-1.json');models=[]
for cast in ['civ_m1','civ_m2']:
 actor=next(a for a in historical['before']['stats']['actors'] if a['castId']==cast);assert actor['bounds']['ok'] and actor['sourceVerified'] and actor['model']==cast
 approved=next(a for a in registry['records'].values() if a['castId']==cast);p='models/chars/'+cast+'.glb';assert sha(p)==approved['sourceHashes'][p]
 models.append(dict(castId=cast,model=p,sha256=sha(p),evidenceType='historical source-matched live rig/gait evidence, no new model activation',sourceEvidence='docs/validation/phase-4b-stage3d/performance/after-trace-2-1.json',bounds=actor['bounds'],strideScale=actor['strideScale'],owned=actor['owned'],walkObserved=all(next(a for a in frame['actors'] if a['id']==actor['id'])['clip']=='walk' for frame in historical['phases'][1]['frames'])))
assert sha('index.html')==historical['hashes']['../../index.html']
for name,data in [('proposals.json',proposals),('route-overlap.json',pairEvidence),('model-compatibility.json',models)]: (D/name).write_text(json.dumps(data,indent=2)+'\n')
(D/'validation-summary.json').write_text(json.dumps(dict(pass_=True,productionUnchanged=True,cap=2,activeNPCs=0,proposals=2,fullSweeps=4,centres=540,supportSamples=9180,routeAccessApproved=False,productionIntegrationApplicable=False),indent=2)+'\n')
print('PASS: protected production/cap2 and experimental optimization unchanged; exact independent raw source/GPS/fractions/tags/hashes; four 135-centre/2295-support sweeps; full buffered road/water/building checks; ready chunks, endpoint/spawn snapshots, no route overlap; historical compatible model hashes; zero activation or grants.')
print(json.dumps(pairEvidence,indent=2))
