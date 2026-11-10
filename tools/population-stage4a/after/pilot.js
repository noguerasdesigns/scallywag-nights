// Begin Phase 4A single-NPC pilot.
// Default-off, two exact reviewed sidewalk pockets; unrelated production systems are protected.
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
 const CAP=3,AREA_LIMITS=Object.freeze({Brickell:2,Downtown:1}),slots=new Map(),history=[],admissionHistory=[],cleanupHistory=[],totals={frames:0,prepares:0,cancellations:0,updates:0},tiers=Object.freeze({nearHz:20,middleHz:10,farHz:10});
 let ended=false,rafId=null,cancelFrame=null,last=0,running=false,admissionOwner=null;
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
   if(slot.lease){if(slot.lease.cancelled)slot.phase='cancelling';continue;}
   if(!a.hasActor()){
    if(admissionOwner||!a.canPrepare())continue;
    const reservation=a.spawnReservation?.();if(reservation&&[...slots.values()].some(other=>other!==slot&&other.lease?.reservation&&Math.abs(reservation.y-other.lease.reservation.y)<2.5&&Math.hypot(reservation.x-other.lease.reservation.x,reservation.z-other.lease.reservation.z)<reservation.radius+other.lease.reservation.radius)){slot.phase='reserved-space-blocked';continue;}
    const lease={cancelled:false,reservation};slot.lease=lease;admissionOwner=slot;slot.cleaned=false;slot.phase='admitting';totals.prepares++;
    // Reserve before any asynchronous work. No second activation can use an unsettled lease.
    const timeout=setTimeout(()=>{if(slot.lease===lease){cancel(slot,'admission-timeout');a.fail(Error('admission-timeout'));}},90000);
    let job;const dispatchStart=clock();try{job=a.prepare();}catch(error){a.fail(error);}finally{const ms=clock()-dispatchStart;admissionMs+=ms;sample(admissionHistory,ms);}
    slot.job=Promise.resolve(job).catch(error=>{if(!lease.cancelled)a.fail(error);}).finally(()=>{
     clearTimeout(timeout);if(admissionOwner===slot)admissionOwner=null;
     if(slot.lease===lease){slot.lease=null;slot.job=null;slot.phase=ended?'document-ended':a.hasActor()?'active':'held';}
    });continue;
   }
   const start=clock();try{a.update(Math.min(.05,Math.max(0,dt)),now);}finally{actorMs+=clock()-start;}
   totals.updates++;slot.phase=a.status();
  }}finally{totals.frames++;sample(history,Math.max(0,clock()-begin-actorMs-admissionMs-cleanupMs));}
 }
 return {
  register(id,adapter,{area=null}={}){if(!enabled)return false;if(ended||slots.has(id)||slots.size>=CAP)throw Error('population-stage4a-slot-cap');if(area!==null&&(!Object.prototype.hasOwnProperty.call(AREA_LIMITS,area)||[...slots.values()].filter(v=>v.area===area).length>=AREA_LIMITS[area]))throw Error('population-stage4a-area-cap');slots.set(id,{id,area,adapter,phase:'dormant',lease:null,job:null,cleaned:false});return true;},
  tick,
  reservations(){return [...slots.values()].filter(s=>s.lease?.reservation).map(s=>({id:s.id,...s.lease.reservation}));},
  start({requestFrame,cancelRequest,isPlaying}){
   if(!enabled||ended||running)return;running=true;cancelFrame=cancelRequest;
   const frame=t=>{rafId=null;if(ended)return;const dt=last?Math.min(.05,(t-last)/1000):0;last=t;if(isPlaying())tick(dt,t/1000);if(!ended)rafId=requestFrame(frame);};
   rafId=requestFrame(frame);
  },
  stop(message='document-ended'){if(ended)return;ended=true;if(rafId!==null)cancelFrame?.(rafId);rafId=null;for(const slot of slots.values())cancel(slot,message);},
  stats(){const sorted=history.slice().sort((a,b)=>a-b),quantile=p=>sorted[Math.floor(sorted.length*p)]??null;return {enabled,cap:CAP,areaLimits:AREA_LIMITS,areas:Object.fromEntries(Object.keys(AREA_LIMITS).map(area=>[area,{registered:[...slots.values()].filter(v=>v.area===area).length,active:[...slots.values()].filter(v=>v.area===area&&v.adapter.hasActor()).length,reserved:[...slots.values()].filter(v=>v.area===area&&v.lease).length}])),registered:slots.size,admissionOwner:admissionOwner?.id??null,active:[...slots.values()].filter(v=>v.adapter.hasActor()).length,reserved:[...slots.values()].filter(v=>v.lease).length,pendingJobs:[...slots.values()].filter(v=>v.job).length,ended,running:running&&!ended,simulationHz:20,currentTier:'full-safety',futureTiers:tiers,frames:totals.frames,prepares:totals.prepares,cancellations:totals.cancellations,updates:totals.updates,admissionDispatchSamples:admissionHistory.length,admissionDispatchP95:admissionHistory.slice().sort((a,b)=>a-b)[Math.floor(admissionHistory.length*.95)]??null,cleanupSamples:cleanupHistory.length,cleanupP95:cleanupHistory.slice().sort((a,b)=>a-b)[Math.floor(cleanupHistory.length*.95)]??null,overheadSamples:history.length,overheadP50:quantile(.5),overheadP95:quantile(.95),overheadP99:quantile(.99),slots:[...slots.values()].map(v=>({id:v.id,phase:v.phase,reserved:!!v.lease,cancelled:!!v.lease?.cancelled,reservation:v.lease?.reservation??null}))};}
 };
}
function geographicPilotSquareIntersects(p,q,half=.675){
 const shape=q.storeShape,poly=shape?[[shape.x0,shape.z0],[shape.x1,shape.z0],[shape.x1,shape.z1],[shape.x0,shape.z1]].map(v=>storeWorld(shape.spec,...v)):[[q.x0,q.z0],[q.x1,q.z0],[q.x1,q.z1],[q.x0,q.z1]],axes=[[1,0],[0,1]];
 for(let i=0;i<2;i++){const a=poly[i],b=poly[i+1];axes.push([b[1]-a[1],a[0]-b[0]]);}
 for(const [x,z]of axes){if(!x&&!z)continue;const centre=p[0]*x+p[1]*z,extent=half*(Math.abs(x)+Math.abs(z)),values=poly.map(v=>v[0]*x+v[1]*z);if(centre+extent<=Math.min(...values)||centre-extent>=Math.max(...values))return false;}return true;
}
function geographicPilotPeerYield(id,actor,walker,peers,latch,dt){
 const threatened=peers.some(peer=>peer.id!==id&&Math.abs(peer.y-actor.y)<2.5&&Math.hypot(peer.x-actor.x,peer.z-actor.z)<3.2+walker.speed*.3);
 if(threatened){latch.blocked=true;latch.clearFor=0;}
 else if(latch.blocked){latch.clearFor+=Math.min(.05,dt);if(latch.clearFor>=.8){latch.blocked=false;latch.clearFor=0;}}
 return latch.blocked;
}
function geographicPilotSkinnedBounds(rig){
 rig.root.updateMatrixWorld(true);const inverse=rig.root.matrixWorld.clone().invert(),bounds=new THREE.Box3(),p=new THREE.Vector3(),bind=new THREE.Vector3(),matrix=new THREE.Matrix4();let radius=0,finite=true,vertices=0;
 function read(a,i,k){const v=[a.getX,a.getY,a.getZ,a.getW][k].call(a,i),array=a.array||a.data.array;if(!a.normalized)return v;if(array instanceof Int16Array)return Math.max(-1,v/32767);if(array instanceof Uint16Array)return v/65535;if(array instanceof Uint8Array)return v/255;if(array instanceof Int8Array)return Math.max(-1,v/127);return v;}
 rig.glb.holder.traverse(o=>{if(!o.isSkinnedMesh)return;o.skeleton.update();const g=o.geometry.attributes;for(let i=0;i<g.position.count;i++){bind.set(read(g.position,i,0),read(g.position,i,1),read(g.position,i,2)).applyMatrix4(o.bindMatrix);p.set(0,0,0);for(let k=0;k<4;k++){const weight=read(g.skinWeight,i,k);if(weight){matrix.fromArray(o.skeleton.boneMatrices,read(g.skinIndex,i,k)*16);p.addScaledVector(bind.clone().applyMatrix4(matrix),weight);}}p.applyMatrix4(o.bindMatrixInverse).applyMatrix4(o.matrixWorld).applyMatrix4(inverse);vertices++;finite=finite&&[p.x,p.y,p.z].every(Number.isFinite);radius=Math.max(radius,Math.hypot(p.x,p.z));bounds.expandByPoint(p);}});
 return {ok:finite&&vertices>0&&radius<=.955&&bounds.min.x>=-.66&&bounds.max.x<=.66&&bounds.min.z>=-.66&&bounds.max.z<=.66&&bounds.max.y<=1.85&&bounds.min.y>=-.05,radius,min:bounds.min.toArray(),max:bounds.max.toArray(),vertices};
}
function createGeographicPedestrian(spec,enabled,peers){
 const s={enabled,status:enabled?'waiting-for-area':'disabled',reason:null,actor:null,admission:null,sourceVerified:false,pending:false,epoch:0,worker:null,walker:null,acc:0,retryAt:0,creates:0,cleans:0,ticks:0,cpu:[],logic:[],animation:[],validation:null,sourceBytes:0,initMs:0,requests:new Set(),constructionMs:0,cleanupMs:0,warmMs:0,bounds:null,exposurePending:false};
 const [A,B]=spec.route,SPAWN=spec.spawn,CELL=spec.cell,CAST=spec.cast,D2=spec.id==='D2',CONSERVATIVE=D2||spec.bodyProfile==='circular-buffer-v1',WARM=D2||spec.invisibleIdleWarmup===true,cx=Math.floor(SPAWN[0]/250),cz=Math.floor(SPAWN[1]/250),region=spec.bounds;
 const intersects=q=>!(q.x1<region[0]||q.x0>region[2]||q.z1<region[1]||q.z0>region[3]);
 async function fetchBytes(path){const controller=new AbortController();s.requests.add(controller);const timer=setTimeout(()=>controller.abort(),15000);try{const r=await fetch(path,{cache:'no-cache',signal:controller.signal});if(!r.ok)throw Error('source-unavailable:'+path);return await r.arrayBuffer();}finally{clearTimeout(timer);s.requests.delete(controller);}}
 function reason(message){s.status='held';s.reason=message;}
 function inArea(){return BRICKELL_GEOGRAPHY.ready&&Math.hypot(P.x-SPAWN[0],P.z-SPAWN[1])<=80&&Math.abs(P.y-.06)<=8;}
 function ready(){return s.group?.userData.surfacesReady&&BRICKELL_GEOGRAPHY.floorData.has(CELL)&&BRICKELL_GEOGRAPHY.chunks.has(CELL)&&MAPPED_CITY.groups.has(CELL)&&MAPPED_CITY.colliders.has(CELL);}
 function boxes(full=false){const __scope=P4.begin('broad',spec.id);try{const out=[],seen=new Set(),add=q=>{if(q===s.body||seen.has(q)||!intersects(q))return;seen.add(q);out.push(q);};
  for(const q of solids){P4.count('globalCandidates',spec.id);add(q);}
  // Full admission scans once; steady-state reads only the local cells plus retained static references.
  if(full){s.staticBoxes=[];for(const list of MAPPED_CITY.colliders.values())for(const q of list){add(q);if(intersects(q))s.staticBoxes.push(q);}for(const chunk of GEOGRAPHIC_INFILL.chunks.values())for(const q of chunk.colliders){add(q);if(intersects(q))s.staticBoxes.push(q);}}
  else{for(const q of s.staticBoxes||[])add(q);for(let x=cx-1;x<=cx+1;x++)for(let z=cz-1;z<=cz+1;z++){for(const q of MAPPED_CITY.colliders.get(x+'_'+z+'.json')||[])add(q);for(const q of GEOGRAPHIC_INFILL.chunks.get(x+','+z)?.colliders||[])add(q);}}
  for(const state of WALKIN_STORES.instances.values())if(Math.hypot(state.spec.origin[0]-SPAWN[0],state.spec.origin[1]-SPAWN[1])<40)for(const q of [...state.colliders,...state.detailColliders,...state.nextDoorBoxes||[]])add(q);P4.near(spec.id,out);return out;}finally{P4.end(__scope); }}
 function physical(p,nearby,buffered=false){const __scope=P4.begin('physical',spec.id);try{
  if(!ready())return {ok:false,reason:'streamed-geometry-unavailable'};
  const y=CC_GAME.portGroundAt(p[0],p[1],.06);if(y===null||Math.abs(y-.06)>.01)return {ok:false,reason:'floor-support-changed'};
  if(buffered&&!CONSERVATIVE){const h=.675,offsets=[[-h,-h],[0,-h],[h,-h],[h,0],[h,h],[0,h],[-h,h],[-h,0]];for(const [dx,dz]of offsets){const floor=CC_GAME.portGroundAt(p[0]+dx,p[1]+dz,.06);if(floor===null||Math.abs(floor-y)>.01)return {ok:false,reason:'passive-body-support-unavailable'};}const __static=P4.begin('static',spec.id);try{for(const q of nearby){P4.count('staticCandidates',spec.id);P4.count('headroom',spec.id);if(q.h>y+STEP&&(q.y0??0)<y+1.85&&geographicPilotSquareIntersects(p,q))return {ok:false,reason:'passive-body-contact'};}}finally{P4.end(__static);}return {ok:true,y};}
  const radius=buffered?.955:.6,contact=buffered?.955:.615,rims=buffered?16:8;
  for(let k=0;k<rims;k++){const h=CC_GAME.portGroundAt(p[0]+Math.cos(k*Math.PI*2/rims)*radius,p[1]+Math.sin(k*Math.PI*2/rims)*radius,.06);if(h===null||Math.abs(h-y)>.01)return {ok:false,reason:'footprint-support-unavailable'};}
  const __static=P4.begin('static',spec.id);try{for(const q of nearby){P4.count('staticCandidates',spec.id);P4.count('headroom',spec.id);if(q.h<=y+STEP||(q.y0??0)>=y+1.85)continue;P4.count('narrowDistances',spec.id);const dx=p[0]-clamp(p[0],q.x0,q.x1),dz=p[1]-clamp(p[1],q.z0,q.z1),d=q.storeShape?storeDistanceSquared(q,p[0],p[1]):dx*dx+dz*dz;
   if(d<contact*contact)return {ok:false,reason:q.y0>y+.01?'headroom-obstructed':'wall-or-furniture-contact'};}}finally{P4.end(__static);}
  return {ok:true,y};
 }finally{P4.end(__scope); }}
 function dynamic(p,y,spawn=false){const __scope=P4.begin('dynamic',spec.id);try{
  if(Math.abs(P.y-y)<2.5&&Math.hypot(P.x-p[0],P.z-p[1])<(spawn?6:shieldRadius(P)+1.05))return 'player-clearance';
  const actors=new Set([...enemies,...CIVS,...COPS,...BOSSES.flatMap(b=>b.crew||[]),...Object.values(TW.cast||{}),...TW.ofs||[]]);
  for(const r of CAST_RIGS)if(r!==s.actor?.rig&&r.root.parent&&r.root.visible){const p0=r.root.getWorldPosition(new THREE.Vector3());actors.add({x:p0.x,y:p0.y,z:p0.z,scale:1});}
  for(const u of POLICE_WORLD.command?.units||[])actors.add({...u,scale:1,bodyRadius:u.bodyRadius||1});
  for(const e of actors){if(!e||e===s.actor||e.deletedCast||e.rig?.root.visible===false||!Number.isFinite(e.x)||!Number.isFinite(e.z))continue;if(Math.abs((e.y??0)-y)<2.5&&Math.hypot(e.x-p[0],e.z-p[1])<.75+(e.bodyRadius||shieldRadius(e)))return 'actor-clearance';}
  const __peer=P4.begin('dynamicPeer',spec.id);try{for(const peer of peers()){P4.count('dynamicPeerCandidates',spec.id);if(peer.id!==spec.id&&Math.abs(peer.y-y)<2.5&&Math.hypot(peer.x-p[0],peer.z-p[1])<(spawn?2.0:1.95))return 'peer-clearance';}}finally{P4.end(__peer);}
  return null;
 }finally{P4.end(__scope); }}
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
   if(!s.admission){const registry=JSON.parse(new TextDecoder().decode(await fetchBytes('config/pedestrian-admissions.json')));if(epoch!==s.epoch||!inArea())return;
    const a=registry.records?.[spec.id];if(registry.version!==2||registry.globalMaxNPCs!==3||!a)throw Error('admission-outside-approved-scope');
    const bytes=new TextEncoder().encode(JSON.stringify(a)),hash=[...new Uint8Array(await crypto.subtle.digest('SHA-256',bytes))].map(v=>v.toString(16).padStart(2,'0')).join('');
    if(epoch!==s.epoch||!inArea())return;
    if(hash!==spec.admissionHash||a.policyVersion!=='PUBLIC_SIDEWALK_LOCAL_V1'||a.maxNPCs!==1||a.castId!==CAST||a.crs!==BRICKELL_GEOGRAPHY.data.crs)throw Error('admission-outside-approved-scope');s.admission=a;}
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
   s.strideScale=geographicPilotStrideScale(r);r.root.name=D2?'GeographicDowntownNpcPilot':'GeographicSingleNpcPilot';r.root.userData.populationSlot=spec.id;r.root.userData.geographicNpcPilot=true;r.root.visible=!WARM;r.idleClip='idle';s.walker=createGeographicPilotWalker([A,B]);s.actor.yaw=s.walker.state.yaw;animateRig(r,s.actor,0,performance.now()/1000);s.previous={x:s.actor.x,z:s.actor.z,yaw:s.actor.yaw,distance:s.walker.state.distance};s.visual={...s.actor};s.awareness=createGeographicPilotAwareness([A,B]);s.constructionMs=performance.now()-constructionStart;
   if(WARM){r.root.visible=false;if(r.actions.idle)r.actions.idle.time=0;s.status='warming-idle';const warmStart=performance.now();for(let i=0;i<60;i++){animateRig(r,s.actor,1/60,performance.now()/1000);if(i%6===0)await new Promise(requestAnimationFrame);if(epoch!==s.epoch||!inArea()||isDeletedCharacter(CAST))return;}s.warmMs=performance.now()-warmStart;s.bounds=geographicPilotSkinnedBounds(r);if(!s.bounds.ok)throw Error('visible-skinned-bounds-unverified');}
   if(epoch!==s.epoch||!inArea())return;const expose=physical(SPAWN,boxes(),true),exposeBlocked=expose.ok?dynamic(SPAWN,expose.y,true):expose.reason;if(exposeBlocked){clean('held');reason('spawn:'+exposeBlocked);s.retryAt=performance.now()+1000;return;}r.root.visible=true;s.exposurePending=false;
   s.body={x0:SPAWN[0]-.66,x1:SPAWN[0]+.66,z0:SPAWN[1]-.66,z1:SPAWN[1]+.66,y0:.06,h:1.91,geographicPilotBody:true};solids.push(s.body);s.status='active';s.reason=null;s.initMs=performance.now()-started;
  }catch(error){if(epoch===s.epoch){if(s.actor)clean('held');reason(error.message);s.fatal=true;}}
  finally{if(epoch===s.epoch)s.pending=false;}
 }
 function updateActor(dt,now){const __scope=P4.begin('actor',spec.id);try{
  const started=performance.now();
  const actor=s.actor,near=boxes();
  if(!ready()){s.walker.hold();actor.vx=actor.vz=0;reason('streamed-geometry-unavailable');actor.rig.root.visible=false;if(WARM)s.exposurePending=true;if(s.body)s.body.h=0;animateRig(actor.rig,actor,dt,now);return;}
  if(WARM&&s.exposurePending){s.walker.hold();actor.vx=actor.vz=0;animateRig(actor.rig,actor,dt,now);const hit=physical([actor.x,actor.z],near,true),blocked=hit.ok?dynamic([actor.x,actor.z],actor.y):hit.reason;s.bounds=geographicPilotSkinnedBounds(actor.rig);if(blocked||!s.bounds.ok){reason(blocked||'visible-skinned-bounds-unverified');return;}s.exposurePending=false;actor.rig.root.visible=true;if(s.body)s.body.h=actor.y+1.85;return;}
  const current=[actor.x,actor.z],present=physical(current,near),overlap=dynamic(current,actor.y);
  const hardHold=!present.ok||!!overlap;
  if(hardHold){s.walker.hold();actor.vx=actor.vz=0;reason(present.reason||overlap);s.acc=Math.min(.05,s.acc+dt);}
  else s.acc=Math.min(.1,s.acc+dt);let ticks=0;
  while(!hardHold&&s.acc>=.05&&ticks++<2){s.previous={x:actor.x,z:actor.z,yaw:s.walker.state.yaw,distance:s.walker.state.distance};s.acc-=.05;s.ticks++;const yielding=s.awareness.update(.05,s.walker.state,P)||geographicPilotPeerYield(spec.id,s.actor,s.walker.state,peers(),s.peerLatch||(s.peerLatch={blocked:false,clearFor:0}),.05);s.walker.advance(.05,(from,to)=>{const check=physical(to,near),blocked=check.ok?dynamic(to,check.y):check.reason;if(blocked){reason(blocked);return false;}return true;},yielding);}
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

 }finally{P4.end(__scope); }}
 function stats(){const cpu=s.cpu.slice().sort((a,b)=>a-b),logic=s.logic.slice().sort((a,b)=>a-b),animation=s.animation.slice().sort((a,b)=>a-b);return {id:spec.id,visible:!!s.actor?.rig.root.visible,bounds:s.bounds,constructionMs:s.constructionMs,warmMs:s.warmMs,cleanupMs:s.cleanupMs,enabled:s.enabled,status:s.status,reason:s.reason,actorCount:s.actor?1:0,castId:s.actor?.char||null,model:s.actor?.rig.glb?.report?.name||s.actor?.rig.char||null,clip:s.actor?.rig.curName||null,position:s.actor?[s.actor.x,s.actor.y,s.actor.z]:null,visualPosition:s.visual?[s.visual.x,s.visual.y,s.visual.z]:null,awareness:s.awareness?{...s.awareness.state}:null,bodyCount:s.body?1:0,mixerTimeScale:s.actor?.rig.mixer.timeScale??null,cadenceSpeed:s.cadenceSpeed??0,strideScale:s.strideScale??null,creates:s.creates,cleans:s.cleans,ticks:s.ticks,sourceVerified:s.sourceVerified,sourceBytes:s.sourceBytes,initMs:s.initMs,validation:s.validation,walker:s.walker?JSON.parse(JSON.stringify(s.walker.state)):null,logicP95:logic[Math.floor(logic.length*.95)]??null,animationP95:animation[Math.floor(animation.length*.95)]??null,cpuSamples:cpu.length,cpuP50:cpu[Math.floor(cpu.length*.5)]??null,cpuP95:cpu[Math.floor(cpu.length*.95)]??null,cpuP99:cpu[Math.floor(cpu.length*.99)]??null,owned:s.actor?{geometries:s.actor.owned.geometries.size,materials:s.actor.owned.materials.size,skeletons:s.actor.owned.skeletons.size,textures:s.actor.owned.textures.size}:null};}
 return {spec,stats,step:updateActor,prepare,clean,state:s,adapter:{eligibility:()=>!inArea()?'outside-area':isDeletedCharacter(CAST)?'civilian-deleted':null,hasActor:()=>!!s.actor,occupied:()=>!!(s.actor||s.pending||s.body),canPrepare:()=>!s.pending&&!s.fatal&&performance.now()>=s.retryAt,prepare,clean,update:updateActor,status:()=>s.status,fail:error=>{reason(error.message);s.fatal=true;},spawnReservation:()=>({x:SPAWN[0],y:.06,z:SPAWN[1],radius:.955})}};
}
P4.install();
const GEOGRAPHIC_NPC_PILOT=(()=>{
 const enabled=new URLSearchParams(location.search).get('layout')==='geographic'&&new URLSearchParams(location.search).get('npcPilot')==='on',scheduler=createGeographicPopulationScheduler({enabled}),routes=new Map();
 const peers=()=>[...routes].flatMap(([id,r])=>r.state.actor&&r.state.body?.h>0?[{id,x:r.state.actor.x,y:r.state.actor.y,z:r.state.actor.z}]:[]).concat(scheduler.reservations());
 const specs=[{"id":"B1","route":[[2607.9972746621106,447.9458200369784],[2588.0090342339467,448.63156385643515]],"spawn":[2598.0031544480285,448.28869194670676],"cell":"10_1.json","cast":"civ_m1","admissionHash":"1b31d8a09bd27e1037b96a7a5895051ff9bdc5967c869078cd642358676ac7e2","bounds":[2587,446.8,2609,449.8]},{"id":"D2","route":[[2770.0321219331427,-691.0111815561431],[2769.485685021177,-711.0037153300609]],"spawn":[2769.75890347716,-701.007448443102],"cell":"11_-3.json","cast":"civ_m2","admissionHash":"e18bd42a5cd9bb75dd5ab85ddf1c599abdf9b38af76e3c205d43b2ed426102a8","bounds":[2766.485685021177,-714.0037153300609,2773.0321219331427,-688.0111815561431]},{"id":"B3","route":[[2601.672884924607,465.5054323146596],[2581.6897192736105,466.32585328272756]],"spawn":[2591.6813020991085,465.91564279869357],"cell":"10_1.json","cast":"civ_m2","admissionHash":"b0766bc87eca1770ae4049d1d630cd0b8c9dafa35366769756ab46e2ebb1cde0","bounds":[2578.6897192736105,462.5054323146596,2604.672884924607,469.32585328272756],"bodyProfile":"circular-buffer-v1","invisibleIdleWarmup":true}];
 for(const spec of specs){const route=createGeographicPedestrian(spec,enabled,peers);routes.set(spec.id,route);const eligibility=route.adapter.eligibility;route.adapter.eligibility=()=>eligibility()??(window.__p4selected.includes(spec.id)?null:'qa-condition-disabled');scheduler.register(spec.id,route.adapter,{area:spec.id==='D2'?'Downtown':'Brickell'});}
 function stats(id='B1'){const data=routes.get(id)?.stats()||{};return {...data,scheduler:scheduler.stats(),populationCount:[...routes.values()].filter(r=>r.state.actor).length,totalBodyCount:[...routes.values()].filter(r=>r.state.body).length};}
 const step=(dt,now)=>scheduler.tick(dt,now);CC_GAME.npcPilotStats=stats;CC_GAME.populationPilotStats=()=>({scheduler:scheduler.stats(),routes:[...routes.keys()].map(stats)});
 if(enabled){scheduler.start({requestFrame:requestAnimationFrame,cancelRequest:cancelAnimationFrame,isPlaying:()=>game.state==='playing'});addEventListener('pagehide',()=>scheduler.stop(),{once:true});}
 window.__p4routes=routes;window.__p4scheduler=scheduler;return {stats,step};
})();
// End Phase 4A single-NPC pilot.
