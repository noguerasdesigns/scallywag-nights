from pathlib import Path
import json,subprocess
R=Path(__file__).resolve().parents[3];base='6b07139';s=subprocess.check_output(['git','show',base+':index.html'],cwd=R).decode();patches=[]
def patch(a,b):
 global s
 assert s.count(a)==1,(a[:70],s.count(a));s=s.replace(a,b);patches.append({'before':a,'after':b})
meta="""const THE_OUTLANDERS_CAST=Object.freeze({outlander1:{name:'Outlander 1',sex:'m',heightCm:178},outlander2:{name:'Outlander 2',sex:'m',heightCm:178},outlander3:{name:'Outlander 3',sex:'f',heightCm:172},outlander4:{name:'Outlander 4',sex:'f',heightCm:172}});
for(const [id,entry]of Object.entries(THE_OUTLANDERS_CAST))CHAR_DB[id]={name:entry.name,real:'The Outlanders · No exclusive territory',group:'The Outlanders',card:'',sex:entry.sex};
const THE_OUTLANDERS_ASSET_CACHE=new Map();
function loadOutlandersAsset(id){if(!THE_OUTLANDERS_CAST[id])return Promise.reject(Error('Unknown Outlanders model'));if(!THE_OUTLANDERS_ASSET_CACHE.has(id))THE_OUTLANDERS_ASSET_CACHE.set(id,loadGLBCharacter(CHAR_SRC(id),id).catch(e=>{THE_OUTLANDERS_ASSET_CACHE.delete(id);throw e;}));return THE_OUTLANDERS_ASSET_CACHE.get(id);}
"""
patch('const CHAR_SRC = id =>',meta+'const CHAR_SRC = id =>')
for a in ["'dragon3','dragon4'].includes(name)","'dragon3','dragon4']).has(name)"]:
 patch(a,a.replace("'dragon4'","'dragon4','outlander1','outlander2','outlander3','outlander4'"))
line=next(l for l in s.splitlines() if l.startswith('const IMPORTED_CHARACTER_IDS='));patch(line,line.replace("'dragon4']","'dragon4','outlander1','outlander2','outlander3','outlander4']"))
line=next(l for l in s.splitlines() if "'ofmodel2','ofmodel3','blondie','coco','otgirl2','otgirl3','ochoking2','ochoking3','dragon2'" in l);patch(line,line.replace("'dragon2']","'dragon2','outlander3','outlander4']"))
patch('THE_DRAGONS_CAST[id]?loadDragonsAsset(id):','THE_OUTLANDERS_CAST[id]?loadOutlandersAsset(id):THE_DRAGONS_CAST[id]?loadDragonsAsset(id):')
old='dragon2:172})[recipe.fromCast]';new='dragon2:172,outlander3:172,outlander4:172})[recipe.fromCast]';patch(old,new)
ui=subprocess.check_output(['git','show',base+':tools/creator/cc-ui.js'],cwd=R).decode();assert ui.count(old)==1;(R/'tools/creator/cc-ui.js').write_text(ui.replace(old,new))
pick='window.THE_DRAGONS_RESIDENTS?.list()||[])';replacement='window.THE_DRAGONS_RESIDENTS?.list()||[],window.THE_OUTLANDERS_RESIDENTS?.list()||[])';patch(pick,replacement)
placement=subprocess.check_output(['git','show',base+':tools/character-placement.js'],cwd=R).decode();assert placement.count(pick)==1;(R/'tools/character-placement.js').write_text(placement.replace(pick,replacement))
patch('window.streetDemo = {',(R/'tools/the-outlanders.js').read_text()+'\nwindow.streetDemo = {');(R/'index.html').write_text(s);(R/'tools/characters/the-outlanders/runtime-patches.json').write_text(json.dumps(patches,indent=2)+'\n');print('Integrated four Outlanders; all other runtime bytes preserved')
