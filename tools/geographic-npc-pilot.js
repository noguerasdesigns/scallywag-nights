// Begin Phase 4A single-NPC pilot.
// The only runtime addition: default-off, exact-source admission and one isolated civilian.
function createGeographicPilotWalker(route){
 const [a,b]=route,L=Math.hypot(b[0]-a[0],b[1]-a[1]),ux=(b[0]-a[0])/L,uz=(b[1]-a[1])/L;
 const w={distance:L/2,speed:0,direction:1,yaw:Math.atan2(ux,uz),phase:'idle',wait:1,endpoints:[],transitions:['idle']};
 const point=d=>[a[0]+ux*d,a[1]+uz*d];
 function phase(v){if(w.phase!==v){w.phase=v;w.transitions.push(v);if(w.transitions.length>32)w.transitions.shift();}}
 return {state:w,length:L,point,
  hold(){w.speed=0;phase('held');},
  advance(dt,clear){
   dt=Math.min(.05,Math.max(0,dt));if(w.phase==='held'){phase('idle');w.wait=.5;}
   if(w.phase==='idle'){w.wait-=dt;if(w.wait<=0)phase('turning');return true;}
   const desired=Math.atan2(ux*w.direction,uz*w.direction),delta=Math.atan2(Math.sin(desired-w.yaw),Math.cos(desired-w.yaw));
   if(w.phase==='turning'){w.yaw+=Math.sign(delta)*Math.min(Math.abs(delta),3*dt);if(Math.abs(delta)<.03)phase('walking');return true;}
   const remaining=w.direction>0?L-w.distance:w.distance,target=Math.min(1.25,Math.sqrt(Math.max(0,2*1.1*remaining))),rate=target>w.speed?.8:1.1;
   const speed=w.speed+Math.sign(target-w.speed)*Math.min(Math.abs(target-w.speed),rate*dt),next=Math.max(0,Math.min(L,w.distance+w.direction*Math.min(remaining,speed*dt)));
   if(!clear(point(w.distance),point(next))){this.hold();return false;}
   w.speed=speed;w.distance=next;
   if(remaining<.003||Math.abs(next-(w.direction>0?L:0))<.003){w.distance=w.direction>0?L:0;w.endpoints.push(w.direction>0?'B':'A');if(w.endpoints.length>12)w.endpoints.shift();w.direction*=-1;w.speed=0;w.wait=2;phase('idle');}
   return true;
  }};
}
const GEOGRAPHIC_NPC_PILOT=(()=>{
 const params=new URLSearchParams(location.search),enabled=params.get('layout')==='geographic'&&params.get('npcPilot')==='on';
 const s={enabled,status:enabled?'waiting-for-area':'disabled',reason:null,actor:null,admission:null,sourceVerified:false,pending:false,epoch:0,worker:null,walker:null,acc:0,last:0,retryAt:0,creates:0,cleans:0,ticks:0,cpu:[],logic:[],animation:[],validation:null,sourceBytes:0,initMs:0};
 const A=[2607.9972746621106,447.9458200369784],B=[2588.0090342339467,448.63156385643515],SPAWN=[2598.0031544480285,448.28869194670676],CELL='10_1.json';
 function reason(message){s.status='held';s.reason=message;}
 function inArea(){return BRICKELL_GEOGRAPHY.ready&&Math.hypot(P.x-SPAWN[0],P.z-SPAWN[1])<=80&&Math.abs(P.y-.06)<=8;}
 function ready(){return s.group?.userData.surfacesReady&&BRICKELL_GEOGRAPHY.floorData.has(CELL)&&BRICKELL_GEOGRAPHY.chunks.has(CELL)&&MAPPED_CITY.groups.has(CELL)&&MAPPED_CITY.colliders.has(CELL);}
 function boxes(full=false){const out=[],seen=new Set(),add=q=>{if(seen.has(q)||q.x1<2587||q.x0>2609||q.z1<446.8||q.z0>449.8)return;seen.add(q);out.push(q);};
  for(const q of solids)add(q);
  // Full admission scans once; steady-state reads only the local cells plus retained static references.
  if(full){s.staticBoxes=[];for(const list of MAPPED_CITY.colliders.values())for(const q of list){add(q);if(q.x1>=2587&&q.x0<=2609&&q.z1>=446.8&&q.z0<=449.8)s.staticBoxes.push(q);}for(const chunk of GEOGRAPHIC_INFILL.chunks.values())for(const q of chunk.colliders){add(q);if(q.x1>=2587&&q.x0<=2609&&q.z1>=446.8&&q.z0<=449.8)s.staticBoxes.push(q);}}
  else{for(const q of s.staticBoxes||[])add(q);for(let x=9;x<=11;x++)for(let z=0;z<=2;z++){for(const q of MAPPED_CITY.colliders.get(x+'_'+z+'.json')||[])add(q);for(const q of GEOGRAPHIC_INFILL.chunks.get(x+','+z)?.colliders||[])add(q);}}
  for(const state of WALKIN_STORES.instances.values())if(Math.hypot(state.spec.origin[0]-SPAWN[0],state.spec.origin[1]-SPAWN[1])<40)for(const q of [...state.colliders,...state.detailColliders,...state.nextDoorBoxes||[]])add(q);return out;}
 function physical(p,nearby){
  if(!ready())return {ok:false,reason:'streamed-geometry-unavailable'};
  const y=CC_GAME.portGroundAt(p[0],p[1],.06);if(y===null||Math.abs(y-.06)>.01)return {ok:false,reason:'floor-support-changed'};
  for(let k=0;k<8;k++){const h=CC_GAME.portGroundAt(p[0]+Math.cos(k*Math.PI/4)*.6,p[1]+Math.sin(k*Math.PI/4)*.6,.06);if(h===null||Math.abs(h-y)>.01)return {ok:false,reason:'footprint-support-unavailable'};}
  for(const q of nearby){if(q.h<=y+STEP||(q.y0??0)>=y+1.85)continue;const dx=p[0]-clamp(p[0],q.x0,q.x1),dz=p[1]-clamp(p[1],q.z0,q.z1),d=q.storeShape?storeDistanceSquared(q,p[0],p[1]):dx*dx+dz*dz;
   if(d<.615*.615)return {ok:false,reason:q.y0>y+.01?'headroom-obstructed':'wall-or-furniture-contact'};}
  return {ok:true,y};
 }
 function dynamic(p,y,spawn=false){
  if(Math.abs(P.y-y)<2.5&&Math.hypot(P.x-p[0],P.z-p[1])<(spawn?6:shieldRadius(P)+.75))return 'player-clearance';
  const actors=new Set([...enemies,...CIVS,...COPS,...BOSSES.flatMap(b=>b.crew||[]),...Object.values(TW.cast||{}),...TW.ofs||[]]);
  for(const r of CAST_RIGS)if(r!==s.actor?.rig&&r.root.parent&&r.root.visible){const p0=r.root.getWorldPosition(new THREE.Vector3());actors.add({x:p0.x,y:p0.y,z:p0.z,scale:1});}
  for(const u of POLICE_WORLD.command?.units||[])actors.add({...u,scale:1,bodyRadius:u.bodyRadius||1});
  for(const e of actors){if(!e||e===s.actor||e.deletedCast||e.rig?.root.visible===false||!Number.isFinite(e.x)||!Number.isFinite(e.z))continue;if(Math.abs((e.y??0)-y)<2.5&&Math.hypot(e.x-p[0],e.z-p[1])<.75+(e.bodyRadius||shieldRadius(e)))return 'actor-clearance';}
  return null;
 }
 async function verifySources(admission){
  return new Promise((resolve,reject)=>{const worker=new Worker('tools/npc-pilot-source-worker.js');s.worker=worker;
   const finish=(error,data)=>{clearTimeout(timer);worker.terminate();if(s.worker===worker){s.worker=null;s.cancelSource=null;}error?reject(Error(error)):resolve(data);};
   const timer=setTimeout(()=>finish('source-validation-timeout'),60000);s.cancelSource=()=>finish('source-validation-cancelled');
   worker.onmessage=({data})=>finish(data.ok?null:data.error,data);worker.onerror=()=>finish('source-worker-failed');worker.postMessage({...admission,base:new URL('.',document.baseURI).href});});
 }
 function clean(message){s.epoch++;s.cancelSource?.();s.pending=false;s.acc=0;
  const actor=s.actor;if(actor){actor.rig.root.parent?.remove(actor.rig.root);actor.rig.mixer?.stopAllAction();actor.rig.mixer?.uncacheRoot(actor.rig.root);CAST_RIGS.delete(actor.rig);DELETED_RIGS.delete(actor.rig);
   for(const skeleton of actor.owned.skeletons){if(skeleton.dispose)skeleton.dispose();else skeleton.boneTexture?.dispose();}for(const geometry of actor.owned.geometries)geometry.dispose();for(const material of actor.owned.materials)material.dispose();for(const texture of actor.owned.textures)texture.dispose();s.actor=null;s.cleans++;}
  s.walker=null;s.staticBoxes=null;s.status=message;s.reason=null;
 }
 async function prepare(){
  if(s.pending||s.actor||s.fatal)return;s.pending=true;const epoch=s.epoch,started=performance.now();
  try{
   const occupied=dynamic(SPAWN,.06,true);if(occupied){reason('spawn:'+occupied);s.retryAt=performance.now()+1000;return;}
   if(!s.admission){const response=await fetch('config/pedestrian-admissions.json',{cache:'no-cache'});if(!response.ok)throw Error('admission-unavailable');const a=await response.json();
    if(a.policyVersion!=='PUBLIC_SIDEWALK_LOCAL_V1'||a.wayId!=='w1060152486'||a.nodeIds.join(',')!=='9740335714,11490984451'||JSON.stringify(a.routeWorldXZ)!==JSON.stringify([A,B])||JSON.stringify(a.spawnXZ)!==JSON.stringify(SPAWN)||a.maxNPCs!==1||a.castId!=='civ_m1'||a.layer!==0||a.crs!==BRICKELL_GEOGRAPHY.data.crs||a.sourceTags.highway!=='footway'||a.sourceTags.footway!=='sidewalk'||Object.keys(a.sourceTags).some(k=>/^(access(?::|$)|foot(?::|$)|oneway|tunnel|bridge|layer)/.test(k)))throw Error('admission-outside-approved-scope');s.admission=a;}
   if(!s.sourceVerified){const proof=await verifySources(s.admission);if(epoch!==s.epoch)return;s.sourceVerified=true;s.sourceBytes=proof.verifiedBytes;}
   if(epoch!==s.epoch||!inArea())return;
   await streamBrickell(...SPAWN);updateGeographicInfill(...SPAWN);s.group=await BRICKELL_GEOGRAPHY.chunks.get(CELL);
   if(epoch!==s.epoch||!inArea())return;
   const near=boxes(true),n=Math.ceil(20/.15),report={samples:0,maxSpacing:20/n,unsupported:0,contacts:0,spawn:null,sourceVerified:true};
   for(let i=0;i<=n;i++){const p=[A[0]+(B[0]-A[0])*i/n,A[1]+(B[1]-A[1])*i/n],hit=physical(p,near);report.samples++;if(!hit.ok){report.failure={i,p,reason:hit.reason};s.validation=report;throw Error('route-validation:'+hit.reason);}if(i%8===0)await new Promise(requestAnimationFrame);if(epoch!==s.epoch||!inArea())return;}
   const spawn=physical(SPAWN,near),blocked=spawn.ok?dynamic(SPAWN,spawn.y,true):spawn.reason;report.spawn={...spawn,blocked};s.validation=report;
   if(blocked){reason('spawn:'+blocked);s.retryAt=performance.now()+1000;return;}
   if(isDeletedCharacter('civ_m1')||!CHAR_DB.civ_m1){reason('civilian-unavailable-or-deleted');s.fatal=true;return;}
   if(!MOCAP.ready||!MOCAP.clips.walk||!MOCAP.clips.idle||!THREE.SkeletonUtils){reason('existing-animation-assets-unavailable');s.retryAt=performance.now()+1000;return;}
   const base=CHAR_MODELS.civ_m1||await loadGLBCharacter(CHAR_SRC('civ_m1'),'civ_m1');CHAR_MODELS.civ_m1=base;
   if(epoch!==s.epoch||!inArea()||isDeletedCharacter('civ_m1'))return;
   const final=physical(SPAWN,boxes()),finalOccupied=final.ok?dynamic(SPAWN,final.y,true):final.reason;if(finalOccupied){reason('spawn:'+finalOccupied);s.retryAt=performance.now()+1000;return;}
   const r=buildRig('thug',0x666670,{cast:'civ_m1',person:false}),owned={geometries:new Set(),materials:new Set(),textures:new Set(),skeletons:new Set()};
   // Before dressing, all driver geometry/materials/textures were just constructed for this rig.
   r.root.traverse(o=>{if(o.geometry)owned.geometries.add(o.geometry);for(const m of [].concat(o.material||[])){owned.materials.add(m);for(const v of Object.values(m))if(v?.isTexture)owned.textures.add(v);}});CAST_RIGS.delete(r);
   s.actor={rig:r,owned,x:SPAWN[0],y:final.y,z:SPAWN[1],vx:0,vz:0,vy:0,yaw:0,grounded:true,phase:0,airBlend:0,squat:0,ax:0,az:0,turnRate:0,leanF:0,leanR:0,state:'idle',hurt:0,flash:0,atk:null,blocking:false,scale:1,char:'civ_m1'};
   dressNpc(r);r.root.traverse(o=>{for(const m of [].concat(o.material||[]))owned.materials.add(m);if(o.skeleton)owned.skeletons.add(o.skeleton);});
   if(!r.glb?.report.ok){clean('held');s.fatal=true;s.reason='civilian-rig-attachment-failed';return;}
   r.root.name='GeographicSingleNpcPilot';r.root.userData.geographicNpcPilot=true;r.root.visible=true;r.idleClip='idle';s.walker=createGeographicPilotWalker([A,B]);s.actor.yaw=s.walker.state.yaw;animateRig(r,s.actor,0,performance.now()/1000);s.previous={x:s.actor.x,z:s.actor.z,yaw:s.actor.yaw};s.creates++;s.status='active';s.reason=null;s.initMs=performance.now()-started;
  }catch(error){if(epoch===s.epoch){reason(error.message);s.fatal=true;}}
  finally{if(epoch===s.epoch)s.pending=false;}
 }
 function step(dt,now){
  if(!enabled)return;const started=performance.now();
  if(!inArea()){if(s.actor||s.pending)clean('outside-area');return;}
  if(isDeletedCharacter('civ_m1')){if(s.actor)clean('civilian-deleted');return;}
  if(!s.actor){if(performance.now()>=s.retryAt)prepare();return;}
  const actor=s.actor,near=boxes();
  if(!ready()){s.walker.hold();actor.vx=actor.vz=0;reason('streamed-geometry-unavailable');actor.rig.root.visible=false;animateRig(actor.rig,actor,dt,now);return;}
  const current=[actor.x,actor.z],present=physical(current,near),overlap=dynamic(current,actor.y);
  if(!present.ok||overlap){s.walker.hold();actor.vx=actor.vz=0;animateRig(actor.rig,actor,dt,now);reason(present.reason||overlap);if(overlap&&Math.hypot(P.x-actor.x,P.z-actor.z)<shieldRadius(P)+.6){clean('yielded-to-player');s.retryAt=performance.now()+1000;}return;}
  s.acc=Math.min(.1,s.acc+dt);let ticks=0;
  while(s.acc>=.05&&ticks++<2){s.previous={x:actor.x,z:actor.z,yaw:s.walker.state.yaw};s.acc-=.05;s.ticks++;s.walker.advance(.05,(from,to)=>{const check=physical(to,near),blocked=check.ok?dynamic(to,check.y):check.reason;if(blocked){reason(blocked);return false;}return true;});}
  const p=s.walker.point(s.walker.state.distance),speed=s.walker.state.speed,dir=s.walker.state.direction,ux=(B[0]-A[0])/20,uz=(B[1]-A[1])/20;
  Object.assign(actor,{x:p[0],z:p[1],vx:ux*dir*speed,vz:uz*dir*speed,yaw:s.walker.state.yaw});
  if(s.walker.state.phase!=='held'){s.status='active';s.reason=null;}
  s.logic.push(performance.now()-started);if(s.logic.length>600)s.logic.shift();const animationStart=performance.now();actor.rig.root.visible=true;animateRig(actor.rig,actor,dt,now);s.animation.push(performance.now()-animationStart);if(s.animation.length>600)s.animation.shift();const alpha=s.acc/.05,previous=s.previous||actor;actor.rig.root.position.x=previous.x+(actor.x-previous.x)*alpha;actor.rig.root.position.z=previous.z+(actor.z-previous.z)*alpha;actor.rig.root.rotation.y=previous.yaw+Math.atan2(Math.sin(actor.yaw-previous.yaw),Math.cos(actor.yaw-previous.yaw))*alpha;const cpu=performance.now()-started;s.cpu.push(cpu);if(s.cpu.length>600)s.cpu.shift();
 }
 function stats(){const cpu=s.cpu.slice().sort((a,b)=>a-b),logic=s.logic.slice().sort((a,b)=>a-b),animation=s.animation.slice().sort((a,b)=>a-b);return {enabled:s.enabled,status:s.status,reason:s.reason,actorCount:s.actor?1:0,castId:s.actor?.char||null,model:s.actor?.rig.glb?.report?.name||s.actor?.rig.char||null,clip:s.actor?.rig.curName||null,position:s.actor?[s.actor.x,s.actor.y,s.actor.z]:null,creates:s.creates,cleans:s.cleans,ticks:s.ticks,sourceVerified:s.sourceVerified,sourceBytes:s.sourceBytes,initMs:s.initMs,validation:s.validation,walker:s.walker?JSON.parse(JSON.stringify(s.walker.state)):null,logicP95:logic[Math.floor(logic.length*.95)]??null,animationP95:animation[Math.floor(animation.length*.95)]??null,cpuSamples:cpu.length,cpuP50:cpu[Math.floor(cpu.length*.5)]??null,cpuP95:cpu[Math.floor(cpu.length*.95)]??null,cpuP99:cpu[Math.floor(cpu.length*.99)]??null,owned:s.actor?{geometries:s.actor.owned.geometries.size,materials:s.actor.owned.materials.size,skeletons:s.actor.owned.skeletons.size,textures:s.actor.owned.textures.size}:null};}
 CC_GAME.npcPilotStats=stats;
 if(enabled){function frame(t){if(s.ended)return;const dt=s.last?Math.min(.05,(t-s.last)/1000):0;s.last=t;if(game.state==='playing')step(dt,t/1000);requestAnimationFrame(frame);}requestAnimationFrame(frame);addEventListener('pagehide',()=>{s.ended=true;clean('document-ended');},{once:true});}
 return {stats,step};
})();
// End Phase 4A single-NPC pilot.
