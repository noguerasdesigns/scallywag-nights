// ==== ARSENAL BEGIN ====
// ---------- Arsenal: pistol, M4 (holographic sight), Uzi, AK-47, M249 SAW, AA-12. First-person viewmodels with aim-down-sights,
// semi/full auto (L), recoil, louder shots, and weapon pickups around the city. Keys 2/4/5/6/7/8 or the mouse wheel (first person) switch guns. ----------
const GUNS = {
  pistol: { n: 'Pistol', key: 'Digit2', rate: 0.17, dmg: 16, mag: 12, reload: 1.2, spread: 0.018, ads: 0.006, kick: 0.018, range: 40, modes: ['semi'], adsFov: 60, snd: 'pistol', col: 0xdfe6ee },
  m4: { n: 'M4 Carbine', key: 'Digit5', rate: 0.085, dmg: 19, mag: 30, reload: 1.9, spread: 0.022, ads: 0.0015, kick: 0.012, range: 80, modes: ['auto', 'semi'], adsFov: 54, snd: 'm4', col: 0x3a8bff },
  uzi: { n: 'Uzi', key: 'Digit4', rate: 0.065, dmg: 10, mag: 32, reload: 1.5, spread: 0.04, ads: 0.016, kick: 0.009, range: 40, modes: ['auto', 'semi'], adsFov: 60, snd: 'uzi', col: 0x39ff88 },
  ak: { n: 'AK-47', key: 'Digit6', rate: 0.105, dmg: 26, mag: 30, reload: 2.2, spread: 0.03, ads: 0.004, kick: 0.02, range: 75, modes: ['auto', 'semi'], adsFov: 52, snd: 'ak', col: 0xffb020 },
  saw: { n: 'M249 SAW', key: 'Digit7', rate: 0.075, dmg: 21, mag: 100, reload: 3.4, spread: 0.034, ads: 0.008, kick: 0.014, range: 80, modes: ['auto'], adsFov: 52, snd: 'saw', col: 0xff3355 },
  sniper: { n: 'Barrett M82 Sniper', key: 'Digit9', rate: 0.85, dmg: 160, mag: 10, reload: 3.0, spread: 0.06, ads: 0.0, kick: 0.06, range: 300, modes: ['semi'], adsFov: 12, snd: 'ak', col: 0xc0c8ff, scope: true },
  aa12: { n: 'AA-12 Shotgun', key: 'Digit8', rate: 0.24, dmg: 11, pellets: 8, mag: 20, reload: 2.6, spread: 0.075, ads: 0.05, kick: 0.03, range: 28, modes: ['auto', 'semi'], adsFov: 60, snd: 'aa12', col: 0xff8a1e },
};
const GUN_ORDER = ['pistol', 'm4', 'uzi', 'ak', 'saw', 'aa12', 'sniper'];
function resetArsenal() {
  P.arsenal = { pistol: { mag: 12, reserve: 36, mode: 0 }, m4: { mag: 30, reserve: 90, mode: 0 } }; P.gunId = 'pistol'; P.magBonus = 0; P.trigLatch = false; P.recoilAcc = 0; P.vmKick = 0; P.ads = 0;
  const was = P.armed; switchGun('m4', true); P.armed = was;
}
function switchGun(id, quiet) {
  if (!P.arsenal || !P.arsenal[id]) return;
  if (P.gunId && P.arsenal[P.gunId]) { P.arsenal[P.gunId].mag = P.mag; P.arsenal[P.gunId].reserve = P.reserve; }
  const G = GUNS[id], A = P.arsenal[id]; P.gunId = id; P.magSize = G.mag + (P.magBonus || 0); P.mag = Math.min(A.mag, P.magSize); P.reserve = A.reserve;
  WEAPON.rate = G.rate; WEAPON.reload = G.reload; WEAPON.range = G.range; P.reloadT = 0; P.fireCool = Math.max(P.fireCool, 0.25); P.armed = true;
  if (!quiet) { SFX.click(); showBanner(G.n, G.modes.length > 1 ? (G.modes[A.mode] === 'auto' ? 'Full auto' : 'Semi-auto') + ' · L switches' : G.modes[0] === 'auto' ? 'Full auto' : 'Semi-auto'); }
}
function cycleGun(d) { const own = GUN_ORDER.filter(g => P.arsenal && P.arsenal[g]); if (!own.length) return; let i = own.indexOf(P.gunId); i = (i + d + own.length) % own.length; switchGun(own[i]); }
function gunMode() { const G = GUNS[P.gunId || 'pistol'], A = P.arsenal && P.arsenal[P.gunId]; return G.modes[A ? A.mode % G.modes.length : 0]; }
const _gr = new THREE.Vector3(), _gu = new THREE.Vector3(), _gd = new THREE.Vector3();
const _fire0 = fire;
fire = function () {
  if (!P.arsenal) resetArsenal();
  const G = GUNS[P.gunId] || GUNS.pistol;
  if (gunMode() === 'semi') { if (P.trigLatch) return; }
  if (P.fireCool > 0 || P.reloadT > 0) return;
  P.trigLatch = true;
  if (P.mag <= 0 && P.reserve <= 0) { knifeAttack(); return; }
  if (P.mag <= 0) { P.fireCool = 0.3; if (P.reserve > 0) startReload(); else SFX.empty(); return; }
  const FPS = cam.fp && !P.car;
  if (!FPS && !P.aiming && !WEAPON.target) { const c = candidates()[0]; if (c && Math.hypot(c.x - P.x, c.z - P.z) < 22) WEAPON.target = c; }
  P.aimHold = 0.7; P.mag--; P.fireCool = G.rate; P.recoil = 1; P.vmKick = 1;
  if (FPS && VM.muzzle && VM.root.visible) VM.muzzle.getWorldPosition(gB);
  else if (rig.gun) { rig.root.updateMatrixWorld(true); rig.gun.localToWorld(gB.copy(MUZZLE)); }
  else gB.set(P.x + Math.sin(P.yaw) * 0.5, P.y + 1.45, P.z + Math.cos(P.yaw) * 0.5);
  const T = FPS ? null : WEAPON.target, hit = { dmg: G.dmg * P.gunMul, stun: 0.22, knock: G.pellets ? 0.9 : 1.6, gun: true };
  const shots = G.pellets || 1;
  for (let k = 0; k < shots; k++) {
    const end = gC; let hitE = null;
    if (T) {
      chestOf(T, end);
      const d = Math.hypot(T.x - P.x, T.z - P.z), p = clamp(1.08 - d / (G.range * 1.1) - Math.hypot(P.vx, P.vz) * 0.04 - G.spread * 2, 0.35, 0.97);
      if (Math.random() < p) hitE = T; else { end.x += (Math.random() - 0.5) * 1.6; end.y += (Math.random() - 0.2) * 0.8; end.z += (Math.random() - 0.5) * 1.6; }
    } else {
      camera.updateMatrixWorld(); camera.getWorldDirection(_gd); _gr.setFromMatrixColumn(camera.matrixWorld, 0); _gu.setFromMatrixColumn(camera.matrixWorld, 1);
      const sp = (P.ads > 0.6 ? G.ads : G.spread) * (1 + Math.hypot(P.vx, P.vz) * 0.06), a = Math.random() * 6.283, r = Math.sqrt(Math.random()) * sp;
      gA.copy(_gd).addScaledVector(_gr, Math.cos(a) * r).addScaledVector(_gu, Math.sin(a) * r).normalize();
      const o = camera.position, near = FPS ? 0.3 : o.distanceTo(gB) * 0.5; let best = G.range + 10;
      for (const e of enemies) {
        if (e.state === 'ko') continue;
        chestOf(e, end).sub(o); const t = end.dot(gA); if (t < near) continue;
        const off = end.addScaledVector(gA, -t), up = off.y; off.y *= 0.55;                         // the whole body counts, not just the chest
        if (off.length() < 0.42 * e.scale && up > -1.3 * e.scale && t < best) { best = t; hitE = e; }
      }
      for (let t = near; t < best; t += 0.5) { const x = o.x + gA.x * t, y = o.y + gA.y * t, z = o.z + gA.z * t; if (y < 0.05 || inSolid(x, y, z)) { best = t; hitE = null; break; } }
      end.copy(o).addScaledVector(gA, best);
    }
    if (hitE && !losClear(P.x, P.z, hitE.x, hitE.z)) hitE = null;
    if (hitE) { const dx = hitE.x - P.x, dz = hitE.z - P.z, dl = Math.hypot(dx, dz) || 1; hurtEnemy(hitE, hit, dx / dl, dz / dl); burst(end.x, end.y, end.z, dx / dl, dz / dl, 0xb01818, 6); P.hitMarkT = performance.now() + 140; }
    else burst(end.x, end.y, end.z, 0, 0, 0xffe08a, 3);
    if (k < 2) tracer(gB, end);
  }
  muzzleFlash.position.copy(gB); flashLight.position.copy(gB); flashT = 0.05;
  cam.shake = Math.max(cam.shake, FPS ? 0.03 : 0.07); SFX.gun(G.snd);
  if (FPS) { const k = G.kick * (P.ads > 0.6 ? 0.7 : 1); cam.pitch -= k; cam.yaw += (Math.random() - 0.5) * k * 0.6; P.recoilAcc = (P.recoilAcc || 0) + k * 0.75; }
  if (P.mag === 0 && P.reserve > 0) startReload();
};

