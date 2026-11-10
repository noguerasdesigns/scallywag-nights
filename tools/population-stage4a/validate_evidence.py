"""Independently validate saved current-source gameplay and matched active-count traces."""
from pathlib import Path
import json,hashlib,subprocess,math
R=Path(__file__).resolve().parents[2];D=R/'docs/validation/phase-4b-stage4a';sha=lambda p:hashlib.sha256((R/p).read_bytes()).hexdigest();sourceHash=sha('index.html');functional={}
def getrow(a,label):return next(r for r in a['rows'] if r['label']==label)
for case in ['pair','downtown','source-denied','cancel','timeout','off','legacy','transfer']:
 a=json.loads((D/'functional'/(case+'.json')).read_text());assert a['pass'] and a['sourceSHA256']==sourceHash and a['storageUnchanged'],case
 assert not a['final']['d3Registered'] and not a['final']['flags']['NPCS_ENABLED'] and not a['final']['flags']['VEHICLES_ENABLED'];assert not a['final']['scheduler']['active'] and not a['final']['roots'] and not a['final']['bodies'] and not a['final']['private']
 assert a['final']['scheduler']['cap']==3 and a['final']['scheduler']['areaLimits']=={'Brickell':2,'Downtown':1}
 if case in ['pair','downtown']:
  ids=['B1','B3'] if case=='pair' else ['D2'];admitted=getrow(a,'admitted');assert admitted['scheduler']['active']==len(ids) and admitted['scheduler']['registered']==3
  for id in ids:
   r=next(r for r in admitted['routes'] if r['id']==id);assert r['sourceVerified'] and r['visible'] and r['bodyCount']==1 and r['validation']['samples']==r['validation']['bufferedSamples']==135 and r['validation']['maxSpacing']<=.15
   if id!='B1':assert r['bounds']['ok'] and r['warmMs']>0
  if case=='pair':
   travel=getrow(a,'both-B-A-B');assert all(next(r for r in travel['routes'] if r['id']==id)['walker']['endpoints'][:3]==['B','A','B'] for id in ids)
   tests=[r for r in a['rows'] if r['label']=='approach-samples'];assert len(tests)==6
   for r in tests:assert len(r['samples'])==40 and min(s['distance'] for s in r['samples'])>=1.19 and all(s['actorCount']==1 for s in r['samples'])
   for id in ids:
    for side in ['front','side','behind']:
     held=getrow(a,id+'-'+side+'-blocked');assert next(r for r in held['routes'] if r['id']==id)['walker']['speed']<=.01
     resumed=getrow(a,id+'-'+side+'-resumed');assert next(r for r in resumed['routes'] if r['id']==id)['clip']=='walk'
  held=getrow(a,'stream-held');assert all(not r['visible'] for r in held['routes'] if r['id']in ids) and all(b['h']==0 for b in held['bodies'] if b['id']in ids)
  for lap in range(1,4):
   clean=getrow(a,'cleanup-'+str(lap));assert not clean['scheduler']['active'] and not clean['scheduler']['pendingJobs'] and not clean['roots'] and not clean['bodies'] and not clean['private']
   back=getrow(a,'return-'+str(lap));assert len(back['roots'])==len(back['bodies'])==len(ids) and {r['id'] for r in back['roots']}==set(ids) and all(r['visible'] for r in back['roots'])
 if case=='source-denied':
  r=getrow(a,'B3-source-denied-B1-live');assert r['scheduler']['active']==1 and r['roots'][0]['id']=='B1' and next(x for x in r['routes'] if x['id']=='B3')['reason'].startswith('source-hash-mismatch')
 if case in ['cancel','timeout']:
  r=getrow(a,'cancelled-unsettled' if case=='cancel' else 'timeout-unsettled-B1-live');assert r['scheduler']['pendingJobs']==r['scheduler']['reserved']==1 and r['scheduler']['admissionOwner']=='B3' and not any(x['id']=='B3' for x in r['roots'])
  if case=='timeout':assert next(x for x in r['routes'] if x['id']=='B1')['visible']
 if case in ['off','legacy']:assert not a['final']['scheduler']['enabled'] and not a['final']['scheduler']['registered'] and not a['final']['scheduler']['running']
 if case=='transfer':
  ownership=getrow(a,'shared-model-ownership');assert ownership['trackedSharedResources']>0 and ownership['disposedSharedResources']==0 and ownership['sameBaseIdentity']
  assert getrow(a,'D2-reuses-model')['scheduler']['active']==1 and getrow(a,'Brickell-return')['scheduler']['active']==2
  for label in ['Brickell-clean','Downtown-clean','final-cleanup']:
   clean=getrow(a,label);assert not clean['roots'] and not clean['bodies'] and not clean['private']
 functional[case]=True
