// every packed garment: (a) static outliers: vertices far outside the item's own bulk, (b) morph deltas above the cap
import { createRequire } from 'module';
const require = createRequire('/home/claude/.npm-global/lib/node_modules/@gltf-transform/cli/package.json');
const { NodeIO } = require('@gltf-transform/core'); const { ALL_EXTENSIONS } = require('@gltf-transform/extensions'); const { MeshoptDecoder } = require('meshoptimizer');
const fs = require('fs'); await MeshoptDecoder.ready;
const io = new NodeIO().registerExtensions(ALL_EXTENSIONS).registerDependencies({ 'meshopt.decoder': MeshoptDecoder });
const BODYMAX = { heavy: 0.0656, thin: 0.033, muscular: 0.0389, soft: 0.0485, older: 0.0482, hips: 0.065, belly: 0.0724, shoulders: 0.0409, faceFull: 0.0142, bust: 0.0906, bustSmall: 0.0223 };
const dir = process.argv[2], bad = [];
for (const s of ['f', 'm']) for (const f of fs.readdirSync(dir + '/' + s).filter(f => f.endsWith('.glb'))) {
  const doc = await io.read(dir + '/' + s + '/' + f); let worstM = 0, out = 0, nv = 0;
  for (const me of doc.getRoot().listMeshes()) { const names = (me.getExtras() || {}).targetNames || [];
    for (const p of me.listPrimitives()) {
      const pa = p.getAttribute('POSITION'), n = pa.getCount(), v = [0, 0, 0], P = []; nv += n;
      for (let i = 0; i < n; i++) { pa.getElement(i, v); P.push(v[0], v[1], v[2]); }
      // node transform (quantization) is uniform per file; outliers measured relative to median spread
      const ax = [0, 1, 2].map(k => { const a = []; for (let i = k; i < P.length; i += 3) a.push(P[i]); a.sort((x, y) => x - y); return [a[(a.length * 0.02) | 0], a[(a.length * 0.98) | 0]]; });
      for (let i = 0; i < n; i++) { let far = false; for (let k = 0; k < 3; k++) { const [lo, hi] = ax[k], span = Math.max(hi - lo, 1e-6), x = P[i * 3 + k]; if (x < lo - span * 0.6 - 0.0 || x > hi + span * 0.6) far = true; } if (far) out++; }
      p.listTargets().forEach((t, ti) => { const a = t.getAttribute('POSITION'); if (!a) return; const e = [0, 0, 0], cap = (BODYMAX[names[ti]] || 0.07) * 1.35 + 0.012; for (let i = 0; i < a.getCount(); i++) { a.getElement(i, e); const L = Math.hypot(e[0], e[1], e[2]) / cap; if (L > worstM) worstM = L; } });
    } }
  if (out || worstM > 1.05) bad.push([s + '/' + f, nv, out, +worstM.toFixed(2)]);
}
console.log(bad.length); console.log(bad.map(x => x.join(' ')).join('\n'));
