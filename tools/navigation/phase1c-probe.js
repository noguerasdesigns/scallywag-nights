// Injected into a separate in-memory test document only; never included by the game bundler.
let phase1cLastRenderCpuMs=0;
function phase1cStats(){
 const heap=performance.memory?.usedJSHeapSize??null,buffers=new Set(),visibleBuffers=new Set(),geometry=new Set();
 function addArray(a,visible){const array=a?.array||a?.data?.array;if(array?.buffer){buffers.add(array.buffer);if(visible)visibleBuffers.add(array.buffer);}}
 function visit(root){root.traverse(o=>{if(!o.geometry)return;geometry.add(o.geometry);let visible=true;for(let p=o;p;p=p.parent)if(!p.visible){visible=false;break;}for(const a of Object.values(o.geometry.attributes))addArray(a,visible);if(o.geometry.index)addArray(o.geometry.index,visible);if(o.instanceMatrix)addArray(o.instanceMatrix,visible);});}
 visit(scene);for(const template of GEOGRAPHIC_INFILL.templates.values())visit(template);
 let floorReferences=0;const uniqueFloors=new Set();for(const triangles of BRICKELL_GEOGRAPHY.floorGrid.values()){floorReferences+=triangles.length;for(const t of triangles)uniqueFloors.add(t);}
 return {chunks:BRICKELL_GEOGRAPHY.chunks.size,floorTiles:BRICKELL_GEOGRAPHY.floorData.size,mappedChunks:MAPPED_CITY.groups.size,geometries:renderer.info.memory.geometries,textures:renderer.info.memory.textures,programs:renderer.info.programs.length,fullFrameDrawCalls:renderer.info.render.calls,fullFrameTriangles:renderer.info.render.triangles,lastRenderCpuMs:+phase1cLastRenderCpuMs.toFixed(2),heapUsedBytes:heap,heapLimitBytes:performance.memory?.jsHeapSizeLimit??null,uniqueGeometryObjects:geometry.size,uniqueGeometryBufferBytes:[...buffers].reduce((a,b)=>a+b.byteLength,0),visibleGeometryBufferBytes:[...visibleBuffers].reduce((a,b)=>a+b.byteLength,0),floorGridCells:BRICKELL_GEOGRAPHY.floorGrid.size,floorTriangleReferences:floorReferences,uniqueFloorTriangles:uniqueFloors.size,mappedColliderCells:MAPPED_CITY.colliders.size,mappedColliderRecords:[...MAPPED_CITY.colliders.values()].reduce((a,b)=>a+b.length,0),pixelRatio:renderer.getPixelRatio(),canvasPixels:[renderer.domElement.width,renderer.domElement.height],effectScale:FX?.scale??null,heapMetric:performance.memory?'Chromium estimate; may include shared contexts and pending GC':'unavailable'};
}
window.__phase1cProbe={
 initialize:async()=>{await CC_GAME.spawnOnSkydeck();game.state='paused';const original=renderFrame;renderer.info.autoReset=false;renderFrame=function(t){renderer.info.reset();const start=performance.now();const result=original(t);phase1cLastRenderCpuMs=performance.now()-start;return result;};const style=document.createElement('style');style.textContent='#menu,#pause,#hud,#gameHud,#scallywagShuttle,#areaTravelButton,#inventoryShortcut,#playMenuBtn{display:none!important}';document.head.appendChild(style);},
 actorSnapshot:()=>JSON.stringify([P,...enemies,...CIVS,...COPS].map(a=>[a.x,a.y,a.z,a.hp,a.char])),
 move:p=>{camera.position.set(p[0]+18,p[1]+28,p[2]+35);camera.lookAt(p[0],p[1]+2,p[2]);},
 stream:async p=>{await streamBrickell(p[0],p[2]);updateGeographicInfill(p[0],p[2]);for(const [key,promise]of BRICKELL_GEOGRAPHY.chunks){const [x,z]=key.replace('.json','').split('_').map(Number),group=await promise;group.visible=Math.abs(x*250+125-p[0])<900&&Math.abs(z*250+125-p[2])<900;}},
 stats:phase1cStats,
 physical:async function(test){
  const row={id:test.id,scope:test.scope,bodyRadius:shieldRadius({scale:1}),bodyHeight:shieldHeight({scale:1}),samples:0,blocked:0,unsupported:0,lowHeadroom:0,stepDiscontinuities:0,maxCorrectionMetres:0,examples:[],missingRoomStates:0};let cell=null,lastFloor=null,currentFeet=test.feetReference??.06;
  for(let segment=0;segment<test.points.length-1;segment++){
   const a=test.points[segment],b=test.points[segment+1],length=Math.hypot(b[0]-a[0],b[1]-a[1]),n=Math.max(1,Math.ceil(length/.15));
   for(let i=0;i<n;i++){
    const x=a[0]+(b[0]-a[0])*i/n,z=a[1]+(b[1]-a[1])*i/n,nx=a[0]+(b[0]-a[0])*(i+1)/n,nz=a[1]+(b[1]-a[1])*(i+1)/n,key=Math.floor(x/250)+','+Math.floor(z/250);
    if(key!==cell){await this.stream([x,.04,z]);cell=key;}
    const reference=currentFeet,floor=test.supportKind==='authored-solid-floor'?groundAt(x,z,reference):CC_GAME.portGroundAt(x,z,reference),nextFloor=test.supportKind==='authored-solid-floor'?groundAt(nx,nz,reference):CC_GAME.portGroundAt(nx,nz,reference),feet=floor??currentFeet,actor={x,y:feet,z,vx:0,vz:0,vy:0,scale:1,grounded:true};
    if(floor===null||nextFloor===null||test.supportKind==='authored-solid-floor'&&floor<reference-STEP)row.unsupported++;if(lastFloor!==null&&floor!==null&&Math.abs(floor-lastFloor)>STEP+.01){row.stepDiscontinuities++;row.stepExamples=row.stepExamples||[];if(row.stepExamples.length<3)row.stepExamples.push({worldXZ:[x,z],previousFloor:lastFloor,currentFloor:floor,delta:floor-lastFloor});}lastFloor=floor;currentFeet=feet;
    // Use actual installed room geometry/furniture and actual door controller, with the detached probe only.
    for(const {spec,parent}of GROUND_FLOORS.pending.values())if(Math.hypot(x-spec.origin[0],z-spec.origin[1])<18&&!WALKIN_STORES.instances.has(spec.id))installArchitecturalLobby(spec,parent);
    for(const state of WALKIN_STORES.instances.values())if(Math.hypot(x-state.spec.origin[0],z-state.spec.origin[1])<18){if(!state.detail)buildStoreDetail(state);storeDoorState(state,[actor],length/n/1.6);updateStoreLeaves(state);}
    const original=solids.slice(),chosen=[],seen=new Set(),add=(box,ref)=>{if(seen.has(box)||box.x1<x-5||box.x0>x+5||box.z1<z-5||box.z0>z+5)return;seen.add(box);chosen.push({...box,__probeRef:ref});};
    for(const box of original)add(box,'installed-solid');
    for(const [file,boxes]of MAPPED_CITY.colliders){const [cx,cz]=file.replace('.json','').split('_').map(Number);if(Math.abs(cx-Math.floor(x/250))<=1&&Math.abs(cz-Math.floor(z/250))<=1)for(const box of boxes)add(box,'mapped:'+file);}
    for(const chunk of GEOGRAPHIC_INFILL.chunks.values()){const [cx,cz]=chunk.key.split(',').map(Number);if(Math.abs(cx-Math.floor(x/250))<=1&&Math.abs(cz-Math.floor(z/250))<=1)for(const box of chunk.colliders)add(box,'infill:'+chunk.key);}
    for(const state of WALKIN_STORES.instances.values())if(Math.hypot(x-state.spec.origin[0],z-state.spec.origin[1])<30)for(const box of [...state.colliders,...state.detailColliders,...state.nextDoorBoxes||[]])add(box,'store:'+state.spec.id);
    // Synchronous fixture-only collider swap; no frame or live actor can observe this temporary probe array.
    solids.length=0;for(const box of chosen)solids.push(box);
    try{
     const actual=resolveWalls(actor,nx,nz,feet),correction=Math.hypot(actual[0]-nx,actual[1]-nz);row.maxCorrectionMetres=Math.max(row.maxCorrectionMetres,correction);
     const ceiling=shieldCeiling(actor,feet+.2);if(ceiling<feet+.199)row.lowHeadroom++;
     if(correction>.03){row.blocked++;if(row.examples.length<4)row.examples.push({worldXZ:[x,z],wantedXZ:[nx,nz],actualXZ:actual,feet,nearbyColliderRefs:[...new Set(chosen.filter(q=>q.h>feet+STEP&&(q.y0??0)<feet+1.85).map(q=>q.__probeRef))].slice(0,8)});}
    }finally{solids.length=0;for(const box of original)solids.push(box);}
    row.samples++;if(row.samples%80===0)await new Promise(resolve=>requestAnimationFrame(resolve));
   }
  }
  row.maxCorrectionMetres=+row.maxCorrectionMetres.toFixed(4);row.status=row.blocked||row.unsupported||row.lowHeadroom||row.stepDiscontinuities?'held-findings':'representative-physical-pass';row.runtimeEligible=false;return row;
 }
};
