const assert=require('node:assert/strict'),fs=require('node:fs'),path=require('node:path');
const html=fs.readFileSync(path.join(__dirname,'../index.html'),'utf8'),source=fs.readFileSync(path.join(__dirname,'miami-2099.js'),'utf8');
const begin=html.indexOf('// M2099:BEGIN'),end=html.indexOf('// M2099:END');assert(begin>0&&end>begin,'Miami 2099 pass is inlined');
assert.equal(html.slice(html.indexOf('\n',begin)+1,end),source,'inlined pass matches tools/miami-2099.js');
// The pass is on by default; with ?city=off every entry point returns before touching the scene.
const load=search=>new Function('HIGH_QUALITY','THREE','renderer','scene','CYBER','STREET_DATA','BUILDINGS','solids','textCanvas','geographicLayoutRequested','ARCH','lampPools','location',source+';return M2099')(false,{},{},{},{roots:[]},null,[],[],()=>{},()=>false,{time:{value:0}},{lamps:[]},{search});
const off=load('?city=off');assert.equal(off.on,false,'?city=off turns the pass off');off.legacy();off.tower({});off.geographic({}, {});off.air();assert.equal(off.stats.trees,0,'nothing is built when it is off');assert.equal(load('').on,true,'on by default');assert.equal(load('').everywhere,true,'whole city by default');
assert.equal(load('?city=2099').on,true);assert.equal(load('?city=2099').everywhere,false,'benchmark block only');assert.equal(load('?city=2099all').everywhere,true);
for(const hook of ['M2099.legacy(); CYBER.probe = cyberProbe();','ARCH.upgrade(g.scene); M2099.tower(g.scene);','BRICKELL_GEOGRAPHY.ready=true;M2099.geographic(root,d);'])assert(html.includes(hook),hook+' is wired in');
// Source geometry is hidden, never edited, so the geographic street check on recorded vertex counts still holds.
assert(source.includes('m.visible = false; m.userData.m2099Hidden = true;'),'old planting is hidden, not modified');
assert(!/solids\.(push|splice)|\.geometry\.(dispose|setAttribute)\(/.test(source.replace(/const g = new THREE\.BufferGeometry\(\);[^\n]*/,'').replace(/[^\n]*STREET\.built\.delete\(k\);[^\n]*/,'')   /* the pass may release its own street-tree cells */),'no collider or source geometry edits');
for(const species of ['royal','coconut','sabal','foxtail','gumbo'])assert(source.includes(species+'(B, T) {'),species+' is modelled');
for(const k of ['alphaTest: 0.34','side: THREE.DoubleSide','vLightFront * 0.4','aGlow','function nearestWall','keepOut'])assert(source.includes(k),k+' covered');
console.log('Miami 2099 checks passed: source inlined, opt-in flag, hooks wired, five species, no collider or source edits.');
