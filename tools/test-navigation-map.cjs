const fs=require('fs'),assert=require('assert/strict'),vm=require('vm'),cp=require('child_process');
const source=fs.readFileSync('tools/city-map.js','utf8'),ctx=vm.createContext({Map,Set,Math});vm.runInContext(source.slice(source.indexOf('function navLabelGrid('),source.indexOf('function navIcon(')),ctx);
const reserve=ctx.navLabelGrid();assert(reserve({x:0,y:0,w:60,h:20}));assert(!reserve({x:50,y:10,w:20,h:20}));assert(reserve({x:70,y:0,w:40,h:20}));assert(!reserve({x:80,y:0,w:1,h:1}));assert(reserve({x:-100,y:-100,w:20,h:20}));
assert(!source.includes('MIAMI_MAP'),'No fabricated map geography');assert(!source.includes('Scallywag Skydeck'),'Secret stays unmarked');assert(source.includes('navVisibleBuildings'));assert(source.includes('navStaticCaches'));assert(source.includes('ROAD+2'));
const before=cp.execFileSync('git',['show','HEAD:index.html'],{encoding:'utf8',maxBuffer:30e6}),after=fs.readFileSync('index.html','utf8');
function removeMap(s){s=require('./navigation/pilot-preservation.cjs').withoutSinglePilot(s);s=s.replace(/^CC_GAME\.portMapData=.*\n/m,'');const start=s.indexOf('function drawStatusMap(now) {'),middle=s.indexOf('  // list\n',start);s=s.slice(0,start)+s.slice(middle);const markers=['// Stylized Miami geography','// Map presentation only.'];const mapStart=Math.max(...markers.map(m=>s.indexOf(m)));const mapEnd=s.indexOf('// ---------- gang intel (I):',mapStart);return s.slice(0,mapStart)+s.slice(mapEnd);}
assert.equal(removeMap(before),removeMap(after),'Only map implementation changes allowed');
assert.equal(cp.execFileSync('git',['diff','--name-only','HEAD','--','models','cc','cards','tools/creator']).toString(),'');
console.log('Navigation map checks passed: label collisions, shared cache/index, secrecy, live-world data, and map-only scope.');
