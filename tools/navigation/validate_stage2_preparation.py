"""Validate saved preparation evidence. Does not activate actors, edit admissions or access saves."""
import sys
sys.dont_write_bytecode=True
import json,hashlib,math,subprocess
from pathlib import Path
from pyproj import Transformer
from shapely.geometry import LineString,shape
R=Path(__file__).resolve().parents[2];D=R/'docs/validation/phase-4b-stage2-preparation'
def sha(p):return hashlib.sha256((R/p).read_bytes()).hexdigest()
c=json.loads((D/'candidates.json').read_text());e=json.loads((D/'physical-and-model.json').read_text());route=c['records'][0]
for p,h in c['sourceSHA256'].items():assert sha(p)==h,p
assert e['completed'] and e['storageIsolated'] and e['persistentWritesForwarded']==0 and e['actorsUnchanged']
assert e['sourceSHA256']==sha('index.html') and e['npcPilotStats']['actorCount']==0 and not e['npcPilotStats']['enabled']
assert route['osmWayId']=='w1119021874' and route['sourceSegment']['nodeIds']==['10234099499','10234099500']
assert not route['ownerPolicyApproval'] and not route['runtimeEligible']
raw=json.loads((R/'geodata/cache/miami_osm_overpass.json').read_text());way=next(w for w in raw['elements'] if w['type']=='way' and 'w'+str(w['id'])==route['osmWayId']);i=route['sourceSegment']['index']
assert list(map(str,way['nodes'][i:i+2]))==route['sourceSegment']['nodeIds'] and way['tags']==route['tags'] and way['geometry'][i:i+2]==route['sourceSegment']['GPS']
for p,t in zip(route['routeWorldXZ'],route['sourceSegment']['clipFractions']):
 a,b=route['sourceSegment']['worldXZ'];assert math.dist(p,[a[k]+(b[k]-a[k])*t for k in [0,1]])<1e-8
assert 15<=math.dist(*route['routeWorldXZ'])<=20.000001
assert all(r['osmWayId'] not in ['w1077290135','w1060155524'] for r in c['records'])
physical=next(r for r in e['rows'] if r['id']==route['id'])
for key in ['standard','buffered']:
 p=physical[key];assert p['centreSamples']==135 and p['spacingMetres']<=.15 and p['supportSamples']==2295
 assert not any(p[k] for k in ['unsupported','bodyContacts','lowHeadroom','stepDiscontinuities','maxSweepCorrection'])
 assert all(all(q[k] for k in ['loaded','surfacesReady','floorData','mappedColliderIndex','mappedGroup']) for q in p['chunks'])
 assert p['spawn']['supported'] and p['spawn']['dynamicClear'] and p['spawn']['player']['clear'] and not p['spawn']['approved']
 assert len(p['samples'])==135 and all(v['supported'] and not any(v[k] for k in ['rimUnsupported','contacts','headroom','correction']) for v in p['samples'])
m=e['model'];assert m['report']['ok'] and not m['report']['missing'] and m['actorRegistriesUnchanged'] and not m['attachedToScene']
assert [r['clips'] for r in m['rows']]==[['idle'],['walk'],['idle']]
for r in m['rows']:
 assert r['finite'];mn,mx=r['skinnedBounds']['min'],r['skinnedBounds']['max'];assert max(abs(mn[0]),abs(mx[0]))**2+max(abs(mn[2]),abs(mx[2]))**2<.955**2 and mx[1]<1.85
assert subprocess.check_output(['git','show','e7b30ce:index.html'],cwd=R)==(R/'index.html').read_bytes()
assert not subprocess.check_output(['git','diff','e7b30ce','--','geodata','models','cc','config','realmap.html','tools/geographic-npc-pilot.js','tools/npc-pilot-source-worker.js'],cwd=R)
pr=Transformer.from_crs(c['crs'],'EPSG:4326',always_xy=True)
proposal={**route,'status':'PROPOSED SEGMENT ONLY; separate owner access approval and Stage 2 implementation approval REQUIRED','policyTemplate':'PUBLIC_SIDEWALK_LOCAL_V1','ownerDecision':None,'castProposal':'civ_m2','supportYObserved':physical['standard']['spawn']['feet'],'maxRouteNPCsProposed':1,'globalCapTwoApproval':False,'connectorApproval':False,'routeGPS':[dict(zip(['lon','lat'],pr.transform(x,-z))) for x,z in route['routeWorldXZ']],'spawnGPS':dict(zip(['lon','lat'],pr.transform(route['proposedSpawnXZ'][0],-route['proposedSpawnXZ'][1]))),'sourceHashes':{p:sha(p) for p in ['geodata/cache/miami_osm_overpass.json','geodata/brickell/runtime.json','geodata/brickell/chunks/11_-3.json','geodata/density/11_-3.json','models/chars/civ_m2.glb','index.html','config/pedestrian-admissions.json']}}
(D/'proposed-segment.json').write_text(json.dumps(proposal,indent=2)+'\n')
provenance=dict(runtimeCheckpoint='e7b30ce',runtimeUnchanged=True,sourceIndexSHA256=sha('index.html'),QAsha256={p:sha(p) for p in ['tools/qa-stage2-preparation.html','tools/navigation/stage2-probe.js','tools/navigation/stage2-model-probe.js','tools/navigation/prepare_stage2_candidates.py']},existingBrickellAdmissionUnchanged=True)
(D/'provenance.json').write_text(json.dumps(provenance,indent=2)+'\n')
print('PASS: exact raw way/node/tag/interpolation identity; independent 20m route; standard/buffered 135-point support/collision/headroom sweeps; readiness/spawn snapshots; detached clip compatibility; source hashes and protected runtime unchanged. No approval or activation.')