common=[];settings={};frames=0;gpu=0;residual=0;documents=[]
for variant in ['before','after']:
 for condition,selected in [('zero',[]),('b1',['B1']),('b3',['B3']),('pair',['B1','B3']),('d2',['D2'])]:
  expected=len([id for id in selected if variant=='after' or id!='B3'])
  for rep in range(1,4):
   case=f'{variant}-{condition}-{rep}';a=json.loads((D/'performance'/(case+'.json')).read_text());assert a['pass'] and a['storageUnchanged'] and a['expectedActual']==expected,case
   assert a['before']['scheduler']['registered']==(2 if variant=='before' else 3) and a['before']['scheduler']['cap']==(2 if variant=='before' else 3)
   assert a['before']['scheduler']['active']==a['after']['scheduler']['active']==expected
   assert len(a['before']['roots'])==len(a['before']['bodies'])==expected and all(x['visible'] for x in a['before']['roots'])
   assert not a['clean']['scheduler']['active'] and not a['clean']['scheduler']['pendingJobs'] and not a['clean']['scheduler']['reserved'] and not a['clean']['roots'] and not a['clean']['bodies'] and not a['clean']['private'] and not a['clean']['d3Registered']
   q=a['before']['world'];key='Downtown' if condition=='d2' else 'Brickell';s=[q[k] for k in ['pixelRatio','effectScale','canvasPixels','chunks','floorTiles','mappedChunks']]+[a['before']['player'][k] for k in ['x','y','z']]
   settings.setdefault(key,s);assert settings[key]==s,(case,settings[key],s)
   assert a['hashes']['/__baseline/index.html' if variant=='before' else '../../index.html']==(hashlib.sha256(subprocess.check_output(['git','show','3e7c7c4:index.html'],cwd=R)).hexdigest() if variant=='before' else sourceHash)
   for path,h in a['hashes'].items():
    if not path.startswith('/') and path!='../../index.html':assert hashlib.sha256((R/'tools/population-stage4a'/path).read_bytes()).hexdigest()==h,(case,path)
   common.append({p:h for p,h in a['hashes'].items() if p in ['profiler.js','../navigation/phase1c-probe.js','../navigation/pilot-resource-probe.js','probe.js']})
   names=a['meta']['names'];N=len(names);assert a['meta']['actorOrder']==['B1','B3','D2','world'] and len(a['frames'])>100
   def v(f,k,col='inclusive',ids=range(4)):return sum(f[col][names.index(k)+i*N] for i in ids)
   for f in a['frames']:
    assert len(f['actors'])==expected and all(x['visible'] and x['body'] and 0<=x['distance']<=20.001 for x in f['actors'])
    assert v(f,'manager','calls')==v(f,'game','calls')==1 and v(f,'broad','calls')==v(f,'actor','calls')==expected
    assert v(f,'peerBodyCalls','calls')==0,'no experimental lookup transplant'
    assert v(f,'support','calls',range(3))==9*v(f,'physical','calls',range(3)),'all current and motor physical support probes retained'
    assert v(f,'dynamic','calls',range(3))==v(f,'physical','calls',range(3))
    error=abs(sum(f['exclusive'])-v(f,'raf'));residual=max(residual,error);assert error<.001,'disjoint CPU accounting'
    frames+=1;gpu+=int('gpuMs'in f and not f.get('gpuDisjoint'))
   for actor in a['beginActors']:
    end=next(x for x in a['endActors'] if x['id']==actor['id']);assert end['ticks']-actor['ticks']>=150
    positions=[next(x for x in f['actors'] if x['id']==actor['id'])['distance'] for f in a['frames']];assert max(positions)-min(positions)>1
   documents.append(dict(case=case,actual=expected,frames=len(a['frames']),GPUFrames=sum('gpuMs'in f and not f.get('gpuDisjoint') for f in a['frames'])))
assert all(x==common[0] for x in common)
(D/'validation-summary.json').write_text(json.dumps(dict(pass_=True,functional=functional,matchedFreshDocuments=30,rawFrames=frames,GPUFrames=gpu,maximumAccountingResidualMs=residual,settings=settings,documents=documents,onlyB3Activated=True,D3Registered=False),indent=2)+'\n')
print(f'PASS: eight functional cases, 30 fresh documents / {frames} frames; actual active rigs/bodies/ticks/movement; all native physical/support calls and no peer lookup; matched common inputs/quality/world/player settings; exact source hashes, cleanup, shared-model reuse and save isolation.')
