const assert=require('node:assert/strict'),fs=require('node:fs'),vm=require('node:vm');
const source=fs.readFileSync('index.html','utf8');
const helpers=source.slice(source.indexOf('const RADIUS ='),source.indexOf('/* ============================================================\n   5. CHARACTER'));
const movement=source.slice(source.indexOf('function resolveWalls('),source.indexOf('\nfunction moveDir()'));
const context=vm.createContext({window:{__phase1cProbe:{stream:async()=>{},move:()=>{}}},Math,Map,Set,performance,solids:[],STEP:.3,clamp:(v,a,b)=>Math.max(a,Math.min(b,v)),GROUND_FLOORS:{pending:new Map()},WALKIN_STORES:{instances:new Map()},MAPPED_CITY:{colliders:new Map(),groups:new Map()},GEOGRAPHIC_INFILL:{chunks:new Map()},BRICKELL_GEOGRAPHY:{chunks:new Map([['0_0.json',Promise.resolve({userData:{surfacesReady:true}})]]),floorData:new Map([['0_0.json',{}]])},requestAnimationFrame:f=>f()});
context.CC_GAME={portGroundAt:()=>.06};context.window.CC_GAME=context.CC_GAME;context.MAPPED_CITY.groups.set('0_0.json',{});context.MAPPED_CITY.colliders.set('0_0.json',[]);
vm.runInContext(helpers+movement+'\n'+fs.readFileSync('tools/navigation/stage2-probe.js','utf8'),context);
Object.assign(context,{P:{x:100,y:.06,z:100},enemies:[],CIVS:[],COPS:[],BOSSES:[],TW:{cast:{},ofs:[]},CAST_RIGS:new Set(),POLICE_WORLD:{command:{units:[]}}});
const route={id:'synthetic-only',osmWayId:'test-only',routeWorldXZ:[[10,10],[12,10]],proposedSpawnXZ:[11,10]};
(async()=>{
 let row=await context.window.__stage2Sweep(route);assert.equal(row.centreSamples,15);assert(row.spacingMetres<=.15);assert.equal(row.supportSamples,255);assert.equal(row.bodyContacts,0);assert.equal(row.unsupported,0);assert.equal(row.turnarounds.length,2);assert.equal(row.runtimeEligible,false);
 context.solids.push({x0:10.9,x1:11.1,z0:9,z1:11,h:3});let before=context.solids.slice();row=await context.window.__stage2Sweep(route);assert(row.bodyContacts>0);assert(row.maxSweepCorrection>.03);assert.deepEqual(context.solids,before);
 context.solids.length=0;context.solids.push({x0:9,x1:13,z0:9,z1:11,y0:1.5,h:2});row=await context.window.__stage2Sweep(route);assert(row.lowHeadroom>0);assert.equal(row.spawn.approved,false);
 context.solids.length=0;context.CC_GAME.portGroundAt=()=>null;row=await context.window.__stage2Sweep(route);assert.equal(row.unsupported,row.supportSamples);assert.equal(row.spawn.supported,false);assert.equal(row.physicalStatus,'HELD-physical-findings');
 context.CC_GAME.portGroundAt=()=>.06;context.BRICKELL_GEOGRAPHY.chunks.clear();row=await context.window.__stage2Sweep(route);assert.equal(row.physicalStatus,'HELD-physical-findings');
 context.BRICKELL_GEOGRAPHY.chunks.set('0_0.json',Promise.resolve({userData:{surfacesReady:true}}));context.solids.push({x0:10.9,x1:11.1,z0:10.8,z1:11,h:3});row=await context.window.__stage2Sweep({...route,qaRadius:.955,qaContactRadius:.955});assert(row.bodyContacts>0,'full passive-body envelope holds near obstruction');
 console.log('PASS: complete endpoint-inclusive <=0.15m sweep; sixteen rim support samples; full passive-body buffer; wall/headroom/missing-floor/missing-chunk failures held; original solids restored; no approval.');
})().catch(e=>{console.error(e);process.exitCode=1});
