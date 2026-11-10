"""Build before/after focused QA copies with the same accepted Stage3C instrumentation."""
import pathlib,subprocess
R=pathlib.Path(__file__).resolve().parents[2];D=R/'tools/encounter-stage3d'
original=(R/'tools/encounter-profile/build.py').read_text()
for variant in ['baseline','optimized']:
 out=D/variant;out.mkdir(exist_ok=True)
 code=original.replace("out=R/'tools/encounter-profile'",f"out=R/'tools/encounter-stage3d/{variant}'")
 if variant=='baseline':
  code=code.replace("s=(R/'tools/encounter/actor-adapter.js').read_text()", "s=subprocess.check_output(['git','show','fee0d85:tools/encounter/actor-adapter.js'],cwd=R).decode()")
  code=code.replace("f=(R/'tools/encounter/fixture.js').read_text()", "f=subprocess.check_output(['git','show','fee0d85:tools/encounter/fixture.js'],cwd=R).decode()")
 else:
  code=code.replace("assert s.encode()==subprocess.check_output(['git','show','fee0d85:tools/encounter/actor-adapter.js'],cwd=R)", "pass # current adapter is independently proved equivalent by equivalence.cjs")
  code=code.replace("assert f.encode()==subprocess.check_output(['git','show','fee0d85:tools/encounter/fixture.js'],cwd=R)", "pass # exact helper-only delta checked independently")
 exec(compile(code,'stage3c-measurement-builder','exec'),{'__file__':str(R/'tools/encounter-profile/build.py')})
for file in ['actor.js','fixture.js']:
 assert (D/'baseline'/file).read_bytes()==(R/'tools/encounter-profile'/file).read_bytes(),file+' frozen baseline changed'
p=(R/'tools/encounter-profile/profiler.js').read_text()
p=p.replace("'peerEntriesMaterialized'];", "'peerEntriesMaterialized','peerSnapshots','snapshotBodies','snapshot','routeArrays'];")
a=p.index('   const old=fixture.peerBody;');b=p.index('\n   p.micro=',a)
p=p[:a]+"""   const capture=fixture.peerBodies;if(capture)fixture.peerBodies=function(id){count('peerSnapshots',id);const k=begin('snapshot',id);try{const bodies=capture.call(this,id);count('snapshotBodies',id,bodies.length);return bodies;}finally{end(k);}};
   const old=fixture.peerBody;fixture.peerBody=function(id,q,bodies){if(mode==='coarse')return old(id,q,bodies);const entries=routes.size,materializes=bodies===undefined;count('peerBodyCalls',id);count('peerEntriesMaterialized',id,materializes?entries:0);count('routeArrays',id,materializes?1:0);if((++peerCounter%128)!==0)return old(id,q,bodies);const k=begin('peerSample',id);try{return old(id,q,bodies);}finally{end(k);}};"""+p[b:]
a=p.index('   p.micro=');b=p.index('\n  },',a);p=p[:a]+"   p.micro=()=>({source:'Stage3D acceptance uses the actual game loop; no synthetic microbenchmark',routes:routes.size,solids:solids.length,rows:[]});"+p[b:]
(D/'profiler.js').write_text(p)
q=(R/'tools/encounter-profile/qa.html').read_text().replace('Stage 3C performance investigation','Stage 3D matched before/after profiling').replace("'trace-0-1',mode=caseId.startsWith('coarse')?'coarse':'detailed',kind=caseId.split('-')[1]", "'before-trace-0-1',variant=caseId.startsWith('before')?'baseline':'optimized',mode=caseId.includes('-coarse-')?'coarse':'detailed',kind=caseId.split('-')[2]")
q=q.replace("'actor.js'", "variant+'/actor.js'").replace("'fixture.js'", "variant+'/fixture.js'")
oldqueue="['trace-0-1','trace-a-1','trace-b-1','trace-2-1','trace-2-2','trace-b-2','trace-a-2','trace-0-2','trace-a-3','trace-0-3','trace-2-3','trace-b-3','coarse-2-1','coarse-2-2','coarse-2-3']"
queue=[]
for repeat,kinds,variants in [(1,['0','a','b','2'],['before','after']),(2,['2','b','a','0'],['after','before']),(3,['a','0','2','b'],['before','after'])]:
 for kind in kinds:
  for version in variants:queue.append(f'{version}-trace-{kind}-{repeat}')
for repeat in range(1,4):
 for version in (['before','after'] if repeat%2 else ['after','before']):queue.append(f'{version}-coarse-2-{repeat}')
import json
assert oldqueue in q;q=q.replace(oldqueue,json.dumps(queue,separators=(',',':')))
q=q.replace("caseId,pass,mode,actorCount:","caseId,pass,mode,variant,actorCount:")
(D/'qa.html').write_text(q)
f=(R/'tools/encounter/qa.html').read_text()
f=f.replace("'actor-adapter.js'","'../encounter/actor-adapter.js'").replace("'policy.js'","'../encounter/policy.js'").replace("'fixture.js'","'../encounter/fixture.js'").replace("'grant.json'","'../encounter/grant.json'").replace("'grant-proof.js'","'../encounter/grant-proof.js'")
a=f.index("const queue=['headon'");b=f.index(';const next=queue',a);f=f[:a]+"const queue=['headon','following','failed-retreat','stream','cancel','source-denied','cycles']"+f[b:]
f=f.replace("if(next)setTimeout(()=>location.href='?case='+next+'&auto=1&batch=1',1000);", "if(next)setTimeout(()=>location.href='?case='+next+'&auto=1&batch=1'+(params.has('profileNext')?'&profileNext=1':''),1000);else if(params.has('profileNext'))setTimeout(()=>location.href='qa.html?case=before-trace-0-1&auto=1&batch=1',1000);")
f=f.replace("location.href='?case='+next", "location.href='functional.html?case='+next")
(D/'functional.html').write_text(f)
