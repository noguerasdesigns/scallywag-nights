// Begin Phase 4A single-NPC pilot.
// The only runtime addition: default-off, exact-source admission and one isolated civilian.
function createGeographicPilotAwareness(route){
 const [a,b]=route,L=Math.hypot(b[0]-a[0],b[1]-a[1]),ux=(b[0]-a[0])/L,uz=(b[1]-a[1])/L;
 const state={blocked:false,clearFor:0,stops:0,resumes:0,range:null};
 return {state,update(dt,walker,player){
  const x=a[0]+ux*walker.distance,z=a[1]+uz*walker.distance,dx=player.x-x,dz=player.z-z,d=Math.hypot(dx,dz),along=(dx*ux+dz*uz)*walker.direction,cross=Math.abs(dx*uz-dz*ux),sameLevel=Math.abs(player.y-.06)<2.5;
  const enter=sameLevel&&(d<1.95||(along>-.35&&along<2.9+walker.speed*.3&&cross<1.4));
  const clear=!sameLevel||(d>2.6&&(along<-.65||along>3.5||cross>1.8));state.range=d;
  if(enter){if(!state.blocked)state.stops++;state.blocked=true;state.clearFor=0;}
  else if(state.blocked){state.clearFor=clear?state.clearFor+Math.min(.05,dt):0;if(state.clearFor>=.8){state.blocked=false;state.clearFor=0;state.resumes++;}}
  return state.blocked;
 }};
}
function createGeographicPilotWalker(route){
 const [a,b]=route,L=Math.hypot(b[0]-a[0],b[1]-a[1]),ux=(b[0]-a[0])/L,uz=(b[1]-a[1])/L;
 const w={distance:L/2,speed:0,direction:1,yaw:Math.atan2(ux,uz),yawVelocity:0,phase:'idle',wait:1,endpoints:[],transitions:['idle']};
 const point=d=>[a[0]+ux*d,a[1]+uz*d];
 function phase(v){if(w.phase!==v){w.phase=v;w.transitions.push(v);if(w.transitions.length>32)w.transitions.shift();}}
 return {state:w,length:L,point,
  hold(){w.speed=0;w.yawVelocity=0;phase('held');},
  advance(dt,clear,yielding=false){
   dt=Math.min(.05,Math.max(0,dt));
   if(yielding){if(w.speed<.001){w.speed=0;phase('waiting');return false;}phase('braking');}
   else if(['held','waiting','braking'].includes(w.phase))phase(w.speed>.001?'walking':'turning');
   if(w.phase==='idle'){w.wait-=dt;if(w.wait<=0)phase('turning');return true;}
   const desired=Math.atan2(ux*w.direction,uz*w.direction),delta=Math.atan2(Math.sin(desired-w.yaw),Math.cos(desired-w.yaw));
   if(w.phase==='turning'){
    const target=Math.sign(delta)*Math.min(2.2,Math.abs(delta)*3),change=Math.max(-6*dt,Math.min(6*dt,target-w.yawVelocity));w.yawVelocity+=change;
    w.yaw+=Math.sign(delta)*Math.min(Math.abs(delta),Math.abs(w.yawVelocity)*dt);
    if(Math.abs(delta)<.008){w.yaw=desired;w.yawVelocity=0;phase('walking');}return true;
   }
   const remaining=w.direction>0?L-w.distance:w.distance,target=yielding?0:Math.min(1.25,Math.sqrt(Math.max(0,2*1.1*remaining))),rate=target>w.speed?.8:(yielding?1.6:1.1);
   const speed=w.speed+Math.sign(target-w.speed)*Math.min(Math.abs(target-w.speed),rate*dt),next=Math.max(0,Math.min(L,w.distance+w.direction*Math.min(remaining,(w.speed+speed)*.5*dt)));
   if(!clear(point(w.distance),point(next))){this.hold();return false;}
   w.speed=speed;w.distance=next;
   if(remaining<.003||Math.abs(next-(w.direction>0?L:0))<.003){w.distance=w.direction>0?L:0;w.endpoints.push(w.direction>0?'B':'A');if(w.endpoints.length>12)w.endpoints.shift();w.direction*=-1;w.speed=0;w.wait=2;phase('idle');}
   return true;
  }};
}
function geographicPilotStrideScale(rig){
 const position=bone=>bone.getWorldPosition(new THREE.Vector3()),length=(a,b,c)=>position(a).distanceTo(position(b))+position(b).distanceTo(position(c));rig.root.updateMatrixWorld(true);
 const m=rig.glb.M,b=rig.bones,native=length(m.upLegL,m.legL,m.footL)+length(m.upLegR,m.legR,m.footR),driver=length(b.LeftUpLeg,b.LeftLeg,b.LeftFoot)+length(b.RightUpLeg,b.RightLeg,b.RightFoot),ratio=native/driver;
 if(!Number.isFinite(ratio)||ratio<.5||ratio>1.5)throw Error('civilian-stride-proportions-unverified');return ratio;
}
// Shared scheduling infrastructure; Stage 1 deliberately admits one slot only.
// Future tier values are descriptive, not permission to throttle this accepted actor.
function createGeographicPopulationScheduler({enabled,clock=()=>performance.now()}){
 const CAP=1,slots=new Map(),history=[],admissionHistory=[],cleanupHistory=[],totals={frames:0,prepares:0,cancellations:0,updates:0},tiers=Object.freeze({nearHz:20,middleHz:10,farHz:10});
 let ended=false,rafId=null,cancelFrame=null,last=0,running=false;
 function sample(list,ms){list.push(ms);if(list.length>600)list.shift();}
 function cancel(slot,message){
  if(slot.lease&&!slot.lease.cancelled){slot.lease.cancelled=true;totals.cancellations++;}
  // Keep the token until the old async chain settles. Cancellation invalidates its actor epoch now.
  if(!slot.cleaned&&(slot.adapter.occupied()||slot.lease)){const begin=clock();try{slot.adapter.clean(message);}finally{sample(cleanupHistory,clock()-begin);}slot.cleaned=true;}
  slot.phase=message;
 }
 function tick(dt,now){
  if(!enabled||ended)return;const begin=clock();let actorMs=0,admissionMs=0,cleanupMs=0;
  try{for(const slot of slots.values()){
   const a=slot.adapter,hold=a.eligibility();
   if(hold){const start=clock();cancel(slot,hold);cleanupMs+=clock()-start;continue;}
   if(slot.lease?.cancelled){slot.phase='cancelling';continue;}
   if(!a.hasActor()){
    if(slot.lease||!a.canPrepare())continue;
    const lease={cancelled:false};slot.lease=lease;slot.cleaned=false;slot.phase='admitting';totals.prepares++;
    // Reserve before any asynchronous work. No second activation can use an unsettled lease.
    let job;const dispatchStart=clock();try{job=a.prepare();}catch(error){a.fail(error);}finally{const ms=clock()-dispatchStart;admissionMs+=ms;sample(admissionHistory,ms);}
    slot.job=Promise.resolve(job).catch(error=>{if(!lease.cancelled)a.fail(error);}).finally(()=>{
     if(slot.lease===lease){slot.lease=null;slot.job=null;slot.phase=ended?'document-ended':a.hasActor()?'active':'held';}
    });continue;
   }
   const start=clock();try{a.update(Math.min(.05,Math.max(0,dt)),now);}finally{actorMs+=clock()-start;}
   totals.updates++;slot.phase=a.status();
  }}finally{totals.frames++;sample(history,Math.max(0,clock()-begin-actorMs-admissionMs-cleanupMs));}
 }
 return {
  register(id,adapter){if(!enabled)return false;if(ended||slots.has(id)||slots.size>=CAP)throw Error('population-stage1-slot-cap');slots.set(id,{id,adapter,phase:'dormant',lease:null,job:null,cleaned:false});return true;},
  tick,
  start({requestFrame,cancelRequest,isPlaying}){
   if(!enabled||ended||running)return;running=true;cancelFrame=cancelRequest;
   const frame=t=>{rafId=null;if(ended)return;const dt=last?Math.min(.05,(t-last)/1000):0;last=t;if(isPlaying())tick(dt,t/1000);if(!ended)rafId=requestFrame(frame);};
   rafId=requestFrame(frame);
  },
  stop(message='document-ended'){if(ended)return;ended=true;if(rafId!==null)cancelFrame?.(rafId);rafId=null;for(const slot of slots.values())cancel(slot,message);},
  stats(){const sorted=history.slice().sort((a,b)=>a-b),quantile=p=>sorted[Math.floor(sorted.length*p)]??null;return {enabled,cap:CAP,registered:slots.size,active:[...slots.values()].filter(v=>v.adapter.hasActor()).length,reserved:[...slots.values()].filter(v=>v.lease).length,pendingJobs:[...slots.values()].filter(v=>v.job).length,ended,running:running&&!ended,simulationHz:20,currentTier:'full-safety',futureTiers:tiers,frames:totals.frames,prepares:totals.prepares,cancellations:totals.cancellations,updates:totals.updates,admissionDispatchSamples:admissionHistory.length,admissionDispatchP95:admissionHistory.slice().sort((a,b)=>a-b)[Math.floor(admissionHistory.length*.95)]??null,cleanupSamples:cleanupHistory.length,cleanupP95:cleanupHistory.slice().sort((a,b)=>a-b)[Math.floor(cleanupHistory.length*.95)]??null,overheadSamples:history.length,overheadP50:quantile(.5),overheadP95:quantile(.95),overheadP99:quantile(.99),slots:[...slots.values()].map(v=>({id:v.id,phase:v.phase,reserved:!!v.lease,cancelled:!!v.lease?.cancelled}))};}
 };
}
const GEOGRAPHIC_NPC_PILOT=(()=>{
 const params=new URLSearchParams(location.search),enabled=params.get('layout')==='geographic'&&params.get('npcPilot')==='on';
 const s={enabled,status:enabled?'waiting-for-area':'disabled',reason:null,actor:null,admission:null,sourceVerified:false,pending:false,epoch:0,worker:null,walker:null,acc:0,retryAt:0,creates:0,cleans:0,ticks:0,cpu:[],logic:[],animation:[],validation:null,sourceBytes:0,initMs:0};
 const A=[2607.9972746621106,447.9458200369784],B=[2588.0090342339467,448.63156385643515],SPAWN=[2598.0031544480285,448.28869194670676],CELL='10_1.json';
 function reason(message){s.status='held';s.reason=message;}
 function inArea(){return BRICKELL_GEOGRAPHY.ready&&Math.hypot(P.x-SPAWN[0],P.z-SPAWN[1])<=80&&Math.abs(P.y-.06)<=8;}
 function ready(){return s.group?.userData.surfacesReady&&BRICKELL_GEOGRAPHY.floorData.has(CELL)&&BRICKELL_GEOGRAPHY.chunks.has(CELL)&&MAPPED_CITY.groups.has(CELL)&&MAPPED_CITY.colliders.has(CELL);}
 function boxes(full=false){const out=[],seen=new Set(),add=q=>{if(q.geographicPilotBody||seen.has(q)||q.x1<2587||q.x0>2609||q.z1<446.8||q.z0>449.8)return;seen.add(q);out.push(q);};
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
  if(Math.abs(P.y-y)<2.5&&Math.hypot(P.x-p[0],P.z-p[1])<(spawn?6:shieldRadius(P)+1.05))return 'player-clearance';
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
 function clean(message){if(s.body){const i=solids.indexOf(s.body);if(i>=0)solids.splice(i,1);s.body=null;}s.visual=null;s.renderDistance=null;s.awareness=null;s.epoch++;s.cancelSource?.();s.pending=false;s.acc=0;
  const actor=s.actor;if(actor){actor.rig.root.parent?.remove(actor.rig.root);actor.rig.mixer?.stopAllAction();actor.rig.mixer?.uncacheRoot(actor.rig.root);CAST_RIGS.delete(actor.rig);DELETED_RIGS.delete(actor.rig);
   for(const skeleton of actor.owned.skeletons){if(skeleton.dispose)skeleton.dispose();else skeleton.boneTexture?.dispose();}for(const geometry of actor.owned.geometries)geometry.dispose();for(const material of actor.owned.materials)material.dispose();for(const texture of actor.owned.textures)texture.dispose();s.actor=null;s.cleans++;}
  s.walker=null;s.staticBoxes=null;s.status=message;s.reason=null;
 }
 async function prepare(){
  if(s.pending||s.actor||s.fatal)return;s.pending=true;const epoch=s.epoch,started=performance.now();
  try{
   const occupied=dynamic(SPAWN,.06,true);if(occupied){reason('spawn:'+occupied);s.retryAt=performance.now()+1000;return;}
   if(!s.admission){const response=await fetch('config/pedestrian-admissions.json',{cache:'no-cache'});if(!response.ok)throw Error('admission-unavailable');const a=await response.json();if(epoch!==s.epoch||!inArea())return;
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
   s.strideScale=geographicPilotStrideScale(r);r.root.name='GeographicSingleNpcPilot';r.root.userData.geographicNpcPilot=true;r.root.visible=true;r.idleClip='idle';s.walker=createGeographicPilotWalker([A,B]);s.actor.yaw=s.walker.state.yaw;animateRig(r,s.actor,0,performance.now()/1000);s.previous={x:s.actor.x,z:s.actor.z,yaw:s.actor.yaw,distance:s.walker.state.distance};s.visual={...s.actor};s.awareness=createGeographicPilotAwareness([A,B]);s.body={x0:SPAWN[0]-.66,x1:SPAWN[0]+.66,z0:SPAWN[1]-.66,z1:SPAWN[1]+.66,y0:.06,h:1.91,geographicPilotBody:true};solids.push(s.body);s.creates++;s.status='active';s.reason=null;s.initMs=performance.now()-started;
  }catch(error){if(epoch===s.epoch){if(s.actor)clean('held');reason(error.message);s.fatal=true;}}
  finally{if(epoch===s.epoch)s.pending=false;}
 }
 function updateActor(dt,now){
  const started=performance.now();
  const actor=s.actor,near=boxes();
  if(!ready()){s.walker.hold();actor.vx=actor.vz=0;reason('streamed-geometry-unavailable');actor.rig.root.visible=false;if(s.body)s.body.h=0;animateRig(actor.rig,actor,dt,now);return;}
  const current=[actor.x,actor.z],present=physical(current,near),overlap=dynamic(current,actor.y);
  const hardHold=!present.ok||!!overlap;
  if(hardHold){s.walker.hold();actor.vx=actor.vz=0;reason(present.reason||overlap);s.acc=Math.min(.05,s.acc+dt);}
  else s.acc=Math.min(.1,s.acc+dt);let ticks=0;
  while(!hardHold&&s.acc>=.05&&ticks++<2){s.previous={x:actor.x,z:actor.z,yaw:s.walker.state.yaw,distance:s.walker.state.distance};s.acc-=.05;s.ticks++;const yielding=s.awareness.update(.05,s.walker.state,P);s.walker.advance(.05,(from,to)=>{const check=physical(to,near),blocked=check.ok?dynamic(to,check.y):check.reason;if(blocked){reason(blocked);return false;}return true;},yielding);}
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

 }
 function stats(){const cpu=s.cpu.slice().sort((a,b)=>a-b),logic=s.logic.slice().sort((a,b)=>a-b),animation=s.animation.slice().sort((a,b)=>a-b);return {scheduler:scheduler.stats(),enabled:s.enabled,status:s.status,reason:s.reason,actorCount:s.actor?1:0,castId:s.actor?.char||null,model:s.actor?.rig.glb?.report?.name||s.actor?.rig.char||null,clip:s.actor?.rig.curName||null,position:s.actor?[s.actor.x,s.actor.y,s.actor.z]:null,visualPosition:s.visual?[s.visual.x,s.visual.y,s.visual.z]:null,awareness:s.awareness?{...s.awareness.state}:null,bodyCount:s.body?1:0,mixerTimeScale:s.actor?.rig.mixer.timeScale??null,cadenceSpeed:s.cadenceSpeed??0,strideScale:s.strideScale??null,creates:s.creates,cleans:s.cleans,ticks:s.ticks,sourceVerified:s.sourceVerified,sourceBytes:s.sourceBytes,initMs:s.initMs,validation:s.validation,walker:s.walker?JSON.parse(JSON.stringify(s.walker.state)):null,logicP95:logic[Math.floor(logic.length*.95)]??null,animationP95:animation[Math.floor(animation.length*.95)]??null,cpuSamples:cpu.length,cpuP50:cpu[Math.floor(cpu.length*.5)]??null,cpuP95:cpu[Math.floor(cpu.length*.95)]??null,cpuP99:cpu[Math.floor(cpu.length*.99)]??null,owned:s.actor?{geometries:s.actor.owned.geometries.size,materials:s.actor.owned.materials.size,skeletons:s.actor.owned.skeletons.size,textures:s.actor.owned.textures.size}:null};}
 const scheduler=createGeographicPopulationScheduler({enabled});
 scheduler.register('B1',{
  eligibility:()=>!inArea()?'outside-area':isDeletedCharacter('civ_m1')?'civilian-deleted':null,
  hasActor:()=>!!s.actor,occupied:()=>!!(s.actor||s.pending||s.body),
  canPrepare:()=>!s.pending&&!s.fatal&&performance.now()>=s.retryAt,
  prepare,clean,update:updateActor,status:()=>s.status,fail:error=>{reason(error.message);s.fatal=true;}
 });
 const step=(dt,now)=>scheduler.tick(dt,now);
 CC_GAME.npcPilotStats=stats;
 if(enabled){scheduler.start({requestFrame:requestAnimationFrame,cancelRequest:cancelAnimationFrame,isPlaying:()=>game.state==='playing'});addEventListener('pagehide',()=>scheduler.stop(),{once:true});}
 return {stats,step};
})();
// End Phase 4A single-NPC pilot.
