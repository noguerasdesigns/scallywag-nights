from pathlib import Path
import json,subprocess
R=Path(__file__).resolve().parents[3];s=subprocess.check_output(['git','show','7b894ae:index.html'],cwd=R).decode();patches=[]
def patch(a,b):
 global s
 assert s.count(a)==1,(a[:100],s.count(a));s=s.replace(a,b);patches.append({'before':a,'after':b})
meta="""const OT_BOYS_CAST=Object.freeze({otboy1:{name:'OT Boy 1',sex:'m',heightCm:178},otboy4:{name:'OT Boy 4',sex:'m',heightCm:178},otgirl2:{name:'OT Girl 2',sex:'f',heightCm:172},otgirl3:{name:'OT Girl 3',sex:'f',heightCm:172}});
for(const [id,entry]of Object.entries(OT_BOYS_CAST))CHAR_DB[id]={name:entry.name,real:'OT Boys · Overtown',group:'OT Boys',card:'',sex:entry.sex};
const OT_BOYS_ASSET_CACHE=new Map();
function loadOTBoysAsset(id){if(!OT_BOYS_CAST[id])return Promise.reject(Error('Unknown OT Boys model'));if(!OT_BOYS_ASSET_CACHE.has(id))OT_BOYS_ASSET_CACHE.set(id,loadGLBCharacter(CHAR_SRC(id),id).catch(e=>{OT_BOYS_ASSET_CACHE.delete(id);throw e;}));return OT_BOYS_ASSET_CACHE.get(id);}
"""
patch('const CHAR_SRC = id =>',meta+'const CHAR_SRC = id =>')
patch("!['blondie','coco','bobbybeyond','thaiky'].includes(name)","!['blondie','coco','bobbybeyond','thaiky','otboy1','otboy4','otgirl2','otgirl3'].includes(name)")
patch("'bobbybeyond','thaiky','cyborg']).has(name)","'bobbybeyond','thaiky','cyborg','otboy1','otboy4','otgirl2','otgirl3']).has(name)")
patch("'coco','bobbybeyond','thaiky']);","'coco','bobbybeyond','thaiky','otboy1','otboy4','otgirl2','otgirl3']);")
patch("'ofmodel2','ofmodel3','blondie','coco']);","'ofmodel2','ofmodel3','blondie','coco','otgirl2','otgirl3']);")
patch("importedBodyAssets.set(url,loadGLBCharacter(url,id).catch", "importedBodyAssets.set(url,(OT_BOYS_CAST[id]?loadOTBoysAsset(id):loadGLBCharacter(url,id)).catch")
old="function heightBaseCm(recipe){return recipe.fromCast==='bully'?210:recipe.fromCast==='cyborg'?205:recipe.sex==='f'?165:178;}";new="function heightBaseCm(recipe){return ({otgirl2:172,otgirl3:172})[recipe.fromCast]||(recipe.fromCast==='bully'?210:recipe.fromCast==='cyborg'?205:recipe.sex==='f'?165:178);}"
patch(old,new)
height="(recipe.height||1)*(recipe.fromCast==='bully'?210:recipe.fromCast==='cyborg'?205:recipe.sex==='f'?165:178)";patch(height,"(recipe.height||1)*heightBaseCm(recipe)")
ui=subprocess.check_output(['git','show','7b894ae:tools/creator/cc-ui.js'],cwd=R).decode();assert ui.count(old)==1 and ui.count(height)==1;ui=ui.replace(old,new).replace(height,"(recipe.height||1)*heightBaseCm(recipe)");(R/'tools/creator/cc-ui.js').write_text(ui)
pick="for(const e of enemies){if(!e.char||e.hidden||e.deletedCast||!e.rig.root.visible||Math.hypot(e.x-P.x,e.z-P.z)>100)continue;const h=shieldHeight(e)";replacement="for(const e of enemies.concat(window.OT_BOYS_RESIDENTS?.list()||[])){if(!e.char||e.hidden||e.deletedCast||!e.rig.root.visible||Math.hypot(e.x-P.x,e.z-P.z)>100)continue;const h=shieldHeight(e)";patch(pick,replacement)
placement=subprocess.check_output(['git','show','7b894ae:tools/character-placement.js'],cwd=R).decode();assert placement.count(pick)==1;(R/'tools/character-placement.js').write_text(placement.replace(pick,replacement))
module=(R/'tools/ot-boys.js').read_text();patch('window.streetDemo = {',module+'\nwindow.streetDemo = {')
(R/'index.html').write_text(s);(R/'tools/characters/ot-boys/runtime-patches.json').write_text(json.dumps(patches,indent=2)+'\n');print('Integrated four imported character identities, exact source preservation, editable names, shared asset loads and local OT residents')
