// Stage3C measurement-only derivation.
// This adapter is injected only in the save-isolated QA document. No production URL flag.
let encounterDocumentOwner=null;
window.__createEncounter=async function(options={}){
 if(encounterDocumentOwner){const old=encounterDocumentOwner.stats?.();if(!old?.scheduler.ended||old.scheduler.pendingJobs||old.scheduler.active||old.roots||old.bodies)throw Error('experimental-document-already-occupied');}
 encounterDocumentOwner={stats:()=>null}; // reserve document before asynchronous grant I/O
 if(!window.__qaStorageIsolated||new URLSearchParams(location.search).get('npcPilot')==='on')throw Error('fixture-isolation-required');
 const grant=await fetch('tools/encounter/grant.json',{cache:'no-store'}).then(r=>r.json());
 const digest=async x=>[...new Uint8Array(await crypto.subtle.digest('SHA-256',new TextEncoder().encode(JSON.stringify(x))))].map(v=>v.toString(16).padStart(2,'0')).join('');
 if(await digest(grant)!==ENCOUNTER_GRANT_HASH)throw Error('experimental-grant-mismatch');
 const [A,B]=grant.routeWorldXZ,L=Math.hypot(B[0]-A[0],B[1]-A[1]),axis=[(B[0]-A[0])/L,(B[1]-A[1])/L],routes=new Map(),costs={},events=[];let active=true,released=false;
 const scheduler=createGeographicPopulationScheduler({enabled:true}),stamp=(type,data={})=>{events.push({t:performance.now(),type,...data});if(events.length>500)events.shift();};
 const peers=()=>[...routes].flatMap(([id,r])=>r.state.actor&&r.state.body?.h>0?[{id,x:r.state.actor.x,y:r.state.actor.y,z:r.state.actor.z,direction:r.state.walker.state.direction}]:[]).concat(scheduler.reservations());
 const commands=new Map();
 const fixture={
  eligible:()=>active,
  support(id,...args){const t=performance.now();try{return CC_GAME.portGroundAt(...args);}finally{fixture.cost(id,'support',performance.now()-t);}},
  advance(id,walker,...args){const t=performance.now();try{return walker.advance(...args);}finally{fixture.cost(id,'motor',performance.now()-t);}},
  peerBodies(id){const bodies=[];routes.forEach((r,peer)=>{if(peer!==id)bodies.push(r.state.body);});return bodies;},
  peerBody(id,q,bodies){for(let i=0;i<bodies.length;i++)if(bodies[i]===q)return true;return false;},
  cost(id,name,ms){const a=(costs[id]??={})[name]??=((costs[id])[name]=[]);a.push(ms);if(a.length>600)a.shift();},
  async admit(spec){
   if(grant.experimentalMax!==2||grant.policyVersion!=='PUBLIC_SIDEWALK_LOCAL_V1'||grant.crs!==BRICKELL_GEOGRAPHY.data.crs||!grant.temporarySlots.includes(spec.id)||!grant.temporaryModels.includes(spec.cast))throw Error('experimental-scope-denied');
   const seed=grant.spawnProposals.find(v=>v.id===spec.seedId);if(!seed||JSON.stringify(seed.worldXZ)!==JSON.stringify(spec.spawn)||!seed.accessApproved||!seed.coOccupancyApproved)throw Error('experimental-seed-denied');
   for(let k=0;k<2;k++)if(Math.abs(grant.sourceWorldXZ[0][k]+(grant.sourceWorldXZ[1][k]-grant.sourceWorldXZ[0][k])*seed.sourceFraction-seed.worldXZ[k])>1e-7)throw Error('seed-source-interpolation-mismatch');
   return {...grant,sourceHashes:options.corruptSource?{...grant.sourceHashes,'models/chars/civ_m2.glb':'0'.repeat(64)}:grant.sourceHashes};
  },
  seed(w,spec){const d=(spec.spawn[0]-A[0])*axis[0]+(spec.spawn[1]-A[1])*axis[1];if(d<0||d>L)throw Error('seed-outside-clip');Object.assign(w.state,{distance:d,direction:spec.direction,yaw:Math.atan2(axis[0]*spec.direction,axis[1]*spec.direction),wait:0});},
  yielding(spec,s,ps,dt){const begin=performance.now();try{return encounterPeerDecision({id:spec.id,...s.actor},s.walker.state,ps,s.peerLatch??={blocked:false,clearFor:0},dt,axis);}finally{fixture.cost(spec.id,'awareness',performance.now()-begin);}},
  sweep(from,to,physical){const n=Math.max(1,Math.ceil(Math.hypot(to[0]-from[0],to[1]-from[1])/.05));for(let i=0;i<=n;i++){const h=physical([from[0]+(to[0]-from[0])*i/n,from[1]+(to[1]-from[1])*i/n]);if(!h.ok)return h;}return {ok:true,y:.06};},
  sweptPeers(spec,from,to,y,ps){const t=performance.now();try{return encounterSweptPeer(spec.id,from,to,y,ps);}finally{fixture.cost(spec.id,'peer',performance.now()-t);}},
  beforeStep(spec,s,ps,physical){const cmd=commands.get(spec.id)??{};const w=s.walker.state;
   if(w.distance<.004||w.distance>L-.004)cmd.endpoint=true;
   if(cmd.retreat&&w.speed<.001){cmd.retreat=false;const target=w.direction>0?0:L,from=s.walker.point(w.distance),to=s.walker.point(target),hit=fixture.sweep(from,to,physical),blocked=hit.ok?encounterSweptPeer(spec.id,from,to,s.actor.y,ps):hit.reason;
    if(blocked){cmd.hold=true;stamp('retreat-denied',{id:spec.id,reason:blocked});}
    else{w.direction*=-1;w.phase='turning';w.yawVelocity=0;cmd.hold=false;cmd.endpoint=false;stamp('retreat-admitted',{id:spec.id});}}
   commands.set(spec.id,cmd);
  },
  stopped(spec){const cmd=commands.get(spec.id);return !released||!!(cmd?.hold||cmd?.endpoint||cmd?.retreat);}
 };
 P3.wrapFixture(fixture,routes);
 const configs=options.actors??[{id:'E_A',cast:'civ_m1',seedId:'encounter-s3',direction:1},{id:'E_B',cast:'civ_m2',seedId:'encounter-s17',direction:-1}];
 if(configs.length>2||new Set(configs.map(v=>v.id)).size!==configs.length)throw Error('experimental-cap-or-duplicate');
 for(const c of configs){if(!['E_A','E_B'].includes(c.id)||c.cast!==({E_A:'civ_m1',E_B:'civ_m2'})[c.id]||![-1,1].includes(c.direction))throw Error('experimental-slot-denied');const spawn=grant.spawnProposals.find(v=>v.id===c.seedId)?.worldXZ;if(!spawn)throw Error('seed-denied');
  const spec={...c,spawn,route:grant.routeWorldXZ,cell:'11_-4.json',bounds:[A[0]-3,B[1]-3,B[0]+3,A[1]+3],fixture};const r=createEncounterPedestrian(spec,true,peers);routes.set(c.id,r);scheduler.register(c.id,r.adapter);}
 // One real scheduler driver. The game is paused; no player/production simulation is advanced.
 scheduler.start({requestFrame:requestAnimationFrame,cancelRequest:cancelAnimationFrame,isPlaying:()=>active});
 const api={routes,scheduler,events,costs,release(){released=true;stamp('release');},command(id,hold){commands.set(id,{hold});stamp('command',{id,hold});},retreat(id){commands.set(id,{hold:true,retreat:true});stamp('retreat-request',{id});},
  live(){return [...routes].map(([id,r])=>({id,visible:!!r.state.actor?.rig.root.visible,body:(r.state.body?.h??0)>0,distance:r.state.walker?.state.distance??null,speed:r.state.walker?.state.speed??null,ticks:r.state.ticks,clip:r.state.actor?.rig.curName??null}));},
  resetMetrics(){for(const r of routes.values())for(const key of ['cpu','logic','animation'])r.state[key].length=0;for(const v of Object.values(costs))for(const a of Object.values(v))a.length=0;},
  stats(){return {scheduler:scheduler.stats(),actors:[...routes.values()].map(r=>r.stats()),roots:[...routes.values()].filter(r=>r.state.actor?.rig.root.parent).length,bodies:[...routes.values()].filter(r=>r.state.body?.h>0).length,events,costs};},
  suspend(value){active=!value;stamp(value?'activation-off':'activation-on');},
  streamHold(value){fixture.surfaceFault=value;stamp(value?'injected-surface-hold':'injected-surface-recovery');},
  destroy(){active=false;scheduler.stop('fixture-ended');stamp('destroy');return api.stats();}};
 encounterDocumentOwner=api;addEventListener('pagehide',()=>api.destroy(),{once:true});return api;
};
