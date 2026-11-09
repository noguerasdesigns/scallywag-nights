"""Summarize saved QA observations; lower-toe velocity is a cadence diagnostic, not a foot-contact sensor."""
import json,math,statistics,hashlib
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2];OUT=ROOT/'docs/validation/phase-4a-refinement'
def drift(name):
 d=json.loads((OUT/name).read_text());r=next(r for r in d['rows'] if r['label']=='steady-walking');rows=[]
 for a,b in zip(r['samples'],r['samples'][1:]):
  dt=(b['t']-a['t'])/1000
  if not 0<dt<.08:continue
  pa,pb=a['stats']['visualPosition'],b['stats']['visualPosition'];dx=pb[0]-pa[0];dz=pb[2]-pa[2];distance=math.hypot(dx,dz)
  if distance/dt<.7:continue
  n=min(b['feet'],key=lambda n:b['feet'][n][1]);p,q=a['feet'][n],b['feet'][n]
  if abs(q[1]-p[1])/dt>.05:continue
  rows.append(((q[0]-p[0])*dx+(q[2]-p[2])*dz)/(distance*dt))
 return dict(samples=len(rows),medianAlongRouteToeVelocityMetresPerSecond=statistics.median(rows),medianAbsoluteAlongRouteToeVelocity=statistics.median(abs(v) for v in rows),strideScale=r.get('strideScale'),sourceSHA256=d['sourceSHA256'])
def build():
 live=json.loads((OUT/'live.json').read_text());gait=json.loads((OUT/'gait.json').read_text());assert live['completed'] and gait['completed'];assert live['persistentStorageUnchanged'] and gait['persistentStorageUnchanged']
 current=hashlib.sha256((ROOT/'index.html').read_bytes()).hexdigest();assert live['sourceSHA256']==gait['sourceSHA256']==current,'final evidence must match frozen runtime'
 interactions=next(r for r in live['rows'] if r['label']=='interactions')['interactions'];cases=[]
 for case in interactions:
  samples=case['samples'];held=case['held'];assert case['minDistance']>=1.2 and held['creates']==1 and held['actorCount']==1 and held['walker']['speed']==0
  stationary=max(q['position'][0] for q in samples[-10:])-min(q['position'][0] for q in samples[-10:]);assert stationary<1e-9
  cases.append(dict(direction=case['side'],minimumSeparation=case['minDistance'],stationaryRangeLastSecond=stationary,actorCount=held['actorCount'],creates=held['creates']))
 route=next(r for r in live['rows'] if r['label']=='outbound-return-complete');end=next(r for r in live['rows'] if r['label']=='final-cleanup');assert route['walker']['endpoints'][:3]==['B','A','B'];assert end['cleans']==4 and end['actorCount']==end['bodyCount']==0
 return dict(sourceSHA256=current,interactions=cases,endpoints=route['walker']['endpoints'],creates=end['creates'],cleans=end['cleans'],persistentStorageUnchanged=True,toeDiagnosticBefore=drift('gait-before-stride.json'),toeDiagnosticAfter=drift('gait.json'),performance=next({k:r.get(k) for k in ['p50','p95','p99','cpuP50','cpuP95','cpuP99','logicP95','animationP95','heap','geometries','textures','programs','pixelRatio','effectScale']} for r in live['rows'] if r['label']=='warm-frame-times'))
if __name__=='__main__':print(json.dumps(build(),indent=2))
