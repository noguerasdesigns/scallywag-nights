// Stage3C measurement-only derivation. See build.py.
// GENERATED QA ONLY. Production actor SHA256 dd6114ecdffe863d9d30d38719008db1a5115bf6cd6f41ecc79a9211a46ebb0c
// Regenerate with tools/encounter/build_adapter.py. See adapter-patches.json.
function createEncounterPedestrian(spec,enabled,peers){
 const s={enabled,status:enabled?'waiting-for-area':'disabled',reason:null,actor:null,admission:null,sourceVerified:false,pending:false,epoch:0,worker:null,walker:null,acc:0,retryAt:0,creates:0,cleans:0,ticks:0,cpu:[],logic:[],animation:[],validation:null,sourceBytes:0,initMs:0,requests:new Set(),constructionMs:0,cleanupMs:0,warmMs:0,bounds:null,exposurePending:false};
 const [A,B]=spec.route,SPAWN=spec.spawn,CELL=spec.cell,CAST=spec.cast,D2=true /* both experimental profiles require circular buffer and invisible warm */,cx=Math.floor(SPAWN[0]/250),cz=Math.floor(SPAWN[1]/250),region=spec.bounds;
 const intersects=q=>!(q.x1<region[0]||q.x0>region[2]||q.z1<region[1]||q.z0>region[3]);
 async function fetchBytes(path){const controller=new AbortController();s.requests.add(controller);const timer=setTimeout(()=>controller.abort(),15000);try{const r=await fetch(path,{cache:'no-cache',signal:controller.signal});if(!r.ok)throw Error('source-unavailable:'+path);return await r.arrayBuffer();}finally{clearTimeout(timer);s.requests.delete(controller);}}
 function reason(message){s.status='held';s.reason=message;}
 function inArea(){return BRICKELL_GEOGRAPHY.ready&&spec.fixture.eligible();} // QA activation; P is never repositioned
 function ready(){return !spec.fixture.surfaceFault&&s.group?.userData.surfacesReady&&BRICKELL_GEOGRAPHY.floorData.has(CELL)&&BRICKELL_GEOGRAPHY.chunks.has(CELL)&&MAPPED_CITY.groups.has(CELL)&&MAPPED_CITY.colliders.has(CELL);}
 function boxes(full=false){const __scope=P3.begin('broad',spec.id);try{const peerBodies=spec.fixture.peerBodies(spec.id);const out=[],seen=new Set(),add=q=>{if(q===s.body||spec.fixture.peerBody(spec.id,q,peerBodies)||seen.has(q)||!intersects(q))return; /* dynamic peers checked separately, never treated as permanent walls */seen.add(q);out.push(q);};
  for(const q of solids){P3.count('globalCandidates',spec.id);add(q);}
  // Full admission scans once; steady-state reads only the local cells plus retained static references.
  if(full){s.staticBoxes=[];for(const list of MAPPED_CITY.colliders.values())for(const q of list){add(q);if(intersects(q))s.staticBoxes.push(q);}for(const chunk of GEOGRAPHIC_INFILL.chunks.values())for(const q of chunk.colliders){add(q);if(intersects(q))s.staticBoxes.push(q);}}
  else{for(const q of s.staticBoxes||[])add(q);for(let x=cx-1;x<=cx+1;x++)for(let z=cz-1;z<=cz+1;z++){for(const q of MAPPED_CITY.colliders.get(x+'_'+z+'.json')||[])add(q);for(const q of GEOGRAPHIC_INFILL.chunks.get(x+','+z)?.colliders||[])add(q);}}
  for(const state of WALKIN_STORES.instances.values())if(Math.hypot(state.spec.origin[0]-SPAWN[0],state.spec.origin[1]-SPAWN[1])<40)for(const q of [...state.colliders,...state.detailColliders,...state.nextDoorBoxes||[]])add(q);P3.near(spec.id,out);return out;}finally{P3.end(__scope);}}
 function physical(p,nearby,buffered=false){const __scope=P3.begin('physical',spec.id);try{const stamp=performance.now();try{
  if(!ready())return {ok:false,reason:'streamed-geometry-unavailable'};
  const y=spec.fixture.support(spec.id,p[0],p[1],.06);if(y===null||Math.abs(y-.06)>.01)return {ok:false,reason:'floor-support-changed'};
  if(buffered&&!D2){const h=.675,offsets=[[-h,-h],[0,-h],[h,-h],[h,0],[h,h],[0,h],[-h,h],[-h,0]];for(const [dx,dz]of offsets){const floor=spec.fixture.support(spec.id,p[0]+dx,p[1]+dz,.06);if(floor===null||Math.abs(floor-y)>.01)return {ok:false,reason:'passive-body-support-unavailable'};}for(const q of nearby)if(q.h>y+STEP&&(q.y0??0)<y+1.85&&geographicPilotSquareIntersects(p,q))return {ok:false,reason:'passive-body-contact'};return {ok:true,y};}
  const radius=buffered?.955:.6,contact=buffered?.955:.615,rims=buffered?16:8;
  for(let k=0;k<rims;k++){const h=spec.fixture.support(spec.id,p[0]+Math.cos(k*Math.PI*2/rims)*radius,p[1]+Math.sin(k*Math.PI*2/rims)*radius,.06);if(h===null||Math.abs(h-y)>.01)return {ok:false,reason:'footprint-support-unavailable'};}
  const staticStart=performance.now(),__static=P3.begin('static',spec.id);try{for(const q of nearby){P3.count('staticCandidates',spec.id);const __head=P3.begin('headroom',spec.id);let __skip;try{__skip=q.h<=y+STEP||(q.y0??0)>=y+1.85;}finally{P3.end(__head);}if(__skip)continue;P3.count('narrowDistances',spec.id);const dx=p[0]-clamp(p[0],q.x0,q.x1),dz=p[1]-clamp(p[1],q.z0,q.z1),d=q.storeShape?storeDistanceSquared(q,p[0],p[1]):dx*dx+dz*dz;
   if(d<contact*contact)return {ok:false,reason:q.y0>y+.01?'headroom-obstructed':'wall-or-furniture-contact'};}
  return {ok:true,y};}finally{P3.end(__static);spec.fixture.cost(spec.id,'static',performance.now()-staticStart); }
 }finally{spec.fixture.cost(spec.id,'physical',performance.now()-stamp);}
 }finally{P3.end(__scope);}}
 function dynamic(p,y,spawn=false){const __scope=P3.begin('dynamic',spec.id);try{const stamp=performance.now();try{
  if(Math.abs(P.y-y)<2.5&&Math.hypot(P.x-p[0],P.z-p[1])<(spawn?6:shieldRadius(P)+1.05))return 'player-clearance';
  const actors=new Set([...enemies,...CIVS,...COPS,...BOSSES.flatMap(b=>b.crew||[]),...Object.values(TW.cast||{}),...TW.ofs||[]]);
  for(const r of CAST_RIGS)if(r!==s.actor?.rig&&r.root.parent&&r.root.visible){const p0=r.root.getWorldPosition(new THREE.Vector3());actors.add({x:p0.x,y:p0.y,z:p0.z,scale:1});}
  for(const u of POLICE_WORLD.command?.units||[])actors.add({...u,scale:1,bodyRadius:u.bodyRadius||1});
  for(const e of actors){if(!e||e===s.actor||e.deletedCast||e.rig?.root.visible===false||!Number.isFinite(e.x)||!Number.isFinite(e.z))continue;if(Math.abs((e.y??0)-y)<2.5&&Math.hypot(e.x-p[0],e.z-p[1])<.75+(e.bodyRadius||shieldRadius(e)))return 'actor-clearance';}
  const __peer=P3.begin('dynamicPeer',spec.id);try{for(const peer of peers()){P3.count('dynamicPeerCandidates',spec.id);if(peer.id!==spec.id&&Math.abs(peer.y-y)<2.5&&Math.hypot(peer.x-p[0],peer.z-p[1])<(spawn?2.0:1.95))return 'peer-clearance';}}finally{P3.end(__peer);}
  return null;
 }finally{spec.fixture.cost(spec.id,'dynamic',performance.now()-stamp);}
 }finally{P3.end(__scope);}}
 async function verifySources(admission){
  return new Promise((resolve,reject)=>{const worker=new Worker('tools/npc-pilot-source-worker.js');s.worker=worker;
   const finish=(error,data)=>{clearTimeout(timer);worker.terminate();if(s.worker===worker){s.worker=null;s.cancelSource=null;}error?reject(Error(error)):resolve(data);};
   const timer=setTimeout(()=>finish('source-validation-timeout'),60000);s.cancelSource=()=>finish('source-validation-cancelled');
   worker.onmessage=({data})=>finish(data.ok?null:data.error,data);worker.onerror=()=>finish('source-worker-failed');worker.postMessage({...admission,base:new URL('.',document.baseURI).href});});
 }
 function clean(message){const cleanStart=performance.now();for(const controller of s.requests)controller.abort();s.requests.clear();if(s.body){const i=solids.indexOf(s.body);if(i>=0)solids.splice(i,1);s.body=null;}s.visual=null;s.renderDistance=null;s.awareness=null;s.peerLatch=null;s.exposurePending=false;s.epoch++;s.cancelSource?.();s.pending=false;s.acc=0;
  const actor=s.actor;if(actor){actor.rig.root.parent?.remove(actor.rig.root);actor.rig.mixer?.stopAllAction();actor.rig.mixer?.uncacheRoot(actor.rig.root);CAST_RIGS.delete(actor.rig);DELETED_RIGS.delete(actor.rig);
   for(const skeleton of actor.owned.skeletons){if(skeleton.dispose)skeleton.dispose();else skeleton.boneTexture?.dispose();}for(const geometry of actor.owned.geometries)geometry.dispose();for(const material of actor.owned.materials)material.dispose();for(const texture of actor.owned.textures)texture.dispose();s.actor=null;s.cleans++;}
  s.walker=null;s.staticBoxes=null;s.status=message;s.reason=null;s.cleanupMs=performance.now()-cleanStart;
 }
 async function prepare(){
  if(s.pending||s.actor||s.fatal)return;s.pending=true;const epoch=s.epoch,started=performance.now();
  try{
   const occupied=dynamic(SPAWN,.06,true);if(occupied){reason('spawn:'+occupied);s.retryAt=performance.now()+1000;return;}
   if(!s.admission){s.admission=await spec.fixture.admit(spec);if(epoch!==s.epoch||!inArea())return;}
   if(!s.sourceVerified){const proof=await verifySources(s.admission);if(epoch!==s.epoch)return;s.sourceVerified=true;s.sourceBytes=proof.verifiedBytes;}
   if(epoch!==s.epoch||!inArea())return;
   await streamBrickell(...SPAWN);updateGeographicInfill(...SPAWN);s.group=await BRICKELL_GEOGRAPHY.chunks.get(CELL);
   if(epoch!==s.epoch||!inArea())return;
   const near=boxes(true),n=Math.ceil(20/.15),report={samples:0,maxSpacing:20/n,unsupported:0,contacts:0,spawn:null,sourceVerified:true};
   for(let i=0;i<=n;i++){const p=[A[0]+(B[0]-A[0])*i/n,A[1]+(B[1]-A[1])*i/n],hit=physical(p,near),bufferedHit=hit.ok?physical(p,near,true):hit;report.samples++;report.bufferedSamples=(report.bufferedSamples||0)+1;if(!bufferedHit.ok)hit.ok=false,hit.reason=bufferedHit.reason;if(!hit.ok){report.failure={i,p,reason:hit.reason};s.validation=report;throw Error('route-validation:'+hit.reason);}if(i%8===0)await new Promise(requestAnimationFrame);if(epoch!==s.epoch||!inArea())return;}
   const spawn=physical(SPAWN,near),blocked=spawn.ok?dynamic(SPAWN,spawn.y,true):spawn.reason;report.spawn={...spawn,blocked};s.validation=report;
   if(blocked){reason('spawn:'+blocked);s.retryAt=performance.now()+1000;return;}
   if(isDeletedCharacter(CAST)||!CHAR_DB[CAST]){reason('civilian-unavailable-or-deleted');s.fatal=true;return;}
   if(!MOCAP.ready||!MOCAP.clips.walk||!MOCAP.clips.idle||!THREE.SkeletonUtils){reason('existing-animation-assets-unavailable');s.retryAt=performance.now()+1000;return;}
   const base=CHAR_MODELS[CAST]||await loadGLBCharacter(await fetchBytes(CHAR_SRC(CAST)),CAST);CHAR_MODELS[CAST]=base;
   if(epoch!==s.epoch||!inArea()||isDeletedCharacter(CAST))return;
   const final=physical(SPAWN,boxes()),finalOccupied=final.ok?dynamic(SPAWN,final.y,true):final.reason;if(finalOccupied){reason('spawn:'+finalOccupied);s.retryAt=performance.now()+1000;return;}
   const constructionStart=performance.now(),r=buildRig('thug',0x666670,{cast:CAST,person:false}),owned={geometries:new Set(),materials:new Set(),textures:new Set(),skeletons:new Set()};
   // Before dressing, all driver geometry/materials/textures were just constructed for this rig.
   r.root.traverse(o=>{if(o.geometry)owned.geometries.add(o.geometry);for(const m of [].concat(o.material||[])){owned.materials.add(m);for(const v of Object.values(m))if(v?.isTexture)owned.textures.add(v);}});CAST_RIGS.delete(r);r.root.visible=false;
   s.actor={rig:r,owned,x:SPAWN[0],y:final.y,z:SPAWN[1],vx:0,vz:0,vy:0,yaw:0,grounded:true,phase:0,airBlend:0,squat:0,ax:0,az:0,turnRate:0,leanF:0,leanR:0,state:'idle',hurt:0,flash:0,atk:null,blocking:false,scale:1,char:CAST};s.creates++;
   dressNpc(r);r.root.traverse(o=>{for(const m of [].concat(o.material||[]))owned.materials.add(m);if(o.skeleton)owned.skeletons.add(o.skeleton);});
   if(!r.glb?.report.ok){clean('held');s.fatal=true;s.reason='civilian-rig-attachment-failed';return;}
   s.strideScale=geographicPilotStrideScale(r);r.root.name=D2?'GeographicDowntownNpcPilot':'GeographicSingleNpcPilot';r.root.userData.populationSlot=spec.id;r.root.userData.geographicNpcPilot=true;r.root.visible=!D2;r.idleClip='idle';s.walker=createGeographicPilotWalker([A,B]);spec.fixture.seed(s.walker,spec);s.actor.yaw=s.walker.state.yaw;animateRig(r,s.actor,0,performance.now()/1000);s.previous={x:s.actor.x,z:s.actor.z,yaw:s.actor.yaw,distance:s.walker.state.distance};s.visual={...s.actor};s.awareness=createGeographicPilotAwareness([A,B]);s.constructionMs=performance.now()-constructionStart;
   if(D2){r.root.visible=false;if(r.actions.idle)r.actions.idle.time=0;s.status='warming-idle';const warmStart=performance.now();for(let i=0;i<60;i++){animateRig(r,s.actor,1/60,performance.now()/1000);if(i%6===0)await new Promise(requestAnimationFrame);if(epoch!==s.epoch||!inArea()||isDeletedCharacter(CAST))return;}s.warmMs=performance.now()-warmStart;s.bounds=geographicPilotSkinnedBounds(r);if(!s.bounds.ok)throw Error('visible-skinned-bounds-unverified');}
   if(epoch!==s.epoch||!inArea())return;const expose=physical(SPAWN,boxes(),true),exposeBlocked=expose.ok?dynamic(SPAWN,expose.y,true):expose.reason;if(exposeBlocked){clean('held');reason('spawn:'+exposeBlocked);s.retryAt=performance.now()+1000;return;}r.root.visible=true;s.exposurePending=false;
   s.body={x0:SPAWN[0]-.66,x1:SPAWN[0]+.66,z0:SPAWN[1]-.66,z1:SPAWN[1]+.66,y0:.06,h:1.91,geographicPilotBody:true};solids.push(s.body);s.status='active';s.reason=null;s.initMs=performance.now()-started;
  }catch(error){if(epoch===s.epoch){if(s.actor)clean('held');reason(error.message);s.fatal=true;}}
  finally{if(epoch===s.epoch)s.pending=false;}
 }
 function updateActor(dt,now){const __scope=P3.begin('actor',spec.id);try{
  const started=performance.now();
  const actor=s.actor,near=boxes();
  if(!ready()){s.walker.hold();actor.vx=actor.vz=0;reason('streamed-geometry-unavailable');actor.rig.root.visible=false;if(D2)s.exposurePending=true;if(s.body)s.body.h=0;animateRig(actor.rig,actor,dt,now);return;}
  if(D2&&s.exposurePending){s.walker.hold();actor.vx=actor.vz=0;animateRig(actor.rig,actor,dt,now);const hit=physical([actor.x,actor.z],near,true),blocked=hit.ok?dynamic([actor.x,actor.z],actor.y):hit.reason;s.bounds=geographicPilotSkinnedBounds(actor.rig);if(blocked||!s.bounds.ok){reason(blocked||'visible-skinned-bounds-unverified');return;}s.exposurePending=false;actor.rig.root.visible=true;if(s.body)s.body.h=actor.y+1.85;return;}
  const current=[actor.x,actor.z],present=physical(current,near),overlap=dynamic(current,actor.y);
  const hardHold=!present.ok||!!overlap;
  if(hardHold){s.walker.hold();actor.vx=actor.vz=0;reason(present.reason||overlap);s.acc=Math.min(.05,s.acc+dt);}
  else s.acc=Math.min(.1,s.acc+dt);let ticks=0;
  while(!hardHold&&s.acc>=.05&&ticks++<2){s.previous={x:actor.x,z:actor.z,yaw:s.walker.state.yaw,distance:s.walker.state.distance};s.acc-=.05;s.ticks++;const yielding=s.awareness.update(.05,s.walker.state,P)||spec.fixture.yielding(spec,s,peers(),.05);spec.fixture.beforeStep(spec,s,peers(),p=>physical(p,near,true));spec.fixture.advance(spec.id,s.walker,.05,(from,to)=>{const check=spec.fixture.sweep(from,to,p=>physical(p,near,true)),blocked=check.ok?spec.fixture.sweptPeers(spec,from,to,actor.y,peers())||dynamic(to,check.y):check.reason;if(blocked){reason(blocked);return false;}return true;},yielding||spec.fixture.stopped(spec,s));}
  const p=s.walker.point(s.walker.state.distance),speed=s.walker.state.speed,dir=s.walker.state.direction,ux=(B[0]-A[0])/20,uz=(B[1]-A[1])/20;
  Object.assign(actor,{x:p[0],z:p[1],vx:ux*dir*speed,vz:uz*dir*speed,yaw:s.walker.state.yaw});
  if(s.walker.state.phase!=='held'){s.status='active';s.reason=null;}
  if(!hardHold&&s.awareness.state.blocked){s.status='yielding';s.reason='player-approach';}
  if(s.body){Object.assign(s.body,{x0:actor.x-.66,x1:actor.x+.66,z0:actor.z-.66,z1:actor.z+.66,h:actor.y+1.85});}
  s.logic.push(performance.now()-started);if(s.logic.length>600)s.logic.shift();const animationStart=performance.now(),alpha=s.acc/.05,previous=s.previous||actor;
  const renderedDistance=(previous.distance??s.walker.state.distance)+(s.walker.state.distance-(previous.distance??s.walker.state.distance))*alpha;
  const renderSpeed=s.renderDistance===null||s.renderDistance===undefined?0:Math.min(1.25,Math.abs(renderedDistance-s.renderDistance)/Math.max(.001,dt));s.renderDistance=renderedDistance;
  const visual=s.visual||actor;Object.assign(visual,{x:previous.x+(actor.x-previous.x)*alpha,z:previous.z+(actor.z-previous.z)*alpha,y:actor.y,yaw:previous.yaw+Math.atan2(Math.sin(actor.yaw-previous.yaw),Math.cos(actor.yaw-previous.yaw))*alpha,vx:ux*dir*(renderSpeed>.015?Math.max(.26,renderSpeed):0),vz:uz*dir*(renderSpeed>.015?Math.max(.26,renderSpeed):0)});
  // Only this pilot's mixer compensates the existing walk clip's minimum time-scale clamp.
  const ratio=renderSpeed/(MOCAP.clips.walk.meta.speed*s.strideScale),inputRatio=Math.hypot(visual.vx,visual.vz)/MOCAP.clips.walk.meta.speed;actor.rig.loco=renderSpeed>.015?'walk':'idle';actor.rig.mixer.timeScale=renderSpeed>.015?ratio/clamp(inputRatio,.6,1.55):1;s.cadenceSpeed=renderSpeed;
  actor.rig.root.visible=true;animateRig(actor.rig,visual,dt,now);s.animation.push(performance.now()-animationStart);if(s.animation.length>600)s.animation.shift();const cpu=performance.now()-started;s.cpu.push(cpu);if(s.cpu.length>600)s.cpu.shift();

 }finally{P3.end(__scope);}}
 function stats(){const cpu=s.cpu.slice().sort((a,b)=>a-b),logic=s.logic.slice().sort((a,b)=>a-b),animation=s.animation.slice().sort((a,b)=>a-b);return {id:spec.id,visible:!!s.actor?.rig.root.visible,bounds:s.bounds,constructionMs:s.constructionMs,warmMs:s.warmMs,cleanupMs:s.cleanupMs,enabled:s.enabled,status:s.status,reason:s.reason,actorCount:s.actor?1:0,castId:s.actor?.char||null,model:s.actor?.rig.glb?.report?.name||s.actor?.rig.char||null,clip:s.actor?.rig.curName||null,position:s.actor?[s.actor.x,s.actor.y,s.actor.z]:null,visualPosition:s.visual?[s.visual.x,s.visual.y,s.visual.z]:null,awareness:s.awareness?{...s.awareness.state}:null,bodyCount:s.body?1:0,mixerTimeScale:s.actor?.rig.mixer.timeScale??null,cadenceSpeed:s.cadenceSpeed??0,strideScale:s.strideScale??null,creates:s.creates,cleans:s.cleans,ticks:s.ticks,sourceVerified:s.sourceVerified,sourceBytes:s.sourceBytes,initMs:s.initMs,validation:s.validation,walker:s.walker?JSON.parse(JSON.stringify(s.walker.state)):null,logicP95:logic[Math.floor(logic.length*.95)]??null,animationP95:animation[Math.floor(animation.length*.95)]??null,cpuSamples:cpu.length,cpuP50:cpu[Math.floor(cpu.length*.5)]??null,cpuP95:cpu[Math.floor(cpu.length*.95)]??null,cpuP99:cpu[Math.floor(cpu.length*.99)]??null,owned:s.actor?{geometries:s.actor.owned.geometries.size,materials:s.actor.owned.materials.size,skeletons:s.actor.owned.skeletons.size,textures:s.actor.owned.textures.size}:null};}
 return {stats,step:updateActor,prepare,clean,state:s,adapter:{eligibility:()=>!inArea()?'outside-area':isDeletedCharacter(CAST)?'civilian-deleted':null,hasActor:()=>!!s.actor,occupied:()=>!!(s.actor||s.pending||s.body),canPrepare:()=>!s.pending&&!s.fatal&&performance.now()>=s.retryAt,prepare,clean,update:updateActor,status:()=>s.status,fail:error=>{reason(error.message);s.fatal=true;},spawnReservation:()=>({x:SPAWN[0],y:.06,z:SPAWN[1],radius:.955})}};
}
