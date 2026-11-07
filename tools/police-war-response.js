// Wars receive one tracked response: two cyborg units and one indestructible Mech.
let policeMechAssetPromise=null;
function loadPoliceMechAsset(){if(!policeMechAssetPromise)policeMechAssetPromise=loadGLBCharacter('models/units/police-mech.glb?v=police-mech-v1','cyborg').catch(error=>{policeMechAssetPromise=null;throw error;});return policeMechAssetPromise;}
function isScallywagMechAlly(actor){return !!actor&&(actor.gi===SCALLY||actor.char==='scallywag'||actor.char==='bully'||actor===P&&['scallywag','bully'].includes(PLAY_AS));}
function activePoliceWarActor(actor){return !!(actor&&(actor.mechFear&&actor.mechFear.t>0||actor.fight&&!actor.fight.over&&actor.fight.policeResponse));}
const originalMakePoliceMech=makeMech;
makeMech=function(x,z){const mech=originalMakePoliceMech(x,z);if(!mech)return mech;mech.canFly=true;mech.policeMech=true;mech.indestructible=true;mech.hp=mech.maxHp=Infinity;mech.homeBase='portmiami-police';loadPoliceMechAsset().then(asset=>{if(!mech.root.parent)return;const model=asset.scene.clone(true);model.updateMatrixWorld(true);const box=new THREE.Box3().setFromObject(model),height=box.max.y-box.min.y;if(!Number.isFinite(height)||height<=0)throw Error('Mech model has no height');const holder=new THREE.Group(),scale=10/height;holder.scale.setScalar(scale);holder.position.set(-(box.min.x+box.max.x)*.5*scale,-box.min.y*scale,-(box.min.z+box.max.z)*.5*scale);holder.add(model);mech.root.traverse(o=>{if(o.isMesh)o.visible=false;});mech.root.add(holder);mech.importedVisual=holder;mech.modelSource='models/units/police-mech.glb';}).catch(error=>console.warn('Police Mech model',error));return mech;};
function requestPoliceWarResponse(war){
 if(!war||war.over||war.policeResponse)return;
 const response=war.policeResponse={state:'loading',units:[],mechDeployed:false};war.spotted=true;war.copsIn=true;war.copsAt=war.t||0;
 response.ready=Promise.all([loadGLBCharacter(CHAR_SRC('cyborg'),'cyborg'),loadPoliceMechAsset(),MECH_TPL?Promise.resolve(MECH_TPL):loadGLBCharacter('models/cyber/extra.glb.txt','mech-controller')]).then(([cyborg,model,controller])=>{
  if(war.over){response.state='cancelled';return;}MECH_TPL=MECH_TPL||controller;CHAR_MODELS.cyborg=cyborg;
  for(let i=0;i<2;i++){const angle=i*Math.PI,[x,z]=freeSpot(war.pos.x+Math.cos(angle)*18,war.pos.z+Math.sin(angle)*18),beat={...POLICE_BEATS[0],route:[[x,z]],spots:[[x,z]]};gangCast='cyborg';const actor=makeGangster(beat,5,x,z,Math.atan2(war.pos.x-x,war.pos.z-z),'patrol','idle');Object.assign(actor,{police:true,policeResponseWar:war,homeBase:'portmiami-police',wide:true,jetpackT:0,fight:war,target:null});applyStats(actor,'cyborg');armNpc(actor,'stunner');COPS.push(actor);dressNpc(actor.rig);war.fighters.push(actor);response.units.push(actor);}
  response.state='deployed';deployMech(war);response.mechDeployed=!!war.mech;assignPortPoliceUnits();
 }).catch(error=>{response.state='failed';response.error=error.message;console.warn('Police war response',error);});
 return response;
}
function updatePoliceWarResponses(dt,now){
 for(const war of WARS){if(!war.over&&!war.policeResponse)requestPoliceWarResponse(war);const response=war.policeResponse;if(!war.over&&response&&response.state==='deployed'&&!response.mechDeployed){deployMech(war);response.mechDeployed=!!war.mech;}}
 if(WARS.some(w=>!w.over))updateWars(dt);if(MECHS.length)updateMechs(dt,now);
}
CC_GAME.policeMechAlly=isScallywagMechAlly;
CC_GAME.policeWarResponse=requestPoliceWarResponse;
