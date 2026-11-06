const assert=require('node:assert/strict'),fs=require('node:fs'),vm=require('node:vm'),path=require('node:path');
const root=path.join(__dirname,'..'),source=fs.readFileSync(path.join(root,'index.html'),'utf8'),catalog=JSON.parse(fs.readFileSync(path.join(root,'cc/catalog.json'),'utf8'));
const ctx=vm.createContext({CC:{},JSON,Set,Error});
vm.runInContext(source.slice(source.indexOf('  CC.outfitPresets ='),source.indexOf('  CC.applyBody = function')),ctx);
for(const sex of ['m','f']){
 const recipe={id:'test',name:'Existing character',sex,classId:'shooter',weapon:'pistol',body:{heavy:.4},items:[{id:'bob02'},{id:catalog.defaults.outfit[sex][0]}]};
 const before=JSON.stringify(recipe),result=ctx.CC.applyOutfitPreset(recipe,'ss-black',catalog);
 assert.equal(JSON.stringify(recipe),before,'applying presets must not mutate the source recipe');
 assert.equal(result.classId,'shooter');assert.equal(result.weapon,'pistol');assert.equal(result.body.heavy,.4);assert.equal(result.outfitPreset,'ss-black');
 const ids=ctx.CC.outfitPresets['ss-black'].items[sex];for(const id of ids){const item=result.items.find(i=>i.id===id);assert(item&&item.dye);assert(catalog.items[id].sexes.includes(sex));}
 assert.equal(result.items.filter(i=>ids.includes(i.id)).length,4);
 assert.deepEqual(JSON.parse(JSON.stringify(result)).items,JSON.parse(JSON.stringify(ctx.CC.applyOutfitPreset(result,'ss-black',catalog))).items,'reapplying must not duplicate clothing');
}
assert.throws(()=>ctx.CC.applyOutfitPreset({sex:'m'},'missing',catalog),/Unknown outfit/);
console.log('Outfit checks passed: both body types, real garment IDs, dark dyes, preserved character settings, idempotent application.');
