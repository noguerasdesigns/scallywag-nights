"""Reversible measurement-only derivations of protected/current production controllers."""
from pathlib import Path
import json,subprocess
R=Path(__file__).resolve().parents[2];D=R/'tools/population-stage4a'
for variant in ['before','after']:
 s=subprocess.check_output(['git','show','3e7c7c4:tools/geographic-npc-pilot.js'],cwd=R).decode() if variant=='before' else (R/'tools/geographic-npc-pilot.js').read_text();original=s;changes=[]
 def patch(a,b):
  global s
  assert s.count(a)==1,(a,s.count(a));s=s.replace(a,b);changes.append({'before':a,'after':b})
 def wrap(name,nextname,metric):
  global s
  start=s.index(' function '+name+'(');end=s.index('\n '+nextname,start);t=s[start:end];a=t.index('{');b=t.rfind('}');new=t[:a+1]+f"const __scope=P4.begin('{metric}',spec.id);try{{"+t[a+1:b]+'}finally{P4.end(__scope); }'+t[b:];s=s[:start]+new+s[end:];changes.append({'before':t,'after':new})
 for args in [('boxes','function physical','broad'),('physical','function dynamic','physical'),('dynamic','async function verifySources','dynamic'),('updateActor','function stats','actor')]:wrap(*args)
 patch('for(const q of solids)add(q);',"for(const q of solids){P4.count('globalCandidates',spec.id);add(q);}")
 patch('add(q);return out;}','add(q);P4.near(spec.id,out);return out;}')
 patch("for(const q of nearby)if(q.h>y+STEP&&(q.y0??0)<y+1.85&&geographicPilotSquareIntersects(p,q))return {ok:false,reason:'passive-body-contact'};", "const __static=P4.begin('static',spec.id);try{for(const q of nearby){P4.count('staticCandidates',spec.id);P4.count('headroom',spec.id);if(q.h>y+STEP&&(q.y0??0)<y+1.85&&geographicPilotSquareIntersects(p,q))return {ok:false,reason:'passive-body-contact'};}}finally{P4.end(__static);}")
 a="for(const q of nearby){if(q.h<=y+STEP||(q.y0??0)>=y+1.85)continue;";b="const __static=P4.begin('static',spec.id);try{for(const q of nearby){P4.count('staticCandidates',spec.id);P4.count('headroom',spec.id);if(q.h<=y+STEP||(q.y0??0)>=y+1.85)continue;P4.count('narrowDistances',spec.id);";patch(a,b)
 patch("if(d<contact*contact)return {ok:false,reason:q.y0>y+.01?'headroom-obstructed':'wall-or-furniture-contact'};}\n  return {ok:true,y};", "if(d<contact*contact)return {ok:false,reason:q.y0>y+.01?'headroom-obstructed':'wall-or-furniture-contact'};}}finally{P4.end(__static);}\n  return {ok:true,y};")
 patch("for(const peer of peers())if(peer.id!==spec.id&&Math.abs(peer.y-y)<2.5&&Math.hypot(peer.x-p[0],peer.z-p[1])<(spawn?2.0:1.95))return 'peer-clearance';", "const __peer=P4.begin('dynamicPeer',spec.id);try{for(const peer of peers()){P4.count('dynamicPeerCandidates',spec.id);if(peer.id!==spec.id&&Math.abs(peer.y-y)<2.5&&Math.hypot(peer.x-p[0],peer.z-p[1])<(spawn?2.0:1.95))return 'peer-clearance';}}finally{P4.end(__peer);}")
 patch('routes.set(spec.id,route);scheduler.register', "routes.set(spec.id,route);const eligibility=route.adapter.eligibility;route.adapter.eligibility=()=>eligibility()??(window.__p4selected.includes(spec.id)?null:'qa-condition-disabled');scheduler.register")
 patch(' return {stats,step:updateActor,',' return {spec,stats,step:updateActor,')
 patch(' return {stats,step};',' window.__p4routes=routes;window.__p4scheduler=scheduler;return {stats,step};')
 patch('const GEOGRAPHIC_NPC_PILOT=', 'P4.install();\nconst GEOGRAPHIC_NPC_PILOT=')
 folder=D/variant;folder.mkdir(exist_ok=True);(folder/'original.js').write_text(original);(folder/'pilot.js').write_text(s);(folder/'patches.json').write_text(json.dumps(changes,indent=2)+'\n')
 # Reverse every timed derivation to exactly the original production bytes.
 restored=s
 for p in reversed(changes):assert restored.count(p['after'])==1;restored=restored.replace(p['after'],p['before'])
 assert restored==original
p=(R/'tools/encounter-profile/profiler.js').read_text().replace('createEncounterProfiler','createProductionProfiler').replace("ids={E_A:0,E_B:1},W=2,K=N*3", "ids={B1:0,B3:1,D2:2},W=3,K=N*4").replace("actorOrder:['E_A','E_B','world']", "actorOrder:['B1','B3','D2','world']")
a=p.index('  wrapFixture(');b=p.index('  install(){',a);p=p[:a]+p[b:]
p=p.replace('const p={meta,begin,end,count,',"const p={meta,begin,end,count,currentId:()=>depth?(meta.actorOrder[Math.floor(keys[depth-1]/N)]??'world'):'world',")
p=p.replace('attach(routes){routeRef=routes;',"attach(routes){routeRef=routes;for(const [id,r]of routes){for(const [object,method,metric]of [[r.state.awareness,'update','awareness'],[r.state.walker,'advance','motor']]){if(!object||object.__p4wrapped)continue;const old=object[method];object[method]=function(){const k=begin(metric,id);try{return old.apply(this,arguments);}finally{end(k);}};object.__p4wrapped=true;}}")
p=p.replace('   const anim=animateRig;',"   const support=CC_GAME.portGroundAt;CC_GAME.portGroundAt=function(x,z,y){const id=p.currentId();p.query(id,x,z,y);const k=begin('support',id);try{return support.apply(this,arguments);}finally{end(k);}};\n   const anim=animateRig;")
p=p.replace("sampleActors(routes){return [...routes].map", "sampleActors(routes){return [...routes].filter(([id,r])=>!!r.state.actor).map")
(D/'profiler.js').write_text(p)
print('PASS reversible timing-only production derivations; no physical or movement returns changed')
