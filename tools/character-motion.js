// Character motion pass: phase-matched gait changes, a fight stance, directional hit reactions,
// breathing, weight shifts, head tracking, conversation turn-taking, greetings and beat-synced dancing.
// Source of the block inlined in index.html between MOTION:BEGIN and MOTION:END. It layers on the
// recorded CMU motion; the clips themselves and every gameplay timing are unchanged.
const MOTION = (function () {
  const noop = () => { };
  if (!MOCAP.ready) return { ready: false, begin: noop, end: noop, locomotion: noop, crouch: noop, stride: noop, measure: noop, naturalSpeed: () => 2, react: noop, life: noop, dance: noop };
  const D = MOCAP.D, C = MOCAP.clips;

  // Fight stance: the opening frame of the jab, held. Every punch starts from it, so strikes no longer pop out of a relaxed idle.
  (function () {
    const src = D.clips.jab, tracks = [];
    D.bones.forEach((b, i) => { const v = new Float32Array(8); for (let k = 0; k < 4; k++) v[k] = v[k + 4] = src.q[i * 4 + k]; tracks.push(new THREE.QuaternionKeyframeTrack(b.n + '.quaternion', [0, 1], v)); });
    const h = Math.max(0.12, D.hipsH + src.ky * src.y[0]);
    tracks.push(new THREE.VectorKeyframeTrack('Hips.position', [0, 1], [0, h, 0, 0, h, 0]));
    const clip = new THREE.AnimationClip('stance', 1, tracks); clip.meta = { loop: 'repeat', speed: 0, dur: 1 }; C.stance = clip;
  })();

  // Where in each clip the left foot passes the right, measured from the data. The walk clip holds two strides, the run one.
  const WALK_PASS = 0.036, RUN_PASS = 0.678, wrap = v => ((v % 1) + 1) % 1;
  const gaitPhase = (name, action) => { const p = wrap(action.time / action.getClip().duration); return name === 'walk' ? wrap((p - WALK_PASS) * 2) : wrap(p - RUN_PASS); };
  const gaitTime = (name, phase) => (name === 'walk' ? wrap(WALK_PASS + phase / 2) : wrap(RUN_PASS + phase)) * C[name].duration;

  function locomotion(rig, S, spd) {
    if (rig.loco === 'idle' && spd > 0.5) rig.loco = 'walk';
    else if (rig.loco === 'walk') { if (spd < 0.25) rig.loco = 'idle'; else if (spd > 3.0) rig.loco = 'run'; }
    else if (rig.loco === 'run' && spd < 2.5) rig.loco = 'walk';
    const L = rig.loco;
    if (L === 'idle') {
      let name = rig.idleClip && C[rig.idleClip] ? rig.idleClip : 'idle';
      if (S.fightT > 0 && !S.pose) name = 'stance';
      else if (name.startsWith('talk')) { rig.speaking = Math.sin((rig.lifeT || 0) * 0.42 + (rig.lifeSeed || 0)) > -0.2; if (!rig.speaking) name = 'idle'; }   // speak, then listen
      mcPlay(rig, name, 1, name === 'stance' ? 0.16 : rig.curName === 'stance' ? 0.45 : 0.3, false);
      return;
    }
    // Feet must cover the ground the body covers. The clip is played faster up to a natural cadence, and past that the
    // stride itself is lengthened (see stride), using the speed this model's feet really travel, measured as it moves.
    // A longer stride comes first, then a quicker step, as a person does it; measured on the models, a full sprint
    // used to cover barely half the ground the body did.
    const total = spd / naturalSpeed(rig, L), k = total > 1 ? Math.min(1.5, Math.pow(total, 0.6)) : 1, gain = L === 'walk' ? 1 + (k - 1) * 1.3 : 1 + (k - 1) * 0.96;
    const scale = clamp(total / gain, 0.45, L === 'run' ? 2.0 : 1.4); rig.strideK = k; rig.gaitScale = scale; rig.gaitGain = gain;
    const from = rig.curName, previous = rig.cur;
    mcPlay(rig, L, scale, from === 'walk' || from === 'run' ? 0.3 : 0.24, false);
    // Carry the stride across the change so the same foot keeps swinging.
    if (from !== L) rig.cur.time = gaitTime(L, (from === 'walk' || from === 'run') && previous ? gaitPhase(from, previous) : 0.08);
  }

  // The mixer only rewrites a bone when its animated value changes, so a held pose would let the layers below pile up
  // frame after frame. begin() puts back the mixer's own pose wherever the mixer left last frame's result untouched.
  function begin(rig) {
    const list = rig.motionBones || (rig.motionBones = Object.values(rig.bones)), n = list.length;
    if (!rig.motionBase) { rig.motionBase = new Float64Array(n * 4 + 3); rig.motionLast = new Float64Array(n * 4 + 3); rig.motionHas = false; }
    const base = rig.motionBase, last = rig.motionLast, has = rig.motionHas;
    for (let i = 0, k = 0; i < n; i++, k += 4) {
      const q = list[i].quaternion;
      if (has && q.x === last[k] && q.y === last[k + 1] && q.z === last[k + 2] && q.w === last[k + 3]) q.set(base[k], base[k + 1], base[k + 2], base[k + 3]);
      else { base[k] = q.x; base[k + 1] = q.y; base[k + 2] = q.z; base[k + 3] = q.w; }
    }
    const p = rig.bones.Hips.position, k = n * 4;
    if (has && p.x === last[k] && p.y === last[k + 1] && p.z === last[k + 2]) p.set(base[k], base[k + 1], base[k + 2]);
    else { base[k] = p.x; base[k + 1] = p.y; base[k + 2] = p.z; }
  }
  /* ---- foot sliding ---- */
  const GAIT = { walk: 1.87, run: 1.96 };                       // metres a planted foot travels per second of clip, measured
  const learned = new Map(), legMean = {}, _dq = new THREE.Quaternion(), _a = new THREE.Vector3(), _b = new THREE.Vector3();
  for (const name of ['walk', 'run']) for (const bone of ['LeftUpLeg', 'RightUpLeg']) {                    // the thigh's average direction through each stride
    const tr = C[name] && C[name].tracks.find(t => t.name === bone + '.quaternion'); if (!tr) continue; const v = tr.values, q = [0, 0, 0, 0];
    for (let i = 0; i < v.length; i += 4) { const sgn = v[i] * v[0] + v[i + 1] * v[1] + v[i + 2] * v[2] + v[i + 3] * v[3] < 0 ? -1 : 1; for (let k = 0; k < 4; k++) q[k] += v[i + k] * sgn; }
    legMean[name + bone] = new THREE.Quaternion(q[0], q[1], q[2], q[3]).normalize();
  }
  const gaitKey = (rig, name) => (rig.char || (rig.glb ? 'glb' : 'rig')) + ':' + name;
  const naturalSpeed = (rig, name) => learned.get(gaitKey(rig, name)) || GAIT[name] || 2;
  // Swing each thigh further about its average direction: the same cadence covers more ground.
  function stride(rig) {
    const k = rig.strideK || 1, name = rig.loco; if (k < 1.02 || (name !== 'walk' && name !== 'run') || rig.curName !== name) return;
    for (const bone of ['LeftUpLeg', 'RightUpLeg']) { const b = rig.bones[bone], mean = legMean[name + bone]; if (!b || !mean) continue;
      _dq.copy(mean).invert().multiply(b.quaternion); if (_dq.w < 0) { _dq.x = -_dq.x; _dq.y = -_dq.y; _dq.z = -_dq.z; _dq.w = -_dq.w; }
      const half = Math.acos(Math.min(1, _dq.w)), sn = Math.sin(half); if (sn < 1e-4) continue; const h2 = half * k, r = Math.sin(h2) / sn; _dq.set(_dq.x * r, _dq.y * r, _dq.z * r, Math.cos(h2)); b.quaternion.copy(mean).multiply(_dq); }
  }
  // Watch the planted foot: how far it travels under the body per second of clip is this model's true stride speed.
  function measure(rig, S, dt) {
    const name = rig.loco; if ((name !== 'walk' && name !== 'run') || rig.curName !== name || !S.grounded || !(dt > 0) || dt > 0.1) { rig.gaitFoot = null; return; }
    const M = rig.glb && rig.glb.M, L = (M && (M.toeL || M.footL)) || rig.bones.LeftFoot, R = (M && (M.toeR || M.footR)) || rig.bones.RightFoot; if (!L || !R) return;
    L.getWorldPosition(_a); R.getWorldPosition(_b); const foot = _a.y < _b.y ? 0 : 1, apart = Math.abs(_a.y - _b.y), p = foot ? _b : _a; rig.root.worldToLocal(p); const sc = rig.root.scale.x || 1;
    const g = rig.gaitFoot, same = g && g.foot === foot && g.name === name;
    if (same && apart > 0.02) { g.dist += Math.hypot(p.x - g.x, p.z - g.z) * sc; g.time += dt * (rig.gaitScale || 1) * (rig.gaitGain || 1); g.x = p.x; g.z = p.z;
      if (g.time > 0.45) { const est = clamp(g.dist / g.time, 1.2, 3.4), key = gaitKey(rig, name), old = learned.get(key); learned.set(key, old ? old + (est - old) * 0.25 : (GAIT[name] + est) / 2); g.dist = 0; g.time = 0; } }
    else rig.gaitFoot = { foot, name, x: p.x, z: p.z, dist: same ? g.dist : 0, time: same ? g.time : 0 };
  }

  function end(rig) {
    const list = rig.motionBones, last = rig.motionLast; if (!list || !last) return;
    for (let i = 0, k = 0; i < list.length; i++, k += 4) { const q = list[i].quaternion; last[k] = q.x; last[k + 1] = q.y; last[k + 2] = q.z; last[k + 3] = q.w; }
    const p = rig.bones.Hips.position, k = list.length * 4; last[k] = p.x; last[k + 1] = p.y; last[k + 2] = p.z; rig.motionHas = true;
  }

  const _q = new THREE.Quaternion(), _e = new THREE.Euler(0, 0, 0, 'YXZ'), _d = new THREE.Vector3();
  // Rotate a bone in its parent's frame: +x leans forward, +y turns left, +z leans right.
  const turn = (bone, x, y, z) => { if (!bone) return; _e.set(x, y, z); _q.setFromEuler(_e); bone.quaternion.premultiply(_q); };
  // Lower the pelvis and fold the knees to match, so the feet stay on the floor.
  function crouch(rig, drop, liftL, liftR) {
    const B = rig.bones, bend = Math.acos(clamp(1 - Math.max(0, drop) / 0.9, 0.2, 1));
    B.Hips.position.y -= drop / (rig.root.scale.y || 1);
    for (const [side, lift] of [['Left', liftL || 0], ['Right', liftR || 0]]) { const a = bend + lift * 0.55; turn(B[side + 'UpLeg'], -a, 0, 0); turn(B[side + 'Leg'], a * 2 + lift * 0.35, 0, 0); turn(B[side + 'Foot'], -a - lift * 0.2, 0, 0); }
  }
  const body = (S, forward, up, side) => { const s = Math.sin(S.yaw), c = Math.cos(S.yaw); return _d.set(s * forward + c * side, up, c * forward - s * side); };

  // Being hit: the torso and head give way along the blow, the shoulders twist, the knees buckle, then everything recovers.
  function react(rig, S) {
    if (!(S.hurt > 0) || S.state === 'ko') { rig.hitWas = 0; return; }
    if (S.hurt > (rig.hitWas || 0) + 0.01) { rig.hitSide = Math.random() < 0.5 ? -1 : 1; rig.hitYaw = Math.hypot(S.vx || 0, S.vz || 0) > 0.2 ? angDiff(Math.atan2(S.vx, S.vz), S.yaw) : Math.PI; }
    rig.hitWas = S.hurt;
    const k = clamp(S.hurt / 0.35, 0, 1), e = Math.min(1, (0.35 - S.hurt) / 0.045) * k * (2 - k), B = rig.bones;
    const pitch = Math.cos(rig.hitYaw) * 0.36 * e, roll = -Math.sin(rig.hitYaw) * 0.3 * e, twist = rig.hitSide * 0.3 * e;
    turn(B.LowerBack, pitch * 0.5, 0, roll * 0.5); turn(B.Spine1, pitch * 0.6, twist, roll * 0.6); turn(B.Head, pitch * 0.9, -twist * 0.8, roll * 0.5);
    if (S.grounded) crouch(rig, 0.055 * e);
  }

  // Who is worth looking at: an opponent, whoever is standing close, or the player walking by.
  function lookTarget(rig, S) {
    if (S.target && S.target.state !== 'ko' && S.target.rig) return S.target;
    let best = null, bd = rig.loco === 'idle' ? 3.4 : 2.4;
    if (S === P) { if (!(S.fightT > 0)) return null; bd = 4; }
    for (const list of [enemies, CIVS]) for (const o of list) {
      if (o === S || o.hidden || o.state === 'ko' || !o.rig || !o.rig.root.visible || Math.abs((o.y || 0) - (S.y || 0)) > 2) continue;
      const d = Math.hypot(o.x - S.x, o.z - S.z); if (d < bd && d > 0.2) { bd = d; best = o; }
    }
    if (best || S === P) return best;
    return Math.hypot(P.x - S.x, P.z - S.z) < 7 && Math.abs(P.y - S.y) < 2.5 && !P.car ? P : null;
  }
  function life(rig, S, dt) {
    const B = rig.bones, T = rig.lifeT = (rig.lifeT || 0) + dt, seed = rig.lifeSeed === undefined ? (rig.lifeSeed = Math.random() * 100) : rig.lifeSeed;
    // how recently this character was trading blows
    if (S.atk || S.hurt > 0 || S.blocking) S.fightT = 2.4;
    else if (S !== P && S.target && S.target.state !== 'ko' && !S.armed && !(S.aimAmt > 0.05) && Math.hypot(S.target.x - S.x, S.target.z - S.z) < 3.2) S.fightT = Math.max(S.fightT || 0, 0.5);
    else S.fightT = Math.max(0, (S.fightT || 0) - dt);
    if (S.armed || S.aimAmt > 0.05 || (S === P && (P.car || P.flying))) S.fightT = 0;
    if (S.state === 'ko' || rig.curName === 'fall') return;
    const fighting = S.fightT > 0, still = S.grounded && !S.atk && !S.blocking && rig.loco === 'idle', seated = S.pose && S.pose !== 'dance';

    // breathing, heavier after a fight
    const breath = Math.sin(T * (fighting ? 3.3 : 1.55) + seed), amp = fighting ? 0.028 : 0.014;
    turn(B.Spine1, -breath * amp, 0, 0); turn(B.Neck1, breath * amp * 0.6, 0, 0);
    turn(B.LeftShoulder, 0, 0, breath * amp * 0.9); turn(B.RightShoulder, 0, 0, -breath * amp * 0.9);

    if (still && !S.pose) {
      if (rig.curName === 'stance') {                                     // on the balls of the feet, guard moving
        const bob = Math.sin(T * 6.4 + seed), sway = Math.sin(T * 2.1 + seed);
        B.Hips.position.y -= (0.012 + 0.012 * bob) / (rig.root.scale.y || 1); B.Hips.position.x += sway * 0.015 / (rig.root.scale.x || 1);
        turn(B.Spine1, 0.05, sway * 0.07, 0); turn(B.LeftArm, bob * 0.03, 0, 0); turn(B.RightArm, -bob * 0.03, 0, 0);
      } else {                                                           // standing: weight drifts from one leg to the other
        const w = Math.sin(T * 0.37 + seed) * Math.sin(T * 0.13 + seed * 2);
        B.Hips.position.x += w * 0.024 / (rig.root.scale.x || 1);
        turn(B.Hips, 0, 0, -w * 0.02); turn(B.LowerBack, 0, w * 0.02, w * 0.035); turn(B.Spine1, 0, w * 0.025, 0);
        turn(B.LeftArm, Math.sin(T * 0.5 + seed) * 0.02, 0, 0); turn(B.RightArm, Math.sin(T * 0.43 + seed * 3) * 0.02, 0, 0);
      }
    }

    // head and eyes: look at whoever matters, glance around when nobody does
    rig.lookAt = (rig.lookAt || 0) - dt;
    if (rig.lookAt <= 0) { rig.lookAt = 0.35 + Math.random() * 0.4; rig.lookWho = seated && S.pose !== 'drink' && S.pose !== 'sit' ? null : lookTarget(rig, S); }
    let yaw = 0, pitch = 0; const who = rig.lookWho;
    if (who) {
      const dx = who.x - S.x, dz = who.z - S.z, a = angDiff(Math.atan2(dx, dz), S.yaw);
      if (Math.abs(a) < 1.9) { yaw = clamp(a, -1.05, 1.05); pitch = clamp(-Math.atan2(((who.y || 0) + 1.6 * (who.scale || 1)) - ((S.y || 0) + 1.6 * (S.scale || 1)), Math.hypot(dx, dz) + 0.01), -0.4, 0.4); }
    } else if (still && S !== P) {
      rig.glance = (rig.glance || 0) - dt; if (rig.glance < -3 - (seed % 4)) { rig.glance = 1.2 + Math.random() * 1.4; rig.glanceYaw = (Math.random() - 0.5) * 1.3; }
      if (rig.glance > 0) yaw = rig.glanceYaw;
    }
    const reach = rig.loco === 'idle' ? 1 : 0.55, ease = damp(who && fighting ? 9 : 4.5, dt);
    rig.lookYaw = (rig.lookYaw || 0) + (yaw * reach - (rig.lookYaw || 0)) * ease; rig.lookPitch = (rig.lookPitch || 0) + (pitch * reach - (rig.lookPitch || 0)) * ease;
    if (rig.idleClip && rig.idleClip.startsWith('talk') && still && !rig.speaking && Math.sin(T * 0.9 + seed) > 0.45) rig.lookPitch += Math.max(0, Math.sin(T * 5.5)) * 0.012;   // listening: small nods
    if (Math.abs(rig.lookYaw) > 0.002 || Math.abs(rig.lookPitch) > 0.002) { turn(B.Spine1, 0, rig.lookYaw * 0.14, 0); turn(B.Neck1, rig.lookPitch * 0.4, rig.lookYaw * 0.34, 0); turn(B.Head, rig.lookPitch * 0.6, rig.lookYaw * 0.52, 0); }

    // a wave when the player walks up, from the characters inclined to
    if (S !== P && still && !S.pose && !fighting && !S.target && (seed % 3) < 1.1) {
      rig.waveWait = (rig.waveWait || 0) - dt;
      if (rig.waveWait <= 0 && who === P && Math.hypot(P.x - S.x, P.z - S.z) < 3 && Math.abs(rig.lookYaw) < 0.9) { rig.waveT = 1.6; rig.waveWait = 25 + Math.random() * 25; }
    }
    if (rig.waveT > 0) {
      rig.waveT -= dt; const k = Math.sin(clamp(rig.waveT / 1.6, 0, 1) * Math.PI), sweep = Math.sin(T * 9) * 0.3;
      rig.root.updateMatrixWorld(true);
      aimBone(rig, 'RightArm', 'RightForeArm', body(S, 0.25, 0.25, -0.9), k * 0.9); aimBone(rig, 'RightForeArm', 'RightHand', body(S, 0.2, 1, -0.15 + sweep), k * 0.92);
    }
  }

  /* Dancing: five moves on a shared 118 bpm beat. Each dancer strings them together in a different order,
     changing every eight beats and easing from one into the next. */
  const MOVES = 5, pose = new Float32Array(22), poseB = new Float32Array(22);
  // [0 hipX, 1 drop, 2 hipYaw, 3 spineRoll, 4 chestYaw, 5 headPitch, 6 headRoll, 7 liftL, 8 liftR, 9 unused, then four limb directions (forward, up, side): L arm, L forearm, R arm, R forearm]
  function move(o, i, ph) {
    const s = Math.sin(ph), dip = 0.5 - 0.5 * Math.cos(ph * 2); o.fill(0);
    const arms = (a, b, c, d, e, f, g, h, i2, j, k, l) => { o[10] = a; o[11] = b; o[12] = c; o[13] = d; o[14] = e; o[15] = f; o[16] = g; o[17] = h; o[18] = i2; o[19] = j; o[20] = k; o[21] = l; };
    if (i === 0) {          // two-step groove, elbows pumping
      o[0] = 0.05 * s; o[1] = 0.02 + 0.035 * dip; o[3] = -0.1 * s; o[4] = 0.18 * s; o[5] = 0.06 * dip; o[7] = Math.max(0, s) * 0.5; o[8] = Math.max(0, -s) * 0.5;
      arms(0.15 + 0.15 * s, -0.9, 0.28, 0.9, 0.35 + 0.3 * s, 0.05, 0.15 - 0.15 * s, -0.9, -0.28, 0.9, 0.35 - 0.3 * s, -0.05);
    } else if (i === 1) {   // hands in the air
      o[0] = 0.03 * s; o[1] = 0.05 * dip; o[3] = -0.06 * s; o[5] = -0.08; o[7] = o[8] = 0.15 * dip;
      arms(0.1, 0.85, 0.5 + 0.15 * s, 0.05, 1, 0.05 + 0.25 * s, 0.1, 0.85, -0.5 + 0.15 * s, 0.05, 1, -0.05 + 0.25 * s);
    } else if (i === 2) {   // slow hip sway, hands low
      o[0] = 0.085 * s; o[1] = 0.03; o[2] = 0.12 * s; o[3] = -0.2 * s; o[6] = 0.1 * s; o[4] = -0.1 * s;
      arms(0.05, -0.8, 0.45, 0.35, -0.6, -0.15 + 0.1 * s, 0.05, -0.8, -0.45, 0.35, -0.6, 0.15 + 0.1 * s);
    } else if (i === 3) {   // point to the sky, other hand on the hip, switching sides
      const side = Math.sin(ph / 2) >= 0 ? 1 : -1, hit = 0.75 + 0.25 * dip;
      o[0] = -0.05 * side; o[1] = 0.04 * dip; o[4] = 0.25 * side; o[3] = -0.08 * side; o[7] = side < 0 ? 0.35 * dip : 0; o[8] = side > 0 ? 0.35 * dip : 0; o[5] = -0.05;
      if (side > 0) arms(0.1, 0.75 * hit, 0.65, 0.1, 0.8, 0.6, 0, -0.7, -0.5, 0.3, -0.3, 0.5); else arms(0, -0.7, 0.5, 0.3, -0.3, -0.5, 0.1, 0.75 * hit, -0.65, 0.1, 0.8, -0.6);
    } else {                // step-touch with a clap
      o[0] = 0.07 * s; o[1] = 0.03 * dip; o[3] = -0.07 * s; o[7] = Math.max(0, -s) * 0.6; o[8] = Math.max(0, s) * 0.6; o[5] = 0.04 * dip;
      const open = 0.32 * (1 - dip); arms(0.35, -0.65, 0.3 + open, 0.8, 0.3, -0.35 + open, 0.35, -0.65, -0.3 - open, 0.8, 0.3, 0.35 - open);
    }
  }
  const pick = (bar, seed) => { const h = Math.sin(bar * 12.9898 + seed * 78.233) * 43758.5453; return Math.floor((h - Math.floor(h)) * MOVES); };
  function dance(rig, S) {
    const beats = performance.now() / 1000 * (118 / 60), seed = Math.floor((S.danceOff || rig.lifeSeed || 0) * 97) + 1, bar = Math.floor(beats / 8), ph = beats * Math.PI, B = rig.bones;
    move(pose, pick(bar, seed), ph);
    const x = clamp((beats % 8) - 7, 0, 1), mix = x * x * (3 - 2 * x);
    if (mix > 0) { move(poseB, pick(bar + 1, seed), ph); for (let i = 0; i < 22; i++) pose[i] += (poseB[i] - pose[i]) * mix; }
    B.Hips.position.x += pose[0] / (rig.root.scale.x || 1);
    turn(B.Hips, 0, pose[2], -pose[0] * 0.5); crouch(rig, pose[1], pose[7], pose[8]);
    turn(B.LowerBack, 0, 0, pose[3] * 0.5 + pose[0] * 0.5); turn(B.Spine1, 0, pose[4], pose[3] * 0.5); turn(B.Head, pose[5], -pose[4] * 0.5, pose[6]);
    rig.root.updateMatrixWorld(true);
    aimBone(rig, 'LeftArm', 'LeftForeArm', body(S, pose[10], pose[11], pose[12]), 0.95); aimBone(rig, 'LeftForeArm', 'LeftHand', body(S, pose[13], pose[14], pose[15]), 0.92);
    aimBone(rig, 'RightArm', 'RightForeArm', body(S, pose[16], pose[17], pose[18]), 0.95); aimBone(rig, 'RightForeArm', 'RightHand', body(S, pose[19], pose[20], pose[21]), 0.92);
  }
  return { ready: true, begin, end, locomotion, crouch, stride, measure, naturalSpeed, learned, react, life, dance, gaitPhase, gaitTime, move, pick };
})();
