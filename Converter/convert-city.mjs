// Converts the Three.js game's Miami geography into Unity-ready data.
//   node Converter/convert-city.mjs <three.js repo> <unity project>
// Reads (never writes) the original repo: geodata/brickell/chunks/*.json, geodata/density/*.json,
// geodata/brickell/runtime.json, geodata/portmiami/runtime.json, config/playtest-territories.json.
// Writes Assets/StreamingAssets/City/cells/<x>_<z>.bin (pre-triangulated meshes per 250 m cell)
// and Assets/StreamingAssets/City/world.json (roads, paths, junctions, districts, spawn, landmarks).
//
// Coordinates: the Three.js world is right-handed (x east, y up, z south). Unity is left-handed, so every
// point maps to Unity as (x, y, -z). Scale stays 1 unit = 1 metre; nothing is moved or re-laid-out.
import fs from 'fs';
import path from 'path';
import { createRequire } from 'module';
const require = createRequire(import.meta.url);
const earcut = require(process.env.EARCUT || 'earcut');

const SRC = path.resolve(process.argv[2] || '../scallywag-nights');
const DST = path.resolve(process.argv[3] || '.');
const OUT = path.join(DST, 'Assets/StreamingAssets/City');
fs.mkdirSync(path.join(OUT, 'cells'), { recursive: true });
const J = p => JSON.parse(fs.readFileSync(path.join(SRC, p), 'utf8'));

const runtime = J('geodata/brickell/runtime.json');
const port = J('geodata/portmiami/runtime.json');
const territories = J('config/playtest-territories.json');
const html = fs.readFileSync(path.join(SRC, 'index.html'), 'utf8');
const td = JSON.parse(html.slice(html.indexOf('>', html.search(/<script[^>]*id=.tower-data./)) + 1, html.indexOf('</script>', html.search(/<script[^>]*id=.tower-data./))));
// Walk-in businesses (the original's geodata/walkin-stores): one per building, with its street front.
const storeList = [];
for (const f of ['pilot', 'rollout', 'businesses']) { const pth = path.join(SRC, 'geodata/walkin-stores', f + '.json'); if (fs.existsSync(pth)) storeList.push(...JSON.parse(fs.readFileSync(pth, 'utf8')).stores); }
const storeByBuilding = new Map(); for (const st of storeList) if (!storeByBuilding.has(st.buildingId)) storeByBuilding.set(st.buildingId, st);
const storeCatalog = fs.existsSync(path.join(SRC, 'geodata/walkin-stores/catalog.json')) ? JSON.parse(fs.readFileSync(path.join(SRC, 'geodata/walkin-stores/catalog.json'), 'utf8')).categories : [];
const levels = runtime.waterLevels || { bay: -0.08, river: -0.35 };

// ---- districts (same rules as DISTRICT in tools/geo-traffic.js) ----
const ZONE = { scallywags: 1, 'the-dogs': 2, 'ot-boys': 3, 'the-dragons': 4, 'ocho-kings': 5, police: 6 };
const NAMES = ['Miami', 'Brickell', 'Downtown', 'Overtown', 'Edgewater', 'Little Havana', 'Port of Miami'];
const shapes = territories.territories.filter(t => ZONE[t.id]).map(t => ({ id: t.id, zone: ZONE[t.id], ring: t.geometry.coordinates[0] }));
function zone(x, z) {
  for (const s of shapes) {
    let inside = false;
    for (let i = 0, j = s.ring.length - 1; i < s.ring.length; j = i++) { const a = s.ring[i], b = s.ring[j]; if ((a[1] > z) !== (b[1] > z) && x < (b[0] - a[0]) * (z - a[1]) / (b[1] - a[1]) + a[0]) inside = !inside; }
    if (inside) return s.zone;
  }
  return 0;
}
const fract = v => v - Math.floor(v);
const seedOf = (x, z) => fract(Math.sin(x * 0.0129898 + z * 0.0782331 + 1.7) * 43758.5453);

