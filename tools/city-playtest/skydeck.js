// Skydeck activity shares the main character's mocap motor and existing swim/dance pose layers.
const PLAYTEST_DECK={grid:null,waypoints:[],gates:[],actors:new Map(),counter:0,boxes:null};
function playtestDeckGrid(){
 const source=skydeckNavGrid(),d=PLAYTEST_DECK;if(d.grid?.source===source)return d.grid;
 const D=TOWER.deck;d.boxes=solids.filter(b=>b.h>D+STEP&&(b.y0??0)<D+2.2&&b.x1>TOWER.center[0]-27&&b.x0<TOWER.center[0]+27&&b.z1>TOWER.center[1]-28&&b.z0<TOWER.center[1]+28);
 const g=d.grid={...source,source,valid:source.valid.slice()},[x0,x1,z0,z1]=TOWER.pool;
 const point=k=>[g.x0+k%g.w*g.step,g.z0+Math.floor(k/g.w)*g.step];g.point=point;
 for(let k=0;k<g.valid.length;k++){const [x,z]=point(k);if(g.valid[k]&&!playtestDeckFree(x,z)||x>x0-.7&&x<x1+.7&&z>z0-.7&&z<z1+.7)g.valid[k]=0;}
 g.nearest=(x,z,max=4.5,allow=()=>true)=>{let index=-1,best=max*max;const ix=Math.round((x-g.x0)/g.step),iz=Math.round((z-g.z0)/g.step),r=Math.ceil(max/g.step);for(let j=Math.max(0,iz-r);j<=Math.min(g.h-1,iz+r);j++)for(let i=Math.max(0,ix-r);i<=Math.min(g.w-1,ix+r);i++){const k=j*g.w+i;if(!g.valid[k])continue;const p=point(k),dist=(p[0]-x)**2+(p[1]-z)**2;if(dist<best&&allow(p)){index=k;best=dist;}}return index;};
 d.waypoints=[];for(let i=0;i<8;i++){const [x,z]=staffPathPoint('waitress',i),k=g.nearest(x,z,4);if(k>=0&&!d.waypoints.includes(k))d.waypoints.push(k);}
 // Preserve every connected walkable pocket with a verified pool entrance.
 g.component=new Int32Array(g.valid.length).fill(-1);g.links=new Map();let part=0;
 for(let seed=0;seed<g.valid.length;seed++){if(!g.valid[seed]||g.component[seed]>=0)continue;const queue=[seed];g.component[seed]=part;
  for(let i=0;i<queue.length;i++){const k=queue[i],links=[];g.links.set(k,links);for(const n of [k-1,k+1,k-g.w,k+g.w])if(g.valid[n]&&Math.abs(k%g.w-n%g.w)+Math.abs(Math.floor(k/g.w)-Math.floor(n/g.w))===1&&playtestDeckSegment(g.point(k),g.point(n))){links.push(n);if(g.component[n]<0){g.component[n]=part;queue.push(n);}}}
  part++;
 }
 d.gates=[];for(const side of [-1,1])for(let x=x0+1.5;x<x1-1.4;x+=2.1){const z=side<0?z0:z1,k=g.nearest(x,z+side*1.6,1.05);if(k<0)continue;const p=g.point(k),inside=[p[0],z-side*1.4];if(p[0]>x0+1&&p[0]<x1-1&&playtestDeckSegment(p,inside,true))d.gates.push({k,inside,side,z});}
 const withGate=new Set(d.gates.map(gate=>g.component[gate.k]));
 for(let k=0;k<g.valid.length;k++)if(g.valid[k]&&!withGate.has(g.component[k]))g.valid[k]=0;
 d.waypoints=d.waypoints.filter(k=>g.valid[k]);for(const gate of d.gates)if(!d.waypoints.some(k=>g.component[k]===g.component[gate.k]))d.waypoints.push(gate.k);
 return g;
}
function playtestDeckFree(x,z,pool=false,r=.66){
 const D=TOWER.deck,[x0,x1,z0,z1]=TOWER.pool,inside=x>x0&&x<x1&&z>z0&&z<z1;
 if(inside&&!pool)return false;
 if(!inside&&![[0,0],[r,0],[-r,0],[0,r],[0,-r]].every(([dx,dz])=>TOWER.solids.some(b=>Math.abs(b.h-D)<.1&&x+dx>=b.x0&&x+dx<=b.x1&&z+dz>=b.z0&&z+dz<=b.z1))){
  if(!pool||x<x0+r||x>x1-r||z<z0-r||z>z1+r)return false;
 }
 for(const b of PLAYTEST_DECK.boxes||solids){if(b.h<=D+STEP||(b.y0??0)>=D+2.2||x<b.x0-r||x>b.x1+r||z<b.z0-r||z>b.z1+r)continue;const dx=x-clamp(x,b.x0,b.x1),dz=z-clamp(z,b.z0,b.z1);if(dx*dx+dz*dz<r*r)return false;}
 return true;
}
function playtestDeckSegment(a,b,pool=false){const n=Math.max(1,Math.ceil(Math.hypot(a[0]-b[0],a[1]-b[1])/.18));for(let i=0;i<=n;i++)if(!playtestDeckFree(a[0]+(b[0]-a[0])*i/n,a[1]+(b[1]-a[1])*i/n,pool))return false;return true;}
function playtestDeckPath(g,a,b,blocked=new Set()){
 if(a<0||b<0)return null;const parents=new Int32Array(g.valid.length).fill(-2),q=[a];parents[a]=-1;
 for(let i=0;i<q.length;i++){const p=q[i];if(p===b){const path=[];for(let k=b;k!==-1;k=parents[k])path.push(g.point(k));return path.reverse();}for(const k of g.links.get(p)||[]){if(!g.valid[k]||blocked.has(k)||parents[k]!==-2)continue;parents[k]=p;q.push(k);}}
 return null;
}
function playtestDeckMove(e,target,dt,speed,pool=false){
 const dx=target[0]-e.x,dz=target[1]-e.z,d=Math.hypot(dx,dz);if(d<.1){e.vx=e.vz=0;return true;}
 const step=Math.min(d,dt*speed),x=e.x+dx/d*step,z=e.z+dz/d*step;
 e.yaw+=angDiff(Math.atan2(dx,dz),e.yaw)*damp(7,dt);
 if(!playtestDeckFree(x,z,pool)||(!P.inside&&Math.abs(P.y-e.y)<1.5&&Math.hypot(x-P.x,z-P.z)<1.24&&Math.hypot(x-P.x,z-P.z)<=Math.hypot(e.x-P.x,e.z-P.z)+.001)){e.vx=e.vz=0;return false;}
 // Deterministic yielding keeps a stopped swimmer or dancer from being pushed through a wall.
 for(const [peer,s]of PLAYTEST_DECK.actors){if(peer===e||peer.hidden||peer.state==='ko'||Math.abs(peer.y-e.y)>1.3)continue;const old=Math.hypot(peer.x-e.x,peer.z-e.z),next=Math.hypot(peer.x-x,peer.z-z);if(next<1.14&&next<old-.001){const active=e.deckActivity,priority=['poolApproach','enter','leave'].includes(active.stage);if(priority&&(['walk','dance'].includes(s.stage)||s.stage==='poolApproach'&&(active.stage!=='poolApproach'||active.index<s.index)))s.yieldTo=e;e.vx=e.vz=0;return false;}}
 e.x=x;e.z=z;e.vx=dx/d*speed;e.vz=dz/d*speed;return false;
}
function stepPlaytestDeck(e,dt){
 const d=PLAYTEST_DECK,D=TOWER.deck;
 if(!cityPlaytestActive()||!skydeckCollisionReady||!e.skydeckResident||!e.rig.mocap||e.staffRole==='hacker'||e.inHeli||e.bullyTour||e.transitRide||e.state==='ko'||e.deletedCast||isDeletedCharacter(e.char))return false;
 if(!e.deckActivity&&(!actorOnSkydeck(e)||Math.abs(e.y-D)>2))return false;
 if(Math.hypot(P.x-TOWER.center[0],P.z-TOWER.center[1])>95||Math.abs(P.y-D)>30){e.vx=e.vz=0;return true;}
 const record=CHARACTER_PLACEMENT.records[placementKey(e)];if(record?.deleted||CHARACTER_PLACEMENT.drag?.actor===e)return false;
  // Don't animate the low-detail placeholder while an imported skin is still loading.
 if(!e.rig.glb?.report.skinned)return false;
 const g=playtestDeckGrid();let s=e.deckActivity;
 if(!s||s.record!==record||s.grid!==g){if(record)characterPlacementStep(e);const start=g.nearest(e.x,e.z,record?4.5:11,p=>Math.hypot(P.x-p[0],P.z-p[1])>=1.35&&![...d.actors].some(([a])=>a!==e&&!a.hidden&&Math.abs(a.y-D)<1.6&&Math.hypot(a.x-p[0],a.z-p[1])<1.55));if(start<0)return false;const p=g.point(start),index=s?.index??d.counter++;if(!playtestDeckFree(...p)||Math.hypot(P.x-p[0],P.z-p[1])<1.35||[...d.actors].some(([a])=>a!==e&&!a.hidden&&Math.hypot(a.x-p[0],a.z-p[1])<1.55))return false;
  e.x=p[0];e.z=p[1];e.y=D;if(e.char==='bully'){e.scale=1;e.rig.root.scale.setScalar(1);}e.sitting=false;e.pose=e.mhPose=e.customPose=null;e.guestRoute=null;s=e.deckActivity={index,record,grid:g,stage:'walk',component:g.component[start],elapsed:0,time:9+index%9,route:null,goal:0,stalled:0};d.actors.set(e,s);
 }
 e.follow=false;e.grounded=true;e.swimming=false;e.tanning=false;e.pose=null;e.mhPose=null;e.customPose=null;e.collisionFloor=undefined;e.rig.idleClip='idle';if(e.glass)e.glass.visible=false;
 s.elapsed+=dt;s.time-=dt;const before=[e.x,e.z];
 const occupied=()=>{const blocked=new Set();for(const [p]of d.actors)if(p!==e&&!p.hidden&&Math.abs(p.y-D)<1&&Math.hypot(p.x-e.x,p.z-e.z)<17){const ix=Math.round((p.x-g.x0)/g.step),iz=Math.round((p.z-g.z0)/g.step);for(let z=Math.max(0,iz-2);z<=Math.min(g.h-1,iz+2);z++)for(let x=Math.max(0,ix-2);x<=Math.min(g.w-1,ix+2);x++){const k=z*g.w+x,q=g.point(k);if(Math.hypot(p.x-q[0],p.z-q[1])<1.16)blocked.add(k);}}return blocked;};
 const routeTo=(k,blocks=occupied())=>{const start=g.nearest(e.x,e.z,3);s.route=playtestDeckPath(g,start,k,blocks)||playtestDeckPath(g,start,k);s.goalCell=k;return !!s.route;};
 const traverse=()=>{if(!s.route?.length)return false;if(playtestDeckMove(e,s.route[0],dt,1.18))s.route.shift();return !s.route.length;};
 if(s.yieldTo){const other=s.yieldTo;s.yieldTime=(s.yieldTime||0)+dt;if(s.yieldTime>1.8||!d.actors.has(other)||Math.hypot(e.x-other.x,e.z-other.z)>2.2){s.yieldTo=null;s.yieldPoint=null;s.yieldTime=0;}
  else {if(!s.yieldPoint){const away=Math.atan2(e.z-other.z,e.x-other.x);for(const offset of [1.57,-1.57,.8,-.8,0]){const x=e.x+Math.cos(away+offset)*1.8,z=e.z+Math.sin(away+offset)*1.8,k=g.nearest(x,z,1.3,p=>Math.hypot(p[0]-other.x,p[1]-other.z)>1.65&&![...d.actors].some(([a])=>a!==e&&!a.hidden&&Math.abs(a.y-D)<1.6&&Math.hypot(a.x-p[0],a.z-p[1])<1.25));if(k>=0&&g.component[k]===s.component&&playtestDeckSegment([e.x,e.z],g.point(k))){s.yieldPoint=g.point(k);break;}}}
   if(s.yieldPoint){e.y=D;s.route=null;if(playtestDeckMove(e,s.yieldPoint,dt,.9)){s.yieldTo=null;s.yieldPoint=null;s.yieldTime=0;}return true;}s.yieldTo=null;s.yieldTime=0;
  }
 }
 if(s.stage==='walk'){
  e.y=D;if(!s.route?.length&&s.elapsed>=(s.routeRetryAt||0)){s.routeRetryAt=s.elapsed+.4;const heading=(s.index*2.4+s.goal++*2.1),k=g.nearest(e.x+Math.cos(heading)*4,e.z+Math.sin(heading)*4,4,p=>Math.hypot(e.x-p[0],e.z-p[1])>1.8);if(k>=0&&g.component[k]===s.component)routeTo(k);}traverse();
  if(s.time<=0&&!d.gates.some(gate=>{const p=g.point(gate.k);return Math.hypot(e.x-p[0],e.z-p[1])<1.35;})){s.stage='dance';s.time=7+s.index%5;s.route=null;}
 }else if(s.stage==='dance'){
  e.y=D;e.vx=e.vz=0;e.pose='dance';e.danceOff=s.index*.41;
  if(s.time<=0){s.wantsPoolSince??=s.elapsed;const swimming=[...d.actors.values()].filter(v=>v.gate);const free=d.gates.filter(gate=>g.component[gate.k]===s.component&&!swimming.some(v=>v.gate===gate||v.exitReady===gate||v.gate.side===gate.side&&Math.abs(v.gate.inside[0]-gate.inside[0])<1.85)).sort((a,b)=>Math.hypot(e.x-a.inside[0],e.z-a.inside[1])-Math.hypot(e.x-b.inside[0],e.z-b.inside[1]));const blocks=occupied(),waiter=[...d.actors.values()].some(v=>v!==s&&v.stage==='dance'&&v.time<=0&&(v.swims||0)<(s.swims||0)),gate=!waiter&&swimming.length<6&&swimming.filter(v=>v.stage==='poolApproach').length<2&&free.find(gate=>routeTo(gate.k,blocks));if(gate){s.gate=gate;s.stage='poolApproach';s.time=Math.max(14,s.route.length*g.step/1.18+8);s.wantsPoolSince=null;}else{s.stage='walk';s.time=4+s.index%4;}}
 }else if(s.stage==='poolApproach'){
  if(traverse()){s.stage='enter';s.time=12;s.stageStart=s.elapsed;}else if(s.time<=0){s.stage='walk';s.gate=null;s.route=null;s.time=7;}
 }else if(s.stage==='enter'||s.stage==='leave'){
  const k=s.gate,enter=s.stage==='enter',point=enter?k.inside:g.point(k.k),arrived=playtestDeckMove(e,point,dt,.68,true),depth=clamp((k.z-e.z)*k.side/1.35,0,1);
  e.y=D-depth*1.3;e.swimming=depth>.35;e.pose=e.swimming?'swim':null;e.collisionFloor=D;
  if(arrived){if(enter){s.stage='swim';s.swims=(s.swims||0)+1;s.time=9+s.index%6;s.goal=0;s.exitReady=null;}else{s.stage='walk';s.gate=null;s.exitReady=null;s.time=12+s.index%8;s.route=null;e.y=D;}}
  else if(s.elapsed-(s.stageStart||s.elapsed)>9){if(enter){s.stage='leave';s.stageStart=s.elapsed;}else if(depth>.45){s.stage='swim';s.time=0;s.exitReady=null;s.exitReview=0;}}
 }else if(s.stage==='swim'){
  const [, ,z0,z1]=TOWER.pool,mid=(z0+z1)/2;
  const target=[s.gate.inside[0],s.goal%2?s.gate.inside[1]:mid+s.gate.side*.8];
  e.y=D-1.3;e.pose='swim';e.swimming=true;e.collisionFloor=D;
  if(s.time<=0){
   if(!s.exitReady||s.elapsed>(s.exitReview||0)){
    const busy=new Set([...d.actors].filter(([a,v])=>a!==e&&v.gate).flatMap(([,v])=>[v.gate,v.exitReady]).filter(Boolean));
    const clearGate=gate=>{const p=g.point(gate.k);return !busy.has(gate)&&gate.side===s.gate.side&&g.component[gate.k]===s.component&&![...d.actors].some(([a])=>a!==e&&!a.hidden&&Math.hypot(a.x-p[0],a.z-p[1])<1.28)&&playtestDeckSegment([e.x,e.z],gate.inside,true);};
    s.exitReady=d.gates.filter(clearGate).sort((a,b)=>Math.hypot(a.inside[0]-e.x,a.inside[1]-e.z)-Math.hypot(b.inside[0]-e.x,b.inside[1]-e.z))[0]||s.gate;s.exitReview=s.elapsed+3;
   }
   if(playtestDeckMove(e,s.exitReady.inside,dt,.67,true)){s.gate=s.exitReady;s.exitReady=null;s.stage='leave';s.stageStart=s.elapsed;}
  }
  else if(playtestDeckMove(e,target,dt,.66,true))s.goal++;
 }
 if(Math.hypot(e.x-before[0],e.z-before[1])<.001&&['walk','poolApproach'].includes(s.stage)){s.stalled+=dt;if(s.stalled>2){if(s.stage==='poolApproach')routeTo(s.gate.k);else s.route=null;s.stalled=0;}} else s.stalled=0;
 return true;
}
