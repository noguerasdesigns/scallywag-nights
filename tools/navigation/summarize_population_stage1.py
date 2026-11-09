"""Read saved, source-matched Stage 1 observations; never drive gameplay or touch saves."""
import hashlib,json,subprocess
from pathlib import Path
R=Path(__file__).resolve().parents[2];D=R/'docs/validation/phase-4b-stage1'
def load(name):return json.loads((D/name).read_text())
def row(d,label):return next(r for r in d['rows'] if r['label']==label)
summary={}
for name in ['baseline','current']:
 d=load(name+'-live.json');assert d['completed'] and d['storageIsolated'] and d['persistentStorageUnchanged']
 expected=hashlib.sha256(subprocess.check_output(['git','show','b41b96b:index.html'],cwd=R)).hexdigest() if name=='baseline' else hashlib.sha256((R/'index.html').read_bytes()).hexdigest()
 assert d['sourceSHA256']==expected
 travel=row(d,'outbound-return-complete');assert travel['walker']['endpoints'][:3]==['B','A','B']
 motion=row(d,'motion-observations');assert motion['maxCount']==1 and motion['positionsStayedOnSegment']
 interactions=row(d,'interactions')['interactions'];checks=[]
 for i in interactions:
  samples=i['samples'];held=i['held'];assert held['actorCount']==held['bodyCount']==held['creates']==1 and held['walker']['speed']<=.01
  assert i['minDistance']>=1.19
  last=[s['position'] for s in samples[-10:]];displacement=max(p[0] for p in last)-min(p[0] for p in last);assert displacement<1e-7
  checks.append(dict(side=i['side'],minDistance=i['minDistance'],blockedLastSecondXRange=displacement))
 assert row(d,'hidden-on-missing-chunk')['root']['visible'] is False
 assert row(d,'missing-chunk-held')['reason']=='streamed-geometry-unavailable'
 assert row(d,'chunk-restored')['actorCount']==1
 for lap in range(1,4):
  assert row(d,'cleanup-'+str(lap))['actorCount']==0
  assert row(d,'revisit-'+str(lap))['actorCount']==row(d,'revisit-'+str(lap))['livePilotRoots']==1
 final=row(d,'final-cleanup');assert final['actorCount']==final['bodyCount']==final['livePilotRoots']==0 and final['creates']==final['cleans']==4
 warm=row(d,'warm-frame-times')
 keys=['p50','p95','p99','cpuP50','cpuP95','cpuP99','logicP95','animationP95','heap','geometries','textures','programs','drawCalls','triangles','owned','scheduler']
 summary[name]=dict(sourceSHA256=expected,interactions=checks,warm={k:warm.get(k) for k in keys},finalCleanup={k:final.get(k) for k in ['creates','cleans','actorCount','bodyCount','livePilotRoots','heap','geometries','textures','programs','scheduler']})
 if name=='current':
  for r in d['rows']:
   if 'actorCount' in r:assert r['actorCount']<=1 and r['bodyCount']<=1 and r['livePilotRoots']<=1 and r['scheduler']['cap']==1
  assert final['scheduler']['reserved']==final['scheduler']['pendingJobs']==0
for filename in ['current-gait.json','baseline-gait.json']:
 if not (D/filename).exists():continue
 d=load(filename);assert d['completed'] and len(d['comparisons'])==1
 c=d['comparisons'][0];assert c['completed'] and c['storageIsolated'] and c['persistentStorageUnchanged']
 assert c['sourceSHA256']==summary[c['runtime']]['sourceSHA256']
 r=row(c,'steady-walking');assert r['actorCount']==r['bodyCount']==r['livePilotRoots']==1 and r['effectScale']==1 and r['pixelRatio']==1
 assert row(c,'gait-cleanup')['actorCount']==0
 summary[filename]=dict(conditions=d['conditions'],runtime=c['runtime'],**{k:r.get(k) for k in ['p50','p95','p99','cpuP50','cpuP95','cpuP99','logicP95','animationP95','heap','geometries','textures','programs','drawCalls','triangles','scheduler']})
for name in ['default','legacy']:
 if (D/(name+'.json')).exists():
  d=load(name+'.json');assert d['completed']
  c=d['comparisons'][0];r=row(c,'disabled-frame-times');assert not r['enabled'] and r['actorCount']==r['bodyCount']==0 and r['scheduler']['registered']==0 and not r['scheduler']['running']
  assert c['storageIsolated'] and c['persistentStorageUnchanged'];summary[name]=r
(D/'summary.json').write_text(json.dumps(summary,indent=2)+'\n')
print('PASS: source-matched functional evidence, B,A,B, three awareness cases, streaming hold/resume, three cleanup cycles, cap, source hashes and save isolation. Available matched/disabled observations verified.')
