// Begin The Outlanders uploaded cast and local residents.
// Only these four owner-requested characters; no citywide/legacy population activation.
const THE_OUTLANDERS_GROUP_ID=(()=>{
 let groups;try{groups=JSON.parse(localStorage.getItem('scally_cc_groups_v1')||'{}');if(!groups||Array.isArray(groups)||typeof groups!=='object')throw Error();}catch{return 'the-outlanders';}const normalize=s=>String(s||'').toLowerCase().replace(/[^a-z0-9]/g,'');
 let id=Object.keys(groups).find(k=>['theoutlanders','outlanders'].includes(normalize(groups[k].name)))||'the-outlanders';let suffix=0;while(groups[id]&&!['theoutlanders','outlanders'].includes(normalize(groups[id].name)))id='the-outlanders-uploads-'+(++suffix);
 if(!localStorage.getItem('scally_the_outlanders_uploads_v1')){
  if(!groups[id])groups[id]={id,name:'The Outlanders',type:'gang',color:'#9c947c',style:'original',turf:5,deployed:true,bio:'All neighborhoods / waterfront edges · scattered waterfront locations. Four uploaded The Outlanders characters.',geographicHome:'All neighborhoods / waterfront edges'};
  for(const charId of Object.keys(THE_OUTLANDERS_CAST))if(!Object.prototype.hasOwnProperty.call(CAST_AFFILIATIONS,charId))CAST_AFFILIATIONS[charId]=id;
  localStorage.setItem('scally_cc_groups_v1',JSON.stringify(groups));localStorage.setItem(CAST_GROUP_STORE,JSON.stringify(CAST_AFFILIATIONS));localStorage.setItem('scally_the_outlanders_uploads_v1',id);
 }else id=localStorage.getItem('scally_the_outlanders_uploads_v1');
 for(const charId of Object.keys(THE_OUTLANDERS_CAST))CHAR_DB[charId].group=castGroupInfo(CC_GAME.castGroup(charId))?.name||'No group';return id;
})();
const THE_OUTLANDERS_RESIDENTS=(()=>{
 const actors=new Map(),errors=new Map();let site=null,siteJob=null,pending=null,loaded=new Map(),epoch=0,lastReview=0,eligible=false;
 const ids=Object.keys(THE_OUTLANDERS_CAST),safe=id=>!isDeletedCharacter(id)&&CC_GAME.castGroup(id)===THE_OUTLANDERS_GROUP_ID;
 function groupEnabled(){let groups={};try{groups=JSON.parse(localStorage.getItem('scally_cc_groups_v1')||'{}');}catch{}return !!groups[THE_OUTLANDERS_GROUP_ID]&&groups[THE_OUTLANDERS_GROUP_ID].deployed!==false;}
 function position(id){const saved=CHARACTER_PLACEMENT.records['outlanders-home:'+id];return saved&&!saved.deleted?[saved.x,saved.z]:site?.members.find(m=>m.id===id)?.xz;}
 function member(id){return site?.members.find(m=>m.id===id);}
 function cell(id){const p=position(id);return p?Math.floor(p[0]/250)+'_'+Math.floor(p[1]/250)+'.json':member(id)?.cell;}
 function within(id){const p=position(id);return p&&Math.hypot(P.x-p[0],P.z-p[1])<75&&Math.abs(P.y-.06)<8;}
 function ready(id){const key=cell(id),entry=loaded.get(id);return !!(site&&entry?.group?.userData.surfacesReady&&entry.promise===BRICKELL_GEOGRAPHY.chunks.get(key)&&BRICKELL_GEOGRAPHY.ready&&BRICKELL_GEOGRAPHY.floorData.has(key)&&MAPPED_CITY.colliders.has(key)&&MAPPED_CITY.groups.has(key));}
 function clear(id,x,z){
  if(!ready(id))return false;const floor=CC_GAME.portGroundAt(x,z,.06);if(floor===null||Math.abs(floor-.06)>.01)return false;
  for(let i=0;i<16;i++){const a=i*Math.PI/8,h=CC_GAME.portGroundAt(x+Math.cos(a)*.955,z+Math.sin(a)*.955,floor);if(h===null||Math.abs(h-floor)>.01)return false;}
  if(Math.abs(P.y-floor)<2.5&&Math.hypot(P.x-x,P.z-z)<2)return false;
  const seen=new Set(),own=actors.get(id)?.body,check=q=>{if(q===own||seen.has(q))return true;seen.add(q);if(q.h<=floor+STEP||(q.y0??0)>=floor+1.85)return true;const dx=x-clamp(x,q.x0,q.x1),dz=z-clamp(z,q.z0,q.z1),d=q.storeShape?storeDistanceSquared(q,x,z):dx*dx+dz*dz;return d>=.955*.955;};
  for(const q of solids)if(!check(q))return false;for(const list of MAPPED_CITY.colliders.values())for(const q of list)if(!check(q))return false;
  for(const chunk of GEOGRAPHIC_INFILL.chunks.values())for(const q of chunk.colliders)if(!check(q))return false;
  for(const state of WALKIN_STORES.instances.values())for(const q of [...state.colliders,...state.detailColliders,...state.nextDoorBoxes||[]])if(!check(q))return false;
  return true;
 }
 function visibleBounds(r,actor){const bounds=new THREE.Box3(),point=new THREE.Vector3();r.root.updateMatrixWorld(true);let vertices=0;r.root.traverse(o=>{if(!o.isSkinnedMesh)return;o.skeleton.update();const pos=o.geometry.attributes.position;for(let i=0;i<pos.count;i++){point.fromBufferAttribute(pos,i);o.boneTransform(i,point);point.applyMatrix4(o.matrixWorld);if(!Number.isFinite(point.x+point.y+point.z))throw Error('nonfinite-skinned-bound');bounds.expandByPoint(point);vertices++;}});if(!vertices||bounds.min.y<actor.y-.12||bounds.max.y>actor.y+1.85||Math.max(Math.abs(bounds.min.x-actor.x),Math.abs(bounds.max.x-actor.x),Math.abs(bounds.min.z-actor.z),Math.abs(bounds.max.z-actor.z))>.955)throw Error('skinned-envelope-held');return {vertices,min:bounds.min.toArray(),max:bounds.max.toArray()};}
 function release(id){const item=actors.get(id);if(!item)return;actors.delete(id);const i=solids.indexOf(item.body);if(i>=0)solids.splice(i,1);item.actor.rig.root.parent?.remove(item.actor.rig.root);item.actor.rig.mixer.stopAllAction();item.actor.rig.mixer.uncacheRoot(item.actor.rig.root);CAST_RIGS.delete(item.actor.rig);DELETED_RIGS.delete(item.actor.rig);if(CHARACTER_PLACEMENT.actors.get(item.actor.placementKey)===item.actor)CHARACTER_PLACEMENT.actors.delete(item.actor.placementKey);
  for(const sk of item.owned.skeletons)if(sk.dispose)sk.dispose();else sk.boneTexture?.dispose();for(const g of item.owned.geometries)g.dispose();for(const m of item.owned.materials)m.dispose();for(const t of item.owned.textures)t.dispose();
 }
 function releaseAll(){epoch++;for(const id of [...actors.keys()])release(id);loaded.clear();}
 async function create(id){
  const token=epoch,p=position(id);if(!p||!safe(id)||!within(id)||!clear(id,...p))return;
  let owned=null,r=null;
  try{
   const base=CHAR_MODELS[id]||await loadOutlandersAsset(id);if(!CHAR_MODELS[id])CHAR_MODELS[id]=base;
   if(token!==epoch||!eligible||!within(id)||!safe(id)||!clear(id,...p))return;
   r=buildRig('thug',0x555555,{cast:id,person:false});CAST_RIGS.delete(r);r.root.visible=false;owned={geometries:new Set(),materials:new Set(),textures:new Set(),skeletons:new Set()};r.root.traverse(o=>{if(o.geometry)owned.geometries.add(o.geometry);for(const m of [].concat(o.material||[])){owned.materials.add(m);for(const v of Object.values(m))if(v?.isTexture)owned.textures.add(v);}});dressNpc(r);r.root.traverse(o=>{for(const m of [].concat(o.material||[]))owned.materials.add(m);if(o.skeleton)owned.skeletons.add(o.skeleton);});
   if(!r.glb?.report.ok)throw Error('rig-attachment-failed');r.root.name='The Outlanders '+id;r.root.userData.outlandersResident=id;r.idleClip='idle';
   const actor={char:id,rig:r,x:p[0],y:.06,z:p[1],yaw:member(id).yaw,vx:0,vy:0,vz:0,scale:1,grounded:true,phase:0,airBlend:0,squat:0,ax:0,az:0,turnRate:0,leanF:0,leanR:0,state:'idle',hurt:0,flash:0,atk:null,blocking:false,hp:100,maxHp:100,myGroup:THE_OUTLANDERS_GROUP_ID,placementKey:'outlanders-home:'+id};
   for(let i=0;i<60;i++){animateRig(r,actor,1/60,0);if(i%6===0)await new Promise(requestAnimationFrame);if(token!==epoch||!eligible||!within(id)||!safe(id))throw Error('cancelled');}
   actor.visibleBounds=visibleBounds(r,actor);if(!clear(id,...p))throw Error('cancelled');
   const body={x0:p[0]-.66,x1:p[0]+.66,z0:p[1]-.66,z1:p[1]+.66,y0:.06,h:1.91,outlandersResident:id};actors.set(id,{actor,body,owned});CHARACTER_PLACEMENT.actors.set(actor.placementKey,actor);solids.push(body);r.root.visible=true;r=null;owned=null;
  }catch(e){if(e.message!=='cancelled')errors.set(id,e.message);}
  finally{if(r){r.root.parent?.remove(r.root);r.mixer.stopAllAction();r.mixer.uncacheRoot(r.root);CAST_RIGS.delete(r);if(owned){for(const sk of owned.skeletons)if(sk.dispose)sk.dispose();else sk.boneTexture?.dispose();for(const g of owned.geometries)g.dispose();for(const m of owned.materials)m.dispose();for(const t of owned.textures)t.dispose();}}}
 }
 function tick(dt,now){
  if(!site){if(!siteJob)siteJob=fetch('config/the-outlanders-home.json').then(r=>{if(!r.ok)throw Error('site-unavailable');return r.json();}).then(d=>site=d).catch(e=>errors.set('site',e.message));return;}
  if(now-lastReview>.2){lastReview=now;const active=geographicWorldActive()&&!P.inside&&groupEnabled();if(!active&&eligible)releaseAll();eligible=active;
   for(const id of ids){if(!eligible||!within(id)){release(id);loaded.delete(id);continue;}const source=BRICKELL_GEOGRAPHY.chunks.get(cell(id));if(loaded.get(id)?.promise!==source){const entry={promise:source||null,group:null};loaded.set(id,entry);if(source)source.then(g=>{if(loaded.get(id)===entry)entry.group=g;}).catch(()=>{});}if(!safe(id)||CHARACTER_PLACEMENT.records['outlanders-home:'+id]?.deleted)release(id);}
   if(eligible&&!pending){const id=ids.find(id=>within(id)&&safe(id)&&ready(id)&&!actors.has(id)&&!errors.has(id)&&!CHARACTER_PLACEMENT.records['outlanders-home:'+id]?.deleted);if(id)pending=create(id).finally(()=>pending=null);}
  }
  for(const {actor,body}of actors.values()){
   if(characterPlacementStep(actor)&&actor.hidden){body.h=0;continue;}
   if(!ready(actor.char)||(!body.h&&!clear(actor.char,actor.x,actor.z))){actor.rig.root.visible=false;body.h=0;continue;}
   actor.rig.root.visible=true;animateRig(actor.rig,actor,dt,0);Object.assign(body,{x0:actor.x-.66,x1:actor.x+.66,z0:actor.z-.66,z1:actor.z+.66,y0:actor.y,h:actor.y+1.85});
  }
 }
 return {tick,list:()=>[...actors.values()].map(v=>v.actor),invalidate(id){epoch++;release(id);errors.delete(id);},releaseAll,stats:()=>({eligible,active:actors.size,pending:!!pending,cap:4,site,errors:Object.fromEntries(errors),actors:[...actors].map(([id,{actor,body}])=>({id,name:CHAR_DB[id].name,model:actor.rig.glb?.report.file,visible:actor.rig.root.visible,position:[actor.x,actor.y,actor.z],body:body.h>0,skinned:actor.rig.glb?.report.skinned,bones:actor.rig.glb?.report.bones,bounds:actor.visibleBounds}))})};
})();
window.THE_OUTLANDERS_RESIDENTS=THE_OUTLANDERS_RESIDENTS;
const outlandersStreetUpdate=updateStreetLife;updateStreetLife=function(dt,now){outlandersStreetUpdate(dt,now);THE_OUTLANDERS_RESIDENTS.tick(dt,now);};
const outlandersRefreshCast=CC_GAME.refreshCast;CC_GAME.refreshCast=function(id){outlandersRefreshCast(id);if(THE_OUTLANDERS_CAST[id])THE_OUTLANDERS_RESIDENTS.invalidate(id);};
const outlandersDeleteCast=CC_GAME.deleteCast;CC_GAME.deleteCast=function(id){outlandersDeleteCast(id);if(THE_OUTLANDERS_CAST[id])THE_OUTLANDERS_RESIDENTS.invalidate(id);};
const outlandersDeploy=CC_GAME.deployGroup,outlandersRecall=CC_GAME.recallGroup;
CC_GAME.deployGroup=async function(grp,recipes){if(grp.id!==THE_OUTLANDERS_GROUP_ID)return outlandersDeploy(grp,recipes);const groups=JSON.parse(localStorage.getItem('scally_cc_groups_v1')||'{}');groups[grp.id]={...groups[grp.id],...grp,deployed:true};localStorage.setItem('scally_cc_groups_v1',JSON.stringify(groups));showBanner(grp.name,'Members appear at their individual waterfront-edge locations.');};
CC_GAME.recallGroup=function(id){if(id!==THE_OUTLANDERS_GROUP_ID)return outlandersRecall(id);const groups=JSON.parse(localStorage.getItem('scally_cc_groups_v1')||'{}');if(groups[id])groups[id].deployed=false;localStorage.setItem('scally_cc_groups_v1',JSON.stringify(groups));THE_OUTLANDERS_RESIDENTS.releaseAll();};
addEventListener('pagehide',()=>THE_OUTLANDERS_RESIDENTS.releaseAll(),{once:true});
// End The Outlanders uploaded cast and local residents.
