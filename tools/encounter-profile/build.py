"""Instrumentation-only derived sources; accepted Stage3B sources are never overwritten."""
import pathlib,hashlib,json,subprocess
R=pathlib.Path(__file__).resolve().parents[2];out=R/'tools/encounter-profile'
s=(R/'tools/encounter/actor-adapter.js').read_text()
assert s.encode()==subprocess.check_output(['git','show','fee0d85:tools/encounter/actor-adapter.js'],cwd=R)
changes=[]
def patch(a,b):
 global s
 assert s.count(a)==1,(a,s.count(a));s=s.replace(a,b);changes.append({'before':a,'after':b})
def wrap(name,nextname,metric):
 global s
 start=s.index(' function '+name+'(');end=s.index('\n '+nextname,start);t=s[start:end];a=t.index('{');b=t.rfind('}')
 original=t
 t=t[:a+1]+f"const __scope=P3.begin('{metric}',spec.id);try{{"+t[a+1:b]+"}finally{P3.end(__scope);}"+t[b:];changes.append({'before':original,'after':t,'kind':'timing-wrapper'});s=s[:start]+t+s[end:]
wrap('boxes','function physical','broad')
wrap('physical','function dynamic','physical')
wrap('dynamic','async function verifySources','dynamic')
wrap('updateActor','function stats','actor')
patch('for(const q of solids)add(q);', "for(const q of solids){P3.count('globalCandidates',spec.id);add(q);}")
patch('add(q);return out;}', 'add(q);P3.near(spec.id,out);return out;}')
patch('const staticStart=performance.now();try{for(const q of nearby){if(q.h<=y+STEP||(q.y0??0)>=y+1.85)continue;', "const staticStart=performance.now(),__static=P3.begin('static',spec.id);try{for(const q of nearby){P3.count('staticCandidates',spec.id);const __head=P3.begin('headroom',spec.id);let __skip;try{__skip=q.h<=y+STEP||(q.y0??0)>=y+1.85;}finally{P3.end(__head);}if(__skip)continue;P3.count('narrowDistances',spec.id);")
patch("}finally{spec.fixture.cost(spec.id,'static',performance.now()-staticStart); }", "}finally{P3.end(__static);spec.fixture.cost(spec.id,'static',performance.now()-staticStart); }")
patch("for(const peer of peers())if(peer.id!==spec.id&&Math.abs(peer.y-y)<2.5&&Math.hypot(peer.x-p[0],peer.z-p[1])<(spawn?2.0:1.95))return 'peer-clearance';", "const __peer=P3.begin('dynamicPeer',spec.id);try{for(const peer of peers()){P3.count('dynamicPeerCandidates',spec.id);if(peer.id!==spec.id&&Math.abs(peer.y-y)<2.5&&Math.hypot(peer.x-p[0],peer.z-p[1])<(spawn?2.0:1.95))return 'peer-clearance';}}finally{P3.end(__peer);}")
(out/'actor.js').write_text('// Stage3C measurement-only derivation. See build.py.\n'+s)
f=(R/'tools/encounter/fixture.js').read_text();assert f.encode()==subprocess.check_output(['git','show','fee0d85:tools/encounter/fixture.js'],cwd=R)
needle=' const configs=options.actors??';assert f.count(needle)==1;f=f.replace(needle,' P3.wrapFixture(fixture,routes);\n'+needle);(out/'fixture.js').write_text('// Stage3C measurement-only derivation.\n'+f)
(out/'instrumentation-patches.json').write_text(json.dumps(changes,indent=2)+'\n')
