import pathlib,json,hashlib,subprocess
R=pathlib.Path(__file__).resolve().parents[2];D=R/'docs/validation/phase-4b-stage3d'
common=[];conditions=[];frames=0;gpu=0
for version in ['before','after']:
 for mode,kinds in [('trace',['0','a','b','2']),('coarse',['2'])]:
  for kind in kinds:
   for repeat in range(1,4):
    name=f'{version}-{mode}-{kind}-{repeat}';a=json.loads((D/'performance'/(name+'.json')).read_text());assert a['pass'] and a['playerUnchanged'] and a['storageUnchanged'],name
    n={'0':0,'a':1,'b':1,'2':2}[kind];assert a['actorCount']==n and a['before']['stats']['roots']==n and a['before']['stats']['bodies']==n
    assert all(x['sourceVerified'] and x['bounds']['ok'] and x['validation']['samples']==135 and x['validation']['bufferedSamples']==135 for x in a['before']['stats']['actors'])
    assert not a['boot']['production']['scheduler']['active'] and not a['boot']['production']['scheduler']['registered']
    assert a['cleanup']['scheduler']['ended'] and a['cleanup']['roots']==a['cleanup']['bodies']==0 and a['resourcesAfter']['private']==[]
    indices={s:i for i,s in enumerate(a['profileMeta']['names'])};N=len(indices)
    def val(f,k,col='calls'):return sum(f[col][indices[k]+i*N] for i in range(3))
    for phase in a['phases']:
     assert len(phase['frames'])>50
     for f in phase['frames']:
      assert len(f['actors'])==n and all(x['visible'] and x['body'] and 0<=x['distance']<=20.001 for x in f['actors'])
      if n==2:assert abs(f['actors'][0]['distance']-f['actors'][1]['distance'])>=1.95
      if phase['name']=='moving':assert all(x['speed']>1.2 and x['clip']=='walk' for x in f['actors'])
      assert val(f,'broad')==n and val(f,'manager')==val(f,'game')==1
      assert abs(sum(f['exclusive'])-val(f,'raf','inclusive'))<.001
      if mode=='trace':
       assert val(f,'globalCandidates')==n*a['micro']['solids']
       assert val(f,'nearReturned')==14*n and val(f,'duplicateNear')==(14 if n==2 else 0)
       assert val(f,'support')==17*val(f,'physical')-8*n,'all current and buffered probes retained'
       assert val(f,'headroom')==val(f,'staticCandidates')==val(f,'narrowDistances')==14*val(f,'physical')
       assert val(f,'dynamic')==n+val(f,'peerSweep') and val(f,'dynamicPeer')==val(f,'dynamic')
       assert val(f,'peerBodyCalls')==n*(27415+n),'logical identity predicate count preserved'
       if version=='before':assert val(f,'peerSnapshots')==0 and val(f,'routeArrays')==val(f,'peerBodyCalls') and val(f,'peerEntriesMaterialized')==n*val(f,'peerBodyCalls')
       else:assert val(f,'peerSnapshots')==n and val(f,'snapshotBodies')==n*(n-1) and val(f,'routeArrays')==val(f,'peerEntriesMaterialized')==0
      assert 'gpuMs'in f and not f.get('gpuDisjoint');gpu+=1;frames+=1
    move=a['phases'][1];assert all(x['ticks']-b['ticks']>=55 and x['distance']-b['distance']>3 for b,x in zip(move['begin'],move['end']))
    common.append({p:h for p,h in a['hashes'].items() if not p.startswith(('baseline/','optimized/'))})
    for p,h in a['hashes'].items():assert hashlib.sha256((R/'tools/encounter-stage3d'/p).read_bytes()).hexdigest()==h,p
    q=a['before']['resources'];conditions.append([q[k] for k in ['pixelRatio','effectScale','canvasPixels','chunks','mappedChunks','floorTiles']]+[a['boot']['environment'][k] for k in ['camera','fov','hour','weather']]+[a['boot']['player']])
assert all(x==common[0] for x in common) and all(x==conditions[0] for x in conditions)
for name in ['headon','following','failed-retreat','stream','source-denied','cancel','cycles']:
 a=json.loads((D/'functional'/(name+'.json')).read_text());assert a['pass'] and a['storageUnchanged'] and a['playerUnchanged'],name
 if 'observations'in a:
  for row in a['observations']:
   assert row['roots']<=2 and row['bodies']<=2
   x,y=row['actors'];assert sum((x['position'][k]-y['position'][k])**2 for k in [0,2])>=1.95**2
 if name=='cycles':assert len(a['cycles'])==3 and all(not r['privateAfter'] and r['clean']['roots']==r['clean']['bodies']==0 for r in a['cycles'])
 if name=='cancel':assert a['cancellationBefore']['scheduler']['pendingJobs']==1 and not a['stats']['scheduler']['pendingJobs']
 if name=='source-denied':assert all(not r['actorCount'] for r in a['stats']['actors'])
subprocess.run(['node','tools/encounter-stage3d/equivalence.cjs'],cwd=R,check=True)
(D/'validation-summary.json').write_text(json.dumps({'pass':True,'matchedDetailedDocuments':24,'matchedCoarseDocuments':6,'functionalCases':7,'frames':frames,'validGPUFrames':gpu,'settings':conditions[0],'commonInputs':common[0],'production':'3e7c7c4','baseline':'fee0d85','onlyCandidate1':True},indent=2)+'\n')
print(f'PASS 24 detailed + 6 lower-detail fresh documents; {frames} frames; exact probe/headroom/dynamic/identity counts; full source admission, active rigs, matched conditions, 7 functional cases, cleanup and unchanged saves.')
