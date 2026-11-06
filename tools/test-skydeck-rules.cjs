const assert=require('node:assert/strict'),fs=require('node:fs'),vm=require('node:vm'),path=require('node:path');
const source=fs.readFileSync(path.join(__dirname,'../index.html'),'utf8');
const fn=name=>{const a=source.indexOf('function '+name+'(');assert(a>=0,name);return source.slice(a,source.indexOf('\n}',a)+2);};
const helper=source.slice(source.indexOf('// ==== SKYDECK RULES BEGIN ===='),source.indexOf('// ==== SKYDECK RULES END ===='));
class V3{constructor(x=0,y=0,z=0){Object.assign(this,{x,y,z});}set(x,y,z){Object.assign(this,{x,y,z});return this;}}
const root=()=>({visible:true,position:{set(){}},scale:{setScalar(){}}});
const actor=(char,gi,x=150,y=110,z=14)=>({char,gi,x,y,z,gang:gi>=0?{}:undefined,state:'idle',hp:100,maxHp:100,cash:70,weapon:'knife',rig:{root:root(),staticCharacter:char==='bully'?{standing:{visible:false},seated:{visible:true}}:null},bar:{g:{}},stats:{armor:100},vx:0,vz:0});
const player={...actor('artist',4),state:'ok'},bully=actor('bully',4,147.7),models=[actor('ofmodel',4,152),actor('ofmodel2',4,153),actor('ofmodel3',4,154),actor('ofmodel',4,155)];
const rivalA=actor('patron',0),rivalB=actor('spy',1),street=actor('bookie',0,150,0),outsider=actor('local',undefined);outsider.gang=null;
const shots=[],ctx=vm.createContext({Math,Object,Number,Set,V3,P:player,SCALLY:4,TOWER:{deck:110,center:[156,0],helipad:[157,110.5,-30.8]},HOSPITAL:{x:5,z:7,name:'Hospital'},enemies:[bully,...models,rivalA,rivalB,street],CIVS:[outsider],COPS:[],FOLLOW:[],GANGS:[{name:'Rivals',spots:[[-90,-40]]},{name:'Others',spots:[[80,40]]},{},{},{name:'Scallywags',spots:[[20,20]]}],isDeletedCharacter:()=>false,isGodTier:e=>e&&e.char==='bully',armNpc(e,k){e.weapon=k;},chest:(e,out)=>out.set(e.x,e.y+1.3,e.z),freeSpot:(x,z)=>[x,z],groundAt:()=>0,toughness:()=>1,rivalStat:()=>null,UNKILLABLE:new Set(['bully']),burst(){},SFX:{punch(){},hurt(){},block(){}},cashPop(){},makeWanted(){},showBanner(){},TR:{},rig:{root:root()},cam:{focus:{set(){}}},endHunts(){},CC_GAME:{equipCharacterWeapon(e,k){e.weapon=k;}},TW:{cast:{bully},ofs:models},ENV:{speed:1},solids:[],HELI:{ready:true,landed:true,on:false,x:157,y:110.5,z:-30.8,g:{position:{set(){}},rotation:{set(){}}},rotor:{rotation:{y:0}},tail:{rotation:{x:0}}}});
vm.runInContext(helper+'\n'+fn('damageChar')+'\n'+fn('playerHit')+'\n'+fn('hurtPlayer')+'\n'+fn('koEnemy')+'\n'+fn('hurtEnemy')+'\n'+fn('stepSkydeckBully'),ctx);
ctx.npcFire=(e,t)=>{shots.push(e.char);ctx.damageChar(t,18,1,0,'gun',e);e.fireCool=1;};
assert(ctx.isSkydeckProtected(player));assert(ctx.isSkydeckProtected(models[0]));assert(!ctx.isSkydeckProtected(street));assert(!ctx.actorOnSkydeck({...player,x:200}));assert(!ctx.actorOnSkydeck({...player,y:100}));assert(!ctx.isSkydeckRival(outsider));
ctx.damageChar(models[0],1e9,1,1,'boom',rivalA);ctx.hurtEnemy(models[0],{dmg:1e9},1,1);ctx.koEnemy(models[0]);ctx.playerHit(1e9,1,1,'gun');ctx.hurtPlayer(rivalA,{dmg:1e9});assert.equal(models[0].hp,100);assert.equal(player.hp,100);
ctx.updateSkydeckDefense();for(const e of [bully,...models])ctx.stepSkydeckDefender(e,.1);
assert.equal(shots.length,5,'Bully and every O.F. model fire in the volley');assert.equal(rivalA.state,'ko');assert.equal(rivalB.state,'ko');assert.equal(street.state,'idle');assert.equal(bully.sitting,false);assert.equal(models[0].weapon,'pistol');
ctx.updateSkydeckDefense();assert.equal(models[0].weapon,'knife','original loadout restored after defense');
ctx.respawnCharacter(rivalA);assert.equal(rivalA.x,-90);assert.equal(rivalA.z,-40);assert.equal(rivalA.y,0);assert.equal(rivalA.hp,100);assert.equal(rivalA.cash,0);assert.equal(rivalA.weapon,'fists');assert.equal(rivalA.fight,null);
outsider.state='ko';ctx.updateCharacterRespawns(7.9);assert.equal(outsider.state,'ko');ctx.updateCharacterRespawns(.1);assert.equal(outsider.state,'idle');assert.equal(outsider.x,5);assert.equal(outsider.z,7);
player.gi=-1;player.state='ko';ctx.respawnCharacter(player);assert.equal(player.x,5);assert.equal(player.state,'ok');player.gi=4;player.state='ko';ctx.respawnCharacter(player);assert.equal(player.x,20);assert.equal(player.z,20);
const deleted=actor('deleted',0);deleted.state='ko';deleted.deletedCast=true;ctx.enemies.push(deleted);ctx.updateCharacterRespawns(100);assert.equal(deleted.state,'ko');
// Flight scheduling waits for the player to finish, then carries exactly three companions.
ctx.updateBullyEntourage();assert.equal(bully.escorts.length,3);ctx.HELI.on=true;bully.tourHours=3;ctx.updateBullyTour(.1);assert(!ctx.HELI.bullyTour);ctx.HELI.on=false;
const before=[player.x,player.y,player.z];ctx.updateBullyTour(.1);assert(ctx.HELI.bullyTour);assert.equal(ctx.HELI.bullyTour.crew.length,4);assert(ctx.HELI.bullyTour.crew.every(e=>e.bullyTour&&e.inHeli));
for(let i=0;i<2000&&ctx.HELI.bullyTour;i++)ctx.updateBullyTour(.1);
assert.equal(ctx.HELI.bullyTour,null);assert(ctx.HELI.landed);assert.equal(bully.deckSeat,1);assert.equal(bully.x,165.7);assert.equal(bully.y,110);assert.equal(bully.sitting,true);assert.equal(bully.escorts.length,3);assert(bully.escorts.every(e=>!e.inHeli&&!e.bullyTour&&e.y===110));assert.deepEqual([player.x,player.y,player.z],before,'NPC tour does not move the player');
console.log('Skydeck checks passed: all defenders shoot, friendly immunity, lethal rival hits, turf/hospital respawns, empty rival loadouts, deletion safety, timed four-person tour and new seat on return.');
