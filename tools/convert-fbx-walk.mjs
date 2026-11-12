// Converts a Mixamo walking FBX into the game's mocap clip format and writes it into index.html as the "walk" clip.
//   node tools/convert-fbx-walk.mjs path/to/Walking.fbx            (needs: npm i three@0.128)
// The game's mocap rig is the 25-bone CMU skeleton with identity rest rotations. Each Mixamo bone's rotation away from
// its T-pose is carried over in world space, with a per-bone correction for the two skeletons' different rest
// directions (the CMU legs rest splayed, Mixamo's hang straight). The previous clip is kept as "walkCMU".
import fs from 'fs'; import path from 'path'; import { fileURLToPath } from 'url';
globalThis.window = globalThis; globalThis.self = globalThis;
const THREE = await import('three'); const { FBXLoader } = await import('three/examples/jsm/loaders/FBXLoader.js');
const here = path.dirname(fileURLToPath(import.meta.url)), htmlPath = process.env.SN_HTML || path.join(here, '..', 'index.html'), fbxPath = process.argv[2];
if (!fbxPath) { console.error('usage: node tools/convert-fbx-walk.mjs Walking.fbx'); process.exit(1); }
const html = fs.readFileSync(htmlPath, 'utf8'), m = /(<script type="application\/json" id="mocap-data">)(.*?)(<\/script>)/s.exec(html), D = JSON.parse(m[2]), B = D.bones, FPS = D.fps;
const buf = fs.readFileSync(fbxPath), obj = new FBXLoader().parse(buf.buffer.slice(buf.byteOffset, buf.byteOffset + buf.byteLength), ''), clip = obj.animations[0];
const src = {}; obj.traverse(o => { if (o.isBone) src[o.name.replace(/^mixamorig:?/, '')] = o; });
const MAP = { Hips: 'Hips', LeftUpLeg: 'LeftUpLeg', LeftLeg: 'LeftLeg', LeftFoot: 'LeftFoot', LeftToeBase: 'LeftToeBase', RightUpLeg: 'RightUpLeg', RightLeg: 'RightLeg', RightFoot: 'RightFoot', RightToeBase: 'RightToeBase',
  LowerBack: 'Spine', Spine: 'Spine1', Spine1: 'Spine2', Neck: 'Neck', Head: 'Head', LeftShoulder: 'LeftShoulder', LeftArm: 'LeftArm', LeftForeArm: 'LeftForeArm', LeftHand: 'LeftHand', RightShoulder: 'RightShoulder', RightArm: 'RightArm', RightForeArm: 'RightForeArm', RightHand: 'RightHand' };
// the bone each one points at, in both skeletons: [target child, source child]
// Limbs only. The spine, neck and collar bones keep their own rest directions and take just the rotation away from rest:
// the two skeletons are built differently there, and forcing one to point like the other rounds the back and drops the shoulders.
const AIM = { LeftUpLeg: ['LeftLeg', 'LeftLeg'], LeftLeg: ['LeftFoot', 'LeftFoot'], LeftFoot: ['LeftToeBase', 'LeftToeBase'], RightUpLeg: ['RightLeg', 'RightLeg'], RightLeg: ['RightFoot', 'RightFoot'], RightFoot: ['RightToeBase', 'RightToeBase'],
  LeftArm: ['LeftForeArm', 'LeftForeArm'], LeftForeArm: ['LeftHand', 'LeftHand'], RightArm: ['RightForeArm', 'RightForeArm'], RightForeArm: ['RightHand', 'RightHand'] };
