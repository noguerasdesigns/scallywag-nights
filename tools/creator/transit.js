// ==== TRANSIT BEGIN ====
// ---------- Brickell transit: the Metromover loop and the Metrorail. Trains run on their own, stop at every station;
// walk up to a station's street elevator and press G to ride, G again at any stop to get off. ----------
const TRANSIT = (() => { try { return JSON.parse(document.getElementById('transit-data').textContent); } catch (e) { return null; } })();
const TR = { lines: [], ride: null, wait: null, root: new THREE.Group(), prompt: null };
(function buildTransit() {
  if (!TRANSIT) return;
  scene.add(TR.root);
  const M = (c, o = {}) => new THREE.MeshStandardMaterial(Object.assign({ color: c, roughness: 0.6, metalness: 0.2 }, o));
  const MAT = { conc: M(0xd8d6ce, { roughness: 0.8 }), steel: M(0xb8bcc4, { metalness: 0.9, roughness: 0.25 }), white: M(0xf3f3ef, { metalness: 0.3, roughness: 0.35 }),
    blue: M(0x1d5fbf), orange: M(0xf07a14), green: M(0x15a050), dark: M(0x15171c, { metalness: 0.4 }), glass: M(0x1a2a3a, { metalness: 0.8, roughness: 0.08, transparent: true, opacity: 0.55 }),
    win: new THREE.MeshBasicMaterial({ color: 0xcfe9ff }), led: new THREE.MeshBasicMaterial({ color: 0x00e5ff }), warm: new THREE.MeshBasicMaterial({ color: 0xffe7c2 }),
    red: new THREE.MeshBasicMaterial({ color: 0xff3355 }), amber: new THREE.MeshBasicMaterial({ color: 0xffb020 }) };
  // merge many boxes of one material into a single mesh
  const batches = new Map();
  const tmpM = new THREE.Matrix4(), tmpQ = new THREE.Quaternion(), tmpE = new THREE.Euler(), boxG = new THREE.BoxGeometry(1, 1, 1).toNonIndexed();
  function addBox(mat, cx, cy, cz, w, h, d, yaw = 0) {
    let b = batches.get(mat); if (!b) batches.set(mat, b = { p: [], n: [] });
    tmpQ.setFromEuler(tmpE.set(0, yaw, 0)); tmpM.compose(new THREE.Vector3(cx, cy, cz), tmpQ, new THREE.Vector3(w, h, d));
    const P_ = boxG.attributes.position, N_ = boxG.attributes.normal, v = new THREE.Vector3(), nm = new THREE.Matrix3().getNormalMatrix(tmpM);
    for (let i = 0; i < P_.count; i++) { v.fromBufferAttribute(P_, i).applyMatrix4(tmpM); b.p.push(v.x, v.y, v.z); v.fromBufferAttribute(N_, i).applyMatrix3(nm).normalize(); b.n.push(v.x, v.y, v.z); }
  }
  function flush(parent) {
    for (const [mat, b] of batches) {
      const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute(b.p, 3)); g.setAttribute('normal', new THREE.Float32BufferAttribute(b.n, 3));
      const m = new THREE.Mesh(g, mat); m.matrixAutoUpdate = false; m.receiveShadow = true; parent.add(m);
    }
    batches.clear();
  }
  const sign = (text, sub, col) => textCanvas(512, 128, (x, w, h) => {
    x.fillStyle = '#0d1420'; x.fillRect(0, 0, w, h); x.fillStyle = col; x.fillRect(0, 0, 18, h);
    x.font = '700 54px "Barlow Condensed", "Arial Narrow", sans-serif'; x.fillStyle = '#ffffff'; x.textBaseline = 'middle'; x.fillText(text, 36, h * 0.4);
    x.font = '500 28px "Barlow Condensed", sans-serif'; x.fillStyle = col; x.fillText(sub, 36, h * 0.8);
  });
  function signBoard(parent, text, sub, col, x, y, z, yaw, w = 4.4) {
    const m = new THREE.Mesh(new THREE.PlaneGeometry(w, w / 4), new THREE.MeshBasicMaterial({ map: sign(text, sub, col), side: THREE.DoubleSide }));
    m.position.set(x, y, z); m.rotation.y = yaw; parent.add(m); return m;
  }
  // ---- path sampling ----
  function makePath(pts, loop) {
    const P2 = pts.map(p => ({ x: p[0], z: p[1] })), cum = [0];
    for (let i = 1; i < P2.length + (loop ? 1 : 0); i++) { const a = P2[i - 1], b = P2[i % P2.length]; cum.push(cum[i - 1] + Math.hypot(b.x - a.x, b.z - a.z)); }
    const L = cum[cum.length - 1];
    function at(s, out) {
      if (loop) s = ((s % L) + L) % L; else s = clamp(s, 0, L);
      let lo = 0, hi = cum.length - 1; while (hi - lo > 1) { const mid = (lo + hi) >> 1; if (cum[mid] <= s) lo = mid; else hi = mid; }
      const a = P2[lo % P2.length], b = P2[(lo + 1) % P2.length], t = (s - cum[lo]) / Math.max(1e-6, cum[lo + 1] - cum[lo]);
      out.x = a.x + (b.x - a.x) * t; out.z = a.z + (b.z - a.z) * t; out.yaw = Math.atan2(b.x - a.x, b.z - a.z); return out;
    }
    function nearest(x, z) { let best = 0, bd = 1e9; for (let i = 0; i < P2.length; i++) { const d = Math.hypot(P2[i].x - x, P2[i].z - z); if (d < bd) { bd = d; best = cum[i]; } } return best; }
    return { at, L, nearest, loop };
  }
  // ---- trains ----
  function carMesh(kind, len) {
    const g = new THREE.Group(), add = (mat, x, y, z, w, h, d) => { const m = new THREE.Mesh(new THREE.BoxGeometry(w, h, d), mat); m.position.set(x, y, z); g.add(m); return m; };
    if (kind === 'mover') {                                            // rubber-tyred people mover: white, blue stripe, big windows
      add(MAT.white, 0, 1.55, 0, 2.5, 2.7, len - 0.6); add(MAT.white, 0, 1.45, 0, 2.3, 2.5, len);
      add(MAT.blue, 0, 0.55, 0, 2.54, 0.35, len - 0.4); add(MAT.blue, 0, 2.95, 0, 2.3, 0.12, len - 1.2);
      add(MAT.win, 1.27, 1.75, 0, 0.02, 1.15, len - 1.6); add(MAT.win, -1.27, 1.75, 0, 0.02, 1.15, len - 1.6);
      for (const s of [-1, 1]) { add(MAT.win, 0, 1.75, s * (len / 2 + 0.01), 1.9, 1.1, 0.02); add(MAT.warm, 0.8, 0.75, s * (len / 2 + 0.02), 0.3, 0.14, 0.02); add(MAT.warm, -0.8, 0.75, s * (len / 2 + 0.02), 0.3, 0.14, 0.02); }
      add(MAT.dark, 0, 0.12, 0, 2.0, 0.3, len - 1.5); add(MAT.steel, 0, 3.05, 0, 1.4, 0.18, len * 0.5);
    } else {                                                           // Metrorail: stainless car with orange and green stripes
      add(MAT.steel, 0, 2.0, 0, 3.1, 3.4, len); add(MAT.dark, 0, 2.45, 0, 3.14, 0.95, len - 1.0);
      add(MAT.win, 1.58, 2.45, 0, 0.02, 0.7, len - 1.8); add(MAT.win, -1.58, 2.45, 0, 0.02, 0.7, len - 1.8);
      add(MAT.orange, 0, 1.55, 0, 3.14, 0.2, len - 0.2); add(MAT.green, 0, 1.3, 0, 3.14, 0.2, len - 0.2);
      for (const dz of [-len * 0.3, 0, len * 0.3]) { add(MAT.dark, 1.57, 1.9, dz, 0.03, 2.4, 1.4); add(MAT.dark, -1.57, 1.9, dz, 0.03, 2.4, 1.4); }
      for (const s of [-1, 1]) { add(MAT.win, 0, 2.6, s * (len / 2 + 0.01), 2.2, 0.9, 0.02); add(MAT.amber, 0, 3.35, s * (len / 2 + 0.02), 1.6, 0.25, 0.02);
        add(MAT.warm, 1.0, 1.1, s * (len / 2 + 0.02), 0.35, 0.18, 0.02); add(MAT.warm, -1.0, 1.1, s * (len / 2 + 0.02), 0.35, 0.18, 0.02); }
      add(MAT.dark, 0, 0.35, len * 0.32, 2.4, 0.7, 2.6); add(MAT.dark, 0, 0.35, -len * 0.32, 2.4, 0.7, 2.6);
    }
    g.traverse(o => { if (o.isMesh) { o.castShadow = false; } }); return g;
  }
  function addTrain(line, track, s, dir) {
    const cars = []; for (let i = 0; i < line.def.cars; i++) { const c = carMesh(line.kind, line.def.carLen); TR.root.add(c); cars.push(c); }
    const T = { line, track, s, v: 0, dir, cars, state: 'run', dwellT: 0, stopIdx: -1, nextStop: null };
    line.trains.push(T); return T;
  }
  // ---------- Metromover ----------
  const mv = TRANSIT.mover;
  { const L = { kind: 'mover', def: mv, trains: [], path: makePath(mv.path, true), stations: [] }; TR.lines.push(L);
    const top = mv.deck + mv.depth, G = new THREE.Group(); TR.root.add(G);
    for (let i = 0; i < mv.path.length; i++) {                         // guideway: concrete beam with low side walls and a light line
      const a = mv.path[i], b = mv.path[(i + 1) % mv.path.length], cx = (a[0] + b[0]) / 2, cz = (a[1] + b[1]) / 2, len = Math.hypot(b[0] - a[0], b[1] - a[1]) + 0.08, yaw = Math.atan2(b[0] - a[0], b[1] - a[1]);
      const ox = Math.cos(yaw), oz = -Math.sin(yaw);
      addBox(MAT.conc, cx, mv.deck + mv.depth / 2, cz, mv.width, mv.depth, len, yaw);
      for (const s of [-1, 1]) { addBox(MAT.conc, cx + ox * s * 1.3, top + 0.22, cz + oz * s * 1.3, 0.2, 0.45, len, yaw); addBox(MAT.led, cx + ox * s * 1.42, mv.deck + 0.08, cz + oz * s * 1.42, 0.04, 0.07, len, yaw); }
    }
    for (const [[px, pz], [gx, gz]] of mv.pillars) {                 // pillars on the sidewalk with a cap beam out to the guideway
      const cyl = new THREE.Mesh(new THREE.CylinderGeometry(0.38, 0.42, mv.deck - 0.6, 12), MAT.conc); cyl.position.set(px, (mv.deck - 0.6) / 2, pz); G.add(cyl);
      const len = Math.hypot(gx - px, gz - pz) + 1.4; addBox(MAT.conc, (px + gx) / 2, mv.deck - 0.5, (pz + gz) / 2, 0.9, 1.0, len, Math.atan2(gx - px, gz - pz));
      solids.push({ x0: px - 0.45, x1: px + 0.45, z0: pz - 0.45, z1: pz + 0.45, h: mv.deck });
    }
    for (const st of mv.stations) {                                    // side platform, canopy, name boards, street elevator
      const [x, z] = st.p, [sx, sz] = st.side, along = sx ? [0, 1] : [1, 0], yaw = sx ? 0 : Math.PI / 2;
      const px = x + sx * 3.2, pz = z + sz * 3.2, w = sx ? 3.6 : 22, d = sx ? 22 : 3.6;
      addBox(MAT.conc, px, mv.deck + 0.4, pz, w, 0.5, d); addBox(MAT.dark, px + sx * 1.6, mv.deck + 1.2, pz + sz * 1.6, sx ? 0.08 : 22, 1.1, sx ? 22 : 0.08);
      addBox(MAT.white, x + sx * 1.6, mv.deck + 4.6, z + sz * 1.6, sx ? 7.4 : 24, 0.3, sx ? 24 : 7.4); addBox(MAT.warm, x + sx * 1.6, mv.deck + 4.42, z + sz * 1.6, sx ? 6.8 : 23, 0.05, sx ? 23 : 6.8);
      for (const k of [-10, -3.5, 3.5, 10]) addBox(MAT.steel, px + sx * 1.4 + along[0] * k, mv.deck + 2.6, pz + sz * 1.4 + along[1] * k, 0.18, 3.6, 0.18);
      for (const e of [-1, 1]) signBoard(G, st.n.toUpperCase(), 'METROMOVER · BRICKELL LOOP', '#3a8bff', px + along[0] * e * 11.6, mv.deck + 3.4, pz + along[1] * e * 11.6, yaw + (e > 0 ? 0 : Math.PI));
      const [kx, kz] = st.kiosk;                                       // glass elevator tower down to the street
      addBox(MAT.dark, kx, (mv.deck + 0.6) / 2, kz, 1.9, mv.deck + 0.6, 1.9); addBox(MAT.glass, kx, (mv.deck + 0.6) / 2, kz, 2.0, mv.deck + 0.4, 2.0);
      addBox(MAT.led, kx, mv.deck + 0.75, kz, 2.1, 0.1, 2.1);
      const m = new THREE.Mesh(new THREE.PlaneGeometry(1.4, 1.4), new THREE.MeshBasicMaterial({ map: textCanvas(128, 128, (c, w, h) => { c.fillStyle = '#1d5fbf'; c.beginPath(); c.arc(64, 64, 60, 0, 7); c.fill(); c.fillStyle = '#fff'; c.font = '900 84px Arial'; c.textAlign = 'center'; c.textBaseline = 'middle'; c.fillText('M', 64, 68); }), side: THREE.DoubleSide }));
      m.position.set(kx, 3.2, kz); m.rotation.y = Math.atan2(-sx, -sz) + Math.PI; G.add(m);
      solids.push({ x0: kx - 1.0, x1: kx + 1.0, z0: kz - 1.0, z1: kz + 1.0, h: mv.deck });
      L.stations.push({ n: st.n, s: L.path.nearest(x, z), kiosk: st.kiosk, exit: [kx + (sx ? sx * 1.8 : 0) + (sx ? 0 : 0), kz + (sz ? sz * 1.8 : 0)] });
    }
    flush(G);
    L.stations.sort((a, b) => a.s - b.s);
    addTrain(L, 0, L.stations[0].s - 2, 1); addTrain(L, 0, L.stations[0].s + L.path.L / 2, 1);
  }
  // ---------- Metrorail ----------
  const rl = TRANSIT.rail;
  { const top = rl.deck + rl.depth, G = new THREE.Group(); TR.root.add(G);
    const X = (rl.tracks[0] + rl.tracks[1]) / 2, len = rl.z1 - rl.z0;
    addBox(MAT.conc, X, rl.deck + rl.depth / 2, (rl.z0 + rl.z1) / 2, rl.width, rl.depth, len);       // box-girder deck
    addBox(MAT.conc, X, rl.deck - 0.4, (rl.z0 + rl.z1) / 2, rl.width * 0.55, 0.8, len);
    for (const s of [-1, 1]) { addBox(MAT.conc, X + s * (rl.width / 2 - 0.1), top + 0.5, (rl.z0 + rl.z1) / 2, 0.25, 1.0, len); addBox(MAT.amber, X + s * (rl.width / 2 + 0.02), rl.deck + 0.3, (rl.z0 + rl.z1) / 2, 0.04, 0.08, len); }
    for (const tx of rl.tracks) for (const s of [-0.72, 0.72]) addBox(MAT.steel, tx + s, top + 0.12, (rl.z0 + rl.z1) / 2, 0.12, 0.16, len);
    for (const z of rl.portals) {                                      // portal frames: a column on each sidewalk, a cross beam over the avenue
      for (const s of [-1, 1]) { const cx = X + s * 9.9; const c = new THREE.Mesh(new THREE.BoxGeometry(1.2, rl.deck, 1.2), MAT.conc); c.position.set(cx, rl.deck / 2, z); G.add(c); solids.push({ x0: cx - 0.65, x1: cx + 0.65, z0: z - 0.65, z1: z + 0.65, h: rl.deck }); }
      addBox(MAT.conc, X, rl.deck - 0.7, z, 21.0, 1.4, 1.6);
    }
    for (const z of [rl.z0, rl.z1]) addBox(MAT.red, X, top + 0.8, z, rl.width, 0.25, 0.25);
    const L = { kind: 'rail', def: rl, trains: [], path: makePath([[0, rl.z0], [0, rl.z1]], false), stations: [] }; TR.lines.push(L);
    for (const st of rl.stations) {
      const z = st.p[1];
      for (const s of [-1, 1]) {                                       // side platforms, canopies, name boards
        const px = X + s * (rl.width / 2 + 1.9); addBox(MAT.conc, px, top + 0.55, z, 3.6, 0.5, 42); addBox(MAT.white, px - s * 0.6, top + 5.0, z, 5.4, 0.3, 44);
        addBox(MAT.warm, px - s * 0.6, top + 4.82, z, 4.8, 0.05, 42); for (const k of [-18, -6, 6, 18]) addBox(MAT.steel, px + s * 1.5, top + 2.8, z + k, 0.2, 4.4, 0.2);
        addBox(MAT.conc, px, rl.deck / 2, z + 16, 1.6, rl.deck, 1.6);
        signBoard(G, st.n.toUpperCase(), 'METRORAIL · ORANGE & GREEN LINES', '#f07a14', px + s * 1.3, top + 3.6, z, s > 0 ? Math.PI / 2 : -Math.PI / 2, 5.2);
      }
      const [kx, kz] = st.kiosk;
      addBox(MAT.dark, kx, (top + 0.6) / 2, kz, 2.4, top + 0.6, 2.4); addBox(MAT.glass, kx, (top + 0.6) / 2, kz, 2.5, top + 0.4, 2.5); addBox(MAT.amber, kx, top + 0.8, kz, 2.6, 0.12, 2.6);
      addBox(MAT.conc, (kx + X + rl.width / 2 + 3.7) / 2, top + 0.55, kz, Math.abs(kx - X - rl.width / 2 - 3.7) + 1.2, 0.4, 2.2);   // bridge from the elevator to the platform
      const m = new THREE.Mesh(new THREE.PlaneGeometry(1.6, 1.6), new THREE.MeshBasicMaterial({ map: textCanvas(128, 128, (c, w, h) => { c.fillStyle = '#f07a14'; c.fillRect(4, 4, 120, 120); c.fillStyle = '#15a050'; c.fillRect(4, 92, 120, 32); c.fillStyle = '#fff'; c.font = '900 76px Arial'; c.textAlign = 'center'; c.textBaseline = 'middle'; c.fillText('M', 64, 54); }), side: THREE.DoubleSide }));
      m.position.set(kx - 1.27, 3.4, kz); m.rotation.y = -Math.PI / 2; G.add(m);
      solids.push({ x0: kx - 1.25, x1: kx + 1.25, z0: kz - 1.25, z1: kz + 1.25, h: top });
      L.stations.push({ n: st.n, s: z - rl.z0, kiosk: st.kiosk, exit: [kx - 2.2, kz] });
    }
    flush(G);
    addTrain(L, 0, L.stations[0].s - 1, 1); addTrain(L, 1, L.stations[2].s + 1, -1);
  }
  TR.prompt = (() => { const b = document.createElement('div'); b.id = 'transitPrompt'; b.hidden = true; document.body.appendChild(b); return b; })();
  const st = document.createElement('style');
  st.textContent = '#transitPrompt{position:fixed;left:50%;bottom:max(160px,calc(env(safe-area-inset-bottom,0px) + 160px));transform:translateX(-50%);z-index:4;padding:8px 14px;background:rgba(13,16,23,.88);border:1px solid rgba(255,255,255,.18);color:#fff;font:700 17px "Barlow Condensed",sans-serif;letter-spacing:.05em;text-transform:uppercase;white-space:nowrap}#transitPrompt[hidden]{display:none}#transitPrompt kbd{background:#fff;color:#000;padding:1px 6px;margin-right:6px;border-radius:3px}#transitPrompt small{color:#9fb0c8;font-weight:500;margin-left:8px;text-transform:none}';
  document.head.appendChild(st);
})();

