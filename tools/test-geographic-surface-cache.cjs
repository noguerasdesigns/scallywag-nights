const fs=require('node:fs'),vm=require('node:vm'),assert=require('node:assert/strict');
const source=fs.readFileSync('tools/brickell-world.js','utf8');
class Group{constructor(){this.children=[];this.userData={};this.visible=false;}add(o){this.children.push(o);o.parent=this;}remove(o){this.children=this.children.filter(c=>c!==o);o.parent=null;}}
class Shape{constructor(points){this.points=points;this.holes=[];}}
class Geometry{constructor(shape){this.shape=shape;this.attributes={uv:{count:0}};this.disposed=0;}dispose(){this.disposed++;}}
class Mesh{constructor(geometry,material){Object.assign(this,{geometry,material,userData:{},rotation:{},position:{}});}}
const land={type:'Polygon',coordinates:[[[0,0],[4,0],[4,4],[0,0]]]},material={userData:{}},data={land,roads:land};
let fetches=0,mappedLoads=0,failPrefetch=false,frames=0;
const geo={ready:true,data:{chunks:[],waterLevels:{bay:-.08,river:-.35}},floorData:new Map(),chunks:new Map(),root:new Group(),materials:{land:material,road:material}};
const ctx=vm.createContext({URLSearchParams,location:{search:''},Math,Map,Set,WeakSet,Promise,Error,setTimeout,performance:{now:()=>10},requestAnimationFrame:f=>{frames++;setImmediate(f);},P:{x:0,z:0},camera:{position:{x:0,z:0}},BRICKELL_GEOGRAPHY:geo,THREE:{Group,Shape,Path:Shape,Vector2:class{constructor(x,y){this.x=x;this.y=y;}},ShapeGeometry:Geometry,Mesh},fetch:async()=>{fetches++;if(failPrefetch)throw Error('optional failure');return {ok:true,json:async()=>data};},loadMappedBuildings:async()=>{mappedLoads++;}});
vm.runInContext(source.slice(source.indexOf('function geographicSurface('),source.indexOf('function migrateBrickellTower('))+'\nthis.cache=GEOGRAPHIC_SURFACE_CACHE;',ctx);
const cache=ctx.cache;cache.graceMs=0;
function addCell(x){const cell={file:x+'_0.json',x,z:0};geo.data.chunks.push(cell);geo.floorData.set(cell.file,data);return cell;}
(async()=>{
 const cell=addCell(20),group=await ctx.loadBrickellChunk(cell);assert.equal(mappedLoads,1);assert.equal(group.children.length,2);const original=group.children.map(o=>o.geometry),shared=new Geometry();const store=new Mesh(shared,material);group.add(store);cache.hiddenLimit=0;
 ctx.trimGeographicSurfaces(0,0);assert.equal(group.children.length,1);assert.equal(shared.disposed,0);assert(original.every(g=>g.disposed===1));assert(geo.floorData.has(cell.file));assert(geo.chunks.has(cell.file));
 const restored=await ctx.loadBrickellChunk(cell);assert.equal(restored,group);assert.equal(mappedLoads,1,'surface restoration must never rebuild mapped buildings/indexes/interiors');assert.equal(group.children.length,3);assert.equal(group.children[0],store);assert.equal(cache.reloaded,1);assert(group.children.slice(1).every(o=>o.material===material));
 group.visible=true;ctx.trimGeographicSurfaces(0,0);assert(group.userData.surfacesReady,'visible group pinned');group.visible=false;ctx.P.x=5000;ctx.trimGeographicSurfaces(0,0);assert(group.userData.surfacesReady,'player support pinned');ctx.P.x=0;ctx.camera.position.x=5000;ctx.trimGeographicSurfaces(0,0);assert(group.userData.surfacesReady,'camera pinned');ctx.camera.position.x=0;
 ctx.SCALLY_SHUTTLE={ready:true,x:5000,z:0,phase:'flight',pads:[{x:7500,z:0}],index:0};ctx.trimGeographicSurfaces(0,0);assert(group.userData.surfacesReady,'helicopter pinned');ctx.SCALLY_SHUTTLE.ready=false;
 cache.loading.add(cell.file);ctx.trimGeographicSurfaces(0,0);assert(group.userData.surfacesReady,'whole chunk loading pinned');cache.loading.clear();const lease={x:5000,z:0};cache.leases.add(lease);ctx.trimGeographicSurfaces(0,0);assert(group.userData.surfacesReady,'concurrent demand lease pinned');cache.leases.clear();
 cache.tasks.set(cell.file,Promise.resolve());ctx.trimGeographicSurfaces(0,0);assert(group.userData.surfacesReady,'pending surface build pinned');cache.tasks.clear();cache.enabled=false;ctx.trimGeographicSurfaces(0,0);assert(group.userData.surfacesReady,'rollback prevents disposal');cache.enabled=true;
 // Reload repeatedly: the same group/store/material/JSON survive, without collider or lobby work.
 for(let i=0;i<4;i++){ctx.trimGeographicSurfaces(0,0);await Promise.all([ctx.loadBrickellChunk(cell),ctx.loadBrickellChunk(cell)]);assert.equal(group.children.length,3);assert.equal(mappedLoads,1);}
 for(let i=0;i<30;i++){const x=100+i*10;geo.data.chunks.push({file:x+'_0.json',x,z:0});ctx.prefetchGeographicData(x*250-700,125);await new Promise(setImmediate);assert(cache.prefetch.size<=12);assert.equal(geo.floorData.size,1,'speculation cannot retain collision/map JSON indefinitely');}
 failPrefetch=true;ctx.prefetchGeographicData(30000,125);await new Promise(setImmediate);assert(cache.prefetch.size<=12);failPrefetch=false;
 // A full stationary cache must not churn speculative requests.
 const oldPrefetch=cache.prefetch;cache.prefetch=new Map();for(let x=0;x<4;x++)for(let z=0;z<3;z++)cache.prefetch.set(x+'_'+z+'.json',Promise.resolve(data));const oldFetches=fetches;
 for(let i=0;i<5;i++){ctx.prefetchGeographicData(0,0);await new Promise(setImmediate);}assert.equal(fetches,oldFetches);cache.prefetch=oldPrefetch;
 // Demand consuming an in-flight failed speculation must retry normally.
 const fallback={file:'700_0.json',x:700,z:0};geo.data.chunks.push(fallback);failPrefetch=true;ctx.prefetchGeographicData(700*250-700,125);const demand=ctx.loadBrickellChunk(fallback);failPrefetch=false;await demand;assert(geo.floorData.has(fallback.file));assert.equal(mappedLoads,2);
 console.log('PASS: exclusive surface disposal, visible/player/camera/helicopter/loading pins, rollback, concurrent reload deduplication, persistent mapped/interior/material/data ownership and bounded data-only prefetch.');
})().catch(e=>{console.error(e);process.exitCode=1;});
// Enforce bundle/source identity and preservation outside the explicitly scoped adapter.
const cp=require('node:child_process'),html=fs.readFileSync('index.html','utf8'),baseline=cp.execFileSync('git',['show','4969eff:index.html'],{encoding:'utf8',maxBuffer:30e6});
function outsideAdapter(s){
 s=require('./test-store-sign-layer.cjs').restorePriorStoreSource(s);
 // Phase 2B's separately tested, four-ID passive layer is an approved later change.
 // Restore only that exact queue hook and remove its appended namespace before the old scope comparison.
 const pilot=s.indexOf('\n// Four-building passive facade pilot.');if(pilot>=0){const end=s.indexOf('// Geographic placement adapter.',pilot);s=s.slice(0,pilot)+'\n'+s.slice(end);s=s.replace('function queueArchitecturalLobby(spec,parent){if(spec){GROUND_FLOORS.pending.set(spec.id,{spec,parent});installPilotFacade(spec,parent);}}','function queueArchitecturalLobby(spec,parent){if(spec)GROUND_FLOORS.pending.set(spec.id,{spec,parent});}');}
 const a=s.indexOf('// Geographic placement adapter.'),b=s.indexOf('// Generated architecture occupies',a);return s.slice(0,a)+s.slice(b);
}
assert.equal(outsideAdapter(html),outsideAdapter(baseline),'all unrelated runtime code must remain byte-identical');
assert(html.includes(source),'bundled geographic adapter must match its editable source');
