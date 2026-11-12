/* First-person controller: the feel layer on top of the game's one player controller (stepPlayer) and one camera
   (updateCamera). It adds no second movement loop. In first person the body faces where you look, movement is snappy
   and strafes, C or Ctrl crouches, and the camera gets a steadied eye, a small head bob, strafe roll, a landing dip and
   a sprint field of view. Footsteps follow the distance actually walked and the surface underfoot, in either view.
   Every number is in FP.CFG; [ and ] change mouse sensitivity in play. FP.selfTest() is the repeatable check. */
const FP = (() => {
  const CFG = {
    sens: 1,            // mouse sensitivity multiplier ([ and ] in play, remembered)
    smooth: 0,          // 0 = raw mouse; up to 0.9 eases the look
    accel: 15, decel: 17, airControl: 0.4,   // snappier than third person
    crouchSpeed: 1.9, crouchDrop: 0.5,       // m/s and metres the eye lowers
    sprintForward: 0.35,                     // how far forward the stick must be to sprint
    bob: 1, roll: 1, landDip: 1,             // scale the head bob, strafe roll and landing compression (0 turns one off)
    sprintFov: 7, baseFov: 72,
    eyeEase: 14,                             // how quickly the eye follows the animated head (lower = steadier)
    footsteps: 1
  };
  try { const s = parseFloat(localStorage.getItem('sn-fp-sens')); if (s > 0.2 && s < 4) CFG.sens = s; } catch (e) { /* storage unavailable */ }
  const S = { eye: new THREE.Vector3(), ready: false, bob: 0, bobAmt: 0, roll: 0, dip: 0, dipV: 0, crouch: 0, sprint: 0, stepDist: 0, foot: 0, wasGrounded: true, lookX: 0, lookY: 0, airT: 0 };
  const active = () => !!(cam.fp && !P.car && !P.flying && !P.jailT && !(typeof HELI !== 'undefined' && HELI.on) && !(typeof TR !== 'undefined' && TR.ride));
  const crouching = () => active() && (keys.KeyC || keys.ControlLeft || keys.ControlRight) && P.grounded && P.state === 'ok';

  // ---- movement: called from stepPlayer, which stays the only place the player is moved ----
  let _cfg = null; const bind = cfg => { _cfg = cfg; };                    // the game's own CFG: speeds stay defined in one place
  function gait(inp, sprinting) {
    if (crouching()) return CFG.crouchSpeed;
    if (sprinting && inp.z > CFG.sprintForward) return _cfg.sprintSpeed;
    return keys.AltLeft ? _cfg.walkSpeed : _cfg.jogSpeed;                 // jog at once: no tap-to-walk ramp behind a gun
  }
  const rate = has => has ? CFG.accel : CFG.decel;

  // ---- look ----
  function mouse(dx, dy) {                                               // returns nothing; feeds look() directly or eased
    if (CFG.smooth > 0 && active()) { S.lookX += dx * CFG.sens; S.lookY += dy * CFG.sens; return; }
    look(dx * (active() ? CFG.sens : 1), dy * (active() ? CFG.sens : 1));
  }
  function sensitivity(step) {
    CFG.sens = Math.round(clamp(CFG.sens * (step > 0 ? 1.1 : 1 / 1.1), 0.25, 3.5) * 100) / 100; try { localStorage.setItem('sn-fp-sens', String(CFG.sens)); } catch (e) { /* storage unavailable */ }
    if (typeof showBanner === 'function') showBanner('Mouse sensitivity ' + CFG.sens.toFixed(2), '[ lower   ] higher');
  }

  // ---- camera: called from the first-person branch of updateCamera with the head position ----
  function eye(dt, head, sy, cy) {
    if (CFG.smooth > 0 && (S.lookX || S.lookY)) { const k = 1 - Math.pow(CFG.smooth, dt * 60), ax = S.lookX * k, ay = S.lookY * k; S.lookX -= ax; S.lookY -= ay; look(ax, ay); }
    const spd = Math.hypot(P.vx, P.vz), t = clamp(spd / _cfg.sprintSpeed, 0, 1), k = damp(CFG.eyeEase, dt);
    // The animated head carries mocap wobble; the eye follows its offset from the body, eased, so the view is steady.
    const ox = head.x - P.x, oy = head.y - P.y, oz = head.z - P.z;
    if (!S.ready || Math.abs(S.eye.y - oy) > 1.2) { S.eye.set(ox, oy, oz); S.ready = true; }
    S.eye.x += (ox - S.eye.x) * k; S.eye.z += (oz - S.eye.z) * k; S.eye.y += (oy - S.eye.y) * damp(CFG.eyeEase * 0.8, dt);
    S.crouch += ((crouching() ? 1 : 0) - S.crouch) * damp(11, dt); P.crouch = S.crouch;
    // head bob: driven by distance covered, so it stops when you stop and never drifts out of step with the feet
    S.bob += spd * dt * (P.grounded ? 1 : 0) * 2.1; S.bobAmt += ((P.grounded ? t : 0) - S.bobAmt) * damp(8, dt);
    const ads = P.ads || 0, calm = (1 - 0.85 * ads) * CFG.bob, bobY = Math.sin(S.bob * 2) * 0.016 * S.bobAmt * calm, bobX = Math.cos(S.bob) * 0.011 * S.bobAmt * calm;
    // landing: a spring pushed down by the fall speed, then recovers
    S.dipV += (-S.dip * 90 - S.dipV * 13) * dt; S.dip += S.dipV * dt;
    // roll into strafes and turns
    const strafe = (P.vx * cy - P.vz * sy) / _cfg.sprintSpeed, wantRoll = (-strafe * 0.028 - clamp(P.turnRate || 0, -3, 3) * 0.0035) * CFG.roll * (1 - 0.8 * ads); S.roll += (wantRoll - S.roll) * damp(9, dt);
    head.set(P.x + S.eye.x + cy * bobX, P.y + S.eye.y + bobY + S.dip * CFG.landDip, P.z + S.eye.z - sy * bobX);
    S.sprint += ((spd > _cfg.jogSpeed * 1.15 && !ads ? clamp((spd - _cfg.jogSpeed) / (_cfg.sprintSpeed - _cfg.jogSpeed), 0, 1) : 0) - S.sprint) * damp(6, dt);
    return CFG.baseFov + CFG.sprintFov * S.sprint;
  }
  const roll = () => S.roll;
  function landed(vy) { if (vy < -2.5) { S.dipV = Math.max(-1.6, vy * 0.11); sound('land', clamp(-vy / 12, 0.25, 1)); } }
  function jumped() { sound('jump', 0.6); }

  // ---- footsteps: synthesised per surface, a little different every time ----
  function surface() {
    if (P.inside) return P.inside.kind === 'lobby' || P.inside.kind === 'hospital' ? 'tile' : P.inside.kind === 'arcade' ? 'carpet' : 'wood';
    if (typeof TOWER !== 'undefined' && TOWER && P.y > TOWER.deck - 2) { const p = TOWER.pool; if (p && P.x > p[0] && P.x < p[1] && P.z > p[2] && P.z < p[3] && P.y < TOWER.deck - 0.2) return 'water'; return 'wood'; }
    if (P.y > 3) return 'metal';                                         // rail decks, stairs and roofs
    return typeof onRoad === 'function' && onRoad(P.x, P.z, -0.4) ? 'asphalt' : 'concrete';
  }
  function sound(kind, vol) {
    if (!CFG.footsteps || !SFX.ctx || !SFX.noise) return; const v = vol * 0.5 * (0.85 + Math.random() * 0.3), p = 0.88 + Math.random() * 0.24;
    if (kind === 'jump') { SFX.noise(0.09, 0.1 * v, 1800 * p, 0.8, 'bandpass'); return; }
    if (kind === 'land') { SFX.tone(95 * p, 45, 0.16, 'sine', 0.5 * v); SFX.noise(0.14, 0.3 * v, 700 * p, 0.7); return; }
    if (kind === 'asphalt') { SFX.noise(0.07, 0.2 * v, 950 * p, 0.7); SFX.tone(85 * p, 55, 0.05, 'sine', 0.16 * v); }
    else if (kind === 'concrete') { SFX.noise(0.055, 0.2 * v, 1700 * p, 0.9, 'bandpass'); SFX.tone(110 * p, 70, 0.04, 'sine', 0.1 * v); }
    else if (kind === 'wood') { SFX.tone(150 * p, 80, 0.07, 'triangle', 0.3 * v); SFX.noise(0.05, 0.12 * v, 650 * p, 0.8); }
    else if (kind === 'metal') { SFX.noise(0.09, 0.14 * v, 2700 * p, 5, 'bandpass'); SFX.tone(430 * p, 310, 0.09, 'triangle', 0.1 * v); }
    else if (kind === 'tile') { SFX.noise(0.035, 0.2 * v, 3200 * p, 1.2, 'highpass'); SFX.tone(190 * p, 120, 0.03, 'sine', 0.08 * v); }
    else if (kind === 'carpet') { SFX.noise(0.08, 0.1 * v, 420 * p, 0.6); }
    else if (kind === 'water') { SFX.noise(0.2, 0.22 * v, 750 * p, 1.1, 'bandpass'); SFX.noise(0.12, 0.1 * v, 2600 * p, 0.8, 'highpass', 0.03); }
  }
  function steps(dt) {                                                   // on foot, in either view
    const onFoot = !P.car && !P.flying && !P.jailT && P.state === 'ok', spd = Math.hypot(P.vx, P.vz);
    if (!active() && S.crouch > 0) { S.crouch = Math.max(0, S.crouch - dt * 6); P.crouch = S.crouch; S.ready = false; }   // standing back up when you leave first person
    if (!onFoot || !P.grounded || spd < 0.6) { S.stepDist = Math.min(S.stepDist, 0.4); return; }
    S.stepDist += spd * dt; const stride = 0.62 + 0.11 * spd;            // longer steps at speed: about 0.85 m walking, 1.35 m sprinting
    if (S.stepDist >= stride) { S.stepDist -= stride; S.foot ^= 1; sound(surface(), clamp(0.35 + spd / 9, 0.3, 1) * (S.crouch > 0.5 ? 0.45 : 1)); }
  }

  // ---- interaction: in first person a door must be in front of you, not merely near ----
  function facing(x, z, cone = 0.2) { const dx = x - P.x, dz = z - P.z, d = Math.hypot(dx, dz) || 1; return d < 0.5 || (-Math.sin(cam.yaw) * dx - Math.cos(cam.yaw) * dz) / d > cone; }

  // ---- the repeatable check: the same inputs at 30, 60 and 120 frames a second must give the same motion ----
  function selfTest() {
    const keep = { x: P.x, y: P.y, z: P.z, vx: P.vx, vz: P.vz, vy: P.vy, yaw: P.yaw, hold: P.hold, grounded: P.grounded, camYaw: cam.yaw, fp: cam.fp, keys: Object.assign({}, keys), inside: P.inside };
    const out = { rates: {} }, clear = () => { for (const k of ['KeyW', 'KeyA', 'KeyS', 'KeyD', 'ShiftLeft', 'KeyC', 'ControlLeft', 'Space', 'ArrowUp', 'ArrowDown', 'ArrowLeft', 'ArrowRight']) keys[k] = false; };
    const grid = !(typeof geographicLayoutRequested === 'function' && geographicLayoutRequested()), spot = grid ? [-PITCH / 2, -100] : [P.x, P.z], ahead = grid ? Math.PI : cam.yaw;   // a clear run down the middle of a road
    for (const hz of [30, 60, 120]) {
      const dt = 1 / hz, run = (secs, fn) => { for (let i = 0, n = Math.round(secs * hz); i < n; i++) { if (fn) fn(i * dt); stepPlayer(dt); } }, r = {};
      const reset = () => { clear(); cam.fp = true; cam.yaw = ahead; P.inside = null; P.x = spot[0]; P.z = spot[1]; P.vx = P.vz = P.vy = 0; P.yaw = ahead + Math.PI; P.hold = 0; P.grounded = true; P.y = grid ? 0 : P.y; P.y = groundAt(P.x, P.z, P.y + 0.5); };
      reset(); keys.KeyW = true; run(1.5); r.jog = +Math.hypot(P.vx, P.vz).toFixed(2); r.jogDist = +Math.hypot(P.x - spot[0], P.z - spot[1]).toFixed(2);
      keys.ShiftLeft = true; run(1.5); r.sprint = +Math.hypot(P.vx, P.vz).toFixed(2);
      const sx = P.x, sz = P.z; clear(); let stopT = 0; run(1.5, t => { if (!stopT && Math.hypot(P.vx, P.vz) < 0.2) stopT = t; }); r.stopDist = +Math.hypot(P.x - sx, P.z - sz).toFixed(2); r.stopTime = +stopT.toFixed(2);
      reset(); keys.KeyD = true; run(1.2); r.strafe = +Math.hypot(P.vx, P.vz).toFixed(2); r.strafeFacing = +Math.abs(angDiff(P.yaw, cam.yaw + Math.PI)).toFixed(3);
      reset(); keys.KeyW = true; run(1.2); cam.yaw = ahead + Math.PI; let turnT = 0; const v0x = P.vx, v0z = P.vz; run(1.2, t => { if (!turnT && P.vx * v0x + P.vz * v0z < -0.8 * (v0x * v0x + v0z * v0z)) turnT = t; }); r.turn180 = +turnT.toFixed(2);
      reset(); const y0 = P.y; let apex = 0, air = 0; jumpBuf = 0.12; jumpHeld = true; run(1.4, () => { apex = Math.max(apex, P.y - y0); if (!P.grounded) air += dt; }); jumpHeld = false; r.jumpApex = +apex.toFixed(2); r.airTime = +air.toFixed(2);
      reset(); keys.KeyW = true; keys.KeyC = true; run(1.2); r.crouch = +Math.hypot(P.vx, P.vz).toFixed(2);
      out.rates[hz] = r;
    }
    const a = out.rates[30], b = out.rates[120]; out.worstDrift = 0; for (const k in a) { const d = Math.abs(a[k] - b[k]) / Math.max(0.5, Math.abs(b[k])); if (d > out.worstDrift) { out.worstDrift = +d.toFixed(3); out.worstKey = k; } }
    out.pass = out.worstDrift < 0.08;
    clear(); Object.assign(keys, keep.keys); cam.fp = keep.fp; cam.yaw = keep.camYaw; P.inside = keep.inside; P.x = keep.x; P.y = keep.y; P.z = keep.z; P.vx = keep.vx; P.vz = keep.vz; P.vy = keep.vy; P.yaw = keep.yaw; P.hold = keep.hold; P.grounded = keep.grounded; jumpBuf = 0;
    return out;
  }
  addEventListener('keydown', e => { if (!e.repeat && active() && (e.code === 'BracketLeft' || e.code === 'BracketRight') && game.state === 'playing') sensitivity(e.code === 'BracketRight' ? 1 : -1); });
  return { CFG, S, bind, active, crouching, gait, rate, mouse, sensitivity, eye, roll, landed, jumped, steps, surface, sound, facing, selfTest };
})();
FP.bind(CFG);
