import re, sys
S = '/tmp/claude-0/-home-claude/04272f58-15cf-5460-add8-3eb4f2ef9b5f/scratchpad/street.frag.html'
s = open(S).read()
core = open('/home/claude/creator/web/cc-core.js').read(); ui = open('/home/claude/creator/web/cc-ui.js').read()
MARK_A, MARK_B = '<!-- CC:BEGIN -->', '<!-- CC:END -->'
block = (MARK_A + '\n<script src="https://cdn.jsdelivr.net/npm/three@0.128.0/examples/js/libs/meshopt_decoder.js"></script>\n<script>\n' + core + '\n</script>\n<script>\n' + ui + '\n</script>\n' + MARK_B)
if MARK_A in s:
    s = s[:s.index(MARK_A)] + block + s[s.index(MARK_B) + len(MARK_B):]
else:
    anchor = '<script src="https://cdn.jsdelivr.net/npm/three@0.128.0/examples/js/utils/SkeletonUtils.js"></script>'
    assert anchor in s; s = s.replace(anchor, anchor + '\n' + block, 1)

GLUE_A, GLUE_B = '// ==== CC GLUE BEGIN ====', '// ==== CC GLUE END ===='
glue = GLUE_A + r'''
// ---------- Character Creator hookup: L opens it; Play as / Spawn on street come back here ----------
function spawnCivAt(x, z, id, opts = {}) {
  const rig = buildRig('thug', 0x666670, { cast: id });
  const e = { civ: true, rig, x, y: groundAt(x, z, 0), z, vx: 0, vz: 0, vy: 0, yaw: Math.random() * 6.28, grounded: true, phase: 0, airBlend: 0, squat: 0, ax: 0, az: 0, turnRate: 0, leanF: 0, leanR: 0,
    hp: 60, maxHp: 60, state: 'idle', koT: 0, koDur: 99, stun: 0, cool: 0, flash: 0, hurt: 0, atk: null, guardAmt: 0, blocking: false, scale: 1, char: id, lodSlot: CIVS.length % 3, lodAcc: 0, wgoal: null, panic: 0, speed: 1.1 + Math.random() * 0.4, custom: !!opts.custom };
  CIVS.push(e); return e;
}
window.CC_GAME = {
  _prev: null,
  pause(on) {
    if (on) { CC_GAME._prev = game.state; if (game.state === 'playing') game.state = 'paused'; }
    else { if (CC_GAME._prev === 'playing' && game.state === 'paused') game.state = 'playing'; CC_GAME._prev = null; }
  },
  playAs(b, r) {
    const rep = useArtistModel({ scene: b.scene, animations: [] }, { height: 'native', name: r.name });
    if (rep && rep.ok === false) { showBanner('Could not wear that character', (rep.warnings || [])[0] || ''); return; }
    PLAY_AS = 'cc:' + r.id; showBanner('Now playing as', r.name);
    const cr = document.querySelector('.hud .credit, .credit'); if (cr && cr.firstChild) cr.firstChild.textContent = 'Character: ' + r.name + ' ';
  },
  async spawn(b, r, quiet) {
    if (CC.liteBase) b = await CC.build(CC.ui.finalRecipe(r), { lite: true });      // street NPCs use the lightweight library
    const id = 'cc_' + r.id;
    CHAR_DB[id] = { name: r.name, real: 'Created in the Character Creator', group: 'Civilian', card: '' };
    CHAR_MODELS[id] = { scene: b.scene, animations: [] };
    const a = Math.random() * 6.28, [x, z] = toPavement(P.x + Math.sin(a) * 6, P.z + Math.cos(a) * 6);
    const ce = spawnCivAt(x, z, id, { custom: true }); ce.customPose = r.pose || null;
    try { const m = CC.ui.saved(); if (m[r.id]) { m[r.id].street = true; localStorage.setItem('scally_cc_chars_v1', JSON.stringify(m)); } } catch (e) { }
    if (!quiet) showBanner('On the street', r.name);
  }
};
CC_GAME.applyCast = async function (id, b, r) {
  if (CC.liteBase && r) b = await CC.build(CC.ui.finalRecipe(r), { lite: true });
  if (!CC_GAME._orig) CC_GAME._orig = {};
  if (!(id in CC_GAME._orig)) CC_GAME._orig[id] = CHAR_MODELS[id] || null;
  CHAR_MODELS[id] = { scene: b.scene, animations: [] };
  for (const e of enemies.concat(CIVS)) if (e.rig && e.rig.char === id) dressNpc(e.rig);
};
CC_GAME.restoreCast = function (id) {
  const o = CC_GAME._orig && CC_GAME._orig[id];
  if (o) CHAR_MODELS[id] = o; else delete CHAR_MODELS[id];
  if (!o) { CHAR_FAILED.delete(id); loadGLBCharacter(CHAR_SRC(id), id).then(g => { CHAR_MODELS[id] = g; for (const e of enemies.concat(CIVS)) if (e.rig && e.rig.char === id) dressNpc(e.rig); }).catch(() => { }); return; }
  for (const e of enemies.concat(CIVS)) if (e.rig && e.rig.char === id) dressNpc(e.rig);
};
setTimeout(() => {                                   // cast members restyled in the creator keep their new look
  let m = {}; try { m = JSON.parse(localStorage.getItem('scally_cc_cast_v1') || '{}') || {}; } catch (e) { }
  Object.entries(m).forEach(([id, r], i) => setTimeout(() => CC.loadCatalog().then(() => CC.build(CC.ui.finalRecipe(r))).then(b => CC_GAME.applyCast(id, b, r)).catch(() => { }), 1500 + i * 700));
}, 5000);
// ---------- MakeHuman poses in the street: idle people strike real poses instead of the generic idle ----------
const MH_STAND = ['callharvey3d_standingnatural', 'callharvey3d_standingatease', 'callharvey3d_standingdefault', 'standing01', 'standing02', 'standing03', 'standing04', 'standing05', 'standing06', 'sohh_standing1', 'sohh_standing2', 'anrico_standing10', 'anrico_standing11', 'callharvey3d_curious', 'callharvey3d_standingmodest'];
const MH_HANG = ['drednicolson_arms_akimbo', 'callharvey3d_standingatease', 'jjones_leaning_on_counter_hands_folded', 'standing02', 'standing04', 'standing05', 'gpedroso_standing_posing', 'elvs_super_him_standing_pose_1', 'callharvey3d_standingnatural'];
const MH_MODEL = ['sohh_posing1', 'sohh_posing2', 'sohh_posing3', 'sohh_posing4', 'sohh_posing5', 'sohh_posing6', 'punkduck_pd_fashion01', 'punkduck_pd_fashion02', 'elvs_epic_haute_couture_1', 'elvs_epic_haute_couture_2', 'gpedroso_standing_posing'];
{ const _att = attachGLBCharacter; attachGLBCharacter = function (rig, gltf, spec) { if (window.CC && gltf && gltf.scene && !CC.hasPoseRest(gltf.scene)) CC.capturePoseRest(gltf.scene); return _att(rig, gltf, spec); }; }
if (window.CC) CC.loadPoses();
function mhPoseFor(e) {
  if (e.mhPose !== undefined) return e.mhPose;
  if (e.custom && e.customPose) return (e.mhPose = e.customPose);
  if (e.civ) return (e.mhPose = MH_STAND[(Math.random() * MH_STAND.length) | 0]);
  if (e.gang && !e.police && !e.special && !e.rioter && !e.mech) return (e.mhPose = MH_HANG[(Math.random() * MH_HANG.length) | 0]);
  return (e.mhPose = null);
}
const _mhAx = new THREE.Vector3(1, 0, 0), _mhAy = new THREE.Vector3(0, 1, 0);
function applyMHPose(rig, S, t) {
  if (!window.CC || !CC.poses || !rig.glb || S === P || S.pose || S.swimming || S.tanning) return;
  const name = mhPoseFor(S); if (!name || !CC.poses[name]) return;
  const spd = Math.hypot(S.vx || 0, S.vz || 0); S.mhSpd = (S.mhSpd == null ? spd : S.mhSpd * 0.85 + spd * 0.15);
  const calm = (S.state === 'idle' || S.state === 'ok' || S.state === undefined) && !S.atk && !S.armed && !(S.panic > 0) && !(S.stun > 0);
  const now = performance.now() / 1000, dtp = Math.min(0.2, Math.max(0, now - (S.mhT || now))); S.mhT = now;
  if (!calm || S.mhSpd > 0.35) { S.mhHold = 0; return; }
  S.mhHold = (S.mhHold || 0) + dtp; if (S.mhHold < 0.6) return;              // only once they've actually stopped
  if (Math.hypot(camera.position.x - S.x, camera.position.z - S.z) > 60) return;
  const sc = rig.glb.gltf.scene;
  if (!CC.applyPose(sc, name)) return;
  const seed = S.mhSeed || (S.mhSeed = Math.random() * 100), by = CC.poseBones(sc);
  const sp = by && by.get('Spine1'), hd = by && by.get('Head');
  if (sp) sp.rotateOnAxis(_mhAx, Math.sin(now * 1.5 + seed) * 0.012);
  if (hd) hd.rotateOnAxis(_mhAy, Math.sin(now * 0.33 + seed) * 0.14);
}
addEventListener('keydown', e => {
  if (e.repeat || e.ctrlKey || e.metaKey || e.altKey) return;
  if (e.target && /INPUT|TEXTAREA|SELECT/.test(e.target.tagName)) return;
  if (e.code === 'KeyZ') { e.preventDefault(); CC.ui.toggle(); }
  else if (e.code === 'Digit1' && window.CC_OPEN !== true) { setViewMode(true); }
  else if (e.code === 'Digit3' && window.CC_OPEN !== true) { setViewMode(false); }
});
// ---------- call your own characters up to the Skydeck (creator button, phone contacts) ----------
const GUESTS = new Map();
CC_GAME.toSkydeck = async function (r, quiet) {
  if (!TOWER || !TOWER.pool) { showBanner('Skydeck', 'not built yet'); return; }
  const id = 'cc_' + r.id;
  let e = GUESTS.get(r.id);
  if (!e || enemies.indexOf(e) < 0) {
    const b = await CC.build(CC.ui.finalRecipe(r), { lite: true });
    CHAR_DB[id] = { name: r.name, real: 'Scallywag guest', group: 'Scallywags', card: '' }; CHAR_MODELS[id] = { scene: b.scene, animations: [] };
  }
  const D = TOWER.deck, [X0, X1, Z0, Z1] = TOWER.pool, taken = (x, z) => enemies.some(o => o !== e && Math.abs(o.y - D) < 1 && Math.hypot(o.x - x, o.z - z) < 1.3);
  let x = 0, z = 0, yaw = 0;
  const SP = TOWER.deckSpots && TOWER.deckSpots.length ? TOWER.deckSpots : null;
  for (let k = 0; k < 60; k++) {
    if (SP) { const q = SP[(Math.random() * SP.length) | 0]; x = q[0] + (Math.random() - 0.5) * 1.2; z = q[1] + (Math.random() - 0.5) * 1.2; yaw = Math.atan2((X0 + X1) / 2 - x, (Z0 + Z1) / 2 - z); }
    else { const side = k % 2; x = X0 + 1 + Math.random() * (X1 - X0 - 2); z = side ? Z1 + 1.6 + Math.random() * 1.2 : Z0 - 1.6 - Math.random() * 1.2; yaw = side ? Math.PI : 0; }
    if (!taken(x, z)) break;
  }
  if (!e || enemies.indexOf(e) < 0) {
    e = castNpc(id, x, D, z, yaw, { special: 'poser' }); e.custom = true; e.guest = r.id; GUESTS.set(r.id, e);
  } else { e.x = x; e.z = z; e.y = D; e.home = [x, z]; e.homeY = D; e.faceYaw = yaw; e.yaw = yaw; }
  e.mhPose = r.pose || MH_MODEL[(Math.random() * MH_MODEL.length) | 0]; e.mhHold = 0;
  if (!quiet) showBanner('On the Skydeck', r.name);
  return e;
};
{ const _rp = renderPhone; renderPhone = function () {
    _rp();
    let m = {}; try { m = JSON.parse(localStorage.getItem('scally_cc_chars_v1') || '{}') || {}; } catch (e) { }
    const mine = Object.values(m).sort((a, b) => (b.saved || 0) - (a.saved || 0)); if (!mine.length) return;
    const list = phoneEl.querySelector('.list'); if (!list) return;
    const wrap = document.createElement('div');
    wrap.innerHTML = '<h3 style="margin:10px 0 4px">My characters</h3><button class="all" data-mc="all">CALL ALL TO THE SKYDECK</button>' +
      mine.map(r => '<button data-mc="' + esc(r.id) + '"><span class="av">' + esc((r.name || '?')[0]) + '</span><span class="who">' + esc(r.name || 'Unnamed') + '<small>' + (GUESTS.has(r.id) ? 'on the Skydeck' : 'call to the Skydeck') + '</small></span><span class="call">✆</span></button>').join('');
    list.appendChild(wrap);
    wrap.querySelectorAll('[data-mc]').forEach(b => b.addEventListener('click', async () => {
      const k = b.dataset.mc;
      if (k === 'all') { for (const r of mine.slice(0, 12)) await CC_GAME.toSkydeck(r, true); showBanner('On the Skydeck', Math.min(12, mine.length) + ' of your characters'); }
      else { const r = m[k]; if (r) await CC_GAME.toSkydeck(r); }
      renderPhone();
    }));
  }; }
// ---------- your gangs and organizations ----------
const MY_GROUPS = new Map();          // group id -> { g, gi, members: [] }
function hexToInt(h) { return parseInt(String(h || '#888888').replace('#', ''), 16) || 0x888888; }
function styleMember(e, style) {
  const st = Object.assign({ str: 1, armor: 1, acc: 1, spd: 1, hp: 100 }, e.stats || {});
  if (style === 'stealth') { armNpc(e, 'knife'); st.str *= 2.4; st.spd *= 1.25; st.armor *= 1.15; st.hp = 75; e.stealth = true; }
  else if (style === 'brawler') { armNpc(e, Math.random() < 0.5 ? 'fists' : 'baton'); st.str *= 1.5; st.armor *= 0.7; st.hp = 170; }
  else if (style === 'shooter') { armNpc(e, 'pistol'); st.acc *= 1.4; st.hp = 90; }
  else if (style === 'spell') {
    armNpc(e, 'pistol'); e.spellCol = 0xb26bff; st.acc *= 1.25; st.str *= 1.3; st.hp = 85;
    const h = e.weaponObj; if (h) { h.userData.ew = true; h.children.slice().forEach(c => h.remove(c)); const orb = new THREE.Mesh(new THREE.SphereGeometry(0.06, 12, 10), new THREE.MeshBasicMaterial({ color: 0xc89bff })); orb.position.set(0, 0.02, 0.08); h.add(orb); h.add(new THREE.PointLight(0xb26bff, 0.8, 2.5)); }
  }
  e.stats = st; e.maxHp = e.hp = st.hp;
}
CC_GAME.deployGroup = async function (grp, recipes) {
  CC_GAME.recallGroup(grp.id);
  const color = hexToInt(grp.color), turf = Math.max(0, Math.min(5, +grp.turf || 0)), home = GANGS[Math.min(turf, 4)];
  const members = [];
  if (grp.type === 'org') {
    for (const r of recipes.slice(0, 16)) {
      const b = await CC.build(r, { lite: true }), id = 'cc_' + r.id;
      CHAR_DB[id] = { name: r.name, real: grp.name, group: grp.name, card: '' }; CHAR_MODELS[id] = { scene: b.scene, animations: [] };
      const sp = home.spots[members.length % 2], [x, z] = toPavement(sp[0] + (Math.random() - 0.5) * 16, sp[1] + (Math.random() - 0.5) * 16);
      const e = spawnCivAt(x, z, id, { custom: true }); e.customPose = r.pose || null; e.org = grp.id; e.myGroup = grp.id; members.push(e);
    }
    MY_GROUPS.set(grp.id, { g: null, gi: -1, members }); showBanner(grp.name, members.length + ' members in the city'); return;
  }
  const g = { name: grp.name, color, jackets: [color, color, color], pants: [0x1c1c22, 0x26262c], hat: 'none', bandana: color, shoes: 0x1a1a1a,
    zone: turf === 5 ? [1e6, 1e6, 1e6, 1e6] : home.zone.slice(), spots: home.spots.map(([x, z], k) => [x + (k ? -7 : 7), z + (k ? 6 : -6)]), spotKind: home.spotKind ? home.spotKind.slice() : ['corner', 'corner'],
    route: home.route.map(([x, z]) => [x, z]), custom: true, style: grp.style, myGroup: grp.id };
  GANGS.push(g); const gi = GANGS.length - 1; gangSlot[gi] = 1; GANG_CHARS[gi] = [];
  for (const r of recipes.slice(0, 16)) {
    const b = await CC.build(r, { lite: true }), id = 'cc_' + r.id;
    CHAR_DB[id] = { name: r.name, real: grp.name, group: grp.name, card: '' }; CHAR_MODELS[id] = { scene: b.scene, animations: [] }; GANG_CHARS[gi].push(id);
    const k = members.length, role = k % 3 === 2 ? 'patrol' : 'hang', sp = g.spots[k % 2];
    const [x, z] = toPavement(sp[0] + (Math.random() - 0.5) * 3, sp[1] + (Math.random() - 0.5) * 3);
    gangCast = id; const e = makeGangster(g, gi, x, z, Math.random() * 6.28, role, 'idle');
    e.char = id; e.custom = true; e.customPose = r.pose || null; e.myGroup = grp.id; e.cash = (grp.leader === r.id ? 400 : 20 + Math.round(Math.random() * 80));
    styleMember(e, grp.style); members.push(e);
  }
  MY_GROUPS.set(grp.id, { g, gi, members });
  showBanner(grp.name, members.length + ' ' + ({ stealth: 'killers in the shadows', brawler: 'brawlers on the corner', shooter: 'shooters on the block', spell: 'spellcasters in the streets' }[grp.style] || 'members') + (turf === 5 ? ' · roaming' : ''));
};
CC_GAME.recallGroup = function (gid) {
  const G = MY_GROUPS.get(gid); if (!G) return;
  for (const e of G.members) {
    const arr = e.civ ? CIVS : enemies, i = arr.indexOf(e); if (i >= 0) arr.splice(i, 1);
    if (e.rig && e.rig.root.parent) e.rig.root.parent.remove(e.rig.root); if (e.bar && e.bar.g.parent) e.bar.g.parent.remove(e.bar.g);
  }
  if (G.g) { G.g.zone = [1e6, 1e6, 1e6, 1e6]; G.g.retired = true; }
  MY_GROUPS.delete(gid);
};
setTimeout(() => {                                   // groups you sent out are back in the city next time
  let G = {}, M = {}; try { G = JSON.parse(localStorage.getItem('scally_cc_groups_v1') || '{}') || {}; M = JSON.parse(localStorage.getItem('scally_cc_chars_v1') || '{}') || {}; } catch (e) { }
  Object.values(G).filter(g => g.deployed).forEach((g, i) => setTimeout(() => CC.loadCatalog().then(() => CC_GAME.deployGroup(g, Object.values(M).filter(r => r.group === g.id).map(r => CC.ui.finalRecipe(r)))).catch(e => console.warn('[groups]', e)), 6000 + i * 3000));
}, 3000);
setTimeout(() => {                                   // the women you've made hang out on the Skydeck
  let M = {}; try { M = JSON.parse(localStorage.getItem('scally_cc_chars_v1') || '{}') || {}; } catch (e) { }
  const women = Object.values(M).filter(r => r.sex === 'f' && !r.group).slice(0, 16);
  women.forEach((r, i) => setTimeout(() => CC.loadCatalog().then(() => CC_GAME.toSkydeck(r, true)).catch(() => { }), 8000 + i * 900));
}, 2000);
// ---------- your gang: pick one at the start; rivals only come for you on their own turf ----------
P.gi = (() => { try { const v = localStorage.getItem('sn-gang'); return v === null ? null : +v; } catch (e) { return null; } })();
function gangName(gi) { return gi === -1 ? 'Lone wolf' : GANGS[gi] ? GANGS[gi].name : '—'; }
function updateGangBtn() { const b = document.getElementById('gangBtn'); if (b) { b.textContent = gangName(P.gi == null ? -1 : P.gi); b.style.color = P.gi >= 0 && GANGS[P.gi] ? '#' + GANGS[P.gi].color.toString(16).padStart(6, '0') : ''; } }
const gangPick = (() => { const d = document.createElement('div'); d.id = 'gangPick'; d.hidden = true; document.body.appendChild(d); return d; })();
{ const st = document.createElement('style'); st.textContent = `#gangPick{position:fixed;inset:0;z-index:45;display:grid;place-items:center;background:rgba(4,5,9,.82);backdrop-filter:blur(6px);font:500 14px Rajdhani,system-ui,sans-serif;color:#e8ebf2}
#gangPick[hidden]{display:none}#gangPick .box{width:min(760px,94vw);max-height:90vh;overflow:auto;background:rgba(12,13,20,.96);border:1px solid rgba(255,255,255,.14);border-radius:16px;padding:22px}
#gangPick h2{margin:0 0 4px;font:700 30px var(--display,'Barlow Condensed');letter-spacing:.05em;text-transform:uppercase}#gangPick p{margin:0 0 16px;color:#8b94a8}
#gangPick .g{display:grid;grid-template-columns:repeat(auto-fill,minmax(210px,1fr));gap:10px}#gangPick button{appearance:none;text-align:left;border:1px solid rgba(255,255,255,.14);background:rgba(255,255,255,.03);color:inherit;border-radius:12px;padding:12px 14px;cursor:pointer;font:inherit}
#gangPick button:hover{background:rgba(255,255,255,.07)}#gangPick button b{display:block;font:700 19px var(--display,'Barlow Condensed');letter-spacing:.04em}#gangPick button small{color:#8b94a8}#gangPick .sw{display:inline-block;width:10px;height:10px;border-radius:50%;margin-right:6px}`; document.head.appendChild(st); }
const TURF_DESC = ['West side', 'East side', 'North side', 'South side', 'Centre & waterfront'];
function openGangPick(after) {
  const list = GANGS.map((g, i) => g.retired ? '' : `<button data-gi="${i}"><b><span class="sw" style="background:#${g.color.toString(16).padStart(6, '0')}"></span>${esc(g.name)}</b><small>${g.custom ? 'Your crew' : TURF_DESC[i] || ''}${i === SCALLY ? ' · Skydeck access' : ''}</small></button>`).join('');
  gangPick.innerHTML = `<div class="box"><h2>Choose your gang</h2><p>Your own turf is safe. Step onto a rival's turf and their crew comes for you. Only Scallywags get into the Skydeck.</p><div class="g">${list}<button data-gi="-1"><b>Lone wolf</b><small>No turf, no backup: every gang's turf is rival turf</small></button></div></div>`;
  gangPick.hidden = false;
  gangPick.querySelectorAll('[data-gi]').forEach(b => b.onclick = () => {
    P.gi = +b.dataset.gi; try { localStorage.setItem('sn-gang', P.gi); } catch (e) { }
    gangPick.hidden = true; updateGangBtn(); endHunts(); showBanner('You run with', gangName(P.gi)); if (after) after();
  });
}
{ const pb = document.getElementById('playBtn'); if (pb) pb.addEventListener('click', e => { if (P.gi == null) setTimeout(() => openGangPick(), 50); }, true); }
{ const b = document.getElementById('gangBtn'); if (b) b.addEventListener('click', () => openGangPick()); updateGangBtn(); }
// hunts: a private war between a crew and you
const HUNTS = [];
function onSkydeck() { return TOWER && TOWER.bar && Math.abs(P.y - TOWER.deck) < 3 && Math.hypot(P.x - TOWER.bar[0], P.z - TOWER.bar[1]) < 60; }
function startHunt(gi, hunters, why) {
  let W = HUNTS.find(h => !h.over && h.a === gi); if (!W) { W = { a: gi, b: P.gi, pos: new V3(P.x, 0, P.z), t: 0, over: false, playerHunt: true, fighters: [P], spotted: true, copsIn: false, drone: null, calm: 0 }; HUNTS.push(W); showBanner(why || 'Rival turf', (GANGS[gi] ? GANGS[gi].name : 'They') + ' are coming for you'); }
  for (const e of hunters) if (!e.fight && e.state !== 'ko' && !e.jailed && !(e.indoorT > 0)) { e.fight = W; e.target = P; W.fighters.push(e); if (e.weaponObj) e.weaponObj.visible = true; }
  // your own crew nearby backs you up
  if (P.gi >= 0) for (const e of enemies) if (e.gi === P.gi && !e.fight && !e.police && e.state !== 'ko' && !e.special && Math.hypot(e.x - P.x, e.z - P.z) < 16) { e.fight = W; e.target = null; W.fighters.push(e); }
  return W;
}
function endHunts() { for (const W of HUNTS) W.over = true; HUNTS.length = 0; }
setInterval(() => {
  if (game.state !== 'playing' || P.gi == null) return;
  for (const W of HUNTS) { W.pos.set(P.x, 0, P.z); if (P.state === 'ko') W.over = true; }
  for (let i = HUNTS.length - 1; i >= 0; i--) if (HUNTS[i].over) HUNTS.splice(i, 1);
  // the Skydeck: anyone who isn't a Scallywag gets mobbed
  if (onSkydeck() && P.gi !== SCALLY) {
    const crowd = enemies.filter(e => e.gi === SCALLY && !e.police && Math.abs(e.y - TOWER.deck) < 3 && Math.hypot(e.x - P.x, e.z - P.z) < 45 && !e.swimming);
    crowd.forEach(e => { e.special = null; e.pose = null; e.mhPose = null; e.tanning = false; if (!e.weapon) armNpc(e, 'fists'); });
    if (crowd.length) startHunt(SCALLY, crowd, 'Skydeck');
    return;
  }
  const own = turfAt(P.x, P.z), rival = own >= 0 && own !== P.gi && !(GANGS[own] && GANGS[own].retired) && !P.inside && !P.jailT && !(P.flying && P.y > 6);
  if (rival) {
    P.trespassT = (P.trespassT || 0) + 0.25; P.safeT = 0;
    if (P.trespassT > 2.5) {
      const near = enemies.filter(e => e.gi === own && !e.police && !e.special && !e.fight && e.state !== 'ko' && Math.hypot(e.x - P.x, e.z - P.z) < 26 && losClear(e.x, e.z, P.x, P.z));
      if (near.length) startHunt(own, near);
    }
  } else {
    P.trespassT = 0; P.safeT = (P.safeT || 0) + 0.25;
    if (P.safeT > 6) for (const W of HUNTS) if (!onSkydeck()) W.over = true;
  }
}, 250);
// ---------- first / third person ----------
function playerHeadBone() { return rig.glb && rig.glb.M && rig.glb.M.head ? rig.glb.M.head : (rig.bones && rig.bones.Head) || null; }
function setViewMode(fp) {
  cam.fp = !!fp; if (fp) cam.pitch = 0.04; try { localStorage.setItem('sn-view', fp ? 'fp' : 'tp'); } catch (e) { }
  const h = playerHeadBone(); if (h && !fp) h.scale.setScalar(1);
  const b = document.getElementById('viewBtn'); if (b) b.textContent = fp ? '1st person' : '3rd person';
  showBanner('Camera', fp ? 'First person' : 'Third person');
}
{ const b = document.getElementById('viewBtn'); if (b) b.addEventListener('click', () => setViewMode(!cam.fp)); }
try { if (localStorage.getItem('sn-view') === 'fp') setTimeout(() => setViewMode(true), 1500); } catch (e) { }
{ const b = document.getElementById('ccBtn'); if (b) b.addEventListener('click', () => CC.ui.toggle()); }
setTimeout(() => {                                   // characters you sent out before keep walking the streets
  let m = {}; try { m = JSON.parse(localStorage.getItem('scally_cc_chars_v1') || '{}') || {}; } catch (e) { }
  Object.values(m).filter(r => r.street).slice(0, 8).forEach((r, i) => setTimeout(() => CC.loadCatalog().then(() => CC.build(CC.ui.finalRecipe(r), { lite: true })).then(b => CC_GAME.spawn(b, r, true)).catch(() => { }), i * 900));
}, 4000);
''' + GLUE_B + '\n'
if GLUE_A in s:
    s = s[:s.index(GLUE_A)] + glue + s[s.index(GLUE_B) + len(GLUE_B) + 1:]
