// Geographic pedestrians: the existing cast walking the mapped sidewalks around the player.
// Source of the block inlined in index.html between GEOPEDS:BEGIN and GEOPEDS:END.
//   /?peds=off   turns the module off
// Ambient only: they walk, pause, give way to the player and are recycled out of sight. They are not in the combat, gang or
// police lists, so the gang, police and Skydeck systems are unaffected. Sidewalk data is read, never edited.
const GEOPEDS = (function () {
  const on = new URLSearchParams(location.search).get('peds') !== 'off';
  // Who walks where: each gang's own members on their turf, everyone else anywhere. Only characters that are still in the cast.
  const ANYWHERE = ['bob', 'bobbybeyond', 'thaiky', 'fi', 'finley', 'spy', 'bigmama', 'ingrid', 'joshua', 'bigbro', 'twerker'];
  const TURF = { 'ot-boys': ['otboy1', 'otboy4', 'otgirl2', 'otgirl3'], 'ocho-kings': ['ochoking1', 'ochoking2', 'ochoking3', 'ochoking4'], 'the-dogs': ['dog1', 'dog2', 'dog3', 'dog4'], 'the-dragons': ['dragon1', 'dragon2', 'dragon3', 'dragon4'] };
  const ROAMERS = ['outlander1', 'outlander2', 'outlander3', 'outlander4'];   // no turf of their own; they keep out of Scallywag and police ground
  const NEAR = 26, FAR = 115, CELL = 100;
  const S = { ready: false, paths: [], ends: new Map(), cells: new Map(), peds: [], loading: 0, last: 0, error: null };
  let seed = 7331; const rnd = () => { seed |= 0; seed = seed + 0x6D2B79F5 | 0; let t = Math.imul(seed ^ seed >>> 15, 1 | seed); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; };
  const key = p => Math.round(p[0]) + ',' + Math.round(p[1]);
  function start(data) {
    if (!on || S.ready) return;
    try {
      for (const r of data.paths || []) {
        if (!r.pts || r.pts.length < 2 || r.deck || r.layer || r.bridge || r.tunnel) continue;
        const cum = [0]; for (let i = 1; i < r.pts.length; i++) cum.push(cum[i - 1] + Math.hypot(r.pts[i][0] - r.pts[i - 1][0], r.pts[i][1] - r.pts[i - 1][1]));
        const p = { pts: r.pts, cum, len: cum[cum.length - 1] }; if (p.len < 6) continue; S.paths.push(p);
        for (const end of [0, 1]) { const k = key(r.pts[end ? r.pts.length - 1 : 0]); if (!S.ends.has(k)) S.ends.set(k, []); S.ends.get(k).push([p, end]); }
        const seen = new Set(); for (const q of r.pts) { const ck = Math.floor(q[0] / CELL) + ',' + Math.floor(q[1] / CELL); if (seen.has(ck)) continue; seen.add(ck); if (!S.cells.has(ck)) S.cells.set(ck, []); S.cells.get(ck).push(p); }
      }
      const ok = id => CHAR_DB[id] && !isDeletedCharacter(id), cast = [];
      for (const id of ANYWHERE.filter(ok)) cast.push([id, null], [id, null]);                    // two of each, so quiet districts are not empty
      for (const [turf, ids] of Object.entries(TURF)) for (const id of ids.filter(ok)) cast.push([id, turf], [id, turf]);
      for (const id of ROAMERS.filter(ok)) cast.push([id, 'roam']);
      if (!cast.length || !S.paths.length) return;
      for (let i = 0; i < cast.length; i++) {
        const [id, turf] = cast[i], rig = buildRig('thug', 0x666670, { cast: id }); rig.root.visible = false;
        S.peds.push({ ambient: true, rig, char: rig.char, turf, x: 0, y: 0, z: 0, vx: 0, vz: 0, vy: 0, yaw: 0, grounded: true, phase: rnd() * 6, airBlend: 0, squat: 0, ax: 0, az: 0, turnRate: 0, leanF: 0, leanR: 0, hp: 60, maxHp: 60, state: 'idle', koT: 0, stun: 0, cool: 0, flash: 0, hurt: 0, atk: null, guardAmt: 0, blocking: false, scale: 1,
          lodSlot: i % 3, lodAcc: 0, speed: 1.15 + rnd() * 0.45, path: null, s: 0, dir: 1, seg: 1, pause: 0, live: false, dressed: false, side: (rnd() - 0.5) * 1.1 });
      }
      S.ready = true;
    } catch (error) { S.error = String(error && error.stack || error); console.warn('[peds] ' + S.error); }
  }
  // Where each sidewalk path lies on a carriageway, metre by metre. Walkers stop at the kerb until the road is clear, and
  // paths that run along inside a road for a long way are not used at all.
  let grid = null;
  function roadGrid() {
    if (grid || typeof GEOTRAFFIC === 'undefined' || !GEOTRAFFIC.S.graph) return grid; grid = new Map();
    for (const r of GEOTRAFFIC.roads()) { if (r.deck || r.bridge) continue; const half = (r.width || 6.6) / 2; for (let i = 1; i < r.pts.length; i++) { const a = r.pts[i - 1], b = r.pts[i], seg = [a[0], a[1], b[0], b[1], half], n = Math.max(1, Math.ceil(Math.hypot(b[0] - a[0], b[1] - a[1]) / 12));
      for (let k = 0; k <= n; k++) { const key = Math.floor((a[0] + (b[0] - a[0]) * k / n) / 24) + ',' + Math.floor((a[1] + (b[1] - a[1]) * k / n) / 24); let l = grid.get(key); if (!l) grid.set(key, l = []); if (l[l.length - 1] !== seg) l.push(seg); } } }
    return grid;
  }
  function onCarriageway(x, z) {
    const gx = Math.floor(x / 24), gz = Math.floor(z / 24);
    for (let i = gx - 1; i <= gx + 1; i++) for (let j = gz - 1; j <= gz + 1; j++) for (const g of grid.get(i + ',' + j) || []) { const dx = g[2] - g[0], dz = g[3] - g[1], u = Math.max(0, Math.min(1, ((x - g[0]) * dx + (z - g[1]) * dz) / (dx * dx + dz * dz || 1))); if (Math.hypot(x - g[0] - dx * u, z - g[1] - dz * u) < g[4] - 0.2) return true; }
    return false;
  }
  function survey(p) {                                                     // p.road[m] = 1 where metre m of the path is on a road; p.bad when it walks along one
    if (p.road) return true; if (typeof GEOTRAFFIC === 'undefined' || !GEOTRAFFIC.on) { p.road = new Uint8Array(1); p.bad = false; return true; }   // no traffic, nothing to wait for
    if (!roadGrid()) return false; const n = Math.ceil(p.len) + 1; p.road = new Uint8Array(n); let run = 0, longest = 0;
    for (let m = 0; m < n; m++) { const [x, z] = at(p, Math.min(p.len, m)); if (onCarriageway(x, z)) { p.road[m] = 1; run++; longest = Math.max(longest, run); } else run = 0; }
    p.bad = longest > 34; return true;
  }
  const roadAt = (p, s) => p.road ? p.road[Math.max(0, Math.min(p.road.length - 1, Math.round(s)))] : 0;
  function dress(e) {                                                      // one model download at a time, shared by every ped that wears it
    if (e.dressed || e.asked || S.loading > 1) return; e.asked = true; S.loading++;
    const id = e.char, ready = CHAR_MODELS[id] ? Promise.resolve(CHAR_MODELS[id]) : loadGLBCharacter(CHAR_SRC(id), id);
    ready.then(g => { CHAR_MODELS[id] = g; dressNpc(e.rig); e.dressed = true; }).catch(error => { e.failed = true; console.warn('[peds] ' + id + ' ' + error.message); }).finally(() => { S.loading--; });
  }
  function at(p, s, hint) {
    let i = hint && hint < p.cum.length ? hint : 1; while (i < p.cum.length - 1 && p.cum[i] < s) i++; while (i > 1 && p.cum[i - 1] > s) i--;
    const a = p.pts[i - 1], b = p.pts[i], t = Math.min(1, Math.max(0, (s - p.cum[i - 1]) / Math.max(1e-6, p.cum[i] - p.cum[i - 1])));
    return [a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, Math.atan2(b[0] - a[0], b[1] - a[1]), i];
  }
  function spawn(e, warm) {
    for (let tries = 0; tries < 10; tries++) {
      const list = S.cells.get(Math.floor((P.x + (rnd() * 2 - 1) * FAR) / CELL) + ',' + Math.floor((P.z + (rnd() * 2 - 1) * FAR) / CELL)); if (!list) continue;
      const p = list[Math.floor(rnd() * list.length)]; if (!survey(p) || p.bad) continue; const s = rnd() * p.len; if (roadAt(p, s)) continue; const [x, z, h, seg] = at(p, s), d = Math.hypot(x - P.x, z - P.z);
      if (d > FAR || d < (warm ? 5 : NEAR) || S.peds.some(o => o.live && Math.abs(o.x - x) < 1.5 && Math.abs(o.z - z) < 1.5)) continue;
      const floor = CC_GAME.portGroundAt ? CC_GAME.portGroundAt(x, z, 1.5) : 0; if (floor === null || floor > 1.5) continue;
      if (CC_GAME.cityPlaytest && CC_GAME.cityPlaytest.territoryAt) { const here = CC_GAME.cityPlaytest.territoryAt(x, z); if (here === 'police' || (e.turf && (e.turf === 'roam' ? here === 'scallywags' : here !== e.turf))) continue; }   // the port belongs to the police: nobody else walks there
      if (!warm && actorInView({ x, y: floor, z, scale: 1 }) && d < 70) continue;   // never pop in on screen close by
      const dir = rnd() < 0.5 ? 1 : -1; Object.assign(e, { path: p, s, seg, dir, x, z, y: floor, yaw: dir > 0 ? h : h + Math.PI, vx: 0, vz: 0, pause: 0, live: true }); return true;
    }
    return false;
  }
  function step(e, dt) {
    const p = e.path;
    if (e.pause > 0) { e.pause -= dt; e.vx *= Math.exp(-8 * dt); e.vz *= Math.exp(-8 * dt); return; }
    const dx = P.x - e.x, dz = P.z - e.z, f = dx * Math.sin(e.yaw) + dz * Math.cos(e.yaw), l = dx * Math.cos(e.yaw) - dz * Math.sin(e.yaw);
    const blocked = Math.abs(P.y - e.y) < 2 && f > -0.2 && f < 1.5 && Math.abs(l) < 0.8;   // gives way instead of walking through you
    let v = blocked ? 0 : e.speed; const here = roadAt(p, e.s), ahead = roadAt(p, e.s + e.dir * 1.2); e.onRoad = !!here;
    if (!here && ahead) {                                                  // at the kerb: look both ways, and wait for a gap
      const [cx, cz] = at(p, Math.max(0, Math.min(p.len, e.s + e.dir * 4))); if (GEOTRAFFIC.carsNear(cx, cz, 24) && (e.kerb = (e.kerb || 0) + dt) < 25) v = 0; else e.kerb = 0;
    } else if (here) v = e.speed * 1.25;                                    // and cross briskly
    e.s += e.dir * v * dt;
    if (e.s <= 0 || e.s >= p.len) {
      const end = e.s <= 0 ? 0 : 1, opts = (S.ends.get(key(p.pts[end ? p.pts.length - 1 : 0])) || []).filter(o => o[0] !== p);
      const good = opts.filter(o => survey(o[0]) && !o[0].bad);
      if (good.length && rnd() < 0.85) { const [np, nend] = good[Math.floor(rnd() * good.length)]; e.path = np; e.dir = nend ? -1 : 1; e.s = nend ? np.len : 0; e.seg = 1; }
      else { e.dir *= -1; e.s = Math.max(0, Math.min(p.len, e.s)); e.pause = 1.5 + rnd() * 4; }
    } else if (rnd() < dt * 0.012) e.pause = 2 + rnd() * 5;                 // stops to look at something
    const [x, z, h, seg] = at(e.path, e.s, e.seg); e.seg = seg; const face = e.dir > 0 ? h : h + Math.PI;
    const tx = x + Math.cos(face) * e.side, tz = z - Math.sin(face) * e.side, k = 1 - Math.exp(-6 * dt), nx = e.x + (tx - e.x) * k, nz = e.z + (tz - e.z) * k;
    e.vx += ((nx - e.x) / Math.max(dt, 1e-3) - e.vx) * (1 - Math.exp(-7 * dt)); e.vz += ((nz - e.z) / Math.max(dt, 1e-3) - e.vz) * (1 - Math.exp(-7 * dt)); e.x = nx; e.z = nz;
    e.yaw += angDiff(face, e.yaw) * (1 - Math.exp(-6 * dt));
  }
  function frame(now) {
    if (!on || !S.ready || S.error) return;
    const active = typeof geographicWorldActive === 'function' && geographicWorldActive() && !P.inside && (game.state === 'playing' || game.state === 'menu');
    const t = performance.now() / 1000, dt = Math.min(0.05, S.last ? t - S.last : 0.016); S.last = t;
    let budget = 3;
    for (const e of S.peds) {
      if (!active) { e.rig.root.visible = false; continue; }
      if (!e.live) { e.rig.root.visible = false; if (budget-- > 0) spawn(e, !S.warm); continue; }
      const d = Math.hypot(e.x - P.x, e.z - P.z); if (d > FAR + 30 || ((frameNo + e.lodSlot * 7) % 45 === 0 && CC_GAME.cityPlaytest && CC_GAME.cityPlaytest.territoryAt(e.x, e.z) === 'police')) { e.live = false; e.rig.root.visible = false; continue; }
      step(e, dt); if (!e.dressed) { if (!e.failed) dress(e); e.rig.root.visible = false; continue; }
      const vis = d < (HIGH_QUALITY ? 95 : 80) && actorInView(e); e.rig.root.visible = vis; e.lodAcc += dt; if (!vis) continue;
      if (d > 34 && (frameNo + e.lodSlot) % 3) { e.rig.root.position.set(e.x, e.y, e.z); continue; }
      animateRig(e.rig, e, Math.min(e.lodAcc, 0.15), now || t); e.lodAcc = 0;
    }
    if (active) S.warm = true;
  }
  const onRoad = () => S.peds.filter(e => e.live && e.onRoad);
  const stats = () => ({ on, ready: S.ready, crossing: S.peds.filter(e => e.live && e.onRoad).length, waiting: S.peds.filter(e => e.live && e.kerb > 0).length, error: S.error, paths: S.paths.length, peds: S.peds.length, live: S.peds.filter(e => e.live).length, dressed: S.peds.filter(e => e.dressed).length, shown: S.peds.filter(e => e.rig.root.visible).length });
  return { on, start, frame, stats, onRoad };
})();