const INHERIT = { LeftToeBase: 'LeftFoot', RightToeBase: 'RightFoot', LeftHand: 'LeftForeArm', RightHand: 'RightForeArm' };
const index = Object.fromEntries(B.map((b, i) => [b.n, i])), V = () => new THREE.Vector3(), Q = () => new THREE.Quaternion();
// rest pose of the source: the FBX's own default (T) pose
obj.updateMatrixWorld(true); const restQ = {}, restP = {};
for (const n in src) { restQ[n] = src[n].getWorldQuaternion(Q()); restP[n] = src[n].getWorldPosition(V()); }
const tgtRestDir = n => { const c = B[index[n]].o; return V().set(c[0], c[1], c[2]).normalize(); };
const align = {};
for (const [t, [tc, sc]] of Object.entries(AIM)) { const dt = tgtRestDir(tc), ds = restP[sc].clone().sub(restP[MAP[t]]).normalize(); align[t] = Q().setFromUnitVectors(dt, ds); }
for (const [t, from] of Object.entries(INHERIT)) align[t] = align[from];
const mixer = new THREE.AnimationMixer(obj); mixer.clipAction(clip).play();
const n = Math.round(clip.duration * FPS), q = [], y = [], hipsZ = [], restHipsY = restP.Hips.y, world = new Array(B.length);
for (let f = 0; f < n; f++) {
  mixer.setTime(f / FPS); obj.updateMatrixWorld(true);
  for (let b = 0; b < B.length; b++) {
    const name = B[b].n, s = MAP[name];
    if (!s) { world[b] = world[B[b].p].clone(); }                                         // hip joints and the second neck bone ride their parent
    else { const d = src[s].getWorldQuaternion(Q()).multiply(restQ[s].clone().invert()); world[b] = align[name] ? d.multiply(align[name]) : d; }
    const local = B[b].p < 0 ? world[b].clone() : world[B[b].p].clone().invert().multiply(world[b]); local.normalize(); if (local.w < 0) { local.x *= -1; local.y *= -1; local.z *= -1; local.w *= -1; }
    q.push(+local.x.toFixed(4), +local.y.toFixed(4), +local.z.toFixed(4), +local.w.toFixed(4));
  }
  const hp = src.Hips.getWorldPosition(V()); y.push(+((hp.y - restHipsY) / restHipsY * D.hipsH).toFixed(4)); hipsZ.push(hp.z);
}
const hipsTrack = clip.tracks.find(t => /Hips\.position$/.test(t.name)), travel = hipsTrack ? hipsTrack.values[hipsTrack.values.length - 1] - hipsTrack.values[2] : 0;   // forward distance covered by one loop, in the file's centimetres
// forward kinematics on the game's skeleton, to find the moment the feet pass each other
function footZ(qs, frame, side) {
  const wq = [], wp = [];
  for (let b = 0; b < B.length; b++) { const l = Q().fromArray(qs, (frame * B.length + b) * 4), p = B[b].p; wq[b] = p < 0 ? l : wq[p].clone().multiply(l); wp[b] = p < 0 ? V() : wp[p].clone().add(V().fromArray(B[b].o).multiplyScalar(D.scale).applyQuaternion(wq[p])); }
  return wp[index[side + 'Foot']].z;
}
function pass(qs, frames) {                                                // fraction of the clip where the left foot swings forward past the right
  let best = 0, bestV = -1e9;
  for (let f = 0; f < frames; f++) { const a = footZ(qs, f, 'Left') - footZ(qs, f, 'Right'), g = (f + 1) % frames, b = footZ(qs, g, 'Left') - footZ(qs, g, 'Right'); if (a <= 0 && b > 0 && b - a > bestV) { bestV = b - a; best = f + a / (a - b); } }
  return best / frames;
}
const old = D.clips.walkCMU || D.clips.walk, WALK_PASS = 0.036;
// in the old clip, which foot is swinging forward at WALK_PASS? Match that, so stride hand-overs to the run clip keep the same foot
const oldPass = pass(old.q, old.frames), leftLeads = Math.abs(((oldPass - WALK_PASS + 1.5) % 1) - 0.5) < 0.25;
let p = pass(q, n); if (!leftLeads) p = (p + 0.5) % 1;
const shift = Math.round(((p - WALK_PASS + 1) % 1) * n) % n, rot = (arr, per) => arr.slice(shift * per).concat(arr.slice(0, shift * per));
const scaleUp = D.hipsH / (restHipsY * 0.01), walk = { frames: n, dur: +(n / FPS).toFixed(4), loop: 'repeat', ky: 1, speed: +(travel * 0.01 * scaleUp / clip.duration).toFixed(3), y: rot(y, 1), q: rot(q, B.length * 4), source: path.basename(fbxPath) };
if (!D.clips.walkCMU) D.clips.walkCMU = D.clips.walk; D.clips.walk = walk;
fs.writeFileSync(htmlPath, html.slice(0, m.index) + m[1] + JSON.stringify(D) + m[3] + html.slice(m.index + m[0].length));
console.log(JSON.stringify({ frames: n, dur: walk.dur, speed: walk.speed, oldSpeed: old.speed, restHipsCm: +restHipsY.toFixed(1), travelCm: +travel.toFixed(1), oldPass: +oldPass.toFixed(3), leftLeads, newPass: +p.toFixed(3), shift, yRange: [Math.min(...y), Math.max(...y)], restArmDir: restP.LeftForeArm.clone().sub(restP.LeftArm).normalize().toArray().map(v => +v.toFixed(2)), restLegDir: restP.LeftLeg.clone().sub(restP.LeftUpLeg).normalize().toArray().map(v => +v.toFixed(2)) }));