else:
    a2 = 'window.streetDemo = { explode,'
    assert a2 in s; s = s.replace(a2, glue + a2, 1)

# pause rendering of the street while the creator is open
s = s.replace("if (st === 'paused') { renderFrame(now); requestAnimationFrame(frame); return; }",
              "if (st === 'paused') { if (!window.CC_OPEN) renderFrame(now); requestAnimationFrame(frame); return; }")
# controls list + topbar button
if 'id="ccBtn"' not in s:
    s = s.replace('<button type="button" class="btn ghost" id="pauseBtn" aria-label="Pause">II</button>',
                  '<button type="button" class="btn ghost" id="ccBtn" aria-label="Character Creator" title="Character Creator (L)">Creator</button>\n      <button type="button" class="btn ghost" id="pauseBtn" aria-label="Pause">II</button>', 1)
if '<kbd>L</kbd>' not in s:
    s = s.replace('<li><span class="k"><kbd>O</kbd></span>teleport to the Skydeck</li>',
                  '<li><span class="k"><kbd>O</kbd></span>teleport to the Skydeck</li>\n      <li><span class="k"><kbd>L</kbd></span>Character Creator: edit the cast, build your own</li>', 1)
if "CC.base = 'cc/'" not in s:
    s = s.replace("CC.base = CC.base || 'cc/';", "CC.base = CC.base || 'cc/';")
