"""Build QA-only adapter from the protected actor, with exact, reviewable patches.
Never writes index.html or the production controller/registry.
"""
import hashlib,json,pathlib
root=pathlib.Path(__file__).resolve().parents[2]
s=(root/'tools/geographic-npc-pilot.js').read_text()
s=s[s.index('function createGeographicPedestrian('):s.index('const GEOGRAPHIC_NPC_PILOT=')]
original=hashlib.sha256(s.encode()).hexdigest()
assert original=='dd6114ecdffe863d9d30d38719008db1a5115bf6cd6f41ecc79a9211a46ebb0c', 'protected actor changed; review required'
patches=[]
def patch(a,b):
 global s
 assert s.count(a)==1,(a,s.count(a))
 s=s.replace(a,b);patches.append({'before':a,'after':b})
patch('return s.group?.userData.surfacesReady&&', 'return !spec.fixture.surfaceFault&&s.group?.userData.surfacesReady&&')
patch('function createGeographicPedestrian(spec,enabled,peers){','function createEncounterPedestrian(spec,enabled,peers){')
patch('function boxes(full=false){const out=[]', 'function boxes(full=false){const peerBodies=spec.fixture.peerBodies(spec.id);const out=[]')
patch('if(q===s.body||seen.has(q)||!intersects(q))return;', 'if(q===s.body||spec.fixture.peerBody(spec.id,q,peerBodies)||seen.has(q)||!intersects(q))return; /* dynamic peers checked separately, never treated as permanent walls */')
patch("D2=spec.id==='D2'","D2=true /* both experimental profiles require circular buffer and invisible warm */")
patch("function inArea(){return BRICKELL_GEOGRAPHY.ready&&Math.hypot(P.x-SPAWN[0],P.z-SPAWN[1])<=80&&Math.abs(P.y-.06)<=8;}","function inArea(){return BRICKELL_GEOGRAPHY.ready&&spec.fixture.eligible();} // QA activation; P is never repositioned")
a=s[s.index('   if(!s.admission){'):s.index('   if(!s.sourceVerified)')]
patch(a,"   if(!s.admission){s.admission=await spec.fixture.admit(spec);if(epoch!==s.epoch||!inArea())return;}\n")
patch("s.walker=createGeographicPilotWalker([A,B]);","s.walker=createGeographicPilotWalker([A,B]);spec.fixture.seed(s.walker,spec);")
patch("geographicPilotPeerYield(spec.id,s.actor,s.walker.state,peers(),s.peerLatch||(s.peerLatch={blocked:false,clearFor:0}),.05)","spec.fixture.yielding(spec,s,peers(),.05)")
patch("const check=physical(to,near),blocked=check.ok?dynamic(to,check.y):check.reason;","const check=spec.fixture.sweep(from,to,p=>physical(p,near,true)),blocked=check.ok?spec.fixture.sweptPeers(spec,from,to,actor.y,peers())||dynamic(to,check.y):check.reason;")
patch("s.walker.advance(.05,(from,to)=>", "spec.fixture.beforeStep(spec,s,peers(),p=>physical(p,near,true));s.walker.advance(.05,(from,to)=>")
patch("},yielding);}","},yielding||spec.fixture.stopped(spec,s));}")
# Ground queries are timed without changing arguments or returned support values.
assert s.count('CC_GAME.portGroundAt(')==3
s=s.replace('CC_GAME.portGroundAt(', 'spec.fixture.support(spec.id,')
patches.append({'before':'CC_GAME.portGroundAt(', 'after':'spec.fixture.support(spec.id,','count':3,'purpose':'support-query instrumentation only'})
patch('for(const q of nearby){if(q.h<=y+STEP', 'const staticStart=performance.now();try{for(const q of nearby){if(q.h<=y+STEP')
patch('return {ok:true,y};\n }\n function dynamic', "return {ok:true,y};}finally{spec.fixture.cost(spec.id,'static',performance.now()-staticStart); }\n }\n function dynamic")
patch('s.walker.advance(.05,', 'spec.fixture.advance(spec.id,s.walker,.05,')
# Measure guard CPU individually, retaining their exact semantics.
for name,args in [('physical','p,nearby,buffered=false'),('dynamic','p,y,spawn=false')]:
 patch('function '+name+'('+args+'){','function '+name+'('+args+'){const stamp=performance.now();try{')
 boundary='\n async function verifySources' if name=='dynamic' else '\n function dynamic'
 i=s.index(boundary);j=s.rfind('\n }',0,i)
 s=s[:j]+f"\n }}finally{{spec.fixture.cost(spec.id,'{name}',performance.now()-stamp);}}"+s[j:]
# Wrappers measure source/collision/admission; all lifecycle code below remains inherited.
header='// GENERATED QA ONLY. Production actor SHA256 '+original+'\n// Regenerate with tools/encounter/build_adapter.py. See adapter-patches.json.\n'
(root/'tools/encounter/actor-adapter.js').write_text(header+s)
(root/'tools/encounter/adapter-patches.json').write_text(json.dumps({'protectedFactorySHA256':original,'patches':patches},indent=2)+'\n')

grant=json.loads((root/'tools/encounter/grant.json').read_text())
h=hashlib.sha256(json.dumps(grant,separators=(',',':'),ensure_ascii=False).encode()).hexdigest()
(root/'tools/encounter/grant-proof.js').write_text("const ENCOUNTER_GRANT_HASH='"+h+"';\n")
