/* Turn a Mixamo FBX animation into a clip for the game's 25-bone mocap rig (the format in #mocap-data).
   Runs in the game page (it needs THREE, THREE.FBXLoader and the rig's bone table): tools/convert-jump.cjs drives it.
   The two skeletons rest differently (Mixamo's legs hang straight, the CMU rig's splay), so each bone is aimed along the
   source bone's direction rather than copying rotations: world = (source world rotation since rest) x (a fixed turn
   taking the rig's rest direction for that bone onto the source's rest direction). */
async function fbxToMocapJump(url, D) {
  const obj = await new Promise((res, rej) => new THREE.FBXLoader().load(url, res, undefined, rej)), clip = obj.animations[0];
  const src = {}; obj.traverse(o => { if (o.isBone || /mixamorig/i.test(o.name)) src[o.name.replace(/^mixamorig:?/i, '')] = o; });
  const MAP = { Hips: 'Hips', LeftUpLeg: 'LeftUpLeg', LeftLeg: 'LeftLeg', LeftFoot: 'LeftFoot', LeftToeBase: 'LeftToeBase', RightUpLeg: 'RightUpLeg', RightLeg: 'RightLeg', RightFoot: 'RightFoot', RightToeBase: 'RightToeBase',
    LowerBack: 'Spine', Spine: 'Spine1', Spine1: 'Spine2', Neck: 'Neck', Head: 'Head', LeftShoulder: 'LeftShoulder', LeftArm: 'LeftArm', LeftForeArm: 'LeftForeArm', LeftHand: 'LeftHand', RightShoulder: 'RightShoulder', RightArm: 'RightArm', RightForeArm: 'RightForeArm', RightHand: 'RightHand' };
  // Limbs only. The spine, neck and collar bones keep their own rest directions and take just the rotation away from rest:
  // the two skeletons are built differently there, and forcing one to point like the other rounds the back and drops the shoulders.
  const AIM = { LeftUpLeg: 'LeftLeg', LeftLeg: 'LeftFoot', LeftFoot: 'LeftToeBase', RightUpLeg: 'RightLeg', RightLeg: 'RightFoot', RightFoot: 'RightToeBase',
    LeftArm: 'LeftForeArm', LeftForeArm: 'LeftHand', RightArm: 'RightForeArm', RightForeArm: 'RightHand' };
  const SAME = { LeftToeBase: 'LeftFoot', RightToeBase: 'RightFoot', LeftHand: 'LeftForeArm', RightHand: 'RightForeArm' };
  const B = D.bones, ix = {}; B.forEach((b, i) => ix[b.n] = i);
  const wq = n => src[MAP[n]].getWorldQuaternion(new THREE.Quaternion()), wp = n => src[n].getWorldPosition(new THREE.Vector3());
  // rest pose: the file as loaded, before any animation is applied
  obj.updateMatrixWorld(true); const restQ = {}, C = {};
  for (const n in MAP) { if (!src[MAP[n]]) throw new Error('missing source bone ' + MAP[n]); restQ[n] = wq(n).invert(); }
  const restOffset = (from, to) => { const v = new THREE.Vector3(); let i = ix[to]; while (i !== ix[from] && i >= 0) { v.add(new THREE.Vector3().fromArray(B[i].o)); i = B[i].p; } return v.normalize(); };
  for (const n in AIM) { const dS = wp(MAP[AIM[n]]).sub(wp(MAP[n])).normalize(), dT = restOffset(n, AIM[n]); C[n] = new THREE.Quaternion().setFromUnitVectors(dT, dS); }
  for (const n in SAME) C[n] = C[SAME[n]];
  const restArm = wp('LeftForeArm').sub(wp('LeftArm')).normalize(), restLeg = wp('LeftLeg').sub(wp('LeftUpLeg')).normalize();
  const footY = () => Math.min(wp('LeftToeBase').y, wp('RightToeBase').y, wp('LeftFoot').y, wp('RightFoot').y), restFoot = footY(), restHip = wp('Hips').y - restFoot;
  // find the airborne part
  const mixer = new THREE.AnimationMixer(obj); mixer.clipAction(clip).play(); const pose = t => { mixer.setTime(Math.min(t, clip.duration - 1e-4)); obj.updateMatrixWorld(true); };
  const N = Math.round(clip.duration * 120), lift = []; let ground = 1e9; for (let i = 0; i <= N; i++) { pose(i / 120); const y = footY(); lift.push(y); ground = Math.min(ground, y); }
  const up = lift.map(y => y - ground > restHip * 0.035); let tk = up.indexOf(true), ld = up.lastIndexOf(true); if (tk < 0) throw new Error('no airborne part found');
  const tTake = tk / 120, tLand = (ld + 1) / 120, PRE = 5, AIR = 37, POST = 6, frames = PRE + AIR + POST, fps = D.fps, times = [];
  for (let f = 0; f < frames; f++) times.push(f < PRE ? tTake - (PRE - f) / fps : f < PRE + AIR ? tTake + (tLand - tTake) * (f - PRE) / AIR : Math.min(clip.duration, tLand + (f - PRE - AIR) / fps));
  const q = [], y = [], W = new Array(B.length), prev = new Array(B.length), d = new THREE.Quaternion();
  for (let f = 0; f < frames; f++) {
    pose(Math.max(0, times[f]));
    const hd = wq('Hips').multiply(restQ.Hips), hf = new THREE.Vector3(0, 0, 1).applyQuaternion(hd), face = new THREE.Quaternion().setFromAxisAngle(new THREE.Vector3(0, 1, 0), -Math.atan2(hf.x, hf.z));   // the clip is authored turned to one side; the game owns the heading
    for (let b = 0; b < B.length; b++) { const n = B[b].n, parent = B[b].p >= 0 ? W[B[b].p] : null;
      if (MAP[n]) { d.copy(face).multiply(wq(n)).multiply(restQ[n]); W[b] = C[n] ? d.clone().multiply(C[n]) : d.clone(); } else W[b] = parent ? parent.clone() : new THREE.Quaternion();
      const local = parent ? parent.clone().invert().multiply(W[b]) : W[b].clone(); if (prev[b] && prev[b].dot(local) < 0) local.set(-local.x, -local.y, -local.z, -local.w); prev[b] = local;
      q.push(+local.x.toFixed(5), +local.y.toFixed(5), +local.z.toFixed(5), +local.w.toFixed(5)); }
    const fy = footY() - ground, onGround = 1 - Math.min(1, fy / (restHip * 0.1)), rel = (wp('Hips').y - footY() - restHip) * (D.hipsH / restHip);
    y.push(+(Math.min(0, rel) * onGround).toFixed(4));               // the crouch before and after; in the air the hips ride the game's own jump arc and the legs tuck up
  }
  return { clip: { frames, dur: +((frames - 1) / fps).toFixed(4), loop: 'once', ky: 1, speed: 0, y, q, air: +(AIR / fps).toFixed(3), tkoff: +(PRE / fps).toFixed(3), source: 'Mixamo Jumping.fbx' },
    info: { duration: clip.duration, takeoff: tTake, land: tLand, restArm: restArm.toArray().map(v => +v.toFixed(2)), restLeg: restLeg.toArray().map(v => +v.toFixed(2)), restHip, bones: Object.keys(src).length } };
}