s = s.replace("const CHAR_SRC = id => 'models/chars/' + id + '.glb';", "const CHAR_SRC = id => 'models/chars/' + id + '.glb.txt';")
if 'applyMHPose(rig, S, t)' not in s.split('// ==== CC GLUE BEGIN')[0]:
    s = s.replace("  if (rig.glb) updateGLBCharacter(rig);\n}", "  if (rig.glb) updateGLBCharacter(rig);\n  if (rig.glb && typeof applyMHPose === 'function') applyMHPose(rig, S, t);\n}", 1)
# Bully keeps his arms folded at the door; the Skydeck gets three models posing by the pool
if "special: 'poser'" not in s:
  s = s.replace("TW.cast.bully = castNpc('bully', 138.6, 0, TOWER.lobbyDoor[1] - 1.2, -Math.PI / 2, { special: 'bully', cash: 180, weapon: 'baton' });",
  "TW.cast.bully = castNpc('bully', 138.6, 0, TOWER.lobbyDoor[1] - 1.2, -Math.PI / 2, { special: 'bully', cash: 180, weapon: 'baton' }); TW.cast.bully.mhPose = 'drednicolson_arms_akimbo';")
  s = s.replace("TW.cast.kyle = castNpc('kyle', 138.8, 0, TOWER.tattooDoor[1] + 0.6, -Math.PI / 2, { special: 'kyle', cash: 60 });",
  "TW.cast.kyle = castNpc('kyle', 138.8, 0, TOWER.tattooDoor[1] + 0.6, -Math.PI / 2, { special: 'kyle', cash: 60 }); TW.cast.kyle.mhPose = 'callharvey3d_standingatease'; TW.cast.alvin.mhPose = 'callharvey3d_standingnatural';")
  s = s.replace("  TW.bartender = castNpc('ofmodel', BX + 1.4, D, BZ, Math.PI / 2, { special: 'bartender' }); TW.ofs.push(TW.bartender);",
  "  TW.bartender = castNpc('ofmodel', BX + 1.4, D, BZ, Math.PI / 2, { special: 'bartender' }); TW.ofs.push(TW.bartender);\n  { const [QX0, QX1, QZ0, QZ1] = TOWER.pool; for (let k = 0; k < 3; k++) { const x = QX0 + 2 + k * ((QX1 - QX0 - 4) / 2), z = QZ1 + 1.4; const m = castNpc(OFS[k % 3], x, D, z, Math.PI, { special: 'poser' }); m.mhPose = ['sohh_posing2', 'punkduck_pd_fashion01', 'sohh_posing5'][k]; TW.ofs.push(m); } }")