// ---- mesh builder ----
class Layer {
  constructor(kind, sub, lines = false) { this.kind = kind; this.sub = sub; this.lines = lines; this.p = []; this.uv = []; this.uv2 = []; this.i = []; }
  v(x, y, z, u, w, u2 = 0, w2 = 0) { this.p.push(x, y, -z); this.uv.push(u, w); this.uv2.push(u2, w2); return this.p.length / 3 - 1; }
  // Adds a triangle whose face normal points along `n` (Unity space): Unity front faces are clockwise.
  tri(a, b, c, n) {
    const P = this.p, ax = P[a * 3], ay = P[a * 3 + 1], az = P[a * 3 + 2];
    const ux = P[b * 3] - ax, uy = P[b * 3 + 1] - ay, uz = P[b * 3 + 2] - az, vx = P[c * 3] - ax, vy = P[c * 3 + 1] - ay, vz = P[c * 3 + 2] - az;
    const cx = uy * vz - uz * vy, cy = uz * vx - ux * vz, cz = ux * vy - uy * vx;
    if (cx * n[0] + cy * n[1] + cz * n[2] < 0) this.i.push(a, c, b); else this.i.push(a, b, c);
  }
}

// Flat polygons (MultiPolygon or Polygon geometry) at height y; uv = world metres.
function flat(layer, geom, y, extra = () => [0, 0]) {
  if (!geom || !geom.coordinates || !geom.coordinates.length) return;
  const polys = geom.type === 'Polygon' ? [geom.coordinates] : geom.coordinates;
  for (const rings of polys) {
    const flatPts = [], holes = [];
    for (const ring of rings) { if (flatPts.length) holes.push(flatPts.length / 2); for (const p of ring) flatPts.push(p[0], p[1]); }
    const t = earcut(flatPts, holes, 2);
    const base = layer.p.length / 3;
    for (let k = 0; k < flatPts.length; k += 2) { const [e0, e1] = extra(flatPts[k], flatPts[k + 1]); layer.v(flatPts[k], y, flatPts[k + 1], flatPts[k], -flatPts[k + 1], e0, e1); }
    for (let k = 0; k < t.length; k += 3) layer.tri(base + t[k], base + t[k + 1], base + t[k + 2], [0, 1, 0]);
  }
}

const signedArea = ring => { let s = 0; for (let i = 0, j = ring.length - 1; i < ring.length; j = i++) s += (ring[j][0] - ring[i][0]) * (ring[j][1] + ring[i][1]); return s / 2; };

// Vertical faces along every ring edge of a polygon set, from yTop down to yBot (kerb faces).
function skirt(layer, geom, yTop, yBot) {
  if (!geom || !geom.coordinates || !geom.coordinates.length) return;
  const polys = geom.type === 'Polygon' ? [geom.coordinates] : geom.coordinates;
  for (const rings of polys) for (let r = 0; r < rings.length; r++) {
    const ring = rings[r], area = signedArea(ring), outer = r === 0; let along = 0;
    for (let i = 1; i < ring.length; i++) {
      const a = ring[i - 1], b = ring[i], dx = b[0] - a[0], dz = b[1] - a[1], len = Math.hypot(dx, dz); if (len < 0.01) continue;
      const s = (area > 0) === outer ? 1 : -1, n = [s * dz / len, 0, s * dx / len];
      const i0 = layer.v(a[0], yBot, a[1], along, 0), i1 = layer.v(b[0], yBot, b[1], along + len, 0), i2 = layer.v(b[0], yTop, b[1], along + len, yTop - yBot), i3 = layer.v(a[0], yTop, a[1], along, yTop - yBot);
      layer.tri(i0, i1, i2, n); layer.tri(i0, i2, i3, n); along += len;
    }
  }
}
const inside = (ring, x, z) => { let c = false; for (let i = 0, j = ring.length - 1; i < ring.length; j = i++) { const a = ring[i], b = ring[j]; if ((a[1] > z) !== (b[1] > z) && x < (b[0] - a[0]) * (z - a[1]) / (b[1] - a[1]) + a[0]) c = !c; } return c; };

