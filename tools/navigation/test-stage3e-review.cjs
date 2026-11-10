// Preparation evidence only: execute existing collectors in detached data fixtures.
const fs=require('fs'),vm=require('vm'),assert=require('assert/strict'),cp=require('child_process'),path=require('path'),crypto=require('crypto');process.chdir(path.resolve(__dirname,'../..'));
const production=fs.readFileSync('tools/geographic-npc-pilot.js','utf8'),optimized=fs.readFileSync('tools/encounter/actor-adapter.js','utf8');
for(const p of ['index.html','tools/geographic-npc-pilot.js','tools/npc-pilot-source-worker.js','config/pedestrian-admissions.json'])assert.deepEqual(fs.readFileSync(p),cp.execFileSync('git',['show','3e7c7c4:'+p],{maxBuffer:8e6}),p);
for(const p of ['tools/encounter/actor-adapter.js','tools/encounter/fixture.js'])assert.deepEqual(fs.readFileSync(p),cp.execFileSync('git',['show','2b30117:'+p],{maxBuffer:8e6}),p);
const extract=t=>t.slice(t.indexOf(' function boxes(full=false)'),t.indexOf(' function physical('));
const box=(name,extra={})=>({name,x0:-.3,x1:.3,z0:-.3,z1:.3,h:1.91,...extra});
const self=box('self'),peer=box('active-peer',{geographicPilotBody:true}),hidden=box('hidden-peer',{geographicPilotBody:true}),disabled=box('disabled-peer',{h:0,geographicPilotBody:true}),door=box('moving-door'),wall=box('wall'),world=box('unrelated-body-tag',{geographicPilotBody:true}),replaced=box('replaced-old-body'),outside=box('outside',{x0:20,x1:21});
function collect(source,foreign,full){const s={body:self,staticBoxes:[wall]};const c={s,spec:{id:'self',fixture:{peerBodies:()=>foreign,peerBody:(_id,q,ids)=>ids.some(p=>p===q)}},solids:[self,peer,hidden,disabled,world,replaced,door,door,outside],MAPPED_CITY:{colliders:new Map([['0_0.json',[wall,door]]])},GEOGRAPHIC_INFILL:{chunks:new Map([['0,0',{colliders:[wall]}]])},WALKIN_STORES:{instances:new Map([['store',{spec:{origin:[0,0]},colliders:[door],detailColliders:[wall],nextDoorBoxes:[]}]])},SPAWN:[0,0],cx:0,cz:0,intersects:q=>q.x0<5&&q.x1> -5&&q.z0<5&&q.z1> -5,Math,Set};vm.createContext(c);vm.runInContext(extract(source)+';this.output=boxes('+full+');',c);return Array.from(c.output);}
assert(!extract(production).includes('peerBody'));assert(extract(production).includes('q===s.body||seen.has(q)||!intersects(q)'));
const evidence=[];for(const full of [false,true]){
 const p=collect(production,[peer,hidden,disabled,null,undefined],full),e=collect(optimized,[peer,hidden,disabled,null,undefined],full);
 assert(!p.includes(self)&&!e.includes(self));for(const q of [peer,hidden,disabled])assert(p.includes(q)&&!e.includes(q));
 for(const q of [door,wall,world,replaced])assert(p.includes(q)&&e.includes(q));assert.equal(p.filter(q=>q===door).length,1);assert(!p.includes(outside));
 const cleaned=collect(optimized,[null,undefined],full);assert.deepEqual(cleaned,p,'fresh cleanup snapshot restores the original candidate identities in this fixture');
 evidence.push({full,production:p.map(q=>q.name),experimental:e.map(q=>q.name),blindTransplantEquivalent:false});
}
const out={pass:true,protectedProduction:'3e7c7c4',acceptedOptimization:'2b30117',productionRepeatedPeerIdentityLookup:false,minimumCandidate1ProductionChanges:0,experimentalStaticExclusionIsBehaviorChange:true,evidence,sourceSHA256:Object.fromEntries(['tools/geographic-npc-pilot.js','tools/encounter/actor-adapter.js','index.html','config/pedestrian-admissions.json'].map(p=>[p,crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex')]))};
fs.mkdirSync('docs/validation/phase-4b-stage3e',{recursive:true});fs.writeFileSync('docs/validation/phase-4b-stage3e/production-review.json',JSON.stringify(out,null,2)+'\n');console.log('PASS: protected source bytes; no production per-candidate peer lookup; actual collectors prove a blind experimental transplant changes static candidate sets; no production edits.');
