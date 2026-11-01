"""World rules (idempotent): small event feed under the status map instead of big banners; a rival who takes out another
rival takes all of his money; flying cars back, in their own air lanes at fixed altitudes, marked by a faint glow."""
import re, sys
FILES = sys.argv[1:] or ['/tmp/claude-0/-home-claude/04272f58-15cf-5460-add8-3eb4f2ef9b5f/scratchpad/street.frag.html', '/home/claude/scallywag-nights/index.html']
JS = r"""// ==== WORLD RULES BEGIN ====
// small event feed under the status map instead of big announcements
const FEED = (() => { const d = document.createElement('div'); d.id = 'feed'; document.body.appendChild(d); const st = document.createElement('style');
  st.textContent = '#feed{position:fixed;right:max(16px,env(safe-area-inset-right,0px));width:262px;z-index:2;pointer-events:none;display:flex;flex-direction:column;gap:3px}#feed div{background:rgba(8,8,10,.72);border-left:2px solid #c8a060;padding:3px 8px;font:500 12.5px "Barlow Condensed",sans-serif;color:#d8d4cc;letter-spacing:.02em;animation:feedIn .25s ease-out}#feed div b{color:#fff;font-weight:700;margin-right:6px}#feed div.out{opacity:0;transition:opacity .6s}@keyframes feedIn{from{opacity:0;transform:translateX(10px)}to{opacity:1;transform:none}}body.in-menu #feed{display:none}';
  document.head.appendChild(st); return d; })();
function placeFeed() { const sm = document.getElementById('statusMap'); let top = 76; if (sm && sm.offsetParent !== null) { const r = sm.getBoundingClientRect(); if (r.height) top = r.bottom + 8; } FEED.style.top = top + 'px'; }
setInterval(placeFeed, 800);
showBanner = function (title, sub) {
  placeFeed(); const n = document.createElement('div'); n.innerHTML = '<b></b><span></span>'; n.children[0].textContent = title || ''; n.children[1].textContent = sub || '';
  FEED.appendChild(n); while (FEED.children.length > 5) FEED.firstChild.remove();
  setTimeout(() => n.classList.add('out'), 6500); setTimeout(() => n.remove(), 7200);
};
// flying cars: fixed-altitude air lanes, each marked by a faint glowing ribbon
function buildAirLanes() {
  if (!CYBER.avs.length || buildAirLanes.done) return; buildAirLanes.done = true;
  const mat = new THREE.MeshBasicMaterial({ color: 0x9fd4ff, transparent: true, opacity: 0.09, depthWrite: false, blending: THREE.AdditiveBlending, side: THREE.DoubleSide, fog: true });
  const edge = new THREE.MeshBasicMaterial({ color: 0xbfe6ff, transparent: true, opacity: 0.22, depthWrite: false, blending: THREE.AdditiveBlending, side: THREE.DoubleSide, fog: true });
  const seen = new Set();
  for (const A of CYBER.avs) {
    for (let i = 0; i < A.path.length; i++) {
      const p0 = A.path[i], p1 = A.path[(i + 1) % A.path.length], key = [p0, p1].map(p => p.map(Math.round).join(',')).sort().join('|') + '@' + A.h;
      if (seen.has(key)) continue; seen.add(key);
      const len = Math.hypot(p1[0] - p0[0], p1[1] - p0[1]), yaw = Math.atan2(p1[0] - p0[0], p1[1] - p0[1]), cx = (p0[0] + p1[0]) / 2, cz = (p0[1] + p1[1]) / 2;
      const band = new THREE.Mesh(new THREE.PlaneGeometry(4.2, len), mat); band.rotation.set(-Math.PI / 2, 0, -yaw); band.position.set(cx, A.h - 1.2, cz); scene.add(band);
      for (const s of [-1, 1]) { const e = new THREE.Mesh(new THREE.PlaneGeometry(0.14, len), edge); e.rotation.set(-Math.PI / 2, 0, -yaw); e.position.set(cx + Math.cos(yaw) * s * 2.1, A.h - 1.18, cz - Math.sin(yaw) * s * 2.1); scene.add(e); }
    }
  }
}
// the Burned Spy walks any turf unbothered until he hits someone; then that crew knows him for a minute
const _hurt0 = hurtEnemy;
hurtEnemy = function (e, m, fx, fz) { if (PLAY_AS === 'spy' && e && e.gang && !e.police) { if (P.spyBlownGi !== e.gi) showBanner('Cover blown', (GANGS[e.gi] ? GANGS[e.gi].name : 'They') + ' know who you are'); P.spyBlownGi = e.gi; P.spyBlownT = 60; } return _hurt0(e, m, fx, fz); };
setInterval(() => { if (P.spyBlownT > 0) { P.spyBlownT -= 1; if (P.spyBlownT <= 0) { P.spyBlownGi = null; showBanner('Burned Spy', 'Back under cover'); } } }, 1000);
// bosses walk their turf with four bodyguards; they never fight: when trouble starts they run for cover in their HQ while the guards fight
const BOSS = { guards: {}, hideT: {} };
function bossThreat(L) {
  if (P.state === 'ok' && Math.hypot(P.x - L.x, P.z - L.z) < 22 && (HUNTS.some(W => !W.over && W.a === L.gi) || (P.armed && P.aiming && WEAPON.target && (WEAPON.target === L || (BOSS.guards[L.gi] || []).includes(WEAPON.target))))) return P;
  for (const e of enemies) if (e.fight && e.state !== 'ko' && e.gi !== L.gi && Math.hypot(e.x - L.x, e.z - L.z) < 26) return e;
  return L.fight || L.hurt > 0 ? (L.target || P) : null;
}
setInterval(() => {
  if (game.state !== 'playing') return;
  GANGS.forEach((G, gi) => {
    const L = LEADERS[gi]; if (!L || L.police) return;
    let gs = (BOSS.guards[gi] || []).filter(e => e.state !== 'ko' && !e.jailed && enemies.includes(e) && e.gi === gi);
    if (L.state === 'ko' || L.jailed) { gs.forEach(e => { e.guardOf = null; }); BOSS.guards[gi] = []; return; }
    if (gs.length < 4) for (const e of enemies.filter(e => e.gi === gi && e !== L && !e.police && !e.special && !e.follow && !e.second && !e.guardOf && e.state !== 'ko' && !e.jailed && !e.atHQ).sort((a, b) => Math.hypot(a.x - L.x, a.z - L.z) - Math.hypot(b.x - L.x, b.z - L.z))) { if (gs.length >= 4) break; e.guardOf = L; e.role = 'hang'; if (!e.weapon) armNpc(e, G.style === 'shooter' || Math.random() < 0.6 ? 'pistol' : 'fists'); gs.push(e); }
    BOSS.guards[gi] = gs;
    const T = bossThreat(L);
    if (T) {                                                                  // trouble: the boss runs for cover, the guards fight
      if (L.fight) { const W = L.fight; L.fight = null; L.target = null; if (W.fighters) W.fighters = W.fighters.filter(f => f !== L); }
      if (!L.atHQ && hqDoor(gi)) { goInsideHQ(L); showBanner(G.name, 'The boss ran for cover'); }
      BOSS.hideT[gi] = 30;
      if (T === P) startHunt(gi, gs); else if (T.fight) for (const e of gs) if (!e.fight) { e.fight = T.fight; e.target = T; T.fight.fighters.push(e); }
    } else if (L.atHQ && (BOSS.hideT[gi] = (BOSS.hideT[gi] || 0) - 0.5) <= 0) leaveHQ(L);
    // guard formation: a diamond around the boss, facing out
    const yw = L.yaw || 0;
    gs.forEach((e, i) => { if (e.fight) return; const a = yw + Math.PI / 4 + i * Math.PI / 2, r = 2.3; e.home = L.atHQ && L.inDoor ? [L.inDoor.x + L.inDoor.nx * 3 + Math.sin(a) * r, L.inDoor.z + L.inDoor.nz * 3 + Math.cos(a) * r] : [L.x + Math.sin(a) * r, L.z + Math.cos(a) * r]; });
  });
}, 500);
// Black Dragon ninjas (any crew named Black Dragon, or a stealth-style crew): cross onto their turf and they ambush you.
// They wait unseen on the rooftops, drop down or climb down the walls behind you, cut you with swords, throw
// ninja stars, and when they've drawn blood (or get hurt) they throw a smoke grenade, climb the wall and vanish.
const NJ = { cool: {}, stars: [], smoke: [], starGeo: null, starMat: null };
function isNinjaGang(g) { return !!g && !g.retired && (/black\s*dragon/i.test(g.name || '') || g.style === 'stealth'); }
function inZone(g, x, z) { const [x0, x1, z0, z1] = g.zone; return x0 > 1e5 ? true : x >= x0 && x <= x1 && z >= z0 && z <= z1; }
function roofPerch(px, pz, behindYaw) {                                     // a rooftop edge (or wall top) near you, preferably behind you
  let best = null, bs = -1e9;
  for (const b of solids) {
    if (b.h < 9 || b.h > 70 || b.y0 !== undefined) continue;
    const cx = clamp(px, b.x0, b.x1), cz = clamp(pz, b.z0, b.z1), d = Math.hypot(cx - px, cz - pz);
    if (d < 3 || d > 26) continue;
    const behind = -Math.cos(Math.atan2(cx - px, cz - pz) - behindYaw), sc = behind * 6 - d * 0.3 + Math.random() * 4;
    if (sc > bs) { bs = sc; best = { x: cx, z: cz, h: b.h, out: [Math.sign(px - cx) || 0, Math.sign(pz - cz) || 0] }; }
  }
  return best;
}
function ninjaAmbush(gi) {
  const g = GANGS[gi]; NJ.cool[gi] = 25;
  const crew = enemies.filter(e => e.gi === gi && !e.police && e.state !== 'ko' && !e.jailed && !e.ninja && !e.atHQ).slice(0, 4); if (!crew.length) return;
  const camYaw = cam.fp ? cam.yaw + Math.PI : Math.atan2(P.x - camera.position.x, P.z - camera.position.z);
  crew.forEach((e, i) => {
    const R = roofPerch(P.x, P.z, camYaw + (i - 1.5) * 0.6); if (!R) return;
    const mode = Math.random() < 0.5 ? 'drop' : 'climb';
    e.ninja = { phase: 'perch', t: 0.6 + i * 0.5, mode, R, gx: R.x + R.out[0] * (mode === 'climb' ? 0.45 : 2.2), gz: R.z + R.out[1] * (mode === 'climb' ? 0.45 : 2.2), starT: 1.5 + Math.random() * 2, hitsP: 0 };
    e.riotIdle = true; e.x = R.x - R.out[0] * 0.3; e.z = R.z - R.out[1] * 0.3; e.y = R.h; e.vx = e.vz = 0; e.rig.root.visible = false; e.hidden = true;
    if (!e.weapon || e.weapon === 'fists') armNpc(e, 'knife');
  });
}
function ninjaVanish(e) {
  const N = e.ninja; if (!N || N.phase === 'vanish') return;
  smokeGrenade(e.x, e.z); N.phase = 'vanish'; N.t = 1.1; e.riotIdle = true;
  const R = roofPerch(e.x, e.z, Math.random() * 6.28); N.R = R || { x: e.x, z: e.z, h: e.y + 12, out: [0, 0] };
  if (e.fight) { const W = e.fight; e.fight = null; e.target = null; if (W.fighters) W.fighters = W.fighters.filter(f => f !== e); }
}
function smokeGrenade(x, z) {
  for (let k = 0; k < 10; k++) setTimeout(() => puff(new V3(x + (Math.random() - 0.5) * 3, 0.4 + Math.random(), z + (Math.random() - 0.5) * 3), true), k * 60);
  const m = new THREE.Mesh(new THREE.SphereGeometry(1, 14, 10), new THREE.MeshLambertMaterial({ color: 0x8a8a86, transparent: true, opacity: 0.85, depthWrite: false }));
  m.position.set(x, 1.2, z); scene.add(m); NJ.smoke.push({ m, t: 0 }); SFX.knife && SFX.knife();
}
function throwStar(e) {
  if (!NJ.starGeo) {
    const sh = new THREE.Shape(); for (let i = 0; i < 8; i++) { const a = i / 8 * Math.PI * 2, r = i % 2 ? 0.05 : 0.17; i ? sh.lineTo(Math.cos(a) * r, Math.sin(a) * r) : sh.moveTo(r, 0); }
    NJ.starGeo = new THREE.ShapeGeometry(sh); NJ.starMat = new THREE.MeshStandardMaterial({ color: 0xb8bcc4, metalness: 0.9, roughness: 0.25, side: THREE.DoubleSide });
  }
  const m = new THREE.Mesh(NJ.starGeo, NJ.starMat); m.rotation.x = -Math.PI / 2; const o = new V3(e.x, e.y + 1.4, e.z), tgt = new V3(P.x, P.y + 1.2, P.z);
  const v = tgt.sub(o).normalize().multiplyScalar(24); m.position.copy(o); scene.add(m); NJ.stars.push({ m, v, t: 0, from: e });
}
function updateNinjas(dt) {
  if (game.state !== 'playing') return;
  for (const k in NJ.cool) NJ.cool[k] -= dt;
  // trespassing on a ninja crew's turf (they ignore the Burned Spy until he strikes)
  if (P.state === 'ok' && !P.inside && !P.car && !(typeof TR !== 'undefined' && TR.ride))
    GANGS.forEach((g, gi) => { if (gi !== P.gi && isNinjaGang(g) && inZone(g, P.x, P.z) && !(NJ.cool[gi] > 0) && !(PLAY_AS === 'spy' && P.spyBlownGi !== gi)) { NJ.trespass = (NJ.trespass || 0) + dt; if (NJ.trespass > 1.5) { NJ.trespass = 0; ninjaAmbush(gi); } } });
  for (const e of enemies) {
    const N = e.ninja; if (!N) continue;
    if (e.state === 'ko') { e.ninja = null; e.riotIdle = false; continue; }
    N.t -= dt;
    if (N.phase === 'perch') { if (N.t <= 0) { N.phase = N.mode; N.t = N.mode === 'drop' ? 0.55 : 1.3; N.y0 = e.y; e.rig.root.visible = true; e.hidden = false; } }
    else if (N.phase === 'drop' || N.phase === 'climb') {                     // hop off the roof edge, or slide down the wall face
      const D = N.mode === 'drop' ? 0.55 : 1.3, k = 1 - Math.max(0, N.t) / D, e2 = N.mode === 'drop' ? k * k : k;
      e.x = N.R.x + (N.gx - N.R.x) * Math.min(1, k * 1.4); e.z = N.R.z + (N.gz - N.R.z) * Math.min(1, k * 1.4); e.y = N.y0 * (1 - e2);
      if (N.mode === 'drop') e.y += Math.sin(Math.min(1, k) * Math.PI) * 1.2;
      e.yaw = Math.atan2(P.x - e.x, P.z - e.z);
      if (N.t <= 0) { e.y = 0; N.phase = 'fight'; e.riotIdle = false; puff(new V3(e.x, 0.2, e.z), false); startHunt(e.gi, [e]); N.hp0 = e.hp; }
    } else if (N.phase === 'fight') {
      N.starT -= dt; const d = Math.hypot(P.x - e.x, P.z - e.z);
      if (N.starT <= 0 && d > 4 && d < 20 && losClear(e.x, e.z, P.x, P.z)) { N.starT = 1.6 + Math.random() * 1.6; throwStar(e); }
      if (P.hurt > 0.3 && d < 2.6) N.hitsP++;
      if (N.hitsP > 1 || e.hp < (N.hp0 || e.maxHp) * 0.55) ninjaVanish(e);
    } else if (N.phase === 'vanish') {                                       // climb the nearest wall into the smoke and gone
      const k = 1 - Math.max(0, N.t) / 1.1; e.x += (N.R.x - e.x) * Math.min(1, dt * 6); e.z += (N.R.z - e.z) * Math.min(1, dt * 6); e.y = N.R.h * k;
      if (N.t <= 0) { e.rig.root.visible = false; e.hidden = true; e.x = e.home[0]; e.z = e.home[1]; e.y = 0; N.phase = 'gone'; N.t = 10; }
    } else if (N.phase === 'gone') { if (N.t <= 0) { e.ninja = null; e.riotIdle = false; e.hidden = false; } }
  }
  for (let i = NJ.stars.length - 1; i >= 0; i--) {
    const s = NJ.stars[i]; s.t += dt; s.m.position.addScaledVector(s.v, dt); s.m.rotation.z += dt * 30;
    const dx = P.x - s.m.position.x, dz = P.z - s.m.position.z, dy = P.y + 1.2 - s.m.position.y;
    if (Math.hypot(dx, dz) < 0.7 && Math.abs(dy) < 1.2) { playerHit(16, s.v.x / 24, s.v.z / 24, 'star'); scene.remove(s.m); NJ.stars.splice(i, 1); continue; }
    if (s.t > 1.4 || inSolid(s.m.position.x, s.m.position.y, s.m.position.z)) { scene.remove(s.m); NJ.stars.splice(i, 1); }
  }
  for (let i = NJ.smoke.length - 1; i >= 0; i--) { const s = NJ.smoke[i]; s.t += dt; s.m.scale.setScalar(1 + s.t * 2.2); s.m.material.opacity = Math.max(0, 0.85 - s.t * 0.28); if (s.t > 3) { scene.remove(s.m); NJ.smoke.splice(i, 1); } }
}
// Battlefront-style firefights: NPC shots are glowing blaster bolts that fly visibly, light up what they pass and spark on impact
const BOLTS = { pool: [], lights: [], geo: null };
(function initBolts() {
  BOLTS.geo = new THREE.CylinderGeometry(0.045, 0.045, 1.0, 6, 1, true); BOLTS.geo.rotateX(Math.PI / 2);
  const glowGeo = new THREE.CylinderGeometry(0.13, 0.13, 1.0, 8, 1, true); glowGeo.rotateX(Math.PI / 2);
  for (let i = 0; i < 70; i++) {
    const core = new THREE.Mesh(BOLTS.geo, new THREE.MeshBasicMaterial({ color: 0xffffff, transparent: true, depthWrite: false, blending: THREE.AdditiveBlending, fog: true }));
    const glow = new THREE.Mesh(glowGeo, new THREE.MeshBasicMaterial({ color: 0xff3333, transparent: true, opacity: 0.4, depthWrite: false, blending: THREE.AdditiveBlending, fog: true }));
    core.add(glow); core.visible = false; core.frustumCulled = false; scene.add(core);
    BOLTS.pool.push({ m: core, glow, a: new V3(), b: new V3(), dir: new V3(), len: 0, d: 0, live: false });
  }
  for (let i = 0; i < 4; i++) { const L = new THREE.PointLight(0xff4040, 0, 9, 2); scene.add(L); BOLTS.lights.push({ L, t: 0 }); }
})();
function boltFx(a, b, col) {
  const B = BOLTS.pool.find(q => !q.live) || BOLTS.pool[0];
  B.a.copy(a); B.b.copy(b); B.dir.copy(b).sub(a); B.len = B.dir.length(); if (B.len < 0.5) return; B.dir.multiplyScalar(1 / B.len); B.d = 0; B.live = true;
  const c = new THREE.Color(col || 0xff3333); B.glow.material.color.copy(c); B.m.material.color.copy(c).lerp(new THREE.Color(0xffffff), 0.65);
  B.m.scale.set(1, 1, 2.4); B.m.visible = true; B.m.position.copy(a); B.m.lookAt(b); B.col = c.getHex();
  flashAt(a, B.col, 0.05, 1.6);
}
function flashAt(p, col, t, inten) {
  if (Math.hypot(p.x - camera.position.x, p.z - camera.position.z) > 60) return;
  const L = BOLTS.lights.reduce((m, q) => q.t < m.t ? q : m, BOLTS.lights[0]); L.L.color.setHex(col); L.L.position.copy(p); L.L.intensity = inten; L.t = t;
}
function updateBolts(dt) {
  for (const B of BOLTS.pool) {
    if (!B.live) continue;
    B.d += dt * 95;
    if (B.d >= B.len) { B.live = false; B.m.visible = false; burst(B.b.x, B.b.y, B.b.z, -B.dir.x, -B.dir.z, B.col, 7); flashAt(B.b, B.col, 0.08, 2.4); continue; }
    B.m.position.copy(B.a).addScaledVector(B.dir, B.d);
  }
  for (const q of BOLTS.lights) { if (q.t > 0) { q.t -= dt; if (q.t <= 0) q.L.intensity = 0; } }
}
// ==== WORLD RULES END ====
"""
R = [
    ("  const parts = ['street', 'city'];", "  const parts = ['street', 'city', 'av'];"),
    ("    const a = lines[k % 4], b = lines[(k + 1 + (k >> 2)) % 4], h = 26 + (k * 7) % 40, s = 14 + (k * 5) % 12;",
     "    const a = lines[k % 4], b = lines[(k + 1 + (k >> 2)) % 4], h = [72, 84, 96][k % 3] + (k < 6 ? 0 : 6), s = 14 + (k * 5) % 12;   // fixed air-lane altitudes above the towers"),
    ("      if (name === 'av') { cyberMat(g.scene); spawnAVs(g); upgradeAVs(); return; }",
     "      if (name === 'av') { cyberMat(g.scene); spawnAVs(g); upgradeAVs(); buildAirLanes(); return; }"),
    ("  if (t.hp <= 0) { if (from && from !== t) { from.cash = (from.cash || 0) + 5; cashPop(from); }",
     "  if (t.hp <= 0) { if (from && from !== t) { const loot = Math.round(t.cash || 0); t.cash = 0; from.cash = (from.cash || 0) + 5 + loot; cashPop(from); if (loot >= 40 && from !== P && from.gang && t.gang && typeof GANGS !== 'undefined' && GANGS[from.gi] && GANGS[t.gi]) showBanner(GANGS[from.gi].name, 'took $' + loot + ' off a ' + GANGS[t.gi].name + ' member'); }"),
    ("    P.trespassT = (P.trespassT || 0) + 0.25; P.safeT = 0;\n    if (P.trespassT > 2.5) {",
     "    P.trespassT = (P.trespassT || 0) + 0.25; P.safeT = 0;\n    if (P.trespassT > 2.5 && !(PLAY_AS === 'spy' && P.spyBlownGi !== own)) {"),
    # the boss walks his turf (only the second in command stays in the HQ); quieter leadership news
    ("const top = e === LEADERS[gi] || e === sec; if (top && !e.atHQ && !e.fight", "const top = e === LEADERS[gi] || e === sec; if (top && e !== LEADERS[gi] && !e.atHQ && !e.fight"),
    ("else if (!top && e.atHQ) leaveHQ(e); }", "else if (!top && e.atHQ) leaveHQ(e); if (e === LEADERS[gi] && e.role !== 'patrol' && !e.atHQ && !e.fight) { e.role = 'patrol'; e.wp = e.wp || 0; } }"),
    ("updateTransit(dt); updatePickupsArsenal(dt, now);", "updateTransit(dt); updatePickupsArsenal(dt, now); updateNinjas(dt);"),
    ("const d = Math.hypot(e.x - viewer.x, e.z - viewer.z), vis = d < 80 && !(e.indoorT > 0);", "const d = Math.hypot(e.x - viewer.x, e.z - viewer.z), vis = d < 80 && !(e.indoorT > 0) && !e.hidden;"),
    ("  tracer(_ma, end, col); burst(_ma.x, _ma.y, _ma.z, Math.sin(e.yaw), Math.cos(e.yaw), col, 3);", "  boltFx(_ma, end, col); burst(_ma.x, _ma.y, _ma.z, Math.sin(e.yaw), Math.cos(e.yaw), col, 3);"),
    ("updatePickupsArsenal(dt, now); updateNinjas(dt);", "updatePickupsArsenal(dt, now); updateNinjas(dt); updateBolts(dt);"),
]
for f in FILES:
    s = open(f).read()
    if '// ==== WORLD RULES BEGIN ====' in s: s = re.sub(r'// ==== WORLD RULES BEGIN ====.*?// ==== WORLD RULES END ====\n?', lambda m: JS, s, count=1, flags=re.S)
    else: s = s.replace('// ==== TRANSIT BEGIN ====', JS + '// ==== TRANSIT BEGIN ====', 1)
    for a, b in R:
        if b in s: continue
        assert a in s, (f, a[:70]); s = s.replace(a, b, 1)
    open(f, 'w').write(s); print('world rules', f[-25:])
