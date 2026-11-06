// Port core geography preview. Existing geometry/materials are reused without modifying source assets.
const PORT_GEOGRAPHY={active:false,root:null,data:null,review:[]};
let portBuildPromise=null;
async function buildPortMiami(){if(PORT_GEOGRAPHY.root)return PORT_GEOGRAPHY;if(!portBuildPromise)portBuildPromise=buildPortMiamiImpl().catch(error=>{portBuildPromise=null;throw error;});return portBuildPromise;}
async function buildPortMiamiImpl(){
 if(PORT_GEOGRAPHY.root)return PORT_GEOGRAPHY;
 const response=await fetch('geodata/portmiami/runtime.json');if(!response.ok)throw Error('Port geography unavailable');const data=await response.json();
 const root=new THREE.Group();root.name='PortMiami_OSM';const materials=[];for(const source of CYBER.roots)source.traverse(o=>{if(o.isMesh)for(const m of [].concat(o.material))materials.push(m);});
 const find=(pattern,fallback)=>materials.find(m=>pattern.test((m.userData&&m.userData.cyber||'')+' '+m.name))||fallback;
 const template=BUILDINGS.find(b=>b.objs&&b.objs.some(o=>o.isMesh));if(!template)throw Error('Existing architecture library is not ready');let base;template.objs.forEach(o=>o.traverse(m=>{if(!base&&m.isMesh)base=[].concat(m.material)[0];}));
 const roadMat=find(/ASPHALT|ROAD/i,base),landMat=find(/PAVE|SIDEWALK|CONCRETE/i,base);
 function surface(geo,material,y){const polys=geo.type==='Polygon'?[geo.coordinates]:geo.coordinates;for(const rings of polys){const shape=new THREE.Shape(rings[0].map(p=>new THREE.Vector2(p[0],-p[1])));for(const ring of rings.slice(1))shape.holes.push(new THREE.Path(ring.map(p=>new THREE.Vector2(p[0],-p[1]))));const mesh=new THREE.Mesh(new THREE.ShapeGeometry(shape),material);mesh.rotation.x=-Math.PI/2;mesh.position.y=y;mesh.receiveShadow=true;root.add(mesh);}}
 surface(data.land,landMat,.02);surface(data.roadSurface,roadMat,.04);
 const review=[...data.review];
 for(const lot of data.buildingPlacements){const choices=BUILDINGS.filter(b=>b.objs&&b.W<lot.width*.92&&b.D<lot.depth*.92).sort((a,b)=>b.W*b.D-a.W*a.D);const b=choices.length?choices[parseInt(lot.id.slice(1),10)%Math.min(4,choices.length)]:null;if(!b){review.push({id:lot.id,issue:'No existing unscaled building asset fits this footprint; left unplaced.'});continue;}
  let group;try{group=await cloneOriginalArchitecture(b);}catch(error){review.push({id:lot.id,issue:error.message});continue;}
  group.name='PortLot_'+lot.id;group.position.set(lot.center[0],0,lot.center[1]);group.rotation.y=lot.yaw;root.add(group);
  // Copy collision placement with the same rigid transform, keeping source colliders intact.
  if(b.sol)for(let i=b.sol[0];i<b.sol[1];i++){const old=solids[i],corners=[[old.x0,old.z0],[old.x1,old.z0],[old.x1,old.z1],[old.x0,old.z1]].map(([x,z])=>{x-=b.cx;z-=b.cz;return [lot.center[0]+Math.cos(lot.yaw)*x+Math.sin(lot.yaw)*z,lot.center[1]-Math.sin(lot.yaw)*x+Math.cos(lot.yaw)*z];});solids.push({...old,x0:Math.min(...corners.map(p=>p[0])),x1:Math.max(...corners.map(p=>p[0])),z0:Math.min(...corners.map(p=>p[1])),z1:Math.max(...corners.map(p=>p[1]))});}
 }
 scene.add(root);PORT_GEOGRAPHY.root=root;PORT_GEOGRAPHY.data=data;PORT_GEOGRAPHY.review=review;return PORT_GEOGRAPHY;
}
async function previewPortMiami(){const port=await buildPortMiami();port.active=true;const [x,z]=port.data.spawn;P.x=x;P.z=z;P.y=0.06;P.vx=P.vz=P.vy=0;P.inside=null;P.car=null;P.flying=false;P.grounded=true;rig.root.position.set(P.x,P.y,P.z);cam.focus.set(P.x,P.y+1.4,P.z);camera.position.set(P.x+8,P.y+6,P.z+10);showBanner('PortMiami · geographic preview','OSM road alignments · existing architecture · elevations pending review');return port;}
CC_GAME.portMapData=()=>PORT_GEOGRAPHY.active?PORT_GEOGRAPHY.data:null;
CC_GAME.previewPortMiami=previewPortMiami;
if(new URLSearchParams(location.search).get('area')==='port')document.getElementById('playBtn').addEventListener('click',()=>previewPortMiami().catch(error=>showBanner('Port preview',error.message)));
