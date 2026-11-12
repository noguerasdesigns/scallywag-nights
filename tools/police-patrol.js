/* Police patrol: one drone holds station over every block, and a 30 ft police mech flies in and hovers over any confrontation
   or gunfire. Drones share one geometry and material (models/units/police-drone.glb) and carry no real lights, so 25 of
   them cost very little. Anything that should bring the police calls PATROL.report(x, z, kind, y). */
const PATROL = (() => {
  const DRONE_SRC = 'models/units/police-drone.glb', COUNT = 25, SPAN = 1.7, MECH_HOLD = 22, DRONE_HOLD = 18;
  const drones = []; let tpl = null, loading = null, incident = null, response = null, reassignT = 0;
  const geo = () => typeof geographicLayoutRequested === 'function' && geographicLayoutRequested();
  const red = new THREE.MeshBasicMaterial({ color: 0xff2030 }), blue = new THREE.MeshBasicMaterial({ color: 0x2f6bff }), eye = new THREE.MeshBasicMaterial({ color: 0xdff2ff });
  const bulb = new THREE.SphereGeometry(0.07, 8, 6);
  const beamMat = new THREE.MeshBasicMaterial({ color: 0xcfeaff, transparent: true, opacity: 0.08, blending: THREE.AdditiveBlending, depthWrite: false, side: THREE.DoubleSide });
  const poolMat = new THREE.MeshBasicMaterial({ color: 0xdff2ff, transparent: true, opacity: 0.2, blending: THREE.AdditiveBlending, depthWrite: false });
  function load() {
    if (!loading) loading = loadGLBCharacter(DRONE_SRC, 'police-drone').then(g => {
      const model = g.scene; model.updateMatrixWorld(true); const box = new THREE.Box3().setFromObject(model), size = box.getSize(new THREE.Vector3()), k = SPAN / Math.max(size.x, size.z, 1e-3);
      const holder = new THREE.Group(); model.position.set(-(box.min.x + box.max.x) / 2, -(box.min.y + box.max.y) / 2, -(box.min.z + box.max.z) / 2); holder.add(model); holder.scale.setScalar(k);
      const env = typeof glbEnvMap === 'function' ? glbEnvMap() : null;
      model.traverse(o => { if (!o.isMesh) return; o.castShadow = false; o.frustumCulled = true; const m = o.material; if (m.map) { m.map.anisotropy = 8; } if (env) { m.envMap = env; m.envMapIntensity = 0.9; } m.metalness = Math.min(m.metalness, 0.7); m.needsUpdate = true; });
      tpl = holder; return holder;
    }).catch(e => { console.warn('[police drone]', e.message); loading = null; });
    return loading;
  }
  function body() {                                                       // a drone body with its beacons and lamp
    const g = new THREE.Group(); g.add(tpl.clone(true));
    const r = new THREE.Mesh(bulb, red), b = new THREE.Mesh(bulb, blue), e = new THREE.Mesh(bulb, eye); r.position.set(-SPAN * 0.3, 0.12, 0); b.position.set(SPAN * 0.3, 0.12, 0); e.position.set(0, -0.2, SPAN * 0.2); e.scale.setScalar(0.8); g.add(r, b, e);
    return { g, r, b };
  }
  function cells() {                                                      // the 25 blocks of the grid city, or the 25 cells round the player on the map
    const out = [], size = geo() ? 90 : PITCH, ci = geo() ? Math.round(P.x / size) : 0, cj = geo() ? Math.round(P.z / size) : 0;
    for (let i = -2; i <= 2; i++) for (let j = -2; j <= 2; j++) out.push([ci + i, cj + j, size]); return out;
  }
  function assign() {
    const want = new Map(cells().map(c => [c[0] + ',' + c[1], c])), free = [];
    for (const d of drones) { if (want.has(d.key)) want.delete(d.key); else free.push(d); }
    for (const c of want.values()) { const d = free.pop(); if (!d) break; d.key = c[0] + ',' + c[1]; d.cx = c[0] * c[2]; d.cz = c[1] * c[2]; d.rad = geo() ? 30 : BLOCK / 2 + 4; if (Math.hypot(d.g.position.x - d.cx, d.g.position.z - d.cz) > 260) d.g.position.set(d.cx + d.rad, d.alt, d.cz); }
  }
  function start() {
    if (drones.length || !tpl) return;
    for (let i = 0; i < COUNT; i++) { const v = body(); scene.add(v.g); drones.push({ ...v, key: '', cx: 0, cz: 0, rad: 20, ang: i * 2.4, dir: i % 2 ? 1 : -1, alt: (geo() ? 24 : 14) + (i % 5) * 1.1, vel: new THREE.Vector3(), resp: null, beam: null, pool: null, ph: i * 1.7 }); }
    assign(); for (const d of drones) d.g.position.set(d.cx + d.rad, d.alt, d.cz);
  }
  function lamp(d, on) {                                                  // a searchlight shaft and its pool on the ground, no real light
    if (on && !d.beam) { const cg = new THREE.ConeGeometry(1, 1, 20, 1, true); cg.translate(0, -0.5, 0); d.beam = new THREE.Mesh(cg, beamMat); d.pool = new THREE.Mesh(new THREE.CircleGeometry(1, 24), poolMat); d.pool.rotation.x = -Math.PI / 2; scene.add(d.beam, d.pool); }
    if (d.beam) d.beam.visible = d.pool.visible = on;
  }
  function report(x, z, kind = 'shots', y = 0) {
    if (!Number.isFinite(x) || !Number.isFinite(z) || y > 40) return;       // the Skydeck looks after itself
    const now = performance.now() / 1000, fresh = !incident || now > incident.until;
    incident = { x, z, kind, until: now + DRONE_HOLD }; load();
    if (fresh || !drones.some(d => d.resp)) drones.slice().sort((a, b) => Math.hypot(a.g.position.x - x, a.g.position.z - z) - Math.hypot(b.g.position.x - x, b.g.position.z - z)).slice(0, 2).forEach((d, i) => { d.resp = i + 1; });
    if (response && MECHS.includes(response.mech) && response.mech.state !== 'leave') { response.war.pos.set(x, 0, z); response.until = now + MECH_HOLD; return; }
    if (typeof makeMech !== 'function' || !MECH_TPL) return;
    let mx = x, mz = z; for (let i = 0; i < 16; i++) { const a = Math.random() * 6.283, r = 10 + Math.random() * 10, tx = x + Math.sin(a) * r, tz = z + Math.cos(a) * r; if ((geo() || typeof onRoad !== 'function' || onRoad(tx, tz, -4)) && (typeof groundAt !== 'function' || groundAt(tx, tz, 80) < 1.5)) { mx = tx; mz = tz; break; } }   // land in the street, not on a roof or the rail deck
    const mech = makeMech(mx, mz); if (!mech) return;
    const war = { pos: new THREE.Vector3(x, 0, z), over: false, fighters: [], t: 0, mech, patrol: true };
    mech.war = war; mech.life = 1e9; mech.patrol = true; response = { mech, war, until: now + MECH_HOLD };
    if (Math.hypot(x - P.x, z - P.z) < 200 && typeof showBanner === 'function') showBanner('POLICE MECH RESPONDING', kind === 'fight' ? 'Confrontation reported on this block' : 'Shots fired on this block');
  }
  function dress(d) {                                                     // the older searchlight drones wear the same model
    load().then(() => { if (!tpl || d.patrolModel) return; for (const c of d.g.children) if (!c.isLight) c.visible = false; d.patrolModel = tpl.clone(true); d.patrolModel.scale.multiplyScalar(1.6); d.g.add(d.patrolModel); });
  }
  function tick(dt, now) {
    if (!tpl) { load(); return; } if (!drones.length) start();
    if ((reassignT -= dt) <= 0) { reassignT = 0.6; assign(); }
    const t = performance.now() / 1000, live = incident && t < incident.until, flash = Math.floor(t * 5) % 2;
    for (const d of drones) {
      if (d.resp && !live) { d.resp = null; lamp(d, false); }
      let tx, ty, tz, speed = 7;
      if (d.resp) { const a = t * 0.5 + d.resp * 3.1; tx = incident.x + Math.cos(a) * 7; tz = incident.z + Math.sin(a) * 7; ty = (geo() ? 20 : 11) + d.resp; speed = 22; }
      else { d.ang += dt * d.dir * 0.11; const c = Math.cos(d.ang), s = Math.sin(d.ang); tx = d.cx + Math.sign(c) * Math.sqrt(Math.abs(c)) * d.rad; tz = d.cz + Math.sign(s) * Math.sqrt(Math.abs(s)) * d.rad; ty = d.alt + Math.sin(t * 0.6 + d.ph) * 0.8; }   // a rounded square over the kerb line
      const p = d.g.position, dx = tx - p.x, dz = tz - p.z, dist = Math.hypot(dx, dz), k = 1 - Math.exp(-1.8 * dt);
      d.vel.x += ((dist > 0.1 ? dx / dist * Math.min(speed, dist * 1.3) : 0) - d.vel.x) * k; d.vel.z += ((dist > 0.1 ? dz / dist * Math.min(speed, dist * 1.3) : 0) - d.vel.z) * k;
      p.x += d.vel.x * dt; p.z += d.vel.z * dt; p.y += (ty - p.y) * (1 - Math.exp(-1.4 * dt));
      const yaw = d.resp ? Math.atan2(incident.x - p.x, incident.z - p.z) : Math.atan2(d.vel.x, d.vel.z); let dy = yaw - d.g.rotation.y; dy = Math.atan2(Math.sin(dy), Math.cos(dy));
      d.g.rotation.y += dy * (1 - Math.exp(-2.5 * dt)); d.g.rotation.z = -d.vel.x * 0.02; d.g.rotation.x = d.vel.z * 0.02;
      d.r.visible = !!flash; d.b.visible = !flash; d.g.visible = Math.hypot(p.x - camera.position.x, p.z - camera.position.z) < 240;
      const lit = !!d.resp && dist < 14; lamp(d, lit);
      if (lit) { const h = p.y - 0.1, R = Math.tan(0.3) * h; d.beam.position.copy(p); d.beam.scale.set(R, h, R); d.beam.quaternion.setFromUnitVectors(new THREE.Vector3(0, -1, 0), new THREE.Vector3(incident.x - p.x, -h, incident.z - p.z).normalize()); d.pool.position.set(incident.x, 0.05, incident.z); d.pool.scale.setScalar(R); }
    }
    if (response) {
      const m = response.mech; if (!MECHS.includes(m)) response = null; else { if (t > response.until) response.war.over = true;
        const v = m.importedVisual; if (v) { if (v.userData.baseY == null) v.userData.baseY = v.position.y; v.rotation.z = Math.sin(t * 0.9) * 0.04; v.rotation.x = 0.07 + Math.sin(t * 0.6) * 0.03; } }   // it hangs on its thrusters, leaning into the hover
    }
  }
  return { tick, report, dress, drones, load, get incident() { return incident; }, get response() { return response; } };
})();