// Extruded building: a ground-floor band (storefronts, per district), upper walls (style x variant x district,
// uv in metres), a parapet, the roof (per district) with plant boxes, and neon edge lines (per accent).
function building(q, L) {
  const [cx, cz] = q.center, zn = zone(cx, cz), seed = seedOf(cx, cz), id = zn + 0.02 + 0.97 * seed;
  const h = q.height, y0 = 0.07, rings = q.footprint.coordinates, gf = Math.min(4.2, h), par = h > 6 ? 0.7 : 0;
  const st = storeByBuilding.get(q.id);
  const variant = Math.floor(seed * 977) % 2, wall = L(6, (q.style & 3) * 16 + variant * 8 + zn), ground = L(9, zn), roof = L(7, zn);
  const vOff = Math.floor(seed * 8) * 3, uOff = Math.floor(seed * 53) * 3;
  for (let r = 0; r < rings.length; r++) {
    const ring = rings[r], area = signedArea(ring), outer = r === 0;
    let along = uOff;
    for (let i = 1; i < ring.length; i++) {
      const a = ring[i - 1], b = ring[i], dx = b[0] - a[0], dz = b[1] - a[1], len = Math.hypot(dx, dz);
      if (len < 0.01) continue;
      const s = (area > 0) === outer ? 1 : -1, n = [s * dz / len, 0, s * dx / len];
      // Whole storefront bays per wall face so doors and windows are never cut at a corner.
      const bays = Math.max(1, Math.round(len / 8));
      // A walk-in business on this face: leave an opening the width of its shopfront (the store fills it at runtime).
      let cut = null;
      if (st && r === 0) {
        const ux = dx / len, uz = dz / len, ox = st.origin[0] - a[0], oz = st.origin[1] - a[1], along0 = ox * ux + oz * uz, off = Math.abs(ox * uz - oz * ux);
        const align = Math.abs(ux * st.u[0] + uz * st.u[1]);
        if (off < 2.5 && align > 0.9 && along0 > -1 && along0 < len + 1) { const hw = st.width / 2 * align; cut = [Math.max(0, along0 - hw), Math.min(len, along0 + hw)]; storeCut++; }
      }
      const pieces = cut ? [[0, cut[0]], [cut[1], len]] : [[0, len]];
      let i0, i1, i2, i3;
      for (const [t0, t1] of pieces) {
        if (t1 - t0 < 0.05) continue;
        const pa = [a[0] + dx * t0 / len, a[1] + dz * t0 / len], pb = [a[0] + dx * t1 / len, a[1] + dz * t1 / len], u0 = bays * t0 / len, u1 = bays * t1 / len;
        i0 = ground.v(pa[0], y0, pa[1], u0, 0, id, h); i1 = ground.v(pb[0], y0, pb[1], u1, 0, id, h); i2 = ground.v(pb[0], y0 + gf, pb[1], u1, gf / 4.2, id, h); i3 = ground.v(pa[0], y0 + gf, pa[1], u0, gf / 4.2, id, h);
        ground.tri(i0, i1, i2, n); ground.tri(i0, i2, i3, n);
      }
      if (h > gf) {
        const top = h + par;
        i0 = wall.v(a[0], y0 + gf, a[1], along, vOff, id, h); i1 = wall.v(b[0], y0 + gf, b[1], along + len, vOff, id, h);
        i2 = wall.v(b[0], y0 + top, b[1], along + len, vOff + top - gf, id, h); i3 = wall.v(a[0], y0 + top, a[1], along, vOff + top - gf, id, h);
        wall.tri(i0, i1, i2, n); wall.tri(i0, i2, i3, n);
        if (par) {   // inner face of the parapet
          const m = [-n[0], 0, -n[2]];
          i0 = roof.v(a[0], y0 + h, a[1], along, 0, id, h); i1 = roof.v(b[0], y0 + h, b[1], along + len, 0, id, h); i2 = roof.v(b[0], y0 + top, b[1], along + len, par, id, h); i3 = roof.v(a[0], y0 + top, a[1], along, par, id, h);
          roof.tri(i0, i1, i2, m); roof.tri(i0, i2, i3, m);
        }
      }
      along += len;
    }
  }
  flat(roof, q.footprint, y0 + h, () => [id, h]);
  // Rooftop plant: one to three boxes near the middle of larger roofs.
  if (h > 9) for (let k = 0; k < 3; k++) {
    const bx = cx + (fract(seed * (31 + k * 17)) - 0.5) * 9, bz = cz + (fract(seed * (71 + k * 29)) - 0.5) * 9, w = 1.2 + fract(seed * (13 + k)) * 1.6, hh = 1 + fract(seed * (7 + k)) * 1.4;
    if (![[-w, -w], [w, -w], [w, w], [-w, w]].every(o => inside(rings[0], bx + o[0] * 1.3, bz + o[1] * 1.3))) continue;
    const yb = y0 + h, c = [[bx - w, bz - w], [bx + w, bz - w], [bx + w, bz + w], [bx - w, bz + w]];
    for (let e = 0; e < 4; e++) { const a = c[e], b = c[(e + 1) % 4], dx = b[0] - a[0], dz = b[1] - a[1], l = Math.hypot(dx, dz), n = [-dz / l, 0, -dx / l];
      const j0 = roof.v(a[0], yb, a[1], 0, 0), j1 = roof.v(b[0], yb, b[1], l, 0), j2 = roof.v(b[0], yb + hh, b[1], l, hh), j3 = roof.v(a[0], yb + hh, a[1], 0, hh);
      const mid = [(a[0] + b[0]) / 2 - bx, 0, -((a[1] + b[1]) / 2 - bz)]; roof.tri(j0, j1, j2, mid); roof.tri(j0, j2, j3, mid); }
    const t = c.map(p => roof.v(p[0], yb + hh, p[1], p[0], p[1])); roof.tri(t[0], t[1], t[2], [0, 1, 0]); roof.tri(t[0], t[2], t[3], [0, 1, 0]);
  }
  const neon = zn === 1 || zn === 2 || zn === 4 ? h > 18 : zn === 0 ? h > 30 : false;
  if (neon) {
    const line = L(8, q.accent | 0, true), levelsY = [h + par, ...(h > 14 ? [4.2, h * 0.5] : [3])];
    for (const ring of rings) for (let i = 1; i < ring.length; i++) for (const y of levelsY) { const a = ring[i - 1], b = ring[i]; const i0 = line.v(a[0], y + 0.08, a[1], 0, 0), i1 = line.v(b[0], y + 0.08, b[1], 1, 0); line.i.push(i0, i1); }
  }
  return { id: q.id, x: cx, z: -cz, h, zone: zn };
}

