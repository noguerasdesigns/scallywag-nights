const fs=require('fs'),vm=require('vm'),assert=require('assert/strict');
const s=fs.readFileSync('tools/navigation/stage2-model-probe.js','utf8'),context=vm.createContext({window:{},Int16Array,Uint16Array,Uint8Array,Int8Array,Math});vm.runInContext(s,context);
for(const [Type,raw,expected]of [[Int16Array,32767,1],[Int16Array,-32768,-1],[Uint8Array,255,1],[Uint16Array,65535,1],[Int8Array,-128,-1]]){const a={array:new Type([raw]),normalized:true,getX(i){return this.array[i];}};assert.equal(context.stage2AttributeComponent(a,0,0),expected);a.normalized=false;assert.equal(context.stage2AttributeComponent(a,0,0),raw);}
assert(!/scene\.add\(|CAST_RIGS\.add\(|registerNpc\(|solids\.push\(|localStorage|sessionStorage/.test(s),'detached fixture must not spawn/register an NPC or use saves');
console.log('PASS: normalized GPU vertex/weight decoding; raw joint indices preserved; detached fixture has no scene/actor/collision registration or save access.');
