// Injected into save-isolated QA only. Production has no import of this file.
window.__p4q={
 async initialize(area='Brickell'){
  if(area==='Legacy'){game.state='paused';this.area=area;return;}
  for(let i=0;i<600&&(!BRICKELL_GEOGRAPHY.ready||skydeckSpawnPromise||!TW.root);i++)await new Promise(r=>setTimeout(r,100));
  if(!BRICKELL_GEOGRAPHY.ready||skydeckSpawnPromise)throw Error('bootstrap-incomplete');game.state='paused';
  // Freeze the existing initial quality for matched QA; never lower DPR, FX, shadows or renderer quality.
  adaptRenderScale=()=>{};setHour(13);ENV.speed=0;ENV.weather='rain';ENV.next=1e9;updateEnv(0,performance.now()/1000);
  this.area=area;const p=area==='Downtown'?[2782,-701]:[2596,485];await streamBrickell(...p);updateGeographicInfill(...p);this.place(...p);this.fixCamera();
  const original=renderFrame;renderer.info.autoReset=false;renderFrame=t=>{renderer.info.reset();this.fixCamera();return original(t);};
 },
 fixCamera(){if(this.area==='Legacy')return;const p=this.area==='Downtown'?[2783,7,-687]:[2590,8,485],target=this.area==='Downtown'?[2769.75,1,-701]:[2595,1,454];if(!this.interacting){camera.position.set(...p);camera.lookAt(...target);}},
 place(x,z){const y=CC_GAME.portGroundAt(x,z,.06);if(y===null||y<-.01||y>.31)throw Error('unsupported-player-staging:'+JSON.stringify({x,z,y}));Object.assign(P,{x,y,z,vx:0,vy:0,vz:0,flying:false,grounded:true});rig.root.position.set(x,y,z);cam.focus.set(x,y+1.4,z);cam.fp=false;cam.lastLook=performance.now()/1000;},
 play(){game.state='playing';},pause(){game.state='paused';},tick(){GEOGRAPHIC_NPC_PILOT.step(.05,performance.now()/1000);},
 get routes(){return window.__p4routes;},
 stats(){const data=CC_GAME.populationPilotStats();return {...data,roots:scene.children.filter(o=>o.userData.geographicNpcPilot).map(o=>({id:o.userData.populationSlot,visible:o.visible})),bodies:[...this.routes].filter(([id,r])=>r.state.body).map(([id,r])=>({id,h:r.state.body.h})),private:qaPilotResources(),world:phase1cStats(),player:{x:P.x,y:P.y,z:P.z,vx:P.vx,vz:P.vz},flags:{NPCS_ENABLED,VEHICLES_ENABLED},d3Registered:this.routes.has('D3')};},
 async streamFault(value,area='Brickell'){const key=area==='Downtown'?'11_-3.json':'10_1.json',group=await BRICKELL_GEOGRAPHY.chunks.get(key);if(!group)throw Error('missing-test-cell');group.userData.surfacesReady=!value;this.tick();},
 approach(id,side){const r=this.routes.get(id),a=r.state.actor,w=r.state.walker.state,[A,B]=r.spec.route,ux=(B[0]-A[0])/20,uz=(B[1]-A[1])/20,sign=side==='front'?1:-1,offset=side==='side'?[uz*3,-ux*3]:[ux*w.direction*3*sign,uz*w.direction*3*sign];this.place(a.x+offset[0],a.z+offset[1]);this.interacting=true;cam.fp=true;cam.yaw=Math.atan2(offset[0],offset[1]);cam.pitch=0;cam.lastLook=performance.now()/1000;keys.KeyW=true;},
 release(){keys.KeyW=false;keys.ShiftLeft=false;this.interacting=false;},
 async leave(){this.release();const point=this.area==='Downtown'?[2982,-701]:[2800,485];await streamBrickell(...point);this.place(...point);this.tick();},
 async return(){const point=this.area==='Downtown'?[2782,-701]:[2596,485];await streamBrickell(...point);updateGeographicInfill(...point);this.place(...point);this.play();},
 requestState(){return [...this.routes].map(([id,r])=>({id,epoch:r.state.epoch,pending:r.state.pending,actor:!!r.state.actor,body:!!r.state.body}));}
};
