const assert=require('node:assert/strict'),fs=require('node:fs'),vm=require('node:vm'),path=require('node:path');
const source=fs.readFileSync(path.join(__dirname,'../index.html'),'utf8'),store={};
const scene={add(node){node.parent=this;},remove(node){node.parent=null;}};
const npcRig={char:'ingrid',root:{visible:true,parent:scene}};
const npc={char:'ingrid',rig:npcRig,state:'idle',hp:75,follow:true,bar:{g:{visible:true,parent:scene}}};
const other={char:'bigmama',target:npc};
const ctx=vm.createContext({JSON,Set,Map,Object,localStorage:{getItem:k=>store[k]||null,setItem:(k,v)=>store[k]=v},CC_GAME:{refreshCast(){}},CHAR_DB:{ingrid:{name:'El Patron'},artist:{name:'The Artist'}},CAST_RIGS:new Set([npcRig]),enemies:[npc,other],CIVS:[],COPS:[],FOLLOW:[npc],WARS:[{fighters:[npc,other]}],LEADERS:{0:npc},SECONDS:{0:npc},WEAPON:{target:npc},PLAY_AS:'artist',scene});
const core=source.slice(source.indexOf("const DELETED_CAST_STORE="),source.indexOf('const CAST_RIGS ='));
const api=source.slice(source.indexOf('CC_GAME.isCastDeleted ='),source.indexOf('CC_GAME.castRoster ='));
vm.runInContext(core+api,ctx);
ctx.CC_GAME.deleteCast('ingrid');
assert(ctx.CC_GAME.isCastDeleted('ingrid'));assert(!ctx.CC_GAME.isCastDeleted('bigmama'));assert.equal(ctx.enemies.length,1);assert.equal(ctx.FOLLOW.length,0);assert.equal(npcRig.root.parent,null);assert.equal(npcRig.root.visible,false);assert.equal(ctx.WARS[0].fighters.length,1);assert.equal(ctx.WEAPON.target,null);assert.equal(other.target,null);assert.equal(ctx.LEADERS[0],undefined);assert.equal(npc.deletedCast,true);
assert(JSON.parse(store.scally_deleted_cast_v1).includes('ingrid'),'deletions must persist');
// A new session reads the same tombstone and does not revive the cast member.
const next=vm.createContext({JSON,Set,Map,localStorage:ctx.localStorage});vm.runInContext(core,next);assert(vm.runInContext('isDeletedCharacter("ingrid")',next));
// Reintroduced scripted spawns are removed again.
ctx.enemies.push(npc);scene.add(npcRig.root);ctx.purgeDeletedCharacters();assert.equal(ctx.enemies.length,1);assert.equal(npcRig.root.parent,null);
ctx.CC_GAME.restoreDeletedCast('ingrid');assert(!ctx.CC_GAME.isCastDeleted('ingrid'));assert(ctx.enemies.includes(npc));assert(ctx.FOLLOW.includes(npc));assert.equal(npcRig.root.parent,scene);assert.equal(npc.state,'idle');assert.equal(npc.hp,75);assert.equal(npc.deletedCast,false);assert.equal(JSON.parse(store.scally_deleted_cast_v1).length,0);
assert.throws(()=>ctx.CC_GAME.deleteCast('not-a-character'),/Unknown character/);
console.log('Character deletion checks passed: live removal, persistent tombstones, respawn suppression, reference cleanup, and restoration.');
