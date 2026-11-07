// Extract complete triangles from the rendered city by its existing building lots.
// Original city geometries, UVs, materials and textures remain untouched.
const ORIGINAL_ARCHITECTURE=new Map();
const ORIGINAL_ARCHITECTURE_SHIELDS=new Map(BUILDINGS.map(b=>[b.n,(b.sol?solids.slice(...b.sol):[]).map(s=>({...s,x0:s.x0-b.cx,x1:s.x1-b.cx,z0:s.z0-b.cz,z1:s.z1-b.cz}))]));
const ORIGINAL_ARCHITECTURE_OWNERS=new WeakMap();
const ORIGINAL_ARCHITECTURE_LOTS=BUILDINGS.filter(b=>b.n!==1).map(b=>({n:b.n,x0:b.cx-b.W/2,x1:b.cx+b.W/2,z0:b.cz-b.D/2,z1:b.cz+b.D/2}));
function architectureOwner(x,z){let owner=null,distance=2.8;for(const b of ORIGINAL_ARCHITECTURE_LOTS){const dx=Math.max(b.x0-x,0,x-b.x1),dz=Math.max(b.z0-z,0,z-b.z1),d=Math.hypot(dx,dz);if(d<distance){owner=b.n;distance=d;}}return owner;}
function architectureComponent(attribute,index,component){const data=attribute.isInterleavedBufferAttribute?attribute.data.array:attribute.array,offset=attribute.isInterleavedBufferAttribute?index*attribute.data.stride+attribute.offset+component:index*attribute.itemSize+component;const value=data[offset];if(!attribute.normalized)return value;const type=data.constructor.name,divisor={Int8Array:127,Uint8Array:255,Int16Array:32767,Uint16Array:65535,Int32Array:2147483647,Uint32Array:4294967295}[type];return divisor?Math.max(-1,value/divisor):value;}
async function cloneOriginalArchitecture(building){
 const id=building.n;if(!ORIGINAL_ARCHITECTURE.has(id))ORIGINAL_ARCHITECTURE.set(id,prepareOriginalArchitecture(building).catch(error=>{ORIGINAL_ARCHITECTURE.delete(id);throw error;}));
 const template=await ORIGINAL_ARCHITECTURE.get(id);return template.clone(true);
}
async function prepareOriginalArchitecture(b){
 for(let i=0;i<100&&!CYBER.city;i++)await new Promise(resolve=>setTimeout(resolve,100));
 if(!CYBER.city)throw Error('Original city architecture has not loaded');CYBER.city.updateMatrixWorld(true);
 const root=new THREE.Group();root.name='OriginalArchitecture_'+b.n;root.userData.sourceBuilding=b.n;
 const meshes=[];CYBER.city.traverse(o=>{if(o.isMesh)meshes.push(o);});
 const x0=b.cx-b.W/2-.45,x1=b.cx+b.W/2+.45,z0=b.cz-b.D/2-.45,z1=b.cz+b.D/2+.45,v=new THREE.Vector3();
 for(const mesh of meshes){const g=mesh.geometry,pos=g.attributes.position,index=g.index,groups=g.groups.length?g.groups:[{start:0,count:index?index.count:pos.count,materialIndex:0}];
  for(const group of groups){let owners=ORIGINAL_ARCHITECTURE_OWNERS.get(mesh);if(!owners){owners=new Int16Array(Math.ceil((index?index.count:pos.count)/3)).fill(-1);ORIGINAL_ARCHITECTURE_OWNERS.set(mesh,owners);}const chosen=[];for(let t=group.start;t<group.start+group.count;t+=3){const ids=[0,1,2].map(k=>index?index.getX(t+k):t+k);if(owners[t/3]===-1){let maxY=-Infinity,cx=0,cz=0;for(const id of ids){v.set(architectureComponent(pos,id,0),architectureComponent(pos,id,1),architectureComponent(pos,id,2)).applyMatrix4(mesh.matrixWorld);cx+=v.x/3;cz+=v.z/3;maxY=Math.max(maxY,v.y);}owners[t/3]=maxY>.35?(architectureOwner(cx,cz)||0):0;}if(owners[t/3]===b.n)chosen.push(...ids);
   }if(!chosen.length)continue;
   const geometry=new THREE.BufferGeometry();for(const [name,attribute]of Object.entries(g.attributes)){const values=new Float32Array(chosen.length*attribute.itemSize);for(let i=0;i<chosen.length;i++)for(let k=0;k<attribute.itemSize;k++)values[i*attribute.itemSize+k]=architectureComponent(attribute,chosen[i],k);geometry.setAttribute(name,new THREE.BufferAttribute(values,attribute.itemSize,false));}
   geometry.applyMatrix4(mesh.matrixWorld);geometry.translate(-b.cx,0,-b.cz);geometry.computeBoundingSphere();
   const material=Array.isArray(mesh.material)?mesh.material[group.materialIndex]:mesh.material;const copy=new THREE.Mesh(geometry,material);copy.name=mesh.name;copy.castShadow=mesh.castShadow;copy.receiveShadow=mesh.receiveShadow;copy.userData={...mesh.userData,architectureSource:mesh.name};root.add(copy);
  }
  // Yield between source meshes so preparing a new district does not block controls.
  await new Promise(resolve=>setTimeout(resolve,0));
 }
 if(!root.children.length)throw Error('No rendered architecture found for building '+b.n);return root;
}
CC_GAME.cloneOriginalArchitecture=cloneOriginalArchitecture;
