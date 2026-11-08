// Extract data literals only, never execute the game or access browser saves.
const fs=require('fs'),vm=require('vm');const s=fs.readFileSync('index.html','utf8');
function literal(text,name){const start=text.indexOf('const '+name+' =');if(start<0)throw Error('Missing source literal '+name);let a=text.indexOf('[',start),depth=0,quote=null,escaped=false;for(let i=a;i<text.length;i++){const c=text[i];if(quote){if(escaped)escaped=false;else if(c==='\\')escaped=true;else if(c===quote)quote=null;continue;}if(c==='\''||c==='"'){quote=c;continue;}if(c==='[')depth++;if(c===']'&&!--depth)return vm.runInNewContext('('+text.slice(a,i+1)+')',{}, {timeout:100});}throw Error('Unclosed literal '+name);}
function data(id){const match=s.match(new RegExp('id="'+id+'">([\\s\\S]*?)</script>'));if(!match)throw Error('Missing '+id);return JSON.parse(match[1]);}
const pickups=s.slice(s.indexOf('(function placePickups()'));
const spots=literal(pickups,'spots'),roof=literal(pickups,'ROOF');
const extra=[[-26,-40,0,'ammo'],[26,40,0,'ammo'],[-78,60,0,'ammo'],[78,-60,0,'ammo'],[-60,-78,0,'ammo'],[60,78,0,'ammo']];
if(!pickups.includes('x + 7.5, z + 7.5')||!pickups.includes('i * 52 + sx * 15.3'))throw Error('Pickup source formula changed; re-audit extraction');
console.log(JSON.stringify({gangs:literal(s,'GANGS'),hatchNames:literal(s,'HATCH_NAMES'),hatches:literal(s.slice(s.indexOf('const HATCHES =')),'pts'),transit:data('transit-data'),extra:data('extra-data'),tower:data('tower-data'),pickups:spots.map(([i,j,sx,sz,id],index)=>({index,source:'spots',id,x:i*52+sx*15.3,z:j*52+sz*15.3,y:0})).concat(roof.map(([x,z,y,id],index)=>({index,source:'ROOF',id,x:x+1.5,z:z+1.5,y})),extra.map(([x,z,y,id],index)=>({index,source:'extra',id,x:x+7.5,z:z+7.5,y})))}));
