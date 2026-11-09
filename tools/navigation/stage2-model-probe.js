function stage2AttributeComponent(attribute,index,component){
 const value=[attribute.getX,attribute.getY,attribute.getZ,attribute.getW][component].call(attribute,index),array=attribute.array||attribute.data.array;
 if(!attribute.normalized)return value;
 if(array instanceof Int16Array)return Math.max(value/32767,-1);
 if(array instanceof Uint16Array)return value/65535;
 if(array instanceof Uint8Array)return value/255;
 if(array instanceof Int8Array)return Math.max(value/127,-1);
 return value;
}
// Detached asset/animation fixture only; never register, add to the scene or create a controller.
window.__stage2Model=async function(){
 if(!MOCAP.ready||!MOCAP.clips.walk||!MOCAP.clips.idle||!THREE.SkeletonUtils)throw Error('existing animation assets unavailable');
 const before={rigs:CAST_RIGS.size,civs:CIVS.length,solids:solids.length,scene:scene.children.length},begin=performance.now(),base=await loadGLBCharacter(CHAR_SRC('civ_m2'),'civ_m2');
 const geometries=new Set(),materials=new Set(),textures=new Set(),skeletons=new Set();
 const collect=root=>root.traverse(o=>{if(o.geometry)geometries.add(o.geometry);for(const m of [].concat(o.material||[])){materials.add(m);for(const [k,v]of Object.entries(m))if(k!=='envMap'&&v?.isTexture)textures.add(v);}if(o.skeleton)skeletons.add(o.skeleton);});collect(base.scene);
 const root=new THREE.Group(),bones={};root.rotation.order='YXZ';for(const b of MOCAP.D.bones){const o=new THREE.Bone();o.name=b.n;o.position.fromArray(b.o).multiplyScalar(MOCAP.D.scale);bones[b.n]=o;(b.p>=0?bones[MOCAP.D.bones[b.p].n]:root).add(o);}bones.Hips.position.set(0,MOCAP.D.hipsH,0);
 const r={mocap:true,char:'civ_m2',root,bones,mats:[],mixer:new THREE.AnimationMixer(root),actions:{},cur:null,curName:'',loco:'idle',wasGrounded:true,wasBlocking:false,gun:null,can:null,idleClip:'idle'};
 const parsedMs=performance.now()-begin,cloned=THREE.SkeletonUtils.clone(base.scene);cloned.traverse(o=>{if(o.isMesh)o.userData.sharedGeo=true;});
 let output;
 try{
  const report=attachGLBCharacter(r,{scene:cloned,animations:[]},{height:'native',name:'civ_m2'});collect(root);if(!report.ok)throw Error('civilian attachment failed '+JSON.stringify(report));
  const strideScale=geographicPilotStrideScale(r),S={x:0,y:0,z:0,vx:0,vz:0,vy:0,yaw:0,grounded:true,phase:0,airBlend:0,squat:0,ax:0,az:0,turnRate:0,leanF:0,leanR:0,state:'idle',hurt:0,flash:0,atk:null,blocking:false,scale:1};
  const rows=[];for(const phase of ['idle','walk','idle']){const costs=[],clips=new Set(),bounds=new THREE.Box3(),p=new THREE.Vector3();let finite=true;const start=performance.now();
   for(let i=0;i<180;i++){const speed=phase==='walk'?1.25:0;S.vx=0;S.vz=speed;r.loco=phase;r.mixer.timeScale=speed?1/strideScale:1;const at=performance.now();animateRig(r,S,1/60,i/60);costs.push(performance.now()-at);root.updateMatrixWorld(true);clips.add(r.curName);
    for(const bone of r.glb.order){bone.getWorldPosition(p);if(![p.x,p.y,p.z].every(Number.isFinite))finite=false;}
    if(i%12===0){root.traverse(o=>{if(!o.isSkinnedMesh)return;o.skeleton.update();const position=o.geometry.attributes.position;for(let j=0;j<position.count;j++){const component=(a,k)=>stage2AttributeComponent(a,j,k);
     const bindPosition=new THREE.Vector3(component(position,0),component(position,1),component(position,2)).applyMatrix4(o.bindMatrix),weights=o.geometry.attributes.skinWeight,indices=o.geometry.attributes.skinIndex,matrix=new THREE.Matrix4();p.set(0,0,0);
     for(let k=0;k<4;k++){const weight=component(weights,k);if(!weight)continue;matrix.fromArray(o.skeleton.boneMatrices,component(indices,k)*16);p.addScaledVector(bindPosition.clone().applyMatrix4(matrix),weight);}p.applyMatrix4(o.bindMatrixInverse).applyMatrix4(o.matrixWorld);bounds.expandByPoint(p);}});}
   }
   costs.sort((a,b)=>a-b);rows.push({requested:phase,clips:[...clips],finite,animationCpuP50:costs[90],animationCpuP95:costs[171],animationCpuP99:costs[178],elapsedMs:performance.now()-start,skinnedBounds: {min:bounds.min.toArray(),max:bounds.max.toArray()}});
  }
  const buffers=new Set();for(const g of geometries){for(const a of Object.values(g.attributes))if(a.array?.buffer)buffers.add(a.array.buffer);if(g.index?.array?.buffer)buffers.add(g.index.array.buffer);}
  output={castId:'civ_m2',model:CHAR_SRC('civ_m2'),scope:'detached bones-only driver fixture; existing retargeter, native scale, no scene/actor/collider/controller registration',report,strideScale,parseAndLightMs:parsedMs,rows,baseAndFixtureGeometries:geometries.size,baseAndFixtureMaterials:materials.size,baseAndFixtureTextures:textures.size,baseAndFixtureSkeletons:skeletons.size,uniqueCPUBufferBytes:[...buffers].reduce((sum,b)=>sum+b.byteLength,0),before};
 }finally{r.mixer.stopAllAction();r.mixer.uncacheRoot(root);collect(root);for(const sk of skeletons)if(sk.dispose)sk.dispose();else sk.boneTexture?.dispose();for(const g of geometries)g.dispose();for(const m of materials)m.dispose();for(const t of textures)t.dispose();while(root.children.length)root.remove(root.children[0]);}
 output.after={rigs:CAST_RIGS.size,civs:CIVS.length,solids:solids.length,scene:scene.children.length};output.actorRegistriesUnchanged=JSON.stringify(before)===JSON.stringify(output.after);output.attachedToScene=false;return output;
};
