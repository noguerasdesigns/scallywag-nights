import { test } from 'node:test';
import assert from 'node:assert/strict';
import vm from 'node:vm';
import { readFileSync } from 'node:fs';
const html=readFileSync(new URL('../index.html',import.meta.url),'utf8');
const start=html.indexOf('let startingRun = false;'),end=html.indexOf('function startRunReady()',start);
assert.ok(start>=0&&end>start,'startup guard must be integrated');
const guard=html.slice(start,end);
test('waits for core assets, suppresses duplicate starts and starts exactly once',async()=>{
 let release,starts=0;
 const button={textContent:'EXPLORE',disabled:false,setAttribute(){},removeAttribute(){}};
 const ctx=vm.createContext({document:{getElementById:()=>button},SFX:{init(){}},
  CYBER:{city:null,street:{}},TW:{root:{}},performance:{now:()=>0},
  setTimeout:resolve=>{release=()=>{ctx.CYBER.city={};resolve();};},
  startRunReady:()=>{starts++;ctx.game.state='playing';},game:{state:'menu'},console});
 vm.runInContext(guard,ctx);
 const first=ctx.startRun();await Promise.resolve();
 assert.equal(button.disabled,true);assert.equal(starts,0);
 await ctx.startRun();assert.equal(starts,0);
 release();await first;assert.equal(starts,1);assert.equal(button.disabled,false);
 assert.equal(button.textContent,'EXPLORE');
});
test('timeout leaves menu retryable without starting an unloaded world',async()=>{
 let starts=0,time=0;
 const button={textContent:'EXPLORE',disabled:false,setAttribute(){},removeAttribute(){}};
 const status={textContent:''};
 const ctx=vm.createContext({document:{getElementById:id=>id==='playBtn'?button:status},SFX:{init(){}},
  CYBER:{city:null,street:{}},TW:{root:{}},performance:{now:()=>time+=130000},setTimeout,
  startRunReady:()=>starts++,game:{state:'menu'},console:{error(){}}});
 vm.runInContext(guard,ctx);await ctx.startRun();
 assert.equal(starts,0);assert.equal(button.disabled,false);assert.equal(button.textContent,'RETRY EXPLORE');
 assert.match(status.textContent,/taking too long/);
 ctx.CYBER.city={};await ctx.startRun();assert.equal(starts,1,'retry works once assets arrive');
});
