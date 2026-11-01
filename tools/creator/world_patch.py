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
]
for f in FILES:
    s = open(f).read()
    if '// ==== WORLD RULES BEGIN ====' in s: s = re.sub(r'// ==== WORLD RULES BEGIN ====.*?// ==== WORLD RULES END ====\n?', lambda m: JS, s, count=1, flags=re.S)
    else: s = s.replace('// ==== TRANSIT BEGIN ====', JS + '// ==== TRANSIT BEGIN ====', 1)
    for a, b in R:
        if b in s: continue
        assert a in s, (f, a[:70]); s = s.replace(a, b, 1)
    open(f, 'w').write(s); print('world rules', f[-25:])
