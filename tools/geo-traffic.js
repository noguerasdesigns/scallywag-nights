// Geographic traffic: hover cars that follow the mapped Miami road network, signals at the main junctions and street lighting.
// Source of the block inlined in index.html between GEOTRAFFIC:BEGIN and GEOTRAFFIC:END.
//   /?traffic=off   turns the whole module off
// Everything here is extra instanced geometry over the existing map. Road, sidewalk, footprint and collider data are read, never edited.
// The old grid traffic (CARS, VEHICLES_ENABLED) is untouched and stays off.
// Districts: which neighbourhood a point is in, from the owner-approved territory polygons (read only).
// zone(): 1 Brickell, 2 Downtown, 3 Overtown, 4 Edgewater, 5 Little Havana, 6 Port of Miami, 0 anywhere else.
const DISTRICT = (function () {
  const ZONE = { scallywags: 1, 'the-dogs': 2, 'ot-boys': 3, 'the-dragons': 4, 'ocho-kings': 5, police: 6 }, NAME = ['Miami', 'Brickell', 'Downtown', 'Overtown', 'Edgewater', 'Little Havana', 'Port of Miami'];
  let shapes = [];
  const ready = fetch('config/playtest-territories.json').then(r => r.json()).then(d => {
    shapes = (d.territories || []).filter(t => ZONE[t.id]).map(t => { const ring = t.geometry.coordinates[0]; let x0 = 1e9, x1 = -1e9, z0 = 1e9, z1 = -1e9; for (const p of ring) { x0 = Math.min(x0, p[0]); x1 = Math.max(x1, p[0]); z0 = Math.min(z0, p[1]); z1 = Math.max(z1, p[1]); } return { zone: ZONE[t.id], ring, x0, x1, z0, z1 }; });
  }).catch(error => console.warn('[district] ' + error.message));
  function zone(x, z) {
    for (const s of shapes) {
      if (x < s.x0 || x > s.x1 || z < s.z0 || z > s.z1) continue; let inside = false;
      for (let i = 0, j = s.ring.length - 1; i < s.ring.length; j = i++) { const a = s.ring[i], b = s.ring[j]; if ((a[1] > z) !== (b[1] > z) && x < (b[0] - a[0]) * (z - a[1]) / (b[1] - a[1]) + a[0]) inside = !inside; }
      if (inside) return s.zone;
    }
    return 0;
  }
  return { ready, zone, name: (x, z) => NAME[zone(x, z)] };
})();
const GEOTRAFFIC = (function () {
  const Q = new URLSearchParams(location.search), on = Q.get('traffic') !== 'off';
  const SPEED = { motorway: 24, trunk: 19, primary: 15, secondary: 13.5, tertiary: 12, residential: 9, unclassified: 9, motorway_link: 14, trunk_link: 13, primary_link: 12, secondary_link: 11, tertiary_link: 10 };
  const MAIN = { motorway: 1, trunk: 1, primary: 1, secondary: 1, tertiary: 1 };
  const N_CARS = HIGH_QUALITY ? 340 : 240, RANGE = 400, CELL = 250;   // the fleet is simulated around you wherever you are on the map, so every district has traffic
  const G = 13, Y = 2.5, CLEAR = 1.5, HALF = G + Y + CLEAR, CYCLE = HALF * 2;
  const S = { extra: [], ready: false, building: false, edges: [], nodes: new Map(), cells: new Map(), cars: [], signals: [], heads: 0, lamps: 0, last: 0, error: null };
  const rnd = (() => { let s = 20991; return () => { s |= 0; s = s + 0x6D2B79F5 | 0; let t = Math.imul(s ^ s >>> 15, 1 | s); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; }; })();
  const key = p => Math.round(p[0] * 2) + ',' + Math.round(p[1] * 2);
  const wrap = a => { a = (a + Math.PI) % (Math.PI * 2); if (a < 0) a += Math.PI * 2; return a - Math.PI; };

  // ---- road graph -------------------------------------------------------------------------------------------------
  function offsetLine(pts, d) {                                           // shift a polyline to its right-hand side by d metres
    const out = [];
    for (let i = 0; i < pts.length; i++) {
      const a = pts[Math.max(0, i - 1)], b = pts[Math.min(pts.length - 1, i + 1)]; let dx = b[0] - a[0], dz = b[1] - a[1]; const l = Math.hypot(dx, dz) || 1; dx /= l; dz /= l;
      out.push([pts[i][0] - dz * d, pts[i][1] + dx * d]);
    }
    return out;
  }
  function makeEdge(road, pts, a, b, lane) {
    const line = lane ? offsetLine(pts, lane) : pts.map(p => [p[0], p[1]]), cum = [0];
    for (let i = 1; i < line.length; i++) cum.push(cum[i - 1] + Math.hypot(line[i][0] - line[i - 1][0], line[i][1] - line[i - 1][1]));
    const n = line.length, len = cum[n - 1]; if (len < 0.5) return null;
    const lpd = Math.max(1, Math.min(2, Math.floor((road.lanes || 2) / (road.oneway ? 1 : 2)))), laneW = (road.oneway ? (road.width || 6.6) : (road.width || 6.6) / 2) / lpd;
    const e = { road, a, b, line, cum, len, lpd, laneW, y: +road.deck || 0, speed: SPEED[road.highway], width: road.width || 6.6, main: !!MAIN[road.highway],
      h0: Math.atan2(line[1][0] - line[0][0], line[1][1] - line[0][1]), h1: Math.atan2(line[n - 1][0] - line[n - 2][0], line[n - 1][1] - line[n - 2][1]), cars: [], signal: null, phase: 0, stop: len };
    S.edges.push(e); S.nodes.get(a).out.push(e); S.nodes.get(b).in.push(e);
    const mid = line[n >> 1], ck = Math.floor(mid[0] / CELL) + ',' + Math.floor(mid[1] / CELL); if (!S.cells.has(ck)) S.cells.set(ck, []); S.cells.get(ck).push(e);
    return e;
  }
  function buildGraph(data) {
    const roads = data.roads.filter(r => SPEED[r.highway] && !r.tunnel && !(r.layer < 0) && r.pts && r.pts.length > 1), uses = new Map();   // bridges and flyovers included: hover cars ride at deck height
    for (const r of roads) r.pts.forEach((p, i) => { const k = key(p); uses.set(k, (uses.get(k) || 0) + (i === 0 || i === r.pts.length - 1 ? 2 : 1)); });
    const node = p => { const k = key(p); if (!S.nodes.has(k)) S.nodes.set(k, { k, x: p[0], z: p[1], in: [], out: [], lockBy: null, lockT: 0, signal: false, rad: 5 }); return k; };
    for (const r of roads) {
      let start = 0;
      for (let i = 1; i < r.pts.length; i++) {
        if (i < r.pts.length - 1 && uses.get(key(r.pts[i])) < 2) continue;
        const seg = r.pts.slice(start, i + 1), a = node(seg[0]), b = node(seg[seg.length - 1]); start = i; if (a === b) continue;
        const two = !r.oneway, lane = two ? Math.min(3.4, (r.width || 6.6) / 4) : 0;
        makeEdge(r, seg, a, b, lane); if (two) makeEdge(r, seg.slice().reverse(), b, a, lane);
      }
    }
    for (const n of S.nodes.values()) {                                    // signals where three or more arms meet on a main street
      n.rad = Math.max(5, ...n.in.map(e => e.width / 2 + 3.5));
      const arms = new Set([...n.in, ...n.out].map(e => e.road.id + (e.a === n.k ? '>' : '<'))).size;
      if (n.in.length >= 3 && arms >= 3 && n.in.some(e => e.main) && n.in.every(e => !e.y)) {
        n.signal = true; n.offset = rnd() * CYCLE; const ref = n.in.slice().sort((p, q) => q.width - p.width)[0].h1;
        for (const e of n.in) { const d = Math.abs(wrap(e.h1 - ref)); e.phase = d < Math.PI / 4 || d > Math.PI * 3 / 4 ? 0 : 1; e.signal = n; e.stop = Math.max(Math.min(2, e.len * 0.5), e.len - n.rad); }
        S.signals.push(n);
      } else for (const e of n.in) e.stop = Math.max(Math.min(1, e.len * 0.5), e.len - n.rad * 0.7);
    }
    return roads;
  }
  const lightAt = (n, phase, t) => { const u = ((t + n.offset) % CYCLE + CYCLE) % CYCLE - phase * HALF, v = u < 0 ? u + CYCLE : u; return v < G ? 0 : v < G + Y ? 1 : 2; };   // 0 green, 1 amber, 2 red

  // ---- instanced kit ----------------------------------------------------------------------------------------------
  const M = new THREE.Matrix4(), M2 = new THREE.Matrix4(), V = new THREE.Vector3(), Qt = new THREE.Quaternion(), Sc = new THREE.Vector3(1, 1, 1), E = new THREE.Euler(), C = new THREE.Color();
  function inst(geo, mat, count, order) { const m = new THREE.InstancedMesh(geo, mat, count); m.frustumCulled = false; m.castShadow = false; m.receiveShadow = false; m.matrixAutoUpdate = false; if (order) m.renderOrder = order; S.group.add(m); return m; }
  function glowTex(inner, outer) { return textCanvas(64, 64, x => { const g = x.createRadialGradient(32, 32, 0, 32, 32, 32); g.addColorStop(0, inner); g.addColorStop(0.35, outer); g.addColorStop(1, 'rgba(0,0,0,0)'); x.fillStyle = g; x.fillRect(0, 0, 64, 64); }); }
  const additive = (map, opacity) => new THREE.MeshBasicMaterial({ map, transparent: true, depthWrite: false, blending: THREE.AdditiveBlending, opacity, fog: true, polygonOffset: true, polygonOffsetFactor: -2, polygonOffsetUnits: -2 });
  function place(mesh, i, x, y, z, yaw, sx = 1, sy = 1, sz = 1) { E.set(0, yaw, 0); Qt.setFromEuler(E); V.set(x, y, z); Sc.set(sx, sy, sz); M.compose(V, Qt, Sc); mesh.setMatrixAt(i, M); }

  function buildLighting(roads, data) {                                    // lamp columns and their pools of light along every mapped street
    const spots = [];
    for (const r of roads) {
      if (/_link$|motorway/.test(r.highway) || r.deck || r.bridge) continue;
      const zone0 = DISTRICT.zone(r.pts[0][0], r.pts[0][1]), step = (MAIN[r.highway] ? 48 : 62) * [1, 0.85, 1, 1.45, 0.95, 0.9, 1.5][zone0], side0 = rnd() < 0.5 ? 1 : -1; let carry = Math.min(step, r.pts.length > 1 ? 4 : 0) + step * rnd() * 0.5, k = 0;
      for (let i = 1; i < r.pts.length; i++) {
        const a = r.pts[i - 1], b = r.pts[i], l = Math.hypot(b[0] - a[0], b[1] - a[1]); if (l < 0.01) continue; const dx = (b[0] - a[0]) / l, dz = (b[1] - a[1]) / l;
        while (carry < l) {
          const side = (k++ % 2 ? 1 : -1) * side0, off = (r.width || 6.6) / 2 + 1.1, x = a[0] + dx * carry - dz * off * side, z = a[1] + dz * carry + dx * off * side;
          spots.push([x, z, Math.atan2(-dz * -side, dx * -side), MAIN[r.highway] ? 1 : 0, off, zone0]);
          carry += step;
        }
        carry -= l;
      }
    }
    const n = spots.length; S.lamps = n; if (!n) return;
    const poleGeo = new THREE.BoxGeometry(0.16, 8.2, 0.16); poleGeo.translate(0, 4.1, 0);
    const armGeo = new THREE.BoxGeometry(0.1, 0.1, 2.4); armGeo.translate(0, 8.15, 1.1);
    const headGeo = new THREE.BoxGeometry(0.42, 0.07, 1.1); headGeo.translate(0, 8.07, 1.9);
    const dark = new THREE.MeshStandardMaterial({ color: 0x1a1c20, metalness: 0.7, roughness: 0.5 });
    const poles = inst(poleGeo, dark, n), arms = inst(armGeo, dark, n), heads = inst(headGeo, new THREE.MeshBasicMaterial({ color: 0xffffff }), n);
    const pools = inst(new THREE.PlaneGeometry(1, 1).rotateX(-Math.PI / 2), additive(glowTex('rgba(255,255,255,0.8)', 'rgba(255,255,255,0.4)'), 0.7), n, 2);
    spots.forEach((p, i) => {
      const cool = rnd() < [0.15, 0.88, 0.4, 0, 0.6, 0.04, 1][p[5]], dead = p[5] === 3 && rnd() < 0.28;   // Brickell and the port run cold LED, Overtown and Little Havana old sodium; a quarter of Overtown's lamps are out
      place(poles, i, p[0], 0, p[1], p[2]); place(arms, i, p[0], 0, p[1], p[2]); place(heads, i, p[0], 0, p[1], p[2]);
      const px = p[0] + Math.sin(p[2]) * (p[4] * 0.45 + 1.0), pz = p[1] + Math.cos(p[2]) * (p[4] * 0.45 + 1.0), r = p[3] ? 30 : 25;
      place(pools, i, px, 0.31, pz, 0, r, 1, r);
      if (dead) { heads.setColorAt(i, C.setRGB(0.05, 0.05, 0.05)); pools.setColorAt(i, C.setRGB(0, 0, 0)); }
      else if (cool) { heads.setColorAt(i, C.setRGB(1.5, 2.3, 2.6)); pools.setColorAt(i, C.setRGB(0.55, 0.95, 1.15)); } else { heads.setColorAt(i, C.setRGB(2.6, 1.7, 0.9)); pools.setColorAt(i, C.setRGB(1.25, 0.8, 0.4)); }
    });
    for (const m of [poles, arms, heads, pools]) { m.instanceMatrix.needsUpdate = true; if (m.instanceColor) m.instanceColor.needsUpdate = true; }
  }

  function buildPaint(roads) {                                             // white lane lines on the wide streets and zebra crossings at every signal
    const pos = [], uv = [], idx = [], quad = (x, z, h, w, l, u0, u1) => {       // a flat quad centred on x,z: w across, l along heading h
      const fx = Math.sin(h) * l / 2, fz = Math.cos(h) * l / 2, rx = -Math.cos(h) * w / 2, rz = Math.sin(h) * w / 2, n = pos.length / 3;
      pos.push(x - fx - rx, 0, z - fz - rz, x - fx + rx, 0, z - fz + rz, x + fx + rx, 0, z + fz + rz, x + fx - rx, 0, z + fz - rz); uv.push(u0, 0, u1, 0, u1, 1, u0, 1); idx.push(n, n + 2, n + 1, n, n + 3, n + 2);
    };
    for (const r of roads) {
      if (r.deck || r.bridge) continue; const one = !!r.oneway, lanes = r.lanes || 2, w = r.width || 6.6, offs = [];
      if (one && lanes >= 2) for (let k = 1; k < lanes; k++) offs.push(-w / 2 + w * k / lanes); else if (!one && lanes >= 4) offs.push(-w / 4, w / 4);
      if (!offs.length) continue; let total = 0; for (let i = 1; i < r.pts.length; i++) total += Math.hypot(r.pts[i][0] - r.pts[i - 1][0], r.pts[i][1] - r.pts[i - 1][1]);
      let walked = 0, next = 14;
      for (let i = 1; i < r.pts.length; i++) {
        const a = r.pts[i - 1], b = r.pts[i], l = Math.hypot(b[0] - a[0], b[1] - a[1]); if (l < 0.01) continue; const dx = (b[0] - a[0]) / l, dz = (b[1] - a[1]) / l, h = Math.atan2(dx, dz);
        while (next < walked + l && next < total - 14) { const s = next - walked; for (const o of offs) quad(a[0] + dx * s - dz * o, a[1] + dz * s + dx * o, h, 0.14, 3, 0.02, 0.04); next += 9; }
        walked += l;
      }
    }
    for (const n of S.signals) for (const e of n.in) {
      const [x, z, h] = pointAt(e, Math.min(e.len, e.stop + 2.6)), one = !!e.road.oneway, laneOff = one ? 0 : Math.min(3.4, e.width / 4), shift = one ? 0 : e.width / 4 - laneOff, span = one ? e.width : e.width / 2;
      quad(x - Math.cos(h) * shift, z + Math.sin(h) * shift, h, span, 2.6, 0, span / 1.1);
    }
    if (!idx.length) return;
    const geo = new THREE.BufferGeometry(); geo.setAttribute('position', new THREE.Float32BufferAttribute(pos, 3)); geo.setAttribute('uv', new THREE.Float32BufferAttribute(uv, 2)); geo.setAttribute('normal', new THREE.Float32BufferAttribute(new Float32Array(pos.length).map((v, i) => i % 3 === 1 ? 1 : 0), 3)); geo.setIndex(idx);
    const tex = textCanvas(64, 8, x => { x.fillStyle = '#fff'; x.fillRect(0, 0, 36, 8); }); tex.wrapS = THREE.RepeatWrapping; tex.magFilter = THREE.LinearFilter;
    const mesh = new THREE.Mesh(geo, new THREE.MeshLambertMaterial({ map: tex, color: 0xb9b9b2, emissive: 0x1c1c1a, side: THREE.DoubleSide, transparent: true, alphaTest: 0.5, depthWrite: false, polygonOffset: true, polygonOffsetFactor: -2, polygonOffsetUnits: -2 }));
    mesh.position.y = 0.075; mesh.frustumCulled = false; mesh.renderOrder = 1; mesh.name = 'Road paint'; S.group.add(mesh); S.paint = idx.length / 6;
  }
  const LIGHT = [[0.1, 2.6, 1.6], [2.8, 1.5, 0.1], [2.8, 0.12, 0.2]], BAR = [[0.05, 0.9, 0.55], [1.0, 0.5, 0.04], [1.0, 0.05, 0.1]];
  function buildSignals() {                                                // a light gate over each approach and a light barrier on its stop line
    const heads = []; for (const n of S.signals) for (const e of n.in) heads.push(e);
    S.heads = heads.length; if (!heads.length) return;
    const archGeo = new THREE.TorusGeometry(1, 0.04, 6, 28, Math.PI), footGeo = new THREE.BoxGeometry(0.12, 1.3, 0.34); footGeo.translate(1, 0.65, 0);
    const feet = new THREE.BufferGeometry().copy(footGeo), other = footGeo.clone().translate(-2, 0, 0);
    for (const k of ['position', 'normal', 'uv']) { const A = feet.attributes[k], B = other.attributes[k], out = new Float32Array(A.array.length * 2); out.set(A.array); out.set(B.array, A.array.length); feet.setAttribute(k, new THREE.BufferAttribute(out, A.itemSize)); }
    feet.setIndex([...footGeo.index.array, ...Array.from(footGeo.index.array, v => v + footGeo.attributes.position.count)]);
    S.feet = inst(feet, new THREE.MeshStandardMaterial({ color: 0x14161a, metalness: 0.8, roughness: 0.4 }), heads.length);
    S.arch = inst(archGeo, new THREE.MeshBasicMaterial({ color: 0xffffff }), heads.length);
    S.bar = inst(new THREE.PlaneGeometry(1, 1).rotateX(-Math.PI / 2), new THREE.MeshBasicMaterial({ transparent: true, depthWrite: false, blending: THREE.AdditiveBlending, opacity: 0.85, polygonOffset: true, polygonOffsetFactor: -3, polygonOffsetUnits: -3 }), heads.length, 3);
    heads.forEach((e, i) => {
      e.head = i; e.state = -1; const [x, z, h] = pointAt(e, e.stop), one = !!e.road.oneway, laneOff = one ? 0 : Math.min(3.4, e.width / 4), shift = one ? 0 : e.width / 4 - laneOff, rad = (one ? e.width / 2 : e.width / 4) - 0.1;
      const cx = x - Math.cos(h) * shift, cz = z + Math.sin(h) * shift;      // centre of this approach; (-cos h, sin h) is the driver's right
      place(S.feet, i, cx, 0, cz, h + Math.PI, rad, 1, 1); place(S.arch, i, cx, 0.05, cz, h + Math.PI, rad, 3.7, 1); place(S.bar, i, cx, 0.32, cz, h, rad * 2 - 0.2, 1, 0.6);
    });
    for (const m of [S.feet, S.arch, S.bar]) m.instanceMatrix.needsUpdate = true;
  }
  function updateSignals(t) {
    if (!S.heads) return; let dirty = false;
    for (const n of S.signals) for (const e of n.in) { const st = lightAt(n, e.phase, t); if (st === e.state) continue; e.state = st; dirty = true; C.setRGB(...LIGHT[st]); S.arch.setColorAt(e.head, C); S.bar.setColorAt(e.head, C.setRGB(...BAR[st])); }
    if (dirty) for (const m of [S.arch, S.bar]) m.instanceColor.needsUpdate = true;
  }

  // ---- hover cars ---------------------------------------------------------------------------------------------------
  const PAINT = [[0x1c2230, 0x00f0ff], [0x2a0f16, 0xfcee0a], [0xd8d8de, 0xff2bd6], [0x0d0d10, 0xff3355], [0x0f3a46, 0x7dffe0], [0x4a1560, 0xff7bf0], [0xc9a227, 0xfff1a8], [0x2b2f36, 0xff8a2a], [0x7a1218, 0xffd0a0], [0xe8ecef, 0x38b6ff]];
  function buildCars() {
    const tpl = CAR_KIT.gltf.scene.getObjectByName('av_body'); if (!tpl) throw Error('av_body missing from the car kit');
    const K = carKitMaterials(); tpl.updateMatrixWorld(true); const inv = new THREE.Matrix4().copy(tpl.parent ? tpl.parent.matrixWorld : new THREE.Matrix4()).invert();
    S.parts = [];
    const paint = new THREE.MeshPhysicalMaterial({ color: 0xffffff, metalness: 0.6, roughness: 0.3, clearcoat: 1, clearcoatRoughness: 0.06, envMap: K.glass.envMap, envMapIntensity: 1.2 }); CAR_KIT.envMats.push(paint);
    const glow = new THREE.MeshBasicMaterial({ color: 0xffffff }), tail = new THREE.MeshBasicMaterial({ color: new THREE.Color(0xff1a14).multiplyScalar(2) });
    tpl.traverse(o => {
      if (!o.isMesh) return; const n = o.material.name, kind = n === 'CAR_PAINT' ? 'paint' : n === 'AV_THRUST' ? 'glow' : 'plain';
      const mesh = inst(o.geometry, kind === 'paint' ? paint : kind === 'glow' ? glow : n === 'CAR_TAIL' ? tail : K[CAR_MAP[n]] || K.trim, N_CARS);
      S.parts.push({ mesh, kind, local: new THREE.Matrix4().multiplyMatrices(inv, o.matrixWorld) });
    });
    const box = new THREE.Box3().setFromObject(tpl); S.carLen = Math.max(3.6, box.max.z - box.min.z); S.carHalf = Math.max(0.8, (box.max.x - box.min.x) / 2); S.zF = box.max.z; S.zR = box.min.z;
    S.beam = inst(new THREE.PlaneGeometry(6, 13).rotateX(-Math.PI / 2).translate(0, 0, S.zF + 5.6), additive(textCanvas(64, 128, x => { x.scale(1, 2); const g = x.createRadialGradient(32, 56, 1, 32, 34, 30); g.addColorStop(0, 'rgba(255,248,225,0.9)'); g.addColorStop(0.4, 'rgba(255,245,215,0.3)'); g.addColorStop(1, 'rgba(255,240,210,0)'); x.fillStyle = g; x.fillRect(0, 0, 64, 128); }), 0.7), N_CARS, 3);
    S.tail = inst(new THREE.PlaneGeometry(3.2, 2.4).rotateX(-Math.PI / 2).translate(0, 0, S.zR - 0.9), additive(TAILGLOW_TEX, 0.75), N_CARS, 3);
    S.under = inst(new THREE.PlaneGeometry(3.4, S.carLen + 1.4).rotateX(-Math.PI / 2), additive(glowTex('rgba(255,255,255,0.8)', 'rgba(255,255,255,0.3)'), 0.55), N_CARS, 3);
    for (let i = 0; i < N_CARS; i++) {
      const [p, g] = PAINT[Math.floor(rnd() * PAINT.length)], c = { i, police: i % 7 === 0, lane: rnd() < 0.5 ? 0 : 1, e: null, s: 0, v: 0, seg: 1, next: null, x: 0, y: 0.7, z: 0, yaw: 0, roll: 0, temper: 0.82 + rnd() * 0.36, ph: rnd() * 6.28, size: 0.94 + rnd() * 0.14, live: false, wait: 0 };
      S.cars.push(c);
      const pc = c.police ? 0xe6ebf2 : p, gc = c.police ? 0x1e6bff : g;       // one car in seven is a police cruiser: white, blue running lights, and the only traffic allowed into the port
      for (const part of S.parts) if (part.kind === 'paint') part.mesh.setColorAt(i, C.setHex(pc)); else if (part.kind === 'glow') part.mesh.setColorAt(i, C.setHex(gc).multiplyScalar(2.2));
      S.under.setColorAt(i, C.setHex(gc).multiplyScalar(0.7));
    }
    for (const part of S.parts) if (part.mesh.instanceColor) part.mesh.instanceColor.needsUpdate = true; S.under.instanceColor.needsUpdate = true;
  }
  function pointAt(e, s, hint) {
    const cum = e.cum; let i = hint && hint < cum.length ? hint : 1; while (i < cum.length - 1 && cum[i] < s) i++; while (i > 1 && cum[i - 1] > s) i--;
    const a = e.line[i - 1], b = e.line[i], t = Math.min(1, Math.max(0, (s - cum[i - 1]) / Math.max(1e-6, cum[i] - cum[i - 1])));
    return [a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, Math.atan2(b[0] - a[0], b[1] - a[1]), i];
  }
  function port(e) {                                                       // the port is police ground: civilian traffic stays out
    if (e.port === undefined && CC_GAME.cityPlaytest && CITY_PLAYTEST.territories) { const m = e.line[e.line.length >> 1]; e.port = CITY_PLAYTEST.territoryAt(m[0], m[1]) === 'police' || CITY_PLAYTEST.territoryAt(e.line[e.line.length - 1][0], e.line[e.line.length - 1][1]) === 'police'; }
    return !!e.port;
  }
  function drop(c) { if (c.e) { const k = c.e.cars.indexOf(c); if (k >= 0) c.e.cars.splice(k, 1); } c.e = null; c.next = null; c.live = false; }
  function spawn(c, fx, fz, hidden) {
    drop(c);
    for (let tries = 0; tries < 14; tries++) {
      const cx = Math.floor((fx + (rnd() * 2 - 1) * RANGE) / CELL), cz = Math.floor((fz + (rnd() * 2 - 1) * RANGE) / CELL), list = S.cells.get(cx + ',' + cz); if (!list) continue;
      const e = list[Math.floor(rnd() * list.length)]; if (e.len < 14 || (port(e) && !c.police)) continue; const s = 2 + rnd() * (e.len - 8), [x, z, h, seg] = pointAt(e, s), d = Math.hypot(x - fx, z - fz);
      if (d > RANGE || (hidden && d < 130) || e.cars.some(o => Math.abs(o.s - s) < 11 && (e.lpd < 2 || o.lane === c.lane)) || S.cars.some(o => o.live && o !== c && Math.abs(o.x - x) < 8 && Math.abs(o.z - z) < 8) || S.extra.some(o => Math.abs(o.x - x) < 10 && Math.abs(o.z - z) < 10)) continue;   // never appear on top of another car
      Object.assign(c, { e, s, seg, v: e.speed * 0.7, x, z, gy: e.y, yaw: h, roll: 0, live: true, next: null, wait: 0 }); e.cars.push(c); return true;
    }
    return false;
  }
  function choose(c) {
    if (c.extra && !c.free) return c.route && c.route.length ? c.route.shift() : null;   // a routed car (the Uzer cab) follows its list of streets
    const e = c.e, n = S.nodes.get(e.b); const ok = o => c.police || !port(o); let outs = n.out.filter(o => !(o.b === e.a && o.road === e.road) && ok(o)); if (!outs.length) outs = n.out.filter(ok); if (!outs.length) return null;
    let total = 0; const w = outs.map(o => { const k = 0.12 + Math.pow(Math.max(0, Math.cos(wrap(o.h0 - e.h1))), 2) * (o.main ? 1.4 : 0.8) + (o.main ? 0.15 : 0); total += k; return k; });
    let r = rnd() * total; for (let i = 0; i < outs.length; i++) { r -= w[i]; if (r <= 0) return outs[i]; } return outs[outs.length - 1];
  }
  function stepCars(dt, t, fx, fz) {
    const onFoot = !P.car && !P.inside && P.y < 2.6 && !(typeof HELI !== 'undefined' && HELI.on) && !(typeof UZER !== 'undefined' && /riding|enter|exit/.test(UZER.S.phase)); let respawns = 0;
    const all = S.extra.length ? S.cars.concat(S.extra) : S.cars, near = new Map(), walkers = typeof GEOPEDS !== 'undefined' && GEOPEDS.onRoad ? GEOPEDS.onRoad() : [];
    for (const c of all) if (c.live) { const k = Math.floor(c.x / 10) + ',' + Math.floor(c.z / 10); let l = near.get(k); if (!l) near.set(k, l = []); l.push(c); }   // every car, by 10 m square, so each can see what is physically around it
    for (const c of all) {
      if (!c.live) { if (!c.extra && respawns++ < 4) spawn(c, fx, fz, S.warm); continue; }
      const e = c.e, node = S.nodes.get(e.b); if (!c.next) c.next = choose(c);
      let gap = 1e3;
      for (const o of e.cars) if (o !== c && o.s > c.s && (e.lpd < 2 || o.lane === c.lane)) gap = Math.min(gap, o.s - c.s - S.carLen - 1.5);   // follow only the car ahead in your own lane
      if (c.next) for (const o of c.next.cars) if (c.next.lpd < 2 || o.lane === c.lane) gap = Math.min(gap, e.len - c.s + o.s - S.carLen - 1.5);
      const toStop = e.stop - c.s;
      if (toStop > -1.5) {
        if (e.signal) { const st = lightAt(e.signal, e.phase, t); if (st === 2 || (st === 1 && toStop > c.v * 1.1)) gap = Math.min(gap, toStop); }
        else if (c.extra) { if (toStop < 9) { node.lockBy = c; node.lockT = t + 2.5; } }                              // a cab on a fare does not wait its turn at side streets
        else if (node.in.length > 2 && node.lockBy !== c && node.lockT > t) gap = Math.min(gap, toStop);
        else if (node.in.length > 2 && toStop < 9 && node.lockBy !== c) {                                 // take the junction only when the way out is clear, and only once: no car can hold it shut
          if (c.next && c.next.cars.some(o => o.s < S.carLen + 4 && (c.next.lpd < 2 || o.lane === c.lane))) gap = Math.min(gap, toStop); else { node.lockBy = c; node.lockT = t + 3.2; }
        }
      }
      if (!c.next) gap = Math.min(gap, e.len - c.s - 1);
      if (c.stopAt && c.stopAt.e === e) { const ds = c.stopAt.s - c.s; gap = Math.min(gap, ds); c.arrived = ds < 1.6 && c.v < 0.4; } else if (c.extra) c.arrived = false;
      {                                                                    // whatever street it is on, no car drives into one that is in front of it
        const sy = Math.sin(c.yaw), cy = Math.cos(c.yaw), reach = S.carLen + 3 + c.v * 0.9, gx = Math.floor(c.x / 10), gz = Math.floor(c.z / 10); let blocked = 1e3;
        for (let i = gx - 2; i <= gx + 2; i++) for (let j = gz - 2; j <= gz + 2; j++) for (const o of near.get(i + ',' + j) || []) {
          if (o === c || Math.abs((o.gy || 0) - (c.gy || 0)) > 3) continue; const dx = o.x - c.x, dz = o.z - c.z, f = dx * sy + dz * cy, l = dx * cy - dz * sy; if (f < 0.4 || f > reach || Math.abs(l) > 1.75) continue;
          if (Math.cos(o.yaw - c.yaw) < -0.5) continue;                                                       // oncoming traffic in the other lane is not an obstacle
          const mine = -dx * Math.sin(o.yaw) - dz * Math.cos(o.yaw), side = -dx * Math.cos(o.yaw) + dz * Math.sin(o.yaw), mutual = mine > 0.4 && mine < S.carLen + 6 && Math.abs(side) < 1.75;
          if (mutual && (c.extra || (!o.extra && c.i < o.i)) ) continue;                                       // two cars crossing each other's path: the lower number goes first, the other waits
          blocked = Math.min(blocked, f - S.carLen - 0.9);
        }
        if (blocked < 1e3 && !(c.wait > 6 && c.wait < 8)) gap = Math.min(gap, blocked);                      // after six seconds stuck, creep for two to break a stand-off
        for (const w of walkers) { const dx = w.x - c.x, dz = w.z - c.z, f = dx * sy + dz * cy, l = dx * cy - dz * sy; if (f > 0 && f < 11 + c.v * 0.7 && Math.abs(l) < 2.4) gap = Math.min(gap, f - S.zF - 1.6); }   // and every car stops for someone on the road
      }
      if (onFoot && !c.noYield) { const dx = P.x - c.x, dz = P.z - c.z, f = dx * Math.sin(c.yaw) + dz * Math.cos(c.yaw), l = dx * Math.cos(c.yaw) - dz * Math.sin(c.yaw); if (f > 0 && f < 14 && Math.abs(l) < 2.2) gap = Math.min(gap, f - S.zF - 1.4); }
      const curve = c.next && toStop < 16 ? Math.abs(wrap(c.next.h0 - e.h1)) : 0, vmax = e.speed * c.temper * (c.fast || 1) * (curve > 0.5 ? 0.55 : 1);
      const want = gap <= 0.2 ? 0 : Math.min(vmax, Math.sqrt(2 * 5.5 * Math.max(0, gap)));
      c.v += c.extra ? Math.max(-(gap < 4 ? 9 : 4.5) * dt, Math.min(2.2 * dt, want - c.v)) : Math.max(-9 * dt, Math.min(2.8 * dt, want - c.v)); if (c.v < 0.02) c.v = 0;   // a cab with a passenger brakes and pulls away gently
      c.wait = c.v < 0.3 ? c.wait + dt : 0; if (c.wait > 40 && !c.extra) { drop(c); continue; }   // never sit in a jam forever
      c.s += c.v * dt;
      if (c.s >= e.len) {
        if (!c.next && c.extra) { c.s = e.len - 0.01; c.v = 0; }
        else if (!c.next) { drop(c); continue; }
        else { const k = e.cars.indexOf(c); if (k >= 0) e.cars.splice(k, 1); c.s -= e.len; c.e = c.next; c.next = null; c.seg = 1; c.e.cars.push(c); if (c.s > c.e.len) c.s = c.e.len * 0.5; }
      }
      let [x, z, h, seg] = pointAt(c.e, c.s, c.seg); c.seg = seg;
      if (c.e.lpd > 1) { const shift = (c.lane ? 0.5 : -0.5) * c.e.laneW; x -= Math.cos(h) * shift; z += Math.sin(h) * shift; }   // two lanes each way on the wide streets
      const k = 1 - Math.exp(-(c.extra ? 6 : 9) * dt), turn = wrap(h - c.yaw) * (1 - Math.exp(-(c.extra ? 3 : 5) * dt)); c.x += (x - c.x) * k; c.z += (z - c.z) * k; c.yaw += turn; c.gy = (c.gy || 0) + (c.e.y - (c.gy || 0)) * (1 - Math.exp(-0.9 * dt));
      c.roll += (Math.max(-0.22, Math.min(0.22, -turn / Math.max(dt, 1e-3) * 0.09)) - c.roll) * (1 - Math.exp(-6 * dt));
      if (c.extra) continue;
      if (Math.hypot(c.x - fx, c.z - fz) > RANGE + 110) drop(c);
      else if (onFoot && !P.flying) { const dx = P.x - c.x, dz = P.z - c.z, d = Math.hypot(dx, dz); if (d < 1.7 && d > 0.01) { P.x += dx / d * (1.7 - d); P.z += dz / d * (1.7 - d); } }   // you cannot walk through one
    }
  }
  function drawCars(t) {
    for (const c of S.cars) {
      const i = c.i;
      if (!c.live) { M.makeScale(0, 0, 0); for (const part of S.parts) part.mesh.setMatrixAt(i, M); S.beam.setMatrixAt(i, M); S.tail.setMatrixAt(i, M); S.under.setMatrixAt(i, M); continue; }
      const gy = c.gy || 0, y = gy + 0.62 + Math.sin(t * 1.7 + c.ph) * 0.05; E.set(-Math.min(0.05, c.v * 0.002), c.yaw, c.roll, 'YXZ'); Qt.setFromEuler(E); V.set(c.x, y, c.z); Sc.setScalar(c.size); M2.compose(V, Qt, Sc);
      for (const part of S.parts) { M.multiplyMatrices(M2, part.local); part.mesh.setMatrixAt(i, M); }
      E.set(0, c.yaw, 0); Qt.setFromEuler(E); V.set(c.x, gy + 0.33, c.z); Sc.set(1, 1, 1); M.compose(V, Qt, Sc); S.beam.setMatrixAt(i, M); S.tail.setMatrixAt(i, M); S.under.setMatrixAt(i, M);
    }
    for (const part of S.parts) part.mesh.instanceMatrix.needsUpdate = true; S.beam.instanceMatrix.needsUpdate = true; S.tail.instanceMatrix.needsUpdate = true; S.under.instanceMatrix.needsUpdate = true;
  }

  // ---- lifecycle ------------------------------------------------------------------------------------------------------
  function start(root, data) {
    if (!on || S.building || S.ready) return; S.building = true;
    try {
      S.group = new THREE.Group(); S.group.name = 'GeographicTraffic'; root.add(S.group);
      const roads = buildGraph(data); buildSignals(); buildPaint(roads); S.graph = true;
      DISTRICT.ready.then(() => { try { buildLighting(roads, data); } catch (error) { console.warn('[traffic] lighting ' + error.message); } });
    } catch (error) { S.error = String(error && error.stack || error); console.warn('[traffic] ' + S.error); }
  }
  function frame(now) {
    if (!on || !S.graph || S.error) return;
    const active = typeof geographicWorldActive === 'function' && geographicWorldActive(); S.group.visible = active; if (!active) return;
    const t = performance.now() / 1000, dt = Math.min(0.05, S.last ? t - S.last : 0.016); S.last = t;
    if (scene.fog && scene.fog.isFogExp2 && !P.inside) { if (scene.fog.density !== S.fogSet) S.fogBase = scene.fog.density; S.fogSet = scene.fog.density = S.fogBase * (1 - 0.3 * Math.min(1, Math.max(0, (camera.position.y - 25) / 110))); }   // the haze thins as you climb, so the street grid reads from the air
    updateSignals(t);
    if (!S.ready) {
      if (!CAR_KIT.gltf) { if (!S.kitAsked) { S.kitAsked = true; loadCarKit(); } return; }
      try { buildCars(); S.ready = true; for (const c of S.cars) spawn(c, P.x, P.z, false); S.warm = true; } catch (error) { S.error = String(error && error.stack || error); console.warn('[traffic] ' + S.error); return; }
    }
    if (game.state === 'playing' || game.state === 'menu') stepCars(dt, t, P.x, P.z);
    drawCars(t);
  }
  // ---- helpers for routed cars -------------------------------------------------------------------------------------------
  function nearestEdge(x, z, max, kerb) {                                 // the closest stretch of ordinary street; with kerb, prefer the direction whose right side faces the point
    const cx = Math.floor(x / CELL), cz = Math.floor(z / CELL), reach = Math.ceil(max / CELL); let best = null;
    for (let i = cx - reach; i <= cx + reach; i++) for (let j = cz - reach; j <= cz + reach; j++) for (const e of S.cells.get(i + ',' + j) || []) {
      if (e.y || /motorway|trunk|_link/.test(e.road.highway) || e.len < 8) continue;
      for (let k = 1; k < e.line.length; k++) {
        const a = e.line[k - 1], b = e.line[k], dx = b[0] - a[0], dz = b[1] - a[1], l2 = dx * dx + dz * dz || 1, u = Math.max(0, Math.min(1, ((x - a[0]) * dx + (z - a[1]) * dz) / l2)), px = a[0] + dx * u, pz = a[1] + dz * u, d = Math.hypot(x - px, z - pz);
        const right = (x - px) * -dz + (z - pz) * dx >= 0, score = d + (kerb && !right ? 7 : 0); if (d < max && (!best || score < best.score)) best = { e, s: Math.max(3, Math.min(e.len - 3, e.cum[k - 1] + Math.sqrt(l2) * u)), d, score, x: px, z: pz };
      }
    }
    return best;
  }
  function spread(from) {                                                 // shortest travel time from one junction to every other
    const dist = new Map([[from, 0]]), via = new Map(), heap = [[0, from]];
    while (heap.length) {
      let m = 0; for (let i = 1; i < heap.length; i++) if (heap[i][0] < heap[m][0]) m = i; const [d, k] = heap.splice(m, 1)[0]; if (d > (dist.get(k) ?? 1e18)) continue;
      for (const e of S.nodes.get(k).out) { const nd = d + e.len / e.speed; if (nd < (dist.get(e.b) ?? 1e18)) { dist.set(e.b, nd); via.set(e.b, e); heap.push([nd, e.b]); } }
    }
    return { dist, via, path(to) { const out = []; let k = to; while (k !== from) { const e = via.get(k); if (!e) return null; out.unshift(e); k = e.a; } return out; } };
  }
  function approach(target, metres) {                                     // a run of streets that ends on the target street, for a car driving in from out of sight
    const out = []; let e = target, total = 0;
    while (total < metres) { const ins = S.nodes.get(e.a).in.filter(i => !(i.a === e.b && i.road === e.road) && !i.y); if (!ins.length) break; e = ins[Math.floor(rnd() * ins.length)]; if (out.includes(e)) break; out.unshift(e); total += e.len; }
    return out;
  }
  function addExtra(c) { if (!S.extra.includes(c)) S.extra.push(c); c.extra = true; c.live = true; if (c.e && !c.e.cars.includes(c)) c.e.cars.push(c); }
  function removeExtra(c) { const k = S.extra.indexOf(c); if (k >= 0) S.extra.splice(k, 1); if (c.e) { const j = c.e.cars.indexOf(c); if (j >= 0) c.e.cars.splice(j, 1); } c.live = false; }
  const stats = () => ({ on, ready: S.ready, error: S.error, edges: S.edges.length, nodes: S.nodes.size, signals: S.signals.length, signalHeads: S.heads, lamps: S.lamps, paint: S.paint || 0, cars: S.cars.filter(c => c.live).length, moving: S.cars.filter(c => c.live && c.v > 0.5).length });
  function roads() { return [...new Set(S.edges.map(e => e.road))]; }
  function carsNear(x, z, r) { let n = 0; for (const c of S.extra.length ? S.cars.concat(S.extra) : S.cars) if (c.live && c.v > 0.6 && Math.abs(c.x - x) < r && Math.abs(c.z - z) < r && Math.hypot(c.x - x, c.z - z) < r) n++; return n; }
  return { on, start, frame, stats, S, roads, carsNear, nearestEdge, spread, approach, addExtra, removeExtra, pointAt };
})();
