// First-person feel: spread-driven crosshair, target readout, hit / headshot / kill markers, shot bloom,
// look sway, sprint carry, ejected brass and reflective gun metal.
// Source of the block inlined in index.html between FPS FEEL BEGIN and FPS FEEL END.
const FPSX = (function () {
  const S = { bloom: 0, swayX: 0, swayY: 0, yaw: 0, pitch: 0, sprint: 0, hover: null, hoverHead: false, frame: 0, markUntil: 0, markKind: '' };
  crosshair.classList.add('fx');
  crosshair.innerHTML = '<i class="t"></i><i class="r"></i><i class="b"></i><i class="l"></i><i class="c"></i><b class="x"></b>';
  const info = document.createElement('div'); info.id = 'fpTarget'; info.hidden = true; info.innerHTML = '<span></span><div><i></i></div>'; document.body.appendChild(info);
  const infoName = info.firstChild, infoHp = info.querySelector('i');
  const style = document.createElement('style');
  // The play HUD hides the crosshair and lock-on ring; aiming needs both, so they come back while a weapon is in use.
  style.textContent = 'body.playing-hud #crosshair.fx:not([hidden]),body.playing-hud #reticle:not([hidden]){display:block!important}#crosshair.fx::before,#crosshair.fx::after{display:none}#crosshair.fx{width:0;height:0;margin:0;--gap:8px;--col:var(--fg)}' +
    '#crosshair.fx i{position:absolute;background:var(--col);box-shadow:0 0 3px #000}' +
    '#crosshair.fx .t{left:-1px;top:calc(-9px - var(--gap));width:2px;height:9px}#crosshair.fx .b{left:-1px;top:var(--gap);width:2px;height:9px}' +
    '#crosshair.fx .l{top:-1px;left:calc(-9px - var(--gap));width:9px;height:2px}#crosshair.fx .r{top:-1px;left:var(--gap);width:9px;height:2px}#crosshair.fx .c{left:-1px;top:-1px;width:2px;height:2px}' +
    '#crosshair.fx.dot i:not(.c){display:none}#crosshair.fx.dot .c{left:-2px;top:-2px;width:4px;height:4px;border-radius:50%}' +
    '#crosshair.fx.hostile{--col:#ff4d6d}' +
    '#crosshair.fx .x{position:absolute;left:-12px;top:-12px;width:24px;height:24px;opacity:0;--m:#fff;background:linear-gradient(45deg,transparent 45%,var(--m) 45% 55%,transparent 55%),linear-gradient(-45deg,transparent 45%,var(--m) 45% 55%,transparent 55%);-webkit-mask:radial-gradient(circle,transparent 4px,#000 5px);mask:radial-gradient(circle,transparent 4px,#000 5px)}' +
    '#crosshair.fx.hit .x{opacity:1}#crosshair.fx.head .x{--m:#ffd24a}#crosshair.fx.kill .x{--m:#ff3b5c;transform:scale(1.35)}' +
    '#fpTarget{position:fixed;left:50%;top:calc(50% + 30px);transform:translateX(-50%);z-index:3;pointer-events:none;text-align:center;font:500 11px var(--mono);color:var(--fg);text-shadow:0 1px 4px #000;white-space:nowrap}' +
    '#fpTarget div{width:72px;height:3px;margin:3px auto 0;background:rgba(0,0,0,.6)}#fpTarget i{display:block;height:100%;background:#ff4d6d}#fpTarget[hidden]{display:none}';
  document.head.appendChild(style);

  // what the bore line is resting on: nearest body along a ray, and whether it crosses the head
  const _v = new THREE.Vector3(), _dir = new THREE.Vector3(), _right = new THREE.Vector3(), _up = new THREE.Vector3();
  function pick(origin, dir, near, range) {
    let best = range, hit = null; S.pickHead = false;
    for (const e of enemies) {
      if (e.state === 'ko' || e.hidden || e.transitRide || !e.rig || !e.rig.root.visible) continue;
      chestOf(e, _v).sub(origin); const t = _v.dot(dir); if (t < near || t >= best) continue;
      _v.addScaledVector(dir, -t); const up = _v.y, side = Math.hypot(_v.x, _v.z); _v.y *= 0.55;
      if (_v.length() < 0.42 * e.scale && up > -1.3 * e.scale) { best = t; hit = e; S.pickHead = isHead(up, side, e.scale); }
    }
    return hit;
  }
  const isHead = (up, side, scale) => up > 0.34 * scale && side < 0.19 * scale;
  const spread = G => (P.ads > 0.6 ? G.ads : G.spread) * (1 + Math.hypot(P.vx, P.vz) * 0.06) + S.bloom;
  function shot(G) { S.bloom = Math.min(G.spread * 1.5 + 0.012, S.bloom + G.kick * 0.3 + 0.002); }
  function mark(head, kill) { S.markKind = kill ? 'kill' : head ? 'head' : ''; S.markUntil = performance.now() + (kill ? 300 : 150); }

  function hud() {
    const FPS = cam.fp && !P.car, G = GUNS[P.gunId] || GUNS.pistol, now = performance.now();
    crosshair.classList.toggle('head', now < S.markUntil && S.markKind === 'head'); crosshair.classList.toggle('kill', now < S.markUntil && S.markKind === 'kill');
    if (now < S.markUntil) crosshair.classList.add('hit');
    if (!FPS || !P.armed || P.state !== 'ok' || !game.inputOn) { S.hover = null; info.hidden = true; crosshair.classList.remove('hostile'); crosshair.style.setProperty('--gap', '8px'); return; }
    const gap = Math.tan(spread(G)) / Math.tan(camera.fov * Math.PI / 360) * innerHeight / 2;
    crosshair.style.setProperty('--gap', clamp(gap, 4, 70).toFixed(1) + 'px');
    if (++S.frame % 3 === 0) {
      camera.getWorldDirection(_dir); let e = pick(camera.position, _dir, 0.3, G.range);
      if (e && !losClear(P.x, P.z, e.x, e.z)) e = null;
      S.hover = e; S.hoverHead = !!e && S.pickHead;
    }
    const e = S.hover; crosshair.classList.toggle('hostile', !!e);
    if (e && e.state !== 'ko') {
      const who = (typeof CHAR_DB !== 'undefined' && CHAR_DB[e.char] && CHAR_DB[e.char].name) || (e.police ? 'Police' : 'Unknown');
      infoName.textContent = who + ' · ' + Math.round(Math.hypot(e.x - P.x, e.z - P.z)) + ' m' + (S.hoverHead ? ' · head' : '');
      infoHp.style.width = clamp((e.hp || 0) / (e.maxHp || 1) * 100, 0, 100) + '%'; info.hidden = false;
    } else info.hidden = true;
  }

  // gun metal picks up the studio reflections the characters use
  let shined = false;
  function shine() {
    if (shined) return; const env = typeof glbEnvMap === 'function' ? glbEnvMap() : null; if (!env) return; shined = true;
    VM.root.traverse(o => { if (o.isMesh && o.material.isMeshStandardMaterial && !o.material.transparent) { o.material.envMap = env; o.material.envMapIntensity = o.material.metalness > 0.3 ? 1.1 : 0.45; o.material.needsUpdate = true; } });
    brass.envMap = env; brass.needsUpdate = true;
  }

  // spent brass: a small pool, thrown from the ejection port, bouncing once on the floor
  const brass = new THREE.MeshStandardMaterial({ color: 0xcaa23c, metalness: 1, roughness: 0.28 }), casings = [];
  { const geo = new THREE.CylinderGeometry(0.006, 0.006, 0.03, 6); for (let i = 0; i < 14; i++) { const m = new THREE.Mesh(geo, brass); m.visible = false; m.frustumCulled = false; scene.add(m); casings.push({ m, v: new THREE.Vector3(), life: 0, floor: 0 }); } }
  let next = 0;
  function eject() {
    const c = casings[next++ % casings.length]; camera.getWorldDirection(_dir); _right.setFromMatrixColumn(camera.matrixWorld, 0); _up.setFromMatrixColumn(camera.matrixWorld, 1);
    c.m.position.copy(camera.position).addScaledVector(_dir, 0.36).addScaledVector(_right, 0.15 * (1 - P.ads) + 0.03).addScaledVector(_up, -0.13 * (1 - P.ads) - 0.03);
    c.v.copy(_right).multiplyScalar(1.3 + Math.random() * 0.8).addScaledVector(_up, 1.1 + Math.random() * 0.7).addScaledVector(_dir, -0.2 + Math.random() * 0.4); c.v.x += P.vx; c.v.z += P.vz;
    c.life = 1.5; c.floor = P.y + 0.012; c.m.visible = true; c.m.rotation.set(Math.random() * 3, Math.random() * 3, Math.random() * 3);
  }
  function tick(dt) {
    S.bloom *= Math.exp(-7 * dt); shine();
    if (!S.gripped && rig && rig.glb && rig.glb.grip) rig.glb.grip.Lk = null; S.gripped = false;   // the off hand lets go outside first person
    for (const c of casings) {
      if (c.life <= 0) continue; c.life -= dt; c.v.y -= 9.8 * dt; c.m.position.addScaledVector(c.v, dt); c.m.rotation.x += dt * 14; c.m.rotation.z += dt * 9;
      if (c.m.position.y < c.floor && c.v.y < 0) { c.m.position.y = c.floor; c.v.y *= -0.32; c.v.x *= 0.55; c.v.z *= 0.55; }
      if (c.life <= 0) c.m.visible = false;
    }
  }
  // the weapon trails the view a little, and drops to a carry when sprinting
  function pose(g, dt) {
    const dy = angDiff(cam.yaw, S.yaw), dp = cam.pitch - S.pitch, k = 1 - P.ads * 0.8; S.yaw = cam.yaw; S.pitch = cam.pitch;
    S.swayX += (clamp(dy * 0.9, -0.035, 0.035) * k - S.swayX) * damp(9, dt); S.swayY += (clamp(dp * 0.9, -0.03, 0.03) * k - S.swayY) * damp(9, dt);
    const sprinting = Math.hypot(P.vx, P.vz) > CFG.sprintSpeed * 0.8 && P.ads < 0.2 && !(P.vmKick > 0.15) && !(P.reloadT > 0) ? 1 : 0; S.sprint += (sprinting - S.sprint) * damp(8, dt);
    g.position.x += S.swayX - S.sprint * 0.04; g.position.y += S.swayY - S.sprint * 0.05;
    const carry = 1 - P.ads;                                                   // held close and angled in toward the centre of the view, squaring up behind the sight when aiming
    g.rotation.y += -S.swayX * 2.2 + S.sprint * 0.5 + carry * 0.1; g.rotation.x += S.swayY * 2 - S.sprint * 0.22; g.rotation.z += S.swayX * 1.4 + carry * 0.05;
    g.scale.setScalar(1 + carry * 0.16);
    // the weapon rides the body: it bobs with each step, dips on landing, lags in the air, and breathes when still
    const fs = FP.S, calm = 1 - 0.85 * P.ads, air = P.grounded ? 0 : clamp(P.vy * 0.0028, -0.022, 0.022);
    g.position.y += (Math.sin(fs.bob * 2) * 0.006 * fs.bobAmt + Math.sin(performance.now() / 660) * 0.0016) * calm + fs.dip * 0.4 - air; g.position.x += Math.cos(fs.bob) * 0.0045 * fs.bobAmt * calm; g.rotation.z += fs.roll * 1.6; g.rotation.x += fs.dip * 0.5 - air * 1.5;
    if (g === VM.guns.pistol) { g.position.x -= carry * 0.045; g.position.y += carry * 0.04; g.position.z += carry * 0.03; }   // a handgun is held up and nearer the centre, in both hands
  }
  // Hands on the weapon: two-bone reach for each arm of the player's own body, solved against the gun after the
  // camera has moved, so the wrists sit on the grip and the handguard instead of beside a floating gun.
  const WRIST = { m4: [[0.004, -0.15, 0.16], [-0.006, -0.085, -0.12]], long: [[0, -0.09, 0.118], [-0.005, -0.075, -0.1]], short: [[0, -0.09, 0.118], [-0.005, -0.08, -0.06]], pistol: [[0.003, -0.125, 0.11], [-0.04, -0.125, 0.085]], knife: [[0, -0.012, 0.1], null] };
  const _a = new THREE.Vector3(), _e = new THREE.Vector3(), _w = new THREE.Vector3(), _t = new THREE.Vector3(), _p = new THREE.Vector3(), _q = new THREE.Vector3(), _w2 = new THREE.Vector3();
  const _twist = new THREE.Quaternion(), goals = [new THREE.Vector3(), new THREE.Vector3()], aims = [new THREE.Vector3(), new THREE.Vector3()];
  function reach(side, target, pole) {
    const B = rig.bones, M = rig.glb && rig.glb.M, r = side === 'Right' ? 'R' : 'L', mA = M && M['upperArm' + r], mF = M && M['foreArm' + r], mH = M && M['hand' + r];
    let l1, l2;
    if (mA && mF && mH) { mA.getWorldPosition(_a); mF.getWorldPosition(_e); mH.getWorldPosition(_w2); l1 = _a.distanceTo(_e); l2 = _e.distanceTo(_w2); }     // the visible model's real arm
    else { const sc = rig.root.scale.y || 1; B[side + 'Arm'].getWorldPosition(_a); l1 = B[side + 'ForeArm'].position.length() * sc; l2 = B[side + 'Hand'].position.length() * sc; }
    if (!(l1 > 0.01 && l2 > 0.01)) return;
    _t.copy(target).sub(_a); const d = Math.min(_t.length(), (l1 + l2) * 0.995); if (d < 0.02) return; _t.normalize();
    const x = (l1 * l1 - l2 * l2 + d * d) / (2 * d), h = Math.sqrt(Math.max(0, l1 * l1 - x * x));
    _p.copy(pole).addScaledVector(_t, -pole.dot(_t)).normalize();
    _e.copy(_t).multiplyScalar(x).addScaledVector(_p, h);                       // shoulder -> elbow
    _q.copy(_t).multiplyScalar(d).sub(_e);                                      // elbow -> wrist
    aimBone(rig, side + 'Arm', side + 'ForeArm', _e, 1); aimBone(rig, side + 'ForeArm', side + 'Hand', _q, 1);
    B[side + 'Hand'].quaternion.set(0, 0, 0, 1);
  }
  function grip(g, id) {
    if (!rig || !rig.mocap || !rig.root.visible || P.state !== 'ok') return;
    const spots = WRIST[id === 'knife' ? 'knife' : id === 'pistol' ? 'pistol' : id === 'm4' ? 'm4' : id === 'uzi' || id === 'aa12' ? 'short' : 'long'];
    g.updateWorldMatrix(true, false); rig.root.updateMatrixWorld(true);
    _right.setFromMatrixColumn(camera.matrixWorld, 0); _up.setFromMatrixColumn(camera.matrixWorld, 1);
    if (spots[1]) { _twist.setFromAxisAngle(_up.set(0, 1, 0), -0.42 * (1 - P.ads * 0.4)); rig.bones.Spine1.quaternion.premultiply(_twist); rig.root.updateMatrixWorld(true); _up.setFromMatrixColumn(camera.matrixWorld, 1); }   // square the off shoulder up to the weapon
    const M = rig.glb && rig.glb.M, poles = [_dir.copy(_right).multiplyScalar(0.55).addScaledVector(_up, -1).clone(), _dir.copy(_right).multiplyScalar(-0.6).addScaledVector(_up, -1).clone()];
    if (rig.glb && rig.glb.grip) rig.glb.grip.Lk = spots[1] ? 'wrap' : null; S.gripped = true;
    for (let k = 0; k < 2; k++) {
      const spot = spots[k]; if (!spot) continue;
      const side = k ? 'Left' : 'Right', wrist = M && M['hand' + (k ? 'L' : 'R')], goal = goals[k].copy(g.localToWorld(_v.set(spot[0], spot[1], spot[2]))), aim = aims[k].copy(goal);
      // The model's arm does not match the motion rig bone for bone, so close the remaining gap over a few passes.
      for (let pass = 0; pass < 3; pass++) {
        reach(side, aim, poles[k]);
        if (!rig.glb || !wrist) break;
        updateGLBCharacter(rig); wrist.getWorldPosition(_w); if (_w.distanceToSquared(goal) < 1e-5) break;
        aim.add(goal).sub(_w);
      }
    }
    if (rig.glb) updateGLBCharacter(rig);
    MOTION.end(rig);
  }
  return { S, pick, isHead, spread, shot, mark, hud, eject, tick, pose, grip };
})();
