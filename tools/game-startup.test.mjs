import { test } from 'node:test';
import assert from 'node:assert/strict';
import vm from 'node:vm';
import { readFileSync } from 'node:fs';
const html = readFileSync(new URL('../index.html',import.meta.url),'utf8');
const start=html.indexOf('let startingRun = false;'), end=html.indexOf('function startRunReady()',start);
assert.ok(start>=0 && end>start,'startup guard must be integrated');
const guard=html.slice(start,end);
test('does not start or reset gameplay before assets and geography are ready', async()=>{
 let release, starts=0, geoCalls=0;
 const button={textContent:'EXPLORE',disabled:false,setAttribute(){},removeAttribute(){}};
 const ctx=vm.createContext({document:{getElementById:()=>button},SFX:{init(){}},
  CYBER:{city:{},street:{}},TW:{root:{}},performance:{now:()=>0},setTimeout,
  geographicLayoutRequested:()=>true,buildGeographicBrickell:()=>{geoCalls++;return new Promise(r=>release=r);},
  startRunReady:()=>{starts++;ctx.game.state='playing';},game:{state:'menu'},console});
 vm.runInContext(guard,ctx);
 const first=ctx.startRun(); await Promise.resolve();
 assert.equal(button.disabled,true);assert.equal(starts,0);assert.equal(geoCalls,1);
 await ctx.startRun(); assert.equal(geoCalls,1,'double click must not queue another start');
 release();await first;assert.equal(starts,1);assert.equal(button.disabled,false);
});
test('asset errors leave menu recoverable without starting a broken world',async()=>{
 let starts=0, reported='';
 const button={textContent:'EXPLORE',disabled:false,setAttribute(){},removeAttribute(){}};
 const status={textContent:''};
 const ctx=vm.createContext({document:{getElementById:id=>id==='playBtn'?button:status},SFX:{init(){}},
  CYBER:{city:{},street:{}},TW:{root:{}},performance:{now:()=>0},setTimeout,
  geographicLayoutRequested:()=>true,buildGeographicBrickell:()=>Promise.reject(new Error('offline')),
  startRunReady:()=>starts++,game:{state:'menu'},console:{error:(_,e)=>{reported=e.message;}}});
 vm.runInContext(guard,ctx);await ctx.startRun();
 assert.equal(starts,0);assert.equal(button.disabled,false);assert.equal(button.textContent,'RETRY EXPLORE');
 assert.equal(status.textContent,'offline');assert.equal(reported,'offline');
});