s = s.replace("const parse = buf => new Promise((res, rej) => new THREE.GLTFLoader().parse(buf, '', g => { g.name = name; res(g); }, rej));",
  "const parse = buf => (window.MeshoptDecoder ? MeshoptDecoder.ready : Promise.resolve()).then(() => new Promise((res, rej) => { const L = new THREE.GLTFLoader(); if (window.MeshoptDecoder) L.setMeshoptDecoder(MeshoptDecoder); L.parse(buf, '', g => { g.name = name; res(g); }, rej); }));")
s = s.replace("const ST = e.ew ? EW_STATS[e.ew] : null, col = e.ew && EW_INFO[e.ew]", "const ST = e.ew && !e.spellCol ? EW_STATS[e.ew] : null, col = e.spellCol ? e.spellCol : e.ew && EW_INFO[e.ew]", 1)
s = s.replace("function isHostile(e, t) {\n  if (!t || t === e", "function isHostile(e, t) {\n  if (t === P) return !!(e.fight && e.fight.playerHunt && e.gi !== P.gi && P.state === 'ok' && !e.fight.over);\n  if (!t || t === e", 1)
s = s.replace("  if (!t || t === P || t.state === 'ko') return;                      // The Artist is never a target",
  "  if (t === P) { if (from && from.fight && from.fight.playerHunt && from.gi !== P.gi) playerHit(dmg * (from.mean || 1) * (from.stats ? from.stats.str : 1), fx, fz, kind); return; }\n  if (!t || t.state === 'ko') return;", 1)
