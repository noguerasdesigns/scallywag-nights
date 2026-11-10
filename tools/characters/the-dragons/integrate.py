from pathlib import Path
import json,subprocess
R=Path(__file__).resolve().parents[3];base='ad705fb';s=subprocess.check_output(['git','show',base+':index.html'],cwd=R).decode();patches=[]
def patch(a,b):
 global s
 assert s.count(a)==1,(a[:70],s.count(a));s=s.replace(a,b);patches.append({'before':a,'after':b})
meta="""const THE_DRAGONS_CAST=Object.freeze({dragon1:{name:'Dragon 1',sex:'m',heightCm:178},dragon2:{name:'Dragon 2',sex:'f',heightCm:172},dragon3:{name:'Dragon 3',sex:'m',heightCm:178},dragon4:{name:'Dragon 4',sex:'m',heightCm:178}});
for(const [id,entry]of Object.entries(THE_DRAGONS_CAST))CHAR_DB[id]={name:entry.name,real:'The Dragons · Northern map edge',group:'The Dragons',card:'',sex:entry.sex};
const THE_DRAGONS_ASSET_CACHE=new Map();
function loadDragonsAsset(id){if(!THE_DRAGONS_CAST[id])return Promise.reject(Error('Unknown Dragons model'));if(!THE_DRAGONS_ASSET_CACHE.has(id))THE_DRAGONS_ASSET_CACHE.set(id,loadGLBCharacter(CHAR_SRC(id),id).catch(e=>{THE_DRAGONS_ASSET_CACHE.delete(id);throw e;}));return THE_DRAGONS_ASSET_CACHE.get(id);}
"""
patch('const CHAR_SRC = id =>',meta+'const CHAR_SRC = id =>')
for a in ["'dog3','dog4'].includes(name)","'dog3','dog4']).has(name)"]:
 patch(a,a.replace("'dog4'","'dog4','dragon1','dragon2','dragon3','dragon4'"))
line=next(l for l in s.splitlines() if l.startswith('const IMPORTED_CHARACTER_IDS='));patch(line,line.replace("'dog4']","'dog4','dragon1','dragon2','dragon3','dragon4']"))
line=next(l for l in s.splitlines() if "'ofmodel2','ofmodel3','blondie','coco','otgirl2','otgirl3','ochoking2','ochoking3'" in l);patch(line,line.replace("'ochoking3']","'ochoking3','dragon2']"))
patch('THE_DOGS_CAST[id]?loadDogsAsset(id):','THE_DRAGONS_CAST[id]?loadDragonsAsset(id):THE_DOGS_CAST[id]?loadDogsAsset(id):')
old='ochoking2:172,ochoking3:172})[recipe.fromCast]';new='ochoking2:172,ochoking3:172,dragon2:172})[recipe.fromCast]';patch(old,new)
ui=subprocess.check_output(['git','show',base+':tools/creator/cc-ui.js'],cwd=R).decode();assert ui.count(old)==1;(R/'tools/creator/cc-ui.js').write_text(ui.replace(old,new))
pick='window.THE_DOGS_RESIDENTS?.list()||[])';replacement='window.THE_DOGS_RESIDENTS?.list()||[],window.THE_DRAGONS_RESIDENTS?.list()||[])';patch(pick,replacement)
placement=subprocess.check_output(['git','show',base+':tools/character-placement.js'],cwd=R).decode();assert placement.count(pick)==1;(R/'tools/character-placement.js').write_text(placement.replace(pick,replacement))
patch('window.streetDemo = {',(R/'tools/the-dragons.js').read_text()+'\nwindow.streetDemo = {');(R/'index.html').write_text(s);(R/'tools/characters/the-dragons/runtime-patches.json').write_text(json.dumps(patches,indent=2)+'\n');print('Integrated four Dragons; all other runtime bytes preserved')
