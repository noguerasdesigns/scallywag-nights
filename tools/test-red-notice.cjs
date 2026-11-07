const fs=require('node:fs'),vm=require('node:vm'),assert=require('node:assert/strict');
const s=fs.readFileSync('index.html','utf8');const P={},ctx={P,PLAY_AS:'finley',CAST_AFFILIATIONS:{finley:'red-notice',fi:'red-notice',spy:'red-notice'},game:{mode:'roam'},showBanner(){throw Error('Covert member was exposed');}};
vm.createContext(ctx);vm.runInContext(s.match(/function isRedNoticeActor\(actor\)\{[^\n]+/)[0]+'\n'+s.match(/function makeWanted\(why\) \{[^\n]+/)[0],ctx);
for(const id of ['finley','fi','spy']){ctx.PLAY_AS=id;vm.runInContext("makeWanted('Assault')",ctx);assert(!P.wanted);assert(vm.runInContext('isRedNoticeActor({char:PLAY_AS})',ctx));}
ctx.CAST_AFFILIATIONS.fi=null;ctx.PLAY_AS='fi';assert(!vm.runInContext('isRedNoticeActor(P)',ctx),'edited membership respected');
assert(s.includes("if (isRedNoticeActor(e) || e.role !== 'wander'"));assert(s.includes("P.trespassT > 2.5 && !isRedNoticeActor(P)"));
console.log('Red Notice: all three members anonymous, NPC/player trespass exemption, membership edits respected.');
