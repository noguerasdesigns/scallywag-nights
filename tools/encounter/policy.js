// Experimental peer policy only. Never loaded by index.html.
function encounterPeerDecision(actor,walker,peers,latch,dt,axis){
 const [ux,uz]=axis;let threat=false,kind=null;
 for(const p of peers){if(p.id===actor.id||Math.abs(p.y-actor.y)>=2.5)continue;
  const dx=p.x-actor.x,dz=p.z-actor.z,d=Math.hypot(dx,dz),along=(dx*ux+dz*uz)*walker.direction,cross=Math.abs(dx*uz-dz*ux);
  // A rear peer cannot freeze a leading actor. An overlap remains an unconditional hold.
  if(d<1.95||(along>-.05&&cross<1.95&&along<3.2+walker.speed*.5)){threat=true;kind=p.direction===walker.direction?'following':'opposing';}
 }
 if(threat){latch.blocked=true;latch.clearFor=0;latch.kind=kind;}
 else if(latch.blocked){latch.clearFor+=Math.min(.05,dt);if(latch.clearFor>=.8){latch.blocked=false;latch.clearFor=0;}}
 return latch.blocked;
}
function encounterSweptPeer(id,from,to,y,peers,radius=1.95){
 const dx=to[0]-from[0],dz=to[1]-from[1],l=dx*dx+dz*dz;
 for(const p of peers){if(p.id===id||Math.abs(p.y-y)>=2.5)continue;const t=l?Math.max(0,Math.min(1,((p.x-from[0])*dx+(p.z-from[1])*dz)/l)):0;
  if(Math.hypot(from[0]+dx*t-p.x,from[1]+dz*t-p.z)<radius)return 'swept-peer-clearance';}
 return null;
}
