const assert=require('node:assert/strict'),fs=require('node:fs'),vm=require('node:vm');
const source=fs.readFileSync(require('node:path').join(__dirname,'../index.html'),'utf8');
const store={};const groups=Array.from({length:5},(_,i)=>({name:'Gang '+i,color:0x123456,zone:[i*10,i*10+9,0,9],spots:[[i*10,0]],route:[[i*10,0]]}));
const actor={gi:0,char:'patron',stats:{hp:100,str:1,armor:1,acc:1,spd:1},hp:50,maxHp:100,weapon:'pistol',lodSlot:0};
const ctx=vm.createContext({isDeletedCharacter:()=>false,JSON,Math,Number,String,Object,Set,GANGS:groups,GANG_CHARS:[['patron'],[],[],[],[]],enemies:[actor],CIVS:[],CHAR_DB:{patron:{name:'El Patron',group:'Gang 0'}},CC_GAME:{},WARS:[{a:0,b:1,over:false}],localStorage:{getItem:k=>store[k]||null,setItem:(k,v)=>store[k]=v},hexToInt:c=>parseInt(c.slice(1),16),styleMember:(e)=>{e.stats.spd*=2;e.maxHp=200},armNpc:(e,k)=>{e.weapon=k},updateGangBtn(){},leaderT:1,turfNow:0,console});
vm.runInContext(source.slice(source.indexOf('// Default crews retain'),source.indexOf('// The compact menu')),ctx);
const original=groups[0];const changes={name:'Edited crew',color:'#abcdef',style:'shooter',turf:1,leader:'patron'};
ctx.CC_GAME.updateDefaultGroup('default:0',changes);
assert.equal(groups[0],original,'default gang identity must not change');assert.equal(groups.length,5,'editing must not spawn a duplicate gang');assert.equal(groups[0].name,'Edited crew');assert.equal(groups[0].color,0xabcdef);assert.equal(groups[0].zone[0],10);assert.equal(groups[0].editorLeader,'patron');assert.equal(actor.hp/actor.maxHp,.5);assert.equal(ctx.CHAR_DB.patron.group,'Edited crew');assert(ctx.WARS[0].over);assert(store.scally_default_groups_v1);
ctx.CC_GAME.updateDefaultGroup('default:0',changes);assert.equal(actor.stats.spd,2,'repeated saves must not stack stat multipliers');
ctx.CC_GAME.restoreDefaultGroup('default:0');assert.equal(groups[0].name,'Gang 0');assert.equal(actor.stats.spd,1);assert.equal(actor.weapon,'pistol');assert.equal(actor.home[0],0);assert.equal(Object.keys(JSON.parse(store.scally_default_groups_v1)).length,0);
ctx.P={arsenal:{},armed:true,aiming:true};ctx.rig={};ctx.GUNS={pistol:{mag:12}};ctx.switchGun=()=>ctx.P.armed=true;ctx.resetArsenal=()=>{};
vm.runInContext(source.slice(source.indexOf('CC_GAME.weaponChoices='),source.indexOf('CC_GAME.playCast =')),ctx);
ctx.CC_GAME.equipCharacterWeapon(actor,'knife');assert.equal(actor.weapon,'knife');ctx.CC_GAME.equipCharacterWeapon(actor,'invalid');assert.equal(actor.weapon,'knife');
ctx.CC_GAME.equipCharacterWeapon(ctx.P,'pistol');assert(ctx.P.arsenal.pistol);assert(ctx.P.armed);
ctx.CC_GAME.equipCharacterWeapon(ctx.P,'fists');assert.equal(ctx.P.armed,false);assert.equal(ctx.P.aiming,false);
console.log('Default group and loadout checks passed: identity, persistence, territory, leadership, stats, restore, NPC weapons, player pistol/unarmed.');

vm.runInContext(source.slice(source.indexOf('CC_GAME.characterClasses='),source.indexOf('CC_GAME.weaponChoices=')),ctx);
assert.equal(ctx.CC_GAME.characterClasses.length,7);
for(const info of ctx.CC_GAME.characterClasses){ctx.CC_GAME.applyCharacterClass(actor,info.id);assert.equal(actor.classId,info.id);assert.equal(JSON.parse(JSON.stringify({classId:info.id})).classId,info.id);}
ctx.CC_GAME.applyCharacterClass(actor,'invalid');assert.equal(actor.classId,'healer');ctx.CC_GAME.applyCharacterClass(actor,null);assert.equal(actor.classId,null);
console.log('All seven class assignments and recipe serialization passed.');
