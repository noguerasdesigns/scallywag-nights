// Expandable city map: vector rendering stays sharp while panning and zooming.
const cityMap=document.createElement('dialog');cityMap.id='cityMap';cityMap.setAttribute('aria-label','Explore city map');
cityMap.innerHTML='<header><h2>BRICKELL · DOWNTOWN · PORTMIAMI</h2><button data-map="in" aria-label="Zoom in">+</button><button data-map="out" aria-label="Zoom out">−</button><button data-map="you">Your location</button><button data-map="reset">Whole city</button><button data-map="close">Close ✕</button></header><p>Drag to explore · Scroll to zoom · Click a place for details</p><canvas aria-label="Interactive city map"></canvas><footer>Select a landmark or building.</footer>';
document.body.appendChild(cityMap);
const mapStyle=document.createElement('style');mapStyle.textContent='#statusMap{pointer-events:auto;cursor:pointer}#statusMap:focus-visible{outline:2px solid #00f0ff}#cityMap{width:min(1100px,94vw);height:85vh;max-width:96vw;padding:0;border:1px solid #405368;color:#e9f6ff;background:#0a101b;z-index:50}#cityMap::backdrop{background:#03060bd9}#cityMap[open]{display:flex;flex-direction:column}#cityMap header{display:flex;flex-wrap:wrap;align-items:center;gap:8px;padding:12px}#cityMap h2{font:700 20px sans-serif;margin:0 auto 0 0}#cityMap button{padding:8px 12px;background:#182637;border:1px solid #48607a;color:white;cursor:pointer}#cityMap p,#cityMap footer{font:13px sans-serif;margin:0;padding:8px 12px;color:#a8c5dd}#cityMap canvas{flex:1;min-height:0;width:100%;touch-action:none;cursor:grab}';document.head.appendChild(mapStyle);
const mapCanvas=cityMap.querySelector('canvas'),mapContext=mapCanvas.getContext('2d');
let mapView={x:330,z:-140,zoom:1},mapPreviousState=null,mapDrag=null,mapMoved=false;
function cityMapPoints(){return [{name:'Your location',x:P.x,z:P.z,color:'#00f0ff'},{name:'Calle Ocho Hospital',x:HOSPITAL.x,z:HOSPITAL.z,color:'#67ffc3'},...MIAMI_MAP.places,...MIAMI_MAP.links.map(link=>({name:link.name,x:link.points[Math.floor(link.points.length/2)][0],z:link.points[Math.floor(link.points.length/2)][1],color:link.color})),...DOORS.filter(d=>!['lobby','skydeck','tower'].includes(d.kind)&&!/(scallywag|skydeck)/i.test(d.word||'')).map(d=>({name:d.word||d.kind||'Building',x:d.x,z:d.z,color:'#adc5e2'}))];}
function cityMapTransform(){const w=mapCanvas.clientWidth,h=mapCanvas.clientHeight;return {w,h,scale:Math.min(w/1350,h/1120)*mapView.zoom};}
function renderCityMap(){
 if(!cityMap.open)return;
 const {w,h,scale}=cityMapTransform(),pr=Math.min(devicePixelRatio||1,2);mapCanvas.width=Math.round(w*pr);mapCanvas.height=Math.round(h*pr);
 const c=mapContext;c.setTransform(pr,0,0,pr,0,0);c.fillStyle='#112f48';c.fillRect(0,0,w,h);
 const point=(x,z)=>[w/2+(x-mapView.x)*scale,h/2+(z-mapView.z)*scale];
 drawMiamiGeography(c,point,scale);
 c.strokeStyle='#445065';c.lineWidth=Math.max(2,5*scale);
 for(const r of ROAD_LINES){let [x,y]=point(r,-142),[a,b]=point(r,142);c.beginPath();c.moveTo(x,y);c.lineTo(a,b);c.stroke();[x,y]=point(-142,r);[a,b]=point(172,r);c.beginPath();c.moveTo(x,y);c.lineTo(a,b);c.stroke();}
 c.fillStyle='#273849';c.strokeStyle='#40546b';c.lineWidth=.6;
 for(const box of solids){if(box.x0<-150||box.x1>210||box.z0<-175||box.z1>150||box.h<3)continue;const [x,y]=point(box.x0,box.z0),ww=(box.x1-box.x0)*scale,hh=(box.z1-box.z0)*scale;c.fillRect(x,y,ww,hh);c.strokeRect(x,y,ww,hh);}
 const points=cityMapPoints();for(let i=points.length-1;i>=0;i--){const p=points[i],[x,y]=point(p.x,p.z);c.fillStyle=p.color;c.beginPath();c.arc(x,y,i<3?5:3,0,Math.PI*2);c.fill();if(i<3||MIAMI_MAP.places.some(place=>place.name===p.name)||mapView.zoom>1.8){c.font='600 12px sans-serif';c.fillText(p.name,x+8,y+(i===0?16:-6));}}
 c.fillStyle='#9bb7ca';c.font='13px sans-serif';c.fillText('N ↑',16,24);
}
function openCityMap(){if(cityMap.open)return;mapPreviousState=game.state;if(game.state==='playing')game.state='paused';if(document.pointerLockElement)document.exitPointerLock();cityMap.showModal();renderCityMap();}
function closeCityMap(){cityMap.close();}
cityMap.addEventListener('close',()=>{if(mapPreviousState==='playing'&&game.state==='paused')game.state='playing';mapPreviousState=null;});
statusEl.tabIndex=0;statusEl.setAttribute('role','button');statusEl.setAttribute('aria-label','Open city map');statusEl.addEventListener('click',openCityMap);statusEl.addEventListener('keydown',e=>{if(e.key==='Enter'||e.key===' '){e.preventDefault();openCityMap();}});
cityMap.querySelectorAll('[data-map]').forEach(button=>button.onclick=()=>{const action=button.dataset.map;if(action==='close')return closeCityMap();if(action==='reset')mapView={x:330,z:-140,zoom:1};if(action==='you')mapView={x:P.x,z:P.z,zoom:3};if(action==='in')mapView.zoom=Math.min(8,mapView.zoom*1.4);if(action==='out')mapView.zoom=Math.max(.6,mapView.zoom/1.4);renderCityMap();});
mapCanvas.addEventListener('wheel',e=>{e.preventDefault();const rect=mapCanvas.getBoundingClientRect(),{w,h,scale}=cityMapTransform(),x=e.clientX-rect.left-w/2,z=e.clientY-rect.top-h/2,wx=mapView.x+x/scale,wz=mapView.z+z/scale;mapView.zoom=Math.max(.6,Math.min(8,mapView.zoom*Math.exp(-e.deltaY*.0015)));const next=cityMapTransform().scale;mapView.x=wx-x/next;mapView.z=wz-z/next;renderCityMap();},{passive:false});
mapCanvas.addEventListener('pointerdown',e=>{mapCanvas.setPointerCapture(e.pointerId);mapDrag={x:e.clientX,y:e.clientY};mapMoved=false;});
mapCanvas.addEventListener('pointermove',e=>{if(!mapDrag)return;const dx=e.clientX-mapDrag.x,dy=e.clientY-mapDrag.y,{scale}=cityMapTransform();if(Math.abs(dx)+Math.abs(dy)>2)mapMoved=true;mapView.x-=dx/scale;mapView.z-=dy/scale;mapDrag={x:e.clientX,y:e.clientY};renderCityMap();});
mapCanvas.addEventListener('pointerup',e=>{mapDrag=null;if(mapMoved)return;const rect=mapCanvas.getBoundingClientRect(),{w,h,scale}=cityMapTransform(),wx=mapView.x+(e.clientX-rect.left-w/2)/scale,wz=mapView.z+(e.clientY-rect.top-h/2)/scale;let best=null,distance=18/scale;for(const p of cityMapPoints()){const d=Math.hypot(p.x-wx,p.z-wz);if(d<distance){best=p;distance=d;}}cityMap.querySelector('footer').textContent=best?best.name+' · '+Math.round(Math.hypot(best.x-P.x,best.z-P.z))+' m from you':'No landmark here. Drag to explore the city.';});
mapCanvas.addEventListener('pointercancel',()=>mapDrag=null);
addEventListener('resize',renderCityMap);addEventListener('keydown',e=>{if(cityMap.open){if(e.code==='Escape'){e.preventDefault();closeCityMap();}e.stopImmediatePropagation();}},{capture:true});
