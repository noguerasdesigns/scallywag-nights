// Injected only into the save-isolated browser fixture.
window.__cityPlaytestQA={
 async until(fn,label,ms=90000){const start=performance.now();while(performance.now()-start<ms){const v=fn();if(v)return v;await new Promise(r=>setTimeout(r,100));}throw Error(label+' timed out '+JSON.stringify(this.summary()));},
 summary(){const s=CC_GAME.cityPlaytest.stats();return {ready:!!CITY_PLAYTEST.graph,groups:s.registeredGroups,deckActors:s.deck.length,poolGates:s.poolGates,deckStages:s.deck.reduce((a,x)=>(a[x.stage]=(a[x.stage]||0)+1,a),{}),patrols:s.actors,confrontations:s.confrontations,police:POLICE_WORLD.command.units.reduce((a,u)=>(a[u.kind]=(a[u.kind]||0)+1,a),{}),error:s.error,admission:s.admission,loads:s.loads,events:s.events.slice(-4),game:game.state,player:[P.x,P.y,P.z],errors:window.__qaErrors?.slice(-5)};},
 async waitReady(){await this.until(()=>CITY_PLAYTEST.graph&&TW.root&&!skydeckSpawnPromise&&skydeckCollisionReady&&SKYDECK_GUESTS.ready&&POLICE_WORLD.ready,'geography, cast and police');await this.until(()=>['bully','blondie','coco'].every(id=>TW.cast[id]?.rig.glb?.report.skinned),'three new rigged Skydeck actors');},
 deckCamera(actor){const prior=renderFrame;let last=performance.now();const hook=t=>{if(performance.now()-last<30000&&actor.rig.root.parent){camera.position.set(actor.x+2.6,actor.y+1.55,actor.z+3.3);camera.lookAt(actor.x,actor.y+1.0,actor.z);}return prior(t);};renderFrame=hook;this.resetCamera=()=>{if(renderFrame===hook)renderFrame=prior;};},
 async deckEvidence(){await this.waitReady();game.state='paused';this.resetCamera?.();const models=['bully','blondie','coco'].map(id=>TW.cast[id]);for(const e of models){if(!e.rig.glb?.report.skinned)throw Error(e.char+' not skinned');}
  const rows=new Map(),trace=[];const actorList=enemies.filter(e=>e.skydeckResident&&e.staffRole!=='hacker'&&Math.abs(e.y-TOWER.deck)<2);
  const t0=performance.now();for(let i=0;i<12000;i++){for(const e of actorList){stepPlaytestDeck(e,.05);if(!e.deckActivity)continue;let s=rows.get(e);if(!s){s={id:e.char,stages:new Set(),distance:0,count:0,skin:e.rig.glb.report.skinned,bones:e.rig.glb.report.bones,last:[e.x,e.z]};rows.set(e,s);}s.stages.add(e.deckActivity.stage);s.distance+=Math.hypot(e.x-s.last[0],e.z-s.last[1]);s.last=[e.x,e.z];s.count++;if(!Number.isFinite(e.x+e.y+e.z))throw Error('nonfinite deck pose');}if(i%200===0){trace.push({time:i*.05,stages:this.summary().deckStages});await new Promise(requestAnimationFrame);}}
  const results=[...rows.values()].map(r=>({...r,stages:[...r.stages]}));for(const e of actorList){animateRig(e.rig,e,.05,7);e.rig.root.visible=true;}
  const active=TW.cast.blondie;this.deckCamera(active);return {summary:{...this.summary(),tested:results.length,completeCycles:results.filter(r=>['walk','dance','swim','leave'].every(stage=>r.stages.includes(stage))).length,elapsedMs:performance.now()-t0,modelStages:results.filter(r=>['bully','blondie','coco'].includes(r.id))},results,trace};
 },
 async place(x,z,y=6){this.resetCamera?.();game.state='paused';await streamBrickell(x,z);updateGeographicInfill(x,z);Object.assign(P,{x,y,z,vx:0,vy:0,vz:0,state:'ok',grounded:false,flying:true,inside:null});rig.root.position.set(x,y,z);cam.focus.set(x,y+1.4,z);cam.yaw=.2;cam.pitch=.2;updateMappedBuildingCollisions();await this.until(()=>playtestChunk(x,z),'streamed cell',30000);},
 async streetEvidence(progress){
  await this.waitReady();this.resetCamera?.();const s=CITY_PLAYTEST,g=s.graph;
  const spots=[];for(let id=0;id<g.nodes.length;id++){const a=g.zone[id];if(!a||a==='police')continue;for(const edge of g.adj[id]){const b=g.zone[edge.to];if(!playtestRivals(a,b)||edge.length<8||edge.length>38)continue;spots.push({id,other:edge.to,a,b,edge});}}
  spots.sort((u,v)=>(u.a==='the-dogs'?-1:0)-(v.a==='the-dogs'?-1:0));let picked=null;
  for(const c of spots.slice(0,30)){const [,x,z]=g.nodes[c.id],other=g.nodes[c.other];progress('Checking '+c.a+' → '+c.b+' at '+Math.round(x)+', '+Math.round(z));await this.place((x+other[1])/2,(z+other[2])/2,6.06);await new Promise(r=>setTimeout(r,200));
   if(playtestClear(x,z,null,true)===null||playtestClear(other[1],other[2],null,true)===null)continue;
   let safe=true;const n=Math.ceil(c.edge.length/.15);for(let i=0;i<=n;i++)if(playtestClear(x+(other[1]-x)*i/n,z+(other[2]-z)*i/n)===null){safe=false;break;}if(!safe)continue;picked=c;break;
  }
  if(!picked)throw Error('No physically clear cross-territory source edge in searched sample');
  game.state='playing';$('#pause').hidden=true;await this.until(()=>s.actors.size>=2&&[...s.actors.values()].some(e=>e.patrolFaction===picked.a)&&[...s.actors.values()].some(e=>e.patrolFaction===picked.b),'natural nearby rival spawns',60000);
  const before=this.summary(),movement=[];const nodes=[g.nodes[picked.id],g.nodes[picked.other]],source={...picked,nodes};let last=performance.now(),frames=[];
  for(let i=0;i<360;i++){await new Promise(requestAnimationFrame);const t=performance.now();frames.push(t-last);last=t;if(i%45===0)movement.push(this.summary());}
  frames.sort((a,b)=>a-b);this.street={source,before,movement,summary:this.summary(),frameMs:{p50:frames[180],p95:frames[342],p99:frames[356]}};return this.street;
 },
 async stageWitnessedEncounter(progress){
  const s=CITY_PLAYTEST,g=s.graph,w=POLICE_WORLD;s.epoch++;if(s.pending)await s.pending;for(const e of [...s.actors.values()])playtestRelease(e,'QA witnessed-encounter staging');
  let picked;
  const cameras=w.cameras.filter(cam=>['the-dogs','the-dragons'].includes(s.territoryAt(cam.x,cam.z)));
  for(const cam of cameras){const zone=s.territoryAt(cam.x,cam.z),other=zone==='the-dogs'?'the-dragons':'the-dogs',points=g.near(cam.x,cam.z,44).filter(p=>p.d>4&&g.zone[p.id]===zone).slice(0,32);
   const visible=points.filter(p=>{const [,x,z]=g.nodes[p.id],v={x,y:1.28,z};return policeInView(cam,v)&&policeLOS(cam,v);});
   let pair;for(const a of visible){const A=g.nodes[a.id],b=visible.find(b=>{const B=g.nodes[b.id],d=Math.hypot(A[1]-B[1],A[2]-B[2]);return d>7&&d<16&&policeLOS({x:A[1],y:1.35,z:A[2]},{x:B[1],y:1.25,z:B[2]});});if(b){pair=[a,b];break;}}
   if(!pair)continue;const A=g.nodes[pair[0].id],B=g.nodes[pair[1].id];progress('Preparing a save-isolated encounter in sight of '+cam.id);await this.place((A[1]+B[1])/2,(A[2]+B[2])/2,6.06);
   if(playtestClear(A[1],A[2],null,true)===null||playtestClear(B[1],B[2],null,true)===null)continue;
   picked={cam:cam.id,zone,other,nodes:[A,B],slots:pair.map(p=>p.id)};break;
  }
  if(!picked)throw Error('No physical pair inside a functioning camera view');
  const [a,b]=[picked.zone,picked.other].map(f=>s.candidates.find(x=>x.faction===f&&x.classId==='shooter')||s.candidates.find(x=>x.faction===f));
  await playtestSpawn(a,{id:picked.slots[0],zone:picked.zone});await playtestSpawn(b,{id:picked.slots[1],zone:picked.other});
  if(!s.actors.has(a.id)||!s.actors.has(b.id))throw Error('Staged actor admission failed');
  game.state='playing';$('#pause').hidden=true;return {...picked,actors:[a.id,b.id]};
 },
 async policeEvidence(progress){
  const s=CITY_PLAYTEST,c=POLICE_WORLD.command;if(!this.street)throw Error('Visit gang boundary first');
  const initial=c.units.map(u=>({id:u.id,kind:u.kind,state:u.state,travelled:u.travelled,initialPatrol:u.initialPatrol||null}));let staging=null;
  const fullyDispatched=()=>c.incidents.slice().reverse().find(e=>e.kind==='gangConfrontation'&&['cyborg','mech','drone'].every(kind=>c.units.some(u=>u.kind===kind&&u.suspectId===e.suspectId)));
  if(!fullyDispatched())staging=await this.stageWitnessedEncounter(progress);
  const start=c.time;await this.until(()=>{progress('Watching verified sightlines: '+s.confrontations+' confrontations, '+c.metrics.reports+' reports; '+Math.round(c.time-start)+' sim seconds');return fullyDispatched();},'witnessed gang confrontation with all response types',75000);
  const incident=fullyDispatched();const dispatch=c.units.filter(u=>u.suspectId===incident.suspectId).map(u=>({id:u.id,kind:u.kind,state:u.state,origin:u.origin,travelled:u.travelled}));
  if(!['cyborg','mech','drone'].every(kind=>dispatch.some(u=>u.kind===kind)))throw Error('missing response unit '+JSON.stringify(dispatch));
  const commandStart=c.time;await this.until(()=>c.time-commandStart>8,'dispatch movement',35000);
  return {summary:{incident,dispatch,metrics:c.metrics,staging},initial,incidents:c.incidents.slice(),units:c.units.map(u=>({id:u.id,kind:u.kind,travelled:u.travelled,state:u.state,blocked:u.blockedReason||null,arrivedAt:u.arrivedAt||null}))};
 }
};
