// spike = a vertex whose body-shape delta (or rest position) disagrees wildly with its mesh neighbours
import { createRequire } from 'module';
const require = createRequire('/home/claude/.npm-global/lib/node_modules/@gltf-transform/cli/package.json');
const { NodeIO } = require('@gltf-transform/core'); const { ALL_EXTENSIONS } = require('@gltf-transform/extensions'); const { MeshoptDecoder } = require('meshoptimizer');
const fs = require('fs'); await MeshoptDecoder.ready;
const io = new NodeIO().registerExtensions(ALL_EXTENSIONS).registerDependencies({ 'meshopt.decoder': MeshoptDecoder });
const dir = process.argv[2], bad = [];
for (const s of ['f', 'm']) for (const f of fs.readdirSync(dir + '/' + s).filter(f => f.endsWith('.glb'))) {
  const doc = await io.read(dir + '/' + s + '/' + f); let ms = 0, ss = 0, worst = 0, names = [];
  for (const me of doc.getRoot().listMeshes()) { const tn = (me.getExtras() || {}).targetNames || [];
    for (const p of me.listPrimitives()) {
      const pa = p.getAttribute('POSITION'), n = pa.getCount(), idx = p.getIndices(); if (!idx) continue;
      const P = new Float32Array(n * 3), v = [0, 0, 0]; for (let i = 0; i < n; i++) { pa.getElement(i, v); P.set(v, i * 3); }
      // weld by position so seams count as neighbours
      const key = i => Math.round(P[i * 3] * 2000) + ',' + Math.round(P[i * 3 + 1] * 2000) + ',' + Math.round(P[i * 3 + 2] * 2000);
      const canon = new Int32Array(n), km = new Map(); for (let i = 0; i < n; i++) { const k = key(i); if (!km.has(k)) km.set(k, i); canon[i] = km.get(k); }
      const nb = Array.from({ length: n }, () => new Set()), I = idx.getArray();
      for (let i = 0; i < I.length; i += 3) for (let a = 0; a < 3; a++) { const x = canon[I[i + a]], y = canon[I[i + (a + 1) % 3]]; if (x !== y) { nb[x].add(y); nb[y].add(x); } }
      // static: edge much longer than the vertex's other edges
      const el = []; for (let i = 0; i < n; i++) for (const j of nb[i]) if (j > i) el.push(Math.hypot(P[i * 3] - P[j * 3], P[i * 3 + 1] - P[j * 3 + 1], P[i * 3 + 2] - P[j * 3 + 2]));
      el.sort((a, b) => a - b); const med = el[(el.length / 2) | 0] || 0.01;
      for (let i = 0; i < n; i++) for (const j of nb[i]) if (Math.hypot(P[i * 3] - P[j * 3], P[i * 3 + 1] - P[j * 3 + 1], P[i * 3 + 2] - P[j * 3 + 2]) > Math.max(med * 25, 0.12)) { ss++; break; }
      p.listTargets().forEach((t, ti) => { const a = t.getAttribute('POSITION'); if (!a) return; const D = new Float32Array(n * 3); for (let i = 0; i < n; i++) { a.getElement(i, v); D.set(v, i * 3); }
        for (let i = 0; i < n; i++) { if (canon[i] !== i || !nb[i].size) continue; let ax = 0, ay = 0, az = 0; for (const j of nb[i]) { ax += D[j * 3]; ay += D[j * 3 + 1]; az += D[j * 3 + 2]; } const k = nb[i].size;
          const dv = Math.hypot(D[i * 3] - ax / k, D[i * 3 + 1] - ay / k, D[i * 3 + 2] - az / k); if (dv > 0.03) { ms++; if (dv > worst) worst = dv; names.push(tn[ti]); } } });
    } }
  if (ms || ss) bad.push([s + '/' + f, 'morphSpikes', ms, 'worst', worst.toFixed(3), 'staticSpikes', ss, [...new Set(names)].join('/')]);
}
console.log(bad.length); console.log(bad.map(x => x.join(' ')).join('\n'));
