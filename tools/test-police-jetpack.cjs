const assert=require('node:assert/strict'),fs=require('node:fs'),vm=require('node:vm'),path=require('node:path');
const source=fs.readFileSync(path.join(__dirname,'../index.html'),'utf8');
const a=source.indexOf('function stepPoliceJetpack('),code=source.slice(a,source.indexOf('\n}',a)+2);
let walls=0,ceilings=0;
const ctx=vm.createContext({Math,Number,solids:[{x0:-2,x1:2,z0:-2,z1:2,h:21}],P:{wanted:0},shieldCeiling(e,y){ceilings++;return y;},freeSpot:(x,z)=>[x,z],groundAt:()=>.15,resolveWalls(e,x,z){walls++;return [x,z];}});vm.runInContext(code,ctx);
const robot={x:-10,y:.15,z:-10,wp:0,lodSlot:1,jetpackT:1,gang:{route:[[-10,-10],[10,-10],[10,10],[-10,10]]},state:'idle'};
assert.equal(ctx.stepPoliceJetpack(robot,.1),false,'ground patrol remains active before takeoff');robot.jetpackT=0;assert.equal(ctx.stepPoliceJetpack(robot,.1),true);assert.equal(robot.jetpackMode,'takeoff');assert(robot.y>.15);assert.equal(robot.cruiseY,26,'flight clears the highest roof on the beat');
let maxY=robot.y,sawCruise=false,sawLanding=false;
for(let i=0;i<2000&&robot.jetpackMode;i++){ctx.stepPoliceJetpack(robot,.05);maxY=Math.max(maxY,robot.y);sawCruise||=robot.jetpackMode==='cruise';sawLanding||=robot.jetpackMode==='landing';}
assert(sawCruise&&sawLanding);assert(maxY>=25.9);assert.equal(robot.jetpackMode,null);assert.equal(robot.grounded,true);assert.equal(robot.flying,false);assert.equal(robot.y,.15);assert(robot.jetpackT>=30);assert(walls>0&&ceilings>0,'airborne movement uses collision and ceiling shields');
robot.fight={};robot.jetpackT=0;assert.equal(ctx.stepPoliceJetpack(robot,.1),false,'fighting ground units keep their combat AI');robot.fight=null;robot.deletedCast=true;assert.equal(ctx.stepPoliceJetpack(robot,.1),false,'deleted robots cannot launch');
const b=fs.readFileSync(path.join(__dirname,'../models/chars/cyborg.glb')),d=JSON.parse(b.subarray(20,20+b.readUInt32LE(12)));const tris=d.meshes.flatMap(m=>m.primitives).reduce((n,p)=>n+d.accessors[p.indices].count/3,0);assert(tris<=66000);assert(d.images.length>0);assert(b.length<20*1048576);
console.log('Police robot checks passed: ground patrol, staggered takeoff, rooftop clearance, collision shields, cruise, safe landing, combat/deletion guards; '+tris+' triangles, '+(b.length/1048576).toFixed(1)+' MB.');

const attachment=source.slice(source.indexOf('function attachStaticPolice('),source.indexOf('function isGodTier('));assert(!attachment.includes('rig.jetpack='),'Cyborg flight must not add a jetpack');
