const assert = require('node:assert/strict');
const fs = require('node:fs');
const vm = require('node:vm');
const source = fs.readFileSync(require('node:path').join(__dirname, '../index.html'), 'utf8');
const helpers = source.slice(source.indexOf('const RADIUS ='), source.indexOf('/* ============================================================\n   5. CHARACTER'));
const movement = source.slice(source.indexOf('function resolveWalls('), source.indexOf('\nfunction moveDir()'));
const context = vm.createContext({ window:{}, Math, solids: [], STEP: .3, clamp: (v, a, b) => Math.max(a, Math.min(b, v)) });
vm.runInContext(helpers + movement + '\nthis.move=resolveWalls;this.ceiling=shieldCeiling;', context);
const body = (x, z, y = 0) => ({ x, z, y, vx: 38, vz: 5, vy: 16, scale: 1 });
const wall = { x0: 0, x1: .04, z0: -10, z1: 10, h: 30 };
context.solids.push(wall);
let actor = body(-2, 0);
let [x, z] = context.move(actor, 2, 0, 0);
assert(x < -.6, 'fast movement must not tunnel through a thin wall');
assert.equal(actor.vx, 0, 'normal velocity must stop');
assert.equal(actor.vz, 5, 'tangent velocity must survive');
[x,z] = context.move(body(-2,0), 2, 3, 0);
assert(x < -.6 && Math.abs(z-3)<1e-6, 'diagonal movement must slide along walls');
actor=body(-2,0);actor.flying=true;
[x]=context.move(actor, 2, 0, 0);assert(x < -1.1, 'flight shields must cover the leaning model');
actor=body(-2,0);actor.scale=1.5;
[x]=context.move(actor, 2, 0, 0);assert(x < -.9, 'larger characters need larger shields');
context.solids.length=0;
context.solids.push({x0:-5,x1:5,z0:-5,z1:5,y0:10,h:10.15});
assert.equal(context.groundAt(0,0,15),10.15,'falling must find the rooftop surface');
assert.equal(context.groundAt(6,0,15),0,'walking off a roof must lose support');
actor=body(-6,0,0);[x]=context.move(actor,6,0,0);assert.equal(x,6,'characters must walk below overhead roofs');
actor=body(0,0,7);assert.equal(context.ceiling(actor,12),8.15,'fast ascent must stop the head at the roof underside');
assert.equal(actor.vy,0);
actor=body(0,0,12);assert.equal(context.ceiling(actor,13),13,'actors above a rooftop must remain free to ascend');
context.solids.length=0;context.solids.push({x0:0,x1:2,z0:-1,z1:1,h:.2});
[x]=context.move(body(-2,0),1,0,0);assert.equal(x,1,'low steps must remain traversable');
context.solids[0].h=5;
[x,z]=context.move(body(1,0),1,0,0);assert(x <= -.6 || x >= 2.6 || Math.abs(z)>=1.6,'overlapping spawns must be pushed clear');
console.log('Collision checks passed: tunnelling, sliding, flight, scale, rooftop landing/edges, ceilings, steps, overlap recovery.');

// The city importer must select upward roof surfaces and rooftop railings only.
class Vector3 {
  fromBufferAttribute(p,i) { [this.x,this.y,this.z]=p.vertices[i];return this; }
  applyMatrix4() { return this; }
}
context.THREE={Vector3};context.canvas={dataset:{}};
const importer=source.slice(source.indexOf('function registerRoofShields('),source.indexOf('// collision helpers ---'));
vm.runInContext(importer+'\nthis.importRoofs=registerRoofShields;',context);
function mesh(name,vertices){return {isMesh:true,material:{name,userData:{}},geometry:{attributes:{position:{vertices,count:vertices.length}}},matrixWorld:{}};}
const roof=mesh('ROOF',[[0,10,4],[4,10,4],[4,10,0],[0,10,4],[4,10,0],[0,10,0]]);
const rail=mesh('GLASSRAIL',[[0,10,0],[4,10,0],[4,11,0],[0,10,0],[4,11,0],[0,11,0]]);
const lowerRail=mesh('GLASSRAIL',[[0,2,0],[4,2,0],[4,3,0]]);
const ac=mesh('AC',[[1,11.4,3],[3,11.4,3],[3,11.4,1],[1,11.4,3],[3,11.4,1],[1,11.4,1]]);
context.solids.length=0;context.importRoofs({traverse:visit=>[roof,rail,lowerRail,ac].forEach(visit)});
assert.equal(context.solids.length,3,'roof triangles must deduplicate; only rooftop railings should be added');
assert.equal(context.canvas.dataset.roofShields,'1');
assert.equal(context.groundAt(.5,2,12),10,'imported rooftop should support landing at its visible height');
console.log('Visible roof import checks passed: surface height, deduplication and railing selection.');

assert.equal(context.groundAt(2,2,12),11.4,'rooftop equipment must have a solid top');
actor=body(-2,2,10);[x]=context.move(actor,2,2,10);assert(x<.4,'rooftop equipment must block movement through its sides');

// Underground rooms must not collide with unbounded columns below surface buildings.
