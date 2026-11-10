/* Scallywag Nights – Character Creator screen (L). Uses CC core + the MakeHuman library in cc/. */
(function () {
  const CC = window.CC;
  const STORE = 'scally_cc_chars_v1';
  const SLOT_TABS = [['top', 'Tops'], ['bottom', 'Bottoms'], ['full', 'Suits & Dresses'], ['under', 'Underwear & Swim'], ['legwear', 'Socks & Hosiery'], ['shoes', 'Shoes'], ['hat', 'Hats'], ['acc', 'Accessories']];
  const UNDER = ['underTop', 'underBottom', 'underFull'];
  const MORPH_LABEL = { heavy: 'Weight +', thin: 'Weight −', muscular: 'Muscle', soft: 'Softness', older: 'Age', hips: 'Hips & glutes', belly: 'Belly', shoulders: 'Shoulders', faceFull: 'Face fullness', bust: 'Bust +', bustSmall: 'Bust −' };
  const MORPHS = { f: ['heavy', 'thin', 'muscular', 'soft', 'older', 'hips', 'belly', 'shoulders', 'faceFull', 'bust', 'bustSmall'], m: ['heavy', 'thin', 'muscular', 'soft', 'older', 'hips', 'belly', 'shoulders', 'faceFull'] };
  const HAIR_SW = ['#0d0b0a', '#2a1d14', '#4a3020', '#6e4a2a', '#8f6a3e', '#c8a060', '#e6cf96', '#9a3418', '#c8551e', '#b8b8b8', '#f2f2f2', '#d946ff', '#2de2ff', '#ff3d7f'];
  const TONES = ['#ffffff', '#f6e3d3', '#ecc9ad', '#d9a982', '#c08a64', '#9c6a48', '#7a4e33', '#5a3822', '#3e2617'];
  let cat = null, presets = {}, cur = null, built = null, rebuildT = 0, tab = 'body', slotTab = 'top', listTab = 'mine', q = '', busy = 0;
  const $ = (s, r = el) => r.querySelector(s);
  const esc = s => String(s == null ? '' : s).replace(/[&<>"]/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c]));
  function loadMine() { try { return JSON.parse(localStorage.getItem(STORE) || '{}') || {}; } catch (e) { return MINE_MEM; } }
  let MINE_MEM = {};
  function saveMine(m) { MINE_MEM = m; try { localStorage.setItem(STORE, JSON.stringify(m)); } catch (e) { } }
  const css = `
#cc{position:fixed;inset:0;z-index:40;display:grid;grid-template-columns:260px 1fr 360px;grid-template-rows:56px 1fr 62px;background:radial-gradient(120% 90% at 50% 20%,#1d1230 0%,#0a0b12 60%,#05060a 100%);color:var(--fg,#e8ebf2);font:500 13px/1.35 Rajdhani,system-ui,sans-serif}
#cc[hidden]{display:none}
#cc header{grid-column:1/4;display:flex;align-items:center;gap:14px;padding:0 18px;border-bottom:1px solid var(--line,rgba(255,255,255,.13));background:rgba(5,6,10,.6)}
#cc header h1{margin:0;font:700 24px/1 var(--display,'Barlow Condensed');letter-spacing:.06em;text-transform:uppercase}
#cc header h1 b{color:var(--accent,#d946ff)}
#cc header .ccsp{flex:1}
#cc .ccbtn{appearance:none;border:1px solid var(--line,rgba(255,255,255,.18));background:rgba(255,255,255,.04);color:inherit;font:600 13px Rajdhani,sans-serif;letter-spacing:.04em;padding:7px 12px;border-radius:8px;cursor:pointer;text-transform:uppercase}
#cc .ccbtn:hover{border-color:var(--accent,#d946ff);background:rgba(217,70,255,.12)}
#cc .ccbtn.ccpri{background:var(--accent,#d946ff);color:#1a0522;border-color:transparent}
#cc .ccbtn.ccpri:hover{filter:brightness(1.1)}
#cc .ccbtn:disabled{opacity:.4;cursor:default}
#cc aside{overflow:hidden;display:flex;flex-direction:column;background:rgba(10,11,18,.72);border-right:1px solid var(--line,rgba(255,255,255,.13))}
#cc aside.r{border-right:0;border-left:1px solid var(--line,rgba(255,255,255,.13))}
#cc .cctabs{display:flex;gap:2px;padding:8px 8px 0;flex-wrap:wrap}
#cc .cctabs button{flex:1;appearance:none;border:0;border-bottom:2px solid transparent;background:none;color:var(--muted,#8b94a8);font:700 13px Rajdhani,sans-serif;text-transform:uppercase;letter-spacing:.05em;padding:8px 4px;cursor:pointer;white-space:nowrap}
#cc .cctabs button.on{color:#fff;border-color:var(--accent,#d946ff)}
#cc .ccsub{display:flex;gap:4px;flex-wrap:wrap;padding:8px}
#cc .ccsub button{appearance:none;border:1px solid var(--line,rgba(255,255,255,.13));background:none;color:var(--muted,#8b94a8);border-radius:20px;padding:4px 10px;font:600 12px Rajdhani,sans-serif;cursor:pointer}
#cc .ccsub button.on{color:#fff;border-color:var(--accent,#d946ff);background:rgba(217,70,255,.15)}
#cc .ccscroll{flex:1;overflow:auto;padding:8px 10px 16px;scrollbar-width:thin}
#cc input[type=search],#cc input[type=text]{width:100%;box-sizing:border-box;background:rgba(255,255,255,.05);border:1px solid var(--line,rgba(255,255,255,.13));color:#fff;border-radius:8px;padding:7px 10px;font:500 13px Rajdhani,sans-serif}
#cc .ccwho{display:flex;align-items:center;gap:10px;padding:7px 8px;border-radius:8px;cursor:pointer}
#cc .ccwho:hover{background:rgba(255,255,255,.05)}
#cc .ccwho.on{background:rgba(217,70,255,.16)}
#cc .ccwho .ccav{width:30px;height:30px;border-radius:50%;flex:none;display:grid;place-items:center;font:700 13px var(--display);background:#222533;color:var(--accent,#d946ff)}
#cc .ccwho small{display:block;color:var(--muted,#8b94a8);font-size:11px}
#cc .ccstage{position:relative;overflow:hidden}
#cc .ccstage canvas{display:block;width:100%;height:100%;cursor:grab}
#cc .ccstage .ccnm{position:absolute;left:50%;top:14px;transform:translateX(-50%);width:min(320px,70%)}
#cc .ccstage .ccnm input{text-align:center;font:700 20px var(--display);letter-spacing:.04em;background:rgba(5,6,10,.55)}
#cc .ccstage .cchint{position:absolute;left:0;right:0;bottom:10px;text-align:center;color:var(--muted,#8b94a8);font-size:12px;pointer-events:none}
#cc .ccstage .ccload{position:absolute;right:14px;top:16px;font:600 12px var(--mono);color:var(--accent,#d946ff)}
#cc .ccrow{margin:10px 0}
#cc .ccrow label{display:flex;justify-content:space-between;color:var(--muted,#8b94a8);font-size:12px;text-transform:uppercase;letter-spacing:.05em;margin-bottom:4px}
#cc .ccrow label b{color:#fff;font-weight:600}
#cc input[type=range]{width:100%;accent-color:var(--accent,#d946ff)}
#cc .ccseg{display:flex;gap:6px}
#cc .ccseg .ccbtn{flex:1}
#cc .ccseg .ccbtn.on{background:rgba(217,70,255,.25);border-color:var(--accent,#d946ff)}
#cc .ccsw{display:flex;flex-wrap:wrap;gap:6px}
#cc .ccsw i{width:24px;height:24px;border-radius:50%;cursor:pointer;border:2px solid rgba(255,255,255,.15)}
#cc .ccsw i.on{border-color:#fff;box-shadow:0 0 0 2px var(--accent,#d946ff)}
#cc .ccgrid{display:grid;grid-template-columns:repeat(auto-fill,minmax(96px,1fr));gap:8px}
#cc .cccard{position:relative;border:1px solid var(--line,rgba(255,255,255,.13));border-radius:10px;overflow:hidden;cursor:pointer;background:#141622}
#cc .cccard img,#cc .cccard .ccth{display:block;width:100%;aspect-ratio:1;object-fit:cover;background-color:#1b1e2b;background-repeat:no-repeat}
#cc .cccard .ccph{width:100%;aspect-ratio:1;display:grid;place-items:center;color:#3a3f55;font:700 26px var(--display)}
#cc .cccard span{display:block;padding:4px 6px;font-size:11px;line-height:1.2;height:28px;overflow:hidden}
#cc .cccard.on{border-color:var(--accent,#d946ff);box-shadow:0 0 0 1px var(--accent,#d946ff) inset}
#cc .cccard.on:after{content:'✓';position:absolute;top:4px;right:6px;background:var(--accent,#d946ff);color:#1a0522;border-radius:50%;width:18px;height:18px;display:grid;place-items:center;font-weight:800;font-size:12px}
#cc .ccworn{display:flex;align-items:center;gap:8px;padding:6px;border:1px solid var(--line,rgba(255,255,255,.13));border-radius:8px;margin-bottom:6px}
#cc .ccworn img,#cc .ccworn .ccth{width:34px;height:34px;border-radius:6px;object-fit:cover;flex:none;background-repeat:no-repeat}
#cc .ccworn .cct{flex:1;min-width:0}
#cc .ccworn .cct div{white-space:nowrap;overflow:hidden;text-overflow:ellipsis}
#cc .ccworn .cct small{color:var(--muted,#8b94a8)}
#cc .ccworn input[type=color]{width:30px;height:26px;border:0;background:none;padding:0;cursor:pointer}
#cc .ccworn .ccx{appearance:none;border:0;background:none;color:var(--muted,#8b94a8);font-size:16px;cursor:pointer}
#cc .cctog{display:flex;align-items:center;gap:4px;font-size:11px;color:var(--muted,#8b94a8);cursor:pointer;user-select:none}
#cc footer{grid-column:1/4;display:flex;align-items:center;gap:8px;padding:0 16px;border-top:1px solid var(--line,rgba(255,255,255,.13));background:rgba(5,6,10,.7);flex-wrap:wrap}
#cc footer .ccsp{flex:1}
#cc .ccnote{color:var(--muted,#8b94a8);font-size:12px}
#cc .cccredits{position:absolute;inset:60px 40px;background:rgba(8,9,14,.96);border:1px solid var(--line);border-radius:12px;padding:18px;overflow:auto;z-index:3;font:400 12px/1.5 var(--mono)}
#cc .cccredits[hidden]{display:none}
#cc .cctabs{flex-wrap:wrap} @media (max-width:900px){#cc{grid-template-columns:1fr;grid-template-rows:50px 42vh 1fr auto;overflow:auto}#cc aside.l{display:block;max-height:24vh;overflow:auto}#cc header{grid-column:1}#cc footer{grid-column:1;padding:8px}#cc aside.r{border:0}}
`;
  const el = document.createElement('div'); el.id = 'cc'; el.hidden = true;
  el.innerHTML = `<style>${css}</style>
<header><h1>Character <b>Creator</b></h1><span class="ccnote" id="ccCount"></span><div class="ccsp"></div>
 <button class="ccbtn" data-a="new-f">+ New ♀</button><button class="ccbtn" data-a="new-m">+ New ♂</button><button class="ccbtn" data-a="rand">Randomize</button><button class="ccbtn" data-a="close">Close ✕</button></header>
<aside class="l"><div class="cctabs"><button data-lt="mine" class="on">My characters</button><button data-lt="cast">All characters</button><button data-lt="deleted">Deleted</button><button data-lt="groups">Groups</button></div>
 <div style="padding:8px"><input type="search" id="ccWho" placeholder="Search characters"></div><div class="ccscroll" id="ccList"></div></aside>
<div class="ccstage"><canvas id="ccCanvas"></canvas><div class="ccnm"><input type="text" id="ccName" maxlength="32" placeholder="Name"></div><div class="ccload" id="ccLoad"></div><div class="ccnote" id="ccCastNote" hidden style="position:absolute;top:12px;left:12px;right:12px;padding:10px;background:#080a12dd">Body sliders reshape the original model and its existing clothes. Save applies changes throughout the city.</div><div class="cchint">Drag to turn · scroll to zoom · double-click to reset view</div>
 <div class="cccredits" id="ccCredits" hidden></div></div>
<aside class="r"><div class="cctabs" id="ccTabs"><button data-t="body" class="on">Body</button><button data-t="skin">Skin & Eyes</button><button data-t="hair">Hair</button><button data-t="outfit">Outfit</button><button data-t="pose">Pose</button><button data-t="weapons">Weapons</button></div>
 <div id="ccPanel" style="display:flex;flex-direction:column;flex:1;min-height:0"></div></aside>
<footer><button class="ccbtn ccpri" data-a="save">Save</button><button class="ccbtn" data-a="play">Play as</button><button class="ccbtn" data-a="spawn">Spawn on street</button><button class="ccbtn" data-a="deck">Call to Skydeck</button><button class="ccbtn" data-a="cast" id="ccCastBtn" hidden>Update cast member</button><button class="ccbtn" data-a="uncast" id="ccUncastBtn" hidden>Restore original look</button><button class="ccbtn" data-a="restoredeleted" id="ccRestoreDeletedBtn" hidden>Restore character</button><button class="ccbtn" data-a="dup">Duplicate</button><button class="ccbtn" data-a="del">Delete</button>
 <div class="ccsp"></div><span class="ccnote" id="ccMsg"></span><button class="ccbtn" data-a="export">Export</button><button class="ccbtn" data-a="import">Import</button><button class="ccbtn" data-a="credits">Asset credits</button></footer>`;
  document.body.appendChild(el);

  // ---------------- 3D stage ----------------
  const canvas = $('#ccCanvas');
  let R = null, S, C, ctrl = { yaw: 0.0, pitch: 0.04, dist: 4.4, ty: 0.9 }, turntable = true;
  function initStage() {
    if (R) return;
    R = new THREE.WebGLRenderer({ canvas, antialias: true, alpha: false }); R.setClearColor(0x0b0a12, 1); R.setPixelRatio(Math.min(2, devicePixelRatio || 1));
    R.outputEncoding = THREE.sRGBEncoding; R.toneMapping = THREE.ACESFilmicToneMapping; R.toneMappingExposure = 1.1; R.shadowMap.enabled = true; R.shadowMap.type = THREE.PCFSoftShadowMap;
    S = new THREE.Scene(); S.background = new THREE.Color(0x0b0a12); S.fog = new THREE.Fog(0x0b0a12, 6, 14); C = new THREE.PerspectiveCamera(30, 1, 0.05, 50);
    S.add(new THREE.HemisphereLight(0xdfe6ff, 0x34303c, 1.1));
    const key = new THREE.DirectionalLight(0xfff1e2, 1.6); key.position.set(1.6, 3.2, 2.4); key.castShadow = true; key.shadow.mapSize.set(1024, 1024);
    Object.assign(key.shadow.camera, { left: -1.2, right: 1.2, top: 2.2, bottom: -0.2, near: 0.5, far: 8 }); key.shadow.bias = -0.0005; S.add(key);
    const rimA = new THREE.DirectionalLight(0xd946ff, 1.1); rimA.position.set(-2.5, 2, -2); S.add(rimA);
    const rimB = new THREE.DirectionalLight(0x2de2ff, 0.8); rimB.position.set(2.5, 1.4, -2.2); S.add(rimB);
    const fill = new THREE.PointLight(0xffd0b0, 0.35, 6); fill.position.set(-1.2, 1.4, 2); S.add(fill);
    const floor = new THREE.Mesh(new THREE.CircleGeometry(1.1, 64), new THREE.MeshStandardMaterial({ color: 0x050408, roughness: 0.85, metalness: 0 }));
    floor.rotation.x = -Math.PI / 2; floor.receiveShadow = true; S.add(floor);
    const ring = new THREE.Mesh(new THREE.RingGeometry(1.08, 1.12, 96), new THREE.MeshBasicMaterial({ color: 0xd946ff, transparent: true, opacity: 0.7 }));
    ring.rotation.x = -Math.PI / 2; ring.position.y = 0.002; S.add(ring);
    let drag = null;
    canvas.addEventListener('pointerdown', e => { drag = { x: e.clientX, y: e.clientY }; turntable = false; canvas.setPointerCapture(e.pointerId); canvas.style.cursor = 'grabbing'; });
    canvas.addEventListener('pointermove', e => { if (!drag) return; ctrl.yaw -= (e.clientX - drag.x) * 0.008; ctrl.pitch = Math.max(-0.4, Math.min(0.6, ctrl.pitch + (e.clientY - drag.y) * 0.004)); drag = { x: e.clientX, y: e.clientY }; });
    canvas.addEventListener('pointerup', () => { drag = null; canvas.style.cursor = 'grab'; });
    canvas.addEventListener('wheel', e => { e.preventDefault(); ctrl.dist = Math.max(0.8, Math.min(6, ctrl.dist * (1 + Math.sign(e.deltaY) * 0.1))); ctrl.ty = 0.9 + Math.max(0, 4.4 - ctrl.dist) * 0.17; }, { passive: false });
    canvas.addEventListener('dblclick', () => { Object.assign(ctrl, { yaw: 0.0, pitch: 0.04, dist: 4.4, ty: 0.9 }); turntable = true; });
  }
  let raf = 0, lastT = 0;
  function loop(t) {
    raf = requestAnimationFrame(loop); if (el.hidden) return;
    const dt = Math.min(0.05, (t - lastT) / 1000 || 0); lastT = t;
    const w = canvas.clientWidth, h = canvas.clientHeight;
    if (R.domElement.width !== Math.floor(w * R.getPixelRatio()) || R.domElement.height !== Math.floor(h * R.getPixelRatio())) { R.setSize(w, h, false); C.aspect = w / Math.max(1, h); C.updateProjectionMatrix(); }
    if (turntable) ctrl.yaw = Math.sin(t / 1000 * 0.35) * 0.6;
    const ty = Math.min(1.6, ctrl.ty * (cur ? (cur.height || 1) : 1));
    C.position.set(Math.sin(ctrl.yaw) * Math.cos(ctrl.pitch) * ctrl.dist, ty + Math.sin(ctrl.pitch) * ctrl.dist, Math.cos(ctrl.yaw) * Math.cos(ctrl.pitch) * ctrl.dist);
    C.lookAt(0, ty, 0);
    if (built) breathe(built, t / 1000);
    R.render(S, C);
  }
  // relaxed standing pose: drop the A-pose arms to the sides, soften elbows, small idle sway
  function findBone(sc, n) { let b = null; sc.traverse(o => { if (!b && o.isBone && o.name.replace(/[:_]/g, '').toLowerCase() === n.toLowerCase()) b = o; }); return b; }
  const _q = new THREE.Quaternion(), _qp = new THREE.Quaternion(), _qw = new THREE.Quaternion();
  function rotWorld(b, axis, ang) {
    b.parent.updateMatrixWorld(true); b.parent.getWorldQuaternion(_qp); b.getWorldQuaternion(_qw);
    _q.setFromAxisAngle(axis, ang); _qw.premultiply(_q); b.quaternion.copy(_qp.invert().multiply(_qw)); b.updateMatrixWorld(true);
  }
  function relax(sc) {
    const Z = new THREE.Vector3(0, 0, 1), X = new THREE.Vector3(1, 0, 0);
    sc.updateMatrixWorld(true);
    const L = findBone(sc, 'mixamorigLeftArm'), Rr = findBone(sc, 'mixamorigRightArm'), LF = findBone(sc, 'mixamorigLeftForeArm'), RF = findBone(sc, 'mixamorigRightForeArm');
    if (L) rotWorld(L, Z, -0.72); if (Rr) rotWorld(Rr, Z, 0.72);
    if (LF) rotWorld(LF, X, -0.18); if (RF) rotWorld(RF, X, -0.18);
    sc.userData.rest = {}; sc.traverse(o => { if (o.isBone) sc.userData.rest[o.uuid] = o.quaternion.clone(); });
    sc.userData.spine = findBone(sc, 'mixamorigSpine1'); sc.userData.head = findBone(sc, 'mixamorigHead');
  }
  const DEFAULT_POSE = 'callharvey3d_standingnatural';
  let seat = null, importedEditId = null, importedPose = 'standing';
  function posePreview() {
    if (!built) return;
    if(built.imported){if(seat)seat.visible=false;return;}
    const sc = built.scene, name = (cur && cur.pose) || DEFAULT_POSE;
    if (!(CC.poses && CC.applyPose(sc, name))) relax(sc);
    if(CC.correctArmClearance)CC.correctArmClearance(sc);
    sc.updateMatrixWorld(true);
    sc.userData.rest = {}; sc.traverse(o => { if (o.isBone) sc.userData.rest[o.uuid] = o.quaternion.clone(); });
    sc.userData.spine = findBone(sc, 'mixamorigSpine1'); sc.userData.head = findBone(sc, 'mixamorigHead');
    if(window.CC_GAME&&CC_GAME.previewWeapon)CC_GAME.previewWeapon(sc,cur.weapon);
    // chair poses get a simple stool under them
    const P = CC.poses && CC.poses[name], hips = findBone(sc, 'mixamorigHips');
    if (!seat) { seat = new THREE.Mesh(new THREE.CylinderGeometry(0.2, 0.22, 1, 32), new THREE.MeshStandardMaterial({ color: 0x1c1a26, roughness: 0.4, metalness: 0.5 })); seat.castShadow = seat.receiveShadow = true; S.add(seat); }
    seat.visible = false;
    if (P && P.kind === 'sit' && hips) {
      const hp = hips.getWorldPosition(new THREE.Vector3()), top = hp.y - 0.1 * (cur.height || 1);
      if (top > 0.2) { seat.scale.set(1, top, 1); seat.position.set(hp.x, top / 2, hp.z - 0.05); seat.visible = true; }
    }
  }
  function breathe(b, t) {
    const sp = b.scene.userData.spine, hd = b.scene.userData.head, rest = b.scene.userData.rest; if (!sp || !rest) return;
    sp.quaternion.copy(rest[sp.uuid]); sp.rotateX(Math.sin(t * 1.6) * 0.012);
    if (hd) { hd.quaternion.copy(rest[hd.uuid]); hd.rotateY(Math.sin(t * 0.37) * 0.08); }
  }

  // ---------------- recipes ----------------
  const uid = () => 'cc' + Date.now().toString(36) + Math.floor(Math.random() * 1e4).toString(36);
  function blank(sex) {
    const d = cat.defaults;
    return { id: uid(), name: sex === 'f' ? 'New Woman' : 'New Man', sex, height: 1, body: {}, skin: { tex: d.skin[sex], tone: '#ffffff' }, eyes: d.eyes, hairColor: '#2a1d14',
      items: d.outfit[sex].filter(i => cat.items[i]).map(id => ({ id, color: null, dye: false })) };
  }
  function itemsBySlot(r, slots) { return r.items.filter(i => cat.items[i.id] && slots.includes(cat.items[i.id].slot)); }
  // modesty: a character always wears a base layer unless covered
  function finalRecipe(r) {
    cat = cat || CC.catalog;
    const out = JSON.parse(JSON.stringify(r));if(out.fromCast==='dex')out.roleId='rogue';if(out.roleId==='rogue')delete out.group; const sl = out.items.map(i => cat.items[i.id] && cat.items[i.id].slot);
    const top = sl.some(s => ['top', 'full', 'underTop', 'underFull'].includes(s)), bot = sl.some(s => ['bottom', 'full', 'underBottom', 'underFull'].includes(s));
    const u = cat.defaults.under[out.sex] || [];
    if (out.sex === 'f' && !top && u[0] && cat.items[u[0]]) out.items.push({ id: u[0], color: '#1a1a1f', dye: true });
    if (!bot) { const b = u[u.length - 1]; if (b && cat.items[b]) out.items.push({ id: b, color: '#1a1a1f', dye: true }); }
    return out;
  }
  function setLoad(s) { $('#ccLoad').textContent = s || ''; }
  function heightBaseCm(recipe){return ({otgirl2:172,otgirl3:172,ochoking2:172,ochoking3:172,dragon2:172,outlander3:172,outlander4:172})[recipe.fromCast]||(recipe.fromCast==='bully'?210:recipe.fromCast==='cyborg'?205:recipe.sex==='f'?165:178);}
  function heightLabel(recipe) {
    const cm=(recipe.height||1)*heightBaseCm(recipe);
    const inches=Math.round(cm/2.54);
    return Math.floor(inches/12)+' ft '+(inches%12)+' in';
  }
  function releasePreview(model){if(model)model.scene.traverse(o=>{if(o.isMesh&&o.userData.importedBodyGeometry)o.geometry.dispose();});}
  async function rebuild() {
    const my = ++busy; setLoad('Loading…');
    try {
      const original = !!cur.fromCast && importedEditId !== cur.fromCast && !castMap()[cur.fromCast] && window.CC_GAME && CC_GAME.previewBully;
      const importedId=window.CC_GAME&&CC_GAME.importedModelFor?CC_GAME.importedModelFor(cur,cur.fromCast):null;
      if(importedId){cur.importedModelId=importedId;cur.preserveImported=true;}
      const b = importedId ? await CC_GAME.buildImportedBody(importedId,cur) : cur.preserveImported ? await CC_GAME.buildImportedBody(cur.importedModelId||cur.fromCast,cur) : original ? await (cur.fromCast==='bully'?CC_GAME.previewBully(importedPose):cur.fromCast==='cyborg'?CC_GAME.previewPolice(importedPose):cur.fromCast==='artist'?CC_GAME.previewArtist():cur.fromCast==='scallywag'?CC_GAME.previewScallywag():cur.fromCast==='bigbro'?CC_GAME.previewBigBro():['ofmodel','ofmodel2','ofmodel3'].includes(cur.fromCast)?CC_GAME.previewOFModel():CC_GAME.buildImportedBody(cur.fromCast,cur)) : await CC.build(finalRecipe(cur));
      if (my !== busy) { releasePreview(b); return; }
      if (built) { S.remove(built.scene); releasePreview(built); }
      built = b;if(b.imported){ctrl.dist=importedPose==='sitting'?4.4:5.3;ctrl.ty=1.0;} posePreview(); S.add(b.scene); syncCastBtns();setLoad('');
    } catch (e) { console.error(e); setLoad('Could not load: ' + e.message); }
  }
  function queueRebuild() { if(cur&&cur.fromCast){if(built&&built.imported)cur.preserveImported=true;importedEditId=cur.fromCast;} clearTimeout(rebuildT); rebuildT = setTimeout(rebuild, 160); }
  function applyLive() { // cheap updates without reloading meshes
    if (!built) return;
    if(built.imported){importedEditId=cur.fromCast;queueRebuild();return;}
    CC.applyBody(built.scene, cur.body); built.scene.scale.setScalar(cur.height || 1); posePreview();
    built.body.material.color.set(cur.skin.tone || '#ffffff');
    if (cur.skin.tex && cat.skins[cur.skin.tex]) { built.body.material.map = CC.tex(cat.skins[cur.skin.tex].tex); built.body.material.needsUpdate = true; }
    built.scene.traverse(o => {
      if (!o.isMesh) return;
      const id = o.userData.ccItem;
      if (/eyebrow|eyelash/i.test(o.name) && !id) o.material.color.set(cur.hairColor || '#2a1d14');
      if (!id) return; const it = cur.items.find(i => i.id === id), inf = cat.items[id]; if (!inf) return;
      const hair = ['hair', 'beard', 'brows'].includes(inf.slot);
      [].concat(o.material).forEach(m => CC.dyeMaterial(m, hair ? cur.hairColor : (it && it.color) || '#ffffff', hair ? true : !!(it && it.dye)));
    });
  }

  // ---------------- left list ----------------
  function renderList() {
    const mine = loadMine(); const list = $('#ccList'); const qq = ($('#ccWho').value || '').toLowerCase();
    if (listTab === 'groups') {
      const G = Object.values(loadGroups());
      list.innerHTML = `<div style="display:flex;gap:6px;margin-bottom:8px"><button class="ccbtn" data-newg="gang" style="flex:1">+ Gang</button><button class="ccbtn" data-newg="org" style="flex:1">+ Organization</button></div>` +
        (G.length ? G.map(g => `<div class="ccwho" data-g="${esc(g.id)}"><div class="ccav" style="background:${esc(g.color)};color:#0b0a12">${esc((g.name || '?')[0])}</div><div>${esc(g.name)}<small>${g.type === 'org' ? 'Organization' : 'Gang'} · ${membersOf(g.id).length} members${g.deployed ? ' · in the city' : ''}</small></div></div>`).join('')
          : '<p class="ccnote" style="padding:8px">No groups yet. Make a gang or an organization, pick its fighting style and territory, then add your characters.</p>');
      $('#ccCount').textContent = Object.keys(cat.items).length + ' garments & accessories · ' + Object.keys(cat.skins).length + ' skins';
      return;
    }
    let rows = [];
    if (listTab === 'cast' || listTab === 'deleted') rows = Object.values(presets).filter(p => !!(window.CC_GAME && CC_GAME.isCastDeleted(p.id)) === (listTab === 'deleted')).map(p => ({ r: p, sub: listTab === 'deleted' ? 'Deleted · restore to use' : (window.CC_GAME&&CC_GAME.castGroup?(loadGroups()[CC_GAME.castGroup(p.id)]||{}).name||'No group':p.groupLabel||p.group||'Cast') }));
    else rows = Object.values(mine).sort((a, b) => (b.saved || 0) - (a.saved || 0)).map(p => ({ r: p, sub: (p.sex === 'f' ? 'Woman' : 'Man') + (p.saved ? ' · saved' : '') }));
    rows = rows.filter(x => !qq || (x.r.name + ' ' + x.sub).toLowerCase().includes(qq));
    list.innerHTML = rows.length ? rows.map(x => `<div class="ccwho${cur && cur.id === x.r.id ? ' on' : ''}" data-id="${esc(x.r.id)}"><div class="ccav">${esc((x.r.name || '?')[0])}</div><div>${esc(x.r.name)}<small>${esc(x.sub)}</small></div></div>`).join('')
      : `<p class="ccnote" style="padding:8px">${listTab === 'mine' ? 'Nothing saved yet. Build someone and press Save.' : 'No matches.'}</p>`;
    $('#ccCount').textContent = Object.keys(cat.items).length + ' garments & accessories · ' + Object.keys(cat.skins).length + ' skins';
  }
  $('#ccList').addEventListener('click', e => {
    const ng = e.target.closest('[data-newg]'); if (ng) { groupEditor(null); const t = ng.dataset.newg; setTimeout(() => { const b = el.querySelector('[data-gt="' + t + '"]'); b && b.click(); }, 0); return; }
    const gw = e.target.closest('[data-g]'); if (gw) return groupEditor(gw.dataset.g);
    const w = e.target.closest('.ccwho'); if (!w) return; const id = w.dataset.id;
    const isCast = listTab === 'cast' || listTab === 'deleted';
    const src = isCast ? presets[id] : loadMine()[id]; if (!src) return;
    const ov = isCast && castMap()[id];
    importedEditId=null;importedPose='standing';
    cur = JSON.parse(JSON.stringify(ov || src)); if (isCast) { cur.fromCast = id;if(CC_GAME.castGroup)cur.group=CC_GAME.castGroup(id)||undefined; } else delete cur.fromCast;
    $('#ccName').value = cur.name; renderList(); renderPanel(); rebuild(); syncCastBtns(); msg('');
  });
  $('#ccWho').addEventListener('input', renderList);
  el.querySelectorAll('[data-lt]').forEach(b => b.addEventListener('click', () => { listTab = b.dataset.lt; el.querySelectorAll('[data-lt]').forEach(x => x.classList.toggle('on', x === b)); renderList(); }));

  // ---------------- right panel ----------------
  el.querySelectorAll('[data-t]').forEach(b => b.addEventListener('click', () => { tab = b.dataset.t; el.querySelectorAll('[data-t]').forEach(x => x.classList.toggle('on', x === b)); q = tab === 'pose' && cur && cur.pose && CC.poses && CC.poses[cur.pose] ? CC.poses[cur.pose].kind : ''; renderPanel(); }));
  function slider(key, label, val, min = 0, max = 1, step = 0.01) {
    return `<div class="ccrow"><label>${label}<b>${Math.round(val * 100)}</b></label><input type="range" min="${min}" max="${max}" step="${step}" value="${val}" data-k="${key}"></div>`;
  }
  function thumb(src, n) { return src ? `<div class="ccth" style="${CC.thumbStyle(src)}"></div>` : `<div class="ccph">${esc((n || '?')[0])}</div>`; }
  function card(id, inf, on) { return `<div class="cccard${on ? ' on' : ''}" data-item="${esc(id)}" title="${esc(inf.n + (inf.by ? ' — by ' + inf.by : ''))}">${thumb(inf.th, inf.n)}<span>${esc(inf.n)}</span></div>`; }
  const scrollMem = {};
  function renderPanel() {
    const P = $('#ccPanel'); if (!cur) { P.innerHTML = ''; return; }
    const prevKey = P.dataset.view, prevSc = P.querySelector('.ccscroll');
    if (prevKey && prevSc) scrollMem[prevKey] = prevSc.scrollTop;
    const key = tab + ':' + (tab === 'outfit' ? slotTab : q || '');
    renderPanelInner(P);
    P.dataset.view = key; const sc = P.querySelector('.ccscroll'); if (sc && scrollMem[key]) sc.scrollTop = scrollMem[key];
  }
  function renderPanelInner(P) {
    if (tab === 'weapons') {
      const choices=window.CC_GAME&&CC_GAME.weaponChoices?CC_GAME.weaponChoices:[];
      P.innerHTML=`<div class="ccscroll" style="padding:14px"><h3>Starting weapon</h3><p class="ccnote">Saved with this character. Applied when you play as them, spawn them, or update their NPC appearance.</p><select id="ccWeapon" style="width:100%;padding:10px;background:#11131c;color:white"><option value="">Keep current / default</option>${choices.map(choice=>`<option value="${choice.id}"${cur.weapon===choice.id?' selected':''}>${esc(choice.name)}</option>`).join('')}</select><p class="ccnote">Pistols use the shooting controls. Knives and batons are held during melee combat.</p></div>`;
      P.querySelector('#ccWeapon').onchange=event=>{cur.weapon=event.target.value;posePreview();};return;
    }
    if (tab === 'body') {
      const ms = MORPHS[cur.sex].filter(m=>m!=='heavy'&&m!=='thin'&&m!=='older');
      const weight=Math.round(cur.weightLbs||180+((cur.body||{}).heavy||0)/1.2*220-((cur.body||{}).thin||0)/1.2*60);
      const GG = Object.values(loadGroups());
      P.innerHTML = `<div class="ccscroll"><div class="ccrow"><label>Role</label><select data-character-role${cur.fromCast==='dex'?' disabled':''} style="width:100%;background:#11131c;color:#fff;border:1px solid var(--line);border-radius:8px;padding:7px"><option value="">Standard</option><option value="rogue"${cur.fromCast==='dex'||cur.roleId==='rogue'?' selected':''}>Rogue</option></select><p class="ccnote">Rogues work alone: no crew, solo missions.</p></div><div class="ccrow"><label>Class</label><select data-character-class style="width:100%;background:#11131c;color:#fff;border:1px solid var(--line);border-radius:8px;padding:7px"><option value="">Unassigned</option>${(window.CC_GAME&&CC_GAME.characterClasses||[]).map(info=>`<option value="${info.id}"${cur.classId===info.id?' selected':''}>${esc(info.name)}</option>`).join('')}</select><p class="ccnote">Character archetype. Choose equipment separately in Weapons.</p></div><div class="ccrow"><label>Group</label><select data-group${cur.fromCast==='dex'||cur.roleId==='rogue'?' disabled':''} style="width:100%;background:#11131c;color:#fff;border:1px solid var(--line);border-radius:8px;padding:7px"><option value="">No group</option>${GG.map(g => `<option value="${esc(g.id)}"${cur.group === g.id ? ' selected' : ''}>${esc(g.name)} (${g.type === 'org' ? 'organization' : 'gang'})</option>`).join('')}</select></div><div class="ccrow"><label>Sex</label><div class="ccseg"><button class="ccbtn${cur.sex === 'f' ? ' on' : ''}" data-sex="f">Woman</button><button class="ccbtn${cur.sex === 'm' ? ' on' : ''}" data-sex="m">Man</button></div></div>
        ${slider('height', 'Height', cur.height || 1, 121.92/heightBaseCm(cur), 213.36/heightBaseCm(cur), 2.54/heightBaseCm(cur)).replace(/<b>\d+<\/b>/, `<b>${heightLabel(cur)}</b>`)}
        ${slider('weightLbs','Weight',Math.max(120,Math.min(400,weight)),120,400,1).replace(/<b>\d+<\/b>/,`<b>${Math.max(120,Math.min(400,weight))} lbs</b>`)}
        ${slider('ageYears','Age',cur.ageYears||Math.round(18+Math.min(1,((cur.body||{}).older||0)/1.2)*77),18,95,1).replace(/<b>\d+<\/b>/,`<b>${cur.ageYears||Math.round(18+Math.min(1,((cur.body||{}).older||0)/1.2)*77)} years</b>`)}
        ${ms.map(m => slider('m:' + m, MORPH_LABEL[m], (cur.body || {})[m] || 0, 0, 1.2)).join('')}
        <div class="ccrow"><button class="ccbtn" data-a="resetbody" style="width:100%">Reset body</button></div><p class="ccnote">Clothes reshape with the body, so every outfit fits any build.</p></div>`;
    } else if (tab === 'pose') {
      const sub = q || 'stand', PS = CC.poses || {};
      const list = Object.entries(PS).filter(([, p]) => p.kind === sub).sort((a, b) => a[1].n.localeCompare(b[1].n));
      const curP = cur.pose || DEFAULT_POSE;
      P.innerHTML = `<div class="ccsub"><button data-q="stand" class="${sub === 'stand' ? 'on' : ''}">Standing</button><button data-q="sit" class="${sub === 'sit' ? 'on' : ''}">Sitting</button><button data-q="action" class="${sub === 'action' ? 'on' : ''}">Action</button></div>
       <div class="ccscroll"><p class="ccnote">The pose is saved with the character and used when they are spawned on the street and standing still.</p>
       <div class="ccgrid">${list.map(([id, p]) => `<div class="cccard${curP === id ? ' on' : ''}" data-pose="${esc(id)}" title="${esc(p.n + (p.by ? ' — by ' + p.by : ''))}">${p.th ? `<div class="ccth" style="background-image:url(${CC.base + p.th});background-size:cover"></div>` : '<div class="ccph">P</div>'}<span>${esc(p.n)}</span></div>`).join('')}</div></div>`;
    } else if (tab === 'skin') {
      const skins = Object.entries(cat.skins);
      P.innerHTML = `<div class="ccscroll"><div class="ccrow"><label>Skin tone tint</label><div class="ccsw">${TONES.map(c => `<i data-tone="${c}" style="background:${c}" class="${cur.skin.tone === c ? 'on' : ''}"></i>`).join('')}<input type="color" data-k="tone" value="${cur.skin.tone || '#ffffff'}"></div></div>
        <div class="ccrow"><label>Skin</label></div><div class="ccgrid">${skins.map(([id, s]) => `<div class="cccard${cur.skin.tex === id ? ' on' : ''}" data-skin="${id}">${thumb(s.th, s.n)}<span>${esc(s.n)}</span></div>`).join('')}</div>
        <div class="ccrow" style="margin-top:16px"><label>Eyes</label></div><div class="ccgrid" style="grid-template-columns:repeat(auto-fill,minmax(64px,1fr))">${Object.entries(cat.eyes).map(([id, s]) => `<div class="cccard${cur.eyes === id ? ' on' : ''}" data-eye="${id}"><img loading="lazy" src="${CC.base + s.tex}" alt=""><span>${esc(s.n)}</span></div>`).join('')}</div></div>`;
    } else if (tab === 'hair') {
      const sub = q || 'hair'; const slots = sub === 'hair' ? ['hair'] : sub === 'brows' ? ['brows'] : ['beard'];
      const list = Object.entries(cat.items).filter(([, i]) => slots.includes(i.slot) && i.sexes.includes(cur.sex));
      const worn = new Set(cur.items.map(i => i.id));
      P.innerHTML = `<div class="ccsub"><button data-q="hair" class="${sub === 'hair' ? 'on' : ''}">Hairstyles</button><button data-q="brows" class="${sub === 'brows' ? 'on' : ''}">Eyebrows</button>${cur.sex === 'm' ? `<button data-q="beard" class="${sub === 'beard' ? 'on' : ''}">Facial hair</button>` : ''}</div>
       <div class="ccscroll"><label class="cctog" style="font-size:13px;margin:4px 0 10px"><input type="checkbox" data-hidehair ${cur.hideHair ? 'checked' : ''}> Hide hair (for hoods, helmets and masks that cover the head)</label><div class="ccrow"><label>Hair colour</label><div class="ccsw">${HAIR_SW.map(c => `<i data-hc="${c}" style="background:${c}" class="${cur.hairColor === c ? 'on' : ''}"></i>`).join('')}<input type="color" data-k="hairColor" value="${cur.hairColor || '#2a1d14'}"></div></div>
       <div class="ccgrid"><div class="cccard${itemsBySlot(cur, slots).length ? '' : ' on'}" data-none="${slots[0]}"><div class="ccph">∅</div><span>${sub === 'hair' ? 'Bald' : 'None'}</span></div>${list.map(([id, i]) => card(id, i, worn.has(id))).join('')}</div></div>`;
    } else {
      const st = SLOT_TABS.find(s => s[0] === slotTab) ? slotTab : 'top'; const slots = st === 'under' ? UNDER : [st];
      const qq = (P.querySelector && P.dataset.q) || '';
      const list = Object.entries(cat.items).filter(([, i]) => slots.includes(i.slot) && i.sexes.includes(cur.sex) && (!qq || i.n.toLowerCase().includes(qq)));
      const worn = cur.items.filter(i => cat.items[i.id] && !['hair', 'brows', 'beard'].includes(cat.items[i.id].slot));
      const wset = new Set(cur.items.map(i => i.id));
      P.innerHTML = `<div class="ccsub">${SLOT_TABS.map(([k, n]) => `<button data-slot="${k}" class="${k === st ? 'on' : ''}">${n}</button>`).join('')}</div>
       <div class="ccscroll"><div class="ccrow"><label>Wearing <b>${worn.length}</b></label>${worn.map(w => { const i = cat.items[w.id]; return `<div class="ccworn" data-w="${esc(w.id)}">${i.th ? `<div class="ccth" style="${CC.thumbStyle(i.th)}"></div>` : ''}<div class="cct"><div>${esc(i.n)}</div><small>${esc(i.cat || i.slot)}</small></div>
         <label class="cctog" title="Dye: recolour the whole garment"><input type="checkbox" data-dye ${w.dye ? 'checked' : ''}>Dye</label><input type="color" data-col value="${w.color || '#ffffff'}" title="Colour"><button class="ccx" data-rm title="Remove">✕</button></div>`; }).join('') || '<p class="ccnote">Nothing yet — pick from the grid below.</p>'}</div>
       <input type="search" id="ccQ" placeholder="Search ${list.length} items" value="${esc(qq)}"><div class="ccgrid" style="margin-top:8px">${list.map(([id, i]) => card(id, i, wset.has(id))).join('')}</div>
       ${st === 'under' ? '<p class="ccnote">A modest base layer is added automatically whenever nothing else covers the body.</p>' : ''}</div>`;
      const qi = P.querySelector('#ccQ'); if (qi) { qi.addEventListener('input', () => { P.dataset.q = qi.value.toLowerCase(); const pos = qi.selectionStart; renderPanel(); const n = P.querySelector('#ccQ'); n.focus(); n.setSelectionRange(pos, pos); }); }
    }
  }
  function toggleItem(id) {
    const inf = cat.items[id]; if (!inf) return;
    const i = cur.items.findIndex(x => x.id === id);
    if (i >= 0) cur.items.splice(i, 1);
    else {
      // one per slot for exclusive slots; 'full' replaces tops and bottoms; accessories stack
      const excl = { hair: ['hair'], brows: ['brows'], beard: ['beard'], hat: ['hat'], shoes: ['shoes'], top: ['top', 'full'], bottom: ['bottom', 'full'], full: ['full', 'top', 'bottom'], underTop: ['underTop', 'underFull'], underBottom: ['underBottom', 'underFull'], underFull: ['underFull', 'underTop', 'underBottom'], legwear: ['legwear'] }[inf.slot];
      if (excl) cur.items = cur.items.filter(x => !cat.items[x.id] || !excl.includes(cat.items[x.id].slot));
      cur.items.push({ id, color: null, dye: false });
      if (/hood|helmet|ninja|balaclava|bag_on_head|diver|space|astronaut|mars_suit|scuba/i.test(id)) cur.hideHair = true;
    }
    renderPanel(); queueRebuild();
  }
  $('#ccPanel').addEventListener('click', e => {
    const t = e.target;
    const c = t.closest('[data-item]'); if (c) return toggleItem(c.dataset.item);
    const n = t.closest('[data-none]'); if (n) { cur.items = cur.items.filter(x => !cat.items[x.id] || cat.items[x.id].slot !== n.dataset.none); renderPanel(); return queueRebuild(); }
    const po = t.closest('[data-pose]'); if (po) { cur.pose = po.dataset.pose; renderPanel(); return posePreview(); }
    const sk = t.closest('[data-skin]'); if (sk) { cur.skin.tex = sk.dataset.skin; renderPanel(); return applyLive(); }
    const ey = t.closest('[data-eye]'); if (ey) { cur.eyes = ey.dataset.eye; renderPanel(); return queueRebuild(); }
    if (t.dataset.tone) { cur.skin.tone = t.dataset.tone; renderPanel(); return applyLive(); }
    if (t.dataset.hc) { cur.hairColor = t.dataset.hc; renderPanel(); return applyLive(); }
    if (t.dataset.sex && t.dataset.sex !== cur.sex) { const nb = blank(t.dataset.sex); cur.sex = t.dataset.sex; cur.skin = nb.skin; cur.items = cur.items.filter(i => cat.items[i.id] && cat.items[i.id].sexes.includes(cur.sex)); if (!itemsBySlot(cur, ['top', 'full', 'bottom']).length) cur.items = nb.items; const keep = MORPHS[cur.sex]; for (const k in cur.body) if (!keep.includes(k)) delete cur.body[k]; renderPanel(); return queueRebuild(); }
    if (t.dataset.slot) { slotTab = t.dataset.slot; $('#ccPanel').dataset.q = ''; return renderPanel(); }
    if (t.dataset.q) { q = t.dataset.q; return renderPanel(); }
    if (t.dataset.a === 'resetbody') { cur.body = {}; delete cur.weightLbs; delete cur.ageYears; cur.height = 1; renderPanel(); return applyLive(); }
    if (t.hasAttribute('data-rm')) { const w = t.closest('[data-w]').dataset.w; cur.items = cur.items.filter(i => i.id !== w); renderPanel(); return queueRebuild(); }
  });
  $('#ccPanel').addEventListener('input', e => {
    const t = e.target, k = t.dataset.k;
    if (k === 'height') { cur.height = +t.value; t.previousElementSibling.querySelector('b').textContent = heightLabel(cur); return applyLive(); }
    if(k==='ageYears'){
      cur.ageYears=Math.max(18,Math.min(95,Math.round(+t.value)));cur.body=cur.body||{};
      cur.body.older=(cur.ageYears-18)/77*1.2;
      t.previousElementSibling.querySelector('b').textContent=cur.ageYears+' years';return applyLive();
    }
    if(k==='weightLbs'){
      cur.weightLbs=Math.max(120,Math.min(400,Math.round(+t.value)));cur.body=cur.body||{};
      cur.body.heavy=Math.max(0,(cur.weightLbs-180)/220)*1.2;
      cur.body.thin=Math.max(0,(180-cur.weightLbs)/60)*1.2;
      t.previousElementSibling.querySelector('b').textContent=cur.weightLbs+' lbs';return applyLive();
    }
    if (k && k.startsWith('m:')) { cur.body = cur.body || {}; cur.body[k.slice(2)] = +t.value; t.previousElementSibling.querySelector('b').textContent = Math.round(t.value * 100); return applyLive(); }
    if(t.hasAttribute('data-character-role')){cur.roleId=t.value||undefined;if(cur.roleId==='rogue')delete cur.group;renderPanel();msg('Role changed. Press Save to keep it.');return;}
    if (t.hasAttribute('data-character-class')) { cur.classId=t.value||undefined; msg('Class changed. Press Save to keep it.'); return; }
    if (t.hasAttribute('data-group')) { cur.group = t.value || undefined;if(cur.fromCast&&window.CC_GAME&&CC_GAME.assignCastGroup){CC_GAME.assignCastGroup(cur.fromCast,cur.group||null);renderList();msg(cur.group?'Assigned to '+loadGroups()[cur.group].name:'Group cleared');return;} const M = loadMine(); if (M[cur.id]) { M[cur.id].group = cur.group; saveMine(M); } msg(cur.group ? 'Joined ' + loadGroups()[cur.group].name + (M[cur.id] ? '' : ' (press Save to keep it)') : 'Left the group'); return; }
    if (t.hasAttribute('data-hidehair')) { cur.hideHair = t.checked; return queueRebuild(); }
    if (k === 'tone') { cur.skin.tone = t.value; return applyLive(); }
    if (k === 'hairColor') { cur.hairColor = t.value; return applyLive(); }
    const w = t.closest('[data-w]');
    if (w && t.hasAttribute('data-col')) { const it = cur.items.find(i => i.id === w.dataset.w); it.color = t.value; if (!it.dye) { it.dye = true; const cb = w.querySelector('[data-dye]'); if (cb) cb.checked = true; } return applyLive(); }
    if (w && t.hasAttribute('data-dye')) { const it = cur.items.find(i => i.id === w.dataset.w); it.dye = t.checked; if (!it.color) it.color = '#ffffff'; return applyLive(); }
  });
  $('#ccName').addEventListener('input', e => { if (cur) cur.name = e.target.value || 'Unnamed'; });

  // ---------------- actions ----------------
  function msg(s) { $('#ccMsg').textContent = s; }
  function save() {
    if (cur && cur.fromCast) return applyCast().catch(e => msg('Could not update: ' + e.message));
    const m = loadMine(); if (cur.fromCast) { cur.id = uid(); delete cur.fromCast; syncCastBtns(); }
    cur.saved = Date.now(); m[cur.id] = JSON.parse(JSON.stringify(cur)); saveMine(m); listTab = 'mine';
    el.querySelectorAll('[data-lt]').forEach(x => x.classList.toggle('on', x.dataset.lt === 'mine')); renderList(); msg('Saved ' + cur.name);
  }
  function randomize() {
    const sex = Math.random() < 0.5 ? 'f' : 'm', r = blank(sex);
    const pickFrom = slots => { const l = Object.entries(cat.items).filter(([, i]) => slots.includes(i.slot) && i.sexes.includes(sex) && !/costume|wing|horn|tail|armor|helmet|mask|scuba|diver|bag|sack|bucket|crown|goggle|halo|antler/i.test(i.n)); return l.length ? l[Math.floor(Math.random() * l.length)][0] : null; };
    const rnd = a => a[Math.floor(Math.random() * a.length)];
    r.name = rnd(sex === 'f' ? ['Yolanda', 'Marisol', 'Daniela', 'Keisha', 'Mei', 'Brianna', 'Lucia', 'Tamara', 'Gabriela', 'Nadia'] : ['Rafael', 'Andre', 'Tomás', 'Jamal', 'Kenji', 'Marco', 'Darnell', 'Luis', 'Viktor', 'Eddie']) + ' ' + rnd(['Cruz', 'Reyes', 'Brooks', 'Diaz', 'Okafor', 'Kim', 'Santos', 'Vega', 'Moreno', 'Price']);
    r.height = 0.93 + Math.random() * 0.13; r.body = { heavy: Math.random() < 0.4 ? Math.random() * 0.8 : 0, thin: Math.random() < 0.3 ? Math.random() * 0.6 : 0, muscular: Math.random() * 0.7, hips: Math.random() * 0.6, belly: Math.random() < 0.3 ? Math.random() * 0.7 : 0, older: Math.random() < 0.25 ? Math.random() * 0.8 : 0 };
    if (sex === 'f') r.body.bust = Math.random() * 0.7;
    const sk = Object.keys(cat.skins).filter(k => /young|middleage|old|eurasian|toigo|indian|midtoned|creamy|caucasian|african|asian/.test(k) && !/zombie|alien|tigra|elf|leopard/.test(k));
    r.skin.tex = rnd(sk); r.skin.tone = rnd(TONES.slice(0, 4)); r.hairColor = rnd(HAIR_SW.slice(0, 11)); r.eyes = rnd(Object.keys(cat.eyes).filter(k => /brown|blue|green|hazel|grey|gray|amber|light|deep/.test(k)).concat([cat.defaults.eyes]));
    const its = [];
    const full = Math.random() < 0.35 ? pickFrom(['full']) : null;
    if (full) its.push(full); else { its.push(pickFrom(['top'])); its.push(pickFrom(['bottom'])); }
    its.push(pickFrom(['shoes'])); its.push(pickFrom(['hair']));
    if (Math.random() < 0.25) its.push(pickFrom(['hat']));
    if (Math.random() < 0.3) its.push(pickFrom(['acc']));
    if (sex === 'm' && Math.random() < 0.4) its.push(pickFrom(['beard']));
    r.items = its.filter(Boolean).map(id => ({ id, color: Math.random() < 0.4 ? '#' + new THREE.Color().setHSL(Math.random(), 0.45, 0.35).getHexString() : null, dye: false }));
    r.items.forEach(i => { if (i.color) i.dye = true; });
    if (cur && cur.fromCast) { r.fromCast=cur.fromCast; r.id=cur.fromCast; }
    if(r.fromCast)importedEditId=r.fromCast;cur = r; $('#ccName').value = r.name; renderPanel(); renderList(); rebuild(); syncCastBtns();
  }
  async function playAs() {
    if (!window.CC_GAME) return msg('Play as is only available in the game.');
    if (cur.fromCast) { await applyCast(); await CC_GAME.playCast(cur.fromCast); close(); return; }
    msg('Suiting up…'); const b = await CC.build(finalRecipe(cur)); CC_GAME.playAs(b, cur); close();
  }
  async function spawn() {
    if (!window.CC_GAME) return msg('Spawning is only available in the game.');
    const b = CC.liteBase ? null : await CC.build(finalRecipe(cur)); await CC_GAME.spawn(b, cur); msg(cur.name + ' is out on the street.');
  }
  const GSTORE = 'scally_cc_groups_v1';
  const STYLES = { stealth: 'Stealthy & lethal — knives, fast, deadly, fragile', brawler: 'Brawlers — fists and batons, very tough', shooter: 'Shooters — guns, accurate at range', spell: 'Spellcasters — violet magic bolts' };
  const TURFS = ['West side (Brass Serpents turf)', 'East side (Neon Saints turf)', 'North side (Chrome Owls turf)', 'South side (Ocho Kings turf)', 'Centre & waterfront (Scallywags turf)', 'Roaming — no home turf'];
  function loadGroups() { let saved; try { saved = JSON.parse(localStorage.getItem(GSTORE) || '{}') || {}; } catch (e) { saved = GMEM; } return Object.assign({}, window.CC_GAME && CC_GAME.defaultGroups ? CC_GAME.defaultGroups() : {}, saved); }
  let GMEM = {};
  function saveGroups(g) { g = Object.fromEntries(Object.entries(g).filter(([,value]) => !value.builtin)); GMEM = g; try { localStorage.setItem(GSTORE, JSON.stringify(g)); } catch (e) { } }
  function membersOf(gid) { if (String(gid).startsWith('default:') && window.CC_GAME) return CC_GAME.defaultGroupMembers(gid); return Object.values(loadMine()).filter(r => r.group === gid).concat(window.CC_GAME&&CC_GAME.castGroupMembers?CC_GAME.castGroupMembers(gid):[]); }
  function groupEditor(gid) {
    if (String(gid).startsWith('default:')) return defaultGroupEditor(gid);
    const G = loadGroups(), g = G[gid] || { id: 'g' + Date.now().toString(36), name: '', type: 'gang', color: '#39ff88', style: 'brawler', turf: 4 };
    const mine = Object.values(loadMine()).concat(window.CC_GAME&&CC_GAME.castGroup?CC_GAME.castRoster().filter(entry=>!entry.id.startsWith('cc_')).map(entry=>({id:entry.id,name:entry.name,group:CC_GAME.castGroup(entry.id),fromCast:entry.id})):[]).filter(r=>!(window.CC_GAME&&CC_GAME.isRogueCharacter&&CC_GAME.isRogueCharacter(r.fromCast||'cc_'+r.id,r))).sort((a, b) => (a.name || '').localeCompare(b.name || ''));
    const box = $('#ccCredits');
    box.innerHTML = `<button class="ccbtn" style="float:right" data-gx="close">Close</button><h3 style="font:700 20px var(--display);margin:0 0 10px">${G[gid] ? 'Edit group' : 'New group'}</h3>
      <div style="display:grid;grid-template-columns:repeat(auto-fit,minmax(240px,1fr));gap:14px;font:500 13px Rajdhani,sans-serif">
       <div><div class="ccrow"><label>Name</label><input type="text" id="gName" maxlength="32" value="${esc(g.name)}" placeholder="e.g. The Velvet Knives"></div>
        <div class="ccrow"><label>Type</label><div class="ccseg"><button class="ccbtn${g.type === 'gang' ? ' on' : ''}" data-gt="gang">Gang</button><button class="ccbtn${g.type === 'org' ? ' on' : ''}" data-gt="org">Organization</button></div></div>
        <div class="ccrow"><label>Colour</label><input type="color" id="gColor" value="${esc(g.color)}" style="width:60px;height:32px;border:0;background:none"></div>
        <div class="ccrow"><label>Territory</label><select id="gTurf" style="width:100%;background:#11131c;color:#fff;border:1px solid var(--line);border-radius:8px;padding:7px">${TURFS.map((t, i) => `<option value="${i}"${+g.turf === i ? ' selected' : ''}>${t}</option>`).join('')}</select></div></div>
       <div><div class="ccrow"><label>${g.type === 'org' ? 'How they handle trouble' : 'Fighting style'}</label>${Object.entries(STYLES).map(([k, v]) => `<label class="cctog" style="font-size:13px;margin:6px 0;color:#e8ebf2"><input type="radio" name="gStyle" value="${k}"${g.style === k ? ' checked' : ''}> ${v}</label>`).join('')}</div>
        <p class="ccnote">${g.type === 'org' ? 'Organizations keep to their territory and do not start wars. Their style decides how they fight back if attacked.' : 'Gangs hang out on their turf and walk the streets. Step onto a rival\'s turf and a war starts. The richest member leads.'}</p></div>
       <div><div class="ccrow"><label>Members <b>${mine.filter(r => r.group === g.id).length}</b></label></div>
        <div style="max-height:240px;overflow:auto">${mine.length ? mine.map(r => `<label class="cctog" style="font-size:13px;margin:5px 0;color:#e8ebf2"><input type="checkbox" data-gm="${esc(r.id)}"${r.group === g.id ? ' checked' : ''}> ${esc(r.name || 'Unnamed')} ${r.group && r.group !== g.id && G[r.group] ? `<small style="color:var(--muted)">(in ${esc(G[r.group].name)})</small>` : ''}</label>`).join('') : '<p class="ccnote">Save some characters first, then add them here.</p>'}</div>
        <div class="ccrow"><label>Leader</label><select id="gLeader" style="width:100%;background:#11131c;color:#fff;border:1px solid var(--line);border-radius:8px;padding:7px"><option value="">Richest member</option>${mine.filter(r => r.group === g.id).map(r => `<option value="${esc(r.id)}"${g.leader === r.id ? ' selected' : ''}>${esc(r.name)}</option>`).join('')}</select></div></div>
      </div>
      <div style="display:flex;gap:8px;margin-top:14px;flex-wrap:wrap"><button class="ccbtn ccpri" data-gx="save">Save group</button><button class="ccbtn" data-gx="deploy">Save & put them in the city</button>${G[gid] && G[gid].deployed ? '<button class="ccbtn" data-gx="recall">Take them off the streets</button>' : ''}${G[gid] ? '<button class="ccbtn" data-gx="del" style="margin-left:auto">Delete group</button>' : ''}</div>`;
    box.hidden = false;
    let type = g.type;
    box.querySelectorAll('[data-gt]').forEach(b => b.onclick = () => { type = b.dataset.gt; box.querySelectorAll('[data-gt]').forEach(x => x.classList.toggle('on', x === b)); });
    const collect = () => {
      const G2 = loadGroups(), ng = Object.assign({}, G2[g.id] || {}, { id: g.id, name: $('#gName').value.trim() || 'Unnamed group', type, color: $('#gColor').value, turf: +$('#gTurf').value,
        style: (box.querySelector('[name=gStyle]:checked') || {}).value || 'brawler', leader: $('#gLeader').value || null });
      G2[g.id] = ng; saveGroups(G2);
      const M = loadMine(); box.querySelectorAll('[data-gm]').forEach(cb => { const r = M[cb.dataset.gm]; if(!r){if(window.CC_GAME&&CC_GAME.assignCastGroup&&(cb.checked||CC_GAME.castGroup(cb.dataset.gm)===g.id))CC_GAME.assignCastGroup(cb.dataset.gm,cb.checked?g.id:null);return;} if (cb.checked) r.group = g.id; else if (r.group === g.id) delete r.group; });
      saveMine(M); if (cur && M[cur.id]) cur.group = M[cur.id].group; return ng;
    };
    box.querySelectorAll('[data-gx]').forEach(b => b.onclick = async () => {
      const a = b.dataset.gx;
      if (a === 'close') { box.hidden = true; return; }
      if (a === 'del') { const G2 = loadGroups(); delete G2[g.id]; saveGroups(G2); const M = loadMine(); Object.values(M).forEach(r => { if (r.group === g.id) delete r.group; }); saveMine(M); if (window.CC_GAME && CC_GAME.recallGroup) CC_GAME.recallGroup(g.id); box.hidden = true; renderList(); return; }
      if (a === 'recall') { if (window.CC_GAME && CC_GAME.recallGroup) CC_GAME.recallGroup(g.id); const G2 = loadGroups(); if (G2[g.id]) { G2[g.id].deployed = false; saveGroups(G2); } box.hidden = true; renderList(); msg('Off the streets.'); return; }
      const ng = collect(); renderList(); renderPanel();
      if (a === 'deploy') {
        if (!window.CC_GAME || !CC_GAME.deployGroup) { msg('Saved. Deploying only works in the game.'); box.hidden = true; return; }
        const mem = membersOf(ng.id); if (!mem.length) { msg('Add at least one member first.'); return; }
        msg('Sending ' + ng.name + ' out…'); box.hidden = true;
        const G2 = loadGroups(); G2[ng.id].deployed = true; saveGroups(G2);
        await CC_GAME.deployGroup(ng, mem.filter(r=>!r.fromCast).map(r => finalRecipe(r))); msg(ng.name + ' is in the city.');
      } else { box.hidden = true; msg('Group saved.'); }
    });
  }
  function defaultGroupEditor(id) {
    const group = loadGroups()[id]; if (!group) return;
    const members = membersOf(id), box = $('#ccCredits');
    box.innerHTML = `<button class="ccbtn" style="float:right" data-default-close>Close</button><h3>Edit ${esc(group.name)}</h3>
      <p class="ccnote">Default gang · changes update the existing crew and persist in this browser.</p>
      <div class="ccrow"><label>Name</label><input id="dgName" maxlength="32" value="${esc(group.name)}"></div>
      <div class="ccrow"><label>Colour</label><input id="dgColor" type="color" value="${esc(group.color)}"></div>
      <div class="ccrow"><label>Fighting style</label><select id="dgStyle"><option value="original">Original style</option>${Object.entries(STYLES).map(([value,label])=>`<option value="${value}"${group.style===value?' selected':''}>${esc(label)}</option>`).join('')}</select></div>
      <div class="ccrow"><label>Territory</label><select id="dgTurf">${TURFS.map((label,i)=>`<option value="${i}"${group.turf===i?' selected':''}>${esc(label)}</option>`).join('')}</select></div>
      <div class="ccrow"><label>Leader</label><select id="dgLeader"><option value="">Richest member</option>${members.map(member=>`<option value="${esc(member.id)}"${group.leader===member.id?' selected':''}>${esc(member.name)}</option>`).join('')}</select></div>
      <div class="ccrow"><label>Members (${members.length})</label><div style="display:flex;gap:6px;flex-wrap:wrap">${members.map(member=>`<button class="ccbtn" data-default-member="${esc(member.id)}">${esc(member.name)}</button>`).join('')}</div></div>
      <div class="ccrow"><label>Assign characters</label><div style="max-height:210px;overflow:auto">${Object.values(loadMine()).concat(CC_GAME.castRoster().filter(entry=>!entry.id.startsWith('cc_')).map(entry=>({...entry,fromCast:entry.id,group:CC_GAME.castGroup?CC_GAME.castGroup(entry.id):null}))).filter(r=>!(window.CC_GAME&&CC_GAME.isRogueCharacter&&CC_GAME.isRogueCharacter(r.fromCast||'cc_'+r.id,r))).sort((a,b)=>a.name.localeCompare(b.name)).map(member=>`<label class="cctog" style="margin:5px 0"><input type="checkbox" data-default-assign="${esc(member.id)}" data-is-cast="${member.fromCast?'1':'0'}"${member.group===id?' checked':''}> ${esc(member.name)}</label>`).join('')}</div></div>
      <p class="ccnote">Check characters to add them or uncheck to remove them. Save gang to keep membership changes.</p>
      <div style="display:flex;gap:10px;margin-top:16px"><button class="ccbtn ccpri" data-default-save>Save gang</button><button class="ccbtn" data-default-restore>Restore default gang</button></div>`;
    box.hidden=false;
    box.querySelector('[data-default-close]').onclick=()=>box.hidden=true;
    box.querySelectorAll('[data-default-member]').forEach(button=>button.onclick=()=>{box.hidden=true;open(button.dataset.defaultMember);});
    box.querySelector('[data-default-save]').onclick=()=>{
      CC_GAME.updateDefaultGroup(id,{name:$('#dgName').value.trim()||group.name,color:$('#dgColor').value,style:$('#dgStyle').value,turf:+$('#dgTurf').value,leader:$('#dgLeader').value||null});
      const mine=loadMine();box.querySelectorAll('[data-default-assign]').forEach(input=>{const charId=input.dataset.defaultAssign;if(input.dataset.isCast==='1'){if(input.checked||CC_GAME.castGroup(charId)===id)CC_GAME.assignCastGroup(charId,input.checked?id:null);}else if(mine[charId]){if(input.checked)mine[charId].group=id;else if(mine[charId].group===id)delete mine[charId].group;}});saveMine(mine);
      if(cur&&cur.fromCast)cur.group=CC_GAME.castGroup(cur.fromCast)||undefined;
      box.hidden=true;renderList();msg('Gang saved.');
    };
    box.querySelector('[data-default-restore]').onclick=()=>{CC_GAME.restoreDefaultGroup(id);box.hidden=true;renderList();msg('Default gang restored.');};
  }
  const CAST_STORE = 'scally_cc_cast_v1';
  function castMap() { try { return JSON.parse(localStorage.getItem(CAST_STORE) || '{}') || {}; } catch (e) { return {}; } }
  function syncCastBtns() {
    const id = cur && cur.fromCast; const deleted=!!(id && window.CC_GAME && CC_GAME.isCastDeleted(id));
    $('#ccRestoreDeletedBtn').hidden=!deleted;
    for(const action of ['save','play','spawn','deck','cast','uncast','del']) { const button=el.querySelector('[data-a="'+action+'"]');if(button)button.disabled=deleted; }
    $('#ccCastNote').hidden = !id; $('#ccCastBtn').hidden = !id || deleted; $('#ccUncastBtn').hidden = deleted || !(id && castMap()[id]);
    const original=['bully','cyborg','artist','ofmodel','ofmodel2','ofmodel3','scallywag','bigbro'].includes(id)&&importedEditId!==id&&!castMap()[id];
    $('#ccCastNote').innerHTML=original&&id==='bigbro'?'Big Bro · Imported character model<br><button class="ccbtn" data-bully-edit>Edit appearance</button>':original&&id==='scallywag'?'Scallywag · Animated character model<br><button class="ccbtn" data-bully-edit>Edit appearance</button>':original&&['ofmodel','ofmodel2','ofmodel3'].includes(id)?'O.F. Model · Two-arm animated model<br><button class="ccbtn" data-bully-edit>Edit appearance</button>':original&&id==='artist'?'The Artist · Animated character model<br><button class="ccbtn" data-bully-edit>Edit appearance</button>':original&&id==='cyborg'?'Cyborg Unit · Street and flight patrol<br><button class="ccbtn" data-bully-view="standing">Standing</button> <button class="ccbtn" data-bully-view="flying">Flying</button> <button class="ccbtn" data-bully-edit>Edit appearance</button>':original?'Bully · God Tier · Scallywag second in command<br><button class="ccbtn" data-bully-view="standing">Standing</button> <button class="ccbtn" data-bully-view="sitting">Sitting</button> <button class="ccbtn" data-bully-edit>Edit appearance</button>':'Body sliders reshape the original model and its existing clothes. Save applies changes throughout the city.';
    $('#ccCastNote').querySelectorAll('[data-bully-view]').forEach(button=>button.onclick=()=>{importedPose=button.dataset.bullyView;rebuild();});
    const edit=$('#ccCastNote').querySelector('[data-bully-edit]');if(edit)edit.onclick=()=>{cur.preserveImported=true;importedEditId=id;rebuild();syncCastBtns();};
    if (id) $('#ccCastBtn').textContent = 'Update ' + (presets[id] ? presets[id].name : 'cast member');
  }
  async function applyCast() {
    if (!window.CC_GAME) return msg('Only available in the game.');
    if (!cur || !cur.fromCast) return;
    if(built&&built.imported)cur.preserveImported=true;
    const id = cur.fromCast; const r = JSON.parse(JSON.stringify(cur)); r.id = id;
    msg('Updating ' + cur.name + '…');
    const source=CC_GAME.importedModelFor?CC_GAME.importedModelFor(r,id):null;
    if(source){r.preserveImported=true;r.importedModelId=source;}
    const b = r.preserveImported ? await CC_GAME.buildImportedBody(r.importedModelId||id,r) : CC.liteBase ? null : await CC.build(finalRecipe(r));
    await CC_GAME.applyCast(id, b, r);
    const m = castMap(); m[id] = r;
    try { localStorage.setItem(CAST_STORE, JSON.stringify(m)); } catch (e) { return msg('Applied for this session, but browser storage could not save it.'); }
    presets[id].name = r.name; renderList();
    msg('Saved ' + cur.name + ' throughout the city.'); syncCastBtns();
  }

  async function uncast() {
    const id = cur.fromCast, m = castMap();
    if (window.CC_GAME) await CC_GAME.restoreCast(id);
    delete m[id]; localStorage.setItem(CAST_STORE, JSON.stringify(m));
    const entry = CC_GAME.castRoster().find(x=>x.id===id);
    if(entry) presets[id].name=entry.name;
    importedEditId=null;cur = JSON.parse(JSON.stringify(presets[id])); cur.fromCast = id; after(); msg('Original look restored.');
  }

  function jsonBox(title, text, onLoad) {
    const box = $('#ccCredits');
    box.innerHTML = `<button class="ccbtn" style="float:right" data-a="credits">Close</button><h3 style="font:700 18px var(--display);margin:0 0 6px">${title}</h3>
      <p>${onLoad ? 'Paste a character code below and press Load.' : 'Copy this character code to keep it or share it. Paste it into Import to bring the character back.'}</p>
      <textarea id="ccJson" style="width:100%;height:60%;box-sizing:border-box;background:#0b0c12;color:#e8ebf2;border:1px solid var(--line);border-radius:8px;padding:10px;font:12px var(--mono)">${esc(text)}</textarea>
      <div style="margin-top:8px;display:flex;gap:8px">${onLoad ? '<button class="ccbtn ccpri" id="ccJsonLoad">Load</button>' : '<button class="ccbtn ccpri" id="ccJsonCopy">Copy</button>'}</div>`;
    box.hidden = false; const ta = $('#ccJson'); ta.focus(); ta.select();
    const c = $('#ccJsonCopy'); if (c) c.onclick = () => { ta.select(); try { document.execCommand('copy'); msg('Copied'); } catch (e) { } try { navigator.clipboard && navigator.clipboard.writeText(ta.value); } catch (e) { } };
    const l = $('#ccJsonLoad'); if (l) l.onclick = () => { try { onLoad(JSON.parse(ta.value)); box.hidden = true; } catch (e) { msg('That code did not work: ' + e.message); } };
  }
  function exportJSON() { jsonBox('Export ' + esc(cur.name), JSON.stringify(cur)); }
  function importJSON() {
    jsonBox('Import a character', '', r => { if (!r.sex || !Array.isArray(r.items)) throw new Error('not a character code'); r.id = uid(); delete r.fromCast; cur = r; $('#ccName').value = r.name || ''; save(); renderPanel(); rebuild(); syncCastBtns(); });
  }
  function credits() {
    const box = $('#ccCredits'); if (!box.hidden) { box.hidden = true; return; }
    const by = {}; Object.entries(cat.items).forEach(([id, i]) => { const k = (i.by || 'MakeHuman community') + ' — ' + (i.lic || 'CC0'); (by[k] = by[k] || []).push(i.n); });
    box.innerHTML = `<button class="ccbtn" style="float:right" data-a="credits">Close</button><h3 style="font:700 18px var(--display);margin:0 0 6px">Asset credits</h3><p>Characters are built from the MakeHuman community asset packs (makehumancommunity.org). CC-BY assets are used under the Creative Commons Attribution licence; CC0 assets need no attribution but are credited anyway.</p>`
      + Object.entries(by).sort().map(([k, v]) => `<p><b>${esc(k)}</b><br>${esc(v.join(', '))}</p>`).join('');
    box.hidden = false;
  }
  el.addEventListener('click', e => {
    const a = e.target.closest('[data-a]'); if (!a || a.closest('#ccPanel')) return;
    ({ 'new-f': () => { cur = blank('f'); after(); }, 'new-m': () => { cur = blank('m'); after(); }, rand: randomize, close, save, play: () => playAs().catch(e=>msg('Could not play: '+e.message)), spawn, deck: async () => { if (!window.CC_GAME || !CC_GAME.toSkydeck) return msg('Only available in the game.'); msg('Calling ' + cur.name + '…'); await CC_GAME.toSkydeck(JSON.parse(JSON.stringify(cur))); msg(cur.name + ' is on the Skydeck.'); }, cast: () => applyCast().catch(e=>msg('Could not update: '+e.message)), uncast: () => uncast().catch(e=>msg('Could not restore: '+e.message)), export: exportJSON, import: importJSON, credits,
      dup: () => { if (!cur) return; cur = JSON.parse(JSON.stringify(cur)); cur.id = uid(); cur.name += ' (copy)'; delete cur.fromCast; $('#ccName').value = cur.name; save(); },
      restoredeleted: () => { if(cur&&cur.fromCast){CC_GAME.restoreDeletedCast(cur.fromCast);listTab='cast';el.querySelectorAll('[data-lt]').forEach(b=>b.classList.toggle('on',b.dataset.lt==='cast'));renderList();syncCastBtns();msg('Character restored.');} },
      del: () => { if(cur&&cur.fromCast){const name=cur.name;CC_GAME.deleteCast(cur.fromCast);cur=blank(cur.sex);after();msg('Deleted '+name+'. Restore it from the Deleted tab.');return;} const m = loadMine(); if (cur && m[cur.id]) { delete m[cur.id]; saveMine(m); msg('Deleted'); renderList(); } else msg('Only saved characters can be deleted.'); } }[a.dataset.a] || (() => { }))();
  });
  function after() { $('#ccName').value = cur.name; renderPanel(); renderList(); rebuild(); syncCastBtns(); }
  addEventListener('keydown', e => { if (!el.hidden && e.code === 'Escape') { e.stopPropagation(); e.preventDefault(); close(); } }, true);
  el.addEventListener('keydown', e => e.stopPropagation());

  async function open(id) {
    el.hidden = false; window.CC_OPEN = true; initStage(); if (!raf) raf = requestAnimationFrame(loop);
    if (window.CC_GAME && CC_GAME.pause) CC_GAME.pause(true);
    if (!cat) {
      setLoad('Loading library…');
      cat = await CC.loadCatalog(); await CC.loadPoses();
      presets = {};
    }
    presets = {};
    const saved = loadMine();
    const roster = window.CC_GAME && CC_GAME.castRoster ? CC_GAME.castRoster({includeDeleted:true}) : [];
    for (const entry of roster) {
      const savedRecipe = saved[entry.id] || saved[entry.id.replace(/^cc_/, '')];
      const r = savedRecipe ? JSON.parse(JSON.stringify(savedRecipe)) : blank(entry.sex || 'm');
      Object.assign(r, { classId: r.classId || entry.classId, id: entry.id, name: entry.name, group: window.CC_GAME&&CC_GAME.castGroup?CC_GAME.castGroup(entry.id)||undefined:entry.group || 'NPC', groupLabel:entry.group||'No group', fromCast: entry.id });
      presets[entry.id] = r;
    }
    importedEditId=null;importedPose='standing';
    if(!id&&presets.bully)id='bully';
    $('#ccWho').value='';
    if (id && presets[id]) {
      cur = JSON.parse(JSON.stringify(castMap()[id] || presets[id])); cur.fromCast = id;if(CC_GAME.castGroup)cur.group=CC_GAME.castGroup(id)||undefined;
      listTab = 'cast'; el.querySelectorAll('[data-lt]').forEach(x => x.classList.toggle('on', x.dataset.lt === 'cast'));
    }
    if (!cur) { const mine = Object.values(loadMine()).sort((a, b) => (b.saved || 0) - (a.saved || 0)); cur = mine.length ? JSON.parse(JSON.stringify(mine[0])) : blank('f'); }
    $('#ccName').value = cur.name; renderList(); renderPanel(); rebuild(); syncCastBtns();
  }
  function close() { el.hidden = true; window.CC_OPEN = false; if (window.CC_GAME && CC_GAME.pause) CC_GAME.pause(false); }
  CC.ui = { castMap, open, close, toggle: id => (el.hidden ? open(id) : close()), get recipe() { return cur; }, saved: loadMine, finalRecipe: r => finalRecipe(r) };
})();