// ---------- out of ammo: the knife ----------
function knifeAttack() {
  P.fireCool = 0.42; P.vmKick = 1; P.knifeT = 0.3; SFX.knife && SFX.knife();
  const fx = Math.sin(P.yaw), fz = Math.cos(P.yaw); let best = null, bd = 2.6;
  const ax = cam.fp ? -Math.sin(cam.yaw) : fx, az = cam.fp ? -Math.cos(cam.yaw) : fz;
  for (const e of enemies) { if (e.state === 'ko') continue; const dx = e.x - P.x, dz = e.z - P.z, d = Math.hypot(dx, dz); if (d < bd && (dx * ax + dz * az) / (d || 1) > 0.35) { bd = d; best = e; } }
  if (best) { const dx = best.x - P.x, dz = best.z - P.z, dl = Math.hypot(dx, dz) || 1; hurtEnemy(best, { dmg: 38 * (P.dmgMul || 1), stun: 0.45, knock: 1.2 }, dx / dl, dz / dl); burst(best.x, best.y + 1.2, best.z, dx / dl, dz / dl, 0xb01818, 10); P.hitMarkT = performance.now() + 140; }
  if (!cam.fp && P.yaw !== undefined && best) P.yaw = Math.atan2(best.x - P.x, best.z - P.z);
}
// ---------- loot: taking down a rival (or a cop) pays cash and ammo ----------
const LOOT = (() => { const d = document.createElement('div'); d.id = 'loot'; document.body.appendChild(d); const st = document.createElement('style');
  st.textContent = '#loot{position:fixed;right:24px;top:42%;z-index:4;pointer-events:none;display:flex;flex-direction:column;gap:4px;align-items:flex-end}#loot div{font:700 18px "Barlow Condensed",sans-serif;color:#ffd36a;text-shadow:0 1px 6px #000;letter-spacing:.04em;animation:lootUp 1.8s ease-out forwards}@keyframes lootUp{0%{opacity:0;transform:translateY(8px)}12%{opacity:1;transform:none}80%{opacity:1}100%{opacity:0;transform:translateY(-10px)}}';
  document.head.appendChild(st); return d; })();
