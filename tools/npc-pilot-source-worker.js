// One-shot validation worker. No navigation/controller, storage or source rewriting.
self.onmessage=async({data:a})=>{try{
 let verifiedBytes=0;
 for(const [path,expected]of Object.entries(a.sourceHashes)){
  const response=await fetch(new URL(path,a.base),{cache:'no-cache'});if(!response.ok)throw Error('source-unavailable:'+path);
  const bytes=await response.arrayBuffer();verifiedBytes+=bytes.byteLength;
  const hash=[...new Uint8Array(await crypto.subtle.digest('SHA-256',bytes))].map(v=>v.toString(16).padStart(2,'0')).join('');
  if(hash!==expected)throw Error('source-hash-mismatch:'+path);
  if(path==='geodata/cache/miami_osm_overpass.json'){
   const raw=JSON.parse(new TextDecoder().decode(bytes)),way=raw.elements.find(e=>e.type==='way'&&'w'+e.id===a.wayId);
   if(!way||JSON.stringify(way.tags)!==JSON.stringify(a.sourceTags))throw Error('way-tags-mismatch');
   const i=way.nodes.findIndex((n,i)=>String(n)===a.nodeIds[0]&&String(way.nodes[i+1])===a.nodeIds[1]);
   if(i<0||JSON.stringify(way.geometry.slice(i,i+2))!==JSON.stringify(a.sourceGPS))throw Error('source-node-geometry-mismatch');
   if(a.segmentIndex!==undefined&&i!==a.segmentIndex)throw Error('source-segment-index-mismatch');
   if(a.sourceWorldXZ&&a.clipFractions&&a.routeWorldXZ){for(let k=0;k<2;k++){const t=a.clipFractions[k];if(!(t>=0&&t<=1))throw Error('source-fraction-invalid');for(let axis=0;axis<2;axis++)if(Math.abs(a.sourceWorldXZ[0][axis]+(a.sourceWorldXZ[1][axis]-a.sourceWorldXZ[0][axis])*t-a.routeWorldXZ[k][axis])>1e-7)throw Error('source-interpolation-mismatch');}if(Math.hypot(a.routeWorldXZ[1][0]-a.routeWorldXZ[0][0],a.routeWorldXZ[1][1]-a.routeWorldXZ[0][1])>20.001)throw Error('source-route-too-long');for(let axis=0;axis<2;axis++)if(Math.abs((a.routeWorldXZ[0][axis]+a.routeWorldXZ[1][axis])/2-a.spawnXZ[axis])>1e-7)throw Error('source-spawn-mismatch');}
  }
 }
 self.postMessage({ok:true,verifiedBytes});
}catch(e){self.postMessage({ok:false,error:e.message});}};
