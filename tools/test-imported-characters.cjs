const assert=require('node:assert/strict'),fs=require('node:fs'),path=require('node:path');
function inspect(file){const b=fs.readFileSync(path.join(__dirname,'..',file));assert.equal(b.readUInt32LE(0),0x46546c67);const d=JSON.parse(b.subarray(20,20+b.readUInt32LE(12)));assert(d.skins&&d.skins.length===1,file+' must be skinned');assert(d.images.length>0,'textures preserved');const joints=d.skins[0].joints.map(i=>d.nodes[i].name||'');for(const side of ['Left','Right'])for(const part of ['Arm','ForeArm','Hand','UpLeg','Leg','Foot'])assert.equal(joints.filter(n=>n.replace(/[:_]/g,'')==='mixamorig'+side+part).length,1,file+': exactly one '+side+part);const triangles=d.meshes.flatMap(m=>m.primitives).reduce((n,p)=>n+d.accessors[p.indices].count/3,0);assert(triangles<=66000,file+' stays within triangle budget');for(const m of d.meshes)for(const p of m.primitives){assert(p.attributes.JOINTS_0!==undefined,'joint indices exported');assert(p.attributes.WEIGHTS_0!==undefined,'skin weights exported');
 const a=d.accessors[p.attributes.WEIGHTS_0],view=d.bufferViews[a.bufferView],bytes={5126:4,5123:2,5121:1}[a.componentType],stride=view.byteStride||bytes*4,base=28+b.readUInt32LE(12)+(view.byteOffset||0)+(a.byteOffset||0);
 for(let i=0;i<a.count;i++){let sum=0;for(let j=0;j<4;j++){const offset=base+i*stride+j*bytes;let w=a.componentType===5126?b.readFloatLE(offset):bytes===2?b.readUInt16LE(offset):b.readUInt8(offset);if(a.normalized)w/=bytes===2?65535:255;assert(Number.isFinite(w)&&w>=0,'finite skin weights');sum+=w;}assert(Math.abs(sum-1)<.002,'every vertex has normalized animation weights');}
 }console.log(file+': '+triangles+' triangles, '+joints.length+' joints, one arm chain per side.');}
inspect('models/the-artist.glb');inspect('models/chars/scallywag.glb');
inspect('models/chars/ofmodel.glb');
inspect('models/chars/bigbro.glb');
inspect('models/chars/spy.glb');
inspect('models/chars/fi.glb');
inspect('models/chars/proph.glb');
inspect('models/chars/finley.glb');
const source=fs.readFileSync(path.join(__dirname,'../index.html'),'utf8');const vm=require('node:vm');const line=source.split('\n').find(line=>line.startsWith('const CHAR_SRC ='));for(const id of ['ofmodel','ofmodel2','ofmodel3'])assert(vm.runInNewContext(line+'CHAR_SRC("'+id+'")',{CITY_PLAYTEST_REQUESTED:false,CHARACTER_ASSETS:{artist:{src:'artist'}}}).includes('ofmodel.glb?v=two-arms-hi-v3'));
