"""Embed the opt-in playtest adapters and record exact preservation edits."""
from pathlib import Path
import json,subprocess
R=Path(__file__).resolve().parents[2];D=Path(__file__).parent
s=subprocess.check_output(['git','show','91d2acc:index.html'],cwd=R).decode();journal=[]
def replace(before,after):
 global s
 assert s.count(before)==1,repr(before[:180]);s=s.replace(before,after);journal.append({'before':before,'after':after})
replace('const NPCS_ENABLED=false, VEHICLES_ENABLED=false;',"const NPCS_ENABLED=false, VEHICLES_ENABLED=false;\nconst CITY_PLAYTEST_REQUESTED=new URLSearchParams(location.search).get('cityPlaytest')==='on'&&geographicLayoutRequested();")
replace("const CHAR_SRC = id => ['blondie','coco'].includes(id)?", "const CHAR_SRC = id => CITY_PLAYTEST_REQUESTED&&['bully','blondie','coco'].includes(id)?'models/animated-skydeck/'+id+'.glb':['blondie','coco'].includes(id)?")
replace('  if(e.commandManaged)return;\n  if(characterPlacementStep(e))return;', '  if(e.commandManaged)return;\n  if(e.cityPatrol)return;\n  if(cityPlaytestActive()&&e.skydeckTarget&&stepSkydeckDefender(e,dt))return;\n  if(stepPlaytestDeck(e,dt))return;\n  if(characterPlacementStep(e))return;')
replace("enemies.filter(e => e.state !== 'ko' && !e.transitRide && !e.hidden", "enemies.filter(e => !e.cityPatrol && !e.deckActivity && e.state !== 'ko' && !e.transitRide && !e.hidden")
replace('if(NPCS_ENABLED){updateCharacterRespawns(dt);updateSkydeckDefense();}', 'if(NPCS_ENABLED)updateCharacterRespawns(dt);if(NPCS_ENABLED||cityPlaytestActive())updateSkydeckDefense();')
replace('if(NPCS_ENABLED||e.skydeckResident||activePoliceWarActor(e))(e.gang', 'if(!e.cityPatrol&&(NPCS_ENABLED||e.skydeckResident||activePoliceWarActor(e)))(e.gang')
replace('  updateStreetLife(sdt, now);\n  if(!SCALLY_SHUTTLE.riding)separate();','  updateStreetLife(sdt, now);updateCityPlaytest(sdt,now);\n  if(!SCALLY_SHUTTLE.riding)separate();')
replace('!e.skydeckResident&&!e.commandManaged&&!activePoliceWarActor(e)', '!e.skydeckResident&&!e.commandManaged&&!e.cityPatrol&&!activePoliceWarActor(e)') if s.count('!e.skydeckResident&&!e.commandManaged&&!activePoliceWarActor(e)')==1 else None
for a,b in [('if(e.rig&&!e.skydeckResident&&!e.commandManaged&&!activePoliceWarActor(e))','if(e.rig&&!e.skydeckResident&&!e.commandManaged&&!e.cityPatrol&&!activePoliceWarActor(e))'),('if(!NPCS_ENABLED&&!e.skydeckResident&&!e.commandManaged&&!activePoliceWarActor(e))','if(!NPCS_ENABLED&&!e.skydeckResident&&!e.commandManaged&&!e.cityPatrol&&!activePoliceWarActor(e))')]:
 if a in s:replace(a,b)
replace("  document.body.classList.toggle('playing-hud', st === 'playing' || st === 'paused');","  document.body.classList.toggle('playing-hud', st === 'playing' || st === 'paused');\n  liveCameraButton.hidden=st!=='playing'||!!window.CC_OPEN;")
replace('mapTerritories,BUILDINGS.length,CC_GAME.geographicMapRevision','mapTerritories,!!CITY_PLAYTEST.territories,BUILDINGS.length,CC_GAME.geographicMapRevision')
replace('if(mapTerritories)for(const g of GANGS)', 'if(mapTerritories&&!drawPlaytestTerritories(a,point))for(const g of GANGS)')
replace('if(mapTerritories&&scale<1.6){c.font=', 'if(mapTerritories&&scale<1.6&&!drawPlaytestTerritoryLabels(c,point,reserve,w,h)){c.font=')
replace(" try{const save=JSON.parse(localStorage.getItem(POLICE_WORLD.storageKey)||'null');", " seedPlaytestDronePatrols(command);\n try{const save=JSON.parse(localStorage.getItem(POLICE_WORLD.storageKey)||'null');")
replace('if((box.h||0)<.4)continue;const t=box.storeShape?','if(box.cityPatrol||(box.h||0)<.4)continue;const t=box.storeShape?')
replace('a===P||NPCS_ENABLED||a.skydeckResident','a===P||NPCS_ENABLED||a.skydeckResident||a.cityPatrol')
replace('if (b.h > STEP && x > b.x0 - 0.5','if (!b.cityPatrol && b.h > STEP && x > b.x0 - 0.5')
replace('function inSolid(x, y, z) { for (const b of solids) if (y < b.h','function inSolid(x, y, z) { for (const b of solids) if (!b.cityPatrol && y < b.h')
replace('function solidAt(x, y, z) { for (const b of solids) if (b.h > 0','function solidAt(x, y, z) { for (const b of solids) if (!b.cityPatrol && b.h > 0')
for name in ['ot-boys','ocho-kings','the-dogs','the-dragons','the-outlanders']:
 source=(R/'tools'/f'{name}.js').read_text();before=' function tick(dt,now){';pos=source.index(before);a=source[pos:source.index('\n',pos)+1]+source[source.index('\n',pos)+1:source.index('\n',source.index('\n',pos)+1)];replace(a,a.replace(before,before+"\n  if(cityPlaytestActive()&&CITY_PLAYTEST.graph){if(actors.size||eligible){eligible=false;releaseAll();}return;}"))
# Loading an embedded script is deliberately synchronous with the existing engine module.
replace('window.streetDemo = {','// Begin geographic city playtest.\n'+'\n'.join((D/p).read_text()for p in ['navigation.js','skydeck.js','runtime.js','police.js','ui.js'])+'// End geographic city playtest.\nwindow.streetDemo = {')
(R/'index.html').write_text(s);(D/'runtime-patches.json').write_text(json.dumps(journal,indent=2)+'\n')
