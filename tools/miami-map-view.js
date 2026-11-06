// Real geographic browsing view; never project unverified game coordinates onto Miami.
let miamiLeaflet=null,miamiLoading=null,miamiMode=false;
const miamiLayer=document.createElement('div');miamiLayer.id='miamiGeoMap';miamiLayer.hidden=true;cityMap.querySelector('.map-stage').appendChild(miamiLayer);
const miamiToggle=document.createElement('button');miamiToggle.textContent='Game area';miamiToggle.setAttribute('aria-label','Switch map view');cityMap.querySelector('header').insertBefore(miamiToggle,cityMap.querySelector('[data-map="territory"]'));miamiToggle.onclick=()=>setMiamiMode(!miamiMode);
const miamiCss=document.createElement('style');miamiCss.textContent='#miamiGeoMap{position:absolute;inset:0;background:#dce9e5;z-index:2}#miamiGeoMap[hidden]{display:none}#cityMap.miami-view .map-legend{display:none}#cityMap.miami-view .map-zoom{z-index:500}#miamiGeoMap .leaflet-control-attribution{font:11px sans-serif;color:#34454d;background:#fffffff2}#miamiGeoMap .leaflet-popup-content{color:#24323d;font:13px sans-serif}';document.head.appendChild(miamiCss);
async function loadMiamiMap(){
 if(miamiLeaflet)return miamiLeaflet;if(miamiLoading)return miamiLoading;
 miamiLoading=(async()=>{
  if(!window.L){const css=document.createElement('link');css.rel='stylesheet';css.href='https://unpkg.com/leaflet@1.9.4/dist/leaflet.css';document.head.appendChild(css);await new Promise((resolve,reject)=>{const script=document.createElement('script');script.src='https://unpkg.com/leaflet@1.9.4/dist/leaflet.js';script.onload=resolve;script.onerror=()=>reject(Error('Map library could not load'));document.head.appendChild(script);});}
  const map=window.L.map(miamiLayer,{zoomControl:false,minZoom:9,maxZoom:19,attributionControl:true}).setView([25.758,-80.245],11);
  window.L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png',{maxZoom:19,attribution:'© <a href="https://www.openstreetmap.org/copyright" target="_blank" rel="noopener">OpenStreetMap contributors</a>',keepBuffer:1}).addTo(map);
  window.L.control.scale({imperial:true,metric:true,position:'bottomleft'}).addTo(map);
  map.on('click',e=>{window.L.popup().setLatLng(e.latlng).setContent('Miami · '+e.latlng.lat.toFixed(5)+', '+e.latlng.lng.toFixed(5)).openOn(map);});
  miamiLeaflet=map;return map;
 })().catch(error=>{miamiLoading=null;throw error;});return miamiLoading;
}
async function setMiamiMode(active){
 miamiMode=active;miamiLayer.hidden=!active;cityMap.classList.toggle('miami-view',active);miamiToggle.textContent=active?'Game area':'Miami';cityMap.querySelector('h2').textContent=active?'GREATER MIAMI':'CALLE OCHO';
 cityMap.querySelector('footer b').textContent=active?'MIAMI / SOUTH FLORIDA':'EXPLORE THE CITY';cityMap.querySelector('footer span').textContent=active?'Real geography · Drag to explore · Game markers are in Game area':'Drag to pan · Scroll to zoom · Select a location';
 if(active){try{const map=await loadMiamiMap();if(miamiMode){map.invalidateSize();}}catch(error){cityMap.querySelector('footer span').textContent='Online map unavailable. Select Game area to continue.';}}else renderCityMap();
}
for(const button of cityMap.querySelectorAll('[data-map]')){const prior=button.onclick;button.onclick=event=>{const action=button.dataset.map;if(miamiMode){if(action==='in'){miamiLeaflet&&miamiLeaflet.zoomIn();return;}if(action==='out'){miamiLeaflet&&miamiLeaflet.zoomOut();return;}if(action==='reset'){miamiLeaflet&&miamiLeaflet.flyTo([25.758,-80.245],11,{duration:.5});return;}if(action==='you'||action==='territory')setMiamiMode(false);}if(prior)prior.call(button,event);};}
addEventListener('resize',()=>{if(miamiMode&&miamiLeaflet)miamiLeaflet.invalidateSize();});
