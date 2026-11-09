const fs=require('node:fs'),vm=require('node:vm'),assert=require('node:assert/strict'),cp=require('node:child_process');
const source=fs.readFileSync('tools/geographic-npc-pilot.js','utf8'),html=fs.readFileSync('index.html','utf8'),c=vm.createContext({Math});
vm.runInContext(source.slice(source.indexOf('function createGeographicPilotAwareness'),source.indexOf('const GEOGRAPHIC_NPC_PILOT=')),c);
for(const player of [{x:12.8,y:.06,z:0},{x:10,y:.06,z:1.5},{x:8.2,y:.06,z:0}]){
 const aware=c.createGeographicPilotAwareness([[0,0],[20,0]]),w=c.createGeographicPilotWalker([[0,0],[20,0]]);w.state.speed=1.25;w.state.phase='walking';
 assert(aware.update(.05,w.state,player),'front/side/rear approach yields');
 for(let i=0;i<100;i++)w.advance(.05,()=>true,aware.update(.05,w.state,player));assert.equal(w.state.speed,0);assert.equal(w.state.phase,'waiting');assert.equal(aware.state.stops,1);
 const paused=w.state.distance;
 for(let i=0;i<100;i++)w.advance(.05,()=>true,aware.update(.05,w.state,player));assert.equal(w.state.distance,paused);assert.equal(aware.state.resumes,0);
 for(let i=0;i<15;i++)assert(aware.update(.05,w.state,{x:30,y:.06,z:10}));
 assert(!aware.update(.05,w.state,{x:30,y:.06,z:10}));for(let i=0;i<100;i++)w.advance(.05,()=>true,false);assert(w.state.distance>paused);assert.equal(aware.state.resumes,1);
}
const jitter=c.createGeographicPilotAwareness([[0,0],[20,0]]),state={distance:10,direction:1,speed:0};
for(let i=0;i<300;i++)jitter.update(.05,state,{x:12.9+(i%2?.05:-.05),y:.06,z:0});assert.equal(jitter.state.stops,1);assert.equal(jitter.state.resumes,0);
const w=c.createGeographicPilotWalker([[0,0],[20,0]]);let last=w.state.speed;
for(let i=0;i<2400;i++){w.advance(.05,()=>true);assert(Math.abs(w.state.speed-last)<=.080001||w.state.speed===0);last=w.state.speed;assert(w.state.distance>=0&&w.state.distance<=20);}
assert(w.state.endpoints.includes('A')&&w.state.endpoints.filter(v=>v==='B').length>=2);
assert(!/P\.(x|y|z|vx|vy|vz)\s*=|Object.assign\(P|yielded-to-player/.test(source),'no player writes or proximity despawn');
const before=cp.execFileSync('git',['show','86ffea7:config/pedestrian-admissions.json']);assert.deepEqual(JSON.parse(fs.readFileSync('config/pedestrian-admissions.json')).records.B1,JSON.parse(before));assert(html.includes(source));
console.log('PASS: front/side/rear awareness; braking and stable waits; 0.8s clear latch; jitter hysteresis; smooth bounded out/back; unchanged admission; no player writes or proximity despawn.');
// The pilot body participates in existing movement collision; no player-position writer is introduced.
const helpers=html.slice(html.indexOf('const RADIUS ='),html.indexOf('/* ============================================================\n   5. CHARACTER'));
const movement=html.slice(html.indexOf('function resolveWalls('),html.indexOf('\nfunction moveDir()'));
const body={x0:-.66,x1:.66,z0:-.66,z1:.66,y0:.06,h:1.91,geographicPilotBody:true},cc=vm.createContext({Math,Map,Set,window:{},STEP:.3,solids:[body],clamp:(v,a,b)=>Math.max(a,Math.min(b,v))});vm.runInContext(helpers+movement,cc);
for(let k=0;k<16;k++){let p={x:Math.sin(k*Math.PI/8)*3,z:Math.cos(k*Math.PI/8)*3,y:.06,vx:0,vz:0,scale:1};for(let i=0;i<100;i++){const d=Math.hypot(p.x,p.z),next=cc.resolveWalls(p,p.x-p.x/d*.05,p.z-p.z/d*.05,.06);p.x=next[0];p.z=next[1];assert(Math.hypot(p.x,p.z)>=1.2,'normal player movement cannot penetrate the NPC body');}}
const stable={x:0,z:1.275,y:.06,vx:0,vz:0,scale:1},same=cc.resolveWalls(stable,stable.x,stable.z,.06);assert(Math.hypot(same[0]-stable.x,same[1]-stable.z)<1e-9,'stationary nonoverlapping player is not shoved');
console.log('PASS: existing player collision blocks penetration from 16 directions; stationary boundary player is not displaced.');
const cleanup=vm.createContext({Math,URLSearchParams,location:{search:''},CC_GAME:{},performance,solids:[]});vm.runInContext(source.replace(' return {stats,step:updateActor,'," if(spec.id==='B1'){CC_GAME.testState=s;CC_GAME.testClean=clean;} return {stats,step:updateActor,"),cleanup);
const unrelated={h:10},proxy={geographicPilotBody:true};cleanup.solids.push(unrelated,proxy);cleanup.CC_GAME.testState.body=proxy;cleanup.CC_GAME.testClean('outside-area');assert.deepEqual(cleanup.solids,[unrelated]);assert.equal(cleanup.CC_GAME.testState.body,null);
console.log('PASS: cleanup removes only the owned NPC collision body; unrelated world collision stays intact.');
// Cadence derives from actual bone proportions, without scaling or modifying either skeleton.
class V{distanceTo(b){return Math.hypot(this.x-b.x,this.y-b.y,this.z-b.z);}}
c.THREE={Vector3:V};const bone=y=>({getWorldPosition:v=>Object.assign(v,{x:0,y,z:0})});
const fixture={root:{updateMatrixWorld(){}},glb:{M:{}},bones:{}};for(const side of ['L','R']){Object.assign(fixture.glb.M,{['upLeg'+side]:bone(.734),['leg'+side]:bone(.367),['foot'+side]:bone(0)});const label=side==='L'?'Left':'Right';Object.assign(fixture.bones,{[label+'UpLeg']:bone(1),[label+'Leg']:bone(.5),[label+'Foot']:bone(0)});}
const ratio=c.geographicPilotStrideScale(fixture);assert(Math.abs(ratio-.734)<1e-12);fixture.bones.LeftLeg=bone(1);fixture.bones.LeftFoot=bone(1);fixture.bones.RightLeg=bone(1);fixture.bones.RightFoot=bone(1);assert.throws(()=>c.geographicPilotStrideScale(fixture),/unverified/);
console.log('PASS: per-rig stride ratio measured from existing bones; unverifiable proportions held rather than guessed.');
