"""Analyze disjoint native gameplay frame scopes; never add nested percentiles."""
from pathlib import Path
import json,statistics,math,csv,gzip
R=Path(__file__).resolve().parents[2];D=R/'docs/validation/phase-4b-stage4a'
def stats(values):
 values=sorted(values)
 if not values:return None
 return dict(n=len(values),mean=statistics.mean(values),p50=values[int(len(values)*.5)],p95=values[min(len(values)-1,int(len(values)*.95))],p99=values[min(len(values)-1,int(len(values)*.99))],maximum=values[-1])
rows=[]
for path in sorted((D/'performance').glob('*.json')):
 a=json.loads(path.read_text());assert a['pass'],(path,a.get('error'));names=a['meta']['names'];N=len(names);f=a['frames'][1:];assert f
 def values(key,column='inclusive',owner=None):
  ids=range(4) if owner is None else [owner]
  return [sum(x[column][names.index(key)+i*N] for i in ids) for x in f]
 CPU={k:stats(values(k)) for k in ['raf','game','manager','render','submit','actor','broad','physical','support','static','dynamic','dynamicPeer','awareness','motor','animation','mixer','pose','skeleton']}
 perActor={id:{k:stats(values(k,owner=i)) for k in ['actor','broad','physical','support','dynamic','animation','motor','awareness']} for i,id in enumerate(['B1','B3','D2']) if id in [r['id'] for r in a['beginActors']]}
 # Physical already contains support/static; dynamic contains dynamicPeer. Sum only disjoint roots per actor.
 collision=[sum(x['inclusive'][names.index(k)+i*N] for k in ['broad','physical','dynamic'] for i in range(3)) for x in f]
 row=dict(case=a['caseId'],variant=a['variant'],condition=a['condition'],repeat=a['rep'],actual=a['expectedActual'],frames=len(f),frame=stats([x['interval'] for x in f if x['interval'] is not None]),CPU=CPU,perActor=perActor,collisionSupportCPU=stats(collision),GPU=stats([x['gpuMs'] for x in f if 'gpuMs'in x and not x.get('gpuDisjoint')]),slowIntervals=sum(x['interval']>25 for x in f if x['interval']is not None),overBudgetCPU=sum(x>16.7 for x in values('raf')),counts={k:stats(values(k,'calls')) for k in ['raf','game','manager','actor','broad','physical','support','staticCandidates','headroom','dynamic','dynamicPeerCandidates','motor','awareness','animation']},render={k:[min(x['render'][k] for x in f),max(x['render'][k] for x in f)] for k in ['calls','triangles','geometry','textures','programs']},heapRange=[min(x['heap'] for x in f),max(x['heap'] for x in f)],walkingFrames={id:sum(any(v['id']==id and v['speed']>.1 and v['clip']=='walk' for v in x['actors']) for x in f) for id in [r['id'] for r in a['beginActors']]},begin=a['beginActors'],end=a['endActors'],private=a['before']['private'],cleanupWorld=a['clean']['world'])
 rows.append(row)
(D/'analysis.json').write_text(json.dumps(rows,indent=2)+'\n');pairs=[]
for condition in ['zero','b1','b3','pair','d2']:
 for repeat in range(1,4):
  b=next(r for r in rows if r['case']==f'before-{condition}-{repeat}');a=next(r for r in rows if r['case']==f'after-{condition}-{repeat}')
  pairs.append(dict(condition=condition,repeat=repeat,beforeActual=b['actual'],afterActual=a['actual'],frameBefore=b['frame'],frameAfter=a['frame'],populationBefore=b['CPU']['manager'],populationAfter=a['CPU']['manager'],collisionBefore=b['collisionSupportCPU'],collisionAfter=a['collisionSupportCPU'],renderBefore=b['CPU']['render'],renderAfter=a['CPU']['render']))
(D/'pairs.json').write_text(json.dumps(pairs,indent=2)+'\n')
summary=[]
for condition in ['zero','b1','b3','pair','d2']:
 for variant in ['before','after']:
  group=[r for r in rows if r['condition']==condition and r['variant']==variant];line=dict(condition=condition,variant=variant,actual=[r['actual'] for r in group],frame=[{k:round(r['frame'][k],3) for k in ['p50','p95','p99','maximum']} for r in group],medianMeanCPU={k:round(statistics.median(r['CPU'][k]['mean'] for r in group),3) for k in ['manager','broad','physical','support','dynamic','animation','render','raf']},medianCollisionSupport=round(statistics.median(r['collisionSupportCPU']['mean'] for r in group),3),medianGPU=round(statistics.median(r['GPU']['mean'] for r in group),3),missedRefreshPercent=[round(100*r['slowIntervals']/r['frames'],2) for r in group]);summary.append(line);print(json.dumps(line))
(D/'summary.json').write_text(json.dumps(summary,indent=2)+'\n')
with gzip.open(D/'frames.csv.gz','wt',newline='')as out:
 w=csv.writer(out);w.writerow(['case','actualActors','time','intervalMs','rafCPU','populationCPU','broadCPU','physicalCPU','supportCPU','dynamicCPU','renderCPU','GPUms','heapBytes'])
 for path in sorted((D/'performance').glob('*.json')):
  a=json.loads(path.read_text());names=a['meta']['names'];N=len(names)
  for x in a['frames']:w.writerow([a['caseId'],len(x['actors']),x['t'],x['interval'],*[sum(x['inclusive'][names.index(k)+i*N] for i in range(4)) for k in ['raf','manager','broad','physical','support','dynamic','render']],x.get('gpuMs'),x.get('heap')])
