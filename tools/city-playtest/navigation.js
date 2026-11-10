// Source-node pedestrian planner; produces candidates, never grants physical clearance.
function playtestPatrolIntent(random=Math.random){return random()<.5?'cross':'home';}
function playtestTerritoryResolver(data){
 const areas=data.territories.map(({id,geometry})=>{const ring=geometry.coordinates[0],xs=ring.map(p=>p[0]),zs=ring.map(p=>p[1]);return {id,ring,minX:Math.min(...xs),maxX:Math.max(...xs),minZ:Math.min(...zs),maxZ:Math.max(...zs)};});
 return (x,z)=>{let result=null;for(const a of areas){if(x<a.minX||x>a.maxX||z<a.minZ||z>a.maxZ)continue;let inside=false;for(let i=0,j=a.ring.length-1;i<a.ring.length;j=i++){const [ax,az]=a.ring[i],[bx,bz]=a.ring[j];if((az>z)!==(bz>z)&&x<(bx-ax)*(z-az)/(bz-az)+ax)inside=!inside;}if(inside){if(result)return null;result=a.id;}}return result;};
}
function createPlaytestPatrolGraph(data,territoryAt){
 const size=50,buckets=new Map(),nodes=data.nodes,adj=nodes.map(()=>[]),zone=nodes.map(p=>territoryAt(p[1],p[2]));
 for(let i=0;i<nodes.length;i++){const p=nodes[i],key=Math.floor(p[1]/size)+','+Math.floor(p[2]/size);if(!buckets.has(key))buckets.set(key,[]);buckets.get(key).push(i);}
 for(const [a,b,way,segment,length,bidirectional]of data.edges){const key=way+':'+segment;adj[a].push({to:b,key,length});if(bidirectional)adj[b].push({to:a,key,length});}
 function near(x,z,r){const out=[];for(let a=Math.floor((x-r)/size);a<=Math.floor((x+r)/size);a++)for(let b=Math.floor((z-r)/size);b<=Math.floor((z+r)/size);b++)for(const id of buckets.get(a+','+b)||[]){const p=nodes[id],d=Math.hypot(p[1]-x,p[2]-z);if(d<=r&&adj[id].length)out.push({id,d});}return out.sort((a,b)=>a.d-b.d);}
 function plan(start,home,intent,blocked,eligible,random=Math.random){
  const seen=new Map([[start,{previous:null,length:0,edge:null}]]),q=[start],choices=[];
  for(let cursor=0;cursor<q.length&&cursor<1800;cursor++){
   const id=q[cursor],v=seen.get(id),isForeign=zone[id]&&zone[id]!==home&&zone[id]!=='police';
   if((v.length>=.5&&intent==='cross'&&isForeign)||(v.length>=12&&intent==='home'&&zone[id]===home))choices.push(id);
   if(v.length>270||intent==='cross'&&isForeign)continue;
   for(const edge of adj[id]){const next=edge.to;if(seen.has(next)||blocked.has(edge.key)||!eligible(next)||zone[next]==='police'||intent==='home'&&zone[next]!==home)continue;seen.set(next,{previous:id,length:v.length+edge.length,edge});q.push(next);}
  }
  if(!choices.length)return null;const sample=choices[Math.min(choices.length-1,Math.floor(random()*choices.length))],path=[];
  for(let id=sample;id!==start;){const s=seen.get(id);path.push({id,edge:s.edge.key});id=s.previous;}
  return path.reverse();
 }
 return {nodes,adj,zone,near,plan};
}
