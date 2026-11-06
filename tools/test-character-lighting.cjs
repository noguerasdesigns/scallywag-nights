const fs=require('fs'),path=require('path'),vm=require('vm'),assert=require('assert/strict');
const source=fs.readFileSync(path.join(__dirname,'../index.html'),'utf8'),env={};
const context=vm.createContext({Set,renderer:{capabilities:{getMaxAnisotropy:()=>8}},glbEnvMap:()=>env});vm.runInContext(source.slice(source.indexOf('function lightUploadedCharacter('),source.indexOf('function loadGLBCharacter(')),context);
let count=0,materials=0;
for(const file of fs.readdirSync(path.join(__dirname,'../models/chars')).filter(f=>f.endsWith('.glb')).map(f=>'models/chars/'+f).concat('models/the-artist.glb')){
 const bytes=fs.readFileSync(path.join(__dirname,'..',file)),data=JSON.parse(bytes.subarray(20,20+bytes.readUInt32LE(12))),name=path.basename(file,'.glb');
 const mats=data.materials.map(m=>({isMeshStandardMaterial:true,name:m.name,metalness:m.pbrMetallicRoughness?.metallicFactor??1,roughness:m.pbrMetallicRoughness?.roughnessFactor??1,map:{}}));
 context.lightUploadedCharacter({scene:{traverse(fn){fn({isMesh:true,material:mats});}}},name);
 for(const m of mats){assert.equal(m.envMap,env,file+' missing environment fill');assert(m.envMapIntensity>=.75,file+' low fill');if(m.name==='gold')assert.equal(m.metalness,1,'preserve jewelry');materials++;}count++;
}console.log(`Lighting checks passed: ${count} character assets, ${materials} materials; environment fill applied, gold preserved.`);
