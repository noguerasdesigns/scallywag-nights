const assert=require('node:assert/strict'),fs=require('node:fs'),vm=require('node:vm');
const source=fs.readFileSync(require('node:path').join(__dirname,'../index.html'),'utf8');
const hair=source.slice(source.indexOf('  function solidHairMaterial('),source.indexOf('  CC.fixHairMaterial ='));
const ctx=vm.createContext({ERASED_CAST:new Set(),isDeletedCharacter:()=>false,THREE:{DoubleSide:2},CC:{liteBase:false},CHAR_DB:{patron:{name:'El Patron'},exotica:{name:'La Exotica'}},CHAR_MODELS:{patron:{scene:{original:true}}},CAST_RIGS:new Set(),PLAY_AS:'artist',enemies:[],CIVS:[],dressNpc:r=>r.updated=(r.updated||0)+1});
vm.runInContext(hair,ctx);
const mat={opacity:.2,transparent:true,depthWrite:false,depthTest:false};ctx.solidHairMaterial(mat);
assert.equal(mat.opacity,1);assert.equal(mat.transparent,false);assert.equal(mat.depthWrite,true);assert.equal(mat.depthTest,true);assert.equal(mat.side,2);assert(mat.alphaTest>0&&mat.alphaTest<.5);
ctx.CC_GAME={equipCharacterWeapon(){},importedModelFor:()=>null};
const bridge=source.slice(source.indexOf('CC_GAME.castRoster ='),source.indexOf('setTimeout(() => {',source.indexOf('CC_GAME.castRoster =')));
vm.runInContext(bridge,ctx);
(async()=>{
 const npc={char:'patron',root:{parent:{}}},interior={char:'patron',root:{parent:{}}},removed={char:'patron',root:{parent:null}};
 [npc,interior,removed].forEach(r=>ctx.CAST_RIGS.add(r));
 assert.equal(ctx.CC_GAME.castRoster().length,2);assert.equal(ctx.CC_GAME.castRoster().find(r=>r.id==='exotica').sex,'f');
 await ctx.CC_GAME.applyCast('patron',{scene:{edited:true}},{name:'Updated Patron'});
 assert.equal(ctx.CHAR_DB.patron.name,'Updated Patron');assert(ctx.CHAR_MODELS.patron.scene.edited);
 assert.equal(npc.updated,1);assert.equal(interior.updated,1);assert.equal(removed.updated,undefined);
 await ctx.CC_GAME.restoreCast('patron');assert.equal(ctx.CHAR_DB.patron.name,'El Patron');assert(ctx.CHAR_MODELS.patron.scene.original);assert.equal(interior.updated,2);
 await assert.rejects(ctx.CC_GAME.applyCast('unknown',{},{}),/Unknown character/);
 console.log('Character editor checks passed: roster, NPC/interior updates, restored models/names, invalid IDs, opaque hair.');
})().catch(e=>{console.error(e);process.exitCode=1});

const armHelper=source.slice(source.indexOf('  function armClearanceTarget('),source.indexOf('  CC.armClearanceTarget='));
vm.runInContext(armHelper,ctx);
const pushed=ctx.armClearanceTarget(.05,0,.02,.3,.6,.25,1);
assert(pushed);assert(Math.abs(pushed[0]*pushed[0]/.09+pushed[2]*pushed[2]/.0625-1)<1e-8,'penetrating hand must move to the torso surface');
assert.equal(ctx.armClearanceTarget(.5,0,0,.3,.6,.25,1),null,'clear hands should not change');
assert.equal(ctx.armClearanceTarget(0,1,0,.3,.6,.25,1),null,'hands above the torso should not change');
assert(ctx.armClearanceTarget(0,0,0,.3,.6,.25,-1)[0]<0,'centered penetration should escape toward the correct side');
