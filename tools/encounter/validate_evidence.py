"""Independent saved-evidence checks. Does not launch actors or modify the game."""
import hashlib,json,pathlib,statistics
ROOT=pathlib.Path(__file__).resolve().parents[2];D=ROOT/'docs/validation/phase-4b-stage3b'
load=lambda name:json.loads((D/(name+'.json')).read_text())
rows=[];hashes=[];conditions=[]
for count in range(3):
 for repeat in range(1,4):
  a=load(f'perf-{count}-{repeat}');assert a['pass'] and a['storageUnchanged'] and a['playerUnchanged'];assert a['documentCapDenied']
  for side in ['begin','end']:
   s=a[side];assert s['roots']==s['bodies']==s['scheduler']['active']==count;assert s['scheduler']['pendingJobs']==0
   assert all(r['visible'] and r['bodyCount']==1 and r['sourceVerified'] and r['bounds']['ok'] for r in s['actors'])
  assert len(a['liveTrace'])==a['frames']['samples']>60
  for frame in a['liveTrace']:
   assert len(frame)==count and all(r['visible'] and r['body'] and r['speed']>1.2 and r['clip']=='walk' for r in frame)
  for b,e in zip(a['begin']['actors'],a['end']['actors']):assert e['ticks']-b['ticks']>=55 and e['walker']['distance']-b['walker']['distance']>3
  assert a['cleanup']['roots']==a['cleanup']['bodies']==a['cleanup']['scheduler']['active']==0 and a['resourceAfter']['private']==[]
  hashes.append(a['conditions']['harnessSHA256']);q=a['conditions']['resourceBefore'];conditions.append([q[k] for k in ['pixelRatio','effectScale','canvasPixels','chunks','mappedChunks','floorTiles']])
  for r in a['render']:assert r['DPR']==1 and r['effectScale']==1
  rows.append({'case':a['caseId'],'frames':a['frames'],'drawCalls':statistics.median(r['calls'] for r in a['render']),'triangles':statistics.median(r['triangles'] for r in a['render']),'actorCPU95':{r['id']:r['cpuP95'] for r in a['end']['actors']},'actorAnimation95':{r['id']:r['animationP95'] for r in a['end']['actors']},'schedulerRollingOverhead95':a['end']['scheduler']['overheadP95'],'heapBefore':q['heapUsedBytes'],'heapAfter':a['resourceAfter']['heapUsedBytes']})
assert all(h==hashes[0] for h in hashes), 'unmatched harness inputs'
assert all(c==conditions[0] for c in conditions), 'unmatched graphics/chunk conditions'
for p,h in hashes[0].items():assert hashlib.sha256((ROOT/'tools/encounter'/p).read_bytes()).hexdigest()==h,p
functional={}
for name in ['headon','following','failed-retreat','stream','cancel','source-denied','cycles']:
 a=load(name);assert a['pass'] and a['storageUnchanged'] and a['playerUnchanged'];functional[name]='PASS'
 if 'observations' in a:
  assert all(s['roots']<=2 and s['bodies']<=2 for s in a['observations'])
  for s in a['observations']:
   r=s['actors'];assert all(0<=x['walker']['distance']<=20.001 for x in r)
   assert sum((r[0]['position'][k]-r[1]['position'][k])**2 for k in [0,2])>=1.95**2
 if name=='cycles':assert len(a['cycles'])==3 and all(x['live']['roots']==2 and not x['clean']['roots'] and not x['clean']['bodies'] and x['privateAfter']==[] for x in a['cycles'])
 if name=='source-denied':assert all(not r['actorCount'] for r in a['stats']['actors']);assert any('source-hash-mismatch' in (r['reason'] or '') for r in a['stats']['actors'])
manual=load('manual-teardown');assert manual['pass'] and manual['teardown']['scheduler']['ended'] and not manual['teardown']['roots'] and not manual['teardown']['bodies']
assert all(a['owned'] is None and a['actorCount']==0 and a['bodyCount']==0 for a in manual['teardown']['actors'])
cancel=load('cancel');assert cancel['documentCapDenied'] and cancel['cancellationBefore']['scheduler']['pendingJobs']==1 and cancel['stats']['scheduler']['pendingJobs']==0
assert any(e['type']=='retreat-denied' for e in load('failed-retreat')['final']['events'])
assert sum(e['type']=='retreat-admitted' for e in load('headon')['final']['events'])==2
assert len([line for line in (D/'geographic.log').read_text().splitlines() if line.startswith('PASS ')])==23
protected=json.loads((D/'protected-system-tests.json').read_text());assert len(protected)==10 and all(r['exitCode']==0 for r in protected)
summary={'status':'scoped encounter evidence passes; performance acceptance remains held','functional':functional,'matchedConditions':conditions[0],'rows':rows,'geographicChecks':23,'protectedTests':10,'productionRuntime':'3e7c7c4','gpu':'not measured','gc':'not exposed'}
(D/'summary.json').write_text(json.dumps(summary,indent=2)+'\n');print('PASS: seven encounter cases, nine fresh matched documents, every timed frame has exact requested live walking actor count; cleanup, source hashes, 23 geographic and 10 protected checks')
