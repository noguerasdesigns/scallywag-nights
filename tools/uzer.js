// Uzer: a hover cab you call from the phone. Source of the block inlined in index.html between UZER:BEGIN and UZER:END.
//   /?uzer=off   removes it
// The cab is a routed car in the geographic traffic simulation, so it drives the real streets, queues, and stops at
// signals. It pulls up at the kerb nearest you; your character walks to the rear door, the door lifts, they get in, and
// you ride in the back seat, looking where you like, until it stops at the destination. Nothing is teleported.
// Fare: $4 flag fall plus $3 per kilometre of the route, charged when you sit down. No cash, no ride.
const UZER = (function () {
  const on = new URLSearchParams(location.search).get('uzer') !== 'off';
  const PLACES = [['Brickell', 'scallywags'], ['Downtown', 'the-dogs'], ['Overtown', 'ot-boys'], ['Edgewater', 'the-dragons'], ['Little Havana', 'ocho-kings'], ['Port of Miami', 'port'], ['Scallywag Tower', 'tower']];
  const S = { phase: 'idle', control: false, cab: null, group: null, doors: [], door: 0, doorWant: 0, t: 0, fare: 0, dest: null, look: 0, lastYaw: 0, paid: false, left: 0 };
  const fareFor = metres => Math.ceil(4 + 3 * metres / 1000);
  const rideFree = () => typeof PLAY_AS !== 'undefined' && PLAY_AS === 'proph';   // TESTING: Proph rides free for now. Make this return false to charge him again.
  const ready = () => on && typeof geographicWorldActive === 'function' && geographicWorldActive() && GEOTRAFFIC.S.ready && CAR_KIT.gltf;

  // ---- the cab ------------------------------------------------------------------------------------------------------------
  function buildCab() {
    const tpl = CAR_KIT.gltf.scene.getObjectByName('av_body'), K = carKitMaterials(), g = new THREE.Group(), ext = new THREE.Group(), cabin = new THREE.Group(), body = tpl.clone(true); g.name = 'Uzer cab';
    const paint = new THREE.MeshPhysicalMaterial({ color: 0xf2c200, metalness: 0.45, roughness: 0.32, clearcoat: 1, clearcoatRoughness: 0.08, envMap: K.glass.envMap, envMapIntensity: 1.2 }); CAR_KIT.envMats.push(paint);
    const glow = new THREE.MeshBasicMaterial({ color: new THREE.Color(2.4, 1.9, 0.3) }), dark = new THREE.MeshLambertMaterial({ color: 0x1b1c21 }), seat = new THREE.MeshLambertMaterial({ color: 0x3a302a }), hood = new THREE.MeshLambertMaterial({ color: 0xc79f00 });
    body.traverse(o => { if (!o.isMesh) return; const n = o.material.name; o.material = n === 'CAR_PAINT' ? paint : n === 'AV_THRUST' ? glow : n === 'CAR_TAIL' ? new THREE.MeshBasicMaterial({ color: new THREE.Color(2, 0.1, 0.08) }) : K[CAR_MAP[n]] || K.trim; o.frustumCulled = false; });
    ext.add(body); g.add(ext, cabin); g.updateMatrixWorld(true); const b = new THREE.Box3().setFromObject(body); S.dim = { half: (b.max.x - b.min.x) / 2, top: b.max.y, zF: b.max.z, zR: b.min.z, len: b.max.z - b.min.z };
    const D = S.dim, add = (geo, mat, x, y, z, parent) => { const m = new THREE.Mesh(geo, mat); m.position.set(x, y, z); m.frustumCulled = false; parent.add(m); return m; };
    // outside: roof sign lit both sides, and a rear door on each side hinged at the roof line
    const tex = textCanvas(256, 64, (x, w, h) => { x.fillStyle = '#111'; x.fillRect(0, 0, w, h); x.fillStyle = '#ffd400'; x.font = '900 50px "Arial Black", Arial, sans-serif'; x.textAlign = 'center'; x.textBaseline = 'middle'; x.fillText('UZER', w / 2, h / 2 + 3); });
    const face = new THREE.MeshBasicMaterial({ map: tex, color: new THREE.Color(1.6, 1.6, 1.6) }); add(new THREE.BoxGeometry(0.95, 0.24, 0.16), [glow, glow, glow, glow, face, face], 0, D.top + 0.13, D.zF * 0.05, ext);
    for (const side of [1, -1]) { const pivot = new THREE.Group(); pivot.position.set(side * (D.half - 0.02), D.top - 0.18, D.zR * 0.3); add(new THREE.BoxGeometry(0.05, D.top * 0.62, D.len * 0.27), paint, side * 0.03, -D.top * 0.31, 0, pivot); ext.add(pivot); S.doors.push({ pivot, side }); }
    // inside: what you see from the back seat. The shell is hidden while you ride, so the view is this cabin and the city.
    const eye = D.top * 0.8, cz = D.zR * 0.3, W = D.half * 1.8; S.eye = eye; S.seatZ = cz;
    add(new THREE.BoxGeometry(W, 0.24, 0.42), dark, 0, eye - 0.5, cz + 1.55, cabin);                                              // dash
    add(new THREE.BoxGeometry(W * 0.96, 0.1, Math.max(0.6, D.zF - cz - 1.9)), hood, 0, eye - 0.6, cz + 1.8 + Math.max(0.6, D.zF - cz - 1.9) / 2, cabin);   // the yellow bonnet beyond it
    add(new THREE.BoxGeometry(W, 0.07, 0.1), dark, 0, eye + 0.36, cz + 1.5, cabin);                                               // windscreen header
    add(new THREE.BoxGeometry(W, 0.05, 3.4), dark, 0, eye - 1.02, cz + 0.6, cabin); add(new THREE.BoxGeometry(W, 0.5, 0.1), dark, 0, eye - 0.75, cz - 0.45, cabin);   // floor and the seat behind you; everything above the door cards is glass, roof included
    for (const x of [-1, 1]) { const p = add(new THREE.BoxGeometry(0.07, 0.95, 0.07), dark, x * (W / 2 - 0.03), eye - 0.08, cz + 1.45, cabin); p.rotation.x = -0.35; add(new THREE.BoxGeometry(0.07, 0.9, 0.08), dark, x * (W / 2 - 0.03), eye - 0.06, cz + 0.42, cabin); add(new THREE.BoxGeometry(0.09, 0.42, 2.3), dark, x * (W / 2 - 0.02), eye - 0.62, cz + 0.5, cabin); add(new THREE.BoxGeometry(0.07, 0.06, 2.3), dark, x * (W / 2 - 0.03), eye + 0.36, cz + 0.4, cabin); }   // pillars, door cards, roof rails
    add(new THREE.BoxGeometry(0.5, 0.3, 0.9), seat, 0, eye - 0.78, cz + 1.0, cabin);                                               // driverless: no front seats, just a low console under the screen
    S.meterTex = textCanvas(256, 128, () => { }); S.meter = add(new THREE.PlaneGeometry(0.56, 0.28), new THREE.MeshBasicMaterial({ map: S.meterTex }), 0, eye - 0.42, cz + 1.3, cabin); S.meter.rotation.y = Math.PI; S.meter.rotation.x = 0.3;
    // lights on the road
    const pool = (w, l, z, col, op) => { const m = add(new THREE.PlaneGeometry(w, l).rotateX(-Math.PI / 2), new THREE.MeshBasicMaterial({ map: textCanvas(64, 64, x => { const gr = x.createRadialGradient(32, 32, 0, 32, 32, 32); gr.addColorStop(0, 'rgba(255,255,255,0.9)'); gr.addColorStop(1, 'rgba(255,255,255,0)'); x.fillStyle = gr; x.fillRect(0, 0, 64, 64); }), color: col, transparent: true, opacity: op, depthWrite: false, blending: THREE.AdditiveBlending }), 0, -0.3, z, g); m.renderOrder = 3; return m; };
    pool(5, 12, D.zF + 5.5, new THREE.Color(1, 0.95, 0.85), 0.6); pool(3.4, D.len + 1.6, 0, new THREE.Color(1, 0.8, 0.1), 0.5);
    S.beacon = add(new THREE.CylinderGeometry(0.16, 0.16, 26, 8, 1, true), new THREE.MeshBasicMaterial({ color: new THREE.Color(1.6, 1.25, 0.15), transparent: true, opacity: 0.4, depthWrite: false, blending: THREE.AdditiveBlending, side: THREE.DoubleSide, fog: false }), 0, D.top + 13.4, 0, ext); S.beacon.renderOrder = 4;
    cabin.visible = false; g.visible = false; BRICKELL_GEOGRAPHY.root.add(g); S.group = g; S.ext = ext; S.cabin = cabin;
  }
  function meter(lines) { const c = S.meterTex.image, x = c.getContext('2d'); x.fillStyle = '#05070a'; x.fillRect(0, 0, 256, 128); x.fillStyle = '#ffd400'; x.font = '900 34px Arial'; x.textAlign = 'left'; x.fillText('UZER', 12, 38); x.fillStyle = '#e8f2ff'; x.font = '700 22px Arial'; lines.forEach((l, i) => x.fillText(l, 12, 72 + i * 28)); S.meterTex.needsUpdate = true; }

  // ---- where things are --------------------------------------------------------------------------------------------------
  function spot(id) {
    if (id === 'port') return typeof PORTHQ !== 'undefined' && PORTHQ.S.hq ? { x: PORTHQ.S.hq.x, z: PORTHQ.S.hq.z } : null;
    if (id === 'tower') return typeof TOWER !== 'undefined' && TOWER.center ? { x: TOWER.center[0], z: TOWER.center[1] } : null;
    return TELEPORT.landing(id);
  }
  function quotes() {                                                     // fares from where you stand to every destination
    if (!ready()) return null; const here = GEOTRAFFIC.nearestEdge(P.x, P.z, 140, true); if (!here) return { here: null, list: [] };
    const reach = GEOTRAFFIC.spread(here.e.b), list = [];
    for (const [name, id] of PLACES) {
      const q = spot(id), stop = q && GEOTRAFFIC.nearestEdge(q.x, q.z, 500, false), path = stop && (stop.e.a === here.e.b ? [] : reach.path(stop.e.a)); if (!path) continue;
      let metres = here.e.len - here.s + stop.s; for (const e of path) metres += e.len; const near = Math.hypot(q.x - P.x, q.z - P.z) < 260; list.push({ name, id, stop, fare: fareFor(metres), km: metres / 1000, near });
    }
    return { here, reach, list };
  }
  const right = c => [-Math.cos(c.yaw), Math.sin(c.yaw)], fwd = c => [Math.sin(c.yaw), Math.cos(c.yaw)];
  function doorPoint(c, out) { const r = right(c), f = fwd(c), k = S.dim.half + (out ? 0.85 : -0.45), z = S.dim.zR * 0.3; return [c.x + r[0] * k + f[0] * z, c.z + r[1] * k + f[1] * z]; }

  // ---- calling, riding, leaving --------------------------------------------------------------------------------------------
  function call(id) {
    if (!on) return; if (S.phase !== 'idle') { showBanner('Uzer', S.phase === 'riding' ? 'You are already in one' : 'Your driver is on the way'); return; }
    if (!ready()) { showBanner('Uzer', 'No drivers yet — the streets are still loading'); return; }
    if (P.inside || P.car || P.flying || P.jailT || P.state !== 'ok' || (typeof HELI !== 'undefined' && HELI.on) || P.y > 3) { showBanner('Uzer', 'Be on foot at street level to call a ride'); return; }
    const q = quotes(); if (!q || !q.here) { showBanner('Uzer', 'No street within reach — walk to a road first'); return; }
    const trip = q.list.find(l => l.id === id); if (!trip) { showBanner('Uzer', 'No route to that neighbourhood from here'); return; }
    if (trip.near) { showBanner('Uzer', 'You are already in ' + trip.name); return; }
    if (!rideFree() && (P.cash || 0) < trip.fare) { showBanner('Uzer · fare $' + trip.fare, 'You have $' + Math.floor(P.cash || 0) + ' — not enough for this ride'); return; }
    if (!S.group) buildCab();
    const way = GEOTRAFFIC.approach(q.here.e, 190), first = way[0] || q.here.e, [x, z, h] = GEOTRAFFIC.pointAt(first, way.length ? 1 : Math.max(1, q.here.s - 40));
    S.cab = { e: first, s: way.length ? 1 : Math.max(1, q.here.s - 40), seg: 1, v: 6, x, z, yaw: h, roll: 0, gy: 0, temper: 1, fast: 1.25, lane: 1, wait: 0, next: null, route: way.slice(1).concat(way.length ? [q.here.e] : []), stopAt: { e: q.here.e, s: q.here.s }, arrived: false };
    GEOTRAFFIC.addExtra(S.cab); S.trip = trip; S.fare = trip.fare; S.dest = trip; S.phase = 'arriving'; S.t = 0; S.paid = false; S.door = S.doorWant = 0; S.group.visible = true;
    meter(['To ' + trip.name, 'Fare $' + trip.fare]); showBanner('Uzer · ' + trip.name + ' · $' + trip.fare, 'Your driver is on the way. Wait by the kerb.');
  }
  function cancel(why) { if (S.cab) { S.cab.free = true; S.cab.stopAt = null; S.cab.noYield = false; S.leaving = S.cab; S.leaveT = 0; } S.cab = null; S.phase = 'idle'; S.control = false; S.doorWant = 0; rig.root.visible = true; hud(''); if (S.fov != null) { camera.fov = S.fov; camera.updateProjectionMatrix(); S.fov = null; } if (why) showBanner('Uzer', why); }
  function hud(text) { if (!S.hud) { S.hud = document.createElement('div'); S.hud.id = 'uzerHud'; S.hud.style.cssText = 'position:fixed;left:50%;bottom:26px;transform:translateX(-50%);z-index:6;padding:9px 16px;border:1px solid #ffd40088;border-radius:6px;background:#0b0d12e6;color:#ffe680;font:600 14px Rajdhani,Arial,sans-serif;letter-spacing:.05em;pointer-events:none'; document.body.appendChild(S.hud); } S.hud.hidden = !text; S.hud.textContent = text; }
  function frame() {
    if (!on) return; const now = performance.now() / 1000, dt = Math.min(0.05, S.last ? now - S.last : 0.016); S.last = now;
    if (S.leaving) { const c = S.leaving; S.leaveT += dt; place(c); if (S.leaveT > 30 || (S.leaveT > 6 && Math.hypot(c.x - P.x, c.z - P.z) > 150)) { GEOTRAFFIC.removeExtra(c); S.leaving = null; if (!S.cab) S.group.visible = false; } }
    const c = S.cab; if (S.ext) { const pov = S.phase === 'riding' || S.phase === 'exit'; S.ext.visible = !pov; S.cabin.visible = pov; S.beacon.visible = S.phase === 'arriving' || S.phase === 'waiting'; } if (!c) return; if (game.state !== 'playing') return; S.t += dt; place(c);
    S.door += Math.max(-dt / 0.5, Math.min(dt / 0.5, S.doorWant - S.door)); for (const d of S.doors) d.pivot.rotation.z = d.side < 0 ? -S.door * 1.35 : 0;   // the kerb-side rear door lifts (the car's right is its local -x)
    if (S.phase === 'arriving') {
      hud('UZER · driver ' + Math.max(0, Math.round(Math.hypot(c.x - P.x, c.z - P.z))) + ' m away · to ' + S.dest.name + ' · $' + S.fare);
      if (c.arrived) { S.phase = 'waiting'; S.t = 0; c.noYield = true; showBanner('Your Uzer is here', 'Walk up to it'); }
      else if (S.t > 120) cancel('Your driver could not reach you');
    } else if (S.phase === 'waiting') {
      const d = Math.hypot(c.x - P.x, c.z - P.z); hud('UZER · waiting at the kerb · walk to the cab');
      if (d < 22 && !P.inside && !P.car && !P.flying && P.state === 'ok') { S.phase = 'walk'; S.control = true; S.t = 0; }
      else if (S.t > 75 || d > 160) cancel('You did not show — the driver left');
    } else if (S.phase === 'walk') {
      const [tx, tz] = doorPoint(c, true), dx = tx - P.x, dz = tz - P.z, d = Math.hypot(dx, dz), step = Math.min(d, 1.9 * dt); hud('');
      if (d > 0.18) { P.x += dx / d * step; P.z += dz / d * step; P.vx = dx / d * 1.9; P.vz = dz / d * 1.9; P.yaw += angDiff(Math.atan2(dx, dz), P.yaw) * (1 - Math.exp(-10 * dt)); P.y = groundAt(P.x, P.z, P.y + 0.6); P.grounded = true; }
      else { P.vx = P.vz = 0; S.phase = 'open'; S.t = 0; S.doorWant = 1; }
      if (S.t > 30) { S.control = false; cancel('The driver gave up waiting'); }
    } else if (S.phase === 'open') {
      P.vx = P.vz = 0; P.yaw += angDiff(Math.atan2(c.x - P.x, c.z - P.z), P.yaw) * (1 - Math.exp(-10 * dt));
      if (S.t > 0.65) { S.phase = 'enter'; S.t = 0; S.from = [P.x, P.z, P.y]; }
    } else if (S.phase === 'enter') {
      const [sx, sz] = doorPoint(c, false), k = Math.min(1, S.t / 0.7), e = k * k * (3 - 2 * k); P.x = S.from[0] + (sx - S.from[0]) * e; P.z = S.from[1] + (sz - S.from[1]) * e; P.y = S.from[2] + (c.gy + 0.25 - S.from[2]) * e; P.vx = P.vz = 0;
      if (k >= 1) {
        if (!rideFree() && (P.cash || 0) < S.fare) { S.control = false; S.doorWant = 0; const [ox, oz] = doorPoint(c, true); P.x = ox; P.z = oz; P.y = groundAt(ox, oz, 1); cancel('Fare is $' + S.fare + ' — you no longer have it'); return; }
        if (!rideFree()) { P.cash -= S.fare; if (typeof cashPop === 'function') cashPop(P); } S.paid = true; S.doorWant = 0; S.phase = 'riding'; S.t = 0; S.look = 0; S.lastYaw = cam.yaw; c.noYield = false;
        const reach = GEOTRAFFIC.spread(c.e.b), path = reach.path(S.dest.stop.e.a); c.route = (path || []).concat([S.dest.stop.e]); c.stopAt = { e: S.dest.stop.e, s: S.dest.stop.s }; c.arrived = false; c.next = null; c.fast = 1.6;
        if (c.e === S.dest.stop.e && c.s > S.dest.stop.s) c.stopAt = { e: c.e, s: c.e.len - 2 };
        showBanner(rideFree() ? 'Uzer · free test ride' : 'Uzer · $' + S.fare + ' paid', 'Heading to ' + S.dest.name + ' · T to get out early');
      }
    } else if (S.phase === 'riding') {
      P.x = c.x; P.z = c.z; P.y = c.gy + 0.2; P.vx = P.vz = P.vy = 0; P.yaw = c.yaw; rig.root.visible = false;
      let left = c.stopAt && c.e === c.stopAt.e ? c.stopAt.s - c.s : c.e.len - c.s; if (!(c.stopAt && c.e === c.stopAt.e)) { if (c.next) left += c.next.len; for (const e of c.route) left += e.len; left -= S.dest.stop.e.len - S.dest.stop.s; }
      S.left = Math.max(0, left); hud('UZER → ' + S.dest.name + ' · ' + (S.left > 950 ? (S.left / 1000).toFixed(1) + ' km' : Math.round(S.left / 10) * 10 + ' m') + ' to go · T to get out');
      if (Math.floor(S.t * 2) !== S.meterTick) { S.meterTick = Math.floor(S.t * 2); meter(['To ' + S.dest.name, rideFree() ? 'Free test ride' : '$' + S.fare + ' paid', (S.left / 1000).toFixed(1) + ' km']); }
      if (c.arrived || S.out) { if (S.out && c.v > 0.4) { c.stopAt = { e: c.e, s: Math.min(c.e.len - 1, c.s + c.v * c.v / 9 + 3) }; } else { S.phase = 'exit'; S.t = 0; S.doorWant = 1; S.arrivedThere = c.arrived && !S.out; } }
    } else if (S.phase === 'exit') {
      P.x = c.x; P.z = c.z; rig.root.visible = false;
      if (S.t > 0.6) { const [ox, oz] = doorPoint(c, true); P.x = ox; P.z = oz; P.y = groundAt(ox, oz, 1.5); P.vx = P.vz = P.vy = 0; P.yaw = Math.atan2(ox - c.x, oz - c.z); P.grounded = true; rig.root.position.set(P.x, P.y, P.z); cam.yaw = P.yaw + Math.PI; cam.focus.set(P.x, P.y + 1.4, P.z); S.out = false; const there = S.arrivedThere, name = S.dest.name; cancel(''); showBanner(there ? name : 'Uzer', there ? 'You have arrived. Thanks for riding Uzer.' : 'Dropped off early'); }
    }
  }
  function place(c) {
    const pov = c === S.cab && (S.phase === 'riding' || S.phase === 'exit'); S.group.position.set(c.x, (c.gy || 0) + 0.62 + (pov ? 0 : Math.sin(performance.now() / 600) * 0.03), c.z); S.group.rotation.set(0, c.yaw, pov ? 0 : c.roll || 0, 'YXZ');
    if (pov) seat(c);
  }
  function rideCamera(dt) {                                               // main loop: only the look controls. The camera itself is placed with the cab, in frame()
    if (keys.ArrowLeft) cam.yaw += 2 * dt; if (keys.ArrowRight) cam.yaw -= 2 * dt; if (keys.ArrowUp) cam.pitch -= dt; if (keys.ArrowDown) cam.pitch += dt;
    S.look = Math.max(-2.4, Math.min(2.4, S.look + angDiff(cam.yaw, S.lastYaw))); S.lastYaw = cam.yaw; cam.pitch = clamp(cam.pitch, -0.5, 0.6);
  }
  function seat(c) {                                                      // back seat, kerb side, looking where the mouse or arrow keys point
    const r = right(c), f = fwd(c), x = c.x + r[0] * 0.3 + f[0] * S.seatZ, z = c.z + r[1] * 0.3 + f[1] * S.seatZ, y = S.group.position.y + S.eye, a = c.yaw + S.look, p = -(cam.pitch - 0.12);
    if (S.fov == null) S.fov = camera.fov; camera.position.set(x, y, z); camera.lookAt(x + Math.sin(a) * Math.cos(p) * 10, y + Math.sin(p) * 10, z + Math.cos(a) * Math.cos(p) * 10);
    if (camera.fov !== 68) { camera.fov = 68; camera.updateProjectionMatrix(); }
  }
  addEventListener('keydown', e => { if (e.code === 'KeyT' && S.phase === 'riding' && game.state === 'playing' && !e.repeat) { e.preventDefault(); e.stopImmediatePropagation(); S.out = true; } }, true);
  // ---- the phone app --------------------------------------------------------------------------------------------------------
  function app(el, back) {
    const q = quotes(), cash = Math.floor(P.cash || 0); let rows = '';
    if (S.phase !== 'idle') rows = '<button class="all" data-u="cancel">' + (S.phase === 'riding' ? 'RIDE IN PROGRESS' : 'CANCEL THE RIDE') + '</button>';
    else if (!q) rows = '<div class="hint">No drivers yet. The streets are still loading.</div>';
    else if (!q.here) rows = '<div class="hint">No street within reach. Walk to a road and try again.</div>';
    else rows = q.list.map(l => '<button data-u="' + l.id + '"' + (l.near || (!rideFree() && cash < l.fare) ? ' style="opacity:.45"' : '') + '><span class="av">U</span><span class="who">' + l.name + '<small>' + (l.near ? 'you are here' : l.km.toFixed(1) + ' km · ' + (!rideFree() && cash < l.fare ? 'need $' + l.fare : 'about ' + Math.max(1, Math.round(l.km / 0.65)) + ' min')) + '</small></span><span class="call">' + (rideFree() ? 'FREE' : '$' + l.fare) + '</span></button>').join('');
    el.innerHTML = '<div class="notch"></div><div class="bar"><span>UZER</span><span>Wallet $' + cash + '</span></div><h3>Where to?</h3><div class="list">' + rows + '<button class="home" data-u="back">Back</button></div><div class="hint">$4 + $3 per km · pay when you get in</div>';
    el.querySelectorAll('button').forEach(b => b.addEventListener('click', () => { const k = b.dataset.u; if (k === 'back') return back(); if (k === 'cancel') { if (S.phase !== 'riding' && S.phase !== 'enter' && S.phase !== 'exit') { S.control = false; cancel('Ride cancelled'); } el.hidden = true; return; } el.hidden = true; call(k); }));
  }
  const stats = () => ({ on, phase: S.phase, fare: S.fare, dest: S.dest && S.dest.name, left: Math.round(S.left), cab: S.cab && { x: Math.round(S.cab.x), z: Math.round(S.cab.z), v: +S.cab.v.toFixed(1), arrived: S.cab.arrived, route: S.cab.route.length } });
  return { on, S, call, frame, camera: rideCamera, app, quotes, stats, places: PLACES };
})();