if 'function playerHit(' not in s:
    s = s.replace("function hurtPlayer(e, a) {", '''function playerHit(dmg, fx, fz, kind) {                     // hits from a crew that is hunting you (melee, bullets, spells)
  if (P.state !== 'ok' || P.invuln > 0 || game.state !== 'playing') return;
  const guarded = kind !== 'gun' && P.blocking && Math.abs(angDiff(Math.atan2(-fx, -fz), P.yaw)) < 1.3;
  const d = guarded ? dmg * 0.2 * (P.guardMul || 1) : dmg * 0.55;
  P.hp -= d; P.hurt = 0.35; P.flash = 0.12; P.invuln = kind === 'gun' ? 0.12 : 0.4; P.vx += fx * (kind === 'gun' ? 0.6 : 2); P.vz += fz * (kind === 'gun' ? 0.6 : 2);
  (guarded ? SFX.block : SFX.hurt)(); burst(P.x, P.y + 1.3, P.z, fx, fz, guarded ? 0x6fd0ff : 0x8a0f18, 6); cam.shake = Math.max(cam.shake, 0.05);
  if (P.hp <= 0) { P.hp = 0; P.state = 'ko'; P.koT = 0; P.atk = null; P.blocking = false; }
}
function hurtPlayer(e, a) {''', 1)
if 'id="gangBtn"' not in s:
    s = s.replace('<button type="button" class="btn ghost" id="viewBtn"', '<button type="button" class="btn ghost" id="gangBtn" aria-label="Your gang" title="Change your gang">Gang</button>\n      <button type="button" class="btn ghost" id="viewBtn"', 1)
