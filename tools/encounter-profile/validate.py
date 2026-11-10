import pathlib,json,hashlib,subprocess,sys
R=pathlib.Path(__file__).resolve().parents[2];D=R/'docs/validation/phase-4b-stage3c'
inputs=[];conditions=[];countframes=0;gpu=0
for prefix,kinds in [('trace',['0','a','b','2']),('coarse',['2'])]:
 for kind in kinds:
  for run in range(1,4):
   name=f'{prefix}-{kind}-{run}';a=json.loads((D/(name+'.json')).read_text());assert a['pass'] and a['playerUnchanged'] and a['storageUnchanged'];count={'0':0,'a':1,'b':1,'2':2}[kind]
   assert a['actorCount']==count and a['before']['stats']['roots']==count and a['before']['stats']['bodies']==count
   assert all(r['sourceVerified'] and r['bounds']['ok'] and r['validation']['samples']==135 and r['validation']['bufferedSamples']==135 for r in a['before']['stats']['actors'])
   assert a['boot']['production']['scheduler']['registered']==0 and a['boot']['production']['scheduler']['active']==0
   assert a['cleanup']['scheduler']['ended'] and a['cleanup']['roots']==0 and a['cleanup']['bodies']==0 and a['resourcesAfter']['private']==[]
   assert len(a['phases'])==4
   names=a['profileMeta']['names'];N=len(names);ix={n:i for i,n in enumerate(names)}
   val=lambda f,n,c='inclusive':sum(f[c][ix[n]+i*N] for i in range(3))
   for phase in a['phases']:
    assert len(phase['frames'])>50
    for f in phase['frames']:
     assert len(f['actors'])==count and all(x['visible'] and x['body'] and 0<=x['distance']<=20.001 for x in f['actors'])
     if phase['name']=='moving':assert all(x['speed']>1.2 and x['clip']=='walk' for x in f['actors'])
     if len(f['actors'])==2:assert abs(f['actors'][0]['distance']-f['actors'][1]['distance'])>=1.95
     assert val(f,'manager','calls')==1 and val(f,'game','calls')==1 and val(f,'broad','calls')==count
     assert abs(sum(f['exclusive'])-val(f,'raf'))<.001,'nested CPU accounting failed'
     if prefix=='trace':
      assert val(f,'globalCandidates','calls')==count*a['micro']['solids']
      assert val(f,'physical','calls')>=count and val(f,'support','calls')>=9*count
     if 'gpuMs'in f:gpu+=1;assert not f.get('gpuDisjoint')
     countframes+=1
   mov=a['phases'][1];assert all(e['ticks']-b['ticks']>=55 and e['distance']-b['distance']>3 for b,e in zip(mov['begin'],mov['end']))
   q=a['before']['resources'];conditions.append([q[k] for k in ['pixelRatio','effectScale','canvasPixels','chunks','mappedChunks','floorTiles']]+[a['boot']['environment'][k] for k in ['camera','fov','hour','weather']]+[a['boot']['player']]);inputs.append(a['hashes'])
assert all(x==inputs[0] for x in inputs),'instrumented imports differ'
assert all(x==conditions[0] for x in conditions),'graphics/world conditions differ'
runtime=json.loads((R/'geodata/brickell/runtime.json').read_text());grant=json.loads((R/'tools/encounter/grant.json').read_text());player=conditions[0][-1]
points={'bootTower':[runtime['tower']['x'],runtime['tower']['z']],'player':[player[0],player[2]],'site':[2827.699,-766.377],**{x['id']:x['worldXZ'] for x in grant['spawnProposals']}}
assert abs(points['bootTower'][0]-player[0]-3)<1e-7 and abs(player[2]-points['bootTower'][1]-17)<1e-7
def near(file,p):
 x,z=map(int,file.removesuffix('.json').split('_'));return abs(x*250+125-p[0])<650 and abs(z*250+125-p[1])<650
sets={name:sorted(x['file'] for x in runtime['chunks'] if near(x['file'],point)) for name,point in points.items()}
assert sets['bootTower']==sets['player'] and all(sets[k]==sets['site'] for k in ['encounter-s3','encounter-s9','encounter-s17'])
cohort=sorted(set(sets['player'])|set(sets['site']));assert len(cohort)==conditions[0][3]==conditions[0][5]==35
(D/'chunk-cohort-proof.json').write_text(json.dumps({'method':'unchanged geographicNearCell centre predicate radius650; site load retains initial player/tower cells within900','points':points,'sets':sets,'expectedUnion':cohort,'expectedCount':35,'runtimeSHA256':hashlib.sha256((R/'geodata/brickell/runtime.json').read_bytes()).hexdigest(),'limitation':'deterministic source/input reconstruction and matching live counts; live keys/events not separately serialized'},indent=2)+'\n')
assert sum(line.startswith('PASS ') for line in (D/'geographic.log').read_text().splitlines())==23
protected=json.loads((D/'protected-system-tests.json').read_text());assert len(protected)==10 and all(x['exitCode']==0 for x in protected)
for path,h in inputs[0].items():assert hashlib.sha256((R/'tools/encounter-profile'/path).read_bytes()).hexdigest()==h,path
subprocess.run(['node','tools/encounter-profile/test.cjs'],cwd=R,check=True)
print(f'PASS: 12 detailed fresh documents + 3 lower-detail controls; {countframes} complete frames, {gpu} valid GPU samples; exact active counts, native walking, route/support admission, nested attribution, unchanged inputs/settings, cleanup and saves.')
(D/'validation-summary.json').write_text(json.dumps({'detailedDocuments':12,'controls':3,'frames':countframes,'GPUFrames':gpu,'matchedConditions':conditions[0],'inputHashes':inputs[0],'production':'3e7c7c4','acceptedFixture':'fee0d85','optimizationImplemented':False},indent=2)+'\n')
