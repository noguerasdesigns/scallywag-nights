// Exercise the validation probe against actual production collision helpers, without a browser or game state.
const assert=require('node:assert/strict'),fs=require('node:fs'),vm=require('node:vm'),path=require('node:path');
const source=fs.readFileSync(path.join(__dirname,'../../index.html'),'utf8');
const helpers=source.slice(source.indexOf('const RADIUS ='),source.indexOf('/* ============================================================\n   5. CHARACTER'));
const movement=source.slice(source.indexOf('function resolveWalls('),source.indexOf('\nfunction moveDir()'));
const refs=[],c=vm.createContext({window:{},Math,Map,Set,solids:[],STEP:.3,clamp:(v,a,b)=>Math.max(a,Math.min(b,v)),GROUND_FLOORS:{pending:new Map()},WALKIN_STORES:{instances:new Map()},MAPPED_CITY:{colliders:new Map()},GEOGRAPHIC_INFILL:{chunks:new Map()},requestAnimationFrame:f=>f()});
c.CC_GAME={portGroundAt:(x,z,y)=>{refs.push(y);return y>=2.7?3:.04;}};c.window.CC_GAME=c.CC_GAME;
vm.runInContext(helpers+movement+'\n'+fs.readFileSync(path.join(__dirname,'phase1c-probe.js'),'utf8'),c);
const probe=c.window.__phase1cProbe;probe.stream=async()=>{};
(async()=>{
 const test={id:'canopy-reference-regression',scope:'synthetic fixture',points:[[1000,0],[1005,0]]};
 c.solids.push({x0:999,x1:1006,z0:-2,z1:2,y0:3,h:3.2});
 let result=await probe.physical(test);assert.equal(result.stepDiscontinuities,0);assert.equal(result.blocked,0);assert(refs.every(y=>y<1),'floor query must carry feet, not select an overhead canopy');
 const wall={x0:1002,x1:1002.04,z0:-5,z1:5,h:3};c.solids.push(wall);const original=[...c.solids];result=await probe.physical(test);assert(result.blocked>0,'probe must detect the actual thin wall');assert.equal(result.bodyRadius,.6);assert.equal(result.bodyHeight,1.85);assert.deepEqual(c.solids,original,'temporary probe solids must restore original references');
 c.CC_GAME.portGroundAt=()=>null;result=await probe.physical(test);assert(result.unsupported>0);assert.equal(result.status,'held-findings');assert.equal(result.runtimeEligible,false);
 console.log('Phase 1C probe regression passed: carried feet under canopy, actual thin-wall contact, missing support held, collider restoration.');
})().catch(e=>{console.error(e);process.exitCode=1;});
