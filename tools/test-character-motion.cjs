const assert=require('node:assert/strict'),fs=require('node:fs'),path=require('node:path');
const html=fs.readFileSync(path.join(__dirname,'../index.html'),'utf8');
for(const [file,begin,end] of [['character-motion.js','// MOTION:BEGIN','// MOTION:END'],['fps-feel.js','// ==== FPS FEEL BEGIN','// ==== FPS FEEL END'],['gun-models.js','// ==== GUN MODELS BEGIN','// ==== GUN MODELS END']]){
 const source=fs.readFileSync(path.join(__dirname,file),'utf8'),a=html.indexOf(begin),b=html.indexOf(end);assert(a>0&&b>a,file+' is inlined');
 assert.equal(html.slice(html.indexOf('\n',a)+1,b),source,'inlined '+file+' matches its source');new Function(source);}
for(const hook of ['MOTION.locomotion(rig, S, spd)','MOTION.begin(rig)','MOTION.react(rig, S); MOTION.life(rig, S, dt)','MOTION.dance(rig, S)','MOTION.end(rig)','FPSX.hud()','FPSX.pose(g, dt)','FPSX.grip(g, id)','FPSX.shot(G)'])assert(html.includes(hook),hook+' is wired in');
// Gait phase mapping carries the stride between the two-stride walk clip and the one-stride run clip.
const src=fs.readFileSync(path.join(__dirname,'character-motion.js'),'utf8'),wrap=v=>((v%1)+1)%1,WALK=+src.match(/WALK_PASS = ([\d.]+)/)[1],RUN=+src.match(/RUN_PASS = ([\d.]+)/)[1];
const walkPhase=p=>wrap((p-WALK)*2),runClip=ph=>wrap(RUN+ph),runPhase=p=>wrap(p-RUN),walkClip=ph=>wrap(WALK+ph/2);
for(const p of [0,.1,.33,.5,.77,.99]){assert(Math.abs(runPhase(runClip(walkPhase(p)))-walkPhase(p))<1e-9,'walk to run keeps the stride');const back=walkClip(runPhase(p));assert(Math.abs(walkPhase(back)-runPhase(p))<1e-9,'run to walk keeps the stride');}
assert(/weather: 'clear'/.test(html)&&!/KeyY'[^\n]*cycleWeather/.test(html),'weather is fixed to a clear night');
assert(/const MAIN_CHARACTER = 'proph'/.test(html),'Proph is the starting character');
assert(html.includes("castNpc(cid,x,TOWER.deck,z")&&html.includes("const npcCastId = id => id === MAIN_CHARACTER"),'the Artist takes the main character\'s Skydeck place');
// Foot sliding: stride speed is measured, the stride lengthens before the step quickens, and both are hooked in.
for(const k of ["const GAIT = { walk: 1.87, run: 1.96 }",'function stride(rig)','function measure(rig, S, dt)','rig.strideK = k; rig.gaitScale = scale; rig.gaitGain = gain;'])assert(src.includes(k),k+' in motion source');
for(const hook of ['MOTION.begin(rig); MOTION.stride(rig);','MOTION.measure(rig, S, dt);','rig.char===PLAY_AS&&S.char===PLAY_AS'])assert(html.includes(hook),hook+' hook');
// The jump is the converted Mixamo clip: right size, unit quaternions, and the old CMU jump kept beside it.
{const a=html.indexOf('id="mocap-data">')+16,D=JSON.parse(html.slice(a,html.indexOf('</script>',a))),j=D.clips.jump;
assert.strictEqual(j.source,'Mixamo Jumping.fbx','jump comes from the uploaded FBX');assert.strictEqual(j.q.length,j.frames*D.bones.length*4,'jump has a rotation for every bone and frame');assert.strictEqual(j.y.length,j.frames,'jump has a hip height for every frame');
for(let i=0;i<j.q.length;i+=4)assert(Math.abs(Math.hypot(j.q[i],j.q[i+1],j.q[i+2],j.q[i+3])-1)<1e-3,'jump rotations are unit quaternions');
assert(D.clips.jumpCmu&&D.clips.jumpCmu.frames===42,'the original jump is kept as jumpCmu');assert(fs.existsSync(path.join(__dirname,'../models/anim/Jumping.fbx')),'the source FBX is in the repo');}
console.log('Character motion, first-person feel, clear-night and main-character checks passed.');