function writeCell(file, layers) {
  const list = [...layers.values()].filter(l => l.i.length);
  let size = 6;
  for (const l of list) size += 1 + 1 + 1 + 4 + 4 + l.p.length * 4 + l.uv.length * 4 + l.uv2.length * 4 + l.i.length * 4;
  const buf = Buffer.alloc(size); let o = 0;
  buf.write('SNC1', o); o += 4; buf.writeUInt16LE(list.length, o); o += 2;
  for (const l of list) {
    buf.writeUInt8(l.kind, o++); buf.writeUInt8(l.sub, o++); buf.writeUInt8(l.lines ? 1 : 0, o++);
    buf.writeUInt32LE(l.p.length / 3, o); o += 4; buf.writeUInt32LE(l.i.length, o); o += 4;
    for (const arr of [l.p, l.uv, l.uv2]) for (const v of arr) { buf.writeFloatLE(v, o); o += 4; }
    for (const v of l.i) { buf.writeUInt32LE(v, o); o += 4; }
  }
  fs.writeFileSync(file, buf);
  return size;
}

// ---- cells ----
const densityByCell = new Map((runtime.generatedBuildingIndex || []).map(e => [`${e.x}_${e.z}`, e.file]));
const cells = [], stats = { cells: 0, bytes: 0, buildings: 0, tris: 0 };
const allBuildings = [], trees = []; let storeCut = 0;
let treeSeed = 1; const rnd = () => (treeSeed = (treeSeed * 16807) % 2147483647) / 2147483647;
const pip = (polys, x, z) => { for (const rings of polys) { if (!inside(rings[0], x, z)) continue; let hole = false; for (let k = 1; k < rings.length; k++) if (inside(rings[k], x, z)) { hole = true; break; } if (!hole) return true; } return false; };
const polysOf = g => !g || !g.coordinates || !g.coordinates.length ? [] : g.type === 'Polygon' ? [g.coordinates] : g.coordinates;
for (const c of runtime.chunks) {
  const key = typeof c === 'string' ? c.replace('.json', '') : (c.file ? c.file.replace('.json', '') : `${c.x}_${c.z}`);
  const [cxs, czs] = key.split('_').map(Number);
  const chunkPath = path.join(SRC, 'geodata/brickell/chunks', key + '.json');
  if (!fs.existsSync(chunkPath)) continue;
  const d = JSON.parse(fs.readFileSync(chunkPath, 'utf8'));
  const layers = new Map(), L = (kind, sub, lines) => { const k = kind * 256 + sub; if (!layers.has(k)) layers.set(k, new Layer(kind, sub, lines)); return layers.get(k); };
  const cz = zone(cxs * 250 + 125, czs * 250 + 125);
  flat(L(0, 0), d.water, levels.bay);
  flat(L(1, 0), d.river, levels.river);
  flat(L(2, cz), d.land, 0.02);
  flat(L(3, cz), d.roads, 0.04);
  flat(L(4, cz), d.sidewalks, 0.16); skirt(L(4, cz), d.sidewalks, 0.16, 0);
  flat(L(5, 0), d.markings, 0.048);
  const dfile = densityByCell.get(key);
  // Trees: Brickell, Edgewater, Downtown, Little Havana, Overtown and the rest of Miami get landscaping on open land.
  const tz = cz; const density = tz === 6 ? 0 : tz === 1 || tz === 4 ? 1 / 170 : tz === 2 ? 1 / 260 : 1 / 320;
  const landP = polysOf(d.land), roadP = polysOf(d.roads), walkP = polysOf(d.sidewalks), waterP = polysOf(d.water).concat(polysOf(d.river));
  const cellBuildings = dfile && fs.existsSync(path.join(SRC, 'geodata/density', dfile)) ? J('geodata/density/' + dfile).buildings.map(q => q.footprint.coordinates) : [];
  if (density > 0 && landP.length) for (let n = 0; n < 62500 * density; n++) {
    const x = cxs * 250 + rnd() * 250, z = czs * 250 + rnd() * 250;
    if (!pip(landP, x, z) || pip(roadP, x, z) || pip(walkP, x, z) || pip(waterP, x, z)) continue;
    let blocked = false; for (const fp of cellBuildings) { if (inside(fp[0], x, z) || inside(fp[0], x + 3, z) || inside(fp[0], x - 3, z) || inside(fp[0], x, z + 3) || inside(fp[0], x, z - 3)) { blocked = true; break; } }
    if (!blocked) trees.push(round(x), round(-z), Math.round(rnd() * 100) / 100);
  }
  let count = 0;
  if (dfile && fs.existsSync(path.join(SRC, 'geodata/density', dfile))) {
    for (const q of J('geodata/density/' + dfile).buildings) { allBuildings.push(building(q, L)); count++; }
  }
  for (const l of layers.values()) stats.tris += l.lines ? 0 : l.i.length / 3;
  stats.bytes += writeCell(path.join(OUT, 'cells', key + '.bin'), layers);
  stats.cells++; stats.buildings += count;
  cells.push({ key, x: cxs, z: czs, zone: cz, buildings: count });
}

