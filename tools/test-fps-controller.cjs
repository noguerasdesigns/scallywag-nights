'use strict';
// First-person controller: the inlined block matches its source and is wired into the one player step and camera.
const fs=require('fs'),path=require('path'),assert=require('assert');
const html=fs.readFileSync(path.join(__dirname,'../index.html'),'utf8'),src=fs.readFileSync(path.join(__dirname,'fps-controller.js'),'utf8');
const a=html.indexOf('// ==== FP CONTROLLER BEGIN'),b=html.indexOf('// ==== FP CONTROLLER END');
assert(a>0&&b>a&&html.slice(html.indexOf('\n',a)+1,b)===src,'first-person controller source is inlined');
new Function(src.replace('FP.bind(CFG);',''));
for(const hook of ['const fp = FP.active(); if (fp) gait = FP.gait(inp, sprinting);','let rate = fp ? FP.rate(has)','angDiff(cam.yaw + Math.PI, P.yaw) * damp(26, dt)','FP.jumped(); }','if (!wasGrounded) FP.landed(P.vy);','(vy0 + P.vy) * 0.5 * dt','(pvx + P.vx) * 0.5 * dt','const fpBase = FP.eye(dt, hp, sy, cy);','camera.rotateZ(FP.roll());','FP.mouse(e.movementX * k, e.movementY * k)','MOTION.crouch(rig, P.crouch * FP.CFG.crouchDrop, 0, 0)','FP.steps(sdt);','!FP.facing(nearDoor.x, nearDoor.z)','noise, tone,'])assert(html.includes(hook),hook+' hook');
for(const k of ['function selfTest()','for (const hz of [30, 60, 120])','sn-fp-sens',"'asphalt'","'concrete'","'metal'","'wood'","'water'",'function facing('])assert(src.includes(k),k+' in controller');
assert.strictEqual((html.match(/function stepPlayer\(/g)||[]).length,1,'one player controller');assert.strictEqual((html.match(/function updateCamera\(/g)||[]).length,1,'one camera');
console.log('First-person controller checks passed: one controller, one camera, hooks, surfaces and the self-test are in place.');
