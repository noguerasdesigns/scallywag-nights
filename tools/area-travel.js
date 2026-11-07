// Two-way area transfer until the continuous mainland road migration is validated.
const AREA_TRAVEL={brickell:null,port:null,busy:false};
const areaTravelButton=document.createElement('button');areaTravelButton.id='areaTravelButton';areaTravelButton.textContent='Travel to PortMiami';document.body.appendChild(areaTravelButton);
const travelStyle=document.createElement('style');travelStyle.textContent='#areaTravelButton{position:fixed;left:20px;top:154px;z-index:5;padding:8px 11px;border:1px solid #506878;border-radius:4px;background:#101d29e8;color:#dceef5;cursor:pointer}body.in-menu #areaTravelButton{display:none}#areaTravelButton:disabled{opacity:.6;cursor:wait}';document.head.appendChild(travelStyle);
function areaTravelSnapshot(){return {x:P.x,y:P.y,z:P.z,yaw:P.yaw};}
async function travelBetweenCityAndPort(){
 if(SCALLY_SHUTTLE.riding||AREA_TRAVEL.busy||game.state!=='playing'||window.CC_OPEN||cityMap.open||inventoryDialog.open)return;
 if(P.inside){showBanner('City travel','Step outside the building first');return;}
 AREA_TRAVEL.busy=true;areaTravelButton.disabled=true;
 try{
  const leavingPort=PORT_GEOGRAPHY.active;
  if(P.car)exitCar();if(HELI.on){showBanner('City travel','Land and leave the helicopter first');return;}
  if(!leavingPort){AREA_TRAVEL.brickell=areaTravelSnapshot();areaTravelButton.textContent='Connecting to PortMiami…';await buildPortMiami();PORT_GEOGRAPHY.active=true;}
  else{if(geographicLayoutRequested())await buildGeographicBrickell();AREA_TRAVEL.port=P.grounded&&!P.flying?areaTravelSnapshot():null;PORT_GEOGRAPHY.active=false;}
  const saved=leavingPort?AREA_TRAVEL.brickell:AREA_TRAVEL.port;
  const fallback=leavingPort?(BRICKELL_GEOGRAPHY.ready?{x:BRICKELL_GEOGRAPHY.data.spawn[0],z:BRICKELL_GEOGRAPHY.data.spawn[1],y:0,yaw:0}:{x:0,z:0,y:0,yaw:0}):{x:PORT_GEOGRAPHY.data.spawn[0],z:PORT_GEOGRAPHY.data.spawn[1],y:.04,yaw:0};
  const target=saved||fallback;if(BRICKELL_GEOGRAPHY.ready){await streamBrickell(target.x,target.z);updateGeographicInfill(target.x,target.z);}Object.assign(P,{x:target.x,z:target.z,y:groundAt(target.x,target.z,Math.max(1,target.y||0)),yaw:target.yaw||0,vx:0,vz:0,vy:0,ax:0,az:0,flying:false,grounded:true,atk:null,aiming:false});rig.root.visible=true;rig.root.position.set(P.x,P.y,P.z);rig.root.rotation.x=0;cam.focus.set(P.x,P.y+1.4,P.z);camera.position.set(P.x+8,P.y+6,P.z+10);WEAPON.mouseFire=false;WEAPON.mouseAim=false;
  PORT_GEOGRAPHY.active=!leavingPort;const destination=leavingPort?'Brickell':'PortMiami';const nextURL=new URL(location.href);if(leavingPort)nextURL.searchParams.delete('area');else nextURL.searchParams.set('area','port');history.replaceState(null,'',nextURL.pathname+nextURL.search);showBanner(destination,'City transfer complete · use Travel to return');
 }catch(error){showBanner('City travel unavailable',error.message);}finally{AREA_TRAVEL.busy=false;areaTravelButton.disabled=false;updateAreaTravelButton();}
}
function updateAreaTravelButton(){if(AREA_TRAVEL.busy)return;areaTravelButton.textContent=PORT_GEOGRAPHY.active?'Travel to Brickell':'Travel to PortMiami';}
areaTravelButton.onclick=travelBetweenCityAndPort;CC_GAME.travelBetweenCityAndPort=travelBetweenCityAndPort;setInterval(updateAreaTravelButton,250);
