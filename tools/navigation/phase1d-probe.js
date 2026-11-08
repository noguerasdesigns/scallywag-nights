// QA-only accounting; no persistent player or save changes.
window.__phase1cProbe.surfaceStats=()=>{
 let bytes=0,count=0,triangles=0;const buffers=new Set();
 BRICKELL_GEOGRAPHY.root.traverse(o=>{if(!o.userData.geographicSurface)return;count++;const g=o.geometry;triangles+=(g.index?.count??g.attributes.position.count)/3;for(const a of [...Object.values(g.attributes),g.index].filter(Boolean))buffers.add(a.array.buffer);});
 for(const b of buffers)bytes+=b.byteLength;
 return {surfaceGeometryBytes:bytes,surfaceMeshes:count,surfaceTriangles:triangles,surfaceCache:typeof GEOGRAPHIC_SURFACE_CACHE==='undefined'?null:{resident:GEOGRAPHIC_SURFACE_CACHE.resident.size,released:GEOGRAPHIC_SURFACE_CACHE.released,reloaded:GEOGRAPHIC_SURFACE_CACHE.reloaded,prefetch:GEOGRAPHIC_SURFACE_CACHE.prefetch.size},userAgent:navigator.userAgent,hardwareConcurrency:navigator.hardwareConcurrency};
};
// Visibility uses the test camera only in this save-isolated fixture. Production keeps its normal player visibility.
window.__phase1cProbe.stream=async p=>{
 await streamBrickell(p[0],p[2]);updateGeographicInfill(p[0],p[2]);
 for(const [key,promise]of BRICKELL_GEOGRAPHY.chunks){const [x,z]=key.replace('.json','').split('_').map(Number),group=await promise;group.visible=Math.abs(x*250+125-p[0])<900&&Math.abs(z*250+125-p[2])<900;}
 if(typeof trimGeographicSurfaces==='function')trimGeographicSurfaces(p[0],p[2]);
};
window.__phase1cProbe.surfaceRoundTrip=async()=>{
 if(typeof GEOGRAPHIC_SURFACE_CACHE==='undefined'||!GEOGRAPHIC_SURFACE_CACHE.enabled)return {scope:'baseline retained policy; no disposal to exercise'};
 const cache=GEOGRAPHIC_SURFACE_CACHE;
 const candidates=[...cache.resident].filter(([key,e])=>!e.group.visible&&!geographicSurfaceProtected(key,P.x,P.z)&&!cache.tasks.has(key)).sort((a,b)=>b[1].group.children.length-a[1].group.children.length);
 if(!candidates.length)return {pass:false,reason:'no safely disposable candidate'};
 const [key,entry]=candidates[0],group=entry.group,cell=BRICKELL_GEOGRAPHY.data.chunks.find(c=>c.file===key),data=BRICKELL_GEOGRAPHY.floorData.get(key),mapped=MAPPED_CITY.groups.get(key),colliders=MAPPED_CITY.colliders.get(key),floorCount=[...BRICKELL_GEOGRAPHY.floorGrid.values()].reduce((a,b)=>a+b.length,0),stores=[...WALKIN_STORES.instances],materials=group.children.filter(o=>o.userData.geographicSurface).map(o=>o.material);
 function fingerprint(){let hash=2166136261,bytes=0,meshes=0;for(const o of group.children){if(!o.userData.geographicSurface)continue;meshes++;for(const a of [...Object.values(o.geometry.attributes),o.geometry.index].filter(Boolean)){const v=new Uint8Array(a.array.buffer,a.array.byteOffset,a.array.byteLength);bytes+=v.length;for(const b of v)hash=Math.imul(hash^b,16777619)>>>0;}}return {hash,bytes,meshes};}
 const before=fingerprint(),limit=cache.hiddenLimit,grace=cache.graceMs;try{cache.hiddenLimit=0;cache.graceMs=0;trimGeographicSurfaces(P.x,P.z);}finally{cache.hiddenLimit=limit;cache.graceMs=grace;}
 const released=!group.userData.surfacesReady;await loadBrickellChunk(cell);const after=fingerprint(),checks={released,geometryBytesIdentical:JSON.stringify(before)===JSON.stringify(after),groupIdentity:cache.resident.get(key)?.group===group,mapDataIdentity:BRICKELL_GEOGRAPHY.floorData.get(key)===data,mappedIdentity:MAPPED_CITY.groups.get(key)===mapped,colliderIdentity:MAPPED_CITY.colliders.get(key)===colliders,floorIndexUnchanged:[...BRICKELL_GEOGRAPHY.floorGrid.values()].reduce((a,b)=>a+b.length,0)===floorCount,storeIdentity:stores.every(([id,state])=>WALKIN_STORES.instances.get(id)===state),materialsIdentical:group.children.filter(o=>o.userData.geographicSurface).every((o,i)=>o.material===materials[i])};return {pass:Object.values(checks).every(Boolean),key,before,after,checks};
};
const phase1dSurfaceStats=window.__phase1cProbe.surfaceStats;
window.__phase1cProbe.surfaceStats=()=>{
 let missing=0;
 for(const group of BRICKELL_GEOGRAPHY.root.children){if(!group.visible||!group.name.startsWith('GeographicFloor_'))continue;const d=BRICKELL_GEOGRAPHY.floorData.get(group.name.slice('GeographicFloor_'.length));if(!d)continue;const expected=[d.water,d.river,d.land,d.roads,d.sidewalks,d.markings].reduce((sum,g)=>sum+(g?.type==='Polygon'?(g.coordinates[0]?.length?1:0):g?.type==='MultiPolygon'?g.coordinates.filter(r=>r[0]?.length).length:0),0);missing+=Math.max(0,expected-group.children.filter(o=>o.userData.geographicSurface).length);}
 return {...phase1dSurfaceStats(),missingVisibleSurfaceMeshes:missing};
};
