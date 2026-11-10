// Aerial units keep real obstacle clearance while patrolling across the bay.
const playtestPoliceInitialize=initializePoliceWorld;
initializePoliceWorld=function(){if(cityPlaytestActive()&&!CITY_PLAYTEST.graph){playtestStart();return CITY_PLAYTEST.job.then(()=>CITY_PLAYTEST.graph?playtestPoliceInitialize():null);}return playtestPoliceInitialize();};
function seedPlaytestDronePatrols(command){
 if(!cityPlaytestActive()||!CITY_PLAYTEST.territories)return;
 const ids=CITY_PLAYTEST.territories.territories.map(t=>t.id),w=POLICE_WORLD;
 for(const unit of command.units){if(unit.kind!=='drone')continue;const id=ids[unit.slot%ids.length],cameras=w.cameras.filter(c=>CITY_PLAYTEST.territoryAt(c.x,c.z)===id);unit.playtestCircuit=cameras.length?cameras:w.cameras;if(!unit.playtestCircuit.length)continue;
  const start=unit.playtestCircuit.find(p=>policeBodyClear(unit,{x:p.x,y:22,z:p.z},{x:p.x,y:22,z:p.z},.8,1.2));if(!start)continue;
  Object.assign(unit,{x:start.x,y:22,z:start.z,state:'patrol',patrolIndex:1,initialPatrol:id});
 }
}
const playtestPoliceMove=policeMoveUnit;
policeMoveUnit=function(unit,dt){
 if(!cityPlaytestActive()||unit.kind==='cyborg'||unit.state==='disabled'||unit.state==='repairing'||unit.state==='carried')return playtestPoliceMove(unit,dt);
 const w=POLICE_WORLD,c=w.command,goal=policeDestination(unit);if(!goal)return;
 const dx=goal.x-unit.x,dz=goal.z-unit.z,d=Math.hypot(dx,dz),pad=unit.bodyRadius||(unit.kind==='drone'?.75:unit.kind==='mech'?4:8),height=unit.kind==='drone'?1.2:unit.kind==='mech'?12:16;
 const look=Math.min(46,d),ahead={x:unit.x+dx/(d||1)*look,y:unit.y,z:unit.z+dz/(d||1)*look},here={x:unit.x,y:unit.y,z:unit.z};
 let altitude=policeGround(unit.x,unit.z,2)+(unit.kind==='drone'?14:unit.kind==='mech'?18:43);
 for(const b of w.obstacles.segment(here,ahead,pad))if(shuttleSegmentHits(here,ahead,{...b,x0:b.x0-pad,x1:b.x1+pad,z0:b.z0-pad,z1:b.z1+pad}))altitude=Math.max(altitude,b.h+pad+2);
 const nextY=unit.y+clamp(altitude-unit.y,-8*dt,14*dt),speed=unit.kind==='drone'?POLICE_POLICY.droneSpeed:unit.kind==='mech'?POLICE_POLICY.mechSpeed:POLICE_POLICY.transportSpeed,step=unit.y>=altitude-1?Math.min(d,speed*dt):0;
 let next={x:unit.x+dx/(d||1)*step,y:nextY,z:unit.z+dz/(d||1)*step};
 if(!policeBodyClear(unit,here,next,pad,height)){next={...here,y:nextY};if(!policeBodyClear(unit,here,next,pad,height))next=here;}
 const moved=Math.hypot(next.x-unit.x,next.z-unit.z);unit.travelled+=moved;unit.vx=(next.x-unit.x)/Math.max(.001,dt);unit.vz=(next.z-unit.z)/Math.max(.001,dt);Object.assign(unit,next);unit.currentGoal={...goal};unit.routeUnavailable=false;
 if(d>.1)unit.yaw=Math.atan2(dx,dz);
 if(d>4&&moved<.001&&Math.abs(next.y-here.y)<.001){unit.blockedReason='Aerial obstacle hold';return;}unit.blockedReason=null;
 if(d<3&&Math.abs(unit.y-altitude)<3){
  if(unit.state==='returning'){if(unit.kind==='transport'&&unit.passengers?.some(p=>p.state==='carried'))return policeTransportUnload(unit,dt);unit.state='available';unit.suspectId=null;unit.destination=null;unit.cargoOf=null;}
  else if(unit.suspectId){unit.state=c.suspects.get(unit.suspectId)?.state==='tracking'?'engaged':'searching';unit.arrivedAt=unit.arrivedAt||c.time;if(unit.kind==='transport')policeTransportUnload(unit,dt);}
  else if(unit.kind==='drone'){unit.state='patrol';if(unit.playtestInvestigate){unit.playtestInvestigate.arrivedAt??=c.time;if(c.time-unit.playtestInvestigate.arrivedAt>6)unit.playtestInvestigate=null;}else unit.patrolIndex++;}
 }
};
const playtestPoliceDestination=policeDestination;
policeDestination=function(unit){
 if(!cityPlaytestActive()||unit.kind!=='drone'||unit.suspectId||unit.state==='returning'||unit.state==='repairing')return playtestPoliceDestination(unit);
 const s=CITY_PLAYTEST,w=POLICE_WORLD;if(unit.playtestInvestigate&&unit.playtestInvestigate.until>w.command.time)return unit.playtestInvestigate.point;unit.playtestInvestigate=null;if(!s.territories)return playtestPoliceDestination(unit);
 // Separate circuits cover the registered districts. Command dispatch can interrupt any circuit.
 if(!unit.playtestCircuit){const ids=s.territories.territories.map(t=>t.id),id=ids[unit.slot%ids.length],cameras=w.cameras.filter(c=>s.territoryAt(c.x,c.z)===id);unit.playtestCircuit=cameras.length?cameras:w.cameras;}
 const point=unit.playtestCircuit[(unit.patrolIndex*7+unit.slot)%unit.playtestCircuit.length];return point?{x:point.x,y:0,z:point.z}:playtestPoliceDestination(unit);
};
const playtestReportCrime=policeReportCrime;
policeReportCrime=function(kind,actor,target,position){
 const accepted=playtestReportCrime(kind,actor,target,position);
 // Audible incidents can redirect a nearby drone to investigate. This creates no
 // suspect record, force authorization, or wanted score until a real observer sees it.
 if(accepted&&cityPlaytestActive()&&POLICE_WORLD.ready&&['gangConfrontation','gunfire','explosion'].includes(kind)){
  const p=position||actor,c=POLICE_WORLD.command,available=c.units.filter(u=>u.kind==='drone'&&!u.suspectId&&['available','patrol'].includes(u.state)),distance=u=>Math.hypot(u.x-p.x,u.z-p.z);
  if(!available.some(u=>u.playtestInvestigate&&u.playtestInvestigate.until>c.time&&Math.hypot(u.playtestInvestigate.point.x-p.x,u.playtestInvestigate.point.z-p.z)<60)){
   const u=available.filter(u=>distance(u)<420&&!u.playtestInvestigate).sort((a,b)=>distance(a)-distance(b))[0];
   if(u)u.playtestInvestigate={point:{x:Math.round(p.x/10)*10,y:0,z:Math.round(p.z/10)*10},until:c.time+42};
  }
 }
 return accepted;
};
if(CITY_PLAYTEST_REQUESTED){
 // Playtest reports and damage do not overwrite the normal world's police save.
 POLICE_WORLD.storageKey='scally_police_command_city_playtest_v1';
 POLICE_WORLD.command.policy={...POLICE_POLICY,severity:{...POLICE_POLICY.severity,gangConfrontation:44}};
}
const playtestHurtEnemy=hurtEnemy;
hurtEnemy=function(target,move,fx,fz){if(!target?.cityPatrol)return playtestHurtEnemy(target,move,fx,fz);const result=damageChar(target,move.dmg||8,fx,fz,move.gun?'gun':'melee',P);if(target.state!=='ko'&&!isRedNoticeActor(P)){target.target=P;target.patrolWarning=0;target.fight={playerHunt:true,over:false,fighters:[target,P],pos:{x:target.x,z:target.z}};}return result;};