# Skydeck teleport: Scallywags only
s = s.replace("function teleportSkydeck() {\n  if (!TOWER || P.jailT) return;", "function teleportSkydeck() {\n  if (!TOWER || P.jailT) return;\n  if (P.gi !== SCALLY) { showBanner('Skydeck', 'Scallywags only'); return; }", 1)
if 'cam.fp' not in s.split('// ==== CC GLUE BEGIN')[0]:
    s = s.replace("  const sy = Math.sin(cam.yaw), cy = Math.cos(cam.yaw);\n  const shoulder", '''  const sy = Math.sin(cam.yaw), cy = Math.cos(cam.yaw);
  if (cam.fp && !P.car) {                                 // first person: eyes at the head, the head itself folded away
    const hb = typeof playerHeadBone === 'function' && playerHeadBone(), hp = _fpV || (_fpV = new THREE.Vector3());
    if (hb) { hb.scale.setScalar(0.001); hb.updateMatrixWorld(true); rig.root.updateMatrixWorld(true); hb.getWorldPosition(hp); hp.y += 0.07; } else hp.set(P.x, P.y + 1.62, P.z);
    hp.x -= sy * 0.12; hp.z -= cy * 0.12;
    const p_ = clamp(cam.pitch, -1.2, 1.2);
    camera.position.copy(hp); camera.lookAt(hp.x - sy * Math.cos(p_) * 5, hp.y - Math.sin(p_) * 5, hp.z - cy * Math.cos(p_) * 5);
    cam.fov += (72 - cam.fov) * damp(4, dt); if (Math.abs(camera.fov - cam.fov) > 0.01) { camera.fov = cam.fov; camera.updateProjectionMatrix(); }
    return;
  } else if (!cam.fp && typeof playerHeadBone === 'function') { const hb = playerHeadBone(); if (hb && hb.scale.x < 0.5) hb.scale.setScalar(1); }
  const shoulder''', 1)
    s = s.replace("function updateCamera(dt, now, s) {", "let _fpV = null;\nfunction updateCamera(dt, now, s) {", 1)
