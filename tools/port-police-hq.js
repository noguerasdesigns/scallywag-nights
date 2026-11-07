// PortMiami is the operational home of police, allied agencies and their units.
const PORT_POLICE_HQ={name:'PortMiami Police Command',ready:false,allies:['cyborg','dea','fbi','ice','bondsman'],units:['Patrol','Tactical response','Cyborg units','Drones','Mechs','Warships'],facilities:[],respawn:null};
function policePortMember(actor){return !!actor&&(actor.police||PORT_POLICE_HQ.allies.includes(actor.char)||(actor===P&&PORT_POLICE_HQ.allies.includes(PLAY_AS)));}
function assignPortPoliceUnits(){if(!PORT_POLICE_HQ.ready)return;for(const actor of enemies.concat(COPS,RIOT.swat))if(policePortMember(actor)){actor.homeBase='portmiami-police';actor.baseRespawn=PORT_POLICE_HQ.respawn.slice();}for(const group of [DRONES,MECHS,WARSHIPS,CARS.filter(c=>c.police)])for(const unit of group){unit.homeBase='portmiami-police';unit.baseLocation=PORT_POLICE_HQ.respawn.slice();}}
function installPortPoliceHQ(port){
 if(PORT_POLICE_HQ.ready)return;
 const placed=new Set([...(geographicWorldActive()?BRICKELL_GEOGRAPHY.data.generatedPortLots||[]:[]),...port.root.children.filter(o=>o.name.startsWith('PortLot_')).map(o=>o.name.slice(8))]),lots=port.data.buildingPlacements.filter(l=>placed.has(l.id)).sort((a,b)=>Math.hypot(a.center[0]-port.data.spawn[0],a.center[1]-port.data.spawn[1])-Math.hypot(b.center[0]-port.data.spawn[0],b.center[1]-port.data.spawn[1]));
 if(!lots.length)throw Error('No existing port building is available for Police HQ');
 const names=['PortMiami Police Command','Allied Agency Headquarters','Mech Factory','Police Drone & Air Unit Staging'];
 PORT_POLICE_HQ.facilities=names.slice(0,lots.length).map((name,i)=>({name,x:lots[i].center[0],z:lots[i].center[1],lot:lots[i].id,type:'police',color:'#75b9ff',priority:85}));
 PORT_POLICE_HQ.respawn=port.data.spawn.slice();PORT_POLICE_HQ.ready=true;port.data.headquarters=PORT_POLICE_HQ;assignPortPoliceUnits();
 for(const facility of PORT_POLICE_HQ.facilities){const building=port.root.getObjectByName('PortLot_'+facility.lot);if(building)building.userData.facility={name:facility.name,faction:'Cyber Police',allies:PORT_POLICE_HQ.allies.slice()};}
}
CC_GAME.policeHeadquarters=()=>PORT_POLICE_HQ;
const spawnPoliceBeforePortHQ=spawnPolice;spawnPolice=function(){const result=spawnPoliceBeforePortHQ();assignPortPoliceUnits();return result;};

setInterval(assignPortPoliceUnits,1000);
