from pathlib import Path
import json,subprocess
R=Path(__file__).resolve().parents[3];base='d1ed83b';s=subprocess.check_output(['git','show',base+':index.html'],cwd=R).decode();patches=[]
def patch(a,b):
 global s
 assert s.count(a)==1,(a[:70],s.count(a));s=s.replace(a,b);patches.append({'before':a,'after':b})
meta="""const OCHO_KINGS_CAST=Object.freeze({ochoking1:{name:'Ocho King 1',sex:'m',heightCm:178},ochoking2:{name:'Ocho King 2',sex:'f',heightCm:172},ochoking3:{name:'Ocho King 3',sex:'f',heightCm:172},ochoking4:{name:'Ocho King 4',sex:'m',heightCm:178}});
for(const [id,entry]of Object.entries(OCHO_KINGS_CAST))CHAR_DB[id]={name:entry.name,real:'Ocho Kings · Little Havana',group:'Ocho Kings',card:'',sex:entry.sex};
const OCHO_KINGS_ASSET_CACHE=new Map();
function loadOchoKingsAsset(id){if(!OCHO_KINGS_CAST[id])return Promise.reject(Error('Unknown Ocho Kings model'));if(!OCHO_KINGS_ASSET_CACHE.has(id))OCHO_KINGS_ASSET_CACHE.set(id,loadGLBCharacter(CHAR_SRC(id),id).catch(e=>{OCHO_KINGS_ASSET_CACHE.delete(id);throw e;}));return OCHO_KINGS_ASSET_CACHE.get(id);}
"""
patch('const CHAR_SRC = id =>',meta+'const CHAR_SRC = id =>')
for a in ["'otgirl2','otgirl3'].includes(name)","'otgirl2','otgirl3']).has(name)"]:
 patch(a,a.replace("'otgirl2','otgirl3'","'otgirl2','otgirl3','ochoking1','ochoking2','ochoking3','ochoking4'"))
line=next(l for l in s.splitlines() if l.startswith('const IMPORTED_CHARACTER_IDS='));patch(line,line.replace("'otgirl3']","'otgirl3','ochoking1','ochoking2','ochoking3','ochoking4']"))
line=next(l for l in s.splitlines() if "'ofmodel2','ofmodel3','blondie','coco','otgirl2','otgirl3'" in l);patch(line,line.replace("'otgirl3']","'otgirl3','ochoking2','ochoking3']"))
patch('OT_BOYS_CAST[id]?loadOTBoysAsset(id):loadGLBCharacter(url,id)','OCHO_KINGS_CAST[id]?loadOchoKingsAsset(id):OT_BOYS_CAST[id]?loadOTBoysAsset(id):loadGLBCharacter(url,id)')
old='({otgirl2:172,otgirl3:172})[recipe.fromCast]';new='({otgirl2:172,otgirl3:172,ochoking2:172,ochoking3:172})[recipe.fromCast]';patch(old,new)
ui=subprocess.check_output(['git','show',base+':tools/creator/cc-ui.js'],cwd=R).decode();assert ui.count(old)==1;(R/'tools/creator/cc-ui.js').write_text(ui.replace(old,new))
pick='window.OT_BOYS_RESIDENTS?.list()||[]';replacement='(window.OT_BOYS_RESIDENTS?.list()||[]).concat(window.OCHO_KINGS_RESIDENTS?.list()||[])';patch(pick,replacement)
placement=subprocess.check_output(['git','show',base+':tools/character-placement.js'],cwd=R).decode();assert placement.count(pick)==1;(R/'tools/character-placement.js').write_text(placement.replace(pick,replacement))
patch('window.streetDemo = {',(R/'tools/ocho-kings.js').read_text()+'\nwindow.streetDemo = {');(R/'index.html').write_text(s);(R/'tools/characters/ocho-kings/runtime-patches.json').write_text(json.dumps(patches,indent=2)+'\n')
print('Integrated four Ocho Kings skins; existing OT Boys and unrelated runtime preserved')
