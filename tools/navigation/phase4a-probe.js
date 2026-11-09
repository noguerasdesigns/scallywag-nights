// Isolated QA injection only. No runtime import, NPC creation, route admission or save access.
window.__phase4aSweep=async function(route){
 const [a,b]=route.routeWorldXZ,mid=route.proposedSpawnXZ,start=performance.now();
 await window.__phase1cProbe.stream([mid[0],.06,mid[1]]);
 window.__phase1cProbe.move([mid[0],.06,mid[1]]);
 const keys=new Set();for(const p of [a,b,mid])keys.add(Math.floor(p[0]/250)+'_'+Math.floor(p[1]/250)+'.json');
 const chunks=[];for(const key of keys){const promise=BRICKELL_GEOGRAPHY.chunks.get(key),group=promise?await promise:null;chunks.push({key,loaded:!!group,surfacesReady:!!group?.userData.surfacesReady,floorData:BRICKELL_GEOGRAPHY.floorData.has(key),mappedColliderIndex:MAPPED_CITY.colliders.has(key),mappedGroup:MAPPED_CITY.groups.has(key)});}
 // Include installed door/shell/detail furniture in the detached collider set. No door is opened for the probe.
 for(const {spec,parent}of GROUND_FLOORS.pending.values())if(Math.hypot(mid[0]-spec.origin[0],mid[1]-spec.origin[1])<40&&!WALKIN_STORES.instances.has(spec.id))installArchitecturalLobby(spec,parent);
 for(const state of WALKIN_STORES.instances.values())if(Math.hypot(mid[0]-state.spec.origin[0],mid[1]-state.spec.origin[1])<40&&!state.detail)buildStoreDetail(state);
 const original=solids.slice(),boxes=[],seen=new Set(),add=(q,owner)=>{if(seen.has(q)||q.x1<Math.min(a[0],b[0])-3||q.x0>Math.max(a[0],b[0])+3||q.z1<Math.min(a[1],b[1])-3||q.z0>Math.max(a[1],b[1])+3)return;seen.add(q);boxes.push({...q,__qaOwner:owner});};
 for(const q of original)add(q,'installed-solid');for(const [key,list]of MAPPED_CITY.colliders)for(const q of list)add(q,'mapped:'+key);
 for(const chunk of GEOGRAPHIC_INFILL.chunks.values())for(const q of chunk.colliders)add(q,'infill:'+chunk.key);
 for(const state of WALKIN_STORES.instances.values())for(const q of [...state.colliders,...state.detailColliders,...state.nextDoorBoxes||[]])add(q,'store:'+state.spec.id);
 const count=Math.ceil(Math.hypot(b[0]-a[0],b[1]-a[1])/.15),row={id:route.id,osmWayId:route.osmWayId,runtimeEligible:false,chunks,bodyRadius:.6,bodyHeight:1.85,spacingMetres:Math.hypot(b[0]-a[0],b[1]-a[1])/count,centreSamples:0,supportSamples:0,unsupported:0,bodyContacts:0,lowHeadroom:0,stepDiscontinuities:0,maxSweepCorrection:0,floorHeights:[],examples:[],turnarounds:[],spawn:null,nearbyColliderCount:boxes.length};
 let feet=.06,previousFloor=null;
 for(let i=0;i<=count;i++){
  const t=i/count,x=a[0]+(b[0]-a[0])*t,z=a[1]+(b[1]-a[1])*t,y=CC_GAME.portGroundAt(x,z,feet);row.centreSamples++;
  const supported=y!==null;row.supportSamples++;if(!supported)row.unsupported++;else{feet=y;if(!row.floorHeights.includes(y))row.floorHeights.push(y);if(previousFloor!==null&&Math.abs(y-previousFloor)>STEP+.01)row.stepDiscontinuities++;previousFloor=y;}
  // Check footprint support, including turn disks, in eight directions at the full body radius.
  let rimUnsupported=0;for(let k=0;k<8;k++){const h=CC_GAME.portGroundAt(x+Math.cos(k*Math.PI/4)*.6,z+Math.sin(k*Math.PI/4)*.6,feet);row.supportSamples++;if(h===null||Math.abs(h-feet)>STEP+.01){row.unsupported++;rimUnsupported++;}}
  const actor={x,y:feet,z,vx:0,vz:0,vy:0,scale:1,grounded:true},contacts=[];let headroom=0,correction=0;
  solids.length=0;for(const q of boxes)solids.push(q);
  try{
   for(const q of boxes){const dx=x-clamp(x,q.x0,q.x1),dz=z-clamp(z,q.z0,q.z1),distance=q.storeShape?storeDistanceSquared(q,x,z):dx*dx+dz*dz;
    if(distance<.615*.615&&q.h>feet+STEP&&(q.y0??0)<feet+1.85){contacts.push(q.__qaOwner);if(q.y0!==undefined&&q.y0>feet+.01)headroom++;}}
   for(const direction of [-1,1]){const j=Math.max(0,Math.min(count,i+direction)),nx=a[0]+(b[0]-a[0])*j/count,nz=a[1]+(b[1]-a[1])*j/count,res=resolveWalls({...actor},nx,nz,feet);correction=Math.max(correction,Math.hypot(res[0]-nx,res[1]-nz));}
  }finally{solids.length=0;for(const q of original)solids.push(q);}
  if(contacts.length)row.bodyContacts++;if(headroom)row.lowHeadroom++;row.maxSweepCorrection=Math.max(row.maxSweepCorrection,correction);
  if((!supported||rimUnsupported||contacts.length||correction>.03)&&row.examples.length<5)row.examples.push({xz:[x,z],feet,supported,rimUnsupported,colliderOwners:[...new Set(contacts)],correction});
  if(i===0||i===count)row.turnarounds.push({xz:[x,z],feet,supported,rimUnsupported,bodyContact:contacts.length>0,lowHeadroom:headroom>0});
  if(i%80===0)await new Promise(requestAnimationFrame);
 }
 // Independent stationary spawn sweep at the exact source midpoint.
 const spawnFeet=CC_GAME.portGroundAt(mid[0],mid[1],feet),spawnOwners=[];
 for(const q of boxes){const dx=mid[0]-clamp(mid[0],q.x0,q.x1),dz=mid[1]-clamp(mid[1],q.z0,q.z1),distance=q.storeShape?storeDistanceSquared(q,mid[0],mid[1]):dx*dx+dz*dz;if(distance<.615*.615&&q.h>(spawnFeet??feet)+STEP&&(q.y0??0)<(spawnFeet??feet)+1.85)spawnOwners.push(q.__qaOwner);}
 row.spawn={xz:mid,feet:spawnFeet,supported:spawnFeet!==null,colliderOwners:[...new Set(spawnOwners)],approved:false};
 row.physicalStatus=row.unsupported||row.bodyContacts||row.lowHeadroom||row.stepDiscontinuities||row.maxSweepCorrection>.03||chunks.some(q=>!q.loaded||!q.surfacesReady||!q.floorData)?'HELD-physical-findings':'sampled-physical-pass-access-and-connectors-still-held';row.elapsedMs=performance.now()-start;
 return row;
};
