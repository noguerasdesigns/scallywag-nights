const assert = require('node:assert/strict');
const fs = require('node:fs');
const vm = require('node:vm');
const source = fs.readFileSync(require('node:path').join(__dirname, '../index.html'), 'utf8');
const passengers = source.slice(source.indexOf('function boardNpcTrain('), source.indexOf('function civilianTransit('));
const civilians=[],enemies=[];
const context=vm.createContext({Math, CIVS:civilians, enemies, TR:{lines:[]}, _trp:{},
 freeSpot:(x,z)=>[x,z],groundAt:()=>0,
 trainPose:(t,k,out)=>Object.assign(out,{x:t.s,z:k*10,yaw:.4})});
vm.runInContext(passengers,context);
const line={def:{deck:9.6,depth:1},stations:[{kiosk:[0,0],exit:[2,0]},{kiosk:[20,0],exit:[22,0]}],trains:[]};
const train={line,state:'dwell',stopIdx:0,s:0,cars:[{},{}],passengers:[],boardClock:0};line.trains.push(train);context.TR.lines.push(line);
function npc(){const e={civ:true,x:2,z:0,y:0,state:'idle',vx:1,vz:1,vy:0,rig:{root:{visible:true,position:{set(){}}}},bar:{g:{visible:true}}};civilians.push(e);return e;}
const e=npc();assert(context.boardNpcTrain(train,e));assert.equal(train.passengers.length,1);assert.equal(e.rig.root.visible,false);assert.equal(e.vx,0);
assert.equal(context.boardNpcTrain(train,e),false,'duplicate boarding must be rejected');
train.state='run';train.s=30;context.updateNpcTransit(.016);assert.equal(e.x,30,'passengers must travel with the train');assert.equal(e.y,11.1);
assert.equal(context.leaveNpcTrain(e),false,'passengers must not exit a moving train');
assert.equal(context.boardNpcTrain(train,npc()),false,'boarding moving trains must be rejected');
train.state='dwell';train.stopIdx=1;e.transitRide.stops=1;context.arriveNpcTrain(train);
assert.equal(e.transitRide,null);assert.equal(e.y,0);assert(e.rig.root.visible);assert.equal(e.transitCooldown,35);
const follower=npc();assert(context.boardNpcTrain(train,follower,true));follower.transitRide.stops=1;context.arriveNpcTrain(train);assert(follower.transitRide,'companions should wait for player exit');assert(context.leaveNpcTrain(follower));
const injured=npc();injured.state='ko';assert.equal(context.boardNpcTrain(train,injured),false);
const fighter=npc();fighter.fight={};assert.equal(context.boardNpcTrain(train,fighter),false);
train.passengers=Array(20).fill({});assert.equal(context.boardNpcTrain(train,npc()),false,'car capacity must be enforced');
console.log('Transit checks passed: boarding guards, capacity, passenger transport, stop-only exit, companions, safe alighting.');
