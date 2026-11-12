// Port of Miami police headquarters: the island built out as a police base.
// Source of the block inlined in index.html between PORTHQ:BEGIN and PORTHQ:END.
//   /?porthq=off   leaves the port as it was
// A command tower, precinct houses, mech works with assembly yards, warehouses, container yards, quay cranes,
// watchtowers and high-mast floodlights are placed on open port land only: clear of the mapped roads, the mapped
// building footprints and the shoreline (all read from geodata/portmiami/runtime.json, never edited). Every new
// building is solid: walls go through the mapped-building collider list and roofs through the mapped roof grid.
const PORTHQ = (function () {
  const on = new URLSearchParams(location.search).get('porthq') !== 'off';
  const TH = 25 * Math.PI / 180, UX = Math.cos(TH), UZ = Math.sin(TH), VX = -UZ, VZ = UX, CELL = 8;   // the island runs 25 degrees off east; everything is squared to it
  const S = { ready: false, error: null, placed: {}, towers: [], bays: [], cruisers: [], mechs: [], hq: null, flash: [], last: 0 };
  let seed = 60606; const rnd = () => { seed |= 0; seed = seed + 0x6D2B79F5 | 0; let t = Math.imul(seed ^ seed >>> 15, 1 | seed); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; };
  const inPoly = (x, z, ring) => { let inside = false; for (let i = 0, j = ring.length - 1; i < ring.length; j = i++) { const a = ring[i], b = ring[j]; if ((a[1] > z) !== (b[1] > z) && x < (b[0] - a[0]) * (z - a[1]) / (b[1] - a[1]) + a[0]) inside = !inside; } return inside; };

  // ---- geometry buffers, one set per 250 m cell so far-off parts of the island are culled -----------------------------
  const cells = new Map(), signBuf = { p: [], n: [], u: [], i: [] }, beamBuf = { p: [], c: [], i: [] };
  const cellOf = (x, z) => { const k = Math.floor(x / 250) + ',' + Math.floor(z / 250); let c = cells.get(k); if (!c) cells.set(k, c = { lit: { p: [], n: [], c: [], i: [] }, glow: { p: [], n: [], c: [], i: [] } }); return c; };
  const world = (P0, lx, lz) => [P0.x + UX * lx + VX * lz, P0.z + UZ * lx + VZ * lz];
  function quad(b, pts, n, col) {                                         // wound so the face looks along its normal
    const k = b.p.length / 3, a = pts[0], c = pts[1], d = pts[2], gx = (c[1] - a[1]) * (d[2] - a[2]) - (c[2] - a[2]) * (d[1] - a[1]), gy = (c[2] - a[2]) * (d[0] - a[0]) - (c[0] - a[0]) * (d[2] - a[2]), gz = (c[0] - a[0]) * (d[1] - a[1]) - (c[1] - a[1]) * (d[0] - a[0]), front = gx * n[0] + gy * n[1] + gz * n[2] >= 0;
    for (const q of pts) { b.p.push(q[0], q[1], q[2]); if (b.n) b.n.push(n[0], n[1], n[2]); b.c.push(col[0], col[1], col[2]); } if (front) b.i.push(k, k + 1, k + 2, k, k + 2, k + 3); else b.i.push(k, k + 2, k + 1, k, k + 3, k + 2);
  }
  // an extruded profile: pts are [z, y] in the building's frame, swept from x0 to x1 along its length
  function prism(P0, kind, x0, x1, pts, col, caps = true) {
    const b = cellOf(P0.x, P0.z)[kind], W = (lx, y, lz) => { const [x, z] = world(P0, lx, lz); return [x, y, z]; };
    for (let i = 0; i < pts.length; i++) {
      const a = pts[i], c = pts[(i + 1) % pts.length], dz = c[0] - a[0], dy = c[1] - a[1], l = Math.hypot(dz, dy) || 1, nz = -dy / l, ny = dz / l;   // outward for a profile listed low-side first, over the top
      quad(b, [W(x0, a[1], a[0]), W(x1, a[1], a[0]), W(x1, c[1], c[0]), W(x0, c[1], c[0])], [VX * nz, ny, VZ * nz], col);
    }
    if (caps) for (const [x, s] of [[x0, -1], [x1, 1]]) for (let i = 1; i < pts.length - 1; i++) quad(b, [W(x, pts[0][1], pts[0][0]), W(x, pts[i][1], pts[i][0]), W(x, pts[i + 1][1], pts[i + 1][0]), W(x, pts[i + 1][1], pts[i + 1][0])], [UX * s, 0, UZ * s], col);
  }
  const box = (P0, kind, lx, y0, lz, sx, sy, sz, col) => prism(P0, kind, lx - sx / 2, lx + sx / 2, [[lz - sz / 2, y0], [lz - sz / 2, y0 + sy], [lz + sz / 2, y0 + sy], [lz + sz / 2, y0]], col);
  function sign(P0, lx, y, lz, w, h, face, row) {                         // face: 1 the +z side, -1 the -z side, 2 the +x end, -2 the -x end
    const k = signBuf.p.length / 3, v0 = 1 - (row + 1) / 6, v1 = 1 - row / 6, long = Math.abs(face) === 1, s = Math.sign(face);
    const a = long ? [lx - s * w / 2, lz] : [lx, lz + s * w / 2], c = long ? [lx + s * w / 2, lz] : [lx, lz - s * w / 2], n = long ? [VX * s, 0, VZ * s] : [UX * s, 0, UZ * s];
    for (const [q, yy, u, v] of [[a, y, 0, v0], [c, y, 1, v0], [c, y + h, 1, v1], [a, y + h, 0, v1]]) { const [x, z] = world(P0, q[0], q[1]); signBuf.p.push(x + n[0] * 0.12, yy, z + n[2] * 0.12); signBuf.n.push(n[0], 0, n[2]); signBuf.u.push(u, v); }
    signBuf.i.push(k, k + 1, k + 2, k, k + 2, k + 3);
  }
  function beam(x, y, z, dx, dz, len, r, col) {                           // a light shaft: two crossed blades, additive
    const k = beamBuf.p.length / 3, tx = x + dx * len * 0.35, tz = z + dz * len * 0.35, ty = y + len;
    for (const [ox, oz] of [[r, 0], [0, r]]) { const m = beamBuf.p.length / 3; beamBuf.p.push(x - ox, y, z - oz, x + ox, y, z + oz, tx + ox * 5, ty, tz + oz * 5, tx - ox * 5, ty, tz - oz * 5); for (let i = 0; i < 4; i++) beamBuf.c.push(col[0] * (i < 2 ? 1 : 0), col[1] * (i < 2 ? 1 : 0), col[2] * (i < 2 ? 1 : 0)); beamBuf.i.push(m, m + 1, m + 2, m, m + 2, m + 3); }
    void k;
  }

  // ---- colliders: walls into the mapped-building list (so the existing activation handles them), roofs into the roof grid
  const wallCells = new Map();
  function solid(P0, lx, lz, sx, sz, h) {
    const corners = [[lx - sx / 2, lz - sz / 2], [lx + sx / 2, lz - sz / 2], [lx + sx / 2, lz + sz / 2], [lx - sx / 2, lz + sz / 2]].map(q => world(P0, q[0], q[1])), ring = corners.concat([corners[0]]);
    for (let i = 0; i < 4; i++) {
      const a = ring[i], b = ring[i + 1], l = Math.hypot(b[0] - a[0], b[1] - a[1]), n = Math.max(1, Math.ceil(l / 1.4));
      for (let k = 0; k < n; k++) {
        const x0 = a[0] + (b[0] - a[0]) * k / n, z0 = a[1] + (b[1] - a[1]) * k / n, x1 = a[0] + (b[0] - a[0]) * (k + 1) / n, z1 = a[1] + (b[1] - a[1]) * (k + 1) / n;
        const key = Math.floor((x0 + x1) / 500) + '_' + Math.floor((z0 + z1) / 500) + '.0.json'; if (!wallCells.has(key)) wallCells.set(key, []);
        wallCells.get(key).push({ x0: Math.min(x0, x1) - 0.08, x1: Math.max(x0, x1) + 0.08, z0: Math.min(z0, z1) - 0.08, z1: Math.max(z0, z1) + 0.08, h, mappedBuilding: true, portHQ: true });
      }
    }
    mappedRoofAdd({ id: 'porthq:' + Math.round(corners[0][0]) + ':' + Math.round(corners[0][1]) + ':' + h, height: h - 0.07, footprint: { coordinates: [ring] } });
  }

  // ---- the buildings ----------------------------------------------------------------------------------------------------
  const STEEL = [0.3, 0.33, 0.38], NAVY = [0.1, 0.14, 0.24], PANEL = [0.44, 0.46, 0.5], PALE = [0.62, 0.63, 0.65], DARK = [0.06, 0.07, 0.09], ROOF = [0.13, 0.13, 0.14], BLUE = [0.15, 0.7, 2.6], WHITE = [1.3, 1.5, 1.8], RED = [2.6, 0.15, 0.12], AMBER = [2.2, 0.95, 0.2];
  function ribbon(P0, y0, y1, sx, sz, step, col) { for (let y = y0 + 2; y < y1 - 1; y += step) { box(P0, 'glow', 0, y, 0, sx + 0.1, 0.8, sz * (0.55 + rnd() * 0.4), col); box(P0, 'glow', 0, y, 0, sx * (0.5 + rnd() * 0.45), 0.8, sz + 0.1, col); } }
  function headquarters(P0) {
    box(P0, 'lit', 0, 0, 0, 64, 10, 64, NAVY); solid(P0, 0, 0, 64, 64, 10.07);
    box(P0, 'lit', 0, 10, 0, 46, 40, 46, STEEL); solid(P0, 0, 0, 46, 46, 50.07); ribbon(P0, 10, 50, 46, 46, 4, [0.35, 0.5, 0.8]);
    box(P0, 'lit', 0, 50, 0, 32, 40, 32, NAVY); solid(P0, 0, 0, 32, 32, 90.07); ribbon(P0, 50, 90, 32, 32, 4, [0.3, 0.48, 0.85]);
    box(P0, 'lit', 0, 90, 0, 20, 14, 20, STEEL); solid(P0, 0, 0, 20, 20, 104.07);
    for (const [y, s] of [[10, 64.4], [50, 46.4], [90, 32.4], [104, 20.4]]) box(P0, 'glow', 0, y - 0.5, 0, s, 0.7, s, BLUE);                       // blue light on every setback
    for (const [sx, sz] of [[1, 1], [1, -1], [-1, 1], [-1, -1]]) { box(P0, 'glow', sx * 23.1, 10, sz * 23.1, 0.5, 40, 0.5, BLUE); box(P0, 'glow', sx * 16.1, 50, sz * 16.1, 0.4, 40, 0.4, WHITE); }
    for (const f of [1, -1, 2, -2]) { sign(P0, Math.abs(f) === 1 ? 0 : Math.sign(f) * 23, 38, Math.abs(f) === 1 ? Math.sign(f) * 23 : 0, 42, 8.2, f, 0); sign(P0, Math.abs(f) === 1 ? 0 : Math.sign(f) * 32, 3.2, Math.abs(f) === 1 ? Math.sign(f) * 32 : 0, 50, 5, f, 4); }
    box(P0, 'lit', 0, 104, 0, 0.7, 34, 0.7, DARK); box(P0, 'glow', 0, 138, 0, 1.6, 1.6, 1.6, RED);                                                      // mast and beacon
    box(P0, 'glow', 0, 104.1, 0, 12, 0.12, 1.4, WHITE); box(P0, 'glow', -5.3, 104.1, 0, 1.4, 0.12, 9, WHITE); box(P0, 'glow', 5.3, 104.1, 0, 1.4, 0.12, 9, WHITE);   // the H of the helipad
    const [x, z] = world(P0, 0, 0); for (const [dx, dz] of [[1, 0.3], [-1, 0.3], [0.3, 1], [0.3, -1]]) beam(x + dx * 14, 90, z + dz * 14, dx, dz, 330, 1.2, [0.1, 0.3, 0.95]);
    S.hq = { x, z }; for (let k = 0; k < 14; k++) S.cruisers.push([...world(P0, -30 + (k % 7) * 9, (k < 7 ? 1 : -1) * 38), -TH + (k < 7 ? Math.PI : 0)]);
  }
  function precinct(P0) {
    const h = 15 + Math.floor(rnd() * 4) * 4;
    box(P0, 'lit', 0, 0, 0, 46, h, 28, rnd() < 0.5 ? STEEL : PANEL); solid(P0, 0, 0, 46, 28, h + 0.07); ribbon(P0, 3, h, 46, 28, 4, [0.4, 0.5, 0.7]);
    box(P0, 'lit', 0, h, 0, 46.2, 0.3, 28.2, ROOF); box(P0, 'glow', 0, h - 0.6, 0, 46.3, 0.6, 28.3, BLUE); box(P0, 'lit', 0, 0, 16.5, 16, 4.6, 5, NAVY); box(P0, 'glow', 0, 4.4, 16.5, 16.2, 0.25, 5.2, WHITE);    // entrance canopy
    sign(P0, 0, h - 6.2, 14, 22, 4.6, 1, 1); sign(P0, 0, h - 6.2, -14, 22, 4.6, -1, 1);
    const [x, z] = world(P0, 0, 0); S.flash.push([x, h + 0.9, z]); box(P0, 'lit', 0, h, 0, 2.4, 0.5, 0.9, DARK);
    for (let k = 0; k < 4; k++) S.cruisers.push([...world(P0, -12 + k * 8, 24), -TH + Math.PI]);
  }
  function mechWorks(P0) {
    const L = 100, D = 54, H = 21;
    box(P0, 'lit', 0, 0, -16, L, H, D, PANEL); solid(P0, 0, -16, L, D, H + 6);
    for (let k = 0; k < 8; k++) prism(P0, 'lit', -L / 2, L / 2, [[-43 + k * 6.75, H], [-43 + k * 6.75, H + 6], [-43 + (k + 1) * 6.75, H]], ROOF);   // sawtooth north-light roof
    for (let k = 0; k < 8; k++) box(P0, 'glow', 0, H + 0.6, -42.9 + k * 6.75, L - 2, 4.6, 0.12, [0.55, 0.75, 1.0]);                                              // the glazing of each tooth, lit from inside
    for (const dx of [-34, 0, 34]) { box(P0, 'lit', dx, 0, 11.2, 20, 17, 0.6, DARK); box(P0, 'glow', dx, 0.3, 11.5, 16, 14.5, 0.2, [1.5, 0.7, 0.2]); box(P0, 'lit', dx, 9, 11.7, 16.4, 0.5, 0.3, DARK); box(P0, 'lit', dx - 4, 0.3, 11.7, 0.5, 14.5, 0.3, DARK); box(P0, 'lit', dx + 4, 0.3, 11.7, 0.5, 14.5, 0.3, DARK); }   // three mech-height doors, furnace light behind the bars
    box(P0, 'glow', 0, H - 0.5, -16, L + 0.3, 0.5, D + 0.3, AMBER); sign(P0, 0, 17.4, 11.3, 40, 3.2, 1, 2);
    for (const dx of [-42, -30]) { box(P0, 'lit', dx, 0, -48, 4.5, 44, 4.5, DARK); solid(P0, dx, -48, 4.5, 4.5, 44); box(P0, 'glow', dx, 43, -48, 4.8, 0.5, 4.8, RED); box(P0, 'glow', dx, 30, -48, 4.7, 0.4, 4.7, RED); }   // stacks
    for (const dx of [-36, -12, 12, 36]) {                                                                                                                    // assembly gantries in the yard, a mech standing in each
      box(P0, 'lit', dx - 7, 0, 30, 0.8, 15, 0.8, STEEL); box(P0, 'lit', dx + 7, 0, 30, 0.8, 15, 0.8, STEEL); box(P0, 'lit', dx, 14.4, 30, 15, 1.1, 1.3, AMBER.map(c => c * 0.16)); box(P0, 'glow', dx, 14.1, 30, 13, 0.2, 0.3, WHITE);
      box(P0, 'lit', dx, 0, 30, 9, 0.35, 9, DARK); box(P0, 'glow', dx, 0.36, 30, 9.3, 0.06, 0.3, AMBER); box(P0, 'glow', dx, 0.36, 30, 0.3, 0.06, 9.3, AMBER);
      S.bays.push([...world(P0, dx, 30), -TH]);
    }
  }
  function warehouse(P0, n) {
    const L = 62, D = 30, H = 10, wall = n % 3 ? PANEL : PALE;
    box(P0, 'lit', 0, 0, 0, L, H, D, wall); solid(P0, 0, 0, L, D, H + 3);
    prism(P0, 'lit', -L / 2 - 0.6, L / 2 + 0.6, [[-D / 2 - 0.6, H], [0, H + 3], [D / 2 + 0.6, H]], ROOF);                                                    // shallow gable
    box(P0, 'lit', 0, H - 1.6, 0, L + 0.2, 1.1, D + 0.2, [0.06, 0.2, 0.5]);                                                                                      // police-blue band
    for (let k = 0; k < 5; k++) { box(P0, 'lit', -24 + k * 12, 0, D / 2 + 0.1, 8, 6.4, 0.25, k === n % 5 ? DARK : [0.42, 0.44, 0.46]); box(P0, 'glow', -24 + k * 12, 7.1, D / 2 + 0.25, 1.1, 0.3, 0.3, WHITE); }   // dock doors, a lamp over each
    sign(P0, 0, H - 4.9, D / 2 + 0.1, 20, 2.6, 1, 3);
  }
  function crane(P0) {                                                    // a ship-to-shore gantry
    for (const [dx, dz] of [[-10, -9], [10, -9], [-10, 9], [10, 9]]) box(P0, 'lit', dx, 0, dz, 1.6, 46, 1.6, [0.1, 0.3, 0.62]);
    box(P0, 'lit', 0, 44, 0, 23, 3, 21, [0.1, 0.3, 0.62]); box(P0, 'lit', 0, 47, 18, 3, 3, 96, [0.12, 0.34, 0.7]); box(P0, 'lit', 0, 47, 0, 2, 26, 2, [0.1, 0.3, 0.62]); box(P0, 'lit', 0, 38, 30, 4, 5, 6, PALE);
    box(P0, 'glow', 0, 73, 0, 1.2, 1.2, 1.2, RED); box(P0, 'glow', 0, 50.2, 64, 1, 1, 1, RED); box(P0, 'glow', 0, 46.6, 18, 0.5, 0.3, 90, WHITE);
    solid(P0, -10, 0, 2.2, 20, 46); solid(P0, 10, 0, 2.2, 20, 46);
  }
  function watchtower(P0) {
    for (const [dx, dz] of [[-2, -2], [2, -2], [-2, 2], [2, 2]]) box(P0, 'lit', dx, 0, dz, 0.4, 15, 0.4, STEEL);
    box(P0, 'lit', 0, 15, 0, 6, 3.4, 6, NAVY); box(P0, 'glow', 0, 16.3, 0, 6.1, 1, 6.1, [0.5, 0.8, 1.3]); box(P0, 'lit', 0, 18.4, 0, 7, 0.4, 7, DARK); box(P0, 'glow', 0, 18.8, 0, 0.5, 0.5, 0.5, RED);
    const [x, z] = world(P0, 0, 0); S.towers.push([x, z, rnd() * 6.28]); solid(P0, 0, 0, 4.4, 4.4, 18.8);
  }
  function mast(P0) { box(P0, 'lit', 0, 0, 0, 0.7, 34, 0.7, DARK); box(P0, 'lit', 0, 33.4, 0, 6, 0.5, 6, DARK); box(P0, 'glow', 0, 33.1, 0, 5.2, 0.3, 5.2, [1.8, 2.2, 2.6]); const [x, z] = world(P0, 0, 0); S.masts.push([x, z]); }

  // ---- finding open ground --------------------------------------------------------------------------------------------
  function layout(data) {
    const land = data.land.coordinates[0], lots = data.buildingPlacements.map(b => b.footprint.coordinates[0]);
    let a0 = 1e9, a1 = -1e9, b0 = 1e9, b1 = -1e9; for (const p of land) { const a = p[0] * UX + p[1] * UZ, b = p[0] * VX + p[1] * VZ; a0 = Math.min(a0, a); a1 = Math.max(a1, a); b0 = Math.min(b0, b); b1 = Math.max(b1, b); }
    const nx = Math.ceil((a1 - a0) / CELL), nz = Math.ceil((b1 - b0) / CELL), free = new Uint8Array(nx * nz), edge = new Uint8Array(nx * nz), at = (i, j) => [UX * (a0 + (i + 0.5) * CELL) + VX * (b0 + (j + 0.5) * CELL), UZ * (a0 + (i + 0.5) * CELL) + VZ * (b0 + (j + 0.5) * CELL)];
    const lotBox = lots.map(r => { let x0 = 1e9, x1 = -1e9, z0 = 1e9, z1 = -1e9; for (const p of r) { x0 = Math.min(x0, p[0]); x1 = Math.max(x1, p[0]); z0 = Math.min(z0, p[1]); z1 = Math.max(z1, p[1]); } return [x0 - 12, x1 + 12, z0 - 12, z1 + 12]; });
    for (let i = 0; i < nx; i++) for (let j = 0; j < nz; j++) {
      const [x, z] = at(i, j); if (!inPoly(x, z, land)) continue; let shore = false; for (const [dx, dz] of [[16, 0], [-16, 0], [0, 16], [0, -16]]) if (!inPoly(x + dx, z + dz, land)) shore = true;
      let hit = false; for (let k = 0; k < lots.length && !hit; k++) { const q = lotBox[k]; if (x < q[0] || x > q[1] || z < q[2] || z > q[3]) continue; for (const [dx, dz] of [[0, 0], [9, 0], [-9, 0], [0, 9], [0, -9]]) if (inPoly(x + dx, z + dz, lots[k])) { hit = true; break; } }
      if (hit) continue; if (shore) edge[i + j * nx] = 1; else free[i + j * nx] = 1;
    }
    for (const r of data.roads) {                                          // keep every mapped road, service lane and footway clear
      const hw = r.tags && r.tags.highway, half = (r.width || 6) / 2 + (hw === 'footway' ? 2.5 : 7);
      for (let k = 1; k < r.points.length; k++) {
        const p = r.points[k - 1], q = r.points[k], l = Math.hypot(q[0] - p[0], q[1] - p[1]), n = Math.max(1, Math.ceil(l / 4));
        for (let s = 0; s <= n; s++) { const x = p[0] + (q[0] - p[0]) * s / n, z = p[1] + (q[1] - p[1]) * s / n, ci = (x * UX + z * UZ - a0) / CELL, cj = (x * VX + z * VZ - b0) / CELL, rr = Math.ceil(half / CELL);
          for (let i = Math.floor(ci) - rr; i <= Math.floor(ci) + rr; i++) for (let j = Math.floor(cj) - rr; j <= Math.floor(cj) + rr; j++) if (i >= 0 && j >= 0 && i < nx && j < nz && Math.hypot((i + 0.5 - ci) * CELL, (j + 0.5 - cj) * CELL) < half + CELL * 0.6) { free[i + j * nx] = 0; edge[i + j * nx] = 0; } }
      }
    }
    const fits = (i, j, w, d) => { if (i < 1 || j < 1 || i + w >= nx || j + d >= nz) return false; for (let x = i - 1; x <= i + w; x++) for (let z = j - 1; z <= j + d; z++) if (!free[x + z * nx]) return false; return true; };
    const take = (i, j, w, d) => { for (let x = i - 1; x <= i + w; x++) for (let z = j - 1; z <= j + d; z++) free[x + z * nx] = 0; };
    function place(name, len, dep, count, build, near) {                  // len along the island, dep across it, in metres
      const w = Math.ceil(len / CELL), d = Math.ceil(dep / CELL), spots = [];
      for (let i = 1; i < nx - w; i++) for (let j = 1; j < nz - d; j++) if (fits(i, j, w, d)) { const [x, z] = at(i + w / 2 - 0.5, j + d / 2 - 0.5); spots.push([i, j, x, z, near ? Math.hypot(x - near[0], z - near[1]) : rnd()]); }
      spots.sort((p, q) => p[4] - q[4]); let made = 0;
      for (const [i, j, x, z] of spots) { if (made >= count) break; if (!fits(i, j, w, d)) continue; take(i, j, w, d); build({ x, z }, made); made++; }
      S.placed[name] = made;
    }
    const centre = data.spawn;
    place('headquarters', 70, 84, 1, headquarters, centre);
    place('mechWorks', 104, 96, 7, mechWorks);
    place('precincts', 50, 48, 10, precinct);
    place('warehouses', 66, 40, 34, warehouse);
    S.yards = []; place('containerYards', 56, 32, 60, (P0) => S.yards.push(P0));
    place('watchtowers', 8, 8, 16, watchtower);
    S.masts = []; place('floodlights', 8, 8, 60, mast);
    // quay cranes on the shoreline strip, spaced out
    const quay = []; for (let i = 2; i < nx - 2; i += 3) for (let j = 2; j < nz - 2; j++) if (edge[i + j * nx]) { const [x, z] = at(i, j); if (!inPoly(x + VX * 34, z + VZ * 34, land) && inPoly(x - VX * 30, z - VZ * 30, land) && !quay.some(q => Math.hypot(q[0] - x, q[1] - z) < 90)) quay.push([x, z]); }
    quay.slice(0, 14).forEach(q => crane({ x: q[0], z: q[1] })); S.placed.cranes = Math.min(14, quay.length);
    // the gate over the port's main road, where it first reaches the island
    const main = data.roads.filter(r => r.tags && /Port Boulevard/i.test(r.tags.name || '') && r.points.length > 1).map(r => r.points).flat().filter(p => inPoly(p[0], p[1], land)).sort((p, q) => p[0] - q[0])[4];
    if (main) { const G = { x: main[0], z: main[1] }; box(G, 'lit', 0, 0, -13, 2, 12, 2, NAVY); box(G, 'lit', 0, 0, 13, 2, 12, 2, NAVY); box(G, 'lit', 0, 10, 0, 2.4, 3.6, 28, NAVY); box(G, 'glow', 0, 9.7, 0, 2.6, 0.3, 28.2, BLUE); sign(G, 1.25, 10.3, 0, 26, 3, 2, 5); sign(G, -1.25, 10.3, 0, 26, 3, -2, 5); S.placed.gate = 1; }
  }

  // ---- meshes -------------------------------------------------------------------------------------------------------------
  function mesh(b, material, name) {
    if (!b.i.length) return null; const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute(b.p, 3)); if (b.n) g.setAttribute('normal', new THREE.Float32BufferAttribute(b.n, 3));
    if (b.c) g.setAttribute('color', new THREE.Float32BufferAttribute(b.c, 3)); if (b.u) g.setAttribute('uv', new THREE.Float32BufferAttribute(b.u, 2)); g.setIndex(b.i); g.computeBoundingSphere();
    const m = new THREE.Mesh(g, material); m.name = name; m.matrixAutoUpdate = false; S.group.add(m); return m;
  }
  function signTexture() {
    return textCanvas(2048, 1536, (x, w, h) => {
      x.fillStyle = '#03060c'; x.fillRect(0, 0, w, h); const rows = [['MIAMI POLICE', '#7fd0ff', 220], ['POLICE', '#ffffff', 215], ['MECH WORKS', '#ffb347', 200], ['PD LOGISTICS', '#9fd8ff', 190], ['POLICE HEADQUARTERS', '#ffffff', 150], ['POLICE HQ  ·  PORT OF MIAMI  ·  RESTRICTED', '#7fd0ff', 96]];
      rows.forEach(([text, col, size], r) => { const y = r * 256; x.fillStyle = r === 1 ? '#0a2a66' : '#050a14'; x.fillRect(0, y + 8, w, 240); x.strokeStyle = col; x.lineWidth = 8; x.strokeRect(14, y + 18, w - 28, 220); x.fillStyle = col; x.font = '900 ' + size + 'px "Arial Black", Arial, sans-serif'; x.textAlign = 'center'; x.textBaseline = 'middle'; x.fillText(text, w / 2, y + 132, w - 90); });
    });
  }
  function build() {
    S.group = new THREE.Group(); S.group.name = 'PortPoliceHQ'; BRICKELL_GEOGRAPHY.root.add(S.group);
    const lit = new THREE.MeshLambertMaterial({ vertexColors: true }), glow = new THREE.MeshBasicMaterial({ vertexColors: true });
    for (const [k, c] of cells) { mesh(c.lit, lit, 'Port HQ structures ' + k); mesh(c.glow, glow, 'Port HQ lights ' + k); }
    const tex = signTexture(); tex.anisotropy = 8; const sm = mesh(signBuf, new THREE.MeshBasicMaterial({ map: tex, color: new THREE.Color(1.5, 1.5, 1.5) }), 'Port HQ signs'); if (sm) sm.frustumCulled = false;
    const bm = mesh(beamBuf, new THREE.MeshBasicMaterial({ vertexColors: true, transparent: true, blending: THREE.AdditiveBlending, depthWrite: false, side: THREE.DoubleSide, fog: false, opacity: 0.55 }), 'Port HQ sky beams'); if (bm) { bm.frustumCulled = false; bm.renderOrder = 4; }
    // floodlit ground under every mast, and a sweeping searchlight on every watchtower
    const pool = textCanvas(64, 64, x => { const g = x.createRadialGradient(32, 32, 0, 32, 32, 32); g.addColorStop(0, 'rgba(255,255,255,0.75)'); g.addColorStop(0.5, 'rgba(255,255,255,0.3)'); g.addColorStop(1, 'rgba(0,0,0,0)'); x.fillStyle = g; x.fillRect(0, 0, 64, 64); });
    const pm = new THREE.MeshBasicMaterial({ map: pool, color: new THREE.Color(0.7, 0.9, 1.1), transparent: true, opacity: 0.85, depthWrite: false, blending: THREE.AdditiveBlending, polygonOffset: true, polygonOffsetFactor: -2, polygonOffsetUnits: -2 });
    const pools = new THREE.InstancedMesh(new THREE.PlaneGeometry(1, 1).rotateX(-Math.PI / 2), pm, S.masts.length), M = new THREE.Matrix4();
    S.masts.forEach((p, i) => { M.makeScale(130, 1, 130); M.setPosition(p[0], 0.3, p[1]); pools.setMatrixAt(i, M); }); pools.frustumCulled = false; pools.renderOrder = 2; S.group.add(pools);
    const cone = new THREE.ConeGeometry(7, 60, 14, 1, true); cone.translate(0, -30, 0); cone.rotateX(-1.15);
    const cm = new THREE.MeshBasicMaterial({ color: new THREE.Color(0.25, 0.4, 0.7), transparent: true, opacity: 0.16, depthWrite: false, blending: THREE.AdditiveBlending, side: THREE.DoubleSide });
    S.lights = S.towers.map(t => { const m = new THREE.Mesh(cone, cm); m.position.set(t[0], 17, t[1]); m.rotation.y = t[2]; m.renderOrder = 4; S.group.add(m); return m; });
    // containers: police blue, white and grey, stacked up to four high
    const slots = []; for (const P0 of S.yards) for (let r = 0; r < 4; r++) for (let c = 0; c < 4; c++) { const high = 1 + Math.floor(rnd() * 4); if (rnd() < 0.12) continue; for (let y = 0; y < high; y++) slots.push([...world(P0, -19.5 + c * 13, -10.5 + r * 7), y * 2.62]); }
    const cg = new THREE.BoxGeometry(12.2, 2.6, 2.45); cg.translate(0, 1.3, 0); const cont = new THREE.InstancedMesh(cg, new THREE.MeshLambertMaterial({ color: 0xffffff }), slots.length), E = new THREE.Euler(0, -TH, 0), Q = new THREE.Quaternion().setFromEuler(E), V = new THREE.Vector3(), One = new THREE.Vector3(1, 1, 1), C = new THREE.Color();
    const liveries = [0x0b2f73, 0x0b2f73, 0x123f8f, 0xc9cdd2, 0x6f757c, 0x0a1830, 0x8a1f1f];
    slots.forEach((s, i) => { V.set(s[0], s[2], s[1]); M.compose(V, Q, One); cont.setMatrixAt(i, M); cont.setColorAt(i, C.setHex(liveries[Math.floor(rnd() * liveries.length)]).multiplyScalar(0.8 + rnd() * 0.4)); });
    cont.frustumCulled = false; S.group.add(cont); S.placed.containers = slots.length;
    for (const P0 of S.yards) solid(P0, 0, 0, 52, 28, 2.62);                                                                                                    // you can climb the stacks, not walk through them
    // roof light bars on the precincts: red and blue, alternating
    S.barA = new THREE.MeshBasicMaterial({ color: new THREE.Color(2.6, 0.1, 0.1) }); S.barB = new THREE.MeshBasicMaterial({ color: new THREE.Color(0.1, 0.4, 2.8) });
    const bg = new THREE.BoxGeometry(1, 0.35, 0.6); for (const f of S.flash) for (const [s, mat] of [[-0.6, S.barA], [0.6, S.barB]]) { const m = new THREE.Mesh(bg, mat); m.position.set(f[0] + UX * s, f[1], f[2] + UZ * s); m.rotation.y = -TH; S.group.add(m); }
    for (const [key, boxes] of wallCells) MAPPED_CITY.colliders.set(key, boxes); MAPPED_CITY.cell = null;
  }
  function cruisers() {                                                   // parked police hover cruisers, white over blue, from the game's own car kit
    const tpl = CAR_KIT.gltf.scene.getObjectByName('av_body'); if (!tpl) return; tpl.updateMatrixWorld(true); const inv = new THREE.Matrix4().copy(tpl.parent ? tpl.parent.matrixWorld : new THREE.Matrix4()).invert(), K = carKitMaterials();
    const paint = new THREE.MeshPhysicalMaterial({ color: 0xe9eef5, metalness: 0.5, roughness: 0.3, clearcoat: 1, envMap: K.glass.envMap, envMapIntensity: 1.1 }); CAR_KIT.envMats.push(paint);
    const M = new THREE.Matrix4(), M2 = new THREE.Matrix4(), V = new THREE.Vector3(), Q = new THREE.Quaternion(), E = new THREE.Euler(), One = new THREE.Vector3(1, 1, 1), n = S.cruisers.length;
    tpl.traverse(o => {
      if (!o.isMesh) return; const name = o.material.name, mat = name === 'CAR_PAINT' ? paint : name === 'AV_THRUST' ? S.barB : K[CAR_MAP[name]] || K.trim, im = new THREE.InstancedMesh(o.geometry, mat, n), local = new THREE.Matrix4().multiplyMatrices(inv, o.matrixWorld);
      S.cruisers.forEach((c, i) => { E.set(0, c[2], 0); Q.setFromEuler(E); V.set(c[0], 0.5, c[1]); M2.compose(V, Q, One); M.multiplyMatrices(M2, local); im.setMatrixAt(i, M); }); im.frustumCulled = false; S.group.add(im);
    });
    S.placed.cruisers = n;
  }
  function mechs() {                                                      // the real police mech model, standing in the nearest assembly bays
    if (S.mechAsked) return; S.mechAsked = true;
    loadPoliceMechAsset().then(asset => {
      for (let k = 0; k < 6; k++) { const model = asset.scene.clone(true); model.updateMatrixWorld(true); const b = new THREE.Box3().setFromObject(model), h = b.max.y - b.min.y, holder = new THREE.Group(), s = 10 / h; holder.scale.setScalar(s); model.position.set(-(b.min.x + b.max.x) / 2, -b.min.y, -(b.min.z + b.max.z) / 2); holder.add(model); holder.visible = false; S.group.add(holder); S.mechs.push(holder); }
    }).catch(error => console.warn('[port hq] mech model ' + error.message));
  }
  function start() {
    if (!on || S.started) return; S.started = true;
    fetch('geodata/portmiami/runtime.json').then(r => { if (!r.ok) throw Error('port data unavailable'); return r.json(); }).then(data => { layout(data); build(); S.ready = true; }).catch(error => { S.error = String(error && error.stack || error); console.warn('[port hq] ' + S.error); });
  }
  let tick = 0;
  function frame() {
    if (!S.ready) return; const active = typeof geographicWorldActive === 'function' && geographicWorldActive(); S.group.visible = active; if (!active) return;
    const t = performance.now() / 1000; if (S.hq && Math.hypot(P.x - S.hq.x, P.z - S.hq.z) > 2600) return;
    for (let i = 0; i < S.lights.length; i++) S.lights[i].rotation.y = S.towers[i][2] + t * 0.35 * (i % 2 ? 1 : -1);
    const a = Math.floor(t * 2.5) % 2; S.barA.color.setRGB(a ? 2.6 : 0.2, 0.1, 0.1); S.barB.color.setRGB(0.1, a ? 0.15 : 0.4, a ? 0.4 : 2.8);
    if (!S.cruisersBuilt && CAR_KIT.gltf && S.cruisers.length) { S.cruisersBuilt = true; try { cruisers(); } catch (error) { console.warn('[port hq] cruisers ' + error.message); } }
    if (++tick % 90 === 0 && S.bays.length) {
      const near = S.bays.map(b => [Math.hypot(b[0] - P.x, b[1] - P.z), b]).sort((p, q) => p[0] - q[0]); if (near[0][0] < 700) mechs();
      S.mechs.forEach((m, i) => { const b = near[i]; m.visible = !!b && b[0] < 700; if (m.visible) { m.position.set(b[1][0], 0.35, b[1][1]); m.rotation.y = b[1][2]; } });
    }
  }
  const stats = () => ({ on, ready: S.ready, error: S.error, placed: S.placed, hq: S.hq, mechs: S.mechs.filter(m => m.visible).length });
  return { on, start, frame, stats, S };
})();