const _ko0 = koEnemy;
koEnemy = function (e) {
  _ko0(e);
  const rival = e.police || (e.gang && (typeof P.gi !== 'number' || e.gi !== P.gi));
  if (!rival) return;
  if (!P.arsenal) resetArsenal();
  const cash = 20 + Math.floor(Math.random() * 41) + Math.round(e.cash || 0), G = GUNS[P.gunId] || GUNS.pistol, rounds = Math.max(6, Math.round(G.mag * 0.5));
  e.cash = 0; P.cash = (P.cash || 0) + cash; P.reserve += rounds;
  const n = document.createElement('div'); n.textContent = '+$' + cash + '   +' + rounds + ' ' + G.n + ' rounds'; LOOT.appendChild(n); setTimeout(() => n.remove(), 1900);
};
// ---------- first-person viewmodels ----------
const VM = { root: new THREE.Group(), guns: {}, muzzle: null, flash: null, reticle: null, t: 0 };
scene.add(VM.root); VM.root.visible = false;
(function buildViewmodels() {
  const M = (c, o = {}) => new THREE.MeshStandardMaterial(Object.assign({ color: c, roughness: 0.45, metalness: 0.55 }, o));
  const blk = M(0x16171a), dark = M(0x2a2c31), fde = M(0x8a7a5c, { metalness: 0.1, roughness: 0.7 }), wood = M(0x6b3a1e, { metalness: 0.05, roughness: 0.6 }), steel = M(0x7a7f87, { metalness: 0.9, roughness: 0.3 });
  const glass = new THREE.MeshStandardMaterial({ color: 0x9fd8ff, roughness: 0.05, metalness: 0.2, transparent: true, opacity: 0.18, depthWrite: false });
  function part(g, mat, x, y, z, w, h, d, rx = 0) { const m = new THREE.Mesh(new THREE.BoxGeometry(w, h, d), mat); m.position.set(x, y, z); m.rotation.x = rx; g.add(m); return m; }
  function tube(g, mat, x, y, z, r, len, r2) { const m = new THREE.Mesh(new THREE.CylinderGeometry(r2 === undefined ? r : r2, r, len, 12), mat); m.rotation.x = Math.PI / 2; m.position.set(x, y, z); g.add(m); return m; }
  function muzzleAt(g, z) { const o = new THREE.Object3D(); o.position.set(0, 0, z); g.add(o); g.userData.muzzle = o; }
  // gun axes: bore along -Z, origin at the bore line above the grip; sizes are true-to-life-ish metres
  { const g = new THREE.Group(); VM.guns.m4 = g;                      // M4 carbine with EOTech-style holographic sight
    part(g, blk, 0, -0.012, -0.02, 0.034, 0.05, 0.25);                 // upper receiver
    part(g, blk, 0, -0.05, 0.0, 0.03, 0.04, 0.2);                      // lower receiver
    part(g, blk, 0, -0.1, -0.07, 0.03, 0.12, 0.06, -0.18);             // magazine (slight curve)
    part(g, blk, 0, -0.16, -0.085, 0.03, 0.04, 0.06, -0.35);
    part(g, blk, 0, -0.085, 0.07, 0.028, 0.09, 0.035, 0.32);          // pistol grip
    part(g, dark, 0, -0.06, 0.03, 0.006, 0.03, 0.045);                 // trigger guard
    part(g, dark, 0, 0.0, -0.27, 0.046, 0.05, 0.25);                   // quad-rail handguard
    for (let k = 0; k < 10; k++) part(g, blk, 0, 0.027, -0.165 - k * 0.022, 0.024, 0.006, 0.012); // top rail teeth
    tube(g, steel, 0, 0.0, -0.46, 0.008, 0.16); tube(g, blk, 0, 0.0, -0.545, 0.012, 0.04);       // barrel + flash hider
    part(g, blk, 0, 0.035, -0.37, 0.012, 0.05, 0.012);                 // front sight post
    tube(g, dark, 0, -0.03, 0.17, 0.02, 0.17); part(g, blk, 0, -0.035, 0.27, 0.04, 0.075, 0.07);   // buffer tube + stock
    part(g, dark, 0.02, -0.005, 0.03, 0.01, 0.012, 0.03);             // charging handle / forward assist
    // holographic sight on the receiver rail: window centre at y = 0.07, z = -0.06
    const SY = 0.07, SZ = -0.06; g.userData.sightY = SY; g.userData.sightZ = SZ;
    part(g, blk, 0, 0.03, SZ, 0.04, 0.016, 0.085);                     // base
    part(g, blk, -0.024, SY, SZ, 0.008, 0.05, 0.085); part(g, blk, 0.024, SY, SZ, 0.008, 0.05, 0.085);   // side walls of the hood
    part(g, blk, 0, SY + 0.028, SZ, 0.056, 0.008, 0.085);              // hood top
    part(g, blk, 0.031, 0.045, SZ + 0.01, 0.012, 0.022, 0.05);         // battery / buttons
    const gl = part(g, glass, 0, SY, SZ - 0.04, 0.04, 0.046, 0.002); gl.renderOrder = 5;
    const ret = new THREE.Mesh(new THREE.PlaneGeometry(0.03, 0.03), new THREE.MeshBasicMaterial({ map: textCanvas(128, 128, (c, w, h) => {
      c.clearRect(0, 0, w, h); c.strokeStyle = '#ff2a2a'; c.fillStyle = '#ff2a2a'; c.shadowColor = '#ff0000'; c.shadowBlur = 6; c.lineWidth = 5;
      c.beginPath(); c.arc(64, 64, 46, 0, 6.283); c.stroke(); c.beginPath(); c.arc(64, 64, 5, 0, 6.283); c.fill();
      for (const [x, y] of [[64, 10], [64, 118], [10, 64], [118, 64]]) { c.beginPath(); c.arc(x, y, 4, 0, 6.283); c.fill(); }
    }), transparent: true, depthWrite: false, blending: THREE.AdditiveBlending }));
    ret.position.set(0, SY, SZ - 0.035); ret.renderOrder = 6; g.add(ret); g.userData.reticle = ret;
    muzzleAt(g, -0.57);
  }
  { const g = new THREE.Group(); VM.guns.pistol = g;                  // compact pistol
    part(g, blk, 0, 0, -0.06, 0.03, 0.035, 0.19); part(g, dark, 0, -0.03, -0.05, 0.028, 0.03, 0.16);
    part(g, blk, 0, -0.08, 0.005, 0.028, 0.1, 0.04, 0.25); part(g, dark, 0, 0.022, -0.14, 0.006, 0.01, 0.006); part(g, dark, 0, 0.022, 0.02, 0.016, 0.01, 0.006);
    muzzleAt(g, -0.16); g.userData.sightY = 0.026; g.userData.sightZ = 0.0;
  }
  { const g = new THREE.Group(); VM.guns.uzi = g;                     // Uzi: boxy receiver, grip magazine
    part(g, blk, 0, -0.01, -0.06, 0.045, 0.06, 0.26); part(g, blk, 0, -0.1, 0.0, 0.03, 0.15, 0.04, 0.1); tube(g, steel, 0, -0.005, -0.21, 0.009, 0.06);
    part(g, dark, 0, 0.026, -0.06, 0.012, 0.012, 0.2); part(g, dark, 0, -0.03, 0.12, 0.012, 0.012, 0.16); muzzleAt(g, -0.24); g.userData.sightY = 0.035; g.userData.sightZ = 0.0;
  }
  { const g = new THREE.Group(); VM.guns.ak = g;                      // AK-47: wood furniture, banana magazine
    part(g, steel, 0, -0.01, -0.02, 0.036, 0.055, 0.28); part(g, wood, 0, -0.008, -0.25, 0.042, 0.048, 0.2); part(g, wood, 0, 0.022, -0.25, 0.03, 0.02, 0.18);
    tube(g, steel, 0, 0.0, -0.43, 0.009, 0.18); part(g, steel, 0, 0.035, -0.47, 0.01, 0.05, 0.012); part(g, steel, 0, 0.03, -0.08, 0.012, 0.02, 0.02);
    part(g, steel, 0, -0.1, -0.07, 0.03, 0.13, 0.055, -0.3); part(g, steel, 0, -0.175, -0.11, 0.03, 0.06, 0.05, -0.55);
    part(g, wood, 0, -0.08, 0.08, 0.03, 0.09, 0.035, 0.3); part(g, wood, 0, -0.04, 0.24, 0.035, 0.07, 0.18, -0.08); muzzleAt(g, -0.53); g.userData.sightY = 0.04; g.userData.sightZ = -0.08;
  }
  { const g = new THREE.Group(); VM.guns.saw = g;                     // M249: box magazine, carry handle, bipod
    part(g, fde, 0, -0.005, -0.03, 0.05, 0.07, 0.3); part(g, blk, 0, 0.0, -0.27, 0.05, 0.05, 0.2); tube(g, steel, 0, 0.0, -0.47, 0.011, 0.22);
    part(g, fde, 0.05, -0.08, -0.04, 0.07, 0.1, 0.1); part(g, blk, 0, 0.055, -0.06, 0.012, 0.03, 0.12); part(g, blk, 0, 0.03, -0.42, 0.012, 0.04, 0.012);
    part(g, blk, 0, -0.08, 0.09, 0.03, 0.09, 0.035, 0.3); part(g, fde, 0, -0.03, 0.25, 0.04, 0.08, 0.18); part(g, blk, 0.012, -0.05, -0.4, 0.006, 0.06, 0.006); part(g, blk, -0.012, -0.05, -0.4, 0.006, 0.06, 0.006);
    muzzleAt(g, -0.59); g.userData.sightY = 0.05; g.userData.sightZ = -0.02;
  }
  { const g = new THREE.Group(); VM.guns.aa12 = g;                    // AA-12: chunky body, drum magazine
    part(g, blk, 0, -0.005, -0.06, 0.055, 0.075, 0.38); tube(g, blk, 0, 0.005, -0.31, 0.02, 0.14); part(g, blk, 0, 0.05, -0.06, 0.015, 0.025, 0.3);
    const drum = new THREE.Mesh(new THREE.CylinderGeometry(0.075, 0.075, 0.05, 18), dark); drum.rotation.z = Math.PI / 2; drum.position.set(0, -0.11, -0.08); g.add(drum);
    part(g, blk, 0, -0.09, 0.1, 0.03, 0.09, 0.035, 0.3); part(g, blk, 0, -0.02, 0.25, 0.045, 0.08, 0.16); muzzleAt(g, -0.39); g.userData.sightY = 0.065; g.userData.sightZ = -0.02;
  }
  { const g = new THREE.Group(); VM.guns.sniper = g;                  // Barrett: long receiver, muzzle brake, big scope, bipod
    part(g, blk, 0, -0.01, -0.05, 0.05, 0.075, 0.42); tube(g, steel, 0, 0.0, -0.5, 0.013, 0.42); part(g, blk, 0, 0.0, -0.72, 0.05, 0.035, 0.07);
    part(g, blk, 0, -0.1, -0.02, 0.035, 0.11, 0.07, -0.1); part(g, blk, 0, -0.08, 0.13, 0.03, 0.09, 0.035, 0.3); part(g, blk, 0, -0.03, 0.3, 0.045, 0.09, 0.2);
    tube(g, dark, 0, 0.075, -0.06, 0.022, 0.32); tube(g, dark, 0, 0.075, -0.24, 0.032, 0.06, 0.022); tube(g, dark, 0, 0.075, 0.12, 0.028, 0.05, 0.022);
    part(g, blk, 0, 0.045, -0.12, 0.014, 0.03, 0.02); part(g, blk, 0, 0.045, 0.02, 0.014, 0.03, 0.02);
    part(g, blk, 0.015, -0.06, -0.4, 0.006, 0.09, 0.006); part(g, blk, -0.015, -0.06, -0.4, 0.006, 0.09, 0.006);
    muzzleAt(g, -0.76); g.userData.sightY = 0.075; g.userData.sightZ = 0.0;
  }
  { const g = new THREE.Group(); VM.guns.knife = g;                   // combat knife
    part(g, steel, 0, 0.0, -0.13, 0.006, 0.03, 0.17); part(g, steel, 0, 0.008, -0.225, 0.005, 0.016, 0.03); part(g, blk, 0, 0.0, -0.035, 0.05, 0.012, 0.012);
    part(g, blk, 0, -0.005, 0.03, 0.022, 0.03, 0.11); muzzleAt(g, -0.2); g.userData.sightY = 0.0; g.userData.sightZ = 0.0;
  }
  for (const id in VM.guns) { const g = VM.guns[id]; g.visible = false; g.traverse(o => { if (o.isMesh) { o.castShadow = false; o.frustumCulled = false; } }); VM.root.add(g); }
  // muzzle flash: two crossed additive quads
  const fm = new THREE.MeshBasicMaterial({ map: textCanvas(64, 64, (c, w, h) => { const gr = c.createRadialGradient(32, 32, 0, 32, 32, 32); gr.addColorStop(0, 'rgba(255,250,220,1)'); gr.addColorStop(0.3, 'rgba(255,190,80,0.9)'); gr.addColorStop(1, 'rgba(255,120,20,0)'); c.fillStyle = gr; c.fillRect(0, 0, w, h); }), transparent: true, depthWrite: false, blending: THREE.AdditiveBlending, side: THREE.DoubleSide });
  VM.flash = new THREE.Group(); for (const r of [0, Math.PI / 2]) { const q = new THREE.Mesh(new THREE.PlaneGeometry(0.09, 0.2), fm); q.rotation.set(Math.PI / 2, 0, r); q.position.z = -0.08; VM.flash.add(q); }
  const face = new THREE.Mesh(new THREE.PlaneGeometry(0.12, 0.12), fm); VM.flash.add(face); VM.flash.visible = false;
})();
const SCOPE = (() => { const d = document.createElement('div'); d.id = 'scope'; d.hidden = true; document.body.appendChild(d);
  const st = document.createElement('style'); st.textContent = '#scope{position:fixed;inset:0;z-index:3;pointer-events:none;background:radial-gradient(circle at 50% 50%, rgba(0,0,0,0) 0, rgba(0,0,0,0) 33vmin, #000 33.4vmin)}#scope[hidden]{display:none}#scope:before,#scope:after{content:"";position:absolute;background:#000}#scope:before{left:50%;top:17vmin;bottom:17vmin;width:2px;margin-left:-1px;background:linear-gradient(#000 0 40%,rgba(0,0,0,.85) 40% 49.6%,transparent 49.6% 50.4%,rgba(0,0,0,.85) 50.4% 60%,#000 60%)}#scope:after{top:50%;left:calc(50% - 33vmin);right:calc(50% - 33vmin);height:2px;margin-top:-1px;background:linear-gradient(90deg,#000 0 40%,rgba(0,0,0,.85) 40% 49.6%,#ff2a2a 49.6% 50.4%,rgba(0,0,0,.85) 50.4% 60%,#000 60%)}';
  document.head.appendChild(st); return d; })();
