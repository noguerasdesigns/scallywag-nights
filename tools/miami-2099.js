// Miami 2099 city pass: botanical street planting and constructed building detail, behind a URL flag.
// Source of the block inlined in index.html between M2099:BEGIN and M2099:END.
//   /?city=2099      planting everywhere, building kit on the benchmark block only
//   /?city=2099all   planting and building kit on every original building
// Without the flag nothing here runs. No source model, footprint, collider, road or navigation data is changed:
// the old palm and shrub meshes are hidden (not edited) and everything new is extra geometry in a few merged meshes.
const M2099 = (function () {
  const mode = new URLSearchParams(location.search).get('city');
  const on = mode !== 'off', everywhere = mode !== '2099';             // on by default; ?city=off restores the old planting and bare roofs, ?city=2099 keeps the building kit to the benchmark block
  if (on && typeof ARCH !== 'undefined' && ARCH.identity) ARCH.identity.value = 1;
  const time = ARCH.time, HQ = HIGH_QUALITY;
  const rng = seed => () => { seed |= 0; seed = seed + 0x6D2B79F5 | 0; let t = Math.imul(seed ^ seed >>> 15, 1 | seed); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; };
  const hash2 = (x, z) => { const s = Math.sin(x * 127.1 + z * 311.7) * 43758.5453; return s - Math.floor(s); };
  const lerp = (a, b, t) => a + (b - a) * t;
  const stats = { trees: 0, shrubs: 0, species: {}, buildings: 0, triangles: 0, meshes: 0 };

  /* ------------------------------------------------------------------ textures */
  // One leaf atlas for every plant: two pinnate palm fronds, a broadleaf spray, a bird-of-paradise fan and a
  // flowering shrub. Transparent texels are given leaf colour so mipmaps do not darken the cut edges, and each
  // shape sits on a faint body so foliage keeps its coverage (instead of thinning to twigs) at a distance.
  let atlas = null, bark = null;
  function leafAtlas() {
    if (atlas) return atlas;
    const S = 1024, cv = document.createElement('canvas'); cv.width = cv.height = S;
    const x = cv.getContext('2d'), R = rng(2099);
    const green = (h, s, l, a) => 'hsla(' + (h | 0) + ',' + (s | 0) + '%,' + (l | 0) + '%,' + (a == null ? 1 : a) + ')';
    const lens = (ax, ay, bx, by, wd, fill) => { const mx = (ax + bx) / 2, my = (ay + by) / 2, dx = bx - ax, dy = by - ay, L = Math.hypot(dx, dy) || 1, px = -dy / L * wd, py = dx / L * wd; x.fillStyle = fill; x.beginPath(); x.moveTo(ax, ay); x.quadraticCurveTo(mx + px, my + py, bx, by); x.quadraticCurveTo(mx - px, my - py, ax, ay); x.fill(); };
    function pinnate(x0, w, coconut) {
      const cx = x0 + w / 2, N = coconut ? 44 : 54, half = w / 2 - 5, profile = t => Math.min(1, 0.3 + t * 2.4) * (1 - 0.72 * t * t * t);
      x.fillStyle = green(96, 45, 30, 0.24); x.beginPath(); x.moveTo(cx, 1018);                      // faint body
      for (let i = 0; i <= 24; i++) { const t = i / 24; x.lineTo(cx - half * profile(t) * 0.86, 1016 - t * 1004 - 26 * (1 - t)); }
      for (let i = 24; i >= 0; i--) { const t = i / 24; x.lineTo(cx + half * profile(t) * 0.86, 1016 - t * 1004 - 26 * (1 - t)); }
      x.fill();
      for (let i = 0; i < N; i++) for (const side of [-1, 1]) {
        const t = (i + (side > 0 ? 0.5 : 0)) / N, y = 1016 - t * 1000, len = half * profile(t) * (0.86 + R() * 0.2), a = lerp(coconut ? 1.22 : 1.05, 0.42, t) + (R() - 0.5) * 0.14;
        const ex = cx + side * Math.sin(a) * len, ey = y - Math.cos(a) * len + (coconut ? len * 0.2 : 0), dry = R() < (coconut ? 0.07 : 0.03);
        lens(cx, y, ex, ey, coconut ? 5.5 : 7.5, dry ? green(42, 40, 34 + R() * 10) : green((coconut ? 82 : 100) + R() * 22, 42 + R() * 16, 27 + R() * 15));
        if (!coconut && R() < 0.5) lens(cx, y - 6, ex * 0.94 + cx * 0.06, ey - 9, 5, green(104 + R() * 16, 45, 36 + R() * 10));   // royal palms carry leaflets in several planes
      }
      x.strokeStyle = green(72, 40, 46); x.lineCap = 'round'; x.lineWidth = 7; x.beginPath(); x.moveTo(cx, 1022); x.lineTo(cx, 300); x.stroke(); x.lineWidth = 3.5; x.beginPath(); x.moveTo(cx, 300); x.lineTo(cx, 14); x.stroke();
    }
    pinnate(0, 256, false); pinnate(256, 256, true);
    {                                                                                                // broadleaf spray (512..1024, 0..512)
      const cx = 768, cy = 256; x.fillStyle = green(104, 40, 22, 0.22); x.beginPath(); for (let i = 0; i <= 28; i++) { const a = i / 28 * Math.PI * 2, r = 196 + 34 * Math.sin(a * 5 + 1) + 18 * Math.sin(a * 9); x.lineTo(cx + Math.cos(a) * r, cy + Math.sin(a) * r); } x.fill();
      x.strokeStyle = 'rgb(58,44,32)'; x.lineWidth = 4; for (let i = 0; i < 9; i++) { const a = R() * 6.283, r = 80 + R() * 130; x.beginPath(); x.moveTo(cx, cy); x.quadraticCurveTo(cx + Math.cos(a + 0.4) * r * 0.5, cy + Math.sin(a + 0.4) * r * 0.5, cx + Math.cos(a) * r, cy + Math.sin(a) * r); x.stroke(); }
      for (let i = 0; i < 300; i++) { const a = R() * 6.283, r = Math.sqrt(R()) * 232, px = cx + Math.cos(a) * r, py = cy + Math.sin(a) * r, la = a + (R() - 0.5) * 2.2, L = 20 + R() * 17; lens(px, py, px + Math.cos(la) * L, py + Math.sin(la) * L, 8.5 + R() * 3, green(92 + R() * 34, 36 + R() * 22, 17 + R() * 21)); }
    }
    {                                                                                                // bird of paradise fan (512..768, 512..1024)
      const bx = 640, by = 1020; for (let i = 0; i < 11; i++) {
        const a = lerp(-0.62, 0.62, (i + R() * 0.6) / 11), h = 300 + R() * 170, tx = bx + Math.sin(a) * h, ty = by - Math.cos(a) * h, L = 96 + R() * 42, ex = tx + Math.sin(a * 1.5) * L, ey = ty - Math.cos(a * 1.5) * L;
        x.strokeStyle = green(92, 34, 32); x.lineWidth = 6; x.beginPath(); x.moveTo(bx + a * 16, by); x.lineTo(tx, ty); x.stroke();
        lens(tx - Math.sin(a) * 26, ty + Math.cos(a) * 26, ex, ey, 31 + R() * 8, green(104 + R() * 22, 40 + R() * 12, 23 + R() * 12));
        x.strokeStyle = green(86, 38, 44); x.lineWidth = 2.5; x.beginPath(); x.moveTo(tx, ty); x.lineTo(ex, ey); x.stroke();
      }
      for (let i = 0; i < 3; i++) { const fx = bx + (R() - 0.5) * 110, fy = 720 + R() * 110; x.strokeStyle = green(92, 32, 34); x.lineWidth = 4; x.beginPath(); x.moveTo(bx, by); x.lineTo(fx, fy); x.stroke(); for (let k = 0; k < 4; k++) lens(fx, fy, fx + 12 + k * 9, fy - 38 + k * 9, 5, k % 2 ? 'rgb(240,128,26)' : 'rgb(72,62,186)'); }
    }
    {                                                                                                // flowering shrub + grass (768..1024, 512..1024)
      const cx = 896, by = 1020; x.fillStyle = green(108, 40, 20, 0.24); x.beginPath(); x.ellipse(cx, 850, 112, 160, 0, 0, 6.283); x.fill();
      x.lineCap = 'round'; for (let i = 0; i < 60; i++) { const a = (R() - 0.5) * 1.9, h = 190 + R() * 280; x.strokeStyle = green(78 + R() * 28, 38, 26 + R() * 16); x.lineWidth = 3 + R() * 2.5; x.beginPath(); x.moveTo(cx + (R() - 0.5) * 70, by); x.quadraticCurveTo(cx + Math.sin(a) * h * 0.4, by - h * 0.9, cx + Math.sin(a) * h * 0.95, by - h * (0.95 - Math.abs(a) * 0.25)); x.stroke(); }
      for (let i = 0; i < 230; i++) { const a = R() * 6.283, r = Math.sqrt(R()), px = cx + Math.cos(a) * r * 106, py = 860 + Math.sin(a) * r * 150, la = R() * 6.283; lens(px, py, px + Math.cos(la) * 21, py + Math.sin(la) * 21, 7.5, green(96 + R() * 32, 40 + R() * 16, 17 + R() * 19)); }
      for (let i = 0; i < 62; i++) { const a = R() * 6.283, r = Math.sqrt(R()), px = cx + Math.cos(a) * r * 96, py = 830 + Math.sin(a) * r * 118; x.fillStyle = i % 3 ? 'rgb(214,46,132)' : 'rgb(246,96,160)'; x.beginPath(); x.arc(px, py, 4 + R() * 3.5, 0, 6.283); x.fill(); }   // bougainvillea bracts
    }
    const img = x.getImageData(0, 0, S, S), d = new Uint8Array(img.data.buffer.slice(0));
    for (let i = 0; i < d.length; i += 4) if (d[i + 3] < 8) { d[i] = 40; d[i + 1] = 68; d[i + 2] = 28; }
    atlas = new THREE.DataTexture(d, S, S, THREE.RGBAFormat); atlas.generateMipmaps = true; atlas.minFilter = THREE.LinearMipmapLinearFilter; atlas.magFilter = THREE.LinearFilter;
    atlas.anisotropy = Math.min(4, renderer.capabilities.getMaxAnisotropy()); atlas.needsUpdate = true;
    return atlas;
  }
  const CELL = { royal: [0.004, 0, 0.246, 1], coconut: [0.254, 0, 0.496, 1], spray: [0.5, 0, 1, 0.5], fan: [0.5, 0.5, 0.75, 1], shrub: [0.75, 0.5, 1, 1] };
  function barkTexture() {
    if (bark) return bark;
    bark = textCanvas(128, 256, (x, w, h) => {
      const R = rng(77); x.fillStyle = '#a39c90'; x.fillRect(0, 0, w, h);
      for (let i = 0; i < 900; i++) { x.fillStyle = 'rgba(' + (R() < 0.5 ? '40,34,28,' : '214,208,196,') + (0.04 + R() * 0.07) + ')'; x.fillRect(R() * w, R() * h, 1 + R() * 2, 6 + R() * 26); }   // fibre
      for (let y = 0; y < h; y += 32) { x.fillStyle = 'rgba(38,32,26,0.5)'; x.beginPath(); x.moveTo(0, y + 3); for (let px = 0; px <= w; px += 8) x.lineTo(px, y + 3 + Math.sin(px * 0.2 + y) * 1.6); x.lineTo(w, y + 7); x.lineTo(0, y + 7); x.fill(); x.fillStyle = 'rgba(226,220,208,0.22)'; x.fillRect(0, y + 8, w, 2); }   // leaf scars
    });
    bark.wrapS = bark.wrapT = THREE.RepeatWrapping; bark.anisotropy = Math.min(4, renderer.capabilities.getMaxAnisotropy());
    return bark;
  }

  /* ------------------------------------------------------------------ geometry buffers */
  const buffer = () => ({ p: [], n: [], uv: [], c: [], t: [], g: [], i: [] });
  const NOLIGHT = { x: 0, y: 0, z: 0, lamps: [] };
  // Street lamps and planter up-lights are baked per vertex, so crowns catch sodium light from below at no run-time cost.
  function lit(T, x, y, z, k) {
    let r = 0, g = 0, b = 0;
    for (const l of T.lamps) { const dx = x - l[0], dy = y - l[1], dz = z - l[2], a = l[6] * k / (1 + (dx * dx + dy * dy + dz * dz) / l[7]); r += l[3] * a; g += l[4] * a; b += l[5] * a; }
    return [r, g, b];
  }
  function vtx(b, T, x, y, z, nx, ny, nz, u, v, col, sway, glow) {
    const k = b.p.length / 3, L = lit(T, x, y, z, glow == null ? 1 : glow);
    b.p.push(x, y, z); b.n.push(nx, ny, nz); b.uv.push(u, v); b.c.push(col[0], col[1], col[2]); b.t.push(T.x, T.y, T.z, sway || 0); b.g.push(L[0], L[1], L[2]);
    return k;
  }
  // A tapered tube along a path of { p, r, c } rings (trunks, limbs, crownshafts).
  function tube(b, T, path, sides, vScale) {
    let first = -1, dist = 0;
    for (let j = 0; j < path.length; j++) {
      const a = path[Math.max(0, j - 1)].p, c = path[Math.min(path.length - 1, j + 1)].p; let tx = c[0] - a[0], ty = c[1] - a[1], tz = c[2] - a[2]; const tl = Math.hypot(tx, ty, tz) || 1; tx /= tl; ty /= tl; tz /= tl;
      let ax = ty, ay = -tx, az = 0; if (Math.abs(tz) > 0.9) { ax = 1; ay = 0; az = 0; } const al = Math.hypot(ax, ay, az) || 1; ax /= al; ay /= al; az /= al;
      const bx = ty * az - tz * ay, by = tz * ax - tx * az, bz = tx * ay - ty * ax, q = path[j];
      if (j) dist += Math.hypot(q.p[0] - path[j - 1].p[0], q.p[1] - path[j - 1].p[1], q.p[2] - path[j - 1].p[2]);
      for (let s = 0; s <= sides; s++) { const an = s / sides * Math.PI * 2, cs = Math.cos(an), sn = Math.sin(an), nx = ax * cs + bx * sn, ny = ay * cs + by * sn, nz = az * cs + bz * sn, k = vtx(b, T, q.p[0] + nx * q.r, q.p[1] + ny * q.r, q.p[2] + nz * q.r, nx, ny, nz, s / sides * 2, dist * vScale, q.c, 0); if (first < 0) first = k; }
    }
    const row = sides + 1;
    for (let j = 0; j < path.length - 1; j++) for (let s = 0; s < sides; s++) { const a = first + j * row + s, c = a + row; b.i.push(a, a + 1, c, a + 1, c + 1, c); }
  }
  // A pinnate frond: a strip along an arching rachis, folded into a shallow V so it has volume from every side.
  function frond(b, T, o, az, pitch, len, width, droop, fold, cell, col, segs) {
    const ca = Math.cos(az), sa = Math.sin(az), sx = -sa, sz = ca, step = len / segs; let x = o[0], y = o[1], z = o[2], first = -1;
    for (let i = 0; i <= segs; i++) {
      const t = i / segs, pt = pitch - droop * Math.pow(t, 1.35), cp = Math.cos(pt), sp = Math.sin(pt), ux = -sp * ca, uy = cp, uz = -sp * sa;
      const hw = width / 2, cf = Math.cos(fold), sf = Math.sin(fold), v = lerp(cell[3], cell[1], t), sway = Math.pow(t, 1.4);
      for (const e of [-1, 0, 1]) {
        const px = x + e * (sx * hw * cf) - Math.abs(e) * ux * hw * sf, py = y - Math.abs(e) * uy * hw * sf, pz = z + e * (sz * hw * cf) - Math.abs(e) * uz * hw * sf;
        let nx = ux + e * sx * 0.45, ny = uy + 0.25, nz = uz + e * sz * 0.45; const nl = Math.hypot(nx, ny, nz); nx /= nl; ny /= nl; nz /= nl;
        const k = vtx(b, T, px, py, pz, nx, ny, nz, lerp(cell[0], cell[2], (e + 1) / 2), v, col, sway * (e ? 1 : 0.7), 0.85); if (first < 0) first = k;
      }
      x += cp * ca * step; y += sp * step; z += cp * sa * step;
    }
    for (let i = 0; i < segs; i++) { const a = first + i * 3; b.i.push(a, a + 1, a + 3, a + 1, a + 4, a + 3, a + 1, a + 2, a + 4, a + 2, a + 5, a + 4); }
  }
  // A flat leaf card. right/up are world vectors; normal is what the light sees (spherical for canopies).
  function card(b, T, c, right, up, w, h, cell, normal, col, swayTop, flip) {
    const u0 = flip ? cell[2] : cell[0], u1 = flip ? cell[0] : cell[2], pts = [[-0.5, 0, u0, cell[3], 0], [0.5, 0, u1, cell[3], 0], [0.5, 1, u1, cell[1], swayTop], [-0.5, 1, u0, cell[1], swayTop]];
    const ks = pts.map(([a, e, u, v, s]) => vtx(b, T, c[0] + right[0] * a * w + up[0] * e * h, c[1] + right[1] * a * w + up[1] * e * h, c[2] + right[2] * a * w + up[2] * e * h, normal[0], normal[1], normal[2], u, v, col, s, 0.85));
    b.i.push(ks[0], ks[1], ks[2], ks[0], ks[2], ks[3]);
  }
  function blob(b, T, c, r, col) {                                                                    // coconuts
    const g = new THREE.IcosahedronGeometry(r, 0), p = g.attributes.position, base = b.p.length / 3;
    for (let i = 0; i < p.count; i++) { const x = p.getX(i), y = p.getY(i), z = p.getZ(i), l = Math.hypot(x, y, z) || 1; vtx(b, T, c[0] + x, c[1] + y, c[2] + z, x / l, y / l, z / l, 0.5, 0.5, col, 0); }
    for (let i = 0; i < p.count; i += 3) b.i.push(base + i, base + i + 1, base + i + 2); g.dispose();
  }

  /* ------------------------------------------------------------------ species */
  // T = { x, y, z, h (old trunk height), wall: [nx, nz] pointing away from the nearest facade or null, lamps, R, scale }
  const tint = (R, base, spread) => { const k = 1 - spread / 2 + R() * spread; return [base[0] * k, base[1] * k * (0.96 + R() * 0.08), base[2] * k]; };
  function crown(leaf, T, o, n, spec) {
    const R = T.R, golden = 2.39996, start = R() * 6.283;
    for (let k = 0; k < n; k++) {
      const u = (k + 0.5) / n, az = start + k * golden + (R() - 0.5) * 0.3; let pitch = lerp(spec.up, spec.down, Math.pow(u, 0.85)) + (R() - 0.5) * 0.18, len = spec.len * (0.86 + R() * 0.28), droop = lerp(spec.droop[0], spec.droop[1], u);
      if (T.wall && Math.cos(az) * -T.wall[0] + Math.sin(az) * -T.wall[1] > 0.3) { pitch = Math.max(pitch, 0.95); len *= 0.78; droop *= 0.6; }   // fronds on the facade side stand up instead of passing through the wall
      const dead = spec.dead && u > 0.82 && R() < spec.dead, col = dead ? tint(R, [0.62, 0.46, 0.26], 0.2) : tint(R, spec.col, 0.3);
      frond(leaf, T, [o[0], o[1] - u * spec.sink, o[2]], az, dead ? -0.9 : pitch, len, spec.width * (0.9 + R() * 0.2), dead ? 0.5 : droop, spec.fold, spec.cell, col, spec.segs);
    }
    if (spec.spear) frond(leaf, T, o, R() * 6.283, 1.48, spec.len * 0.62, spec.width * 0.34, 0.12, 0.2, spec.cell, tint(R, [0.9, 1.05, 0.7], 0.1), 3);
  }
  const SEGS = HQ ? 7 : 5, FR = HQ ? 1.25 : 1, SIDES = HQ ? 10 : 7;
  const SPECIES = {
    royal(B, T) {                                                                                     // Roystonea regia: smooth pale columnar trunk, green crownshaft, full round crown
      const R = T.R, H = T.h, lean = T.wall ? 0.35 : R() * 0.2, dx = T.wall ? T.wall[0] : Math.cos(R() * 6.283), dz = T.wall ? T.wall[1] : Math.sin(R() * 6.283), path = [], grey = tint(R, [0.8, 0.78, 0.73], 0.12);
      for (let j = 0; j <= 8; j++) { const t = j / 8; path.push({ p: [T.x + dx * lean * t * t, T.y + H * t, T.z + dz * lean * t * t], r: 0.25 * T.scale * (1 + 0.38 * Math.exp(-t * 11) + 0.13 * Math.sin(Math.PI * t)) * (1 - 0.2 * t), c: grey }); }
      tube(B.bark, T, path, SIDES, 0.22);
      const top = path[8].p, shaft = [[0, 0.2, [0.5, 0.62, 0.36]], [0.3, 0.235, [0.34, 0.6, 0.3]], [0.85, 0.2, [0.3, 0.62, 0.28]], [1.3, 0.1, [0.36, 0.7, 0.3]]].map(([y, r, c]) => ({ p: [top[0], top[1] + y * T.scale, top[2]], r: r * T.scale, c }));
      tube(B.bark, T, shaft, SIDES, 0.0);
      crown(B.leaf, T, [top[0], top[1] + 1.22 * T.scale, top[2]], Math.round(15 * FR), { up: 1.2, down: -0.15, droop: [0.85, 1.2], len: 3.5 * T.scale, width: 1.05 * T.scale, fold: 0.3, cell: CELL.royal, col: [0.92, 1.0, 0.82], sink: 0.3, segs: SEGS, spear: true });
    },
    coconut(B, T) {                                                                                   // Cocos nucifera: slim ringed trunk that leans then straightens, drooping fronds, fruit
      const R = T.R, H = T.h + 0.9, lean = (0.55 + R() * 0.8) * T.scale, a = R() * 6.283, dx = T.wall ? T.wall[0] : Math.cos(a), dz = T.wall ? T.wall[1] : Math.sin(a), path = [], brown = tint(R, [0.62, 0.55, 0.45], 0.16);
      for (let j = 0; j <= 9; j++) { const t = j / 9, o = lean * (1 - (1 - t) * (1 - t)); path.push({ p: [T.x + dx * o, T.y + H * t, T.z + dz * o], r: 0.17 * T.scale * (1 + 0.95 * Math.exp(-t * 9)) * (1 - 0.24 * t), c: brown }); }
      tube(B.bark, T, path, SIDES, 0.9);
      const top = path[9].p;
      crown(B.leaf, T, top, Math.round(17 * FR), { up: 1.15, down: -0.5, droop: [0.8, 1.15], len: 4.1 * T.scale, width: 1.2 * T.scale, fold: 0.5, cell: CELL.coconut, col: [1.0, 1.0, 0.72], sink: 0.2, segs: SEGS, dead: 0.45 });
      for (let k = 0, n = 2 + (R() * 4 | 0); k < n; k++) { const an = R() * 6.283; blob(B.bark, T, [top[0] + Math.cos(an) * 0.24, top[1] - 0.3 - R() * 0.15, top[2] + Math.sin(an) * 0.24], 0.13 * T.scale, R() < 0.5 ? [0.5, 0.62, 0.3] : [0.52, 0.42, 0.28]); }
    },
    sabal(B, T) {                                                                                     // Sabal palmetto: Florida's state tree, a stocky rough trunk under a dense ball of stiff fronds
      const R = T.R, H = T.h * 0.6, path = [], col = tint(R, [0.5, 0.42, 0.34], 0.2);
      for (let j = 0; j <= 6; j++) { const t = j / 6; path.push({ p: [T.x, T.y + H * t, T.z], r: (0.21 + 0.03 * Math.sin(t * 40)) * T.scale * (1 + 0.2 * Math.exp(-t * 8)), c: col }); }
      tube(B.bark, T, path, SIDES, 1.4);
      crown(B.leaf, T, [T.x, T.y + H, T.z], Math.round(20 * FR), { up: 1.35, down: -0.7, droop: [0.25, 0.6], len: 2.0 * T.scale, width: 1.3 * T.scale, fold: 0.42, cell: CELL.coconut, col: [0.74, 0.92, 0.74], sink: 0.5, segs: 3, dead: 0.3 });
    },
    foxtail(B, T) {                                                                                   // Wodyetia bifurcata: slender grey trunk, short crownshaft, bushy plumes
      const R = T.R, H = T.h * 0.8, path = [], grey = tint(R, [0.7, 0.68, 0.64], 0.12);
      for (let j = 0; j <= 7; j++) { const t = j / 7; path.push({ p: [T.x, T.y + H * t, T.z], r: 0.16 * T.scale * (1 + 0.5 * Math.exp(-t * 10) + 0.1 * Math.sin(Math.PI * t)), c: grey }); }
      tube(B.bark, T, path, SIDES, 0.7);
      tube(B.bark, T, [[0, 0.16], [0.4, 0.17], [0.8, 0.08]].map(([y, r]) => ({ p: [T.x, T.y + H + y * T.scale, T.z], r: r * T.scale, c: [0.4, 0.66, 0.36] })), SIDES, 0);
      const n = Math.round(10 * FR), spec = { up: 1.1, down: -0.25, droop: [0.9, 1.3], len: 2.9 * T.scale, width: 1.25 * T.scale, cell: CELL.royal, col: [0.86, 1.05, 0.8], sink: 0.2, segs: SEGS };
      crown(B.leaf, T, [T.x, T.y + H + 0.75 * T.scale, T.z], n, { ...spec, fold: 0.15 }); crown(B.leaf, T, [T.x, T.y + H + 0.75 * T.scale, T.z], n, { ...spec, fold: 1.2 });   // two crossed planes read as a bottle-brush plume
    },
    gumbo(B, T) {                                                                                     // Bursera simaruba: coppery peeling bark, stout forking limbs, open rounded canopy
      const R = T.R, s = T.scale, ox = T.wall ? T.wall[0] * 1.5 : 0, oz = T.wall ? T.wall[1] * 1.5 : 0, fork = (2.6 + R() * 0.8) * s, copper = tint(R, [0.5, 0.33, 0.24], 0.2), path = [];
      for (let j = 0; j <= 4; j++) { const t = j / 4; path.push({ p: [T.x + ox * 0.35 * t * t, T.y + fork * t, T.z + oz * 0.35 * t * t], r: 0.27 * s * (1 + 0.35 * Math.exp(-t * 8)) * (1 - 0.25 * t), c: copper }); }
      tube(B.bark, T, path, SIDES, 0.45);
      const f = path[4].p, centre = [T.x + ox, T.y + fork + 2.3 * s, T.z + oz], rx = 2.9 * s, ry = 2.0 * s, limbs = 4 + (R() * 2 | 0);
      for (let k = 0; k < limbs; k++) { const an = k / limbs * 6.283 + R() * 0.7, e = [centre[0] + Math.cos(an) * rx * 0.62, centre[1] + (R() - 0.2) * ry * 0.5, centre[2] + Math.sin(an) * rx * 0.62], m = [lerp(f[0], e[0], 0.45), lerp(f[1], e[1], 0.62), lerp(f[2], e[2], 0.45)]; tube(B.bark, T, [{ p: f, r: 0.16 * s, c: copper }, { p: m, r: 0.11 * s, c: copper }, { p: e, r: 0.05 * s, c: copper }], 5, 0.45); }
      const cards = HQ ? 84 : 58, leafCol = [0.86, 1.0, 0.78];
      for (let k = 0; k < cards; k++) {
        let dx = R() * 2 - 1, dy = R() * 2 - 1, dz = R() * 2 - 1; const l = Math.hypot(dx, dy, dz) || 1, shell = 0.55 + 0.45 * Math.sqrt(R()); dx /= l; dy = dy / l * 0.9 + 0.1; dz /= l;
        const c = [centre[0] + dx * rx * shell, centre[1] + dy * ry * shell, centre[2] + dz * rx * shell];
        if (T.wall && (c[0] - T.x) * T.wall[0] + (c[2] - T.z) * T.wall[1] < -0.2) continue;                                              // nothing grows into the facade
        const size = (1.5 + R() * 0.9) * s, an = R() * 6.283, tiltc = 0.35 + R() * 0.5, right = [Math.cos(an), 0, Math.sin(an)], up = [-Math.sin(an) * Math.sin(tiltc) * 0.6 + dx * 0.4, Math.cos(tiltc), Math.cos(an) * Math.sin(tiltc) * 0.6 + dz * 0.4];
        let nx = dx, ny = dy + 0.45, nz = dz; const nl = Math.hypot(nx, ny, nz); card(B.leaf, T, [c[0] - up[0] * size / 2, c[1] - up[1] * size / 2, c[2] - up[2] * size / 2], right, up, size, size, CELL.spray, [nx / nl, ny / nl, nz / nl], tint(R, leafCol, 0.34), 0.5, R() < 0.5);
      }
    }
  };
  // Rows of one species, as a city arborist plants them; shade trees only where there is room for a canopy.
  function speciesFor(T) {
    const h = hash2(Math.round(T.x / 30), Math.round(T.z / 30));
    if (h < 0.3) return 'royal'; if (h < 0.54) return 'coconut'; if (h < 0.68) return 'sabal'; if (h < 0.8) return 'foxtail';
    return T.clear > 0.4 ? 'gumbo' : 'coconut';
  }
  function understory(leaf, T, c, r, top) {                                                           // tropical shrubs over the old mounds
    const R = T.R, n = 3;
    for (let k = 0; k < n; k++) { const an = k / n * Math.PI + R() * 0.5, w = r * (2.5 + R() * 0.8), h = (top - c[1]) + 0.35 + R() * 0.45; card(leaf, T, [c[0], c[1] - 0.12, c[2]], [Math.cos(an), 0, Math.sin(an)], [0, 1, 0], w, h, CELL.shrub, [Math.sin(an) * 0.3, 0.95, -Math.cos(an) * 0.3], tint(R, [0.9, 1, 0.9], 0.3), 0.35, R() < 0.5); }
  }
  function accent(leaf, T, c, h) {                                                                    // bird of paradise standing in a raised bed
    const R = T.R; for (let k = 0; k < 3; k++) { const an = k / 3 * Math.PI + R() * 0.6; card(leaf, T, c, [Math.cos(an), 0, Math.sin(an)], [0, 1, 0], h * 0.62, h, CELL.fan, [Math.sin(an) * 0.3, 0.95, -Math.cos(an) * 0.3], tint(R, [0.95, 1.05, 0.9], 0.2), 0.4, R() < 0.5); }
  }

  /* ------------------------------------------------------------------ reading the existing planting */
  // The old street kit is one merged mesh per material. Split it into connected pieces to find each trunk, mound and bed.
  function pieces(root, name) {
    const out = [], v = new THREE.Vector3();
    root.traverse(m => {
      if (!m.isMesh || !m.material || ((m.material.userData && m.material.userData.cyber) || m.material.name) !== name) return;
      const p = m.geometry.attributes.position, ix = m.geometry.index, n = p.count, parent = new Int32Array(n), norm = p.normalized ? 1 / 32767 : 1;
      for (let i = 0; i < n; i++) parent[i] = i;
      const find = i => { while (parent[i] !== i) { parent[i] = parent[parent[i]]; i = parent[i]; } return i; }, seen = new Map();
      for (let i = 0; i < n; i++) { const k = p.getX(i) + ',' + p.getY(i) + ',' + p.getZ(i), o = seen.get(k); if (o === undefined) seen.set(k, i); else parent[find(i)] = find(o); }
      const count = ix ? ix.count : n; for (let i = 0; i < count; i += 3) { const a = find(ix ? ix.getX(i) : i); parent[find(ix ? ix.getX(i + 1) : i + 1)] = a; parent[find(ix ? ix.getX(i + 2) : i + 2)] = a; }
      const groups = new Map(); m.updateMatrixWorld(true);
      for (let i = 0; i < n; i++) {
        const r = find(i); let G = groups.get(r); if (!G) groups.set(r, G = { n: 0, min: [1e9, 1e9, 1e9], max: [-1e9, -1e9, -1e9] });
        v.set(p.getX(i) * norm, p.getY(i) * norm, p.getZ(i) * norm).applyMatrix4(m.matrixWorld); G.n++;
        G.min[0] = Math.min(G.min[0], v.x); G.min[1] = Math.min(G.min[1], v.y); G.min[2] = Math.min(G.min[2], v.z); G.max[0] = Math.max(G.max[0], v.x); G.max[1] = Math.max(G.max[1], v.y); G.max[2] = Math.max(G.max[2], v.z);
      }
      for (const G of groups.values()) out.push(G);
    });
    return out;
  }
  function hide(root, names) { root.traverse(m => { if (m.isMesh && m.material && names.includes((m.material.userData && m.material.userData.cyber) || m.material.name)) { m.visible = false; m.userData.m2099Hidden = true; } }); }
  const NEON = [[1, 0.16, 0.84], [0.15, 0.91, 1], [1, 0.7, 0.28], [0.24, 1, 0.56], [0.72, 0.42, 1]];
  function nearestWall(x, z) {                                                                        // distance and outward direction from the closest tall collider
    let best = 1e9, dir = null;
    for (const s of solids) {
      if (!s || s.h < 6 || s.y0 > 3 || s.x1 - s.x0 < 3 && s.z1 - s.z0 < 3) continue;
      const cx = Math.max(s.x0, Math.min(x, s.x1)), cz = Math.max(s.z0, Math.min(z, s.z1)), d = Math.hypot(x - cx, z - cz);
      if (d < best && d > 0.01) { best = d; dir = [(x - cx) / d, (z - cz) / d]; }
    }
    return { d: best, dir };
  }
  function materials() {
    const patch = leaf => shader => {
      shader.uniforms.uArchTime = time;
      shader.vertexShader = 'attribute vec4 aTree; attribute vec3 aGlow; varying vec3 vM99Glow; uniform float uArchTime;\n' + shader.vertexShader.replace('#include <begin_vertex>', `#include <begin_vertex>
        { float up = max(position.y - aTree.y, 0.0), ph = aTree.x * 0.37 + aTree.z * 0.29, gust = 0.6 + 0.4 * sin(uArchTime * 0.23 + ph * 0.4), lean = up * up * 0.0015;
          transformed.x += sin(uArchTime * 0.9 + ph) * lean * gust; transformed.z += cos(uArchTime * 0.7 + ph * 1.3) * lean * gust;                // the whole tree gives in the breeze
          transformed += vec3(sin(uArchTime * 2.3 + position.x * 1.7 + position.y * 0.9), sin(uArchTime * 3.1 + position.z * 2.1 + position.x), cos(uArchTime * 2.7 + position.z * 1.5)) * 0.06 * gust * aTree.w;
          vM99Glow = aGlow; }`);
      shader.fragmentShader = 'varying vec3 vM99Glow;\n' + shader.fragmentShader.replace('#include <emissivemap_fragment>', '#include <emissivemap_fragment>\n totalEmissiveRadiance += diffuseColor.rgb * (vM99Glow + ' + (leaf
        ? 'vec3(0.075, 0.09, 0.085)); if (!gl_FrontFacing) totalEmissiveRadiance += diffuseColor.rgb * vLightFront * 0.4;'   // sky glow on the canopy, and light coming through the leaf from its lit side
        : 'vec3(0.03));'));
    };
    const leaf = new THREE.MeshLambertMaterial({ map: leafAtlas(), alphaTest: 0.34, side: THREE.DoubleSide, vertexColors: true }); leaf.name = 'M99_LEAF'; leaf.onBeforeCompile = patch(true); leaf.customProgramCacheKey = () => 'm2099-leaf';
    const wood = new THREE.MeshLambertMaterial({ map: barkTexture(), vertexColors: true }); wood.name = 'M99_BARK'; wood.onBeforeCompile = patch(false); wood.customProgramCacheKey = () => 'm2099-bark';
    return { leaf, wood };
  }
  function toMesh(b, material, name) {
    const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute(b.p, 3)); g.setAttribute('normal', new THREE.Float32BufferAttribute(b.n, 3));
    if (b.uv.length) g.setAttribute('uv', new THREE.Float32BufferAttribute(b.uv, 2)); g.setAttribute('color', new THREE.Float32BufferAttribute(b.c, 3));
    if (b.t.length) { g.setAttribute('aTree', new THREE.Float32BufferAttribute(b.t, 4)); g.setAttribute('aGlow', new THREE.Float32BufferAttribute(b.g, 3)); }
    g.setIndex(b.p.length / 3 > 65535 ? new THREE.Uint32BufferAttribute(b.i, 1) : new THREE.Uint16BufferAttribute(b.i, 1)); g.computeBoundingSphere(); g.boundingSphere.radius += 1.5;
    const m = new THREE.Mesh(g, material); m.name = name; m.matrixAutoUpdate = false; m.userData.m2099 = true; stats.triangles += b.i.length / 3; stats.meshes++; return m;
  }
  // Replace the planting found under `source` (the street kit, a geographic street assembly, or the tower) and add it to `parent`.
  function plant(source, parent, opt) {
    const trunks = source ? pieces(source, opt.trunk) : [], lamps = (opt.lamps || []).map(l => [l[0], l[1], l[2], 1, 0.7, 0.4, 0.5, 30]), mats = plant.mats || (plant.mats = materials()), chunks = new Map(), glow = buffer();
    const chunk = (x, z) => { const k = Math.floor(x / 120) + ',' + Math.floor(z / 120); let c = chunks.get(k); if (!c) chunks.set(k, c = { bark: buffer(), leaf: buffer() }); return c; };
    let trees = opt.trees ? opt.trees : opt.group ? opt.group(trunks) : trunks.map(t => ({ x: (t.min[0] + t.max[0]) / 2, y: t.min[1], z: (t.min[2] + t.max[2]) / 2, h: t.max[1] - t.min[1] }));
    for (const t of trees) {
      const seed = Math.round(t.x * 13 + t.z * 71), T = { x: t.x, y: t.y, z: t.z, h: t.h, R: rng(seed), scale: opt.scale || 1, lamps: [], wall: null, clear: 9 };
      if (!opt.free) { const w = nearestWall(t.x, t.z); T.clear = w.d; if (w.d < 3.2 && w.dir) T.wall = w.dir; }
      for (const l of lamps) if (Math.hypot(l[0] - t.x, l[2] - t.z) < 16) T.lamps.push(l);
      T.h *= 0.88 + T.R() * 0.3;                                                                      // mixed maturity
      if (T.R() < (t.uplit != null ? t.uplit : opt.uplit == null ? 0.55 : opt.uplit)) {                                           // an in-ground up-light in the tree pit
        const n = NEON[(Math.round(t.x / 52) + Math.round(t.z / 52) * 3 & 255) % NEON.length], k = T.R() < 0.3 ? 0.55 : 0.12, c = [lerp(1, n[0], k), lerp(0.86, n[1], k), lerp(0.66, n[2], k)], a = T.R() * 6.283, lx = t.x + Math.cos(a) * 0.55, lz = t.z + Math.sin(a) * 0.55;
        T.lamps.push([lx, t.y + 0.2, lz, c[0], c[1], c[2], 0.5, 7]); puck(glow, lx, t.y + 0.13, lz, 0.09, [c[0] * 1.6, c[1] * 1.6, c[2] * 1.6]);
      }
      const kind = t.kind || opt.species || speciesFor(T); SPECIES[kind](chunk(t.x, t.z), T); stats.trees++; stats.species[kind] = (stats.species[kind] || 0) + 1;
    }
    if (opt.shrub) for (const s of pieces(source, opt.shrub)) { const x = (s.min[0] + s.max[0]) / 2, z = (s.min[2] + s.max[2]) / 2, T = { x, y: s.min[1], z, R: rng(Math.round(x * 31 + z * 17)), lamps: lamps.filter(l => Math.hypot(l[0] - x, l[2] - z) < 12) }; understory(chunk(x, z).leaf, T, [x, s.min[1], z], Math.max(s.max[0] - s.min[0], s.max[2] - s.min[2]) / 2, s.max[1]); stats.shrubs++; }
    if (opt.planter) for (const s of pieces(source, opt.planter)) {
      if (s.max[1] - s.min[1] < 0.4) continue;                                                        // raised beds only; tree pits are flush
      const long = s.max[0] - s.min[0] > s.max[2] - s.min[2], cx = (s.min[0] + s.max[0]) / 2, cz = (s.min[2] + s.max[2]) / 2, c = NEON[(Math.round(cx / 52) * 5 + Math.round(cz / 52) & 255) % NEON.length];
      for (const e of [-0.3, 0.3]) { const x = cx + (long ? e * (s.max[0] - s.min[0]) : 0), z = cz + (long ? 0 : e * (s.max[2] - s.min[2])), T = { x, y: s.max[1], z, R: rng(Math.round(x * 53 + z * 29)), lamps: lamps.filter(l => Math.hypot(l[0] - x, l[2] - z) < 12).concat([[x, s.max[1] + 0.1, z, c[0], c[1], c[2], 0.5, 2]]) }; accent(chunk(x, z).leaf, T, [x, s.max[1] - 0.05, z], 1.5 + T.R() * 0.7); }
      const y = s.max[1] - 0.09, w = s.max[0] - s.min[0] + 0.05, d = s.max[2] - s.min[2] + 0.05, hot = [c[0] * 1.5, c[1] * 1.5, c[2] * 1.5];   // LED reveal under the coping
      bar(glow, cx, y, s.min[2] - 0.02, w, 0.035, 0.03, hot); bar(glow, cx, y, s.max[2] + 0.02, w, 0.035, 0.03, hot); bar(glow, s.min[0] - 0.02, y, cz, 0.03, 0.035, d, hot); bar(glow, s.max[0] + 0.02, y, cz, 0.03, 0.035, d, hot);
    }
    const group = new THREE.Group(); group.name = 'M2099 planting'; group.userData.m2099 = true;
    for (const [k, c] of chunks) { if (c.bark.i.length) group.add(toMesh(c.bark, mats.wood, 'M2099 trunks ' + k)); if (c.leaf.i.length) group.add(toMesh(c.leaf, mats.leaf, 'M2099 foliage ' + k)); }
    if (glow.i.length) group.add(toMesh(glow, glowMaterial(), 'M2099 planting lights'));
    parent.updateMatrixWorld(true); group.matrix.copy(parent.matrixWorld).invert(); group.matrixAutoUpdate = false; parent.add(group);
    if (source) hide(source, opt.hide);
    return group;
  }

  /* ------------------------------------------------------------------ building kit */
  let glowMat = null, metalMat = null, signMat = null, bannerMat = null, signTex = null, bannerTex = null;
  const glowMaterial = () => glowMat || (glowMat = Object.assign(new THREE.MeshBasicMaterial({ vertexColors: true }), { name: 'M99_GLOW' }));
  const ID = { x: 0, z: 0, c: 1, s: 0 };
  const place = (P, x, z) => [P.x + P.c * x + P.s * z, P.z - P.s * x + P.c * z];
  const FACES = [[[1, 0, 0], [0, 1, 0], [0, 0, 1]], [[-1, 0, 0], [0, 0, 1], [0, 1, 0]], [[0, 1, 0], [0, 0, 1], [1, 0, 0]], [[0, -1, 0], [1, 0, 0], [0, 0, 1]], [[0, 0, 1], [1, 0, 0], [0, 1, 0]], [[0, 0, -1], [0, 1, 0], [1, 0, 0]]];
  function bar(b, cx, cy, cz, sx, sy, sz, col, P) {                                                   // a box in building space, turned into the world by P
    P = P || ID; const h = [sx / 2, sy / 2, sz / 2];
    for (const [N, U, V] of FACES) {
      const k = b.p.length / 3, wn = [P.c * N[0] + P.s * N[2], -P.s * N[0] + P.c * N[2]];
      for (const [a, e] of [[-1, -1], [1, -1], [1, 1], [-1, 1]]) { const q = place(P, cx + (N[0] + a * U[0] + e * V[0]) * h[0], cz + (N[2] + a * U[2] + e * V[2]) * h[2]); b.p.push(q[0], cy + (N[1] + a * U[1] + e * V[1]) * h[1], q[1]); b.n.push(wn[0], N[1], wn[1]); b.c.push(col[0], col[1], col[2]); }
      b.i.push(k, k + 1, k + 2, k, k + 2, k + 3);
    }
  }
  function puck(b, x, y, z, r, col, h, P) {                                                           // a short cylinder: lens, tank, fan cowl
    P = P || ID; h = h || 0.03; const n = 10, k = b.p.length / 3, c = place(P, x, z);
    for (let i = 0; i < n; i++) { const a = i / n * 6.283, q = place(P, x + Math.cos(a) * r, z + Math.sin(a) * r), nn = place({ x: 0, z: 0, c: P.c, s: P.s }, Math.cos(a), Math.sin(a)); b.p.push(q[0], y, q[1], q[0], y + h, q[1]); b.n.push(nn[0], 0, nn[1], nn[0], 0.5, nn[1]); b.c.push(col[0] * 0.8, col[1] * 0.8, col[2] * 0.8, col[0], col[1], col[2]); }
    b.p.push(c[0], y + h, c[1]); b.n.push(0, 1, 0); b.c.push(col[0], col[1], col[2]);
    for (let i = 0; i < n; i++) { const a = k + i * 2, c2 = k + ((i + 1) % n) * 2; b.i.push(a, a + 1, c2, c2, a + 1, c2 + 1, a + 1, k + n * 2, c2 + 1); }
  }
  const WORDS = ['FARMACIA 24H', 'CAFECITO', 'EMPEÑOS', 'BARBERÍA', 'LAVANDERÍA', 'MERCADO', 'NOODLE BAR', 'DATA + SIM', 'BOTÁNICA', 'LICORES', 'DOMINÓ CLUB', 'IMPLANTES', 'VENTANITA', 'CIGARS', 'CASA DE CAMBIO', 'ABIERTO'];
  const WORDHUE = ['#27e8ff', '#ffb347', '#ff3a55', '#e8fff4', '#27e8ff', '#3dff8e', '#ff2bd6', '#b76bff', '#3dff8e', '#ffb347', '#ffe7c2', '#27e8ff', '#ff2bd6', '#ffb347', '#3dff8e', '#ff3a55'];
  function signTextures() {
    if (signTex) return;
    signTex = textCanvas(1024, 1024, (x, w, h) => {                                                   // 2 x 8 fascia signs: channel letters on a dark tray
      x.fillStyle = '#050608'; x.fillRect(0, 0, w, h); x.textAlign = 'center'; x.textBaseline = 'middle';
      WORDS.forEach((word, i) => { const ox = (i % 2) * 512, oy = (i >> 1) * 128, c = WORDHUE[i]; x.fillStyle = '#0b0d11'; x.fillRect(ox + 6, oy + 6, 500, 116); x.strokeStyle = c; x.globalAlpha = 0.55; x.lineWidth = 3; x.strokeRect(ox + 12, oy + 12, 488, 104); x.globalAlpha = 1; x.font = '700 ' + (word.length > 11 ? 54 : 68) + 'px "Arial Narrow", "Helvetica Neue", Arial, sans-serif'; x.shadowColor = c; x.shadowBlur = 16; x.fillStyle = c; x.fillText(word, ox + 256, oy + 66, 460); x.shadowBlur = 0; x.fillStyle = '#ffffff'; x.globalAlpha = 0.55; x.fillText(word, ox + 256, oy + 66, 460); x.globalAlpha = 1; });
    });
    bannerTex = textCanvas(1024, 1024, (x, w, h) => {                                                 // 4 tall LED banners
      const ads = [['SOLARA', 'ENERGÍA LIMPIA', '#04121f', '#27e8ff', '#ffe7c2'], ['ZAFIRO', 'TORRES · BRICKELL', '#1b0624', '#ff2bd6', '#ffb347'], ['LUNA 8', 'CALLE OCHO · 24H', '#1f0a05', '#ffb347', '#ff3a55'], ['VERDE', 'JARDINES VERTICALES', '#03140b', '#3dff8e', '#e8fff4']];
      ads.forEach(([title, tag, bg, a, c], i) => {
        const ox = i * 256, g = x.createLinearGradient(0, 0, 0, h); g.addColorStop(0, bg); g.addColorStop(0.5, '#000'); g.addColorStop(1, bg); x.fillStyle = g; x.fillRect(ox, 0, 256, h);
        x.save(); x.beginPath(); x.rect(ox, 0, 256, h); x.clip();
        const sun = x.createRadialGradient(ox + 128, 250, 0, ox + 128, 250, 190); sun.addColorStop(0, a); sun.addColorStop(0.55, c + '44'); sun.addColorStop(1, 'rgba(0,0,0,0)'); x.fillStyle = sun; x.fillRect(ox, 0, 256, 520);
        x.strokeStyle = c; x.globalAlpha = 0.45; x.lineWidth = 3; for (let k = 0; k < 10; k++) { x.beginPath(); x.moveTo(ox, 300 + k * k * 2.6); x.lineTo(ox + 256, 300 + k * k * 2.6); x.stroke(); } x.globalAlpha = 1;
        x.translate(ox + 128, 720); x.rotate(-Math.PI / 2); x.textAlign = 'center'; x.textBaseline = 'middle'; x.font = '800 150px "Arial Narrow", "Helvetica Neue", Arial, sans-serif'; x.shadowColor = a; x.shadowBlur = 26; x.fillStyle = '#fff'; x.fillText(title, 0, -18, 540); x.shadowBlur = 0; x.font = '600 30px Arial, sans-serif'; x.fillStyle = c; x.fillText(tag, 0, 78, 520);
        x.restore(); x.strokeStyle = '#08090b'; x.lineWidth = 12; x.strokeRect(ox + 6, 6, 244, h - 12);
      });
    });
    for (const t of [signTex, bannerTex]) t.anisotropy = Math.min(8, renderer.capabilities.getMaxAnisotropy());
    signMat = new THREE.MeshBasicMaterial({ map: signTex }); signMat.color.setScalar(1.25); signMat.name = 'M99_SIGN';
    bannerMat = new THREE.MeshBasicMaterial({ map: bannerTex }); bannerMat.color.setScalar(1.2); bannerMat.name = 'M99_BANNER';
    bannerMat.onBeforeCompile = shader => { shader.uniforms.uArchTime = time; shader.fragmentShader = 'uniform float uArchTime;\n' + shader.fragmentShader.replace('#include <map_fragment>', '#include <map_fragment>\n diffuseColor.rgb *= (0.86 + 0.14 * sin(vUv.y * 700.0 - uArchTime * 5.0)) * (0.94 + 0.06 * sin(uArchTime * 2.1 + floor(vUv.x * 4.0) * 2.3));'); };
    bannerMat.customProgramCacheKey = () => 'm2099-banner';
  }
  function panel(b, P, c, n, w, h, uv) {                                                              // a textured quad on a wall; n = outward face normal (building space)
    const a = [-n[1], n[0]], k = b.p.length / 3;
    for (const [e, f, u, v] of [[-1, -1, uv[0], uv[3]], [1, -1, uv[2], uv[3]], [1, 1, uv[2], uv[1]], [-1, 1, uv[0], uv[1]]]) { const q = place(P, c[0] - a[0] * e * w / 2, c[2] - a[1] * e * w / 2); b.p.push(q[0], c[1] + f * h / 2, q[1]); b.n.push(0, 1, 0); b.c.push(1, 1, 1); b.uv.push(u, 1 - v); }
    b.i.push(k, k + 1, k + 2, k, k + 2, k + 3);
  }
  const STEEL = [0.2, 0.21, 0.23], GALV = [0.42, 0.44, 0.46], PAINT = [0.3, 0.31, 0.3], RUST = [0.34, 0.24, 0.18], DUCT = [0.5, 0.51, 0.52];
  // Everything a building needs to look built: plant on the roof behind a parapet, risers and condensers up the
  // facade, signs on the podium fascia and light at the edges. tiers are centre-relative boxes; pools are kept clear.
  function kit(B, tiers, P, pools) {
    const R = rng(B.n * 7919 + 13), base = tiers[0], top = tiers[tiers.length - 1], M = kit.metal, G = kit.glow;
    const W = top.x1 - top.x0, D = top.z1 - top.z0, y = top.h, wet = pools.some(p => p[5] && p[0] < top.x1 && p[2] > top.x0 && p[1] < top.z1 && p[3] > top.z0 && Math.abs(p[4] - y) < 1.5);
    if (!wet && W > 4.5 && D > 4.5) {
      const cols = Math.max(1, Math.floor((W - 2.2) / 3.4)), rows = Math.max(1, Math.floor((D - 2.2) / 3.4)), cells = [];
      for (let i = 0; i < cols; i++) for (let j = 0; j < rows; j++) { const c = [top.x0 + 1.1 + (i + 0.5) * (W - 2.2) / cols, top.z0 + 1.1 + (j + 0.5) * (D - 2.2) / rows]; if (!pools.some(p => p[0] - 1.8 < c[0] && p[2] + 1.8 > c[0] && p[1] - 1.8 < c[1] && p[3] + 1.8 > c[1] && Math.abs(p[4] - y) < 3)) cells.push(c); }   // clear of pools and the plant already modelled
      for (let i = cells.length - 1; i > 0; i--) { const j = R() * (i + 1) | 0;[cells[i], cells[j]] = [cells[j], cells[i]]; }
      const want = Math.min(cells.length, Math.max(2, Math.round(W * D / 40))); let prev = null;
      for (let k = 0; k < want; k++) {
        const [cx, cz] = cells[k], type = k === 0 ? 'chiller' : R() < 0.42 ? 'ahu' : R() < 0.5 ? 'tower' : R() < 0.5 ? 'tank' : 'vents';
        if (type === 'chiller') { bar(M, cx, y + 0.2, cz, 2.8, 0.14, 1.5, STEEL, P); bar(M, cx, y + 1.0, cz, 2.6, 1.5, 1.3, GALV, P); for (const e of [-0.8, 0, 0.8]) { puck(M, cx + e, y + 1.75, cz, 0.34, STEEL, 0.14, P); puck(M, cx + e, y + 1.89, cz, 0.28, [0.08, 0.08, 0.09], 0.02, P); } bar(M, cx, y + 1.0, cz + 0.66, 2.3, 1.0, 0.03, STEEL, P); }
        else if (type === 'ahu') { bar(M, cx, y + 0.75, cz, 2.2, 1.2, 1.5, DUCT, P); bar(M, cx, y + 0.1, cz, 2.3, 0.2, 1.6, STEEL, P); bar(M, cx + 1.25, y + 0.9, cz, 0.5, 0.7, 0.7, DUCT, P); bar(M, cx - 0.4, y + 1.4, cz, 0.9, 0.12, 1.1, STEEL, P); }
        else if (type === 'tower') { puck(M, cx, y + 0.25, cz, 1.0, GALV, 1.9, P); puck(M, cx, y + 2.15, cz, 0.7, STEEL, 0.3, P); for (const [ex, ez] of [[0.7, 0.7], [-0.7, 0.7], [0.7, -0.7], [-0.7, -0.7]]) bar(M, cx + ex, y + 0.13, cz + ez, 0.12, 0.26, 0.12, STEEL, P); }
        else if (type === 'tank') { for (const [ex, ez] of [[0.6, 0.6], [-0.6, 0.6], [0.6, -0.6], [-0.6, -0.6]]) bar(M, cx + ex, y + 0.9, cz + ez, 0.1, 1.8, 0.1, RUST, P); puck(M, cx, y + 1.8, cz, 1.05, RUST, 1.9, P); puck(M, cx, y + 3.7, cz, 0.6, RUST, 0.35, P); }
        else for (const [ex, ez] of [[-0.6, 0], [0.5, 0.4], [0.2, -0.6]]) { puck(M, cx + ex, y, cz + ez, 0.16, GALV, 0.8 + R() * 0.5, P); puck(M, cx + ex, y + 1.25, cz + ez, 0.26, STEEL, 0.1, P); }
        if (prev && k > 1 && k < 5) { const [px, pz] = prev; bar(M, (cx + px) / 2, y + 0.42, pz, Math.abs(cx - px) + 0.4, 0.4, 0.5, DUCT, P); bar(M, cx, y + 0.42, (cz + pz) / 2, 0.5, 0.4, Math.abs(cz - pz) + 0.4, DUCT, P); }   // ductwork between plant
        prev = [cx, cz];
      }
    }
    if (y >= 28) {                                                                                    // lattice mast with dishes and steady obstruction lights
      const mx = top.x1 - 1.3, mz = top.z1 - 1.3, mh = 6 + R() * 7; for (const [ex, ez] of [[0.25, 0.25], [-0.25, 0.25], [0.25, -0.25], [-0.25, -0.25]]) bar(M, mx + ex, y + mh / 2, mz + ez, 0.06, mh, 0.06, STEEL, P);
      for (let s = 1; s < mh; s += 1.2) { bar(M, mx, y + s, mz + 0.25, 0.56, 0.05, 0.05, STEEL, P); bar(M, mx, y + s, mz - 0.25, 0.56, 0.05, 0.05, STEEL, P); bar(M, mx + 0.25, y + s + 0.6, mz, 0.05, 0.05, 0.56, STEEL, P); bar(M, mx - 0.25, y + s + 0.6, mz, 0.05, 0.05, 0.56, STEEL, P); }
      puck(M, mx + 0.5, y + mh * 0.55, mz, 0.42, GALV, 0.12, P); puck(M, mx - 0.5, y + mh * 0.72, mz, 0.3, GALV, 0.1, P); bar(G, mx, y + mh + 0.1, mz, 0.16, 0.16, 0.16, [2.2, 0.2, 0.12], P); bar(G, mx, y + mh * 0.5, mz + 0.3, 0.1, 0.1, 0.1, [1.6, 0.16, 0.1], P);
    }
    // each face of the podium
    const faces = [{ c: [base.x1, (base.z0 + base.z1) / 2], n: [1, 0], len: base.z1 - base.z0 }, { c: [base.x0, (base.z0 + base.z1) / 2], n: [-1, 0], len: base.z1 - base.z0 }, { c: [(base.x0 + base.x1) / 2, base.z1], n: [0, 1], len: base.x1 - base.x0 }, { c: [(base.x0 + base.x1) / 2, base.z0], n: [0, -1], len: base.x1 - base.x0 }];
    faces.forEach((f, fi) => {
      const a = [-f.n[1], f.n[0]], at = (s, out) => [f.c[0] + a[0] * s + f.n[0] * out, f.c[1] + a[1] * s + f.n[1] * out], ax = Math.abs(a[0]), az = Math.abs(a[1]), nx = Math.abs(f.n[0]), nz = Math.abs(f.n[1]);
      if (f.len >= 9) {                                                                               // service riser: three conduits with brackets, condensers beside them
        const s = (R() - 0.5) * (f.len - 9), topY = base.h - 0.6;
        for (const e of [-0.2, 0, 0.2]) { const q = at(s + e, 0.11); bar(M, q[0], (0.2 + topY) / 2, q[1], 0.09, topY - 0.2, 0.09, e ? GALV : RUST, P); }
        for (let by = 2.4; by < topY; by += 2.8) { const q = at(s, 0.1); bar(M, q[0], by, q[1], ax * 0.6 + nx * 0.16, 0.06, az * 0.6 + nz * 0.16, STEEL, P); }
        for (let by = 8.2; by < topY - 1; by += 3.4) { const q = at(s + 0.95, 0.24), g = at(s + 0.95, 0.47); bar(M, q[0], by, q[1], ax * 0.95 + nx * 0.42, 0.72, az * 0.95 + nz * 0.42, DUCT, P); bar(M, g[0], by, g[1], ax * 0.6 + nx * 0.03, 0.5, az * 0.6 + nz * 0.03, STEEL, P); const br = at(s + 0.95, 0.2); bar(M, br[0], by - 0.42, br[1], ax * 1.0 + nx * 0.4, 0.05, az * 1.0 + nz * 0.4, STEEL, P); }
      }
      if (base.h >= 12) for (let s = -f.len / 2 + 5.4; s <= f.len / 2 - 5.4; s += 6.75) {              // fascia signs along the podium
        if (R() < 0.42) continue;
        const w = 3.2 + R() * 1.6, i = R() * 16 | 0, q = at(s, 0.42), back = at(s, 0.34), sy = 6.36 + w / 8;   // standing on the ledge over the ground floor
        panel(kit.sign, P, [q[0], sy, q[1]], f.n, w, w / 4, [(i % 2) / 2, (i >> 1) / 8, (i % 2) / 2 + 0.5, (i >> 1) / 8 + 0.125]); bar(M, back[0], sy, back[1], ax * (w + 0.12) + nx * 0.12, w / 4 + 0.12, az * (w + 0.12) + nz * 0.12, STEEL, P);
      }
      const t1 = tiers[1];                                                                            // LED banner up the tower above the podium
      if (t1 && t1.h - base.h >= 10 && (fi + B.n) % 2 === 0) {
        const span = f.n[0] ? t1.z1 - t1.z0 : t1.x1 - t1.x0, h = Math.min(16, t1.h - base.h - 2.5), w = h / 4, s = (R() - 0.5) * Math.max(0, span - w - 2), cy = base.h + 1.6 + h / 2, wall = f.n[0] > 0 ? t1.x1 : f.n[0] < 0 ? -t1.x0 : f.n[1] > 0 ? t1.z1 : -t1.z0;
        const pos = out => f.n[0] ? [f.n[0] * (wall + out), (t1.z0 + t1.z1) / 2 + a[1] * s] : [(t1.x0 + t1.x1) / 2 + a[0] * s, f.n[1] * (wall + out)], q = pos(0.3), k = pos(0.18), i = (B.n + fi) % 4;
        if (span > w + 1.5) { panel(kit.banner, P, [q[0], cy, q[1]], f.n, w, h, [i / 4, 0, i / 4 + 0.25, 1]); bar(M, k[0], cy, k[1], ax * (w + 0.2) + nx * 0.22, h + 0.2, az * (w + 0.2) + nz * 0.22, STEEL, P); }
      }
    });
    stats.buildings++;
  }
  function kitBegin() { signTextures(); kit.metal = buffer(); kit.glow = buffer(); kit.sign = buffer(); kit.banner = buffer(); }
  function kitEnd(parent) {
    if (!metalMat) { metalMat = new THREE.MeshStandardMaterial({ vertexColors: true, roughness: 0.72, metalness: 0.25 }); metalMat.name = 'M99_METAL'; ARCH.finish(metalMat, 0.6); }
    const group = new THREE.Group(); group.name = 'M2099 building kit'; group.userData.m2099 = true;
    for (const [b, m, n] of [[kit.metal, metalMat, 'plant and services'], [kit.glow, glowMaterial(), 'edge lights'], [kit.sign, signMat, 'fascia signs'], [kit.banner, bannerMat, 'LED banners']]) if (b.i.length) { b.t = []; group.add(toMesh(b, m, 'M2099 ' + n)); }
    parent.updateMatrixWorld(true); group.matrix.copy(parent.matrixWorld).invert(); group.matrixAutoUpdate = false; parent.add(group); return group;
  }
  // Neon tubes were tinted toward cream and sat under the bloom threshold, so they read as paint. Give them their colour back.
  const relit = new WeakSet();
  function neon(root) {
    root.traverse(o => { const m = o.isMesh && o.material, n = m && m.userData && m.userData.cyber; if (!n || !m.isMeshBasicMaterial || relit.has(m)) return; const hex = /^NEON_([0-9a-f]{6})$/.exec(n); if (!hex || /^(ffe7c2|dff6ff|ffffff)$/.test(hex[1])) return; relit.add(m); m.color.set('#' + hex[1]).lerp(new THREE.Color(1, 1, 1), 0.12).multiplyScalar(0.82); });
  }

  /* ------------------------------------------------------------------ installing */
  const BENCH = { legacy: [-78, -26, 62], radius: 190 };
  let legacyDone = false, geoDone = false;
  // Roof areas to leave alone: pools, and the plant and stair heads the source model already has.
  const keepOut = () => ['POOLW', 'AC', 'TRIM'].flatMap((name, k) => pieces(CYBER.city, name).filter(p => k < 2 || p.max[0] - p.min[0] < 8 && p.max[2] - p.min[2] < 8).map(p => [p.min[0], p.min[2], p.max[0], p.max[2], p.min[1], k === 0]));
  const legacyCentre = B => { const s = solids[B.sol[0]]; return [(s.x0 + s.x1) / 2, (s.z0 + s.z1) / 2]; };
  function legacy() {                                                                                 // the grid city at /
    if (!on || legacyDone || !CYBER.street || !CYBER.city) return; legacyDone = true;
    if (geographicLayoutRequested()) return;                                                          // the geographic world is dressed once its streets are placed
    plant(CYBER.street, CYBER.street, { trunk: 'TRUNK', shrub: 'SHRUB', planter: 'PLANTER', lamps: STREET_DATA ? STREET_DATA.lamps : [], hide: ['TRUNK', 'CROWNSHAFT', 'FROND'] });
    const keep = keepOut(); kitBegin();
    for (const B of BUILDINGS) {
      if (B.n === 1 || !B.sol) continue; const [cx, cz] = legacyCentre(B);
      if (!everywhere && Math.hypot(B.cx - BENCH.legacy[0], B.cz - BENCH.legacy[1]) > BENCH.legacy[2]) continue;
      const tiers = solids.slice(B.sol[0], B.sol[1]).map(s => ({ x0: s.x0 - cx, x1: s.x1 - cx, z0: s.z0 - cz, z1: s.z1 - cz, h: s.h }));
      kit(B, tiers, { x: cx, z: cz, c: 1, s: 0 }, keep.map(p => [p[0] - cx, p[1] - cz, p[2] - cx, p[3] - cz, p[4], p[5]]));
    }
    kitEnd(CYBER.city); for (const r of CYBER.roots) neon(r);
  }
  function tower(root) {                                                                              // the Skydeck palms
    if (!on || !root) return;
    const group = segs => { const crowns = []; for (const s of segs) { const x = (s.min[0] + s.max[0]) / 2, z = (s.min[2] + s.max[2]) / 2; let c = crowns.find(c => Math.hypot(c.x - x, c.z - z) < 1.6); if (!c) crowns.push(c = { x, z, y: s.min[1], top: s.max[1] }); if (s.min[1] < c.y) { c.y = s.min[1]; c.x = x; c.z = z; } c.top = Math.max(c.top, s.max[1]); } return crowns.map(c => ({ x: c.x, y: c.y, z: c.z, h: c.top - c.y })); };
    plant(root, root, { trunk: 'TW_PALM', group, species: 'coconut', scale: 0.72, free: true, uplit: 1, hide: ['TW_PALM', 'TW_LEAF'] });
  }
  function geographic(root, data) {                                                                   // real Brickell streets at /?layout=geographic
    if (!on || geoDone) return; geoDone = true;
    plant(root, root, { trunk: 'TRUNK', shrub: 'SHRUB', planter: 'PLANTER', lamps: lampPools.lamps, hide: ['TRUNK', 'CROWNSHAFT', 'FROND'] });
    const keep = keepOut(), spawn = data.spawn; kitBegin();
    for (const q of data.placements) {
      const B = BUILDINGS.find(b => b.n === q.n), lot = ORIGINAL_ARCHITECTURE_LOTS.find(l => l.n === q.n), tiers = ORIGINAL_ARCHITECTURE_SHIELDS.get(q.n);
      if (!B || !lot || !tiers || !tiers.length || q.n === 1) continue;
      if (!everywhere && Math.hypot(q.x - spawn[0], q.z - spawn[1]) > BENCH.radius) continue;
      const cx = (lot.x0 + lot.x1) / 2, cz = (lot.z0 + lot.z1) / 2;
      kit(B, tiers, { x: q.x, z: q.z, c: Math.cos(q.yaw), s: Math.sin(q.yaw) }, keep.map(p => [p[0] - cx, p[1] - cz, p[2] - cx, p[3] - cz, p[4], p[5]]));
    }
    kitEnd(root); neon(root); for (const r of CYBER.roots) neon(r);
    streets(root, data);
  }
  /* ------------------------------------------------------------------ street trees, district by district
     Brickell gets formal rows of royal palms, Edgewater coconut palms off the bay, Downtown cabbage palms, Overtown and
     Little Havana broad shade trees with gaps where the city never replanted, and the port none. Positions come from
     the mapped roads (read only). Trees are built a 250 m cell at a time around the player and released behind them. */
  const STREET = { cells: new Map(), built: new Map(), ready: false, root: null, trees: 0 };
  const ROWS = {
    0: { step: [26, 36], gap: 0.35, uplit: 0.1, mix: [['sabal', 0.4], ['coconut', 0.3], ['royal', 0.3]] },
    1: { step: [15, 22], gap: 0.06, uplit: 0.6, mix: [['royal', 0.7], ['foxtail', 0.3]] },
    2: { step: [21, 30], gap: 0.25, uplit: 0.25, mix: [['sabal', 0.5], ['royal', 0.3], ['gumbo', 0.2]] },
    3: { step: [30, 40], gap: 0.5, uplit: 0, mix: [['gumbo', 0.6], ['sabal', 0.4]] },
    4: { step: [17, 25], gap: 0.12, uplit: 0.4, mix: [['coconut', 0.6], ['royal', 0.4]] },
    5: { step: [20, 27], gap: 0.3, uplit: 0.12, mix: [['gumbo', 0.5], ['coconut', 0.25], ['sabal', 0.25]] }
  };
  const TALL = { royal: [11, 15.5], coconut: [8, 11.5], sabal: [5, 7.5], foxtail: [7, 9.5], gumbo: [7, 10] };
  function streets(root, data) {
    if (!on || STREET.root || typeof DISTRICT === 'undefined') return; STREET.root = root;
    DISTRICT.ready.then(() => {
      const R = rng(4099);
      for (const r of data.roads || []) {
        if (!/^(primary|secondary|tertiary|residential|unclassified|trunk)$/.test(r.highway) || r.bridge || r.deck || r.tunnel || r.layer || !r.pts || r.pts.length < 2) continue;
        const main = r.highway !== 'residential' && r.highway !== 'unclassified', off = (r.width || 6.6) / 2 + 2.5; let total = 0; for (let i = 1; i < r.pts.length; i++) total += Math.hypot(r.pts[i][0] - r.pts[i - 1][0], r.pts[i][1] - r.pts[i - 1][1]);
        if (total < 26) continue; let walked = 0, next = 10 + R() * 6, k = R() < 0.5 ? 0 : 1, row = null;
        for (let i = 1; i < r.pts.length; i++) {
          const a = r.pts[i - 1], b = r.pts[i], l = Math.hypot(b[0] - a[0], b[1] - a[1]); if (l < 0.01) continue; const dx = (b[0] - a[0]) / l, dz = (b[1] - a[1]) / l;
          while (next < walked + l && next < total - 10) {
            const s = next - walked, side = k++ % 2 ? 1 : -1, x = a[0] + dx * s - dz * off * side, z = a[1] + dz * s + dx * off * side, spec = ROWS[DISTRICT.zone(x, z)];
            if (!spec) { next += 30; continue; }
            if (!row || row.spec !== spec) { let pick = R(), kind = spec.mix[0][0]; for (const [name, w] of spec.mix) { if (pick < w) { kind = name; break; } pick -= w; } row = { spec, kind }; }   // one species per street, as planted
            if (R() >= spec.gap) { const h = TALL[row.kind], key = Math.floor(x / 250) + ',' + Math.floor(z / 250); if (!STREET.cells.has(key)) STREET.cells.set(key, []); STREET.cells.get(key).push({ x, y: 0.06, z, h: h[0] + R() * (h[1] - h[0]), kind: row.kind, uplit: spec.uplit }); STREET.trees++; }
            next += spec.step[main ? 0 : 1] * (0.5 + R() * 0.1);
          }
          walked += l;
        }
      }
      STREET.ready = true;
    });
  }
  let streetTick = 0;
  function streetsFrame() {
    if (!STREET.ready || ++streetTick % 10) return; const cx = Math.floor(P.x / 250), cz = Math.floor(P.z / 250); let best = null, bd = 1e9;
    for (let x = cx - 2; x <= cx + 2; x++) for (let z = cz - 2; z <= cz + 2; z++) { const k = x + ',' + z; if (STREET.built.has(k) || !STREET.cells.has(k)) continue; const d = Math.hypot((x + 0.5) * 250 - P.x, (z + 0.5) * 250 - P.z); if (d < bd && d < 520) { bd = d; best = k; } }
    if (best) STREET.built.set(best, plant(null, STREET.root, { trees: STREET.cells.get(best), free: true, lamps: [] }));
    for (const [k, group] of STREET.built) {
      const [x, z] = k.split(',').map(Number); if (Math.hypot((x + 0.5) * 250 - P.x, (z + 0.5) * 250 - P.z) < 820) continue;
      group.traverse(m => { if (m.isMesh) m.geometry.dispose(); }); if (group.parent) group.parent.remove(group); STREET.built.delete(k); break;
    }
  }
  // Night air over the mapped city: a lit haze the far towers sink into, a sky that glows at the horizon and enough
  // bounce light to read the ground. The clock and weather code is untouched; this only restyles its clear-night result.
  let airSky = null;
  function air() {
    const want = on && !P.inside && typeof geographicWorldActive === 'function' && geographicWorldActive() && scene.fog && scene.fog.isFogExp2;
    if (airSky) airSky.visible = !!want; if (!want) return;
    if (!airSky) {                                                           // a dome, so the glow stays on the horizon whichever way you look
      const geo = new THREE.SphereGeometry(560, 32, 20), pos = geo.attributes.position, col = new Float32Array(pos.count * 3), c = new THREE.Color();
      const stops = [[-1, 0x2c2236], [-0.02, 0x2c2236], [0.03, 0x6a3f4c], [0.1, 0x47305a], [0.28, 0x1c1a40], [0.6, 0x0a0d24], [1, 0x03050c]];
      for (let i = 0; i < pos.count; i++) {
        const y = pos.getY(i) / 560; let k = 0; while (k < stops.length - 2 && stops[k + 1][0] < y) k++;
        const t = Math.min(1, Math.max(0, (y - stops[k][0]) / (stops[k + 1][0] - stops[k][0]))); c.setHex(stops[k][1]).lerp(new THREE.Color(stops[k + 1][1]), t); col[i * 3] = c.r; col[i * 3 + 1] = c.g; col[i * 3 + 2] = c.b;
      }
      geo.setAttribute('color', new THREE.BufferAttribute(col, 3));
      airSky = new THREE.Mesh(geo, new THREE.MeshBasicMaterial({ vertexColors: true, side: THREE.BackSide, fog: false, depthWrite: false })); airSky.renderOrder = -10; airSky.frustumCulled = false; scene.add(airSky);
    }
    streetsFrame(); airSky.position.copy(camera.position); scene.background = null; renderer.setClearColor(0x2c2236, 1);
    scene.fog.color.setHex(0x2c2236); scene.fog.density = 0.0036; hemi.intensity = Math.max(hemi.intensity, 1.55);
  }
  return { on, everywhere, legacy, tower, geographic, stats, SPECIES, pieces, air, STREET };
})();