// ---- world.json: everything the gameplay systems read ----
const U = p => [round(p[0]), round(-p[1])];
function round(v) { return Math.round(v * 1000) / 1000; }
const world = {
  version: 1,
  note: 'Generated by Converter/convert-city.mjs from the Three.js repo. Unity coordinates: x = east, z = north (three.js z negated).',
  cellSize: 250,
  cellZ: 'cell keys are Three.js chunk keys x_z; the Unity z range of cell (x,z) is [-(z+1)*250, -z*250]',
  waterLevels: levels,
  bounds: [round(runtime.bounds[0]), round(-runtime.bounds[3]), round(runtime.bounds[2]), round(-runtime.bounds[1])],
  spawn: U(runtime.spawn),
  portSpawn: U(port.spawn),
  districts: NAMES,
  territories: shapes.map(s => ({ id: s.id, zone: s.zone, ring: s.ring.map(U).flat() })),
  tower: Object.assign({}, runtime.tower, { z: round(-runtime.tower.z), yawUnity: -(runtime.tower.yaw || 0) }),
  cells,
  roads: runtime.roads.map(r => ({ id: r.id, pts: r.pts.map(U).flat(), highway: r.highway, oneway: r.oneway | 0, lanes: r.lanes | 0, width: r.width || 0, bridge: !!r.bridge, deck: r.deck || 0, layer: r.layer | 0, tunnel: !!r.tunnel, name: r.name || '' })),
  paths: runtime.paths.map(p => ({ id: p.id, pts: p.pts.map(U).flat() })),
  junctions: runtime.junctions.map(j => ({ x: round(j.x), z: round(-j.z), names: j.names || [] })),
  landmarks: (runtime.placements || []).map(p => ({ name: p.name, x: round(p.x), z: round(-p.z), yaw: -(p.yaw || 0), width: p.width, depth: p.depth })),
  streetProps: (runtime.streetProps || []).map(s => Object.assign({}, s, s.z !== undefined ? { z: round(-s.z) } : {})),
  portRoads: (port.roads || []).map(r => ({ pts: (r.points || r.pts || []).map(U).flat(), width: r.width || 0, tags: r.tags || {} })),
  portBuildings: (port.buildingPlacements || []).map(b => ({ id: b.id, footprint: b.footprint && b.footprint.coordinates ? b.footprint.coordinates[0].map(U).flat() : [] })),
  skydeck: { deck: td.deck, centre: td.center, bar: td.bar, pool: td.pool, dance: td.dance, helipad: td.helipad, elevator: td.elevator, lobbyDoor: td.lobbyDoor, tattooDoor: td.tattooDoor, spots: td.deckSpots.flat(), lounge: td.lounge.flat() },
  portLand: (port.land && port.land.coordinates ? (port.land.type === 'Polygon' ? [port.land.coordinates] : port.land.coordinates) : []).map(poly => ({ ring: poly[0].map(U).flat() })),
  trees,
  stores: storeList.filter((st, i, arr) => arr.findIndex(o => o.buildingId === st.buildingId) === i).map(st => ({ id: st.id, name: st.name || st.category, category: st.category, buildingId: st.buildingId, street: st.street || '',
    origin: [round(st.origin[0]), round(-st.origin[1])], u: [round(st.u[0]), round(-st.u[1])], inward: [round(st.inward[0]), round(-st.inward[1])],
    width: st.width, depth: st.depth, height: st.height || 3.4, seed: (st.seed || 0) % 100000, layoutVariation: st.layoutVariation || 0, zone: zone(st.origin[0], st.origin[1]) })),
  storeCatalog: storeCatalog.map(c => ({ id: c.id, label: c.label, fixtures: c.fixtures, layouts: (c.layouts || []).map(l => ({ id: l.id, rearPartition: !!l.rearPartition, displayStyle: l.displayStyle | 0, slots: l.slots })) })),
  buildings: allBuildings,
};
fs.writeFileSync(path.join(OUT, 'world.json'), JSON.stringify(world));
console.log(JSON.stringify(stats), 'store openings', storeCut, 'world.json', Math.round(fs.statSync(path.join(OUT, 'world.json')).size / 1024), 'KB');