const _vmQ = new THREE.Quaternion(), _vmE = new THREE.Euler();
function updateViewmodel(dt) {
  if (!P.arsenal) resetArsenal();
  const held = game.inputOn && (keys.KeyF || WEAPON.mouseFire || WEAPON.touchFire); if (!held) P.trigLatch = false;
  if (P.recoilAcc > 0) { const r = P.recoilAcc * Math.min(1, dt * 7); cam.pitch += r; P.recoilAcc -= r; }   // muzzle settles back most of the way
  P.vmKick = (P.vmKick || 0) * Math.exp(-16 * dt);
  const FPS = cam.fp && !P.car && !(typeof TR !== 'undefined' && TR.ride), show = FPS && P.armed && P.state === 'ok' && !P.inside;
  if (rig.gun && FPS) rig.gun.visible = false;
  const scoped = show && GUNS[P.gunId] && GUNS[P.gunId].scope && P.ads > 0.85; SCOPE.hidden = !scoped;
  VM.root.visible = show && !scoped; if (!show || scoped) { VM.flash.visible = false; if (scoped) { VM.root.position.copy(camera.position); VM.root.quaternion.copy(camera.quaternion); } if (!show) return; }
  const id = (P.mag <= 0 && P.reserve <= 0) ? 'knife' : (P.gunId || 'pistol');
  for (const k in VM.guns) VM.guns[k].visible = k === id;
  const g = VM.guns[id], G = GUNS[id] || GUNS.pistol;
  if (VM.flash.parent !== g.userData.muzzle) g.userData.muzzle.add(VM.flash);
  VM.muzzle = g.userData.muzzle; VM.flash.visible = flashT > 0; VM.flash.rotation.z = Math.random() * 3;
  const adsWant = (WEAPON.mouseAim || keys.KeyE) && P.reloadT <= 0 ? 1 : 0; P.ads += (adsWant - P.ads) * damp(14, dt);
  VM.t += dt * Math.hypot(P.vx, P.vz);
  const bob = (1 - P.ads * 0.85), bx = Math.sin(VM.t * 1.6) * 0.008 * bob, by = Math.abs(Math.cos(VM.t * 1.6)) * 0.007 * bob;
  const sy = g.userData.sightY, sz = g.userData.sightZ;
  const hip = [0.15, -0.17, -0.44], ads = [0, -sy, -0.36];        // ADS: sight window (or iron sights) on the camera axis
  const rl = P.reloadT > 0 ? Math.sin(Math.min(1, (WEAPON.reload - P.reloadT) / WEAPON.reload) * Math.PI) : 0;
  const x = hip[0] + (ads[0] - hip[0]) * P.ads + bx, y = hip[1] + (ads[1] - hip[1]) * P.ads - by - rl * 0.12, z = hip[2] + (ads[2] - hip[2]) * P.ads + P.vmKick * 0.035;
  g.position.set(x, y, z - (id === 'm4' ? sz + 0.06 : 0) * P.ads * 0);
  if (id === 'knife') { const k = Math.max(0, P.knifeT || 0) / 0.3; P.knifeT = (P.knifeT || 0) - dt; g.position.set(0.16 - k * 0.2, -0.14 + k * 0.05, -0.3 - k * 0.12); g.rotation.set(-0.3 - k * 0.6, 0.3 + k * 1.2, -0.6 + k * 0.9); }
  else g.rotation.set(P.vmKick * 0.07 + rl * 0.6, (1 - P.ads) * 0.06, (1 - P.ads) * 0.03 - rl * 0.4);
  if (g.userData.reticle) g.userData.reticle.visible = true;
  VM.root.position.copy(camera.position); VM.root.quaternion.copy(camera.quaternion);
}
// ---------- weapon pickups around the city ----------
const PICKS = [];
(function placePickups() {
  const spots = [[-1, -1, 1, 1, 'uzi'], [1, -1, -1, 1, 'ak'], [-1, 1, 1, -1, 'aa12'], [1, 1, -1, -1, 'saw'], [0, -2, 1, 1, 'ak'], [-2, 0, 1, -1, 'uzi'], [2, 0, -1, 1, 'aa12'],
    [0, 2, -1, -1, 'saw'], [-2, -2, 1, 1, 'm4'], [2, 2, -1, -1, 'm4'], [-2, 2, 1, -1, 'ak'], [2, -2, -1, 1, 'uzi'], [0, 0, 1, -1, 'ammo'], [-1, 0, -1, 1, 'ammo'], [1, 0, 1, 1, 'ammo'], [0, -1, -1, -1, 'ammo']];
  const ROOF = [[43.7, 104.0, 64, 'sniper'], [104.0, -52.0, 64, 'ammo'], [-52.0, -7.8, 56, 'ammo'], [104.0, 104.0, 64, 'ammo'], [-112.4, 104.0, 44, 'ammo'], [52.0, -110.8, 52, 'ammo'],
    [-104.0, 0.0, 40, 'ammo'], [-8.7, -52.0, 52, 'ammo'], [52.0, -58.8, 56, 'ammo'], [-52.0, 96.6, 56, 'ak'], [104.0, 45.8, 56, 'saw']];
  const all = spots.map(([i, j, sx, sz, id]) => [i * 52 + sx * 15.3, j * 52 + sz * 15.3, 0, id]).concat(ROOF.map(([x, z, h, id]) => [x + 1.5, z + 1.5, h, id]))
    .concat([[-26, -40, 0, 'ammo'], [26, 40, 0, 'ammo'], [-78, 60, 0, 'ammo'], [78, -60, 0, 'ammo'], [-60, -78, 0, 'ammo'], [60, 78, 0, 'ammo']].map(([x, z, h, id]) => [x + 7.5, z + 7.5, h, id]));
  for (const [x, z, roofY, id] of all) {
    const grp = new THREE.Group();
    const col = id === 'ammo' ? 0xfcee0a : GUNS[id].col;
    if (id === 'ammo') { const b = new THREE.Mesh(new THREE.BoxGeometry(0.6, 0.35, 0.4), new THREE.MeshStandardMaterial({ color: 0x3d4a2a, roughness: 0.7 })); grp.add(b); }
    else { const m = VM.guns[id].clone(); m.visible = true; m.scale.setScalar(1.8); m.rotation.y = Math.PI / 2; m.traverse(o => { if (o.isMesh && o.material.blending === THREE.AdditiveBlending) o.visible = false; }); grp.add(m); }
    const ring = new THREE.Mesh(new THREE.RingGeometry(0.55, 0.7, 28), new THREE.MeshBasicMaterial({ color: col, transparent: true, opacity: 0.8, side: THREE.DoubleSide, depthWrite: false }));
    ring.rotation.x = -Math.PI / 2; ring.position.y = -0.95; grp.add(ring);
    const lbl = new THREE.Sprite(new THREE.SpriteMaterial({ map: textCanvas(256, 64, (c, w, h) => { c.font = '700 34px "Barlow Condensed", sans-serif'; c.textAlign = 'center'; c.textBaseline = 'middle'; c.lineWidth = 6; c.strokeStyle = 'rgba(0,0,0,.8)'; const t = id === 'ammo' ? 'AMMO' : GUNS[id].n.toUpperCase(); c.strokeText(t, w / 2, h / 2); c.fillStyle = '#' + col.toString(16).padStart(6, '0'); c.fillText(t, w / 2, h / 2); }), depthWrite: false }));
    lbl.scale.set(1.6, 0.4, 1); lbl.position.y = 0.75; grp.add(lbl);
    grp.position.set(x, roofY + 1.0, z); scene.add(grp); PICKS.push({ id, x, z, y: roofY, grp, takenT: 0 });
  }
})();
function updatePickupsArsenal(dt, now) {
  for (const k of PICKS) {
    if (k.takenT > 0) { k.takenT -= dt; k.grp.visible = k.takenT <= 0; if (k.takenT > 0) continue; }
    k.grp.rotation.y += dt * 1.4; k.grp.position.y = k.y + 1.0 + Math.sin(now * 2 + k.x) * 0.08;
    if (P.state !== 'ok' || P.car || Math.hypot(P.x - k.x, P.z - k.z) > 1.6 || Math.abs(P.y - k.y) > 2.2) continue;
    if (!P.arsenal) resetArsenal();
    if (k.id === 'ammo') { P.cash = (P.cash || 0) + 20; for (const g in P.arsenal) { P.arsenal[g].reserve += GUNS[g].mag * 2; } P.reserve += GUNS[P.gunId].mag * 2; showBanner('Ammo', 'Spare magazines for every gun you carry'); }
    else if (!P.arsenal[k.id]) { P.arsenal[k.id] = { mag: GUNS[k.id].mag, reserve: GUNS[k.id].mag * 3, mode: 0 }; switchGun(k.id, true); showBanner('New weapon: ' + GUNS[k.id].n, 'Key ' + GUNS[k.id].key.slice(5) + ' or mouse wheel (first person) · L fire mode'); }
    else { if (k.id === P.gunId) P.reserve += GUNS[k.id].mag * 2; else P.arsenal[k.id].reserve += GUNS[k.id].mag * 2; showBanner(GUNS[k.id].n, '+' + GUNS[k.id].mag * 2 + ' rounds'); }
    SFX.click(); k.takenT = 75; k.grp.visible = false;
  }
}
addEventListener('keydown', e => {
  if (!game.inputOn || e.repeat || window.CC_OPEN === true) return;
  if (!P.arsenal) resetArsenal();
  for (const id of GUN_ORDER) if (e.code === GUNS[id].key && P.arsenal[id]) { switchGun(id); return; }
  if (e.code === 'KeyL') { const G = GUNS[P.gunId], A = P.arsenal[P.gunId]; if (G.modes.length > 1) { A.mode = (A.mode + 1) % G.modes.length; SFX.click(); showBanner(G.n, G.modes[A.mode] === 'auto' ? 'Full auto' : 'Semi-auto'); } }
});
canvas.addEventListener('wheel', e => { if (cam.fp && !P.car && game.inputOn) { e.stopImmediatePropagation(); e.preventDefault(); cycleGun(Math.sign(e.deltaY)); } }, { passive: false, capture: true });
window.__AR = { P: () => P, VM, GUNS, cam: () => cam, resetArsenal, switchGun };
// ==== ARSENAL END ====
