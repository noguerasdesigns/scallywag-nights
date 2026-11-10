"""Per-frame unions and paired cadence analysis; never adds nested percentiles."""
import json,pathlib,statistics,hashlib
R=pathlib.Path(__file__).resolve().parents[2];D=R/'docs/validation/phase-4b-stage3c'
def percentile(v,p):
 v=sorted(v);return v[min(len(v)-1,int(len(v)*p))] if v else None
def stats(v):return {'n':len(v),'mean':statistics.mean(v) if v else None,'p50':percentile(v,.5),'p95':percentile(v,.95),'p99':percentile(v,.99),'max':max(v) if v else None}
def analyze(a):
 names=a['profileMeta']['names'];N=len(names);ix={n:i for i,n in enumerate(names)}
 def value(f,key,column='inclusive',actor=None):return sum(f[column][ix[key]+i*N] for i in ([actor] if actor is not None else range(3)))
 output=[]
 for p in a['phases']:
  allframes=p['frames'];f=[r for r in allframes if r['interval'] is not None and value(r,'manager','calls')==1 and value(r,'game','calls')==1]
  metrics={k:stats([value(r,k) for r in f]) for k in ['raf','game','render','submit','manager','actor','broad','physical','static','headroom','dynamic','dynamicPeer','support','awareness','motor','peerSweep','animation','mixer','pose','skeleton','peerSample','compile','texture','buffer']}
  # Root collision scopes are disjoint; physical includes its support/static/headroom children.
  collision=[sum(value(r,k) for k in ['broad','physical','dynamic','peerSweep','awareness']) for r in f]
  collisionActors={id:stats([sum(value(r,k,actor=i) for k in ['broad','physical','dynamic','peerSweep','awareness']) for r in f]) for i,id in enumerate(['E_A','E_B'])}
  perActor={id:{k:stats([value(r,k,actor=i) for r in f]) for k in ['actor','broad','physical','dynamic','support','animation','pose','mixer','skeleton']} for i,id in enumerate(['E_A','E_B'])}
  counts={k:stats([value(r,k,'calls') for r in f]) for k in names if k not in ['peerSample']}
  timing={k:stats([r[k] for r in f if k in r]) for k in ['interval','firstCallbackDelay','recorderMs','gpuMs']}
  cadence=[]
  for ticks in [0,1,2]:
   pairs=[(r,nxt) for r,nxt in zip(f,f[1:]) if value(r,'motor','calls')==ticks]
   cadence.append({'motorCalls':ticks,'frames':len(pairs),'workCPU':stats([value(r,'raf') for r,n in pairs]),'nextSlowCount':sum(n['interval']>25 for r,n in pairs),'nextSlowRate':sum(n['interval']>25 for r,n in pairs)/len(pairs) if pairs else None})
  pairs=list(zip(f,f[1:]));slowPairs=[(r,n) for r,n in pairs if n['interval']>25]
  over=[(r,n) for r,n in pairs if value(r,'raf')>16.7];under=[(r,n) for r,n in pairs if value(r,'raf')<=16.7]
  output.append({'phase':p['name'],'frames':len(f),'rawFrames':len(allframes),'frameTiming':timing,'CPU':metrics,'perActorCPU':perActor,'callCountsPerFrame':counts,'collisionCPUPerFrame':stats(collision),'collisionByActor':collisionActors,'staticNarrowExclusive':stats([value(r,'static','exclusive') for r in f]),'managerExclusive':stats([value(r,'manager','exclusive') for r in f]),'gameOutsideRender':stats([value(r,'game','exclusive') for r in f]),'CPUOverBudgetFrames':len(over),'slowIntervals':sum(r['interval']>25 for r in f),'cadence':cadence,'nextSlowGivenOverBudget':sum(n['interval']>25 for r,n in over)/len(over) if over else None,'nextSlowGivenUnderBudget':sum(n['interval']>25 for r,n in under)/len(under) if under else None,'precedingSlowCPU':stats([value(r,'raf') for r,n in slowPairs]),'heapDropOverMiB':sum((r.get('heapDelta') or 0)<-1024**2 for r in f),'heapRange':[min(r['heap'] for r in f),max(r['heap'] for r in f)],'GPUDisjointCount':sum(bool(r.get('gpuDisjoint')) for r in f),'renderRanges':{k:[min(r['render'][k] for r in f),max(r['render'][k] for r in f)] for k in ['calls','triangles','geometry','textures','programs']},'allVisible':all(len(r['actors'])==a['actorCount'] and all(x['visible'] and x['body'] for x in r['actors']) for r in f),'minPeerDistance':min((abs(r['actors'][0]['distance']-r['actors'][1]['distance']) for r in f if len(r['actors'])==2),default=None)})
 if a['mode']=='coarse':
  measured={'raf','game','render','submit','manager','actor','broad','animation'}
  for row in output:
   row['detailMetricsAvailable']=False
   row['CPU']={k:v if k in measured else None for k,v in row['CPU'].items()}
   row['callCountsPerFrame']={k:v if k in measured else None for k,v in row['callCountsPerFrame'].items()}
   for actor in row['perActorCPU'].values():
    for k in actor:
     if k not in measured:actor[k]=None
   for k in ['collisionCPUPerFrame','collisionByActor','staticNarrowExclusive','cadence','minPeerDistance']:row[k]=None
 else:
  for row in output:row['detailMetricsAvailable']=True
 return {'case':a['caseId'],'mode':a['mode'],'actorCount':a['actorCount'],'phases':output,'micro':a['micro']}
if __name__=='__main__':
 rows=[]
 for p in sorted(D.glob('*.json')):
  if not p.name.startswith(('trace-','coarse-')):continue
  a=json.loads(p.read_text());
  if not a['pass']:print('HELD',p.name,a.get('error'));continue
  rows.append(analyze(a))
 (D/'analysis.json').write_text(json.dumps(rows,indent=2)+'\n')
 for a in rows:
  p=next(p for p in a['phases'] if p['phase']=='moving');print(a['case'],'dt95',round(p['frameTiming']['interval']['p95'],2),'workMean',round(p['CPU']['raf']['mean'],2),'broadMean',round(p['CPU']['broad']['mean'],2),'GPUmean',round(p['frameTiming']['gpuMs']['mean'] or 0,2),'calls',(p['callCountsPerFrame']['peerBodyCalls'] or {}).get('mean'))
