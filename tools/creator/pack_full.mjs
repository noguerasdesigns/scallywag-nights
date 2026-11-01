// usage: node pack.mjs in.glb out.glb texSize maxVerts [keepNormal]
import { createRequire } from 'module';
const require = createRequire('/home/claude/.npm-global/lib/node_modules/@gltf-transform/cli/package.json');
const { NodeIO } = require('@gltf-transform/core');
const { ALL_EXTENSIONS } = require('@gltf-transform/extensions');
const { weld, simplify, quantize, meshopt, textureCompress, prune, dedup, sparse } = require('@gltf-transform/functions');
const { MeshoptSimplifier, MeshoptEncoder } = require('meshoptimizer');
const sharp = require('sharp');
const [inp, out, tex, maxV, keepN] = process.argv.slice(2);
await MeshoptSimplifier.ready; await MeshoptEncoder.ready;
const io = new NodeIO().registerExtensions(ALL_EXTENSIONS).registerDependencies({ 'meshopt.encoder': MeshoptEncoder });
const doc = await io.read(inp);
for (const m of doc.getRoot().listMaterials()) {
  if (keepN !== '1') m.setNormalTexture(null);
  m.setOcclusionTexture(null); m.setMetallicRoughnessTexture(null); m.setEmissiveTexture(null);
  m.setMetallicFactor(0); m.setRoughnessFactor(0.85);
}
// drop morph targets this asset barely uses, and the 'negative' twins the runtime can fake with a negative weight
const TWIN = { thin: 'heavy', bustSmall: 'bust', soft: 'muscular' };
const isBase = +maxV === 0;
for (const me of doc.getRoot().listMeshes()) {
  const names = (me.getExtras() || {}).targetNames; if (!names) continue;
  const prims = me.listPrimitives(); const keep = names.map(() => false);
  names.forEach((n, ti) => {
    if (isBase) { keep[ti] = true; return; }
    let mx = 0;
    for (const p of prims) { const t = p.listTargets()[ti]; const a = t && t.getAttribute('POSITION'); if (!a) continue; const arr = a.getArray(); for (let i = 0; i < arr.length; i++) { const v = Math.abs(arr[i]); if (v > mx) mx = v; } }
    keep[ti] = mx > 0.0005;
  });
  for (const p of prims) { const ts = p.listTargets(); ts.forEach((t, ti) => { if (!keep[ti]) { p.removeTarget(t); } }); }
  const w = me.getWeights(); me.setWeights(w.filter((_, i) => keep[i]));
  me.setExtras(Object.assign({}, me.getExtras(), { targetNames: names.filter((_, i) => keep[i]) }));
}
// cap body-shape displacement relative to how far the body itself moves for that slider (fitting throws a few far-out vertices way off)
const BODYMAX = {"heavy":0.0656,"thin":0.033,"muscular":0.0389,"soft":0.0485,"older":0.0482,"hips":0.065,"belly":0.0724,"shoulders":0.0409,"faceFull":0.0142,"bust":0.0906,"bustSmall":0.0223};
for (const me of doc.getRoot().listMeshes()) { const names = (me.getExtras() || {}).targetNames || []; for (const p of me.listPrimitives()) p.listTargets().forEach((t, ti) => {
  const a = t.getAttribute('POSITION'); if (!a) return; const arr = a.getArray(), cap = (BODYMAX[names[ti]] || 0.07) * 1.35 + 0.01;
  for (let i = 0; i < arr.length; i += 3) { const L = Math.hypot(arr[i], arr[i + 1], arr[i + 2]); if (L > cap) { const k = cap / L; arr[i] *= k; arr[i + 1] *= k; arr[i + 2] *= k; } }
  a.setArray(arr);
}); }
let nv = 0; for (const me of doc.getRoot().listMeshes()) for (const p of me.listPrimitives()) nv += p.getAttribute('POSITION').getCount();
const ratio = +maxV === 0 ? 1 : Math.min(1, (+maxV) / nv);
const T = +maxV === 0 ? [] : [prune(), dedup(), weld()];
if (ratio < 0.98) T.push(simplify({ simplifier: MeshoptSimplifier, ratio, error: 0.012, lockBorder: false }));
T.push(textureCompress({ encoder: sharp, targetFormat: 'webp', resize: [+tex, +tex], quality: 90 }));
if (+maxV !== 0) T.push(meshopt({ encoder: MeshoptEncoder, level: 'high', quantizationVolume: 'scene', quantizePosition: 16, quantizeNormal: 12, quantizeTexcoord: 14 }));
await doc.transform(...T);
let nv2 = 0; for (const me of doc.getRoot().listMeshes()) for (const p of me.listPrimitives()) nv2 += p.getAttribute('POSITION').getCount();
for (const a of doc.getRoot().listAccessors()) a.setSparse(false);
await io.write(out, doc);
console.log(JSON.stringify({ nv, nv2, ratio: +ratio.toFixed(3) }));
