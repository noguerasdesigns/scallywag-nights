from pathlib import Path
import json,subprocess
R=Path(__file__).resolve().parents[3];base='51f4974';s=subprocess.check_output(['git','show',base+':index.html'],cwd=R).decode();patches=[]
def patch(a,b):
 global s
 assert s.count(a)==1,(a[:70],s.count(a));s=s.replace(a,b);patches.append({'before':a,'after':b})
meta="""const THE_DOGS_CAST=Object.freeze({dog1:{name:'Dog 1',sex:'m',heightCm:178},dog2:{name:'Dog 2',sex:'m',heightCm:178},dog3:{name:'Dog 3',sex:'m',heightCm:178},dog4:{name:'Dog 4',sex:'m',heightCm:178}});
for(const [id,entry]of Object.entries(THE_DOGS_CAST))CHAR_DB[id]={name:entry.name,real:'The Dogs · Downtown',group:'The Dogs',card:'',sex:entry.sex};
const THE_DOGS_ASSET_CACHE=new Map();
function loadDogsAsset(id){if(!THE_DOGS_CAST[id])return Promise.reject(Error('Unknown Dogs model'));if(!THE_DOGS_ASSET_CACHE.has(id))THE_DOGS_ASSET_CACHE.set(id,loadGLBCharacter(CHAR_SRC(id),id).catch(e=>{THE_DOGS_ASSET_CACHE.delete(id);throw e;}));return THE_DOGS_ASSET_CACHE.get(id);}
"""
patch('const CHAR_SRC = id =>',meta+'const CHAR_SRC = id =>')
for a in ["'ochoking3','ochoking4'].includes(name)","'ochoking3','ochoking4']).has(name)"]:
 patch(a,a.replace("'ochoking4'","'ochoking4','dog1','dog2','dog3','dog4'"))
line=next(l for l in s.splitlines() if l.startswith('const IMPORTED_CHARACTER_IDS='));patch(line,line.replace("'ochoking4']","'ochoking4','dog1','dog2','dog3','dog4']"))
patch('OCHO_KINGS_CAST[id]?loadOchoKingsAsset(id):OT_BOYS_CAST[id]?loadOTBoysAsset(id):loadGLBCharacter(url,id)','THE_DOGS_CAST[id]?loadDogsAsset(id):OCHO_KINGS_CAST[id]?loadOchoKingsAsset(id):OT_BOYS_CAST[id]?loadOTBoysAsset(id):loadGLBCharacter(url,id)')
pick='(window.OT_BOYS_RESIDENTS?.list()||[]).concat(window.OCHO_KINGS_RESIDENTS?.list()||[])';replacement='(window.OT_BOYS_RESIDENTS?.list()||[]).concat(window.OCHO_KINGS_RESIDENTS?.list()||[],window.THE_DOGS_RESIDENTS?.list()||[])';patch(pick,replacement)
placement=subprocess.check_output(['git','show',base+':tools/character-placement.js'],cwd=R).decode();assert placement.count(pick)==1;(R/'tools/character-placement.js').write_text(placement.replace(pick,replacement))
patch('window.streetDemo = {',(R/'tools/the-dogs.js').read_text()+'\nwindow.streetDemo = {');(R/'index.html').write_text(s);(R/'tools/characters/the-dogs/runtime-patches.json').write_text(json.dumps(patches,indent=2)+'\n');print('Integrated four Dogs; all other runtime bytes preserved')