if 'id="viewBtn"' not in s:
    s = s.replace('<button type="button" class="btn ghost" id="ccBtn"', '<button type="button" class="btn ghost" id="viewBtn" aria-label="Camera view" title="1 = first person, 3 = third person">3rd person</button>\n      <button type="button" class="btn ghost" id="ccBtn"', 1)
s = s.replace('title="Character Creator (L)"', 'title="Character Creator (Z)"')
if '<kbd>Z</kbd>' not in s:
    s = s.replace('<li><span class="k"><kbd>O</kbd></span>teleport to the Skydeck</li>', '<li><span class="k"><kbd>O</kbd></span>teleport to the Skydeck</li>\n      <li><span class="k"><kbd>Z</kbd></span>Character Creator: build and dress your characters</li>\n      <li><span class="k"><kbd>1</kbd><kbd>3</kbd></span>first person / third person</li>', 1)
s = s.replace('<li><span class="k"><kbd>L</kbd></span>Character Creator: edit the cast, build your own</li>', '<li><span class="k"><kbd>Z</kbd></span>Character Creator: build and dress your characters</li>\n      <li><span class="k"><kbd>1</kbd><kbd>3</kbd></span>first person / third person</li>')
import re as _re, json as _json
_tj = open('/home/claude/cyber/out/tower.json').read()
s = _re.sub(r'(<script type="application/json" id="tower-data">).*?(</script>)', lambda m: m.group(1) + _tj + m.group(2), s, count=1, flags=_re.S)
# Brickell streets: palms/planters footprints (built by cyber/build_street_bk.py)
import os as _os
if _os.path.exists('/home/claude/cyber/outbk/street.json'):
    _sj = open('/home/claude/cyber/outbk/street.json').read()
    s = _re.sub(r'(<script type="application/json" id="street-data">).*?(</script>)', lambda m: m.group(1) + _sj + m.group(2), s, count=1, flags=_re.S)
open(S, 'w').write(s)
print('patched', len(s))
