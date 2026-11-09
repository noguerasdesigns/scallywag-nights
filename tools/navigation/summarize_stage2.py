"""Validate saved opt-in two-route evidence, without driving gameplay or touching saves."""
from pathlib import Path
import json,hashlib
R=Path(__file__).resolve().parents[2];D=R/'docs/validation/phase-4b-stage2';expected=hashlib.sha256((R/'index.html').read_bytes()).hexdigest()
def load(p):return json.loads((D/p).read_text())
def row(d,label):return next(r for r in d['rows'] if r['label']==label)
summary=dict(sourceSHA256=expected)
for id in ['B1','D2']:
 d=load(id.lower()+'-live.json');assert d['completed'] and d['sourceSHA256']==expected and d['storageIsolated'] and d['persistentStorageUnchanged']
 travel=row(d,'outbound-return-complete');assert travel['walker']['endpoints'][:3]==['B','A','B'];assert travel['sourceVerified'] and travel['validation']['samples']==travel['validation']['bufferedSamples']==135
 motion=row(d,'motion-observations');assert motion['maxCount']==1 and motion['positionsStayedOnSegment']
 interactions=[]
 for item in row(d,'interactions')['interactions']:
  held=item['held'];assert held['actorCount']==held['bodyCount']==held['creates']==1 and held['walker']['speed']<=.01 and item['minDistance']>=1.19
  last=[p['position'] for p in item['samples'][-10:]];delta=max(p[0] for p in last)-min(p[0] for p in last)+max(p[2] for p in last)-min(p[2] for p in last);assert delta<1e-7
  interactions.append(dict(side=item['side'],minimumSeparation=item['minDistance'],blockedPositionRange=delta))
 assert row(d,'hidden-on-missing-chunk')['root']['visible'] is False
 assert row(d,'chunk-restored')['actorCount']==1
 for lap in range(1,4):assert row(d,'cleanup-'+str(lap))['actorCount']==0 and row(d,'revisit-'+str(lap))['actorCount']==1
 final=row(d,'final-cleanup');assert final['actorCount']==final['bodyCount']==final['livePilotRoots']==0 and final['creates']==final['cleans']==4 and final['scheduler']['pendingJobs']==final['scheduler']['reserved']==0
 for r in d['rows']:
  if 'actorCount' in r:assert r['actorCount']<=1 and r['scheduler']['cap']==2 and r['scheduler']['reserved']<=1
  if r.get('visibleBounds'):assert r['visibleBounds']['ok']
 if id=='D2':assert row(d,'first-spawn')['bounds']['ok'] and row(d,'first-spawn')['warmMs']>0
 summary[id]=dict(interactions=interactions,warm=row(d,'warm-frame-times'),finalCleanup=final,firstSpawn=row(d,'first-spawn'))
if (D/'lifecycle.json').exists():
 d=load('lifecycle.json');assert d['completed'] and d['sourceSHA256']==expected and d['storageIsolated'] and d['persistentStorageUnchanged']
 for id in ['B1','D2']:
  for lap in range(1,4):
   clean=row(d,id+'-cancel-settled-'+str(lap));assert clean['roots']==clean['bodyRecords']==clean['scheduler']['pendingJobs']==0
   held=row(d,id+'-stream-held-'+str(lap));assert held['liveBodies']==0 and not next(r for r in held['routes'] if r['id']==id)['visible']
   resumed=row(d,id+'-stream-resume-'+str(lap));assert resumed['liveBodies']==1 and next(r for r in resumed['routes'] if r['id']==id)['visible']
  clean=row(d,id+'-cleanup');assert clean['roots']==clean['bodyRecords']==0
 summary['lifecycle']=dict(rows=d['rows'])
for n in ['0','1','2']:
 if not (D/('performance-'+n+'.json')).exists():continue
 d=load('performance-'+n+'.json');c=d['comparisons'][0];assert d['completed'] and c['sourceSHA256']==expected and c['storageIsolated'] and c['persistentStorageUnchanged']
 r=row(c,'disabled-frame-times' if n=='0' else 'steady-walking');assert r['population']['scheduler']['registered']==int(n) and r['population']['scheduler']['active']==(0 if n=='0' else 1);assert r['effectScale']==1 and r['pixelRatio']==1 and r['weather']=='rain' and r['hour']==13
 summary['performance-'+n]={k:v for k,v in r.items() if k not in ['samples']}
if (D/'legacy.json').exists():
 d=load('legacy.json');c=d['comparisons'][0];r=row(c,'disabled-frame-times');assert not r['enabled'] and r['population']['scheduler']['registered']==0 and r['population']['scheduler']['active']==0 and c['persistentStorageUnchanged'];summary['legacy']=r
(D/'summary.json').write_text(json.dumps(summary,indent=2)+'\n');print('PASS: source-matched B1/D2 independent admissions, B,A,B, player yielding, visible bounds, three cleanup cycles and save isolation. Available repeated lifecycle and matched slot-count evidence verified; no live proximity claim.')
