from pathlib import Path
import json,subprocess
R=Path(__file__).resolve().parents[3];base='4e4f6d1';s=subprocess.check_output(['git','show',base+':index.html'],cwd=R).decode();patches=[];ui=subprocess.check_output(['git','show',base+':tools/creator/cc-ui.js'],cwd=R).decode();creator=[]
def patch(a,b):
 global s
 assert s.count(a)==1,(a[:80],s.count(a));s=s.replace(a,b);patches.append({'before':a,'after':b})
def uiPatch(a,b):
 global ui
 assert ui.count(a)==1,(a[:80],ui.count(a));ui=ui.replace(a,b);creator.append({'before':a,'after':b});patch(a,b)
meta="""CHAR_DB.dex={name:'Dex',real:'Rogue · Solo missions · Night wanderer',group:'No group',roleId:'rogue',card:'',sex:'m'};
let dexAssetPromise=null;function loadDexAsset(){if(!dexAssetPromise)dexAssetPromise=loadGLBCharacter(CHAR_SRC('dex'),'dex').catch(e=>{dexAssetPromise=null;throw e;});return dexAssetPromise;}
"""
patch('const CHAR_SRC = id =>',meta+'const CHAR_SRC = id =>')
for a in ["'outlander3','outlander4'].includes(name)","'outlander3','outlander4']).has(name)"]:
 patch(a,a.replace("'outlander4'","'outlander4','dex'"))
line=next(l for l in s.splitlines()if l.startswith('const IMPORTED_CHARACTER_IDS='));patch(line,line.replace("'outlander4']","'outlander4','dex']"))
patch('THE_OUTLANDERS_CAST[id]?loadOutlandersAsset(id):',"id==='dex'?loadDexAsset():THE_OUTLANDERS_CAST[id]?loadOutlandersAsset(id):")
patch('classId:value.classId, sex:female.has(id)', 'classId:value.classId, roleId:value.roleId||null, sex:female.has(id)')
# New role editing is independent of existing combat classes.
needle='<div class="ccscroll"><div class="ccrow"><label>Class</label>'
role='<div class="ccscroll"><div class="ccrow"><label>Role</label><select data-character-role'+"${cur.fromCast==='dex'?' disabled':''}"+' style="width:100%;background:#11131c;color:#fff;border:1px solid var(--line);border-radius:8px;padding:7px"><option value="">Standard</option><option value="rogue"'+"${cur.fromCast==='dex'||cur.roleId==='rogue'?' selected':''}"+'>Rogue</option></select><p class="ccnote">Rogues work alone: no crew, solo missions.</p></div><div class="ccrow"><label>Class</label>'
uiPatch(needle,role)
uiPatch('<select data-group style=', '<select data-group'+"${cur.fromCast==='dex'||cur.roleId==='rogue'?' disabled':''}"+' style=')
uiPatch("const out = JSON.parse(JSON.stringify(r)); const sl", "const out = JSON.parse(JSON.stringify(r));if(out.fromCast==='dex')out.roleId='rogue';if(out.roleId==='rogue')delete out.group; const sl")
needle="    if (t.hasAttribute('data-character-class'))"
uiPatch(needle,"    if(t.hasAttribute('data-character-role')){cur.roleId=t.value||undefined;if(cur.roleId==='rogue')delete cur.group;renderPanel();msg('Role changed. Press Save to keep it.');return;}\n"+needle)
# Exclude crewless roles from both custom and built-in crew assignment lists.
needle="}).sort((a, b) => (a.name || '').localeCompare(b.name || ''));"
# Exact source snippets differ in the two editors; modify their complete lines only.
for line in ui.splitlines():
 if ('const mine = Object.values(loadMine()).concat(' in line or '<div class="ccrow"><label>Assign characters' in line):
  target='.sort((a, b) =>' if '.sort((a, b) =>' in line else '.sort((a,b)=>'
  filtered=".filter(r=>!(window.CC_GAME&&CC_GAME.isRogueCharacter&&CC_GAME.isRogueCharacter(r.fromCast||'cc_'+r.id,r)))"+target
  uiPatch(line,line.replace(target,filtered))
patch('window.streetDemo = {',(R/'tools/dex-rogue.js').read_text()+'\nwindow.streetDemo = {')
(R/'index.html').write_text(s);(R/'tools/creator/cc-ui.js').write_text(ui);(R/'tools/characters/dex/runtime-patches.json').write_text(json.dumps(patches,indent=2)+'\n');(R/'tools/characters/dex/creator-patches.json').write_text(json.dumps(creator,indent=2)+'\n');print('Dex integrated with independent Rogue role, crew exclusion and bounded night controller')
