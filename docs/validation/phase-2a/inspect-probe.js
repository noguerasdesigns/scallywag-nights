// Inspection-only private-closure access in a save-isolated in-memory document.
window.__architectureAudit={
 ready:async()=>{await CC_GAME.spawnOnSkydeck();game.state='paused';},
 view:async(id)=>{
  const entry=GROUND_FLOORS.byBuilding.get(id),file=entry.cell,content=await geographicJSON('geodata/density/'+file),q=content.buildings.find(q=>q.id===id),spec=entry.lobby||WALKIN_STORES.byBuilding.get(id);
  if(portPointInGeometry(...q.center,BRICKELL_GEOGRAPHY.data.portLand))await buildPortMiami();
  let origin,u,inward;if(spec){({origin,u,inward}=spec);}else{const ring=q.footprint.coordinates[0],a=ring[0],b=ring[1],len=Math.hypot(b[0]-a[0],b[1]-a[1]);origin=[(a[0]+b[0])/2,(a[1]+b[1])/2];u=[(b[0]-a[0])/len,(b[1]-a[1])/len];inward=[-u[1],u[0]];if(!portPointInGeometry(origin[0]+inward[0]*.2,origin[1]+inward[1]*.2,q.footprint))inward=inward.map(v=>-v);}
  Object.assign(P,{x:origin[0]-inward[0]*6,z:origin[1]-inward[1]*6,y:.07,vx:0,vz:0,vy:0,inside:null,flying:false,grounded:true});await streamBrickell(P.x,P.z);updateGeographicInfill(P.x,P.z);rig.root.visible=false;
  GROUND_FLOORS.nextStream=0;updateWalkInStores(0);for(let i=0;i<40;i++){updateWalkInStores(1/60);await new Promise(requestAnimationFrame);}
  setHour(13);camera.position.set(origin[0]-inward[0]*8+u[0]*5,2.25,origin[1]-inward[1]*8+u[1]*5);camera.lookAt(origin[0]+inward[0]*1.5,2.6,origin[1]+inward[1]*1.5);
  const state=spec&&WALKIN_STORES.instances.get(spec.id),windowMat=groundFloorMaterials().window;
  return {id,center:q.center,footprint:q.footprint,height:q.height,facadeIndex:q.style,baseCategory:entry.category,categorySource:entry.categorySource,baseHeight:entry.height,lobby:spec?{id:spec.id,name:spec.name,width:spec.width,depth:spec.depth,height:spec.height}:null,lobbyInstalled:!!state,sideWindowMaterial:{transparent:windowMat.transparent,opacity:windowMat.opacity},sourcePreserved:true,fixture:'day13 camera and detached local player approach; existing stream/interior functions; isolated saves'};
 }
};
