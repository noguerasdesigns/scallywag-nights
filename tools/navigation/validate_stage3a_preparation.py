"""Validate actor-free site evidence; never grant access or create an encounter controller."""
import sys
sys.dont_write_bytecode=True
from pathlib import Path
import json,hashlib,math,subprocess
from pyproj import Transformer
R=Path(__file__).resolve().parents[2];D=R/'docs/validation/phase-4b-stage3a'
def sha(p):return hashlib.sha256((R/p).read_bytes()).hexdigest()
c=json.loads((D/'candidate.json').read_text());e=json.loads((D/'physical.json').read_text());a=c['candidate']
assert not c['runtimeEligible'] and not c['ownerAccessApproved'] and not c['coOccupancyApproved'] and not c['fixtureImplementationApproved']
assert a['osmWayId']=='w1060147818' and a['sourceSegment']['nodeIds']==['9740300984','9740300989'] and a['sourceSegment']['index']==25
assert a['access']['category']=='public-assumption-only' and not a['ownerPolicyApproval'] and not a['runtimeEligible']
for p,h in c['sourceSHA256'].items():assert sha(p)==h,p
registry=json.loads((R/'config/pedestrian-admissions.json').read_text());assert registry['globalMaxNPCs']==2 and a['osmWayId'] not in {r['wayId'] for r in registry['records'].values()}
raw=json.loads((R/'geodata/cache/miami_osm_overpass.json').read_text());way=next(w for w in raw['elements'] if w['type']=='way' and 'w'+str(w['id'])==a['osmWayId']);i=a['sourceSegment']['index'];assert list(map(str,way['nodes'][i:i+2]))==a['sourceSegment']['nodeIds'] and way['tags']==a['tags'] and way['geometry'][i:i+2]==a['sourceSegment']['GPS']
for p,t in zip(a['routeWorldXZ'],a['sourceSegment']['clipFractions']):assert math.dist(p,[a['sourceSegment']['worldXZ'][0][k]+(a['sourceSegment']['worldXZ'][1][k]-a['sourceSegment']['worldXZ'][0][k])*t for k in [0,1]])<1e-7
assert 19.9999<=math.dist(*a['routeWorldXZ'])<=20.0001
assert e['completed'] and e['sourceSHA256']==sha('index.html') and e['storageIsolated'] and e['persistentWritesForwarded']==0 and e['actorsUnchanged']
assert e['population']['scheduler']['active']==e['population']['scheduler']['registered']==0 and not e['population']['scheduler']['running']
assert len(e['rows'])==6
summary=[]
for s in c['spawnProposals']:
 rows=[r for r in e['rows'] if r['id']==s['id']];assert len(rows)==2 and {r['profile'] for r in rows}=={'standard','buffered'}
 for r in rows:
  assert r['centreSamples']==135 and r['supportSamples']==2295 and r['spacingMetres']<=.15
  assert not any(r[k] for k in ['unsupported','bodyContacts','lowHeadroom','stepDiscontinuities','maxSweepCorrection'])
  assert all(all(ch[k] for k in ['loaded','surfacesReady','floorData','mappedColliderIndex','mappedGroup']) for ch in r['chunks'])
  assert len(r['turnarounds'])==2 and all(t['supported'] and not t['rimUnsupported'] and not t['bodyContact'] and not t['lowHeadroom'] for t in r['turnarounds'])
  assert math.dist(r['spawn']['xz'],s['worldXZ'])<1e-8 and r['spawn']['feet']==.06 and r['spawn']['dynamicClear'] and r['spawn']['player']['clear'] and not r['spawn']['approved']
  assert len(r['samples'])==135 and all(p['supported'] and not any(p[k] for k in ['rimUnsupported','contacts','headroom','correction']) for p in r['samples'])
 summary.append(dict(id=s['id'],worldXZ=s['worldXZ'],observedY=.06,sourceFraction=s['sourceFraction'],accessApproved=False,coOccupancyApproved=False))
for p in ['index.html','tools/geographic-npc-pilot.js','tools/npc-pilot-source-worker.js','config/pedestrian-admissions.json']:
 assert (R/p).read_bytes()==subprocess.check_output(['git','show','3e7c7c4:'+p],cwd=R),p
assert not subprocess.check_output(['git','diff','3e7c7c4','--','geodata','models','cc','realmap.html'],cwd=R)
html=(R/'tools/qa-stage3a-site.html').read_text();assert not any(s in html for s in ['buildRig(', 'registerNpc(', 'createGeographicPedestrian(', 'createGeographicPopulationScheduler('])
pr=Transformer.from_crs(c['crs'],'EPSG:4326',always_xy=True)
proposal=dict(status='OWNER APPROVAL REQUIRED; documentation only, not runtime admission',wayId=a['osmWayId'],nodeIds=a['sourceSegment']['nodeIds'],segmentIndex=25,sourceTags=a['tags'],sourceGPS=a['sourceSegment']['GPS'],sourceWorldXZ=a['sourceSegment']['worldXZ'],clipFractions=a['sourceSegment']['clipFractions'],routeWorldXZ=a['routeWorldXZ'],routeGPS=[dict(zip(['lon','lat'],pr.transform(x,-z))) for x,z in a['routeWorldXZ']],spawnProposals=summary,policyTemplate='PUBLIC_SIDEWALK_LOCAL_V1; proposed interpretation only',ownerDecision=None,temporaryModels=['civ_m1','civ_m2'],temporarySlots=['E_A','E_B'],proposedExperimentalCap=2,productionCapUnchanged=2,fixtureImplemented=False,performanceWithTwoActors='NOT RUN: requires approved route, co-occupancy and fixture implementation',sourceSHA256={p:sha(p) for p in ['geodata/cache/miami_osm_overpass.json','geodata/brickell/runtime.json','geodata/brickell/chunks/11_-4.json','geodata/density/11_-4.json','models/chars/civ_m1.glb','models/chars/civ_m2.glb','index.html','config/pedestrian-admissions.json']})
(D/'proposed-grant.json').write_text(json.dumps(proposal,indent=2)+'\n')
(D/'preservation.json').write_text(json.dumps(dict(protectedRuntime='3e7c7c4',indexSHA256=sha('index.html'),runtimeRegistryWorkerUnchanged=True,geographyModelsCreatorUnchanged=True,productionCap=2,registeredPilotActorsDuringInspection=0,encounterActorsCreated=0,NPCS_ENABLED=False,VEHICLES_ENABLED=False,qaSHA256={p:sha(p) for p in ['tools/qa-stage3a-site.html','tools/navigation/prepare_stage3a_encounter.py','tools/navigation/stage2-probe.js','tools/navigation/phase1c-probe.js']}),indent=2)+'\n')
print('PASS: independent exact source way/nodes/fractions; six complete standard/buffered sweeps; three spawn snapshots; no access/co-occupancy grant, encounter actors or controller; protected runtime/registry/models/geography unchanged.')
