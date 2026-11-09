const fs=require('node:fs'),vm=require('node:vm'),assert=require('node:assert/strict'),cp=require('node:child_process');
const source=fs.readFileSync('tools/geographic-npc-pilot.js','utf8'),html=fs.readFileSync('index.html','utf8');
assert.equal(require('./pilot-preservation.cjs').withoutSinglePilot(html),cp.execFileSync('git',['show','fe46cba:index.html'],{encoding:'utf8',maxBuffer:30e6}),'all pre-existing production code stays exact');
const c=vm.createContext({Math});vm.runInContext(source.slice(source.indexOf('function createGeographicPilotWalker'),source.indexOf('const GEOGRAPHIC_NPC_PILOT=')),c);
const w=c.createGeographicPilotWalker([[0,0],[20,0]]);let maxStep=0,last=10,states=new Set();
for(let i=0;i<2400;i++){w.advance(.05,()=>true);states.add(w.state.phase);maxStep=Math.max(maxStep,Math.abs(w.state.distance-last));last=w.state.distance;assert(w.state.distance>=0&&w.state.distance<=20);assert(w.state.speed<=1.25+.00001);}
assert(w.state.endpoints.includes('A')&&w.state.endpoints.filter(v=>v==='B').length>=2);assert(maxStep<=.0625001);assert(states.has('idle')&&states.has('turning')&&states.has('walking'));
const blocked=c.createGeographicPilotWalker([[0,0],[20,0]]);for(let i=0;i<200;i++)blocked.advance(.05,()=>false);assert.equal(blocked.state.distance,10);assert.equal(blocked.state.speed,0);
// Disabled/legacy must allocate no worker, request, actor or RAF.
for(const search of ['', '?npcPilot=on&layout=legacy','?layout=geographic','?layout=legacy']){
 const ctx=vm.createContext({Math,URLSearchParams,location:{search},CC_GAME:{},performance});vm.runInContext(source,ctx);assert.equal(ctx.CC_GAME.npcPilotStats().actorCount,0);assert.equal(ctx.CC_GAME.npcPilotStats().enabled,false);
}
assert(html.includes('const NPCS_ENABLED=false, VEHICLES_ENABLED=false;'));assert(!/spawnCivilians|updateCivilians|toPavement|kerbPush|localStorage|sessionStorage/.test(source));
const admission=JSON.parse(fs.readFileSync('config/pedestrian-admissions.json')).records.B1;assert.equal(admission.maxNPCs,1);assert.equal(admission.wayId,'w1060152486');assert.deepEqual(admission.nodeIds,['9740335714','11490984451']);assert.equal(admission.policyVersion,'PUBLIC_SIDEWALK_LOCAL_V1');
console.log('PASS: exact runtime preservation outside pilot; one approved segment; default/legacy inert; bounded out/back/idle/turn motion; collision denial; no grid/save calls.');
// Cleanup must work with the repository's r128 parent.remove API and touch only explicitly owned resources.
let removed=0,disposed=0,sharedDisposed=0;const shared={dispose:()=>sharedDisposed++};
const ctx=vm.createContext({Math,URLSearchParams,location:{search:''},CC_GAME:{},performance,CAST_RIGS:new Set(),DELETED_RIGS:new Map()});
vm.runInContext(source.replace(' return {stats,step:updateActor,'," if(spec.id==='B1'){CC_GAME.testState=s;CC_GAME.testClean=clean;} return {stats,step:updateActor,"),ctx);
const own=()=>({dispose:()=>disposed++}),rig={root:{parent:{remove:()=>removed++}},mixer:{stopAllAction(){},uncacheRoot(){}}};
ctx.CAST_RIGS.add(rig);ctx.DELETED_RIGS.set(rig,{});ctx.CC_GAME.testState.actor={rig,owned:{geometries:new Set([own()]),materials:new Set([own()]),textures:new Set([own()]),skeletons:new Set([{boneTexture:own()}])}};
ctx.CC_GAME.testClean('test-ended');ctx.CC_GAME.testClean('test-ended');assert.equal(removed,1);assert.equal(disposed,4);assert.equal(sharedDisposed,0);assert.equal(ctx.CAST_RIGS.size,0);assert.equal(ctx.CC_GAME.testState.actor,null);assert.equal(ctx.CC_GAME.testState.cleans,1);
console.log('PASS: r128-compatible cleanup; exclusive geometry/material/texture/skeleton disposal once; shared assets and actor registries preserved.');
// Dynamic spawn/movement admission: player and other actors must exclude the pilot before creation.
const dyn=vm.createContext({Math,URLSearchParams,location:{search:''},CC_GAME:{},performance,P:{x:2610,y:.06,z:460,scale:1},enemies:[],CIVS:[],COPS:[],BOSSES:[],TW:{cast:{},ofs:[]},CAST_RIGS:new Set(),POLICE_WORLD:{command:{units:[]}},shieldRadius:e=>.6*(e.scale||1)});
vm.runInContext(source.replace(' return {stats,step:updateActor,'," if(spec.id==='B1')CC_GAME.testDynamic=dynamic; return {stats,step:updateActor,"),dyn);
const spawn=[2598.0031544480285,448.28869194670676];assert.equal(dyn.CC_GAME.testDynamic(spawn,.06,true),null);
dyn.enemies.push({x:spawn[0],y:.06,z:spawn[1],scale:1});assert.equal(dyn.CC_GAME.testDynamic(spawn,.06,true),'actor-clearance');dyn.enemies.length=0;
Object.assign(dyn.P,{x:spawn[0],z:spawn[1]});assert.equal(dyn.CC_GAME.testDynamic(spawn,.06,true),'player-clearance');assert.equal(dyn.CC_GAME.npcPilotStats().actorCount,0);
console.log('PASS: player and actor occupancy deny spawning without creating an actor or substituting another location.');
