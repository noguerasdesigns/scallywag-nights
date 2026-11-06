// Fit library clothing to an imported model's rest skeleton; retain its own head and body.
const IMPORTED_WARDROBE_IDS=new Set(['artist','bully','cyborg','bigbro','scallywag','ofmodel','ofmodel2','ofmodel3','bob']);
const importedWardrobeLoads=new Map();
function importedWardrobeBoneKey(name){return name.replace(/^mixamorig[:_]?/i,'').replace(/[:_]/g,'').toLowerCase();}
async function importedWardrobeAsset(id,pose){
  const rigid=id==='bully'||id==='cyborg';
  const src=rigid?'models/wardrobe/'+(id==='bully'&&pose==='sitting'?'bully-sitting':id)+'.glb':CHAR_SRC(id);
  if(!importedWardrobeLoads.has(src))importedWardrobeLoads.set(src,loadGLBCharacter(src,id).catch(error=>{importedWardrobeLoads.delete(src);throw error;}));
  return importedWardrobeLoads.get(src);
}
function importedWardrobeGrid(points,size=.065){
  const grid=new Map(),key=(x,y,z)=>Math.floor(x/size)+','+Math.floor(y/size)+','+Math.floor(z/size);
  points.forEach((p,i)=>{const k=key(p.x,p.y,p.z);if(!grid.has(k))grid.set(k,[]);grid.get(k).push(i);});
  return p=>{let best=-1,dist=Infinity;const x=Math.floor(p.x/size),y=Math.floor(p.y/size),z=Math.floor(p.z/size);
    for(let r=1;r<=4;r++){for(let dx=-r;dx<=r;dx++)for(let dy=-r;dy<=r;dy++)for(let dz=-r;dz<=r;dz++){if(r>1&&Math.max(Math.abs(dx),Math.abs(dy),Math.abs(dz))<r)continue;for(const i of grid.get((x+dx)+','+(y+dy)+','+(z+dz))||[]){const d=points[i].distanceToSquared(p);if(d<dist){dist=d;best=i;}}}if(best>=0&&dist<size*size*r*r)return best;}return best;};
}
CC_GAME.buildImportedWardrobe=async function(id,recipe,pose='standing'){
  if(!IMPORTED_WARDROBE_IDS.has(id))throw new Error('This character has no imported wardrobe');
  const asset=await importedWardrobeAsset(id,pose),scene=THREE.SkeletonUtils.clone(asset.scene);scene.updateMatrixWorld(true);
  const originals=[];scene.traverse(o=>{if(o.isSkinnedMesh)originals.push(o);});
  const body=originals.slice().sort((a,b)=>b.geometry.attributes.position.count-a.geometry.attributes.position.count)[0];
  if(!body)throw new Error('The fitting skeleton is unavailable');
  const selected=(recipe.items||[]).filter(item=>{const info=CC.catalog.items[item.id];return info&&!['hair','beard','brows'].includes(info.slot);});
  const source=await CC.build({...recipe,body:{},height:1,pose:null,items:selected});source.scene.updateMatrixWorld(true);
  const sourceBones=new Map(source.skeleton.bones.map(b=>[importedWardrobeBoneKey(b.name),b]));
  const targetBones=body.skeleton.bones,targetByName=new Map(targetBones.map((b,i)=>[importedWardrobeBoneKey(b.name),i]));
  const hips=targetByName.get('hips')||0,sourceHips=sourceBones.get('hips')||source.skeleton.bones[0];
  const rootInv=scene.matrixWorld.clone().invert(),v=new THREE.Vector3(),p=new THREE.Vector3(),sum=new THREE.Vector3();
  const matchingSource=bone=>{for(let b=bone;b;b=b.parent){const match=sourceBones.get(importedWardrobeBoneKey(b.name));if(match)return match;}return sourceHips;};
  const matchingTarget=bone=>{for(let b=bone;b;b=b.parent){const index=targetByName.get(importedWardrobeBoneKey(b.name));if(index!==undefined)return index;}return hips;};
  const envelopes=targetBones.map(b=>({inverse:b.matrixWorld.clone().invert(),length:Math.max(.06,(b.children.find(c=>c.isBone)?.position.length()||.16)),radii:new Float32Array(18*16)}));
  function envelopeCell(point,profile){const t=Math.max(0,Math.min(17,Math.floor((point.y/profile.length+1)*6))),angle=(Math.atan2(point.z,point.x)+Math.PI)/(Math.PI*2);return [t,Math.min(15,Math.floor(angle*16))];}
  // The original mesh determines the clearance envelope, including its proportions.
  for(const original of originals){const g=original.geometry,position=g.attributes.position,si=g.attributes.skinIndex,sw=g.attributes.skinWeight;
    for(let i=0;i<position.count;i++){v.fromBufferAttribute(position,i).applyMatrix4(original.matrixWorld);let j=0;for(let k=1;k<4;k++)if(sw.getComponent?sw.getComponent(i,k)>sw.getComponent(i,j):sw.array[i*4+k]>sw.array[i*4+j])j=k;const index=si.array[i*4+j],profile=envelopes[index];if(!profile)continue;p.copy(v).applyMatrix4(profile.inverse);const [t,a]=envelopeCell(p,profile);profile.radii[t*16+a]=Math.max(profile.radii[t*16+a],Math.hypot(p.x,p.z));}
  }
  const garmentMeshes=[];source.scene.traverse(o=>{if(o.isSkinnedMesh&&o.userData.ccItem)garmentMeshes.push(o);});
  for(const garment of garmentMeshes){
    const geometry=garment.geometry.clone(),position=geometry.attributes.position,si=geometry.attributes.skinIndex,sw=geometry.attributes.skinWeight;
    const mappings=garment.skeleton.bones.map(b=>{const index=matchingTarget(b);return {index,matrix:new THREE.Matrix4().multiplyMatrices(targetBones[index].matrixWorld,b.matrixWorld.clone().invert()).multiply(garment.matrixWorld)};});
    const indices=new Uint16Array(position.count*4);
    for(let i=0;i<position.count;i++){
      v.fromBufferAttribute(position,i);sum.set(0,0,0);let dominant=hips,weight=-1;
      for(let k=0;k<4;k++){const w=sw.array[i*4+k],mapping=mappings[si.array[i*4+k]]||mappings[0];indices[i*4+k]=mapping.index;if(w){p.copy(v).applyMatrix4(mapping.matrix);sum.addScaledVector(p,w);}if(w>weight){weight=w;dominant=mapping.index;}}
      const profile=envelopes[dominant];p.copy(sum).applyMatrix4(profile.inverse);const [t,a]=envelopeCell(p,profile);let radius=0;
      for(let dt=-1;dt<=1;dt++)for(let da=-1;da<=1;da++){const bin=t+dt;if(bin>=0&&bin<18)radius=Math.max(radius,profile.radii[bin*16+(a+da+16)%16]);}
      const current=Math.hypot(p.x,p.z);if(current>.005&&radius>0&&current<radius+.018){const stretch=Math.min(2.2,(radius+.018)/current);p.x*=stretch;p.z*=stretch;sum.copy(p).applyMatrix4(targetBones[dominant].matrixWorld);}
      sum.applyMatrix4(rootInv);position.setXYZ(i,sum.x,sum.y,sum.z);
    }
    geometry.setAttribute('skinIndex',new THREE.Uint16BufferAttribute(indices,4));geometry.computeVertexNormals();geometry.computeBoundingSphere();
    const fitted=new THREE.SkinnedMesh(geometry,garment.material);fitted.name='Wardrobe_'+garment.userData.ccItem;fitted.userData={ccItem:garment.userData.ccItem,importedGarment:true};fitted.frustumCulled=false;
    scene.add(fitted);scene.updateMatrixWorld(true);fitted.bind(body.skeleton,fitted.matrixWorld.clone());
  }
  // Transfer the library's coverage mask onto the corresponding imported surface.
  if(selected.length){
    const base=source.body.geometry,basePositions=base.attributes.position,baseIndex=base.attributes._baseidx||base.attributes._BASEIDX,covered=new Set();
    for(const item of selected){const info=CC.catalog.items[item.id];for(const [a,b]of [...info.del||[],...(info.cov&&info.cov[recipe.sex]||[])])for(let n=a;n<=b;n++)covered.add(n);}
    const points=[];for(let i=0;i<basePositions.count;i++)points.push(new THREE.Vector3().fromBufferAttribute(basePositions,i).applyMatrix4(source.body.matrixWorld));
    const nearest=importedWardrobeGrid(points),reverse=targetBones.map(b=>new THREE.Matrix4().multiplyMatrices(matchingSource(b).matrixWorld,b.matrixWorld.clone().invert()));
    for(const original of originals){const g=original.geometry.clone(),positions=g.attributes.position,si=g.attributes.skinIndex,sw=g.attributes.skinWeight,hidden=new Uint8Array(positions.count);
      for(let i=0;i<positions.count;i++){v.fromBufferAttribute(positions,i).applyMatrix4(original.matrixWorld);sum.set(0,0,0);for(let k=0;k<4;k++){const w=sw.array[i*4+k];if(w)sum.addScaledVector(p.copy(v).applyMatrix4(reverse[si.array[i*4+k]]),w);}const index=nearest(sum);if(index>=0&&baseIndex&&covered.has(Math.round(baseIndex.getX(index))))hidden[i]=1;}
      const input=g.index?g.index.array:Array.from({length:positions.count},(_,i)=>i),keep=[];
      for(let i=0;i<input.length;i+=3){const a=input[i],b=input[i+1],c=input[i+2];if(hidden[a]&&hidden[b]&&hidden[c])continue;keep.push(a,b,c);}g.setIndex(keep);original.geometry=g;
    }
  }
  const rigid=id==='bully'||id==='cyborg';let result=scene;
  if(rigid){
    result=new THREE.Group();scene.updateMatrixWorld(true);scene.traverse(o=>{if(!o.isMesh)return;const geometry=o.geometry.clone();geometry.applyMatrix4(o.matrixWorld);const mesh=new THREE.Mesh(geometry,o.material);mesh.name=o.name;mesh.userData={...o.userData};result.add(mesh);});
    const bounds=new THREE.Box3().setFromObject(result),height=bounds.max.y-bounds.min.y,want=id==='cyborg'?2.05:pose==='sitting'?1.65:2.1;result.scale.setScalar(want/height);
  }
  result.userData.importedBaseId=id;result.userData.wardrobeRecipe=JSON.parse(JSON.stringify(recipe));
  return {scene:result,imported:true,wardrobe:true,preservesImportedModel:true,recipe};
};
