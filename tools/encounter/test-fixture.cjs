const fs=require('fs'),cp=require('child_process'),crypto=require('crypto'),assert=require('assert/strict'),vm=require('vm'),path=require('path');process.chdir(path.resolve(__dirname,'../..'));
const hash=b=>crypto.createHash('sha256').update(b).digest('hex');
for(const p of ['index.html','tools/geographic-npc-pilot.js','tools/npc-pilot-source-worker.js','config/pedestrian-admissions.json'])assert.equal(hash(fs.readFileSync(p)),hash(cp.execFileSync('git',['show','3e7c7c4:'+p],{maxBuffer:8*1024*1024})),p+' production changed');
const generated=['actor-adapter.js','adapter-patches.json','grant-proof.js'].map(p=>fs.readFileSync('tools/encounter/'+p));cp.execFileSync('python3',['tools/encounter/build_adapter.py']);for(const [i,p] of ['actor-adapter.js','adapter-patches.json','grant-proof.js'].entries())assert.deepEqual(fs.readFileSync('tools/encounter/'+p),generated[i],'deterministic generation');
const g=JSON.parse(fs.readFileSync('tools/encounter/grant.json'));assert.equal(g.experimentalMax,2);assert.equal(g.wayId,'w1060147818');assert.deepEqual(g.nodeIds,['9740300984','9740300989']);assert.equal(g.segmentIndex,25);assert.deepEqual(g.clipFractions,[.36519081412227855,.6348091858777214]);assert.deepEqual(g.routeWorldXZ,[[2817.7059406046496,-766.0075673102867],[2837.6922804622614,-766.7466336781025]]);
assert.equal(g.policyVersion,'PUBLIC_SIDEWALK_LOCAL_V1');for(const [p,h] of Object.entries(g.sourceHashes))assert.equal(hash(fs.readFileSync(p)),h,p);
for(const seed of g.spawnProposals)for(let k=0;k<2;k++)assert.ok(Math.abs(g.sourceWorldXZ[0][k]+(g.sourceWorldXZ[1][k]-g.sourceWorldXZ[0][k])*seed.sourceFraction-seed.worldXZ[k])<1e-7);
assert.ok(fs.readFileSync('tools/encounter/grant-proof.js','utf8').includes(hash(JSON.stringify(g))));
const adapter=fs.readFileSync('tools/encounter/actor-adapter.js','utf8'),fixture=fs.readFileSync('tools/encounter/fixture.js','utf8');assert.ok(adapter.includes('spec.fixture.peerBody(spec.id,q,peerBodies)'));assert.ok(adapter.includes('spawn?2.0:1.95'));assert.ok(adapter.includes('spec.fixture.sweep(from,to'));assert.ok(adapter.includes('if(!s.bounds.ok)throw'));assert.ok(adapter.includes('epoch!==s.epoch'));assert.ok(fixture.includes('experimental-document-already-occupied'));assert.ok(fixture.includes('Math.ceil(Math.hypot(to[0]-from[0],to[1]-from[1])/.05)'));
const ctx={};vm.createContext(ctx);vm.runInContext(fs.readFileSync('tools/encounter/policy.js','utf8'),ctx);
// Repeated jitter cannot clear the latch in under .8 s; no rear-policy bypass of hard overlap.
let latch={blocked:false,clearFor:0},a={id:'a',x:0,y:.06,z:0},w={direction:1,speed:1.25};
assert.equal(ctx.encounterPeerDecision(a,w,[{id:'b',x:3.815,y:.06,z:0,direction:-1}],latch,.05,[1,0]),true);
for(let i=0;i<100;i++)assert.equal(ctx.encounterPeerDecision(a,w,[{id:'b',x:i%2?3.815:3.835,y:.06,z:0,direction:-1}],latch,.05,[1,0]),true);
assert.equal(ctx.encounterPeerDecision(a,w,[{id:'b',x:-1.9,y:.06,z:0,direction:1}],latch,.05,[1,0]),true);
const ui=fs.readFileSync('tools/encounter/qa.html','utf8');assert.ok(ui.includes("stopButton=document.getElementById('stop')"));assert.ok(ui.includes('stopButton.onclick=()=>{clearInterval(inspectionTimer)'));assert.ok(!ui.includes('stop.onclick='));
console.log('PASS protected bytes, deterministic adapter, exact grant/seeds/source hashes, full guards, document cap and jitter');
