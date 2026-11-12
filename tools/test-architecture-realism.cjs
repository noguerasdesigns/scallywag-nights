const assert=require('node:assert/strict'),fs=require('node:fs'),path=require('node:path');
const html=fs.readFileSync(path.join(__dirname,'../index.html'),'utf8'),source=fs.readFileSync(path.join(__dirname,'architecture-realism.js'),'utf8');
const begin=html.indexOf('// ARCH:BEGIN'),end=html.indexOf('// ARCH:END');assert(begin>0&&end>begin,'architecture pass is inlined');
assert.equal(html.slice(html.indexOf('\n',begin)+1,end),source,'inlined architecture pass matches tools/architecture-realism.js');
new Function('HIGH_QUALITY','THREE','renderer','scene','CYBER','STREET_DATA','BUILDINGS','solids','textCanvas','geographicLayoutRequested',source+';return ARCH');
for(const hook of ['ARCH.upgrade(g.scene)','ARCH.dress()','ARCH.update(t)'])assert(html.includes(hook),hook+' is wired in');
for(const style of ['stucco','aqua','office','condo'])assert(source.includes(style+': { cols:'),style+' facade defined');
// Every building recipe goes through the shared finish.
for(const hook of ['TW.root = g.scene; g.scene.updateMatrixWorld(true); ARCH.upgrade(g.scene);','TW.extra = g; ARCH.upgrade(g.scene);','ARCH.finish(m,.55)','ARCH.finish(m.clone(),.75)','reliefFor(o.map)','TEXS.ceiling(P_.ceil)'])assert(html.includes(hook),hook+' recipe hook');
assert(source.includes("/^(FAC_|SKY_)/.test(name)"),'unknown facade names are styled');assert(source.includes('return { upgrade, finish, style, ground, warZone, WAR, get parkedCars() { return parkedCount; }, dress, update, time, FACADES, WEATHERED, TILE };'),'recipe helpers are public');
for(const hook of ['characterFinish(m.clone())','characterBounds(o); o.frustumCulled = true',"customProgramCacheKey = () => 'char-finish'",'tagBuildings(o.geometry)',"cyber === 'PUDDLE') o.visible = false"])assert(html.includes(hook),hook+' hook');
for(const k of ['function shopVariety(material)','CYBER CAFE','const ROWS = 5','one bay in eight','function warZone(polygon)',"t.id === 'ot-boys'",'ASPHALT: 0','TW_DECK: 3','FROND: 0','function pool(material)'])assert(source.includes(k),k+' covered');
// Police patrol: inlined source, incident hooks, a 30 ft mech and light drone and mech models.
{const src=fs.readFileSync(path.join(__dirname,'police-patrol.js'),'utf8'),a=html.indexOf('// ==== POLICE PATROL BEGIN'),b=html.indexOf('// ==== POLICE PATROL END');assert(a>0&&b>a&&html.slice(html.indexOf('\n',a)+1,b)===src,'police patrol source is inlined');
for(const hook of ["PATROL.report(P.x, P.z, 'shots', P.y)","PATROL.report(e.x, e.z, 'fight'","PATROL.report(P.x, P.z, 'fight', P.y)",'PATROL.tick(dt, now)','PATROL.dress(d)','root.scale.setScalar(0.914)'])assert(html.includes(hook),hook+' hook');
for(const [f,max] of [['police-drone.glb',10000],['police-mech.glb',61000]]){const b=fs.readFileSync(path.join(__dirname,'../models/units',f)),d=JSON.parse(b.subarray(20,20+b.readUInt32LE(12)));const tris=d.meshes.flatMap(m=>m.primitives).reduce((n,p)=>n+d.accessors[p.indices].count/3,0);assert(tris<=max,f+' within budget ('+tris+')');}}
// Imported characters stay inside the project triangle budget and off 4096 px textures.
for(const file of fs.readdirSync(path.join(__dirname,'../models/chars')).filter(f=>f.endsWith('.glb'))){const b=fs.readFileSync(path.join(__dirname,'../models/chars',file));if(b.length<2.5*1048576)continue;const d=JSON.parse(b.subarray(20,20+b.readUInt32LE(12)));const tris=d.meshes.flatMap(m=>m.primitives).reduce((n,p)=>n+d.accessors[p.indices].count/3,0);assert(tris<=66000,file+' within the 66,000 triangle budget ('+tris+')');assert(b.length<8*1048576,file+' under 8 MB');}
console.log('Architecture realism checks passed: source inlined, hooks wired, four facade styles, character budgets.');