const _trp = { x: 0, z: 0, yaw: 0 };
function trainPose(T, k, out) {                                          // position of car k (0 = lead)
  const L = T.line, off = (k + 0.5) * (L.def.carLen + L.def.gap) * T.dir;
  L.path.at(T.s - off + (L.def.carLen + L.def.gap) * 0.5 * T.dir, out);
  if (L.kind === 'rail') { out.x = L.def.tracks[T.track]; out.yaw = T.dir > 0 ? 0 : Math.PI; out.z = L.def.z0 + (T.s - off + (L.def.carLen + L.def.gap) * 0.5 * T.dir); }
  else if (T.dir < 0) out.yaw += Math.PI;
  return out;
}
function nextStopFor(T) {
  const L = T.line, ss = L.stations;
  if (L.path.loop) { let best = null, bd = 1e9; for (let i = 0; i < ss.length; i++) { let d = ((ss[i].s - T.s) % L.path.L + L.path.L) % L.path.L; if (i === T.stopIdx && d < 1) d += L.path.L; if (d < bd) { bd = d; best = i; } } return { i: best, d: bd }; }
  let best = null, bd = 1e9; for (let i = 0; i < ss.length; i++) { const d = (ss[i].s - T.s) * T.dir; if (d > 0.5 && d < bd) { bd = d; best = i; } }
  return best === null ? null : { i: best, d: bd };
}
function updateTransit(dt) {
  if (!TR.lines.length) return;
  for (const L of TR.lines) for (const T of L.trains) {
    const D = L.def;
    if (T.state === 'dwell') {
      T.dwellT -= dt; T.v = 0;
      if (T.dwellT <= 0) {
        T.state = 'run';
        if (!L.path.loop) { const n = nextStopFor(T); if (!n) T.dir *= -1; }               // end of the line: reverse
        if (TR.ride && TR.ride.T === T) { const n = nextStopFor(T); if (n) showBanner('Next stop', L.stations[n.i].n); }
      }
    } else {
      const n = nextStopFor(T);
      if (!n) { T.dir *= -1; continue; }
      const brake = T.v * T.v / (2 * D.acc) + 0.3;
      if (n.d <= brake) T.v = Math.max(0.6, Math.min(T.v, Math.sqrt(Math.max(0, 2 * D.acc * (n.d - 0.2))))); else T.v = Math.min(D.vmax, T.v + D.acc * dt);
      const step = Math.min(T.v * dt, n.d);
      T.s += step * T.dir; if (L.path.loop) T.s = ((T.s % L.path.L) + L.path.L) % L.path.L;
      if (n.d - step < 0.05) {
        T.state = 'dwell'; T.dwellT = D.dwell; T.stopIdx = n.i; T.s = L.stations[n.i].s; T.v = 0;
        if (TR.ride && TR.ride.T === T) showBanner(L.stations[n.i].n, (L.kind === 'mover' ? 'Metromover' : 'Metrorail') + ' · press G to get off');
        if (TR.wait && TR.wait.L === L && TR.wait.st === n.i) boardTrain(T);
      }
    }
    const y = D.deck + D.depth + (L.kind === 'rail' ? 0.25 : 0.0);
    for (let k = 0; k < T.cars.length; k++) { trainPose(T, k, _trp); T.cars[k].position.set(_trp.x, y, _trp.z); T.cars[k].rotation.y = _trp.yaw; }
  }
  // boarding prompt at the street elevators
  let t = '';
  if (TR.ride) {
    const T = TR.ride.T, L = T.line;
    if (T.state === 'dwell') t = '<kbd>G</kbd>Get off at ' + L.stations[T.stopIdx].n;
    else { const n = nextStopFor(T); t = 'Riding the ' + L.def.name + (n ? '<small>next: ' + L.stations[n.i].n + '</small>' : ''); }
  } else if (game.inputOn && !P.car && !(typeof HELI !== 'undefined' && HELI.on)) {
    const k = nearKiosk();
    if (TR.wait) {
      if (!k || k.L !== TR.wait.L || k.i !== TR.wait.st) TR.wait = null;
      else { const eta = etaTo(TR.wait.L, TR.wait.st); t = 'Waiting for the ' + TR.wait.L.def.name + '<small>' + (eta < 3 ? 'arriving' : 'about ' + Math.round(eta) + ' s') + '</small>'; }
    } else if (k) { const eta = etaTo(k.L, k.i); t = '<kbd>G</kbd>Ride the ' + k.L.def.name + ' from ' + k.L.stations[k.i].n + '<small>' + (eta < 1 ? 'train in the station' : 'next train ~' + Math.round(eta) + ' s') + '</small>'; }
  }
  if (TR.prompt) { TR.prompt.hidden = !t; if (t && TR.prompt.innerHTML !== t) TR.prompt.innerHTML = t; }
}
function nearKiosk() {
  let best = null, bd = 6;
  for (const L of TR.lines) L.stations.forEach((st, i) => { const d = Math.hypot(P.x - st.kiosk[0], P.z - st.kiosk[1]); if (d < bd && P.y < 3) { bd = d; best = { L, i }; } });
  return best;
}
function etaTo(L, si) {
  let best = 1e9;
  for (const T of L.trains) {
    if (T.state === 'dwell' && T.stopIdx === si) return 0;
    let d = L.path.loop ? (((L.stations[si].s - T.s) % L.path.L) + L.path.L) % L.path.L : (L.stations[si].s - T.s) * T.dir;
    if (d < 0) d = (L.path.L - T.s) * 2 + 1;                                         // shuttle has to come back
    best = Math.min(best, d / (L.def.vmax * 0.7) + L.def.dwell * 0.5 * L.stations.length * (d / L.path.L));
  }
  return best;
}
function boardTrain(T) {
  TR.wait = null; TR.ride = { T }; P.armed = false; P.aiming = false; P.atk = null; rig.root.visible = false;
  if (document.pointerLockElement) document.exitPointerLock();
  const n = nextStopFor(T); showBanner('All aboard the ' + T.line.def.name, n && T.state !== 'dwell' ? 'Next stop: ' + T.line.stations[n.i].n : 'Doors closing');
}
function leaveTrain() {
  const R = TR.ride; if (!R) return; const T = R.T, L = T.line; if (T.state !== 'dwell') return;
  const st = L.stations[T.stopIdx]; TR.ride = null; rig.root.visible = true;
  P.x = st.exit[0]; P.z = st.exit[1]; P.y = groundAt(P.x, P.z, 0); P.vx = P.vz = 0; P.vy = 0;
  if (typeof rig !== 'undefined' && rig.root) rig.root.position.set(P.x, P.y, P.z);
  cam.focus.set(P.x, P.y + 1.4, P.z); showBanner(st.n, 'Welcome to Brickell');
}
function rideStep(dt) {
  const T = TR.ride.T; trainPose(T, Math.min(1, T.cars.length - 1), _trp);
  P.x = _trp.x; P.z = _trp.z; P.y = T.line.def.deck + T.line.def.depth + 0.5; P.vx = P.vz = P.vy = 0; P.grounded = true;
  return { inp: { x: 0, z: 0, mag: 0 }, has: false, spd: T.v, speedT: clamp(T.v / T.line.def.vmax, 0, 1) };
}
function rideCamera(dt) {
  const T = TR.ride.T, car = T.cars[0], y = car.position.y;
  if (cam.fp) {                                                          // seat by the front window
    trainPose(T, 0, _trp); const fx = Math.sin(_trp.yaw), fz = Math.cos(_trp.yaw), lx = car.position.x + fx * (T.line.def.carLen * 0.32), lz = car.position.z + fz * (T.line.def.carLen * 0.32);
    const p_ = clamp(cam.pitch, -0.8, 0.8), yw = _trp.yaw + (cam.yaw - (cam.rideYaw0 === undefined ? (cam.rideYaw0 = cam.yaw) : cam.rideYaw0));
    camera.position.set(lx, y + 2.0, lz); camera.lookAt(lx + Math.sin(yw) * 5 * Math.cos(p_), y + 2.0 - Math.sin(p_) * 5, lz + Math.cos(yw) * 5 * Math.cos(p_));
  } else {
    const d = 16, p_ = clamp(cam.pitch, -0.3, 1.1), cx = car.position.x, cz = car.position.z;
    const want = new THREE.Vector3(cx + Math.sin(cam.yaw) * Math.cos(p_) * d, y + 3 + Math.sin(p_) * d, cz + Math.cos(cam.yaw) * Math.cos(p_) * d);
    camera.position.lerp(want, damp(5, dt)); camera.lookAt(cx, y + 1.8, cz);
  }
  cam.focus.set(P.x, P.y + 1.4, P.z);
  cam.fov += (66 - cam.fov) * damp(3, dt); if (Math.abs(camera.fov - cam.fov) > 0.01) { camera.fov = cam.fov; camera.updateProjectionMatrix(); }
}
addEventListener('keydown', e => {
  if (e.code !== 'KeyG' || e.repeat || !TR.lines.length) return;
  if (TR.ride) { leaveTrain(); return; }
  if (!game.inputOn || P.car) return;
  const k = nearKiosk(); if (!k) return;
  const T = k.L.trains.find(T => T.state === 'dwell' && T.stopIdx === k.i);
  if (T) boardTrain(T); else { TR.wait = { L: k.L, st: k.i }; showBanner(k.L.def.name, 'Waiting at ' + k.L.stations[k.i].n); }
});
window.__TR = { TR, updateTransit, rideStep, nearKiosk, boardTrain, leaveTrain, P: () => P };
// ==== TRANSIT END ====
