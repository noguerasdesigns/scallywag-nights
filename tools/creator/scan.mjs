import { createRequire } from 'module';
const require = createRequire('/home/claude/.npm-global/lib/node_modules/@gltf-transform/cli/package.json');
const { NodeIO } = require('@gltf-transform/core'); const { ALL_EXTENSIONS } = require('@gltf-transform/extensions');
const fs = require('fs'); const io = new NodeIO().registerExtensions(ALL_EXTENSIONS);
const out = [];
for (const s of ['f', 'm']) for (const f of fs.readdirSync('out/' + s).filter(f => f.endsWith('.glb'))) {
  const doc = await io.read('out/' + s + '/' + f); let zero = 0, big = 0, tot = 0;
  for (const me of doc.getRoot().listMeshes()) for (const p of me.listPrimitives()) {
    const w = p.getAttribute('WEIGHTS_0'); if (!w) continue; const n = w.getCount(); tot += n; const t = [0, 0, 0, 0];
    for (let i = 0; i < n; i++) { w.getElement(i, t); if (t[0] + t[1] + t[2] + t[3] < 1e-4) zero++; }
    for (const tg of p.listTargets()) { const a = tg.getAttribute('POSITION').getArray(); for (let i = 0; i < a.length; i += 3) if (Math.hypot(a[i], a[i + 1], a[i + 2]) > 0.09) { big++; } }
  }
  if (zero || big) out.push([s + '/' + f, tot, zero, big]);
}
console.log(out.length); console.log(out.map(x => x.join(' ')).join('\n'));
