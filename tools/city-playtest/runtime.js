// Opt-in geographic playtest. Legacy grid population and traffic remain disabled.
const PLAYTEST_GANG_NAMES={'ot-boys':'OT Boys','the-dragons':'The Dragons','the-dogs':'The Dogs','ocho-kings':'Ocho Kings',scallywags:'Scallywags',police:'Police'};
const PLAYTEST_GANG_COLORS={'ot-boys':'#31ba95','the-dragons':'#ed674e','the-dogs':'#cb81de','ocho-kings':'#e7a050',scallywags:'#d8cb69',police:'#62bfe8'};
const CITY_PLAYTEST={cap:10,groupCap:3,graph:null,territories:null,territoryAt:()=>null,actors:new Map(),candidates:[],loads:new Map(),chunks:new Map(),pending:null,job:null,error:null,reviewAt:0,acc:0,epoch:0,spawned:0,cleaned:0,confrontations:0,intents:{home:0,cross:0,held:0},lastEvents:[],active:false};
function cityPlaytestActive(){return CITY_PLAYTEST_REQUESTED&&geographicWorldActive()&&game.mode==='roam';}
function playtestLog(type,details){const list=CITY_PLAYTEST.lastEvents;list.push({type,...details});if(list.length>30)list.shift();}
const playtestNormal=s=>String(s||'').toLowerCase().replace(/[^a-z0-9]/g,'');
function playtestFaction(group){const n=playtestNormal(group?.name);return ({otboys:'ot-boys',dragons:'the-dragons',thedragons:'the-dragons',dogs:'the-dogs',thedogs:'the-dogs',ochokings:'ocho-kings',scallywags:'scallywags',scallywagindustries:'scallywags',police:'police',cyberpolice:'police',theoutlanders:'outlanders',outlanders:'outlanders',rednotice:'red-notice'})[n]||group?.id||null;}
function playtestRivals(a,b){return !!a&&!!b&&a!==b&&!['police','red-notice','outlanders'].includes(a)&&!['police','red-notice','outlanders'].includes(b)&&!([a,b].includes('ocho-kings')&&[a,b].includes('scallywags'));}
function playtestClass(id,recipe){
 if(recipe&&Object.prototype.hasOwnProperty.call(recipe,'classId'))return recipe.classId||null;
 if(CHAR_DB[id]?.classId)return CHAR_DB[id].classId;
 let hash=2166136261;for(const c of id)hash=Math.imul(hash^c.charCodeAt(0),16777619);
 return CC_GAME.characterClasses[(hash>>>0)%CC_GAME.characterClasses.length].id;
}
function playtestRoster(){
 const rows=[],saved=CC.ui.saved(),deck=new Set(enemies.filter(e=>e.skydeckResident&&!e.deletedCast&&!e.hidden).map(e=>e.char));
 let castSaved={};try{castSaved=JSON.parse(localStorage.getItem('scally_cc_cast_v1')||'{}')||{};}catch{}
 const add=(id,group,recipe=null)=>{if(!group||group.type!=='gang'||isDeletedCharacter(id)||CC_GAME.isRogueCharacter(id,recipe))return;const faction=playtestFaction(group),classId=playtestClass(id,recipe);if(CHAR_DB[id])CHAR_DB[id].classId=classId;rows.push({id,group,faction,recipe,classId,deck:deck.has(id)||id==='bully'});};
 for(const id of Object.keys(CHAR_DB))if(!id.startsWith('cc_'))add(id,castGroupInfo(CC_GAME.castGroup(id)),CC_GAME._castRecipes?.[id]||castSaved[id]);
 for(const recipe of Object.values(saved))if(!recipe.fromCast&&recipe.group)add('cc_'+recipe.id,castGroupInfo(recipe.group),recipe);
 return rows;
}
function playtestStart(){
 const s=CITY_PLAYTEST;if(s.job)return;
 s.job=Promise.all([geographicJSON('config/playtest-territories.json'),geographicJSON('config/playtest-pedestrian-network.json'),...['ot-boys','ocho-kings','the-dogs','the-dragons','the-outlanders'].map(id=>geographicJSON('config/'+id+'-home.json'))]).then(([territories,data,...homes])=>{
  s.territories=territories;s.territoryAt=playtestTerritoryResolver(territories);s.graph=createPlaytestPatrolGraph(data,s.territoryAt);s.homes=new Map();for(const home of homes)for(const member of home.members||[])s.homes.set(member.id,member.xz);
  navStaticCaches.clear?.();mapDirty=true;stTick=0;
 }).catch(e=>{s.error=e.message;console.warn('[City playtest]',e);});
}
function playtestChunk(x,z){
 const s=CITY_PLAYTEST,key=Math.floor(x/250)+'_'+Math.floor(z/250)+'.json',promise=BRICKELL_GEOGRAPHY.chunks.get(key);if(!promise){s.chunks.delete(key);return false;}
 let rec=s.chunks.get(key);if(rec?.promise!==promise){rec={promise,group:null};s.chunks.set(key,rec);promise.then(g=>{if(s.chunks.get(key)===rec)rec.group=g;}).catch(()=>{});return false;}
 return !!rec.group?.userData.surfacesReady&&BRICKELL_GEOGRAPHY.floorData.has(key)&&MAPPED_CITY.groups.has(key)&&MAPPED_CITY.colliders.has(key);
}
function playtestGround(x,z,r=.72){
 if(!playtestChunk(x,z))return null;const y=CC_GAME.portGroundAt(x,z,.1);if(y===null||y<0||y>.12)return null;
 for(let i=0;i<8;i++){const a=i*Math.PI/4,px=x+Math.cos(a)*r,pz=z+Math.sin(a)*r;if(!playtestChunk(px,pz))return null;const h=CC_GAME.portGroundAt(px,pz,.1);if(h===null||h<0||Math.abs(h-y)>.08)return null;}
 return y;
}
function playtestClear(x,z,actor=null,spawn=false){
 const r=actor?.patrolRadius||.72,y=playtestGround(x,z,r);if(y===null)return null;
 for(const b of solids){if(b===actor?.patrolBody||b.h<=y+STEP||(b.y0??0)>=y+1.95||x<b.x0-r||x>b.x1+r||z<b.z0-r||z>b.z1+r)continue;const dx=x-clamp(x,b.x0,b.x1),dz=z-clamp(z,b.z0,b.z1);if((b.storeShape?storeDistanceSquared(b,x,z):dx*dx+dz*dz)<r*r)return null;}
 if(!P.inside&&Math.abs(P.y-y)<1.9&&Math.hypot(P.x-x,P.z-z)<(spawn?6:r+shieldRadius(P)+.13))return null;
 for(const q of enemies){if(q===actor||q.hidden||q.deletedCast||q.state==='ko'||Math.abs(q.y-y)>1.9)continue;if(!q.cityPatrol&&!q.commandManaged&&!q.skydeckResident&&!activePoliceWarActor(q))continue;if(Math.hypot(q.x-x,q.z-z)<r+(q.patrolRadius||shieldRadius(q))+.12)return null;}
 return y;
}
function playtestPassiveBody(e){const r=e.patrolRadius-.16,b=e.patrolBody;if(e.hidden||e.state==='ko'){b.h=0;return;}Object.assign(b,{x0:e.x-r,x1:e.x+r,z0:e.z-r,z1:e.z+r,y0:e.y,h:e.y+1.92});}
function playtestRelease(e,reason){
 if(!CITY_PLAYTEST.actors.delete(e.char))return;CITY_PLAYTEST.cleaned++;e.hidden=true;const body=solids.indexOf(e.patrolBody);if(body>=0)solids.splice(body,1);const at=enemies.indexOf(e);if(at>=0)enemies.splice(at,1);
 if(CHARACTER_PLACEMENT.actors.get(e.placementKey)===e)CHARACTER_PLACEMENT.actors.delete(e.placementKey);
 e.rig.root.parent?.remove(e.rig.root);e.rig.mixer.stopAllAction();e.rig.mixer.uncacheRoot(e.rig.root);CAST_RIGS.delete(e.rig);DELETED_RIGS.delete(e.rig);
 e.rig.glb?.holder?.traverse(o=>{if(o.isSkinnedMesh)e.patrolOwned.skeletons.add(o.skeleton);});
 e.bar?.g.parent?.remove(e.bar.g);for(const g of e.patrolOwned.geometries)g.dispose();for(const m of e.patrolOwned.materials)m.dispose();for(const t of e.patrolOwned.textures)t.dispose();for(const sk of e.patrolOwned.skeletons)sk.dispose?.();
 playtestLog('cleanup',{id:e.char,reason});
}
async function playtestLoad(entry){
 if(CHAR_MODELS[entry.id])return CHAR_MODELS[entry.id];
 if(entry.id.startsWith('cc_')){const r=entry.recipe,b=r.preserveImported?await CC_GAME.buildImportedBody(r.importedModelId||r.fromCast,r):await CC.build(CC.ui.finalRecipe(r),{lite:false});CHAR_DB[entry.id]={name:r.name,sex:r.sex,real:entry.group.name,group:entry.group.name,classId:entry.classId};return CHAR_MODELS[entry.id]={scene:b.scene,animations:[]};}
 return CHAR_MODELS[entry.id]=await loadGLBCharacter(CHAR_SRC(entry.id),entry.id);
}
async function playtestSpawn(entry,point){
 const s=CITY_PLAYTEST,token=s.epoch,g=s.graph,node=g.nodes[point.id];let e=null;
 try{
  await playtestLoad(entry);if(token!==s.epoch||!cityPlaytestActive()||P.inside||PLAY_AS===entry.id||s.actors.size>=s.cap||s.actors.has(entry.id)||isDeletedCharacter(entry.id))return;
  const [,x,z]=node,y=playtestClear(x,z,null,true);if(y===null||Math.hypot(x-P.x,z-P.z)>135)return;
  const gi=entry.group.gi>=0?entry.group.gi:entry.faction==='scallywags'?SCALLY:-1,group=GANGS[gi]||{...GANGS[SCALLY],name:entry.group.name,color:parseInt(String(entry.group.color||'#a8bed0').replace('#',''),16)||0xa8bed0,route:[[x,z]],spots:[[x,z]]};
  gangCast=entry.id;e=makeGangster(group,gi,x,z,0,'patrol','idle');e.rig.root.visible=false;e.hidden=true;
  const owned={geometries:new Set(),materials:new Set(),textures:new Set(),skeletons:new Set()};e.patrolOwned=owned;
  const base=e.rig.root;for(const root of [base,e.bar.g])root.traverse(o=>{if(o.geometry)owned.geometries.add(o.geometry);for(const m of [].concat(o.material||[])){owned.materials.add(m);for(const v of Object.values(m))if(v?.isTexture)owned.textures.add(v);}});
  const body={h:0,x0:x,x1:x,z0:z,z1:z,y0:y,cityPatrol:true};
  Object.assign(e,{cityPatrol:true,commandId:'patrol:'+entry.id,geographicPosition:true,groupId:entry.group.id,myGroup:entry.group.id,patrolFaction:entry.faction,patrolHome:point.zone,patrolNode:point.id,patrolSpawn:point.id,patrolRadius:.72,patrolBody:body,patrolWait:1+Math.random()*3,patrolBlocked:new Set(),patrolPlan:null,classId:entry.classId,y,homeY:y,scale:1,placementKey:'city-patrol:'+entry.id,wide:true});
  e.rig.root.scale.setScalar(1);s.actors.set(entry.id,e);solids.push(body);CAST_RIGS.delete(e.rig);dressNpc(e.rig);
  e.rig.root.traverse(o=>{if(o.isSkinnedMesh)owned.skeletons.add(o.skeleton);for(const m of [].concat(o.material||[]))owned.materials.add(m);});
  if(!e.rig.glb?.report.skinned)throw Error('uploaded skin cannot be animated');
  applyStats(e,entry.id);const weapon=entry.recipe?.weapon||(entry.classId==='shooter'?'pistol':'fists');armNpc(e,weapon);if(e.weaponObj)e.weaponObj.visible=false;
  for(let i=0;i<12;i++)animateRig(e.rig,e,1/60,0);
  if(playtestClear(x,z,e,true)===null){playtestRelease(e,'spawn occupied');return;}
  e.hidden=false;playtestPassiveBody(e);s.spawned++;playtestLog('spawn',{id:e.char,faction:e.patrolFaction,zone:point.zone,node:node[0],classId:e.classId});
 }catch(error){if(e)playtestRelease(e,error.message);s.loads.set(entry.id,error.message);playtestLog('model held',{id:entry.id,reason:error.message});console.warn('[City patrol]',entry.id,error);}
}
function playtestAdmit(){
 const s=CITY_PLAYTEST;if(s.pending||s.actors.size>=s.cap||Math.abs(P.y)>8||P.inside||!SKYDECK_STAFF.ready||skydeckSpawnPromise){s.admission={hold:s.pending?'pending':s.actors.size>=s.cap?'population cap':P.inside?'interior':'altitude'};return;}
 const choices=s.graph.near(P.x,P.z,125).filter(p=>p.d>11&&p.d<125&&s.graph.zone[p.id]!=='police');
 const groups=new Map();for(const actor of s.actors.values())groups.set(actor.patrolFaction,(groups.get(actor.patrolFaction)||0)+1);
 const roster=s.candidates.filter(e=>!e.deck&&PLAY_AS!==e.id&&!s.actors.has(e.id)&&!s.loads.has(e.id)&&(groups.get(e.faction)||0)<s.groupCap);
 s.admission={nearNodes:choices.length,roster:roster.length,checks:0};
 const ordered=roster.sort((a,b)=>(groups.get(a.faction)||0)-(groups.get(b.faction)||0)||a.id.localeCompare(b.id));
 for(const entry of ordered){const owned=Object.hasOwn(PLAYTEST_GANG_NAMES,entry.faction)?entry.faction:null,home=s.homes.get(entry.id),r=home&&entry.faction==='outlanders'?110:Infinity;
  const points=choices.filter(p=>{const [,x,z]=s.graph.nodes[p.id];return (owned?s.graph.zone[p.id]===owned:entry.faction==='outlanders'||!!s.graph.zone[p.id])&&(!home||Math.hypot(x-home[0],z-home[1])<r);});
  if(!owned&&!home&&entry.faction!=='red-notice'&&entry.group.gi>=0){const point=GANGS[entry.group.gi]?.spots?.[0];if(!point||Math.hypot(P.x-point[0],P.z-point[1])>150)continue;}
  for(const point of points.slice(0,40)){if(++s.admission.checks>220)return;const [,x,z]=s.graph.nodes[point.id];if(playtestClear(x,z,null,true)===null)continue;
   const playerView=actorInView({x,y:.06,z});if(playerView&&point.d<22)continue;
   s.pending=playtestSpawn(entry,{id:point.id,zone:s.graph.zone[point.id]}).finally(()=>{s.pending=null;});return;
  }
 }
}
function playtestWalk(e,x,z,dt,speed=1.38){
 const dx=x-e.x,dz=z-e.z,d=Math.hypot(dx,dz);if(d<.08){e.vx=e.vz=0;return 'arrived';}const step=Math.min(d,dt*speed),nx=e.x+dx/d*step,nz=e.z+dz/d*step,y=playtestClear(nx,nz,e);
 e.yaw+=angDiff(Math.atan2(dx,dz),e.yaw)*damp(8,dt);if(y===null){e.vx=e.vz=0;return 'blocked';}
 e.x=nx;e.y=y;e.z=nz;e.vx=dx/d*speed;e.vz=dz/d*speed;return 'walking';
}
function playtestPlan(e){
 const s=CITY_PLAYTEST,g=s.graph;if(e.patrolBlocked.size>32)e.patrolBlocked.clear();
 const zone=g.zone[e.patrolNode],intent=zone!==e.patrolHome?'return':playtestPatrolIntent();
 if(intent!=='return')s.intents[intent]++;
 const choose=intent==='return'?'cross':intent,home=intent==='return'?zone:e.patrolHome;
 const path=g.plan(e.patrolNode,home,choose,e.patrolBlocked,id=>{const p=g.nodes[id];return Math.hypot(p[1]-P.x,p[2]-P.z)<155&&playtestChunk(p[1],p[2])&&(intent!=='return'||g.zone[id]===zone||!g.zone[id]||g.zone[id]===e.patrolHome);});
 if(!path){s.intents.held++;e.patrolWait=3+Math.random()*3;return;}
 e.patrolPlan=path;e.patrolIntent=intent;e.patrolStall=0;
}
function playtestFight(e,target,dt){
 const dp=Math.hypot(target.x-e.x,target.z-e.z);e.vx=e.vz=0;e.yaw+=angDiff(Math.atan2(target.x-e.x,target.z-e.z),e.yaw)*damp(9,dt);
 const visible=dp<22&&Math.abs(target.y-e.y)<1.7&&playtestSight(e,target);
 e.patrolHasSight=visible;if(!visible){e.patrolLost=(e.patrolLost||0)+dt;return e.patrolLost<4;}
 e.patrolLost=0;if(e.weaponObj)e.weaponObj.visible=true;
 if(e.patrolWarning>0){e.patrolWarning-=dt;return true;}
 if(e.stun>0)return true;
 const dx=(target.x-e.x)/(dp||1),dz=(target.z-e.z)/(dp||1);
 if(e.weapon==='pistol'){e.aimAmt=(e.aimAmt||0)+(1-(e.aimAmt||0))*damp(8,dt);e.aimPoint=e.aimPoint||new V3();chest(target,e.aimPoint);e.npcAim=true;if(e.fireCool<=0)npcFire(e,target);}
 else if(e.atk){e.atk.t+=dt;if(!e.atk.hit&&e.atk.t>=e.atk.hitAt){e.atk.hit=true;if(dp<e.atk.reach+.45)damageChar(target,e.atk.dmg,dx,dz,'melee',e);}if(e.atk.t>=e.atk.dur){e.atk=null;e.cool=.7;}}
 else if(dp>1.7)playtestWalk(e,target.x,target.z,dt,1.8);
 else if(e.cool<=0){const m=MELEE[e.weapon==='knife'?'knife':e.weapon==='baton'?'baton':'jab'];e.atk={...m,t:0,hitAt:m.hit,hit:false};}
 return true;
}
function playtestSight(a,b){return POLICE_WORLD.ready?policeLOS({x:a.x,y:a.y+1.35,z:a.z},{x:b.x,y:b.y+1.25,z:b.z}):losClear(a.x,a.z,b.x,b.z);}
function playtestTarget(e){
 const s=CITY_PLAYTEST,here=s.territoryAt(e.x,e.z);
 for(const target of [...s.actors.values(),P]){
  if(target===e||target.hidden||target.state==='ko'||target.hp<=0||target.police||target.inside||isRedNoticeActor(target)||Math.abs(target.y-e.y)>1.6||Math.hypot(target.x-e.x,target.z-e.z)>19)continue;
  const rival=target===P?playtestFaction(castGroupInfo(CC_GAME.castGroup(PLAY_AS))):target.patrolFaction;
  if(!playtestRivals(e.patrolFaction,rival)||here!==e.patrolFaction&&here!==rival||s.territoryAt(target.x,target.z)!==here||!playtestSight(e,target))continue;
  return target;
 }
 return null;
}
function playtestStepActor(e,dt){
 const s=CITY_PLAYTEST;if(e.state==='ko'){e.vx=e.vz=0;e.downT=(e.downT||0)+dt;if(e.downT>12)playtestRelease(e,'return to turf');else playtestPassiveBody(e);return;}
 if(!playtestChunk(e.x,e.z)||e.hidden&&playtestClear(e.x,e.z,e)===null){e.hidden=true;e.vx=e.vz=0;playtestPassiveBody(e);return;}e.hidden=false;
 for(const k of ['flash','hurt','stun','cool','fireCool','recoil'])e[k]=Math.max(0,(e[k]||0)-dt);
 e.mechCheck=(e.mechCheck||0)-dt;if(e.mechCheck<=0){e.mechCheck=.4;const threat=POLICE_WORLD.command.units.find(u=>u.kind==='mech'&&u.visual?.root.visible&&Math.hypot(u.x-e.x,u.z-e.z)<38&&Math.abs(u.y-e.y)<44&&policeLOS({x:u.x,y:u.y+3,z:u.z},{x:e.x,y:e.y+1.3,z:e.z}));if(threat)e.patrolFear=3;}
 if(e.patrolFear>0){e.patrolFear-=dt;e.target=null;e.fight=null;e.aimAmt=0;e.atk=null;e.patrolPlan=null;e.patrolRecover=true;if(e.weaponObj)e.weaponObj.visible=false;const p=s.graph.nodes[e.patrolNode];playtestWalk(e,p[1],p[2],dt,2.1);playtestPassiveBody(e);return;}
 e.patrolScan=(e.patrolScan||0)-dt;
 if(e.patrolScan<=0){e.patrolScan=.4;if(!e.target||e.target.state==='ko'||e.target.hidden||e.target!==P&&!s.actors.has(e.target.char)){
  e.target=playtestTarget(e);if(e.target){e.patrolWarning=1.3;e.patrolLost=0;e.fight={playerHunt:e.target===P,over:false,fighters:[e,e.target],pos:{x:e.x,z:e.z}};s.confrontations++;playtestLog('confrontation',{id:e.char,target:e.target===P?'player':e.target.char,zone:s.territoryAt(e.x,e.z)});if(Math.hypot(P.x-e.x,P.z-e.z)<35)showBanner('Rival confrontation',e.gang.name+' challenges a trespasser');}
 }}
 if(e.target&&e.target.state!=='ko'&&!e.target.hidden&&playtestFight(e,e.target,dt)){
  if(e.patrolWarning<=0&&e.patrolHasSight){e.patrolReport=(e.patrolReport||0)-dt;if(e.patrolReport<=0){e.patrolReport=2.1;policeReportCrime('gangConfrontation',e,e.target);}}
  playtestPassiveBody(e);return;
 }
 if(e.fight){e.fight=null;e.target=null;e.atk=null;e.aimAmt=0;e.patrolPlan=null;e.patrolRecover=true;e.npcAim=false;if(e.weaponObj)e.weaponObj.visible=false;}
 if(e.stun>0){e.vx=e.vz=0;return;}
 if(e.patrolWait>0){e.patrolWait-=dt;e.vx=e.vz=0;playtestPassiveBody(e);return;}
 if(e.patrolRecover){const p=s.graph.nodes[e.patrolNode],move=playtestWalk(e,p[1],p[2],dt);if(move==='arrived')e.patrolRecover=false;playtestPassiveBody(e);return;}
 if(!e.patrolPlan?.length)playtestPlan(e);
 if(e.patrolPlan?.length){const next=e.patrolPlan[0],p=s.graph.nodes[next.id],move=playtestWalk(e,p[1],p[2],dt);
  if(move==='arrived'){e.patrolNode=next.id;e.patrolPlan.shift();e.patrolStall=0;if(!e.patrolPlan.length)e.patrolWait=2+Math.random()*3;}
  else if(move==='blocked'){e.patrolStall+=dt;if(e.patrolStall>3){e.patrolBlocked.add(next.edge);e.patrolPlan=null;e.patrolRecover=true;e.patrolWait=1.5;e.patrolStall=0;}}
  else e.patrolStall=0;
 }
 playtestPassiveBody(e);
}
function updateCityPlaytest(dt,now){
 const s=CITY_PLAYTEST;if(!cityPlaytestActive()){if(s.active){s.active=false;s.epoch++;for(const e of [...s.actors.values()])playtestRelease(e,'inactive');}return;}s.active=true;playtestStart();
 for(const [e]of PLAYTEST_DECK.actors)if(e.deletedCast||e.hidden||!e.rig.root.parent)PLAYTEST_DECK.actors.delete(e);
 if(!s.graph)return;
 if(now>=s.reviewAt){s.reviewAt=now+.65;s.candidates=playtestRoster();const byId=new Map(s.candidates.map(e=>[e.id,e]));
  for(const [key,rec]of s.chunks)if(BRICKELL_GEOGRAPHY.chunks.get(key)!==rec.promise)s.chunks.delete(key);
  for(const e of [...s.actors.values()]){const entry=byId.get(e.char);if(!entry||entry.deck||e.char===PLAY_AS||Math.hypot(e.x-P.x,e.z-P.z)>165||Math.abs(P.y-e.y)>18||P.inside||entry.faction!==e.patrolFaction)playtestRelease(e,'outside patrol activation');else e.classId=entry.classId;}
  playtestAdmit();
 }
 s.acc=Math.min(.15,s.acc+dt);while(s.acc>=.05){s.acc-=.05;for(const e of s.actors.values())playtestStepActor(e,.05);}
}
const updateTurfBeforePlaytest=updateTurf;
updateTurf=function(){if(!cityPlaytestActive()||!CITY_PLAYTEST.territories||P.inside)return updateTurfBeforePlaytest();const id=CITY_PLAYTEST.territoryAt(P.x,P.z),key='playtest:'+(id||'neutral');if(turfNow===key)return;turfNow=key;const name=PLAYTEST_GANG_NAMES[id]||'Neutral ground';$('#turfName').textContent=name;$('#turfSw').style.background=PLAYTEST_GANG_COLORS[id]||'#9aa0b4';};
function drawPlaytestTerritories(ctx,point){if(!cityPlaytestActive()||!CITY_PLAYTEST.territories)return false;for(const t of CITY_PLAYTEST.territories.territories){const color=PLAYTEST_GANG_COLORS[t.id];ctx.beginPath();t.geometry.coordinates[0].forEach(([x,z],i)=>{const p=point(x,z);if(i)ctx.lineTo(...p);else ctx.moveTo(...p);});ctx.closePath();ctx.fillStyle=color+'20';ctx.strokeStyle=color+'b0';ctx.lineWidth=1.1;ctx.fill();ctx.stroke();}return true;}
function drawPlaytestTerritoryLabels(ctx,point,reserve,w,h){if(!cityPlaytestActive()||!CITY_PLAYTEST.territories)return false;ctx.font='600 12px sans-serif';for(const t of CITY_PLAYTEST.territories.territories){const ring=t.geometry.coordinates[0],centre=ring.reduce((p,q)=>[p[0]+q[0]/ring.length,p[1]+q[1]/ring.length],[0,0]),[x,y]=point(...centre),name=PLAYTEST_GANG_NAMES[t.id].toUpperCase(),width=ctx.measureText(name).width,box={x:x-width/2,y:y-7,w:width,h:16};if(box.x>8&&box.y>8&&box.x+width<w-8&&box.y+16<h-8&&reserve(box)){ctx.fillStyle=PLAYTEST_GANG_COLORS[t.id];ctx.fillText(name,box.x,box.y+12);}}return true;}
CC_GAME.cityPlaytest={enabled:cityPlaytestActive,territoryAt:(x,z)=>CITY_PLAYTEST.territoryAt(x,z),stats:()=>({active:cityPlaytestActive(),error:CITY_PLAYTEST.error,admission:CITY_PLAYTEST.admission,loads:Object.fromEntries(CITY_PLAYTEST.loads),territories:CITY_PLAYTEST.territories?.territories.map(x=>x.id)||[],pending:!!CITY_PLAYTEST.pending,cap:CITY_PLAYTEST.cap,registeredGroups:[...new Set(CITY_PLAYTEST.candidates.map(e=>e.group.name))],actors:[...CITY_PLAYTEST.actors.values()].map(e=>({id:e.char,faction:e.patrolFaction,classId:e.classId,zone:CITY_PLAYTEST.territoryAt(e.x,e.z),position:[e.x,e.y,e.z],visible:e.rig.root.visible,clip:e.rig.curName,intent:e.patrolIntent,target:e.target?.char,body:e.patrolBody.h>0})),spawned:CITY_PLAYTEST.spawned,cleaned:CITY_PLAYTEST.cleaned,confrontations:CITY_PLAYTEST.confrontations,intents:{...CITY_PLAYTEST.intents},events:CITY_PLAYTEST.lastEvents.slice(),deck:[...PLAYTEST_DECK.actors].map(([e,s])=>({id:e.char,stage:s.stage,clip:e.rig.curName,skinned:e.rig.glb?.report.skinned,position:[e.x,e.y,e.z]})),poolGates:PLAYTEST_DECK.gates.length})};
addEventListener('pagehide',()=>{CITY_PLAYTEST.epoch++;for(const e of [...CITY_PLAYTEST.actors.values()])playtestRelease(e,'pagehide');},{once:true});
