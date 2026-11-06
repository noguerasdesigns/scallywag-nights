/* Scallywag Nights – Character Creator core: assembles a rigged character from the modular MakeHuman library.
   recipe = { name, sex:'f'|'m', height:1, body:{heavy:0..1,...}, skin:{tex:'id', tone:'#rrggbb'}, eyes:'id',
              items:[{id, color:'#rrggbb'|null, dye:false}] } */
(function () {
  const CC = window.CC = window.CC || {};
  CC.base = CC.base || 'cc/';
  CC.catalog = null;
  const cache = new Map();
  function loader() {
    const l = new THREE.GLTFLoader();
    if (window.MeshoptDecoder) l.setMeshoptDecoder(window.MeshoptDecoder);
    return l;
  }
  CC.load = function (path, base) {
    const key = (base || '') + path;
    if (!cache.has(key)) cache.set(key, fetchBuf(path, base).then(b => parseGLB(b)));
    return cache.get(key);
  };
  // garments live in bundles: [file, offset, length]; try a byte-range request, fall back to fetching the whole bundle once
  const bundles = new Map();
  function b64buf(t) { const bin = atob(t.trim()), u = new Uint8Array(bin.length); for (let i = 0; i < bin.length; i++) u[i] = bin.charCodeAt(i); return u.buffer; }
  function fetchBuf(file, base) {
    const key = (base || '') + file;
    if (!bundles.has(key)) bundles.set(key, fetch((base || CC.base) + file).then(r => { if (!r.ok) throw new Error('HTTP ' + r.status + ' ' + file); return /\.txt$/.test(file) ? r.text().then(b64buf) : r.arrayBuffer(); }));
    return bundles.get(key);
  }
  function fetchSlice(file, off, len) { return fetchBuf(file).then(b => b.slice(off, off + len)); }
  function parseGLB(buf) { return (window.MeshoptDecoder ? MeshoptDecoder.ready : Promise.resolve()).then(() => new Promise((res, rej) => loader().parse(buf, '', res, rej))); }
  CC.loadItem = function (id, sex, base) {
    const key = sex + '/' + id, inf = CC.catalog && CC.catalog.items[id], loc = inf && inf.loc && inf.loc[sex];
    if (!loc) return CC.load(key + '.glb', base);
    if (!cache.has(key)) cache.set(key, fetchSlice(loc[0], loc[1], loc[2]).then(parseGLB));
    return cache.get(key);
  };
  CC.thumbStyle = function (th) {
    if (!th) return '';
    if (typeof th === 'string') return 'background-image:url(' + CC.base + th + ');background-size:cover';
    const A = CC.catalog.atlas, rows = th[3] || 1, px = A.cols > 1 ? th[1] / (A.cols - 1) * 100 : 0, py = rows > 1 ? th[2] / (rows - 1) * 100 : 0;
    return 'background-image:url(' + CC.base + th[0] + ');background-size:' + (A.cols * 100) + '% ' + (rows * 100) + '%;background-position:' + px.toFixed(3) + '% ' + py.toFixed(3) + '%';
  };
  CC.loadCatalog = function () {
    if (!CC._cat) CC._cat = fetch(CC.base + 'catalog.json').then(r => r.json()).then(j => (CC.catalog = j, j));
    return CC._cat;
  };
  const texCache = new Map();
  CC.tex = function (path, srgb = true) {
    if (!texCache.has(path)) {
      const t = new THREE.TextureLoader().load(CC.base + path); t.flipY = false; if (srgb) t.encoding = THREE.sRGBEncoding; texCache.set(path, t);
    }
    return texCache.get(path);
  };
  // ---- dye: recolour a textured garment by its luminance so any colour reads naturally ----
  // Hair cards use cutout alpha, never blended opacity or disabled depth writes.
  function solidHairMaterial(mat) {
    mat.opacity = 1; mat.transparent = false; mat.depthWrite = true; mat.depthTest = true;
    mat.alphaTest = 0.25; mat.side = THREE.DoubleSide; mat.needsUpdate = true;
    return mat;
  }
  CC.fixHairMaterial = solidHairMaterial;
  function dyeMaterial(mat, color, dye) {
    mat.color.set(color || '#ffffff');
    mat.userData.dye = !!dye;
    mat.userData.hairDye = !!mat.userData.hairMode;
    if (mat.userData.dyePatched) { mat.needsUpdate = true; return; }
    mat.userData.dyePatched = true;
    mat.onBeforeCompile = sh => {
      sh.uniforms.uDye = { get value() { return mat.userData.dye ? (mat.userData.hairMode ? 2 : 1) : 0; } };
      sh.fragmentShader = 'uniform float uDye;\n' + sh.fragmentShader.replace('#include <map_fragment>',
        '#include <map_fragment>\n if (uDye > 0.5) { float l = dot(diffuseColor.rgb / max(diffuse, vec3(0.001)), vec3(0.3, 0.59, 0.11)); if (uDye > 1.5) { vec3 base = max(diffuse, vec3(0.035)); diffuseColor.rgb = base * clamp(0.3 + l * 1.15, 0.25, 1.3) + vec3(0.012) * l; } else diffuseColor.rgb = diffuse * clamp(l * 1.6, 0.0, 1.4); }');
    };
    mat.customProgramCacheKey = () => 'dye2';
    mat.needsUpdate = true;
  }
  CC.dyeMaterial = dyeMaterial;
  const alphaCache = new WeakMap();
  function alphaKind(mesh, tex) {                   // 'cut' (real holes: lace, fishnet), 'none' (opaque or junk alpha)
    const img = tex && tex.image; if (!img || !img.width) return 'none';
    let c = alphaCache.get(img);
    if (!c) {
      const W = 128, H = 128, cv = document.createElement('canvas'); cv.width = W; cv.height = H; const g = cv.getContext('2d');
      try { g.drawImage(img, 0, 0, W, H); c = { d: g.getImageData(0, 0, W, H).data, W, H }; } catch (e) { c = { d: null }; }
      alphaCache.set(img, c);
    }
    if (!c.d) return 'none';
    const uv = mesh.geometry.getAttribute('uv'); if (!uv) return 'none';
    const k = uv.normalized ? (uv.array instanceof Uint16Array ? 1 / 65535 : uv.array instanceof Uint8Array ? 1 / 255 : uv.array instanceof Int16Array ? 1 / 32767 : 1) : 1;
    const tr = tex.matrix && tex.matrixAutoUpdate === false ? tex.matrix : null;
    let lo = 0, n = 0; const step = Math.max(1, Math.floor(uv.count / 600)), v2 = new THREE.Vector2();
    for (let i = 0; i < uv.count; i += step) {
      v2.set(uv.getX(i) * k, uv.getY(i) * k); if (tr) v2.applyMatrix3(tr);
      const x = Math.min(c.W - 1, Math.max(0, Math.floor((v2.x - Math.floor(v2.x)) * c.W))), y = Math.min(c.H - 1, Math.max(0, Math.floor((v2.y - Math.floor(v2.y)) * c.H)));
      if (c.d[(y * c.W + x) * 4 + 3] < 128) lo++; n++;
    }
    const f = n ? lo / n : 0;
    return f > 0.03 && f < 0.8 ? 'cut' : 'none';
  }
  // rest-pose world positions of a skinned mesh (handles quantized attributes)
  function restWorld(o) {
    o.updateMatrixWorld(true); o.skeleton.update();
    const g = o.geometry, p = g.attributes.position, sw = g.attributes.skinWeight, si = g.attributes.skinIndex;
    const kw = sw.normalized ? (sw.array instanceof Uint8Array ? 1 / 255 : 1 / 65535) : 1;
    const kp = p.normalized ? (p.array instanceof Int16Array ? 1 / 32767 : p.array instanceof Uint16Array ? 1 / 65535 : 1) : 1;
    const bm = o.skeleton.boneMatrices, v = new THREE.Vector3(), acc = new THREE.Vector3(), t = new THREE.Vector3(), M = new THREE.Matrix4(), out = new Float32Array(p.count * 3);
    for (let i = 0; i < p.count; i++) {
      v.set(p.getX(i) * kp, p.getY(i) * kp, p.getZ(i) * kp).applyMatrix4(o.bindMatrix); acc.set(0, 0, 0);
      for (const f of ['getX', 'getY', 'getZ', 'getW']) { const w = sw[f](i) * kw; if (!w) continue; M.fromArray(bm, si[f](i) * 16); acc.add(t.copy(v).applyMatrix4(M).multiplyScalar(w)); }
      acc.applyMatrix4(o.bindMatrixInverse).applyMatrix4(o.matrixWorld); out[i * 3] = acc.x; out[i * 3 + 1] = acc.y; out[i * 3 + 2] = acc.z;
    }
    return out;
  }
  function tuckHairUnderHat(scene) {
    const hats = [], hairs = [];
    scene.traverse(o => { if (!o.isSkinnedMesh || !o.userData.ccItem) return; const inf = CC.catalog.items[o.userData.ccItem]; if (!inf) return; if (inf.slot === 'hat') hats.push(o); if (inf.slot === 'hair') hairs.push(o); });
    if (!hats.length || !hairs.length) return;
    scene.updateMatrixWorld(true);
    for (const hat of hats) {
      const P = restWorld(hat); let x0 = 1e9, x1 = -1e9, y0 = 1e9, y1 = -1e9, z0 = 1e9, z1 = -1e9;
      for (let i = 0; i < P.length; i += 3) { x0 = Math.min(x0, P[i]); x1 = Math.max(x1, P[i]); y0 = Math.min(y0, P[i + 1]); y1 = Math.max(y1, P[i + 1]); z0 = Math.min(z0, P[i + 2]); z1 = Math.max(z1, P[i + 2]); }
      const cx = (x0 + x1) / 2, cz = (z0 + z1) / 2, rx = (x1 - x0) / 2 * 0.97, rz = (z1 - z0) / 2 * 0.97, brim = y0 + Math.min(0.025, (y1 - y0) * 0.2);
      for (const hair of hairs) {
        if (!hair.geometry.index) continue; const H = restWorld(hair); hair.geometry = hair.geometry.clone(); const g = hair.geometry;
        if (!g.userData.fullIndex) g.userData.fullIndex = g.index.array.slice();
        const inside = i => { const dx = (H[i * 3] - cx) / rx, dz = (H[i * 3 + 2] - cz) / rz; return H[i * 3 + 1] > brim && dx * dx + dz * dz < 1; };
        const src = g.index.array, keep = [];
        for (let i = 0; i < src.length; i += 3) { const a = src[i], b = src[i + 1], c = src[i + 2]; if (inside(a) && inside(b) && inside(c)) continue; keep.push(a, b, c); }
        g.setIndex(new THREE.BufferAttribute(new Uint32Array(keep), 1));
      }
    }
  }
  function parseRanges(r) { const s = new Set(); (r || []).forEach(([a, b]) => { for (let i = a; i <= b; i++) s.add(i); }); return s; }
  function hideBodyFaces(body, deleted) {
    const g = body.geometry, bi = g.getAttribute('_baseidx') || g.getAttribute('_BASEIDX');
    if (!g.userData.fullIndex) g.userData.fullIndex = g.index.array.slice();
    const full = g.userData.fullIndex;
    if (!bi || !deleted.size) { g.setIndex(new THREE.BufferAttribute(full.slice(), 1)); return; }
    const out = [];
    for (let i = 0; i < full.length; i += 3) {
      const a = full[i], b = full[i + 1], c = full[i + 2];
      if (deleted.has(Math.round(bi.getX(a))) || deleted.has(Math.round(bi.getX(b))) || deleted.has(Math.round(bi.getX(c)))) continue;
      out.push(a, b, c);
    }
    g.setIndex(new THREE.BufferAttribute(full.length > 65535 * 3 ? new Uint32Array(out) : new Uint32Array(out), 1));
  }
  // Body shapes are blended on the CPU into each character's own copy of the geometry. three r128's GPU morphing
  // (8 active targets, cached per geometry) throws vertices across the screen when several sliders combine.
  const TWIN = { thin: 'heavy', bustSmall: 'bust', soft: 'muscular' };
  function denorm(attr) {                                         // works for plain, interleaved and quantized (normalized) attributes
    const a = attr.array, n = attr.count, out = new Float32Array(n * 3);
    let k = 1;
    if (attr.normalized) k = a instanceof Int16Array ? 1 / 32767 : a instanceof Uint16Array ? 1 / 65535 : a instanceof Int8Array ? 1 / 127 : a instanceof Uint8Array ? 1 / 255 : 1;
    const nz = attr.normalized && (a instanceof Int16Array || a instanceof Int8Array);
    for (let i = 0; i < n; i++) {
      let x = attr.getX(i) * k, y = attr.getY(i) * k, z = attr.getZ(i) * k;
      if (nz) { x = Math.max(-1, x); y = Math.max(-1, y); z = Math.max(-1, z); }
      out[i * 3] = x; out[i * 3 + 1] = y; out[i * 3 + 2] = z;
    }
    return out;
  }
  function bakeable(o) {
    if (MD.has(o)) return MD.get(o);
    const g = o.geometry, ma = g.morphAttributes && g.morphAttributes.position; if (!ma || !ma.length || !o.morphTargetDictionary) return null;
    const ng = g.clone(); const pos = g.getAttribute('position');
    const base = denorm(pos); const isz = pos.itemSize;
    const deltas = {}; for (const k in o.morphTargetDictionary) deltas[k] = denorm(ma[o.morphTargetDictionary[k]]);
    const rel = g.morphTargetsRelative !== false;
    if (!rel) for (const k in deltas) { const d = deltas[k]; for (let i = 0; i < d.length; i++) d[i] -= base[i]; }
    ng.morphAttributes = {}; ng.setAttribute('position', new THREE.BufferAttribute(base.slice(), 3));
    o.geometry = ng; o.morphTargetInfluences = undefined; o.morphTargetDictionary = undefined;
    [].concat(o.material).forEach(m => { if (m.morphTargets) { m.morphTargets = false; m.morphNormals = false; m.needsUpdate = true; } });
    MD.set(o, { base, deltas }); return MD.get(o);
  }
  function setMorphs(root, body) {
    body = body || {};
    root.traverse(o => {
      if (!o.isMesh) return;
      const M = bakeable(o); if (!M) return;
      const out = o.geometry.getAttribute('position'), arr = out.array; arr.set(M.base);
      for (const k in M.deltas) {
        let w = Math.max(0, Math.min(1.5, body[k] || 0));
        for (const t in TWIN) if (TWIN[t] === k && !M.deltas[t]) w -= Math.max(0, Math.min(1.5, body[t] || 0));   // a missing twin is faked with a negative weight
        if (!w) continue; const d = M.deltas[k];
        for (let i = 0; i < arr.length; i++) arr[i] += d[i] * w;
      }
      out.needsUpdate = true; o.geometry.computeBoundingSphere();
    });
  }
  // An ellipsoid around the moving torso keeps elbows, forearms and hands outside it.
  function armClearanceTarget(x,y,z,rx,ry,rz,side) {
    const ring=1-Math.pow(Math.abs(y)/ry,6); if(ring<=0)return null;
    const q=x*x/(rx*rx)+z*z/(rz*rz);if(q>=ring)return null;
    if(q<1e-10)return [side*rx*Math.sqrt(ring),y,0];
    const k=Math.sqrt(ring/q);return [x*k,y,z*k];
  }
  CC.armClearanceTarget=armClearanceTarget;
  const ARM_CLEARANCE_CACHE=new WeakMap();
  CC.correctArmClearance=function(root){
    let cache=ARM_CLEARANCE_CACHE.get(root);
    if(cache===null)return;
    if(!cache){
      const bones={};root.traverse(o=>{if(o.isBone)bones[o.name.replace(/^mixamorig[:_]?/i,'').toLowerCase()]=o;});
      const arms=[['leftarm','leftforearm','lefthand'],['rightarm','rightforearm','righthand']].map(names=>names.map(n=>bones[n]));
      bones.spine2=bones.spine2||bones.spine1||bones.chest;
      if(!bones.hips||!bones.spine2||arms.some(a=>a.some(b=>!b))){ARM_CLEARANCE_CACHE.set(root,null);return;}
      cache={bones,arms,v:Array.from({length:13},()=>new THREE.Vector3()),q:Array.from({length:4},()=>new THREE.Quaternion())};ARM_CLEARANCE_CACHE.set(root,cache);
    }
    const {bones,arms,v,q}=cache;
    root.updateMatrixWorld(true);
    const hips=bones.hips.getWorldPosition(v[0]),chest=bones.spine2.getWorldPosition(v[1]);
    const axis=v[2].subVectors(chest,hips),length=axis.length();if(length<1e-5)return;axis.normalize();
    const left=arms[0][0].getWorldPosition(v[3]),right=arms[1][0].getWorldPosition(v[4]);
    const across=v[5].subVectors(right,left),width=across.length();if(width<1e-5)return;across.normalize();
    const front=v[6].crossVectors(across,axis).normalize(),center=v[7].addVectors(hips,chest).multiplyScalar(.5);
    const shape=root.userData.armBody||{},bulk=Math.max(0,shape.heavy||0)+Math.max(0,shape.soft||0)*.4;
    const rx=width*(.52+bulk*.18+Math.max(0,shape.hips||0)*.22),ry=length*1.12,rz=width*(.5+bulk*.18+Math.max(shape.bust||0,shape.belly||0)*.2);
    for(const chain of arms)for(let j=0;j<2;j++){
      const bone=chain[j],end=chain[j+1],origin=bone.getWorldPosition(v[8]),tip=end.getWorldPosition(v[9]);
      const side=v[10].subVectors(origin,center).dot(across)<0?-1:1;
      for(const t of [1,.5]){
        const probe=v[10].copy(origin).lerp(tip,t).sub(center);
        const target=armClearanceTarget(probe.dot(across),probe.dot(axis),probe.dot(front),rx,ry,rz,side);if(!target)continue;
        const delta=v[11].copy(across).multiplyScalar(target[0]).addScaledVector(axis,target[1]).addScaledVector(front,target[2]).sub(probe).multiplyScalar(1/t);
        const from=v[10].subVectors(tip,origin).normalize(),to=v[12].subVectors(tip,origin).add(delta).normalize();
        q[0].setFromUnitVectors(from,to);const angle=2*Math.acos(Math.min(1,Math.abs(q[0].w)));if(angle>.4)q[0].slerp(q[3].identity(),1-.4/angle);
        bone.getWorldQuaternion(q[1]);bone.parent.getWorldQuaternion(q[2]).invert();
        bone.quaternion.copy(q[2].multiply(q[0]).multiply(q[1]));bone.updateMatrixWorld(true);end.getWorldPosition(tip);
      }
    }
  };

  function addUniformTrim(root,recipe) {
    if(recipe.outfitPreset!=='ss-black')return;
    const bones={};root.traverse(o=>{if(o.isBone)bones[o.name.replace(/^mixamorig[:_]?/i,'').toLowerCase()]=o;});
    const hips=bones.hips,chest=bones.spine2||bones.spine1,head=bones.head;if(!hips||!chest||!head)return;
    root.updateMatrixWorld(true);
    const hp=hips.getWorldPosition(new THREE.Vector3()),cp=chest.getWorldPosition(new THREE.Vector3()),hd=head.getWorldPosition(new THREE.Vector3());
    const black=new THREE.MeshStandardMaterial({color:0x101114,roughness:.75}),leather=new THREE.MeshStandardMaterial({color:0x08090b,roughness:.32}),silver=new THREE.MeshStandardMaterial({color:0xaab0b8,metalness:.75,roughness:.35});
    function piece(parent,geometry,material,position,rotation){const mesh=new THREE.Mesh(geometry,material);mesh.position.copy(position);if(rotation)mesh.rotation.set(...rotation);mesh.castShadow=true;root.add(mesh);root.updateMatrixWorld(true);parent.attach(mesh);mesh.userData.uniformTrim=true;return mesh;}
    const front=hp.z+.18, top=cp.y+.045,bottom=hp.y+.04;
    for(let i=0;i<6;i++)piece(chest,new THREE.SphereGeometry(.009,8,6),silver,new THREE.Vector3(hp.x,top-(top-bottom)*i/5,front));
    piece(hips,new THREE.BoxGeometry(.41,.047,.025),leather,new THREE.Vector3(hp.x,hp.y+.025,front));
    piece(hips,new THREE.BoxGeometry(.045,.035,.012),silver,new THREE.Vector3(hp.x,hp.y+.025,front+.02));
    const band=piece(head,new THREE.CylinderGeometry(.12,.118,.04,24),leather,new THREE.Vector3(hd.x,hd.y+.12,hd.z));band.scale.z*=.9;
    const crown=piece(head,new THREE.CylinderGeometry(.14,.12,.06,24),black,new THREE.Vector3(hd.x,hd.y+.17,hd.z));crown.scale.z*=.88;
    piece(head,new THREE.CircleGeometry(.14,24,0,Math.PI),leather,new THREE.Vector3(hd.x,hd.y+.108,hd.z+.055),[-Math.PI/2,0,0]);
  }

  CC.outfitPresets = {
    'ss-black': {
      name: 'Black SS officer uniform',
      description: 'Historical costume: black tunic and trousers, riding boots, belt, silver buttons and visor cap.',
      items: {
        m: ['elvs_emt_uniform_jacket_male','elvs_emt_uniform_pants_male','punkduck_riding_boots','mindfront_patrol_cap'],
        f: ['elvs_emt_uniform_jacket_female','elvs_emt_uniform_pants_female','punkduck_riding_boots','mindfront_patrol_cap']
      }
    }
  };
  CC.applyOutfitPreset = function(recipe, id, catalog) {
    const preset=CC.outfitPresets[id]; if(!preset)throw new Error('Unknown outfit preset');
    const ids=preset.items[recipe.sex];if(!ids)throw new Error('Outfit unavailable for this body');
    for(const itemId of ids)if(!catalog.items[itemId]||!catalog.items[itemId].sexes.includes(recipe.sex))throw new Error('Missing outfit item: '+itemId);
    const result=JSON.parse(JSON.stringify(recipe));
    const replaced=new Set(['top','bottom','full','shoes','hat','underTop','underBottom','underFull']);
    result.items=(result.items||[]).filter(item=>catalog.items[item.id]&&!replaced.has(catalog.items[item.id].slot));
    result.items.push(...ids.map(itemId=>({id:itemId,color:itemId.includes('boots')?'#040506':'#050607',dye:true})));
    result.outfitPreset=id;result.hideHair=false;return result;
  };

  CC.applyBody = function(root,body){root.userData.armBody={...body};setMorphs(root,body);};
  // ---------- MakeHuman poses (converted to world-space deltas for the Mixamo rig) ----------
  CC.poses = null;
  const PD = new WeakMap(), MD = new WeakMap();            // pose / morph data live outside userData: three's clone() JSON-copies userData
  CC.loadPoses = function () { if (!CC._poses) CC._poses = fetch(CC.base + 'poses.json').then(r => r.json()).then(j => (CC.poses = j)).catch(() => (CC.poses = {})); return CC._poses; };
  const boneKey = n => n.replace(/^mixamorig[:_]?/i, '');
  CC.poseBones = root => { const d = PD.get(root); return d && d.by; };
  CC.hasPoseRest = root => !!(PD.get(root));
  CC.capturePoseRest = function (root) {           // remember the file's rest pose (call before anything animates the bones)
    const rest = new Map(); root.traverse(o => { if (o.isBone) rest.set(o, { q: o.quaternion.clone(), p: o.position.clone() }); });
    PD.set(root, { rest }); return rest;
  };
  const _pq = new THREE.Quaternion(), _pq2 = new THREE.Quaternion(), _sq = new THREE.Quaternion(), _sqi = new THREE.Quaternion(), _pv = new THREE.Vector3(), _pv2 = new THREE.Vector3(), _po = new THREE.Vector3();
  // pose: name or pose object; opt.w blend weight (0..1), opt.keepHips: don't move the pelvis; opt.reset: start from rest (default true)
  CC.applyPose = function (root, pose, opt = {}) {
    if (typeof pose === 'string') pose = CC.poses && CC.poses[pose];
    const pd0 = PD.get(root); const rest = (pd0 && pd0.rest) || CC.capturePoseRest(root); if (!pose) return false; const pd = PD.get(root);
    if (!pd.order) {
      const bones = [...rest.keys()], depth = b => { let d = 0; for (let p = b.parent; p && p.isBone; p = p.parent) d++; return d; };
      pd.order = bones.sort((a, b) => depth(a) - depth(b));
      pd.by = new Map(bones.map(b => [boneKey(b.name), b]));
    }
    const order = pd.order, w = opt.w == null ? 1 : opt.w;
    const pc = pd.cache;                       // local rotations don't depend on where the character faces: reuse them
    if (pc && pc.pose === pose && w >= 1 && !opt.keepHips && opt.reset !== false && pc.scale === root.matrixWorld.getMaxScaleOnAxis().toFixed(4)) {
      for (const [b, r] of rest) { b.quaternion.copy(r.q); b.position.copy(r.p); }
      for (const [b, q, p] of pc.set) { b.quaternion.copy(q); if (p) b.position.copy(p); }
      return true;
    }
    if (opt.reset !== false) for (const [b, r] of rest) { b.quaternion.copy(r.q); b.position.copy(r.p); }
    root.updateMatrixWorld(true);
    // rest world rotations, measured before anything turns
    const rw = new Map(); for (const b of order) rw.set(b, b.getWorldQuaternion(new THREE.Quaternion()));
    root.getWorldQuaternion(_sq); _sqi.copy(_sq).invert();
    const hips = pd.by.get('Hips'); let hipsW0 = null; if (hips) hipsW0 = hips.getWorldPosition(new THREE.Vector3());
    for (const b of order) {
      const d = pose.q[boneKey(b.name)]; if (!d) continue;
      _pq.set(d[0], d[1], d[2], d[3]); _pq.premultiply(_sq).multiply(_sqi);           // delta, turned into the character's frame
      const tgt = _pq.multiply(rw.get(b));
      b.parent.getWorldQuaternion(_pq2).invert();
      const loc = _pq2.multiply(tgt);
      if (w >= 1) b.quaternion.copy(loc); else b.quaternion.slerp(loc, w);
      b.updateMatrixWorld(true);
    }
    if (hips && pose.off && !opt.keepHips) {
      root.matrixWorld.decompose(_po, _pq2, _pv2);
      _pv.set(pose.off[0], pose.off[1], pose.off[2]).multiply(_pv2).applyQuaternion(_pq2).multiplyScalar(w);
      const tgtW = hipsW0.clone().add(_pv);
      hips.position.copy(hips.parent.worldToLocal(tgtW)); hips.updateMatrixWorld(true);
    }
    if (w >= 1 && !opt.keepHips && opt.reset !== false) {
      const set = []; for (const b of order) if (pose.q[boneKey(b.name)] || b === hips) set.push([b, b.quaternion.clone(), b === hips ? b.position.clone() : null]);
      pd.cache = { pose, set, scale: root.matrixWorld.getMaxScaleOnAxis().toFixed(4) };
    }
    return true;
  };
  function itemInfo(id) { return CC.catalog && CC.catalog.items[id]; }
  // Build a full character group. Returns { scene, rig:{skeleton, body}, recipe }
  CC.build = async function (recipe, opt = {}) {
    await CC.loadCatalog();
    const sex = recipe.sex === 'm' ? 'm' : 'f';
    const baseG = await CC.load('base_' + sex + (CC.catalog.baseExt || '.glb'));
    const scene = THREE.SkeletonUtils.clone(baseG.scene);
    scene.name = recipe.name || 'custom';
    let body = null, skel = null; const bones = {};
    scene.traverse(o => { if (o.isBone) bones[o.name] = o; if (o.isSkinnedMesh && /body/i.test(o.name)) { body = o; } });
    if (!body) scene.traverse(o => { if (!body && o.isSkinnedMesh && o.geometry.attributes.position.count > 10000) body = o; });
    skel = body.skeleton;
    body.geometry = body.geometry.clone(); body.geometry.userData = {};
    // skin
    const cat = CC.catalog, skinInfo = cat.skins[(recipe.skin && recipe.skin.tex) || cat.defaults.skin[sex]] || null;
    const sm = new THREE.MeshStandardMaterial({ skinning: true, morphTargets: true, roughness: 0.62, metalness: 0, color: new THREE.Color((recipe.skin && recipe.skin.tone) || '#ffffff') });
    if (skinInfo) sm.map = CC.tex(skinInfo.tex);
    sm.name = 'skin'; sm.transparent = false; sm.depthWrite = true; body.material = sm; body.userData.ccBody = true;
    // eyes
    scene.traverse(o => {
      if (!o.isMesh || o === body) return;
      if (/low-poly|eye(?!brow|lash)/i.test(o.name) && recipe.eyes && cat.eyes[recipe.eyes]) {
        o.material = o.material.clone(); o.material.map = CC.tex(cat.eyes[recipe.eyes].tex); o.material.needsUpdate = true;
      }
      if (/eyebrow/i.test(o.name)) o.visible = !(recipe.items || []).some(it => (itemInfo(it.id) || {}).slot === 'brows');
      if (/eyebrow|eyelash/i.test(o.name) && o.material) { o.material = o.material.clone(); o.material.color.set((recipe.hairColor) || '#2a1d14'); }
    });
    // garments
    const deleted = new Set();
    const items = (recipe.items || []).filter(it => { const inf = itemInfo(it.id); return inf && inf.sexes.includes(sex) && !(recipe.hideHair && inf.slot === 'hair'); });
    const loaded = await Promise.all(items.map(it => CC.loadItem(it.id, sex, opt.lite ? CC.liteBase : undefined).then(g => [it, g]).catch(e => (console.warn('cc item', it.id, e), null))));
    for (const pair of loaded) {
      if (!pair) continue;
      const [it, g] = pair, inf = itemInfo(it.id);
      parseRanges(inf.del).forEach(i => deleted.add(i)); parseRanges((inf.cov || {})[sex]).forEach(i => deleted.add(i));
      const meshes = []; g.scene.traverse(o => { if (o.isSkinnedMesh) meshes.push(o); });
      for (const src of meshes) {
        const m = src.clone();
        // bones the body doesn't have (MakeHuman's neutral_bone on hair/helmets) ride on the head, using the head's own bind inverse
        const srcNames = src.skeleton.bones.map(b => b.name), headIdx = srcNames.findIndex(n => /Head$/.test(n) && !/Top/.test(n)), hipIdx = srcNames.findIndex(n => /Hips$/.test(n));
        const sub = i => { const b = src.skeleton.bones[i]; if (bones[b.name]) return i; return ['hair', 'hat', 'brows', 'beard', 'acc'].includes(inf.slot) && headIdx >= 0 ? headIdx : (hipIdx >= 0 ? hipIdx : 0); };
        const sk = new THREE.Skeleton(src.skeleton.bones.map((b, i) => bones[src.skeleton.bones[sub(i)].name] || skel.bones[0]), src.skeleton.boneInverses.map((x, i) => src.skeleton.boneInverses[sub(i)].clone()));
        m.material = Array.isArray(src.material) ? src.material.map(x => x.clone()) : src.material.clone();
        const mats = Array.isArray(m.material) ? m.material : [m.material];
        mats.forEach(mt => {
          const hairLike = inf.slot === 'hair' || inf.slot === 'beard' || inf.slot === 'brows';
          if (hairLike) { mt.userData.hairMode = true; solidHairMaterial(mt); mt.roughness = 0.5; mt.metalness = 0; dyeMaterial(mt, recipe.hairColor || it.color || '#ffffff', !!(recipe.hairColor || it.dye)); }
          else { mt.side = THREE.DoubleSide; mt.shadowSide = THREE.FrontSide; mt.alphaTest = mt.map && alphaKind(src, mt.map) === 'cut' ? 0.5 : 0; mt.transparent = false; mt.depthWrite = true; mt.opacity = 1; dyeMaterial(mt, it.color || '#ffffff', !!it.dye); }
          { const PRI = { underTop: 1, underBottom: 1, underFull: 1, legwear: 2, shoes: 3, bottom: 4, top: 5, full: 5, acc: 6, beard: 7, brows: 7, hair: 8, hat: 9 }[inf.slot] || 5; mt.polygonOffset = true; mt.polygonOffsetFactor = -0.5 - PRI * 0.5; mt.polygonOffsetUnits = -2 - PRI * 4; }
        });
        if(recipe.outfitPreset==='ss-black'&&CC.outfitPresets['ss-black'].items[sex].includes(it.id))for(const material of mats){
          material.map=null;material.normalMap=null;material.emissiveMap=null;material.userData.dye=false;
          material.color.set(it.color||'#101216');material.emissive&&material.emissive.setHex(0);material.roughness=inf.slot==='shoes'?.35:.8;material.needsUpdate=true;
        }
        m.userData.ccItem = it.id; m.frustumCulled = false;
        const parentName = src.parent && src.parent.name;
        let parent = null; scene.traverse(o => { if (!parent && parentName && o.name === parentName && !o.isBone) parent = o; });
        (parent || body.parent || scene).add(m);
        m.bind(sk, src.bindMatrix.clone());
        // MakeHuman garments often have faces wound the wrong way: a back-face twin fills those holes,
        // pushed slightly behind so the real front faces always win where both exist
        if (false) {
          const bk = m.clone();
          bk.material = mats.map(mt => { const b = mt.clone(); b.side = THREE.BackSide; b.polygonOffset = true; b.polygonOffsetFactor = 2; b.polygonOffsetUnits = 2; b.userData = Object.assign({}, mt.userData, { dyePatched: false }); return b; });
          if (!Array.isArray(m.material)) bk.material = bk.material[0];
          [].concat(bk.material).forEach((b, i) => dyeMaterial(b, mats[i].color.getStyle ? '#' + mats[i].color.getHexString() : '#ffffff', !!mats[i].userData.dye));
          bk.userData.ccItem = it.id; bk.userData.ccBack = true; bk.frustumCulled = false;
          (parent || body.parent || scene).add(bk); bk.bind(sk, src.bindMatrix.clone());
        }
      }
    }
    hideBodyFaces(body, deleted);
    tuckHairUnderHat(scene);
    setMorphs(scene, recipe.body || {});
    const h = recipe.height || 1; scene.scale.setScalar(h);
    scene.traverse(o => { if (o.isMesh) { o.castShadow = true; o.frustumCulled = false; } });
    scene.userData.ccRecipe = JSON.parse(JSON.stringify(recipe));
    CC.capturePoseRest(scene);
    addUniformTrim(scene,recipe);
    scene.userData.armBody={...(recipe.body||{})};
    return { scene, body, skeleton: skel, recipe };
  };
})();
